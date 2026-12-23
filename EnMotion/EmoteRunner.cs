using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace EnMotion;

// Bewusst nicht über die Chatbox: Der nötige Hook bricht nach Patches.
public static unsafe class EmoteRunner
{
    public static void Play(uint emoteId)
    {
        var agent = AgentEmote.Instance();

        if (agent is null)
            return;

        agent->ExecuteEmote((ushort)emoteId, null, false, false);
    }

    public static bool CanPlay(uint emoteId)
    {
        var agent = AgentEmote.Instance();

        return agent is not null && agent->CanUseEmote((ushort)emoteId);
    }

    public static bool IsUnlocked(uint emoteId)
    {
        var state = UIState.Instance();

        return state is not null && state->IsEmoteUnlocked((ushort)emoteId);
    }
}
