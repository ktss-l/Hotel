using Hotel.Core.Data.Interfaces;
using Hotel.Core.Logging;

namespace Hotel.Core.Events;

/// <summary>Власний делегат: обробник простого текстового повідомлення.</summary>
public delegate void MyHandler(string message);

/// <summary>
/// Видавець подій (ЛР 5). Має дві події: з власним делегатом (OnNotify) та стандартну EventHandler&lt;T&gt; (DataReceived).
/// Кожен обробник викликається окремо в try/catch, тому виняток в одному підписнику не зупиняє решту.
/// </summary>
public class Publisher
{
    private readonly ILogService _log;

    public Publisher(ILogService? log = null)
    {
        _log = log ?? new NullLogger();
    }

    public event MyHandler? OnNotify;

    public event EventHandler<DataEventArgs>? DataReceived;

    /// <summary>Сповіщає всіх підписників OnNotify. Повертає кількість обробників, які завершилися помилкою.</summary>
    public int Notify(string message)
    {
        MyHandler? handlers = OnNotify; // копія в локальну змінну: безпечно, навіть якщо хтось відпишеться під час виклику
        if (handlers == null)
            return 0;

        int failed = 0;
        foreach (MyHandler handler in handlers.GetInvocationList().Cast<MyHandler>())
        {
            try
            {
                handler(message);
            }
            catch (Exception ex)
            {
                failed++;
                _log.Error($"Обробник OnNotify ({handler.Method.DeclaringType?.Name}.{handler.Method.Name}) викинув виняток.", ex);
            }
        }

        return failed;
    }

    /// <summary>Передає дані підписникам DataReceived. Повертає кількість обробників, які завершилися помилкою.</summary>
    public int RaiseData(string data)
    {
        EventHandler<DataEventArgs>? handlers = DataReceived;
        if (handlers == null)
            return 0;

        var args = new DataEventArgs(data);
        int failed = 0;
        foreach (EventHandler<DataEventArgs> handler in handlers.GetInvocationList().Cast<EventHandler<DataEventArgs>>())
        {
            try
            {
                handler(this, args);
            }
            catch (Exception ex)
            {
                failed++;
                _log.Error($"Обробник DataReceived ({handler.Method.DeclaringType?.Name}.{handler.Method.Name}) викинув виняток.", ex);
            }
        }

        return failed;
    }
}
