using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.UI.Kit;
using LordSurvival.World;

namespace LordSurvival.UI.Trade;

/// <summary>
/// Händlerfenster nach Tafel 6b (Lord 6.12. 11:50), Aufbau wie windowTrader im Vorbild: links Ware mit Kategorie-Spalte
/// und 6-spaltigem Raster (Preis im Fach), unten Ruf und „Neue Ware in …“, Mitte Infotafel, rechts der Rucksack.
/// Kaufen und Verkaufen über die Regeln aus Kapitel 09 (World.Trade): Rufstufen, Ankaufsgrenze je Tag, Bestand je 3 Tage.
/// Das Spiel ruft vorher Trade.Refresh auf.
/// </summary>
public partial class TradeWindow : UiWindow
{
    private static readonly (string name, string icon)[] Cats =
    {
        ("Alle", "alle"), ("Waffe", "axt"), ("Werkzeug", "hammer"), ("Arznei", "verband"), ("Nahrung", "dose"), ("Rohstoff", "holz"), ("Bauteil", "block"), ("Sonstiges", "paket"),
    };

    private const float Cell = 80;
    private readonly IUiHost _host;
    private readonly Trader _t;
    private readonly TraderState _st;
    private readonly double _minutes;
    private readonly Action _openQuests;
    private readonly int _questCount;
    private string _cat = "Alle", _find = "";
    private string _sel;          // gewählte Ware
    private InvEntry _item;       // gewählter Gegenstand im Rucksack (Verkauf)
    private int _amount = 1;

    private readonly GridContainer _grid = new() { Columns = 6 };
    private readonly List<Slot> _slots = new();
    private List<string> _shown = new();
    private readonly Dictionary<string, Button> _catBtns = new();
    private InfoPanel _info;
    private InventoryPanel _inv;
    private Label _repL, _repR, _restock, _money, _limit;
    private Control _repBar;
    private VBoxContainer _repBox;

    /// <param name="openQuests">Aufträge dieses Händlers öffnen (null = keine Vermittlung)</param>
    public TradeWindow(IUiHost host, Trader t, TraderState st, double gameMinutes, Action openQuests = null, int questCount = 0) : base(host.Close)
    {
        _host = host; _t = t; _st = st; _minutes = gameMinutes; _openQuests = openQuests; _questCount = questCount;
        CloseKeys = new[] { Key.Tab, Key.I };
        BuildFrame("muenze", $"Handelsposten {t.Name}", "Esc / Tab schließen");
        Body.AddChild(BuildWares());
        _info = new InfoPanel { CustomMinimumSize = new Vector2(380, 0) };
        Body.AddChild(_info);
        _inv = new InventoryPanel(host)
        {
            Selected = e => { _item = e; _sel = null; _amount = 1; ShowSelection(); RefreshGrid(); },
            Quick = e => { Sell(e.Id, 1); return true; },
            MenuActions = e => new List<InfoAction>
            {
                new("1 verkaufen", "Umschalt", () => Sell(e.Id, 1), true),
                e.Count > 1 ? new($"Alle verkaufen ({e.Count})", "", () => Sell(e.Id, e.Count)) : null,
                new("Untersuchen", "", () => { _item = e; _sel = null; _amount = 1; ShowSelection(); RefreshGrid(); }),
            }.Where(a => a != null).ToList(),
            ExternalDrop = d => { if (d.From?.Tag == "ware") Buy(d.Id, 1); },
        };
        Body.AddChild(_inv);
    }

    private int Lvl => LordSurvival.World.Trade.RepLevel(_st.Rep);
    private int Price(string id) => LordSurvival.World.Trade.SellPrice(_t, id, Lvl);
    private int Offer(string id) => LordSurvival.World.Trade.BuyPrice(_t, id, Lvl);
    private int Money => _host.Inv.Count(LordSurvival.World.Trade.Currency);
    private int LimitLeft => LordSurvival.World.Trade.DailyLimit(_t) - _st.BoughtToday;

    public override void _Ready()
    {
        base._Ready();
        RefreshAll();
        _sel = _shown.FirstOrDefault();
        ShowSelection();
        RefreshGrid();
        (_slots.FirstOrDefault() as Control)?.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Gegenstand im Rucksack wählen (Verkaufsansicht), z. B. für die Vorschau.</summary>
    public void SelectOwn(string id)
    {
        var e = InventoryPanel.Entries(_host.Inv).FirstOrDefault(x => x.Id == id);
        if (e == null) return;
        _item = e; _sel = null; _inv.Current = e; _amount = 1;
        RefreshAll(); ShowSelection();
    }

    private Control BuildWares()
    {
        var p = UiStyle.PanelBox(12);
        p.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 8);
        p.AddChild(v);

        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 5);
        var t = UiStyle.Head("Ware", 20); t.SizeFlagsHorizontal = SizeFlags.ExpandFill; t.VerticalAlignment = VerticalAlignment.Center;
        top.AddChild(t);
        var q = KeyBtn(_questCount > 0 ? $"Aufträge ({_questCount})" : "Aufträge", "Q", false, 0, 34);
        q.Disabled = _openQuests == null;
        q.TooltipText = _openQuests == null ? "Dieser Händler vermittelt keine Aufträge" : "Aufträge des Händlers ansehen";
        q.Pressed += () => _openQuests?.Invoke();
        top.AddChild(q);
        v.AddChild(top);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        v.AddChild(row);
        var cats = new VBoxContainer();
        cats.AddThemeConstantOverride("separation", 4);
        foreach (var (name, icon) in Cats)
        {
            var b = UiStyle.IconBtn(icon, name == "Alle" ? "Alle Waren" : name, 40, name == _cat);
            var nn = name;
            b.Pressed += () => { _cat = nn; RefreshGrid(); };
            _catBtns[name] = b;
            cats.AddChild(b);
        }
        row.AddChild(cats);
        var right = new VBoxContainer();
        right.AddThemeConstantOverride("separation", 6);
        row.AddChild(right);
        var find = new LineEdit { PlaceholderText = "Ware suchen", ClearButtonEnabled = true };
        find.AddThemeFontOverride("font", UiStyle.Body);
        find.AddThemeFontSizeOverride("font_size", 14);
        find.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.SlotBg, UiStyle.PanelBorder, 1, 2, 6));
        find.AddThemeStyleboxOverride("focus", UiStyle.Box(UiStyle.SlotBg, UiStyle.Accent, 1, 2, 6));
        find.TextChanged += s => { _find = s; RefreshGrid(); };
        right.AddChild(find);
        _grid.AddThemeConstantOverride("h_separation", 4); _grid.AddThemeConstantOverride("v_separation", 4);
        var sc = new ScrollContainer { CustomMinimumSize = new Vector2(6 * Cell + 5 * 4 + 12, 6 * Cell + 5 * 4), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        sc.AddChild(_grid);
        right.AddChild(sc);

        v.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        _repBox = new VBoxContainer();
        _repBox.AddThemeConstantOverride("separation", 4);
        var rr = new HBoxContainer();
        _repL = UiStyle.Text("", 14, UiStyle.Dim); _repL.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _repR = UiStyle.Text("", 14, UiStyle.Faint);
        rr.AddChild(_repL); rr.AddChild(_repR);
        _repBox.AddChild(rr);
        v.AddChild(_repBox);
        _limit = UiStyle.Text("", 13, UiStyle.Faint);
        v.AddChild(_limit);
        var foot = new PanelContainer();
        foot.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.SlotBg, UiStyle.PanelBorder, 1, 2, 10));
        var fr = new HBoxContainer();
        _restock = UiStyle.Text("", 15); _restock.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _money = UiStyle.Text("", 16, UiStyle.Gold, UiStyle.BodyBold);
        fr.AddChild(_restock); fr.AddChild(_money);
        foot.AddChild(fr);
        v.AddChild(foot);
        return p;
    }

    private void RefreshAll() { RefreshGrid(); RefreshFoot(); _inv.Refresh(); }

    private void RefreshFoot()
    {
        int lvl = Lvl;
        bool max = lvl >= LordSurvival.World.Trade.RepSteps.Length - 1;
        _repL.Text = $"Ruf bei {_t.Name} · {LordSurvival.World.Trade.RepName(lvl)}" + (lvl > 0 ? $" · {lvl * 4} % günstiger" : "");
        _repR.Text = max ? "höchste Stufe" : $"{_st.Rep} / {LordSurvival.World.Trade.RepSteps[lvl + 1]}";
        _repBar?.QueueFree();
        float lo = LordSurvival.World.Trade.RepSteps[lvl], hi = max ? lo + 1 : LordSurvival.World.Trade.RepSteps[lvl + 1];
        _repBar = Bar(max ? 1 : (_st.Rep - lo) / (hi - lo), UiStyle.Gold);
        _repBox.AddChild(_repBar);
        _limit.Text = $"Ankauf heute noch bis {Math.Max(0, LimitLeft)} Marken · Händlerstufe {_t.Tier}";
        int days = Math.Max(1, (_st.Period + 1) * LordSurvival.World.Trade.PeriodDays - LordSurvival.World.Trade.DayOf(_minutes));
        _restock.Text = days == 1 ? "Neue Ware morgen" : $"Neue Ware in {days} Tagen";
        _money.Text = $"{Money} Marken";
        bool open = LordSurvival.World.Trade.IsOpen(_minutes);
        SetChips(("Geöffnet", $"{Trader.OpenHour}–{Trader.CloseHour} Uhr", open ? UiStyle.Good : UiStyle.Bad), ("Schutzgebiet", $"{Trader.SafeRadius:0} m", UiStyle.Ink), ("Ort", _t.Place, UiStyle.Ink));
    }

    private void RefreshGrid()
    {
        foreach (var (c, b) in _catBtns) UiStyle.SetActive(b, c == _cat);
        _shown = _st.Stock.Where(kv => kv.Value > 0 && Inventory.Defs.ContainsKey(kv.Key))
            .Select(kv => kv.Key)
            .Where(id => _cat == "Alle" || UiItems.Group(id) == _cat || _cat == "Sonstiges" && UiItems.Group(id) is "Sonstiges" or "Zubehör" or "Station")
            .Where(id => _find.Length == 0 || UiItems.Name(id).Contains(_find, StringComparison.CurrentCultureIgnoreCase))
            .OrderBy(id => Array.IndexOf(UiItems.Filters, UiItems.Group(id))).ThenBy(Price).ToList();
        int need = Math.Max(36, (_shown.Count + 5) / 6 * 6);
        while (_slots.Count < need)
        {
            var s = new Slot(Cell) { Tag = "ware", Index = _slots.Count };
            s.Clicked = OnClick;
            s.Accepts = d => d.From?.Tag == "inv";
            s.Dropped = d => Sell(d.Id, d.Count);
            _grid.AddChild(s);
            _slots.Add(s);
        }
        while (_slots.Count > need) { var s = _slots[^1]; _slots.RemoveAt(_slots.Count - 1); s.QueueFree(); }
        for (int k = 0; k < _slots.Count; k++)
        {
            var s = _slots[k];
            string id = k < _shown.Count ? _shown[k] : null;
            if (id == null) { s.Set(null, 0); s.Caption = null; s.Selected = false; s.QueueRedraw(); continue; }
            int n = _st.Stock[id];
            s.Set(id, n);
            s.Caption = $"{Price(id)} M";
            s.CaptionColor = Money >= Price(id) ? UiStyle.Gold : UiStyle.Bad;
            s.Selected = id == _sel;
            s.TooltipText = $"{UiItems.Name(id)} · {Price(id)} Marken · noch {n}\nRechtsklick: 1 kaufen";
            s.QueueRedraw();
        }
    }

    private void OnClick(Slot s, MouseButton mb, bool shift)
    {
        string id = s.Index < _shown.Count ? _shown[s.Index] : null;
        if (id == null) return;
        if (mb == MouseButton.Right || shift) { Buy(id, 1); return; }
        _sel = id; _item = null; _inv.Current = null; _amount = 1;
        ShowSelection();
        RefreshAll();
    }

    private void Buy(string id, int n)
    {
        int ok = 0; string err = null;
        for (int k = 0; k < n; k++) { err = LordSurvival.World.Trade.Buy(_t, _st, _host.Inv, id); if (err != null) break; ok++; }
        UiSound.Play(ok > 0 ? "haendler_kaufen" : "fehler");
        _host.Message(ok > 0 ? $"Gekauft: {ok}× {UiItems.Name(id)}." + (err != null ? $" Mehr geht nicht: {err}." : "") : $"Nicht möglich: {err}.");
        if (!_st.Stock.TryGetValue(id, out int left) || left <= 0) _sel = null;
        _amount = 1;
        RefreshAll();
        ShowSelection();
    }

    private void Sell(string id, int n)
    {
        int ok = 0, got = 0; string err = null;
        for (int k = 0; k < n; k++)
        {
            int m0 = Money;
            err = LordSurvival.World.Trade.Sell(_t, _st, _host.Inv, id);
            if (err != null) break;
            ok++; got += Money - m0;
        }
        UiSound.Play(ok > 0 ? "haendler_verkaufen" : "fehler");
        _host.Message(ok > 0 ? $"Verkauft: {ok}× {UiItems.Name(id)} für {got} Marken." + (err != null ? $" Mehr geht nicht: {err}." : "") : $"Nicht möglich: {err}.");
        if (_host.Inv.Count(id) <= 0) { _item = null; _inv.Current = null; }
        _amount = 1;
        RefreshAll();
        ShowSelection();
    }

    private void ShowSelection()
    {
        if (_sel != null && _st.Stock.TryGetValue(_sel, out int n) && n > 0) ShowWare(_sel, n);
        else if (_item != null && _host.Inv.Count(_item.Id) > 0) ShowOwn(_item);
        else _info.Empty("Ware wählen, um sie anzusehen und zu kaufen.\nGegenstand im Rucksack wählen, um ihn zu verkaufen.\n\nRechtsklick auf Ware: 1 kaufen\nRechtsklick im Rucksack: 1 verkaufen\nZiehen geht in beide Richtungen.");
    }

    private void ShowWare(string id, int n)
    {
        int price = Price(id);
        int afford = price > 0 ? Math.Min(n, Money / price) : n;
        _amount = Math.Clamp(_amount, 1, Math.Max(1, afford));
        _info.Clear();
        _info.Head(Inventory.IsDurable(id) ? 2 : 0, UiItems.Name(id), UiItems.Group(id) + (Inventory.IsDurable(id) ? " · einfach" : ""), id);
        _info.Actions(new[]
        {
            new InfoAction($"Kaufen ({_amount})", "↵", () => Buy(id, _amount), true, afford > 0, afford > 0 ? null : "Zu wenig Marken"),
            new InfoAction("Alles leisten, was geht", "⇧ ↵", () => Buy(id, afford), false, afford > 1),
        });
        _info.Stepper(_amount, afford, v => { _amount = v; ShowWare(id, n); });
        _info.Costs("Preis", new[] { new InfoCost("marken", Money, price * _amount, $"{price * _amount} M") });
        _info.Stats(new List<InfoStat>
        {
            new("muenze", "Preis je Stück", $"{price} Marken", UiStyle.Gold),
            new("stapel", "Vorrat beim Händler", n.ToString()),
            new("rucksack", "Hast du", _host.Inv.Count(id).ToString()),
            new("gewicht", "Gewicht", UiStyle.Kg(Inventory.Defs[id].Mass * _amount)),
        });
        _info.Desc(Inventory.Defs[id].Use);
        _info.Footer($"Wert {LordSurvival.World.Trade.Value.GetValueOrDefault(id)}", UiStyle.Kg(Inventory.Defs[id].Mass));
    }

    private void ShowOwn(InvEntry e)
    {
        string id = e.Id;
        int have = _host.Inv.Count(id);
        bool takes = LordSurvival.World.Trade.Value.ContainsKey(id);
        int offer = takes ? Offer(id) : 0;
        int canSell = takes && offer > 0 ? Math.Min(have, Math.Max(0, LimitLeft) / offer) : 0;
        _amount = Math.Clamp(_amount, 1, Math.Max(1, canSell));
        int q = e.Dur?.Q ?? 0;
        _info.Clear();
        _info.Head(q, UiItems.Name(id), UiItems.Group(id) + (q > 0 ? " · " + Inventory.QualityName(q) : ""), id);
        string why = !takes ? "Nimmt der Händler nicht" : canSell == 0 ? "Für heute kauft der Händler nichts mehr an" : null;
        _info.Actions(new[]
        {
            new InfoAction($"Verkaufen ({_amount})", "↵", () => Sell(id, _amount), true, canSell > 0, why),
            new InfoAction("Alle verkaufen", "⇧ ↵", () => Sell(id, canSell), false, canSell > 1),
        });
        if (takes) _info.Stepper(_amount, canSell, v => { _amount = v; ShowOwn(e); });
        var st = new List<InfoStat>();
        st.Add(new("muenze", "Ankauf je Stück", takes ? $"{offer} Marken" : "nimmt er nicht", takes ? UiStyle.Gold : UiStyle.Bad));
        if (takes) st.Add(new("geld", "Erlös", $"{offer * _amount} Marken", UiStyle.Good));
        st.Add(new("uhr", "Ankauf heute noch", $"{Math.Max(0, LimitLeft)} Marken"));
        if (e.Dur != null) st.Add(new("schild", "Zustand", $"{e.Dur.Cond * 100:0} %"));
        st.Add(new("rucksack", "Hast du", have.ToString()));
        _info.Stats(st);
        _info.Desc(Inventory.Defs[id].Use);
        _info.Footer(takes ? $"Wert {LordSurvival.World.Trade.Value[id]}" : "", UiStyle.Kg(Inventory.Defs[id].Mass));
    }

    protected override bool OnKey(InputEventKey k)
    {
        if (k.Keycode == Key.Q && _openQuests != null) { _openQuests(); return true; }
        if (k.Keycode is Key.Enter or Key.KpEnter && GetViewport().GuiGetFocusOwner() is not Button)
        {
            if (_sel != null) { int n = _st.Stock.GetValueOrDefault(_sel); int price = Price(_sel); Buy(_sel, k.ShiftPressed ? Math.Min(n, Money / Math.Max(1, price)) : _amount); }
            else if (_item != null) Sell(_item.Id, k.ShiftPressed ? _host.Inv.Count(_item.Id) : _amount);
            return true;
        }
        return false;
    }
}
