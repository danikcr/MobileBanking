using System.Text.Json.Serialization;
using BankingCore.Exceptions;
using BankingCore.Interfaces;

namespace BankingCore.Models;

/// <summary>
/// Ощадний (депозитний) рахунок із нарахуванням відсотків та незнижуваним залишком.
/// </summary>
public class SavingsAccount : BankAccount, IInterestBearing
{
    public decimal InterestRate { get; set; } = 1.5m;
    public decimal MinimumBalance { get; set; } = 500m;
    public decimal EarlyWithdrawalFeePercent { get; set; } = 3.0m;

    [JsonIgnore]
    public override string AccountTypeName => "Депозит / Скарбничка";

    public SavingsAccount()
    {
    }

    public SavingsAccount(
        string accountNumber,
        string ownerName,
        decimal initialBalance = 1000m,
        decimal interestRate = 1.5m,
        decimal minimumBalance = 500m,
        string? title = null)
        : base(accountNumber, ownerName, initialBalance, "UAH", title ?? "Депозитний рахунок")
    {
        if (interestRate <= 0 || interestRate > 50)
        {
            throw new InvalidOperationAmountException(interestRate, "Відсоткова ставка має бути в межах (0; 50]%.");
        }

        if (minimumBalance < 0)
        {
            throw new InvalidOperationAmountException(minimumBalance, "Мінімальний залишок не може бути від'ємним.");
        }

        InterestRate = interestRate;
        MinimumBalance = minimumBalance;
    }

    public override decimal CalculateFee(decimal amount)
    {
        if (amount <= 0)
        {
            return 0m;
        }

        // Якщо після зняття баланс стає меншим за незнижуваний залишок — береться комісія за дострокове зняття.
        return (Balance - amount) < MinimumBalance
            ? Math.Round(amount * (EarlyWithdrawalFeePercent / 100m), 2)
            : 0m;
    }

    public decimal ApplyInterest()
    {
        EnsureNotBlocked();

        if (Balance <= 0)
        {
            return 0m;
        }

        var interest = Math.Round(Balance * (InterestRate / 100m), 2);
        if (interest <= 0)
        {
            return 0m;
        }

        Balance += interest;
        AddTransaction(TransactionType.Interest, interest, 0m, $"Нарахування {InterestRate:N2}% на залишок");
        return interest;
    }

    public override string GetAccountDetails() =>
        $"Ставка: +{InterestRate:N2}% | Мін. залишок: {MinimumBalance:N0} {Currency} | Дострок. комісія: {EarlyWithdrawalFeePercent:N1}%";
}
