using Hotel.Core.Events;

namespace Hotel.Demo;

/// <summary>Звичайний підписник: просто виводить повідомлення.</summary>
public class SubscriberA
{
    public void HandleNotify(string message)
    {
        Console.WriteLine($"SubscriberA received (OnNotify): {message}");
    }

    public void HandleData(object? sender, DataEventArgs e)
    {
        Console.WriteLine($"SubscriberA DataReceived: \"{e.Data}\" at {e.Timestamp:HH:mm:ss}");
    }
}

/// <summary>Підписник, який завжди «ламається» (симуляція помилки в обробнику).</summary>
public class SubscriberB
{
    public void HandleNotify(string message)
    {
        throw new InvalidOperationException("SubscriberB simulated error in Notify handler");
    }

    public void HandleData(object? sender, DataEventArgs e)
    {
        throw new InvalidOperationException("SubscriberB simulated error in Data handler");
    }
}
