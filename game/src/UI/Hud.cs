using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.UI;

/// <summary>Spieloberfläche (Kapitel 12): Werte mit Einheiten, deutsche Texte skalierbar, Warnungen auch ohne Ton lesbar.</summary>
public partial class Hud : CanvasLayer
{
    public float UiScale = 1f;
    private Label _clock, _place, _compass, _prompt, _effects, _quick, _perf, _warn, _quest, _treasure;
    private VBoxContainer _msgBox;
    private ProgressBar _hp, _st, _food, _water, _search;
    private ColorRect _hurt;
    private Control _root;
    private readonly List<(Label l, double until)> _msgs = new();
    public Control Menu, Death;
    public Label MenuTitle, MenuInfo, DeathText;
    public LineEdit SeedEdit;
    public OptionButton DensityOpt, QualityOpt;
    public Button BtnNew, BtnContinue, BtnStress, BtnResume, BtnSave, BtnQuit, BtnRespawn, BtnRespawnBed;
    public bool PerfVisible = true;
    /// <summary>Neue Spielanzeige (UI-Designer, Tafel HUD). Ist sie gesetzt, zeigt die alte Anzeige nichts mehr; Dialoge, Menü und Tod bleiben hier.</summary>
    public HudView View;

    private static readonly Color Ink = new(0.92f, 0.90f, 0.85f);
    private static readonly Color Dim = new(0.70f, 0.68f, 0.63f);

    public override void _Ready()
    {
        _root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);

        _hurt = new ColorRect { Color = new Color(0.45f, 0, 0, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        _hurt.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(_hurt);

        var tl = Box(new Vector2(24, 20));
        _clock = L(tl, 22, Ink); _place = L(tl, 16, Dim); _warn = L(tl, 16, new Color(1f, 0.72f, 0.35f));
        _quest = L(tl, 16, new Color(0.80f, 0.88f, 0.70f)); _quest.Visible = false;
        _treasure = L(tl, 15, new Color(0.88f, 0.80f, 0.60f)); _treasure.Visible = false;

        _compass = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _compass.AddThemeFontSizeOverride("font_size", 18);
        _compass.AddThemeColorOverride("font_color", Ink);
        _compass.AddThemeColorOverride("font_outline_color", Colors.Black);
        _compass.AddThemeConstantOverride("outline_size", 4);
        _compass.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        _compass.Position = new Vector2(-120, 18); _compass.Size = new Vector2(240, 30);
        _root.AddChild(_compass);

        var cross = new Label { Text = "·", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        cross.AddThemeFontSizeOverride("font_size", 30);
        cross.SetAnchorsPreset(Control.LayoutPreset.Center);
        cross.Position = new Vector2(-20, -24); cross.Size = new Vector2(40, 40);
        _root.AddChild(cross);

        _prompt = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _prompt.AddThemeFontSizeOverride("font_size", 18);
        _prompt.AddThemeColorOverride("font_outline_color", Colors.Black);
        _prompt.AddThemeConstantOverride("outline_size", 5);
        _prompt.SetAnchorsPreset(Control.LayoutPreset.Center);
        _prompt.Position = new Vector2(-300, 40); _prompt.Size = new Vector2(600, 30);
        _root.AddChild(_prompt);
        _search = new ProgressBar { ShowPercentage = false, Visible = false, MaxValue = 1 };
        _search.SetAnchorsPreset(Control.LayoutPreset.Center);
        _search.Position = new Vector2(-110, 76); _search.Size = new Vector2(220, 8);
        _root.AddChild(_search);

        _msgBox = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _msgBox.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        _msgBox.Position = new Vector2(-380, -230); _msgBox.Size = new Vector2(760, 120);
        _root.AddChild(_msgBox);

        var bl = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        bl.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        bl.Position = new Vector2(24, -210); bl.Size = new Vector2(330, 190);
        _root.AddChild(bl);
        _hp = Bar(bl, "Gesundheit", new Color(0.70f, 0.20f, 0.16f));
        _st = Bar(bl, "Ausdauer", new Color(0.78f, 0.70f, 0.32f));
        _food = Bar(bl, "Nahrung", new Color(0.62f, 0.45f, 0.22f));
        _water = Bar(bl, "Wasser", new Color(0.25f, 0.50f, 0.66f));
        _effects = L(bl, 15, new Color(1f, 0.6f, 0.5f));

        _quick = new Label { HorizontalAlignment = HorizontalAlignment.Right };
        _quick.AddThemeFontSizeOverride("font_size", 15);
        _quick.AddThemeColorOverride("font_color", Dim);
        _quick.AddThemeColorOverride("font_outline_color", Colors.Black);
        _quick.AddThemeConstantOverride("outline_size", 4);
        _quick.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
        _quick.GrowHorizontal = Control.GrowDirection.Begin; _quick.GrowVertical = Control.GrowDirection.Begin;   // wächst nach links/oben, nie über den Rand (Beta B-4)
        _quick.OffsetLeft = -760; _quick.OffsetRight = -24; _quick.OffsetTop = -130; _quick.OffsetBottom = -16;
        _root.AddChild(_quick);

        var perfPanel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        perfPanel.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        perfPanel.Position = new Vector2(-330, 16); perfPanel.Size = new Vector2(310, 10);
        var sb = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.55f) };
        sb.SetContentMarginAll(10);
        perfPanel.AddThemeStyleboxOverride("panel", sb);
        _root.AddChild(perfPanel);
        _perf = new Label();
        _perf.AddThemeFontSizeOverride("font_size", 13);
        _perf.AddThemeColorOverride("font_color", new Color(0.85f, 0.9f, 0.85f));
        perfPanel.AddChild(_perf);

        BuildMenu();
        BuildDeath();
        BuildDialog();
    }

    public void SetQuest(string text) { if (View != null) { View.SetQuest(text); return; } _quest.Text = text ?? ""; _quest.Visible = !string.IsNullOrEmpty(text); }
    public void SetTreasure(string text) { if (View != null) { View.SetTreasure(text); return; } _treasure.Text = text ?? ""; _treasure.Visible = !string.IsNullOrEmpty(text); }

    // ------------------------------------------------------------------ Aushang-Dialog

    public Control Dialog;
    private Label _dlgTitle, _dlgBody;
    private VBoxContainer _dlgButtons;
    private ScrollContainer _dlgScroll;

    private void BuildDialog()
    {
        var panel = new PanelContainer { Visible = false };
        panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        panel.Position = new Vector2(-380, -300); panel.Size = new Vector2(760, 10);
        var sb = new StyleBoxFlat { BgColor = new Color(0.12f, 0.11f, 0.09f, 0.94f), BorderColor = new Color(0.45f, 0.40f, 0.30f) };
        sb.SetBorderWidthAll(2); sb.SetContentMarginAll(22);
        panel.AddThemeStyleboxOverride("panel", sb);
        AddChild(panel);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 12);
        panel.AddChild(v);
        _dlgTitle = L(v, 22, Ink);
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(716, 0), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        v.AddChild(scroll);
        _dlgScroll = scroll;
        _dlgBody = L(scroll, 16, Ink);
        _dlgBody.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _dlgBody.CustomMinimumSize = new Vector2(700, 0);
        _dlgButtons = new VBoxContainer();
        _dlgButtons.AddThemeConstantOverride("separation", 6);
        v.AddChild(_dlgButtons);
        Dialog = panel;
    }

    /// <summary>Rauchtest/Spielnachweis (Prüfliste W): Knopf des offenen Dialogs drücken, dessen Text so beginnt. false, wenn keiner da ist.</summary>
    public bool Press(string labelStart)
    {
        foreach (var c in _dlgButtons.GetChildren())
            if (c is Button b && !b.IsQueuedForDeletion() && b.Text.StartsWith(labelStart, StringComparison.Ordinal)) { b.EmitSignal(BaseButton.SignalName.Pressed); return true; }
        return false;
    }

    public void ShowDialog(string title, string body, IList<(string label, Action act)> buttons)
    {
        _dlgTitle.Text = title; _dlgBody.Text = body;
        // langer Aushang: Text rollbar, Knöpfe bleiben sichtbar
        int lines = body.Split('\n').Sum(l => 1 + l.Length / 85);
        _dlgScroll.CustomMinimumSize = new Vector2(716, Math.Min(lines * 22 + 8, 380));
        _dlgScroll.ScrollVertical = 0;
        foreach (var c in _dlgButtons.GetChildren()) c.QueueFree();
        foreach (var (label, act) in buttons)
        {
            var b = new Button { Text = label, Alignment = HorizontalAlignment.Left };
            b.AddThemeFontSizeOverride("font_size", 16);
            b.Pressed += act;
            _dlgButtons.AddChild(b);
        }
        Dialog.Size = new Vector2(760, 10);
        Dialog.Visible = true;
    }

    public void HideDialog() => Dialog.Visible = false;

    private VBoxContainer Box(Vector2 pos)
    {
        var v = new VBoxContainer { Position = pos, MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.AddChild(v);
        return v;
    }

    private static Label L(Control parent, int size, Color c)
    {
        var l = new Label();
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", c);
        l.AddThemeColorOverride("font_outline_color", Colors.Black);
        l.AddThemeConstantOverride("outline_size", 4);
        parent.AddChild(l);
        return l;
    }

    private static ProgressBar Bar(Control parent, string name, Color c)
    {
        var row = new HBoxContainer();
        parent.AddChild(row);
        var l = L(row, 14, Dim);
        l.Text = name; l.CustomMinimumSize = new Vector2(96, 0);
        var b = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(200, 12), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        b.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = c });
        b.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.5f) });
        row.AddChild(b);
        var v = L(row, 13, Ink); v.Name = "Wert"; v.CustomMinimumSize = new Vector2(70, 0);
        return b;
    }

    private static void SetBar(ProgressBar b, float cur, float max, float cap)
    {
        b.MaxValue = cap; b.Value = cur;
        var v = b.GetParent().GetNode<Label>("Wert");
        v.Text = max < cap - 0.5f ? $"{cur:0}/{max:0}" : $"{cur:0}";
    }

    public void Show(bool on) { if (View != null) { View.Show(on); _root.Visible = false; return; } _root.Visible = on; }

    public void Message(string text, double now, float seconds = 6f)
    {
        if (View != null) { View.Message(text, now, seconds); return; }
        var l = L(_msgBox, 17, Ink);
        l.Text = text; l.HorizontalAlignment = HorizontalAlignment.Center; l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        l.CustomMinimumSize = new Vector2(760, 0);
        _msgs.Add((l, now + seconds));
        while (_msgs.Count > 4) { _msgs[0].l.QueueFree(); _msgs.RemoveAt(0); }
    }

    public void Hurt(float amount) { if (View != null) View.Hurt(amount); else _hurt.Color = new Color(0.45f, 0, 0, Math.Clamp(_hurt.Color.A + amount, 0, 0.55f)); }

    public void UpdateHud(double now, float dt, Player p, string clock, string place, string compass, string warn, string prompt, float search)
    {
        if (View != null) { View.UpdateHud(now, dt, p, clock, place, compass, warn, prompt, search); return; }
        for (int k = _msgs.Count - 1; k >= 0; k--)
            if (_msgs[k].until < now) { _msgs[k].l.QueueFree(); _msgs.RemoveAt(k); }
        _hurt.Color = new Color(0.45f, 0, 0, MathF.Max(0, _hurt.Color.A - dt * 0.6f));
        _clock.Text = clock; _place.Text = place; _compass.Text = compass;
        _warn.Text = warn ?? ""; _warn.Visible = !string.IsNullOrEmpty(warn);
        _prompt.Text = prompt ?? "";
        _search.Visible = search > 0; _search.Value = search;
        var s = p.Surv;
        SetBar(_hp, s.Health, s.HealthMax, s.HealthMax);
        SetBar(_st, s.Stamina, s.StaminaMax, s.StaminaMaxBase);
        SetBar(_food, s.Food, 100, 100);
        SetBar(_water, s.Water, 100, 100);
        var sb = new StringBuilder();
        foreach (var e in s.Effects)
        {
            sb.Append(Survival.Name(e.Type));
            if (e.Stacks > 1) sb.Append(" ×").Append(e.Stacks);
            if (e.Type == EffectType.Infection) sb.Append($" {e.Level:0} %" + (e.Level >= 100 ? " – zehrt an der Gesundheit" : e.Level > 50 ? " – Ausdauer sinkt" : ""));
            sb.Append(e.Remaining > 0 ? $" · {e.Remaining:0} s" : " · bis Behandlung");
            string tr = Survival.Treatment(e.Type);
            if (tr.Length > 0) sb.Append(" · ").Append(tr);
            sb.Append(" (").Append(e.Source).Append(")\n");
        }
        if (p.Swimming) sb.Append("Schwimmen · Ducken taucht, Springen steigt auf\n");
        if (p.Breath < Player.BreathMax - 0.05f) sb.Append($"Atemluft {p.Breath:0} s" + (p.Breath <= 0 ? " – ERSTICKEN" : "") + "\n");
        _effects.Text = sb.ToString();
        var inv = p.Inv;
        _quick.Text = $"1 Konserve ×{inv.Count("konserve")}   2 Wasser ×{inv.Count("wasser")}   3 Verband ×{inv.Count("verband")}   4 Schiene ×{inv.Count("schiene")}\n" +
                      $"Last {inv.Mass:0.0} / {inv.Capacity:0} kg" + (inv.Encumbrance > 0 ? " · überladen" : "") +
                      $"   Holz {inv.Count("holz")} · Schrott {inv.Count("schrott")} · Stoff {inv.Count("stoff")}\nF Lampe · Tab Rucksack / Herstellen · B Bauen · J Tagebuch · E Durchsuchen · C Ducken/Rutschen\nF3 Leistung · F4 Messlauf · Esc Menü";
    }

    public void SetPerf(string text) { if (View != null) { View.PerfVisible = PerfVisible; View.SetPerf(text); return; } _perf.Text = text; _perf.GetParent<Control>().Visible = PerfVisible; }

    // ------------------------------------------------------------------ Menü

    private void BuildMenu()
    {
        var bg = new ColorRect { Color = new Color(0.035f, 0.04f, 0.035f, 0.88f) };
        bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(bg);
        Menu = bg;
        var center = new CenterContainer();
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        bg.AddChild(center);
        var v = new VBoxContainer { CustomMinimumSize = new Vector2(560, 0) };
        v.AddThemeConstantOverride("separation", 12);
        center.AddChild(v);
        MenuTitle = L(v, 52, Ink); MenuTitle.Text = "LordSurvival";
        MenuInfo = L(v, 16, Dim); MenuInfo.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        MenuInfo.Text = "Meilenstein 1 · Verlassenes Tal vor der Ruinenstadt";

        var row = new HBoxContainer(); v.AddChild(row);
        L(row, 16, Ink).Text = "Seed ";
        SeedEdit = new LineEdit { Text = "LORD-16", CustomMinimumSize = new Vector2(220, 36) };
        row.AddChild(SeedEdit);
        DensityOpt = new OptionButton();
        DensityOpt.AddItem("Dichte 100 % (Spezifikation)"); DensityOpt.AddItem("Dichte 50 %"); DensityOpt.AddItem("Dichte 25 %");
        row.AddChild(DensityOpt);
        var row2 = new HBoxContainer(); v.AddChild(row2);
        L(row2, 16, Ink).Text = "Grafik ";
        QualityOpt = new OptionButton();
        QualityOpt.AddItem("Hoch (Referenz)"); QualityOpt.AddItem("Mittel"); QualityOpt.AddItem("Niedrig");
        row2.AddChild(QualityOpt);

        BtnResume = Btn(v, "Fortsetzen");
        BtnContinue = Btn(v, "Weiterspielen (letzter gültiger Stand)");
        BtnNew = Btn(v, "Neue Welt erzeugen");
        BtnStress = Btn(v, "Pflichttest: 600 Zombies in der Innenstadt");
        BtnSave = Btn(v, "Jetzt speichern");
        BtnQuit = Btn(v, "Beenden");
        var help = L(v, 14, Dim);
        help.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        help.Text = "WASD gehen · Maus umsehen · Umschalt sprinten · Leertaste springen und an Kanten hochziehen · C ducken, im Sprint rutschen, vor der Landung abrollen · Linksklick Schlag · E durchsuchen · F Lampe · Tab Rucksack / Herstellen · B Bauen (Q Form, T Material, R drehen, X Rückbau, G reparieren, U aufwerten) · J Tagebuch · 1–9, 0 Gürtel · F3 Leistungsanzeige · F4 Messlauf 60 s (Umschalt+F4: 10 min) · F6 Horde · F7 +1 Stunde · F8 Blutmond · F9 Regen mit Nebel (Debug)";
    }

    private static Button Btn(Control parent, string text)
    {
        var b = new Button { Text = text, CustomMinimumSize = new Vector2(0, 42) };
        b.AddThemeFontSizeOverride("font_size", 18);
        parent.AddChild(b);
        return b;
    }

    private void BuildDeath()
    {
        var bg = new ColorRect { Color = new Color(0.08f, 0.0f, 0.0f, 0.82f), Visible = false };
        bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(bg);
        Death = bg;
        var center = new CenterContainer();
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        bg.AddChild(center);
        var v = new VBoxContainer();
        center.AddChild(v);
        DeathText = L(v, 30, Ink);
        BtnRespawnBed = Btn(v, "Wiedereinstieg am Schlafplatz");
        BtnRespawn = Btn(v, "Wiedereinstieg am Hof");
    }
}
