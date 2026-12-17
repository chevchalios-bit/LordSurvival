using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI;

/// <summary>Markierung auf dem Kompassband (Basis, Auftrag, Horde …).</summary>
public record CompassMark(string Label, float BearingDeg, float Meters, Color Color);

/// <summary>
/// HUD nach Tafel 1b (abgenommen 6.12. 11:41, Aufbau wie Undead Legacy, Master v18 12a):
/// links oben Zeit/Wetter/Ort, Mitte oben Kompassband, rechts oben Auftrag, rechts Zustandsquadrate,
/// links unten schräge Leisten (Gesundheit, Ausdauer, Nahrung + Wasser, Last), unten Mitte Schnellleiste,
/// rechts unten Waffe. Gleiche Aufrufe wie das alte Hud (UpdateHud, Message, Hurt, SetQuest, SetTreasure, SetPerf),
/// damit der Spiel-Thread nur austauschen muss. Gestaltet für 1600 × 900, gleichmäßig skaliert.
/// </summary>
public partial class HudView : Control
{
    public const float DW = 1600, DH = 900;
    /// <summary>Gürtelplätze im HUD (Player.Quick sollte gleich lang sein).</summary>
    public const int Belt = 10;
    public bool PerfVisible = true;
    /// <summary>Zusätzliche Textgröße aus den Einstellungen (Oberfläche), 1 = 100 %.</summary>
    public float UiScale = 1f;

    private readonly Control _root = new() { Size = new Vector2(DW, DH), MouseFilter = MouseFilterEnum.Ignore };
    private Label _clock, _place, _warn, _prompt, _questHead, _treasure, _perf, _weaponName, _weaponInfo;
    private VBoxContainer _quest, _effects, _msgs;
    private CompassTape _compass;
    private SlantBar _hp, _st, _food, _water, _load;
    private ProgressBar _search;
    private ColorRect _hurt;
    private PanelContainer _perfBox, _questBox, _weaponBox;
    private TextureRect _weaponIcon;
    private readonly List<Slot> _quick = new();
    private readonly List<(Control c, double until)> _msgList = new();
    private string _questText, _effectKey;
    private int _effectHash;

    public HudView()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _hurt = new ColorRect { Color = new Color(0.45f, 0, 0, 0), MouseFilter = MouseFilterEnum.Ignore, AnchorRight = 1, AnchorBottom = 1 };
        AddChild(_hurt);
        AddChild(_root);
        Build();
        Resized += Fit;
    }

    public override void _Ready() => Fit();

    private void Fit()
    {
        var vp = Size.X > 0 ? Size : GetViewportRect().Size;
        float s = Math.Min(vp.X / DW, vp.Y / DH);
        // Breitbild: Ränder an die Bildschirmkanten, Mitte bleibt Mitte (UL-Verhalten)
        _root.Scale = new Vector2(s, s);
        _root.Size = new Vector2(vp.X / s, DH);
        _root.Position = new Vector2(0, (vp.Y - DH * s) / 2);
    }

    private static T At<T>(Control parent, T c, float x, float y, LayoutPreset anchor = LayoutPreset.TopLeft) where T : Control
    {
        parent.AddChild(c);
        c.SetAnchorsPreset(anchor, true);
        bool right = anchor is LayoutPreset.TopRight or LayoutPreset.BottomRight or LayoutPreset.CenterRight;
        bool bottom = anchor is LayoutPreset.BottomLeft or LayoutPreset.BottomRight or LayoutPreset.CenterBottom;
        bool hcenter = anchor is LayoutPreset.CenterTop or LayoutPreset.CenterBottom or LayoutPreset.Center;
        c.GrowHorizontal = right ? GrowDirection.Begin : hcenter ? GrowDirection.Both : GrowDirection.End;
        c.GrowVertical = bottom ? GrowDirection.Begin : GrowDirection.End;
        float w = c.CustomMinimumSize.X;
        c.OffsetLeft = right ? -x - w : hcenter ? x - w / 2 : x;
        c.OffsetRight = right ? -x : hcenter ? x + w / 2 : x + w;
        c.OffsetTop = bottom ? -y - c.CustomMinimumSize.Y : y;
        c.OffsetBottom = bottom ? -y : y + c.CustomMinimumSize.Y;
        return c;
    }

    private static PanelContainer Glass(int pad = 10, float alpha = 0.72f)
    {
        var p = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        p.AddThemeStyleboxOverride("panel", GlassBox(alpha, pad));
        return p;
    }

    private static StyleBoxFlat GlassBox(float alpha, int pad)
    {
        var sb = UiStyle.Box(new Color(0.10f, 0.135f, 0.155f, alpha), new Color(0.30f, 0.38f, 0.43f, 0.8f), 1, 2, pad);
        sb.BorderWidthLeft = 3; sb.BorderColor = new Color(UiStyle.Accent, 0.55f);   // türkiser Streifen wie im Fensterkopf
        return sb;
    }

    private static Label Shadowed(Label l)
    {
        l.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.85f));
        l.AddThemeConstantOverride("shadow_offset_x", 1); l.AddThemeConstantOverride("shadow_offset_y", 1);
        return l;
    }

    private void Build()
    {
        // Links oben: Zeit, Wetter, Ort
        var tl = At(_root, Glass(10), 24, 20);
        tl.CustomMinimumSize = new Vector2(240, 0);
        var tlv = new VBoxContainer(); tlv.AddThemeConstantOverride("separation", 0); tl.AddChild(tlv);
        _clock = UiStyle.Text("", 18, UiStyle.Ink, UiStyle.CondBold); tlv.AddChild(_clock);
        _place = UiStyle.Text("", 13, UiStyle.Dim); tlv.AddChild(_place);

        // Mitte oben: Kompassband, darunter Warnung
        _compass = At(_root, new CompassTape { CustomMinimumSize = new Vector2(640, 54) }, 0, 18, LayoutPreset.CenterTop);
        var warnBox = At(_root, new CenterContainer { CustomMinimumSize = new Vector2(600, 30), MouseFilter = MouseFilterEnum.Ignore }, 0, 82, LayoutPreset.CenterTop);
        _warn = Shadowed(UiStyle.Text("", 16, UiStyle.Bad, UiStyle.BodyBold));
        warnBox.AddChild(_warn);

        // Rechts oben: Auftrag mit Farbmarken
        _questBox = At(_root, Glass(12, 0.6f), 24, 20, LayoutPreset.TopRight);
        _questBox.CustomMinimumSize = new Vector2(330, 0);
        _quest = new VBoxContainer(); _quest.AddThemeConstantOverride("separation", 3); _questBox.AddChild(_quest);
        _questBox.Visible = false;
        _treasure = Shadowed(UiStyle.Text("", 13, UiStyle.Gold));
        _treasure.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        At(_root, _treasure, 24, 190, LayoutPreset.TopRight).CustomMinimumSize = new Vector2(330, 0);

        // Rechts: Diagnose (F3) und Zustandsquadrate
        _perfBox = At(_root, Glass(6, 0.75f), 24, 240, LayoutPreset.TopRight);
        _perf = UiStyle.Text("", 14, new Color("dfe6ea"));
        _perfBox.AddChild(_perf);
        _effects = At(_root, new VBoxContainer { CustomMinimumSize = new Vector2(330, 0), MouseFilter = MouseFilterEnum.Ignore }, 24, 380, LayoutPreset.TopRight);
        _effects.AddThemeConstantOverride("separation", 6);

        // Mitte: Fadenkreuz, Aufforderung, Durchsuchen, Meldungen
        var dot = At(_root, new ColorRect { Color = UiStyle.Ink, CustomMinimumSize = new Vector2(3, 3), MouseFilter = MouseFilterEnum.Ignore }, 0, 449, LayoutPreset.CenterTop);
        dot.OffsetTop = 448.5f;
        var pv = At(_root, new VBoxContainer { CustomMinimumSize = new Vector2(500, 0), MouseFilter = MouseFilterEnum.Ignore }, 0, 476, LayoutPreset.CenterTop);
        pv.AddThemeConstantOverride("separation", 6);
        _prompt = Shadowed(UiStyle.Text("", 17, UiStyle.Ink, UiStyle.BodyBold));
        _prompt.HorizontalAlignment = HorizontalAlignment.Center;
        pv.AddChild(_prompt);
        _search = new ProgressBar { MinValue = 0, MaxValue = 1, ShowPercentage = false, CustomMinimumSize = new Vector2(220, 6), SizeFlagsHorizontal = SizeFlags.ShrinkCenter, Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        _search.AddThemeStyleboxOverride("background", UiStyle.Box(new Color(0, 0, 0, 0.55f), new Color(0, 0, 0, 0), 0, 2));
        _search.AddThemeStyleboxOverride("fill", UiStyle.Box(UiStyle.Accent, new Color(0, 0, 0, 0), 0, 2));
        pv.AddChild(_search);
        _msgs = At(_root, new VBoxContainer { CustomMinimumSize = new Vector2(760, 0), MouseFilter = MouseFilterEnum.Ignore }, 0, 560, LayoutPreset.CenterTop);
        _msgs.AddThemeConstantOverride("separation", 4);

        // Links unten: schräge Leisten
        var bars = At(_root, new VBoxContainer { CustomMinimumSize = new Vector2(340, 0), MouseFilter = MouseFilterEnum.Ignore }, 24, 20, LayoutPreset.BottomLeft);
        bars.AddThemeConstantOverride("separation", 5);
        _hp = new SlantBar("herz", new Color("b8392b"), 26); bars.AddChild(_hp);
        _st = new SlantBar("uhr", new Color("c9a24a"), 18); bars.AddChild(_st);
        var fw = new HBoxContainer(); fw.AddThemeConstantOverride("separation", 6); bars.AddChild(fw);
        _food = new SlantBar("dose", new Color("8c9a4a"), 16) { SizeFlagsHorizontal = SizeFlags.ExpandFill }; fw.AddChild(_food);
        _water = new SlantBar("tropfen", new Color("4a8fb0"), 16) { SizeFlagsHorizontal = SizeFlags.ExpandFill }; fw.AddChild(_water);
        _load = new SlantBar("gewicht", new Color("8a98a2"), 14); bars.AddChild(_load);
        bars.OffsetTop = bars.OffsetBottom - (26 + 18 + 16 + 14 + 15);

        // Unten Mitte: Gürtel mit zehn Plätzen, Tasten 1–9 und 0 (Lord 6.12.)
        var qb = At(_root, new HBoxContainer { CustomMinimumSize = new Vector2(Belt * 56 + (Belt - 1) * 4, 56), MouseFilter = MouseFilterEnum.Ignore }, 0, 18, LayoutPreset.CenterBottom);
        qb.AddThemeConstantOverride("separation", 4);
        for (int k = 0; k < Belt; k++)
        {
            var s = new Slot(56) { CanDrag = false, MouseFilter = MouseFilterEnum.Ignore, FocusMode = FocusModeEnum.None, Background = new Color(0.10f, 0.135f, 0.155f, 0.7f), Caption = UiItems.BeltKey(k), CaptionTop = true, CaptionColor = UiStyle.Dim };
            _quick.Add(s);
            qb.AddChild(s);
        }

        // Rechts unten: Waffe in der Hand
        _weaponBox = At(_root, Glass(12), 24, 24, LayoutPreset.BottomRight);
        _weaponBox.CustomMinimumSize = new Vector2(270, 64);
        var wr = new HBoxContainer(); wr.AddThemeConstantOverride("separation", 12); _weaponBox.AddChild(wr);
        _weaponIcon = new TextureRect { CustomMinimumSize = new Vector2(56, 56), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
        wr.AddChild(_weaponIcon);
        var wv = new VBoxContainer(); wv.AddThemeConstantOverride("separation", -2); wr.AddChild(wv);
        _weaponName = UiStyle.Text("", 18, UiStyle.Ink, UiStyle.CondBold); wv.AddChild(_weaponName);
        _weaponInfo = UiStyle.Text("", 13, UiStyle.Dim); wv.AddChild(_weaponInfo);
    }

    // ───────────────────────── Aufrufe wie im alten Hud ─────────────────────────

    public void Show(bool on) => Visible = on;

    public void Message(string text, double now, float seconds = 6f)
    {
        UiSound.Generic("meldung");
        var box = Glass(8, 0.6f);
        box.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        var l = UiStyle.Text(text, 16, UiStyle.Ink);
        l.HorizontalAlignment = HorizontalAlignment.Center;
        l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        l.CustomMinimumSize = new Vector2(Math.Min(720, 40 + text.Length * 8), 0);
        box.AddChild(l);
        _msgs.AddChild(box);
        _msgList.Add((box, now + seconds));
        while (_msgList.Count > 4) { _msgList[0].c.QueueFree(); _msgList.RemoveAt(0); }
    }

    public void Hurt(float amount) => _hurt.Color = new Color(0.45f, 0, 0, Math.Clamp(_hurt.Color.A + amount, 0, 0.55f));

    public void SetQuest(string text)
    {
        if (text == _questText) return;
        _questText = text;
        foreach (var c in _quest.GetChildren()) { _quest.RemoveChild(c); c.QueueFree(); }
        _questBox.Visible = !string.IsNullOrEmpty(text);
        if (!_questBox.Visible) return;
        // „Auftrag (Stufe n): Titel · Ziel · Ort“ → Kopf, Titel, Zeilen mit Farbmarken
        string head = "Auftrag", rest = text;
        int colon = text.IndexOf(": ", StringComparison.Ordinal);
        if (colon > 0 && colon < 30) { head = text[..colon]; rest = text[(colon + 2)..]; }
        var parts = rest.Split(" · ");
        _quest.AddChild(Shadowed(UiStyle.Head(head, 14, UiStyle.Gold)));
        var title = Shadowed(UiStyle.Text(parts[0], 19, UiStyle.Ink, UiStyle.CondBold));
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        title.CustomMinimumSize = new Vector2(300, 0);
        _quest.AddChild(title);
        for (int k = 1; k < parts.Length; k++)
        {
            var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8);
            row.AddChild(new ColorRect { Color = k == 1 ? UiStyle.Accent : UiStyle.Faint, CustomMinimumSize = new Vector2(8, 8), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
            var l = Shadowed(UiStyle.Text(parts[k], 14, k == 1 ? UiStyle.Ink : UiStyle.Dim));
            l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new Vector2(280, 0);
            row.AddChild(l);
            _quest.AddChild(row);
        }
    }

    private int _activeSlot = int.MinValue;

    /// <summary>Aktiver Gürtelplatz wie im Vorbild (Rahmen hervorgehoben); -1 = keiner. Wahl per Mausrad/Tasten macht das Spiel.</summary>
    public void SetActiveSlot(int index)
    {
        if (index != _activeSlot) { if (_activeSlot != int.MinValue) UiSound.Play("guertel_wechsel"); _activeSlot = index; }
        for (int k = 0; k < _quick.Count; k++)
        {
            bool on = k == index;
            if (_quick[k].Selected == on) continue;
            _quick[k].Selected = on;
            _quick[k].QueueRedraw();
        }
    }

    public void SetTreasure(string text) { _treasure.Text = text ?? ""; _treasure.Visible = !string.IsNullOrEmpty(text); }

    public void SetPerf(string text) { _perf.Text = text ?? ""; _perfBox.Visible = PerfVisible && !string.IsNullOrEmpty(text); }

    /// <summary>Markierungen auf dem Kompass (vom Spiel, z. B. Auftrag, Basis, gehörte Horde).</summary>
    /// <summary>Markierungen übernehmen: Liste wird wiederverwendet (LP-5, kein neuer Speicher je Takt).</summary>
    public void SetMarkers(IList<CompassMark> marks) => _compass.SetMarks(marks);

    public void UpdateHud(double now, float dt, Player p, string clock, string place, string compass, string warn, string prompt, float search)
    {
        for (int k = _msgList.Count - 1; k >= 0; k--)
            if (_msgList[k].until < now) { _msgList[k].c.QueueFree(); _msgList.RemoveAt(k); }
        _hurt.Color = new Color(0.45f, 0, 0, MathF.Max(0, _hurt.Color.A - dt * 0.6f));
        SetText(_clock, clock); SetText(_place, place);
        float heading = ((-p.Yaw) * 180f / MathF.PI % 360 + 360) % 360;
        if (MathF.Abs(heading - _compass.Heading) > 0.05f || _compass.Dirty) { _compass.Heading = heading; _compass.Dirty = false; _compass.QueueRedraw(); }
        SetText(_warn, warn); _warn.Visible = !string.IsNullOrEmpty(warn);
        SetText(_prompt, prompt);
        _search.Visible = search > 0; if (search > 0) _search.Value = search;

        var s = p.Surv;
        // Text nur neu bauen, wenn sich die gezeigte Zahl ändert (LP-5)
        _hp.SetPair(s.Health, s.HealthMax, 100);
        _st.SetPair(s.Stamina, s.StaminaMax, s.StaminaMaxBase);
        _food.SetOne(s.Food, 100, 100, s.Food < 20);
        _water.SetOne(s.Water, 100, 100, s.Water < 20);
        var inv = p.Inv;
        _load.SetLoad(inv.Mass, inv.Capacity);

        UpdateEffects(p);

        for (int k = 0; k < _quick.Count; k++)
        {
            var id = k < p.Quick.Length ? p.Quick[k] : null;
            int n = id == null ? 0 : inv.Count(id);
            var q = _quick[k];
            if (ReferenceEquals(q.Id, id) && q.Count == n) continue;   // unverändert: kein neuer Tooltip/Text
            q.Set(id, n);
            q.CountText = id != null && n <= 1 ? (n == 1 ? "1" : "0") : null;
            q.Dim = id != null && n == 0;
        }

        var w = Craft.WeaponOf(inv, p.Held);
        var best = w == null ? null : inv.Best(w);
        int dmg = (int)MathF.Round(Craft.Damage(inv, p.Held)), cond = best == null ? -1 : (int)MathF.Round(best.Cond * 100), ql = best?.Q ?? -1;
        if (!ReferenceEquals(w, _wId) || dmg != _wDmg || cond != _wCond || ql != _wQ || _wId == "")
        {
            _wId = w; _wDmg = dmg; _wCond = cond; _wQ = ql;
            _weaponIcon.Texture = w == null ? UiStyle.Icon("person") : UiStyle.ItemPic(w) ?? UiStyle.Icon(UiItems.Icon(w));
            _weaponIcon.Modulate = best != null ? UiStyle.QualityFg[Math.Clamp(best.Q, 0, 6)] : UiStyle.Dim;
            _weaponName.Text = w == null ? "Fäuste" : UiItems.Name(w);
            _weaponInfo.Text = best == null ? $"Schaden {dmg}" : $"{Inventory.QualityName(best.Q)} · Zustand {cond} % · Schaden {dmg}";
            _weaponInfo.AddThemeColorOverride("font_color", best != null && best.Cond < 0.25f ? UiStyle.Bad : UiStyle.Dim);
        }
    }

    private string _wId = "";
    private int _wDmg = -1, _wCond = -2, _wQ = -2;

    /// <summary>Label-Text nur bei Änderung setzen (LP-5).</summary>
    private void SetText(Label l, string t)
    {
        t ??= "";
        if (_shown.TryGetValue(l, out var old) && string.Equals(old, t, StringComparison.Ordinal)) return;   // l.Text lesen würde selbst Speicher anlegen
        _shown[l] = t; l.Text = t;
    }
    private readonly Dictionary<Label, string> _shown = new();

    /// <summary>Zustandsquadrate: Symbol im Quadrat, links Name und Restzeit bzw. Behandlung.</summary>
    private void UpdateEffects(Player p)
    {
        var s = p.Surv;
        // Schlüssel ohne Speicher: nur bei Änderung (Art, Stapel, Sekunde, Stufe, Schwimmen, Atem) neu bauen (LP-5)
        var hc = new HashCode();
        foreach (var e in s.Effects) { hc.Add((int)e.Type); hc.Add(e.Stacks); hc.Add((int)e.Remaining); hc.Add((int)e.Level); }
        hc.Add(p.Swimming); hc.Add(p.Breath < Player.BreathMax - 0.05f ? (int)p.Breath : -1);
        int h = hc.ToHashCode();
        if (h == _effectHash && _effectKey != null) return;
        _effectHash = h;
        var rows = new List<(string icon, string name, string time, Color c)>();
        foreach (var e in s.Effects)
        {
            bool good = e.Type == EffectType.WellFed;
            string name = Survival.Name(e.Type) + (e.Stacks > 1 ? $" ×{e.Stacks}" : "") + (e.Type == EffectType.Infection ? $" {e.Level:0} %" : "");
            string time = e.Remaining > 0 ? $"{(int)e.Remaining / 60}:{(int)e.Remaining % 60:00}" : Survival.Treatment(e.Type);
            rows.Add((EffectIcon(e.Type), name, time, good ? UiStyle.Good : UiStyle.Bad));
        }
        if (p.Swimming) rows.Add(("tropfen", "Schwimmen", "Ducken taucht", UiStyle.Dim));
        if (p.Breath < Player.BreathMax - 0.05f) rows.Add(("tropfen", "Atemluft", p.Breath <= 0 ? "ERSTICKEN" : $"{p.Breath:0} s", p.Breath < 5 ? UiStyle.Bad : UiStyle.Gold));
        string key = string.Join("|", rows.Select(r => r.name + r.time));
        if (key == _effectKey) return;
        _effectKey = key;
        foreach (var c in _effects.GetChildren()) { _effects.RemoveChild(c); c.QueueFree(); }
        foreach (var (icon, name, time, c) in rows)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End, MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 8);
            var tv = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; tv.AddThemeConstantOverride("separation", -2);
            var n = Shadowed(UiStyle.Text(name, 17, UiStyle.Bright, UiStyle.CondBold)); n.HorizontalAlignment = HorizontalAlignment.Right; tv.AddChild(n);
            var t = Shadowed(UiStyle.Text(time, 15, c.Lightened(0.3f), UiStyle.BodyBold)); t.HorizontalAlignment = HorizontalAlignment.Right; tv.AddChild(t);
            // dunkle Platte hinter dem Text: Bild-QS 17.12. P2 (Kontrast gegen helle Hintergründe)
            var plate = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            plate.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0.05f, 0.07f, 0.08f, 0.72f), new Color(0, 0, 0, 0), 0, 2, 4));
            plate.AddChild(tv);
            row.AddChild(plate);
            var sq = new PanelContainer { CustomMinimumSize = new Vector2(42, 42), MouseFilter = MouseFilterEnum.Ignore };
            sq.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(c.R * 0.25f, c.G * 0.25f, c.B * 0.25f, 0.85f), c, 1, 2, 7));
            sq.AddChild(new TextureRect { Texture = UiStyle.Icon(icon), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = c, MouseFilter = MouseFilterEnum.Ignore });
            row.AddChild(sq);
            _effects.AddChild(row);
        }
    }

    private static string EffectIcon(EffectType t) => t switch
    {
        EffectType.Bleeding => "tropfen", EffectType.Sprain => "schiene", EffectType.Fracture => "schiene", EffectType.Exhaustion => "uhr",
        EffectType.Dysentery => "flasche", EffectType.WellFed => "topf", EffectType.Infection => "kolben", _ => "ausruf",
    };
}

/// <summary>Schräge Leiste mit Symbol, Füllung, gesperrtem Rest (dunkelrot) und Wert rechts.</summary>
public partial class SlantBar : Control
{
    private readonly string _icon;
    private readonly Color _color;
    private float _cur, _max, _cap = 1;
    private string _text = "";
    private bool _alarm;

    public SlantBar(string icon, Color color, float height)
    {
        _icon = icon; _color = color;
        CustomMinimumSize = new Vector2(0, height);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Set(float cur, float max, float cap, string text, bool alarm = false)
    {
        _cur = cur; _max = max; _cap = MathF.Max(1, cap); _text = text; _alarm = alarm;
        QueueRedraw();
    }

    // LP-5: Text nur neu bauen und neu zeichnen, wenn sich die gezeigte Zahl ändert
    private int _k1 = int.MinValue, _k2 = int.MinValue, _k3 = int.MinValue;
    private bool Changed(int a, int b, int c, bool alarm)
    {
        if (a == _k1 && b == _k2 && c == _k3 && alarm == _alarm) return false;
        _k1 = a; _k2 = b; _k3 = c; return true;
    }
    /// <summary>„aktuell / max“ (Gesundheit, Ausdauer).</summary>
    public void SetPair(float cur, float max, float cap)
    {
        int a = (int)MathF.Round(cur), b = (int)MathF.Round(max);
        if (!Changed(a, b, (int)MathF.Round(cap * 10), false)) return;
        Set(cur, max, cap, $"{a} / {b}");
    }
    /// <summary>Einzelwert (Nahrung, Wasser).</summary>
    public void SetOne(float cur, float max, float cap, bool alarm)
    {
        int a = (int)MathF.Round(cur);
        if (!Changed(a, (int)max, (int)cap, alarm)) return;
        Set(cur, max, cap, a.ToString(), alarm);
    }
    /// <summary>Traglast „x,y / z kg“.</summary>
    public void SetLoad(float mass, float capacity)
    {
        int a = (int)MathF.Round(mass * 10), b = (int)MathF.Round(capacity);
        bool alarm = mass > capacity;
        if (!Changed(a, b, 0, alarm)) return;
        Set(mass, capacity, capacity, $"{UiStyle.Num(mass, "0.0")} / {b} kg", alarm);
    }

    private static readonly Color Locked = new Color("4a1a14") * new Color(1, 1, 1, 0.9f);
    private static readonly Color Back = new(0.10f, 0.135f, 0.155f, 0.75f);
    private readonly Vector2[] _poly = new Vector2[4], _line = new Vector2[5];
    private Vector2[] Para(float x0, float x1, float h, float slant, float dx)
    {
        _poly[0] = new Vector2(x0 + slant + dx, 0); _poly[1] = new Vector2(x1 + slant + dx, 0); _poly[2] = new Vector2(x1 + dx, h); _poly[3] = new Vector2(x0 + dx, h);
        return _poly;
    }

    public override void _Draw()
    {
        float h = Size.Y, sl = 0f, ix = h + 4, w = Size.X - ix - sl;   // gerade Balken mit Teilstrichen wie die Wertebalken im Ausrüstungsfenster (17.12.)
        if (UiStyle.Icon(_icon) is { } tex)
        {
            DrawRect(new Rect2(0, 0, h, h), new Color(0.10f, 0.135f, 0.155f, 0.75f));
            float pad = h * 0.18f;
            DrawTextureRect(tex, new Rect2(pad, pad, h - 2 * pad, h - 2 * pad), false, _alarm ? UiStyle.Bad : _color.Lightened(0.25f));
        }
        DrawColoredPolygon(Para(0, w, h, sl, ix), Back);
        float fMax = w * Math.Clamp(_max / _cap, 0, 1);
        if (fMax < w) DrawColoredPolygon(Para(fMax, w, h, sl, ix), Locked);
        float f = w * Math.Clamp(_cur / _cap, 0, 1);
        if (f > 0.5f) DrawColoredPolygon(Para(0, f, h, sl, ix), _alarm ? UiStyle.Bad : _color);
        for (int t = 1; t < 10; t++) { float tx = ix + w * t / 10f; DrawLine(new Vector2(tx, h - 4), new Vector2(tx, h - 1), new Color(1, 1, 1, 0.16f)); }
        var pl = Para(0, w, h, sl, ix);
        for (int i = 0; i < 4; i++) _line[i] = pl[i];
        _line[4] = pl[0];
        DrawPolyline(_line, new Color(0, 0, 0, 0.6f), 1);
        int fs = (int)MathF.Max(11, h * 0.62f);
        var font = UiStyle.BodyBold;
        float y = h / 2 + fs * 0.36f;
        DrawString(font, new Vector2(ix + 1 + sl, y + 1), _text, HorizontalAlignment.Right, w - 6, fs, new Color(0, 0, 0, 0.8f));
        DrawString(font, new Vector2(ix + sl, y), _text, HorizontalAlignment.Right, w - 6, fs, UiStyle.Ink);
    }

}

/// <summary>Kompassband: ±90° sichtbar, Himmelsrichtungen, Striche alle 15°, Markierungen mit Entfernung.</summary>
public partial class CompassTape : Control
{
    public float Heading;
    /// <summary>Neu zeichnen nötig (Markierungen geändert).</summary>
    public bool Dirty = true;
    /// <summary>Markierungen, wiederverwendet (LP-5: kein neuer Speicher je Takt oder Bild).</summary>
    public readonly List<CompassMark> Marks = new();
    private static readonly string[] Dir = { "N", "NO", "O", "SO", "S", "SW", "W", "NW" };
    private static readonly string[] Deg = BuildDeg();
    private static string[] BuildDeg() { var a = new string[360]; for (int i = 0; i < 360; i++) a[i] = i.ToString("000") + "°"; return a; }

    // Zeichenpuffer und Beschriftungscache je Platz
    private readonly List<int> _order = new();
    private readonly List<(float a, float b)> _placed = new();
    private readonly List<(int i, float x)> _inView = new();
    private readonly Vector2[] _tri = new Vector2[3], _dia = new Vector2[4];
    private string[] _lbl = new string[8];
    private string[] _lblName = new string[8];
    private int[] _lblDist = new int[8];
    private float[] _lblW = new float[8];

    public CompassTape() { MouseFilter = MouseFilterEnum.Ignore; }

    /// <summary>Übernimmt die Markierungen in die feste Liste und sortiert nach Entfernung (Einfügesortierung, ohne LINQ).</summary>
    public void SetMarks(IList<CompassMark> marks)
    {
        bool same = marks != null && marks.Count == Marks.Count;
        if (same) for (int k = 0; k < Marks.Count; k++) if (!Marks[k].Equals(marks[k])) { same = false; break; }
        if (same) return;
        Marks.Clear();
        if (marks != null) for (int k = 0; k < marks.Count; k++) Marks.Add(marks[k]);
        _order.Clear();
        for (int k = 0; k < Marks.Count; k++)
        {
            int at = _order.Count;
            while (at > 0 && Marks[_order[at - 1]].Meters > Marks[k].Meters) at--;
            _order.Insert(at, k);
        }
        if (_lbl.Length < Marks.Count) { int n = Math.Max(Marks.Count, _lbl.Length * 2); Array.Resize(ref _lbl, n); Array.Resize(ref _lblName, n); Array.Resize(ref _lblDist, n); Array.Resize(ref _lblW, n); }
        Dirty = true;
    }

    /// <summary>Beschriftung „Name 340 m“ / „Name 1,2 km“: nur neu gebaut, wenn sich Name oder gezeigte Zahl ändern.</summary>
    private string Label(int i, out float w)
    {
        var m = Marks[i];
        int d = m.Meters >= 1000 ? -(int)MathF.Round(m.Meters / 100f) : (int)MathF.Round(m.Meters);   // km auf 0,1 genau, sonst m
        if (_lbl[i] == null || d != _lblDist[i] || !ReferenceEquals(_lblName[i], m.Label))
        {
            string t = m.Meters >= 1000 ? $"{UiStyle.Num(m.Meters / 1000f, "0.0")} km" : $"{d} m";
            _lbl[i] = $"{m.Label} {t}"; _lblName[i] = m.Label; _lblDist[i] = d;
            _lblW[i] = UiStyle.Body.GetStringSize(_lbl[i], HorizontalAlignment.Left, -1, 11).X;
        }
        w = _lblW[i];
        return _lbl[i];
    }

    private bool Free(float a0, float b0)
    {
        for (int k = 0; k < _placed.Count; k++) if (a0 < _placed[k].b && b0 > _placed[k].a) return false;
        return true;
    }

    public override void _Draw()
    {
        var r = new Rect2(Vector2.Zero, Size);
        DrawRect(r, new Color(0.10f, 0.135f, 0.155f, 0.72f));
        DrawRect(r, new Color(0.30f, 0.38f, 0.43f, 0.8f), false, 1);
        DrawRect(new Rect2(0, Size.Y - 2, Size.X, 2), new Color(UiStyle.Accent, 0.55f));
        float pxPerDeg = Size.X / 180f, cx = Size.X / 2;
        for (int d = 0; d < 360; d += 15)
        {
            float rel = Rel(d);
            if (MathF.Abs(rel) > 88) continue;
            float x = cx + rel * pxPerDeg;
            bool major = d % 45 == 0;
            DrawLine(new Vector2(x, 2), new Vector2(x, major ? 10 : 6), major ? UiStyle.Dim : UiStyle.Faint * new Color(1, 1, 1, 0.6f));
            if (major)
                DrawString(UiStyle.CondBold, new Vector2(x - 30, 27), Dir[d / 45], HorizontalAlignment.Center, 60, d % 90 == 0 ? 17 : 14, d == 0 ? UiStyle.Accent : UiStyle.Dim);
        }
        // Markierungen: außerhalb des Sichtfelds als Pfeil am Rand; Beschriftungen bleiben im Band und überlappen nicht
        // (wer keinen Platz hat, zeigt nur die Raute, die nächste Markierung hat Vorrang).
        _placed.Clear(); _inView.Clear();
        _placed.Add((cx - 26, cx + 26));   // Gradzahl unten in der Mitte
        int leftN = 0, rightN = 0;
        for (int o = 0; o < _order.Count; o++)
        {
            int i = _order[o];
            var m = Marks[i];
            float rel = Rel(m.BearingDeg);
            if (MathF.Abs(rel) > 86)
            {
                int n = rel < 0 ? leftN++ : rightN++;
                float ex = rel < 0 ? 8 + n * 10 : Size.X - 8 - n * 10;
                float d = rel < 0 ? -1 : 1;
                _tri[0] = new Vector2(ex + 4 * d, 38); _tri[1] = new Vector2(ex - 3 * d, 33); _tri[2] = new Vector2(ex - 3 * d, 43);
                DrawColoredPolygon(_tri, m.Color);
                _placed.Add((ex - 6, ex + 6));
                continue;
            }
            float x = cx + rel * pxPerDeg;
            _dia[0] = new Vector2(x, 33); _dia[1] = new Vector2(x + 5, 38); _dia[2] = new Vector2(x, 43); _dia[3] = new Vector2(x - 5, 38);
            DrawColoredPolygon(_dia, m.Color);
            _placed.Add((x - 5, x + 5));
            _inView.Add((i, x));
        }
        for (int v = 0; v < _inView.Count; v++)
        {
            var (i, x) = _inView[v];
            string label = Label(i, out float w);
            for (int side = 0; side < 2; side++)
            {
                float lx = side == 0 ? x + 8 : x - 8 - w;
                float a0 = lx - 1, b0 = lx + w + 1;
                if (lx < 4 || lx + w > Size.X - 4 || !Free(a0, b0)) continue;
                _placed.Add((a0, b0));
                DrawString(UiStyle.Body, new Vector2(lx, 43), label, HorizontalAlignment.Left, -1, 11, Marks[i].Color);
                break;
            }
        }
        _tri[0] = new Vector2(cx - 6, Size.Y); _tri[1] = new Vector2(cx + 6, Size.Y); _tri[2] = new Vector2(cx, Size.Y - 8);
        DrawColoredPolygon(_tri, UiStyle.Ink);
        DrawString(UiStyle.BodyBold, new Vector2(cx - 30, Size.Y - 10), Deg[(int)MathF.Round(Heading) % 360], HorizontalAlignment.Center, 60, 11, UiStyle.Faint);
    }

    private float Rel(float deg) { float d = deg - Heading; d = (d % 360 + 540) % 360 - 180; return d; }
}
