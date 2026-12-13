namespace GemachApi.Entities;

public partial class Loan
{
    public const string StatusActive = "Active";
    public const string StatusReturned = "Returned";

    // השאלה פעילה שתאריך ההחזרה שלה כבר עבר
    public bool IsLate =>
        Status == StatusActive && DueDate < DateOnly.FromDateTime(DateTime.Today);
}
