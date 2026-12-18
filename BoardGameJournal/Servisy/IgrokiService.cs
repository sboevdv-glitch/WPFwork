using BoardGameJournal.Dannye;
using BoardGameJournal.Modeli;
using Microsoft.EntityFrameworkCore;

namespace BoardGameJournal.Servisy;

/// <summary>Данные формы игрока для создания или изменения записи.</summary>
public sealed record ZaprosSohraneniyaIgroka(int? Id, string DisplayName, string Nickname);

/// <summary>Справочник игроков: список, поиск, сохранение и архивирование.</summary>
public class IgrokiService
{
    private readonly IDbContextFactory<KontekstBazyDannyh> _factory;

    public IgrokiService(IDbContextFactory<KontekstBazyDannyh> factory)
    {
        _factory = factory;
    }

    /// <summary>Возвращает игроков по имени; архивные видны только по флагу.</summary>
    public async Task<List<ElementSpiskaIgrokov>> GetListAsync(
        bool includeArchived,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var query = db.Players.AsNoTracking();
        if (!includeArchived)
        {
            query = query.Where(p => !p.IsArchived);
        }

        var rows = await query
            .OrderBy(p => p.DisplayName)
            .Select(p => new ElementSpiskaIgrokov(
                p.Id,
                p.DisplayName,
                p.Nickname,
                p.IsArchived,
                p.Participations.Count))
            .ToListAsync(cancellationToken);

        // Поиск по кириллице без учёта регистра делаем в памяти,
        // как и в каталоге игр: SQLite LIKE не подходит для этой задачи.
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            rows = rows
                .Where(p => p.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase)
                            || p.Nickname.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return rows;
    }

    /// <summary>Варианты игроков для фильтров и состава встречи.</summary>
    public async Task<List<VariantIgroka>> GetOptionsAsync(bool includeArchived, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var query = db.Players.AsNoTracking();
        if (!includeArchived)
        {
            query = query.Where(p => !p.IsArchived);
        }

        return await query
            .OrderBy(p => p.DisplayName)
            .Select(p => new VariantIgroka(p.Id, p.DisplayName, p.Nickname, p.IsArchived))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Проверяет имя и псевдоним, следит за уникальностью NormalizedNickname
    /// и сохраняет игрока. Возвращает Id записи.
    /// </summary>
    public async Task<int> SaveAsync(ZaprosSohraneniyaIgroka request, CancellationToken cancellationToken = default)
    {
        var displayName = NormalizatorNikneimov.Clean(request.DisplayName);
        var nickname = NormalizatorNikneimov.Clean(request.Nickname);
        var normalized = NormalizatorNikneimov.Normalize(request.Nickname);
        var errors = new List<string>();

        // Проверки не зависят от БД, поэтому собираем их до открытия контекста.
        if (string.IsNullOrWhiteSpace(displayName))
        {
            errors.Add("Отображаемое имя игрока не может быть пустым.");
        }
        else if (displayName.Length > 120)
        {
            errors.Add("Отображаемое имя не должно превышать 120 символов.");
        }

        if (string.IsNullOrWhiteSpace(nickname))
        {
            errors.Add("Псевдоним не может быть пустым.");
        }
        else if (nickname.Length > 60)
        {
            errors.Add("Псевдоним не должен превышать 60 символов.");
        }

        if (errors.Count > 0)
        {
            throw new OshibkaProverki(errors);
        }

        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        // Свой Id исключаем, иначе нельзя сохранить игрока без смены псевдонима.
        if (await db.Players.AnyAsync(p => p.NormalizedNickname == normalized && p.Id != request.Id, cancellationToken))
        {
            throw new OshibkaProverki($"Псевдоним «{nickname}» уже используется другим игроком.");
        }

        Igrok player;
        if (request.Id is null)
        {
            player = new Igrok();
            db.Players.Add(player);
        }
        else
        {
            player = await db.Players.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
                ?? throw new OshibkaProverki("Игрок не найден.");
        }

        player.DisplayName = displayName;
        player.Nickname = nickname;
        player.NormalizedNickname = normalized;

        await db.SaveChangesAsync(cancellationToken);
        return player.Id;
    }

    /// <summary>Архивный игрок остаётся в старой истории, но не предлагается для новых встреч.</summary>
    public async Task SetArchivedAsync(int id, bool archived, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var player = await db.Players.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new OshibkaProverki("Игрок не найден.");

        player.IsArchived = archived;
        await db.SaveChangesAsync(cancellationToken);
    }
}
