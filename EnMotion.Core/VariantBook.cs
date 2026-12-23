namespace EnMotion.Core;

public readonly record struct ChoiceTarget(uint EmoteId, string EmoteName, PoseRef? Pose)
{
    public static ChoiceTarget ForEmote(string name, uint id = 0) => new(id, name, null);

    public static ChoiceTarget ForPose(PoseRef pose) => new(0, string.Empty, pose);

    public bool IsPose => Pose is not null;

    public bool Matches(ChoiceTarget other) =>
        Pose is { } pose ? other.Pose == pose : other.Pose is null && other.EmoteId == EmoteId;
}

public sealed record Choice(ChoiceTarget Target, Variant Variant)
{
    public uint EmoteId => Target.EmoteId;

    public string EmoteName => Target.EmoteName;
}

// Penumbra speichert je Mod, nicht je Ziel, deshalb werden alle Wahlen einer Mod zusammen gesetzt.
public sealed class VariantBook
{
    private readonly List<Choice> choices = [];

    public Variant? ChosenFor(uint emoteId) => ChosenFor(ChoiceTarget.ForEmote(string.Empty, emoteId));

    public Variant? ChosenFor(ChoiceTarget target) => choices.FirstOrDefault(c => c.Target.Matches(target))?.Variant;

    public IReadOnlyList<ModRef> Choose(uint emoteId, string emoteName, Variant variant) =>
        Choose(ChoiceTarget.ForEmote(emoteName, emoteId), variant);

    public IReadOnlyList<ModRef> Choose(ChoiceTarget target, Variant variant)
    {
        var affected = new List<ModRef>();

        if (Release(target) is { } previous)
            affected.Add(previous);

        choices.Add(new Choice(target, variant));

        if (!affected.Contains(variant.Mod))
            affected.Add(variant.Mod);

        return affected;
    }

    public ModRef? Release(uint emoteId) => Release(ChoiceTarget.ForEmote(string.Empty, emoteId));

    public ModRef? Release(ChoiceTarget target)
    {
        var index = choices.FindIndex(c => c.Target.Matches(target));
        if (index < 0)
            return null;

        var mod = choices[index].Variant.Mod;
        choices.RemoveAt(index);
        return mod;
    }

    public IReadOnlyList<ModRef> ReleaseStance(Stance stance)
    {
        var mods = choices
            .Where(c => c.Target.Pose?.Stance == stance)
            .Select(c => c.Variant.Mod)
            .Distinct()
            .ToList();

        choices.RemoveAll(c => c.Target.Pose?.Stance == stance);
        return mods;
    }

    public bool HasChoiceIn(Stance stance) => choices.Any(c => c.Target.Pose?.Stance == stance);

    public IReadOnlyList<Choice> ChoicesIn(ModRef mod) => choices.Where(c => c.Variant.Mod == mod).ToList();

    public int Count => choices.Count;

    public IReadOnlyList<Choice> Choices => choices.ToList();

    public void Clear() => choices.Clear();
}
