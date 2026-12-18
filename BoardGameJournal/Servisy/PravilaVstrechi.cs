namespace BoardGameJournal.Servisy;

public sealed record UchastnikDlyaProverki(int PlayerId, bool IsArchived, bool IsExisting);

/// <summary>Чистые бизнес-правила состава и полей встречи (без БД).</summary>
public static class PravilaVstrechi
{
    public static IReadOnlyList<string> Validate(
        DateTime playedAtUtc,
        int? durationMinutes,
        IReadOnlyList<UchastnikDlyaProverki> participants,
        int minPlayers,
        int maxPlayers,
        DateTime utcNow)
    {
        var errors = new List<string>();

        if (playedAtUtc.Kind != DateTimeKind.Utc)
        {
            playedAtUtc = DateTime.SpecifyKind(playedAtUtc, DateTimeKind.Utc);
        }

        if (playedAtUtc > utcNow)
        {
            errors.Add("Нельзя записать встречу на будущее: журнал хранит только состоявшиеся партии.");
        }

        if (durationMinutes is <= 0)
        {
            errors.Add("Фактическая длительность должна быть положительным числом минут.");
        }

        if (participants.Count == 0)
        {
            errors.Add("Добавьте в состав хотя бы одного участника.");
        }

        if (participants.GroupBy(p => p.PlayerId).Any(g => g.Count() > 1))
        {
            errors.Add("Один игрок указан в составе несколько раз.");
        }

        if (participants.Count > 0 && minPlayers >= 1)
        {
            if (participants.Count < minPlayers)
            {
                errors.Add($"В этой игре должно быть не меньше {minPlayers} участник(ов), выбрано {participants.Count}.");
            }

            if (participants.Count > maxPlayers)
            {
                errors.Add($"В этой игре должно быть не больше {maxPlayers} участник(ов), выбрано {participants.Count}.");
            }
        }

        if (participants.Any(p => p.IsArchived && !p.IsExisting))
        {
            errors.Add("Архивного игрока нельзя добавить в новую запись встречи.");
        }

        return errors;
    }
}
