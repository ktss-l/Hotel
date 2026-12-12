using Hotel.Core.Data.Interfaces;
using Hotel.Core.Data.Managers;
using Hotel.Core.Data.Models;
using Xunit;

namespace Hotel.Tests;

public class ModelConstructorTests
{
    [Fact]
    public void ParameterizedConstructor_SetsFieldsAndGeneratesId()
    {
        var suite = new Suite("301", 3, 2, 2500m, hasJacuzzi: true, description: "Вид на гори");

        Assert.NotEqual(Guid.Empty, suite.Id);
        Assert.Equal("301", suite.Number);
        Assert.Equal(3, suite.Floor);
        Assert.Equal(2, suite.Capacity);
        Assert.Equal(2500m, suite.BasePricePerNight);
        Assert.True(suite.HasJacuzzi);
        Assert.Equal("Вид на гори", suite.Description);
    }

    [Fact]
    public void ParameterlessConstructor_StillWorksForSerializers()
    {
        var room = new Room();

        Assert.NotEqual(Guid.Empty, room.Id);
        Assert.NotEqual(room.Id, new Room().Id);
    }

    [Fact]
    public void Constructor_InvalidData_ThrowsValidationException()
    {
        Assert.Throws<UnitValidationException>(() => new Room("101", 1, 0, 500m));
        Assert.Throws<UnitValidationException>(() => new Apartment("", 1, 2, 500m));
        Assert.Throws<UnitValidationException>(() => new Suite("301", 1, 2, -5m));
    }

    [Fact]
    public void AllDescendants_ImplementIBookable_AndPriceDiffers()
    {
        IBookable[] bookables =
        {
            new Room("1", 1, 2, 1000m),
            new Suite("2", 1, 2, 1000m),
            new Apartment("3", 1, 2, 1000m)
        };

        decimal[] prices = bookables.Select(b => b.CalculatePrice(2)).ToArray();

        Assert.Equal(prices.Length, prices.Distinct().Count());
    }
}
