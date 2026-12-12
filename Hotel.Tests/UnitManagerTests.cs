using Hotel.Core.Data.Managers;
using Hotel.Core.Data.Models;
using Hotel.Core.Data.Repositories;
using Hotel.Core.Logging;
using Xunit;

namespace Hotel.Tests;

public class UnitManagerTests
{
    private static (UnitManager manager, InMemoryRepository<Booking> bookings) Create()
    {
        var bookings = new InMemoryRepository<Booking>();
        return (new UnitManager(new InMemoryRepository<AccommodationUnit>(), bookings, new NullLogger()), bookings);
    }

    private static UnitDraft RoomDraft(string number = "101") =>
        new() { Type = UnitType.Room, Number = number, Capacity = 2, BasePricePerNight = 900m };

    [Fact]
    public void Add_Suite_CreatesSuiteInstance()
    {
        (UnitManager manager, _) = Create();

        AccommodationUnit unit = manager.Add(new UnitDraft
        {
            Type = UnitType.Suite, Number = "301", Capacity = 2, BasePricePerNight = 2500m, ExtraOption = true
        });

        Assert.IsType<Suite>(unit);
        Assert.True(((Suite)unit).HasJacuzzi);
    }

    [Fact]
    public void Add_DuplicateNumber_Throws()
    {
        (UnitManager manager, _) = Create();

        manager.Add(RoomDraft());

        Assert.Throws<UnitValidationException>(() => manager.Add(RoomDraft()));
    }

    [Fact]
    public void Add_EmptyNumber_Throws()
    {
        (UnitManager manager, _) = Create();

        Assert.Throws<UnitValidationException>(() => manager.Add(RoomDraft(" ")));
    }

    [Fact]
    public void SeedIfEmpty_AddsSamples_OnlyOnce()
    {
        (UnitManager manager, _) = Create();

        manager.SeedIfEmpty();
        int first = manager.GetAll().Count;
        manager.SeedIfEmpty();

        Assert.True(first > 0);
        Assert.Equal(first, manager.GetAll().Count);
    }

    [Fact]
    public void Update_ChangesTypeButKeepsId()
    {
        (UnitManager manager, _) = Create();
        AccommodationUnit original = manager.Add(RoomDraft());

        UnitDraft draft = UnitFactory.ToDraft(original);
        draft.Type = UnitType.Suite;
        draft.BasePricePerNight = 2000m;
        AccommodationUnit updated = manager.Update(original.Id, draft);

        Assert.IsType<Suite>(updated);
        Assert.Equal(original.Id, updated.Id);
        Assert.Single(manager.GetAll());
    }

    [Fact]
    public void Update_NumberTakenByAnotherUnit_Throws()
    {
        (UnitManager manager, _) = Create();
        manager.Add(RoomDraft("101"));
        AccommodationUnit second = manager.Add(RoomDraft("102"));

        UnitDraft draft = UnitFactory.ToDraft(second);
        draft.Number = "101";

        Assert.Throws<UnitValidationException>(() => manager.Update(second.Id, draft));
    }

    [Fact]
    public void Update_Number_SyncsBookingSnapshot()
    {
        (UnitManager manager, InMemoryRepository<Booking> bookings) = Create();
        AccommodationUnit unit = manager.Add(RoomDraft("101"));
        bookings.Add(new Booking
        {
            UnitId = unit.Id, UnitNumber = "101", CheckIn = DateTime.Today.AddDays(-9), CheckOut = DateTime.Today.AddDays(-7),
            Status = BookingStatus.CheckedOut
        });

        UnitDraft draft = UnitFactory.ToDraft(unit);
        draft.Number = "105";
        manager.Update(unit.Id, draft);

        Assert.Equal("105", bookings.GetAll()[0].UnitNumber);
    }

    [Fact]
    public void Remove_UnitWithUpcomingBooking_Throws()
    {
        (UnitManager manager, InMemoryRepository<Booking> bookings) = Create();
        AccommodationUnit unit = manager.Add(RoomDraft());
        bookings.Add(new Booking { UnitId = unit.Id, CheckIn = DateTime.Today.AddDays(3), CheckOut = DateTime.Today.AddDays(5) });

        Assert.Throws<UnitValidationException>(() => manager.Remove(unit.Id));
    }

    [Fact]
    public void Remove_UnitWithOnlyCancelledBooking_Works()
    {
        (UnitManager manager, InMemoryRepository<Booking> bookings) = Create();
        AccommodationUnit unit = manager.Add(RoomDraft());
        bookings.Add(new Booking
        {
            UnitId = unit.Id, CheckIn = DateTime.Today.AddDays(3), CheckOut = DateTime.Today.AddDays(5),
            Status = BookingStatus.Cancelled
        });

        Assert.True(manager.Remove(unit.Id));
    }

    [Fact]
    public void Update_OutOfService_BlockedWhileBookingsExist()
    {
        (UnitManager manager, InMemoryRepository<Booking> bookings) = Create();
        AccommodationUnit unit = manager.Add(RoomDraft());
        bookings.Add(new Booking { UnitId = unit.Id, Guests = 1, CheckIn = DateTime.Today.AddDays(3), CheckOut = DateTime.Today.AddDays(5) });

        UnitDraft draft = UnitFactory.ToDraft(unit);
        draft.IsOutOfService = true;

        Assert.Throws<UnitValidationException>(() => manager.Update(unit.Id, draft));
    }

    [Fact]
    public void GetOverview_ReportsStatusAndFilters()
    {
        (UnitManager manager, InMemoryRepository<Booking> bookings) = Create();
        AccommodationUnit room = manager.Add(RoomDraft("101"));
        manager.Add(new UnitDraft { Type = UnitType.Suite, Number = "301", Capacity = 2, BasePricePerNight = 2500m });
        bookings.Add(new Booking
        {
            UnitId = room.Id, Guests = 1, CheckIn = DateTime.Today, CheckOut = DateTime.Today.AddDays(2),
            Status = BookingStatus.CheckedIn
        });

        var all = manager.GetOverview(null, null, DateTime.Today);
        var suites = manager.GetOverview(null, UnitType.Suite, DateTime.Today);
        var search = manager.GetOverview("101", null, DateTime.Today);

        Assert.Equal(2, all.Count);
        Assert.Equal(UnitStatus.Occupied, all.First(o => o.Unit.Number == "101").Status);
        Assert.Equal(UnitStatus.Free, all.First(o => o.Unit.Number == "301").Status);
        Assert.Single(suites);
        Assert.Single(search);
    }
}
