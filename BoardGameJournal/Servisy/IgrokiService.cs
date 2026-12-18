using BoardGameJournal.Dannye;
using BoardGameJournal.Modeli;
using Microsoft.EntityFrameworkCore;

namespace BoardGameJournal.Servisy;

public sealed record ZaprosSohraneniyaIgroka(int? Id, string DisplayName, string Nickname);

public class IgrokiService
{
    private readonly IDbContextFactory<KontekstBazyDannyh> _factory;

    public IgrokiService(IDbContextFactory<KontekstBazyDannyh> factory)
    {
        _factory = factory;
    }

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

    public async Task<int> SaveAsync(ZaprosSohraneniyaIgroka request, CancellationToken cancellationToken = default)
    {
        var displayName = NormalizatorNikneimov.Clean(request.DisplayName);
        var nickname = NormalizatorNikneimov.Clean(request.Nickname);
        var normalized = NormalizatorNikneimov.Normalize(request.Nickname);
        var errors = new List<string>();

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

    public async Task SetArchivedAsync(int id, bool archived, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var player = await db.Players.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new OshibkaProverki("Игрок не найден.");

        player.IsArchived = archived;
        await db.SaveChangesAsync(cancellationToken);
    }
}
