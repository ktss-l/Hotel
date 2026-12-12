using Hotel.Core.Data.Interfaces;

namespace Hotel.Demo;

/// <summary>Логер для демонстрації: друкує повідомлення в консоль. У доменному коді Console не використовується.</summary>
public class ConsoleLog : ILogService
{
    public string FilePath => string.Empty;

    public void Info(string message) => Console.WriteLine($"  [INFO]  {message}");

    public void Warning(string message) => Console.WriteLine($"  [WARN]  {message}");

    public void Error(string message, Exception? exception = null) =>
        Console.WriteLine($"  [ERROR] {message}" + (exception == null ? string.Empty : $" → {exception.GetType().Name}: {exception.Message}"));
}
