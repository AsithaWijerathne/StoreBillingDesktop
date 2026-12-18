using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StoreBilling.Application.Abstractions;
using StoreBilling.Infrastructure.Logging;
using StoreBilling.Infrastructure.Services;

namespace StoreBilling.Infrastructure;

/// <summary>
/// Registers Infrastructure-layer services, paths, and logging.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string? databasePathOverride = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var paths = new AppPaths(databasePathOverride);

        services.AddSingleton<IAppPaths>(paths);
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPinAuthService, PinAuthService>();
        services.AddSingleton<IReceiptFormatter, ThermalReceiptFormatter>();
        services.AddSingleton<ILoggerProvider>(_ => new FileLoggerProvider(paths.LogsDirectory));

        return services;
    }
}
