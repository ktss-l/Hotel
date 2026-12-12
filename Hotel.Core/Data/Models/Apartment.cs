using System.Text.Json.Serialization;
using System.Xml.Serialization;
using Hotel.Core.Data.Interfaces;

namespace Hotel.Core.Data.Models;

/// <summary>Апартаменти. Фіксована плата за прибирання 400 грн, кухня — 100 грн/ніч, знижка 15% від 14 ночей.</summary>
public class Apartment : AccommodationUnit, IBookable
{
    private const int LongStayNights = 14;
    private const decimal LongStayDiscount = 0.15m;
    private const decimal CleaningFee = 400m;
    private const decimal KitchenFeePerNight = 100m;

    public bool HasKitchen { get; set; }

    public Apartment()
    {
    }

    public Apartment(string number, int floor, int capacity, decimal basePricePerNight, bool hasKitchen = false, string description = "")
        : base(number, floor, capacity, basePricePerNight, description)
    {
        HasKitchen = hasKitchen;
    }

    [JsonIgnore]
    [XmlIgnore]
    public override string CategoryName => "Апартаменти";

    public override decimal CalculatePrice(int nights)
    {
        EnsureNights(nights);

        decimal total = BasePricePerNight * nights;
        if (HasKitchen)
            total += KitchenFeePerNight * nights;
        if (nights >= LongStayNights)
            total -= total * LongStayDiscount;
        total += CleaningFee;

        return Math.Round(total, 2);
    }

    public override string GetDisplayInfo() =>
        base.GetDisplayInfo() + (HasKitchen ? ", з кухнею" : string.Empty);
}
