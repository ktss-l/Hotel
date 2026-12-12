namespace Hotel.Core.Data.Managers;

/// <summary>Власний виняток: некоректні дані помешкання.</summary>
public class UnitValidationException : Exception
{
    public UnitValidationException(string message) : base(message)
    {
    }
}
