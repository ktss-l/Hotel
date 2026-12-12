namespace Hotel.Core.Data.Managers;

/// <summary>Власний виняток: некоректні дані бронювання.</summary>
public class BookingValidationException : Exception
{
    public BookingValidationException(string message) : base(message)
    {
    }
}
