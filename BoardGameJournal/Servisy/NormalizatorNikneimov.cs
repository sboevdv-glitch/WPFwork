using System.Text.RegularExpressions;

namespace BoardGameJournal.Servisy;

/// <summary>Нормализация псевдонима игрока для проверки уникальности.</summary>
public static partial class NormalizatorNikneimov
{
    /// <summary>
    /// Приводит псевдоним к виду для сравнения: без крайних пробелов,
    /// с одиночными пробелами внутри и в нижнем регистре.
    /// </summary>
    public static string Normalize(string? nickname)
    {
        if (string.IsNullOrWhiteSpace(nickname))
        {
            return string.Empty;
        }

        var trimmed = nickname.Trim();
        var collapsed = WhitespaceRegex().Replace(trimmed, " ");
        return collapsed.ToLowerInvariant();
    }

    /// <summary>Очищает текст для хранения: убирает лишние пробелы, регистр сохраняет.</summary>
    public static string Clean(string? nickname)
    {
        if (string.IsNullOrWhiteSpace(nickname))
        {
            return string.Empty;
        }

        return WhitespaceRegex().Replace(nickname.Trim(), " ");
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
