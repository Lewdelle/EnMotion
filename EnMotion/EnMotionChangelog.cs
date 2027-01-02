namespace EnMotion;

public static class EnMotionChangelog
{
    public static readonly IReadOnlyList<ChangelogEntry> Entries =
    [
        new("1.1.0", "2027-01-02")
        {
            Features =
            [
                new("A Support on Ko-fi button lets you support Lewdelle.",
                    "Mit dem Knopf „Auf Ko-fi unterstützen“ kannst du Lewdelle unterstützen."),
            ],
        },
        new("1.0.1", "2026-12-31")
        {
            Fixes =
            [
                new("The About tab showed outdated email addresses for bug reports and ideas.",
                    "Im Info-Tab standen veraltete E-Mail-Adressen für Fehler und Ideen."),
            ],
        },
        new("1.0.0.0", "2026-12-23")
        {
            Infos =
            [
                new("EnMotion is out of its early stage and reaches version 1.0.",
                    "EnMotion ist aus der Anfangsphase raus und erreicht Version 1.0."),
                new("My plugins move to a new repository. A window helps you switch in two clicks.",
                    "Meine Plugins ziehen in eine neue Repo um. Ein Fenster hilft dir, in zwei Klicks zu wechseln."),
            ],
            Features =
            [
                new("Search covers all mods and their options, in every tab, including poses and favourites.",
                    "Suche über alle Mods und ihre Optionen, in allen Tabs, auch bei Posen und Favoriten."),
                new("Report bugs and send feedback from the About tab, by GitHub form or email.",
                    "Fehler melden und Feedback schicken im Info-Tab, per GitHub-Formular oder E-Mail."),
            ],
            Changes =
            [
                new("New look for all windows, menus and the on-screen button.",
                    "Neues Design für alle Fenster, Menüs und den Knopf auf dem Bildschirm."),
                new("Settings, Dependencies and About are now icons.",
                    "Einstellungen, Abhängigkeiten und Info sind jetzt Icons."),
                new("Header and tabs stay in place while scrolling the settings.",
                    "Kopf und Tabs bleiben beim Scrollen der Einstellungen stehen."),
                new("Patch notes are grouped into info, features, changes and fixes.",
                    "Patchnotes sind in Infos, Features, Änderungen und Fixes unterteilt."),
                new("New plugin icon.",
                    "Neues Plugin-Icon."),
            ],
            Fixes =
            [
                new("Penumbra commands had no effect while a variant was chosen.",
                    "Penumbra-Befehle blieben wirkungslos, solange eine Variante gewählt war."),
            ],
        },
        new("0.2.7.0", "2026-12-16")
        {
            Features =
            [
                new("Variant tooltips show side effects on other options, emotes, poses and mods.",
                    "Varianten-Tooltip zeigt Nebenwirkungen auf andere Optionen, Emotes, Posen und Mods."),
                new("\"Variants: N\" in the header resets all variants at once, also in every variant menu.",
                    "„Varianten: N“ im Kopf setzt alle Varianten zurück, auch in jedem Varianten-Menü."),
            ],
            Changes =
            [
                new("Tile tooltip no longer lists all mods.",
                    "Kachel-Tooltip listet nicht mehr alle Mods auf."),
            ],
            Fixes =
            [
                new("Unusual digits in a pose file name stopped the list from loading.",
                    "Ungewöhnliche Ziffern im Dateinamen einer Pose verhinderten das Laden der Liste."),
            ],
        },
        new("0.2.6.0", "2026-12-16")
        {
            Features =
            [
                new("Variants for poses: right-click a pose. Covers standing, chair, ground and dozing.",
                    "Varianten für Posen: Rechtsklick auf eine Pose. Gilt für Stehen, Stuhl, Boden und Dösen."),
                new("Right-click Sit or Sit on Ground to see the pose mods of that stance.",
                    "Rechtsklick auf die Sitz-Emotes zeigt die Posen-Mods dieser Haltung."),
                new("Search field in every mod list of the right-click menu.",
                    "Suchfeld in jeder Mod-Liste im Rechtsklick-Menü."),
            ],
        },
        new("0.2.5.0", "2026-10-28")
        {
            Features =
            [
                new("Choose a variant per emote: right-click a tile. Temporary, your Penumbra settings stay unchanged.",
                    "Variante je Emote wählen: Rechtsklick auf eine Kachel. Vorübergehend, deine Penumbra-Einstellungen bleiben unverändert."),
                new("Emotes with disabled mods are listed too, with a muted frame.",
                    "Emotes mit abgeschalteten Mods stehen auch in der Liste, mit gedämpftem Rahmen."),
                new("Badge shows the number of variants.",
                    "Badge zeigt die Zahl der Varianten."),
            ],
            Changes =
            [
                new("Removed \"Only show <mod>\", use the Mods filter instead.",
                    "„Nur <Mod> zeigen“ entfernt, dafür gibt es den Mod-Filter."),
            ],
        },
        new("0.2.4.0", "2026-10-28")
        {
            Features =
            [
                new("Favourite poses have their own row.",
                    "Favorisierte Posen haben eine eigene Zeile."),
                new("Sort favourites: hold Ctrl and drag.",
                    "Favoriten sortieren: Strg halten und ziehen."),
                new("+ tile adds any unlocked emote as a favourite, also unmodded ones.",
                    "+-Kachel nimmt jedes freigeschaltete Emote als Favorit auf, auch ungemoddete."),
            ],
            Fixes =
            [
                new("Description in the About tab ran out of the window.",
                    "Beschreibung im Info-Tab lief aus dem Fenster."),
            ],
        },
        new("0.2.3.0", "2026-10-28")
        {
            Features =
            [
                new("Welcome window after installing.",
                    "Willkommensfenster nach der Installation."),
                new("Changelog window after every update.",
                    "Changelog-Fenster nach jedem Update."),
                new("Both can be reopened from the About tab.",
                    "Beide lassen sich im Info-Tab erneut öffnen."),
            ],
            Changes =
            [
                new("Language switch moved to the header.",
                    "Sprachschalter in den Kopf verschoben."),
            ],
        },
        new("0.2.2.0", "2026-10-28")
        {
            Features =
            [
                new("German and English, with a language switch.",
                    "Deutsch und Englisch, mit Sprachschalter."),
                new("Starts in Dalamud's language.",
                    "Startet in der Sprache von Dalamud."),
            ],
            Changes =
            [
                new("Tabs switch to icons in narrow windows.",
                    "Tabs werden in schmalen Fenstern zu Icons."),
            ],
        },
        new("0.2.1.0", "2026-10-28")
        {
            Features =
            [
                new("New Dependencies tab: Penumbra status and install button.",
                    "Neuer Abhängigkeiten-Tab: Penumbra-Status und Installieren-Knopf."),
                new("New About tab: description, commands and license.",
                    "Neuer Info-Tab: Beschreibung, Befehle und Lizenz."),
                new("Diagnostics switch shows the draw time.",
                    "Diagnose-Schalter zeigt die Zeichenzeit."),
                new("Slider for the button size.",
                    "Regler für die Knopfgröße."),
            ],
            Changes =
            [
                new("Nothing is drawn during loading screens.",
                    "In Ladebildschirmen wird nichts gezeichnet."),
            ],
        },
        new("0.2.0.1", "2026-10-28")
        {
            Changes =
            [
                new("Window and button appear only after login.",
                    "Fenster und Knopf erscheinen erst nach dem Login."),
            ],
        },
        new("0.2.0.0", "2026-10-28")
        {
            Features =
            [
                new("Favourites in a row at the top, emotes and poses together.",
                    "Favoriten oben in einer Reihe, Emotes und Posen zusammen."),
                new("Mod filter, and search by mod name.",
                    "Mod-Filter und Suche nach Mod-Namen."),
                new("Compact view, background opacity, lock, hide in combat, close after playing.",
                    "Kompaktansicht, Hintergrund-Deckkraft, Sperren, im Kampf ausblenden, nach dem Abspielen schließen."),
                new("Two button styles with selectable icon.",
                    "Zwei Knopfstile mit wählbarem Icon."),
            ],
            Changes =
            [
                new("New look with tabs.",
                    "Neues Design mit Tabs."),
                new("New plugin icon.",
                    "Neues Plugin-Icon."),
            ],
        },
        new("0.1.0.0", "2026-08-30")
        {
            Features =
            [
                new("First version: lists modded emotes, dances and idle poses and plays them with one click.",
                    "Erste Version: listet gemoddete Emotes, Tänze und Idle-Posen und spielt sie per Klick ab."),
                new("Pick idle poses directly.",
                    "Idle-Posen direkt wählen."),
                new("Movable on-screen button.",
                    "Verschiebbarer Knopf auf dem Bildschirm."),
                new("Favourites.",
                    "Favoriten."),
            ],
        },
    ];
}
