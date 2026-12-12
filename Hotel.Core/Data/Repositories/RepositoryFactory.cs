using Hotel.Core.Data.Interfaces;

namespace Hotel.Core.Data.Repositories;

/// <summary>Обирає реалізацію репозиторія за типом із конфігурації (поліморфізм через IRepository).</summary>
public static class RepositoryFactory
{
    /// <param name="type">Json, Xml або InMemory (регістр не важливий; невідоме значення = InMemory).</param>
    /// <param name="folder">Директорія для файлів даних.</param>
    /// <param name="name">Ім'я файлу без розширення (units, bookings).</param>
    public static IRepository<T> Create<T>(string type, string folder, string name, ILogService log)
        where T : class, IEntity
    {
        switch ((type ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "json":
                return new JsonRepository<T>(Path.Combine(folder, name + ".json"), log);
            case "xml":
                return new XmlRepository<T>(Path.Combine(folder, name + ".xml"), log);
            case "inmemory":
            case "memory":
                return new InMemoryRepository<T>();
            default:
                log.Warning($"Невідомий тип сховища «{type}». Використано InMemory.");
                return new InMemoryRepository<T>();
        }
    }
}
