using System.ComponentModel;
using System.Runtime.CompilerServices;
using BankingCore.Models;

namespace MobileBanking.WPF.ViewModels;

/// <summary>
/// Обгортка моделі BankAccount для прив'язки в інтерфейсі WPF.
/// </summary>
public class AccountItemViewModel : INotifyPropertyChanged
{
    private bool _isPinVisible;

    public BankAccount Account { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public AccountItemViewModel(BankAccount account)
    {
        Account = account;
    }

    public Guid Id => Account.Id;
    public string Title => Account.AccountTitle;
    public string TypeName => Account.AccountTypeName;
    public string FormattedNumber => Account.FormattedNumber;
    public string MaskedNumber => Account.MaskedNumber;
    public string BalanceDisplay => $"{Account.Balance:N2} {Account.Currency}";
    public string AvailableDisplay => $"Доступно: {Account.GetAvailableFunds():N2} {Account.Currency}";
    public string Details => Account.GetAccountDetails();
    public bool IsBlocked => Account.IsBlocked;
    public string BlockButtonText => Account.IsBlocked ? "Розблокувати" : "Заблокувати";
    public string SummaryLine => $"{Title} ({MaskedNumber}) — {BalanceDisplay}";
    public string PinDisplay => _isPinVisible ? $"PIN: {Account.CardPin}" : "PIN: ••••";
    public string PinToggleText => _isPinVisible ? "Сховати PIN" : "Показати PIN";

    public string CardColorHex => Account switch
    {
        DebitAccount => "#1D4ED8",
        CreditAccount => "#7C3AED",
        SavingsAccount => "#047857",
        CurrencyAccount => "#B45309",
        _ => "#334155"
    };

    public void TogglePinVisibility()
    {
        _isPinVisible = !_isPinVisible;
        OnPropertyChanged(nameof(PinDisplay));
        OnPropertyChanged(nameof(PinToggleText));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
