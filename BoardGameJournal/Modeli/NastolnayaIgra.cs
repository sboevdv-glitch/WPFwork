namespace BoardGameJournal.Modeli;

/// <summary>Настольная игра из личной коллекции.</summary>
public class NastolnayaIgra
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    /// <summary>Категория игры; имя свойства оставлено прежним для совместимости модели.</summary>
    public Kategoriya Category { get; set; } = null!;

    public string Title { get; set; } = string.Empty;

    /// <summary>Минимальное число игроков по правилам.</summary>
    public int MinPlayers { get; set; } = 1;

    /// <summary>Максимальное число игроков по правилам.</summary>
    public int MaxPlayers { get; set; } = 4;

    public int ExpectedDurationMinutes { get; set; } = 60;

    public string? Description { get; set; }

    /// <summary>Архивная игра остаётся в истории, но не предлагается для новых встреч.</summary>
    public bool IsArchived { get; set; }

    /// <summary>Сыгранные встречи этой игры.</summary>
    public List<Vstrecha> Sessions { get; set; } = new();
}
