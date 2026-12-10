using System.Text.Encodings.Web;
using System.Text.Json;
using BankingCore.Exceptions;
using BankingCore.Interfaces;
using BankingCore.Models;

namespace BankingCore.Services;

/// <summary>
/// Сервіс збереження та завантаження даних клієнтів і рахунків у форматі JSON.
/// </summary>
public class JsonDataStorage : IDataStorage
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string StoragePath { get; }

    public JsonDataStorage() : this(null)
    {
    }

    public JsonDataStorage(string? storagePath)
    {
        StoragePath = string.IsNullOrWhiteSpace(storagePath)
            ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "bank_data.json")
            : storagePath;
    }

    public List<User> LoadUsers()
    {
        if (!File.Exists(StoragePath))
        {
            return new List<User>();
        }

        try
        {
            var json = File.ReadAllText(StoragePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<User>();
            }

            var users = JsonSerializer.Deserialize<List<User>>(json, SerializerOptions);
            return users ?? throw new DataStorageException(StoragePath, "Файл даних містить порожню або некоректну структуру.");
        }
        catch (DataStorageException)
        {
            throw;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            throw new DataStorageException(
                StoragePath,
                $"Помилка читання файлу даних «{Path.GetFileName(StoragePath)}»: файл пошкоджений або недоступний.",
                ex);
        }
    }

    public void SaveUsers(IEnumerable<User> users)
    {
        try
        {
            var directory = Path.GetDirectoryName(StoragePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(users, SerializerOptions);
            File.WriteAllText(StoragePath, json);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new DataStorageException(
                StoragePath,
                $"Не вдалося зберегти дані у файл «{Path.GetFileName(StoragePath)}».",
                ex);
        }
    }
}
