namespace BoardGameJournal.Modeli;

/// <summary>Участие игрока в конкретной встрече и его результат.</summary>
public class UchastnikVstrechi
{
    public int SessionId { get; set; }

    public Vstrecha Session { get; set; } = null!;

    public int PlayerId { get; set; }

    public Igrok Player { get; set; } = null!;

    /// <summary>Очки; null означает «результат не записан» и отличается от 0.</summary>
    public int? Score { get; set; }

    /// <summary>Победителей может быть несколько, в том числе ни одного.</summary>
    public bool IsWinner { get; set; }
}
