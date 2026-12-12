using Hotel.Core.Data.Managers;
using Hotel.Core.Data.Models;
using Hotel.Core.Data.Repositories;
using Xunit;

namespace Hotel.Tests;

public class ManagerReportsTests
{
    private static DateTime In(int days) => DateTime.Today.AddDays(days);

    private sealed class Context
    {
        public InMemoryRepository<AccommodationUnit> Units { get; } = new();
        public InMemoryRepository<Booking> Bookings { get; } = new();
        public SpyLogService Log { get; } = new();
        public BookingManager Manager { get; }
        public Room Room { get; } = new("101", 1, 2, 1000m);
        public Suite Suite { get; } = new("301", 3, 2, 2000m);

        public Context()
        {
            Units.Add(Room);
            Units.Add(Suite);
            Manager = new BookingManager(Bookings, Units, Log);
        }
    }

    [Fact]
    public void GetRevenueByUnitType_GroupsAndSums_SkippingCancelled()
    {
        var c = new Context();
        c.Manager.Book(c.Room.Id, "Іван Петренко", "+380501112233", 2, In(1), In(3));    // 2 ночі × 1000 = 2000
        c.Manager.Book(c.Suite.Id, "Олена Коваль", "+380671234567", 2, In(1), In(2));    // 2000 + 500 (консьєрж) = 2500
        Booking cancelled = c.Manager.Book(c.Room.Id, "Марко Бойко", "+380931234567", 1, In(5), In(6));
        c.Manager.Cancel(cancelled.Id);

        IReadOnlyDictionary<UnitType, decimal> revenue = c.Manager.GetRevenueByUnitType();

        Assert.Equal(2000m, revenue[UnitType.Room]);
        Assert.Equal(2500m, revenue[UnitType.Suite]);
        Assert.False(revenue.ContainsKey(UnitType.Apartment));
    }

    [Fact]
    public void GetTopGuests_GroupsByPhone_AndOrdersBySpentDescending()
    {
        var c = new Context();
        c.Manager.Book(c.Room.Id, "Іван Петренко", "+380501112233", 1, In(1), In(2));    // 1000
        c.Manager.Book(c.Room.Id, "Іван Петренко", "+380501112233", 1, In(3), In(4));    // 1000
        c.Manager.Book(c.Suite.Id, "Олена Коваль", "+380671234567", 2, In(1), In(2));    // 2500

        IReadOnlyList<GuestSummary> top = c.Manager.GetTopGuests(5);

        Assert.Equal(2, top.Count);
        Assert.Equal("Олена Коваль", top[0].GuestName);
        Assert.Equal(2500m, top[0].TotalSpent);
        Assert.Equal(2, top[1].BookingsCount);
        Assert.Equal(2, top[1].TotalNights);
        Assert.Equal(2000m, top[1].TotalSpent);
        Assert.Single(c.Manager.GetTopGuests(1));
    }

    [Fact]
    public void GetTopGuests_NonPositiveCount_ReturnsEmpty()
    {
        var c = new Context();

        Assert.Empty(c.Manager.GetTopGuests(0));
    }

    [Fact]
    public void Book_WritesInfoToLog()
    {
        var c = new Context();

        c.Manager.Book(c.Room.Id, "Іван Петренко", "+380501112233", 1, In(1), In(2));

        Assert.Contains(c.Log.Infos, m => m.Contains("Нове бронювання"));
    }

    [Fact]
    public void UnitManager_GetSortedAndFilter_UseLambdas()
    {
        var spy = new SpyLogService();
        var manager = new UnitManager(new InMemoryRepository<AccommodationUnit>(), new InMemoryRepository<Booking>(), spy);
        manager.Add(new UnitDraft { Type = UnitType.Room, Number = "101", Capacity = 2, BasePricePerNight = 900m });
        manager.Add(new UnitDraft { Type = UnitType.Room, Number = "102", Capacity = 3, BasePricePerNight = 500m });
        manager.Add(new UnitDraft { Type = UnitType.Suite, Number = "301", Capacity = 2, BasePricePerNight = 2500m });

        Assert.Equal("102", manager.GetSorted(u => u.BasePricePerNight).First().Number);
        Assert.Equal("301", manager.GetSorted(u => u.BasePricePerNight, descending: true).First().Number);
        Assert.Equal("102", manager.Filter(u => u.Capacity >= 3).Single().Number);
        Assert.Equal(3, spy.Infos.Count);
    }
}
