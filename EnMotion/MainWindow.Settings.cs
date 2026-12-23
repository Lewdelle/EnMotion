using System.Numerics;
using Dalamud.Bindings.ImGui;
using EnMotion.Ui;

namespace EnMotion;

public sealed partial class MainWindow
{
    private void DrawEinstellungen()
    {
        Abschnitt(Loc.T("Window", "Fenster"), Loc.T("How the window looks and when it gets out of the way.", "Wie das Fenster aussieht und wann es dir aus dem Weg geht."), breite =>
        {
            SettingsControls.ViewRow(config, WechselAnsicht, breite);

            ImGui.Spacing();

            var prozent = config.BackgroundOpacity * 100f;
            if (ReglerZeile(Loc.T("Background opacity", "Hintergrund-Deckkraft"), ref prozent, 20f, 100f, "%.0f%%", breite,
                    Loc.T("Only the window background fades. Tiles, cards and text stay solid.",
                        "Nur der Fensterhintergrund wird durchsichtig. Kacheln, Karten und Text bleiben deckend.")))
            {
                config.BackgroundOpacity = Math.Clamp(prozent / 100f, 0.2f, 1f);
                save();
            }

            ImGui.Spacing();

            var fixiert = config.WindowLocked;
            if (Widgets.ToggleRow(Loc.T("Lock position and size", "Position und Größe sperren"), ref fixiert, breite,
                    Loc.T("The window can no longer be moved or resized.", "Das Fenster lässt sich nicht mehr verschieben oder in der Größe ändern.")))
            {
                config.WindowLocked = fixiert;
                save();
            }

            ImGui.Spacing();

            SettingsControls.HideInCombatRow(config, save, breite);

            ImGui.Spacing();

            var schliessen = config.CloseAfterPlay;
            if (Widgets.ToggleRow(Loc.T("Close after playing", "Nach dem Abspielen schließen"), ref schliessen, breite,
                    Loc.T("Closes the window after an emote has been played.", "Schließt das Fenster, nachdem ein Emote abgespielt wurde.")))
            {
                config.CloseAfterPlay = schliessen;
                save();
            }
        });

        Abschnitt(Loc.T("Tiles", "Kacheln"), Loc.T("How the emote tiles are drawn.", "Wie die Emote-Kacheln aussehen."), breite =>
        {
            var groesse = config.IconSize;
            if (ReglerZeile(Loc.T("Icon size", "Icon-Größe"), ref groesse, 24f, 96f, "%.0f", breite, null))
            {
                config.IconSize = groesse;
                save();
            }

            ImGui.Spacing();

            var namen = config.ShowNames;
            if (Widgets.ToggleRow(Loc.T("Show names", "Namen zeigen"), ref namen, breite))
            {
                config.ShowNames = namen;
                save();
            }

            ImGui.Spacing();

            var versteckt = config.HideLockedEmotes;
            if (Widgets.ToggleRow(Loc.T("Hide locked emotes", "Gesperrte Emotes ausblenden"), ref versteckt, breite,
                    Loc.T("Leaves out emotes you have not unlocked.", "Lässt Emotes weg, die du nicht freigeschaltet hast.")))
            {
                config.HideLockedEmotes = versteckt;
                save();
            }
        });

        Abschnitt(Loc.T("Button", "Knopf"), Loc.T("The small icon that opens this window.", "Das kleine Icon, das dieses Fenster öffnet."), breite =>
        {
            SettingsControls.ButtonVisibleRow(config, save, breite);

            ImGui.Spacing();

            var gesperrt = config.ButtonLocked;
            if (Widgets.ToggleRow(Loc.T("Lock button position", "Knopfposition sperren"), ref gesperrt, breite,
                    Loc.T("So it cannot be dragged away by accident.", "Damit er nicht versehentlich verschoben wird.")))
            {
                config.ButtonLocked = gesperrt;
                save();
            }

            ImGui.Spacing();

            var knopfGroesse = config.ButtonSize;
            if (ReglerZeile(Loc.T("Button size", "Knopfgröße"), ref knopfGroesse, 24f, 128f, "%.0f", breite, null))
            {
                config.ButtonSize = knopfGroesse;
                save();
            }

            ImGui.Spacing();

            SettingsControls.ButtonStyleRow(config, save, breite);

            if (config.ButtonStyle == ButtonStyle.Hotbar)
            {
                ImGui.Spacing();
                DrawSymbolZeile(breite);
            }

            ImGui.Spacing();

            if (Widgets.Button(Loc.T("Reset position", "Position zurücksetzen")))
            {
                var vorgabe = new Configuration();
                config.ButtonX = vorgabe.ButtonX;
                config.ButtonY = vorgabe.ButtonY;
                save();
            }
        });

        Abschnitt(Loc.T("Diagnostics", "Diagnose"), null, breite =>
        {
            var diagnose = config.ShowDiagnostics;
            if (Widgets.ToggleRow(Loc.T("Diagnostics", "Diagnose"), ref diagnose, breite,
                    Loc.T("Show the draw time of this window in the status line and write timings to the log every 10 seconds.",
                        "Zeigt die Zeichenzeit dieses Fensters in der Statuszeile und schreibt alle 10 Sekunden die Messwerte ins Log.")))
            {
                config.ShowDiagnostics = diagnose;
                save();
            }
        });

        ImGui.TextColored(Theme.Muted, Loc.T("/enmotion toggles the window.", "/enmotion öffnet oder schließt das Fenster."));
    }

    private List<(uint IconId, string Name)>? symbolListe;
    private List<(uint IconId, string Name)> symbolGefiltert = [];
    private string symbolSuche = "";
    private string symbolFilter = "\0";

    private void DrawSymbolZeile(float breite)
    {
        var start = ImGui.GetCursorScreenPos();
        var hoehe = ImGui.GetFrameHeight();

        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(Loc.T("Icon", "Icon"));

        var knopf = Widgets.S(180);
        ImGui.SetCursorScreenPos(new Vector2(start.X + breite - knopf, start.Y));
        Widgets.GameIconAt(ImGui.GetCursorScreenPos(), config.ButtonIconId, hoehe);
        ImGui.Dummy(new Vector2(hoehe, hoehe));
        ImGui.SameLine();
        if (Widgets.Button(Loc.T("Choose icon", "Icon wählen"), new Vector2(knopf - hoehe - ImGui.GetStyle().ItemSpacing.X, hoehe)))
            ImGui.OpenPopup("##symbolwahl");

        ImGui.SetNextWindowSizeConstraints(new Vector2(Widgets.S(320), 0), new Vector2(Widgets.S(320), Widgets.S(360)));
        if (!Widgets.BeginPopup("##symbolwahl"))
            return;

        // Einmal gebaut, weil das Lesen aller Emotes teuer ist.
        symbolListe ??= EmoteCatalog.LoadAll(Plugin.Data)
            .Where(e => e.IconId != 0)
            .GroupBy(e => e.IconId)
            .Select(g => (g.Key, g.First().Name))
            .ToList();

        ImGui.SetNextItemWidth(-1);
        Widgets.SearchField("##symbolsuche", Loc.T("Search", "Suche"), ref symbolSuche);

        if (symbolSuche != symbolFilter)
        {
            symbolFilter = symbolSuche;
            symbolGefiltert = symbolListe
                .Where(e => e.Name.Contains(symbolSuche, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (ImGui.BeginChild("##symbolgitter", new Vector2(0, Widgets.S(280))))
        {
            var zelle = Widgets.S(40);
            var abstand = ImGui.GetStyle().ItemSpacing.X;
            var spalten = Math.Max(1, (int)((ImGui.GetContentRegionAvail().X + abstand) / (zelle + abstand)));

            for (var i = 0; i < symbolGefiltert.Count; i++)
            {
                var (id, name) = symbolGefiltert[i];
                if (i % spalten != 0)
                    ImGui.SameLine();

                var pos = ImGui.GetCursorScreenPos();
                var gewaehlt = ImGui.InvisibleButton($"##s{id}", new Vector2(zelle, zelle));
                var hover = ImGui.IsItemHovered();

                Widgets.GameIconAt(pos, id, zelle);
                if (hover || id == config.ButtonIconId)
                    Bite.Neon(ImGui.GetWindowDrawList(), pos, pos + new Vector2(zelle), Bite.Radius(zelle * 0.6f));
                if (hover)
                    ImGui.SetTooltip(name);

                if (gewaehlt)
                {
                    config.ButtonIconId = id;
                    save();
                    ImGui.CloseCurrentPopup();
                }
            }
        }

        ImGui.EndChild();
        ImGui.EndPopup();
    }

    private static void Abschnitt(string titel, string? hilfe, Action<float> inhalt)
    {
        Widgets.SectionHeader(titel, hilfe);
        Widgets.Card(titel, inhalt);
        ImGui.Spacing();
    }

    private static bool ReglerZeile(string label, ref float wert, float min, float max, string format, float breite, string? tooltip)
    {
        var start = ImGui.GetCursorScreenPos();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(label);
        if (tooltip is not null && ImGui.IsItemHovered())
            ImGui.SetTooltip(tooltip);

        var reglerBreite = Widgets.S(180);
        ImGui.SetCursorScreenPos(new Vector2(start.X + breite - reglerBreite, start.Y));
        return Widgets.Slider($"##{label}", ref wert, min, max, format, reglerBreite);
    }
}
