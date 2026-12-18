namespace StoreBilling.Application.DTOs;

/// <summary>
/// Request payload for completing a POS checkout transaction.
/// </summary>
public sealed record CheckoutRequestDto(
    IReadOnlyList<CartLineDto> Lines,
    decimal DiscountPercentage,
    bool IsDiscountEnabled,
    decimal TaxPercentage,
    bool IsTaxEnabled,
    bool IsLoyaltyEnabled,
    decimal AmountTendered,
    int? CustomerId,
    int? CashierEmployeeId = null,
    string CashierName = "");
