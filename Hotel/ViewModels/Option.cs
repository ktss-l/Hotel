namespace Hotel.ViewModels;

/// <summary>Елемент випадаючого списку: значення + підпис українською.</summary>
public sealed record Option<T>(T Value, string Label);
