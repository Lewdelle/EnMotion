using System.Text.Json;
using Dalamud.Plugin.Services;
using EnMotion.Core;

namespace EnMotion;

public static class ModdedEmotes
{
    private static IReadOnlyList<EmoteEntry>? allEntries;
    private static Dictionary<string, EmoteEntry>? catalogByName;
    private static Dictionary<string, List<string>>? namesByKey;
    private static IReadOnlyDictionary<uint, Stance>? sitStances;
    private static string? lastPoseSummary;

    private static readonly Dictionary<string, (long Stamp, ModLayout? Layout)> layoutCache = new(StringComparer.Ordinal);

    public static ModIndex Index { get; private set; } = ModIndex.Empty;

    public static Stance? StanceOf(uint emoteId) =>
        sitStances is not null && sitStances.TryGetValue(emoteId, out var stance) ? stance : null;

    public static IReadOnlyList<ModdedEmote> Find(IDataManager data)
    {
        var entries = allEntries ??= EmoteCatalog.LoadAll(data);

        var catalog = catalogByName ??= entries
            .GroupBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.CurrentCultureIgnoreCase);

        var byKey = namesByKey ??= BuildKeyMap(entries);
        // Ein leeres Ergebnis nicht merken, sonst bleibt die Tabelle für immer leer.
        if (sitStances is not { Count: > 0 })
            sitStances = EmoteCatalog.LoadSitStances(data);
        var sit = sitStances;
        var root = PenumbraBridge.GetModRoot();

        Index = ModIndex.Build(
            PenumbraBridge.GetMods()
                .Select(kv => (new ModRef(kv.Key, kv.Value), (IEnumerable<string>)PenumbraBridge.GetChangedItems(kv.Key, kv.Value).Keys))
                .ToList(),
            mod => root is null ? null : ReadLayout(root, mod),
            key => byKey.TryGetValue(key, out var names) ? names : []);

        var poseSummary = $"Pose variants: {Index.PoseVariantCount} variants for {Index.PoseCount} poses from {Index.PoseModCount} mods.";
        if (poseSummary != lastPoseSummary)
        {
            Plugin.Log.Information(poseSummary);
            lastPoseSummary = poseSummary;
        }

        const string prefix = "Emote: ";
        var active = PenumbraBridge.GetActiveChangedItems().Keys
            .Where(k => k.StartsWith(prefix, StringComparison.Ordinal))
            .Select(k => k[prefix.Length..].Trim())
            .ToHashSet(StringComparer.CurrentCultureIgnoreCase);

        var result = new List<ModdedEmote>();

        foreach (var emoteName in Index.EmoteNames)
        {
            if (catalog.TryGetValue(emoteName, out var emote))
            {
                var mods = Index.ModsOf(emoteName).Select(m => m.Name).Distinct().ToList();
                result.Add(new ModdedEmote(emote, mods, NoneActive: !active.Contains(emoteName)));
            }
        }

        AddSitEmotes(result, entries, sit);

        return [.. result.OrderBy(m => m.Emote.Name, StringComparer.CurrentCulture)];
    }

    private static void AddSitEmotes(List<ModdedEmote> result, IReadOnlyList<EmoteEntry> entries, IReadOnlyDictionary<uint, Stance> sit)
    {
        var collection = PenumbraBridge.GetOwnCollection();
        var enabled = new Dictionary<string, bool>(StringComparer.Ordinal);

        bool IsEnabled(ModRef mod)
        {
            if (!enabled.TryGetValue(mod.Directory, out var on))
            {
                on = collection is { } c
                    && PenumbraBridge.GetModSetting(c, mod.Directory, mod.Name) is { Code: 0, Enabled: true };
                enabled[mod.Directory] = on;
            }

            return on;
        }

        foreach (var (id, stance) in sit)
        {
            var poseMods = Index.ModsOfStance(stance);
            if (poseMods.Count == 0 || entries.FirstOrDefault(e => e.Id == id) is not { } emote)
                continue;

            var at = result.FindIndex(m => m.Emote.Id == id);
            var existing = at >= 0 ? result[at] : null;
            var mods = (existing?.Mods ?? []).Concat(poseMods.Select(m => m.Name)).Distinct().ToList();
            var noneActive = (existing?.NoneActive ?? true) && !poseMods.Any(IsEnabled);
            var merged = new ModdedEmote(emote, mods, noneActive);

            if (at >= 0)
                result[at] = merged;
            else
                result.Add(merged);
        }
    }

    private static Dictionary<string, List<string>> BuildKeyMap(IReadOnlyList<EmoteEntry> entries)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in entries)
        {
            foreach (var key in entry.AnimationKeys)
            {
                if (!map.TryGetValue(key, out var names))
                    map[key] = names = [];

                if (!names.Contains(entry.Name))
                    names.Add(entry.Name);
            }
        }

        return map;
    }

    private static ModLayout? ReadLayout(string root, ModRef mod)
    {
        var folder = Path.Combine(root, mod.Directory);
        if (!Directory.Exists(folder))
            return null;

        // Penumbra 1.7 führt alles in meta.json, ältere Mods haben noch default_mod.json und group_*.json.
        var metaFile = Path.Combine(folder, "meta.json");
        var defaultFile = Path.Combine(folder, "default_mod.json");
        var groupFiles = Directory.EnumerateFiles(folder, "group_*.json")
            .Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .ToList();

        var stamp = 17L;
        foreach (var file in groupFiles.Prepend(defaultFile).Prepend(metaFile).Select(f => new FileInfo(f)).Where(f => f.Exists))
            stamp = HashCode.Combine(stamp, file.Name, file.LastWriteTimeUtc.Ticks, file.Length);

        if (layoutCache.TryGetValue(mod.Directory, out var cached) && cached.Stamp == stamp)
            return cached.Layout;

        ModLayout? layout = null;

        try
        {
            layout = File.Exists(metaFile) ? ModLayoutReader.ParseMeta(File.ReadAllText(metaFile)) : null;

            layout ??= ModLayoutReader.Parse(
                File.Exists(defaultFile) ? File.ReadAllText(defaultFile) : null,
                groupFiles.Select(f => File.ReadAllText(f)).ToList());
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            // Eine kaputte Datei darf die Liste nicht verhindern; die Mod bleibt als Ganzes wählbar.
            Plugin.Log.Warning($"Could not read the files of mod {mod.Directory}: {e.Message}");
        }

        layoutCache[mod.Directory] = (stamp, layout);
        return layout;
    }
}
