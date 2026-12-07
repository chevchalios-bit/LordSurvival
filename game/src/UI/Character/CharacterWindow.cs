using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI.Character;

/// <summary>Ein Ausrüstungsplatz. ItemId null = leer. Hint erklärt leere oder noch fehlende Plätze.</summary>
public sealed record EquipSlotView(string Name, string Icon, string ItemId = null, int Q = 0, float Cond = -1, string Hint = "");

public interface ICharacterHost
{
    string Name { get; }
    /// <summary>Stufe; 0 = noch kein Stufensystem (Kopf ohne Erfahrung).</summary>
    int Level { get; }
    float XpFrac { get; }
    string XpText { get; }
    /// <summary>Zehn Plätze: 0–4 links (Kopf, Augen, Oberkörper, Hände, Rucksack), 5–9 rechts (Unterhemd, Weste, Beine, Füße, Uhr).</summary>
    IReadOnlyList<EquipSlotView> Slots { get; }
    IReadOnlyList<(string icon, string name, string value)> Protection { get; }
    IReadOnlyList<(string name, string value, Color? color)> Stats { get; }
    IReadOnlyList<(string text, Color color)> Effects { get; }
    /// <summary>Gegenstand auf Platz legen bzw. abnehmen. Rückgabe Fehlermeldung oder null.</summary>
    string Wear(InvEntry e, int slot);
    string Unequip(int slot);
}

/// <summary>
/// Charakter und Ausrüstung nach Tafel 7d (Lord 6.12. 11:50), Aufbau wie CharacterFrameWindow im Vorbild:
/// links Name und Stufe, Figur mit je fünf Ausrüstungsplätzen links und rechts, darunter Schutzwerte; Mitte Werte und
/// Wirkungen; rechts der Rucksack. Ziehen aus dem Rucksack auf einen Platz legt an, Rechtsklick nimmt ab. Taste C.
/// </summary>
public partial class CharacterWindow : UiWindow
{
    private readonly IUiHost _host;
    private readonly ICharacterHost _ch;
    private InventoryPanel _inv;
    private VBoxContainer _left, _mid;

    public CharacterWindow(IUiHost host, ICharacterHost ch) : base(host.Close)
    {
        _host = host; _ch = ch;
        CloseKeys = new[] { Key.C, Key.Tab };
        BuildFrame("person", "Charakter und Ausrüstung", "Esc / C schließen");
        var lp = UiStyle.PanelBox(14);
        lp.CustomMinimumSize = new Vector2(560, 0);
        _left = new VBoxContainer();
        _left.AddThemeConstantOverride("separation", 10);
        lp.AddChild(_left);
        Body.AddChild(lp);
        var mp = UiStyle.PanelBox(14);
        mp.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _mid = new VBoxContainer();
        _mid.AddThemeConstantOverride("separation", 0);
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

    private void Refresh()
    {
        ClearChildren(_left);
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 12);
        if (_ch.Level > 0)
        {
            var lv = new PanelContainer { CustomMinimumSize = new Vector2(54, 54) };
            lv.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color(0, 0, 0, 0.2f), UiStyle.Accent, 2, 2, 0));
            var ll = UiStyle.Text(_ch.Level.ToString(), 26, UiStyle.Ink, UiStyle.CondBold); ll.HorizontalAlignment = HorizontalAlignment.Center; ll.VerticalAlignment = VerticalAlignment.Center;
            lv.AddChild(ll);
            head.AddChild(lv);
        }
        var nv = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        nv.AddThemeConstantOverride("separation", 2);
        nv.AddChild(UiStyle.Head(_ch.Name, 24));
        nv.AddChild(UiStyle.Text(_ch.Level > 0 ? _ch.XpText : "Stufen und Erfahrung kommen mit Kapitel 07", 13, UiStyle.Faint));
        if (_ch.Level > 0) { var b = Bar(_ch.XpFrac, UiStyle.Gold, 5); b.CustomMinimumSize = new Vector2(280, 5); nv.AddChild(b); }
        head.AddChild(nv);
        _left.AddChild(head);

        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(EquipColumn(0));
        row.AddChild(Figure());
        row.AddChild(EquipColumn(5));
        _left.AddChild(row);

        _left.AddChild(UiStyle.Head("Schutz", 14, UiStyle.Dim));
        var g = new GridContainer { Columns = 4 };
        g.AddThemeConstantOverride("h_separation", 4);
        foreach (var (icon, name, value) in _ch.Protection)
        {
            var p = new PanelContainer { CustomMinimumSize = new Vector2(128, 66) };
            p.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.SlotBg, UiStyle.Line, 1, 2, 6));
            var v = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            v.AddThemeConstantOverride("separation", 0);
            v.AddChild(new TextureRect { Texture = UiStyle.Icon(icon), CustomMinimumSize = new Vector2(20, 20), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = UiStyle.Dim });
            var n = UiStyle.Text(name, 12, UiStyle.Faint); n.HorizontalAlignment = HorizontalAlignment.Center; v.AddChild(n);
            var val = UiStyle.Text(value, 16, UiStyle.Ink, UiStyle.BodyBold); val.HorizontalAlignment = HorizontalAlignment.Center; v.AddChild(val);
            p.AddChild(v);
            g.AddChild(p);
        }
        _left.AddChild(g);

        ClearChildren(_mid);
        _mid.AddChild(UiStyle.Head("Werte", 16, UiStyle.Dim));
        _mid.AddChild(UiStyle.Gap(0, 6));
        foreach (var (n, v, c) in _ch.Stats) _mid.AddChild(Row(n, v, c, null, 32));
        _mid.AddChild(UiStyle.Gap(0, 14));
        _mid.AddChild(UiStyle.Head("Wirkungen", 16, UiStyle.Dim));
        _mid.AddChild(UiStyle.Gap(0, 6));
        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", 4); flow.AddThemeConstantOverride("v_separation", 4);
        if (_ch.Effects.Count == 0) flow.AddChild(UiStyle.Text("keine", 14, UiStyle.Faint));
        foreach (var (text, color) in _ch.Effects)
        {
            var p = new PanelContainer();
            var sb = UiStyle.Box(UiStyle.SlotBg, color, 0, 0, 6);
            sb.BorderWidthLeft = 3;
            p.AddThemeStyleboxOverride("panel", sb);
            p.AddChild(UiStyle.Text(text, 13));
            flow.AddChild(p);
        }
        _mid.AddChild(flow);
        _inv.Refresh();
    }

    private Control Figure()
    {
        var f = new PanelContainer { CustomMinimumSize = new Vector2(200, 448) };
        f.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Well, UiStyle.Well, 0, 3, 10));
        var v = new VBoxContainer();
        f.AddChild(v);
        var tr = new TextureRect { Texture = UiStyle.Icon("person"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = new Color("566872"), MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ExpandFill };
        v.AddChild(tr);
        var l = UiStyle.Text("Spielermodell folgt (Master v18)", 12, UiStyle.Faint);
        l.HorizontalAlignment = HorizontalAlignment.Center;
        v.AddChild(l);
        return f;
    }

    private Control EquipColumn(int from)
    {
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 4);
        for (int k = from; k < from + 5 && k < _ch.Slots.Count; k++)
        {
            var e = _ch.Slots[k];
            var cell = new VBoxContainer();
            cell.AddThemeConstantOverride("separation", 1);
            var s = new EquipCell(76) { Tag = "equip", Index = k, Dashed = e.ItemId == null, CanDrag = e.ItemId != null, Ghost = e.ItemId == null ? UiStyle.Icon(e.Icon) : null };
            s.Set(e.ItemId, e.ItemId == null ? 0 : 1, e.Q, e.Cond);
            s.TooltipText = e.ItemId == null ? $"{e.Name}: leer" + (e.Hint.Length > 0 ? $"\n{e.Hint}" : "") : $"{UiItems.Name(e.ItemId)}\nRechtsklick: abnehmen";
            int kk = k;
            s.Accepts = d => d.From?.Tag == "inv";
            s.Dropped = d => TryEquip(_inv.Current?.Id == d.Id ? _inv.Current : new InvEntry(d.Id, 1, null), kk);
            s.Clicked = (_, mb, shift) => { if ((mb == MouseButton.Right || shift) && e.ItemId != null) Do(_ch.Unequip(kk), "ausziehen", e.ItemId); };
            cell.AddChild(s);
            var n = UiStyle.Text(e.Name, 11, e.ItemId == null ? new Color("566872") : UiStyle.Faint);
            n.HorizontalAlignment = HorizontalAlignment.Center;
            cell.AddChild(n);
            v.AddChild(cell);
        }
        return v;
    }

    private sealed partial class EquipCell : Slot
    {
        public Texture2D Ghost;
        public EquipCell(float s) : base(s) { }
        public override void _Draw()
        {
            base._Draw();
            if (Ghost != null) { float s = Size.X * 0.46f; DrawTextureRect(Ghost, new Rect2((Size.X - s) / 2, (Size.Y - s) / 2, s, s), false, new Color(1, 1, 1, 0.18f)); }
        }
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
