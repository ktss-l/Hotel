using Hotel.Core.Data.Interfaces;

namespace Hotel.Tests;

/// <summary>Test double (шпигун): запам'ятовує, що саме було записано в журнал, щоб тести могли це перевірити.</summary>
public class SpyLogService : ILogService
{
    public List<string> Infos { get; } = new();

    public List<string> Warnings { get; } = new();

    public List<string> Errors { get; } = new();

    public string FilePath => string.Empty;

    public void Info(string message) => Infos.Add(message);

    public void Warning(string message) => Warnings.Add(message);

    public void Error(string message, Exception? exception = null) => Errors.Add(message);
}
