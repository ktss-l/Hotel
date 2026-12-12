using Hotel.Core.Data.Models;

namespace Hotel.Core.Data.Managers;

/// <summary>Визначає стан помешкання на певний день за списком бронювань.</summary>
public static class UnitStatusCalculator
{
    public static UnitStatus Get(AccommodationUnit unit, IEnumerable<Booking> bookings, DateTime day)
    {
        if (unit.IsOutOfService)
            return UnitStatus.OutOfService;

        day = day.Date;
        List<Booking> mine = bookings.Where(b => b.UnitId == unit.Id && b.IsActive).ToList();

        if (mine.Any(b => b.Status == BookingStatus.CheckedIn))
            return UnitStatus.Occupied;

        if (mine.Any(b => b.CheckIn.Date <= day && day < b.CheckOut.Date))
            return UnitStatus.Reserved;

        return UnitStatus.Free;
    }
}
