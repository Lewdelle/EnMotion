namespace EnMotion.Core;

// byte, weil Core den Enum des Spiels nicht kennt.
public sealed class PoseFavouriteEntry
{
    public byte Stance { get; set; }
    public byte Index { get; set; }
}

public sealed class PoseFavourites
{
    private readonly List<(byte Stance, byte Index)> items = [];

    public IReadOnlyList<(byte Stance, byte Index)> Items => items;

    public bool Contains(byte stance, byte index) => items.Contains((stance, index));

    public void Toggle(byte stance, byte index)
    {
        if (!items.Remove((stance, index)))
            items.Add((stance, index));
    }

    public IReadOnlyList<byte> IndicesOf(byte stance) =>
        items.Where(p => p.Stance == stance).Select(p => p.Index).ToList();

    public bool Move(byte stance, Func<byte, bool> sichtbar, int von, int nach) =>
        Reorder.Move(items, p => p.Stance == stance && sichtbar(p.Index), von, nach);

    public void Load(IEnumerable<PoseFavouriteEntry> gespeichert)
    {
        items.Clear();

        foreach (var e in gespeichert)
            if (!items.Contains((e.Stance, e.Index)))
                items.Add((e.Stance, e.Index));
    }

    public List<PoseFavouriteEntry> ToEntries() =>
        items.Select(p => new PoseFavouriteEntry { Stance = p.Stance, Index = p.Index }).ToList();
}
