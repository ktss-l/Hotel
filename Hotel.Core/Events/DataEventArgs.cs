namespace Hotel.Core.Events;

/// <summary>Дані, які видавець передає підписникам разом із подією DataReceived.</summary>
public class DataEventArgs : EventArgs
{
    public DataEventArgs(string data)
    {
        Data = data;
        Timestamp = DateTime.Now;
    }

    public string Data { get; }

    public DateTime Timestamp { get; }
}
