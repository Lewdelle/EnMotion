using EnMotion.Core;
using Xunit;

namespace EnMotion.Core.Tests;

public class ExternalChangeTests
{
    private static readonly ModRef Pack = new("pack", "Pack");
    private static readonly ModRef Rival = new("rival", "Rival");
    private static readonly ModRef Other = new("other", "Other");

    private const string Dir = "chara/human/c0101/animation/a0001/bt_common/emote/";

    private static ModLayout Layout(string type) => ModLayoutReader.Parse(null,
    [
        $$"""
        { "Name": "Dances", "Type": "{{type}}", "Options": [
            { "Name": "Slow", "Files": { "{{Dir}}wave.pap": "x.pap" } },
            { "Name": "Fast", "Files": { "{{Dir}}wave.pap": "x.pap" } },
            { "Name": "Bow", "Files": { "{{Dir}}bow.pap": "x.pap" } }
        ] }
        """,
        """{ "Name": "Voice", "Type": "Multi", "Options": [ { "Name": "Moan", "Files": { "sound/voice.scd": "x.scd" } } ] }""",
    ]);

    private static ModIndex Index(string type = "Multi") => ModIndex.Build(
        [(Pack, ["Emote: Wave", "Emote: Bow"]), (Rival, ["Emote: Wave"]), (Other, ["Emote: Bow"])],
        mod => mod == Pack ? Layout(type) : null,
        key => key switch { "emote/wave" => ["Wave"], "emote/bow" => ["Bow"], _ => [] });

    private static readonly ChoiceTarget Wave = ChoiceTarget.ForEmote("Wave", 1);
    private static readonly Choice Slow = new(Wave, new Variant(Pack, "Dances", "Slow"));

    private static ModState State(string[] dances, string[]? voice = null, bool enabled = true, int priority = 0) =>
        new(enabled, priority, new Dictionary<string, IReadOnlyList<string>> { ["Dances"] = dances, ["Voice"] = voice ?? [] });

    private static IReadOnlyList<ChoiceTarget> Overridden(ModState before, ModState after, ModRef? mod = null, string type = "Multi") =>
        ExternalChange.Overridden(Index(type), [Slow], mod ?? Pack, before, after);

    [Fact]
    public void Fremde_Option_der_Mod_laesst_die_Wahl_bestehen()
    {
        Assert.Empty(Overridden(State([]), State([], ["Moan"])));
        Assert.Empty(Overridden(State([]), State(["Bow"])));
    }

    [Fact]
    public void Option_fuer_dasselbe_Emote_hebt_die_Wahl_auf()
    {
        Assert.Equal([Wave], Overridden(State([]), State(["Fast"])));
    }

    [Fact]
    public void Einzelauswahl_in_derselben_Gruppe_hebt_die_Wahl_auf()
    {
        Assert.Equal([Wave], Overridden(State([]), State(["Bow"]), type: "Single"));
    }

    [Fact]
    public void Umschalten_oder_Prioritaet_einer_Mod_am_selben_Emote_hebt_die_Wahl_auf()
    {
        Assert.Equal([Wave], Overridden(State([]), State([], enabled: false)));
        Assert.Equal([Wave], Overridden(State([], enabled: false), State([]), Rival));
        Assert.Equal([Wave], Overridden(State([]), State([], priority: 5), Rival));
    }

    [Fact]
    public void Mod_an_einem_anderen_Emote_laesst_die_Wahl_bestehen()
    {
        Assert.Empty(Overridden(State([], enabled: false), State([]), Other));
    }

    [Fact]
    public void Vergleich_beachtet_keine_Reihenfolge_und_keine_leeren_Gruppen()
    {
        Assert.True(State(["Slow", "Fast"]).SameAs(State(["Fast", "Slow"])));
        Assert.True(State([]).SameAs(new ModState(true, 0, new Dictionary<string, IReadOnlyList<string>>())));
        Assert.False(State(["Slow"]).SameAs(State(["Fast"])));
    }
}
