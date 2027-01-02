using Dalamud.Interface;
using EnMotion.Ui;

namespace EnMotion;

public static class EnMotionAbout
{
    private const string Repository = "https://github.com/Lewdelle/EnMotion";

    public static readonly LocText ToggleEffect = new("Opens or closes the EnMotion window.", "Öffnet oder schließt das EnMotion-Fenster.");

    public static AboutInfo Create(string version) => new(
        "EnMotion",
        version,
        new("Lists emotes, dances, expressions and idle poses altered by Penumbra mods and plays them with one click.",
            "Listet Emotes, Tänze, Mimik und Idle-Posen, die Penumbra-Mods verändern, und spielt sie mit einem Klick ab."),
        [new("/enmotion", ToggleEffect)],
        "AGPL-3.0",
        "EnMotion - Copyright (c) 2026 Lewdelle",
        [new(new("Open GitHub", "GitHub öffnen"), FontAwesomeIcon.ExternalLinkAlt, Repository)],
        [
            new(new("Report a bug", "Fehler melden"),
                new("Something doesn't work as it should.", "Etwas funktioniert nicht so, wie es soll."),
                Repository, "bug_report.yml", "peaches@lewdelle.de"),
            new(new("Ideas and feedback", "Ideen und Feedback"),
                new("Something is missing or could work better.", "Etwas fehlt oder könnte besser sein."),
                Repository, "feature_request.yml", "ideas@lewdelle.de"),
        ],
        new(new("Support on Ko-fi", "Auf Ko-fi unterstützen"), FontAwesomeIcon.Heart, "https://ko-fi.com/lewdelle"));
}
