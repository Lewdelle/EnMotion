using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using EnMotion.Core;
using EnMotion.Ui;
using FFXIVClientStructs.FFXIV.Client.Game.Control;

namespace EnMotion;

public sealed partial class MainWindow
{
    private const int TrefferGrenze = 60;

    private (IReadOnlyList<ModHit> Treffer, int Gesamt) modTreffer = ([], 0);
    private (IReadOnlyList<ModdedEmote> Liste, string Suche, bool Gesperrte) modTrefferStand = ([], string.Empty, false);

    private static string HauptSuchhinweis => Loc.T("Search emote or mod...", "Emote oder Mod suchen...");

    private void ModTrefferSuchen()
    {
        var jetzt = (gemoddet, suche, config.HideLockedEmotes);
        if (ReferenceEquals(modTrefferStand.Liste, jetzt.gemoddet) && modTrefferStand.Suche == suche
            && modTrefferStand.Gesperrte == jetzt.HideLockedEmotes)
            return;

        modTrefferStand = jetzt;
        modTreffer = ModSearch.Find(ModdedEmotes.Index, suche, TrefferGrenze, name => EmoteZu(name) is { } m && !Ausblenden(m));
    }

    private ModdedEmote? EmoteZu(string name) =>
        gemoddet.FirstOrDefault(m => string.Equals(m.Emote.Name, name, StringComparison.CurrentCultureIgnoreCase));

    private void DrawModTreffer()
    {
        var (treffer, gesamt) = modTreffer;
        var stand = PoseController.Read();
        ModRef? mod = null;

        Widgets.SectionHeader($"{Loc.T("Found in mods", "In Mods gefunden")} · {gesamt}",
            Loc.T("Searches the mods and options of all tabs, including poses and favourites.",
                "Sucht in den Mods und Optionen aller Tabs, auch bei Posen und Favoriten."));

        for (var i = 0; i < treffer.Count; i++)
        {
            var t = treffer[i];

            if (mod != t.Variant.Mod)
            {
                mod = t.Variant.Mod;
                ImGui.TextColored(Theme.Accent, mod.Name);
            }

            ImGui.PushID(i);
            variantVorgabe = t.Variant.Option ?? t.Variant.Mod.Name;

            if (t.Pose is { } pose)
                PosenTreffer(t, pose, stand);
            else if (EmoteZu(t.Emote!) is { } m)
                EmoteTreffer(t, m);

            variantVorgabe = string.Empty;
            ImGui.PopID();
        }

        if (gesamt > treffer.Count)
            ImGui.TextColored(Theme.Muted, Loc.T($"{gesamt - treffer.Count} more, type more to narrow it down",
                $"{gesamt - treffer.Count} weitere, tippe mehr zum Eingrenzen"));
    }

    private void EmoteTreffer(ModHit t, ModdedEmote m)
    {
        var id = m.Emote.Id;
        var frei = EmoteRunner.IsUnlocked(id);
        var benutzbar = frei && EmoteRunner.CanPlay(id);

        var (geklickt, ueber) = TrefferZeile(m.Emote.Name, t.Variant.Option, benutzbar, m.Emote.IconId);
        DrawMenue(m, benutzbar, favourites.Contains(id));

        if (geklickt && benutzbar)
            Abspielen(id);

        if (ueber)
            DrawTooltip(m, frei, benutzbar, false);
    }

    private void PosenTreffer(ModHit t, PoseRef pose, PoseState? stand)
    {
        var typ = (EmoteController.PoseType)(byte)pose.Stance;
        var index = (byte)pose.Index;
        var waehlbar = stand is { } s && s.Type == typ && index < s.Count;

        var (geklickt, ueber) = TrefferZeile($"{StanceName(pose.Stance)} · Pose {pose.Index + 1}", t.Variant.Option, waehlbar, null);
        DrawPosenMenue(typ, index);

        if (geklickt && waehlbar)
            PoseController.Request(typ, index);

        if (ueber)
            ImGui.SetTooltip(waehlbar
                ? Loc.T("Click to switch to this pose, right-click for more", "Klick wechselt zu dieser Pose, Rechtsklick zeigt mehr")
                : Loc.T("Switch to this stance to choose, right-click for more", "Wechsle in diese Haltung, um zu wählen, Rechtsklick zeigt mehr"));
    }

    private static (bool Geklickt, bool Ueber) TrefferZeile(string name, string? option, bool benutzbar, uint? icon)
    {
        var zeile = Widgets.S(28f);
        var kante = Widgets.S(24f);
        var breite = ImGui.GetContentRegionAvail().X;
        var start = ImGui.GetCursorScreenPos();
        var geklickt = Widgets.MenuEntry("##treffer", size: new Vector2(breite, zeile));
        var ueber = ImGui.IsItemHovered();

        var liste = ImGui.GetWindowDrawList();
        var ecke = start + new Vector2(Widgets.S(6f), (zeile - kante) / 2f);

        if (icon is { } symbol)
        {
            var bild = Plugin.Textures.GetFromGameIcon(new(symbol)).GetWrapOrEmpty();
            liste.AddImageRounded(bild.Handle, ecke, ecke + new Vector2(kante), Vector2.Zero, Vector2.One,
                ImGui.GetColorU32(new Vector4(1f, 1f, 1f, benutzbar ? 1f : 0.5f)), Widgets.S(8f), Widgets.IconCorners);
        }
        else
        {
            var figur = FontAwesomeIcon.Child.ToIconString();
            ImGui.PushFont(UiBuilder.IconFont);
            var groesse = ImGui.CalcTextSize(figur);
            liste.AddText(ecke + (new Vector2(kante) - groesse) / 2f, Theme.U32(Theme.Accent), figur);
            ImGui.PopFont();
        }

        var x = ecke.X + kante + Widgets.S(8f);
        var y = start.Y + (zeile - ImGui.GetTextLineHeight()) / 2f;
        var ende = start.X + breite - Widgets.S(8f);

        name = Kuerzen(name, ende - x);
        liste.AddText(new Vector2(x, y), Theme.U32(benutzbar ? Theme.Text : Theme.Muted), name);

        x += ImGui.CalcTextSize(name).X + Widgets.S(12f);
        if (option is not null && ende - x > Widgets.S(40f))
            liste.AddText(new Vector2(x, y), Theme.U32(Theme.Muted), Kuerzen(option, ende - x));

        return (geklickt, ueber);
    }
}
