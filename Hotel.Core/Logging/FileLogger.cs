using Hotel.Core.Data.Interfaces;

namespace Hotel.Core.Logging;

/// <summary>Пише повідомлення у текстовий файл журналу. Помилки самого логера ніколи не ламають застосунок.</summary>
public class FileLogger : ILogService
{
    private static readonly object Sync = new();

    public FileLogger(string path)
    {
        FilePath = path;
    }

    public string FilePath { get; }

    public void Info(string message) => Write("INFO", message);

    public void Warning(string message) => Write("WARN", message);

    public void Error(string message, Exception? exception = null)
    {
        string text = exception == null
            ? message
            : $"{message} | {exception.GetType().Name}: {exception.Message}";
        Write("ERROR", text);
    }

    private void Write(string level, string message)
    {
        string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}{Environment.NewLine}";

        try
        {
            lock (Sync)
            {
                string? folder = Path.GetDirectoryName(Path.GetFullPath(FilePath));
                if (!string.IsNullOrEmpty(folder))
                    Directory.CreateDirectory(folder);

                File.AppendAllText(FilePath, line);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Логування не повинно валити програму.
        }
    }
}
