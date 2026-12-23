using Dalamud.Configuration;
using EnMotion.Core;

namespace EnMotion;

public enum ViewMode { Full, Compact }

public enum ButtonStyle { Hotbar, EnMotion }

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    public string? LastSeenVersion { get; set; }

    public List<uint> Favourites { get; set; } = [];

    public bool ButtonVisible { get; set; } = true;

    public bool ButtonLocked { get; set; }

    public float ButtonX { get; set; } = 300f;
    public float ButtonY { get; set; } = 300f;

    public float ButtonSize { get; set; } = 48f;

    // 246267 ist das Symbol von „Pet“.
    public uint ButtonIconId { get; set; } = 246267;

    public float IconSize { get; set; } = 48f;

    public int LastTab { get; set; }

    public List<PoseFavouriteEntry> PoseFavourites { get; set; } = [];

    public ViewMode View { get; set; } = ViewMode.Full;

    public float FullWidth { get; set; }
    public float FullHeight { get; set; }
    public float CompactWidth { get; set; }
    public float CompactHeight { get; set; }

    public float BackgroundOpacity { get; set; } = 1f;

    public bool WindowLocked { get; set; }
    public bool HideInCombat { get; set; }
    public bool CloseAfterPlay { get; set; }
    public bool ShowNames { get; set; }
    public bool HideLockedEmotes { get; set; }

    public bool ShowDiagnostics { get; set; }

    public ButtonStyle ButtonStyle { get; set; } = ButtonStyle.Hotbar;

    // null heißt wie Dalamud.
    public string? Language { get; set; }
}
