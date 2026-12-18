using BoardGameJournal.Dannye;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace BoardGameJournal.Tests;

public sealed class TestovayaBaza : IDisposable
{
    public TestovayaBaza()
    {
        DatabasePath = Path.Combine(Path.GetTempPath(), $"boardgamejournal_{Guid.NewGuid():N}.db");
        Options = new DbContextOptionsBuilder<KontekstBazyDannyh>()
            .UseSqlite($"Data Source={DatabasePath}")
            .Options;

        Factory = new TestovayaFabrikaKonteksta(Options);

        using var context = Factory.CreateDbContext();
        context.Database.EnsureCreated();
    }

    public string DatabasePath { get; }

    public DbContextOptions<KontekstBazyDannyh> Options { get; }

    public TestovayaFabrikaKonteksta Factory { get; }

    public KontekstBazyDannyh CreateContext() => new(Options);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(DatabasePath))
        {
            try
            {
                File.Delete(DatabasePath);
            }
            catch (IOException)
            {
                // Временный файл будет очищен ОС позже.
            }
        }
    }
}

public sealed class TestovayaFabrikaKonteksta : IDbContextFactory<KontekstBazyDannyh>
{
    private readonly DbContextOptions<KontekstBazyDannyh> _options;

    public TestovayaFabrikaKonteksta(DbContextOptions<KontekstBazyDannyh> options)
    {
        _options = options;
    }

    public KontekstBazyDannyh CreateDbContext() => new(_options);
}
