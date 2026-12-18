using System.Windows;

namespace BoardGameJournal.Servisy;

/// <summary>Интерфейс диалогов, чтобы ViewModel можно было тестировать без окон.</summary>
public interface IDialogiService
{
    /// <summary>Задаёт вопрос да/нет; по умолчанию выбран отказ.</summary>
    bool Confirm(string title, string message);

    void ShowInfo(string title, string message);

    void ShowError(string title, string message);
}

public class DialogiService : IDialogiService
{
    public bool Confirm(string title, string message)
    {
        // Явно выбираем «Нет», чтобы случайное нажатие Enter не подтвердило удаление.
        return MessageBox.Show(
            message,
            title,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    public void ShowInfo(string title, string message)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public void ShowError(string title, string message)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
