using System.Text.Json;
using Hotel.Core.Data.Interfaces;
using Hotel.Core.Data.Managers;

namespace Hotel.Core.Data.Repositories;

/// <summary>Зберігає дані у JSON-файлі.</summary>
public class JsonRepository<T> : InMemoryRepository<T> where T : class, IEntity
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private readonly string _path;
    private readonly ILogService _log;

    public JsonRepository(string path, ILogService log)
    {
        _path = path;
        _log = log;
        Load();
    }

    private void Load()
    {
        try
        {
            string? text = FileStorage.Read(_path);
            if (string.IsNullOrWhiteSpace(text))
                return;

            List<T>? loaded = JsonSerializer.Deserialize<List<T>>(text, Options);
            if (loaded != null)
                Items.AddRange(loaded);
        }
        catch (Exception ex) when (ex is JsonException or StorageException or UnitValidationException)
        {
            _log.Error($"Не вдалося завантажити дані з «{_path}». Починаємо з порожнього сховища.", ex);
        }
    }

    protected override void OnChanged()
    {
        try
        {
            FileStorage.Write(_path, JsonSerializer.Serialize(Items, Options));
        }
        catch (StorageException ex)
        {
            _log.Error("Помилка збереження JSON.", ex);
            throw;
        }
    }

    protected override async Task OnChangedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await FileStorage.WriteAsync(_path, JsonSerializer.Serialize(Items, Options), cancellationToken).ConfigureAwait(false);
        }
        catch (StorageException ex)
        {
            _log.Error("Помилка збереження JSON.", ex);
            throw;
        }
    }
}
