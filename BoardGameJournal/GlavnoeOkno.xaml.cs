using System.Windows;

namespace BoardGameJournal;

/// <summary>
/// Главное окно приложения с боковым меню. Данные экранов приходят из DataContext,
/// который назначает Prilozhenie при запуске.
/// </summary>
public partial class GlavnoeOkno : Window
{
    public GlavnoeOkno()
    {
        InitializeComponent();
    }
}
