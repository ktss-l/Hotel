using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Hotel.ViewModels;

/// <summary>Базовий клас усіх ViewModel: повідомляє інтерфейс про зміну властивостей (INotifyPropertyChanged).</summary>
public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Спрацьовує, коли ViewModel змінила дані (додала, змінила, видалила), щоб інші вкладки оновилися.</summary>
    public event EventHandler? DataChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    protected void RaiseDataChanged() => DataChanged?.Invoke(this, EventArgs.Empty);

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(name);
        return true;
    }
}
