using BoardGameJournal.Dannye;
using Microsoft.EntityFrameworkCore;

namespace BoardGameJournal.Servisy;

public class KategoriiService
{
    private readonly IDbContextFactory<KontekstBazyDannyh> _factory;

    public KategoriiService(IDbContextFactory<KontekstBazyDannyh> factory)
    {
        _factory = factory;
    }

    public async Task<List<VariantKategorii>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        return await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new VariantKategorii(c.Id, c.Name, c.Games.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        var cleaned = ValidateName(name);
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        if (await db.Categories.AnyAsync(c => c.Name == cleaned, cancellationToken))
        {
            throw new OshibkaProverki($"Категория «{cleaned}» уже существует.");
        }

        var category = new Modeli.Kategoriya { Name = cleaned };
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return category.Id;
    }

    public async Task RenameAsync(int id, string name, CancellationToken cancellationToken = default)
    {
        var cleaned = ValidateName(name);
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new OshibkaProverki("Категория не найдена.");

        if (await db.Categories.AnyAsync(c => c.Id != id && c.Name == cleaned, cancellationToken))
        {
            throw new OshibkaProverki($"Категория «{cleaned}» уже существует.");
        }

        category.Name = cleaned;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await _factory.CreateDbContextAsync(cancellationToken);

        var category = await db.Categories
            .Include(c => c.Games)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new OshibkaProverki("Категория не найдена.");

        if (category.Games.Count > 0)
        {
            throw new OshibkaProverki("Нельзя удалить категорию, к которой привязаны игры. Сначала перенесите игры в другую категорию.");
        }

        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
    }

    public static string ValidateName(string? name)
    {
        var cleaned = NormalizatorNikneimov.Clean(name);
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            throw new OshibkaProverki("Название категории не может быть пустым.");
        }

        if (cleaned.Length > 80)
        {
            throw new OshibkaProverki("Название категории не должно превышать 80 символов.");
        }

        return cleaned;
    }
}
