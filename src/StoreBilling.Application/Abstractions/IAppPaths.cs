namespace StoreBilling.Application.Abstractions;

/// <summary>
/// Resolves application data, logging, and backup paths.
/// </summary>
public interface IAppPaths
{
    string AppDataDirectory { get; }

    string DatabasePath { get; }

    string LogsDirectory { get; }

    string BackupsDirectory { get; }
}
