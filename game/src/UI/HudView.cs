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
        p.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0.10f, 0.135f, 0.155f, alpha), new Color(0.30f, 0.38f, 0.43f, 0.8f), 1, 3, pad));
        return p;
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
        _perfBox = At(_root, Glass(6, 0.45f), 24, 240, LayoutPreset.TopRight);
        _perf = UiStyle.Text("", 12, new Color("a8b5a2"));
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
    public void SetMarkers(IList<CompassMark> marks) => _compass.Marks = marks?.ToList() ?? new();

    public void UpdateHud(double now, float dt, Player p, string clock, string place, string compass, string warn, string prompt, float search)
    {
        for (int k = _msgList.Count - 1; k >= 0; k--)
            if (_msgList[k].until < now) { _msgList[k].c.QueueFree(); _msgList.RemoveAt(k); }
        _hurt.Color = new Color(0.45f, 0, 0, MathF.Max(0, _hurt.Color.A - dt * 0.6f));
        _clock.Text = clock ?? ""; _place.Text = place ?? "";
        _compass.Heading = ((-p.Yaw) * 180f / MathF.PI % 360 + 360) % 360;
        _compass.QueueRedraw();
        _warn.Text = warn ?? ""; _warn.Visible = !string.IsNullOrEmpty(warn);
        _prompt.Text = prompt ?? "";
        _search.Visible = search > 0; _search.Value = search;

        var s = p.Surv;
        _hp.Set(s.Health, s.HealthMax, 100, $"{s.Health:0} / {s.HealthMax:0}");
        _st.Set(s.Stamina, s.StaminaMax, s.StaminaMaxBase, $"{s.Stamina:0} / {s.StaminaMax:0}");
        _food.Set(s.Food, 100, 100, $"{s.Food:0}", s.Food < 20);
        _water.Set(s.Water, 100, 100, $"{s.Water:0}", s.Water < 20);
        var inv = p.Inv;
        _load.Set(inv.Mass, inv.Capacity, inv.Capacity, $"{UiStyle.Num(inv.Mass, "0.0")} / {inv.Capacity:0} kg", inv.Mass > inv.Capacity);

        UpdateEffects(p);

        for (int k = 0; k < _quick.Count; k++)
        {
            var id = k < p.Quick.Length ? p.Quick[k] : null;
            _quick[k].Set(id, id == null ? 0 : inv.Count(id));
            _quick[k].CountText = id != null && inv.Count(id) <= 1 ? inv.Count(id).ToString() : null;
            _quick[k].Dim = id != null && inv.Count(id) == 0;
        }

        var w = Craft.WeaponOf(inv, p.Held);
        var best = w == null ? null : inv.Best(w);
        _weaponIcon.Texture = w == null ? UiStyle.Icon("person") : UiStyle.ItemPic(w) ?? UiStyle.Icon(UiItems.Icon(w));
        _weaponIcon.Modulate = best != null ? UiStyle.QualityFg[Math.Clamp(best.Q, 0, 6)] : UiStyle.Dim;
        _weaponName.Text = w == null ? "Fäuste" : UiItems.Name(w);
        _weaponInfo.Text = best == null ? $"Schaden {Craft.Damage(inv, p.Held):0}" : $"{Inventory.QualityName(best.Q)} · Zustand {best.Cond * 100:0} % · Schaden {Craft.Damage(inv, p.Held):0}";
        _weaponInfo.AddThemeColorOverride("font_color", best != null && best.Cond < 0.25f ? UiStyle.Bad : UiStyle.Dim);
    }

    /// <summary>Zustandsquadrate: Symbol im Quadrat, links Name und Restzeit bzw. Behandlung.</summary>
    private void UpdateEffects(Player p)
    {
        var s = p.Surv;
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
            var tv = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; tv.AddThemeConstantOverride("separation", -3);
            var n = Shadowed(UiStyle.Text(name, 15, UiStyle.Ink, UiStyle.CondBold)); n.HorizontalAlignment = HorizontalAlignment.Right; tv.AddChild(n);
            var t = Shadowed(UiStyle.Text(time, 13, c)); t.HorizontalAlignment = HorizontalAlignment.Right; tv.AddChild(t);
            row.AddChild(tv);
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

    private static Vector2[] Para(float x0, float x1, float h, float slant) => new[] { new Vector2(x0 + slant, 0), new Vector2(x1 + slant, 0), new Vector2(x1, h), new Vector2(x0, h) };

    public override void _Draw()
    {
        float h = Size.Y, sl = h * 0.35f, ix = h + 4, w = Size.X - ix - sl;
        if (UiStyle.Icon(_icon) is { } tex)
        {
            DrawRect(new Rect2(0, 0, h, h), new Color(0.10f, 0.135f, 0.155f, 0.75f));
            float pad = h * 0.18f;
            DrawTextureRect(tex, new Rect2(pad, pad, h - 2 * pad, h - 2 * pad), false, _alarm ? UiStyle.Bad : _color.Lightened(0.25f));
        }
        DrawColoredPolygon(Shift(Para(0, w, h, sl), ix), new Color(0.10f, 0.135f, 0.155f, 0.75f));
        float fMax = w * Math.Clamp(_max / _cap, 0, 1);
        if (fMax < w) DrawColoredPolygon(Shift(Para(fMax, w, h, sl), ix), new Color("4a1a14") * new Color(1, 1, 1, 0.9f));
        float f = w * Math.Clamp(_cur / _cap, 0, 1);
        if (f > 0.5f) DrawColoredPolygon(Shift(Para(0, f, h, sl), ix), _alarm ? UiStyle.Bad : _color);
        DrawPolyline(Close(Shift(Para(0, w, h, sl), ix)), new Color(0, 0, 0, 0.6f), 1);
        int fs = (int)MathF.Max(11, h * 0.62f);
        var font = UiStyle.BodyBold;
        float y = h / 2 + fs * 0.36f;
        DrawString(font, new Vector2(ix + 1 + sl, y + 1), _text, HorizontalAlignment.Right, w - 6, fs, new Color(0, 0, 0, 0.8f));
        DrawString(font, new Vector2(ix + sl, y), _text, HorizontalAlignment.Right, w - 6, fs, UiStyle.Ink);
    }

    private static Vector2[] Shift(Vector2[] p, float dx) { for (int i = 0; i < p.Length; i++) p[i].X += dx; return p; }
    private static Vector2[] Close(Vector2[] p) => p.Append(p[0]).ToArray();
}

/// <summary>Kompassband: ±90° sichtbar, Himmelsrichtungen, Striche alle 15°, Markierungen mit Entfernung.</summary>
public partial class CompassTape : Control
{
    public float Heading;
    public List<CompassMark> Marks = new();
    private static readonly string[] Dir = { "N", "NO", "O", "SO", "S", "SW", "W", "NW" };

    public CompassTape() { MouseFilter = MouseFilterEnum.Ignore; }

    public override void _Draw()
    {
        var r = new Rect2(Vector2.Zero, Size);
        DrawRect(r, new Color(0.10f, 0.135f, 0.155f, 0.72f));
        DrawRect(r, new Color(0.30f, 0.38f, 0.43f, 0.8f), false, 1);
        float pxPerDeg = Size.X / 180f, cx = Size.X / 2;
        for (int d = 0; d < 360; d += 15)
        {
            float rel = Rel(d);
            if (MathF.Abs(rel) > 88) continue;
            float x = cx + rel * pxPerDeg;
            bool major = d % 45 == 0;
            DrawLine(new Vector2(x, 2), new Vector2(x, major ? 10 : 6), major ? UiStyle.Dim : UiStyle.Faint * new Color(1, 1, 1, 0.6f));
            if (major)
            {
                string t = Dir[d / 45];
                DrawString(UiStyle.CondBold, new Vector2(x - 30, 27), t, HorizontalAlignment.Center, 60, d % 90 == 0 ? 17 : 14, d == 0 ? UiStyle.Accent : UiStyle.Dim);
            }
        }
        // Markierungen: außerhalb des Sichtfelds als Pfeil am Rand; Beschriftungen bleiben im Band und überlappen nicht
        // (wer keinen Platz hat, zeigt nur die Raute, die nächste Markierung hat Vorrang).
        var placed = new List<(float a, float b)> { (cx - 26, cx + 26) };   // Gradzahl unten in der Mitte
        int leftN = 0, rightN = 0;
        var inView = new List<(CompassMark m, float x)>();
        foreach (var m in Marks.OrderBy(m => m.Meters))
        {
            float rel = Rel(m.BearingDeg);
            if (MathF.Abs(rel) > 86)
            {
                int n = rel < 0 ? leftN++ : rightN++;
                float ex = rel < 0 ? 8 + n * 10 : Size.X - 8 - n * 10;
                float d = rel < 0 ? -1 : 1;
                DrawColoredPolygon(new[] { new Vector2(ex + 4 * d, 38), new Vector2(ex - 3 * d, 33), new Vector2(ex - 3 * d, 43) }, m.Color);
                placed.Add((ex - 6, ex + 6));
                continue;
            }
            float x = cx + rel * pxPerDeg;
            DrawColoredPolygon(new[] { new Vector2(x, 33), new Vector2(x + 5, 38), new Vector2(x, 43), new Vector2(x - 5, 38) }, m.Color);
            placed.Add((x - 5, x + 5));
            inView.Add((m, x));
        }
        foreach (var (m, x) in inView)
        {
            string t = m.Meters >= 1000 ? $"{UiStyle.Num(m.Meters / 1000f, "0.0")} km" : $"{m.Meters:0} m";
            string label = $"{m.Label} {t}";
            float w = UiStyle.Body.GetStringSize(label, HorizontalAlignment.Left, -1, 11).X;
            foreach (float lx in new[] { x + 8, x - 8 - w })
            {
                float a0 = lx - 1, b0 = lx + w + 1;
                if (lx < 4 || lx + w > Size.X - 4 || placed.Any(p => a0 < p.b && b0 > p.a)) continue;
                placed.Add((a0, b0));
                DrawString(UiStyle.Body, new Vector2(lx, 43), label, HorizontalAlignment.Left, -1, 11, m.Color);
                break;
            }
        }
        DrawColoredPolygon(new[] { new Vector2(cx - 6, Size.Y), new Vector2(cx + 6, Size.Y), new Vector2(cx, Size.Y - 8) }, UiStyle.Ink);
        DrawString(UiStyle.BodyBold, new Vector2(cx - 30, Size.Y - 10), $"{Heading:000}°", HorizontalAlignment.Center, 60, 11, UiStyle.Faint);
    }

    private float Rel(float deg) { float d = deg - Heading; d = (d % 360 + 540) % 360 - 180; return d; }
}
