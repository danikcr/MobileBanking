using BankingCore.Models;

namespace BankingCore.Interfaces;

/// <summary>
/// Інтерфейс для довготривалого збереження та завантаження даних банку.
/// </summary>
public interface IDataStorage
{
    string StoragePath { get; }

    List<User> LoadUsers();
    void SaveUsers(IEnumerable<User> users);
}
