namespace BoardGameJournal.Servisy;

public sealed record UchastnikDlyaProverki(int PlayerId, bool IsArchived, bool IsExisting);

/// <summary>Чистые бизнес-правила состава и полей встречи (без БД).</summary>
public static class PravilaVstrechi
{
    /// <summary>
    /// Проверяет поля встречи и состав. Возвращает список ошибок, пустой список означает успех.
    /// Диапазон игроков передаётся готовым: для новой встречи это правила игры, для старой - снимок.
    /// </summary>
    public static IReadOnlyList<string> Validate(
        DateTime playedAtUtc,
        int? durationMinutes,
        IReadOnlyList<UchastnikDlyaProverki> participants,
        int minPlayers,
        int maxPlayers,
        DateTime utcNow)
    {
        var errors = new List<string>();

        // Дата может прийти без отметки UTC, считаем её универсальным временем.
        if (playedAtUtc.Kind != DateTimeKind.Utc)
        {
            playedAtUtc = DateTime.SpecifyKind(playedAtUtc, DateTimeKind.Utc);
        }

        // Журнал хранит только уже прошедшие партии.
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

        // Повтор игрока запрещён и в форме, и составным ключом в БД.
        if (participants.GroupBy(p => p.PlayerId).Any(g => g.Count() > 1))
        {
            errors.Add("Один игрок указан в составе несколько раз.");
        }

        // Если состав пуст, про диапазон отдельно не пишем, чтобы не дублировать ошибку.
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

        // Архивного игрока можно оставить в старой встрече, но не добавить в новую.
        if (participants.Any(p => p.IsArchived && !p.IsExisting))
        {
            errors.Add("Архивного игрока нельзя добавить в новую запись встречи.");
        }

        return errors;
    }
}
