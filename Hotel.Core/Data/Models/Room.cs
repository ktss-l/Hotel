using System.Text.Json.Serialization;
using System.Xml.Serialization;
using Hotel.Core.Data.Interfaces;

namespace Hotel.Core.Data.Models;

/// <summary>Стандартний номер. Знижка 10% при проживанні від 7 ночей, балкон — 50 грн/ніч.</summary>
public class Room : AccommodationUnit, IBookable
{
    private const int LongStayNights = 7;
    private const decimal LongStayDiscount = 0.10m;
    private const decimal BalconyFeePerNight = 50m;

    public bool HasBalcony { get; set; }

    public Room()
    {
    }

    public Room(string number, int floor, int capacity, decimal basePricePerNight, bool hasBalcony = false, string description = "")
        : base(number, floor, capacity, basePricePerNight, description)
    {
        HasBalcony = hasBalcony;
    }

    [JsonIgnore]
    [XmlIgnore]
    public override string CategoryName => "Стандарт";

    public override decimal CalculatePrice(int nights)
    {
        EnsureNights(nights);

        decimal total = BasePricePerNight * nights;
        if (nights >= LongStayNights)
            total -= total * LongStayDiscount;
        if (HasBalcony)
            total += BalconyFeePerNight * nights;

        return Math.Round(total, 2);
    }

    public override string GetDisplayInfo() =>
        base.GetDisplayInfo() + (HasBalcony ? ", з балконом" : string.Empty);
}
