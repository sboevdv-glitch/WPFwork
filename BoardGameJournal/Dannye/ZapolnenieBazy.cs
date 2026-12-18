using BoardGameJournal.Dannye;
using BoardGameJournal.Modeli;
using Microsoft.EntityFrameworkCore;

namespace BoardGameJournal.Dannye;

/// <summary>Однократное заполнение пустой учебной базы вымышленными примерами.</summary>
public static class ZapolnenieBazy
{
    /// <summary>Создаёт демонстрационные данные, только если справочник категорий пуст.</summary>
    public static async Task SeedAsync(KontekstBazyDannyh db, CancellationToken cancellationToken = default)
    {
        if (await db.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        // Сначала категории, затем игры и игроки, потом встречи с участниками.
        var strategies = new Kategoriya { Name = "Стратегии" };
        var party = new Kategoriya { Name = "Вечеринки" };
        var cooperative = new Kategoriya { Name = "Кооперативные" };
        db.Categories.AddRange(strategies, party, cooperative);

        // Демонстрационный каталог: игры разных жанров и диапазонов игроков.
        var carcassonne = new NastolnayaIgra
        {
            Category = strategies,
            Title = "Каркассон",
            MinPlayers = 2,
            MaxPlayers = 5,
            ExpectedDurationMinutes = 45,
            Description = "Выкладывание тайлов и захват территорий. Учебная запись для демонстрации каталога."
        };

        var dixit = new NastolnayaIgra
        {
            Category = party,
            Title = "Диксит",
            MinPlayers = 3,
            MaxPlayers = 6,
            ExpectedDurationMinutes = 30,
            Description = "Ассоциативная игра с картами. Несколько победителей допустимы по правилам."
        };

        var pandemic = new NastolnayaIgra
        {
            Category = cooperative,
            Title = "Пандемия",
            MinPlayers = 2,
            MaxPlayers = 4,
            ExpectedDurationMinutes = 60,
            Description = "Кооперативная игра: участники выигрывают или проигрывают вместе."
        };

        var splendor = new NastolnayaIgra
        {
            Category = strategies,
            Title = "Сплэндор",
            MinPlayers = 2,
            MaxPlayers = 4,
            ExpectedDurationMinutes = 30,
            Description = "Экономическая стратегия о торговле драгоценными камнями."
        };

        db.Games.AddRange(carcassonne, dixit, pandemic, splendor);

        // Игроки с разными псевдонимами, все активные.
        var anna = new Igrok
        {
            DisplayName = "Анна",
            Nickname = "anna",
            NormalizedNickname = "anna"
        };
        var boris = new Igrok
        {
            DisplayName = "Борис",
            Nickname = "boris",
            NormalizedNickname = "boris"
        };
        var viktor = new Igrok
        {
            DisplayName = "Виктор",
            Nickname = "viktor",
            NormalizedNickname = "viktor"
        };
        db.Players.AddRange(anna, boris, viktor);

        // История встреч: одиночный победитель, несколько победителей и ничья без очков.
        // Снимок диапазона игроков заполняем вручную, как это делает сервис встреч.
        var now = DateTime.UtcNow;
        var firstSession = new Vstrecha
        {
            Game = carcassonne,
            PlayedAtUtc = now.AddDays(-14),
            DurationMinutes = 50,
            Notes = "Первая партия в новой компании.",
            MinPlayersAtPlay = 2,
            MaxPlayersAtPlay = 5,
            Participants =
            {
                new UchastnikVstrechi { Player = anna, Score = 45, IsWinner = false },
                new UchastnikVstrechi { Player = boris, Score = 52, IsWinner = true },
                new UchastnikVstrechi { Player = viktor, Score = 50, IsWinner = false }
            }
        };

        var secondSession = new Vstrecha
        {
            Game = dixit,
            PlayedAtUtc = now.AddDays(-7),
            DurationMinutes = 35,
            Notes = "Победителя отметили вручную.",
            MinPlayersAtPlay = 3,
            MaxPlayersAtPlay = 6,
            Participants =
            {
                new UchastnikVstrechi { Player = anna, Score = null, IsWinner = true },
                new UchastnikVstrechi { Player = boris, Score = null, IsWinner = false },
                new UchastnikVstrechi { Player = viktor, Score = null, IsWinner = false }
            }
        };

        var thirdSession = new Vstrecha
        {
            Game = pandemic,
            PlayedAtUtc = now.AddDays(-3),
            DurationMinutes = 65,
            Notes = "Кооперативная победа: отмечены все участники.",
            MinPlayersAtPlay = 2,
            MaxPlayersAtPlay = 4,
            Participants =
            {
                new UchastnikVstrechi { Player = anna, Score = null, IsWinner = true },
                new UchastnikVstrechi { Player = viktor, Score = null, IsWinner = true }
            }
        };

        var fourthSession = new Vstrecha
        {
            Game = carcassonne,
            PlayedAtUtc = now.AddDays(-1),
            DurationMinutes = 40,
            Notes = null,
            MinPlayersAtPlay = 2,
            MaxPlayersAtPlay = 5,
            Participants =
            {
                new UchastnikVstrechi { Player = anna, Score = 60, IsWinner = true },
                new UchastnikVstrechi { Player = boris, Score = 58, IsWinner = false }
            }
        };

        // Встречи и участники сохраняются одним SaveChanges.
        db.GameSessions.AddRange(firstSession, secondSession, thirdSession, fourthSession);

        await db.SaveChangesAsync(cancellationToken);
    }
}
