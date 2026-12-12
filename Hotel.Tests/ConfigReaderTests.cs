using Hotel.Core.Data.Configuration;
using Xunit;

namespace Hotel.Tests;

public class ConfigReaderTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "hotel-config-tests-" + Guid.NewGuid());

    public ConfigReaderTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }

    private string WriteConfig(string json)
    {
        string path = Path.Combine(_folder, "appsettings.json");
        File.WriteAllText(path, json);
        return path;
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults()
    {
        AppConfig config = ConfigReader.Load(Path.Combine(_folder, "nope.json"));

        Assert.Equal("Json", config.Storage.Type);
        Assert.Equal("data", config.Storage.Path);
    }

    [Fact]
    public void Load_ReadsStorageSection()
    {
        string path = WriteConfig("""{ "Storage": { "Type": "Xml", "Path": "mydata" }, "LogFile": "x.log" }""");

        AppConfig config = ConfigReader.Load(path);

        Assert.Equal("Xml", config.Storage.Type);
        Assert.Equal("mydata", config.Storage.Path);
        Assert.Equal("x.log", config.LogFile);
    }

    [Fact]
    public void Load_CorruptedFile_ReturnsDefaults()
    {
        string path = WriteConfig("{ це не json");

        AppConfig config = ConfigReader.Load(path);

        Assert.Equal("Json", config.Storage.Type);
    }

    [Fact]
    public void Load_NullOrEmptyStorage_FallsBackToDefaults()
    {
        AppConfig nullSection = ConfigReader.Load(WriteConfig("""{ "Storage": null }"""));
        AppConfig emptyFields = ConfigReader.Load(WriteConfig("""{ "Storage": { "Type": "", "Path": " " } }"""));

        Assert.Equal("Json", nullSection.Storage.Type);
        Assert.Equal("data", emptyFields.Storage.Path);
    }
}
