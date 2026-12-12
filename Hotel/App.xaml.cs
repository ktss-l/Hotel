using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using Hotel.Core.Data.Configuration;
using Hotel.Core.Data.Interfaces;
using Hotel.Core.Data.Managers;
using Hotel.Core.Data.Models;
using Hotel.Core.Data.Repositories;
using Hotel.Core.Logging;
using Hotel.ViewModels;
using Hotel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel;

/// <summary>Точка входу WPF-застосунку. Тут налаштовується DI-контейнер: усі залежності реєструються в одному місці.</summary>
public partial class App : Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        // Дати, числа й DatePicker беруть формат із налаштувань Windows (українська мова, кома в десяткових числах).
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        base.OnStartup(e);

        _services = ConfigureServices();

        ILogService log = _services.GetRequiredService<ILogService>();
        log.Info("Застосунок запущено.");

        DispatcherUnhandledException += (_, args) =>
        {
            log.Error("Необроблений виняток", args.Exception);
            MessageBox.Show(args.Exception.Message, "Несподівана помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        try
        {
            _services.GetRequiredService<UnitManager>().SeedIfEmpty();
        }
        catch (StorageException ex)
        {
            log.Error("Не вдалося записати початкові дані.", ex);
        }

        _services.GetRequiredService<MainWindow>().Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }

    /// <summary>Реєстрація сервісів: конфігурація → логер → репозиторії → менеджери → ViewModel → вікно.</summary>
    private static ServiceProvider ConfigureServices()
    {
        string baseDir = AppContext.BaseDirectory;
        AppConfig config = ConfigReader.Load(Path.Combine(baseDir, "appsettings.json"));
        string dataFolder = Path.Combine(baseDir, config.Storage.Path);

        var services = new ServiceCollection();

        services.AddSingleton(config);
        services.AddSingleton<ILogService>(_ => new FileLogger(Path.Combine(baseDir, config.LogFile)));

        // Тип сховища (Json / Xml / InMemory) береться з appsettings.json; решта коду бачить лише IRepository<T>.
        services.AddSingleton<IRepository<AccommodationUnit>>(sp =>
            RepositoryFactory.Create<AccommodationUnit>(config.Storage.Type, dataFolder, "units", sp.GetRequiredService<ILogService>()));
        services.AddSingleton<IRepository<Booking>>(sp =>
            RepositoryFactory.Create<Booking>(config.Storage.Type, dataFolder, "bookings", sp.GetRequiredService<ILogService>()));

        services.AddSingleton<UnitManager>();
        services.AddSingleton<BookingManager>();

        services.AddSingleton<UnitsViewModel>();
        services.AddSingleton<BookingsViewModel>();
        services.AddSingleton<LogViewModel>();
        services.AddSingleton<MainViewModel>();

        services.AddSingleton<MainWindow>();

        return services.BuildServiceProvider();
    }
}
