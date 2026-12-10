namespace BankingCore.Models;

/// <summary>
/// Запис про фінансову операцію за рахунком.
/// </summary>
public class Transaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public decimal Fee { get; set; }
    public string Currency { get; set; } = "UAH";
    public string Description { get; set; } = string.Empty;
    public decimal BalanceAfter { get; set; }
    public string? CounterpartyAccount { get; set; }

    public Transaction()
    {
    }

    public Transaction(
        TransactionType type,
        decimal amount,
        decimal fee,
        string currency,
        string description,
        decimal balanceAfter,
        string? counterpartyAccount = null)
    {
        Id = Guid.NewGuid();
        Timestamp = DateTime.Now;
        Type = type;
        Amount = amount;
        Fee = fee;
        Currency = currency;
        Description = description;
        BalanceAfter = balanceAfter;
        CounterpartyAccount = counterpartyAccount;
    }

    public string SignedAmountDisplay
    {
        get
        {
            var isPositive = Type is TransactionType.Deposit
                or TransactionType.TransferIn
                or TransactionType.Interest
                or TransactionType.Cashback;
            var sign = isPositive ? "+" : "-";
            return $"{sign}{Amount:N2} {Currency}";
        }
    }

    public string TypeDisplay => Type switch
    {
        TransactionType.Deposit => "Поповнення",
        TransactionType.Withdraw => "Зняття",
        TransactionType.TransferIn => "Вхідний переказ",
        TransactionType.TransferOut => "Вихідний переказ",
        TransactionType.Interest => "Нарахування %",
        TransactionType.Fee => "Комісія",
        TransactionType.Cashback => "Кешбек",
        _ => Type.ToString()
    };
}
