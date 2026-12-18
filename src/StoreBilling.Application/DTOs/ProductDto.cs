namespace StoreBilling.Application.DTOs;

/// <summary>
/// Data transfer object representing a store product batch.
/// </summary>
public sealed record ProductDto(
    int Id,
    string Barcode,
    string Name,
    decimal Price,
    decimal StockQuantity,
    DateTime? ExpirationDate,
    string BaseUnit);
