using System.Collections.ObjectModel;
using BoardGameJournal.Servisy;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BoardGameJournal.ModeliEkranov;

/// <summary>Справочник игроков: поиск, фильтр архива, редактор и архивирование.</summary>
public partial class IgrokiViewModel : BazovayaViewModel
{
    private readonly IgrokiService _playerService;
    private readonly IDialogiService _dialogService;

    // null означает создание нового игрока, число - редактирование существующего.
    private int? _editingId;

    public IgrokiViewModel(IgrokiService playerService, IDialogiService dialogService)
    {
        _playerService = playerService;
        _dialogService = dialogService;
    }

    public ObservableCollection<ElementSpiskaIgrokov> Players { get; } = new();

    [ObservableProperty]
    private ElementSpiskaIgrokov? _selectedPlayer;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _showArchived;

    [ObservableProperty]
    private bool _isEditorOpen;

    [ObservableProperty]
    private string _editorHeading = "Новый игрок";

    [ObservableProperty]
    private string _formDisplayName = string.Empty;

    [ObservableProperty]
    private string _formNickname = string.Empty;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasPlayers => Players.Count > 0;

    public bool HasNoPlayers => Players.Count == 0;

    public Task InitializeAsync() => LoadPlayersAsync();

    [RelayCommand]
    private Task RefreshAsync() => LoadPlayersAsync();

    [RelayCommand]
    private Task SearchAsync() => LoadPlayersAsync();

    [RelayCommand]
    private void NewPlayer()
    {
        _editingId = null;
        EditorHeading = "Новый игрок";
        FormDisplayName = string.Empty;
        FormNickname = string.Empty;
        ErrorMessage = string.Empty;
        IsEditorOpen = true;
    }

    [RelayCommand(CanExecute = nameof(CanEditPlayer))]
    private void EditPlayer()
    {
        if (SelectedPlayer is null)
        {
            return;
        }

        _editingId = SelectedPlayer.Id;
        EditorHeading = "Редактирование игрока";
        FormDisplayName = SelectedPlayer.DisplayName;
        FormNickname = SelectedPlayer.Nickname;
        ErrorMessage = string.Empty;
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void EditPlayerItem(ElementSpiskaIgrokov? item)
    {
        if (item is null)
        {
            return;
        }

        SelectedPlayer = item;
        EditPlayer();
    }

    [RelayCommand]
    private async Task SavePlayerAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var savedId = await _playerService.SaveAsync(new ZaprosSohraneniyaIgroka(
                _editingId,
                FormDisplayName,
                FormNickname));

            IsEditorOpen = false;
            await LoadPlayersAsync();
            SelectedPlayer = Players.FirstOrDefault(p => p.Id == savedId) ?? SelectedPlayer;
        }
        catch (OshibkaProverki ex)
        {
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
    private async Task ToggleArchiveAsync(ElementSpiskaIgrokov? item)
    {
        if (item is null)
        {
            return;
        }

        try
        {
            // При архивировании предупреждаем, что история и статистика останутся.
            if (!item.IsArchived)
            {
                var confirmed = _dialogService.Confirm(
                    "Архивирование игрока",
                    $"Скрыть «{item.DisplayName}» из нового выбора? Старые встречи и статистика сохранятся.");

                if (!confirmed)
                {
                    return;
                }
            }

            await _playerService.SetArchivedAsync(item.Id, !item.IsArchived);
            await LoadPlayersAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    // Перечитывает список по текущему поиску и фильтру архива.
    private async Task LoadPlayersAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = string.Empty;

            var selectedId = SelectedPlayer?.Id;
            var items = await _playerService.GetListAsync(ShowArchived, SearchText);

            Players.Clear();
            foreach (var item in items)
            {
                Players.Add(item);
            }

            SelectedPlayer = Players.FirstOrDefault(p => p.Id == selectedId);
            OnPropertyChanged(nameof(HasPlayers));
            OnPropertyChanged(nameof(HasNoPlayers));
            EditPlayerCommand.NotifyCanExecuteChanged();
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

    private bool CanEditPlayer() => SelectedPlayer is not null;

    partial void OnSelectedPlayerChanged(ElementSpiskaIgrokov? value)
    {
        EditPlayerCommand.NotifyCanExecuteChanged();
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
