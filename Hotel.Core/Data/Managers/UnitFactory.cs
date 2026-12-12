using Hotel.Core.Data.Models;

namespace Hotel.Core.Data.Managers;

/// <summary>Фабрика: за чернеткою створює потрібний клас-нащадок. Перевірка даних відбувається в сеттерах моделей.</summary>
public static class UnitFactory
{
    public static AccommodationUnit Create(UnitDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        AccommodationUnit unit = draft.Type switch
        {
            UnitType.Room => new Room { HasBalcony = draft.ExtraOption },
            UnitType.Suite => new Suite { HasJacuzzi = draft.ExtraOption },
            UnitType.Apartment => new Apartment { HasKitchen = draft.ExtraOption },
            _ => throw new UnitValidationException("Невідомий тип помешкання.")
        };

        unit.Number = draft.Number;
        unit.Floor = draft.Floor;
        unit.Capacity = draft.Capacity;
        unit.BasePricePerNight = draft.BasePricePerNight;
        unit.Description = (draft.Description ?? string.Empty).Trim();
        unit.IsOutOfService = draft.IsOutOfService;
        return unit;
    }

    /// <summary>Тип помешкання за реальним класом об'єкта.</summary>
    public static UnitType GetUnitType(AccommodationUnit unit) => unit switch
    {
        Room => UnitType.Room,
        Suite => UnitType.Suite,
        Apartment => UnitType.Apartment,
        _ => throw new UnitValidationException("Невідомий тип помешкання.")
    };

    /// <summary>Зворотне перетворення: готує чернетку з існуючого помешкання (для форми редагування).</summary>
    public static UnitDraft ToDraft(AccommodationUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);

        return new UnitDraft
        {
            Type = GetUnitType(unit),
            Number = unit.Number,
            Floor = unit.Floor,
            Capacity = unit.Capacity,
            BasePricePerNight = unit.BasePricePerNight,
            Description = unit.Description,
            IsOutOfService = unit.IsOutOfService,
            ExtraOption = unit switch
            {
                Room r => r.HasBalcony,
                Suite s => s.HasJacuzzi,
                Apartment a => a.HasKitchen,
                _ => false
            }
        };
    }
}
