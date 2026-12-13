using GemachApi.Data;
using GemachApi.Dtos;
using GemachApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace GemachApi.Services;

public interface ILoanService
{
    List<LoanDto> GetActive();
    ServiceResult<LoanDto> Create(CreateLoanRequest request);
    ServiceResult<LoanDto> Return(int loanId);
}

public class LoanService : ILoanService
{
    private const int MaxLoanDays = 14;

    private readonly GemachContext _db;
    private readonly IDepositCalculator _depositCalculator;

    public LoanService(GemachContext db, IDepositCalculator depositCalculator)
    {
        _db = db;
        _depositCalculator = depositCalculator;
    }

    public List<LoanDto> GetActive()
    {
        // IsLate הוא מאפיין C# בלבד, לכן מסננים לפי Status במסד ומחשבים IsLate אחרי ToList
        return _db.Loans
            .AsNoTracking()
            .Include(l => l.Member)
            .Include(l => l.LoanItems).ThenInclude(li => li.Item)
            .Where(l => l.Status == Loan.StatusActive)
            .OrderBy(l => l.DueDate)
            .ToList()
            .Select(ToDto)
            .ToList();
    }

    // ---------- יצירת השאלה ----------
    // קריאה אחת בלבד ל-SaveChanges: EF עוטף אותה בטרנזקציה בעצמו,
    // ולכן או שהכול נשמר (Loan, LoanItems, ActivityLog, עדכון המלאי) או ששום דבר.
    public ServiceResult<LoanDto> Create(CreateLoanRequest request)
    {
        if (request.Items == null || request.Items.Count == 0)
            return ServiceResult<LoanDto>.BadRequest("צריך לבחור לפחות פריט אחד.");
        if (request.Items.Any(i => i.Quantity <= 0))
            return ServiceResult<LoanDto>.BadRequest("הכמות של כל פריט חייבת להיות גדולה מ-0.");

        // 1. החבר קיים ולא חסום
        var member = _db.Members.Find(request.MemberId);
        if (member == null)
            return ServiceResult<LoanDto>.BadRequest($"חבר {request.MemberId} לא קיים.");
        if (member.IsBlocked)
            return ServiceResult<LoanDto>.BadRequest($"החבר {member.FullName} חסום ולא יכול לשאול ציוד.");

        // 2. תאריך החזרה בין מחר ל-14 ימים מהיום
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (request.DueDate < today.AddDays(1) || request.DueDate > today.AddDays(MaxLoanDays))
            return ServiceResult<LoanDto>.BadRequest(
                $"תאריך ההחזרה חייב להיות בין {today.AddDays(1):dd/MM/yyyy} ל-{today.AddDays(MaxLoanDays):dd/MM/yyyy}.");

        // אותו פריט פעמיים בבקשה - מאחדים לשורה אחת (המפתח של LoanItems הוא LoanId+ItemId)
        var requested = request.Items
            .GroupBy(i => i.ItemId)
            .Select(g => new { ItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        var ids = requested.Select(r => r.ItemId).ToList();
        var items = _db.Items.Where(i => ids.Contains(i.ItemId)).ToDictionary(i => i.ItemId);

        // 3. לכל פריט יש מספיק יחידות - והכמות הזמינה יורדת (רק בזיכרון עד SaveChanges)
        foreach (var r in requested)
        {
            if (!items.TryGetValue(r.ItemId, out var item))
                return ServiceResult<LoanDto>.BadRequest($"פריט {r.ItemId} לא קיים.");
            if (item.AvailableQuantity < r.Quantity)
                return ServiceResult<LoanDto>.BadRequest(
                    $"אין מספיק '{item.Name}': ביקשת {r.Quantity}, זמינות {item.AvailableQuantity}.");

            item.AvailableQuantity -= r.Quantity;
        }

        // 4. הפיקדון מחושב על ידי המחשבון
        var lines = requested.Select(r => new DepositLine(r.Quantity, items[r.ItemId].DepositPerUnit));
        decimal deposit = _depositCalculator.Calculate(member.JoinedAt, lines);

        // 5. Loan + LoanItems + ActivityLog
        var loan = new Loan
        {
            MemberId = member.MemberId,
            LoanDate = DateTime.Now,
            DueDate = request.DueDate,
            DepositPaid = deposit,
            Status = Loan.StatusActive
        };
        foreach (var r in requested)
        {
            loan.LoanItems.Add(new LoanItem { ItemId = r.ItemId, Quantity = r.Quantity });
        }

        // מקשרים דרך ה-Navigation ולא דרך LoanId: ה-LoanId עדיין לא קיים (IDENTITY),
        // ו-EF ימלא אותו בעצמו אחרי ה-INSERT של Loan, באותו SaveChanges.
        _db.ActivityLogs.Add(new ActivityLog
        {
            Loan = loan,
            EventType = "LoanCreated",
            Details = string.Join(", ", requested.Select(r => $"{r.Quantity} x {items[r.ItemId].Name}")),
            CreatedAt = DateTime.Now
        });

        _db.Loans.Add(loan);

        try
        {
            // ה-UPDATE של Items כולל WHERE RowVersion = <הגרסה שקראנו>.
            // אם מתנדב אחר השאיל את אותו פריט בינתיים - 0 שורות עודכנו => DbUpdateConcurrencyException
            _db.SaveChanges();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<LoanDto>.Conflict(
                "חלק מהציוד נתפס בינתיים על ידי מתנדב אחר. רעננו את הרשימה ונסו שוב.");
        }

        loan.Member = member;
        return ServiceResult<LoanDto>.Ok(ToDto(loan));
    }

    // ---------- החזרת השאלה ----------
    // כאן יש שני "שלבים" שנשלחים למסד בנפרד: ExecuteUpdate (רץ מיד) ו-SaveChanges.
    // לכן חובה טרנזקציה מפורשת שתעטוף את שניהם.
    public ServiceResult<LoanDto> Return(int loanId)
    {
        using var transaction = _db.Database.BeginTransaction();

        var loan = _db.Loans
            .Include(l => l.Member)
            .Include(l => l.LoanItems).ThenInclude(li => li.Item)
            .FirstOrDefault(l => l.LoanId == loanId);

        if (loan == null)
            return ServiceResult<LoanDto>.NotFound($"השאלה {loanId} לא נמצאה.");
        if (loan.Status != Loan.StatusActive)
            return ServiceResult<LoanDto>.BadRequest($"השאלה {loanId} לא פעילה (סטטוס: {loan.Status}).");

        // החזרת הכמויות למלאי - החישוב נעשה בתוך המסד:
        // UPDATE Items SET AvailableQuantity = AvailableQuantity + @qty WHERE ItemId = @id
        foreach (var li in loan.LoanItems)
        {
            int qty = li.Quantity;
            _db.Items
                .Where(i => i.ItemId == li.ItemId)
                .ExecuteUpdate(s => s.SetProperty(i => i.AvailableQuantity, i => i.AvailableQuantity + qty));
        }

        loan.Status = Loan.StatusReturned;
        loan.ReturnedAt = DateTime.Now;

        _db.ActivityLogs.Add(new ActivityLog
        {
            LoanId = loan.LoanId,
            EventType = "LoanReturned",
            CreatedAt = DateTime.Now
        });

        // ניסוי (חלק ג): לזרוק כאן חריגה בכוונה - אחרי ExecuteUpdate ולפני SaveChanges
        // throw new InvalidOperationException("ניסוי: קריסה אחרי ExecuteUpdate");

        try
        {
            // ה-UPDATE של Loans כולל WHERE RowVersion = ... - אם מתנדב אחר כבר החזיר, נקבל חריגה
            _db.SaveChanges();
            transaction.Commit();
        }
        catch (DbUpdateConcurrencyException)
        {
            // בלי Commit - ה-using עושה Rollback, כולל ביטול ה-ExecuteUpdate שכבר רץ
            return ServiceResult<LoanDto>.Conflict("ההשאלה הוחזרה בינתיים על ידי מתנדב אחר.");
        }

        return ServiceResult<LoanDto>.Ok(ToDto(loan));
    }

    private static LoanDto ToDto(Loan l) => new(
        l.LoanId,
        l.MemberId,
        l.Member?.FullName ?? "",
        l.LoanDate,
        l.DueDate,
        l.ReturnedAt,
        l.DepositPaid,
        l.Status,
        l.IsLate,
        l.LoanItems.Select(li => new LoanItemDto(li.ItemId, li.Item?.Name ?? "", li.Quantity)).ToList());
}
