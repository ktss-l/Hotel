using Hotel.Core.Data.Models;
using Hotel.Core.Data.Repositories;
using Xunit;

namespace Hotel.Tests;

public class AsyncRepositoryTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "hotel-async-tests-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }

    private static Room NewRoom(string number = "101") => new(number, 1, 2, 1000m);

    [Fact]
    public async Task InMemory_AsyncCrud_WorksEndToEnd()
    {
        var repository = new InMemoryRepository<AccommodationUnit>();
        Room room = NewRoom();

        await repository.AddAsync(room);
        Assert.Single(await repository.GetAllAsync());
        Assert.Same(room, await repository.GetByIdAsync(room.Id));

        var replacement = new Room("101", 1, 3, 1500m) { Id = room.Id };
        Assert.True(await repository.UpdateAsync(replacement));
        Assert.Equal(1500m, (await repository.GetByIdAsync(room.Id))!.BasePricePerNight);

        Assert.True(await repository.RemoveAsync(room.Id));
        Assert.False(await repository.RemoveAsync(room.Id));
        Assert.Empty(await repository.GetAllAsync());
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_ReturnsFalse()
    {
        var repository = new InMemoryRepository<AccommodationUnit>();

        Assert.False(await repository.UpdateAsync(NewRoom()));
        Assert.Null(await repository.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Json_AddAsync_PersistsToFile()
    {
        string path = Path.Combine(_folder, "units.json");

        await new JsonRepository<AccommodationUnit>(path, new SpyLogService()).AddAsync(NewRoom());

        var reloaded = new JsonRepository<AccommodationUnit>(path, new SpyLogService());
        Assert.IsType<Room>(Assert.Single(reloaded.GetAll()));
    }

    [Fact]
    public async Task Xml_UpdateAndRemoveAsync_ArePersisted()
    {
        string path = Path.Combine(_folder, "units.xml");
        var repository = new XmlRepository<AccommodationUnit>(path, new SpyLogService());
        Room room = NewRoom();
        await repository.AddAsync(room);

        await repository.UpdateAsync(new Room("101", 1, 2, 2000m) { Id = room.Id });
        Assert.Equal(2000m, new XmlRepository<AccommodationUnit>(path, new SpyLogService()).GetAll().Single().BasePricePerNight);

        await repository.RemoveAsync(room.Id);
        Assert.Empty(new XmlRepository<AccommodationUnit>(path, new SpyLogService()).GetAll());
    }

    [Fact]
    public async Task CancelledToken_ThrowsAndDoesNotChangeData()
    {
        var repository = new InMemoryRepository<AccommodationUnit>();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => repository.AddAsync(NewRoom(), cts.Token));
        await Assert.ThrowsAsync<OperationCanceledException>(() => repository.GetAllAsync(cts.Token));

        Assert.Empty(repository.GetAll());
    }
}
