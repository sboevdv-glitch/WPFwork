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

        var isNew = request.Id is null;
        Vstrecha? session = null;
        var originalGameId = 0;
        // Эти игроки уже были в встрече, поэтому архивным участникам можно остаться.
        var existingPlayerIds = new HashSet<int>();

        if (!isNew)
        {
            session = await db.GameSessions
                .Include(s => s.Participants)
                .FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken)
                ?? throw new OshibkaProverki("Запись встречи не найдена.");

            originalGameId = session.GameId;
            existingPlayerIds = session.Participants.Select(p => p.PlayerId).ToHashSet();
        }

        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == request.GameId, cancellationToken)
            ?? throw new OshibkaProverki("Выбранная игра не найдена.");

        // Старую встречу можно отредактировать, даже если её игру позже архивировали.
        if (game.IsArchived && (isNew || originalGameId != game.Id))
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

        int minPlayers;
        int maxPlayers;
        if (!isNew && originalGameId == game.Id && session is not null)
        {
            // Для той же игры проверяем по снимку диапазона, записанному при создании встречи.
            minPlayers = session.MinPlayersAtPlay;
            maxPlayers = session.MaxPlayersAtPlay;
        }
        else
        {
            minPlayers = game.MinPlayers;
            maxPlayers = game.MaxPlayers;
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

        if (isNew)
        {
            session = new Vstrecha { GameId = game.Id };
            db.GameSessions.Add(session);
        }
        else
        {
            session!.GameId = game.Id;
        }

        session!.PlayedAtUtc = playedAtUtc;
        session.DurationMinutes = request.DurationMinutes;
        session.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        // При смене игры встреча получает новый снимок диапазона,
        // а при правке той же игры диапазон остаётся прежним.
        if (isNew || originalGameId != game.Id)
        {
            session.MinPlayersAtPlay = game.MinPlayers;
            session.MaxPlayersAtPlay = game.MaxPlayers;
        }

        // Состав обновляется на месте: существующие строки не удаляются и не создаются заново,
        // поэтому составной ключ SessionId + PlayerId не конфликтует.
        var currentParticipants = session.Participants.ToDictionary(p => p.PlayerId);
        var selectedIds = request.Participants.Select(p => p.PlayerId).ToHashSet();

        foreach (var stale in session.Participants.Where(p => !selectedIds.Contains(p.PlayerId)).ToList())
        {
            session.Participants.Remove(stale);
        }

        foreach (var input in request.Participants)
        {
            if (currentParticipants.TryGetValue(input.PlayerId, out var existing))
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

        // Один SaveChanges - одна транзакция: встреча и весь состав сохраняются вместе.
        await db.SaveChangesAsync(cancellationToken);
        return session.Id;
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

    // Список участников для строки истории: имена по алфавиту через запятую.
    private static string ParticipantsText(IEnumerable<UchastnikVstrechi> participants)
    {
        var names = participants
            .Select(p => p.Player.DisplayName)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return names.Count == 0 ? "-" : string.Join(", ", names);
    }

    // Если победителей нет или их несколько, строка всё равно остаётся читаемой.
    private static string WinnersText(IEnumerable<UchastnikVstrechi> participants)
    {
        var winners = participants
            .Where(p => p.IsWinner)
            .Select(p => p.Player.DisplayName)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return winners.Count == 0 ? "-" : string.Join(", ", winners);
    }

    // SQLite не хранит DateTimeKind, поэтому отметку UTC восстанавливаем вручную.
    private static DateTime ToLocal(DateTime utc)
    {
        var kind = utc.Kind == DateTimeKind.Utc ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return kind.ToLocalTime();
    }

    // Дата из формы приходит без Kind: считаем её местным временем пользователя.
    private static DateTime ToUtc(DateTime local)
    {
        return local.Kind switch
        {
            DateTimeKind.Utc => local,
            DateTimeKind.Local => local.ToUniversalTime(),
            _ => DateTime.SpecifyKind(local, DateTimeKind.Local).ToUniversalTime()
        };
    }
}
