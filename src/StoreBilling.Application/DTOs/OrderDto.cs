namespace StoreBilling.Application.DTOs;

/// <summary>
/// Data transfer object representing a completed order.
/// </summary>
public sealed record OrderDto(
    int Id,
    DateTime OrderDate,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    IReadOnlyList<OrderItemDto> Items,
    int? CashierEmployeeId = null,
    string CashierName = "");
