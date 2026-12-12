namespace Hotel.Core.Data.Interfaces;

/// <summary>Те, що можна забронювати та для чого можна порахувати вартість проживання.</summary>
public interface IBookable
{
    bool CanAccommodate(int guests);

    decimal CalculatePrice(int nights);
}
