using BoardGameJournal.Modeli;
using Microsoft.EntityFrameworkCore;

namespace BoardGameJournal.Dannye;

public class KontekstBazyDannyh : DbContext
{
    public KontekstBazyDannyh(DbContextOptions<KontekstBazyDannyh> options)
        : base(options)
    {
    }

    public DbSet<Kategoriya> Categories => Set<Kategoriya>();

    public DbSet<NastolnayaIgra> Games => Set<NastolnayaIgra>();

    public DbSet<Igrok> Players => Set<Igrok>();

    public DbSet<Vstrecha> GameSessions => Set<Vstrecha>();

    public DbSet<UchastnikVstrechi> SessionParticipants => Set<UchastnikVstrechi>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Kategoriya>(entity =>
        {
            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(80)
                .UseCollation("NOCASE");

            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<NastolnayaIgra>(entity =>
        {
            entity.Property(x => x.Title).IsRequired().HasMaxLength(160);
            entity.Property(x => x.Description).HasMaxLength(2000);

            entity.HasOne(x => x.Category)
                .WithMany(x => x.Games)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => x.Title);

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
