namespace BoardGameJournal.Modeli;

/// <summary>Участник игровых встреч.</summary>
public class Igrok
{
    public int Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public string Nickname { get; set; } = string.Empty;

    /// <summary>Псевдоним, приведённый к нижнему регистру и без лишних пробелов.</summary>
    public string NormalizedNickname { get; set; } = string.Empty;

    public bool IsArchived { get; set; }

    public List<UchastnikVstrechi> Participations { get; set; } = new();
}
