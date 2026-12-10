namespace BankingCore.Interfaces;

/// <summary>
/// Інтерфейс журналювання подій та помилок банківської системи.
/// </summary>
public interface ILogger
{
    string LogFilePath { get; }

    void LogInfo(string message);
    void LogWarning(string message);
    void LogError(string message, Exception? exception = null);
    void LogCritical(string message, Exception? exception = null);
}
