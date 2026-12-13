using GemachApi.Services;
using Microsoft.Extensions.Configuration;

namespace GemachApi.Tests;

// בדיקות בלי מסד ובלי Mock: המחשבון מקבל הכול כפרמטרים,
// ואת IConfiguration בונים בזיכרון.
public class DepositCalculatorTests
{
    private static DepositCalculator CreateCalculator(decimal discountPercent = 10)
    {
        IConfiguration config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Gemach:VeteranDiscountPercent"] = discountPercent.ToString()
            })
            .Build();

        return new DepositCalculator(config);
    }

    // 2 כיסאות (5 ש"ח) + מיחם אחד (150 ש"ח) = 160
    private static readonly List<DepositLine> Lines =
    [
        new DepositLine(2, 5.00m),
        new DepositLine(1, 150.00m)
    ];

    private static DateOnly DaysAgo(int days) =>
        DateOnly.FromDateTime(DateTime.Today).AddDays(-days);

    [Fact]
    public void NewMember_PaysFullDeposit()
    {
        var calc = CreateCalculator();

        decimal deposit = calc.Calculate(DaysAgo(30), Lines);

        Assert.Equal(160.00m, deposit);
    }

    [Fact]
    public void VeteranMember_GetsDiscount()
    {
        var calc = CreateCalculator();

        decimal deposit = calc.Calculate(DaysAgo(3 * 365), Lines);

        Assert.Equal(144.00m, deposit); // 160 - 10%
    }

    [Fact]
    public void MemberJoined364DaysAgo_IsNotVeteranYet()
    {
        var calc = CreateCalculator();

        decimal deposit = calc.Calculate(DaysAgo(364), Lines);

        Assert.Equal(160.00m, deposit);
    }
}
