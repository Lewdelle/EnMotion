namespace EnMotion.Core;

// Reihenfolge des Hinzufügens, nicht alphabetisch, damit man die Reihe blind trifft.
public sealed class Favourites
{
    private readonly List<uint> ids = [];

    public IReadOnlyList<uint> Ids => ids;

    public bool Contains(uint emoteId) => ids.Contains(emoteId);

    public bool Add(uint emoteId)
    {
        if (ids.Contains(emoteId))
            return false;

        ids.Add(emoteId);
        return true;
    }

    public void Toggle(uint emoteId)
    {
        if (!ids.Remove(emoteId))
            ids.Add(emoteId);
    }

    public bool Move(Func<uint, bool> sichtbar, int von, int nach) => Reorder.Move(ids, sichtbar, von, nach);

    public void Load(IEnumerable<uint> gespeichert)
    {
        ids.Clear();

        foreach (var id in gespeichert)
            if (!ids.Contains(id))
                ids.Add(id);
    }
}
