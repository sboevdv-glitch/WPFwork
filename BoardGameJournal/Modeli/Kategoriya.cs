namespace BoardGameJournal.Modeli;

/// <summary>Категория настольных игр (справочник).</summary>
public class Kategoriya
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public List<NastolnayaIgra> Games { get; set; } = new();
}
