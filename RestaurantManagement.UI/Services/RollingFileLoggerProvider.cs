using Microsoft.Extensions.Logging;

namespace RestaurantManagement.UI.Services;

public sealed class RollingFileLoggerProvider(string directory) : ILoggerProvider
{
    private readonly object _gate = new();

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    internal void Write(string category, LogLevel level, string message, Exception? exception)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var file = Path.Combine(directory, $"swapDigit-ui-{DateTime.UtcNow:yyyyMMdd}.log");
            var entry = $"{DateTimeOffset.Now:O} [{level}] [{category}] {message}";
            if (exception is not null) entry += Environment.NewLine + exception;
            lock (_gate) File.AppendAllText(file, entry + Environment.NewLine);
        }
        catch
        {
            // Logging must never interrupt an application operation.
        }
    }

    public void Dispose() { }

    private sealed class FileLogger(RollingFileLoggerProvider owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information && logLevel != LogLevel.None;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            owner.Write(category, logLevel, formatter(state, exception), exception);
        }
    }
}

public static class UiLog
{
    private static ILoggerFactory? _factory;

    public static void Configure(ILoggerFactory factory) => _factory = factory;

    public static void Information(string category, string message, params object?[] args) =>
        _factory?.CreateLogger(category).LogInformation(message, args);

    public static void Warning(string category, string message, params object?[] args) =>
        _factory?.CreateLogger(category).LogWarning(message, args);

    public static void Error(string category, Exception exception, string message, params object?[] args) =>
        _factory?.CreateLogger(category).LogError(exception, message, args);
}
