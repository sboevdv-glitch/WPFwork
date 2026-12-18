using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BoardGameJournal.Dannye;

/// <summary>Фабрика для команд `dotnet ef migrations` / `dotnet ef database update`.</summary>
public class FabrikaKontekstaDlyaMigracii : IDesignTimeDbContextFactory<KontekstBazyDannyh>
{
    public KontekstBazyDannyh CreateDbContext(string[] args)
    {
        // Файл нужен только инструменту dotnet ef; приложение использует путь в LocalApplicationData.
        var options = new DbContextOptionsBuilder<KontekstBazyDannyh>()
            .UseSqlite("Data Source=boardgames-design.db")
            .Options;

        return new KontekstBazyDannyh(options);
    }
}
