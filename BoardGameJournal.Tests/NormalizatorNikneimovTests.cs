using BoardGameJournal.Servisy;

namespace BoardGameJournal.Tests;

public class NormalizatorNikneimovTests
{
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

    [Fact]
    public void Clean_KeepsCaseButRemovesExtraSpaces()
    {
        Assert.Equal("Анна Иванова", NormalizatorNikneimov.Clean("  Анна   Иванова "));
    }
}
