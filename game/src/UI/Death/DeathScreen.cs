using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI.Death;

/// <summary>Was der Todesbildschirm zeigt. Das Spiel füllt die Werte nach seinen Verlustregeln (Master 02 „Tod“).</summary>
public sealed class DeathInfo
{
    public string When = "";        // „Tag 14 · 22:41 Uhr“
    public string Cause = "";       // „Gebissen und zu Boden gerissen. Horde der Größe 80 bei der Kirche.“
    /// <summary>Zeilen links: Überlebt, Besiegt, Erfahrungsmalus, Nahrung, Rucksack, Auftragsgut … (Farbe optional).</summary>
    public List<(string name, string value, Color? color)> Facts = new();
    /// <summary>Sekunden, bevor „Wiederbeleben“ geht (Vorbild: kurze Sperre).</summary>
    public float Delay = 3f;
}

/// <summary>Ein Ort zum Aufwachen. Disabled mit Grund (z. B. „kein Schlafsack“, „nur im Koop“).</summary>
public sealed record RespawnOption(string Title, string Sub, Action Run, bool Enabled = true, string Why = "");

/// <summary>
/// Todesbildschirm nach Tafel 7b (Lord 6.12. 11:50): links groß „Du bist gestorben“ mit Zeitpunkt, Ursache und den Folgen,
/// rechts „Wo willst du aufwachen?“ mit Schlafsack, Nähe des Rucksacks, zufälligem Ort und Koop (später).
/// Maus, Tastatur (↑ ↓ Enter, Esc Hauptmenü) und Controller (A wählen, B Hauptmenü).
/// </summary>
public partial class DeathScreen : Control
{
    private readonly DeathInfo _d;
    private readonly List<RespawnOption> _opts;
    private readonly Action _toMenu;
    private readonly Control _win;
    private readonly List<Button> _btns = new();
    private int _sel;
    private float _wait;
    private Button _go;
    private Label _hint;

    public DeathScreen(DeathInfo d, List<RespawnOption> options, Action toMenu)
    {
        _d = d; _opts = options; _toMenu = toMenu;
        _wait = d.Delay;
        _sel = Math.Max(0, options.FindIndex(o => o.Enabled));
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        AddChild(new Vignette { MouseFilter = MouseFilterEnum.Ignore, AnchorRight = 1, AnchorBottom = 1 });
        _win = new Control { Size = new Vector2(1600, 900), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_win);
        Build();
        Resized += Fit;
    }

    public override void _Ready()
    {
        UiSound.Install(this);
        Fit(); Select(_sel);
        // EINBAU.md: tod, danach Effekte 2 s auf −12 dB ziehen (Stille), Musik aus; beim Schließen zurück
        UiSound.Play("tod");
        int fx = AudioServer.GetBusIndex(Audio.AudioBuses.Effekte), mu = AudioServer.GetBusIndex(Audio.AudioBuses.Musik);
        if (mu >= 0) { _musicWasMuted = AudioServer.IsBusMute(mu); AudioServer.SetBusMute(mu, true); }
        if (fx >= 0)
        {
            _fxDb = AudioServer.GetBusVolumeDb(fx);
            var tw = CreateTween();
            tw.TweenMethod(Callable.From<float>(v => AudioServer.SetBusVolumeDb(fx, v)), _fxDb, _fxDb - 12f, 2.0);
        }
    }

    private float _fxDb = float.NaN;
    private bool _musicWasMuted;

    public override void _ExitTree()
    {
        int fx = AudioServer.GetBusIndex(Audio.AudioBuses.Effekte), mu = AudioServer.GetBusIndex(Audio.AudioBuses.Musik);
        if (fx >= 0 && !float.IsNaN(_fxDb)) AudioServer.SetBusVolumeDb(fx, _fxDb);
        if (mu >= 0) AudioServer.SetBusMute(mu, _musicWasMuted);
    }

    private void Fit()
    {
        var vp = Size.X > 0 ? Size : GetViewportRect().Size;
        float s = Math.Min(vp.X / 1600f, vp.Y / 900f);
        _win.Scale = new Vector2(s, s);
        _win.Position = (vp - new Vector2(1600, 900) * s) / 2;
    }

    /// <summary>Dunkelroter Rand, Mitte leicht offen.</summary>
    private sealed partial class Vignette : Control
    {
        public override void _Draw()
        {
            var r = GetRect();
            DrawRect(new Rect2(Vector2.Zero, r.Size), new Color(0.07f, 0.015f, 0.01f, 0.82f));
            var c = r.Size / 2;
            for (int i = 0; i < 18; i++)
            {
                float t = i / 18f;
                DrawCircle(c + new Vector2(0, -r.Size.Y * 0.05f), r.Size.Length() * 0.42f * (1 - t), new Color(0.22f, 0.03f, 0.02f, 0.035f));
            }
        }
    }

    private void Build()
    {
        var left = new VBoxContainer { Position = new Vector2(120, 150), Size = new Vector2(640, 600) };
        left.AddThemeConstantOverride("separation", 6);
        _win.AddChild(left);
        left.AddChild(UiStyle.Head(_d.When, 19, new Color("d06a5a")));
        var t = UiStyle.Text("DU BIST\nGESTORBEN", 84, UiStyle.Ink, UiStyle.CondBold);
        t.AddThemeConstantOverride("line_spacing", -18);
        left.AddChild(t);
        var cause = UiStyle.Text(_d.Cause, 18, new Color("d8cfbd"));
        cause.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        cause.CustomMinimumSize = new Vector2(620, 0);
        left.AddChild(cause);
        left.AddChild(UiStyle.Gap(0, 18));
        var g = new GridContainer { Columns = 2 };
        g.AddThemeConstantOverride("h_separation", 26); g.AddThemeConstantOverride("v_separation", 0);
        foreach (var (n, v, c) in _d.Facts)
        {
            var cell = new VBoxContainer { CustomMinimumSize = new Vector2(298, 0) };
            cell.AddThemeConstantOverride("separation", 0);
            var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 36) };
            var nl = UiStyle.Text(n, 15, new Color("b8a8a0")); nl.SizeFlagsHorizontal = SizeFlags.ExpandFill; nl.VerticalAlignment = VerticalAlignment.Center;
            var vl = UiStyle.Text(v, 15, c ?? UiStyle.Ink, UiStyle.BodyBold); vl.VerticalAlignment = VerticalAlignment.Center;
            row.AddChild(nl); row.AddChild(vl);
            cell.AddChild(row);
            cell.AddChild(new ColorRect { Color = new Color("4a2a24"), CustomMinimumSize = new Vector2(0, 1) });
            g.AddChild(cell);
        }
        left.AddChild(g);

        var right = new VBoxContainer { Position = new Vector2(900, 220), Size = new Vector2(560, 500) };
        right.AddThemeConstantOverride("separation", 6);
        _win.AddChild(right);
        right.AddChild(UiStyle.Head("Wo willst du aufwachen?", 17, UiStyle.Dim));
        right.AddChild(UiStyle.Gap(0, 4));
        for (int k = 0; k < _opts.Count; k++)
        {
            var o = _opts[k];
            var b = new Button { CustomMinimumSize = new Vector2(560, 72), FocusMode = FocusModeEnum.All, Disabled = !o.Enabled, TooltipText = o.Enabled ? "" : o.Why };
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            row.OffsetLeft = 16; row.OffsetRight = -16;
            row.AddThemeConstantOverride("separation", 14);
            b.AddChild(row);
            row.AddChild(new TextureRect { Texture = UiStyle.Icon(k == 0 ? "schlafsack" : k == 1 ? "rucksack" : k == 2 ? "pfeil" : "gruppe"), CustomMinimumSize = new Vector2(28, 28), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore, Modulate = o.Enabled ? UiStyle.Ink : UiStyle.Faint });
            var tv = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
            tv.AddThemeConstantOverride("separation", 0);
            tv.AddChild(UiStyle.Text(o.Title, 19, o.Enabled ? UiStyle.Ink : UiStyle.Faint, UiStyle.BodyBold));
            tv.AddChild(UiStyle.Text(o.Sub, 14, UiStyle.Faint));
            row.AddChild(tv);
            if (!o.Enabled && o.Why.Length > 0) { var w = UiStyle.Text(o.Why, 12, UiStyle.Faint); w.VerticalAlignment = VerticalAlignment.Center; row.AddChild(w); }
            int kk = k;
            b.Pressed += () => { Select(kk); };
            b.FocusEntered += () => Select(kk);
            _btns.Add(b);
            right.AddChild(b);
        }
        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 8);
        _go = UiWindow.KeyBtn("Wiederbeleben", "↵", true, 240, 46);
        _go.Pressed += Go;
        var menu = UiWindow.KeyBtn("Hauptmenü", "Esc", false, 180, 46);
        menu.Pressed += () => _toMenu?.Invoke();
        bar.AddChild(_go); bar.AddChild(menu);
        right.AddChild(UiStyle.Gap(0, 8));
        right.AddChild(bar);
        _hint = UiStyle.Text("", 13, UiStyle.Faint);
        right.AddChild(_hint);
        var foot = UiStyle.Text("Controller: A wählen und wiederbeleben · B Hauptmenü", 13, new Color("8a7068"));
        foot.Position = new Vector2(120, 840);
        _win.AddChild(foot);
    }

    private void Select(int k)
    {
        if (k < 0 || k >= _opts.Count || !_opts[k].Enabled) return;
        _sel = k;
        for (int i = 0; i < _btns.Count; i++)
        {
            bool s = i == _sel, en = _opts[i].Enabled;
            var bg = s ? UiStyle.AccentDark : new Color(0.125f, 0.165f, 0.192f, en ? 0.9f : 0.5f);
            _btns[i].AddThemeStyleboxOverride("normal", UiStyle.Box(bg, s ? UiStyle.Accent : UiStyle.PanelBorder, 1, 2, 0));
            _btns[i].AddThemeStyleboxOverride("hover", UiStyle.Box(bg.Lightened(0.06f), UiStyle.Accent, 1, 2, 0));
            _btns[i].AddThemeStyleboxOverride("pressed", UiStyle.Box(UiStyle.AccentDark, UiStyle.Accent, 1, 2, 0));
            _btns[i].AddThemeStyleboxOverride("focus", UiStyle.Box(new Color(0, 0, 0, 0), UiStyle.Accent, 2, 2, 0));
            _btns[i].AddThemeStyleboxOverride("disabled", UiStyle.Box(bg, UiStyle.Line, 1, 2, 0));
        }
    }

    private void Go()
    {
        if (_wait > 0 || _sel < 0 || _sel >= _opts.Count || !_opts[_sel].Enabled) return;
        _opts[_sel].Run?.Invoke();
    }

    public override void _Process(double delta)
    {
        _wait = Math.Max(0, _wait - (float)delta);
        _go.Disabled = _wait > 0;
        _hint.Text = (_wait > 0 ? $"Wiederbeleben in {Math.Ceiling(_wait):0} s · " : "") + "Rucksackmarker erscheint auf Karte und Kompass";
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey k && k.Pressed && !k.Echo)
        {
            if (k.Keycode == Key.Escape) _toMenu?.Invoke();
            else if (k.Keycode is Key.Enter or Key.KpEnter or Key.Space) Go();
            else if (k.Keycode is Key.Up or Key.W) Move(-1);
            else if (k.Keycode is Key.Down or Key.S) Move(1);
            else return;
            GetViewport().SetInputAsHandled();
        }
        else if (e is InputEventJoypadButton jb && jb.Pressed)
        {
            if (jb.ButtonIndex == JoyButton.A) Go();
            else if (jb.ButtonIndex == JoyButton.B) _toMenu?.Invoke();
            else if (jb.ButtonIndex == JoyButton.DpadUp) Move(-1);
            else if (jb.ButtonIndex == JoyButton.DpadDown) Move(1);
            else return;
            GetViewport().SetInputAsHandled();
        }
    }

    private void Move(int d)
    {
        for (int i = 1; i <= _opts.Count; i++)
        {
            int k = ((_sel + d * i) % _opts.Count + _opts.Count) % _opts.Count;
            if (_opts[k].Enabled) { Select(k); return; }
        }
    }
}
