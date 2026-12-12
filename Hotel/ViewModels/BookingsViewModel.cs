using System.Collections.ObjectModel;
using System.Text;
using Hotel.Commands;
using Hotel.Core.Data.Interfaces;
using Hotel.Core.Data.Managers;
using Hotel.Core.Data.Models;
using Hotel.Core.Data.Repositories;
using Hotel.Services;

namespace Hotel.ViewModels;

/// <summary>
/// Вкладка «Бронювання». Тут вводять ПІБ і телефон гостя та вибирають наявне помешкання на дати.
/// Також доступні заселення, виселення, скасування, перенесення дат, пошук і експорт.
/// </summary>
public class BookingsViewModel : ViewModelBase, IRefreshable
{
    private readonly BookingManager _bookingManager;
    private readonly ILogService _log;

    private bool _refreshingUnits;
    private bool _reloadingBookings;

    private string _guestName = string.Empty;
    private string _guestPhone = string.Empty;
    private AccommodationUnit? _selectedUnit;
    private int _peopleCount = 1;
    private DateTime? _checkIn = DateTime.Today.AddDays(1);
    private DateTime? _checkOut = DateTime.Today.AddDays(4);
    private string _notes = string.Empty;
    private string _priceInfo = "—";
    private string _availabilityInfo = string.Empty;

    private Booking? _selectedBooking;
    private string _searchText = string.Empty;
    private Option<BookingStatus?> _statusFilter;
    private DateTime? _newCheckIn;
    private DateTime? _newCheckOut;
    private string _status = string.Empty;

    public BookingsViewModel(BookingManager bookingManager, ILogService log)
    {
        _bookingManager = bookingManager;
        _log = log;

        StatusFilters = new List<Option<BookingStatus?>> { new(null, "Усі статуси") }
            .Concat(Enum.GetValues<BookingStatus>().Select(s => new Option<BookingStatus?>(s, s.ToUa())))
            .ToList();
        _statusFilter = StatusFilters[0];

        BookCommand = new RelayCommand(Book);
        CheckInCommand = new RelayCommand(
            () => RunAction(() => _bookingManager.CheckIn(SelectedBooking!.Id), "Гостя заселено."),
            () => SelectedBooking?.Status == BookingStatus.Confirmed);
        CheckOutCommand = new RelayCommand(
            () => RunAction(() => _bookingManager.CheckOut(SelectedBooking!.Id), "Гостя виселено."),
            () => SelectedBooking?.Status == BookingStatus.CheckedIn);
        CancelCommand = new RelayCommand(Cancel, () => SelectedBooking?.Status == BookingStatus.Confirmed);
        RescheduleCommand = new RelayCommand(Reschedule, () => SelectedBooking?.IsActive == true);
        ExportCommand = new RelayCommand(Export);

        Refresh();
    }

    public ObservableCollection<AccommodationUnit> AvailableUnits { get; } = new();

    public ObservableCollection<Booking> Bookings { get; } = new();

    public IReadOnlyList<Option<BookingStatus?>> StatusFilters { get; }

    public RelayCommand BookCommand { get; }

    public RelayCommand CheckInCommand { get; }

    public RelayCommand CheckOutCommand { get; }

    public RelayCommand CancelCommand { get; }

    public RelayCommand RescheduleCommand { get; }

    public RelayCommand ExportCommand { get; }

    public string GuestName
    {
        get => _guestName;
        set => SetProperty(ref _guestName, value);
    }

    public string GuestPhone
    {
        get => _guestPhone;
        set => SetProperty(ref _guestPhone, value);
    }

    public AccommodationUnit? SelectedUnit
    {
        get => _selectedUnit;
        set
        {
            if (_refreshingUnits)
                return;
            if (SetProperty(ref _selectedUnit, value))
                UpdatePrice();
        }
    }

    public int PeopleCount
    {
        get => _peopleCount;
        set
        {
            if (SetProperty(ref _peopleCount, value))
                RefreshAvailableUnits();
        }
    }

    public DateTime? CheckIn
    {
        get => _checkIn;
        set
        {
            if (SetProperty(ref _checkIn, value))
                RefreshAvailableUnits();
        }
    }

    public DateTime? CheckOut
    {
        get => _checkOut;
        set
        {
            if (SetProperty(ref _checkOut, value))
                RefreshAvailableUnits();
        }
    }

    public string Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
    }

    public string PriceInfo
    {
        get => _priceInfo;
        private set => SetProperty(ref _priceInfo, value);
    }

    public string AvailabilityInfo
    {
        get => _availabilityInfo;
        private set => SetProperty(ref _availabilityInfo, value);
    }

    public Booking? SelectedBooking
    {
        get => _selectedBooking;
        set
        {
            if (_reloadingBookings)
                return;

            if (SetProperty(ref _selectedBooking, value) && value != null)
            {
                NewCheckIn = value.CheckIn;
                NewCheckOut = value.CheckOut;
            }
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                ReloadBookings();
        }
    }

    public Option<BookingStatus?> StatusFilter
    {
        get => _statusFilter;
        set
        {
            if (value != null && SetProperty(ref _statusFilter, value))
                ReloadBookings();
        }
    }

    public DateTime? NewCheckIn
    {
        get => _newCheckIn;
        set => SetProperty(ref _newCheckIn, value);
    }

    public DateTime? NewCheckOut
    {
        get => _newCheckOut;
        set => SetProperty(ref _newCheckOut, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    /// <summary>Перечитує доступні помешкання та список бронювань.</summary>
    public void Refresh()
    {
        RefreshAvailableUnits();
        ReloadBookings();
    }

    private void RefreshAvailableUnits()
    {
        Guid? keepId = _selectedUnit?.Id;
        IReadOnlyList<AccommodationUnit> found = Array.Empty<AccommodationUnit>();

        if (CheckIn == null || CheckOut == null)
            AvailabilityInfo = "Оберіть дати заїзду й виїзду.";
        else if (CheckOut.Value.Date <= CheckIn.Value.Date)
            AvailabilityInfo = "Дата виїзду має бути пізнішою за дату заїзду.";
        else if (CheckIn.Value.Date < DateTime.Today)
            AvailabilityInfo = "Дата заїзду не може бути в минулому.";
        else if (PeopleCount < 1)
            AvailabilityInfo = "Кількість гостей має бути не меншою за 1.";
        else
        {
            found = _bookingManager.FindAvailableUnits(CheckIn.Value, CheckOut.Value, PeopleCount);
            AvailabilityInfo = found.Count == 0
                ? "На ці дати немає вільних помешкань для такої кількості гостей."
                : $"Вільних помешкань на ці дати: {found.Count}";
        }

        _refreshingUnits = true;
        try
        {
            AvailableUnits.Clear();
            foreach (AccommodationUnit unit in found)
                AvailableUnits.Add(unit);
        }
        finally
        {
            _refreshingUnits = false;
        }

        _selectedUnit = keepId == null ? null : AvailableUnits.FirstOrDefault(u => u.Id == keepId);
        OnPropertyChanged(nameof(SelectedUnit));
        UpdatePrice();
    }

    private void ReloadBookings()
    {
        Guid? keepId = _selectedBooking?.Id;

        _reloadingBookings = true;
        try
        {
            Bookings.Clear();
            foreach (Booking booking in _bookingManager.Search(SearchText, StatusFilter.Value))
                Bookings.Add(booking);
        }
        finally
        {
            _reloadingBookings = false;
        }

        _selectedBooking = keepId == null ? null : Bookings.FirstOrDefault(b => b.Id == keepId);
        OnPropertyChanged(nameof(SelectedBooking));
    }

    private void UpdatePrice()
    {
        if (SelectedUnit == null || CheckIn == null || CheckOut == null)
        {
            PriceInfo = "—";
            return;
        }

        int nights = (CheckOut.Value.Date - CheckIn.Value.Date).Days;
        if (nights < 1)
        {
            PriceInfo = "—";
            return;
        }

        // Поліморфізм: ціну рахує Room/Suite/Apartment по-своєму, а ми викликаємо її однаково.
        decimal total = _bookingManager.Estimate(SelectedUnit.Id, CheckIn.Value, CheckOut.Value);
        PriceInfo = $"{nights} ноч. — {total:N2} грн";
    }

    private void Book()
    {
        try
        {
            if (SelectedUnit == null)
                throw new BookingValidationException("Оберіть помешкання зі списку вільних.");
            if (CheckIn == null || CheckOut == null)
                throw new BookingValidationException("Оберіть дати заїзду та виїзду.");

            Booking booking = _bookingManager.Book(
                SelectedUnit.Id, GuestName, GuestPhone, PeopleCount, CheckIn.Value, CheckOut.Value, Notes);

            GuestName = string.Empty;
            GuestPhone = string.Empty;
            Notes = string.Empty;
            Refresh();
            Status = $"Заброньовано: {booking.GetDisplayInfo()}";
            RaiseDataChanged();
        }
        catch (BookingValidationException ex)
        {
            _log.Warning($"Бронювання відхилено: {ex.Message}");
            Status = ex.Message;
        }
        catch (StorageException ex)
        {
            Status = "Помилка збереження: " + ex.Message;
        }
    }

    private void Cancel()
    {
        if (SelectedBooking == null)
            return;

        if (!Dialogs.Confirm($"Скасувати бронювання гостя «{SelectedBooking.GuestName}» ({SelectedBooking.UnitNumber})?"))
            return;

        Guid id = SelectedBooking.Id;
        RunAction(() => _bookingManager.Cancel(id), "Бронювання скасовано.");
    }

    private void Reschedule()
    {
        if (SelectedBooking == null)
            return;

        if (NewCheckIn == null || NewCheckOut == null)
        {
            Status = "Оберіть нові дати заїзду та виїзду.";
            return;
        }

        Guid id = SelectedBooking.Id;
        DateTime newIn = NewCheckIn.Value;
        DateTime newOut = NewCheckOut.Value;
        RunAction(() => _bookingManager.Reschedule(id, newIn, newOut), "Дати змінено, вартість перераховано.");
    }

    /// <summary>Виконує дію над обраним бронюванням, показує результат або текст помилки й оновлює інші вкладки.</summary>
    private void RunAction(Func<Booking> action, string successMessage)
    {
        try
        {
            action();
            Refresh();
            Status = successMessage;
            RaiseDataChanged();
        }
        catch (BookingValidationException ex)
        {
            _log.Warning($"Дію відхилено: {ex.Message}");
            Status = ex.Message;
        }
        catch (StorageException ex)
        {
            Status = "Помилка збереження: " + ex.Message;
        }
    }

    private void Export()
    {
        string? path = Dialogs.PickCsvSavePath($"bookings-{DateTime.Today:yyyy-MM-dd}.csv");
        if (path == null)
            return;

        try
        {
            // BOM потрібен, щоб Excel правильно прочитав кирилицю.
            FileStorage.Write(path, BookingCsvExporter.Build(Bookings), new UTF8Encoding(true));
            _log.Info($"Експортовано {Bookings.Count} бронювань у «{path}».");
            Status = $"Експортовано {Bookings.Count} бронювань: {path}";
        }
        catch (StorageException ex)
        {
            Status = "Не вдалося зберегти файл: " + ex.Message;
        }
    }
}
