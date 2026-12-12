using Hotel.Core.Data.Interfaces;

namespace Hotel.Core.Data.Repositories;

/// <summary>
/// Репозиторій у пам'яті. Є базовим для файлових репозиторіїв: вони лише додають збереження
/// в OnChanged() (синхронно) та OnChangedAsync() (асинхронно).
/// </summary>
public class InMemoryRepository<T> : IRepository<T> where T : class, IEntity
{
    protected readonly List<T> Items = new();

    // ----- Синхронні методи -----

    public virtual IReadOnlyList<T> GetAll() => Items.ToList();

    public virtual T? GetById(Guid id) => Items.FirstOrDefault(i => i.Id == id);

    public virtual void Add(T item)
    {
        AddCore(item);
        OnChanged();
    }

    public virtual bool Update(T item)
    {
        if (!UpdateCore(item))
            return false;

        OnChanged();
        return true;
    }

    public virtual bool Remove(Guid id)
    {
        if (!RemoveCore(id))
            return false;

        OnChanged();
        return true;
    }

    // ----- Асинхронні методи -----

    public virtual Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GetById(id));
    }

    public virtual Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IEnumerable<T>>(GetAll());
    }

    public virtual async Task AddAsync(T item, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        AddCore(item);
        await OnChangedAsync(cancellationToken).ConfigureAwait(false);
    }

    public virtual async Task<bool> UpdateAsync(T item, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!UpdateCore(item))
            return false;

        await OnChangedAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    public virtual async Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!RemoveCore(id))
            return false;

        await OnChangedAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    // ----- Зміна колекції в пам'яті (спільна для sync та async) -----

    private void AddCore(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Items.Add(item);
    }

    private bool UpdateCore(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        int index = Items.FindIndex(i => i.Id == item.Id);
        if (index < 0)
            return false;

        Items[index] = item;
        return true;
    }

    private bool RemoveCore(Guid id) => Items.RemoveAll(i => i.Id == id) > 0;

    /// <summary>Викликається після кожної зміни. У нащадках тут відбувається запис у файл.</summary>
    protected virtual void OnChanged()
    {
    }

    /// <summary>Асинхронний варіант OnChanged(). За замовчуванням просто викликає синхронний.</summary>
    protected virtual Task OnChangedAsync(CancellationToken cancellationToken)
    {
        OnChanged();
        return Task.CompletedTask;
    }
}
