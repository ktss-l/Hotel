using Hotel.Core.Data.Models;
using Hotel.Core.Data.Repositories;
using Xunit;

namespace Hotel.Tests;

public class StorageErrorTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "hotel-storage-tests-" + Guid.NewGuid());

    public StorageErrorTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }

    [Fact]
    public void CorruptedXml_StartsEmpty_AndLogsError()
    {
        string path = Path.Combine(_folder, "units.xml");
        File.WriteAllText(path, "<ArrayOf broken");
        var spy = new SpyLogService();

        var repository = new XmlRepository<AccommodationUnit>(path, spy);

        Assert.Empty(repository.GetAll());
        Assert.Single(spy.Errors);
    }

    [Fact]
    public void MissingFile_StartsEmpty_WithoutErrors()
    {
        var spy = new SpyLogService();

        var repository = new JsonRepository<AccommodationUnit>(Path.Combine(_folder, "none.json"), spy);

        Assert.Empty(repository.GetAll());
        Assert.Empty(spy.Errors);
    }

    [Fact]
    public void UnwritablePath_ThrowsStorageException_AndLogs()
    {
        // Файл «blocker» стоїть там, де мала б бути директорія, тому створити папку неможливо.
        string blocker = Path.Combine(_folder, "blocker");
        File.WriteAllText(blocker, "x");
        var spy = new SpyLogService();
        var repository = new JsonRepository<AccommodationUnit>(Path.Combine(blocker, "sub", "units.json"), spy);

        Assert.Throws<StorageException>(() => repository.Add(new Room("1", 1, 2, 100m)));
        Assert.Single(spy.Errors);
    }

    [Fact]
    public void Factory_IsCaseInsensitive_AndMapsTypes()
    {
        var log = new SpyLogService();

        Assert.IsType<JsonRepository<AccommodationUnit>>(RepositoryFactory.Create<AccommodationUnit>("JSON", _folder, "u", log));
        Assert.IsType<XmlRepository<AccommodationUnit>>(RepositoryFactory.Create<AccommodationUnit>("Xml", _folder, "u", log));
        Assert.IsType<InMemoryRepository<AccommodationUnit>>(RepositoryFactory.Create<AccommodationUnit>("InMemory", _folder, "u", log));
        Assert.Empty(log.Warnings);
    }

    [Fact]
    public void Factory_UnknownType_FallsBackToInMemory_AndWarns()
    {
        var log = new SpyLogService();

        var repository = RepositoryFactory.Create<AccommodationUnit>("Sqlite", _folder, "u", log);

        Assert.IsType<InMemoryRepository<AccommodationUnit>>(repository);
        Assert.Single(log.Warnings);
    }
}
