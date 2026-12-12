using System.Collections.ObjectModel;
using Hotel.Commands;
using Hotel.Core.Data.Interfaces;
using Hotel.Core.Data.Managers;
using Hotel.Core.Data.Models;
using Hotel.Core.Data.Repositories;
using Hotel.Services;

namespace Hotel.ViewModels;

/// <summary>
/// Вкладка «Номери»: каталог помешкань — пошук, фільтр, додавання, редагування, видалення.
/// Тут НЕМАЄ бронювання: номер лише описується (тип, місткість, ціна), а бронюється на іншій вкладці.
/// </summary>
public class UnitsViewModel : ViewModelBase, IRefreshable
{
    private readonly UnitManager _manager;
    private readonly ILogService _log;

    private bool _reloading;
    private UnitOverview? _selectedRow;
    private string _searchText = string.Empty;
    private Option<UnitType?> _typeFilter;

    private string _number = string.Empty;
    private int _floor = 1;
    private int _capacity = 2;
    private decimal _price = 1000m;
    private Option<UnitType> _selectedType;
    private bool _extraOption;
    private string _description = string.Empty;
    private bool _isOutOfService;
    private string _status = string.Empty;

    public UnitsViewModel(UnitManager manager, ILogService log)
    {
        _manager = manager;
        _log = log;

        TypeOptions = Enum.GetValues<UnitType>().Select(t => new Option<UnitType>(t, t.ToUa())).ToList();
        TypeFilters = new List<Option<UnitType?>> { new(null, "Усі типи") }
            .Concat(Enum.GetValues<UnitType>().Select(t => new Option<UnitType?>(t, t.ToUa())))
            .ToList();
        _selectedType = TypeOptions[0];
        _typeFilter = TypeFilters[0];

        AddCommand = new RelayCommand(Add);
        SaveCommand = new RelayCommand(Save, () => SelectedRow != null);
        NewCommand = new RelayCommand(StartNew);
        RemoveCommand = new RelayCommand(Remove, () => SelectedRow != null);

        Reload();
    }

    public ObservableCollection<UnitOverview> Units { get; } = new();

    public IReadOnlyList<Option<UnitType>> TypeOptions { get; }

    public IReadOnlyList<Option<UnitType?>> TypeFilters { get; }

    public RelayCommand AddCommand { get; }

    public RelayCommand SaveCommand { get; }

    public RelayCommand NewCommand { get; }

    public RelayCommand RemoveCommand { get; }

    public UnitOverview? SelectedRow
    {
        get => _selectedRow;
        set
        {
            if (_reloading)
                return;

            if (SetProperty(ref _selectedRow, value))
            {
                if (value != null)
                    LoadForm(value.Unit);
                OnPropertyChanged(nameof(FormTitle));
            }
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                Reload();
        }
    }

    public Option<UnitType?> TypeFilter
    {
        get => _typeFilter;
        set
        {
            if (value != null && SetProperty(ref _typeFilter, value))
                Reload();
        }
    }

    public string FormTitle => SelectedRow == null
        ? "Нове помешкання"
        : $"Редагування: {SelectedRow.Unit.CategoryName} {SelectedRow.Unit.Number}";

    public string Number
    {
        get => _number;
        set => SetProperty(ref _number, value);
    }

    public int Floor
    {
        get => _floor;
        set => SetProperty(ref _floor, value);
    }

    public int Capacity
    {
        get => _capacity;
        set => SetProperty(ref _capacity, value);
    }

    public decimal Price
    {
        get => _price;
        set => SetProperty(ref _price, value);
    }

    public Option<UnitType> SelectedType
    {
        get => _selectedType;
        set
        {
            if (value != null && SetProperty(ref _selectedType, value))
                OnPropertyChanged(nameof(ExtraLabel));
        }
    }

    public bool ExtraOption
    {
        get => _extraOption;
        set => SetProperty(ref _extraOption, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public bool IsOutOfService
    {
        get => _isOutOfService;
        set => SetProperty(ref _isOutOfService, value);
    }

    public string ExtraLabel => SelectedType.Value switch
    {
        UnitType.Room => "З балконом",
        UnitType.Suite => "З джакузі",
        _ => "З кухнею"
    };

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public void Refresh() => Reload();

    private void Reload()
    {
        Guid? keepId = _selectedRow?.Unit.Id;

        // Поки список перебудовується, таблиця сама «скидає» вибір — ігноруємо це, щоб не стерти форму.
        _reloading = true;
        try
        {
            Units.Clear();
            foreach (UnitOverview row in _manager.GetOverview(SearchText, TypeFilter.Value, DateTime.Today))
                Units.Add(row);
        }
        finally
        {
            _reloading = false;
        }

        _selectedRow = keepId == null ? null : Units.FirstOrDefault(r => r.Unit.Id == keepId);
        OnPropertyChanged(nameof(SelectedRow));
        OnPropertyChanged(nameof(FormTitle));
    }

    private void LoadForm(AccommodationUnit unit)
    {
        UnitDraft draft = UnitFactory.ToDraft(unit);
        SelectedType = TypeOptions.First(o => o.Value == draft.Type);
        Number = draft.Number;
        Floor = draft.Floor;
        Capacity = draft.Capacity;
        Price = draft.BasePricePerNight;
        ExtraOption = draft.ExtraOption;
        Description = draft.Description;
        IsOutOfService = draft.IsOutOfService;
    }

    private void StartNew()
    {
        _selectedRow = null;
        OnPropertyChanged(nameof(SelectedRow));
        OnPropertyChanged(nameof(FormTitle));
        ClearForm();
        Status = string.Empty;
    }

    private void ClearForm()
    {
        Number = string.Empty;
        Floor = 1;
        Capacity = 2;
        Price = 1000m;
        ExtraOption = false;
        Description = string.Empty;
        IsOutOfService = false;
    }

    private UnitDraft BuildDraft() => new()
    {
        Type = SelectedType.Value,
        Number = Number,
        Floor = Floor,
        Capacity = Capacity,
        BasePricePerNight = Price,
        ExtraOption = ExtraOption,
        Description = Description,
        IsOutOfService = IsOutOfService
    };

    private void Add()
    {
        try
        {
            AccommodationUnit unit = _manager.Add(BuildDraft());
            StartNew();
            Reload();
            Status = $"Додано: {unit.GetDisplayInfo()}";
            RaiseDataChanged();
        }
        catch (UnitValidationException ex)
        {
            _log.Warning($"Невалідні дані помешкання: {ex.Message}");
            Status = ex.Message;
        }
        catch (StorageException ex)
        {
            Status = "Помилка збереження: " + ex.Message;
        }
    }

    private void Save()
    {
        if (SelectedRow == null)
            return;

        try
        {
            AccommodationUnit unit = _manager.Update(SelectedRow.Unit.Id, BuildDraft());
            Reload();
            Status = $"Збережено: {unit.GetDisplayInfo()}";
            RaiseDataChanged();
        }
        catch (UnitValidationException ex)
        {
            _log.Warning($"Зміни помешкання відхилено: {ex.Message}");
            Status = ex.Message;
        }
        catch (StorageException ex)
        {
            Status = "Помилка збереження: " + ex.Message;
        }
    }

    private void Remove()
    {
        if (SelectedRow == null)
            return;

        string number = SelectedRow.Unit.Number;
        if (!Dialogs.Confirm($"Видалити помешкання {number}?"))
            return;

        try
        {
            _manager.Remove(SelectedRow.Unit.Id);
            StartNew();
            Reload();
            Status = $"Видалено помешкання {number}.";
            RaiseDataChanged();
        }
        catch (UnitValidationException ex)
        {
            _log.Warning($"Видалення відхилено: {ex.Message}");
            Status = ex.Message;
        }
        catch (StorageException ex)
        {
            Status = "Помилка збереження: " + ex.Message;
        }
    }
}
