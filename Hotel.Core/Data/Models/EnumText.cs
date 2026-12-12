namespace Hotel.Core.Data.Models;

/// <summary>Українські підписи для перелічень (щоб у таблицях і списках не було англійських назв).</summary>
public static class EnumText
{
    public static string ToUa(this BookingStatus status) => status switch
    {
        BookingStatus.Confirmed => "Підтверджено",
        BookingStatus.CheckedIn => "Заселено",
        BookingStatus.CheckedOut => "Виселено",
        BookingStatus.Cancelled => "Скасовано",
        _ => status.ToString()
    };

    public static string ToUa(this UnitStatus status) => status switch
    {
        UnitStatus.Free => "Вільний",
        UnitStatus.Reserved => "Заброньований",
        UnitStatus.Occupied => "Зайнятий",
        UnitStatus.OutOfService => "Не обслуговується",
        _ => status.ToString()
    };

    public static string ToUa(this UnitType type) => type switch
    {
        UnitType.Room => "Стандарт",
        UnitType.Suite => "Люкс",
        UnitType.Apartment => "Апартаменти",
        _ => type.ToString()
    };
}
