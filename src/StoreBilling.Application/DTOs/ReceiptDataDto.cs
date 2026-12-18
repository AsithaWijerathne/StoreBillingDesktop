namespace StoreBilling.Application.DTOs;

/// <summary>
/// Input data for formatting a customer receipt.
/// </summary>
public sealed record ReceiptDataDto(
    DateTime OrderDate,
    IReadOnlyList<CartLineDto> Lines,
    decimal SubTotal,
    decimal DiscountPercentage,
    decimal DiscountAmount,
    decimal TaxPercentage,
    decimal TaxAmount,
    decimal GrandTotal,
    decimal AmountTendered,
    decimal ChangeDue,
    string? CustomerPhone,
    int PointsEarned,
    int CustomerTotalPoints,
    string CashierName = "");
