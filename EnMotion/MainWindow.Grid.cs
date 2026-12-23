using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using EnMotion.Core;
using EnMotion.Ui;

namespace EnMotion;

public sealed partial class MainWindow
{
    private readonly Dictionary<uint, double> zuletztGespielt = [];

    private const double Leuchtdauer = 0.5;

    // Bewusst nicht gespeichert, damit nach einem Neustart nichts unbemerkt fehlt.
    private readonly Dictionary<EmoteKind, HashSet<string>> modFilter = new()
    {
        [EmoteKind.Emote] = [],
        [EmoteKind.Dance] = [],
        [EmoteKind.Expression] = [],
    };

    private static string Titel(EmoteKind art) => art switch
    {
        EmoteKind.Dance => Loc.T("Modded dances", "Gemoddete Tänze"),
        EmoteKind.Expression => Loc.T("Modded expressions", "Gemoddete Mimik"),
        _ => Loc.T("Modded emotes", "Gemoddete Emotes"),
    };

    private static string KeinEintrag(EmoteKind art) => art switch
    {
        EmoteKind.Dance => Loc.T("No modded dances found", "Keine gemoddeten Tänze gefunden"),
        EmoteKind.Expression => Loc.T("No modded expressions found", "Keine gemoddete Mimik gefunden"),
        _ => Loc.T("No modded emotes found", "Keine gemoddeten Emotes gefunden"),
    };

    private static string Suchhinweis => Loc.T("search...", "Suche...");

    private static string NurEintraege => Loc.T(
        "Shows what your installed mods change, including mods that are turned off.",
        "Zeigt, was deine installierten Mods verändern, auch abgeschaltete.");

    private bool Ausblenden(ModdedEmote m) => config.HideLockedEmotes && !EmoteRunner.IsUnlocked(m.Emote.Id);

    private (HashSet<string> Filter, IReadOnlyList<string> Namen) FilterStand(EmoteKind art)
    {
        var filter = modFilter[art];
        var namen = ListBuilder.ModNames(gemoddet, art);

        // Eine verschwundene Mod darf keinen Filter hinterlassen, den kein Chip mehr aufheben kann.
        if (namen.Count <= 1)
            filter.Clear();
        else
            filter.RemoveWhere(n => !namen.Contains(n));

        return (filter, namen);
    }

    private void DrawEmoteTab(EmoteKind art, bool kompakt = false)
    {
        if (!penumbraDa)
        {
            Widgets.Card("penumbra", _ =>
            {
                Widgets.Icon(FontAwesomeIcon.Times, Theme.Danger);
                ImGui.SameLine();
                ImGui.TextUnformatted(Loc.T("Penumbra is not loaded", "Penumbra ist nicht geladen"));

                if (!string.IsNullOrEmpty(PenumbraBridge.LastError))
                    ImGui.TextColored(Theme.Muted, PenumbraBridge.LastError);
            });
            return;
        }

        DrawFavoritenReihe(kompakt);

        var titel = Titel(art);
        var (filter, namen) = FilterStand(art);

        if (!gemoddet.Any(m => m.Emote.Kind == art))
        {
            if (!kompakt)
                Widgets.SectionHeader(titel);

            DrawZustand("empty", KeinEintrag(art), kompakt ? null : NurEintraege);
            return;
        }

        if (!kompakt && namen.Count > 1)
        {
            var label = filter.Count > 0 ? $"{Loc.T("Mods", "Mods")} · {filter.Count}" : Loc.T("Mods", "Mods");
            var knopf = FilterKnopfBreite(label);

            ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X - knopf - ImGui.GetStyle().ItemSpacing.X);
            Widgets.SearchField("##suche", HauptSuchhinweis, ref suche);
            ImGui.SameLine();
            DrawFilterKnopf(label, filter.Count > 0);
            DrawModPopup(art, namen, filter);

            if (filter.Count > 0)
            {
                var erste = true;

                foreach (var name in filter.Order(StringComparer.CurrentCultureIgnoreCase).ToList())
                {
                    Widgets.Flow(ref erste, Widgets.TagChipWidth(name, false));

                    if (Widgets.TagChip($"mod{name}", name, tooltip: Loc.T("Mod filter", "Mod-Filter")))
                        filter.Remove(name);
                }
            }

            ImGui.Spacing();
        }
        else if (!kompakt)
        {
            ImGui.SetNextItemWidth(-1);
            Widgets.SearchField("##suche", HauptSuchhinweis, ref suche);
        }

        var rest = ListBuilder.Grid(gemoddet, favourites, art, suche, filter, Ausblenden);

        ModTrefferSuchen();
        var inMods = modTreffer.Gesamt > 0;

        if (!kompakt && (rest.Count > 0 || !inMods))
        {
            Widgets.SectionHeader($"{titel} · {rest.Count}",
                $"{NurEintraege} {Loc.T("Favourites stand above.", "Favoriten stehen darüber.")}");
        }

        if (rest.Count == 0 && !inMods)
        {
            DrawZustand("nomatch", Loc.T("No matches", "Keine Treffer"),
                kompakt ? null : Loc.T(
                    "Nothing fits the search or the mod filter, or the rest is pinned above or hidden as locked.",
                    "Nichts passt zur Suche oder zum Mod-Filter, oder der Rest ist oben angeheftet oder als nicht freigeschaltet ausgeblendet."));
            return;
        }

        ImGui.BeginChild("liste", new(0, 0));
        Reihe(rest, "rest");

        if (inMods)
        {
            if (rest.Count > 0)
                ImGui.Spacing();

            DrawModTreffer();
        }

        ImGui.EndChild();
    }

    private const string ModPopup = "##modfilter";
    private string modSuche = string.Empty;
    private Vector2 filterKnopfEcke;

    private static float FilterKnopfBreite(string label)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        var icon = ImGui.CalcTextSize(FontAwesomeIcon.Filter.ToIconString()).X;
        ImGui.PopFont();
        return label.Length == 0 ? icon + 22f : icon + 6f + ImGui.CalcTextSize(label).X + 22f;
    }

    private void DrawFilterKnopf(string label, bool an)
    {
        var liste = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var groesse = new Vector2(FilterKnopfBreite(label), ImGui.GetFrameHeight());

        if (ImGui.InvisibleButton("##filterknopf", groesse))
        {
            modSuche = string.Empty;
            ImGui.OpenPopup(ModPopup);
        }

        var ueber = ImGui.IsItemHovered();
        filterKnopfEcke = new Vector2(pos.X, pos.Y + groesse.Y + Widgets.S(2f));

        Bite.Frame(liste, pos, pos + groesse, an, ueber);

        var farbe = Theme.U32(an || ueber ? Theme.Text : Theme.Muted);
        var icon = FontAwesomeIcon.Filter.ToIconString();

        ImGui.PushFont(UiBuilder.IconFont);
        var iconGroesse = ImGui.CalcTextSize(icon);
        liste.AddText(new Vector2(pos.X + 11f, pos.Y + (groesse.Y - iconGroesse.Y) / 2), Theme.U32(Theme.Accent), icon);
        ImGui.PopFont();

        if (label.Length > 0)
        {
            liste.AddText(new Vector2(pos.X + 17f + iconGroesse.X, pos.Y + (groesse.Y - ImGui.GetTextLineHeight()) / 2),
                farbe, label);
        }

        if (ueber)
            ImGui.SetTooltip(an && label.Length == 0
                ? Loc.T("Filter by mod (active)", "Nach Mod filtern (aktiv)")
                : Loc.T("Filter by mod", "Nach Mod filtern"));
    }

    private void DrawModPopup(EmoteKind art, IReadOnlyList<string> namen, HashSet<string> filter)
    {
        ImGui.SetNextWindowPos(filterKnopfEcke, ImGuiCond.Appearing);
        if (!Widgets.BeginPopup(ModPopup))
            return;

        var zaehler = gemoddet
            .Where(m => m.Emote.Kind == art)
            .SelectMany(m => m.Mods)
            .GroupBy(n => n)
            .ToDictionary(g => g.Key, g => g.Count());

        var sichtbar = namen
            .Where(n => string.IsNullOrWhiteSpace(modSuche) || n.Contains(modSuche, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var zahlBreite = zaehler.Count == 0 ? 0f : zaehler.Values.Max(z => ImGui.CalcTextSize(z.ToString()).X);
        var luft = Widgets.S(12f);
        var schalter = 30f;
        var namenBreite = Math.Min(
            namen.Max(n => ImGui.CalcTextSize(n).X),
            Math.Max(Widgets.S(360f) - zahlBreite - schalter - luft * 2f, Widgets.S(80f)));
        var popupTitel = Loc.T("Filter by mod", "Nach Mod filtern");
        var gesamt = Math.Max(namenBreite + luft + zahlBreite + luft + schalter, ImGui.CalcTextSize(popupTitel).X);

        ImGui.TextColored(Theme.Accent, popupTitel);

        if (namen.Count > 8)
        {
            ImGui.SetNextItemWidth(gesamt);
            Widgets.SearchField("##modsuche", Suchhinweis, ref modSuche);
        }

        var zeile = ImGui.GetFrameHeight() + ImGui.GetStyle().ItemSpacing.Y;
        var hoehe = Math.Min(sichtbar.Count * zeile, Widgets.S(300f));
        var scrollt = sichtbar.Count * zeile > hoehe;

        if (ImGui.BeginChild("##modliste", new Vector2(gesamt + (scrollt ? ImGui.GetStyle().ScrollbarSize : 0f), hoehe)))
        {
            foreach (var name in sichtbar)
            {
                ImGui.PushID(name);

                var start = ImGui.GetCursorScreenPos();
                var an = filter.Contains(name);

                ImGui.AlignTextToFramePadding();
                var kurz = Kuerzen(name, namenBreite);
                ImGui.TextUnformatted(kurz);
                if (kurz != name && ImGui.IsItemHovered())
                    ImGui.SetTooltip(name);

                var zahl = zaehler.GetValueOrDefault(name).ToString();
                ImGui.SetCursorScreenPos(new Vector2(
                    start.X + gesamt - schalter - luft - ImGui.CalcTextSize(zahl).X, start.Y));
                ImGui.AlignTextToFramePadding();
                ImGui.TextColored(Theme.Muted, zahl);

                ImGui.SetCursorScreenPos(new Vector2(start.X + gesamt - schalter,
                    start.Y + (ImGui.GetFrameHeight() - 16f) / 2));
                if (Widgets.Toggle("##an", ref an))
                {
                    if (an)
                        filter.Add(name);
                    else
                        filter.Remove(name);
                }

                ImGui.SetCursorScreenPos(new Vector2(start.X, start.Y + zeile));
                ImGui.PopID();
            }
        }

        ImGui.EndChild();

        if (filter.Count > 0)
        {
            ImGui.Separator();

            if (Widgets.MenuEntry(Loc.T("Clear filter", "Filter zurücksetzen")))
                filter.Clear();
        }

        ImGui.EndPopup();
    }

    private static void DrawZustand(string id, string text, string? help) =>
        Widgets.Card(id, _ =>
        {
            ImGui.TextColored(Theme.Muted, text);

            if (help is null)
                return;

            ImGui.SameLine();
            Widgets.HelpIcon(help);
        });

    private void DrawFavoritenReihe(bool kompakt = false)
    {
        // Die Emote-Tabelle wird erst geladen, wenn ein ungemoddeter Favorit sie braucht.
        var braucheKatalog = favourites.Ids.Any(id => !gemoddet.Any(m => m.Emote.Id == id));
        var pinned = ListBuilder.Pinned(gemoddet, favourites, Ausblenden, braucheKatalog ? AlleEmotes : null);

        if (pinned.Count > 0 || HatPosenFavoriten || !kompakt)
        {
            if (!kompakt)
            {
                Widgets.SectionHeader(Loc.T("Favourites", "Favoriten"),
                    Loc.T("Add or remove favourites with a right-click on a tile. The + tile adds any unlocked emote, also unmodded ones. Poses are favourited with a right-click on their chip in the Poses tab.",
                        "Füge Favoriten per Rechtsklick auf eine Kachel hinzu oder entferne sie. Die +-Kachel nimmt jedes freigeschaltete Emote auf, auch ungemoddete. Posen markierst du per Rechtsklick auf ihren Chip im Tab Posen als Favorit."));
            }

            Reihe(pinned, "pin", !kompakt);
            DrawFavouritePoseChips();
            ImGui.Spacing();
        }

        if (kompakt)
            DrawTrennlinie();
    }

    private static void DrawTrennlinie()
    {
        var pos = ImGui.GetCursorScreenPos();
        var breite = ImGui.GetContentRegionAvail().X;

        ImGui.GetWindowDrawList().AddLine(pos, pos + new Vector2(breite, 0f), Theme.U32(Theme.CardBorder), 1f);
        ImGui.Dummy(new Vector2(breite, 1f));
    }

    private void Reihe(IReadOnlyList<ModdedEmote> eintraege, string kuerzel, bool plus = false)
    {
        var erste = true;
        var sortierbar = kuerzel == "pin";

        if (sortierbar)
            ZugBeginn(kuerzel);

        // Das Menü kann Favoriten ändern, während die Reihe gezeichnet wird.
        var liste = eintraege.ToList();

        for (var i = 0; i < liste.Count; i++)
        {
            Widgets.Flow(ref erste, config.IconSize);
            Kachel(liste[i], kuerzel, i, sortierbar);
        }

        if (sortierbar)
        {
            ZugEnde(kuerzel, (von, nach) =>
            {
                var ids = liste.Select(e => e.Emote.Id).ToHashSet();

                if (favourites.Move(ids.Contains, von, nach))
                    save();
            });
        }

        if (plus)
        {
            Widgets.Flow(ref erste, config.IconSize);
            DrawPlusKachel();
        }
    }

    private void Kachel(ModdedEmote m, string kuerzel, int index, bool sortierbar)
    {
        var id = m.Emote.Id;
        var frei = EmoteRunner.IsUnlocked(id);
        var benutzbar = frei && EmoteRunner.CanPlay(id);
        var angeheftet = favourites.Contains(id);

        var kante = config.IconSize;
        var hoehe = kante + (config.ShowNames ? 2f + ImGui.GetTextLineHeight() : 0f);
        var natur = ImGui.GetCursorScreenPos();

        ImGui.PushID($"{kuerzel}{id}");
        var geklickt = ImGui.InvisibleButton("##kachel", new Vector2(kante, hoehe));
        var ueber = ImGui.IsItemHovered();

        if (sortierbar)
            geklickt = ZugPruefen(kuerzel, index, id, geklickt);

        DrawMenue(m, benutzbar, angeheftet);
        ImGui.PopID();

        if (geklickt && benutzbar)
            Abspielen(id);

        var gezogen = sortierbar && IstGezogen(kuerzel, id);
        var ecke = natur + (sortierbar ? Versatz(kuerzel, id) : Vector2.Zero);
        var max = ecke + new Vector2(kante, kante);
        var a = gezogen ? ZugAlpha : 1f;
        var liste = gezogen ? ImGui.GetForegroundDrawList() : ImGui.GetWindowDrawList();
        var alpha = (!frei ? 0.35f : !benutzbar ? 0.6f : 1f) * a;

        var rund = Bite.Radius(kante * 0.6f);

        Bite.Fill(liste, ecke, max, rund, Abdunkeln(Theme.Raised, a));

        var symbol = Plugin.Textures.GetFromGameIcon(new(m.Emote.IconId)).GetWrapOrEmpty();
        liste.AddImageRounded(symbol.Handle, ecke + Vector2.One, max - Vector2.One, Vector2.Zero, Vector2.One,
            ImGui.GetColorU32(new Vector4(1f, 1f, 1f, alpha)), rund - 1f, Widgets.IconCorners);

        if (ueber)
            Bite.Neon(liste, ecke, max, rund, a);
        else
            Bite.Stroke(liste, ecke, max, rund, Abdunkeln(m.HasActiveMod ? Theme.Border : Theme.CardBorder, a));

        if (zuletztGespielt.TryGetValue(id, out var gespielt))
        {
            var verbleibend = 1.0 - (ImGui.GetTime() - gespielt) / Leuchtdauer;
            if (verbleibend > 0)
            {
                Bite.Glow(liste, ecke, max, rund, (float)verbleibend * a);
                Bite.Neon(liste, ecke, max, rund, (float)verbleibend * a, 2f);
            }
            else
                zuletztGespielt.Remove(id);
        }

        if (!frei)
            DrawSchloss(liste, max, a);

        if (angeheftet)
            DrawHerz(liste, ecke, max, kante, a);

        var anzahl = ModdedEmotes.Index.VariantsOf(m.Emote.Name).Count
            + (ModdedEmotes.StanceOf(id) is { } haltung ? ModdedEmotes.Index.StanceVariantsOf(haltung).Count : 0);
        if (anzahl >= 2)
            DrawBadge(liste, ecke, max, anzahl, a);

        if (config.ShowNames)
            liste.AddText(new Vector2(ecke.X, max.Y + 2f), Abdunkeln(Theme.Muted, a), Kuerzen(m.Emote.Name, kante));

        if (ueber && !Zieht)
            DrawTooltip(m, frei, benutzbar, sortierbar);
    }

    private void Abspielen(uint id)
    {
        EmoteRunner.Play(id);
        zuletztGespielt[id] = ImGui.GetTime();

        if (config.CloseAfterPlay)
            IsOpen = false;
    }

    private void Umschalten(uint id)
    {
        favourites.Toggle(id);
        save();
    }

    private void DrawMenue(ModdedEmote m, bool benutzbar, bool angeheftet)
    {
        if (!Widgets.BeginContextMenu("##menue"))
            return;

        var id = m.Emote.Id;

        ImGui.TextColored(Theme.Accent, m.Emote.Name);
        ImGui.Separator();

        if (Widgets.MenuEntry(Loc.T("Play", "Abspielen"), enabled: benutzbar))
            Abspielen(id);

        if (Widgets.MenuEntry(angeheftet
            ? Loc.T("Remove from favourites", "Aus Favoriten entfernen")
            : Loc.T("Add to favourites", "Zu Favoriten hinzufügen")))
            Umschalten(id);

        if (Widgets.MenuEntry(Loc.T("Copy command", "Befehl kopieren")))
            ImGui.SetClipboardText(m.Emote.TextCommand);

        DrawEmoteVarianten(m);

        ImGui.EndPopup();
    }

    private static void DrawHerz(ImDrawListPtr liste, Vector2 ecke, Vector2 max, float kante, float a = 1f)
    {
        var r = Widgets.S(Math.Clamp(kante * 0.3f, 12f, 26f)) / 4f;
        var rand = Widgets.S(3f);
        var mitte = new Vector2(max.X - rand - 2f * r, ecke.Y + rand + 1.7f * r);

        Bite.Heart(liste, mitte, r + Widgets.S(0.75f), Abdunkeln(Theme.Card, a));
        Bite.Heart(liste, mitte, r, Abdunkeln(Theme.Accent, a));
    }

    private static void DrawBadge(ImDrawListPtr liste, Vector2 ecke, Vector2 max, int anzahl, float a = 1f)
    {
        var text = anzahl.ToString();
        var groesse = ImGui.CalcTextSize(text);
        var abstand = Widgets.S(2f);
        var min = new Vector2(ecke.X + abstand, max.Y - abstand - groesse.Y - abstand * 2f);
        var flaeche = min + new Vector2(Math.Max(groesse.X, groesse.Y) + abstand * 2f, groesse.Y + abstand * 2f);

        Bite.Fill(liste, min, flaeche, Widgets.S(7f), Abdunkeln(Theme.Accent, a));
        liste.AddText(min + new Vector2((flaeche.X - min.X - groesse.X) / 2f, abstand), Abdunkeln(Theme.OnAccent, a), text);
    }

    private static void DrawSchloss(ImDrawListPtr liste, Vector2 max, float a = 1f)
    {
        var text = FontAwesomeIcon.Lock.ToIconString();

        ImGui.PushFont(UiBuilder.IconFont);
        var groesse = ImGui.CalcTextSize(text);
        ImGui.PopFont();

        var abstand = Widgets.S(2f);
        var flaeche = max - new Vector2(abstand);
        var min = flaeche - groesse - new Vector2(abstand * 2f);

        Bite.Fill(liste, min, flaeche, Widgets.S(7f), Abdunkeln(Theme.Background with { W = 0.85f }, a));

        ImGui.PushFont(UiBuilder.IconFont);
        liste.AddText(min + new Vector2(abstand), Abdunkeln(Theme.Muted, a), text);
        ImGui.PopFont();
    }

    private static void DrawTooltip(ModdedEmote m, bool frei, bool benutzbar, bool sortierbar)
    {
        var zustand = !frei ? Loc.T("Not unlocked.", "Nicht freigeschaltet.")
            : !benutzbar ? Loc.T("Can't be used right now.", "Gerade nicht benutzbar.")
            : Loc.T("Click to play, right-click for more", "Klick spielt ab, Rechtsklick zeigt mehr");

        ImGui.BeginTooltip();
        ImGui.TextUnformatted(m.Emote.Name);
        ImGui.TextColored(Theme.Muted, m.Emote.TextCommand);

        if (!m.IsModded)
            ImGui.TextColored(Theme.Muted, Loc.T("Not modded", "Nicht gemoddet"));
        else if (m.NoneActive)
            ImGui.TextColored(Theme.Muted,
                Loc.T("No mod active - right-click to choose a variant", "Keine Mod aktiv – Rechtsklick wählt eine Variante"));

        ImGui.TextColored(Theme.Muted, zustand);

        if (sortierbar)
            ImGui.TextColored(Theme.Muted, SortierHinweis);

        ImGui.EndTooltip();
    }

    // Drei Punkte, weil das Ellipsenzeichen in der Schrift fehlen kann.
    private static string Kuerzen(string text, float breite)
    {
        if (ImGui.CalcTextSize(text).X <= breite)
            return text;

        while (text.Length > 0 && ImGui.CalcTextSize(text + "...").X > breite)
            text = text[..^1];

        return text + "...";
    }
}
