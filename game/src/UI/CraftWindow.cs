using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI;

/// <summary>
/// Rucksack mit Reiter Herstellen (idx = -1) und Stationsfenster (idx ≥ 0) nach den abgenommenen Tafeln (Lord 6.12. 11:41).
/// Aufbau wie Undead Legacy (Master v18, 12a): drei Spalten Arbeitsfläche · Infotafel · Rucksack, Kopf mit Reitern bzw.
/// Stationsname und „Lager in der Nähe“, Warteschlange und Ausgabe unten. Regeln aus Kapitel 08 über Craft.*.
/// Bedienung: Maus (Klick, Ziehen, Rechtsklick), Tastatur/Controller (Fokus, Enter, Esc/Tab).
/// </summary>
public partial class CraftWindow : Control
{
    public const float W = 1560, H = 820, Cell = 72;
    private enum Side { Herstellen, Reparieren }

    private readonly IUiHost _host;
    private readonly int _idx;
    private readonly StationState _st;
    private Side _side = Side.Herstellen;
    private static string _cat = "Alle";
    private string _find = "";
    private Recipe _sel;
    private InvEntry _item;
    private Durable _repair;
    private string _repairId;
    private int _amount = 1;
    private string _note;
    private float _tick;

    private Control _win;
    private InfoPanel _info;
    private InventoryPanel _inv;
    private VBoxContainer _cats;
    private GridContainer _grid;
    private Label _listHead, _noteLabel, _burn, _queueHead;
    private readonly List<Slot> _recipeSlots = new(), _queue = new(), _out = new(), _stock = new();
    private readonly List<Recipe> _shown = new();
    private readonly List<(string id, Durable d)> _repairs = new();
    private Button _takeAll, _remove, _withdraw;
    private readonly Dictionary<Side, Button> _sideBtns = new();
    private readonly List<string> _catNames = new();

    public CraftWindow(IUiHost host, int idx)
    {
        _host = host; _idx = idx; _st = host.StationOf(idx);
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        AddChild(new ColorRect { Color = new Color(0, 0, 0, 0.55f), MouseFilter = MouseFilterEnum.Ignore, AnchorRight = 1, AnchorBottom = 1 });
        _win = new Control { Size = new Vector2(W, H), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_win);
        Build();
        Resized += Fit;
    }

    private bool Hand => _idx < 0;
    /// <summary>Rezepte, die dieses Fenster anbietet (Handfenster oder Station) – auch vom Test FahrzeugeBeta0431 aufgerufen.</summary>
    public static IEnumerable<Recipe> Rezepte(bool hand, StationKind station) => Craft.Angebot(hand ? null : station);
    private Inventory Inv => _host.Inv;
    private int _page, _rows = 7;
    private Label _pageLabel, _total;

    private void Page(int d) { _page += d; RefreshSlots(); }

    public override void _Ready()
    {
        UiSound.Install(this);
        if (!_hiddenKeep) UiSound.Play(Hand ? "rucksack_auf" : "fenster_auf");
        Fill();
    }

    public static double FillListMs, FillInfoMs, FillInvMs;
    private void Fill()
    {
        (_qLeft, _outSum, _frontOut) = (QueueLeft(), OutSum(), FrontOut());
        Fit();
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        RefreshAll();
        long t1 = System.Diagnostics.Stopwatch.GetTimestamp();
        ShowFirst();
        long t2 = System.Diagnostics.Stopwatch.GetTimestamp();
        double f = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        (FillListMs, FillInfoMs) = ((t1 - t0) * f, (t2 - t1) * f);
        if (!_hiddenKeep) _inv.FirstSlot?.CallDeferred(Control.MethodName.GrabFocus);
    }

    // Wiederverwendung (Leistungsprüfer 8.12. P1, Rucksack wird oft geöffnet): Fenster bleibt im Baum, wird nur aus- und
    // eingeblendet und neu gefüllt. Gilt nur für den Rucksack (idx -1); Stationsfenster werden weiter je Station gebaut.
    private bool _hiddenKeep;
    private int _openSerial;
    private static readonly Vector2 Off = new(-20000, 0);
    public bool Pooled => Hand;
    /// <summary>Ausblenden: außerhalb des Bildes, sichtbar bleibend (kein Neu-Layout beim Öffnen).</summary>
    public void HideKeep()
    {
        bool wasShown = !_hiddenKeep;
        _openSerial++;
        _hiddenKeep = true; Position = Off;
        if (wasShown) UiSound.Play(Hand ? "rucksack_zu" : "fenster_zu");
    }
    /// <summary>Öffnen in 3 Bildern außerhalb des Bildes (Liste, Infotafel, Rucksack), dann ins Bild (Leistungsprüfer 19:29).</summary>
    public async void Reopen()
    {
        int my = ++_openSerial;
        UiSound.Play(Hand ? "rucksack_auf" : "fenster_auf");
        var tree = GetTree();
        double f = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        _find = ""; _page = 0; _sel = null; _item = null; _repair = null; _amount = 1; _note = null;
        (_qLeft, _outSum, _frontOut) = (QueueLeft(), OutSum(), FrontOut());
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        RefreshAll();
        FillListMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * f;
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame); if (my != _openSerial) return;
        t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        ShowFirst();
        FillInfoMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * f;
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame); if (my != _openSerial) return;
        t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        // Rucksackseite hat RefreshSlots im ersten Schritt schon gesetzt (nur bei geändertem Stand)
        FillInvMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * f;
        _hiddenKeep = false; Position = Vector2.Zero;
        _inv.FirstSlot?.CallDeferred(Control.MethodName.GrabFocus);
    }
    /// <summary>Im Ladeablauf vorwärmen: einhängen, zwei Bilder fast durchsichtig zeichnen (Glyphen, Symbole, Shader), dann ausblenden.</summary>
    public async void WarmUp(Node parent)
    {
        _hiddenKeep = true;
        int my = _openSerial;
        var m = Modulate;
        Modulate = new Color(m.R, m.G, m.B, 0.01f);
        MouseFilter = MouseFilterEnum.Ignore;
        parent.AddChild(this);
        var tree = GetTree();
        for (int i = 0; i < 2; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        Modulate = m; MouseFilter = MouseFilterEnum.Stop;
        if (my == _openSerial) Position = Off;
    }

    /// <summary>Entwurfsgröße 1600 × 900, gleichmäßig skaliert und mittig.</summary>
    private void Fit()
    {
        var vp = Size.X > 0 ? Size : GetViewportRect().Size;
        float s = Math.Min(vp.X / 1600f, vp.Y / 900f);
        _win.Scale = new Vector2(s, s);
        _win.Position = (vp - new Vector2(W, H) * s) / 2;
    }

    // ───────────────────────── Aufbau ─────────────────────────

    private void Build()
    {
        var root = new VBoxContainer { Size = new Vector2(W, H) };
        root.AddThemeConstantOverride("separation", 8);
        _win.AddChild(root);
        root.AddChild(BuildHeader());

        var body = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 8);
        root.AddChild(body);

        if (_st.Kind == StationKind.Werkbank)
        {
            var side = new VBoxContainer();
            side.AddThemeConstantOverride("separation", 6);
            foreach (var (sd, icon, tip) in new[] { (Side.Herstellen, "werk", "Herstellen"), (Side.Reparieren, "hammer", "Reparieren (Wartung)") })
            {
                var b = UiStyle.IconBtn(icon, tip, 52, sd == _side);
                var sdd = sd;
                b.Pressed += () => { _side = sdd; _sel = null; _repair = null; _page = 0; RefreshAll(); ShowFirst(); };
                _sideBtns[sd] = b;
                side.AddChild(b);
            }
            var up = UiStyle.IconBtn("auf", "Aufwerten: kommt mit den Werkzeugstufen", 52);
            up.Disabled = true;
            side.AddChild(up);
            body.AddChild(side);
        }

        body.AddChild(BuildWork());
        _info = new InfoPanel { CustomMinimumSize = new Vector2(344, 0) };
        body.AddChild(_info);
        _inv = new InventoryPanel(_host)
        {
            Selected = e => { _item = e; _sel = null; _repair = null; ShowItem(); RefreshSlots(); },
            Quick = QuickMove,
            MenuActions = e => ItemActions(e, true),
            ExternalDrop = d => { TakeFromStation(d.From); },
        };
        body.AddChild(_inv);
    }

    private Control BuildHeader()
    {
        var head = new PanelContainer { CustomMinimumSize = new Vector2(0, 64) };
        head.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.PanelHead, UiStyle.PanelBorder, 1, 2, 6));
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 4);
        head.AddChild(row);
        if (Hand)
        {
            // wie im Vorbild: Titel links in einem eigenen Feld, daran anschließend die Reiter als große Symbolfelder
            var tbox = new PanelContainer { CustomMinimumSize = new Vector2(250, 0) };
            tbox.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Well, UiStyle.Well, 0, 2, 10));
            var title = UiStyle.Head("Rucksack", 26);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.VerticalAlignment = VerticalAlignment.Center;
            tbox.AddChild(title);
            row.AddChild(tbox);
            row.AddChild(UiStyle.Gap(6, 0));
            // Reiter wie im Vorbild; was es im Spiel noch nicht gibt, ist sichtbar, aber gesperrt.
            var tabs = new (string name, string icon, bool on)[]
            {
                ("Herstellen", "werk", true), ("Charakter", "person", false), ("Fertigkeiten", "hut", false), ("Stufen", "rang", false),
                ("Bücher", "buch", false), ("Forschung", "kolben", false), ("Karte", "karte", false), ("Aufträge", "ausruf", false),
                ("Herausforderungen", "pokal", false), ("Tagebuch", "tagebuch", false), ("Gruppe", "gruppe", false),
            };
            foreach (var t in tabs)
            {
                bool on = t.on || _host.HasTab(t.name);
                var b = UiStyle.IconBtn(t.icon, on ? t.name : t.name + " (kommt später)", 54, t.name == "Herstellen");
                b.Disabled = !on;
                if (!t.on && on) { string name = t.name; b.Pressed += () => _host.OpenTab(name); }
                row.AddChild(b);
            }
        }
        else
        {
            row.AddChild(new TextureRect { Texture = UiStyle.Icon(UiItems.Icon(Craft.KitOf(_st.Kind))), CustomMinimumSize = new Vector2(38, 38), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = UiStyle.Accent });
            var title = UiStyle.Head(Craft.StationName(_st.Kind), 26);
            title.VerticalAlignment = VerticalAlignment.Center;
            row.AddChild(title);
            row.AddChild(UiStyle.Gap(16, 0));
            int near = _host.NearbyStorage(_idx);
            var l = UiStyle.Text(near > 0 ? $"Lager in der Nähe: {near}" : "Kein Lager in der Nähe", 14, near > 0 ? UiStyle.Good : UiStyle.Faint);
            l.VerticalAlignment = VerticalAlignment.Center;
            l.TooltipText = "Zutaten aus Kisten in der Nähe nutzen (wie im Vorbild). Kommt mit den Lagerkisten.";
            l.MouseFilter = MouseFilterEnum.Pass;
            row.AddChild(l);
        }
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var hint = UiStyle.Text("Esc / Tab schließen", 13, UiStyle.Faint);
        hint.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(hint);
        var close = UiStyle.Btn("✕", false, 16);
        close.CustomMinimumSize = new Vector2(38, 38);
        close.Pressed += () => _host.Close();
        row.AddChild(close);
        return head;
    }

    private Control BuildWork()
    {
        var p = UiStyle.PanelBox(12);
        p.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 8);
        p.AddChild(v);

        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 8);
        _listHead = UiStyle.Head("Herstellen", 20);
        _listHead.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(_listHead);
        var find = new LineEdit { PlaceholderText = "Rezept suchen", CustomMinimumSize = new Vector2(190, 0), ClearButtonEnabled = true };
        find.AddThemeFontOverride("font", UiStyle.Body);
        find.AddThemeFontSizeOverride("font_size", 14);
        find.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.SlotBg, UiStyle.PanelBorder, 1, 2, 6));
        find.AddThemeStyleboxOverride("focus", UiStyle.Box(UiStyle.SlotBg, UiStyle.Accent, 1, 2, 6));
        find.TextChanged += s => { _find = s; _page = 0; RefreshSlots(); };
        top.AddChild(find);
        v.AddChild(top);

        // Stationsbestand: Brennstoff und Zubehör am Lagerfeuer, Materialbestand der Schmiede (Kapitel 08).
        var acc = Craft.Accepts(_st.Kind);
        if (acc.Length > 0)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 4);
            var lv = new VBoxContainer { CustomMinimumSize = new Vector2(150, 0) };
            lv.AddChild(UiStyle.Head(_st.Kind == StationKind.Lagerfeuer ? "Brennstoff" : "Schmiedebestand", 15, UiStyle.Dim));
            _burn = UiStyle.Text("", 14, UiStyle.Ink);
            _burn.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _burn.CustomMinimumSize = new Vector2(150, 0);
            lv.AddChild(_burn);
            row.AddChild(lv);
            foreach (var id in acc)
            {
                string sid = id;
                bool tool = Craft.FireTools.Contains(id);
                if (tool) row.AddChild(UiStyle.Gap(12, 0));
                var s = new Slot(Cell) { Tag = "stock", Caption = tool ? "Zubehör" : null, CaptionColor = UiStyle.Faint, Dashed = true };
                s.Set(id, 0);
                s.Accepts = d => d.Id == sid && d.From?.Tag == "inv";
                s.Dropped = d => Deposit(sid, d.Count);
                s.Clicked = (sl, mb, _) => TakeFromStation(sl);
                _stock.Add(s);
                row.AddChild(s);
            }
            row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            _withdraw = UiStyle.Btn("Alles entnehmen", false, 14);
            _withdraw.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            _withdraw.Pressed += () => { int n = Craft.Withdraw(_st, Inv); Changed($"{n} Teile entnommen."); };
            row.AddChild(_withdraw);
            v.AddChild(row);
        }

        var mid = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        mid.AddThemeConstantOverride("separation", 8);
        _cats = new VBoxContainer();
        _cats.AddThemeConstantOverride("separation", 4);
        mid.AddChild(_cats);
        // Seitenweise wie im Vorbild (‹ 1 › … insgesamt), Mausrad blättert
        _rows = Hand ? 7 : acc.Length > 0 ? 4 : 5;
        var gv = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        gv.AddThemeConstantOverride("separation", 6);
        _grid = new GridContainer { Columns = 9, SizeFlagsVertical = SizeFlags.ExpandFill };
        _grid.AddThemeConstantOverride("h_separation", 4); _grid.AddThemeConstantOverride("v_separation", 4);
        _grid.GuiInput += e =>
        {
            if (e is InputEventMouseButton w && w.Pressed && w.ButtonIndex is MouseButton.WheelDown or MouseButton.WheelUp)
            { Page(w.ButtonIndex == MouseButton.WheelDown ? 1 : -1); _grid.AcceptEvent(); }
        };
        gv.AddChild(_grid);
        var foot = new HBoxContainer();
        foot.AddThemeConstantOverride("separation", 6);
        var hand = UiStyle.IconBtn("hand", "Ziehen: Gegenstände mit der Maus verschieben", 34);
        hand.Disabled = true;
        foot.AddChild(hand);
        foot.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var prev = UiStyle.Btn("‹", false, 20, true); prev.CustomMinimumSize = new Vector2(34, 34); prev.Pressed += () => Page(-1);
        _pageLabel = UiStyle.Text("1", 20, UiStyle.Bright, UiStyle.CondBold);
        _pageLabel.HorizontalAlignment = HorizontalAlignment.Center; _pageLabel.CustomMinimumSize = new Vector2(46, 0); _pageLabel.VerticalAlignment = VerticalAlignment.Center;
        var next = UiStyle.Btn("›", false, 20, true); next.CustomMinimumSize = new Vector2(34, 34); next.Pressed += () => Page(1);
        foot.AddChild(prev); foot.AddChild(_pageLabel); foot.AddChild(next);
        foot.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _total = UiStyle.Text("", 16, UiStyle.Faint, UiStyle.CondBold);
        _total.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_total);
        gv.AddChild(foot);
        mid.AddChild(gv);
        v.AddChild(mid);

        _queueHead = UiStyle.Head(Hand ? "Herstellungsliste · läuft auch unterwegs" : _st.Kind == StationKind.Lagerfeuer ? "Warteschlange · läuft, solange das Feuer brennt" : "Warteschlange", 14, UiStyle.Dim);
        v.AddChild(_queueHead);
        var q = new HBoxContainer();
        q.AddThemeConstantOverride("separation", 4);
        for (int k = 0; k < 5; k++)
        {
            int kk = k;
            var s = new Slot(Cell) { Tag = "queue", Index = k, CanDrag = false, Dashed = true };
            s.Clicked = (sl, mb, _) => { if (mb == MouseButton.Right && kk < _st.Queue.Count) { var n = Craft.Get(_st.Queue[kk].Recipe).Name; UiSound.Play("herstellen_abbruch"); Craft.Cancel(_st, kk, Inv); _qLeft = QueueLeft(); Changed($"{n} abgebrochen, Zutaten zurück im Rucksack."); } };
            _queue.Add(s);
            q.AddChild(s);
        }
        q.AddChild(UiStyle.Gap(8, 0));
        var qh = UiStyle.Text("Rechtsklick bricht ab, Zutaten kommen zurück.", 13, UiStyle.Faint);
        qh.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        qh.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        qh.VerticalAlignment = VerticalAlignment.Center;
        q.AddChild(qh);
        v.AddChild(q);

        if (!Hand)
        {
            v.AddChild(UiStyle.Head("Ausgabe", 14, UiStyle.Dim));
            var o = new HBoxContainer();
            o.AddThemeConstantOverride("separation", 4);
            for (int k = 0; k < StationState.OutputSlots; k++)
            {
                var s = new Slot(Cell) { Tag = "out", Index = k, Dashed = true };
                s.Clicked = (sl, mb, _) => TakeFromStation(sl);
                _out.Add(s);
                o.AddChild(s);
            }
            o.AddChild(UiStyle.Gap(8, 0));
            _takeAll = UiStyle.Btn("Alles nehmen", true, 15);
            _takeAll.CustomMinimumSize = new Vector2(130, 40);
            _takeAll.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            _takeAll.Pressed += () => { int n = Craft.Collect(_st, Inv); Changed($"{n} Teile eingesteckt."); };
            o.AddChild(_takeAll);
            o.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            _remove = UiStyle.Btn("Abbauen", false, 14);
            _remove.TooltipText = "Station abbauen, der Bausatz kommt zurück in den Rucksack. Nur wenn sie leer ist.";
            _remove.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            _remove.Pressed += () => _host.RemoveStation(_idx);
            o.AddChild(_remove);
            v.AddChild(o);
        }

        _noteLabel = UiStyle.Text("", 14, UiStyle.Gold);
        _noteLabel.CustomMinimumSize = new Vector2(0, 20);
        v.AddChild(_noteLabel);
        return p;
    }

    // ───────────────────────── Daten ─────────────────────────

    private bool Known(Recipe r) => r.Knowledge == null || _host.Known.Contains(r.Knowledge);

    /// <summary>Rezepte der Liste: an Stationen die eigenen, im Rucksack alle (fremde mit Stationshinweis, wie im Vorbild).</summary>
    // Rezeptreihenfolge zwischengespeichert, neu nur wenn sich das Wissen ändert (vorher LINQ-Sortierung je Auffrischen, 4×/s)
    private readonly List<Recipe> _recipes = new();
    private int _recipesKnown = -1;
    private List<Recipe> Recipes()
    {
        if (_recipesKnown == _host.Known.Count && _recipes.Count > 0) return _recipes;
        _recipesKnown = _host.Known.Count;
        _recipes.Clear();
        _recipes.AddRange(Rezepte(Hand, _st.Kind)
            .OrderBy(r => r.Station == _st.Kind ? 0 : 1).ThenBy(r => Known(r) ? 0 : 1));
        return _recipes;
    }
    private static Dictionary<StationKind, string> _kitBadge;
    private static string KitBadge(StationKind k)
    {
        if (_kitBadge == null)
        {
            _kitBadge = new();
            foreach (var kv in Craft.Kits) if (!_kitBadge.ContainsKey(kv.Value)) _kitBadge[kv.Value] = UiItems.Icon(kv.Key);
        }
        return _kitBadge.GetValueOrDefault(k) ?? "werk";
    }
    /// <summary>Billige Kennung des Rucksack- und Stationsstands: ändert sie sich nicht, bleiben Plätze und Infotafel unberührt.</summary>
    private long StateSig()
    {
        long h = 17;
        foreach (var kv in Inv.Items) h = h * 31 + (kv.Key.GetHashCode() ^ (kv.Value * 7919));
        foreach (var kv in Inv.Inst) { h = h * 31 + kv.Value.Count; foreach (var d in kv.Value) h = h * 31 + d.Q * 1009 + (int)(d.Cond * 1000); }
        foreach (var kv in _st.Stock) h = h * 31 + (kv.Key.GetHashCode() ^ kv.Value);
        h = h * 31 + _host.Known.Count;
        return h;
    }
    private Recipe[] _slotRecipe = Array.Empty<Recipe>();
    private long[] _slotSig = Array.Empty<long>();
    private bool[] _slotSel = Array.Empty<bool>();

    private List<string> Categories() => new[] { "Alle" }.Concat(Recipes().Select(r => r.Category).Distinct()).ToList();

    private int Have(string id) => _st.Kind == StationKind.Schmiede && Craft.ForgeStock.Contains(id) ? _st.Stock.GetValueOrDefault(id) : Inv.Count(id);

    private int MaxCraft(Recipe r)
    {
        if (r.Station != _st.Kind || !Known(r)) return 1;
        return Craft.MaxCount(r, Inv, _host.Known, _st);
    }

    // ───────────────────────── Auffrischen ─────────────────────────

    private void RefreshAll()
    {
        _profT0 = System.Diagnostics.Stopwatch.GetTimestamp();
        foreach (var (s, b) in _sideBtns) UiStyle.SetActive(b, s == _side);
        if (_side == Side.Herstellen)
        {
            var cats = Categories();
            if (!cats.Contains(_cat)) _cat = "Alle";
            // gleiche Kategorien wie zuletzt: Knöpfe behalten, nur den aktiven umschalten (kein Neuaufbau beim Wiederöffnen)
            bool same = _catNames.Count == cats.Count && _cats.GetChildCount() == cats.Count;
            for (int i = 0; same && i < cats.Count; i++) same = _catNames[i] == cats[i];
            if (same)
            {
                for (int i = 0; i < cats.Count; i++) UiStyle.SetActive((Button)_cats.GetChild(i), cats[i] == _cat);
            }
            else
            {
                foreach (var c in _cats.GetChildren()) { _cats.RemoveChild(c); c.QueueFree(); }
                _catNames.Clear();
                foreach (var c in cats)
                {
                    string cc = c;
                    var b = UiStyle.IconBtn(c == "Alle" ? "alle" : UiItems.CategoryIcon(c), c, 46, c == _cat);
                    b.Pressed += () => { _cat = cc; _page = 0; RefreshAll(); };
                    _cats.AddChild(b);
                    _catNames.Add(c);
                }
            }
        }
        else if (_cats.GetChildCount() > 0) { foreach (var c in _cats.GetChildren()) { _cats.RemoveChild(c); c.QueueFree(); } _catNames.Clear(); }
        long tc = System.Diagnostics.Stopwatch.GetTimestamp();
        RefreshSlots();
        ProfCats = (tc - _profT0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }
    private long _profT0;
    public static double ProfCats, ProfList, ProfRest;

    private void RefreshSlots()
    {
        long p0 = System.Diagnostics.Stopwatch.GetTimestamp(); long p1 = p0;
        if (_st.Removed) { _host.Close(); return; }
        var inv = Inv;
        _shown.Clear(); _repairs.Clear();
        if (_side == Side.Herstellen)
        {
            foreach (var r in Recipes())
                if ((_cat == "Alle" || r.Category == _cat) && (_find.Length == 0 || r.Name.Contains(_find, StringComparison.CurrentCultureIgnoreCase)))
                    _shown.Add(r);
            _listHead.Text = $"HERSTELLEN · {Craft.StationName(_st.Kind).ToUpperInvariant()} · {_shown.Count} REZEPTE";
        }
        else
        {
            foreach (var (id, list) in inv.Inst) foreach (var d in list.OrderBy(x => x.Cond)) _repairs.Add((id, d));
            _listHead.Text = $"REPARIEREN · {_repairs.Count} STÜCKE";
        }
        int n = _side == Side.Herstellen ? _shown.Count : _repairs.Count;
        int need = 9 * _rows;
        int pages = Math.Max(1, (n + need - 1) / need);
        _page = Math.Clamp(_page, 0, pages - 1);
        int off = _page * need;
        _pageLabel.Text = (_page + 1).ToString();
        _total.Text = $"{n} insgesamt";
        while (_recipeSlots.Count < need)
        {
            var s = new Slot(Cell) { Tag = "recipe", Index = _recipeSlots.Count, CanDrag = false };
            s.Clicked = OnRecipeClick;
            _grid.AddChild(s);
            _recipeSlots.Add(s);
        }
        while (_recipeSlots.Count > need) { var s = _recipeSlots[^1]; _recipeSlots.RemoveAt(_recipeSlots.Count - 1); s.QueueFree(); }
        if (_slotRecipe.Length != _recipeSlots.Count) { _slotRecipe = new Recipe[_recipeSlots.Count]; _slotSig = new long[_recipeSlots.Count]; _slotSel = new bool[_recipeSlots.Count]; for (int k = 0; k < _slotSig.Length; k++) _slotSig[k] = long.MinValue; }
        long sig = StateSig();
        for (int k = 0; k < _recipeSlots.Count; k++)
        {
            var s = _recipeSlots[k];
            if (_side == Side.Herstellen)
            {
                // nur geänderte Plätze anfassen (gleiches Rezept, gleicher Stand, gleiche Auswahl → nichts setzen)
                var rk = off + k < _shown.Count ? _shown[off + k] : null;
                bool sel = rk != null && rk == _sel;
                if (_slotSig[k] == sig && _slotRecipe[k] == rk && _slotSel[k] == sel && s.Index == off + k) continue;
                _slotSig[k] = sig; _slotRecipe[k] = rk; _slotSel[k] = sel;
            }
            else _slotSig[k] = long.MinValue;
            s.Index = off + k;
            s.Locked = s.Dim = s.Selected = false; s.Caption = null; s.Badge = null; s.CountText = null; s.Background = null; s.CaptionTop = true; s.CaptionColor = UiStyle.Gold;
            if (_side == Side.Herstellen)
            {
                var r = off + k < _shown.Count ? _shown[off + k] : null;
                if (r == null) { s.Set(null, 0); continue; }
                bool known = Known(r), here = r.Station == _st.Kind;
                bool can = here && known && Craft.Missing(r, inv, _host.Known, 1, _st) == null;
                s.Set(r.Out.id, r.Out.n, Inventory.IsDurable(r.Out.id) ? Craft.QualityOf(r.Station) : 0);
                s.Locked = !known;
                s.Dim = !can;
                if (!here) s.Badge = KitBadge(r.Station);
                else if (r.Tool != null) s.Badge = "topf";
                s.Selected = r == _sel;
                s.TooltipText = r.Name + (!known ? " (Wissen fehlt)" : !here ? $" ({Craft.StationName(r.Station)})" : can ? "" : " (Zutaten fehlen)");
            }
            else
            {
                if (off + k >= _repairs.Count) { s.Set(null, 0); continue; }
                var (id, d) = _repairs[off + k];
                s.Set(id, 1, d.Q, d.Cond);
                s.CountText = $"{d.Cond * 100:0}%";
                s.CountColor = d.Cond < 0.25f ? UiStyle.Bad : UiStyle.Dim;
                s.Dim = d.Cond >= 0.99f;
                s.Selected = d == _repair;
            }
        }

        p1 = System.Diagnostics.Stopwatch.GetTimestamp();
        ProfList = (p1 - p0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        for (int k = 0; k < _queue.Count; k++)
        {
            var s = _queue[k];
            if (k >= _st.Queue.Count) { s.Set(null, 0); s.Caption = null; s.Progress = -1; s.TooltipText = ""; continue; }
            var j = _st.Queue[k];
            var r = Craft.Get(j.Recipe);
            s.Set(r.Out.id, j.Count * r.Out.n);
            float left = r.Minutes - j.Done + r.Minutes * (j.Count - 1);
            bool waits = k > 0 || WaitReason() != null;
            s.Caption = k == 0 && !waits ? UiStyle.Min(left) : "wartet";
            s.CaptionColor = k == 0 && !waits ? UiStyle.Gold : UiStyle.Faint;
            s.Progress = k == 0 ? j.Done / r.Minutes : -1;
            s.TooltipText = $"{r.Name} × {j.Count}" + (k == 0 && WaitReason() is { } why ? $" · wartet: {why}" : "") + "\nRechtsklick: abbrechen";
        }

        if (_out.Count > 0)
        {
            var outs = _st.Output.ToList();
            for (int k = 0; k < _out.Count; k++)
            {
                if (k < outs.Count) { var (id, c) = outs[k]; _out[k].Set(id, c, Inventory.IsDurable(id) ? Craft.QualityOf(_st.Kind) : 0); _out[k].Tag = "out"; _out[k].TooltipText = UiItems.Name(id) + $" × {c} · Klick oder Ziehen: einstecken"; }
                else _out[k].Set(null, 0);
            }
            _takeAll.Disabled = _st.Output.Count == 0;
            _remove.Disabled = _st.Queue.Count > 0 || _st.Output.Count > 0 || _st.Stock.Count > 0;
        }

        foreach (var s in _stock)
        {
            int c = _st.Stock.GetValueOrDefault(s.Id);
            s.Count = c;
            s.CountText = c.ToString();
            s.CountColor = c > 0 ? UiStyle.Ink : UiStyle.Faint;
            s.Dim = c == 0;
            s.Dashed = c == 0;
            s.TooltipText = $"{UiItems.Name(s.Id)}: {c} in der Station" + (Craft.Fuel.TryGetValue(s.Id, out var m) ? $" · je {m:0} min Brennzeit" : "") + "\nAus dem Rucksack hierher ziehen oder dort Rechtsklick. Klick: entnehmen.";
            s.QueueRedraw();
        }
        if (_burn != null)
        {
            if (_st.Kind == StationKind.Lagerfeuer)
            {
                float m = Craft.FuelMinutes(_st);
                _burn.Text = m > 0 ? $"Brennzeit {UiStyle.Min(m)}" + (_st.Burn > 0 ? " · brennt" : "") : "Kein Brennstoff";
                _burn.AddThemeColorOverride("font_color", m > 0 ? (_st.Burn > 0 ? UiStyle.Gold : UiStyle.Ink) : UiStyle.Bad);
            }
            else _burn.Text = "Schrott und Holzkohle werden aus dem Bestand genommen.";
            _withdraw.Disabled = _st.Stock.Count == 0;
        }
        _noteLabel.Text = _note ?? WaitReason() ?? "";
        // Rucksackseite nur bei geändertem Stand neu setzen (vorher bei jedem Auffrischen, 4×/s und doppelt beim Öffnen)
        long isig = sig * 31 + (_item?.GetHashCode() ?? 0) * 17 + (_inv.Current?.GetHashCode() ?? 0);
        if (isig != _invSig) { _invSig = isig; _inv.Refresh(); }
        ProfRest = (System.Diagnostics.Stopwatch.GetTimestamp() - p1) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }
    private long _invSig = long.MinValue;


    private string WaitReason()
    {
        if (_st.Queue.Count == 0) return null;
        var r = Craft.Get(_st.Queue[0].Recipe);
        if (!Hand && !_st.Output.ContainsKey(r.Out.id) && _st.Output.Count >= StationState.OutputSlots) return "Ausgabe ist voll.";
        if (r.Tool != null && _st.Stock.GetValueOrDefault(r.Tool) <= 0) return $"{UiItems.Name(r.Tool)} fehlt in der Station.";
        if (_st.Kind == StationKind.Lagerfeuer && Craft.FuelMinutes(_st) <= 0) return "Kein Brennstoff im Feuer.";
        return null;
    }

    private static string ShortStation(StationKind k) => k switch { StationKind.Lagerfeuer => "Feuer", StationKind.Chemie => "Chemie", StationKind.Betonmischer => "Mischer", _ => Craft.StationName(k) };

    // ───────────────────────── Infotafel ─────────────────────────

    private void ShowFirst()
    {
        if (_side == Side.Herstellen && _sel == null) _sel = _shown.FirstOrDefault(r => r.Station == _st.Kind && Known(r)) ?? _shown.FirstOrDefault();
        if (_side == Side.Reparieren && _repair == null && _repairs.Count > 0) (_repairId, _repair) = _repairs[0];
        ShowSelection();
    }

    private (Side side, Recipe sel, InvEntry item, Durable rep, int amount, long sig) _infoKey;
    private void ShowSelection()
    {
        // Infotafel nur neu setzen, wenn sich Auswahl oder Stand geändert hat (Leistungsprüfer 8.12. 20:11)
        var key = (_side, _sel, _item, _repair, _amount, StateSig());
        if (key == _infoKey) { RefreshSlots(); return; }
        ShowSelectionCore();
        _infoKey = key;
        RefreshSlots();
    }
    private void ShowSelectionCore()
    {
        if (_side == Side.Reparieren) { if (_repair != null) ShowRepair(); else _info.Empty("Nichts zu reparieren. Werkzeuge und Waffen nutzen sich ab und werden hier mit Schrott oder Holz instand gesetzt."); }
        else if (_sel != null) ShowRecipe();
        else if (_item != null) ShowItem();
        else _info.Empty("Rezept oder Gegenstand wählen.");
    }

    private void ShowRecipe()
    {
        _infoKey = default;
        var r = _sel;
        var inv = Inv;
        bool known = Known(r), here = r.Station == _st.Kind;
        int max = MaxCraft(r);
        _amount = Math.Clamp(_amount, 1, Math.Max(1, max));
        string miss = here ? Craft.Missing(r, inv, _host.Known, _amount, _st) : null;
        bool durable = Inventory.IsDurable(r.Out.id);
        _info.Clear();
        _info.Head(durable ? Craft.QualityOf(r.Station) : 0, r.Name, $"{UiItems.Group(r.Out.id)} · {Craft.StationName(r.Station)}", r.Out.id);
        bool full = _st.Queue.Count >= 5;
        _info.Actions(new[]
        {
            new InfoAction("Herstellen", "Enter", () => Enqueue(_amount), true, here && miss == null && !full, full ? "Warteschlange voll (5)" : miss),
            new InfoAction($"Alle herstellen ({max})", "Umschalt+Enter", () => Enqueue(max), false, here && max > 0 && known && !full),
        });
        if (here && known) _info.Stepper(_amount, max, a => { _amount = a; ShowRecipe(); });
        var costs = r.In.Select(x => new InfoCost(x.id, Have(x.id), x.n * _amount, _st.Kind == StationKind.Schmiede && Craft.ForgeStock.Contains(x.id) ? "Bestand" : null)).ToList();
        if (r.Tool != null) costs.Add(new InfoCost(r.Tool, here ? _st.Stock.GetValueOrDefault(r.Tool) : 0, 1, "Zubehör"));
        _info.Costs("Zutaten", costs);
        var stats = new List<InfoStat>
        {
            new("uhr", "Herstellzeit", UiStyle.Min(r.Minutes * _amount)),
            new("paket", "Ergibt", $"{r.Out.n * _amount} × {UiItems.Name(r.Out.id)}"),
        };
        if (r.Station == StationKind.Lagerfeuer) stats.Add(new("feuer", "Brennstoff", UiStyle.Min(r.Minutes * _amount)));
        if (durable) stats.Add(new("schild", "Qualität", Inventory.QualityName(Craft.QualityOf(r.Station)), UiStyle.QualityFg[Craft.QualityOf(r.Station)]));
        if (r.Knowledge != null) stats.Add(new("buch", "Wissen", Craft.Knowledge[r.Knowledge].name + (known ? " ✓" : ""), known ? UiStyle.Good : UiStyle.Bad));
        if (!here) stats.Add(new("werk", "Benötigt", Craft.StationName(r.Station), UiStyle.Bad));
        _info.Stats(stats);
        _info.Desc(Inventory.Defs.TryGetValue(r.Out.id, out var d) ? d.Use : null);
        if (!known) _info.Desc($"Gesperrt. Lernen: {Craft.Knowledge[r.Knowledge].source}.", UiStyle.Bad);
        else if (!here) _info.Desc($"Wird an der Station {Craft.StationName(r.Station)} hergestellt.", UiStyle.Bad);
        else if (miss != null) _info.Desc(char.ToUpper(miss[0]) + miss[1..] + ".", UiStyle.Bad);
        float mass = Inventory.Defs.TryGetValue(r.Out.id, out var od) ? od.Mass * r.Out.n * _amount : 0;
        _info.Footer(r.Category, UiStyle.Kg(mass));
    }

    private void ShowItem()
    {
        _infoKey = default;
        var e = _item;
        var inv = Inv;
        if (e == null || inv.Count(e.Id) <= 0) { _item = null; _info.Empty("Rezept oder Gegenstand wählen."); return; }
        var def = Inventory.Defs[e.Id];
        int q = e.Dur?.Q ?? 0;
        _info.Clear();
        _info.Head(q, def.Name, UiItems.Group(e.Id) + (q > 0 ? " · " + Inventory.QualityName(q) : ""), e.Id);
        var acts = ItemActions(e, false).Where(a => a != null).ToList();
        _info.Actions(acts);
        var stats = new List<InfoStat>
        {
            new("stapel", "Im Rucksack", inv.Count(e.Id).ToString()),
            new("gewicht", "Masse", $"{UiStyle.Kg(def.Mass)} je Stück"),
        };
        if (e.Dur != null)
        {
            stats.Add(new("schild", "Qualität", Inventory.QualityName(e.Dur.Q), UiStyle.QualityFg[Math.Clamp(e.Dur.Q, 0, 6)]));
            stats.Add(new("herz", "Zustand", $"{e.Dur.Cond * 100:0} %", e.Dur.Cond < 0.25f ? UiStyle.Bad : UiStyle.Good));
            stats.Add(new("axt", "Wirkung", "× " + UiStyle.Num(Inventory.QualityFactor(e.Dur.Q) * (e.Dur.Cond < 0.25f ? 0.75f : 1f))));
            if (Craft.BaseDamage(e.Id) > 14f && e.Id is "keule" or "rohr" or "machete") stats.Add(new("messer", "Schaden", $"{Craft.BaseDamage(e.Id) * Inventory.QualityFactor(e.Dur.Q):0}"));
        }
        if (Craft.Fuel.TryGetValue(e.Id, out var fm)) stats.Add(new("feuer", "Brennzeit", UiStyle.Min(fm)));
        if (UiItems.MadeBy(e.Id) is { } mr) stats.Add(new("werk", "Herstellung", Craft.StationName(mr.Station)));
        _info.Stats(stats);
        _info.Desc(def.Use);
        _info.Footer(e.Count > 1 ? $"Stapel {e.Count}" : "", UiStyle.Kg(def.Mass * e.Count));
    }

    private void ShowRepair()
    {
        _infoKey = default;
        var d = _repair; var id = _repairId;
        var inv = Inv;
        if (d == null || !inv.Inst.TryGetValue(id, out var l) || !l.Contains(d)) { _repair = null; _info.Empty("Stück wählen."); return; }
        var (cid, cn) = Craft.MaintainCost(id);
        bool need = d.Cond < 0.99f, can = inv.Count(cid) >= cn;
        _info.Clear();
        _info.Head(d.Q, UiItems.Name(id), $"{UiItems.Group(id)} · {Inventory.QualityName(d.Q)}", id);
        _info.Actions(new[]
        {
            new InfoAction("Instand setzen", "Enter", () =>
            {
                if (!inv.Take(cid, cn)) { Note($"Fehlt: {cn} × {UiItems.Name(cid)}."); return; }
                d.Cond = 1f; UiSound.Play("reparieren"); Changed($"{UiItems.Name(id)} instand gesetzt."); ShowRepair();
            }, true, need && can, !need ? "Zustand ist voll." : can ? null : $"Fehlt: {cn} × {UiItems.Name(cid)}"),
        });
        _info.Costs("Kosten", new[] { new InfoCost(cid, inv.Count(cid), cn) });
        _info.Stats(new[]
        {
            new InfoStat("herz", "Zustand", $"{d.Cond * 100:0} % → 100 %", d.Cond < 0.25f ? UiStyle.Bad : UiStyle.Ink),
            new InfoStat("schild", "Qualität", Inventory.QualityName(d.Q), UiStyle.QualityFg[Math.Clamp(d.Q, 0, 6)]),
        });
        _info.Desc("Wartung an der Werkbank setzt den Zustand wieder auf voll. Unter 25 % wirkt ein Stück nur noch zu drei Vierteln.");
        _info.Footer("", UiStyle.Kg(Inventory.Defs[id].Mass));
    }

    // ───────────────────────── Handlungen ─────────────────────────

    private void OnRecipeClick(Slot s, MouseButton mb, bool shift)
    {
        if (_side == Side.Reparieren)
        {
            if (s.Index >= _repairs.Count) return;
            (_repairId, _repair) = _repairs[s.Index];
            _item = null; _inv.Current = null;
            ShowSelection();
            return;
        }
        if (s.Index >= _shown.Count) return;
        var r = _shown[s.Index];
        if (_sel != r) _amount = 1;
        _sel = r; _item = null; _inv.Current = null;
        if (shift && r.Station == _st.Kind) { Enqueue(1); return; }
        ShowSelection();
    }

    private void Enqueue(int n)
    {
        if (_sel == null || n <= 0) return;
        var e = Craft.Enqueue(_st, _sel, Inv, _host.Known, n);
        if (e == null) UiSound.Play("herstellen_start");
        _qLeft = QueueLeft();
        Changed(e == null ? $"Eingereiht: {n} × {_sel.Name}." : $"Nicht möglich: {e}.");
        _amount = 1;
        ShowRecipe();
    }

    private void Deposit(string id, int n)
    {
        int k = Craft.Deposit(_st, Inv, id, n);
        if (k > 0) { if (Craft.Fuel.ContainsKey(id)) UiSound.Play("station_brennstoff"); else UiSound.Item("gegenstand_ablegen", id); }
        Changed(k > 0 ? $"{k} × {UiItems.Name(id)} eingelegt." : Craft.FireTools.Contains(id) ? $"{UiItems.Name(id)} ist schon eingesetzt." : "Nichts eingelegt.");
        if (_item != null) ShowItem();
    }

    /// <summary>Rechtsklick im Rucksack: in die offene Station legen, wenn sie es annimmt.</summary>
    /// <summary>Befehle für einen Rucksack-Gegenstand: Infotafel und Rechtsklick-Menü (Lord 6.12.).</summary>
    private List<InfoAction> ItemActions(InvEntry e, bool menu)
    {
        var extra = new List<InfoAction>();
        if (!Hand && Craft.Accepts(_st.Kind).Contains(e.Id))
        {
            extra.Add(new($"In die Station legen ({e.Count})", "Umschalt", () => Deposit(e.Id, e.Count), true));
            if (e.Count > 1) extra.Add(new("1 in die Station legen", "", () => Deposit(e.Id, 1)));
            extra.Add(null);
        }
        return ItemMenu.For(_host, e, n => { Changed(n); if (n != null) Note(n); ShowItem(); }, menu ? () => { _item = e; _sel = null; _repair = null; ShowItem(); RefreshSlots(); } : null, extra);
    }

    private bool QuickMove(InvEntry e)
    {
        if (Hand || !Craft.Accepts(_st.Kind).Contains(e.Id)) return false;
        Deposit(e.Id, e.Count);
        return true;
    }

    /// <summary>Ein Fach der Station leeren: Ausgabe (mit Stationsqualität) oder Bestand.</summary>
    private void TakeFromStation(Slot s)
    {
        if (s?.Id == null) return;
        string id = s.Id;
        if (s.Tag == "out" && _st.Output.TryGetValue(id, out int c))
        {
            Inv.Add(id, c, Craft.QualityOf(_st.Kind));
            _st.Output.Remove(id);
            Changed($"{c} × {UiItems.Name(id)} eingesteckt.");
        }
        else if (s.Tag == "stock" && _st.Stock.TryGetValue(id, out int k) && k > 0)
        {
            Inv.Add(id, k);
            _st.Stock.Remove(id);
            Changed($"{k} × {UiItems.Name(id)} entnommen.");
        }
    }

    /// <summary>Für die Vorschau: Gegenstand im Rucksack wählen.</summary>
    public void SelectItem(string id)
    {
        _item = InventoryPanel.Entries(Inv).FirstOrDefault(e => e.Id == id);
        _inv.Current = _item; _sel = null; _repair = null;
        ShowSelection();
    }

    /// <summary>Für die Vorschau: Rechtsklick-Menü an einem Gegenstand.</summary>
    public void OpenItemMenu(string id) => _inv.OpenMenu(id);

    /// <summary>Für die Vorschau: Reiter Reparieren (Werkbank).</summary>
    public void ShowRepairTab()
    {
        if (_st.Kind != StationKind.Werkbank) return;
        _side = Side.Reparieren; _sel = null; _repair = null;
        RefreshAll(); ShowFirst();
    }

    private void Note(string text) { _note = text; _noteLabel.Text = text ?? ""; UiSound.NoteSound(text); }

    private void Changed(string note)
    {
        if (note != null) { _note = note; UiSound.NoteSound(note); }
        _host.StationChanged(_idx);
        RefreshSlots();
    }

    public override void _Process(double delta)
    {
        if (_hiddenKeep) return;
        _tick += (float)delta;
        if (_tick < 0.25f) return;
        _tick = 0;
        // fertiges Stück: Warteschlange kürzer oder mehr in der Ausgabe, ohne Abbruch (Klang herstellen_fertig)
        int q = QueueLeft(), o = OutSum();
        if (q < _qLeft || o > _outSum) UiSound.Item("herstellen_fertig", _frontOut);
        _qLeft = q; _outSum = o; _frontOut = FrontOut();
        RefreshSlots();
    }

    private int _qLeft, _outSum;
    private string _frontOut;
    private int QueueLeft() => _st.Queue.Sum(j => j.Count);
    private int OutSum() => _st.Output.Values.Sum();
    private string FrontOut() => _st.Queue.Count > 0 ? Craft.Get(_st.Queue[0].Recipe)?.Out.id : null;

    public override void _ExitTree() { if (!_hiddenKeep) UiSound.Play(Hand ? "rucksack_zu" : "fenster_zu"); }

    private static void Press(Button b) { if (b != null && !b.Disabled) b.EmitSignal(BaseButton.SignalName.Pressed); }

    public override void _Input(InputEvent e)
    {
        if (_hiddenKeep) return;
        if (e is InputEventKey k && k.Pressed && !k.Echo)
        {
            bool typing = GetViewport().GuiGetFocusOwner() is LineEdit;
            if (k.Keycode == Key.Escape || !typing && k.Keycode is Key.Tab or Key.I) { _host.Close(); GetViewport().SetInputAsHandled(); return; }
            if (typing) return;
            if (k.Keycode is Key.Enter or Key.KpEnter && GetViewport().GuiGetFocusOwner() is not Button)
            {
                if (_side == Side.Reparieren) Press(_info.Buttons.FirstOrDefault());
                else if (_sel != null) Enqueue(k.ShiftPressed ? MaxCraft(_sel) : _amount);
                GetViewport().SetInputAsHandled();
            }
            else if (k.Keycode == Key.E && _item != null && _info.Buttons.Count > 0 && (Player.Usable.Contains(_item.Id) || Craft.Kits.ContainsKey(_item.Id) || _item.Id == "forschungsakte"))
            { Press(_info.Buttons[0]); GetViewport().SetInputAsHandled(); }
            else if (k.Keycode == Key.Delete && _item != null)
            { Press(_info.Buttons.LastOrDefault()); GetViewport().SetInputAsHandled(); }
        }
        else if (e.IsActionPressed("ui_cancel")) { _host.Close(); GetViewport().SetInputAsHandled(); }
    }
}
