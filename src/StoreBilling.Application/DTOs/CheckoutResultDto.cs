namespace StoreBilling.Application.DTOs;

/// <summary>
/// Response payload returned after a successful POS checkout.
/// </summary>
public sealed record CheckoutResultDto(
    int OrderId,
    decimal GrandTotal,
    decimal ChangeDue,
    int PointsEarned,
    int? CustomerTotalPoints,
    string ReceiptText);
