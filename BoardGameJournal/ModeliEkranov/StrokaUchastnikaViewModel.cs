using CommunityToolkit.Mvvm.ComponentModel;

namespace BoardGameJournal.ModeliEkranov;

/// <summary>Строка состава в редакторе встречи (отдельная модель формы).</summary>
public partial class StrokaUchastnikaViewModel : ObservableObject
{
    public StrokaUchastnikaViewModel(
        int playerId,
        string displayName,
        string nickname,
        bool isArchived,
        int? score,
        bool isWinner)
    {
        PlayerId = playerId;
        DisplayName = displayName;
        Nickname = nickname;
        IsArchived = isArchived;
        _scoreText = score?.ToString() ?? string.Empty;
        _isWinner = isWinner;
    }

    public int PlayerId { get; }

    public string DisplayName { get; }

    public string Nickname { get; }

    // Архивный игрок может остаться в старой встрече, поэтому строку не скрываем.
    public bool IsArchived { get; }

    public string Caption => IsArchived
        ? $"{DisplayName} · {Nickname} (архив)"
        : $"{DisplayName} · {Nickname}";

    // Очки хранятся строкой, чтобы пустое поле означало «не указано»,
    // а ошибку ввода можно было показать до сохранения.
    [ObservableProperty]
    private string _scoreText = string.Empty;

    [ObservableProperty]
    private bool _isWinner;
}
