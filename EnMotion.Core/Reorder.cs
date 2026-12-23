namespace EnMotion.Core;

public static class Reorder
{
    public static bool Move<T>(List<T> items, Func<T, bool> visible, int von, int nach)
    {
        var plaetze = new List<int>();

        for (var i = 0; i < items.Count; i++)
            if (visible(items[i]))
                plaetze.Add(i);

        if (von == nach || von < 0 || nach < 0 || von >= plaetze.Count || nach >= plaetze.Count)
            return false;

        var sichtbar = plaetze.Select(p => items[p]).ToList();
        var bewegt = sichtbar[von];

        sichtbar.RemoveAt(von);
        sichtbar.Insert(nach, bewegt);

        for (var k = 0; k < plaetze.Count; k++)
            items[plaetze[k]] = sichtbar[k];

        return true;
    }

    public static bool InRow(IReadOnlyCollection<(float MinX, float MinY, float MaxX, float MaxY)> elemente,
        float x, float y, float rand)
    {
        if (elemente.Count == 0)
            return false;

        return x >= elemente.Min(e => e.MinX) - rand && x <= elemente.Max(e => e.MaxX) + rand
            && y >= elemente.Min(e => e.MinY) - rand && y <= elemente.Max(e => e.MaxY) + rand;
    }

    public const float GlideSeconds = 0.14f;

    public static float Ease(float verstrichen, float dauer = GlideSeconds)
    {
        if (dauer <= 0f)
            return 1f;

        var t = Math.Clamp(verstrichen / dauer, 0f, 1f);
        var r = 1f - t;
        return 1f - r * r * r;
    }

    public static List<int> OrderDuringDrag(int anzahl, int von, int luecke)
    {
        var order = Enumerable.Range(0, anzahl).ToList();

        if (von < 0 || von >= anzahl || luecke < 0 || luecke >= anzahl)
            return order;

        order.RemoveAt(von);
        order.Insert(luecke, von);
        return order;
    }

    public static (float X, float Y)[] Positions(IReadOnlyList<float> breiten, int von, int luecke,
        float x0, float y0, float zeilenHoehe, float abstandX, float abstandY, float rechts)
    {
        var ergebnis = new (float X, float Y)[breiten.Count];
        var x = x0;
        var y = y0;
        var ende = x0;
        var erstes = true;

        foreach (var index in OrderDuringDrag(breiten.Count, von, luecke))
        {
            if (!erstes)
            {
                if (ende + abstandX + breiten[index] <= rechts)
                    x = ende + abstandX;
                else
                {
                    x = x0;
                    y += zeilenHoehe + abstandY;
                }
            }

            erstes = false;
            ergebnis[index] = (x, y);
            ende = x + breiten[index];
        }

        return ergebnis;
    }

    public static int DropIndex(IReadOnlyList<(float MinX, float MinY, float MaxX, float MaxY)> rects,
        float x, float y, int von)
    {
        if (rects.Count == 0)
            return von;

        var ziel = 0;
        var kleinster = float.MaxValue;

        for (var i = 0; i < rects.Count; i++)
        {
            var r = rects[i];
            var dx = Math.Max(Math.Max(r.MinX - x, x - r.MaxX), 0f);
            var dy = Math.Max(Math.Max(r.MinY - y, y - r.MaxY), 0f);
            var abstand = dx * dx + dy * dy;

            if (abstand < kleinster)
            {
                kleinster = abstand;
                ziel = i;
            }
        }

        var davor = x < (rects[ziel].MinX + rects[ziel].MaxX) / 2f;
        var platz = davor ? ziel : ziel + 1;
        return platz > von ? platz - 1 : platz;
    }
}
