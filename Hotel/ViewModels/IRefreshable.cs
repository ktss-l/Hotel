namespace Hotel.ViewModels;

/// <summary>Вкладка, яка вміє перечитати дані зі сховища (коли їх змінила інша вкладка).</summary>
public interface IRefreshable
{
    void Refresh();
}
