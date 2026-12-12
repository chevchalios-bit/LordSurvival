using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI;

/// <summary>Ein Fach der Rucksackansicht: Stapel eines Gegenstands oder ein einzelnes haltbares Stück.</summary>
public sealed record InvEntry(string Id, int Count, Durable Dur);

/// <summary>
/// Rechte Spalte wie im Vorbild: Werkzeugleiste (Filter, Suche, Sortieren), Raster mit 6 Spalten, Schnellleiste,
/// Fußzeile Tauschmarken und Traglast. Die Spielregeln bleiben im Inventar; das Raster ist nur eine Ansicht der Mengen.
/// </summary>
public partial class InventoryPanel : PanelContainer
{
    public const int Cols = 8, MinRows = 8, LockedRows = 2;
    public const float Cell = 48, Gap = 2, Step = Cell + Gap;
    /// <summary>Rasterbelegung (Master v19 S19.2): Gegenstände belegen B×H Felder. Die Mengen bleiben im Inventar, das Raster ist deren Lage (gilt für die Sitzung).</summary>
    public static readonly GridInventory Layout = new(Cols, 8, 12);
    private bool _dragRot;
    private int _overflow;
    private Label _warn;
    private HBoxContainer _modRow, _gearRow;
    private Label _modHead;
    private readonly Dictionary<Slot, GridInventory.Placed> _map = new();

    /// <summary>Reihenfolge der Gegenstände im Raster (Ziehen ordnet um). Gilt für die Sitzung; Speichern übernimmt später das Spiel.</summary>
    public static readonly List<string> Order = new();
    private static string _filter = "Alle";
    private static string _search = "";

    private readonly IUiHost _host;
    private Board _board;
    private readonly List<Slot> _slots = new();
    private readonly List<Slot> _quick = new();
    private readonly Dictionary<string, Button> _filterBtns = new();
    private Label _money, _load;
    private LineEdit _searchBox;

    public Action<InvEntry> Selected;
    /// <summary>Rechtsklick / Umschalt-Klick (z. B. „in die Station legen“). Gibt true zurück, wenn behandelt.</summary>
    public Func<InvEntry, bool> Quick;
    /// <summary>Ablage aus einem fremden Fach (Stationsausgabe, Bestand).</summary>
    public Action<SlotDrag> ExternalDrop;
    /// <summary>Befehle fürs Rechtsklick-Menü (Lord 6.12.); null = Rechtsklick wirkt wie Umschalt+Klick.</summary>
    public Func<InvEntry, List<InfoAction>> MenuActions;
    public InvEntry Current;

    public InventoryPanel(IUiHost host)
    {
        _host = host;
        AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Panel, UiStyle.PanelBorder, 1, 3, 12));
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 8);
        AddChild(v);

        var head = new HBoxContainer();
        var t = UiStyle.Head("Inventar", 22); t.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(t);
        // Knopfleiste wie im Vorbild: Sortieren, Suchen, Ablegen (orange), A–Z, Sperren
        head.AddThemeConstantOverride("separation", 4);
        var sort = UiStyle.IconBtn("sort", "Sortieren nach Gruppe und Name", 32);
        sort.Pressed += () => { SortNow(); Refresh(); };   // ordnet das Raster neu
        head.AddChild(sort);
        var find = UiStyle.IconBtn("such", "Suchen", 32);
        find.Pressed += () => _searchBox?.GrabFocus();
        head.AddChild(find);
        var trash = UiStyle.IconBtn("muell", "Gewählten Stapel ablegen", 32);
        trash.AddThemeColorOverride("icon_normal_color", UiStyle.Warn);
        trash.AddThemeColorOverride("icon_hover_color", UiStyle.Warn.Lightened(0.2f));
        trash.Pressed += () => { if (Current != null) { _host.Drop(Current.Id, Current.Count); Current = null; Refresh(); } };
        head.AddChild(trash);
        var az = UiStyle.IconBtn("az", "Nach Name sortieren", 32);
        az.Pressed += () => { Order.Sort((a, b) => string.Compare(UiItems.Name(a), UiItems.Name(b), StringComparison.CurrentCulture)); Repack(); Refresh(); };
        head.AddChild(az);
        var lockB = UiStyle.IconBtn("schloss", "Plätze sperren (kommt später)", 32);
        lockB.Disabled = true;
        head.AddChild(lockB);
        v.AddChild(head);

        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 4);
        string[] fi = { "alle", "axt", "hammer", "verband", "dose", "holz", "block" };
        for (int k = 0; k < UiItems.Filters.Length; k++)
        {
            string f = UiItems.Filters[k];
            var b = UiStyle.IconBtn(fi[k], f == "Alle" ? "Alle zeigen" : f, 34, f == _filter);
            b.Pressed += () => { _filter = f; Refresh(); };
            _filterBtns[f] = b;
            bar.AddChild(b);
        }
        _searchBox = new LineEdit { PlaceholderText = "Suchen", Text = _search, SizeFlagsHorizontal = SizeFlags.ExpandFill, ClearButtonEnabled = true };
        _searchBox.AddThemeFontOverride("font", UiStyle.Body);
        _searchBox.AddThemeFontSizeOverride("font_size", 14);
        _searchBox.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.SlotBg, UiStyle.PanelBorder, 1, 2, 6));
        _searchBox.AddThemeStyleboxOverride("focus", UiStyle.Box(UiStyle.SlotBg, UiStyle.Accent, 1, 2, 6));
        _searchBox.TextChanged += s => { _search = s; Refresh(); };
        bar.AddChild(_searchBox);
        v.AddChild(bar);

        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(Cols * Step + 12, 6 * Step + 6), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        _board = new Board(this) { CustomMinimumSize = new Vector2(Cols * Step, (MinRows + LockedRows) * Step) };
        scroll.AddChild(_board);
        v.AddChild(scroll);

        // Tragende Ausrüstung (Master v19 S19.3): Rucksack, Weste, Tasche; schalten Reihen frei und erhöhen die Tragkraft
        v.AddChild(UiStyle.Head("Ausrüstung · schaltet Reihen frei", 13, UiStyle.Dim));
        _gearRow = new HBoxContainer();
        _gearRow.AddThemeConstantOverride("separation", 4);
        v.AddChild(_gearRow);

        // Mod-Slots der Waffe in der Hand (Master v19 S19.5): Anbauteil auf den Slot ziehen, Rechtsklick baut aus
        _modHead = UiStyle.Head("Waffe · Mod-Slots", 13, UiStyle.Dim);
        v.AddChild(_modHead);
        _modRow = new HBoxContainer();
        _modRow.AddThemeConstantOverride("separation", 4);
        v.AddChild(_modRow);

        v.AddChild(UiStyle.Head("Gürtel · Tasten 1–9 und 0", 13, UiStyle.Dim));
        var qrow = new HBoxContainer();
        qrow.AddThemeConstantOverride("separation", 4);
        float qs = MathF.Floor((Cols * Step - (host.Quick.Length - 1) * 4) / Math.Max(1, host.Quick.Length));
        for (int k = 0; k < host.Quick.Length; k++)
        {
            int kk = k;
            var s = new Slot(Math.Min(Cell, qs)) { Tag = "quick", Index = k, CanDrag = false, Dashed = true };
            s.Accepts = d => Player.Usable.Contains(d.Id);
            s.Dropped = d => { UiSound.Play("guertel_belegen"); _host.Quick[kk] = d.Id; Refresh(); };
            s.Clicked = (sl, mb, _) => { if (mb == MouseButton.Right) { _host.Quick[kk] = null; Refresh(); } };
            qrow.AddChild(s);
            _quick.Add(s);
        }
        v.AddChild(qrow);

        v.AddChild(new ColorRect { Color = UiStyle.Line, CustomMinimumSize = new Vector2(0, 1) });
        var foot = new HBoxContainer();
        foot.AddThemeConstantOverride("separation", 6);
        foot.AddChild(SmallIcon("muenze", UiStyle.Gold));
        _money = UiStyle.Text("", 15, UiStyle.Gold, UiStyle.BodyBold);
        _money.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foot.AddChild(_money);
        _warn = UiStyle.Text("", 13, UiStyle.Bad, UiStyle.BodyBold);
        foot.AddChild(_warn);
        foot.AddChild(SmallIcon("gewicht", UiStyle.Dim));
        _load = UiStyle.Text("", 15, UiStyle.Ink, UiStyle.BodyBold);
        foot.AddChild(_load);
        v.AddChild(foot);
    }

    private static TextureRect SmallIcon(string icon, Color c) => new()
    {
        Texture = UiStyle.Icon(icon), CustomMinimumSize = new Vector2(18, 18), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = c, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore,
    };

    public static void SortNow()
    {
        Order.Sort((a, b) =>
        {
            int g = Array.IndexOf(UiItems.Filters, UiItems.Group(a)).CompareTo(Array.IndexOf(UiItems.Filters, UiItems.Group(b)));
            return g != 0 ? g : string.Compare(UiItems.Name(a), UiItems.Name(b), StringComparison.CurrentCulture);
        });
        Repack();
    }

    /// <summary>Raster neu füllen in der Reihenfolge von Order (große Gegenstände zuerst, damit nichts verloren geht).</summary>
    public static void Repack()
    {
        var all = Layout.Stacks.OrderBy(p => Order.IndexOf(p.Id)).ThenByDescending(p => p.W * p.H).Select(p => (p.Id, p.N)).ToList();
        Layout.Stacks.Clear();
        foreach (var (id, n) in all) Layout.Add(id, n);
    }

    /// <summary>Reihen (S19.3): Grundreihen („nur Taschen“) plus angelegte Ausrüstung.</summary>
    public static int RowsFor(Inventory inv) => Math.Clamp(Gear.BaseRows + inv.ExtraRows, Gear.BaseRows, 12);

    /// <summary>Raster an die Mengen im Inventar angleichen: was fehlt, wird abgelegt, was weg ist, entfernt.</summary>
    public static int SyncLayout(Inventory inv)
    {
        Layout.SetRows(RowsFor(inv));
        foreach (var id in Layout.Stacks.Select(p => p.Id).Distinct().ToList())
        {
            int extra = Layout.Count(id) - inv.Count(id);
            if (extra > 0) Layout.Remove(id, extra);
        }
        int over = 0;
        foreach (var kv in inv.Items.ToList())
        {
            int want = kv.Value - Layout.Count(kv.Key);
            if (kv.Key == "marken") continue;   // Tauschmarken sind Geld (Fußzeile), kein Rasterplatz
            if (want > 0) over += Layout.Add(kv.Key, want);
            if (!Order.Contains(kv.Key)) Order.Add(kv.Key);
        }
        return over;
    }

    /// <summary>Stapel und Einzelstücke in Rasterreihenfolge.</summary>
    public static List<InvEntry> Entries(Inventory inv)
    {
        foreach (var id in inv.Items.Keys.OrderBy(x => x)) if (!Order.Contains(id)) Order.Add(id);
        var list = new List<InvEntry>();
        foreach (var id in Order)
        {
            int n = inv.Count(id);
            if (n <= 0) continue;
            if (Inventory.IsDurable(id) && inv.Inst.TryGetValue(id, out var dl) && dl.Count > 0)
            {
                foreach (var d in dl.OrderByDescending(x => x.Q).ThenByDescending(x => x.Cond)) list.Add(new InvEntry(id, 1, d));
                for (int k = dl.Count; k < n; k++) list.Add(new InvEntry(id, 1, null));
                continue;
            }
            int st = UiItems.Stack(id);
            for (; n > 0; n -= st) list.Add(new InvEntry(id, Math.Min(st, n), null));
        }
        return list;
    }

    public void Refresh()
    {
        var inv = _host.Inv;
        _overflow = SyncLayout(inv);
        // haltbare Stücke: Zustand je Einzelstück in derselben Reihenfolge wie Entries()
        var durs = new Dictionary<string, Queue<Durable>>();
        foreach (var kv in inv.Inst) durs[kv.Key] = new Queue<Durable>(kv.Value.OrderByDescending(x => x.Q).ThenByDescending(x => x.Cond));
        var stacks = Layout.Stacks;
        while (_slots.Count < stacks.Count)
        {
            var sl = new Slot(Cell) { Tag = "inv", Index = _slots.Count, CustomMinimumSize = Vector2.Zero };
            sl.Clicked = OnClick;
            sl.Accepts = d => d.From?.Tag == "inv" || ExternalDrop != null && d.From?.Tag != "quick";
            sl.Dropped = d => OnDrop(sl, d);
            _board.AddChild(sl);
            _slots.Add(sl);
        }
        while (_slots.Count > stacks.Count) { var sl = _slots[^1]; _slots.RemoveAt(_slots.Count - 1); _map.Remove(sl); sl.QueueFree(); }
        _board.CustomMinimumSize = new Vector2(Cols * Step, (Math.Max(MinRows, Layout.Rows) + LockedRows) * Step);
        _board.QueueRedraw();
        _map.Clear();
        for (int k = 0; k < stacks.Count; k++)
        {
            var p = stacks[k]; var s = _slots[k];
            _map[s] = p;
            Durable dur = null;
            if (Inventory.IsDurable(p.Id) && durs.TryGetValue(p.Id, out var dq) && dq.Count > 0) dur = dq.Dequeue();
            s.Position = new Vector2(p.X * Step, p.Y * Step);
            s.Size = new Vector2(p.W * Cell + (p.W - 1) * Gap, p.H * Cell + (p.H - 1) * Gap);
            s.Set(p.Id, p.N, dur?.Q ?? 0, dur?.Cond ?? -1);
            s.Selected = Current != null && p.Id == Current.Id && (Current.Dur == null || dur == Current.Dur);
            s.Dim = !((_filter == "Alle" || UiItems.Group(p.Id) == _filter) && (_search.Length == 0 || UiItems.Name(p.Id).Contains(_search, StringComparison.CurrentCultureIgnoreCase)));
            s.Tag = "inv"; s.Index = k;
            if (dur != null) s.TooltipText = $"{UiItems.Name(p.Id)} · {Inventory.QualityName(dur.Q)} · Zustand {dur.Cond * 100:0} %";
            _entryOf[s] = new InvEntry(p.Id, p.N, dur);
        }
        for (int k = 0; k < _quick.Count; k++)
        {
            var id = _host.Quick[k];
            _quick[k].Set(id, id == null ? 0 : inv.Count(id));
            _quick[k].CountText = id == null ? UiItems.BeltKey(k) : null;
            _quick[k].CountColor = id == null ? UiStyle.Faint : null;
            _quick[k].Dim = id != null && inv.Count(id) == 0;
            _quick[k].Caption = id == null ? null : UiItems.BeltKey(k);
            _quick[k].CaptionTop = true;
            _quick[k].CaptionColor = UiStyle.Faint;
        }
        foreach (var (f, b) in _filterBtns) UiStyle.SetActive(b, f == _filter);
        _money.Text = $"{inv.Count("marken")} Marken";
        _load.Text = $"{UiStyle.Kg(inv.Mass)} / {inv.Limit:0} kg";
        _load.AddThemeColorOverride("font_color", inv.Mass > inv.Limit ? UiStyle.Bad : UiStyle.Ink);
        _load.TooltipText = inv.Encumbrance > 0 ? "Überladen: du bist langsamer." : "";
        _warn.Text = _overflow > 0 ? $"{_overflow} ohne Platz" : "";
        _warn.TooltipText = _overflow > 0 ? "Raster voll: Platz schaffen oder ablegen." : "";
        RefreshGear();
        RefreshMods();
    }

    private readonly Dictionary<Slot, InvEntry> _entryOf = new();

    /// <summary>Waffe, deren Slots gezeigt werden: gewählte Schusswaffe im Raster, sonst die Waffe in der Hand.</summary>
    private string ModWeapon()
    {
        if (_host.Mods == null) return null;
        if (Current != null && _host.Mods.SlotCount(Current.Id) > 0) return Current.Id;
        var h = _host.WeaponInHand;
        return h != null && _host.Mods.SlotCount(h) > 0 ? h : null;
    }

    private void RefreshGear()
    {
        foreach (var c in _gearRow.GetChildren()) c.QueueFree();
        var gear = _host.Gear;
        _gearRow.GetParent<Control>().GetChild<Control>(_gearRow.GetIndex() - 1).Visible = _gearRow.Visible = gear != null;
        if (gear == null) return;
        Gear.RowsInUse = () => Layout.Stacks.Count == 0 ? 0 : Layout.Stacks.Max(p => p.Y + p.H);
        foreach (var (slot, label) in Gear.SlotNames)
        {
            string sl = slot;
            var s = new Slot(56) { Tag = "gear", CanDrag = false, Dashed = true };
            var worn = gear.Worn(sl);
            s.Set(worn, worn == null ? 0 : 1);
            s.Caption = label; s.CaptionColor = UiStyle.Faint;
            s.Accepts = d => d.From?.Tag == "inv" && Gear.Pieces.TryGetValue(d.Id, out var pc) && pc.Slot == sl;
            s.Dropped = d => { var err = gear.Wear(d.Id); if (err != null) _host.Message(err); else UiSound.Play("guertel_belegen"); Refresh(); };
            s.Clicked = (_, mb, _2) => { if (mb == MouseButton.Right && gear.Worn(sl) != null) { var err = gear.TakeOff(sl); if (err != null) _host.Message(err); Refresh(); } };
            s.TooltipText = worn == null ? $"{label}: leer. Rucksack, Weste oder Tasche hierher ziehen." : $"{UiItems.Name(worn)} · Rechtsklick: ablegen";
            _gearRow.AddChild(s);
        }
    }

    private void RefreshMods()
    {
        foreach (var c in _modRow.GetChildren()) c.QueueFree();
        string w = ModWeapon();
        _modHead.Visible = _modRow.Visible = w != null;
        if (w == null) return;
        _modHead.Text = $"Waffe · {UiItems.Name(w)} · Mod-Slots";
        var mods = _host.Mods;
        for (int k = 0; k < mods.SlotCount(w); k++)
        {
            int slot = k; string type = mods.SlotType(w, k);
            var s = new Slot(56) { Tag = "mod", Index = k, CanDrag = false, Dashed = true };
            var inst = mods.Get(w, k);
            s.Set(inst, inst == null ? 0 : 1);
            s.Caption = type switch { "visier" => "Visier", "mundung" => "Mündung", "unterlauf" => "Unterlauf", _ => type };
            s.CaptionColor = UiStyle.Faint;
            s.Accepts = d => d.From?.Tag == "inv" && Weapons.WeaponMods.TypeOf(d.Id) == type;
            s.Dropped = d =>
            {
                var err = mods.Install(w, slot, d.Id);
                if (err != null) _host.Message(err); else UiSound.Play("guertel_belegen");
                Refresh();
            };
            s.Clicked = (sl, mb, _) => { if (mb == MouseButton.Right && mods.Get(w, slot) != null) { mods.Remove(w, slot); Refresh(); } };
            s.TooltipText = inst == null ? $"{s.Caption}: leer. Passendes Teil aus dem Raster hierher ziehen." : $"{UiItems.Name(inst)} · Rechtsklick: ausbauen";
            _modRow.AddChild(s);
        }
    }

    private void OnClick(Slot s, MouseButton mb, bool shift)
    {
        if (!_entryOf.TryGetValue(s, out var e) || e == null) return;
        if (mb == MouseButton.Right && MenuActions != null)
        {
            ShowMenu(s, e, s.GetGlobalMousePosition());
            return;
        }
        if (mb == MouseButton.Right || shift) { if (Quick?.Invoke(e) == true) return; }
        Current = e;
        Selected?.Invoke(e);
        Refresh();
    }

    /// <summary>Ablage auf einem Gegenstand: gleicher Gegenstand wird gestapelt, sonst von außen (Station, Kiste) angenommen.</summary>
    private void OnDrop(Slot target, SlotDrag d)
    {
        if (d.From?.Tag != "inv") { ExternalDrop?.Invoke(d); return; }
        if (!_map.TryGetValue(d.From, out var src) || !_map.TryGetValue(target, out var dst) || src == dst) return;
        if (src.Id == dst.Id) { Layout.Move(src, dst.X, dst.Y, src.Rot); Refresh(); }
    }

    /// <summary>Ablage auf freiem Feld: Gegenstand dorthin legen (R dreht während des Ziehens).</summary>
    private void DropOnBoard(Vector2 at, SlotDrag d)
    {
        if (d.From?.Tag != "inv") { ExternalDrop?.Invoke(d); return; }
        if (!_map.TryGetValue(d.From, out var p)) return;
        var tl = at - d.Grab;
        int x = (int)MathF.Round(tl.X / Step), y = (int)MathF.Round(tl.Y / Step);
        bool rot = p.Rot ^ _dragRot; _dragRot = false;
        if (!Layout.Move(p, x, y, rot)) _host.Message("Dort ist kein Platz.");
        else UiSound.Item("gegenstand_ablegen", p.Id);
        Refresh();
    }

    public override void _Input(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.R } || !IsVisibleInTree()) return;
        if (GetViewport().GuiIsDragging()) { _dragRot = !_dragRot; GetViewport().SetInputAsHandled(); return; }
        if (Current != null)
        {
            var p = Layout.Stacks.FirstOrDefault(x => x.Id == Current.Id);
            if (p != null && Layout.Rotate(p)) { Refresh(); GetViewport().SetInputAsHandled(); }
        }
    }

    private void ShowMenu(Slot s, InvEntry e, Vector2 at)
    {
        Current = e;
        Selected?.Invoke(e);
        Refresh();
        int q = e.Dur?.Q ?? 0;
        ContextMenu.Show(s, at, UiItems.Name(e.Id), UiItems.Group(e.Id) + (q > 0 ? " · " + Inventory.QualityName(q) : "") + (e.Count > 1 ? $" · {e.Count} Stück" : ""), q, MenuActions(e));
    }

    /// <summary>Menü am Fach eines Gegenstands öffnen (Controller: Taste für „Menü“, Vorschau).</summary>
    public bool OpenMenu(string id)
    {
        var s = _slots.FirstOrDefault(x => x.Id == id);
        if (s == null || MenuActions == null || !_entryOf.TryGetValue(s, out var e)) return false;
        ShowMenu(s, e, s.GetGlobalTransform() * (s.Size * 0.6f));
        return true;
    }

    /// <summary>Erstes Fach für die Fokussteuerung mit Tastatur/Controller.</summary>
    public Control FirstSlot => _slots.Count > 0 ? _slots[0] : null;

    /// <summary>Zeichenfläche des Rasters: leere Felder, gesperrte Reihen schraffiert, Ablage auf freiem Feld.</summary>
    private sealed partial class Board : Control
    {
        private readonly InventoryPanel _o;
        public Board(InventoryPanel o) { _o = o; MouseFilter = MouseFilterEnum.Stop; }
        public override void _Draw()
        {
            int rows = Math.Max(MinRows, Layout.Rows);
            for (int y = 0; y < rows + LockedRows; y++)
                for (int x = 0; x < Cols; x++)
                {
                    var r = new Rect2(x * Step, y * Step, Cell, Cell);
                    bool locked = y >= Layout.Rows;
                    DrawRect(r, locked ? new Color(0.06f, 0.08f, 0.1f) : UiStyle.SlotBg);
                    DrawRect(r, UiStyle.SlotBorder * new Color(1, 1, 1, locked ? 0.35f : 0.8f), false, 1);
                    if (locked) for (float k = -Cell; k < Cell; k += 10) DrawLine(r.Position + new Vector2(MathF.Max(k, 0), MathF.Max(-k, 0)), r.Position + new Vector2(MathF.Min(k + Cell, Cell), MathF.Min(Cell - k, Cell)), new Color(1, 1, 1, 0.05f));
                }
        }
        public override bool _CanDropData(Vector2 at, Variant data)
            => data.AsGodotObject() is SlotDrag d && (d.From?.Tag == "inv" || _o.ExternalDrop != null && d.From?.Tag != "quick");
        public override void _DropData(Vector2 at, Variant data) { if (data.AsGodotObject() is SlotDrag d) _o.DropOnBoard(at, d); }
    }
}
