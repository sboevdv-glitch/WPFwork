using BoardGameJournal.Servisy;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BoardGameJournal.ModeliEkranov;

/// <summary>
/// Главная ViewModel: создаёт экраны разделов по запросу и хранит текущий экран.
/// Экраны не знают друг о друге, переходы передаются им колбэками.
/// </summary>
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

    // Значение совпадает с пунктом бокового меню; карточка игры и редактор
    // встречи подсвечивают тот же раздел, из которого открыты.
    [ObservableProperty]
    private string _currentSection = "Каталог";

    [ObservableProperty]
    private BazovayaViewModel? _currentViewModel;

    // Свойства для подсветки кнопок меню в XAML.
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

    /// <summary>Открывает каталог; с параметром сразу запускает редактирование игры.</summary>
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

    // Карточка игры умеет вернуться в каталог, открыть редактирование
    // и перейти к созданию встречи или к существующей записи.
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

    // После сохранения или отмены редактор возвращает пользователя в историю.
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

    // CurrentSection меняется через генератор свойств CommunityToolkit,
    // поэтому производные флаги подсветки обновляем в partial-методе.
    partial void OnCurrentSectionChanged(string value)
    {
        OnPropertyChanged(nameof(IsCatalogActive));
        OnPropertyChanged(nameof(IsSessionsActive));
        OnPropertyChanged(nameof(IsPlayersActive));
        OnPropertyChanged(nameof(IsCategoriesActive));
        OnPropertyChanged(nameof(IsStatisticsActive));
    }
}
