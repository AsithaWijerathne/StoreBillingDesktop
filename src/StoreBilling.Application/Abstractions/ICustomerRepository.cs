using StoreBilling.Application.DTOs;

namespace StoreBilling.Application.Abstractions;

/// <summary>
/// Persistence abstraction for loyalty customers.
/// </summary>
public interface ICustomerRepository
{
    Task<CustomerDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<CustomerDto?> GetByPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default);

    Task<CustomerDto> CreateAsync(string phoneNumber, CancellationToken cancellationToken = default);

    Task<int?> AddLoyaltyPointsAsync(int customerId, int pointsToAdd, CancellationToken cancellationToken = default);
}
