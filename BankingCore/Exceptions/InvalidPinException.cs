namespace BankingCore.Exceptions;

/// <summary>
/// Виняток при введенні невірного PIN-коду.
/// </summary>
public class InvalidPinException : BankingException
{
    public int RemainingAttempts { get; }

    public InvalidPinException(int remainingAttempts)
        : base(remainingAttempts > 0
            ? $"Невірний PIN-код. Залишилось спроб: {remainingAttempts}."
            : "Невірний PIN-код. Обліковий запис заблоковано.")
    {
        RemainingAttempts = remainingAttempts;
    }
}
