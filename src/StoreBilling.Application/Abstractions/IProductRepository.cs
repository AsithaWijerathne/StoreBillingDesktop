using StoreBilling.Application.DTOs;

namespace StoreBilling.Application.Abstractions;

/// <summary>
/// Persistence abstraction for product batches.
/// </summary>
public interface IProductRepository
{
    Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductDto>> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);

    Task<ProductDto?> FindMatchingBatchAsync(
        string barcode,
        decimal price,
        DateTime? expirationDate,
        CancellationToken cancellationToken = default);

    Task<ProductDto> AddBatchAsync(SaveProductRequestDto request, CancellationToken cancellationToken = default);

    Task AddStockToBatchAsync(int productId, string updatedName, string baseUnit, decimal quantityToAdd, CancellationToken cancellationToken = default);

    Task<bool> TryDeductStockAsync(int productId, decimal quantity, CancellationToken cancellationToken = default);

    Task RestoreStockAsync(int productId, string? fallbackBarcode, decimal quantity, CancellationToken cancellationToken = default);

    Task DeleteBatchAsync(int productId, CancellationToken cancellationToken = default);
}
