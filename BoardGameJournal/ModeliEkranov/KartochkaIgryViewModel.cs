using System.Collections.ObjectModel;
using BoardGameJournal.Servisy;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BoardGameJournal.ModeliEkranov;

/// <summary>Карточка игры: описание, история встреч и переходы к действиям.</summary>
public partial class KartochkaIgryViewModel : BazovayaViewModel
{
    private readonly IgryService _gameService;
    private readonly VstrechiService _sessionService;
    private readonly IDialogiService _dialogService;
    private readonly int _gameId;
    private readonly Func<Task> _onBack;
    private readonly Func<Task> _onEdit;
    private readonly Func<Task> _onNewSession;
    private readonly Func<int, Task> _onOpenSession;

    public KartochkaIgryViewModel(
        IgryService gameService,
        VstrechiService sessionService,
        IDialogiService dialogService,
        int gameId,
        Func<Task> onBack,
        Func<Task> onEdit,
        Func<Task> onNewSession,
        Func<int, Task> onOpenSession)
    {
        _gameService = gameService;
        _sessionService = sessionService;
        _dialogService = dialogService;
        _gameId = gameId;
        _onBack = onBack;
        _onEdit = onEdit;
        _onNewSession = onNewSession;
        _onOpenSession = onOpenSession;
    }

    public ObservableCollection<ElementKartochkiVstrechi> Sessions { get; } = new();

    [ObservableProperty]
    private ElementSpiskaIgry? _game;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasSessions => Sessions.Count > 0;

    public bool HasNoSessions => Sessions.Count == 0;

    /// <summary>Загружает данные игры и список её встреч.</summary>
    public async Task InitializeAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            Game = await _gameService.GetDetailsAsync(_gameId);
            if (Game is null)
            {
                // Экран мог остаться в истории навигации после удаления игры из базы.
                ErrorMessage = "Игра не найдена.";
                return;
            }

            Sessions.Clear();
            var items = await _sessionService.GetForGameAsync(_gameId);
            foreach (var item in items)
            {
                Sessions.Add(item);
            }

            OnPropertyChanged(nameof(HasSessions));
            OnPropertyChanged(nameof(HasNoSessions));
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

    // Кнопки карточки не переключают экран напрямую: переходы переданы из главной ViewModel.
    [RelayCommand]
    private Task BackAsync() => _onBack();

    [RelayCommand]
    private Task EditGameAsync() => _onEdit();

    [RelayCommand]
    private Task NewSessionAsync() => _onNewSession();

    [RelayCommand]
    private Task OpenSessionAsync(ElementKartochkiVstrechi? item)
    {
        return item is null ? Task.CompletedTask : _onOpenSession(item.Id);
    }

    [RelayCommand]
    private async Task ToggleArchiveAsync()
    {
        if (Game is null)
        {
            return;
        }

        try
        {
            // Подтверждаем только архивирование, возврат из архива не требует вопроса.
            if (!Game.IsArchived)
            {
                var confirmed = _dialogService.Confirm(
                    "Архивирование игры",
                    $"Скрыть «{Game.Title}» из нового выбора? История встреч сохранится.");

                if (!confirmed)
                {
                    return;
                }
            }

            await _gameService.SetArchivedAsync(Game.Id, !Game.IsArchived);
            await InitializeAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    partial void OnErrorMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasError));
    }
}
