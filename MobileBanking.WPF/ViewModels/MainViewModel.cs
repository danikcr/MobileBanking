using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using BankingCore.Exceptions;
using BankingCore.Interfaces;
using BankingCore.Models;
using BankingCore.Services;

namespace MobileBanking.WPF.ViewModels;

public record AccountKindOption(string Key, string DisplayName);

public record CountryCodeOption(string CountryName, string DialCode)
{
    public string DisplayName => $"{CountryName} ({DialCode})";
}

/// <summary>
/// Головна ViewModel мобільного банкінгу, що зв'язує UI з бібліотекою BankingCore.
/// </summary>
public class MainViewModel : INotifyPropertyChanged
{
    private readonly BankService _bankService;
    private readonly ILogger _logger;

    private bool _isLoggedIn;
    private bool _isRegisterMode;
    private CountryCodeOption _selectedLoginCountry;
    private CountryCodeOption _selectedRegisterCountry;
    private string _loginPhone = string.Empty;
    private string _loginPassword = string.Empty;
    private string _registerName = string.Empty;
    private string _registerPhone = string.Empty;
    private string _registerPassword = string.Empty;

    private AccountItemViewModel? _selectedAccount;
    private string _activeTab = "Deposit";
    private string _amountInput = "500";
    private string _descriptionInput = string.Empty;
    private string _targetAccountInput = string.Empty;
    private AccountItemViewModel? _selectedTargetAccount;
    private bool _isRefreshingTargets;

    private AccountKindOption _selectedAccountKind;
    private string _newAccountTitle = string.Empty;
    private string _newAccountCurrency = "USD";
    private string _newAccountInitialBalance = "1000";

    private string _statusMessage = string.Empty;
    private bool _isErrorStatus;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<AccountItemViewModel> Accounts { get; } = new();
    public ObservableCollection<AccountItemViewModel> TransferTargets { get; } = new();
    public ObservableCollection<Transaction> SelectedTransactions { get; } = new();

    public IReadOnlyList<CountryCodeOption> CountryCodeOptions { get; } = new[]
    {
        new CountryCodeOption("Україна", "+380"),
        new CountryCodeOption("Польща", "+48"),
        new CountryCodeOption("Німеччина", "+49"),
        new CountryCodeOption("Чехія", "+420"),
        new CountryCodeOption("Словаччина", "+421"),
        new CountryCodeOption("Румунія", "+40"),
        new CountryCodeOption("Молдова", "+373"),
        new CountryCodeOption("Велика Британія", "+44"),
        new CountryCodeOption("США / Канада", "+1"),
        new CountryCodeOption("Іспанія", "+34"),
        new CountryCodeOption("Італія", "+39"),
        new CountryCodeOption("Франція", "+33")
    };

    public IReadOnlyList<AccountKindOption> AccountKindOptions { get; } = new[]
    {
        new AccountKindOption("Debit", "Дебетова картка"),
        new AccountKindOption("Credit", "Кредитна картка"),
        new AccountKindOption("Savings", "Депозитний рахунок (+1.5%)"),
        new AccountKindOption("Currency", "Валютна картка (USD/EUR)")
    };
    public IReadOnlyList<string> Currencies { get; } = new[] { "USD", "EUR" };

    public MainViewModel(BankService bankService, ILogger logger)
    {
        _bankService = bankService ?? throw new ArgumentNullException(nameof(bankService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _selectedAccountKind = AccountKindOptions[0];
        _selectedLoginCountry = CountryCodeOptions[0];
        _selectedRegisterCountry = CountryCodeOptions[0];

        LoginCommand = new RelayCommand(_ => ExecuteLogin());
        RegisterCommand = new RelayCommand(_ => ExecuteRegister());
        ToggleAuthModeCommand = new RelayCommand(_ => IsRegisterMode = !IsRegisterMode);
        LogoutCommand = new RelayCommand(_ => ExecuteLogout());
        ResetDemoCommand = new RelayCommand(_ => ExecuteResetDemo());

        SelectTabCommand = new RelayCommand(tab => ActiveTab = tab?.ToString() ?? "Deposit");
        DepositCommand = new RelayCommand(_ => ExecuteDeposit());
        WithdrawCommand = new RelayCommand(_ => ExecuteWithdraw());
        TransferCommand = new RelayCommand(_ => ExecuteTransfer());
        OpenAccountCommand = new RelayCommand(_ => ExecuteOpenAccount());
        ApplyInterestCommand = new RelayCommand(_ => ExecuteApplyInterest());
        ToggleBlockCommand = new RelayCommand(_ => ExecuteToggleBlock());
        DeleteAccountCommand = new RelayCommand(_ => ExecuteDeleteAccount());
        TogglePinVisibilityCommand = new RelayCommand(_ => SelectedAccount?.TogglePinVisibility());

        if (!string.IsNullOrWhiteSpace(_bankService.LastLoadWarning))
        {
            SetStatus(_bankService.LastLoadWarning, isError: true);
        }
    }

    public ICommand LoginCommand { get; }
    public ICommand RegisterCommand { get; }
    public ICommand ToggleAuthModeCommand { get; }
    public ICommand LogoutCommand { get; }
    public ICommand ResetDemoCommand { get; }
    public ICommand SelectTabCommand { get; }
    public ICommand DepositCommand { get; }
    public ICommand WithdrawCommand { get; }
    public ICommand TransferCommand { get; }
    public ICommand OpenAccountCommand { get; }
    public ICommand ApplyInterestCommand { get; }
    public ICommand ToggleBlockCommand { get; }
    public ICommand DeleteAccountCommand { get; }
    public ICommand TogglePinVisibilityCommand { get; }

    public bool IsLoggedIn
    {
        get => _isLoggedIn;
        private set
        {
            if (SetField(ref _isLoggedIn, value))
            {
                OnPropertyChanged(nameof(IsAuthVisible));
            }
        }
    }

    public bool IsAuthVisible => !IsLoggedIn;

    public bool IsRegisterMode
    {
        get => _isRegisterMode;
        set
        {
            if (SetField(ref _isRegisterMode, value))
            {
                OnPropertyChanged(nameof(IsLoginMode));
                ClearStatus();
            }
        }
    }

    public bool IsLoginMode => !IsRegisterMode;

    public CountryCodeOption SelectedLoginCountry { get => _selectedLoginCountry; set => SetField(ref _selectedLoginCountry, value); }
    public CountryCodeOption SelectedRegisterCountry { get => _selectedRegisterCountry; set => SetField(ref _selectedRegisterCountry, value); }
    public string LoginPhone { get => _loginPhone; set => SetField(ref _loginPhone, value); }
    public string LoginPassword { get => _loginPassword; set => SetField(ref _loginPassword, value); }
    public string RegisterName { get => _registerName; set => SetField(ref _registerName, value); }
    public string RegisterPhone { get => _registerPhone; set => SetField(ref _registerPhone, value); }
    public string RegisterPassword { get => _registerPassword; set => SetField(ref _registerPassword, value); }

    public string CurrentUserName => _bankService.CurrentUser?.FullName ?? string.Empty;
    public string CurrentUserPhone => _bankService.CurrentUser?.PhoneNumber ?? string.Empty;
    public string TotalBalanceDisplay => _bankService.CurrentUser is { } u
        ? $"{u.TotalBalanceInUah:N2} UAH"
        : "0.00 UAH";

    public AccountItemViewModel? SelectedAccount
    {
        get => _selectedAccount;
        set
        {
            if (SetField(ref _selectedAccount, value))
            {
                RefreshTransactions();
                RefreshTransferTargets();
            }
        }
    }

    public string ActiveTab
    {
        get => _activeTab;
        set
        {
            if (SetField(ref _activeTab, value))
            {
                OnPropertyChanged(nameof(IsDepositTab));
                OnPropertyChanged(nameof(IsWithdrawTab));
                OnPropertyChanged(nameof(IsTransferTab));
                OnPropertyChanged(nameof(IsNewAccountTab));
            }
        }
    }

    public bool IsDepositTab => ActiveTab == "Deposit";
    public bool IsWithdrawTab => ActiveTab == "Withdraw";
    public bool IsTransferTab => ActiveTab == "Transfer";
    public bool IsNewAccountTab => ActiveTab == "NewAccount";

    public string AmountInput { get => _amountInput; set => SetField(ref _amountInput, value); }
    public string DescriptionInput { get => _descriptionInput; set => SetField(ref _descriptionInput, value); }
    public string TargetAccountInput { get => _targetAccountInput; set => SetField(ref _targetAccountInput, value); }

    public AccountItemViewModel? SelectedTargetAccount
    {
        get => _selectedTargetAccount;
        set
        {
            if (SetField(ref _selectedTargetAccount, value) && !_isRefreshingTargets && value is not null)
            {
                TargetAccountInput = value.Account.AccountNumber;
            }
        }
    }

    public AccountKindOption SelectedAccountKind
    {
        get => _selectedAccountKind;
        set
        {
            if (SetField(ref _selectedAccountKind, value))
            {
                OnPropertyChanged(nameof(IsNewCurrencyVisible));
            }
        }
    }

    public bool IsNewCurrencyVisible => SelectedAccountKind.Key == "Currency";
    public string NewAccountTitle { get => _newAccountTitle; set => SetField(ref _newAccountTitle, value); }
    public string NewAccountCurrency { get => _newAccountCurrency; set => SetField(ref _newAccountCurrency, value); }
    public string NewAccountInitialBalance { get => _newAccountInitialBalance; set => SetField(ref _newAccountInitialBalance, value); }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetField(ref _statusMessage, value))
            {
                OnPropertyChanged(nameof(HasStatusMessage));
            }
        }
    }

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool IsErrorStatus { get => _isErrorStatus; private set => SetField(ref _isErrorStatus, value); }

    private void ExecuteLogin()
    {
        try
        {
            var fullPhone = CombinePhone(SelectedLoginCountry, LoginPhone);
            var user = _bankService.Login(fullPhone, LoginPassword);
            IsLoggedIn = true;
            RefreshUserData();
            SetStatus($"Вітаємо, {user.FullName}!", isError: false);
        }
        catch (BankingException ex)
        {
            SetStatus(ex.Message, isError: true);
        }
    }

    private void ExecuteRegister()
    {
        try
        {
            var fullPhone = CombinePhone(SelectedRegisterCountry, RegisterPhone);
            var user = _bankService.RegisterUser(RegisterName, fullPhone, RegisterPassword);
            IsRegisterMode = false;
            IsLoggedIn = true;
            RefreshUserData();
            SetStatus($"Профіль створено! Вітаємо, {user.FullName}.", isError: false);
        }
        catch (Exception ex) when (ex is BankingException or ArgumentException)
        {
            SetStatus(ex.Message, isError: true);
        }
    }

    private void ExecuteLogout()
    {
        _bankService.Logout();
        IsLoggedIn = false;
        Accounts.Clear();
        TransferTargets.Clear();
        SelectedTransactions.Clear();
        TargetAccountInput = string.Empty;
        LoginPhone = string.Empty;
        LoginPassword = string.Empty;
        RegisterName = string.Empty;
        RegisterPhone = string.Empty;
        RegisterPassword = string.Empty;
        SelectedAccount = null;
        SetStatus("Ви вийшли з облікового запису.", isError: false);
    }

    private static string CombinePhone(CountryCodeOption country, string rawInput)
    {
        var trimmed = rawInput.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return string.Empty;
        }

        if (trimmed.StartsWith('+'))
        {
            return trimmed;
        }

        var digits = new string(trimmed.Where(char.IsDigit).ToArray());
        if (country.DialCode == "+380" && digits.StartsWith('0'))
        {
            digits = digits[1..];
        }

        return string.IsNullOrEmpty(digits) ? string.Empty : $"{country.DialCode}{digits}";
    }

    private void ExecuteResetDemo()
    {
        _bankService.ResetToDemoData();
        IsLoggedIn = true;
        RefreshUserData();
        SetStatus("Демонстраційні дані відновлено (Пароль: 1234).", isError: false);
    }

    private void ExecuteDeposit()
    {
        if (SelectedAccount is null)
        {
            SetStatus("Оберіть рахунок.", isError: true);
            return;
        }

        try
        {
            var amount = ParseAmount(AmountInput);
            var note = string.IsNullOrWhiteSpace(DescriptionInput) ? "Поповнення картки" : DescriptionInput.Trim();
            _bankService.Deposit(SelectedAccount.Account, amount, note);
            RefreshUserData(SelectedAccount.Id);
            DescriptionInput = string.Empty;
            SetStatus($"Рахунок поповнено на {amount:N2} {SelectedAccount.Account.Currency}.", isError: false);
        }
        catch (BankingException ex)
        {
            SetStatus(ex.Message, isError: true);
        }
    }

    private void ExecuteWithdraw()
    {
        if (SelectedAccount is null)
        {
            SetStatus("Оберіть рахунок.", isError: true);
            return;
        }

        try
        {
            var amount = ParseAmount(AmountInput);
            var fee = SelectedAccount.Account.CalculateFee(amount);
            var note = string.IsNullOrWhiteSpace(DescriptionInput) ? "Зняття готівки / оплата" : DescriptionInput.Trim();
            _bankService.Withdraw(SelectedAccount.Account, amount, note);
            RefreshUserData(SelectedAccount.Id);
            DescriptionInput = string.Empty;
            var feeText = fee > 0 ? $" (комісія {fee:N2})" : string.Empty;
            SetStatus($"Знято {amount:N2} {SelectedAccount.Account.Currency}{feeText}.", isError: false);
        }
        catch (BankingException ex)
        {
            SetStatus(ex.Message, isError: true);
        }
    }

    private void ExecuteTransfer()
    {
        if (SelectedAccount is null)
        {
            SetStatus("Оберіть рахунок відправника.", isError: true);
            return;
        }

        try
        {
            var amount = ParseAmount(AmountInput);
            var note = string.IsNullOrWhiteSpace(DescriptionInput) ? "Переказ коштів" : DescriptionInput.Trim();
            var (fee, credited) = _bankService.Transfer(SelectedAccount.Account, TargetAccountInput, amount, note);
            RefreshUserData(SelectedAccount.Id);
            DescriptionInput = string.Empty;
            SetStatus($"Переказ виконано! Списано {amount:N2} {SelectedAccount.Account.Currency} (комісія {fee:N2}), зараховано {credited:N2}.", isError: false);
        }
        catch (BankingException ex)
        {
            SetStatus(ex.Message, isError: true);
        }
    }

    private void ExecuteOpenAccount()
    {
        if (_bankService.CurrentUser is null)
        {
            return;
        }

        try
        {
            var initial = ParseAmount(NewAccountInitialBalance, allowZero: true);
            var created = _bankService.OpenAccount(
                _bankService.CurrentUser,
                SelectedAccountKind.Key,
                NewAccountTitle,
                initial,
                NewAccountCurrency);

            RefreshUserData(created.Id);
            NewAccountTitle = string.Empty;
            ActiveTab = "Deposit";
            SetStatus($"Відкрито новий рахунок: {created.AccountTitle} ({created.MaskedNumber}).", isError: false);
        }
        catch (Exception ex) when (ex is BankingException or ArgumentException)
        {
            SetStatus(ex.Message, isError: true);
        }
    }

    private void ExecuteApplyInterest()
    {
        if (_bankService.CurrentUser is null)
        {
            return;
        }

        try
        {
            var hasSavings = _bankService.CurrentUser.Accounts.OfType<IInterestBearing>().Any();
            if (!hasSavings)
            {
                SetStatus("У вас ще немає депозитного рахунку. Відкрийте «Депозитний рахунок» на вкладці «+ Рахунок».", isError: true);
                return;
            }

            var added = _bankService.ApplyInterestToUserSavings(_bankService.CurrentUser);
            RefreshUserData(SelectedAccount?.Id);
            SetStatus(
                added > 0
                    ? $"Нараховано {added:N2} UAH відсотків за депозитним(и) рахунком(ами)."
                    : "Активних депозитних рахунків із позитивним балансом не знайдено.",
                isError: false);
        }
        catch (BankingException ex)
        {
            SetStatus(ex.Message, isError: true);
        }
    }

    private void ExecuteToggleBlock()
    {
        if (SelectedAccount is null)
        {
            return;
        }

        _bankService.ToggleBlock(SelectedAccount.Account);
        var stateText = SelectedAccount.Account.IsBlocked ? "заблоковано" : "розблоковано";
        RefreshUserData(SelectedAccount.Id);
        SetStatus($"Рахунок {stateText}.", isError: false);
    }

    private void ExecuteDeleteAccount()
    {
        if (_bankService.CurrentUser is null || SelectedAccount is null)
        {
            return;
        }

        try
        {
            var title = $"{SelectedAccount.Title} ({SelectedAccount.MaskedNumber})";
            _bankService.CloseAccount(_bankService.CurrentUser, SelectedAccount.Account);
            RefreshUserData();
            SetStatus($"Картку «{title}» видалено.", isError: false);
        }
        catch (BankingException ex)
        {
            SetStatus(ex.Message, isError: true);
        }
    }

    private void RefreshUserData(Guid? keepSelectedId = null)
    {
        OnPropertyChanged(nameof(CurrentUserName));
        OnPropertyChanged(nameof(CurrentUserPhone));
        OnPropertyChanged(nameof(TotalBalanceDisplay));

        Accounts.Clear();
        if (_bankService.CurrentUser is null)
        {
            return;
        }

        foreach (var account in _bankService.CurrentUser.Accounts)
        {
            Accounts.Add(new AccountItemViewModel(account));
        }

        SelectedAccount = keepSelectedId.HasValue
            ? Accounts.FirstOrDefault(a => a.Id == keepSelectedId.Value) ?? Accounts.FirstOrDefault()
            : Accounts.FirstOrDefault();

        RefreshTransactions();
    }

    private void RefreshTransactions()
    {
        SelectedTransactions.Clear();
        if (SelectedAccount is null)
        {
            return;
        }

        foreach (var tx in SelectedAccount.Account.Transactions.OrderByDescending(t => t.Timestamp))
        {
            SelectedTransactions.Add(tx);
        }
    }

    private void RefreshTransferTargets()
    {
        var previousTargetId = SelectedTargetAccount?.Id;
        var previousInput = TargetAccountInput;

        _isRefreshingTargets = true;
        try
        {
            TransferTargets.Clear();
            if (_bankService.CurrentUser is null || SelectedAccount is null)
            {
                SelectedTargetAccount = null;
                return;
            }

            foreach (var acc in _bankService.GetUserTransferTargets(_bankService.CurrentUser, SelectedAccount.Account))
            {
                TransferTargets.Add(new AccountItemViewModel(acc));
            }

            var preserved = previousTargetId.HasValue
                ? TransferTargets.FirstOrDefault(t => t.Id == previousTargetId.Value)
                : null;

            if (preserved is not null)
            {
                SelectedTargetAccount = preserved;
                TargetAccountInput = previousInput;
            }
            else if (!string.IsNullOrWhiteSpace(previousInput) &&
                     previousInput.Replace(" ", "") != SelectedAccount.Account.AccountNumber)
            {
                SelectedTargetAccount = TransferTargets.FirstOrDefault(
                    t => t.Account.AccountNumber == previousInput.Replace(" ", ""));
            }
            else
            {
                SelectedTargetAccount = TransferTargets.FirstOrDefault();
                TargetAccountInput = SelectedTargetAccount?.Account.AccountNumber ?? string.Empty;
            }
        }
        finally
        {
            _isRefreshingTargets = false;
        }
    }

    private decimal ParseAmount(string input, bool allowZero = false)
    {
        var normalized = input.Replace(',', '.').Trim();
        if (!decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
        {
            _logger.LogWarning($"Не пройдено валідацію суми: «{input}»");
            throw new InvalidOperationAmountException(0m, "Введіть коректне числове значення суми.");
        }

        if (allowZero ? value < 0 : value <= 0)
        {
            _logger.LogWarning($"Некоректна сума операції: {value}");
            throw new InvalidOperationAmountException(value);
        }

        return Math.Round(value, 2);
    }

    private void SetStatus(string message, bool isError)
    {
        IsErrorStatus = isError;
        StatusMessage = message;
    }

    private void ClearStatus()
    {
        StatusMessage = string.Empty;
        IsErrorStatus = false;
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
