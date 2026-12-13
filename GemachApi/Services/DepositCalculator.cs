namespace GemachApi.Services;

// שורת השאלה לצורך חישוב: כמה יחידות ומה הפיקדון ליחידה
public record DepositLine(int Quantity, decimal DepositPerUnit);

public interface IDepositCalculator
{
    decimal Calculate(DateOnly joinedAt, IEnumerable<DepositLine> lines);
}

// המחשבון לא נוגע במסד: מקבל את כל מה שהוא צריך כפרמטרים
public class DepositCalculator : IDepositCalculator
{
    private readonly decimal _veteranDiscountPercent;

    public DepositCalculator(IConfiguration configuration)
    {
        _veteranDiscountPercent = configuration.GetValue<decimal>("Gemach:VeteranDiscountPercent");
    }

    public decimal Calculate(DateOnly joinedAt, IEnumerable<DepositLine> lines)
    {
        decimal total = lines.Sum(l => l.Quantity * l.DepositPerUnit);

        if (IsVeteran(joinedAt))
        {
            total -= total * _veteranDiscountPercent / 100m;
        }

        return Math.Round(total, 2);
    }

    // ותיק = הצטרף לפני יותר משנה
    private static bool IsVeteran(DateOnly joinedAt)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return joinedAt.AddYears(1) < today;
    }
}
