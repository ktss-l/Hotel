using System.Text.Json.Serialization;
using System.Xml.Serialization;
using Hotel.Core.Data.Interfaces;

namespace Hotel.Core.Data.Models;

/// <summary>Люкс. Фіксована плата за консьєрж-сервіс 500 грн, джакузі — 300 грн/ніч.</summary>
public class Suite : AccommodationUnit, IBookable
{
    private const decimal ConciergeFee = 500m;
    private const decimal JacuzziFeePerNight = 300m;

    public bool HasJacuzzi { get; set; }

    public Suite()
    {
    }

    public Suite(string number, int floor, int capacity, decimal basePricePerNight, bool hasJacuzzi = false, string description = "")
        : base(number, floor, capacity, basePricePerNight, description)
    {
        HasJacuzzi = hasJacuzzi;
    }

    [JsonIgnore]
    [XmlIgnore]
    public override string CategoryName => "Люкс";

    public override decimal CalculatePrice(int nights)
    {
        EnsureNights(nights);

        decimal total = BasePricePerNight * nights + ConciergeFee;
        if (HasJacuzzi)
            total += JacuzziFeePerNight * nights;

        return Math.Round(total, 2);
    }

    public override string GetDisplayInfo() =>
        base.GetDisplayInfo() + (HasJacuzzi ? ", з джакузі" : string.Empty) + ", консьєрж-сервіс";
}
