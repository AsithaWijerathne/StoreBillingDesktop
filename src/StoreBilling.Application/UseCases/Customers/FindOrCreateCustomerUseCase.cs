using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBilling.Domain.Common;

namespace StoreBilling.Application.UseCases.Customers;

public sealed record CustomerLookupResult(bool IsNewCustomer, CustomerDto Customer);

/// <summary>
/// Finds an existing loyalty customer by phone number or registers a new one.
/// </summary>
public sealed class FindOrCreateCustomerUseCase(ICustomerRepository customerRepository)
{
    public async Task<Result<CustomerLookupResult>> ExecuteAsync(
        string phoneNumber,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return Result.Failure<CustomerLookupResult>(
                Error.Validation("Customer.EmptyPhone", "Phone number is required."));
        }

        var cleanPhone = phoneNumber.Trim();
        var existing = await customerRepository.GetByPhoneAsync(cleanPhone, cancellationToken);
        if (existing is not null)
        {
            return Result.Success(new CustomerLookupResult(false, existing));
        }

        var created = await customerRepository.CreateAsync(cleanPhone, cancellationToken);
        return Result.Success(new CustomerLookupResult(true, created));
    }
}
