namespace Hotel.Core.Data.Models;

/// <summary>Рядок таблиці помешкань: саме помешкання + його стан на вибрану дату.</summary>
public class UnitOverview
{
    public UnitOverview(AccommodationUnit unit, UnitStatus status)
    {
        Unit = unit;
        Status = status;
    }

    public AccommodationUnit Unit { get; }

    public UnitStatus Status { get; }

    public string StatusText => Status.ToUa();
}
