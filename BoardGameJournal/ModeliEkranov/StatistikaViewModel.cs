using System.Collections.ObjectModel;
using BoardGameJournal.Servisy;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BoardGameJournal.ModeliEkranov;

/// <summary>Экран статистики: сводные числа и таблицы по играм и игрокам.</summary>
public partial class StatistikaViewModel : BazovayaViewModel
{
    private readonly StatistikaService _statisticsService;

    public StatistikaViewModel(StatistikaService statisticsService)
    {
        _statisticsService = statisticsService;
    }

    public ObservableCollection<StatistikaIgry> Games { get; } = new();

    public ObservableCollection<StatistikaIgroka> Players { get; } = new();

    [ObservableProperty]
    private int _totalGames;

    [ObservableProperty]
    private int _totalPlayers;

    [ObservableProperty]
    private int _totalSessions;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasGames => Games.Count > 0;

    public bool HasPlayers => Players.Count > 0;

    public Task InitializeAsync() => LoadAsync();

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();

    // Каждый раз запрашиваем свежий снимок: встречи могли изменить на других экранах.
    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var snapshot = await _statisticsService.GetSnapshotAsync();

            Games.Clear();
            foreach (var item in snapshot.Games)
            {
                Games.Add(item);
            }

            Players.Clear();
            foreach (var item in snapshot.Players)
            {
                Players.Add(item);
            }

            TotalGames = snapshot.TotalGames;
            TotalPlayers = snapshot.TotalPlayers;
            TotalSessions = snapshot.TotalSessions;

            OnPropertyChanged(nameof(HasGames));
            OnPropertyChanged(nameof(HasPlayers));
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnErrorMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasError));
    }
}
