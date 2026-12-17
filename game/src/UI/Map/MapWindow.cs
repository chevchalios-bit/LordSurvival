using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.UI.Kit;
using LordSurvival.World;

namespace LordSurvival.UI.Map;

/// <summary>Punkt auf der Karte (Händler, Auftrag, Bunker, Schlafplatz, eigener Wegpunkt).</summary>
public sealed class MapPoint
{
    public string Name;
    public Vector2 Pos;          // Welt X/Z in Metern
    public Color Color = new("c9b458");
    public bool Own;            // vom Spieler gesetzt, löschbar
}

/// <summary>Was die Karte vom Spiel braucht. Der Spiel-Thread setzt sie in Main um.</summary>
public interface IMapHost
{
    WorldGen World { get; }
    Vector2 PlayerPos { get; }
    /// <summary>Blickrichtung in Grad im Uhrzeigersinn ab Norden (−Z), wie das Kompassband.</summary>
    float PlayerHeading { get; }
    Vector2? Bed { get; }
    /// <summary>Feste Punkte aus dem Spiel (Händler, Auftragsziel, entdeckte Bunker …).</summary>
    IReadOnlyList<MapPoint> Points { get; }
    /// <summary>Eigene Wegpunkte; die Karte fügt hinzu und entfernt, das Spiel speichert sie.</summary>
    List<MapPoint> Waypoints { get; }
    string Time { get; }
    string Weather { get; }
    /// <summary>Erkundet? Unerkundetes liegt unter Nebel (UL). Ohne Erkundung: immer true.</summary>
    bool Explored(Vector2 pos);
    void Close();
}

/// <summary>
/// Kartenfenster nach Tafel 4b (abgenommen 6.12.): links Wegpunkte mit Entfernungen, Mitte Luftbild (Zoom, Ziehen),
/// rechts Zeiger, Position, Schlafplatz, Wegpunkt, Zeit, Wetter, Höhe, Ebenen. Rechtsklick setzt einen Wegpunkt.
/// </summary>
public partial class MapWindow : Control
{
    public const float W = 1560, H = 820;
    private readonly IMapHost _host;
    private Control _win;
    private MapView _view;
    private VBoxContainer _list, _info;
    private readonly Dictionary<string, Label> _vals = new();
    private float _tick;

    public MapWindow(IMapHost host, Image aerial, Image schematic = null)
    {
        _host = host;
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.6f), MouseFilter = MouseFilterEnum.Ignore, AnchorRight = 1, AnchorBottom = 1 });
        _win = new Control { Size = new Vector2(W, H), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_win);
        var root = new VBoxContainer { Size = new Vector2(W, H) };
        root.AddThemeConstantOverride("separation", 8);
        _win.AddChild(root);

        var head = UiStyle.PanelBox(8);
        head.CustomMinimumSize = new Vector2(0, 56);
        var hr = new HBoxContainer(); hr.AddThemeConstantOverride("separation", 6); head.AddChild(hr);
        foreach (var (n, i) in new[] { ("Herstellen", "werk"), ("Charakter", "person"), ("Fertigkeiten", "hut"), ("Stufen", "rang"), ("Bücher", "buch"), ("Forschung", "kolben"), ("Karte", "karte"), ("Aufträge", "ausruf"), ("Herausforderungen", "pokal"), ("Tagebuch", "tagebuch"), ("Gruppe", "gruppe") })
        {
            var b = UiStyle.IconBtn(i, n == "Karte" ? n : n + " (kommt später)", 40, n == "Karte");
            b.Disabled = n != "Karte";
            hr.AddChild(b);
        }
        hr.AddChild(UiStyle.Gap(10, 0));
        var t = UiStyle.Head("Karte", 22); t.VerticalAlignment = VerticalAlignment.Center; hr.AddChild(t);
        hr.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var hint = UiStyle.Text("Mausrad zoomen · Ziehen verschieben · Rechtsklick Wegpunkt · Leertaste: zu mir · Esc/M schließen", 13, UiStyle.Faint);
        hint.VerticalAlignment = VerticalAlignment.Center; hr.AddChild(hint);
        var close = UiStyle.Btn("✕", false, 16); close.CustomMinimumSize = new Vector2(38, 38); close.Pressed += () => _host.Close(); hr.AddChild(close);
        root.AddChild(head);

        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 8);
        root.AddChild(body);

        // Links: Wegpunkte
        var left = UiStyle.PanelBox(12); left.CustomMinimumSize = new Vector2(300, 0); body.AddChild(left);
        var lv = new VBoxContainer(); lv.AddThemeConstantOverride("separation", 8); left.AddChild(lv);
        var lt = new HBoxContainer(); lv.AddChild(lt);
        var wl = UiStyle.Head("Wegpunkte", 18); wl.SizeFlagsHorizontal = SizeFlags.ExpandFill; lt.AddChild(wl);
        var shared = UiStyle.Btn("Geteilt", false, 13); shared.Disabled = true; shared.TooltipText = "Mit Mitspielern geteilte Punkte (kommt mit dem Koop)"; lt.AddChild(shared);
        var add = UiStyle.Btn("+ Hier", true, 13); add.TooltipText = "Wegpunkt an deiner Position"; add.Pressed += () => AddWaypoint(_host.PlayerPos); lt.AddChild(add);
        var sc = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _list.AddThemeConstantOverride("separation", 2);
        sc.AddChild(_list); lv.AddChild(sc);

        // Mitte: Karte
        var mid = UiStyle.PanelBox(0); mid.SizeFlagsHorizontal = SizeFlags.ExpandFill; body.AddChild(mid);
        _view = new MapView(host, aerial, schematic) { ClipContents = true, FocusMode = FocusModeEnum.All };
        _view.RightClick = AddWaypoint;
        mid.AddChild(_view);

        // Rechts: Angaben und Ebenen
        var right = UiStyle.PanelBox(12); right.CustomMinimumSize = new Vector2(300, 0); body.AddChild(right);
        var rv = new VBoxContainer(); rv.AddThemeConstantOverride("separation", 8); right.AddChild(rv);
        var modes = new HBoxContainer(); modes.AddThemeConstantOverride("separation", 4); rv.AddChild(modes);
        Button bA = UiStyle.Btn("Luftbild", true, 14), bK = UiStyle.Btn("Karte", false, 14);
        bA.SizeFlagsHorizontal = bK.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        bK.Disabled = schematic == null;
        bA.Pressed += () => { _view.Schematic = false; Restyle(bA, bK); _view.QueueRedraw(); };
        bK.Pressed += () => { _view.Schematic = true; Restyle(bK, bA); _view.QueueRedraw(); };
        modes.AddChild(bA); modes.AddChild(bK);
        var zoom = new HBoxContainer(); zoom.AddThemeConstantOverride("separation", 4); rv.AddChild(zoom);
        var zp = UiStyle.Btn("+", false, 18); zp.CustomMinimumSize = new Vector2(40, 32); zp.Pressed += () => _view.ZoomBy(1.4f, _view.Size / 2);
        var zm = UiStyle.Btn("−", false, 18); zm.CustomMinimumSize = new Vector2(40, 32); zm.Pressed += () => _view.ZoomBy(1 / 1.4f, _view.Size / 2);
        var me = UiStyle.Btn("Zu mir", false, 14); me.SizeFlagsHorizontal = SizeFlags.ExpandFill; me.Pressed += () => _view.CenterOn(_host.PlayerPos);
        zoom.AddChild(zp); zoom.AddChild(zm); zoom.AddChild(me);
        _info = new VBoxContainer(); _info.AddThemeConstantOverride("separation", 0); rv.AddChild(_info);
        foreach (var n in new[] { "Zeiger", "Position", "Schlafplatz", "Nächster Wegpunkt", "Zeit", "Wetter", "Höhe am Zeiger" })
        {
            var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 28) };
            var l = UiStyle.Text(n, 14, UiStyle.Dim); l.SizeFlagsHorizontal = SizeFlags.ExpandFill; l.VerticalAlignment = VerticalAlignment.Center; row.AddChild(l);
            var v = UiStyle.Text("", 14, UiStyle.Ink, UiStyle.BodyBold); v.VerticalAlignment = VerticalAlignment.Center; row.AddChild(v);
            _vals[n] = v;
            _info.AddChild(row);
            _info.AddChild(new ColorRect { Color = UiStyle.Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore });
        }
        rv.AddChild(UiStyle.Head("Ebenen", 15, UiStyle.Dim));
        foreach (var (n, get, set) in new (string, Func<bool>, Action<bool>)[]
        {
            ("Ortsnamen", () => _view.ShowNames, v => _view.ShowNames = v),
            ("Wegpunkte und Orte", () => _view.ShowPoints, v => _view.ShowPoints = v),
            ("Raster (500 m)", () => _view.ShowGrid, v => _view.ShowGrid = v),
            ("Unerkundetes abdecken", () => _view.ShowFog, v => _view.ShowFog = v),
        })
        {
            var cb = new CheckButton { Text = n, ButtonPressed = get(), FocusMode = FocusModeEnum.All };
            cb.AddThemeFontOverride("font", UiStyle.Body); cb.AddThemeFontSizeOverride("font_size", 14);
            cb.AddThemeColorOverride("font_color", UiStyle.Ink);
            cb.Toggled += v => { set(v); _view.QueueRedraw(); };
            rv.AddChild(cb);
        }
        var note = UiStyle.Text("Luftbild aus den Weltdaten. Was du baust oder zerstörst, erscheint beim nächsten Erzeugen.", 12, UiStyle.Faint);
        note.AutowrapMode = TextServer.AutowrapMode.WordSmart; note.CustomMinimumSize = new Vector2(270, 0);
        rv.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        rv.AddChild(note);

        Resized += Fit;
        Refresh();
    }

    private static void Restyle(Button on, Button off)
    {
        on.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.AccentButton, UiStyle.Accent, 1, 2, 6));
        on.AddThemeColorOverride("font_color", UiStyle.Bright);
        off.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.Button, UiStyle.ButtonBorder, 1, 2, 6));
        off.AddThemeColorOverride("font_color", UiStyle.Ink);
    }

    public override void _EnterTree() => UiSound.Play("karte_auf");
    public override void _ExitTree() => UiSound.Play("karte_zu");

    public override void _Ready()
    {
        UiSound.Install(this);
        Fit();
        _view.CenterOn(_host.PlayerPos);
        RefreshList();
        _view.GrabFocus();
    }

    private void Fit()
    {
        var vp = Size.X > 0 ? Size : GetViewportRect().Size;
        float s = Math.Min(vp.X / 1600f, vp.Y / 900f);
        _win.Scale = new Vector2(s, s);
        _win.Position = (vp - new Vector2(W, H) * s) / 2;
    }

    public static string Coord(Vector2 p) => $"{MathF.Abs(p.X):0} {(p.X >= 0 ? "O" : "W")} · {MathF.Abs(p.Y):0} {(p.Y <= 0 ? "N" : "S")}";
    public static string Dist(float m) => m >= 1000 ? UiStyle.Num(m / 1000f, "0.0") + " km" : $"{m:0} m";

    private void AddWaypoint(Vector2 pos)
    {
        int n = _host.Waypoints.Count(p => p.Own) + 1;
        UiSound.Play("wegpunkt_setzen");
        _host.Waypoints.Add(new MapPoint { Name = $"Wegpunkt {n}", Pos = pos, Color = new Color("8fbf8a"), Own = true });
        RefreshList();
        _view.QueueRedraw();
    }

    private void RefreshList()
    {
        foreach (var c in _list.GetChildren()) { _list.RemoveChild(c); c.QueueFree(); }
        var all = _host.Waypoints.Concat(_host.Points).ToList();
        if (_host.Bed is { } bed) all.Add(new MapPoint { Name = "Schlafplatz", Pos = bed, Color = UiStyle.Ink });
        foreach (var p in all.OrderBy(p => (p.Pos - _host.PlayerPos).Length()))
        {
            var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 32) };
            row.AddThemeConstantOverride("separation", 8);
            row.AddChild(new ColorRect { Color = p.Color, CustomMinimumSize = new Vector2(10, 10), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
            var nb = new Button { Text = p.Name, Flat = true, Alignment = HorizontalAlignment.Left, SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, TooltipText = Coord(p.Pos) };
            nb.AddThemeFontOverride("font", UiStyle.Body); nb.AddThemeFontSizeOverride("font_size", 14);
            nb.AddThemeColorOverride("font_color", UiStyle.Ink);
            var pp = p;
            nb.Pressed += () => { _view.CenterOn(pp.Pos); _view.Selected = pp; _view.QueueRedraw(); };
            row.AddChild(nb);
            row.AddChild(UiStyle.Text(Dist((p.Pos - _host.PlayerPos).Length()), 13, UiStyle.Dim));
            if (p.Own)
            {
                var del = UiStyle.Btn("×", false, 14); del.CustomMinimumSize = new Vector2(26, 26); del.TooltipText = "Wegpunkt löschen";
                del.Pressed += () => { UiSound.Play("wegpunkt_loeschen"); _host.Waypoints.Remove(pp); RefreshList(); _view.QueueRedraw(); };
                row.AddChild(del);
            }
            _list.AddChild(row);
        }
        if (all.Count == 0) _list.AddChild(UiStyle.Text("Noch keine Wegpunkte. Rechtsklick auf die Karte setzt einen.", 13, UiStyle.Faint));
    }

    public override void _Process(double delta)
    {
        _tick += (float)delta;
        if (_tick < 0.1f) return;
        _tick = 0;
        Refresh();
    }

    /// <summary>Füllt die Werte-Spalte (auch einmal beim Bau, damit sie nie leer erscheint).</summary>
    private void Refresh()
    {
        var w = _host.World;
        var cur = _view.Cursor;
        _vals["Zeiger"].Text = cur is { } c ? Coord(c) : "–";
        _vals["Position"].Text = Coord(_host.PlayerPos);
        _vals["Schlafplatz"].Text = _host.Bed is { } b ? Coord(b) : "keiner";
        var near = _host.Waypoints.Concat(_host.Points).OrderBy(p => (p.Pos - _host.PlayerPos).Length()).FirstOrDefault();
        _vals["Nächster Wegpunkt"].Text = near == null ? "–" : Dist((near.Pos - _host.PlayerPos).Length());
        _vals["Zeit"].Text = _host.Time ?? "";
        _vals["Wetter"].Text = _host.Weather ?? "";
        _vals["Höhe am Zeiger"].Text = cur is { } c2 && MathF.Abs(c2.X) < w.Half && MathF.Abs(c2.Y) < w.Half ? $"{w.Height(c2.X, c2.Y):0} m" : "–";
        _view.QueueRedraw();
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey k && k.Pressed && !k.Echo)
        {
            if (k.Keycode is Key.Escape or Key.M) { _host.Close(); GetViewport().SetInputAsHandled(); }
            else if (k.Keycode == Key.Space) { _view.CenterOn(_host.PlayerPos); GetViewport().SetInputAsHandled(); }
        }
        else if (e.IsActionPressed("ui_cancel")) { _host.Close(); GetViewport().SetInputAsHandled(); }
    }
}

/// <summary>Kartenfläche: Luftbild mit Zoom und Verschieben, Ortsnamen, Punkte, Spielerpfeil, Raster, Nebel.</summary>
public partial class MapView : Control
{
    private readonly IMapHost _host;
    private readonly ImageTexture _aerial, _schematic;
    private ImageTexture _fog;
    private Vector2 _center;          // Weltmitte der Ansicht
    private float _zoom = 0.6f;       // Bildpunkte je Meter
    private bool _drag;
    public bool Schematic, ShowNames = true, ShowPoints = true, ShowGrid, ShowFog = true;
    public Action<Vector2> RightClick;
    public MapPoint Selected;
    public Vector2? Cursor { get; private set; }

    public MapView(IMapHost host, Image aerial, Image schematic)
    {
        _host = host;
        _aerial = ImageTexture.CreateFromImage(aerial);
        if (schematic != null) _schematic = ImageTexture.CreateFromImage(schematic);
        SizeFlagsHorizontal = SizeFlags.ExpandFill; SizeFlagsVertical = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Stop;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        BuildFog();
        MouseExited += () => Cursor = null;
    }

    private float Half => _host.World.Half;

    private void BuildFog()
    {
        const int n = 128;
        var img = Image.CreateEmpty(n, n, false, Image.Format.La8);
        float cell = Half * 2 / n;
        bool any = false;
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                bool seen = _host.Explored(new Vector2(-Half + (i + 0.5f) * cell, -Half + (j + 0.5f) * cell));
                any |= !seen;
                img.SetPixel(i, j, new Color(0.06f, 0.06f, 0.05f, seen ? 0f : 0.82f));
            }
        _fog = any ? ImageTexture.CreateFromImage(img) : null;
    }

    public Vector2 ToScreen(Vector2 world) => Size / 2 + (world - _center) * _zoom;
    public Vector2 ToWorld(Vector2 screen) => _center + (screen - Size / 2) / _zoom;

    public void CenterOn(Vector2 p) { _center = p; Clamp(); QueueRedraw(); }

    public void ZoomBy(float f, Vector2 at)
    {
        var before = ToWorld(at);
        float min = Math.Min(Size.X, Size.Y) / (Half * 2) * 0.9f;
        _zoom = Math.Clamp(_zoom * f, MathF.Max(0.05f, min), 6f);
        _center += before - ToWorld(at);
        Clamp(); QueueRedraw();
    }

    private void Clamp() { _center.X = Math.Clamp(_center.X, -Half, Half); _center.Y = Math.Clamp(_center.Y, -Half, Half); }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton mb && mb.Pressed)
        {
            if (mb.ButtonIndex == MouseButton.WheelUp) { ZoomBy(1.2f, mb.Position); AcceptEvent(); }
            else if (mb.ButtonIndex == MouseButton.WheelDown) { ZoomBy(1 / 1.2f, mb.Position); AcceptEvent(); }
            else if (mb.ButtonIndex == MouseButton.Left) { _drag = true; GrabFocus(); }
            else if (mb.ButtonIndex == MouseButton.Right) { RightClick?.Invoke(ToWorld(mb.Position)); AcceptEvent(); }
        }
        else if (e is InputEventMouseButton up && !up.Pressed && up.ButtonIndex == MouseButton.Left) _drag = false;
        else if (e is InputEventMouseMotion mm)
        {
            Cursor = ToWorld(mm.Position);
            if (_drag) { _center -= mm.Relative / _zoom; Clamp(); QueueRedraw(); }
        }
        else if (e is InputEventKey k && k.Pressed)
        {
            var step = 120f / _zoom;
            switch (k.Keycode)
            {
                case Key.Left or Key.A: _center.X -= step; break;
                case Key.Right or Key.D: _center.X += step; break;
                case Key.Up or Key.W: _center.Y -= step; break;
                case Key.Down or Key.S: _center.Y += step; break;
                case Key.Plus or Key.KpAdd or Key.E: ZoomBy(1.4f, Size / 2); break;
                case Key.Minus or Key.KpSubtract or Key.Q: ZoomBy(1 / 1.4f, Size / 2); break;
                default: return;
            }
            Clamp(); QueueRedraw(); AcceptEvent();
        }
        else if (e is InputEventJoypadMotion jm)
        {
            // Controller: linker Stick verschiebt, Schultertasten zoomen (über ui_page_up/down)
            if (jm.Axis == JoyAxis.LeftX) _center.X += jm.AxisValue * 40f / _zoom;
            if (jm.Axis == JoyAxis.LeftY) _center.Y += jm.AxisValue * 40f / _zoom;
            Clamp(); QueueRedraw();
        }
        else if (e.IsActionPressed("ui_page_up")) ZoomBy(1.4f, Size / 2);
        else if (e.IsActionPressed("ui_page_down")) ZoomBy(1 / 1.4f, Size / 2);
    }

    public override void _Draw()
    {
        var full = new Rect2(ToScreen(new Vector2(-Half, -Half)), new Vector2(Half * 2, Half * 2) * _zoom);
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.05f, 0.05f, 0.04f));
        var tex = Schematic && _schematic != null ? _schematic : _aerial;
        DrawTextureRect(tex, full, false);
        if (ShowFog && _fog != null) DrawTextureRect(_fog, full, false);

        if (ShowGrid)
            for (float g = -Half; g <= Half; g += 500)
            {
                var a = ToScreen(new Vector2(g, -Half)); var b = ToScreen(new Vector2(g, Half));
                DrawLine(a, b, new Color(1, 1, 1, 0.18f));
                a = ToScreen(new Vector2(-Half, g)); b = ToScreen(new Vector2(Half, g));
                DrawLine(a, b, new Color(1, 1, 1, 0.18f));
            }

        if (ShowNames)
            foreach (var s in _host.World.Settlements)
            {
                bool big = s.Type is SettlementType.City or SettlementType.Town;
                bool small = s.Type is SettlementType.Farm or SettlementType.Hut or SettlementType.ForestHouse or SettlementType.RestStop;
                if (small && _zoom < 1.2f) continue;
                if (s.Type == SettlementType.Hamlet && _zoom < 0.45f) continue;
                if (ShowFog && !_host.Explored(s.Pos)) continue;
                var p = ToScreen(s.Pos) - new Vector2(0, big ? s.Radius * _zoom * 0.55f + 10 : 14);
                string name = big ? s.Name.ToUpperInvariant() : s.Name;
                int fs = big ? 20 : s.Type == SettlementType.Village ? 16 : 13;
                var font = big ? UiStyle.CondBold : UiStyle.BodyBold;
                DrawString(font, p + new Vector2(-150 + 1, 1), name, HorizontalAlignment.Center, 300, fs, new Color(0, 0, 0, 0.85f));
                DrawString(font, p + new Vector2(-150, 0), name, HorizontalAlignment.Center, 300, fs, big ? UiStyle.Bright : UiStyle.Ink);
            }

        if (ShowPoints)
        {
            var pts = _host.Points.Concat(_host.Waypoints).ToList();
            if (_host.Bed is { } bed) pts.Add(new MapPoint { Name = "Schlafplatz", Pos = bed, Color = UiStyle.Ink });
            foreach (var m in pts)
            {
                var p = ToScreen(m.Pos);
                float r = m == Selected ? 9 : 7;
                DrawColoredPolygon(new[] { p + new Vector2(0, -r), p + new Vector2(r, 0), p + new Vector2(0, r), p + new Vector2(-r, 0) }, m.Color);
                DrawPolyline(new[] { p + new Vector2(0, -r), p + new Vector2(r, 0), p + new Vector2(0, r), p + new Vector2(-r, 0), p + new Vector2(0, -r) }, new Color(0, 0, 0, 0.8f), 1.5f);
                DrawString(UiStyle.BodyBold, p + new Vector2(r + 5, 5), m.Name, HorizontalAlignment.Left, -1, 13, new Color(0, 0, 0, 0.85f));
                DrawString(UiStyle.BodyBold, p + new Vector2(r + 4, 4), m.Name, HorizontalAlignment.Left, -1, 13, m.Color);
            }
        }

        // Spieler: Pfeil in Blickrichtung
        var pp = ToScreen(_host.PlayerPos);
        float ang = Mathf.DegToRad(_host.PlayerHeading);
        Vector2 Rot(Vector2 v) => new(v.X * MathF.Cos(ang) - v.Y * MathF.Sin(ang), v.X * MathF.Sin(ang) + v.Y * MathF.Cos(ang));
        var arrow = new[] { pp + Rot(new Vector2(0, -12)), pp + Rot(new Vector2(8, 9)), pp + Rot(new Vector2(0, 4)), pp + Rot(new Vector2(-8, 9)) };
        DrawColoredPolygon(arrow, UiStyle.Accent);
        DrawPolyline(arrow.Append(arrow[0]).ToArray(), UiStyle.Bright, 1.5f);
        DrawString(UiStyle.CondBold, pp + new Vector2(12, -8), "Du", HorizontalAlignment.Left, -1, 14, UiStyle.Bright);

        // Maßstab
        float m100 = 100f;
        while (m100 * _zoom < 70) m100 *= 2.5f;
        while (m100 * _zoom > 180) m100 /= 2f;
        var s0 = new Vector2(16, Size.Y - 18);
        DrawRect(new Rect2(s0 - new Vector2(4, 18), new Vector2(m100 * _zoom + 60, 26)), new Color(0, 0, 0, 0.5f));
        DrawLine(s0, s0 + new Vector2(m100 * _zoom, 0), UiStyle.Ink, 2);
        DrawLine(s0 - new Vector2(0, 5), s0, UiStyle.Ink, 2); DrawLine(s0 + new Vector2(m100 * _zoom, -5), s0 + new Vector2(m100 * _zoom, 0), UiStyle.Ink, 2);
        DrawString(UiStyle.BodyBold, s0 + new Vector2(m100 * _zoom + 6, 4), MapWindow.Dist(m100), HorizontalAlignment.Left, -1, 12, UiStyle.Ink);
        // Nordpfeil
        var nP = new Vector2(Size.X - 26, 30);
        DrawCircle(nP, 15, new Color(0, 0, 0, 0.5f));
        DrawColoredPolygon(new[] { nP + new Vector2(0, -11), nP + new Vector2(6, 4), nP + new Vector2(-6, 4) }, UiStyle.Accent);
        DrawString(UiStyle.CondBold, nP + new Vector2(-10, 14), "N", HorizontalAlignment.Center, 20, 11, UiStyle.Ink);
    }
}
