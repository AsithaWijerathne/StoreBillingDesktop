namespace StoreBilling.Application.DTOs;

/// <summary>
/// Data transfer object representing a single line item in an active cart.
/// </summary>
public sealed record CartLineDto(
    int ProductId,
    string Barcode,
    string ProductName,
    decimal UnitPrice,
    decimal BaseQuantity,
    string BaseUnit,
    decimal LineTotal);
