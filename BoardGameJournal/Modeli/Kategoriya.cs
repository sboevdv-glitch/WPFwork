namespace BoardGameJournal.Modeli;

/// <summary>Категория настольных игр (справочник).</summary>
public class Kategoriya
{
    public int Id { get; set; }

    /// <summary>Название категории, уникальное без учёта регистра.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Игры, привязанные к категории.</summary>
    public List<NastolnayaIgra> Games { get; set; } = new();
}
