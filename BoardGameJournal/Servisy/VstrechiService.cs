using BoardGameJournal.Dannye;
using BoardGameJournal.Modeli;
using Microsoft.EntityFrameworkCore;

namespace BoardGameJournal.Servisy;

/// <summary>Журнал встреч: история, карточка игры, сохранение и удаление записей.</summary>
public class VstrechiService
{
    private readonly IDbContextFactory<KontekstBazyDannyh> _factory;

    public VstrechiService(IDbContextFactory<KontekstBazyDannyh> factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Возвращает историю встреч по фильтру. Даты фильтра заданы в местном времени,
    /// а в базе хранится UTC, поэтому границы переводятся заранее.
    /// </summary>
    public async Task<List<ElementSpiskaVstrech>> GetHistoryAsync(
        FiltrVstrech filter,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var query = db.GameSessions
            .AsNoTracking()
            .Include(s => s.Game)
            .Include(s => s.Participants)
            .ThenInclude(p => p.Player)
            .AsQueryable();

        if (filter.GameId is > 0)
        {
            query = query.Where(s => s.GameId == filter.GameId);
        }

        if (filter.PlayerId is > 0)
        {
            query = query.Where(s => s.Participants.Any(p => p.PlayerId == filter.PlayerId));
        }

        // Конец периода включается целиком: сравниваем с началом следующего дня.
        if (filter.FromDate.HasValue)
        {
            var fromUtc = ToUtc(filter.FromDate.Value.Date);
            query = query.Where(s => s.PlayedAtUtc >= fromUtc);
        }

        if (filter.ToDate.HasValue)
        {
            var toUtc = ToUtc(filter.ToDate.Value.Date.AddDays(1));
            query = query.Where(s => s.PlayedAtUtc < toUtc);
        }

        var sessions = await query
            .OrderByDescending(s => s.PlayedAtUtc)
            .ToListAsync(cancellationToken);

        return sessions.Select(ToListItem).ToList();
    }

    /// <summary>Возвращает встречи конкретной игры для её карточки, новые сверху.</summary>
    public async Task<List<ElementKartochkiVstrechi>> GetForGameAsync(int gameId, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var sessions = await db.GameSessions
            .AsNoTracking()
            .Include(s => s.Participants)
            .ThenInclude(p => p.Player)
            .Where(s => s.GameId == gameId)
            .OrderByDescending(s => s.PlayedAtUtc)
            .ToListAsync(cancellationToken);

        return sessions.Select(s => new ElementKartochkiVstrechi(
            s.Id,
            ToLocal(s.PlayedAtUtc),
            s.DurationMinutes,
            ParticipantsText(s.Participants),
            WinnersText(s.Participants),
            s.Notes)).ToList();
    }

    /// <summary>Загружает встречу со снимком диапазона и участниками для редактора.</summary>
    public async Task<DannyeRedaktirovaniyaVstrechi?> GetEditDataAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var session = await db.GameSessions
            .AsNoTracking()
            .Include(s => s.Participants)
            .ThenInclude(p => p.Player)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

        if (session is null)
        {
            return null;
        }

        var participants = session.Participants
            .OrderBy(p => p.Player.DisplayName)
            .Select(p => new DannyeRedaktirovaniyaUchastnika(
                p.PlayerId,
                p.Player.DisplayName,
                p.Player.Nickname,
                p.Player.IsArchived,
                p.Score,
                p.IsWinner))
            .ToList();

        return new DannyeRedaktirovaniyaVstrechi(
            session.Id,
            session.GameId,
            ToLocal(session.PlayedAtUtc),
            session.DurationMinutes,
            session.Notes,
            session.MinPlayersAtPlay,
            session.MaxPlayersAtPlay,
            participants);
    }

    /// <summary>
    /// Проверяет и сохраняет встречу вместе с составом. При изменении существующей
    /// записи снимок диапазона игроков сохраняется, если игра не менялась.
    /// </summary>
    public async Task<int> SaveAsync(ZaprosSohraneniyaVstrechi request, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        Vstrecha? existing = null;
        // Эти игроки уже были в встрече, поэтому архивным участникам можно остаться.
        var existingPlayerIds = new HashSet<int>();

        if (request.Id is int id)
        {
            existing = await db.GameSessions
                .Include(s => s.Participants)
                .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
                ?? throw new OshibkaProverki("Запись встречи не найдена.");

            existingPlayerIds = existing.Participants.Select(p => p.PlayerId).ToHashSet();
        }

        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == request.GameId, cancellationToken)
            ?? throw new OshibkaProverki("Выбранная игра не найдена.");

        // Старую встречу можно отредактировать, даже если её игру позже архивировали.
        var sameGame = existing is not null && existing.GameId == game.Id;
        if (game.IsArchived && !sameGame)
        {
            throw new OshibkaProverki("Нельзя записать встречу для архивной игры.");
        }

        // Берём игроков одним запросом и сверяем, что все выбранные существуют.
        var requestedIds = request.Participants.Select(p => p.PlayerId).Distinct().ToList();
        var players = await db.Players
            .Where(p => requestedIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var errors = new List<string>();
        if (players.Count != requestedIds.Count)
        {
            errors.Add("Один или несколько выбранных игроков не найдены.");
        }

        var participantsForValidation = request.Participants
            .Select(p => new UchastnikDlyaProverki(
                p.PlayerId,
                players.TryGetValue(p.PlayerId, out var player) && player.IsArchived,
                existingPlayerIds.Contains(p.PlayerId)))
            .ToList();

        // Для той же игры проверяем по снимку диапазона, для новой или смены игры - по правилам игры.
        var minPlayers = game.MinPlayers;
        var maxPlayers = game.MaxPlayers;
        if (existing is not null && existing.GameId == game.Id)
        {
            minPlayers = existing.MinPlayersAtPlay;
            maxPlayers = existing.MaxPlayersAtPlay;
        }

        var playedAtUtc = ToUtc(request.PlayedAtLocal);
        errors.AddRange(PravilaVstrechi.Validate(
            playedAtUtc,
            request.DurationMinutes,
            participantsForValidation,
            minPlayers,
            maxPlayers,
            DateTime.UtcNow));

        if (errors.Count > 0)
        {
            throw new OshibkaProverki(errors);
        }

        var isNew = existing is null;
        var session = existing ?? new Vstrecha();
        if (isNew)
        {
            db.GameSessions.Add(session);
        }

        session.GameId = game.Id;
        session.PlayedAtUtc = playedAtUtc;
        session.DurationMinutes = request.DurationMinutes;
        session.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        // При смене игры встреча получает новый снимок диапазона,
        // а при правке той же игры диапазон остаётся прежним.
        if (!sameGame)
        {
            session.MinPlayersAtPlay = game.MinPlayers;
            session.MaxPlayersAtPlay = game.MaxPlayers;
        }

        SyncParticipants(session, request.Participants);

        // Один SaveChanges - одна транзакция: встреча и весь состав сохраняются вместе.
        await db.SaveChangesAsync(cancellationToken);
        return session.Id;
    }

    // Состав обновляется на месте: существующие строки не удаляются и не создаются заново,
    // поэтому составной ключ SessionId + PlayerId не конфликтует.
    private static void SyncParticipants(Vstrecha session, IReadOnlyList<VvodUchastnika> inputs)
    {
        var current = session.Participants.ToDictionary(p => p.PlayerId);
        var selectedIds = inputs.Select(p => p.PlayerId).ToHashSet();

        foreach (var stale in session.Participants.Where(p => !selectedIds.Contains(p.PlayerId)).ToList())
        {
            session.Participants.Remove(stale);
        }

        foreach (var input in inputs)
        {
            if (current.TryGetValue(input.PlayerId, out var existing))
            {
                existing.Score = input.Score;
                existing.IsWinner = input.IsWinner;
            }
            else
            {
                session.Participants.Add(new UchastnikVstrechi
                {
                    PlayerId = input.PlayerId,
                    Score = input.Score,
                    IsWinner = input.IsWinner
                });
            }
        }
    }

    /// <summary>Удаляет встречу; участники удаляются каскадно настройкой модели.</summary>
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var session = await db.GameSessions
            .Include(s => s.Participants)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new OshibkaProverki("Запись встречи не найдена.");

        db.GameSessions.Remove(session);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static ElementSpiskaVstrech ToListItem(Vstrecha session)
    {
        return new ElementSpiskaVstrech(
            session.Id,
            session.GameId,
            session.Game.Title,
            ToLocal(session.PlayedAtUtc),
            session.DurationMinutes,
            ParticipantsText(session.Participants),
            WinnersText(session.Participants),
            session.Participants.Count,
            session.Notes);
    }

    // Участники строкой истории: имена по алфавиту через запятую.
    private static string ParticipantsText(IEnumerable<UchastnikVstrechi> participants)
    {
        return JoinNames(participants.Select(p => p.Player.DisplayName));
    }

    // Победители в том же формате; их может не быть или быть несколько.
    private static string WinnersText(IEnumerable<UchastnikVstrechi> participants)
    {
        return JoinNames(participants.Where(p => p.IsWinner).Select(p => p.Player.DisplayName));
    }

    // Пустой список показываем прочерком, имена сортируем без учёта регистра.
    private static string JoinNames(IEnumerable<string> names)
    {
        var ordered = names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
        return ordered.Count == 0 ? "-" : string.Join(", ", ordered);
    }

    // SQLite не хранит DateTimeKind, поэтому отметку UTC восстанавливаем вручную.
    private static DateTime ToLocal(DateTime utc)
    {
        var kind = utc.Kind == DateTimeKind.Utc ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return kind.ToLocalTime();
    }

    // Дата из формы приходит без Kind: считаем её местным временем пользователя.
    private static DateTime ToUtc(DateTime local) => local.Kind switch
    {
        DateTimeKind.Utc => local,
        DateTimeKind.Local => local.ToUniversalTime(),
        _ => DateTime.SpecifyKind(local, DateTimeKind.Local).ToUniversalTime()
    };
}
