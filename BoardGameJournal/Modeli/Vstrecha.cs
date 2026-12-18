namespace BoardGameJournal.Modeli;

/// <summary>Одна сыгранная партия одной игры.</summary>
public class Vstrecha
{
    public int Id { get; set; }

    public int GameId { get; set; }

    /// <summary>Навигационное свойство на игру.</summary>
    public NastolnayaIgra Game { get; set; } = null!;

    /// <summary>Момент окончания/начала партии в UTC.</summary>
    public DateTime PlayedAtUtc { get; set; }

    /// <summary>Фактическая длительность партии; null, если её не записали.</summary>
    public int? DurationMinutes { get; set; }

    public string? Notes { get; set; }

    /// <summary>Снимок минимального числа игроков, действовавшего при записи.</summary>
    public int MinPlayersAtPlay { get; set; }

    /// <summary>Снимок максимального числа игроков, действовавшего при записи.</summary>
    public int MaxPlayersAtPlay { get; set; }

    /// <summary>Состав встречи с очками и отметками победителей.</summary>
    public List<UchastnikVstrechi> Participants { get; set; } = new();
}
