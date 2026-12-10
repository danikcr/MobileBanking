using BankingCore.Interfaces;

namespace BankingCore.Services;

/// <summary>
/// Потокобезпечний файловий логер подій та помилок у текстовий файл Logger.txt.
/// </summary>
public class FileLogger : ILogger
{
    private readonly object _syncLock = new();

    public string LogFilePath { get; }

    public FileLogger() : this(null)
    {
    }

    public FileLogger(string? logFilePath)
    {
        LogFilePath = string.IsNullOrWhiteSpace(logFilePath)
            ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logger.txt")
            : logFilePath;
    }

    public void LogInfo(string message) => WriteEntry("INFO", message);

    public void LogWarning(string message) => WriteEntry("WARN", message);

    public void LogError(string message, Exception? exception = null)
    {
        var details = exception is null
            ? message
            : $"{message} | {exception.GetType().Name}: {exception.Message}";
        WriteEntry("ERROR", details);
    }

    public void LogCritical(string message, Exception? exception = null)
    {
        var details = exception is null
            ? message
            : $"{message} | {exception.GetType().Name}: {exception.Message}";
        WriteEntry("CRITICAL", details);
    }

    private void WriteEntry(string level, string message)
    {
        var directory = Path.GetDirectoryName(LogFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}";
        lock (_syncLock)
        {
            File.AppendAllText(LogFilePath, line + Environment.NewLine);
        }
    }
}
