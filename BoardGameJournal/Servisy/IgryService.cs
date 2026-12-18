using BoardGameJournal.Dannye;
using BoardGameJournal.Modeli;
using Microsoft.EntityFrameworkCore;

namespace BoardGameJournal.Servisy;

/// <summary>Данные формы игры для создания или изменения записи каталога.</summary>
public sealed record ZaprosSohraneniyaIgry(
    int? Id,
    int CategoryId,
    string Title,
    int MinPlayers,
    int MaxPlayers,
    int ExpectedDurationMinutes,
    string? Description);

/// <summary>Каталог настольных игр: поиск, фильтры, сохранение и архивирование.</summary>
public class IgryService
{
    private readonly IDbContextFactory<KontekstBazyDannyh> _factory;

    public IgryService(IDbContextFactory<KontekstBazyDannyh> factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Возвращает список игр. Архивные показываются только по флагу,
    /// поиск идёт по названию игры и категории.
    /// </summary>
    public async Task<List<ElementSpiskaIgry>> GetCatalogAsync(
        bool includeArchived,
        string? search = null,
        int? categoryId = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var query = db.Games
            .AsNoTracking()
            .Include(g => g.Category)
            .AsQueryable();

        if (!includeArchived)
        {
            query = query.Where(g => !g.IsArchived);
        }

        // Фильтр по категории применяется в SQL, а текстовый поиск ниже.
        if (categoryId is > 0)
        {
            query = query.Where(g => g.CategoryId == categoryId);
        }

        var rows = await query
            .OrderBy(g => g.Title)
            .Select(g => new ElementSpiskaIgry(
                g.Id,
                g.Title,
                g.CategoryId,
                g.Category.Name,
                g.MinPlayers,
                g.MaxPlayers,
                g.ExpectedDurationMinutes,
                g.Sessions.Count,
                g.IsArchived,
                g.Description))
            .ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(search))
        {
            // SQLite не умеет регистронезависимый поиск кириллицы встроенными функциями,
            // поэтому поиск по небольшому каталогу выполняется в памяти.
            var term = search.Trim();
            rows = rows
                .Where(g => g.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                            || g.CategoryName.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return rows;
    }

    /// <summary>Находит игру в полном каталоге, включая архив, для карточки и редактирования.</summary>
    public async Task<ElementSpiskaIgry?> GetDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var all = await GetCatalogAsync(includeArchived: true, cancellationToken: cancellationToken);
        return all.FirstOrDefault(g => g.Id == id);
    }

    /// <summary>Варианты игр для выпадающих списков.</summary>
    public async Task<List<VariantIgry>> GetOptionsAsync(bool includeArchived, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var query = db.Games.AsNoTracking();
        if (!includeArchived)
        {
            query = query.Where(g => !g.IsArchived);
        }

        return await query
            .OrderBy(g => g.Title)
            .Select(g => new VariantIgry(g.Id, g.Title, g.MinPlayers, g.MaxPlayers, g.IsArchived))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Проверяет поля и сохраняет игру. Для новой записи возвращает её Id,
    /// для существующей обновляет только поля карточки, не трогая встречи.
    /// </summary>
    public async Task<int> SaveAsync(ZaprosSohraneniyaIgry request, CancellationToken cancellationToken = default)
    {
        var title = NormalizatorNikneimov.Clean(request.Title);
        var errors = new List<string>();

        // Собираем все ошибки сразу, чтобы пользователь увидел их за один раз.
        if (string.IsNullOrWhiteSpace(title))
        {
            errors.Add("Название игры не может быть пустым.");
        }
        else if (title.Length > 160)
        {
            errors.Add("Название игры не должно превышать 160 символов.");
        }

        if (request.MinPlayers < 1)
        {
            errors.Add("Минимальное число игроков не может быть меньше 1.");
        }

        if (request.MaxPlayers < request.MinPlayers)
        {
            errors.Add("Максимальное число игроков не может быть меньше минимального.");
        }

        if (request.ExpectedDurationMinutes <= 0)
        {
            errors.Add("Ожидаемая длительность должна быть положительным числом минут.");
        }

        if (!string.IsNullOrWhiteSpace(request.Description) && request.Description.Trim().Length > 2000)
        {
            errors.Add("Описание не должно превышать 2000 символов.");
        }

        if (errors.Count > 0)
        {
            throw new OshibkaProverki(errors);
        }

        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        // Категория должна существовать: внешний ключ это тоже проверит,
        // но понятное сообщение лучше ошибки SQLite.
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId, cancellationToken))
        {
            throw new OshibkaProverki("Выбранная категория не найдена.");
        }

        NastolnayaIgra game;
        if (request.Id is null)
        {
            game = new NastolnayaIgra();
            db.Games.Add(game);
        }
        else
        {
            game = await db.Games.FirstOrDefaultAsync(g => g.Id == request.Id, cancellationToken)
                ?? throw new OshibkaProverki("Игра не найдена.");
        }

        game.Title = title;
        game.CategoryId = request.CategoryId;
        game.MinPlayers = request.MinPlayers;
        game.MaxPlayers = request.MaxPlayers;
        game.ExpectedDurationMinutes = request.ExpectedDurationMinutes;
        game.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();

        await db.SaveChangesAsync(cancellationToken);
        return game.Id;
    }

    /// <summary>Архивирование скрывает игру из нового выбора, но сохраняет историю.</summary>
    public async Task SetArchivedAsync(int id, bool archived, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == id, cancellationToken)
            ?? throw new OshibkaProverki("Игра не найдена.");

        game.IsArchived = archived;
        await db.SaveChangesAsync(cancellationToken);
    }
}
