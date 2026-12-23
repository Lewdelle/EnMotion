using System.Text.RegularExpressions;

namespace EnMotion.Core;

public sealed record Variant(ModRef Mod, string? Group = null, string? Option = null)
{
    public bool IsOption => Option is not null;
}

public sealed record VariantEntry(Variant Variant, int Order, int GroupPriority, int OptionPriority);

public static partial class EmotePaths
{
    // chara/human/c0101/animation/a0001/bt_common/emote/pose01_loop.pap -> emote/pose01_loop
    [GeneratedRegex(@"/animation/[^/]+/[^/]+/(?<key>.+)\.pap$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();

    public static string? KeyOf(string gamePath)
    {
        var match = KeyPattern().Match(ModLayoutReader.Normalize(gamePath));
        return match.Success ? match.Groups["key"].Value : null;
    }
}
