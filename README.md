# HW8: GemachApi, מערכת גמ"ח להשאלת ציוד

Web API ב-ASP.NET Core עם EF Core בגישת Database First. כל הקוד סינכרוני.

## מבנה הפרויקט

```
HW8/
├── GemachDb.sql                  ← סקריפט המסד (מהנספח)
├── HW8.sln
├── GemachApi/
│   ├── Program.cs                ← רישום DbContext ושירותים (DI)
│   ├── appsettings.json          ← ConnectionStrings:Gemach, Gemach:VeteranDiscountPercent
│   ├── GemachApi.http            ← רצפי ההדגמה
│   ├── Data/GemachContext.cs     ← נוצר ע"י Scaffold (לא נערך)
│   ├── Entities/*.cs             ← נוצרו ע"י Scaffold (לא נערכו)
│   ├── Entities/Partials/        ← Item.IsOutOfStock, Loan.IsLate
│   ├── Dtos/
│   ├── Services/                 ← ItemService, LoanService, DepositCalculator
│   └── Controllers/              ← ItemsController, LoansController
└── GemachApi.Tests/              ← בונוס: 3 בדיקות xUnit ל-DepositCalculator
```

## הרצה

1. מריצים את `GemachDb.sql` ב-SSMS.
2. בודקים את מחרוזת החיבור ב-`appsettings.json` (ברירת המחדל היא `Server=.`).
3. `dotnet run --project GemachApi`, ואז שולחים את הבקשות מ-`GemachApi.http` (http://localhost:5051).
4. בדיקות: `dotnet test`

> הפרויקט מכוון ל-net9.0, כי זה ה-SDK שמותקן במחשב. כדי לעבור ל-.NET 10 מתקינים את ה-SDK,
> משנים `TargetFramework` ל-`net10.0` ומעדכנים את חבילות EF Core לגרסה 10.

פקודת ה-Scaffold (הורצה פעם שנייה עם `--force`, וקבצי ה-partial שרדו והפרויקט נבנה):

```
dotnet ef dbcontext scaffold "Name=ConnectionStrings:Gemach" Microsoft.EntityFrameworkCore.SqlServer --context GemachContext --context-dir Data --output-dir Entities --no-onconfiguring --force
```

## Endpoints

| פעולה | נתיב | תשובות |
|---|---|---|
| רשימת פריטים | `GET /api/items` | 200 |
| פריט אחד כולל rowVersion | `GET /api/items/{id}` | 200 / 404 |
| עריכת פריט | `PUT /api/items/{id}` | 200 / 400 / 404 / 409 |
| השאלות פעילות כולל IsLate | `GET /api/loans/active` | 200 |
| יצירת השאלה | `POST /api/loans` | 201 / 400 / 409 |
| החזרת השאלה | `POST /api/loans/{id}/return` | 200 / 400 / 404 / 409 |

---

# תשובות לשאלות

## חלק א: Scaffold ו-partial

**א1.** ב-`OnModelCreating` נכתב עבור Items ועבור Loans:
```csharp
entity.Property(e => e.RowVersion)
    .IsRowVersion()
    .IsConcurrencyToken();
```
Scaffold ראה שהעמודה במסד היא מסוג `rowversion`, ולכן הגדיר אותה ב-Fluent API. זאת אותה הגדרה ש-`[Timestamp]` נותן, רק בקוד ולא כ-Attribute. Scaffold משתמש ב-Fluent API כברירת מחדל (אלא אם מריצים עם `--data-annotations`), כך שאין צורך ב-Attribute. חוץ מזה, אסור לערוך את קבצי ה-Entities שנוצרו, וגם לא צריך.

**א2.** `DueDate` הפך ל-`DateOnly`. בעמודה מסוג `date` יש רק תאריך, בלי שעה. `DateOnly` מייצג בדיוק את זה. `DateTime` היה מוסיף שעה 00:00 שאין לה משמעות, ויכול לגרום לבלבול בהשוואות ובאזורי זמן. לכן גם `JoinedAt` הפך ל-`DateOnly`.

**א3.** שני הקבצים חייבים להיות באותו namespace (`GemachApi.Entities`), עם אותו שם מחלקה (`Item`), שניהם עם המילה `partial`, ובאותו פרויקט (assembly). שם התיקייה ושם הקובץ לא משנים לקומפיילר. גם ה-access modifier צריך להתאים (`public`).

**א4.** `IsLate` הוא מאפיין לקריאה בלבד (יש לו רק get, והערך שלו מחושב). לפי הקונבנציה, EF ממפה לעמודות רק מאפיינים שיש להם גם get וגם set. לכן הוא לא חיפש עמודה כזאת. המשמעות היא שאי אפשר להשתמש ב-`IsLate` בתוך שאילתת LINQ שנשלחת למסד. לכן ב-`GET /api/loans/active` מסננים לפי `Status` במסד, ורק אחרי `ToList()` ממפים ל-DTO עם `IsLate`.

**א5 (החלטה).**
- **Database First עדיף:** כשיש מסד קיים שמנוהל על ידי DBA, או שמערכות אחרות משתמשות בו (דוחות, מערכת ישנה של הגמ"ח). מבנה המסד הוא "האמת", והקוד צריך להתאים אליו, לא להפך.
- **Code First עדיף:** בפרויקט חדש שבו צוות הפיתוח הוא הבעלים של המסד. ה-Migrations נשמרים ב-Git יחד עם הקוד, וכל שינוי במודל עובר code review ונפרס אוטומטית.

## חלק ב: שכבות ו-DI

**ב1 (החלטה).**
- `ItemService` ו-`LoanService`: **Scoped**. הם מחזיקים `GemachContext`, שנרשם כ-Scoped ב-`AddDbContext`. מופע אחד לכל בקשת HTTP הוא בדיוק "יחידת עבודה": אותו context לאורך כל הבקשה, והוא נזרק בסופה.
- `DepositCalculator`: **Singleton**. אין לו מצב שמשתנה, הוא רק קורא את אחוז ההנחה פעם אחת ב-constructor (מ-`IConfiguration`, שהוא בעצמו Singleton) ומחשב לפי הפרמטרים. מופע אחד מספיק לכולם, ואין בעיה של כמה threads במקביל כי הוא רק קורא.

**ב2.** כשרשמתי `AddSingleton<ILoanService, LoanService>()` האפליקציה לא עלתה בכלל:
```
System.AggregateException: Some services are not able to be constructed
(Error while validating the service descriptor 'ServiceType: GemachApi.Services.ILoanService
Lifetime: Singleton ImplementationType: GemachApi.Services.LoanService':
Cannot consume scoped service 'GemachApi.Data.GemachContext' from singleton 'GemachApi.Services.ILoanService'.)
```
המשמעות: Singleton חי לאורך כל חיי האפליקציה, ולכן היה "תופס" מופע אחד של `GemachContext` לתמיד (captive dependency). אותו context היה משותף לכל הבקשות במקביל, אבל DbContext לא thread-safe, ה-change tracker היה מתנפח, והנתונים היו מתיישנים. בסביבת Development ה-DI בודק את זה ב-`Build()` ועוצר את האפליקציה כבר בעלייה. אחרי הניסוי החזרתי את הרישום ל-`AddScoped`.

**ב3.** אם המחשבון יצטרך את `GemachContext`, הוא כבר לא יוכל להיות Singleton, מאותה סיבה כמו ב-ב2: Singleton לא יכול לקבל שירות Scoped. צריך לרשום אותו כ-**Scoped** (או Transient). זה לא מפריע, כי `LoanService` הוא Scoped ומותר לו לקבל שירות Scoped.

**ב4 (החלטה).** כך המחשבון הוא "פונקציה טהורה": אותו קלט תמיד נותן אותו פלט, והוא אחראי רק על חישוב ולא על גישה לנתונים. בבדיקות לא צריך מסד ולא צריך Mock: מעבירים תאריך (למשל לפני 364 ימים) ורשימת שורות, ובודקים את התוצאה. בנוסף, `LoanService` כבר שולף את החבר כדי לבדוק `IsBlocked`, כך שאין שאילתה כפולה.

## חלק ג: טרנזקציות

**ג1 (החלטה).** ביצירת השאלה **לא צריך טרנזקציה מפורשת**, כי בקוד שלי יש **קריאה אחת בלבד** ל-`SaveChanges`. EF עוטף כל `SaveChanges` בטרנזקציה בעצמו: ה-UPDATE ל-Items, ה-INSERT ל-Loans, ל-LoanItems ול-ActivityLog נשלחים כולם באותה טרנזקציה, ואם אחד נכשל הכול מתבטל. כל הבדיקות (חבר, תאריך, מלאי) נעשות **לפני** ה-SaveChanges, ואם אחת נכשלת פשוט לא שומרים כלום ומחזירים 400.
כדי לרשום את ה-LoanId בלי SaveChanges נוסף, מחברים את שורת היומן דרך ה-**Navigation** ולא דרך המספר:
```csharp
_db.ActivityLogs.Add(new ActivityLog { Loan = loan, EventType = "LoanCreated", ... });
```
EF מכניס קודם את Loan, מקבל את ה-IDENTITY החדש מהמסד, וממלא בעצמו את `LoanId` ב-LoanItems וב-ActivityLog, הכול באותו SaveChanges.

**ג2.** בהחזרה יש שתי פעולות נפרדות מול המסד. `ExecuteUpdate` **רץ מיד** על המסד, עוקף את ה-change tracker ולא שייך ל-SaveChanges. אחריו מגיע `SaveChanges` שמעדכן את Loan ומוסיף ActivityLog. בלי טרנזקציה מפורשת כל אחת מהן נשמרת לחוד, ואם השנייה נכשלת הראשונה כבר נשמרה. הטרנזקציה המפורשת (`BeginTransaction` ואז `Commit`) הופכת את שתיהן לפעולה אחת: או הכול או כלום.

**ג3.** הרצתי את הניסוי על השאלה 2 (40 כיסאות, 8 שולחנות, מיחם), עם `throw` אחרי ה-ExecuteUpdate ולפני SaveChanges:

| | Items (כיסא / שולחן / מיחם זמינים) | Loan 2 |
|---|---|---|
| לפני | 80 / 12 / 1 | Active |
| **בלי טרנזקציה** (תשובה 500) | **120 / 20 / 2** (הכמויות חזרו!) | **עדיין Active**, ReturnedAt = NULL |
| **עם טרנזקציה** (תשובה 500) | 80 / 12 / 1 (לא השתנה) | Active |

בלי טרנזקציה המסד נשאר במצב שבור: הציוד "חזר" למלאי אבל ההשאלה עדיין פעילה, ואין שורת LoanReturned. החזרה נוספת הייתה מוסיפה שוב את הכמויות (או נופלת על ה-CHECK). עם טרנזקציה, החריגה גרמה ל-Dispose בלי Commit, כלומר Rollback, וגם ה-ExecuteUpdate בוטל. אחרי הניסוי הרצתי שוב את `GemachDb.sql` כדי להחזיר את הנתונים למצב ההתחלתי, והחזרתי את ה-`throw` להערה.

**ג4.** `SET AvailableQuantity = AvailableQuantity + 3` מתבצע במסד כפקודה אחת, תחת נעילת השורה, ולכן הוא אטומי. אם מתנדב אחר שינה את הכמות באותו רגע, החישוב נעשה על הערך העדכני. בקריאה ל-C#, חיבור ושמירה יש "חור" בין הקריאה לכתיבה: מישהו אחר יכול לעדכן בינתיים, והכתיבה שלנו תדרוס את השינוי שלו (lost update). בנוסף זה סיבוב אחד למסד בלי לטעון את הישות.

## חלק ד: Concurrency

### הדמיית "המיחם האחרון"

כדי שתי הבקשות יעצרו באמצע, הוספתי זמנית השהיה (במקום Breakpoint) אחרי קריאת הפריטים ולפני `SaveChanges`. שלחתי שתי בקשות במקביל, כל אחת למיחם (פריט 3) לחבר אחר:
- שתי הבקשות קראו `AvailableQuantity = 1` ו-RowVersion זהה, ושתיהן עברו את בדיקת "יש מספיק".
- הראשונה ששמרה הצליחה (**201**): המיחם ירד ל-0 וה-RowVersion של השורה השתנה.
- השנייה שלחה `UPDATE Items SET AvailableQuantity = 0 WHERE ItemId = 3 AND RowVersion = <הגרסה הישנה>`. 0 שורות עודכנו, EF זרק `DbUpdateConcurrencyException`, והתשובה הייתה **409**: "חלק מהציוד נתפס בינתיים על ידי מתנדב אחר".
- במסד נשארו השאלה אחת בלבד ו-`AvailableQuantity = 0`. מהבקשה השנייה לא נשמר כלום (לא Loan, לא LoanItems ולא ActivityLog), כי כל ה-SaveChanges שלה התבטל.

**ד1.** בהשאלה, השרת עצמו קורא את הפריט ומיד אחר כך שומר, באותה בקשה. EF זוכר את ה-RowVersion שקרא (OriginalValue) ומוסיף אותו ל-WHERE של ה-UPDATE. החלון שצריך להגן עליו הוא רק בין הקריאה שלנו ל-SaveChanges שלנו, ולזה מספיקה הגרסה שקראנו. בעריכת פריט המצב שונה: המנהל ראה את הנתונים במסך לפני כמה דקות והחליט לפיהם, ולכן צריך את הגרסה **מאותו רגע**, והיא מגיעה מהלקוח.

**ד2.** לא. שתי הבקשות קוראות 1, מחשבות ב-C# 1 − 1 = 0, ושתיהן שולחות `SET AvailableQuantity = 0`. הערך 0 תקין מבחינת ה-CHECK, ולכן שתי ההשאלות היו נשמרות: שני מיחמים יצאו כשהיה רק אחד, והמלאי מראה 0 במקום ‎-1. ה-CHECK היה עוזר רק אם החישוב היה נעשה במסד (`AvailableQuantity - 1`), כי אז הבקשה השנייה הייתה מגיעה ל-‎-1 ונכשלת.

**ד3 (החלטה).**
- **גמ"ח עם 3 מתנדבים: RowVersion** (נעילה אופטימית). התנגשויות נדירות, אין נעילות שמחכים להן, העמודה כבר קיימת במסד, והקוד פשוט. במקרה הנדיר של התנגשות המתנדב מקבל 409 ומנסה שוב.
- **אתר עם אלפי הזמנות בדקה: עדכון מותנה עם ExecuteUpdate**, כלומר `UPDATE Items SET Available = Available - @q WHERE ItemId = @id AND Available >= @q`, ובדיקה שעודכנה שורה. זה אטומי ובפקודה אחת. עם RowVersion, על פריט "חם" רוב הבקשות היו נכשלות ב-409 גם כשיש מספיק מלאי (למשל שתי בקשות לשני כיסאות מתוך 80), ונוצר עומס של ניסיונות חוזרים. נעילה פסימית מחזיקה נעילות לאורך זמן, פוגעת בתפוקה ומסכנת ב-deadlocks.

**ד4.** שני מתנדבים לוחצים "החזרה" על השאלה 2 באותו רגע. שניהם קוראים `Status = Active` ועוברים את הבדיקה.
- **בלי RowVersion:** שניהם מריצים ExecuteUpdate ומוסיפים 40 כיסאות, 8 שולחנות ומיחם, ושניהם מעדכנים ל-Returned בהצלחה. המלאי מקבל את הציוד **פעמיים** (או נופל על ה-CHECK כשהזמין עובר את הכולל).
- **עם RowVersion:** ה-SaveChanges של השני מגלה שה-RowVersion של ה-Loan השתנה וזורק `DbUpdateConcurrencyException`. אבל ה-ExecuteUpdate שלו **כבר רץ** לפני כן. כאן הטרנזקציה מחלק ג חשובה: אנחנו תופסים את החריגה, לא עושים Commit, וה-Rollback מבטל גם את הוספת המלאי הכפולה. בלי טרנזקציה הייתה מתגלה ההתנגשות, אבל המלאי היה נשאר מנופח. בנוסף, הטרנזקציה של הראשון נועלת את שורות ה-Items עד ה-Commit, כך שה-ExecuteUpdate של השני מחכה לו.

## בונוס: בדיקות יחידה

`GemachApi.Tests/DepositCalculatorTests.cs`: שלוש בדיקות בלי מסד ובלי ספריית Mock. את `IConfiguration` בונים עם `ConfigurationBuilder().AddInMemoryCollection(...)`.

| בדיקה | הצטרף לפני | פיקדון (2 כיסאות + מיחם = 160) |
|---|---|---|
| חבר חדש | 30 ימים | 160.00 |
| חבר ותיק | 3 שנים | 144.00 (10% הנחה) |
| בדיוק 364 ימים | 364 ימים | 160.00 (עדיין לא ותיק) |

```
Passed!  - Failed: 0, Passed: 3, Skipped: 0, Total: 3
```
