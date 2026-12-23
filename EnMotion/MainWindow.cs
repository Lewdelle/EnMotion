using System.Diagnostics;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using EnMotion.Core;
using EnMotion.Ui;

namespace EnMotion;

public sealed partial class MainWindow : Window
{
    private readonly Configuration config;
    private readonly Favourites favourites;
    private readonly PoseFavourites poseFavourites;
    private readonly Action save;
    private readonly string version;
    private readonly Dependencies dependencies;
    private readonly AboutInfo about;
    private readonly Action openWelcome;
    private readonly Action openChangelog;

    private string suche = string.Empty;

    private static readonly TimeSpan Entprellung = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan Rueckfall = TimeSpan.FromSeconds(30);

    // Die Abfrage ist teuer, deshalb nur nach Penumbra-Ereignissen und als Rückfall alle 30 Sekunden.
    private IReadOnlyList<ModdedEmote> gemoddet = [];
    private DateTime naechsteAbfrage = DateTime.MinValue;
    private bool penumbraWarDa;

    private const int TabAnzahl = 7;
    private const int TabPosen = 3;
    private const int TabEinstellungen = 4;
    private const int TabDependencies = 5;

    private int tab;

    private bool groesseSetzen;

    private bool penumbraDa;
    private DateTime penumbraGeprueft = DateTime.MinValue;

    private readonly FrameTiming zeichenzeit;
    private readonly FrameTiming abfragezeit;

    private Vector2 letzteGroesse;

    private bool einstellungenAnfrage;

    private Theme.Scope? themeScope;
    private Theme.Scope? fensterScope;
    private bool gezeichnet = true;
    private float deckkraft;

    // Ein Wechsel mitten im Frame wirkt erst im nächsten.
    private bool ansichtKompakt;

    public MainWindow(Configuration config, Favourites favourites, PoseFavourites poseFavourites, Action save, string version,
                      Dependencies dependencies, AboutInfo about, Action openWelcome, Action openChangelog, IPluginLog log)
        // Der Titel bleibt, sonst gehen gespeicherte Lage und Größe verloren.
        : base("EnMotion")
    {
        this.config = config;
        this.favourites = favourites;
        this.poseFavourites = poseFavourites;
        this.save = save;
        this.version = version;
        this.dependencies = dependencies;
        this.about = about;
        this.openWelcome = openWelcome;
        this.openChangelog = openChangelog;

        tab = Math.Clamp(config.LastTab, 0, config.View == ViewMode.Compact ? TabPosen : TabAnzahl - 1);
        zeichenzeit = new FrameTiming(log, "Draw", TimeSpan.FromSeconds(5), () => config.ShowDiagnostics);
        abfragezeit = new FrameTiming(log, "Modded emote lookup", TimeSpan.FromSeconds(30), () => config.ShowDiagnostics);

        RespectCloseHotkey = false;
        DisableWindowSounds = true;
        DisableFadeInFadeOut = true;
    }

    public Action? Opened { get; set; }

    public override void OnOpen() => Opened?.Invoke();

    public void ToggleSettings()
    {
        if (IsOpen && config.View == ViewMode.Full && tab == TabEinstellungen)
        {
            IsOpen = false;
            return;
        }

        IsOpen = true;
        einstellungenAnfrage = true;
    }

    // Size und SizeConstraints bleiben leer, weil Dalamud sie mit der globalen Skalierung malnimmt.
    public override void PreDraw()
    {
        themeScope = Theme.Push();

        deckkraft = Math.Clamp(config.BackgroundOpacity, 0.2f, 1f);
        fensterScope = Theme.PushWindow(collapsed: !gezeichnet);
        gezeichnet = false;

        if (einstellungenAnfrage)
        {
            einstellungenAnfrage = false;

            if (config.View == ViewMode.Compact)
            {
                if (letzteGroesse.X > 0)
                    (config.CompactWidth, config.CompactHeight) = (letzteGroesse.X, letzteGroesse.Y);

                config.View = ViewMode.Full;
                groesseSetzen = true;
            }

            tab = TabEinstellungen;
            config.LastTab = tab;
            save();
        }

        ansichtKompakt = config.View == ViewMode.Compact;

        if (groesseSetzen)
        {
            groesseSetzen = false;
            ImGui.SetNextWindowSize(GespeicherteGroesse(ansichtKompakt), ImGuiCond.Always);
        }
        else
            ImGui.SetNextWindowSize(StandardGroesse(ansichtKompakt), ImGuiCond.FirstUseEver);

        ImGui.SetNextWindowSizeConstraints(ansichtKompakt ? new Vector2(Widgets.S(240), Widgets.S(140)) : new Vector2(520, 400),
            new Vector2(float.MaxValue, float.MaxValue));

        Flags = config.WindowLocked ? ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize : ImGuiWindowFlags.None;

        if (ansichtKompakt)
            Flags |= ImGuiWindowFlags.NoTitleBar;
    }

    public override void PostDraw()
    {
        fensterScope?.Dispose();
        fensterScope = null;
        themeScope?.Dispose();
        themeScope = null;
    }

    public override void Draw()
    {
        var start = Stopwatch.GetTimestamp();

        letzteGroesse = ImGui.GetWindowSize();

        Aktualisieren();

        gezeichnet = true;
        using var inhalt = Theme.PushContent();
        Decor.Background(deckkraft, !ansichtKompakt);

        if (ansichtKompakt)
            DrawKompakt();
        else
            DrawVoll(deckkraft);

        zeichenzeit.Add(Stopwatch.GetElapsedTime(start));
    }

    private static Vector2 StandardGroesse(bool kompakt) => kompakt ? new Vector2(Widgets.S(380), Widgets.S(280)) : new(720, 560);

    private Vector2 GespeicherteGroesse(bool kompakt)
    {
        var (breite, hoehe) = kompakt ? (config.CompactWidth, config.CompactHeight) : (config.FullWidth, config.FullHeight);
        return breite > 0 && hoehe > 0 ? new Vector2(breite, hoehe) : StandardGroesse(kompakt);
    }

    private void WechselAnsicht(ViewMode neu) => WechselAnsicht(neu, ImGui.GetWindowSize());

    public void WechselAnsichtVonAussen(ViewMode neu) => WechselAnsicht(neu, letzteGroesse);

    private void WechselAnsicht(ViewMode neu, Vector2 groesse)
    {
        if (config.View == neu)
            return;

        if (groesse.X > 0)
        {
            if (config.View == ViewMode.Compact)
                (config.CompactWidth, config.CompactHeight) = (groesse.X, groesse.Y);
            else
                (config.FullWidth, config.FullHeight) = (groesse.X, groesse.Y);
        }

        config.View = neu;
        groesseSetzen = true;

        if (neu == ViewMode.Compact && tab > TabPosen)
        {
            tab = 0;
            config.LastTab = 0;
        }

        save();
    }

    private void DrawVoll(float deckkraft)
    {
        Decor.HeaderBand(ImGui.GetFrameHeight() + ImGui.GetStyle().ItemSpacing.Y + ImGui.GetTextLineHeight(), deckkraft);
        DrawKopf();
        ImGui.Dummy(new Vector2(0, 13));

        var tabs = new (FontAwesomeIcon Icon, string Label)[]
        {
            (FontAwesomeIcon.HandPaper, Beschriftung(Loc.T("Emote", "Emote"), Loc.T("Emotes", "Emotes"), EmoteKind.Emote)),
            (FontAwesomeIcon.Music, Beschriftung(Loc.T("Dance", "Tanz"), Loc.T("Dances", "Tänze"), EmoteKind.Dance)),
            (FontAwesomeIcon.Smile, Beschriftung(Loc.T("Expression", "Mimik"), Loc.T("Expressions", "Mimik"), EmoteKind.Expression)),
            (FontAwesomeIcon.Child, Loc.T("Poses", "Posen")),
            (FontAwesomeIcon.Cog, Loc.T("Settings", "Einstellungen")),
            (FontAwesomeIcon.PuzzlePiece, Loc.T("Dependencies", "Abhängigkeiten")),
            (FontAwesomeIcon.InfoCircle, Loc.T("About", "Info")),
        };

        if (Widgets.Tabs("tabs", tabs, ref tab, TabEinstellungen))
        {
            config.LastTab = tab;
            save();
        }

        ImGui.Dummy(new Vector2(0, 8));

        if (tab < TabPosen)
            DrawEmoteTab((EmoteKind)tab);
        else if (tab == TabPosen)
            DrawPosen();
        else if (tab == TabEinstellungen)
        {
            ImGui.BeginChild("einstellungen", new Vector2(0, 0));
            DrawEinstellungen();
            ImGui.EndChild();
        }
        else if (tab == TabDependencies)
        {
            ImGui.BeginChild("dependencies", new Vector2(0, 0));
            DependenciesView.Draw(dependencies);
            ImGui.EndChild();
        }
        else
        {
            ImGui.BeginChild("about", new Vector2(0, 0));
            AboutView.Draw(about, openWelcome, openChangelog);
            ImGui.EndChild();
        }
    }

    private void DrawKopf()
    {
        ImGui.AlignTextToFramePadding();
        Widgets.Icon(FontAwesomeIcon.Running, Theme.Accent);
        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Accent, "EnMotion");
        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Muted, version);

        DrawStatusMarken();
        DrawStatuszeile();
    }

    // Jede Prüfung ist ein IPC-Aufruf, deshalb höchstens alle zwei Sekunden.
    private bool PenumbraDa()
    {
        var jetzt = DateTime.UtcNow;
        if (jetzt - penumbraGeprueft > TimeSpan.FromSeconds(2))
        {
            penumbraDa = PenumbraBridge.IsAvailable;
            penumbraGeprueft = jetzt;
        }

        return penumbraDa;
    }

    private void DrawStatusMarken()
    {
        var marken = new List<(string Text, Vector4 Punkt, string Tooltip, bool Klick)>();

        var wahlen = ModVariants.ChoiceCount;
        if (wahlen > 0)
            marken.Add((Loc.T($"Variants: {wahlen}", $"Varianten: {wahlen}"), Theme.Accent,
                Loc.T("EnMotion has chosen variants in Penumbra. Click to undo all of them.",
                    "EnMotion hat Varianten in Penumbra gewählt. Klick nimmt alle zurück."), true));

        if (EmoteLaeuft())
            marken.Add((Loc.T("Emote running", "Emote läuft"), Theme.Accent, Loc.T("An emote is playing right now.", "Gerade läuft ein Emote."), false));

        var da = PenumbraDa();
        marken.Add(("Penumbra", da ? Theme.Success : Theme.Danger,
            da ? Loc.T("Penumbra is loaded.", "Penumbra ist geladen.")
               : Loc.T($"Penumbra can't be reached: {PenumbraBridge.LastError}", $"Penumbra ist nicht erreichbar: {PenumbraBridge.LastError}"),
            false));

        var abstand = ImGui.GetStyle().ItemSpacing.X;
        var breite = marken.Sum(m => Widgets.PillWidth(m.Text, true)) + abstand * (marken.Count - 1)
            + abstand + Widgets.IconButtonWidth(FontAwesomeIcon.Compress)
            + abstand + Widgets.LanguagePillWidth();

        ImGui.SameLine(ImGui.GetContentRegionMax().X - breite);
        for (var i = 0; i < marken.Count; i++)
        {
            if (i > 0)
                ImGui.SameLine();

            if (marken[i].Klick)
            {
                if (Widgets.ClickPill("wahlen", marken[i].Text, marken[i].Punkt, marken[i].Tooltip))
                    AllesZuruecksetzen();

                continue;
            }

            Widgets.StatusPill(marken[i].Text, marken[i].Punkt);
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(marken[i].Tooltip);
        }

        ImGui.SameLine();
        if (Widgets.IconButton("ansicht", FontAwesomeIcon.Compress, Loc.T("Compact view", "Kompaktansicht")))
            WechselAnsicht(ViewMode.Compact);

        ImGui.SameLine();
        Widgets.LanguagePill(SpracheSpeichern);
    }

    private void SpracheSpeichern(string code)
    {
        config.Language = code;
        save();
    }

    private void DrawStatuszeile()
    {
        string text;

        if (!penumbraDa)
            text = Loc.T("Penumbra is required.", "Penumbra wird benötigt.");
        else
        {
            var mods = gemoddet.SelectMany(m => m.Mods).Distinct().Count();

            var emotes = Anzahl(EmoteKind.Emote);
            var tanz = Anzahl(EmoteKind.Dance);
            var ausdruecke = Anzahl(EmoteKind.Expression);

            text = Loc.T(
                $"{emotes} modded {(emotes == 1 ? "emote" : "emotes")} · {tanz} {(tanz == 1 ? "dance" : "dances")} · "
                    + $"{ausdruecke} {(ausdruecke == 1 ? "expression" : "expressions")} · {mods} {(mods == 1 ? "mod" : "mods")}",
                $"{emotes} {(emotes == 1 ? "gemoddetes Emote" : "gemoddete Emotes")} · {tanz} {(tanz == 1 ? "Tanz" : "Tänze")} · "
                    + $"{ausdruecke} Mimik · {mods} {(mods == 1 ? "Mod" : "Mods")}");
        }

        var start = ImGui.GetCursorPosX();
        ImGui.TextColored(Theme.Muted, text);

        if (!config.ShowDiagnostics)
            return;

        var zeit = zeichenzeit.Summary();
        ImGui.SameLine(Math.Max(start + ImGui.CalcTextSize(text).X + ImGui.GetStyle().ItemSpacing.X * 2,
            ImGui.GetContentRegionMax().X - ImGui.CalcTextSize(zeit).X));
        ImGui.TextColored(Theme.Muted, zeit);
    }

    private string Beschriftung(string einzahl, string mehrzahl, EmoteKind art)
    {
        var n = Anzahl(art);
        return $"{(n == 1 ? einzahl : mehrzahl)} · {n}";
    }

    private int Anzahl(EmoteKind art) => gemoddet.Count(m => m.Emote.Kind == art);

    // EmoteController.IsEmoting meldet dauerhaft wahr; verlässlich ist nur, ob die Haltung ablesbar ist.
    private static bool EmoteLaeuft() =>
        PoseController.Read() is not null && !PoseController.HasValidPose();

    private void Aktualisieren()
    {
        if (!PenumbraDa())
        {
            penumbraWarDa = false;
            if (gemoddet.Count > 0)
                gemoddet = [];

            return;
        }

        var sofort = !penumbraWarDa;
        penumbraWarDa = true;

        if (!sofort && DateTime.UtcNow < naechsteAbfrage && !PenumbraBridge.TryTakeChange(Entprellung))
            return;

        // Vor der Abfrage, damit ein Ereignis während der Abfrage nicht verloren geht.
        PenumbraBridge.ClearChange();

        var start = Stopwatch.GetTimestamp();
        gemoddet = ModdedEmotes.Find(Plugin.Data);
        abfragezeit.Add(Stopwatch.GetElapsedTime(start));

        naechsteAbfrage = DateTime.UtcNow + Rueckfall;
    }
}
