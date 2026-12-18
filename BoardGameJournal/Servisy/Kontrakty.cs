namespace BoardGameJournal.Servisy;

public sealed record VariantKategorii(int Id, string Name, int GamesCount)
{
    public string StatusText => GamesCount == 0 ? "Пустая" : $"{GamesCount} игр";
}

public sealed record ElementSpiskaIgry(
    int Id,
    string Title,
    int CategoryId,
    string CategoryName,
    int MinPlayers,
    int MaxPlayers,
    int ExpectedDurationMinutes,
    int SessionsCount,
    bool IsArchived,
    string? Description)
{
    public string PlayersText => MinPlayers == MaxPlayers ? $"{MinPlayers}" : $"{MinPlayers}-{MaxPlayers}";
    public string DurationText => $"{ExpectedDurationMinutes} мин";
    public string SessionsText => SessionsCount == 0 ? "-" : SessionsCount.ToString();
    public string StatusText => IsArchived ? "В архиве" : "В коллекции";
    public bool CanStartSession => !IsArchived;
}

public sealed record ElementSpiskaIgrokov(
    int Id,
    string DisplayName,
    string Nickname,
    bool IsArchived,
    int ParticipationsCount)
{
    public string StatusText => IsArchived ? "В архиве" : "Активен";
    public string ParticipationsText => ParticipationsCount == 0 ? "-" : ParticipationsCount.ToString();
}

public sealed record VariantIgroka(int Id, string DisplayName, string Nickname, bool IsArchived)
{
    public string Caption => IsArchived
        ? $"{DisplayName} · {Nickname} (архив)"
        : $"{DisplayName} · {Nickname}";

    public string FilterCaption => Id == 0 ? DisplayName : Caption;
}

public sealed record VariantIgry(int Id, string Title, int MinPlayers, int MaxPlayers, bool IsArchived)
{
    public string Caption => IsArchived ? $"{Title} (архив)" : Title;
    public string PlayersRangeText => MinPlayers == MaxPlayers
        ? $"{MinPlayers} игрок(а)"
        : $"{MinPlayers}-{MaxPlayers} игроков";
}

public sealed record ElementSpiskaVstrech(
    int Id,
    int GameId,
    string GameTitle,
    DateTime PlayedAtLocal,
    int? DurationMinutes,
    string ParticipantsText,
    string WinnersText,
    int ParticipantCount,
    string? Notes)
{
    public string PlayedAtText => PlayedAtLocal.ToString("dd.MM.yyyy HH:mm");
    public string DurationText => DurationMinutes is > 0 ? $"{DurationMinutes} мин" : "-";
}

public sealed record ElementKartochkiVstrechi(
    int Id,
    DateTime PlayedAtLocal,
    int? DurationMinutes,
    string ParticipantsText,
    string WinnersText,
    string? Notes)
{
    public string PlayedAtText => PlayedAtLocal.ToString("dd.MM.yyyy HH:mm");
    public string DurationText => DurationMinutes is > 0 ? $"{DurationMinutes} мин" : "-";
}

public sealed record FiltrVstrech(
    int? GameId = null,
    int? PlayerId = null,
    DateTime? FromDate = null,
    DateTime? ToDate = null);

public sealed class ZaprosSohraneniyaVstrechi
{
    public int? Id { get; init; }

    public int GameId { get; init; }

    public DateTime PlayedAtLocal { get; init; }

    public int? DurationMinutes { get; init; }

    public string? Notes { get; init; }

    public List<VvodUchastnika> Participants { get; init; } = new();
}

public sealed record VvodUchastnika(int PlayerId, int? Score, bool IsWinner);

public sealed record DannyeRedaktirovaniyaUchastnika(
    int PlayerId,
    string DisplayName,
    string Nickname,
    bool IsArchived,
    int? Score,
    bool IsWinner);

public sealed record DannyeRedaktirovaniyaVstrechi(
    int Id,
    int GameId,
    DateTime PlayedAtLocal,
    int? DurationMinutes,
    string? Notes,
    int MinPlayersAtPlay,
    int MaxPlayersAtPlay,
    IReadOnlyList<DannyeRedaktirovaniyaUchastnika> Participants);

public sealed record StatistikaIgry(string Title, int SessionsCount, DateTime? LastPlayedLocal)
{
    public string SessionsText => SessionsCount == 0 ? "-" : SessionsCount.ToString();
    public string LastPlayedText => LastPlayedLocal?.ToString("dd.MM.yyyy") ?? "-";
}

public sealed record StatistikaIgroka(string DisplayName, string Nickname, int Participations, int Wins)
{
    public string ParticipationsText => Participations == 0 ? "-" : Participations.ToString();
    public string WinsText => Wins == 0 ? "-" : Wins.ToString();
}

public sealed record SrezStatistiki(
    IReadOnlyList<StatistikaIgry> Games,
    IReadOnlyList<StatistikaIgroka> Players,
    int TotalGames,
    int TotalPlayers,
    int TotalSessions);
