using System.Text;

namespace Hotel.Core.Data.Repositories;

/// <summary>Єдине місце, де застосунок працює з файлами. Усі помилки вводу-виводу перетворюються на StorageException.</summary>
public static class FileStorage
{
    /// <returns>Текст файлу або null, якщо файлу ще немає.</returns>
    public static string? Read(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Не вдалося прочитати файл «{path}».", ex);
        }
    }

    public static void Write(string path, string content, Encoding? encoding = null)
    {
        try
        {
            EnsureFolder(path);
            File.WriteAllText(path, content, encoding ?? new UTF8Encoding(false));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Не вдалося записати файл «{path}».", ex);
        }
    }

    /// <summary>Асинхронний запис. Скасування (OperationCanceledException) не перетворюється на StorageException.</summary>
    public static async Task WriteAsync(string path, string content, CancellationToken cancellationToken = default, Encoding? encoding = null)
    {
        try
        {
            EnsureFolder(path);
            await File.WriteAllTextAsync(path, content, encoding ?? new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException($"Не вдалося записати файл «{path}».", ex);
        }
    }

    private static void EnsureFolder(string path)
    {
        string? folder = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);
    }
}
