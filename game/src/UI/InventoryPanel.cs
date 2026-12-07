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
    public const int Cols = 6, MinRows = 8;
    public const float Cell = 64;

    /// <summary>Reihenfolge der Gegenstände im Raster (Ziehen ordnet um). Gilt für die Sitzung; Speichern übernimmt später das Spiel.</summary>
    public static readonly List<string> Order = new();
    private static string _filter = "Alle";
    private static string _search = "";

    private readonly IUiHost _host;
    private readonly GridContainer _grid = new() { Columns = Cols };
    private readonly List<Slot> _slots = new();
    private List<InvEntry> _entries = new();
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
        sort.Pressed += () => { SortNow(); Refresh(); };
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
        az.Pressed += () => { Order.Sort((a, b) => string.Compare(UiItems.Name(a), UiItems.Name(b), StringComparison.CurrentCulture)); Refresh(); };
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

        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(Cols * Cell + (Cols - 1) * 4 + 12, 7 * Cell + 6 * 4), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        _grid.AddThemeConstantOverride("h_separation", 4); _grid.AddThemeConstantOverride("v_separation", 4);
        scroll.AddChild(_grid);
        v.AddChild(scroll);

        v.AddChild(UiStyle.Head("Gürtel · Tasten 1–9 und 0", 13, UiStyle.Dim));
        var qrow = new HBoxContainer();
        qrow.AddThemeConstantOverride("separation", 4);
        float qs = MathF.Floor((Cols * Cell + (Cols - 1) * 4 - (host.Quick.Length - 1) * 4) / Math.Max(1, host.Quick.Length));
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
        _entries = Entries(inv).Where(e => (_filter == "Alle" || UiItems.Group(e.Id) == _filter)
            && (_search.Length == 0 || UiItems.Name(e.Id).Contains(_search, StringComparison.CurrentCultureIgnoreCase))).ToList();
        int need = Math.Max(MinRows * Cols, (_entries.Count + Cols - 1) / Cols * Cols);
        while (_slots.Count < need)
        {
            var s = new Slot(Cell) { Tag = "inv", Index = _slots.Count };
            s.Clicked = OnClick;
            s.Accepts = d => d.From?.Tag == "inv" || ExternalDrop != null && d.From?.Tag != "quick";
            s.Dropped = d => OnDrop(s, d);
            _grid.AddChild(s);
            _slots.Add(s);
        }
        while (_slots.Count > need) { var s = _slots[^1]; _slots.RemoveAt(_slots.Count - 1); s.QueueFree(); }
        for (int k = 0; k < _slots.Count; k++)
        {
            var s = _slots[k];
            var e = k < _entries.Count ? _entries[k] : null;
            if (e == null) s.Set(null, 0);
            else s.Set(e.Id, e.Count, e.Dur?.Q ?? 0, e.Dur?.Cond ?? -1);
            s.Selected = e != null && Current != null && e.Id == Current.Id && (Current.Dur == null || e.Dur == Current.Dur);
            if (e?.Dur != null) s.TooltipText = $"{UiItems.Name(e.Id)} · {Inventory.QualityName(e.Dur.Q)} · Zustand {e.Dur.Cond * 100:0} %";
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
        _load.Text = $"{UiStyle.Kg(inv.Mass)} / {inv.Capacity:0} kg";
        _load.AddThemeColorOverride("font_color", inv.Mass > inv.Capacity ? UiStyle.Bad : UiStyle.Ink);
        _load.TooltipText = inv.Encumbrance > 0 ? "Überladen: du bist langsamer." : "";
    }

    private void OnClick(Slot s, MouseButton mb, bool shift)
    {
        var e = s.Index < _entries.Count ? _entries[s.Index] : null;
        if (e == null) return;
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

    private void OnDrop(Slot target, SlotDrag d)
    {
        if (d.From?.Tag != "inv") { ExternalDrop?.Invoke(d); return; }
        var te = target.Index < _entries.Count ? _entries[target.Index] : null;
        if (te != null && te.Id == d.Id) return;
        Order.Remove(d.Id);
        int at = te == null ? Order.Count : Order.IndexOf(te.Id);
        Order.Insert(at < 0 ? Order.Count : at, d.Id);
        Refresh();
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
        int i = _entries.FindIndex(x => x.Id == id);
        if (i < 0 || i >= _slots.Count || MenuActions == null) return false;
        var s = _slots[i];
        ShowMenu(s, _entries[i], s.GetGlobalTransform() * (s.Size * 0.6f));
        return true;
    }

    /// <summary>Erstes Fach für die Fokussteuerung mit Tastatur/Controller.</summary>
    public Control FirstSlot => _slots.Count > 0 ? _slots[0] : null;
}
