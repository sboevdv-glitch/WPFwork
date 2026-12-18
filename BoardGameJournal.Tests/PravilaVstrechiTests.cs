using BoardGameJournal.Servisy;

namespace BoardGameJournal.Tests;

/// <summary>Модульные тесты правил состава и полей встречи, без базы данных.</summary>
public class PravilaVstrechiTests
{
    // Фиксированное «сейчас», чтобы проверка будущей даты не зависела от часов.
    private static readonly DateTime NowUtc = new(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);

    // Активные и новые участники по умолчанию; архивные флаги меняются в отдельных тестах.
    private static List<UchastnikDlyaProverki> Participants(params int[] ids)
    {
        return ids.Select(id => new UchastnikDlyaProverki(id, false, false)).ToList();
    }

    [Fact]
    public void Validate_AcceptsCorrectSession()
    {
        var errors = PravilaVstrechi.Validate(
            NowUtc.AddHours(-1),
            45,
            Participants(1, 2, 3),
            2,
            4,
            NowUtc);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_RejectsFutureDate()
    {
        var errors = PravilaVstrechi.Validate(
            NowUtc.AddMinutes(1),
            45,
            Participants(1, 2),
            2,
            4,
            NowUtc);

        Assert.Contains(errors, e => e.Contains("будущее", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Validate_RejectsNonPositiveDuration(int duration)
    {
        var errors = PravilaVstrechi.Validate(
            NowUtc.AddDays(-1),
            duration,
            Participants(1, 2),
            2,
            4,
            NowUtc);

        Assert.Contains(errors, e => e.Contains("длительность", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_AllowsUnknownDuration()
    {
        var errors = PravilaVstrechi.Validate(
            NowUtc.AddDays(-1),
            null,
            Participants(1, 2),
            2,
            4,
            NowUtc);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_RejectsEmptyParticipants()
    {
        var errors = PravilaVstrechi.Validate(
            NowUtc.AddDays(-1),
            30,
            new List<UchastnikDlyaProverki>(),
            1,
            4,
            NowUtc);

        Assert.Contains(errors, e => e.Contains("хотя бы одного", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_RejectsDuplicateParticipant()
    {
        var errors = PravilaVstrechi.Validate(
            NowUtc.AddDays(-1),
            30,
            Participants(1, 1, 2),
            2,
            4,
            NowUtc);

        Assert.Contains(errors, e => e.Contains("несколько раз", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Validate_RejectsCountOutsideRange(int count)
    {
        var ids = Enumerable.Range(1, count).ToArray();
        var errors = PravilaVstrechi.Validate(
            NowUtc.AddDays(-1),
            30,
            Participants(ids),
            2,
            4,
            NowUtc);

        Assert.Contains(errors, e => e.Contains("участник", StringComparison.OrdinalIgnoreCase));
    }

    // Границы диапазона включены: 2 и 4 участника при правилах 2-4 допустимы.
    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void Validate_AcceptsCountOnBoundaries(int count)
    {
        var ids = Enumerable.Range(1, count).ToArray();
        var errors = PravilaVstrechi.Validate(
            NowUtc.AddDays(-1),
            30,
            Participants(ids),
            2,
            4,
            NowUtc);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_RejectsNewArchivedParticipant()
    {
        var participants = new List<UchastnikDlyaProverki>
        {
            new(1, false, false),
            new(2, true, false)
        };

        var errors = PravilaVstrechi.Validate(
            NowUtc.AddDays(-1),
            30,
            participants,
            2,
            4,
            NowUtc);

        Assert.Contains(errors, e => e.Contains("Архивного", StringComparison.OrdinalIgnoreCase));
    }

    // Архивный игрок, который уже был в этой встрече (IsExisting = true), не считается ошибкой.
    [Fact]
    public void Validate_AllowsExistingArchivedParticipant()
    {
        var participants = new List<UchastnikDlyaProverki>
        {
            new(1, false, false),
            new(2, true, true)
        };

        var errors = PravilaVstrechi.Validate(
            NowUtc.AddDays(-1),
            30,
            participants,
            2,
            4,
            NowUtc);

        Assert.Empty(errors);
    }

    // За один вызов проверка должна вернуть все найденные ошибки, а не только первую.
    [Fact]
    public void Validate_CollectsSeveralErrors()
    {
        var errors = PravilaVstrechi.Validate(
            NowUtc.AddDays(1),
            -1,
            Participants(1, 1),
            5,
            6,
            NowUtc);

        Assert.True(errors.Count >= 4);
    }
}
