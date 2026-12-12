using Hotel.Core.Data.Configuration;

namespace Hotel.ViewModels;

/// <summary>Головна ViewModel: об'єднує ViewModel усіх вкладок і пов'язує їх між собою. Усі залежності приходять з DI-контейнера.</summary>
public class MainViewModel : ViewModelBase
{
    public MainViewModel(
        AppConfig config,
        UnitsViewModel units,
        BookingsViewModel bookings,
        LogViewModel log)
    {
        Title = config.HotelName;
        Units = units;
        Bookings = bookings;
        Log = log;

        // Зміни номера чи бронювання відображаються в інших частинах інтерфейсу та в журналі.
        var tabs = new ViewModelBase[] { Units, Bookings };
        foreach (ViewModelBase source in tabs)
        {
            source.DataChanged += (sender, _) =>
            {
                foreach (ViewModelBase tab in tabs)
                {
                    if (!ReferenceEquals(tab, sender) && tab is IRefreshable refreshable)
                        refreshable.Refresh();
                }

                Log.Refresh();
            };
        }
    }

    public string Title { get; }

    public UnitsViewModel Units { get; }

    public BookingsViewModel Bookings { get; }

    public LogViewModel Log { get; }
}
