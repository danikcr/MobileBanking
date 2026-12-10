namespace BankingCore.Exceptions;

/// <summary>
/// Виняток при некоректній сумі операції або невалідних параметрах рахунку.
/// </summary>
public class InvalidOperationAmountException : BankingException
{
    public decimal AttemptedAmount { get; }

    public InvalidOperationAmountException(decimal attemptedAmount, string? message = null)
        : base(message ?? $"Некоректна сума операції: {attemptedAmount:N2}. Сума має бути більшою за нуль.")
    {
        AttemptedAmount = attemptedAmount;
    }
}
