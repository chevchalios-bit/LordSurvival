using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.UI.Kit;

/// <summary>
/// Rechtsklick-Menü an einem Gegenstand (Lord 6.12., wie 7 Days / Undead Legacy): kleine Tafel direkt am Fach,
/// oben Name in Qualitätsfarbe und Gruppe, darunter die Befehle mit Taste rechts. Klick daneben, Esc oder ein Befehl schließt.
/// Wird in das oberste Steuerelement des Fensters gehängt und übernimmt dessen Skalierung.
/// </summary>
public partial class ContextMenu : Control
{
    public const float Width = 236;
    private static ContextMenu _open;

    public static void CloseOpen()
    {
        if (_open != null && IsInstanceValid(_open)) _open.QueueFree();
        _open = null;
    }

    /// <summary>Menü an der Stelle at (globale Koordinaten) öffnen; anchor bestimmt Fenster und Maßstab.</summary>
    public static ContextMenu Show(Control anchor, Vector2 at, string title, string sub, int quality, IReadOnlyList<InfoAction> acts)
    {
        CloseOpen();
        if (acts == null || acts.Count == 0) return null;
        UiSound.Play("kontextmenue_auf");
        Control top = anchor;
        while (top.GetParent() is Control p) top = p;
        var m = new ContextMenu();
        top.AddChild(m);
        m.Build(top, at, anchor.GetGlobalTransform().Scale, title, sub, quality, acts);
        _open = m;
        return m;
    }

    private Control _panel;

    private void Build(Control top, Vector2 at, Vector2 scale, string title, string sub, int quality, IReadOnlyList<InfoAction> acts)
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        Size = top.Size;
        MouseFilter = MouseFilterEnum.Stop;   // Klick daneben schließt
        GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) CloseOpen(); };

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(Width, 0), MouseFilter = MouseFilterEnum.Stop };
        var q = Math.Clamp(quality, 0, 6);
        var sb = UiStyle.Box(UiStyle.PanelHead, UiStyle.PanelBorder, 1, 4, 0);
        sb.ShadowColor = new Color(0, 0, 0, 0.55f); sb.ShadowSize = 10;
        panel.AddThemeStyleboxOverride("panel", sb);
        AddChild(panel);
        _panel = panel;

        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 0);
        panel.AddChild(v);

        // Kopf: Qualitätsstreifen links, Name, Gruppe
        var head = new PanelContainer();
        var hb = UiStyle.Box(q > 0 ? UiStyle.QualityBg[q] : UiStyle.Well, UiStyle.Line, 0, 0, 0);
        hb.BorderWidthBottom = 1; hb.BorderWidthLeft = 4; hb.BorderColor = q > 0 ? UiStyle.QualityFg[q] : UiStyle.Line;
        hb.ContentMarginLeft = 10; hb.ContentMarginRight = 10; hb.ContentMarginTop = 6; hb.ContentMarginBottom = 6;
        hb.CornerRadiusTopLeft = 4; hb.CornerRadiusTopRight = 4;
        head.AddThemeStyleboxOverride("panel", hb);
        var hv = new VBoxContainer();
        hv.AddThemeConstantOverride("separation", -2);
        head.AddChild(hv);
        hv.AddChild(UiStyle.Text(title, 17, UiStyle.Bright, UiStyle.CondBold));
        if (!string.IsNullOrEmpty(sub)) hv.AddChild(UiStyle.Text(sub, 13, q > 0 ? UiStyle.QualityFg[q] : UiStyle.Faint, UiStyle.Cond));
        v.AddChild(head);

        var list = new MarginContainer();
        list.AddThemeConstantOverride("margin_top", 4); list.AddThemeConstantOverride("margin_bottom", 4);
        v.AddChild(list);
        var lv = new VBoxContainer();
        lv.AddThemeConstantOverride("separation", 0);
        list.AddChild(lv);
        Button first = null;
        foreach (var a in acts)
        {
            if (a == null) { lv.AddChild(Divider()); continue; }
            var b = Row(a);
            lv.AddChild(b);
            if (first == null && !b.Disabled) first = b;
        }

        // Lage: rechts unten am Mauszeiger, im Fenster gehalten; Maßstab wie das Fenster
        panel.Scale = scale;
        panel.ResetSize();
        var inv = top.GetGlobalTransform().AffineInverse();
        var p0 = inv * at + new Vector2(6, 4);
        var size = panel.GetCombinedMinimumSize() * scale;
        var max = top.Size - size - new Vector2(4, 4);
        panel.Position = new Vector2(Mathf.Clamp(p0.X, 4, Math.Max(4, max.X)), Mathf.Clamp(p0.Y, 4, Math.Max(4, max.Y)));
        first?.CallDeferred(Control.MethodName.GrabFocus);
    }

    private static Control Divider()
    {
        var c = new ColorRect { Color = UiStyle.Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore };
        var m = new MarginContainer();
        m.AddThemeConstantOverride("margin_left", 10); m.AddThemeConstantOverride("margin_right", 10);
        m.AddThemeConstantOverride("margin_top", 3); m.AddThemeConstantOverride("margin_bottom", 3);
        m.AddChild(c);
        return m;
    }

    private Button Row(InfoAction a)
    {
        var b = new Button { CustomMinimumSize = new Vector2(0, 32), FocusMode = FocusModeEnum.All, Disabled = !a.Enabled, TooltipText = a.Tip ?? "" };
        var normal = UiStyle.Box(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 0, 0, 0);
        var hover = UiStyle.Box(UiStyle.AccentDark, UiStyle.Accent, 0, 0, 0);
        hover.BorderWidthLeft = 3;
        b.AddThemeStyleboxOverride("normal", normal);
        b.AddThemeStyleboxOverride("hover", hover);
        b.AddThemeStyleboxOverride("focus", hover);
        b.AddThemeStyleboxOverride("pressed", hover);
        b.AddThemeStyleboxOverride("disabled", normal);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        row.OffsetLeft = 12; row.OffsetRight = -10;
        row.AddThemeConstantOverride("separation", 8);
        b.AddChild(row);
        var col = !a.Enabled ? UiStyle.Faint : a.Primary ? UiStyle.Bright : UiStyle.Ink;
        var t = UiStyle.Text(a.Text, 15, col, a.Primary ? UiStyle.BodyBold : UiStyle.Body);
        t.SizeFlagsHorizontal = SizeFlags.ExpandFill; t.VerticalAlignment = VerticalAlignment.Center; t.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(t);
        if (!string.IsNullOrEmpty(a.Key))
        {
            var k = UiStyle.Text(a.Key, 12, a.Primary && a.Enabled ? UiStyle.Accent : UiStyle.Faint, UiStyle.CondBold);
            k.VerticalAlignment = VerticalAlignment.Center; k.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(k);
        }
        var run = a.Run;
        b.Pressed += () => { CloseOpen(); run?.Invoke(); };
        return b;
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) { CloseOpen(); GetViewport().SetInputAsHandled(); }
    }

    public override void _ExitTree() { if (_open == this) _open = null; }
}
