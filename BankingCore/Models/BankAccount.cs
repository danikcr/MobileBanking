using System.Text.Json.Serialization;
using BankingCore.Exceptions;
using BankingCore.Interfaces;

namespace BankingCore.Models;

/// <summary>
/// Абстрактний базовий клас банківського рахунку.
/// Реалізує інкапсуляцію балансу, спільну логіку транзакцій та поліморфний контракт.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$accountType")]
[JsonDerivedType(typeof(DebitAccount), "debit")]
[JsonDerivedType(typeof(CreditAccount), "credit")]
[JsonDerivedType(typeof(SavingsAccount), "savings")]
[JsonDerivedType(typeof(CurrencyAccount), "currency")]
public abstract class BankAccount : ITransactable
{
    private decimal _balance;
    private List<Transaction> _transactions = new();

    public Guid Id { get; set; } = Guid.NewGuid();
    public string AccountNumber { get; set; } = string.Empty;
    public string AccountTitle { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string Currency { get; set; } = "UAH";
    public string CardPin { get; set; } = "1234";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool IsBlocked { get; set; }

    [JsonInclude]
    public decimal Balance
    {
        get => _balance;
        protected set => _balance = Math.Round(value, 2);
    }

    [JsonInclude]
    public List<Transaction> TransactionHistory
    {
        get => _transactions;
        protected set => _transactions = value ?? new List<Transaction>();
    }

    [JsonIgnore]
    public IReadOnlyList<Transaction> Transactions => _transactions.AsReadOnly();

    [JsonIgnore]
    public abstract string AccountTypeName { get; }

    [JsonIgnore]
    public string FormattedNumber
    {
        get
        {
            var digits = AccountNumber.Replace(" ", "");
            if (digits.Length != 16)
            {
                return AccountNumber;
            }
            return $"{digits[..4]} {digits[4..8]} {digits[8..12]} {digits[12..16]}";
        }
    }

    [JsonIgnore]
    public string MaskedNumber
    {
        get
        {
            var digits = AccountNumber.Replace(" ", "");
            return digits.Length >= 4 ? $"•••• {digits[^4..]}" : AccountNumber;
        }
    }

    protected BankAccount()
    {
    }

    protected BankAccount(string accountNumber, string ownerName, decimal initialBalance, string currency = "UAH", string? title = null)
    {
        if (string.IsNullOrWhiteSpace(accountNumber))
        {
            throw new ArgumentException("Номер рахунку не може бути порожнім.", nameof(accountNumber));
        }

        if (initialBalance < 0)
        {
            throw new InvalidOperationAmountException(initialBalance, "Початковий баланс не може бути від'ємним.");
        }

        Id = Guid.NewGuid();
        AccountNumber = accountNumber.Replace(" ", "");
        OwnerName = ownerName;
        Currency = currency;
        AccountTitle = string.IsNullOrWhiteSpace(title) ? AccountTypeName : title.Trim();
        CardPin = Random.Shared.Next(1000, 10000).ToString("D4");
        CreatedAt = DateTime.Now;
        Balance = initialBalance;

        if (initialBalance > 0)
        {
            AddTransaction(TransactionType.Deposit, initialBalance, 0m, "Початковий залишок при відкритті рахунку");
        }
    }

    /// <summary>
    /// Поліморфний розрахунок комісії залежно від типу рахунку.
    /// </summary>
    public abstract decimal CalculateFee(decimal amount);

    /// <summary>
    /// Повертає доступні для витрачання кошти (може відрізнятися для кредитних рахунків).
    /// </summary>
    public virtual decimal GetAvailableFunds() => IsBlocked ? 0m : Math.Max(0m, Balance);

    /// <summary>
    /// Повертає баланс у гривневому еквіваленті.
    /// </summary>
    public virtual decimal GetBalanceInUah() => Balance;

    /// <summary>
    /// Повертає короткі параметри рахунку для відображення в інтерфейсі.
    /// </summary>
    public virtual string GetAccountDetails() => $"Статус: {(IsBlocked ? "Заблоковано" : "Активний")}";

    public virtual bool CanWithdraw(decimal amount)
    {
        if (IsBlocked || amount <= 0)
        {
            return false;
        }

        var fee = CalculateFee(amount);
        return GetAvailableFunds() >= amount + fee;
    }

    /// <summary>
    /// Перевантажений метод поповнення з описом за замовчуванням.
    /// </summary>
    public void Deposit(decimal amount) => Deposit(amount, "Поповнення рахунку");

    /// <summary>
    /// Віртуальний метод поповнення рахунку.
    /// </summary>
    public virtual void Deposit(decimal amount, string description)
    {
        EnsureNotBlocked();
        ValidatePositiveAmount(amount);

        Balance += amount;
        AddTransaction(TransactionType.Deposit, amount, 0m, description);
    }

    /// <summary>
    /// Перевантажений метод зняття коштів з описом за замовчуванням.
    /// </summary>
    public void Withdraw(decimal amount) => Withdraw(amount, "Зняття коштів");

    /// <summary>
    /// Віртуальний метод зняття коштів із перевіркою доступного ліміту та комісією.
    /// </summary>
    public virtual void Withdraw(decimal amount, string description)
    {
        EnsureNotBlocked();
        ValidatePositiveAmount(amount);

        var fee = CalculateFee(amount);
        var total = amount + fee;
        var available = GetAvailableFunds();

        if (available < total)
        {
            throw new InsufficientFundsException(total, available);
        }

        Balance -= total;
        AddTransaction(TransactionType.Withdraw, amount, fee, description);
    }

    /// <summary>
    /// Перевантажений метод отримання текстового зведення про рахунок.
    /// </summary>
    public string GetSummary() => $"{AccountTitle} ({MaskedNumber}): {Balance:N2} {Currency}";

    /// <summary>
    /// Перевантажений метод отримання зведення з опціональною інформацією про останню операцію.
    /// </summary>
    public string GetSummary(bool includeLastTransaction)
    {
        var baseSummary = GetSummary();
        if (!includeLastTransaction || _transactions.Count == 0)
        {
            return baseSummary;
        }

        var last = _transactions[^1];
        return $"{baseSummary} | Остання операція: {last.TypeDisplay} ({last.SignedAmountDisplay})";
    }

    internal void RecordIncomingTransfer(decimal amount, string senderAccountNumber, string description)
    {
        EnsureNotBlocked();
        ValidatePositiveAmount(amount);

        Balance += amount;
        AddTransaction(TransactionType.TransferIn, amount, 0m, description, senderAccountNumber);
    }

    internal decimal RecordOutgoingTransfer(decimal amount, string targetAccountNumber, string description)
    {
        EnsureNotBlocked();
        ValidatePositiveAmount(amount);

        var fee = CalculateFee(amount);
        var total = amount + fee;
        var available = GetAvailableFunds();

        if (available < total)
        {
            throw new InsufficientFundsException(total, available);
        }

        Balance -= total;
        AddTransaction(TransactionType.TransferOut, amount, fee, description, targetAccountNumber);
        return fee;
    }

    public void VerifyCardPin(string pin)
    {
        if (CardPin != pin)
        {
            throw new InvalidPinException(0);
        }
    }

    protected void EnsureNotBlocked()
    {
        if (IsBlocked)
        {
            throw new AccountBlockedException(MaskedNumber, $"Рахунок {AccountTitle} ({MaskedNumber}) заблоковано.");
        }
    }

    protected static void ValidatePositiveAmount(decimal amount)
    {
        if (amount <= 0)
        {
            throw new InvalidOperationAmountException(amount);
        }
    }

    protected void AddTransaction(
        TransactionType type,
        decimal amount,
        decimal fee,
        string description,
        string? counterpartyAccount = null)
    {
        _transactions.Add(new Transaction(type, amount, fee, Currency, description, Balance, counterpartyAccount));
    }
}
