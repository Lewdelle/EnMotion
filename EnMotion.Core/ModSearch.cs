namespace EnMotion.Core;

public sealed record ModHit(Variant Variant, string? Emote, PoseRef? Pose);

public static class ModSearch
{
    public const int MinLength = 2;

    public static (IReadOnlyList<ModHit> Hits, int Total) Find(ModIndex index, string text, int limit, Func<string, bool>? emoteAllowed = null)
    {
        var term = text.Trim();
        if (term.Length < MinLength)
            return ([], 0);

        var hits = VariantSearch.Filter(index.AllVariants, term, v => v)
            .OrderBy(v => v.Mod.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(v => v.Mod.Directory, StringComparer.Ordinal)
            .SelectMany(v => index.EmotesOf(v)
                .Where(e => emoteAllowed is null || emoteAllowed(e))
                .Select(e => new ModHit(v, e, null))
                .Concat(index.PosesOf(v).Select(p => new ModHit(v, null, p))))
            .ToList();

        return (hits.Take(limit).ToList(), hits.Count);
    }
}
