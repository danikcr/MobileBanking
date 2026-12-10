namespace BankingCore.Exceptions;

/// <summary>
/// Базовий клас винятків предметної області мобільного банкінгу.
/// </summary>
public class BankingException : Exception
{
    public BankingException(string message) : base(message)
    {
    }

    public BankingException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
