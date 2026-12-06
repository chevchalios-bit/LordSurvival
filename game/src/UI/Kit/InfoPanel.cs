using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.UI.Kit;

/// <summary>Ein Knopf der Infotafel mit Tastenhinweis (UL: Aktionen mit Tasten).</summary>
public record InfoAction(string Text, string Key, Action Run, bool Primary = false, bool Enabled = true, string Tip = null);
/// <summary>Kostenfeld: Gegenstand, vorhanden, benötigt.</summary>
public record InfoCost(string Id, int Have, int Need, string Note = null);
/// <summary>Wertzeile mit Symbol.</summary>
public record InfoStat(string Icon, string Name, string Value, Color? Color = null);

/// <summary>
/// Mittlere Infotafel wie im Vorbild: Qualitätsband mit Badge, Name, Gruppe, großes Symbol, Aktionen mit Tasten,
/// Mengenwahl, Kostenraster rot/grün, Werte mit Symbolen, Beschreibung, Fußzeile.
/// Wird nur bei Auswahl oder Aktion neu aufgebaut (nicht im Takt), damit Fokus und Hover erhalten bleiben.
/// </summary>
public partial class InfoPanel : PanelContainer
{
    private readonly VBoxContainer _v = new();
    public readonly List<Button> Buttons = new();

    public InfoPanel()
    {
        AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Panel, UiStyle.PanelBorder, 1, 3, 0));
        _v.AddThemeConstantOverride("separation", 0);
        AddChild(_v);
    }

    public void Clear()
    {
        foreach (var c in _v.GetChildren()) { _v.RemoveChild(c); c.QueueFree(); }
        Buttons.Clear();
    }

    public void Empty(string hint)
    {
        Clear();
        var m = Pad(_v, 18);
        var l = UiStyle.Text(hint, 15, UiStyle.Faint);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        l.CustomMinimumSize = new Vector2(280, 0);
        m.AddChild(l);
    }

    private static MarginContainer Pad(Control parent, int all, int top = -1, int bottom = -1)
    {
        var m = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        m.AddThemeConstantOverride("margin_left", all); m.AddThemeConstantOverride("margin_right", all);
        m.AddThemeConstantOverride("margin_top", top < 0 ? all : top); m.AddThemeConstantOverride("margin_bottom", bottom < 0 ? all : bottom);
        parent.AddChild(m);
        return m;
    }

    /// <summary>Kopf: farbiges Qualitätsband, Badge „Q#“, Name, Untertitel; darunter großes Symbol.</summary>
    public void Head(int quality, string title, string sub, string itemId)
    {
        int q = Math.Clamp(quality, 0, 6);
        var band = new PanelContainer();
        band.AddThemeStyleboxOverride("panel", UiStyle.Box(q > 0 ? UiStyle.QualityBg[q] : UiStyle.SlotBg, q > 0 ? UiStyle.QualityFg[q] : UiStyle.PanelBorder, 0, 0, 10));
        _v.AddChild(band);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        band.AddChild(row);
        if (q > 0)
        {
            var badge = new PanelContainer { CustomMinimumSize = new Vector2(40, 40) };
            badge.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0, 0, 0, 0.35f), UiStyle.QualityFg[q], 1, 2, 2));
            var bl = UiStyle.Text("Q" + q, 17, UiStyle.QualityFg[q], UiStyle.BodyBold);
            bl.HorizontalAlignment = HorizontalAlignment.Center; bl.VerticalAlignment = VerticalAlignment.Center;
            badge.AddChild(bl);
            row.AddChild(badge);
        }
        var tv = new VBoxContainer();
        tv.AddThemeConstantOverride("separation", -2);
        tv.AddChild(UiStyle.Text(title, 21, UiStyle.Ink, UiStyle.CondBold));
        tv.AddChild(UiStyle.Text(sub, 13, q > 0 ? UiStyle.QualityFg[q] : UiStyle.Dim));
        row.AddChild(tv);

        var pic = new CenterContainer { CustomMinimumSize = new Vector2(0, 186) };
        _v.AddChild(pic);
        var frame = new PanelContainer { CustomMinimumSize = new Vector2(176, 176) };
        frame.AddThemeStyleboxOverride("panel", UiStyle.Box(q > 0 ? UiStyle.QualityBg[q] : UiStyle.SlotBg, q > 0 ? UiStyle.QualityFg[q] : UiStyle.PanelBorder, 1, 3, 6));
        pic.AddChild(frame);
        var tex = UiStyle.ItemPic(itemId) ?? UiStyle.Icon(UiItems.Icon(itemId));
        if (tex != null) frame.AddChild(new TextureRect { Texture = tex, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore });
    }

    public void Actions(IEnumerable<InfoAction> acts)
    {
        var m = Pad(_v, 12, 0, 8);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 5);
        m.AddChild(v);
        foreach (var a in acts)
        {
            var b = UiStyle.Btn(a.Text, a.Primary, 15);
            b.Alignment = HorizontalAlignment.Left;
            b.Disabled = !a.Enabled;
            b.TooltipText = a.Tip ?? "";
            b.CustomMinimumSize = new Vector2(0, 34);
            if (!string.IsNullOrEmpty(a.Key))
            {
                var k = UiStyle.Text(a.Key, 12, a.Primary ? UiStyle.Bright : UiStyle.Faint, UiStyle.CondBold);
                k.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
                k.OffsetLeft = -90; k.OffsetRight = -10;
                k.HorizontalAlignment = HorizontalAlignment.Right; k.VerticalAlignment = VerticalAlignment.Center;
                b.AddChild(k);
            }
            var run = a.Run;
            b.Pressed += () => run?.Invoke();
            v.AddChild(b);
            Buttons.Add(b);
        }
    }

    /// <summary>Mengenwahl − n + Max.</summary>
    public void Stepper(int value, int max, Action<int> changed)
    {
        var m = Pad(_v, 12, 0, 8);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        m.AddChild(row);
        var lab = UiStyle.Head("Menge", 14, UiStyle.Dim);
        lab.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        lab.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(lab);
        var minus = UiStyle.Btn("−", false, 18); minus.CustomMinimumSize = new Vector2(34, 32);
        var plus = UiStyle.Btn("+", false, 18); plus.CustomMinimumSize = new Vector2(34, 32);
        var num = UiStyle.Text(value.ToString(), 18, UiStyle.Ink, UiStyle.CondBold);
        num.CustomMinimumSize = new Vector2(44, 0); num.HorizontalAlignment = HorizontalAlignment.Center; num.VerticalAlignment = VerticalAlignment.Center;
        var mx = UiStyle.Btn($"Max {Math.Max(1, max)}", false, 14, true); mx.CustomMinimumSize = new Vector2(70, 32);
        minus.Disabled = value <= 1; plus.Disabled = value >= Math.Max(1, max);
        minus.Pressed += () => changed(Math.Max(1, value - 1));
        plus.Pressed += () => changed(Math.Min(Math.Max(1, max), value + 1));
        mx.Pressed += () => changed(Math.Max(1, max));
        row.AddChild(minus); row.AddChild(num); row.AddChild(plus); row.AddChild(mx);
        Buttons.Add(minus); Buttons.Add(plus); Buttons.Add(mx);
    }

    /// <summary>Kostenraster 4 Spalten: grün = reicht, rot = fehlt; Text „vorhanden/benötigt“.</summary>
    public void Costs(string title, IList<InfoCost> costs)
    {
        if (costs.Count == 0) return;
        var m = Pad(_v, 12, 2, 8);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 5);
        m.AddChild(v);
        v.AddChild(UiStyle.Head(title, 14, UiStyle.Dim));
        var g = new GridContainer { Columns = 4 };
        g.AddThemeConstantOverride("h_separation", 5); g.AddThemeConstantOverride("v_separation", 5);
        v.AddChild(g);
        foreach (var c in costs)
        {
            bool ok = c.Have >= c.Need;
            var s = new Slot(64) { CanDrag = false, Background = ok ? UiStyle.GoodBg : UiStyle.BadBg, CountText = $"{c.Have}/{c.Need}", CountColor = ok ? UiStyle.Good : UiStyle.Bad, Caption = c.Note ?? Short(UiItems.Name(c.Id)), CaptionTop = true, CaptionColor = UiStyle.Dim };
            s.Set(c.Id, 1);
            s.TooltipText = UiItems.Name(c.Id) + (c.Note != null ? $" ({c.Note})" : "") + $": {c.Have} vorhanden, {c.Need} benötigt";
            g.AddChild(s);
        }
    }

    private static string Short(string name) => name.Length <= 10 ? name : name[..9] + ".";

    public void Stats(IList<InfoStat> stats)
    {
        if (stats.Count == 0) return;
        var m = Pad(_v, 12, 2, 6);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 0);
        m.AddChild(v);
        foreach (var s in stats)
        {
            var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 26) };
            row.AddThemeConstantOverride("separation", 8);
            var tex = UiStyle.Icon(s.Icon);
            row.AddChild(new TextureRect { Texture = tex, CustomMinimumSize = new Vector2(18, 18), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = UiStyle.Faint, SizeFlagsVertical = SizeFlags.ShrinkCenter });
            var n = UiStyle.Text(s.Name, 14, UiStyle.Dim); n.SizeFlagsHorizontal = SizeFlags.ExpandFill; n.VerticalAlignment = VerticalAlignment.Center;
            var val = UiStyle.Text(s.Value, 15, s.Color ?? UiStyle.Ink, UiStyle.BodyBold); val.VerticalAlignment = VerticalAlignment.Center;
            row.AddChild(n); row.AddChild(val);
            v.AddChild(row);
            var line = new ColorRect { Color = UiStyle.Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore };
            v.AddChild(line);
        }
    }

    public void Desc(string text, Color? color = null)
    {
        if (string.IsNullOrEmpty(text)) return;
        var m = Pad(_v, 12, 4, 6);
        var l = UiStyle.Text(text, 14, color ?? UiStyle.Dim);
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        l.CustomMinimumSize = new Vector2(280, 0);
        m.AddChild(l);
    }

    /// <summary>Freier Platz, dann Fußzeile (z. B. Wert links, Masse rechts).</summary>
    public void Footer(string left, string right)
    {
        _v.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        _v.AddChild(new ColorRect { Color = UiStyle.Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore });
        var m = Pad(_v, 12, 8, 8);
        var row = new HBoxContainer();
        m.AddChild(row);
        var l = UiStyle.Text(left ?? "", 14, UiStyle.Faint); l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(l);
        row.AddChild(UiStyle.Text(right ?? "", 14, UiStyle.Faint));
    }
}
