namespace Hotel.Core.Data.Models;

/// <summary>Етап життя бронювання. Confirmed = 0, щоб старі записи без статусу читалися як «підтверджені».</summary>
public enum BookingStatus
{
    Confirmed = 0,
    CheckedIn = 1,
    CheckedOut = 2,
    Cancelled = 3
}
