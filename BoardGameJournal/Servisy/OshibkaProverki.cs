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
        Errors = errors.Where(e => !string.IsNullOrWhiteSpace(e)).Distinct().ToList();
    }

    public IReadOnlyList<string> Errors { get; }
}
