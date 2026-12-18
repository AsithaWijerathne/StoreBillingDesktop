namespace StoreBilling.Application.Abstractions;

/// <summary>
/// Provides the current date and time for testable business logic.
/// </summary>
public interface IClock
{
    DateTime UtcNow { get; }

    DateTime LocalNow { get; }
}
