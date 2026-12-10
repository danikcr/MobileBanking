namespace BankingCore.Exceptions;

/// <summary>
/// Виняток, що виникає при нестачі коштів (або перевищенні кредитного ліміту) на рахунку.
/// </summary>
public class InsufficientFundsException : BankingException
{
    public decimal RequestedAmount { get; }
    public decimal AvailableAmount { get; }

    public InsufficientFundsException(decimal requestedAmount, decimal availableAmount)
        : base($"Недостатньо коштів: потрібно {requestedAmount:N2}, доступно {availableAmount:N2}.")
    {
        RequestedAmount = requestedAmount;
        AvailableAmount = availableAmount;
    }
}
