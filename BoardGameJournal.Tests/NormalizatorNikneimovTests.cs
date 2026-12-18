using BoardGameJournal.Servisy;

namespace BoardGameJournal.Tests;

/// <summary>Проверки нормализации псевдонимов для сравнения и хранения.</summary>
public class NormalizatorNikneimovTests
{
    // Для сравнения важны регистр и пробелы, пустой ввод даёт пустую строку.
    [Theory]
    [InlineData("  Анна   Иванова  ", "анна иванова")]
    [InlineData("ANNA", "anna")]
    [InlineData("  mixed\tCase  ", "mixed case")]
    [InlineData(null, "")]
    [InlineData("   ", "")]
    public void Normalize_TrimsCollapsesAndLowercases(string? input, string expected)
    {
        Assert.Equal(expected, NormalizatorNikneimov.Normalize(input));
    }

    // Clean используется для сохранения: регистр и красота имени остаются.
    [Fact]
    public void Clean_KeepsCaseButRemovesExtraSpaces()
    {
        Assert.Equal("Анна Иванова", NormalizatorNikneimov.Clean("  Анна   Иванова "));
    }
}
