using System.Collections.ObjectModel;
using System.Globalization;
using BoardGameJournal.Servisy;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BoardGameJournal.ModeliEkranov;

/// <summary>
/// Редактор встречи: загрузка записи или новой формы, работа с составом
/// и проверка введённых значений до сохранения.
/// </summary>
public partial class RedaktorVstrechiViewModel : BazovayaViewModel
{
    private readonly VstrechiService _sessionService;
    private readonly IgryService _gameService;
    private readonly IgrokiService _playerService;
    private readonly IDialogiService _dialogService;
    private readonly int? _sessionId;
    private readonly int? _preselectedGameId;
    private readonly Func<Task> _onSaved;
    private readonly Func<Task> _onCancel;
    // В выпадающем списке только активные игроки: архивных нельзя добавлять в новые встречи.
    private readonly List<VariantIgroka> _allActivePlayers = new();

    // Для редактирования запоминаем исходную игру и снимок диапазона из базы,
    // чтобы при сохранении той же игры проверять состав по старым правилам.
    private int _loadedGameId;
    private int? _snapshotMin;
    private int? _snapshotMax;

    // Диапазон, который действует в форме сейчас: либо снимок, либо правила выбранной игры.
    private int _effectiveMin;
    private int _effectiveMax;

    public RedaktorVstrechiViewModel(
        VstrechiService sessionService,
        IgryService gameService,
        IgrokiService playerService,
        IDialogiService dialogService,
        int? sessionId,
        int? preselectedGameId,
        Func<Task> onSaved,
        Func<Task> onCancel)
    {
        _sessionService = sessionService;
        _gameService = gameService;
        _playerService = playerService;
        _dialogService = dialogService;
        _sessionId = sessionId;
        _preselectedGameId = preselectedGameId;
        _onSaved = onSaved;
        _onCancel = onCancel;
    }

    public ObservableCollection<VariantIgry> Games { get; } = new();

    public ObservableCollection<VariantIgroka> AvailablePlayers { get; } = new();

    public ObservableCollection<StrokaUchastnikaViewModel> Participants { get; } = new();

    [ObservableProperty]
    private VariantIgry? _selectedGame;

    [ObservableProperty]
    private DateTime? _playedDate = DateTime.Today;

    [ObservableProperty]
    private string _timeText = DateTime.Now.ToString("HH:mm");

    [ObservableProperty]
    private string _durationText = string.Empty;

    [ObservableProperty]
    private string _notes = string.Empty;

    [ObservableProperty]
    private VariantIgroka? _selectedAvailablePlayer;

    [ObservableProperty]
    private StrokaUchastnikaViewModel? _selectedParticipant;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _heading = "Новая встреча";

    [ObservableProperty]
    private string _rangeHint = string.Empty;

    [ObservableProperty]
    private string _participantsHint = string.Empty;

    public bool IsEditing => _sessionId.HasValue;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    /// <summary>
    /// Заполняет форму. Для существующей встречи разрешает оставить её игру,
    /// даже если та в архиве, и восстанавливает состав.
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            // Игры берём все, чтобы можно было показать исходную архивную игру,
            // а для нового выбора оставляем только активные.
            var allGames = await _gameService.GetOptionsAsync(includeArchived: true);
            _allActivePlayers.Clear();
            _allActivePlayers.AddRange(await _playerService.GetOptionsAsync(includeArchived: false));

            if (_sessionId is int id)
            {
                var data = await _sessionService.GetEditDataAsync(id)
                    ?? throw new OshibkaProverki("Запись встречи не найдена.");

                Heading = "Редактирование встречи";
                _loadedGameId = data.GameId;
                _snapshotMin = data.MinPlayersAtPlay;
                _snapshotMax = data.MaxPlayersAtPlay;

                // В списке оставляем все активные игры и текущую игру встречи.
                Games.Clear();
                foreach (var game in allGames.Where(g => !g.IsArchived || g.Id == data.GameId))
                {
                    Games.Add(game);
                }

                SelectedGame = Games.FirstOrDefault(g => g.Id == data.GameId);
                PlayedDate = data.PlayedAtLocal.Date;
                TimeText = data.PlayedAtLocal.ToString("HH:mm");
                DurationText = data.DurationMinutes?.ToString() ?? string.Empty;
                Notes = data.Notes ?? string.Empty;

                Participants.Clear();
                foreach (var participant in data.Participants)
                {
                    Participants.Add(new StrokaUchastnikaViewModel(
                        participant.PlayerId,
                        participant.DisplayName,
                        participant.Nickname,
                        participant.IsArchived,
                        participant.Score,
                        participant.IsWinner));
                }
            }
            else
            {
                // Для новой встречи игра может быть выбрана заранее, например из карточки.
                Heading = "Новая встреча";
                Games.Clear();
                foreach (var game in allGames.Where(g => !g.IsArchived))
                {
                    Games.Add(game);
                }

                SelectedGame = Games.FirstOrDefault(g => g.Id == _preselectedGameId)
                               ?? Games.FirstOrDefault();
            }

            RefreshAvailablePlayers();
            UpdateEffectiveRange();
            UpdateHints();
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

    [RelayCommand(CanExecute = nameof(CanAddParticipant))]
    private void AddParticipant()
    {
        if (SelectedAvailablePlayer is null)
        {
            return;
        }

        // Повтор игрока ловим сразу, чтобы не доводить до ошибки сервиса.
        if (Participants.Any(p => p.PlayerId == SelectedAvailablePlayer.Id))
        {
            ErrorMessage = "Этот игрок уже добавлен в состав.";
            return;
        }

        Participants.Add(new StrokaUchastnikaViewModel(
            SelectedAvailablePlayer.Id,
            SelectedAvailablePlayer.DisplayName,
            SelectedAvailablePlayer.Nickname,
            isArchived: false,
            score: null,
            isWinner: false));

        ErrorMessage = string.Empty;
        SelectedAvailablePlayer = null;
        RefreshAvailablePlayers();
        UpdateHints();
    }

    [RelayCommand(CanExecute = nameof(CanRemoveParticipant))]
    private void RemoveParticipant()
    {
        if (SelectedParticipant is null)
        {
            return;
        }

        Participants.Remove(SelectedParticipant);
        SelectedParticipant = null;
        RefreshAvailablePlayers();
        UpdateHints();
    }

    [RelayCommand]
    private void RemoveParticipantItem(StrokaUchastnikaViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        Participants.Remove(item);
        if (ReferenceEquals(SelectedParticipant, item))
        {
            SelectedParticipant = null;
        }

        RefreshAvailablePlayers();
        UpdateHints();
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        // Сначала проверяем строковые поля формы, затем передаём данные в сервис,
        // где проверяются бизнес-правила и состав.
        var errors = new List<string>();

        if (SelectedGame is null)
        {
            errors.Add("Выберите игру.");
        }

        if (PlayedDate is null)
        {
            errors.Add("Выберите дату встречи.");
        }

        // Время вводится текстом, поэтому принимаем и текущую, и инвариантную культуру.
        var timeParsed = TimeSpan.TryParse(TimeText.Trim(), CultureInfo.CurrentCulture, out var time)
                         || TimeSpan.TryParse(TimeText.Trim(), CultureInfo.InvariantCulture, out time);

        if (!timeParsed || time < TimeSpan.Zero || time >= TimeSpan.FromDays(1))
        {
            errors.Add("Время должно быть в формате ЧЧ:ММ, например 18:30.");
        }

        // Пустая длительность допустима, тогда в базу запишется null.
        int? duration = null;
        if (!string.IsNullOrWhiteSpace(DurationText))
        {
            if (!int.TryParse(DurationText.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var parsedDuration))
            {
                errors.Add("Длительность должна быть целым числом минут.");
            }
            else
            {
                duration = parsedDuration;
            }
        }

        // Пустые очки означают «не записано» и передаются как null.
        var participantInputs = new List<VvodUchastnika>();
        foreach (var participant in Participants)
        {
            int? score = null;
            if (!string.IsNullOrWhiteSpace(participant.ScoreText))
            {
                if (!int.TryParse(participant.ScoreText.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var parsedScore))
                {
                    errors.Add($"Очки игрока «{participant.DisplayName}» должны быть целым числом.");
                }
                else
                {
                    score = parsedScore;
                }
            }

            participantInputs.Add(new VvodUchastnika(participant.PlayerId, score, participant.IsWinner));
        }

        if (errors.Count > 0)
        {
            ErrorMessage = FormatErrors(errors);
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            // Дата и время из формы считаются местными; в UTC их переведёт сервис.
            var playedAtLocal = PlayedDate!.Value.Date + time;
            await _sessionService.SaveAsync(new ZaprosSohraneniyaVstrechi
            {
                Id = _sessionId,
                GameId = SelectedGame!.Id,
                PlayedAtLocal = playedAtLocal,
                DurationMinutes = duration,
                Notes = Notes,
                Participants = participantInputs
            });

            _dialogService.ShowInfo(
                "Сохранено",
                IsEditing ? "Запись встречи обновлена." : "Встреча добавлена в журнал.");

            await _onSaved();
        }
        catch (OshibkaProverki ex)
        {
            ErrorMessage = FormatErrors(ex.Errors);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError("Не удалось сохранить встречу", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task CancelAsync() => _onCancel();

    private bool CanAddParticipant() => SelectedAvailablePlayer is not null;

    private bool CanRemoveParticipant() => SelectedParticipant is not null;

    // В список доступных попадают только те, кого ещё нет в составе.
    private void RefreshAvailablePlayers()
    {
        var selectedIds = Participants.Select(p => p.PlayerId).ToHashSet();

        AvailablePlayers.Clear();
        foreach (var player in _allActivePlayers
                     .Where(p => !selectedIds.Contains(p.Id))
                     .OrderBy(p => p.DisplayName))
        {
            AvailablePlayers.Add(player);
        }

        SelectedAvailablePlayer = null;
        UpdateHints();
    }

    // Снимок действует только пока выбрана исходная игра встречи.
    // После смены игры форма показывает и проверяет новые правила.
    private void UpdateEffectiveRange()
    {
        if (SelectedGame is null)
        {
            _effectiveMin = 0;
            _effectiveMax = 0;
            return;
        }

        if (_loadedGameId != 0 && SelectedGame.Id == _loadedGameId && _snapshotMin.HasValue && _snapshotMax.HasValue)
        {
            _effectiveMin = _snapshotMin.Value;
            _effectiveMax = _snapshotMax.Value;
        }
        else
        {
            _effectiveMin = SelectedGame.MinPlayers;
            _effectiveMax = SelectedGame.MaxPlayers;
        }
    }

    // Подсказки помогают набирать состав, не дожидаясь ошибки при сохранении.
    private void UpdateHints()
    {
        if (SelectedGame is null)
        {
            RangeHint = "Игра не выбрана.";
            ParticipantsHint = $"В составе: {Participants.Count}.";
            return;
        }

        RangeHint = _effectiveMin == _effectiveMax
            ? $"По правилам игры требуется {_effectiveMin} участник(ов)."
            : $"По правилам игры требуется от {_effectiveMin} до {_effectiveMax} участников.";

        ParticipantsHint = $"В составе: {Participants.Count}. Допустимо: {_effectiveMin}-{_effectiveMax}.";
    }

    partial void OnSelectedGameChanged(VariantIgry? value)
    {
        UpdateEffectiveRange();
        UpdateHints();
    }

    partial void OnSelectedAvailablePlayerChanged(VariantIgroka? value)
    {
        AddParticipantCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedParticipantChanged(StrokaUchastnikaViewModel? value)
    {
        RemoveParticipantCommand.NotifyCanExecuteChanged();
    }

    partial void OnErrorMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasError));
    }

    private static string FormatErrors(IEnumerable<string> errors)
    {
        return string.Join(Environment.NewLine, errors.Select(e => "• " + e));
    }
}
