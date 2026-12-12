namespace Hotel.Core.Data.Interfaces;

/// <summary>Універсальний контракт сховища. Менеджери працюють лише з ним і не знають, де саме лежать дані.</summary>
public interface IRepository<T> where T : class, IEntity
{
    IReadOnlyList<T> GetAll();

    T? GetById(Guid id);

    void Add(T item);

    /// <summary>Замінює збережений запис із таким самим Id. Повертає false, якщо запису немає.</summary>
    bool Update(T item);

    bool Remove(Guid id);

    // ----- Асинхронні версії (ЛР 5, частина 2) -----

    Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default);

    Task AddAsync(T item, CancellationToken cancellationToken = default);

    /// <summary>Замінює запис із таким самим Id. Результат false означає, що запису немає.</summary>
    Task<bool> UpdateAsync(T item, CancellationToken cancellationToken = default);

    Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default);
}
