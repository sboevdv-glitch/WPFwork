namespace BoardGameJournal.Modeli;

/// <summary>Участник игровых встреч.</summary>
public class Igrok
{
    public int Id { get; set; }

    /// <summary>Имя, которое видит пользователь в списках и составе встреч.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Псевдоним в том виде, в каком его ввёл пользователь.</summary>
    public string Nickname { get; set; } = string.Empty;

    /// <summary>Псевдоним, приведённый к нижнему регистру и без лишних пробелов.</summary>
    public string NormalizedNickname { get; set; } = string.Empty;

    public bool IsArchived { get; set; }

    /// <summary>Строки участия игрока во встречах.</summary>
    public List<UchastnikVstrechi> Participations { get; set; } = new();
}
