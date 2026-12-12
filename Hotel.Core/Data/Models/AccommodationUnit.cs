using System.Text.Json.Serialization;
using System.Xml.Serialization;
using Hotel.Core.Data.Interfaces;
using Hotel.Core.Data.Managers;

namespace Hotel.Core.Data.Models;

/// <summary>
/// Базовий (абстрактний) клас для всіх типів помешкань у готелі.
/// Атрибути JsonDerivedType / XmlInclude потрібні, щоб JSON і XML вміли зберігати та відновлювати
/// саме Room / Suite / Apartment, а не абстрактний базовий тип.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(Room), "room")]
[JsonDerivedType(typeof(Suite), "suite")]
[JsonDerivedType(typeof(Apartment), "apartment")]
[XmlInclude(typeof(Room))]
[XmlInclude(typeof(Suite))]
[XmlInclude(typeof(Apartment))]
public abstract class AccommodationUnit : IEntity, IBookable, IDisplayable
{
    public const int MaxCapacity = 10;

    // Інкапсуляція: поля приховані, доступ — лише через властивості з перевіркою.
    private string _number = string.Empty;
    private int _capacity = 1;
    private decimal _basePricePerNight = 1m;
    private int _floor = 1;

    /// <summary>Порожній конструктор потрібен серіалізаторам (JSON/XML) і формам, які заповнюють поля поступово.</summary>
    protected AccommodationUnit()
    {
    }

    /// <summary>Основний конструктор: ініціалізує спільні поля через властивості, тож перевірки (валідація) спрацьовують.</summary>
    protected AccommodationUnit(string number, int floor, int capacity, decimal basePricePerNight, string description = "")
    {
        Id = Guid.NewGuid();
        Number = number;
        Floor = floor;
        Capacity = capacity;
        BasePricePerNight = basePricePerNight;
        Description = description ?? string.Empty;
    }

    public Guid Id { get; set; } = Guid.NewGuid();

    public string Number
    {
        get => _number;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new UnitValidationException("Номер помешкання не може бути порожнім.");
            _number = value.Trim();
        }
    }

    public int Capacity
    {
        get => _capacity;
        set
        {
            if (value < 1 || value > MaxCapacity)
                throw new UnitValidationException($"Місткість має бути від 1 до {MaxCapacity}.");
            _capacity = value;
        }
    }

    public decimal BasePricePerNight
    {
        get => _basePricePerNight;
        set
        {
            if (value <= 0)
                throw new UnitValidationException("Ціна за ніч має бути більшою за нуль.");
            _basePricePerNight = value;
        }
    }

    public int Floor
    {
        get => _floor;
        set
        {
            if (value < 0 || value > 100)
                throw new UnitValidationException("Поверх має бути від 0 до 100.");
            _floor = value;
        }
    }

    public string Description { get; set; } = string.Empty;

    /// <summary>Тимчасово виведено з експлуатації (ремонт, прибирання) — таке помешкання не можна бронювати.</summary>
    public bool IsOutOfService { get; set; }

    /// <summary>Назва типу (Room / Suite / Apartment) — береться з реального типу об'єкта.</summary>
    [JsonIgnore]
    [XmlIgnore]
    public string Category => GetType().Name;

    /// <summary>Українська назва типу для таблиць і списків.</summary>
    [JsonIgnore]
    [XmlIgnore]
    public virtual string CategoryName => "Помешкання";

    /// <summary>Властивість-обгортка, щоб WPF міг прив'язатися до результату GetDisplayInfo().</summary>
    [JsonIgnore]
    [XmlIgnore]
    public string DisplayInfo => GetDisplayInfo();

    public bool CanAccommodate(int guests) => guests >= 1 && guests <= Capacity;

    /// <summary>Поліморфний метод: кожен нащадок рахує вартість по-своєму.</summary>
    public abstract decimal CalculatePrice(int nights);

    public virtual string GetDisplayInfo() =>
        $"{CategoryName} {Number}: {Capacity} місць, {BasePricePerNight:N2} грн/ніч";

    protected static void EnsureNights(int nights)
    {
        if (nights < 1)
            throw new BookingValidationException("Кількість ночей має бути не меншою за 1.");
    }
}
