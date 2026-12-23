using EnMotion.Core;
using Xunit;

namespace EnMotion.Core.Tests;

public class ModSearchTests
{
    private static readonly ModRef Pack = new("pack", "Eorzean Nightlife");
    private static readonly ModRef Wave = new("wave", "Soft Wave");

    private const string Dir = "chara/human/c0101/animation/a0001/bt_common/emote/";

    private static readonly ModLayout PackLayout = ModLayoutReader.Parse(null,
    [
        $$"""
        { "Name": "Emotes", "Type": "Multi", "Options": [
            { "Name": "Horny Jail", "Files": { "{{Dir}}clutch.pap": "x.pap" } },
            { "Name": "Kitty Cuddles", "Files": { "{{Dir}}j_pose01_loop.pap": "x.pap", "{{Dir}}j_pose02_loop.pap": "x.pap" } }
        ] }
        """,
    ]);

    private static readonly ModIndex Index = ModIndex.Build(
        [(Wave, ["Emote: Wave", "Emote: Goodbye"]), (Pack, ["Emote: Clutch Head"])],
        mod => mod == Pack ? PackLayout : null,
        key => key == "emote/clutch" ? ["Clutch Head"] : []);

    private static (IReadOnlyList<ModHit> Hits, int Total) Find(string text, int limit = 50, Func<string, bool>? allowed = null) =>
        ModSearch.Find(Index, text, limit, allowed);

    [Fact]
    public void Mod_Name_nennt_jedes_Emote_der_Mod()
    {
        Assert.Equal(["Wave", "Goodbye"], Find("soft").Hits.Select(h => h.Emote));
    }

    [Fact]
    public void Optionsname_nennt_das_Emote_der_Option()
    {
        var hit = Assert.Single(Find("horny").Hits);

        Assert.Equal("Clutch Head", hit.Emote);
        Assert.Equal("Horny Jail", hit.Variant.Option);
    }

    [Fact]
    public void Optionsname_nennt_auch_Posen()
    {
        Assert.Equal(
            [new PoseRef(Stance.GroundSit, 1), new PoseRef(Stance.GroundSit, 2)],
            Find("KITTY").Hits.Select(h => h.Pose!.Value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("s")]
    [InlineData("gibt es nicht")]
    public void Zu_kurzer_oder_fremder_Text_ergibt_nichts(string text)
    {
        var (hits, total) = Find(text);

        Assert.Empty(hits);
        Assert.Equal(0, total);
    }

    [Fact]
    public void Grenze_kuerzt_die_Liste_und_nennt_die_volle_Zahl()
    {
        var (hits, total) = Find("soft", limit: 1);

        Assert.Single(hits);
        Assert.Equal(2, total);
    }

    [Fact]
    public void Ausgeblendete_Emotes_fehlen()
    {
        Assert.Equal(["Goodbye"], Find("soft", allowed: e => e != "Wave").Hits.Select(h => h.Emote));
    }
}
