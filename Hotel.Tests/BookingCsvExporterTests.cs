using Hotel.Core.Data.Managers;
using Hotel.Core.Data.Models;
using Xunit;

namespace Hotel.Tests;

public class BookingCsvExporterTests
{
    [Fact]
    public void Build_WritesHeaderAndEscapesSpecialCharacters()
    {
        var booking = new Booking
        {
            GuestName = "Петренко; Іван",
            GuestPhone = "+380501112233",
            UnitNumber = "101",
            Guests = 2,
            CheckIn = new DateTime(2030, 1, 10),
            CheckOut = new DateTime(2030, 1, 12),
            Notes = "каже \"тихо\""
        };

        string[] lines = BookingCsvExporter.Build(new[] { booking })
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(2, lines.Length);
        Assert.StartsWith("ПІБ гостя;Телефон;Номер;", lines[0]);
        Assert.StartsWith("\"Петренко; Іван\";+380501112233;101;2;10.01.2030;12.01.2030;2;", lines[1]);
        Assert.EndsWith("\"каже \"\"тихо\"\"\"", lines[1]);
    }
}
