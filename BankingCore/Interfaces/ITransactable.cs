namespace BankingCore.Interfaces;

/// <summary>
/// Інтерфейс для фінансових сутностей, які підтримують базові грошові операції.
/// </summary>
public interface ITransactable
{
    decimal Balance { get; }
    string Currency { get; }

    bool CanWithdraw(decimal amount);
    void Deposit(decimal amount);
    void Deposit(decimal amount, string description);
    void Withdraw(decimal amount);
    void Withdraw(decimal amount, string description);
}
