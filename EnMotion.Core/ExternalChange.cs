namespace EnMotion.Core;

public static class ExternalChange
{
    public static IReadOnlyList<ChoiceTarget> Overridden(ModIndex index, IEnumerable<Choice> choices, ModRef mod, ModState before, ModState after)
    {
        var switched = before.Enabled != after.Enabled || before.Priority != after.Priority;

        return choices
            .Where(c => Affects(index, c, mod) && (switched || OptionsDiffer(index, c, mod, before, after)))
            .Select(c => c.Target)
            .ToList();
    }

    public static bool SameAs(this ModState a, ModState b) =>
        a.Enabled == b.Enabled && a.Priority == b.Priority
        && a.Options.Keys.Union(b.Options.Keys).All(g => Selected(a, g).SetEquals(Selected(b, g)));

    private static bool Affects(ModIndex index, Choice choice, ModRef mod) =>
        choice.Variant.Mod == mod
        || (choice.Target.Pose is { } pose ? index.ModsOf(pose) : index.ModsOf(choice.Target.EmoteName)).Contains(mod);

    private static bool OptionsDiffer(ModIndex index, Choice choice, ModRef mod, ModState before, ModState after)
    {
        if (index.OptionsOf(mod.Directory, choice.Target)
            .Any(o => Selected(before, o.Group).Contains(o.Option) != Selected(after, o.Group).Contains(o.Option)))
            return true;

        // Bei Einzelauswahl verdeckt die Wahl die ganze Gruppe, nicht nur die eigene Option.
        return choice.Variant.Mod == mod
            && choice.Variant.Group is { } group
            && index.LayoutOf(mod.Directory)?.IsMulti(group) != true
            && !Selected(before, group).SetEquals(Selected(after, group));
    }

    private static HashSet<string> Selected(ModState state, string group) =>
        state.Options.TryGetValue(group, out var options) ? [.. options] : [];
}
