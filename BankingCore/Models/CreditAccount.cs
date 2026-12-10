using System.Text.Json.Serialization;
using BankingCore.Exceptions;

namespace BankingCore.Models;

/// <summary>
/// Кредитний рахунок із кредитним лімітом та комісією за використання кредитних коштів.
/// </summary>
public class CreditAccount : BankAccount
{
    public decimal CreditLimit { get; set; } = 20000m;
    public decimal CreditUsageFeePercent { get; set; } = 2.0m;

    [JsonIgnore]
    public override string AccountTypeName => "Кредитна картка";

    [JsonIgnore]
    public decimal UsedCredit => Balance < 0 ? Math.Abs(Balance) : 0m;

    public CreditAccount()
    {
    }

    public CreditAccount(
        string accountNumber,
        string ownerName,
        decimal initialBalance = 0m,
        decimal creditLimit = 20000m,
        decimal creditUsageFeePercent = 2.0m,
        string? title = null)
        : base(accountNumber, ownerName, initialBalance, "UAH", title ?? "Кредитна картка")
    {
        if (creditLimit < 0)
        {
            throw new InvalidOperationAmountException(creditLimit, "Кредитний ліміт не може бути від'ємним.");
        }

        CreditLimit = creditLimit;
        CreditUsageFeePercent = creditUsageFeePercent;
    }

    public override decimal GetAvailableFunds() => IsBlocked ? 0m : Math.Max(0m, Balance + CreditLimit);

    public override decimal CalculateFee(decimal amount)
    {
        if (amount <= 0)
        {
            return 0m;
        }

        // Власні кошти витрачаються без комісії; на частину в кредит нараховується комісія.
        decimal ownFunds = Math.Max(0m, Balance);
        decimal creditPart = Math.Max(0m, amount - ownFunds);
        return creditPart > 0 ? Math.Round(creditPart * (CreditUsageFeePercent / 100m), 2) : 0m;
    }

    public override string GetAccountDetails() =>
        $"Ліміт: {CreditLimit:N0} {Currency} | Борг: {UsedCredit:N2} {Currency} | Комісія в кредит: {CreditUsageFeePercent:N1}%";
}
