namespace StoreBilling.Application.DTOs;

/// <summary>
/// Data transfer object representing a line item within an order.
/// </summary>
public sealed record OrderItemDto(
    int Id,
    int OrderId,
    string ProductBarcode,
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    string Unit);
