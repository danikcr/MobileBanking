# PolyBank — Мобільний банкінг (ООП та Технології .NET)

Настільний застосунок мобільного банкінгу, розроблений на **C# (.NET 10)** та **WPF** з використанням патерну **MVVM**, контейнера залежностей **Microsoft.Extensions.DependencyInjection**, поліморфної серіалізації **JSON**, 4-рівневого журналювання та модульного тестування **xUnit**.

## Структура рішення (`MobileBanking.sln`)

* **`BankingCore`** — бібліотека класів предметної області:
  * інтерфейси `ITransactable`, `IInterestBearing`, `ILogger`, `IDataStorage`;
  * абстрактний базовий клас `BankAccount` та 4 класи-нащадки: `DebitAccount`, `CreditAccount`, `SavingsAccount`, `CurrencyAccount`;
  * моделі `User`, `Transaction` та фасад бізнес-логіки `BankService`;
  * ієрархія власних винятків на базі `BankingException`;
  * сховище даних `JsonDataStorage` та файловий логер `FileLogger`.
* **`MobileBanking.WPF`** — графічний інтерфейс користувача на WPF (MVVM, DI-контейнер у `App.xaml.cs`, вибір коду країни, PIN-код карток, іконка в системному треї `NotifyIcon`).
* **`BankingCore.Tests`** — проєкт автоматизованого модульного тестування на базі **xUnit** із підставними об'єктами `FakeDataStorage` та `FakeLogger`.

## Збірка та запуск

```bash
# Збірка всього рішення
dotnet build MobileBanking.sln

# Запуск модульних тестів xUnit
dotnet test BankingCore.Tests/BankingCore.Tests.csproj

# Запуск WPF-застосунку
dotnet run --project MobileBanking.WPF/MobileBanking.WPF.csproj
```

## Автор
Криштанович Данило Володимирович, студент ІІІ курсу групи 531 (спеціальність 121 «Інженерія програмного забезпечення»).
