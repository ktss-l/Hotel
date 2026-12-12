using Hotel.Core.Data.Managers;
using Hotel.Core.Data.Models;
using Hotel.Core.Data.Repositories;
using Hotel.Core.Logging;
using Xunit;

namespace Hotel.Tests;

public class BookingManagerTests
{
    private sealed class Context
    {
        public InMemoryRepository<AccommodationUnit> Units { get; } = new();
        public InMemoryRepository<Booking> Bookings { get; } = new();
        public BookingManager Manager { get; }
        public AccommodationUnit Unit { get; } = new Room { Number = "101", Capacity = 2, BasePricePerNight = 1000m };

        public Context()
        {
            Units.Add(Unit);
            Manager = new BookingManager(Bookings, Units, new NullLogger());
        }
    }

    private static DateTime In(int days) => DateTime.Today.AddDays(days);

    [Fact]
    public void Book_ValidData_CalculatesPriceAndStoresGuestContact()
    {
        var c = new Context();

        Booking booking = c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(5), In(8));

        Assert.Equal(3000m, booking.TotalPrice);
        Assert.Equal(3, booking.Nights);
        Assert.Equal("Іван Петренко", booking.GuestName);
        Assert.Equal("+380501112233", booking.GuestPhone);
        Assert.Equal(BookingStatus.Confirmed, booking.Status);
    }

    [Fact]
    public void Book_InvalidPhone_Throws()
    {
        var c = new Context();

        Assert.Throws<BookingValidationException>(() =>
            c.Manager.Book(c.Unit.Id, "Іван Петренко", "123", 1, In(5), In(6)));
    }

    [Fact]
    public void Book_OverlappingDates_Throws()
    {
        var c = new Context();
        c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(5), In(8));

        Assert.Throws<BookingValidationException>(() =>
            c.Manager.Book(c.Unit.Id, "Марія Коваль", "+380671234567", 1, In(6), In(9)));
    }

    [Fact]
    public void Book_BackToBackDates_IsAllowed()
    {
        var c = new Context();
        c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(5), In(8));

        Booking second = c.Manager.Book(c.Unit.Id, "Марія Коваль", "+380671234567", 1, In(8), In(10));

        Assert.Equal(2, second.Nights);
    }

    [Fact]
    public void Book_TooManyGuests_Throws()
    {
        var c = new Context();

        Assert.Throws<BookingValidationException>(() =>
            c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 5, In(5), In(7)));
    }

    [Fact]
    public void Book_PastDate_Throws()
    {
        var c = new Context();

        Assert.Throws<BookingValidationException>(() =>
            c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 1, In(-2), In(1)));
    }

    [Fact]
    public void Book_UnitOutOfService_Throws()
    {
        var c = new Context();
        c.Unit.IsOutOfService = true;

        Assert.Throws<BookingValidationException>(() =>
            c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 1, In(5), In(7)));
    }

    [Fact]
    public void Cancel_KeepsRecordAsCancelled_AndFreesDates()
    {
        var c = new Context();
        Booking booking = c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(5), In(7));

        c.Manager.Cancel(booking.Id);

        Assert.Equal(BookingStatus.Cancelled, c.Manager.GetById(booking.Id)!.Status);
        Assert.Single(c.Manager.GetAll());
        // Ті самі дати знову вільні.
        c.Manager.Book(c.Unit.Id, "Марія Коваль", "+380671234567", 1, In(5), In(7));
    }

    [Fact]
    public void Cancel_AlreadyCancelled_Throws()
    {
        var c = new Context();
        Booking booking = c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(5), In(7));
        c.Manager.Cancel(booking.Id);

        Assert.Throws<BookingValidationException>(() => c.Manager.Cancel(booking.Id));
    }

    [Fact]
    public void CheckIn_OnArrivalDay_ThenCheckOut_Works()
    {
        var c = new Context();
        Booking booking = c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(0), In(2));

        c.Manager.CheckIn(booking.Id);
        Assert.Equal(BookingStatus.CheckedIn, booking.Status);

        c.Manager.CheckOut(booking.Id);
        Assert.Equal(BookingStatus.CheckedOut, booking.Status);
    }

    [Fact]
    public void CheckIn_BeforeArrivalDay_Throws()
    {
        var c = new Context();
        Booking booking = c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(3), In(5));

        Assert.Throws<BookingValidationException>(() => c.Manager.CheckIn(booking.Id));
    }

    [Fact]
    public void CheckOut_WithoutCheckIn_Throws()
    {
        var c = new Context();
        Booking booking = c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(0), In(2));

        Assert.Throws<BookingValidationException>(() => c.Manager.CheckOut(booking.Id));
    }

    [Fact]
    public void Cancel_CheckedInBooking_Throws()
    {
        var c = new Context();
        Booking booking = c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(0), In(2));
        c.Manager.CheckIn(booking.Id);

        Assert.Throws<BookingValidationException>(() => c.Manager.Cancel(booking.Id));
    }

    [Fact]
    public void Reschedule_RecalculatesPrice()
    {
        var c = new Context();
        Booking booking = c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(5), In(7));

        c.Manager.Reschedule(booking.Id, In(5), In(9));

        Assert.Equal(4000m, booking.TotalPrice);
        Assert.Equal(In(9), booking.CheckOut);
    }

    [Fact]
    public void Reschedule_IntoOccupiedDates_Throws_ButOwnDatesAreIgnored()
    {
        var c = new Context();
        Booking first = c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(5), In(7));
        c.Manager.Book(c.Unit.Id, "Марія Коваль", "+380671234567", 1, In(10), In(12));

        // Продовження в межах власних дат — ок, у чужі дати — помилка.
        c.Manager.Reschedule(first.Id, In(5), In(8));
        Assert.Throws<BookingValidationException>(() => c.Manager.Reschedule(first.Id, In(5), In(11)));
    }

    [Fact]
    public void Reschedule_CheckedInGuest_CanOnlyChangeCheckOut()
    {
        var c = new Context();
        Booking booking = c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(0), In(2));
        c.Manager.CheckIn(booking.Id);

        Assert.Throws<BookingValidationException>(() => c.Manager.Reschedule(booking.Id, In(1), In(3)));
        c.Manager.Reschedule(booking.Id, In(0), In(4));
        Assert.Equal(4, booking.Nights);
    }

    [Fact]
    public void FindAvailableUnits_SkipsBusySmallAndOutOfServiceUnits()
    {
        var c = new Context();
        var big = new Room { Number = "102", Capacity = 4, BasePricePerNight = 1500m };
        var broken = new Room { Number = "103", Capacity = 4, BasePricePerNight = 1500m, IsOutOfService = true };
        c.Units.Add(big);
        c.Units.Add(broken);
        c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 2, In(5), In(8));

        var forTwo = c.Manager.FindAvailableUnits(In(6), In(7), 2);
        var forThree = c.Manager.FindAvailableUnits(In(6), In(7), 3);

        Assert.Equal(new[] { "102" }, forTwo.Select(u => u.Number).ToArray());
        Assert.Equal(new[] { "102" }, forThree.Select(u => u.Number).ToArray());
        Assert.Contains(c.Unit, c.Manager.FindAvailableUnits(In(8), In(9), 2));
    }

    [Fact]
    public void Search_FiltersByTextAndStatus()
    {
        var c = new Context();
        Booking a = c.Manager.Book(c.Unit.Id, "Іван Петренко", "+380501112233", 1, In(5), In(6));
        c.Manager.Book(c.Unit.Id, "Марія Коваль", "+380671234567", 1, In(7), In(8));
        c.Manager.Cancel(a.Id);

        Assert.Single(c.Manager.Search("марі", null));
        Assert.Single(c.Manager.Search(null, BookingStatus.Cancelled));
        Assert.Equal(2, c.Manager.Search("101", null).Count);
    }
}
