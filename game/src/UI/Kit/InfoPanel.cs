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
    // Leistungsprüfer 8.12. P1 (Kistenfenster 20–63 ms): feste Abschnitte werden einmal gebaut und nur neu befüllt;
    // nur Mengenwahl und Kostenraster (Herstellen) entstehen noch je Auswahl.
    private readonly VBoxContainer _v = new();
    public readonly List<Button> Buttons = new();
    private readonly List<Node> _dynamic = new();

    private MarginContainer _emptyPad; private Label _emptyLabel;
    private PanelContainer _band, _badge, _frame; private Label _badgeLabel, _title, _sub; private CenterContainer _pic; private TextureRect _picTex;
    private MarginContainer _actPad; private VBoxContainer _actBox;
    private readonly List<(Button b, Label k)> _actPool = new();
    private readonly List<Action> _actRun = new();
    private MarginContainer _statPad; private VBoxContainer _statBox;
    private readonly List<(HBoxContainer row, TextureRect icon, Label name, Label val, ColorRect line)> _statPool = new();
    private MarginContainer _descPad; private Label _desc;
    private Control _spacer; private ColorRect _footLine; private MarginContainer _footPad; private Label _footL, _footR;

    public InfoPanel()
    {
        AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Panel, UiStyle.PanelBorder, 1, 3, 0));
        _v.AddThemeConstantOverride("separation", 0);
        AddChild(_v);
    }

    public void Clear()
    {
        foreach (var c in _v.GetChildren()) if (c is CanvasItem ci) ci.Visible = false;
        foreach (var d in _dynamic) { _v.RemoveChild(d); d.QueueFree(); }
        _dynamic.Clear();
        Buttons.Clear();
    }

    private void Place(Control c) { c.Visible = true; _v.MoveChild(c, -1); }

    public void Empty(string hint)
    {
        Clear();
        if (_emptyPad == null)
        {
            _emptyPad = Pad(_v, 18);
            _emptyLabel = UiStyle.Text("", 15, UiStyle.Faint);
            _emptyLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _emptyLabel.CustomMinimumSize = new Vector2(280, 0);
            _emptyPad.AddChild(_emptyLabel);
        }
        _emptyLabel.Text = hint ?? "";
        Place(_emptyPad);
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
        if (_band == null)
        {
            _band = new PanelContainer();
            _v.AddChild(_band);
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 10);
            _band.AddChild(row);
            _badge = new PanelContainer { CustomMinimumSize = new Vector2(40, 40) };
            _badgeLabel = UiStyle.Text("", 17, UiStyle.Ink, UiStyle.BodyBold);
            _badgeLabel.HorizontalAlignment = HorizontalAlignment.Center; _badgeLabel.VerticalAlignment = VerticalAlignment.Center;
            _badge.AddChild(_badgeLabel);
            row.AddChild(_badge);
            var tv = new VBoxContainer();
            tv.AddThemeConstantOverride("separation", -2);
            _title = UiStyle.Text("", 21, UiStyle.Ink, UiStyle.CondBold);
            _sub = UiStyle.Text("", 13, UiStyle.Dim);
            tv.AddChild(_title); tv.AddChild(_sub);
            row.AddChild(tv);
            _pic = new CenterContainer { CustomMinimumSize = new Vector2(0, 186) };
            _v.AddChild(_pic);
            _frame = new PanelContainer { CustomMinimumSize = new Vector2(176, 176) };
            _pic.AddChild(_frame);
            _picTex = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
            _frame.AddChild(_picTex);
        }
        _band.AddThemeStyleboxOverride("panel", UiStyle.Box(q > 0 ? UiStyle.QualityBg[q] : UiStyle.SlotBg, q > 0 ? UiStyle.QualityFg[q] : UiStyle.PanelBorder, 0, 0, 10));
        _badge.Visible = q > 0;
        if (q > 0)
        {
            _badge.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0, 0, 0, 0.35f), UiStyle.QualityFg[q], 1, 2, 2));
            _badgeLabel.Text = "Q" + q; _badgeLabel.AddThemeColorOverride("font_color", UiStyle.QualityFg[q]);
        }
        _title.Text = title ?? "";
        _sub.Text = sub ?? ""; _sub.AddThemeColorOverride("font_color", q > 0 ? UiStyle.QualityFg[q] : UiStyle.Dim);
        _frame.AddThemeStyleboxOverride("panel", UiStyle.Box(q > 0 ? UiStyle.QualityBg[q] : UiStyle.SlotBg, q > 0 ? UiStyle.QualityFg[q] : UiStyle.PanelBorder, 1, 3, 6));
        var tex = UiStyle.ItemPic(itemId) ?? UiStyle.Icon(UiItems.Icon(itemId));
        _picTex.Texture = tex; _picTex.Visible = tex != null;
        Place(_band); Place(_pic);
    }

    public void Actions(IEnumerable<InfoAction> acts)
    {
        if (_actPad == null)
        {
            _actPad = Pad(_v, 12, 0, 8);
            _actBox = new VBoxContainer();
            _actBox.AddThemeConstantOverride("separation", 5);
            _actPad.AddChild(_actBox);
        }
        int i = 0;
        foreach (var a in acts)
        {
            if (a == null) continue;
            if (i == _actPool.Count)
            {
                var nb = UiStyle.Btn("", false, 15);
                nb.Alignment = HorizontalAlignment.Left;
                nb.CustomMinimumSize = new Vector2(0, 34);
                var nk = UiStyle.Text("", 12, UiStyle.Faint, UiStyle.CondBold);
                nk.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
                nk.OffsetLeft = -90; nk.OffsetRight = -10;
                nk.HorizontalAlignment = HorizontalAlignment.Right; nk.VerticalAlignment = VerticalAlignment.Center;
                nb.AddChild(nk);
                int idx = i;
                nb.Pressed += () => { if (idx < _actRun.Count) _actRun[idx]?.Invoke(); };
                _actBox.AddChild(nb);
                _actPool.Add((nb, nk));
                _actRun.Add(null);
            }
            var (b, k) = _actPool[i];
            b.Text = a.Text ?? "";
            SetPrimary(b, a.Primary);
            b.Disabled = !a.Enabled;
            b.TooltipText = a.Tip ?? "";
            k.Visible = !string.IsNullOrEmpty(a.Key);
            k.Text = a.Key ?? "";
            k.AddThemeColorOverride("font_color", a.Primary ? UiStyle.Bright : UiStyle.Faint);
            _actRun[i] = a.Run;
            b.Visible = true;
            Buttons.Add(b);
            i++;
        }
        for (int j = i; j < _actPool.Count; j++) { _actPool[j].b.Visible = false; _actRun[j] = null; }
        Place(_actPad);
    }

    private static StyleBox _pN, _pH, _pP, _nN, _nH, _nP;
    /// <summary>Hauptknopf oder normaler Knopf umschalten, ohne neue Styleboxen je Aufruf (gleiche Optik wie UiStyle.Btn).</summary>
    private static void SetPrimary(Button b, bool primary)
    {
        if (_pN == null)
        {
            _pN = UiStyle.Box(UiStyle.AccentButton, UiStyle.Accent, 1, 2, 6); _pH = UiStyle.Box(UiStyle.AccentButton.Lightened(0.12f), UiStyle.Accent, 1, 2, 6); _pP = UiStyle.Box(UiStyle.AccentButton.Darkened(0.2f), UiStyle.Accent, 1, 2, 6);
            _nN = UiStyle.Box(UiStyle.Button, UiStyle.ButtonBorder, 1, 2, 6); _nH = UiStyle.Box(UiStyle.Button.Lightened(0.12f), UiStyle.Accent, 1, 2, 6); _nP = UiStyle.Box(UiStyle.Button.Darkened(0.2f), UiStyle.Accent, 1, 2, 6);
        }
        b.AddThemeStyleboxOverride("normal", primary ? _pN : _nN);
        b.AddThemeStyleboxOverride("hover", primary ? _pH : _nH);
        b.AddThemeStyleboxOverride("pressed", primary ? _pP : _nP);
        b.AddThemeColorOverride("font_color", primary ? UiStyle.Bright : UiStyle.Ink);
    }

    /// <summary>Mengenwahl − n + Max.</summary>
    public void Stepper(int value, int max, Action<int> changed)
    {
        var m = Pad(_v, 12, 0, 8);
        _dynamic.Add(m);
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
        _dynamic.Add(m);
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
        if (_statPad == null)
        {
            _statPad = Pad(_v, 12, 2, 6);
            _statBox = new VBoxContainer();
            _statBox.AddThemeConstantOverride("separation", 0);
            _statPad.AddChild(_statBox);
        }
        for (int i = 0; i < stats.Count; i++)
        {
            if (i == _statPool.Count)
            {
                var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 26) };
                row.AddThemeConstantOverride("separation", 8);
                var ic = new TextureRect { CustomMinimumSize = new Vector2(18, 18), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = UiStyle.Faint, SizeFlagsVertical = SizeFlags.ShrinkCenter };
                row.AddChild(ic);
                var n = UiStyle.Text("", 14, UiStyle.Dim); n.SizeFlagsHorizontal = SizeFlags.ExpandFill; n.VerticalAlignment = VerticalAlignment.Center;
                var val = UiStyle.Text("", 15, UiStyle.Ink, UiStyle.BodyBold); val.VerticalAlignment = VerticalAlignment.Center;
                row.AddChild(n); row.AddChild(val);
                _statBox.AddChild(row);
                var line = new ColorRect { Color = UiStyle.Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore };
                _statBox.AddChild(line);
                _statPool.Add((row, ic, n, val, line));
            }
            var p = _statPool[i]; var s = stats[i];
            p.icon.Texture = UiStyle.Icon(s.Icon);
            p.name.Text = s.Name ?? "";
            p.val.Text = s.Value ?? "";
            p.val.AddThemeColorOverride("font_color", s.Color ?? UiStyle.Ink);
            p.row.Visible = true; p.line.Visible = true;
        }
        for (int j = stats.Count; j < _statPool.Count; j++) { _statPool[j].row.Visible = false; _statPool[j].line.Visible = false; }
        Place(_statPad);
    }

    public void Desc(string text, Color? color = null)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (_descPad == null)
        {
            _descPad = Pad(_v, 12, 4, 6);
            _desc = UiStyle.Text("", 14, UiStyle.Dim);
            _desc.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _desc.CustomMinimumSize = new Vector2(280, 0);
            _descPad.AddChild(_desc);
        }
        _desc.Text = text;
        _desc.AddThemeColorOverride("font_color", color ?? UiStyle.Dim);
        Place(_descPad);
    }

    /// <summary>Freier Platz, dann Fußzeile (z. B. Wert links, Masse rechts).</summary>
    public void Footer(string left, string right)
    {
        if (_footPad == null)
        {
            _spacer = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
            _v.AddChild(_spacer);
            _footLine = new ColorRect { Color = UiStyle.Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore };
            _v.AddChild(_footLine);
            _footPad = Pad(_v, 12, 8, 8);
            var row = new HBoxContainer();
            _footPad.AddChild(row);
            _footL = UiStyle.Text("", 14, UiStyle.Faint); _footL.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(_footL);
            _footR = UiStyle.Text("", 14, UiStyle.Faint);
            row.AddChild(_footR);
        }
        _footL.Text = left ?? ""; _footR.Text = right ?? "";
        Place(_spacer); Place(_footLine); Place(_footPad);
    }
}
