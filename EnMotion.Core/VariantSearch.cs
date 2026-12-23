namespace EnMotion.Core;

public static class VariantSearch
{
    public static IReadOnlyList<T> Filter<T>(IEnumerable<T> entries, string text, Func<T, Variant> variantOf)
    {
        var term = text.Trim();
        if (term.Length == 0)
            return entries.ToList();

        bool Hit(string? name) => name?.Contains(term, StringComparison.CurrentCultureIgnoreCase) ?? false;

        return entries
            .Where(e =>
            {
                var v = variantOf(e);
                return Hit(v.Mod.Name) || Hit(v.Group) || Hit(v.Option);
            })
            .ToList();
    }
}
