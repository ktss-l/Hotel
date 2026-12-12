using System.Windows;
using Hotel.ViewModels;

namespace Hotel.Views;

public partial class MainWindow : Window
{
    /// <summary>ViewModel передається через конструктор (DI-контейнер створює вікно сам).</summary>
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
