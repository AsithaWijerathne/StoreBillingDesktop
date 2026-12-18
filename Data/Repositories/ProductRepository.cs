using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBillingDesktop.Models;

namespace StoreBillingDesktop.Data.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IProductRepository"/>.
/// </summary>
public sealed class ProductRepository(
    IDbContextFactory<AppDbContext> dbFactory,
    EfUnitOfWork unitOfWork) : IProductRepository
{
    public async Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => ToDto(p))
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<IReadOnlyList<ProductDto>> GetByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await db.Products
            .AsNoTracking()
            .Where(p => p.Barcode == barcode)
            .Select(p => ToDto(p))
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductDto?> FindMatchingBatchAsync(
        string barcode,
        decimal price,
        DateTime? expirationDate,
        CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.Barcode == barcode && p.Price == price && p.ExpirationDate == expirationDate,
                cancellationToken);

        return entity is null ? null : ToDto(entity);
    }

    public async Task<ProductDto> AddBatchAsync(SaveProductRequestDto request, CancellationToken cancellationToken = default)
    {
        var entity = new Product
        {
            Barcode = request.Barcode,
            Name = request.Name,
            Price = request.Price,
            StockQuantity = request.Quantity,
            ExpirationDate = request.ExpirationDate,
            BaseUnit = request.BaseUnit
        };

        if (unitOfWork.CurrentContext is { } ambient)
        {
            ambient.Products.Add(entity);
            await ambient.SaveChangesAsync(cancellationToken);
            return ToDto(entity);
        }

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Products.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(entity);
    }

    public async Task AddStockToBatchAsync(
        int productId,
        string updatedName,
        string baseUnit,
        decimal quantityToAdd,
        CancellationToken cancellationToken = default)
    {
        await using var owned = unitOfWork.CurrentContext is null
            ? await dbFactory.CreateDbContextAsync(cancellationToken)
            : null;
        var db = unitOfWork.CurrentContext ?? owned!;

        var entity = await db.Products.FindAsync([productId], cancellationToken);
        if (entity is null) return;

        entity.Name = updatedName;
        entity.BaseUnit = baseUnit;
        entity.StockQuantity += quantityToAdd;

        if (owned is not null)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<bool> TryDeductStockAsync(int productId, decimal quantity, CancellationToken cancellationToken = default)
    {
        await using var owned = unitOfWork.CurrentContext is null
            ? await dbFactory.CreateDbContextAsync(cancellationToken)
            : null;
        var db = unitOfWork.CurrentContext ?? owned!;

        var entity = await db.Products.FindAsync([productId], cancellationToken);
        if (entity is null || entity.StockQuantity < quantity)
        {
            return false;
        }

        entity.StockQuantity -= quantity;
        if (owned is not null)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public async Task RestoreStockAsync(
        int productId,
        string? fallbackBarcode,
        decimal quantity,
        CancellationToken cancellationToken = default)
    {
        await using var owned = unitOfWork.CurrentContext is null
            ? await dbFactory.CreateDbContextAsync(cancellationToken)
            : null;
        var db = unitOfWork.CurrentContext ?? owned!;

        var entity = await db.Products.FindAsync([productId], cancellationToken)
            ?? (!string.IsNullOrWhiteSpace(fallbackBarcode)
                ? await db.Products.FirstOrDefaultAsync(p => p.Barcode == fallbackBarcode, cancellationToken)
                : null);

        if (entity is null) return;

        entity.StockQuantity += quantity;
        if (owned is not null)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task DeleteBatchAsync(int productId, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entity = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (entity is null) return;

        db.Products.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static ProductDto ToDto(Product p)
        => new(p.Id, p.Barcode, p.Name, p.Price, p.StockQuantity, p.ExpirationDate, p.BaseUnit);
}
