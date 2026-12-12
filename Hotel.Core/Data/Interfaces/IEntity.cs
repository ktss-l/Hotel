namespace Hotel.Core.Data.Interfaces;

/// <summary>Будь-який об'єкт, який має унікальний ідентифікатор і може зберігатися в репозиторії.</summary>
public interface IEntity
{
    Guid Id { get; }
}
