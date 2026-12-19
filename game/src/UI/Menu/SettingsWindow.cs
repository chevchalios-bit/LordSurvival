using System.Linq;
using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI.Menu;

/// <summary>
/// Einstellungen nach Tafel 5d: Reiter links, Optionen in Gruppen (Mitte), Erklärung der gewählten Zeile rechts,
/// unten Standard / Übernehmen. Bereiche „Anzeige“ und „Später · Bildverbesserung“ nach Master v18 10e:
/// grau = vorgesehen, noch ohne Wirkung. Tastenbelegung frei änderbar.
/// </summary>
public partial class SettingsWindow : DesignScreen
{
    private readonly GameSettings _s = GameSettings.Current.Clone();
    private readonly List<Button> _tabs = new();
    private VBoxContainer _body;
    private Label _infoHead, _infoText, _infoState;
    private int _tab;
    /// <summary>Reiter öffnen (0 Grafik … 5 Spiel).</summary>
    public void ShowTab(int k) { _tab = k; Rebuild(); }
    private string _waitAction;
    private Button _waitBtn;

    private static readonly string[] TabNames = { "Grafik und Effekte", "Ton", "Steuerung", "Controller", "Oberfläche", "Spiel", "Konto und Koop" };

    public SettingsWindow(IMenuHost host) : base(host, new Color(0.025f, 0.035f, 0.042f, 0.93f))
    {
        var head = Place(Root, UiStyle.PanelBox(10), 24, 16, 1552, 56);
        var hr = new HBoxContainer(); head.AddChild(hr);
        var t = UiStyle.Head("Einstellungen", 26); t.SizeFlagsHorizontal = SizeFlags.ExpandFill; t.VerticalAlignment = VerticalAlignment.Center; hr.AddChild(t);
        var hint = UiStyle.Text("Esc zurück ohne Übernehmen", 14, UiStyle.Faint); hint.VerticalAlignment = VerticalAlignment.Center; hr.AddChild(hint);

        var tabs = Place(Root, UiStyle.PanelBox(10), 24, 84, 260, 792);
        var tv = new VBoxContainer(); tv.AddThemeConstantOverride("separation", 4); tabs.AddChild(tv);
        for (int k = 0; k < TabNames.Length; k++)
        {
            int kk = k;
            var b = new Button { Text = TabNames[k], Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(0, 50), FocusMode = FocusModeEnum.All, Disabled = k == 6 };
            b.AddThemeFontOverride("font", UiStyle.CondBold); b.AddThemeFontSizeOverride("font_size", 19);
            b.TooltipText = k == 6 ? "Kommt mit dem Mehrspieler" : "";
            b.Pressed += () => { _tab = kk; Rebuild(); };
            tv.AddChild(b); _tabs.Add(b);
        }

        var mid = Place(Root, UiStyle.PanelBox(0), 296, 84, 830, 792);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        mid.AddChild(scroll);
        var m = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        m.AddThemeConstantOverride("margin_left", 18); m.AddThemeConstantOverride("margin_right", 18); m.AddThemeConstantOverride("margin_top", 10); m.AddThemeConstantOverride("margin_bottom", 14);
        scroll.AddChild(m);
        _body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _body.AddThemeConstantOverride("separation", 0);
        m.AddChild(_body);

        var right = Place(Root, UiStyle.PanelBox(14), 1138, 84, 438, 792);
        var rv = new VBoxContainer(); rv.AddThemeConstantOverride("separation", 10); right.AddChild(rv);
        _infoHead = UiStyle.Head("", 20, UiStyle.Gold); rv.AddChild(_infoHead);
        _infoText = UiStyle.Text("", 15, UiStyle.Ink); _infoText.AutowrapMode = TextServer.AutowrapMode.WordSmart; _infoText.CustomMinimumSize = new Vector2(400, 0); rv.AddChild(_infoText);
        _infoState = UiStyle.Text("", 14, UiStyle.Dim); _infoState.AutowrapMode = TextServer.AutowrapMode.WordSmart; _infoState.CustomMinimumSize = new Vector2(400, 0); rv.AddChild(_infoState);
        rv.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        var bottom = new GridContainer { Columns = 2 }; bottom.AddThemeConstantOverride("h_separation", 8);
        var std = UiStyle.Btn("Standard", false, 16, true); std.CustomMinimumSize = new Vector2(200, 46);
        std.Pressed += () => { var d = new GameSettings(); CopyInto(d); Rebuild(); };
        var ok = UiStyle.Btn("Übernehmen", true, 16, true); ok.CustomMinimumSize = new Vector2(200, 46);
        ok.Pressed += ApplyAndBack;
        bottom.AddChild(std); bottom.AddChild(ok);
        rv.AddChild(bottom);
        Rebuild();
    }

    private void CopyInto(GameSettings d)
    {
        foreach (var f in typeof(GameSettings).GetFields())
            if (!f.IsStatic && !f.IsLiteral) f.SetValue(_s, f.GetValue(d));
        _s.Bindings = new Dictionary<string, Key>();
    }

    private void ApplyAndBack()
    {
        _s.Save();
        _s.Apply();
        Host.ApplySettings(_s);
        Back?.Invoke();
    }

    // ───────────── Zeilen ─────────────

    private void Info(string name, string text, bool later, bool game)
    {
        _infoHead.Text = name.ToUpperInvariant();
        _infoText.Text = text;
        _infoState.Text = later ? "Vorgesehen im Masterdokument (10e), noch ohne Wirkung." : game ? "Wirkt nach „Übernehmen“ im laufenden Spiel." : "Wirkt nach „Übernehmen“ sofort.";
        _infoState.AddThemeColorOverride("font_color", later ? UiStyle.Faint : UiStyle.Good);
    }

    private void Group(string title)
    {
        _body.AddChild(UiStyle.Gap(0, 8));
        _body.AddChild(UiStyle.Head(title, 15, UiStyle.Gold));
        _body.AddChild(UiStyle.Gap(0, 2));
    }

    private Control Row(string name, string desc, bool later, bool game)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 32), MouseFilter = MouseFilterEnum.Pass };
        row.AddThemeConstantOverride("separation", 4);
        row.Modulate = later ? new Color(1, 1, 1, 0.5f) : Colors.White;
        var l = UiStyle.Text(name, 15); l.SizeFlagsHorizontal = SizeFlags.ExpandFill; l.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(l);
        row.MouseEntered += () => Info(name, desc, later, game);
        _body.AddChild(row);
        _body.AddChild(new ColorRect { Color = UiStyle.Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore });
        return row;
    }

    private void Seg(string name, string desc, string[] opts, int sel, Action<int> set, bool later = false, bool game = true)
    {
        var row = Row(name, desc, later, game);
        var buttons = new List<Button>();
        for (int k = 0; k < opts.Length; k++)
        {
            int kk = k;
            var b = new Button { Text = opts[k], CustomMinimumSize = new Vector2(0, 26), FocusMode = FocusModeEnum.All, Disabled = later };
            b.AddThemeFontOverride("font", UiStyle.Body); b.AddThemeFontSizeOverride("font_size", 14);
            b.FocusEntered += () => Info(name, desc, later, game);
            b.MouseEntered += () => Info(name, desc, later, game);
            b.Pressed += () => { set(kk); for (int i = 0; i < buttons.Count; i++) Style(buttons[i], i == kk); };
            buttons.Add(b);
            row.AddChild(b);
        }
        for (int i = 0; i < buttons.Count; i++) Style(buttons[i], i == sel);
    }

    private static void Style(Button b, bool on)
    {
        b.AddThemeStyleboxOverride("normal", UiStyle.Box(on ? UiStyle.AccentDark : UiStyle.SlotBg, on ? UiStyle.Accent : UiStyle.PanelBorder, 1, 2, 6));
        b.AddThemeStyleboxOverride("hover", UiStyle.Box((on ? UiStyle.AccentDark : UiStyle.SlotBg).Lightened(0.1f), UiStyle.Accent, 1, 2, 6));
        b.AddThemeStyleboxOverride("pressed", UiStyle.Box(UiStyle.AccentDark, UiStyle.Accent, 1, 2, 6));
        b.AddThemeStyleboxOverride("focus", UiStyle.Box(new Color(0, 0, 0, 0), UiStyle.Bright, 2, 2, 6));
        b.AddThemeStyleboxOverride("disabled", UiStyle.Box(on ? UiStyle.AccentDark : UiStyle.SlotBg, on ? UiStyle.Accent : UiStyle.PanelBorder, 1, 2, 6));
        b.AddThemeColorOverride("font_color", on ? UiStyle.Bright : UiStyle.Dim);
        b.AddThemeColorOverride("font_disabled_color", on ? UiStyle.Bright : UiStyle.Dim);
    }

    private void Slider(string name, string desc, float min, float max, float step, float value, Action<float> set, Func<float, string> fmt, bool game = true)
    {
        var row = Row(name, desc, false, game);
        var sl = new HSlider { MinValue = min, MaxValue = max, Step = step, Value = value, CustomMinimumSize = new Vector2(300, 24), SizeFlagsVertical = SizeFlags.ShrinkCenter, FocusMode = FocusModeEnum.All };
        var v = UiStyle.Text(fmt(value), 15, UiStyle.Gold, UiStyle.BodyBold); v.CustomMinimumSize = new Vector2(64, 0); v.HorizontalAlignment = HorizontalAlignment.Right; v.VerticalAlignment = VerticalAlignment.Center;
        sl.ValueChanged += x => { set((float)x); v.Text = fmt((float)x); };
        sl.FocusEntered += () => Info(name, desc, false, game);
        sl.MouseEntered += () => Info(name, desc, false, game);
        // Grenzen links und rechts am Regler (Bild-QS P2 8.12.: Spanne muss ablesbar sein)
        var lo = UiStyle.Text(fmt(min), 12, UiStyle.Dim); lo.VerticalAlignment = VerticalAlignment.Center; lo.HorizontalAlignment = HorizontalAlignment.Right; lo.CustomMinimumSize = new Vector2(36, 0);
        var hi = UiStyle.Text(fmt(max), 12, UiStyle.Dim); hi.VerticalAlignment = VerticalAlignment.Center; hi.CustomMinimumSize = new Vector2(36, 0);
        row.AddChild(lo); row.AddChild(sl); row.AddChild(hi); row.AddChild(v);
    }

    private static readonly string[] OnOff = { "an", "aus" };

    /// <summary>Spielregeln aus game/data/spieleinstellungen.json (R-E1), nur die eingebauten, nach Kategorie. Werte gehen in GameRules und nach „Übernehmen“ in user://spieleinstellungen.json.</summary>
    private void SpielRegeln()
    {
        string cat = null;
        foreach (var d in LordSurvival.Core.GameRules.D.Settings.Where(x => x.Wired && x.Key != "hordenzombies_je_spieler"))
        {
            if (d.Category != cat) { cat = d.Category; Group("Spielregeln · " + cat); }
            var def = d; string key = d.Key; string tip = $"{d.Name}. Vorbild und Wirkung siehe Spielregeln (R-E1).";
            float cur = LordSurvival.Core.GameRules.Get(key);
            if (d.Type == "schalter") Seg(d.Name, tip, OnOff, cur > 0.5f ? 0 : 1, k => LordSurvival.Core.GameRules.Set(key, k == 0 ? 1 : 0));
            else if (d.Type == "auswahl") Seg(d.Name, tip, d.Options, (int)cur, k => LordSurvival.Core.GameRules.Set(key, k));
            else if (d.Range is { Length: 2 })
            {
                string unit = d.Type == "prozent" ? " %" : string.IsNullOrEmpty(d.Unit) ? "" : " " + d.Unit.Split(' ')[0];
                float step = d.Range[1] - d.Range[0] > 100 ? 5f : 1f;
                Slider(d.Name, tip, d.Range[0], d.Range[1], step, cur, v => LordSurvival.Core.GameRules.Set(key, v), v => $"{v:0}{unit}");
            }
        }
    }

    private void Rebuild()
    {
        foreach (var c in _body.GetChildren()) { _body.RemoveChild(c); c.QueueFree(); }
        for (int k = 0; k < _tabs.Count; k++)
        {
            var on = k == _tab;
            var sb = UiStyle.Box(on ? UiStyle.AccentDark : new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 0, 0, 14);
            sb.BorderWidthLeft = 4; sb.BorderColor = on ? UiStyle.Accent : new Color(0, 0, 0, 0);
            _tabs[k].AddThemeStyleboxOverride("normal", sb);
            _tabs[k].AddThemeStyleboxOverride("hover", UiStyle.Box(UiStyle.AccentDark.Lightened(0.05f), UiStyle.Accent, 0, 0, 14));
            _tabs[k].AddThemeStyleboxOverride("focus", UiStyle.Box(new Color(0, 0, 0, 0), UiStyle.Bright, 1, 0, 14));
            _tabs[k].AddThemeStyleboxOverride("disabled", UiStyle.Box(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 0, 0, 14));
            _tabs[k].AddThemeColorOverride("font_color", on ? UiStyle.Bright : UiStyle.Dim);
        }
        var s = _s;
        switch (_tab)
        {
            case 0:
                Group("Bild");
                Seg("Qualität", "Gesamtvoreinstellung für Schatten, Sichtweite, Gras und Effekte. „Hoch“ ist die Referenz für die Messung (143 echte FPS bei 1440p).",
                    new[] { "Niedrig", "Mittel", "Hoch (Referenz)" }, 2 - s.Quality, k => s.Quality = 2 - k);
                Seg("Sichtfeld", "Blickwinkel der Kamera in Grad.", new[] { "70°", "80°", "90°", "100°" }, Math.Clamp((s.Fov - 70) / 10, 0, 3), k => s.Fov = 70 + k * 10);
                Seg("Zombie-Schatten", "Wie viele der nächsten Zombies einen Schatten werfen. Jeder Schatten kostet Grafikleistung, in der Hordennacht deutlich.",
                    new[] { "aus", "12", "24", "50", "alle" }, Math.Clamp(s.ZombieShadows, 0, 4), k => s.ZombieShadows = k);
                Seg("Leichen- und Trümmerphysik", "Wie viele der nächsten Gefallenen und Bruchstücke echt fallen, rutschen und abprallen (Leichen/Brocken: niedrig 8/8, mittel 16/16, hoch 32/24). Ruhende Körper kosten nichts. Gilt ab dem nächsten Laden der Welt. Standard „niedrig“, bis die Messung am Referenz-PC vorliegt.",
                    new[] { "aus", "niedrig", "mittel", "hoch" }, Math.Clamp(s.Koerperphysik, 0, 3), k => s.Koerperphysik = k);
                Group("Licht und Atmosphäre");
                Seg("Farbabstimmung", "„Natürlich“: filmische Tonkurve, gedeckte Farben, warmes Sonnenlicht und kühle Schatten. „Neutral“ ist die alte Abstimmung. Kostet fast nichts.",
                    new[] { "neutral", "natürlich" }, Math.Clamp(s.Farbabstimmung, 0, 1), k => s.Farbabstimmung = k);
                Seg("Wolken", "„Geschichtet“ zeigt zusätzlich hohe Schleierwolken und von der tiefen Sonne angestrahlte Wolken.",
                    new[] { "einfach", "geschichtet" }, Math.Clamp(s.Wolken, 0, 1), k => s.Wolken = k);
                Seg("Nebelschwaden", "Ziehende Nebelbänke und Dunst über Tälern und Wald. Nah bleibt die Sicht frei. Braucht Volumennebel.",
                    new[] { "aus", "niedrig", "hoch" }, Math.Clamp(s.Schwaden, 0, 2), k => s.Schwaden = k);
                Group("Anzeige · grau = später (Master 10e)");
                Seg("Anzeigemodus", "Exklusives Vollbild, randloses Fenster oder Fenster.", new[] { "Exklusives Vollbild", "Randlos", "Fenster" }, 1, _ => { }, true);
                Seg("Auflösung", "Fenstergröße im Fenstermodus.", new[] { "1920 × 1080", "2560 × 1440", "3840 × 2160" }, s.Resolution, k => s.Resolution = k, false, false);
                Seg("Bildwiederholrate", "Hz des Monitors.", new[] { "60 Hz", "144 Hz", "165 Hz", "240 Hz" }, 1, _ => { }, true);
                Seg("VSync", "Bildsynchronisation.", new[] { "aus", "an", "adaptiv", "Mailbox" }, 0, _ => { }, true);
                Seg("Bildrate begrenzen", "Obergrenze der Bilder je Sekunde. Mit G-Sync knapp unter der Monitorfrequenz (z. B. 141 bei 144 Hz).",
                    new[] { "aus", "60", "120", "141", "144", "165" }, s.FpsCap, k => s.FpsCap = k, false, false);
                Seg("G-Sync / VRR / FreeSync", "Variable Bildwiederholrate.", OnOff, 0, _ => { }, true);
                Seg("Niedrige Latenz (NVIDIA Reflex)", "Über Streamline.", new[] { "aus", "an", "an + Boost" }, 1, _ => { }, true);
                Seg("HDR", "Mit Helligkeitsabgleich.", new[] { "aus", "an" }, 0, _ => { }, true);
                Group("Effekte");
                Seg("Gore", "Blut, Wunden und Zerteilung (Kapitel 10f). „Aus“ zeigt keine Zerteilung und kein Blut.", new[] { "voll", "reduziert", "aus" }, s.Gore, k => s.Gore = k);
                Seg("Effektqualität", "Partikel, Abziehbilder, Rauch. Wird es knapp, sinken zuerst ferne Effekte, nie die Treffer direkt vor dir.", new[] { "niedrig", "mittel", "hoch", "ultra" }, s.Effects, k => s.Effects = k);
                Seg("Blut auf dem Bildschirm", "Rote Ränder bei Treffern.", OnOff, s.ScreenBlood ? 0 : 1, k => s.ScreenBlood = k == 0);
                Seg("Kamerawackeln", "Bei Treffern, Stürzen und Explosionen.", new[] { "voll", "schwach", "aus" }, s.CameraShake, k => s.CameraShake = k);
                Group("Später · Bildverbesserung (Master 10e)");
                Seg("Hochskalierung", "FSR 2 oder DLSS (bis DLSS 5). Die 143 echten FPS gelten ohne.", new[] { "aus", "FSR 2", "DLSS (bis DLSS 5)" }, 0, _ => { }, true);
                Seg("Render-Skalierung", "Interne Auflösung.", new[] { "67 %", "77 %", "100 %" }, 2, _ => { }, true);
                Seg("Kantenglättung", "Glättung der Kanten.", new[] { "aus", "FXAA", "TAA", "MSAA 4×" }, 2, _ => { }, true);
                Seg("Frame Generation (Extra)", "Zählt nicht zu den echten FPS.", OnOff, 1, _ => { }, true);
                break;
            case 1:
                Group("Lautstärke");
                Slider("Gesamt", "Lautstärke aller Klänge.", 0, 100, 5, s.VolMaster, v => s.VolMaster = (int)v, v => $"{v:0} %", false);
                Slider("Effekte", "Schritte, Treffer, Umgebung.", 0, 100, 5, s.VolEffects, v => s.VolEffects = (int)v, v => $"{v:0} %");
                Slider("Musik", "Musik in Menü und Spiel.", 0, 100, 5, s.VolMusic, v => s.VolMusic = (int)v, v => $"{v:0} %");
                Slider("Stimmen", "Händler, Funk, Zombies.", 0, 100, 5, s.VolVoices, v => s.VolVoices = (int)v, v => $"{v:0} %");
                Group("Hören");
                Seg("Oberflächenklänge", "Klänge in Rucksack, Fenstern und Menüs (Klicken, Ablegen, Öffnen).", OnOff, s.UiSounds ? 0 : 1, k => s.UiSounds = k == 0);
                Seg("Untertitel für Geräusche", "Zeigt wichtige Geräusche als Text („Viele Schritte aus Nordost“).", OnOff, s.Subtitles ? 0 : 1, k => s.Subtitles = k == 0);
                break;
            case 2:
                Group("Maus");
                Slider("Mausempfindlichkeit", "Drehgeschwindigkeit der Kamera.", 0.25f, 3f, 0.05f, s.MouseSens, v => s.MouseSens = v, v => UiStyle.Num(v, "0.00") + "×");
                Seg("Maus invertieren", "Hoch und runter tauschen.", new[] { "nein", "ja" }, s.InvertY ? 1 : 0, k => s.InvertY = k == 1);
                Group("Tastenbelegung");
                foreach (var (action, label) in GameSettings.Actions)
                {
                    var row = Row(label, "Klicken, dann die neue Taste drücken. Esc bricht ab.", false, false);
                    string cur = s.Bindings.TryGetValue(action, out var key) ? OS.GetKeycodeString(key) : GameSettings.KeyName(action);
                    var b = UiStyle.Btn(cur, false, 14); b.CustomMinimumSize = new Vector2(180, 26);
                    string a = action;
                    b.Pressed += () => { _waitAction = a; _waitBtn = b; b.Text = "Taste drücken …"; };
                    row.AddChild(b);
                }
                break;
            case 3:
                Group("Controller");
                Slider("Empfindlichkeit", "Drehgeschwindigkeit mit dem rechten Stick.", 0.25f, 3f, 0.05f, s.PadSens, v => s.PadSens = v, v => UiStyle.Num(v, "0.00") + "×");
                Seg("Vibration", "Rütteln bei Treffern.", OnOff, s.Vibration ? 0 : 1, k => s.Vibration = k == 0);
                Group("Belegung");
                foreach (var (b, a) in new[] { ("A", "Springen / Bestätigen"), ("B", "Ducken / Zurück"), ("X", "Benutzen"), ("Y", "Rucksack"), ("RT", "Schlagen"), ("LT", "Zielen"), ("Steuerkreuz", "Gürtel wählen"), ("Start", "Menü") })
                {
                    var row = Row(b, "Belegung nach Master v18 Kap. 12: jedes Fenster ist mit dem Controller bedienbar.", false, true);
                    row.AddChild(UiStyle.Text(a, 15, UiStyle.Dim));
                }
                break;
            case 4:
                Group("Oberfläche");
                Seg("Textgröße", "Größe aller Schriften in Fenstern und HUD (Kapitel 12: skalierbarer Text).", new[] { "90 %", "100 %", "125 %", "150 %" }, s.TextSize, k => s.TextSize = k);
                Seg("Leistungsanzeige (F3)", "FPS, Bildzeit und Zombiezahl oben rechts.", OnOff, s.PerfOverlay ? 0 : 1, k => s.PerfOverlay = k == 0);
                Seg("Oberflächenklänge", "Klänge in Rucksack, Fenstern und Menüs (Klicken, Ablegen, Öffnen).", OnOff, s.UiSounds ? 0 : 1, k => s.UiSounds = k == 0);
                Seg("Untertitel für Geräusche", "Wie unter Ton.", OnOff, s.Subtitles ? 0 : 1, k => s.Subtitles = k == 0);
                break;
            case 5:
                Group("Spiel");
                Seg("Sprache", "Weitere Sprachen später.", new[] { "Deutsch" }, 0, _ => { }, false, false);
                {
                    var hs = LordSurvival.Actors.BloodMoon.EnemyCountSteps;
                    Slider("Hordenzombies je Spieler", "Höchstens so viele Blutmond-Zombies gleichzeitig je Spieler. Die Gruppenstufe kann weniger schicken, insgesamt sind es höchstens 150 (Leistungsgrenze).", 0, hs.Length - 1, 1, Math.Clamp(s.HordePerPlayer, 0, hs.Length - 1), v => s.HordePerPlayer = (int)v, v => hs[Math.Clamp((int)v, 0, hs.Length - 1)].ToString());
                }
                Seg("Autosicherung", "Fest nach Kapitel 13a: alle 5 Minuten, 10 Generationen.", new[] { "alle 5 min" }, 0, _ => { }, false, false);
                SpielRegeln();
                break;
        }
        Info(TabNames[_tab], "Zeile mit der Maus oder dem Controller wählen, um mehr zu erfahren.", false, false);
        _infoState.Text = "";
    }

    public override void _Input(InputEvent e)
    {
        if (_waitAction != null && e is InputEventKey k && k.Pressed && !k.Echo)
        {
            if (k.Keycode != Key.Escape)
            {
                var key = k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode;
                _s.Bindings[_waitAction] = key;
                _waitBtn.Text = OS.GetKeycodeString(key);
            }
            else _waitBtn.Text = _s.Bindings.TryGetValue(_waitAction, out var old) ? OS.GetKeycodeString(old) : GameSettings.KeyName(_waitAction);
            _waitAction = null; _waitBtn = null;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e.IsActionPressed("ui_cancel")) { Back?.Invoke(); GetViewport().SetInputAsHandled(); }
    }
}
