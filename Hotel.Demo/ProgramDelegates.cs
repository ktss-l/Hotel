using System.Text;
using Hotel.Core.Data.Models;
using Hotel.Core.Data.Repositories;
using Hotel.Core.Events;

namespace Hotel.Demo;

/// <summary>
/// Демонстрація ЛР 5. Запуск: dotnet run --project Hotel.Demo
/// Частина 1 — делегати, події, лямбди. Частина 2 — асинхронний репозиторій.
/// </summary>
public static class ProgramDelegates
{
    public static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        RunDelegatesDemo();
        await RunAsyncRepositoryDemo();
    }

    // ---------------------------------------------------------------- Частина 1

    private static void RunDelegatesDemo()
    {
        Console.WriteLine("=== ЧАСТИНА 1: делегати, події, лямбда ===");

        var publisher = new Publisher(new ConsoleLog());
        var a = new SubscriberA();
        var b = new SubscriberB();

        // Підписка (+=)
        publisher.OnNotify += a.HandleNotify;
        publisher.OnNotify += b.HandleNotify;
        publisher.OnNotify += message => Console.WriteLine($"Lambda received (OnNotify): {message}");

        publisher.DataReceived += a.HandleData;
        publisher.DataReceived += b.HandleData;
        publisher.DataReceived += (_, e) => Console.WriteLine($"Lambda DataReceived: \"{e.Data}\"");

        Console.WriteLine("\n--- Перший виклик: усі підписані; B кидає виняток, але інші все одно працюють ---");
        publisher.Notify("Нове бронювання створено");
        publisher.RaiseData("Гість Іван Петренко заселився в 101");

        // Відписка (-=)
        publisher.OnNotify -= a.HandleNotify;
        publisher.DataReceived -= a.HandleData;
        Console.WriteLine("\n--- SubscriberA відписано (-=): він більше не реагує ---");

        publisher.Notify("Бронювання скасовано");
        publisher.RaiseData("Гість Іван Петренко виселився");

        Console.WriteLine("\n--- Лямбда в LINQ ---");
        string[] messages = { "заселення", "виселення", "скасування", "оплата" };
        foreach (string m in messages.Where(x => x.Length > 8).Select(x => x.ToUpperInvariant()))
            Console.WriteLine(m);
    }

    // ---------------------------------------------------------------- Частина 2

    private static async Task RunAsyncRepositoryDemo()
    {
        Console.WriteLine("\n=== ЧАСТИНА 2: асинхронний IRepository ===");

        string folder = Path.Combine(Path.GetTempPath(), "hotel-demo-" + Guid.NewGuid());
        string file = Path.Combine(folder, "units.json");

        try
        {
            var repository = new JsonRepository<AccommodationUnit>(file, new ConsoleLog());

            var room = new Room("101", 1, 2, 1000m, hasBalcony: true);
            var suite = new Suite("301", 3, 2, 2500m, hasJacuzzi: true);

            await repository.AddAsync(room);
            await repository.AddAsync(suite);
            Console.WriteLine($"AddAsync ×2 виконано, файл існує: {File.Exists(file)}");

            IEnumerable<AccommodationUnit> all = await repository.GetAllAsync();
            Console.WriteLine($"GetAllAsync: {all.Count()} запис(и)");

            AccommodationUnit? found = await repository.GetByIdAsync(room.Id);
            Console.WriteLine($"GetByIdAsync: {found?.GetDisplayInfo()}");

            room.BasePricePerNight = 1200m;
            bool updated = await repository.UpdateAsync(room);
            Console.WriteLine($"UpdateAsync: {updated}");

            bool removed = await repository.RemoveAsync(suite.Id);
            Console.WriteLine($"RemoveAsync: {removed}; залишилось {(await repository.GetAllAsync()).Count()}");

            // Скасування через CancellationToken
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            try
            {
                await repository.AddAsync(new Apartment("501", 5, 4, 3000m), cts.Token);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("AddAsync скасовано через CancellationToken (OperationCanceledException).");
            }

            Console.WriteLine($"Після скасування записів: {(await repository.GetAllAsync()).Count()} (апартаменти не додано)");
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }
    }
}
