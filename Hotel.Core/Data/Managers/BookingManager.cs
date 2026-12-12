using Hotel.Core.Data.Interfaces;
using Hotel.Core.Data.Models;

namespace Hotel.Core.Data.Managers;

/// <summary>
/// Бізнес-логіка бронювань. Бронювання вибирає наявне помешкання, а контактні дані гостя записує у сам запис:
/// ПІБ і телефон. Також: пошук вільних помешкань, заселення, виселення, скасування, перенесення дат.
/// </summary>
public class BookingManager
{
    private readonly IRepository<Booking> _bookings;
    private readonly IRepository<AccommodationUnit> _units;
    private readonly ILogService _log;

    public BookingManager(
        IRepository<Booking> bookings,
        IRepository<AccommodationUnit> units,
        ILogService log)
    {
        _bookings = bookings;
        _units = units;
        _log = log;
    }

    /// <summary>Усі бронювання: спершу найновіші за датою заїзду.</summary>
    public IReadOnlyList<Booking> GetAll() =>
        _bookings.GetAll().OrderByDescending(b => b.CheckIn).ThenBy(b => b.GuestName).ToList();

    public Booking? GetById(Guid id) => _bookings.GetById(id);

    public IReadOnlyList<Booking> Search(string? text, BookingStatus? status)
    {
        string query = (text ?? string.Empty).Trim();

        return GetAll()
            .Where(b => status == null || b.Status == status)
            .Where(b => query.Length == 0
                        || b.GuestName.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                        || b.GuestPhone.Contains(query, StringComparison.OrdinalIgnoreCase)
                        || b.UnitNumber.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    /// <summary>Помешкання, які вільні весь період, придатні за місткістю й не виведені з експлуатації.</summary>
    public IReadOnlyList<AccommodationUnit> FindAvailableUnits(DateTime checkIn, DateTime checkOut, int guests)
    {
        checkIn = checkIn.Date;
        checkOut = checkOut.Date;
        if (checkOut <= checkIn || guests < 1)
            return Array.Empty<AccommodationUnit>();

        List<Booking> active = _bookings.GetAll().Where(b => b.IsActive).ToList();

        return _units.GetAll()
            .Where(u => !u.IsOutOfService
                        && u.CanAccommodate(guests)
                        && !active.Any(b => b.UnitId == u.Id && b.Overlaps(checkIn, checkOut)))
            .OrderBy(u => u.Number, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public Booking Book(Guid unitId, string guestName, string guestPhone, int guests, DateTime checkIn, DateTime checkOut, string? notes = null)
    {
        AccommodationUnit unit = GetUnit(unitId);

        guestName = (guestName ?? string.Empty).Trim();
        guestPhone = (guestPhone ?? string.Empty).Trim();
        string[] nameParts = guestName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (nameParts.Length < 2 || nameParts.Any(part => part.Length < 2))
            throw new BookingValidationException("Введіть прізвище та ім’я гостя.");
        string phoneDigits = new string(guestPhone.Where(char.IsDigit).ToArray());
        if (phoneDigits.Length is < 7 or > 15)
            throw new BookingValidationException("Номер телефону має містити від 7 до 15 цифр.");

        checkIn = checkIn.Date;
        checkOut = checkOut.Date;

        ValidateDates(checkIn, checkOut, checkPast: true);
        EnsureUsable(unit, guests);
        EnsureFree(unit, checkIn, checkOut, ignoreBookingId: null);

        var booking = new Booking
        {
            UnitId = unit.Id,
            UnitNumber = unit.Number,
            GuestName = guestName,
            GuestPhone = guestPhone,
            Guests = guests,
            CheckIn = checkIn,
            CheckOut = checkOut,
            TotalPrice = CalculateTotal(unit, checkIn, checkOut),
            Notes = (notes ?? string.Empty).Trim(),
            Status = BookingStatus.Confirmed
        };

        _bookings.Add(booking);
        _log.Info($"Нове бронювання: {booking.GetDisplayInfo()}");
        return booking;
    }

    /// <summary>Дохід за типами помешкань (скасовані бронювання не враховуються). Складений LINQ: Where → GroupBy → Sum → ToDictionary.</summary>
    public IReadOnlyDictionary<UnitType, decimal> GetRevenueByUnitType()
    {
        Dictionary<Guid, UnitType> typeById = _units.GetAll().ToDictionary(u => u.Id, u => UnitFactory.GetUnitType(u));

        return _bookings.GetAll()
            .Where(b => b.Status != BookingStatus.Cancelled && typeById.ContainsKey(b.UnitId))
            .GroupBy(b => typeById[b.UnitId])
            .ToDictionary(g => g.Key, g => g.Sum(b => b.TotalPrice));
    }

    /// <summary>Найактивніші гості (групування за телефоном): Where → GroupBy → Select → OrderByDescending → Take.</summary>
    public IReadOnlyList<GuestSummary> GetTopGuests(int count)
    {
        if (count < 1)
            return Array.Empty<GuestSummary>();

        return _bookings.GetAll()
            .Where(b => b.Status != BookingStatus.Cancelled)
            .GroupBy(b => b.GuestPhone)
            .Select(g => new GuestSummary(
                g.OrderByDescending(b => b.CreatedAt).First().GuestName,
                g.Key,
                g.Count(),
                g.Sum(b => b.Nights),
                g.Sum(b => b.TotalPrice)))
            .OrderByDescending(x => x.TotalSpent)
            .ThenBy(x => x.GuestName)
            .Take(count)
            .ToList();
    }

    /// <summary>Попередня вартість без створення бронювання.</summary>
    public decimal Estimate(Guid unitId, DateTime checkIn, DateTime checkOut) =>
        CalculateTotal(GetUnit(unitId), checkIn.Date, checkOut.Date);

    public Booking Cancel(Guid bookingId)
    {
        Booking booking = GetBooking(bookingId);

        if (booking.Status == BookingStatus.Cancelled)
            throw new BookingValidationException("Бронювання вже скасовано.");
        if (booking.Status == BookingStatus.CheckedOut)
            throw new BookingValidationException("Гість уже виїхав — скасувати це бронювання не можна.");
        if (booking.Status == BookingStatus.CheckedIn)
            throw new BookingValidationException("Гість уже заселений. Використайте «Виселити».");

        booking.Status = BookingStatus.Cancelled;
        _bookings.Update(booking);
        _log.Info($"Бронювання скасовано: {booking.GetDisplayInfo()}");
        return booking;
    }

    public Booking CheckIn(Guid bookingId)
    {
        Booking booking = GetBooking(bookingId);
        DateTime today = DateTime.Today;

        if (booking.Status != BookingStatus.Confirmed)
            throw new BookingValidationException("Заселити можна лише підтверджене бронювання.");
        if (today < booking.CheckIn.Date)
            throw new BookingValidationException($"Заселення можливе не раніше {booking.CheckIn:dd.MM.yyyy}.");
        if (today >= booking.CheckOut.Date)
            throw new BookingValidationException("Термін цього бронювання вже минув.");

        AccommodationUnit unit = GetUnit(booking.UnitId);
        if (unit.IsOutOfService)
            throw new BookingValidationException($"Помешкання {unit.Number} виведено з експлуатації.");

        booking.Status = BookingStatus.CheckedIn;
        _bookings.Update(booking);
        _log.Info($"Заселення: {booking.GetDisplayInfo()}");
        return booking;
    }

    public Booking CheckOut(Guid bookingId)
    {
        Booking booking = GetBooking(bookingId);

        if (booking.Status != BookingStatus.CheckedIn)
            throw new BookingValidationException("Виселити можна лише гостя, який зараз заселений.");

        booking.Status = BookingStatus.CheckedOut;
        _bookings.Update(booking);
        _log.Info($"Виселення: {booking.GetDisplayInfo()}");
        return booking;
    }

    /// <summary>Перенесення дат. Для заселеного гостя можна лише змінити дату виїзду (продовжити або скоротити). Вартість перераховується.</summary>
    public Booking Reschedule(Guid bookingId, DateTime newCheckIn, DateTime newCheckOut)
    {
        Booking booking = GetBooking(bookingId);
        if (!booking.IsActive)
            throw new BookingValidationException("Змінити дати можна лише для активного бронювання.");

        newCheckIn = newCheckIn.Date;
        newCheckOut = newCheckOut.Date;
        AccommodationUnit unit = GetUnit(booking.UnitId);

        if (booking.Status == BookingStatus.CheckedIn)
        {
            if (newCheckIn != booking.CheckIn.Date)
                throw new BookingValidationException("Гість уже заселений: можна змінити лише дату виїзду.");
            if (newCheckOut < DateTime.Today)
                throw new BookingValidationException("Дата виїзду не може бути в минулому.");
            ValidateDates(newCheckIn, newCheckOut, checkPast: false);
        }
        else
        {
            ValidateDates(newCheckIn, newCheckOut, checkPast: newCheckIn != booking.CheckIn.Date);
        }

        EnsureFree(unit, newCheckIn, newCheckOut, booking.Id);

        booking.CheckIn = newCheckIn;
        booking.CheckOut = newCheckOut;
        booking.TotalPrice = CalculateTotal(unit, newCheckIn, newCheckOut);
        _bookings.Update(booking);
        _log.Info($"Дати змінено: {booking.GetDisplayInfo()}");
        return booking;
    }

    private static decimal CalculateTotal(AccommodationUnit unit, DateTime checkIn, DateTime checkOut)
    {
        // Працюємо через інтерфейс: менеджеру байдуже, Room це, Suite чи Apartment.
        IBookable bookable = unit;
        return bookable.CalculatePrice((checkOut - checkIn).Days);
    }

    private static void ValidateDates(DateTime checkIn, DateTime checkOut, bool checkPast)
    {
        if (checkPast && checkIn < DateTime.Today)
            throw new BookingValidationException("Дата заїзду не може бути в минулому.");
        if (checkOut <= checkIn)
            throw new BookingValidationException("Дата виїзду має бути пізнішою за дату заїзду.");
    }

    private static void EnsureUsable(AccommodationUnit unit, int guests)
    {
        if (unit.IsOutOfService)
            throw new BookingValidationException($"Помешкання {unit.Number} виведено з експлуатації.");
        if (!unit.CanAccommodate(guests))
            throw new BookingValidationException($"У помешканні {unit.Number} може проживати від 1 до {unit.Capacity} гостей.");
    }

    private void EnsureFree(AccommodationUnit unit, DateTime checkIn, DateTime checkOut, Guid? ignoreBookingId)
    {
        bool busy = _bookings.GetAll().Any(b =>
            b.Id != ignoreBookingId && b.IsActive && b.UnitId == unit.Id && b.Overlaps(checkIn, checkOut));
        if (busy)
            throw new BookingValidationException($"Помешкання {unit.Number} уже заброньоване на ці дати.");
    }

    private AccommodationUnit GetUnit(Guid id) =>
        _units.GetById(id) ?? throw new BookingValidationException("Помешкання не знайдено.");

    private Booking GetBooking(Guid id) =>
        _bookings.GetById(id) ?? throw new BookingValidationException("Бронювання не знайдено.");
}
