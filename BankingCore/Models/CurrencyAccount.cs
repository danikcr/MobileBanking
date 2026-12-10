using System.Text.Json.Serialization;
using BankingCore.Exceptions;

namespace BankingCore.Models;

/// <summary>
/// Валютний рахунок (USD / EUR) із курсом конвертації та сервісною комісією.
/// </summary>
public class CurrencyAccount : BankAccount
{
    public decimal ExchangeRateToUah { get; set; } = 41.50m;
    public decimal ServiceFeePercent { get; set; } = 0.5m;

    [JsonIgnore]
    public override string AccountTypeName => $"Валютний ({Currency})";

    public CurrencyAccount()
    {
    }

    public CurrencyAccount(
        string accountNumber,
        string ownerName,
        string currency = "USD",
        decimal initialBalance = 0m,
        decimal? exchangeRateToUah = null,
        string? title = null)
        : base(accountNumber, ownerName, initialBalance, currency.ToUpperInvariant(), title ?? $"Валютна картка {currency.ToUpperInvariant()}")
    {
        var normalizedCurrency = currency.Trim().ToUpperInvariant();
        if (normalizedCurrency is not ("USD" or "EUR"))
        {
            throw new InvalidOperationAmountException(0m, $"Непідтримувана валюта: {currency}. Доступні: USD, EUR.");
        }

        Currency = normalizedCurrency;
        ExchangeRateToUah = exchangeRateToUah ?? (normalizedCurrency == "EUR" ? 44.80m : 41.50m);

        if (ExchangeRateToUah <= 0)
        {
            throw new InvalidOperationAmountException(ExchangeRateToUah, "Курс валюти має бути більшим за нуль.");
        }
    }

    public override decimal CalculateFee(decimal amount)
    {
        return amount > 0 ? Math.Round(amount * (ServiceFeePercent / 100m), 2) : 0m;
    }

    public override decimal GetBalanceInUah() => Math.Round(Balance * ExchangeRateToUah, 2);

    public override string GetAccountDetails() =>
        $"Курс: 1 {Currency} = {ExchangeRateToUah:N2} UAH | Еквівалент: {GetBalanceInUah():N2} UAH | Комісія: {ServiceFeePercent:N1}%";
}
