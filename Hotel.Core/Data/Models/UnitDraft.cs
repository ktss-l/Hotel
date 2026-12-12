namespace Hotel.Core.Data.Models;

/// <summary>
/// Чернетка помешкання: «сирі» дані з форми, ще не перевірені.
/// Перетворюється на справжній об'єкт у UnitFactory.
/// </summary>
public class UnitDraft
{
    public UnitType Type { get; set; } = UnitType.Room;

    public string Number { get; set; } = string.Empty;

    public int Floor { get; set; } = 1;

    public int Capacity { get; set; } = 1;

    public decimal BasePricePerNight { get; set; }

    /// <summary>Додаткова опція: балкон (Room), джакузі (Suite) або кухня (Apartment).</summary>
    public bool ExtraOption { get; set; }

    public string Description { get; set; } = string.Empty;

    public bool IsOutOfService { get; set; }
}
