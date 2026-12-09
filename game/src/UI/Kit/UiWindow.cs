using System;
using Godot;

namespace LordSurvival.UI.Kit;

/// <summary>
/// Grundgerüst der Vollbildfenster (Händler, Kiste, Aushang, Tagebuch, Formenmenü, Charakter, Fertigkeiten):
/// abgedunkelter Hintergrund, Entwurfsfläche 1560 × 820 auf 1600 × 900 skaliert und mittig, Kopfzeile wie im Vorbild
/// (Name links, Kennzahlen rechts, Schließen), darunter eine Zeile für die Spalten. Esc schließt.
/// </summary>
public abstract partial class UiWindow : Control
{
    public const float W = 1560, H = 820;
    protected readonly Control Win;
    protected readonly VBoxContainer Root;
    protected HBoxContainer Body;
    private readonly Action _close;
    private HBoxContainer _headRight;
    private Label _title;

    /// <summary>Tasten, die das Fenster zusätzlich zu Esc schließen (z. B. J beim Tagebuch).</summary>
    protected Key[] CloseKeys = Array.Empty<Key>();

    protected UiWindow(Action close, float dim = 0.55f)
    {
        _close = close;
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        AddChild(new ColorRect { Color = new Color(0, 0, 0, dim), MouseFilter = MouseFilterEnum.Ignore, AnchorRight = 1, AnchorBottom = 1 });
        Win = new Control { Size = new Vector2(W, H), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(Win);
        Root = new VBoxContainer { Size = new Vector2(W, H) };
        Root.AddThemeConstantOverride("separation", 8);
        Win.AddChild(Root);
        Resized += Fit;
    }

    public override void _Ready() { UiSound.Install(this); Fit(); }

    /// <summary>Klang beim Öffnen/Schließen (Ereignisliste: fenster_auf/zu; Kiste, Tagebuch eigene).</summary>
    protected virtual (string key, string art) OpenSound => ("fenster_auf", null);
    protected virtual (string key, string art) CloseSound => ("fenster_zu", null);
    public override void _EnterTree() { if (_hiddenKeep) return; var (k, a) = OpenSound; if (k != null) UiSound.Play(k, a); }
    public override void _ExitTree() { if (!_hiddenKeep) { var (k, a) = CloseSound; if (k != null) UiSound.Play(k, a); } }

    // Wiederverwendbare Fenster (Leistungsprüfer 8.12. P1): bleiben im Baum und SICHTBAR, werden aber zum Ausblenden
    // weit außerhalb des Bildes geschoben (Godot verwirft sie dort beim Zeichnen für ein paar µs). So löst Öffnen kein
    // Neu-Layout aller Knoten aus (Sichtbarkeitswechsel), sondern nur das, was sich beim Befüllen ändert.
    // Das Befüllen ist auf mehrere Bilder verteilt (ReopenSteps), das Fenster rückt erst danach ins Bild (PC-Lauf 19:29:
    // Befüllen + erstes Bild zusammen 14–24 ms, Grenze 13,99).
    private static readonly Vector2 Off = new(-20000, 0);
    private bool _hiddenKeep;
    private int _openSerial;
    public static double SoundMs;
    /// <summary>Versteckt (außerhalb des Bildes, nimmt keine Eingaben).</summary>
    public bool HiddenKeep => _hiddenKeep;
    /// <summary>Ausblenden statt Freigeben.</summary>
    public void HideKeep()
    {
        bool wasShown = !_hiddenKeep;
        _openSerial++;   // laufendes gestuftes Öffnen abbrechen
        _hiddenKeep = true; Position = Off;
        if (wasShown) { var (k, a) = CloseSound; if (k != null) UiSound.Play(k, a); }
    }
    /// <summary>Wieder öffnen: in ReopenSteps Bildern außerhalb des Bildes füllen, dann ins Bild rücken.</summary>
    public async void Reopen()
    {
        int my = ++_openSerial;
        long ts = System.Diagnostics.Stopwatch.GetTimestamp();
        var (k, a) = OpenSound; if (k != null) UiSound.Play(k, a);
        SoundMs = (System.Diagnostics.Stopwatch.GetTimestamp() - ts) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        var tree = GetTree();
        for (int i = 0; i < ReopenSteps; i++)
        {
            OnReopenStep(i);
            if (i < ReopenSteps - 1) { await ToSignal(tree, SceneTree.SignalName.ProcessFrame); if (my != _openSerial) return; }
        }
        _hiddenKeep = false; Position = Vector2.Zero;
        OnShown();
    }
    /// <summary>Anzahl Bilder, auf die das Befüllen verteilt wird.</summary>
    protected virtual int ReopenSteps => 1;
    protected virtual void OnReopenStep(int step) { }
    protected virtual void OnShown() { }
    /// <summary>Vorab versteckt einhängen (Weltstart). Ohne Klang.</summary>
    public void AttachHidden(Node parent) { _hiddenKeep = true; Position = Off; parent.AddChild(this); }
    /// <summary>
    /// Im Ladeablauf vorwärmen (Ober-QS 8.12.): einhängen, einmal füllen und zwei Bilder fast durchsichtig im Bild zeichnen,
    /// damit Layout, Schriftglyphen, Symboltexturen und Shader vor dem ersten echten Öffnen bereitliegen. Danach außerhalb des Bildes.
    /// </summary>
    public async void WarmUp(Node parent)
    {
        _hiddenKeep = true;
        int my = _openSerial;
        var m = Modulate;
        Modulate = new Color(m.R, m.G, m.B, 0.01f);   // < 0,007 würde Godot gar nicht zeichnen
        MouseFilter = MouseFilterEnum.Ignore;
        parent.AddChild(this);   // _Ready füllt einmal
        var tree = GetTree();
        for (int i = 0; i < 2; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        Modulate = m; MouseFilter = MouseFilterEnum.Stop;
        if (my == _openSerial) Position = Off;   // inzwischen geöffnet: Reopen setzt die Lage selbst
    }

    private void Fit()
    {
        var vp = Size.X > 0 ? Size : GetViewportRect().Size;
        float s = Math.Min(vp.X / 1600f, vp.Y / 900f);
        Win.Scale = new Vector2(s, s);
        Win.Position = (vp - new Vector2(W, H) * s) / 2;
    }

    protected void Close() => _close?.Invoke();

    /// <summary>Kopfzeile: Symbol und Titel links, rechts Kennzahlen (Chip) und Schließen. Danach die Spaltenzeile.</summary>
    protected void BuildFrame(string icon, string title, string closeHint = "Esc schließen")
    {
        var head = new PanelContainer { CustomMinimumSize = new Vector2(0, 56) };
        head.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Panel, UiStyle.PanelBorder, 1, 3, 8));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        head.AddChild(row);
        if (icon != null)
            row.AddChild(new TextureRect { Texture = UiStyle.Icon(icon), CustomMinimumSize = new Vector2(38, 38), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = UiStyle.Accent });
        _title = UiStyle.Head(title, 26);
        _title.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(_title);
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        _headRight = new HBoxContainer();
        _headRight.AddThemeConstantOverride("separation", 8);
        row.AddChild(_headRight);
        var hint = UiStyle.Text(closeHint, 13, UiStyle.Faint);
        hint.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(UiStyle.Gap(6, 0));
        row.AddChild(hint);
        var close = UiStyle.Btn("✕", false, 16);
        close.CustomMinimumSize = new Vector2(38, 38);
        close.TooltipText = "Schließen";
        close.Pressed += Close;
        row.AddChild(close);
        Root.AddChild(head);

        Body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        Body.AddThemeConstantOverride("separation", 8);
        Root.AddChild(Body);
    }

    protected void SetTitle(string t) { if (_title != null) _title.Text = t.ToUpperInvariant(); }

    /// <summary>Kennzahlen rechts im Kopf neu setzen.</summary>
    private readonly System.Collections.Generic.List<(Control box, Label la, Label lb)> _chips = new();
    protected void SetChips(params (string label, string value, Color? color)[] chips)
    {
        // gleiche Anzahl und nur Chips im Kopf: Texte tauschen statt neu bauen (Kistenfenster bei jedem Auffrischen, Leistungsprüfer 8.12.)
        if (_chips.Count == chips.Length && _headRight.GetChildCount() == chips.Length)
        {
            for (int i = 0; i < chips.Length; i++)
            {
                var (_, la, lb) = _chips[i];
                if (la.Text != chips[i].label) la.Text = chips[i].label;
                if (lb.Text != chips[i].value) lb.Text = chips[i].value;
                lb.AddThemeColorOverride("font_color", chips[i].color ?? UiStyle.Gold);
            }
            return;
        }
        foreach (var c in _headRight.GetChildren()) { _headRight.RemoveChild(c); c.QueueFree(); }
        _chips.Clear();
        foreach (var (l, v, col) in chips)
        {
            var box = Chip(l, v, col);
            _headRight.AddChild(box);
            _chips.Add((box, (Label)box.GetChild(0).GetChild(0), (Label)box.GetChild(1).GetChild(0)));
        }
    }

    protected void AddHeadControl(Control c) => _headRight.AddChild(c);

    /// <summary>Beschriftung + Wert als zweiteiliger Block (wie „Lager in der Nähe | 2“ im Vorbild).</summary>
    public static Control Chip(string label, string value, Color? color = null)
    {
        var h = new HBoxContainer();
        h.AddThemeConstantOverride("separation", 0);
        var a = new PanelContainer(); a.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Button, UiStyle.Button, 0, 0, 10));
        var b = new PanelContainer(); b.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Well, UiStyle.Well, 0, 0, 10));
        var la = UiStyle.Head(label, 15); la.VerticalAlignment = VerticalAlignment.Center;
        var lb = UiStyle.Text(value, 16, color ?? UiStyle.Gold, UiStyle.BodyBold); lb.VerticalAlignment = VerticalAlignment.Center;
        a.AddChild(la); b.AddChild(lb);
        h.AddChild(a); h.AddChild(b);
        return h;
    }

    /// <summary>Senkrechte Liste aus Zeilen „Name … Wert“ mit Trennlinie.</summary>
    public static Control Row(string name, string value, Color? color = null, string icon = null, int h = 30)
    {
        var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        v.AddThemeConstantOverride("separation", 0);
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, h - 1), MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 8);
        if (icon != null) row.AddChild(new TextureRect { Texture = UiStyle.Icon(icon), CustomMinimumSize = new Vector2(18, 18), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = UiStyle.Faint, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        var n = UiStyle.Text(name, 14, UiStyle.Dim); n.SizeFlagsHorizontal = SizeFlags.ExpandFill; n.VerticalAlignment = VerticalAlignment.Center;
        var val = UiStyle.Text(value, 15, color ?? UiStyle.Ink, UiStyle.BodyBold); val.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(n); row.AddChild(val);
        v.AddChild(row);
        v.AddChild(new ColorRect { Color = UiStyle.Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore });
        return v;
    }

    /// <summary>Waagerechter Fortschrittsbalken.</summary>
    public static Control Bar(float frac, Color color, float h = 6)
    {
        var bg = new Panel { CustomMinimumSize = new Vector2(0, h), MouseFilter = MouseFilterEnum.Ignore };
        bg.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Well, UiStyle.Well, 0, 0));
        var fg = new ColorRect { Color = color, MouseFilter = MouseFilterEnum.Ignore, AnchorBottom = 1, AnchorRight = Math.Clamp(frac, 0, 1) };
        bg.AddChild(fg);
        return bg;
    }

    /// <summary>Liste mit Rollbalken, die ihren Inhalt in einer VBox hält.</summary>
    public static (ScrollContainer scroll, VBoxContainer list) Scroll(int sep = 4)
    {
        var sc = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        v.AddThemeConstantOverride("separation", sep);
        sc.AddChild(v);
        return (sc, v);
    }

    public static void ClearChildren(Node n)
    {
        foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); }
    }

    /// <summary>Taste als kleines Kästchen hinter einem Knopftext („Annehmen ↵“).</summary>
    public static Button KeyBtn(string text, string key, bool primary = false, float minW = 0, float h = 38)
    {
        var b = UiStyle.Btn(text, primary, 15, true);
        b.CustomMinimumSize = new Vector2(minW, h);
        if (!string.IsNullOrEmpty(key))
        {
            b.Text = text + "     ";
            var k = UiStyle.Text(key, 12, primary ? UiStyle.Bright : UiStyle.Faint, UiStyle.CondBold);
            k.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
            k.OffsetLeft = -60; k.OffsetRight = -8;
            k.HorizontalAlignment = HorizontalAlignment.Right; k.VerticalAlignment = VerticalAlignment.Center;
            b.AddChild(k);
        }
        return b;
    }

    public override void _Input(InputEvent e)
    {
        if (_hiddenKeep) return;
        if (e is InputEventKey k && k.Pressed && !k.Echo)
        {
            bool typing = GetViewport().GuiGetFocusOwner() is LineEdit;
            if (k.Keycode == Key.Escape || !typing && Array.IndexOf(CloseKeys, k.Keycode) >= 0) { Close(); GetViewport().SetInputAsHandled(); return; }
            if (!typing && OnKey(k)) GetViewport().SetInputAsHandled();
        }
        else if (e is InputEventJoypadButton jb && jb.Pressed && jb.ButtonIndex == JoyButton.B) { Close(); GetViewport().SetInputAsHandled(); }
    }

    /// <summary>Fensterspezifische Tasten; true = verarbeitet.</summary>
    protected virtual bool OnKey(InputEventKey k) => false;
}
