namespace BankingCore.Exceptions;

/// <summary>
/// Виняток при помилці читання або збереження даних у файл.
/// </summary>
public class DataStorageException : BankingException
{
    public string FilePath { get; }

    public DataStorageException(string filePath, string message, Exception? innerException = null)
        : base(message, innerException!)
    {
        FilePath = filePath;
    }
}
