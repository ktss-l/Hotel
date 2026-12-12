namespace Hotel.Core.Data.Models;

/// <summary>Приклади даних для першого запуску (коли сховище порожнє).</summary>
public static class HotelExamples
{
    public static IReadOnlyList<AccommodationUnit> GetSampleUnits() => new List<AccommodationUnit>
    {
        new Room { Number = "101", Floor = 1, Capacity = 2, BasePricePerNight = 900m, HasBalcony = false },
        new Room { Number = "102", Floor = 1, Capacity = 3, BasePricePerNight = 1200m, HasBalcony = true },
        new Suite { Number = "301", Floor = 3, Capacity = 2, BasePricePerNight = 2500m, HasJacuzzi = true },
        new Suite { Number = "302", Floor = 3, Capacity = 4, BasePricePerNight = 3200m, HasJacuzzi = false },
        new Apartment { Number = "401", Floor = 4, Capacity = 4, BasePricePerNight = 2800m, HasKitchen = true },
        new Apartment { Number = "402", Floor = 4, Capacity = 6, BasePricePerNight = 3600m, HasKitchen = true }
    };

}
