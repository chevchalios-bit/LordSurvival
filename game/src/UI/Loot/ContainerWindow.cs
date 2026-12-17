using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI.Loot;

/// <summary>Daten einer Kiste für das Fenster. Der Bestand ist ein eigenes Inventar; das Spiel legt Beute hinein und speichert ihn.</summary>
public sealed class ContainerData
{
    public Inventory Box = new();
    public string Title = "Kiste";
    public string Place = "";
    public int Slots = 18;
    /// <summary>Eigene Lagerkiste des Spielers (Umbenennen, Aufheben) statt gefundener Beutekiste.</summary>
    public bool Own;
    /// <summary>Klangart der Kiste (holz/metall). Leer: aus dem Titel geraten (Schrank, Blech, Spind … = metall).</summary>
    public string Material;
    // ohne Regex: das erste Regex.IsMatch baute den Ausdruck und kostete beim ersten Kistenöffnen ~5 ms (Leistungsprüfer 9.12.)
    private static readonly string[] MetalWords = { "schrank", "blech", "metall", "kühl", "tresor", "safe", "spind", "werkzeug", "kasten", "briefkasten", "automat" };
    public string SoundArt => Material ?? (IsMetal(Title) ? "metall" : "holz");
    public static bool IsMetal(string title)
    {
        if (string.IsNullOrEmpty(title)) return false;
        foreach (var w in MetalWords) if (title.Contains(w, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
    /// <summary>Zusatzzeilen unter dem Raster (Ort, Durchsucht, Neu gefüllt …), Farbe optional.</summary>
    public List<(string name, string value, Color? color)> Facts = new();
    /// <summary>Nach jeder Änderung (Kiste als durchsucht markieren, speichern).</summary>
    public Action Changed;
    /// <summary>Lagerkiste aufheben (Bausatz zurück); null = nicht angeboten.</summary>
    public Action PickUp;
    /// <summary>Lagerkiste umbenennen; null = nicht angeboten.</summary>
    public Action<string> Rename;
}

/// <summary>
/// Kiste und Lagerkiste nach Tafel 6c (Lord 6.12. 11:50): links der Kisteninhalt in 6 Spalten mit „Alles nehmen“ (R),
/// „Stapel auffüllen“ (F) und Sortieren, Mitte die Infotafel, rechts der Rucksack. Ziehen in beide Richtungen,
/// Rechtsklick oder Umschalt-Klick verschiebt sofort (wie im Vorbild).
/// </summary>
public partial class ContainerWindow : UiWindow
{
    private const float Cell = 80;
    private readonly IUiHost _host;
    private ContainerData _c;
    // LP (Leistungsprüfer 8.12. P1): Fenster wird einmal gebaut und für jede Kiste neu gebunden (Rebind), statt je Öffnen ~200+ Knoten anzulegen
    private Label _headTop, _headBox;
    private Button _ren, _up;
    private ScrollContainer _scroll;
    private bool _readyDone;
    private readonly GridContainer _grid = new() { Columns = 6 };
    private readonly List<Slot> _slots = new();
    private List<InvEntry> _entries = new();
    private InfoPanel _info;
    private InventoryPanel _inv;
    private Label _count;
    private InvEntry _sel;      // gewähltes Fach der Kiste
    private VBoxContainer _facts;
    private readonly List<(Control row, Label name, Label value)> _factRows = new();

    public ContainerWindow(IUiHost host, ContainerData c) : base(host.Close)
    {
        _host = host; _c = c;
        CloseKeys = new[] { Key.Tab, Key.I };
        BuildFrame("kiste", c.Title, "Esc / Tab schließen");
        SetChips(("Plätze", "", null));
        Body.AddChild(BuildBox());
        _info = new InfoPanel { CustomMinimumSize = new Vector2(380, 0) };
        Body.AddChild(_info);
        _inv = new InventoryPanel(host)
        {
            Selected = e => { _sel = null; ShowInvItem(e); RefreshBox(); },
            Quick = e => { Store(e, e.Count); return true; },
            MenuActions = e => ItemMenu.For(host, e, n => { if (n != null) host.Message(n); RefreshAll(); }, () => { _sel = null; ShowInvItem(e); RefreshBox(); },
                new List<InfoAction> { new($"In die Kiste ({e.Count})", "Umschalt", () => Store(e, e.Count), true), e.Count > 1 ? new("1 in die Kiste", "", () => Store(e, 1)) : null, null }.Where(a => a != null).Append(null)),
            ExternalDrop = d => { if (d.From?.Tag == "box") Take(EntryOf(d.From), d.Count); },
        };
        Body.AddChild(_inv);
    }

    protected override (string key, string art) OpenSound => ("kiste_auf", _c.SoundArt);
    protected override (string key, string art) CloseSound => ("kiste_zu", _c.SoundArt);

    public override void _Ready()
    {
        base._Ready();
        _readyDone = true;
        Fill();
    }

    // Wiederverwendet: Befüllen auf 3 Bilder verteilt (Kiste, Rucksack, Infotafel), dann ins Bild (Leistungsprüfer 8.12. 19:29)
    protected override int ReopenSteps => 3;
    protected override void OnReopenStep(int step)
    {
        if (!_readyDone) return;
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        double f = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (step == 0) { _sel = null; _inv.Current = null; RefreshBox(); FillBoxMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * f; }
        else if (step == 1) { _inv.Refresh(); FillInvMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * f; }
        else { _sel = _entries.FirstOrDefault(); ShowSelection(); FillInfoMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * f; }
    }
    protected override void OnShown() => (_slots.FirstOrDefault() as Control)?.CallDeferred(Control.MethodName.GrabFocus);

    public static double FillBoxMs, FillInvMs, FillInfoMs;
    private void Fill()
    {
        _sel = null; _inv.Current = null;
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        RefreshBox();
        long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
        _inv.Refresh();
        long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
        _sel = _entries.FirstOrDefault();
        ShowSelection();
        long t3 = System.Diagnostics.Stopwatch.GetTimestamp();
        double f = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        (FillBoxMs, FillInvMs, FillInfoMs) = ((t1 - t0) * f, (t2 - t1) * f, (t3 - t2) * f);   // Rauchtest-Abschnitte (Leistungsprüfer 19:29)
        (_slots.FirstOrDefault() as Control)?.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Fenster für eine andere Kiste wiederverwenden (vor dem Einhängen aufrufen). Baut keine Knoten neu, nur Texte und Zustände.</summary>
    public void Rebind(ContainerData c)
    {
        _c = c;
        SetTitle(c.Title);
        _headTop.Text = (c.Own ? "Lagerkiste" : "Inhalt").ToUpperInvariant();
        _headBox.Text = (c.Own ? "Lagerkiste" : "Kiste").ToUpperInvariant();
        ApplyButtons();
        int rows = Math.Clamp((c.Slots + 5) / 6, 2, 6);
        _scroll.CustomMinimumSize = new Vector2(6 * Cell + 5 * 4 + 12, rows * Cell + (rows - 1) * 4);
    }

    private void ApplyButtons()
    {
        _ren.Disabled = _c.Rename == null;
        _ren.TooltipText = _c.Rename == null ? "Nur eigene Lagerkisten" : "Namen ändern";
        _up.Disabled = _c.PickUp == null;
        _up.TooltipText = _c.PickUp == null ? "Nur leere eigene Lagerkisten" : "Lagerkiste als Bausatz einstecken";
    }

    private Control BuildBox()
    {
        var c = _c;
        return BuildBoxInner(c);
    }

    private Control BuildBoxInner(ContainerData c)
    {
        var p = UiStyle.PanelBox(12);
        p.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 8);
        p.AddChild(v);

        var top = new HBoxContainer();
        var t = UiStyle.Head(_c.Own ? "Lagerkiste" : "Inhalt", 20); t.SizeFlagsHorizontal = SizeFlags.ExpandFill; _headTop = t;
        top.AddChild(t);
        _count = UiStyle.Text("", 14, UiStyle.Faint); _count.VerticalAlignment = VerticalAlignment.Center;
        top.AddChild(_count);
        v.AddChild(top);
        _searchBar = new ProgressBar { ShowPercentage = false, MaxValue = 1, Visible = false, CustomMinimumSize = new Vector2(0, 14) };
        v.AddChild(_searchBar);

        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 5);
        var all = KeyBtn("Alles nehmen", "R", true, 160, 36);
        all.Pressed += TakeAll;
        var fill = KeyBtn("Stapel auffüllen", "F", false, 170, 36);
        fill.TooltipText = "Legt alles in die Kiste, wovon dort schon ein Stapel liegt";
        fill.Pressed += FillStacks;
        var sort = UiStyle.IconBtn("sort", "Kiste sortieren", 36);
        sort.Pressed += () => { InventoryPanel.SortNow(); RefreshAll(); };
        bar.AddChild(all); bar.AddChild(fill); bar.AddChild(sort);
        v.AddChild(bar);

        _grid.AddThemeConstantOverride("h_separation", 4); _grid.AddThemeConstantOverride("v_separation", 4);
        int rows = Math.Clamp((c.Slots + 5) / 6, 2, 6);
        var sc = _scroll = new ScrollContainer { CustomMinimumSize = new Vector2(6 * Cell + 5 * 4 + 12, rows * Cell + (rows - 1) * 4), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        sc.AddChild(_grid);
        v.AddChild(sc);

        var hb = UiStyle.Head(_c.Own ? "Lagerkiste" : "Kiste", 14, UiStyle.Dim); _headBox = hb;
        v.AddChild(hb);
        _facts = new VBoxContainer();
        _facts.AddThemeConstantOverride("separation", 0);
        v.AddChild(_facts);

        v.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        var foot = new HBoxContainer();
        foot.AddThemeConstantOverride("separation", 5);
        var ren = _ren = KeyBtn("Umbenennen", "N", false, 150, 36);
        ren.Pressed += AskRename;
        var lockb = KeyBtn("Abschließen", "L", false, 150, 36);
        lockb.Disabled = true;
        lockb.TooltipText = "Schlösser kommen mit dem Koop-Spiel (Kapitel 09)";
        var up = _up = KeyBtn("Aufheben", "Z", false, 130, 36);
        ApplyButtons();
        up.Pressed += () => { if (_c.Box.Items.Count > 0) { _host.Message("Erst leeren."); return; } _c.PickUp?.Invoke(); Close(); };
        foot.AddChild(ren); foot.AddChild(lockb); foot.AddChild(up);
        v.AddChild(foot);
        return p;
    }

    private void RefreshAll() { RefreshBox(); _inv.Refresh(); }

    private void RefreshBox()
    {
        _entries = InventoryPanel.Entries(_c.Box);
        int need = Math.Max(_c.Slots, _entries.Count);
        while (_slots.Count < need)
        {
            var s = new Slot(Cell) { Tag = "box", Index = _slots.Count };
            s.Clicked = OnClick;
            s.Accepts = d => d.From?.Tag == "inv";
            s.Dropped = d => { if (d.From?.Tag == "inv") Store(_inv.Current?.Id == d.Id ? _inv.Current : new InvEntry(d.Id, d.Count, null), d.Count); };
            _grid.AddChild(s);
            _slots.Add(s);
        }
        while (_slots.Count > need) { var s = _slots[^1]; _slots.RemoveAt(_slots.Count - 1); s.QueueFree(); }
        for (int k = 0; k < _slots.Count; k++)
        {
            var e = k < _entries.Count ? _entries[k] : null;
            var s = _slots[k];
            if (e == null) s.Set(null, 0); else s.Set(e.Id, e.Count, e.Dur?.Q ?? 0, e.Dur?.Cond ?? -1);
            s.Selected = e != null && _sel != null && e.Id == _sel.Id && (_sel.Dur == null || e.Dur == _sel.Dur);
            s.TooltipText = e == null ? "" : UiItems.Name(e.Id) + (e.Dur != null ? $" · {Inventory.QualityName(e.Dur.Q)} · Zustand {e.Dur.Cond * 100:0} %" : "") + "\nRechtsklick: in den Rucksack";
            s.QueueRedraw();
        }
        _count.Text = $"{_entries.Count} / {_c.Slots} Plätze";
        SetChips(("Plätze", $"{_entries.Count} / {_c.Slots}", _entries.Count >= _c.Slots ? UiStyle.Bad : null), ("Last", $"{UiStyle.Kg(_host.Inv.Mass)} / {_host.Inv.Capacity:0} kg", _host.Inv.Mass > _host.Inv.Capacity ? UiStyle.Bad : UiStyle.Ink));
        // Zeilen wiederverwenden (vorher je Auffrischen neu gebaut: +16 Knoten beim Wiederöffnen, Leistungsprüfer P2)
        while (_factRows.Count < _c.Facts.Count)
        {
            var r = Row("", "");
            _facts.AddChild(r);
            var hb = r.GetChild(0);
            _factRows.Add((r, (Label)hb.GetChild(0), (Label)hb.GetChild(1)));
        }
        for (int i = 0; i < _factRows.Count; i++)
        {
            var (r, ln, lv) = _factRows[i];
            bool on = i < _c.Facts.Count;
            r.Visible = on;
            if (!on) continue;
            var (n, val, col) = _c.Facts[i];
            if (ln.Text != n) ln.Text = n;
            if (lv.Text != val) lv.Text = val;
            lv.AddThemeColorOverride("font_color", col ?? UiStyle.Ink);
        }
    }

    private InvEntry EntryOf(Slot s) => s != null && s.Index < _entries.Count ? _entries[s.Index] : null;

    private void OnClick(Slot s, MouseButton mb, bool shift)
    {
        var e = EntryOf(s);
        if (e == null) return;
        if (mb == MouseButton.Right || shift) { Take(e, e.Count); return; }
        _sel = e; _inv.Current = null;
        ShowSelection();
        RefreshAll();
    }

    private void Take(InvEntry e, int n)
    {
        if (e == null) return;
        int m = UiMove.Transfer(_c.Box, _host.Inv, e.Id, n, e.Dur);
        if (m > 0) UiSound.Item("gegenstand_verschieben", e.Id); else UiSound.Play("fehler");
        if (m > 0) _c.Changed?.Invoke();
        if (_c.Box.Count(e.Id) <= 0 && _sel?.Id == e.Id) _sel = InventoryPanel.Entries(_c.Box).FirstOrDefault();
        RefreshAll();
        ShowSelection();
    }

    private void Store(InvEntry e, int n)
    {
        if (e == null) return;
        int m = UiMove.Transfer(_host.Inv, _c.Box, e.Id, n, e.Dur, _c.Slots);
        if (m == 0) { UiSound.Play("fehler"); _host.Message("Die Kiste ist voll."); }
        else { UiSound.Item("gegenstand_verschieben", e.Id); _c.Changed?.Invoke(); }
        if (_host.Inv.Count(e.Id) <= 0) _inv.Current = null;
        RefreshAll();
        if (_inv.Current != null) ShowInvItem(_inv.Current); else ShowSelection();
    }

    private ProgressBar _searchBar;
    private bool _searching;
    /// <summary>Durchsuchen wie in 7 Days: Fenster ist sofort offen, ein Balken läuft, der Inhalt erscheint erst am Ende (p ≥ 1 = fertig).</summary>
    public void SetSearch(float p)
    {
        bool on = p < 1f;
        _searching = on;
        _searchBar.Visible = on; _searchBar.Value = p;
        _scroll.Modulate = on ? new Color(1, 1, 1, 0) : Colors.White;
        foreach (var sl in _slots) sl.MouseFilter = on ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
        if (_headBox != null) _headBox.Text = on ? "DURCHSUCHEN …" : (_c.Own ? "LAGERKISTE" : "KISTE");
    }

    private void TakeAll()
    {
        if (_searching) return;
        int m = UiMove.TransferAll(_c.Box, _host.Inv);
        UiSound.Play(m > 0 ? "gegenstand_verschieben" : "fehler");
        if (m > 0) { _c.Changed?.Invoke(); _host.Message($"{m} Teile eingesteckt."); }
        _sel = null;
        RefreshAll();
        ShowSelection();
    }

    private void FillStacks()
    {
        if (_searching) return;
        int m = 0;
        foreach (var id in _c.Box.Items.Keys.ToList())
            if (!Inventory.IsDurable(id)) m += UiMove.Transfer(_host.Inv, _c.Box, id, _host.Inv.Count(id), null, _c.Slots);
        if (m > 0) { _c.Changed?.Invoke(); _host.Message($"{m} Teile eingelagert."); }
        RefreshAll();
    }

    private void AskRename()
    {
        if (_c.Rename == null) return;
        var dlg = new LineEdit { Text = _c.Title, CustomMinimumSize = new Vector2(320, 40), SelectAllOnFocus = true };
        dlg.AddThemeFontOverride("font", UiStyle.Body);
        dlg.AddThemeFontSizeOverride("font_size", 18);
        dlg.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.SlotBg, UiStyle.Accent, 2, 2, 8));
        dlg.Position = new Vector2(W / 2 - 160, 80);
        Win.AddChild(dlg);
        dlg.GrabFocus();
        dlg.TextSubmitted += s => { s = s.Trim(); if (s.Length > 0) { _c.Title = s; _c.Rename(s); SetTitle(s); } dlg.QueueFree(); };
        dlg.FocusExited += () => dlg.QueueFree();
    }

    private void ShowSelection()
    {
        if (_sel != null && _c.Box.Count(_sel.Id) > 0) ShowBoxItem(_sel);
        else _info.Empty(_entries.Count == 0
            ? "Die Kiste ist leer.\n\nZiehe Gegenstände aus dem Rucksack hierher oder klicke sie mit Rechtsklick an."
            : "Klick: Gegenstand ansehen\nRechtsklick oder Umschalt-Klick: sofort verschieben\nR: alles nehmen · F: Stapel auffüllen\nEsc / Tab: schließen");
    }

    private void Head(InvEntry e)
    {
        int q = e.Dur?.Q ?? 0;
        _info.Clear();
        _info.Head(q, UiItems.Name(e.Id), UiItems.Group(e.Id) + (q > 0 ? " · " + Inventory.QualityName(q) : ""), e.Id);
    }

    private void Stats(InvEntry e)
    {
        var st = new List<InfoStat>();
        if (e.Dur != null) st.Add(new("schild", "Zustand", $"{e.Dur.Cond * 100:0} %", e.Dur.Cond < 0.25f ? UiStyle.Bad : e.Dur.Cond < 0.5f ? UiStyle.Gold : UiStyle.Good));
        st.Add(new("stapel", "In der Kiste", _c.Box.Count(e.Id).ToString()));
        st.Add(new("rucksack", "Im Rucksack", _host.Inv.Count(e.Id).ToString()));
        st.Add(new("gewicht", "Gewicht", UiStyle.Kg(Inventory.Defs[e.Id].Mass * e.Count)));
        _info.Stats(st);
        _info.Desc(Inventory.Defs[e.Id].Use);
        _info.Footer(LordSurvival.World.Trade.Value.TryGetValue(e.Id, out int val) ? $"Wert {val}" : "", UiStyle.Kg(Inventory.Defs[e.Id].Mass));
    }

    private void ShowBoxItem(InvEntry e)
    {
        Head(e);
        int n = _c.Box.Count(e.Id);
        var acts = new List<InfoAction> { new("Nehmen", "↵", () => Take(e, e.Count), true) };
        if (n > e.Count) acts.Add(new($"Alle {n} nehmen", "⇧ ↵", () => Take(e, n)));
        if (Player.Usable.Contains(e.Id)) acts.Add(new("Gleich benutzen", "E", () => { if (UiMove.Transfer(_c.Box, _host.Inv, e.Id, 1) > 0) { _host.Use(e.Id); _c.Changed?.Invoke(); } RefreshAll(); ShowSelection(); }));
        _info.Actions(acts);
        Stats(e);
    }

    private void ShowInvItem(InvEntry e)
    {
        if (e == null || _host.Inv.Count(e.Id) <= 0) { ShowSelection(); return; }
        Head(e);
        int n = _host.Inv.Count(e.Id);
        var acts = new List<InfoAction> { new("Einlagern", "↵", () => Store(e, e.Count), true) };
        if (n > e.Count) acts.Add(new($"Alle {n} einlagern", "⇧ ↵", () => Store(e, n)));
        if (Player.Usable.Contains(e.Id)) acts.Add(new("Benutzen", "E", () => { _host.Use(e.Id); RefreshAll(); ShowInvItem(e); }));
        _info.Actions(acts);
        Stats(e);
    }

    protected override bool OnKey(InputEventKey k)
    {
        switch (k.Keycode)
        {
            case Key.R: TakeAll(); return true;
            case Key.F: FillStacks(); return true;
            case Key.N: AskRename(); return true;
            case Key.Enter or Key.KpEnter when GetViewport().GuiGetFocusOwner() is not Button:
                if (_inv.Current != null) Store(_inv.Current, k.ShiftPressed ? _host.Inv.Count(_inv.Current.Id) : _inv.Current.Count);
                else if (_sel != null) Take(_sel, k.ShiftPressed ? _c.Box.Count(_sel.Id) : _sel.Count);
                return true;
        }
        return false;
    }
}
