namespace Hotel.Core.Data.Configuration;

/// <summary>Налаштування застосунку, які читаються з appsettings.json.</summary>
public class AppConfig
{
    public string HotelName { get; set; } = "Готель «Карпати»";

    /// <summary>Секція Storage: де і в якому форматі зберігаються дані.</summary>
    public StorageConfig Storage { get; set; } = new();

    public string LogFile { get; set; } = "Logs/hotel.log";
}

/// <summary>Секція «Storage» з appsettings.json.</summary>
public class StorageConfig
{
    /// <summary>Тип сховища: InMemory, Json або Xml.</summary>
    public string Type { get; set; } = "Json";

    /// <summary>Директорія для файлів даних (units.json / bookings.json або .xml).</summary>
    public string Path { get; set; } = "data";
}
