using BoardGameJournal.Modeli;
using Microsoft.EntityFrameworkCore;

namespace BoardGameJournal.Dannye;

/// <summary>Контекст EF Core для локальной базы SQLite.</summary>
/// <remarks>
/// Имена DbSet-свойств и таблиц оставлены английскими, чтобы не менять схему
/// и не ломать уже существующие базы пользователей.
/// </remarks>
public class KontekstBazyDannyh : DbContext
{
    public KontekstBazyDannyh(DbContextOptions<KontekstBazyDannyh> options)
        : base(options)
    {
    }

    // Справочник категорий: таблица Categories.
    public DbSet<Kategoriya> Categories => Set<Kategoriya>();

    // Каталог игр: таблица Games.
    public DbSet<NastolnayaIgra> Games => Set<NastolnayaIgra>();

    // Справочник игроков: таблица Players.
    public DbSet<Igrok> Players => Set<Igrok>();

    // Журнал встреч: таблица GameSessions.
    public DbSet<Vstrecha> GameSessions => Set<Vstrecha>();

    // Состав встреч: таблица SessionParticipants.
    public DbSet<UchastnikVstrechi> SessionParticipants => Set<UchastnikVstrechi>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Названия категорий сравниваются без учёта регистра (NOCASE в SQLite).
        modelBuilder.Entity<Kategoriya>(entity =>
        {
            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(80)
                .UseCollation("NOCASE");

            entity.HasIndex(x => x.Name).IsUnique();
        });

        // Категорию с играми удалить нельзя: внешний ключ ограничен Restrict.
        modelBuilder.Entity<NastolnayaIgra>(entity =>
        {
            entity.Property(x => x.Title).IsRequired().HasMaxLength(160);
            entity.Property(x => x.Description).HasMaxLength(2000);

            entity.HasOne(x => x.Category)
                .WithMany(x => x.Games)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.Title);

            // Проверки диапазона игроков и длительности продублированы в БД.
            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_Games_PlayerRange",
                    "\"MinPlayers\" >= 1 AND \"MaxPlayers\" >= \"MinPlayers\"");
                table.HasCheckConstraint(
                    "CK_Games_ExpectedDuration",
                    "\"ExpectedDurationMinutes\" > 0");
            });
        });

        // Уникальность псевдонима проверяется по нормализованной версии.
        modelBuilder.Entity<Igrok>(entity =>
        {
            entity.Property(x => x.DisplayName).IsRequired().HasMaxLength(120);
            entity.Property(x => x.Nickname).IsRequired().HasMaxLength(60);
            entity.Property(x => x.NormalizedNickname).IsRequired().HasMaxLength(60);

            entity.HasIndex(x => x.NormalizedNickname).IsUnique();
        });

        modelBuilder.Entity<Vstrecha>(entity =>
        {
            entity.Property(x => x.Notes).HasMaxLength(2000);

            entity.HasOne(x => x.Game)
                .WithMany(x => x.Sessions)
                .HasForeignKey(x => x.GameId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.PlayedAtUtc);

            // Снимок диапазона игроков хранится вместе со встречей.
            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_Sessions_PlayerSnapshot",
                    "\"MinPlayersAtPlay\" >= 1 AND \"MaxPlayersAtPlay\" >= \"MinPlayersAtPlay\"");
                table.HasCheckConstraint(
                    "CK_Sessions_Duration",
                    "\"DurationMinutes\" IS NULL OR \"DurationMinutes\" > 0");
            });
        });

        // Составной ключ не даёт добавить одного игрока во встречу дважды.
        modelBuilder.Entity<UchastnikVstrechi>(entity =>
        {
            entity.HasKey(x => new { x.SessionId, x.PlayerId });

            entity.HasOne(x => x.Session)
                .WithMany(x => x.Participants)
                .HasForeignKey(x => x.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Player)
                .WithMany(x => x.Participations)
                .HasForeignKey(x => x.PlayerId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
