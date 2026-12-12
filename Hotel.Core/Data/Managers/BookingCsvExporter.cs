using System.Globalization;
using System.Text;
using Hotel.Core.Data.Models;

namespace Hotel.Core.Data.Managers;

/// <summary>Перетворює список бронювань на CSV (роздільник «;», щоб файл коректно відкривався в українському Excel).</summary>
public static class BookingCsvExporter
{
    private const char Separator = ';';

    public static string Build(IEnumerable<Booking> bookings)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(Separator, "ПІБ гостя", "Телефон", "Номер", "Гостей", "Заїзд", "Виїзд", "Ночей", "Сума, грн", "Статус", "Нотатки"));

        foreach (Booking b in bookings)
        {
            sb.AppendLine(string.Join(Separator,
                Escape(b.GuestName),
                Escape(b.GuestPhone),
                Escape(b.UnitNumber),
                b.Guests.ToString(CultureInfo.InvariantCulture),
                b.CheckIn.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                b.CheckOut.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
                b.Nights.ToString(CultureInfo.InvariantCulture),
                b.TotalPrice.ToString("F2", CultureInfo.CurrentCulture),
                Escape(b.StatusText),
                Escape(b.Notes)));
        }

        return sb.ToString();
    }

    private static string Escape(string value)
    {
        if (value.IndexOfAny(new[] { Separator, '"', '\n', '\r' }) < 0)
            return value;

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
