using System.Text.Json.Serialization;
using BankingCore.Exceptions;

namespace BankingCore.Models;

/// <summary>
/// Дебетовий картковий рахунок із нульовою комісією та підтримкою кешбеку.
/// </summary>
public class DebitAccount : BankAccount
{
    public decimal CashbackPercent { get; set; } = 1.0m;

    [JsonIgnore]
    public override string AccountTypeName => "Дебетова картка";

    public DebitAccount()
    {
    }

    public DebitAccount(
        string accountNumber,
        string ownerName,
        decimal initialBalance = 0m,
        decimal cashbackPercent = 1.0m,
        string? title = null)
        : base(accountNumber, ownerName, initialBalance, "UAH", title ?? "Дебетова картка")
    {
        if (cashbackPercent < 0 || cashbackPercent > 20)
        {
            throw new InvalidOperationAmountException(cashbackPercent, "Відсоток кешбеку має бути в межах 0–20%.");
        }

        CashbackPercent = cashbackPercent;
    }

    public override decimal CalculateFee(decimal amount) => 0m;

    /// <summary>
    /// Оплата покупки з нарахуванням кешбеку на рахунок.
    /// </summary>
    public decimal PayPurchase(decimal amount, string merchant)
    {
        Withdraw(amount, $"Оплата: {merchant}");
        var cashback = Math.Round(amount * (CashbackPercent / 100m), 2);
        if (cashback > 0)
        {
            Balance += cashback;
            AddTransaction(TransactionType.Cashback, cashback, 0m, $"Кешбек {CashbackPercent:N1}% за покупку: {merchant}");
        }

        return cashback;
    }

    public override string GetAccountDetails() =>
        $"Кешбек: {CashbackPercent:N1}% | Комісія: 0% | {(IsBlocked ? "Заблоковано" : "Активний")}";
}
