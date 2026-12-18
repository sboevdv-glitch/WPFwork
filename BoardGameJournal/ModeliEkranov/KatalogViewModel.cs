using System.Collections.ObjectModel;
using BoardGameJournal.Servisy;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BoardGameJournal.ModeliEkranov;

/// <summary>
/// Каталог игр: фильтры, поиск, встроенный редактор игры и архивирование.
/// </summary>
public partial class KatalogViewModel : BazovayaViewModel
{
    private readonly IgryService _gameService;
    private readonly KategoriiService _categoryService;
    private readonly IDialogiService _dialogService;
    private readonly Func<int, Task> _openCard;
    private readonly Func<int?, Task> _newSession;
    private readonly int? _initialEditGameId;

    // null означает создание новой игры, число - редактирование существующей.
    private int? _editingGameId;

    public KatalogViewModel(
        IgryService gameService,
        KategoriiService categoryService,
        IDialogiService dialogService,
        Func<int, Task> openCard,
        Func<int?, Task> newSession,
        int? initialEditGameId = null)
    {
        _gameService = gameService;
        _categoryService = categoryService;
        _dialogService = dialogService;
        _openCard = openCard;
        _newSession = newSession;
        _initialEditGameId = initialEditGameId;
    }

    // Список игр после фильтрации и поиска.
    public ObservableCollection<ElementSpiskaIgry> Games { get; } = new();

    // Категории для выпадающего фильтра и для редактора игры.
    public ObservableCollection<VariantKategorii> CategoryFilters { get; } = new();

    public ObservableCollection<VariantKategorii> EditorCategories { get; } = new();

    [ObservableProperty]
    private ElementSpiskaIgry? _selectedGame;

    [ObservableProperty]
    private VariantKategorii? _selectedCategoryFilter;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _showArchived;

    [ObservableProperty]
    private bool _isEditorOpen;

    [ObservableProperty]
    private string _editorHeading = "Новая игра";

    // Поля формы редактирования намеренно строковые: так можно показать
    // ошибку ввода, не блокируя набор чисел в TextBox.
    [ObservableProperty]
    private string _formTitle = string.Empty;

    [ObservableProperty]
    private int? _formCategoryId;

    [ObservableProperty]
    private string _formMinPlayers = "2";

    [ObservableProperty]
    private string _formMaxPlayers = "4";

    [ObservableProperty]
    private string _formDuration = "60";

    [ObservableProperty]
    private string _formDescription = string.Empty;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasGames => Games.Count > 0;

    public bool HasNoGames => Games.Count == 0;

    /// <summary>
    /// Загружает категории и игры, а если экран открыт для правки,
    /// находит нужную игру и сразу открывает редактор.
    /// </summary>
    public async Task InitializeAsync()
    {
        await LoadCategoriesAsync();

        // Архивную игру ищем только после явного включения фильтра.
        if (_initialEditGameId is int editId)
        {
            var details = await _gameService.GetDetailsAsync(editId);
            if (details?.IsArchived == true)
            {
                ShowArchived = true;
            }
        }

        await LoadGamesAsync();

        if (_initialEditGameId is int gameId)
        {
            var item = Games.FirstOrDefault(g => g.Id == gameId);
            if (item is not null)
            {
                SelectedGame = item;
                BeginEdit(item);
            }
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadCategoriesAsync();
        await LoadGamesAsync();
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        await LoadGamesAsync();
    }

    [RelayCommand]
    private void NewGame()
    {
        // Сбрасываем режим правки и подставляем разумные значения по умолчанию.
        _editingGameId = null;
        EditorHeading = "Новая игра";
        FormTitle = string.Empty;
        FormCategoryId = EditorCategories.FirstOrDefault()?.Id;
        FormMinPlayers = "2";
        FormMaxPlayers = "4";
        FormDuration = "60";
        FormDescription = string.Empty;
        ErrorMessage = string.Empty;
        IsEditorOpen = true;
    }

    [RelayCommand(CanExecute = nameof(CanEditGame))]
    private void EditGame()
    {
        if (SelectedGame is not null)
        {
            BeginEdit(SelectedGame);
        }
    }

    [RelayCommand]
    private void EditGameItem(ElementSpiskaIgry? item)
    {
        if (item is null)
        {
            return;
        }

        SelectedGame = item;
        BeginEdit(item);
    }

    [RelayCommand]
    private async Task SaveGameAsync()
    {
        // Сначала проверяем формат чисел в форме, затем бизнес-правила в сервисе.
        var errors = new List<string>();

        if (FormCategoryId is not > 0)
        {
            errors.Add("Выберите категорию игры.");
        }

        if (!int.TryParse(FormMinPlayers.Trim(), out var minPlayers))
        {
            errors.Add("Минимальное число игроков должно быть целым числом.");
        }

        if (!int.TryParse(FormMaxPlayers.Trim(), out var maxPlayers))
        {
            errors.Add("Максимальное число игроков должно быть целым числом.");
        }

        if (!int.TryParse(FormDuration.Trim(), out var duration))
        {
            errors.Add("Ожидаемая длительность должна быть целым числом минут.");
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

            var savedId = await _gameService.SaveAsync(new ZaprosSohraneniyaIgry(
                _editingGameId,
                FormCategoryId!.Value,
                FormTitle,
                minPlayers,
                maxPlayers,
                duration,
                FormDescription));

            // После сохранения закрываем редактор и выделяем сохранённую строку.
            IsEditorOpen = false;
            await LoadGamesAsync();
            SelectedGame = Games.FirstOrDefault(g => g.Id == savedId) ?? SelectedGame;
        }
        catch (OshibkaProverki ex)
        {
            // Ошибки бизнес-правил показываем прямо в форме, а не отдельным окном.
            ErrorMessage = FormatErrors(ex.Errors);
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

    [RelayCommand]
    private void CancelEdit()
    {
        IsEditorOpen = false;
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private async Task OpenCardAsync(ElementSpiskaIgry? item)
    {
        if (item is not null)
        {
            await _openCard(item.Id);
        }
    }

    [RelayCommand]
    private async Task NewSessionAsync(ElementSpiskaIgry? item)
    {
        await _newSession(item?.Id);
    }

    [RelayCommand]
    private async Task ToggleArchiveAsync(ElementSpiskaIgry? item)
    {
        if (item is null)
        {
            return;
        }

        try
        {
            // При архивировании спрашиваем подтверждение, возврат из архива делаем сразу.
            if (!item.IsArchived)
            {
                var confirmed = _dialogService.Confirm(
                    "Архивирование игры",
                    $"Скрыть «{item.Title}» из нового выбора? История встреч сохранится.");

                if (!confirmed)
                {
                    return;
                }
            }

            await _gameService.SetArchivedAsync(item.Id, !item.IsArchived);
            await LoadGamesAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    // Заполняет форму данными выбранной строки каталога.
    private void BeginEdit(ElementSpiskaIgry item)
    {
        _editingGameId = item.Id;
        EditorHeading = "Редактирование игры";
        FormTitle = item.Title;
        FormCategoryId = item.CategoryId;
        FormMinPlayers = item.MinPlayers.ToString();
        FormMaxPlayers = item.MaxPlayers.ToString();
        FormDuration = item.ExpectedDurationMinutes.ToString();
        FormDescription = item.Description ?? string.Empty;
        ErrorMessage = string.Empty;
        IsEditorOpen = true;
    }

    // Перезагружает категории, сохраняя выбранный фильтр и категорию в форме.
    private async Task LoadCategoriesAsync()
    {
        var categories = await _categoryService.GetAllAsync();

        var selectedFilterId = SelectedCategoryFilter?.Id ?? 0;
        CategoryFilters.Clear();
        // Строка с Id = 0 означает «Все категории».
        CategoryFilters.Add(new VariantKategorii(0, "Все категории", 0));
        foreach (var category in categories)
        {
            CategoryFilters.Add(category);
        }

        SelectedCategoryFilter = CategoryFilters.FirstOrDefault(c => c.Id == selectedFilterId)
                                 ?? CategoryFilters[0];

        var selectedEditorId = FormCategoryId;
        EditorCategories.Clear();
        foreach (var category in categories)
        {
            EditorCategories.Add(category);
        }

        // Если выбранную категорию удалили, форма переходит на первую доступную.
        if (selectedEditorId is int editorId && EditorCategories.All(c => c.Id != editorId))
        {
            FormCategoryId = EditorCategories.FirstOrDefault()?.Id;
        }
    }

    // Загружает каталог по текущим фильтрам и старается сохранить выделение.
    private async Task LoadGamesAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var selectedId = SelectedGame?.Id;
            var categoryId = SelectedCategoryFilter is { Id: > 0 } filter ? filter.Id : (int?)null;
            var items = await _gameService.GetCatalogAsync(ShowArchived, SearchText, categoryId);

            Games.Clear();
            foreach (var item in items)
            {
                Games.Add(item);
            }

            SelectedGame = Games.FirstOrDefault(g => g.Id == selectedId);

            OnPropertyChanged(nameof(HasGames));
            OnPropertyChanged(nameof(HasNoGames));
            EditGameCommand.NotifyCanExecuteChanged();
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

    private bool CanEditGame() => SelectedGame is not null;

    partial void OnSelectedGameChanged(ElementSpiskaIgry? value)
    {
        EditGameCommand.NotifyCanExecuteChanged();
    }

    partial void OnErrorMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasError));
    }

    // Каждая ошибка выводится с новой строки и маркером списка.
    private static string FormatErrors(IEnumerable<string> errors)
    {
        return string.Join(Environment.NewLine, errors.Select(e => "• " + e));
    }
}
