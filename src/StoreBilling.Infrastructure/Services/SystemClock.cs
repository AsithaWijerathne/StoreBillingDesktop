using StoreBilling.Application.Abstractions;

namespace StoreBilling.Infrastructure.Services;

/// <summary>
/// Production system clock implementation.
/// </summary>
public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;

    public DateTime LocalNow => DateTime.Now;
}
