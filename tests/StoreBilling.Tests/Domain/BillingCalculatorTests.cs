using StoreBilling.Domain.Services;

namespace StoreBilling.Tests.Domain;

public class BillingCalculatorTests
{
    [Fact]
    public void Calculate_ComputesSubTotalDiscountTaxAndGrandTotal()
    {
        var lines = new[]
        {
            new BillingLineInput(100m, 2m),
            new BillingLineInput(50m, 1m)
        };

        var totals = BillingCalculator.Calculate(
            lines,
            discountPercentage: 10m,
            isDiscountEnabled: true,
            taxPercentage: 5m,
            isTaxEnabled: true);

        Assert.Equal(250.00m, totals.SubTotal);
        Assert.Equal(25.00m, totals.DiscountAmount);
        Assert.Equal(11.25m, totals.TaxAmount);
        Assert.Equal(236.25m, totals.GrandTotal);
    }

    [Fact]
    public void Calculate_IgnoresDiscountAndTaxWhenDisabled()
    {
        var lines = new[] { new BillingLineInput(100m, 1.5m) };

        var totals = BillingCalculator.Calculate(
            lines,
            discountPercentage: 10m,
            isDiscountEnabled: false,
            taxPercentage: 15m,
            isTaxEnabled: false);

        Assert.Equal(150.00m, totals.SubTotal);
        Assert.Equal(0m, totals.DiscountAmount);
        Assert.Equal(0m, totals.TaxAmount);
        Assert.Equal(150.00m, totals.GrandTotal);
    }
}
