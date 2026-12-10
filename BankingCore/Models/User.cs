using System.Text.Json.Serialization;
using BankingCore.Exceptions;

namespace BankingCore.Models;

/// <summary>
/// Клієнт мобільного банкінгу, який володіє набором банківських рахунків.
/// </summary>
public class User
{
    public const int MaxAuthAttempts = 3;

    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string PinCode { get; set; } = string.Empty;
    public int FailedPinAttempts { get; set; }
    public bool IsLocked { get; set; }
    public List<BankAccount> Accounts { get; set; } = new();

    [JsonIgnore]
    public string EffectivePassword => !string.IsNullOrEmpty(Password) ? Password : PinCode;

    [JsonIgnore]
    public decimal TotalBalanceInUah => Accounts.Sum(a => a.GetBalanceInUah());

    public User()
    {
    }

    public User(string fullName, string phoneNumber, string password)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("Ім'я користувача не може бути порожнім.", nameof(fullName));
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 4)
        {
            throw new ArgumentException("Пароль повинен містити щонайменше 4 символи.", nameof(password));
        }

        Id = Guid.NewGuid();
        FullName = fullName.Trim();
        PhoneNumber = phoneNumber.Trim();
        Password = password;
    }

    public void VerifyPassword(string password)
    {
        if (IsLocked)
        {
            throw new AccountBlockedException(PhoneNumber, "Профіль заблоковано через 3 невірні спроби введення пароля.");
        }

        if (EffectivePassword != password)
        {
            FailedPinAttempts++;
            int remaining = Math.Max(0, MaxAuthAttempts - FailedPinAttempts);
            if (remaining == 0)
            {
                IsLocked = true;
            }
            throw new BankingException(remaining > 0
                ? $"Невірний пароль. Залишилось спроб: {remaining}."
                : "Невірний пароль. Обліковий запис заблоковано.");
        }

        FailedPinAttempts = 0;
    }

    public void Unlock()
    {
        IsLocked = false;
        FailedPinAttempts = 0;
    }
}
