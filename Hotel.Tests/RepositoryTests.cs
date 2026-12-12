using Hotel.Core.Data.Models;
using Hotel.Core.Data.Repositories;
using Hotel.Core.Logging;
using Xunit;

namespace Hotel.Tests;

public class RepositoryTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "hotel-tests-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }

    private static void FillWithOneOfEachType(InMemoryRepository<AccommodationUnit> repository)
    {
        repository.Add(new Room { Number = "1", Capacity = 2, BasePricePerNight = 100m, HasBalcony = true });
        repository.Add(new Suite { Number = "2", Capacity = 2, BasePricePerNight = 200m, HasJacuzzi = true });
        repository.Add(new Apartment { Number = "3", Capacity = 4, BasePricePerNight = 300m, HasKitchen = true });
    }

    private static void AssertTypesPreserved(IReadOnlyList<AccommodationUnit> items)
    {
        Assert.Equal(3, items.Count);
        Assert.IsType<Room>(items[0]);
        Assert.IsType<Suite>(items[1]);
        Assert.IsType<Apartment>(items[2]);
        Assert.True(((Room)items[0]).HasBalcony);
    }

    [Fact]
    public void Json_RoundTrip_PreservesDerivedTypes()
    {
        string path = Path.Combine(_folder, "units.json");

        FillWithOneOfEachType(new JsonRepository<AccommodationUnit>(path, new NullLogger()));
        var reloaded = new JsonRepository<AccommodationUnit>(path, new NullLogger());

        AssertTypesPreserved(reloaded.GetAll());
    }

    [Fact]
    public void Xml_RoundTrip_PreservesDerivedTypes()
    {
        string path = Path.Combine(_folder, "units.xml");

        FillWithOneOfEachType(new XmlRepository<AccommodationUnit>(path, new NullLogger()));
        var reloaded = new XmlRepository<AccommodationUnit>(path, new NullLogger());

        AssertTypesPreserved(reloaded.GetAll());
    }

    [Fact]
    public void Json_Update_IsPersistedToFile()
    {
        string path = Path.Combine(_folder, "units.json");
        var repository = new JsonRepository<AccommodationUnit>(path, new NullLogger());
        var room = new Room { Number = "1", Capacity = 2, BasePricePerNight = 100m };
        repository.Add(room);

        room.BasePricePerNight = 250m;
        room.IsOutOfService = true;
        Assert.True(repository.Update(room));

        var reloaded = new JsonRepository<AccommodationUnit>(path, new NullLogger()).GetAll().Single();
        Assert.Equal(250m, reloaded.BasePricePerNight);
        Assert.True(reloaded.IsOutOfService);
    }

    [Fact]
    public void Json_Booking_RoundTrip_KeepsStatusAndGuestContact()
    {
        string path = Path.Combine(_folder, "bookings.json");
        new JsonRepository<Booking>(path, new NullLogger()).Add(new Booking
        {
            GuestName = "Іван Петренко", GuestPhone = "+380501112233", Status = BookingStatus.CheckedIn, Notes = "поверх вище"
        });

        Booking loaded = new JsonRepository<Booking>(path, new NullLogger()).GetAll().Single();

        Assert.Equal("Іван Петренко", loaded.GuestName);
        Assert.Equal("+380501112233", loaded.GuestPhone);
        Assert.Equal(BookingStatus.CheckedIn, loaded.Status);
        Assert.Equal("поверх вище", loaded.Notes);
    }

    [Fact]
    public void LegacyBookingJson_WithoutNewFields_LoadsAsConfirmed()
    {
        string path = Path.Combine(_folder, "bookings.json");
        FileStorage.Write(path, "[{\"Id\":\"11111111-1111-1111-1111-111111111111\",\"GuestName\":\"Старий\",\"Guests\":1}]");

        Booking loaded = new JsonRepository<Booking>(path, new NullLogger()).GetAll().Single();

        Assert.Equal(BookingStatus.Confirmed, loaded.Status);
        Assert.Equal(string.Empty, loaded.GuestPhone);
    }

    [Fact]
    public void Xml_Booking_RoundTrip_KeepsStatus()
    {
        string path = Path.Combine(_folder, "bookings.xml");
        new XmlRepository<Booking>(path, new NullLogger()).Add(new Booking { GuestName = "Іван", Status = BookingStatus.Cancelled });

        Booking loaded = new XmlRepository<Booking>(path, new NullLogger()).GetAll().Single();

        Assert.Equal(BookingStatus.Cancelled, loaded.Status);
    }

    [Fact]
    public void CorruptedJson_StartsEmpty_InsteadOfCrashing()
    {
        string path = Path.Combine(_folder, "units.json");
        FileStorage.Write(path, "{ це не json");

        var repository = new JsonRepository<AccommodationUnit>(path, new NullLogger());

        Assert.Empty(repository.GetAll());
    }

    [Fact]
    public void RepositoryFactory_ReturnsRequestedImplementation()
    {
        var json = RepositoryFactory.Create<AccommodationUnit>("json", _folder, "u", new NullLogger());
        var xml = RepositoryFactory.Create<AccommodationUnit>("xml", _folder, "u", new NullLogger());
        var memory = RepositoryFactory.Create<AccommodationUnit>("memory", _folder, "u", new NullLogger());

        Assert.IsType<JsonRepository<AccommodationUnit>>(json);
        Assert.IsType<XmlRepository<AccommodationUnit>>(xml);
        Assert.IsType<InMemoryRepository<AccommodationUnit>>(memory);
    }
}
