using System.Text.Json;

namespace Hotel.Core.Data.Configuration;

/// <summary>Читає конфігурацію з файлу. Якщо файлу немає або він пошкоджений — повертає значення за замовчуванням.</summary>
public static class ConfigReader
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static AppConfig Load(string path)
    {
        try
        {
            if (!File.Exists(path))
                return new AppConfig();

            string json = File.ReadAllText(path);
            AppConfig config = JsonSerializer.Deserialize<AppConfig>(json, Options) ?? new AppConfig();

            // "Storage": null або порожні поля в файлі не повинні ламати запуск.
            config.Storage ??= new StorageConfig();
            if (string.IsNullOrWhiteSpace(config.Storage.Type))
                config.Storage.Type = "Json";
            if (string.IsNullOrWhiteSpace(config.Storage.Path))
                config.Storage.Path = "data";

            return config;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Логер ще не створений (він залежить від конфігурації), тому просто беремо значення за замовчуванням.
            return new AppConfig();
        }
    }
}
