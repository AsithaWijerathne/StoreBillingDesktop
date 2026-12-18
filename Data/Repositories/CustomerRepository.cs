using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using StoreBilling.Application.Abstractions;
using StoreBilling.Application.DTOs;
using StoreBillingDesktop.Models;

namespace StoreBillingDesktop.Data.Repositories;

/// <summary>
/// EF Core implementation of <see cref="ICustomerRepository"/>.
/// </summary>
public sealed class CustomerRepository(
    IDbContextFactory<AppDbContext> dbFactory,
    EfUnitOfWork unitOfWork) : ICustomerRepository
{
    public async Task<CustomerDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        return customer is null ? null : ToDto(customer);
    }

    public async Task<CustomerDto?> GetByPhoneAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.PhoneNumber == phoneNumber, cancellationToken);
        return customer is null ? null : ToDto(customer);
    }

    public async Task<CustomerDto> CreateAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        var customer = new Customer { PhoneNumber = phoneNumber };

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(customer);
    }

    public async Task<int?> AddLoyaltyPointsAsync(int customerId, int pointsToAdd, CancellationToken cancellationToken = default)
    {
        await using var owned = unitOfWork.CurrentContext is null
            ? await dbFactory.CreateDbContextAsync(cancellationToken)
            : null;
        var db = unitOfWork.CurrentContext ?? owned!;

        var customer = await db.Customers.FindAsync([customerId], cancellationToken);
        if (customer is null) return null;

        customer.LoyaltyPoints += pointsToAdd;
        if (owned is not null)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return customer.LoyaltyPoints;
    }

    private static CustomerDto ToDto(Customer c)
        => new(c.Id, c.PhoneNumber, c.Name, c.LoyaltyPoints);
}
