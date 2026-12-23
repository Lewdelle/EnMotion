namespace EnMotion.Core;

public readonly record struct ModSetting(string Mod, bool Enabled, int Priority);

public static class ModPriority
{
    public static int Target(string chosen, IEnumerable<ModSetting> settings)
    {
        var own = 0;
        int? othersMax = null;

        foreach (var s in settings)
        {
            if (s.Mod == chosen)
                own = s.Priority;
            else if (s.Enabled)
                othersMax = othersMax is { } m ? Math.Max(m, s.Priority) : s.Priority;
        }

        return othersMax is { } max ? Math.Max(own, max + 1) : own;
    }
}
