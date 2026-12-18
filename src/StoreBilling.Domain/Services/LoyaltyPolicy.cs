namespace StoreBilling.Domain.Services;

/// <summary>
/// Encapsulates loyalty point earning rules.
/// </summary>
public static class LoyaltyPolicy
{
    public static int CalculateEarnedPoints(decimal grandTotal, bool isLoyaltyEnabled)
    {
        if (!isLoyaltyEnabled || grandTotal <= 0m)
        {
            return 0;
        }

        return (int)(grandTotal / 100m);
    }
}
