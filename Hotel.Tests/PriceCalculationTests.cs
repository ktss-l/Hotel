using Hotel.Core.Data.Interfaces;
using Hotel.Core.Data.Managers;
using Hotel.Core.Data.Models;
using Xunit;

namespace Hotel.Tests;

public class PriceCalculationTests
{
    [Fact]
    public void Room_ShortStay_IsBasePriceTimesNights()
    {
        var room = new Room { Number = "1", Capacity = 2, BasePricePerNight = 1000m };
        Assert.Equal(3000m, room.CalculatePrice(3));
    }

    [Fact]
    public void Room_LongStay_GetsTenPercentDiscount()
    {
        var room = new Room { Number = "1", Capacity = 2, BasePricePerNight = 1000m };
        Assert.Equal(6300m, room.CalculatePrice(7));
    }

    [Fact]
    public void Room_WithBalcony_AddsFeePerNight()
    {
        var room = new Room { Number = "1", Capacity = 2, BasePricePerNight = 1000m, HasBalcony = true };
        Assert.Equal(2100m, room.CalculatePrice(2));
    }

    [Fact]
    public void Suite_AddsConciergeFee()
    {
        var suite = new Suite { Number = "2", Capacity = 2, BasePricePerNight = 2000m };
        Assert.Equal(4500m, suite.CalculatePrice(2));
    }

    [Fact]
    public void Apartment_AddsCleaningFee()
    {
        var apartment = new Apartment { Number = "3", Capacity = 4, BasePricePerNight = 2000m };
        Assert.Equal(4400m, apartment.CalculatePrice(2));
    }

    [Fact]
    public void Polymorphism_SameCallGivesDifferentPrices()
    {
        var units = new List<IBookable>
        {
            new Room { Number = "1", Capacity = 2, BasePricePerNight = 1000m },
            new Suite { Number = "2", Capacity = 2, BasePricePerNight = 1000m },
            new Apartment { Number = "3", Capacity = 2, BasePricePerNight = 1000m }
        };

        List<decimal> prices = units.Select(u => u.CalculatePrice(2)).ToList();

        Assert.Equal(new[] { 2000m, 2500m, 2400m }, prices);
    }

    [Fact]
    public void ZeroNights_Throws()
    {
        var room = new Room { Number = "1", Capacity = 2, BasePricePerNight = 1000m };
        Assert.Throws<BookingValidationException>(() => room.CalculatePrice(0));
    }

    [Fact]
    public void Encapsulation_InvalidCapacity_Throws()
    {
        var room = new Room();
        Assert.Throws<UnitValidationException>(() => room.Capacity = 0);
    }
}
