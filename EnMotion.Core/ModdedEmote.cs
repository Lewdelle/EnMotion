namespace EnMotion.Core;

public sealed record ModdedEmote(EmoteEntry Emote, IReadOnlyList<string> Mods, bool NoneActive = false)
{
    public bool IsModded => Mods.Count > 0;

    public bool HasActiveMod => IsModded && !NoneActive;
}
