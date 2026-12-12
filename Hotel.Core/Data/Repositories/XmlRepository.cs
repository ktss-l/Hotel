using System.Xml;
using System.Xml.Serialization;
using Hotel.Core.Data.Interfaces;

namespace Hotel.Core.Data.Repositories;

/// <summary>Зберігає дані у XML-файлі.</summary>
public class XmlRepository<T> : InMemoryRepository<T> where T : class, IEntity
{
    private static readonly XmlSerializer Serializer = new(typeof(List<T>));

    private readonly string _path;
    private readonly ILogService _log;

    public XmlRepository(string path, ILogService log)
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

            using var reader = new StringReader(text);
            if (Serializer.Deserialize(reader) is List<T> loaded)
                Items.AddRange(loaded);
        }
        catch (Exception ex) when (ex is InvalidOperationException or XmlException or StorageException)
        {
            _log.Error($"Не вдалося завантажити дані з «{_path}». Починаємо з порожнього сховища.", ex);
        }
    }

    protected override void OnChanged()
    {
        try
        {
            FileStorage.Write(_path, ToXml());
        }
        catch (StorageException ex)
        {
            _log.Error("Помилка збереження XML.", ex);
            throw;
        }
    }

    protected override async Task OnChangedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await FileStorage.WriteAsync(_path, ToXml(), cancellationToken).ConfigureAwait(false);
        }
        catch (StorageException ex)
        {
            _log.Error("Помилка збереження XML.", ex);
            throw;
        }
    }

    private string ToXml()
    {
        using var writer = new StringWriter();
        Serializer.Serialize(writer, Items);
        return writer.ToString();
    }
}
