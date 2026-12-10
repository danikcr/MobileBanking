using BankingCore.Interfaces;

namespace BankingCore.Tests.Fakes;

/// <summary>
/// Підставний логер у пам'яті (Fake) для перевірки журналювання подій у модульних тестах.
/// </summary>
public class FakeLogger : ILogger
{
    public string LogFilePath => "in-memory://Logger.txt";
    public List<(string Level, string Message)> Entries { get; } = new();

    public void LogInfo(string message) => Entries.Add(("INFO", message));
    public void LogWarning(string message) => Entries.Add(("WARN", message));
    public void LogError(string message, Exception? exception = null) =>
        Entries.Add(("ERROR", exception is null ? message : $"{message}: {exception.Message}"));
    public void LogCritical(string message, Exception? exception = null) =>
        Entries.Add(("CRITICAL", exception is null ? message : $"{message}: {exception.Message}"));
}
