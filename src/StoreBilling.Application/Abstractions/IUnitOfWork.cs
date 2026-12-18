namespace StoreBilling.Application.Abstractions;

/// <summary>
/// Coordinates atomic persistence operations across repositories.
/// </summary>
public interface IUnitOfWork
{
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
}
