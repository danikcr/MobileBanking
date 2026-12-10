using BankingCore.Exceptions;
using BankingCore.Interfaces;
using BankingCore.Models;

namespace BankingCore.Tests.Fakes;

/// <summary>
/// Підставне сховище даних у пам'яті (Fake) для ізольованого тестування без запису на диск.
/// </summary>
public class FakeDataStorage : IDataStorage
{
    public string StoragePath => "in-memory://bank_data.json";
    public List<User> StoredUsers { get; private set; } = new();
    public bool SimulateCorruptedFile { get; set; }

    public List<User> LoadUsers()
    {
        if (SimulateCorruptedFile)
        {
            throw new DataStorageException(StoragePath, "Симуляція пошкодженого JSON-файлу.");
        }

        return new List<User>(StoredUsers);
    }

    public void SaveUsers(IEnumerable<User> users)
    {
        StoredUsers = users.ToList();
    }
}
