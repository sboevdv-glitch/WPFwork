using BoardGameJournal.Servisy;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BoardGameJournal.ModeliEkranov;

public partial class GlavnayaViewModel : BazovayaViewModel
{
    private readonly IgryService _gameService;
    private readonly KategoriiService _categoryService;
    private readonly IgrokiService _playerService;
    private readonly VstrechiService _sessionService;
    private readonly StatistikaService _statisticsService;
    private readonly IDialogiService _dialogService;

    public GlavnayaViewModel(
        IgryService gameService,
        KategoriiService categoryService,
        IgrokiService playerService,
        VstrechiService sessionService,
        StatistikaService statisticsService,
        IDialogiService dialogService)
    {
        _gameService = gameService;
        _categoryService = categoryService;
        _playerService = playerService;
        _sessionService = sessionService;
        _statisticsService = statisticsService;
        _dialogService = dialogService;
    }

    [ObservableProperty]
    private BazovayaViewModel? _currentViewModel;

    [ObservableProperty]
    private string _currentSection = "Каталог";

    public bool IsCatalogActive => CurrentSection is "Каталог" or "Карточка игры";

    public bool IsSessionsActive => CurrentSection is "История встреч" or "Редактор встречи";

    public bool IsPlayersActive => CurrentSection == "Игроки";

    public bool IsCategoriesActive => CurrentSection == "Категории";

    public bool IsStatisticsActive => CurrentSection == "Статистика";

    public Task InitializeAsync() => OpenCatalogAsync();

    [RelayCommand]
    private Task ShowCatalogAsync() => OpenCatalogAsync();

    [RelayCommand]
    private Task ShowSessionsAsync() => OpenSessionsAsync();

    [RelayCommand]
    private Task ShowPlayersAsync() => OpenPlayersAsync();

    [RelayCommand]
    private Task ShowCategoriesAsync() => OpenCategoriesAsync();

    [RelayCommand]
    private Task ShowStatisticsAsync() => OpenStatisticsAsync();

    private async Task OpenCatalogAsync(int? editGameId = null)
    {
        CurrentSection = "Каталог";
        var viewModel = new KatalogViewModel(
            _gameService,
            _categoryService,
            _dialogService,
            OpenGameCardAsync,
            gameId => OpenSessionEditorAsync(null, gameId),
            editGameId);

        CurrentViewModel = viewModel;
        await viewModel.InitializeAsync();
    }

    private async Task OpenGameCardAsync(int gameId)
    {
        CurrentSection = "Карточка игры";
        var viewModel = new KartochkaIgryViewModel(
            _gameService,
            _sessionService,
            _dialogService,
            gameId,
            onBack: () => OpenCatalogAsync(),
            onEdit: () => OpenCatalogAsync(gameId),
            onNewSession: () => OpenSessionEditorAsync(null, gameId),
            onOpenSession: id => OpenSessionEditorAsync(id, null));

        CurrentViewModel = viewModel;
        await viewModel.InitializeAsync();
    }

    private async Task OpenSessionsAsync()
    {
        CurrentSection = "История встреч";
        var viewModel = new VstrechiViewModel(
            _sessionService,
            _gameService,
            _playerService,
            _dialogService,
            id => OpenSessionEditorAsync(id, null),
            () => OpenSessionEditorAsync(null, null));

        CurrentViewModel = viewModel;
        await viewModel.InitializeAsync();
    }

    private async Task OpenSessionEditorAsync(int? sessionId, int? gameId)
    {
        CurrentSection = "История встреч";
        var viewModel = new RedaktorVstrechiViewModel(
            _sessionService,
            _gameService,
            _playerService,
            _dialogService,
            sessionId,
            gameId,
            onSaved: OpenSessionsAsync,
            onCancel: OpenSessionsAsync);

        CurrentViewModel = viewModel;
        await viewModel.InitializeAsync();
    }

    private async Task OpenPlayersAsync()
    {
        CurrentSection = "Игроки";
        var viewModel = new IgrokiViewModel(
            _playerService,
            _dialogService);

        CurrentViewModel = viewModel;
        await viewModel.InitializeAsync();
    }

    private async Task OpenCategoriesAsync()
    {
        CurrentSection = "Категории";
        var viewModel = new KategoriiViewModel(
            _categoryService,
            _dialogService);

        CurrentViewModel = viewModel;
        await viewModel.InitializeAsync();
    }

    private async Task OpenStatisticsAsync()
    {
        CurrentSection = "Статистика";
        var viewModel = new StatistikaViewModel(_statisticsService);

        CurrentViewModel = viewModel;
        await viewModel.InitializeAsync();
    }

    partial void OnCurrentSectionChanged(string value)
    {
        OnPropertyChanged(nameof(IsCatalogActive));
        OnPropertyChanged(nameof(IsSessionsActive));
        OnPropertyChanged(nameof(IsPlayersActive));
        OnPropertyChanged(nameof(IsCategoriesActive));
        OnPropertyChanged(nameof(IsStatisticsActive));
    }
}
