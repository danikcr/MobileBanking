using BankingCore.Exceptions;
using BankingCore.Interfaces;
using BankingCore.Models;

namespace BankingCore.Services;

/// <summary>
/// Головний сервіс бізнес-логіки мобільного банкінгу.
/// </summary>
public class BankService
{
    private readonly IDataStorage _storage;
    private readonly ILogger _logger;
    private readonly List<User> _users = new();
    private readonly Random _random = new();

    public IReadOnlyList<User> Users => _users.AsReadOnly();
    public User? CurrentUser { get; private set; }
    public string? LastLoadWarning { get; private set; }

    public BankService(IDataStorage storage, ILogger logger)
    {
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _logger.LogInfo("Запуск сервісу PolyBank (ініціалізація сховища даних).");
        Initialize();
    }

    private void Initialize()
    {
        try
        {
            var loaded = _storage.LoadUsers();
            if (loaded.Count > 0)
            {
                _users.AddRange(loaded);
                _logger.LogInfo($"Завантажено {_users.Count} користувач(ів) із {_storage.StoragePath}");
                return;
            }
        }
        catch (DataStorageException ex)
        {
            _logger.LogError("Пошкоджений файл даних під час запуску", ex);
            BackupCorruptedFile();
            LastLoadWarning = "Виявлено пошкоджений файл даних. Створено резервну копію та ініціалізовано демонстраційні дані.";
        }

        SeedDemoData();
        Save();
        _logger.LogInfo("Ініціалізовано демонстраційні дані банку.");
    }

    private void BackupCorruptedFile()
    {
        try
        {
            if (File.Exists(_storage.StoragePath))
            {
                var backupPath = $"{_storage.StoragePath}.corrupted_{DateTime.Now:yyyyMMdd_HHmmss}.bak";
                File.Copy(_storage.StoragePath, backupPath, overwrite: true);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError("Не вдалося створити резервну копію пошкодженого файлу", ex);
        }
    }

    public User Login(string phoneNumber, string password)
    {
        var normalized = NormalizePhone(phoneNumber);
        var user = _users.FirstOrDefault(u => NormalizePhone(u.PhoneNumber) == normalized)
            ?? throw new BankingException("Користувача з таким номером телефону не знайдено.");

        try
        {
            user.VerifyPassword(password);
            CurrentUser = user;
            Save();
            _logger.LogInfo($"Успішний вхід користувача: {user.FullName} ({user.PhoneNumber})");
            return user;
        }
        catch (BankingException ex)
        {
            Save();
            _logger.LogWarning($"Невдала спроба входу для {user.PhoneNumber}: {ex.Message}");
            throw;
        }
    }

    public void Logout()
    {
        if (CurrentUser is not null)
        {
            _logger.LogInfo($"Вихід користувача: {CurrentUser.FullName}");
            CurrentUser = null;
        }
    }

    public User RegisterUser(string fullName, string phoneNumber, string password)
    {
        var normalized = NormalizePhone(phoneNumber);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new BankingException("Введіть коректний номер телефону.");
        }

        if (_users.Any(u => NormalizePhone(u.PhoneNumber) == normalized))
        {
            throw new BankingException("Користувач із таким номером телефону вже зареєстрований.");
        }

        var user = new User(fullName, phoneNumber, password);
        var defaultCard = new DebitAccount(GenerateAccountNumber("4441"), user.FullName, 1000m, 1.0m, "Основна картка");
        user.Accounts.Add(defaultCard);
        _users.Add(user);
        CurrentUser = user;
        Save();

        _logger.LogInfo($"Зареєстровано нового клієнта: {user.FullName} ({user.PhoneNumber}), відкрито картку {defaultCard.MaskedNumber}");
        return user;
    }

    public BankAccount OpenAccount(User user, string accountKind, string? title, decimal initialBalance, string currency = "UAH")
    {
        var accountNumber = GenerateAccountNumber(accountKind switch
        {
            "Credit" => "5168",
            "Savings" => "2620",
            "Currency" => "4149",
            _ => "4441"
        });

        BankAccount account = accountKind switch
        {
            "Debit" => new DebitAccount(accountNumber, user.FullName, initialBalance, 1.5m, title),
            "Credit" => new CreditAccount(accountNumber, user.FullName, initialBalance, 25000m, 2.0m, title),
            "Savings" => new SavingsAccount(accountNumber, user.FullName, initialBalance, 1.5m, 500m, title),
            "Currency" => new CurrencyAccount(accountNumber, user.FullName, currency, initialBalance, null, title),
            _ => throw new BankingException($"Невідомий тип рахунку: {accountKind}")
        };

        user.Accounts.Add(account);
        Save();
        _logger.LogInfo($"Відкрито новий рахунок [{account.AccountTypeName}] {account.FormattedNumber} для {user.FullName} (баланс: {account.Balance:N2} {account.Currency})");
        return account;
    }

    public void Deposit(BankAccount account, decimal amount, string description = "Поповнення через застосунок")
    {
        try
        {
            account.Deposit(amount, description);
            Save();
            _logger.LogInfo($"Поповнення {account.MaskedNumber}: +{amount:N2} {account.Currency}. Баланс: {account.Balance:N2} {account.Currency}");
        }
        catch (BankingException ex)
        {
            _logger.LogError($"Помилка поповнення {account.MaskedNumber} на {amount:N2}", ex);
            throw;
        }
    }

    public void Withdraw(BankAccount account, decimal amount, string description = "Зняття коштів")
    {
        try
        {
            var fee = account.CalculateFee(amount);
            account.Withdraw(amount, description);
            Save();
            _logger.LogInfo($"Зняття з {account.MaskedNumber}: -{amount:N2} {account.Currency} (комісія: {fee:N2}). Баланс: {account.Balance:N2} {account.Currency}");
        }
        catch (BankingException ex)
        {
            _logger.LogError($"Помилка зняття з {account.MaskedNumber} на {amount:N2}", ex);
            throw;
        }
    }

    public (decimal Fee, decimal CreditedAmount) Transfer(
        BankAccount source,
        string targetAccountNumber,
        decimal amount,
        string description = "Переказ коштів")
    {
        try
        {
            var normalizedTarget = targetAccountNumber.Replace(" ", "").Trim();
            if (string.IsNullOrWhiteSpace(normalizedTarget))
            {
                throw new BankingException("Вкажіть номер рахунку отримувача.");
            }

            if (source.AccountNumber == normalizedTarget)
            {
                throw new BankingException("Неможливо виконати переказ на той самий рахунок.");
            }

            var target = FindAccountByNumber(normalizedTarget)
                ?? throw new BankingException($"Рахунок отримувача «{targetAccountNumber}» не знайдено в системі.");

            if (target.IsBlocked)
            {
                throw new AccountBlockedException(target.MaskedNumber, $"Рахунок отримувача {target.MaskedNumber} заблоковано.");
            }

            var convertedAmount = ConvertAmount(amount, source, target);
            var note = string.IsNullOrWhiteSpace(description) ? "Переказ коштів" : description.Trim();

            var fee = source.RecordOutgoingTransfer(amount, target.FormattedNumber, $"{note} → {target.MaskedNumber}");
            target.RecordIncomingTransfer(convertedAmount, source.FormattedNumber, $"{note} ← {source.MaskedNumber}");

            Save();
            _logger.LogInfo(
                $"Переказ {source.MaskedNumber} → {target.MaskedNumber}: списано {amount:N2} {source.Currency} (комісія {fee:N2}), зараховано {convertedAmount:N2} {target.Currency}");

            return (fee, convertedAmount);
        }
        catch (BankingException ex)
        {
            _logger.LogError($"Помилка переказу з {source.MaskedNumber} на {targetAccountNumber} ({amount:N2})", ex);
            throw;
        }
    }

    public decimal ApplyInterestToUserSavings(User user)
    {
        decimal totalInterest = 0m;
        foreach (var account in user.Accounts)
        {
            if (account is IInterestBearing interestAccount && !account.IsBlocked)
            {
                var added = interestAccount.ApplyInterest();
                totalInterest += added;
                _logger.LogInfo($"Нараховано відсотки на {account.MaskedNumber}: +{added:N2} {account.Currency}");
            }
        }

        if (totalInterest > 0)
        {
            Save();
        }

        return totalInterest;
    }

    public void ToggleBlock(BankAccount account)
    {
        account.IsBlocked = !account.IsBlocked;
        Save();
        _logger.LogWarning($"Рахунок {account.MaskedNumber} ({account.OwnerName}) змінив статус на: {(account.IsBlocked ? "Заблоковано" : "Активний")}");
    }

    public void CloseAccount(User user, BankAccount account)
    {
        if (!user.Accounts.Contains(account))
        {
            throw new BankingException("Обраний рахунок не належить поточному користувачу.");
        }

        if (user.Accounts.Count <= 1)
        {
            throw new BankingException("Неможливо видалити єдиний рахунок профілю.");
        }

        if (account.Balance < 0)
        {
            throw new BankingException($"Неможливо видалити рахунок із заборгованістю ({account.Balance:N2} {account.Currency}). Спочатку погасіть борг.");
        }

        user.Accounts.Remove(account);
        Save();
        _logger.LogWarning($"Видалено рахунок {account.MaskedNumber} ({account.AccountTitle}) користувача {user.FullName}");
    }

    public BankAccount? FindAccountByNumber(string accountNumber)
    {
        var normalized = accountNumber.Replace(" ", "").Trim();
        return _users
            .SelectMany(u => u.Accounts)
            .FirstOrDefault(a => a.AccountNumber == normalized);
    }

    public IEnumerable<BankAccount> GetUserTransferTargets(User user, BankAccount excludeAccount)
    {
        return user.Accounts.Where(a => a.Id != excludeAccount.Id);
    }

    public void ResetToDemoData()
    {
        _users.Clear();
        SeedDemoData();
        CurrentUser = _users.FirstOrDefault();
        Save();
        _logger.LogWarning("Виконано скидання бази до демонстраційних даних.");
    }

    public void Save() => _storage.SaveUsers(_users);

    private static decimal ConvertAmount(decimal amount, BankAccount source, BankAccount target)
    {
        if (source.Currency == target.Currency)
        {
            return amount;
        }

        decimal sourceRate = source is CurrencyAccount srcCur ? srcCur.ExchangeRateToUah : 1.0m;
        decimal targetRate = target is CurrencyAccount dstCur ? dstCur.ExchangeRateToUah : 1.0m;

        var inUah = amount * sourceRate;
        return Math.Round(inUah / targetRate, 2);
    }

    private void SeedDemoData()
    {
        var demoUser = new User("Іван Коваленко", "+380991234567", "1234");
        demoUser.Accounts.Add(new DebitAccount("4441112233445566", demoUser.FullName, 15420.50m, 1.5m, "Чорна картка"));
        demoUser.Accounts.Add(new CreditAccount("5168755411223344", demoUser.FullName, 2500.00m, 25000m, 2.0m, "Універсальна кредитка"));
        demoUser.Accounts.Add(new SavingsAccount("2620001122334455", demoUser.FullName, 12000.00m, 1.5m, 500m, "Скарбничка на ноутбук"));
        demoUser.Accounts.Add(new CurrencyAccount("4149499155667788", demoUser.FullName, "USD", 350.00m, 41.50m, "Доларова картка"));

        var secondUser = new User("Олена Шевченко", "+380679876543", "4321");
        secondUser.Accounts.Add(new DebitAccount("4441998877665544", secondUser.FullName, 8750.00m, 1.0m, "Зарплатна картка"));
        secondUser.Accounts.Add(new CurrencyAccount("4149111122223333", secondUser.FullName, "EUR", 210.00m, 44.80m, "Євро картка"));

        _users.Add(demoUser);
        _users.Add(secondUser);
    }

    private string GenerateAccountNumber(string prefix)
    {
        string number;
        do
        {
            var suffix = $"{_random.Next(1000, 9999)}{_random.Next(1000, 9999)}{_random.Next(1000, 9999)}";
            number = $"{prefix}{suffix}";
        } while (FindAccountByNumber(number) is not null);

        return number;
    }

    private static string NormalizePhone(string phone)
    {
        var trimmed = phone.TrimStart();
        var digits = new string(trimmed.Where(char.IsDigit).ToArray());
        if (trimmed.StartsWith('+'))
        {
            return digits;
        }
        if (digits.StartsWith("380"))
        {
            return digits;
        }
        if (digits.StartsWith("0") && digits.Length == 10)
        {
            return "38" + digits;
        }
        return digits;
    }
}
