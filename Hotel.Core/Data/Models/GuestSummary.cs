namespace Hotel.Core.Data.Models;

/// <summary>Підсумок по гостю (за телефоном): скільки було бронювань, ночей і на яку суму.</summary>
public record GuestSummary(string GuestName, string GuestPhone, int BookingsCount, int TotalNights, decimal TotalSpent);
