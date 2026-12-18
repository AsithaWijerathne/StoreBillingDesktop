using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using StoreBilling.Application.Abstractions;

namespace StoreBillingDesktop.Data.Repositories;

/// <summary>
/// Coordinates atomic transactions across repositories using IDbContextFactory.
/// </summary>
public sealed class EfUnitOfWork(IDbContextFactory<AppDbContext> dbFactory) : IUnitOfWork
{
    private readonly AsyncLocal<AppDbContext?> _currentContext = new();

    internal AppDbContext? CurrentContext => _currentContext.Value;

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (_currentContext.Value is not null)
        {
            await action(cancellationToken);
            return;
        }

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        _currentContext.Value = db;
        try
        {
            await action(cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        finally
        {
            _currentContext.Value = null;
        }
    }
}
