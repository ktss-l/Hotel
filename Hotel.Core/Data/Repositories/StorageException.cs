namespace Hotel.Core.Data.Repositories;

/// <summary>Власний виняток: помилка читання або запису файлу.</summary>
public class StorageException : Exception
{
    public StorageException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}
