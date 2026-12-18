using StoreBilling.Application.DTOs;

namespace StoreBilling.Application.Abstractions;

/// <summary>
/// Persistence abstraction for orders and sales history.
/// </summary>
public interface IOrderRepository
{
    Task<int> CreateOrderAsync(
        DateTime orderDate,
        BillingTotalsDto totals,
        IReadOnlyList<CartLineDto> lines,
        int? cashierEmployeeId = null,
        string cashierName = "",
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrderDto>> GetOrdersAsync(CancellationToken cancellationToken = default);
}
