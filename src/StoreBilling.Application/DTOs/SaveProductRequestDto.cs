namespace StoreBilling.Application.DTOs;

/// <summary>
/// Request payload for creating or restocking a product batch.
/// </summary>
public sealed record SaveProductRequestDto(
    string Barcode,
    string Name,
    decimal Price,
    decimal Quantity,
    DateTime? ExpirationDate,
    string BaseUnit);
