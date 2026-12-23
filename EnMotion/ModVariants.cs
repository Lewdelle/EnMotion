using EnMotion.Core;

namespace EnMotion;

public static class ModVariants
{
    // Index = Wert in PenumbraApiEc.
    private static readonly string[] ErrorNames =
    [
        "Success", "NothingChanged", "CollectionMissing", "ModMissing", "OptionGroupMissing", "OptionMissing",
        "CharacterCollectionExists", "LowerPriority", "InvalidGamePath", "FileMissing", "InvalidManipulation",
        "InvalidArgument", "PathRenameFailed", "CollectionExists", "AssignmentCreationDisallowed",
        "AssignmentDeletionDisallowed", "InvalidIdentifier", "SystemDisposed", "AssignmentDeletionFailed",
        "TemporarySettingDisallowed", "TemporarySettingImpossible", "InvalidCredentials", "CollectionInactive",
    ];

    private static readonly VariantBook book = new();

    private static readonly Dictionary<ModRef, ModState> knownSaved = [];
    private static Guid knownCollection;

    public static bool HasChoice(uint emoteId) => book.ChosenFor(emoteId) is not null;

    public static Variant? Effective(ModdedEmote emote)
    {
        if (PenumbraBridge.GetOwnCollection() is not { } collection)
            return null;

        var states = new Dictionary<ModRef, ModState?>();
        foreach (var mod in ModdedEmotes.Index.ModsOf(emote.Emote.Name))
            states[mod] = StateOf(collection, mod, ignoreTemporary: false);

        return VariantSettings.Effective(ModdedEmotes.Index.VariantsOf(emote.Emote.Name), mod => states.GetValueOrDefault(mod));
    }

    public static void Choose(ModdedEmote emote, Variant variant) =>
        Choose([ChoiceTarget.ForEmote(emote.Emote.Name, emote.Emote.Id)], variant);

    public static void Reset(ModdedEmote emote) => Reset(ChoiceTarget.ForEmote(emote.Emote.Name, emote.Emote.Id));

    public static bool HasChoice(PoseRef pose) => book.ChosenFor(ChoiceTarget.ForPose(pose)) is not null;

    public static bool HasPoseChoices(Stance stance) => book.HasChoiceIn(stance);

    public static Variant? Effective(PoseRef pose)
    {
        if (PenumbraBridge.GetOwnCollection() is not { } collection)
            return null;

        var states = StatesOf(collection, ModdedEmotes.Index.ModsOf(pose));
        return VariantSettings.Effective(ModdedEmotes.Index.VariantsOf(pose), mod => states.GetValueOrDefault(mod));
    }

    public static Dictionary<PoseRef, Variant?> EffectiveInStance(Stance stance)
    {
        var result = new Dictionary<PoseRef, Variant?>();

        if (PenumbraBridge.GetOwnCollection() is not { } collection)
            return result;

        var index = ModdedEmotes.Index;
        var states = StatesOf(collection, index.ModsOfStance(stance));

        foreach (var pose in index.StanceVariantsOf(stance).SelectMany(v => v.Poses).Distinct())
            result[pose] = VariantSettings.Effective(index.VariantsOf(pose), mod => states.GetValueOrDefault(mod));

        return result;
    }

    public static void Choose(PoseRef pose, Variant variant) => Choose([ChoiceTarget.ForPose(pose)], variant);

    public static void ChooseStance(Stance stance, Variant variant) =>
        Choose(StanceTargets(stance, variant), variant);

    public static void Reset(PoseRef pose) => Reset(ChoiceTarget.ForPose(pose));

    public static void ResetStance(Stance stance)
    {
        var mods = book.ReleaseStance(stance);
        if (mods.Count == 0)
            return;

        if (PenumbraBridge.GetOwnCollection() is not { } collection)
        {
            ReportFailure(PenumbraBridge.Failed);
            return;
        }

        foreach (var mod in mods)
        {
            var code = Apply(collection, mod);
            if (code != 0)
                ReportFailure(code);
        }
    }

    private static void Choose(IReadOnlyList<ChoiceTarget> targets, Variant variant)
    {
        if (targets.Count == 0)
            return;

        if (PenumbraBridge.GetOwnCollection() is not { } collection)
        {
            ReportFailure(PenumbraBridge.Failed);
            return;
        }

        // Erst die Mods der bisherigen Wahlen, sonst rechnet die neue Priorität mit alten Einstellungen.
        var affected = new List<ModRef>();
        foreach (var target in targets)
        {
            foreach (var mod in book.Choose(target, variant))
            {
                if (mod != variant.Mod && !affected.Contains(mod))
                    affected.Add(mod);
            }
        }

        affected.Add(variant.Mod);

        foreach (var mod in affected)
        {
            var code = Apply(collection, mod);
            if (code != 0)
            {
                foreach (var target in targets)
                    book.Release(target);

                ReportFailure(code);
                return;
            }
        }

        RememberSaved(collection);
    }

    // Eine Änderung von außen, etwa per /penumbra-Befehl, bliebe sonst unter der vorläufigen Wahl verborgen.
    public static void FollowSavedSettings()
    {
        if (!PenumbraBridge.TakeSavedSettingsChange() || book.Count == 0)
            return;

        if (PenumbraBridge.GetOwnCollection() is not { } collection || collection != knownCollection)
            return;

        var affected = new HashSet<ModRef>();

        foreach (var (mod, before) in knownSaved.ToList())
        {
            if (StateOf(collection, mod, ignoreTemporary: true) is not { } after || before.SameAs(after))
                continue;

            foreach (var target in ExternalChange.Overridden(ModdedEmotes.Index, book.Choices, mod, before, after))
            {
                if (book.Release(target) is { } released)
                    affected.Add(released);
            }

            if (book.ChoicesIn(mod).Count > 0)
                affected.Add(mod);
        }

        foreach (var mod in affected)
        {
            var code = Apply(collection, mod);
            if (code > 1 || code == PenumbraBridge.Failed)
                ReportFailure(code);
        }

        RememberSaved(collection);
    }

    private static void RememberSaved(Guid collection)
    {
        knownCollection = collection;
        knownSaved.Clear();

        foreach (var mod in book.Choices.SelectMany(c => ModsAt(c.Target).Append(c.Variant.Mod)).Distinct())
        {
            if (StateOf(collection, mod, ignoreTemporary: true) is { } state)
                knownSaved[mod] = state;
        }
    }

    private static IReadOnlyList<ModRef> ModsAt(ChoiceTarget target) =>
        target.Pose is { } pose ? ModdedEmotes.Index.ModsOf(pose) : ModdedEmotes.Index.ModsOf(target.EmoteName);

    private static void Reset(ChoiceTarget target)
    {
        if (book.Release(target) is not { } mod)
            return;

        if (PenumbraBridge.GetOwnCollection() is not { } collection)
        {
            ReportFailure(PenumbraBridge.Failed);
            return;
        }

        var code = Apply(collection, mod);
        if (code != 0)
            ReportFailure(code);
    }

    public static void ResetAll()
    {
        book.Clear();
        PenumbraBridge.RemoveAllTemporary();
    }

    public static int ChoiceCount => book.Count;

    public static void ResetEverything()
    {
        book.Clear();

        // 1 ist NothingChanged.
        var code = PenumbraBridge.RemoveAllTemporary();
        if (code > 1 || code == PenumbraBridge.Failed)
            ReportFailure(code);
    }

    public sealed record Stand(Dictionary<ModRef, ModState?> Current, Dictionary<ModRef, ModState?> Saved);

    // Ein Penumbra-Aufruf je Mod, deshalb nicht in jedem Frame.
    public static Stand? ReadStand(IEnumerable<ModRef> candidates)
    {
        if (PenumbraBridge.GetOwnCollection() is not { } collection)
            return null;

        var chosen = book.Choices.Select(c => c.Variant.Mod);
        var candidateList = candidates.Distinct().ToList();

        var current = new Dictionary<ModRef, ModState?>();
        foreach (var mod in ModdedEmotes.Index.RelatedMods(candidateList).Concat(chosen).Distinct())
            current[mod] = StateOf(collection, mod, ignoreTemporary: false);

        var saved = new Dictionary<ModRef, ModState?>();
        foreach (var mod in candidateList.Concat(chosen).Distinct())
            saved[mod] = StateOf(collection, mod, ignoreTemporary: true);

        return new Stand(current, saved);
    }

    public static VariantEffect Preview(Stand stand, Variant variant, IReadOnlyList<ChoiceTarget> targets) =>
        VariantEffects.Compute(ModdedEmotes.Index, variant, targets, book.Choices,
            m => stand.Current.GetValueOrDefault(m), m => stand.Saved.GetValueOrDefault(m));

    public static IReadOnlyList<ChoiceTarget> StanceTargets(Stance stance, Variant variant) =>
        ModdedEmotes.Index.PosesOf(variant)
            .Where(p => p.Stance == stance && p.Index >= 1)
            .Select(ChoiceTarget.ForPose)
            .ToList();

    private static int Apply(Guid collection, ModRef mod)
    {
        var choices = book.ChoicesIn(mod);
        if (choices.Count == 0)
            return PenumbraBridge.RemoveTemporary(mod.Directory, mod.Name);

        // Grundlage sind die gespeicherten Einstellungen, nicht die früheren vorläufigen.
        var saved = PenumbraBridge.GetModSetting(collection, mod.Directory, mod.Name, ignoreTemporary: true);
        if (saved.Code != 0)
            return saved.Code;

        var index = ModdedEmotes.Index;
        var options = VariantSettings.Apply(
            index.LayoutOf(mod.Directory),
            saved.Options,
            choices.Select(c => (c.Target, c.Variant)),
            target => index.OptionsOf(mod.Directory, target));

        var priority = choices.Max(c => ModPriority.Target(mod.Directory, Settings(collection, c.Target)));

        return PenumbraBridge.SetTemporary(
            mod.Directory,
            mod.Name,
            priority,
            options.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<string>)kv.Value));
    }

    private static IEnumerable<ModSetting> Settings(Guid collection, ChoiceTarget target)
    {
        foreach (var mod in ModsAt(target))
        {
            var s = PenumbraBridge.GetModSetting(collection, mod.Directory, mod.Name);
            if (s.Code == 0)
                yield return new ModSetting(mod.Directory, s.Enabled, s.Priority);
        }
    }

    private static Dictionary<ModRef, ModState?> StatesOf(Guid collection, IEnumerable<ModRef> mods)
    {
        var states = new Dictionary<ModRef, ModState?>();
        foreach (var mod in mods)
            states[mod] = StateOf(collection, mod, ignoreTemporary: false);

        return states;
    }

    private static ModState? StateOf(Guid collection, ModRef mod, bool ignoreTemporary)
    {
        var s = PenumbraBridge.GetModSetting(collection, mod.Directory, mod.Name, ignoreTemporary);
        return s.Code == 0 ? new ModState(s.Enabled, s.Priority, s.Options) : null;
    }

    private static void ReportFailure(int code)
    {
        var detail = code == PenumbraBridge.Failed
            ? PenumbraBridge.LastError ?? "?"
            : $"{code} ({(code >= 0 && code < ErrorNames.Length ? ErrorNames[code] : "Unknown")})";

        Plugin.Chat.PrintError("[EnMotion] " + Loc.T($"Penumbra error: {detail}", $"Penumbra-Fehler: {detail}"));
    }
}
