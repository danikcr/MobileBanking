using BankingCore.Exceptions;
using BankingCore.Interfaces;
using BankingCore.Models;
using BankingCore.Services;
using BankingCore.Tests.Fakes;
using Xunit;

namespace BankingCore.Tests;

public class BankServiceTests
{
    private static (BankService Service, FakeDataStorage Storage, FakeLogger Logger) CreateTestContext()
    {
        var storage = new FakeDataStorage();
        var logger = new FakeLogger();
        var service = new BankService(storage, logger);
        return (service, storage, logger);
    }

    [Fact]
    public void Deposit_ValidAmount_IncreasesBalanceAndLogsInfo()
    {
        // Arrange
        var (service, _, logger) = CreateTestContext();
        var user = service.Login("+380991234567", "1234");
        var debit = user.Accounts.OfType<DebitAccount>().First();
        var initialBalance = debit.Balance;

        // Act
        service.Deposit(debit, 500m, "Поповнення готівкою");

        // Assert
        Assert.Equal(initialBalance + 500m, debit.Balance);
        Assert.Contains(logger.Entries, e => e.Level == "INFO" && e.Message.Contains("Поповнення"));
    }

    [Fact]
    public void Deposit_ZeroAmount_ThrowsInvalidOperationAmountException()
    {
        // Arrange
        var (service, _, _) = CreateTestContext();
        var user = service.Login("+380991234567", "1234");
        var debit = user.Accounts.First();

        // Act & Assert
        Assert.Throws<InvalidOperationAmountException>(() => service.Deposit(debit, 0m));
    }

    [Fact]
    public void Withdraw_NegativeAmount_ThrowsInvalidOperationAmountException()
    {
        // Arrange
        var (service, _, _) = CreateTestContext();
        var user = service.Login("+380991234567", "1234");
        var debit = user.Accounts.First();

        // Act & Assert
        Assert.Throws<InvalidOperationAmountException>(() => service.Withdraw(debit, -100m));
    }

    [Fact]
    public void Withdraw_ExceedingDebitBalance_ThrowsInsufficientFundsException()
    {
        // Arrange
        var (service, _, _) = CreateTestContext();
        var user = service.Login("+380991234567", "1234");
        var debit = user.Accounts.OfType<DebitAccount>().First();

        // Act & Assert
        Assert.Throws<InsufficientFundsException>(() => service.Withdraw(debit, 999999m));
    }

    [Fact]
    public void CalculateFee_PolymorphicAccounts_ReturnsAccountSpecificFees()
    {
        // Arrange
        var (service, _, _) = CreateTestContext();
        var user = service.Login("+380991234567", "1234");
        BankAccount debit = user.Accounts.OfType<DebitAccount>().First();
        BankAccount credit = user.Accounts.OfType<CreditAccount>().First();
        BankAccount savings = user.Accounts.OfType<SavingsAccount>().First();
        BankAccount currency = user.Accounts.OfType<CurrencyAccount>().First();

        // Act
        var debitFee = debit.CalculateFee(1000m);
        var creditFee = credit.CalculateFee(3000m);
        var savingsFee = savings.CalculateFee(11600m);
        var currencyFee = currency.CalculateFee(100m);

        // Assert
        Assert.Equal(0m, debitFee);
        Assert.Equal(10m, creditFee);
        Assert.Equal(348m, savingsFee);
        Assert.Equal(0.50m, currencyFee);
    }

    [Fact]
    public void PayPurchase_DebitAccount_CreditsCashback()
    {
        // Arrange
        var (service, _, _) = CreateTestContext();
        var user = service.Login("+380991234567", "1234");
        var debit = user.Accounts.OfType<DebitAccount>().First();
        var startBalance = debit.Balance;

        // Act
        var cashback = debit.PayPurchase(1000m, "Супермаркет");

        // Assert
        Assert.Equal(15m, cashback);
        Assert.Equal(startBalance - 1000m + 15m, debit.Balance);
    }

    [Fact]
    public void Transfer_CrossCurrencyUahToUsd_ConvertsCorrectly()
    {
        // Arrange
        var (service, _, _) = CreateTestContext();
        var user = service.Login("+380991234567", "1234");
        var debit = user.Accounts.OfType<DebitAccount>().First();
        var usd = user.Accounts.OfType<CurrencyAccount>().First();
        var usdBefore = usd.Balance;

        // Act
        var (fee, credited) = service.Transfer(debit, usd.AccountNumber, 415m, "Обмін валют");

        // Assert
        Assert.Equal(0m, fee);
        Assert.Equal(10m, credited);
        Assert.Equal(usdBefore + 10m, usd.Balance);
    }

    [Fact]
    public void ApplyInterestToUserSavings_CreditsSavingsViaInterface()
    {
        // Arrange
        var (service, _, _) = CreateTestContext();
        var user = service.Login("+380991234567", "1234");
        var savings = user.Accounts.OfType<SavingsAccount>().First();
        var before = savings.Balance;

        // Act
        var added = service.ApplyInterestToUserSavings(user);

        // Assert
        Assert.True(added > 0);
        Assert.Equal(before + added, savings.Balance);
    }

    [Fact]
    public void Login_ThreeWrongPasswords_LocksProfile()
    {
        // Arrange
        var (service, _, _) = CreateTestContext();
        var secondUser = service.Users[1];

        // Act & Assert
        Assert.Throws<BankingException>(() => service.Login(secondUser.PhoneNumber, "wrong1"));
        Assert.Throws<BankingException>(() => service.Login(secondUser.PhoneNumber, "wrong2"));
        Assert.Throws<BankingException>(() => service.Login(secondUser.PhoneNumber, "wrong3"));
        Assert.Throws<AccountBlockedException>(() => service.Login(secondUser.PhoneNumber, "4321"));
    }

    [Fact]
    public void CloseAccount_LastAccountOrNegativeDebt_ThrowsBankingException()
    {
        // Arrange
        var (service, _, _) = CreateTestContext();
        var user = service.RegisterUser("Тест Видалення", "+48501234567", "pass123");
        var extraCredit = service.OpenAccount(user, "Credit", "Тимчасова кредитка", 0m);
        service.Withdraw(extraCredit, 100m, "Борг");

        // Act & Assert
        Assert.Throws<BankingException>(() => service.CloseAccount(user, extraCredit));

        service.Deposit(extraCredit, 102m, "Погашення");
        service.CloseAccount(user, extraCredit);
        Assert.Single(user.Accounts);

        Assert.Throws<BankingException>(() => service.CloseAccount(user, user.Accounts[0]));
    }

    [Fact]
    public void JsonDataStorage_SaveAndReload_PreservesPolymorphicAccounts()
    {
        // Arrange
        var tempDir = Path.Combine(Path.GetTempPath(), $"PolyBankTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var jsonPath = Path.Combine(tempDir, "bank_data.json");
            var logPath = Path.Combine(tempDir, "Logger.txt");
            var service = new BankService(new JsonDataStorage(jsonPath), new FileLogger(logPath));
            var user = service.Login("+380991234567", "1234");
            var usd = user.Accounts.OfType<CurrencyAccount>().First();
            service.Deposit(usd, 50m);

            // Act
            var reloaded = new BankService(new JsonDataStorage(jsonPath), new FileLogger(logPath));
            var reloadedUser = reloaded.Login("+380991234567", "1234");

            // Assert
            Assert.Equal(usd.Balance, reloadedUser.Accounts.OfType<CurrencyAccount>().First().Balance);
            Assert.True(File.Exists(logPath));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public void BankService_CorruptedStorage_RecoversGracefullyAndLogsError()
    {
        // Arrange
        var fakeStorage = new FakeDataStorage { SimulateCorruptedFile = true };
        var fakeLogger = new FakeLogger();

        // Act
        var service = new BankService(fakeStorage, fakeLogger);

        // Assert
        Assert.NotNull(service.LastLoadWarning);
        Assert.NotEmpty(service.Users);
        Assert.Contains(fakeLogger.Entries, e => e.Level == "ERROR");
    }
}
