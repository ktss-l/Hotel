using Hotel.Core.Data.Interfaces;

namespace Hotel.Core.Logging;

/// <summary>Логер-«заглушка», який нічого не робить. Зручний для тестів.</summary>
public class NullLogger : ILogService
{
    public string FilePath => string.Empty;

    public void Info(string message)
    {
    }

    public void Warning(string message)
    {
    }

    public void Error(string message, Exception? exception = null)
    {
    }
}
