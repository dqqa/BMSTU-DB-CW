using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Supermarket.Infrastructure.Logging;

public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentDictionary<string, FileLogger> _loggers = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _syncRoot = new();
    private readonly string _filePath;

    public FileLoggerProvider(FileLoggingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var configuredPath = string.IsNullOrWhiteSpace(options.Path) ? "logs/supermarket.log" : options.Path.Trim();
        _filePath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.GetFullPath(configuredPath, AppContext.BaseDirectory);

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    public ILogger CreateLogger(string categoryName) =>
        _loggers.GetOrAdd(categoryName, static (name, provider) => new FileLogger(name, provider), this);

    public void Dispose()
    {
    }

    private void WriteLine(string line)
    {
        lock (_syncRoot)
        {
            File.AppendAllText(_filePath, line + Environment.NewLine);
        }
    }

    private sealed class FileLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly FileLoggerProvider _provider;

        public FileLogger(string categoryName, FileLoggerProvider provider)
        {
            _categoryName = categoryName;
            _provider = provider;
        }

        public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var message = formatter(state, exception);
            if (string.IsNullOrWhiteSpace(message) && exception is null)
            {
                return;
            }

            var line = $"{DateTimeOffset.Now:O} [{logLevel}] {_categoryName}";
            if (eventId.Id != 0)
            {
                line += $" (EventId: {eventId.Id})";
            }

            if (!string.IsNullOrWhiteSpace(message))
            {
                line += $": {message}";
            }

            if (exception is not null)
            {
                line += $"{Environment.NewLine}{exception}";
            }

            _provider.WriteLine(line);
        }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();

        public void Dispose()
        {
        }
    }
}
