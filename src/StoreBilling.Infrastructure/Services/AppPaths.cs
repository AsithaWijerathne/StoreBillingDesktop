using StoreBilling.Application.Abstractions;

namespace StoreBilling.Infrastructure.Services;

/// <summary>
/// Resolves standard per-user application directories for database, logs, and backups.
/// </summary>
public sealed class AppPaths : IAppPaths
{
    public AppPaths(string? databasePathOverride = null)
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        AppDataDirectory = Path.Combine(localAppData, "StoreBillingDesktop");
        LogsDirectory = Path.Combine(AppDataDirectory, "logs");
        BackupsDirectory = Path.Combine(AppDataDirectory, "backups");
        DatabasePath = string.IsNullOrWhiteSpace(databasePathOverride)
            ? Path.Combine(AppDataDirectory, "store_billing.db")
            : databasePathOverride;

        Directory.CreateDirectory(AppDataDirectory);
        Directory.CreateDirectory(LogsDirectory);
        Directory.CreateDirectory(BackupsDirectory);
    }

    public string AppDataDirectory { get; }

    public string DatabasePath { get; }

    public string LogsDirectory { get; }

    public string BackupsDirectory { get; }
}
