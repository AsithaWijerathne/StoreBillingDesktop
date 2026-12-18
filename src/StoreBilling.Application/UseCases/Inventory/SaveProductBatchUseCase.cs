using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBilling.Domain.Common;

namespace StoreBilling.Application.UseCases.Inventory;

public sealed record SaveProductBatchResult(bool MergedIntoExistingBatch, ProductDto Batch);

/// <summary>
/// Creates a new product batch or restocks an existing batch with identical barcode, price, and expiration date.
/// </summary>
public sealed class SaveProductBatchUseCase(IProductRepository productRepository)
{
    public async Task<Result<SaveProductBatchResult>> ExecuteAsync(
        SaveProductRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Barcode) || string.IsNullOrWhiteSpace(request.Name))
        {
            return Result.Failure<SaveProductBatchResult>(
                Error.Validation("Inventory.MissingFields", "Barcode and Name are required."));
        }

        if (request.Price < 0m || request.Quantity <= 0m)
        {
            return Result.Failure<SaveProductBatchResult>(
                Error.Validation("Inventory.InvalidNumbers", "Price cannot be negative and Quantity must be greater than 0."));
        }

        var cleanBarcode = request.Barcode.Trim();
        var cleanName = request.Name.Trim();

        var existingBatch = await productRepository.FindMatchingBatchAsync(
            cleanBarcode,
            request.Price,
            request.ExpirationDate,
            cancellationToken);

        if (existingBatch is not null)
        {
            await productRepository.AddStockToBatchAsync(
                existingBatch.Id,
                cleanName,
                request.BaseUnit,
                request.Quantity,
                cancellationToken);

            var updated = existingBatch with
            {
                Name = cleanName,
                BaseUnit = request.BaseUnit,
                StockQuantity = existingBatch.StockQuantity + request.Quantity
            };

            return Result.Success(new SaveProductBatchResult(true, updated));
        }

        var created = await productRepository.AddBatchAsync(
            request with { Barcode = cleanBarcode, Name = cleanName },
            cancellationToken);

        return Result.Success(new SaveProductBatchResult(false, created));
    }
}
