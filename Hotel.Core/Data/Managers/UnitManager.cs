using Hotel.Core.Data.Interfaces;
using Hotel.Core.Data.Models;

namespace Hotel.Core.Data.Managers;

/// <summary>
/// Бізнес-логіка каталогу помешкань: додавання, редагування, видалення, пошук, стан на день.
/// Бронювань тут не створюється — лише перевіряється, чи не заважають вони змінам.
/// </summary>
public class UnitManager
{
    private readonly IRepository<AccommodationUnit> _units;
    private readonly IRepository<Booking> _bookings;
    private readonly ILogService _log;

    public UnitManager(IRepository<AccommodationUnit> units, IRepository<Booking> bookings, ILogService log)
    {
        _units = units;
        _bookings = bookings;
        _log = log;
    }

    public IReadOnlyList<AccommodationUnit> GetAll() =>
        _units.GetAll().OrderBy(u => u.Number, StringComparer.OrdinalIgnoreCase).ToList();

    public AccommodationUnit? GetById(Guid id) => _units.GetById(id);

    /// <summary>Сортування за будь-якою властивістю, наприклад GetSorted(u => u.BasePricePerNight, descending: true).</summary>
    public IReadOnlyList<AccommodationUnit> GetSorted<TKey>(Func<AccommodationUnit, TKey> keySelector, bool descending = false)
    {
        ArgumentNullException.ThrowIfNull(keySelector);
        IEnumerable<AccommodationUnit> all = _units.GetAll();
        return (descending ? all.OrderByDescending(keySelector) : all.OrderBy(keySelector)).ToList();
    }

    /// <summary>Фільтрація за будь-якою умовою, наприклад Filter(u => u.Capacity >= 3). Результат відсортований за номером.</summary>
    public IReadOnlyList<AccommodationUnit> Filter(Func<AccommodationUnit, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return _units.GetAll()
            .Where(predicate)
            .OrderBy(u => u.Number, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Каталог із фільтрами та станом кожного помешкання на вказану дату.</summary>
    public IReadOnlyList<UnitOverview> GetOverview(string? search, UnitType? type, DateTime day)
    {
        List<Booking> bookings = _bookings.GetAll().ToList();
        string text = (search ?? string.Empty).Trim();

        return _units.GetAll()
            .Where(u => type == null || UnitFactory.GetUnitType(u) == type)
            .Where(u => text.Length == 0
                        || u.Number.Contains(text, StringComparison.OrdinalIgnoreCase)
                        || u.Description.Contains(text, StringComparison.OrdinalIgnoreCase)
                        || u.CategoryName.Contains(text, StringComparison.OrdinalIgnoreCase))
            .OrderBy(u => u.Number, StringComparer.OrdinalIgnoreCase)
            .Select(u => new UnitOverview(u, UnitStatusCalculator.Get(u, bookings, day)))
            .ToList();
    }

    public AccommodationUnit Add(UnitDraft draft)
    {
        AccommodationUnit unit = UnitFactory.Create(draft);
        EnsureNumberIsUnique(unit.Number, null);

        _units.Add(unit);
        _log.Info($"Додано помешкання: {unit.GetDisplayInfo()}");
        return unit;
    }

    /// <summary>Редагування: тип теж можна змінити — створюється новий об'єкт із тим самим Id, тож бронювання не губляться.</summary>
    public AccommodationUnit Update(Guid id, UnitDraft draft)
    {
        AccommodationUnit existing = _units.GetById(id)
            ?? throw new UnitValidationException("Помешкання не знайдено.");

        AccommodationUnit updated = UnitFactory.Create(draft);
        updated.Id = existing.Id;
        EnsureNumberIsUnique(updated.Number, existing.Id);

        List<Booking> ongoing = OngoingBookings(existing.Id);
        if (updated.IsOutOfService && !existing.IsOutOfService && ongoing.Count > 0)
            throw new UnitValidationException("Не можна вивести з експлуатації: є активні або майбутні бронювання. Спершу скасуйте їх.");

        int maxGuests = ongoing.Count == 0 ? 0 : ongoing.Max(b => b.Guests);
        if (updated.Capacity < maxGuests)
            throw new UnitValidationException($"Місткість не може бути меншою за {maxGuests}: є бронювання на таку кількість гостей.");

        _units.Update(updated);

        // Номер у бронюваннях — знімок, тож оновлюємо його.
        if (!string.Equals(existing.Number, updated.Number, StringComparison.Ordinal))
        {
            foreach (Booking booking in _bookings.GetAll().Where(b => b.UnitId == id))
            {
                booking.UnitNumber = updated.Number;
                _bookings.Update(booking);
            }
        }

        _log.Info($"Змінено помешкання: {updated.GetDisplayInfo()}");
        return updated;
    }

    public bool Remove(Guid id)
    {
        AccommodationUnit? unit = _units.GetById(id);
        if (unit == null)
            return false;

        if (OngoingBookings(id).Count > 0)
            throw new UnitValidationException($"Помешкання {unit.Number} має активні або майбутні бронювання — видалити його не можна.");

        bool removed = _units.Remove(id);
        if (removed)
            _log.Info($"Видалено помешкання {unit.Number}");
        return removed;
    }

    public void SeedIfEmpty()
    {
        if (_units.GetAll().Count > 0)
            return;

        foreach (AccommodationUnit unit in HotelExamples.GetSampleUnits())
            _units.Add(unit);

        _log.Info("Сховище було порожнім — додано приклади помешкань.");
    }

    private List<Booking> OngoingBookings(Guid unitId) =>
        _bookings.GetAll().Where(b => b.UnitId == unitId && b.IsCurrentOrUpcoming(DateTime.Today)).ToList();

    private void EnsureNumberIsUnique(string number, Guid? ignoreId)
    {
        bool exists = _units.GetAll().Any(u =>
            u.Id != ignoreId && string.Equals(u.Number, number, StringComparison.OrdinalIgnoreCase));
        if (exists)
            throw new UnitValidationException($"Помешкання з номером {number} уже існує.");
    }
}
