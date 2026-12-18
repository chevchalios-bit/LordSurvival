using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI.Character;

/// <summary>Ein Ausrüstungsplatz. ItemId null = leer. Hint erklärt leere oder noch fehlende Plätze.</summary>
public sealed record EquipSlotView(string Name, string Icon, string ItemId = null, int Q = 0, float Cond = -1, string Hint = "");

/// <summary>Ein Wertebalken (Name, Anzeigetext, Füllung 0–1, Farbe).</summary>
public sealed record BarView(string Name, string Value, float Frac, Color Color);

/// <summary>Magazin in der Leiste: Füllung/Größe; Id null = leer.</summary>
public sealed record MagView(string Id, int Cur, int Max);

public interface ICharacterHost
{
    string Name { get; }
    /// <summary>Stufe; 0 = noch kein Stufensystem (Kopf ohne Erfahrung).</summary>
    int Level { get; }
    float XpFrac { get; }
    string XpText { get; }
    /// <summary>Sechs Kleidungsplätze, Platznummer 0–5: Kopf, Maske, Brust, Gürtel, Hose, Schuhe.</summary>
    IReadOnlyList<EquipSlotView> Clothes { get; }
    /// <summary>Fünf Waffenplätze, Platznummer 10–14: Haupt-, Zweitwaffe, Pistole, Nahkampf, Werkzeug (Tasten 1–5).</summary>
    IReadOnlyList<EquipSlotView> Weapons { get; }
    /// <summary>Gürtelplätze 6–0 (fünf Stück, Platznummer 20–24).</summary>
    IReadOnlyList<EquipSlotView> Quick { get; }
    /// <summary>Magazinleiste: nur Anzeige der Munition der Waffen, keine eigenen Gegenstände (Scavenger-Regel 11.12.).</summary>
    IReadOnlyList<MagView> Mags { get; }
    /// <summary>Rucksack (Platznummer 30) und Taschen Weste, Gürteltasche, Schulter, Medizin (31–34).</summary>
    IReadOnlyList<EquipSlotView> Bags { get; }
    /// <summary>Schutz links: Rüstung, Kälte, Hitze, Körper-, Außentemperatur.</summary>
    IReadOnlyList<BarView> Protection { get; }
    /// <summary>Werte rechts: Gesundheit, Ausdauer, Sättigung, Wasser, Traglast.</summary>
    IReadOnlyList<BarView> Vitals { get; }
    IReadOnlyList<(string text, Color color)> Effects { get; }
    /// <summary>Gegenstand auf Platz legen bzw. abnehmen. Rückgabe Fehlermeldung oder null.</summary>
    string Wear(InvEntry e, int slot);
    string Unequip(int slot);
}

/// <summary>
/// Ausrüstung im Muster Lords vom 17.12. (Layout nach seinem Referenzbild, Optik unser Schiefer-UI): schmale Mitteltafel mit
/// Haupt- und Zweitwaffe als hohe Seitenplätze, Kopf, Maske, Brust, Gürtel, Hose, Schuhe in der Mitte, Waffen 3–5, Schnellzugriff 6–0,
/// Magazinleiste und Wertebalken; links Rucksack und Taschen; rechts der Rucksackinhalt. Ziehen legt an, Rechtsklick nimmt ab. Taste P.
/// </summary>
public partial class CharacterWindow : UiWindow
{
    private readonly IUiHost _host;
    private readonly ICharacterHost _ch;
    private InventoryPanel _inv;
    private VBoxContainer _bags, _mid;

    public const int ClothesCount = 6, WeaponCount = 5, QuickCount = 5, BagCount = 5, BarCount = 5;

    /// <summary>Prüft, ob der Host alle Plätze des Musters liefert (Kopf, Maske, Brust, Gürtel, Hose, Schuhe; Waffen 1–5; Gürtel 6–0; Rucksack + 4 Taschen). Null = in Ordnung.</summary>
    public static string Validate(ICharacterHost h)
    {
        if (h.Clothes.Count != ClothesCount) return $"Kleidungsplätze {h.Clothes.Count} statt {ClothesCount}";
        if (h.Weapons.Count != WeaponCount) return $"Waffenplätze {h.Weapons.Count} statt {WeaponCount}";
        if (h.Quick.Count != QuickCount) return $"Schnellzugriff {h.Quick.Count} statt {QuickCount}";
        if (h.Bags.Count != BagCount) return $"Taschen {h.Bags.Count} statt {BagCount}";
        if (h.Protection.Count != BarCount || h.Vitals.Count != BarCount) return "Wertebalken: je fünf links und rechts";
        foreach (var m in h.Mags) if (m.Id != null && (m.Cur < 0 || m.Cur > m.Max)) return $"Magazin {m.Cur}/{m.Max} ungültig";
        return null;
    }

    public CharacterWindow(IUiHost host, ICharacterHost ch) : base(host.Close)
    {
        _host = host; _ch = ch;
        CloseKeys = new[] { Key.P, Key.Tab };
        BuildFrame("person", "Ausrüstung", "Esc / P schließen");
        Body.Alignment = BoxContainer.AlignmentMode.Center;   // Bild-QS 17.12.: Inhalt mittig, nicht links angeschlagen
        _bags = new VBoxContainer { CustomMinimumSize = new Vector2(150, 0) };
        _bags.AddThemeConstantOverride("separation", 8);
        Body.AddChild(_bags);
        var mp = UiStyle.PanelBox(10);
        mp.CustomMinimumSize = new Vector2(600, 0);
        _mid = new VBoxContainer();
        _mid.AddThemeConstantOverride("separation", 4);
        mp.AddChild(_mid);
        Body.AddChild(mp);
        _inv = new InventoryPanel(host)
        {
            Selected = _ => { },
            Quick = e => { TryEquip(e, -1); return true; },
            MenuActions = e => ItemMenu.For(host, e, n => Do(n), null, new List<InfoAction> { new("Anziehen", "Umschalt", () => TryEquip(e, -1), true), null }),
            ExternalDrop = d => { if (d.From?.Tag == "equip") Do(_ch.Unequip(d.From.Index), "ausziehen", d.Id); },
        };
        Body.AddChild(_inv);
    }

    public override void _Ready() { base._Ready(); Refresh(); }
    // wiederverwendet: Inhalt neu lesen, auf 2 Bilder verteilt (Release-Messung 17.12.: erstes Öffnen 14,1 ms, Grenze 13,99)
    protected override int ReopenSteps => 2;
    protected override void OnReopenStep(int step) { if (step == 0) RefreshSlots(); else _inv.Refresh(); }

    private void Refresh() { RefreshSlots(); _inv.Refresh(); }

    private void RefreshSlots()
    {
        ClearChildren(_bags);
        _bags.AddChild(Section("Rucksack"));
        _bags.AddChild(Cell(_ch.Bags[0], 30, 150, 86));
        _bags.AddChild(Section("Taschen"));
        for (int k = 1; k < _ch.Bags.Count; k++) _bags.AddChild(Cell(_ch.Bags[k], 30 + k, 150, 100));

        ClearChildren(_mid);
        var top = new HBoxContainer { CustomMinimumSize = new Vector2(0, 322) };
        top.AddThemeConstantOverride("separation", 6);
        top.AddChild(Cell(_ch.Weapons[0], 10, 130, 0, "1"));
        var col = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        col.AddThemeConstantOverride("separation", 6);
        var kopf = new HBoxContainer { CustomMinimumSize = new Vector2(0, 56) };
        kopf.AddThemeConstantOverride("separation", 6);
        kopf.AddChild(Cell(_ch.Clothes[0], 0, 0, 56)); kopf.AddChild(Cell(_ch.Clothes[1], 1, 0, 56));
        col.AddChild(kopf);
        col.AddChild(Cell(_ch.Clothes[2], 2, 0, 0, null, true));
        col.AddChild(Cell(_ch.Clothes[3], 3, 0, 40));
        col.AddChild(Cell(_ch.Clothes[4], 4, 0, 54));
        col.AddChild(Cell(_ch.Clothes[5], 5, 0, 54));
        top.AddChild(col);
        top.AddChild(Cell(_ch.Weapons[1], 11, 130, 0, "2"));
        _mid.AddChild(top);

        var w = new HBoxContainer { CustomMinimumSize = new Vector2(0, 60) };
        w.AddThemeConstantOverride("separation", 6);
        for (int k = 2; k < 5; k++) { var c = Cell(_ch.Weapons[k], 10 + k, 0, 60, (k + 1).ToString()); c.SizeFlagsHorizontal = SizeFlags.ExpandFill; w.AddChild(c); }
        _mid.AddChild(w);

        _mid.AddChild(Section("Schnellzugriff", UiStyle.Accent));
        var q = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        q.AddThemeConstantOverride("separation", 6);
        for (int k = 0; k < _ch.Quick.Count; k++) q.AddChild(Cell(_ch.Quick[k], 20 + k, 58, 58, "67890"[k % 5].ToString()));
        _mid.AddChild(q);

        var m = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        m.AddThemeConstantOverride("separation", 6);
        foreach (var mag in _ch.Mags)
        {
            var s = new Slot(52) { CustomMinimumSize = new Vector2(52, 66), CanDrag = false, MouseFilter = MouseFilterEnum.Pass, Ghost = UiStyle.Icon("magazin"), GhostScale = 0.62f };
            if (mag.Id != null) { s.CountText = $"{mag.Cur}/{mag.Max}"; s.CountColor = mag.Cur == 0 ? UiStyle.Bad : UiStyle.Bright; s.GhostColor = new Color(0.86f, 0.92f, 0.95f, 0.95f); s.Quality = 0; s.Dim = mag.Cur == 0; }
            s.TooltipText = mag.Id == null ? "Magazinplatz frei" : $"{UiItems.Name(mag.Id)}: {mag.Cur} von {mag.Max}";
            m.AddChild(s);
        }
        _mid.AddChild(m);

        _mid.AddChild(Section("Zustand"));
        var g = new HBoxContainer();
        g.AddThemeConstantOverride("separation", 24);
        g.AddChild(BarList(_ch.Protection)); g.AddChild(BarList(_ch.Vitals));
        _mid.AddChild(g);
        if (_ch.Effects.Count > 0)
        {
            var flow = new HFlowContainer();
            flow.AddThemeConstantOverride("h_separation", 4);
            foreach (var (text, color) in _ch.Effects)
            {
                var p = new PanelContainer();
                var sb = UiStyle.Box(UiStyle.SlotBg, color, 0, 0, 5); sb.BorderWidthLeft = 3;
                p.AddThemeStyleboxOverride("panel", sb);
                p.AddChild(UiStyle.Text(text, 13));
                flow.AddChild(p);
            }
            _mid.AddChild(flow);
        }
    }

    private static Control Section(string text, Color? c = null)
    {
        var h = new HBoxContainer();
        h.AddThemeConstantOverride("separation", 8);
        var l = UiStyle.Head(text, 13, c ?? UiStyle.Dim);
        h.AddChild(l);
        h.AddChild(new ColorRect { Color = UiStyle.Line, CustomMinimumSize = new Vector2(0, 1), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        return h;
    }

    private static Control BarList(IReadOnlyList<BarView> bars)
    {
        var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        v.AddThemeConstantOverride("separation", 1);
        foreach (var b in bars)
        {
            var row = new HBoxContainer();
            var n = UiStyle.Text(b.Name, 14, UiStyle.Dim); n.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(n);
            row.AddChild(UiStyle.Text(b.Value, 14, UiStyle.Ink, UiStyle.BodyBold));
            v.AddChild(row);
            v.AddChild(Bar(b.Frac, b.Color, 6));
            v.AddChild(UiStyle.Gap(0, 1));
        }
        return v;
    }

    /// <summary>Ein Ausrüstungsplatz mit Platznummer-Kachel; w/h 0 = füllt die Fläche.</summary>
    private Control Cell(EquipSlotView e, int slot, float w, float h, string tag = null, bool grow = false)
    {
        var s = new Slot(40) { Tag = "equip", Index = slot, Dashed = false, CanDrag = e.ItemId != null, Caption = e.ItemId == null ? e.Name : null, Ghost = e.ItemId == null ? UiStyle.Icon(e.Icon) : null, GhostScale = 0.46f };
        s.CustomMinimumSize = new Vector2(w, h);
        s.SizeFlagsHorizontal = SizeFlags.ExpandFill; s.SizeFlagsVertical = (h == 0 || grow) ? SizeFlags.ExpandFill : SizeFlags.Fill;
        if (w > 0 && w <= 150) s.SizeFlagsHorizontal = SizeFlags.Fill;
        s.Set(e.ItemId, e.ItemId == null ? 0 : 1, e.Q, e.Cond);
        s.TooltipText = e.ItemId == null ? $"{e.Name}: leer" + (e.Hint.Length > 0 ? $"\n{e.Hint}" : "") : $"{UiItems.Name(e.ItemId)}\nRechtsklick: abnehmen";
        s.Accepts = d => d.From?.Tag == "inv";
        s.Dropped = d => TryEquip(_inv.Current?.Id == d.Id ? _inv.Current : new InvEntry(d.Id, 1, null), slot);
        s.Clicked = (_, mb, shift) => { if ((mb == MouseButton.Right || shift) && e.ItemId != null) Do(_ch.Unequip(slot), "ausziehen", e.ItemId); };
        if (tag != null)
        {
            var t = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, Position = new Vector2(0, 0) };
            var sb = UiStyle.Box(new Color(0.05f, 0.07f, 0.08f, 0.92f), UiStyle.Line, 1, 0, 3); t.AddThemeStyleboxOverride("panel", sb);
            t.AddChild(UiStyle.Text(tag, 14, UiStyle.Bright, UiStyle.CondBold));
            s.AddChild(t);
        }
        return s;
    }

    private void TryEquip(InvEntry e, int slot)
    {
        if (e == null) return;
        Do(_ch.Wear(e, slot), "anziehen", e.Id);
    }

    private void Do(string err, string sound = null, string id = null)
    {
        if (sound != null) UiSound.Play(err == null ? sound : "fehler", err == null ? UiSound.WearArt(id) : null);
        if (err != null) _host.Message(err);
        Refresh();
    }
}
