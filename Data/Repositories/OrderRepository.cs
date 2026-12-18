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
/// EF Core implementation of <see cref="IOrderRepository"/>.
/// </summary>
public sealed class OrderRepository(
    IDbContextFactory<AppDbContext> dbFactory,
    EfUnitOfWork unitOfWork) : IOrderRepository
{
    public async Task<int> CreateOrderAsync(
        DateTime orderDate,
        BillingTotalsDto totals,
        IReadOnlyList<CartLineDto> lines,
        int? cashierEmployeeId = null,
        string cashierName = "",
        CancellationToken cancellationToken = default)
    {
        var order = new Order
        {
            OrderDate = orderDate,
            SubTotal = totals.SubTotal,
            DiscountAmount = totals.DiscountAmount,
            TaxAmount = totals.TaxAmount,
            TotalAmount = totals.GrandTotal,
            CashierEmployeeId = cashierEmployeeId,
            CashierName = cashierName,
            OrderItems = lines.Select(line => new OrderItem
            {
                ProductBarcode = line.Barcode,
                ProductName = line.ProductName,
                Quantity = line.BaseQuantity,
                UnitPrice = line.UnitPrice,
                TotalPrice = line.LineTotal,
                Unit = line.BaseUnit
            }).ToList()
        };

        if (unitOfWork.CurrentContext is { } ambient)
        {
            ambient.Orders.Add(order);
            await ambient.SaveChangesAsync(cancellationToken);
            return order.Id;
        }

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        return order.Id;
    }

    public async Task<IReadOnlyList<OrderDto>> GetOrdersAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var orders = await db.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync(cancellationToken);

        return orders.Select(o => new OrderDto(
            o.Id,
            o.OrderDate,
            o.SubTotal,
            o.DiscountAmount,
            o.TaxAmount,
            o.TotalAmount,
            o.OrderItems.Select(i => new OrderItemDto(
                i.Id,
                i.OrderId,
                i.ProductBarcode,
                i.ProductName,
                i.Quantity,
                i.UnitPrice,
                i.TotalPrice,
                i.Unit)).ToList(),
            o.CashierEmployeeId,
            o.CashierName)).ToList();
    }
}
