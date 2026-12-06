using System;
using Godot;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI.Menu;

/// <summary>
/// „Neues Spiel“ nach Tafel 5c: links Vorlagen, Mitte Gruppen mit ‹ Wert ›, rechts Vorschau und Start.
/// Einstellbar ist, was das Spiel heute kann (Name, Seed, Zombiedichte, Pflichttest). Die übrigen Regler aus dem Entwurf
/// sind sichtbar, aber als „später“ gesperrt, damit niemand eine Wirkung erwartet, die es noch nicht gibt.
/// </summary>
public partial class NewGameWindow : DesignScreen
{
    private readonly NewGameOptions _o = new();
    private int _preset;
    private int _density;
    private LineEdit _seed, _name;
    private Label _pSeed, _pDensity, _pMode;
    private VBoxContainer _presets;
    private Button _start;
    private Action<int> _setDensity;

    private static readonly string[] Densities = { "100 %", "50 %", "25 %" };
    private static readonly (string name, string sub)[] Presets =
    {
        ("Standard", "Wie im Masterdokument vorgesehen"), ("Entspannt", "Halbe Zombiedichte"),
        ("Pflichttest", "600 Zombies in der Innenstadt, fester Seed"), ("Eigene", "Alles selbst einstellen"),
    };

    public NewGameWindow(IMenuHost host) : base(host, new Color(0.03f, 0.03f, 0.025f, 0.93f))
    {
        var head = Place(Root, new HBoxContainer(), 40, 24, 1520, 50);
        var t = UiStyle.Head("Neues Spiel", 34); t.SizeFlagsHorizontal = SizeFlags.ExpandFill; head.AddChild(t);
        head.AddChild(UiStyle.Text("Esc zurück", 14, UiStyle.Faint));

        // Vorlagen
        var lp = Place(Root, UiStyle.PanelBox(12), 40, 90, 300, 740);
        _presets = new VBoxContainer(); _presets.AddThemeConstantOverride("separation", 6); lp.AddChild(_presets);
        _presets.AddChild(UiStyle.Head("Vorlagen", 16, UiStyle.Dim));
        for (int k = 0; k < Presets.Length; k++)
        {
            int kk = k;
            var b = new Button { CustomMinimumSize = new Vector2(0, 60), FocusMode = FocusModeEnum.All };
            var v = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(12, 8) }; v.AddThemeConstantOverride("separation", -2);
            v.AddChild(UiStyle.Text(Presets[k].name, 18, UiStyle.Ink, UiStyle.CondBold));
            v.AddChild(UiStyle.Text(Presets[k].sub, 13, UiStyle.Dim));
            b.AddChild(v);
            b.Pressed += () => SetPreset(kk);
            _presets.AddChild(b);
        }

        // Gruppen
        var grid = Place(Root, new GridContainer { Columns = 2 }, 356, 90, 808, 740);
        grid.AddThemeConstantOverride("h_separation", 12); grid.AddThemeConstantOverride("v_separation", 12);
        var welt = Group(grid, "Welt");
        _name = Field(welt, "Name", "Meine Welt");
        _name.TextChanged += s => _o.Name = s;
        var seedRow = new HBoxContainer(); seedRow.AddThemeConstantOverride("separation", 6);
        _seed = Field(seedRow, "Seed", "LORD-16");
        var rnd = UiStyle.Btn("Zufall", false, 13); rnd.Pressed += () => { _seed.Text = RandomSeed(); OnSeed(_seed.Text); };
        seedRow.AddChild(rnd);
        welt.AddChild(seedRow);
        _seed.TextChanged += OnSeed;
        welt.AddChild(Cycler("Spielprofil", new[] { "Undead Legacy" }, 0, null, false, "Mechanik nach Undead Legacy (Master v18)"));
        welt.AddChild(Cycler("Weltgröße", new[] { "3 × 3 km" }, 0, null, false, "Testgröße; 8–10 km folgen (Board M2-24)"));
        welt.AddChild(Cycler("Startort", new[] { "Einzelhof" }, 0, null, true));

        var z = Group(grid, "Zombies und Horden");
        z.AddChild(Cycler("Zombiedichte", Densities, 0, k => { _density = k; MarkCustom(); Refresh(); }, false, null, set => _setDensity = set));
        z.AddChild(Cycler("Tempo am Tag", new[] { "gehen" }, 0, null, true));
        z.AddChild(Cycler("Tempo bei Nacht", new[] { "rennen" }, 0, null, true));
        z.AddChild(Cycler("Wanderhorden", new[] { "alle 6–24 h" }, 0, null, true));
        z.AddChild(Cycler("Blutmond", new[] { "alle 7 Tage ± 1" }, 0, null, true));

        var s = Group(grid, "Überleben");
        s.AddChild(Cycler("Schwierigkeit", new[] { "Überlebender" }, 0, null, true));
        s.AddChild(Cycler("Tageslänge", new[] { "60 min" }, 0, null, true));
        s.AddChild(Cycler("Beute", new[] { "100 %" }, 0, null, true));
        s.AddChild(Cycler("Tod", new[] { "Rucksack bleibt liegen" }, 0, null, false, "So ist es im Spiel umgesetzt (Kapitel 02)"));

        var sv = Group(grid, "Speichern");
        sv.AddChild(Cycler("Autosicherung", new[] { "alle 5 min" }, 0, null, false, "Fest nach Kapitel 13a"));
        sv.AddChild(Cycler("Sicherungen", new[] { "10 Generationen" }, 0, null, false, "Fest nach Kapitel 13a"));
        sv.AddChild(Cycler("Mehrspieler", new[] { "nur ich" }, 0, null, true));
        sv.AddChild(Cycler("Kreativzugriff", new[] { "aus" }, 0, null, true));

        // Vorschau
        var rp = Place(Root, UiStyle.PanelBox(16), 1180, 90, 380, 740);
        var rv = new VBoxContainer(); rv.AddThemeConstantOverride("separation", 10); rp.AddChild(rv);
        rv.AddChild(UiStyle.Head("Vorschau", 18, UiStyle.Gold));
        _pSeed = UiStyle.Text("", 16, UiStyle.Ink, UiStyle.BodyBold); rv.AddChild(_pSeed);
        _pDensity = UiStyle.Text("", 15, UiStyle.Dim); rv.AddChild(_pDensity);
        _pMode = UiStyle.Text("", 15, UiStyle.Dim); _pMode.AutowrapMode = TextServer.AutowrapMode.WordSmart; _pMode.CustomMinimumSize = new Vector2(340, 0); rv.AddChild(_pMode);
        var note = UiStyle.Text("Gleicher Seed ergibt die gleiche Welt. Siedlungen, Bunker und Straßen entstehen beim Erzeugen; das dauert einige Sekunden.", 14, UiStyle.Faint);
        note.AutowrapMode = TextServer.AutowrapMode.WordSmart; note.CustomMinimumSize = new Vector2(340, 0);
        rv.AddChild(note);
        rv.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        var back = UiStyle.Btn("Zurück", false, 16); back.CustomMinimumSize = new Vector2(0, 42); back.Pressed += () => Back?.Invoke();
        _start = UiStyle.Btn("Welt erzeugen und starten", true, 18); _start.CustomMinimumSize = new Vector2(0, 56);
        _start.Pressed += Start;
        rv.AddChild(back); rv.AddChild(_start);

        SetPreset(0);
    }

    private static VBoxContainer Group(Control grid, string title)
    {
        var p = UiStyle.PanelBox(14);
        p.CustomMinimumSize = new Vector2(398, 364);
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 4); p.AddChild(v);
        v.AddChild(UiStyle.Head(title, 16, UiStyle.Gold));
        grid.AddChild(p);
        return v;
    }

    private static LineEdit Field(Control parent, string name, string value)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0, 34), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var l = UiStyle.Text(name, 15); l.CustomMinimumSize = new Vector2(80, 0); l.VerticalAlignment = VerticalAlignment.Center; row.AddChild(l);
        var e = new LineEdit { Text = value, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        e.AddThemeFontOverride("font", UiStyle.BodyBold); e.AddThemeFontSizeOverride("font_size", 15);
        e.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.SlotBg, UiStyle.PanelBorder, 1, 2, 6));
        e.AddThemeStyleboxOverride("focus", UiStyle.Box(UiStyle.SlotBg, UiStyle.Accent, 1, 2, 6));
        row.AddChild(e);
        parent.AddChild(row);
        return e;
    }

    private static string RandomSeed()
    {
        const string abc = "ABCDEFGHJKLMNPRSTUVWXYZ";
        var r = new Random();
        return $"{abc[r.Next(abc.Length)]}{abc[r.Next(abc.Length)]}{abc[r.Next(abc.Length)]}{abc[r.Next(abc.Length)]}-{r.Next(10, 99)}";
    }

    private void OnSeed(string s) { if (_preset == 2) SetPreset(3); Refresh(); }
    private void MarkCustom() { if (_preset != 3 && !(_preset == 1 && _density == 1) && !(_preset == 0 && _density == 0)) SetPresetVisual(3); }

    private void SetPreset(int k)
    {
        _preset = k;
        if (k == 0) _density = 0;
        if (k == 1) _density = 1;
        if (k == 2) { _density = 0; _seed.Text = "LORD-16"; }
        _setDensity?.Invoke(_density);
        SetPresetVisual(k);
        Refresh();
    }

    private void SetPresetVisual(int k)
    {
        _preset = k;
        int i = 0;
        foreach (var c in _presets.GetChildren())
            if (c is Button b)
            {
                bool on = i++ == k;
                b.AddThemeStyleboxOverride("normal", UiStyle.Box(on ? UiStyle.AccentDark : UiStyle.SlotBg, on ? UiStyle.Accent : UiStyle.PanelBorder, 1, 3, 0));
                b.AddThemeStyleboxOverride("hover", UiStyle.Box((on ? UiStyle.AccentDark : UiStyle.SlotBg).Lightened(0.08f), UiStyle.Accent, 1, 3, 0));
                b.AddThemeStyleboxOverride("focus", UiStyle.Box(new Color(0, 0, 0, 0), new Color("fff6ea"), 2, 3, 0));
            }
    }

    private void Refresh()
    {
        _pSeed.Text = $"Seed {_seed.Text.Trim()} · 3 × 3 km";
        _pDensity.Text = $"Zombiedichte {Densities[_density]}";
        _pMode.Text = _preset == 2 ? "Pflichttest: 600 Zombies in der Innenstadt, danach Messung nach Kapitel 10d." : $"Vorlage {Presets[_preset].name}";
    }

    private void Start()
    {
        _o.Seed = string.IsNullOrWhiteSpace(_seed.Text) ? "LORD-16" : _seed.Text.Trim();
        _o.Name = string.IsNullOrWhiteSpace(_name.Text) ? _o.Seed : _name.Text.Trim();
        _o.ZombieDensity = _density switch { 1 => 0.5f, 2 => 0.25f, _ => 1f };
        _o.StressTest = _preset == 2;
        Host.NewWorld(_o);
    }

    public override void _Ready()
    {
        base._Ready();
        _start.CallDeferred(Control.MethodName.GrabFocus);
    }

    public override void _Input(InputEvent e)
    {
        if (e.IsActionPressed("ui_cancel")) { Back?.Invoke(); GetViewport().SetInputAsHandled(); }
    }
}
