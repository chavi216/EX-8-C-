namespace GemachApi.Entities;

// אותו namespace ואותו שם מחלקה כמו הקובץ ש-Scaffold יצר, עם partial בשני הקבצים
public partial class Item
{
    // מאפיין לקריאה בלבד (אין set) - EF לא ממפה אותו לעמודה
    public bool IsOutOfStock => AvailableQuantity <= 0;
}
