using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace StoreBilling.Infrastructure.Logging;

/// <summary>
/// Thread-safe daily rolling file logger provider for desktop diagnostics.
/// </summary>
public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string _logsDirectory;
    private readonly LogLevel _minLevel;
    private readonly Lock _writeLock = new();
    private readonly ConcurrentDictionary<string, FileLogger> _loggers = new();

    public FileLoggerProvider(string logsDirectory, LogLevel minLevel = LogLevel.Information)
    {
        _logsDirectory = logsDirectory;
        _minLevel = minLevel;
        Directory.CreateDirectory(_logsDirectory);
    }

    public ILogger CreateLogger(string categoryName)
        => _loggers.GetOrAdd(categoryName, name => new FileLogger(name, _logsDirectory, _minLevel, _writeLock));

    public void Dispose() => _loggers.Clear();

    private sealed class FileLogger(string categoryName, string logsDirectory, LogLevel minLevel, Lock writeLock) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= minLevel && logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;

            var message = formatter(state, exception);
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var line = $"{timestamp} [{logLevel}] {categoryName}: {message}";
            if (exception is not null)
            {
                line += Environment.NewLine + exception;
            }

            var filePath = Path.Combine(logsDirectory, $"app-{DateTime.Now:yyyy-MM-dd}.log");
            lock (writeLock)
            {
                File.AppendAllText(filePath, line + Environment.NewLine);
            }
        }
    }
}
