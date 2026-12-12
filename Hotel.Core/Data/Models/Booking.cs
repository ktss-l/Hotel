using System.Text.Json.Serialization;
using System.Xml.Serialization;
using Hotel.Core.Data.Interfaces;

namespace Hotel.Core.Data.Models;

/// <summary>
/// Бронювання зберігає дані гостя без окремого довідника: ПІБ і телефон записуються прямо в бронювання.
/// </summary>
public class Booking : IEntity, IDisplayable
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UnitId { get; set; }

    /// <summary>Номер помешкання (знімок, щоб показувати його без пошуку; синхронізується при зміні номера).</summary>
    public string UnitNumber { get; set; } = string.Empty;

    /// <summary>ПІБ гостя, записане в момент оформлення бронювання.</summary>
    public string GuestName { get; set; } = string.Empty;

    /// <summary>Контактний телефон гостя для цього бронювання.</summary>
    public string GuestPhone { get; set; } = string.Empty;

    public int Guests { get; set; }

    public DateTime CheckIn { get; set; }

    public DateTime CheckOut { get; set; }

    public decimal TotalPrice { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    public string Notes { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [JsonIgnore]
    [XmlIgnore]
    public int Nights => (CheckOut.Date - CheckIn.Date).Days;

    [JsonIgnore]
    [XmlIgnore]
    public string StatusText => Status.ToUa();

    /// <summary>Бронювання «живе»: займає помешкання (підтверджене або гість уже заселений).</summary>
    [JsonIgnore]
    [XmlIgnore]
    public bool IsActive => Status is BookingStatus.Confirmed or BookingStatus.CheckedIn;

    /// <summary>Чи перетинаються дати цього бронювання з іншим періодом (день виїзду = день заїзду іншого — не перетин).</summary>
    public bool Overlaps(DateTime checkIn, DateTime checkOut) =>
        checkIn.Date < CheckOut.Date && checkOut.Date > CheckIn.Date;

    /// <summary>Активне і ще не завершене станом на вказану дату (гість живе зараз або заїзд попереду).</summary>
    public bool IsCurrentOrUpcoming(DateTime today) =>
        IsActive && (Status == BookingStatus.CheckedIn || CheckOut.Date > today.Date);

    public string GetDisplayInfo() =>
        $"{GuestName} ({GuestPhone}): {UnitNumber}, {CheckIn:dd.MM.yyyy}–{CheckOut:dd.MM.yyyy}, {TotalPrice:N2} грн";
}
