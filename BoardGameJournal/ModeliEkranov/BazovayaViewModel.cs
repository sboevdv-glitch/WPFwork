using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BoardGameJournal.ModeliEkranov;

/// <summary>
/// Базовый класс экранов: общее состояние загрузки, ошибка и мелкие помощники.
/// </summary>
public abstract partial class BazovayaViewModel : ObservableObject
{
    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    partial void OnErrorMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasError));
    }

    // Несколько ошибок выводим построчно, каждую с маркером списка.
    protected static string FormatErrors(IEnumerable<string> errors)
    {
        return string.Join(Environment.NewLine, errors.Select(e => "• " + e));
    }
}

/// <summary>Замена содержимого ObservableCollection без пересоздания привязки.</summary>
public static class KollekciiViewModelExtensions
{
    public static void ReplaceWith<T>(this ObservableCollection<T> collection, IEnumerable<T> items)
    {
        collection.Clear();
        foreach (var item in items)
        {
            collection.Add(item);
        }
    }
}
