using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using EnMotion.Ui;

namespace EnMotion;

public sealed class ButtonWindow(Configuration config, Action onClick, Action save)
{
    private bool zieht;

    public void Draw()
    {
        if (!config.ButtonVisible)
            return;

        // Das Fenster ist so groß wie der Knopf, deshalb wird am Knopf selbst gezogen.
        var flags = ImGuiWindowFlags.NoDecoration
                  | ImGuiWindowFlags.NoBackground
                  | ImGuiWindowFlags.AlwaysAutoResize
                  | ImGuiWindowFlags.NoScrollbar
                  | ImGuiWindowFlags.NoSavedSettings
                  | ImGuiWindowFlags.NoFocusOnAppearing
                  | ImGuiWindowFlags.NoMove;

        ImGui.SetNextWindowPos(new(config.ButtonX, config.ButtonY));

        // Ein Fensterrand aus dem Dalamud-Stil würde den Rahmen des Knopfs abschneiden.
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        var offen = ImGui.Begin("##enmotionbutton", flags);
        ImGui.PopStyleVar(2);

        if (!offen)
        {
            ImGui.End();
            return;
        }

        var faktor = config.ButtonSize / 48f;
        var kante = Widgets.S(config.ButtonSize);
        var pos = ImGui.GetCursorScreenPos();

        ImGui.PushID("enmotion");
        var geklickt = ImGui.InvisibleButton("##knopf", new Vector2(kante, kante));
        ImGui.PopID();

        var hover = ImGui.IsItemHovered();
        var draw = ImGui.GetWindowDrawList();
        var max = pos + new Vector2(kante, kante);
        var rund = Bite.Radius(kante * 0.6f);
        var hotbar = config.ButtonStyle == ButtonStyle.Hotbar;

        Bite.Fill(draw, pos, max, rund, Theme.U32(hotbar ? Theme.Raised : Theme.Card));

        if (hotbar && config.ButtonIconId != 0)
        {
            var wrap = Plugin.Textures.GetFromGameIcon(new(config.ButtonIconId)).GetWrapOrEmpty();
            draw.AddImageRounded(wrap.Handle, pos + Vector2.One, max - Vector2.One, Vector2.Zero, Vector2.One, 0xFFFFFFFF, rund - 1f, Widgets.IconCorners);
        }

        if (hover)
            Bite.Neon(draw, pos, max, rund);
        else
            Bite.Stroke(draw, pos, max, rund, Theme.U32(Theme.Border));

        if (!hotbar)
        {
            var figur = FontAwesomeIcon.Running.ToIconString();
            ImGui.PushFont(UiBuilder.IconFont);
            var schrift = ImGui.GetFontSize() * faktor;
            var groesse = ImGui.CalcTextSize(figur) * faktor;
            draw.AddText(ImGui.GetFont(), schrift, pos + (new Vector2(kante, kante) - groesse) / 2, Theme.U32(Theme.Accent), figur);
            ImGui.PopFont();
        }

        if (!config.ButtonLocked &&
            ImGui.IsItemActive() &&
            ImGui.IsMouseDragging(ImGuiMouseButton.Left, 4f))
        {
            var schritt = ImGui.GetIO().MouseDelta;

            config.ButtonX += schritt.X;
            config.ButtonY += schritt.Y;

            zieht = true;
        }

        // Nach dem Ziehen steht die Maus noch über dem Knopf, das darf nicht als Klick zählen.
        if (geklickt)
        {
            if (!zieht)
                onClick();

            if (zieht)
                save();

            zieht = false;
        }

        if (zieht && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            zieht = false;
            save();
        }

        if (hover)
        {
            ImGui.SetTooltip(config.ButtonLocked
                ? "EnMotion"
                : $"EnMotion\n{Loc.T("Drag to move, unlock in the settings", "Zum Verschieben ziehen, in den Einstellungen entsperren")}");
        }

        ImGui.End();
    }
}
