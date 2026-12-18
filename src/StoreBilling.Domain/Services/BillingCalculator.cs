namespace StoreBilling.Domain.Services;

public sealed record BillingLineInput(decimal UnitPrice, decimal BaseQuantity);

public sealed record BillingTotals(
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal GrandTotal);

/// <summary>
/// Pure, deterministic POS billing math for subtotal, discount, tax, and grand total.
/// </summary>
public static class BillingCalculator
{
    public static BillingTotals Calculate(
        IEnumerable<BillingLineInput> lines,
        decimal discountPercentage,
        bool isDiscountEnabled,
        decimal taxPercentage,
        bool isTaxEnabled)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var subTotal = lines.Sum(l => decimal.Round(l.UnitPrice * l.BaseQuantity, 2, MidpointRounding.AwayFromZero));

        var discountAmount = isDiscountEnabled && discountPercentage > 0m
            ? decimal.Round(subTotal * (discountPercentage / 100m), 2, MidpointRounding.AwayFromZero)
            : 0m;

        var afterDiscount = subTotal - discountAmount;

        var taxAmount = isTaxEnabled && taxPercentage > 0m
            ? decimal.Round(afterDiscount * (taxPercentage / 100m), 2, MidpointRounding.AwayFromZero)
            : 0m;

        var grandTotal = afterDiscount + taxAmount;

        return new BillingTotals(subTotal, discountAmount, taxAmount, grandTotal);
    }
}
