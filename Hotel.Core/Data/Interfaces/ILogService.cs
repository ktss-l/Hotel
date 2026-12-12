namespace Hotel.Core.Data.Interfaces;

/// <summary>Контракт логування. Дозволяє підміняти реалізацію (файл, заглушка для тестів).</summary>
public interface ILogService
{
    string FilePath { get; }

    void Info(string message);

    void Warning(string message);

    void Error(string message, Exception? exception = null);
}
