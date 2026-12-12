using Hotel.Commands;
using Hotel.Core.Data.Interfaces;
using Hotel.Core.Data.Repositories;

namespace Hotel.ViewModels;

/// <summary>Логіка вкладки «Журнал»: показує останні рядки файлу логу.</summary>
public class LogViewModel : ViewModelBase
{
    private const int MaxLines = 200;

    private readonly ILogService _log;
    private string _text = string.Empty;

    public LogViewModel(ILogService log)
    {
        _log = log;
        RefreshCommand = new RelayCommand(Refresh);
        Refresh();
    }

    public RelayCommand RefreshCommand { get; }

    public string Text
    {
        get => _text;
        private set => SetProperty(ref _text, value);
    }

    public void Refresh()
    {
        try
        {
            string? content = FileStorage.Read(_log.FilePath);
            if (string.IsNullOrEmpty(content))
            {
                Text = "Журнал порожній.";
                return;
            }

            string[] lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Text = string.Join(Environment.NewLine, lines.TakeLast(MaxLines));
        }
        catch (StorageException ex)
        {
            Text = "Не вдалося прочитати журнал: " + ex.Message;
        }
    }
}
