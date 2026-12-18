using BoardGameJournal.Dannye;
using Microsoft.EntityFrameworkCore;

namespace BoardGameJournal.Servisy;

public class StatistikaService
{
    private readonly IDbContextFactory<KontekstBazyDannyh> _factory;

    public StatistikaService(IDbContextFactory<KontekstBazyDannyh> factory)
    {
        _factory = factory;
    }

    public async Task<SrezStatistiki> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var gameRows = await db.Games
            .AsNoTracking()
            .Select(g => new
            {
                g.Title,
                SessionsCount = g.Sessions.Count,
                LastPlayedUtc = g.Sessions
                    .OrderByDescending(s => s.PlayedAtUtc)
                    .Select(s => (DateTime?)s.PlayedAtUtc)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        var playerRows = await db.Players
            .AsNoTracking()
            .Select(p => new
            {
                p.DisplayName,
                p.Nickname,
                Participations = p.Participations.Count,
                Wins = p.Participations.Count(x => x.IsWinner)
            })
            .ToListAsync(cancellationToken);

        var totalGames = await db.Games.CountAsync(cancellationToken);
        var totalPlayers = await db.Players.CountAsync(cancellationToken);
        var totalSessions = await db.GameSessions.CountAsync(cancellationToken);

        var games = gameRows
            .OrderByDescending(g => g.SessionsCount)
            .ThenBy(g => g.Title)
            .Select(g => new StatistikaIgry(
                g.Title,
                g.SessionsCount,
                g.LastPlayedUtc.HasValue
                    ? DateTime.SpecifyKind(g.LastPlayedUtc.Value, DateTimeKind.Utc).ToLocalTime()
                    : null))
            .ToList();

        var players = playerRows
            .OrderByDescending(p => p.Participations)
            .ThenByDescending(p => p.Wins)
            .ThenBy(p => p.DisplayName)
            .Select(p => new StatistikaIgroka(p.DisplayName, p.Nickname, p.Participations, p.Wins))
            .ToList();

        return new SrezStatistiki(games, players, totalGames, totalPlayers, totalSessions);
    }
}
