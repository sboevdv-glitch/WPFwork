namespace BoardGameJournal.Servisy;

/// <summary>Ошибка бизнес-правила, которую можно показать пользователю.</summary>
public sealed class OshibkaProverki : Exception
{
    public OshibkaProverki(string error)
        : this(new[] { error })
    {
    }

    public OshibkaProverki(IEnumerable<string> errors)
        : base(string.Join(Environment.NewLine, errors))
    {
        // Убираем пустые и повторяющиеся сообщения, порядок проверок сохраняем.
        Errors = errors.Where(e => !string.IsNullOrWhiteSpace(e)).Distinct().ToList();
    }

    /// <summary>Список ошибок для вывода в форме.</summary>
    public IReadOnlyList<string> Errors { get; }
}
