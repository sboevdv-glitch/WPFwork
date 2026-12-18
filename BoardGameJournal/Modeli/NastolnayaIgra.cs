namespace BoardGameJournal.Modeli;

/// <summary>Настольная игра из личной коллекции.</summary>
public class NastolnayaIgra
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public Kategoriya Category { get; set; } = null!;

    public string Title { get; set; } = string.Empty;

    /// <summary>Минимальное число игроков по правилам.</summary>
    public int MinPlayers { get; set; } = 1;

    /// <summary>Максимальное число игроков по правилам.</summary>
    public int MaxPlayers { get; set; } = 4;

    public int ExpectedDurationMinutes { get; set; } = 60;

    public string? Description { get; set; }

    public bool IsArchived { get; set; }

    public List<Vstrecha> Sessions { get; set; } = new();
}
