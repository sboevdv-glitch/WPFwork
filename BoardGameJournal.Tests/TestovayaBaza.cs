using BoardGameJournal.Dannye;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace BoardGameJournal.Tests;

/// <summary>Временная база SQLite для одного теста: создаётся в Temp и удаляется после теста.</summary>
public sealed class TestovayaBaza : IDisposable
{
    public TestovayaBaza()
    {
        // У каждого теста своя база, поэтому тесты не зависят от порядка запуска.
        DatabasePath = Path.Combine(Path.GetTempPath(), $"boardgamejournal_{Guid.NewGuid():N}.db");
        Options = new DbContextOptionsBuilder<KontekstBazyDannyh>()
            .UseSqlite($"Data Source={DatabasePath}")
            .Options;

        Factory = new TestovayaFabrikaKonteksta(Options);

        using var context = Factory.CreateDbContext();
        // Для тестов достаточно схемы по модели, миграции проверяются отдельно.
        context.Database.EnsureCreated();
    }

    public string DatabasePath { get; }

    public DbContextOptions<KontekstBazyDannyh> Options { get; }

    public TestovayaFabrikaKonteksta Factory { get; }

    public KontekstBazyDannyh CreateContext() => new(Options);

    public void Dispose()
    {
        // Закрываем пул соединений SQLite, иначе файл может остаться заблокированным.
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

/// <summary>Фабрика контекста поверх временного файла тестовой базы.</summary>
public sealed class TestovayaFabrikaKonteksta : IDbContextFactory<KontekstBazyDannyh>
{
    private readonly DbContextOptions<KontekstBazyDannyh> _options;

    public TestovayaFabrikaKonteksta(DbContextOptions<KontekstBazyDannyh> options)
    {
        _options = options;
    }

    public KontekstBazyDannyh CreateDbContext() => new(_options);
}
