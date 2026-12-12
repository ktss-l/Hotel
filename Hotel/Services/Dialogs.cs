using System.Windows;
using Microsoft.Win32;

namespace Hotel.Services;

/// <summary>Прості діалоги (підтвердження, вибір файлу). Усе, що пов'язано з вікнами Windows, зібрано тут, а не розкидано по ViewModel.</summary>
public static class Dialogs
{
    public static bool Confirm(string message, string title = "Підтвердження") =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    /// <returns>Шлях до файлу або null, якщо користувач натиснув «Скасувати».</returns>
    public static string? PickCsvSavePath(string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Експорт бронювань",
            FileName = defaultFileName,
            DefaultExt = ".csv",
            Filter = "CSV-файли (*.csv)|*.csv"
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
