using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.UI.Kit;
using LordSurvival.World;

namespace LordSurvival.UI.Build;

/// <summary>Daten für das Formenmenü. Das Spiel kennt Bestand, Wissen und die aktuelle Wahl im Baumodus (M2-27b).</summary>
public interface IShapeHost
{
    BShape Shape { get; }
    BMat Mat { get; }
    /// <summary>Hergestellte Bauteile dieser Form im Rucksack.</summary>
    int Have(BShape s, BMat m);
    /// <summary>Herstellbar (Wissen/Station vorhanden). Unbekannte Formen werden ausgegraut.</summary>
    bool Known(BShape s, BMat m);
    /// <summary>Gemerkte Formen (Favoriten), Index = (int)BShape.</summary>
    /// <summary>Gemerkte Formen nach Blocks.Key (stabil; Ids verschieben sich bei Katalogänderungen).</summary>
    HashSet<string> Favorites { get; }
    void Choose(BShape s, BMat m);
    void Close();

    // Öffnungsblöcke (M2-27h, Block-Designer 8.12.: BuildDoors.All, keine Katalogformen). Standard: keine, damit alte Hosts weiter bauen.
    /// <summary>Baubare Türen, Luken, Glasblöcke und Tore (aus BuildDoors.All).</summary>
    IReadOnlyList<ShapeDoor> Doors => Array.Empty<ShapeDoor>();
    /// <summary>Gewählter Öffnungsblock oder null (dann gilt Shape).</summary>
    string Door => null;
    /// <summary>Material erlaubt (BaseBuilder.DoorMatOk: Holz/Blech/Stahl, Glasblock nur Holz).</summary>
    bool DoorMatOk(string key, BMat m) => true;
    bool DoorKnown(string key, BMat m) => DoorMatOk(key, m);
    int DoorHave(string key, BMat m) => 0;
    /// <summary>Wählt den Öffnungsblock (Main.ChooseDoor). Zurück zu Formen über Choose.</summary>
    void ChooseDoor(string key, BMat m) { }
}

/// <summary>Öffnungsblock fürs Formenmenü: belegt W × H ganze Zellen, kostet Units Formbausätze.</summary>
public sealed record ShapeDoor(string Key, string Name, int W, int H, int Units, bool Opens);

/// <summary>
/// Formenmenü nach Tafel 7c (Lord 6.12. 11:50), Aufbau wie windowShapeSelector im Vorbild: links Kategorien,
/// Mitte Formenraster (Zeilen = Material, Spalten = Form), rechts Vorschau, Materialwahl und Werte.
/// Formen und Materialien aus dem Blockkatalog (World.Blocks, BaseBuilder). Enter übernimmt, Rechtsklick merkt.
/// </summary>
public partial class ShapeMenu : UiWindow
{
    private const float Cell = 72;
    /// <summary>Kategorien aus dem Blockkatalog (Blocks.Categories, M2-27b) plus „Alle“ (erste Formen) und „Gemerkt“.</summary>
    private static readonly (string name, string icon, string cat)[] Cats =
        new[] { ("Alle", "alle", (string)null) }
        .Concat(Blocks.Categories.Select(c => (c, CatIcon(c), c)))
        .Append(("Gemerkt", "stern", null)).ToArray();
    private static string CatIcon(string c) => c switch
    {
        "Würfel" => "form_block", "Platten und Wände" => "form_boden", "Rampen und Keile" => "form_schraege", "Rund" => "form_saeule",
        "Säulen und Träger" => "form_balken", "Treppen und Stege" => "form_treppe", "Dach" => "form_first", "Zierleisten" => "form_wand",
        "Fenster und Türen" => "form_fenster", "Zäune und Gitter" => "form_gelaender", "Ruinen" => "form_halb", _ => "form_balken",
    };
    public static string IconOf(BShape s) => s switch
    {
        BShape.Block => "form_block", BShape.Platte => "form_boden", BShape.Wand => "form_wand", BShape.Halbblock => "form_halb", BShape.Treppe => "form_treppe",
        BShape.Schraege => "form_schraege", BShape.Fenster => "form_fenster", BShape.Balken => "form_balken", BShape.Saeule => "form_saeule",
        BShape.Gelaender => "form_gelaender", BShape.Tuerrahmen => "form_tuer", BShape.Dachfirst => "form_first",
        _ => CatIcon(Blocks.All[(int)s].Cat),
    };
    /// <summary>Ab so vielen Formen zeigt das Raster nur das gewählte Material (sonst zu viele Felder).</summary>
    private const int WideLimit = 16;
    public static readonly Color[] MatColors = { new("9a6b45"), new("8a8f94"), new("9a9a92"), new("a85a40"), new("c8c0a8"), new("5a6a7a"), new("6a7078"),
        new("c9a98e"), new("7a5236"), new("d8d2b8"), new("3c3a38") };   // Tapete, Vertäfelung, HolzGestrichen, Schindel (BMat 7–10; Länge = BMat-Werte, BlockCatalogTest prüft)

    private readonly IShapeHost _h;
    private BShape _shape;
    private BMat _mat;
    private int _cat;
    private string _find = "";
    private readonly List<Button> _catBtns = new();
    private VBoxContainer _list;
    private HFlowContainer _groups;
    private string _group;          // null = alle Gruppen der Kategorie
    private int _page;
    private Label _count, _name, _pageLabel, _total;
    private const int Cols = 13, Rows = 6, PerPage = Cols * Rows;
    private TextureRect _preview;
    private HFlowContainer _mats;
    private VBoxContainer _stats;
    private readonly List<(Slot slot, BShape s, BMat m)> _cells = new();
    /// <summary>Eigene Gruppe für Öffnungsblöcke in „Fenster und Türen“.</summary>
    public const string DoorGroup = "Türen und Tore", DoorCat = "Fenster und Türen";
    private string _door;   // gewählter Öffnungsblock (null = Form)
    private bool InDoors => _group == DoorGroup && _find.Length == 0;
    private ShapeDoor DoorDef(string key) { foreach (var d in _h.Doors) if (d.Key == key) return d; return null; }

    public ShapeMenu(IShapeHost h) : base(h.Close)
    {
        _h = h; _shape = h.Shape; _mat = h.Mat; _door = h.Door;
        if (_door != null) { _cat = Math.Max(0, Array.FindIndex(Cats, c => c.cat == DoorCat)); _group = DoorGroup; }
        CloseKeys = new[] { Key.Tab };
        BuildFrame("block", "Form wählen");
        Body.AddChild(BuildGrid());
        Body.AddChild(BuildSide());
    }

    public override void _Ready()
    {
        base._Ready();
        Refresh();
        FocusSelected();
    }

    private void FocusSelected()
    {
        foreach (var c in _cells) if (c.s == _shape && c.m == _mat) { c.slot.CallDeferred(Control.MethodName.GrabFocus); return; }
    }

    // Wiederverwendet (Leistungsprüfer/Ober-QS 10.12. P1 Regel R: erstes Öffnen 75,6 ms Hauptfaden, Knotenaufbau):
    // Das Fenster wird im Ladeablauf vorgebaut und vorgewärmt (Main.PrebuildWindows) und beim Schließen nur
    // ausgeblendet. Beim Öffnen werden die vorhandenen Felder nur aktualisiert (Bestand, herstellbar, Auswahl, gemerkt).
    // Neu aufgebaut wird nur, wenn die Wahl im Baumodus nicht auf der gezeigten Seite liegt oder Öffnungsblöcke gezeigt werden.
    private bool _stale;
    /// <summary>Vor dem Wiederöffnen: aktuelle Wahl des Spiels übernehmen.</summary>
    public void Rebind()
    {
        var s = _h.Shape; var m = _h.Mat; var d = _h.Door;
        bool onPage = false;
        foreach (var c in _cells) if (c.s == s && c.m == m) { onPage = true; break; }
        _stale = d != null || InDoors || !onPage;
        _shape = s; _mat = m; _door = d;
        if (_stale && d != null) { _cat = Math.Max(0, Array.FindIndex(Cats, c => c.cat == DoorCat)); _group = DoorGroup; }
    }
    /// <summary>Messwerte für den Rauchtest: Neuaufbau beim letzten Öffnen und Dauer der Aktualisierung.</summary>
    public static bool LastReopenRebuilt; public static double LastReopenMs;
    /// <summary>Teilzeiten der Aktualisierung (Felder, Zählung, Seite) für den Rauchtest.</summary>
    public static double ReopenCellsMs, ReopenCountMs, ReopenSideMs;
    private (BShape, BMat, int, int) _sideKey = (default, default, -1, -1);
    // Aktualisieren auf 3 Bilder verteilt wie Kiste/Rucksack (Regel R), das Fenster rückt erst danach ins Bild
    protected override int ReopenSteps => 3;
    protected override void OnReopenStep(int step)
    {
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        double f = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        if (step == 0) { LastReopenRebuilt = _stale; LastReopenMs = 0; }
        if (_stale) { if (step == 0) Refresh(); }
        else if (step == 0) { UpdateCellLooks(); ReopenCellsMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * f; }
        else if (step == 1) { UpdateCount(); ReopenCountMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * f; }
        else { var sk = (_shape, _mat, _h.Have(_shape, _mat), _pageKnown); if (sk != _sideKey) { ShowSide(); _sideKey = sk; } ReopenSideMs = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * f; }
        if (step == 2) _stale = false;
        LastReopenMs = Math.Max(LastReopenMs, (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * f);   // teuerstes Teilbild
    }
    protected override void OnShown() => FocusSelected();

    /// <summary>Vorhandene Felder neu beschriften, ohne Knoten anzulegen (0 neue Knoten, nur Neuzeichnen).</summary>
    private void UpdateCellLooks()
    {
        SetTitle($"Form wählen · {BaseBuilder.MatName(_mat)}");
        int have = _h.Have(_shape, _mat);
        SetChips(("Gewählt", $"{BaseBuilder.ShapeName(_shape)}", null), ("Im Rucksack", have.ToString(), have > 0 ? UiStyle.Good : UiStyle.Bad));
        _pageKnown = 0;
        foreach (var (slot, s, m) in _cells)
        {
            bool kn = _h.Known(s, m);
            if (kn) _pageKnown++;
            int n = _h.Have(s, m);
            var (_, _, tint) = Look(s, m);
            bool sel = s == _shape && m == _mat;
            slot.Dim = !kn; slot.Selected = sel;
            if (slot is ShapeCell sc) sc.Tint = kn ? tint : new Color(tint, 0.35f);
            slot.Background = sel ? UiStyle.AccentDark : null;
            slot.CountText = n > 0 ? n.ToString() : null;
            bool fav = _h.Favorites.Contains(Blocks.Keys[(int)s]);
            slot.Caption = fav ? "★" : null; slot.CaptionTop = fav;
            slot.QueueRedraw();
        }
    }
    // Zählung über alle gezeigten Formen ist teuer (Cloud 7–8 ms): nur neu, wenn sich Ansicht oder Wissen auf der Seite geändert hat
    private (int cat, string group, string find, BMat mat, int pageKnown) _countKey = (-1, null, null, default, -1);
    private int _pageKnown;
    private void UpdateCount()
    {
        var key = (_cat, _group, _find, _mat, _pageKnown);
        if (key == _countKey) return;
        int all = 0, known = 0;
        foreach (var x in ShownShapes()) { all++; if (_h.Known(x, _mat)) known++; }
        _count.Text = $"{all} Formen · {known} herstellbar";
        _countKey = key;
    }

    private Control BuildGrid()
    {
        var p = UiStyle.PanelBox(14);
        p.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        p.AddChild(row);
        var cats = new VBoxContainer();
        cats.AddThemeConstantOverride("separation", 4);
        for (int k = 0; k < Cats.Length; k++)
        {
            var b = UiStyle.IconBtn(Cats[k].icon, Cats[k].name, 48, k == _cat);
            int kk = k;
            b.Pressed += () => { _cat = kk; _group = null; _page = 0; Refresh(); };
            _catBtns.Add(b);
            cats.AddChild(b);
        }
        row.AddChild(cats);
        var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        v.AddThemeConstantOverride("separation", 8);
        row.AddChild(v);
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 8);
        var find = new LineEdit { PlaceholderText = "Form suchen (Name oder Gruppe)", ClearButtonEnabled = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        find.AddThemeFontOverride("font", UiStyle.Body);
        find.AddThemeFontSizeOverride("font_size", 14);
        find.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.SlotBg, UiStyle.PanelBorder, 1, 2, 6));
        find.AddThemeStyleboxOverride("focus", UiStyle.Box(UiStyle.SlotBg, UiStyle.Accent, 1, 2, 6));
        find.TextChanged += s => { _find = s; _page = 0; Refresh(); };
        top.AddChild(find);
        _count = UiStyle.Text("", 14, UiStyle.Faint); _count.VerticalAlignment = VerticalAlignment.Center;
        top.AddChild(_count);
        v.AddChild(top);
        // Gruppen der Kategorie als Reiterzeile (Unterebene, Block-Designer 6.12.)
        _groups = new HFlowContainer();
        _groups.AddThemeConstantOverride("h_separation", 4); _groups.AddThemeConstantOverride("v_separation", 4);
        v.AddChild(_groups);
        _list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 4);
        var sc = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(0, 100) };
        sc.AddChild(_list);
        v.AddChild(sc);
        // Blättern wie im Rucksack: ‹ 1 ›   N insgesamt
        var foot = new HBoxContainer();
        foot.AddThemeConstantOverride("separation", 10);
        var help = UiStyle.Text("Klick wählt · Doppelklick oder Enter übernimmt · Rechtsklick merkt · R drehen · H kippen · N spiegeln", 13, UiStyle.Faint);
        help.SizeFlagsHorizontal = SizeFlags.ExpandFill; help.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(help);
        var prev = UiStyle.Btn("‹", false, 18); prev.CustomMinimumSize = new Vector2(34, 32); prev.Pressed += () => Page(-1);
        _pageLabel = UiStyle.Text("1", 18, UiStyle.Ink, UiStyle.CondBold); _pageLabel.VerticalAlignment = VerticalAlignment.Center; _pageLabel.CustomMinimumSize = new Vector2(46, 0); _pageLabel.HorizontalAlignment = HorizontalAlignment.Center;
        var next = UiStyle.Btn("›", false, 18); next.CustomMinimumSize = new Vector2(34, 32); next.Pressed += () => Page(1);
        _total = UiStyle.Text("", 14, UiStyle.Dim, UiStyle.CondBold); _total.VerticalAlignment = VerticalAlignment.Center; _total.CustomMinimumSize = new Vector2(120, 0); _total.HorizontalAlignment = HorizontalAlignment.Right;
        foot.AddChild(prev); foot.AddChild(_pageLabel); foot.AddChild(next); foot.AddChild(_total);
        v.AddChild(foot);
        return p;
    }

    /// <summary>Für die Vorschau: Kategorie (Name aus Blocks.Categories), Gruppe und Material wählen.</summary>
    public void ShowCategory(string cat, string group, BMat mat)
    {
        _cat = cat == null ? 0 : Math.Max(0, Array.FindIndex(Cats, c => c.cat == cat));
        _group = group; _mat = mat; _page = 0;
        if (InDoors) { _door = _h.Doors.Count > 0 ? _h.Doors[0].Key : null; Refresh(); return; }
        var first = ShownShapes().FirstOrDefault();
        _shape = first; _door = null;
        Refresh();
    }

    /// <summary>Für die Vorschau: Öffnungsblock wählen.</summary>
    public void PickDoor(string key) { _door = key; if (!_h.DoorMatOk(key, _mat)) _mat = FirstDoorMat(key); Refresh(); }

    private void Page(int d)
    {
        int pages = Math.Max(1, (ShownShapes().Count() + PerPage - 1) / PerPage);
        _page = (_page + d + pages) % pages;
        Refresh();
    }

    private Control BuildSide()
    {
        var p = UiStyle.PanelBox(14);
        p.CustomMinimumSize = new Vector2(392, 0);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 8);
        p.AddChild(v);
        v.AddChild(UiStyle.Head("Gewählte Form", 14, UiStyle.Dim));
        _name = UiStyle.Head("", 26);
        v.AddChild(_name);
        var frame = new PanelContainer { CustomMinimumSize = new Vector2(0, 230) };
        frame.AddThemeStyleboxOverride("panel", UiStyle.Box(UiStyle.Well, UiStyle.PanelBorder, 1, 3, 24));
        _preview = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
        frame.AddChild(_preview);
        v.AddChild(frame);
        v.AddChild(UiStyle.Head("Material", 14, UiStyle.Dim));
        _mats = new HFlowContainer();
        _mats.AddThemeConstantOverride("h_separation", 4); _mats.AddThemeConstantOverride("v_separation", 4);
        v.AddChild(_mats);
        _stats = new VBoxContainer();
        _stats.AddThemeConstantOverride("separation", 0);
        v.AddChild(_stats);
        v.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        var bar = new HBoxContainer();
        bar.AddThemeConstantOverride("separation", 8);
        var ok = KeyBtn("Übernehmen", "↵", true, 180, 42);
        ok.Pressed += Apply;
        var close = KeyBtn("Schließen", "Esc", false, 140, 42);
        close.Pressed += Close;
        bar.AddChild(ok); bar.AddChild(close);
        v.AddChild(bar);
        return p;
    }

    private void ToggleFav(BShape s) { var k = Blocks.Keys[(int)s]; if (!_h.Favorites.Remove(k)) _h.Favorites.Add(k); }

    private IEnumerable<int> CatShapes()
    {
        var c = Cats[_cat];
        return c.name == "Gemerkt" ? Enumerable.Range(0, Blocks.Count).Where(i => _h.Favorites.Contains(Blocks.Keys[i]))
            : c.cat == null ? Enumerable.Range(0, Blocks.Count)
            : Enumerable.Range(0, Blocks.Count).Where(i => Blocks.All[i].Cat == c.cat);
    }

    /// <summary>Formen in Katalogreihenfolge (Id: Familien geordnet nach Neigung/Größe, Block-Designer 6.12.).</summary>
    private IEnumerable<BShape> ShownShapes()
    {
        IEnumerable<int> ids = CatShapes();
        if (_group != null) ids = ids.Where(i => Blocks.All[i].Group == _group);
        if (_find.Length > 0) ids = Enumerable.Range(0, Blocks.Count).Where(i => Blocks.Names[i].Contains(_find, StringComparison.CurrentCultureIgnoreCase) || Blocks.All[i].Group.Contains(_find, StringComparison.CurrentCultureIgnoreCase));
        return ids.Select(i => (BShape)i);
    }

    private void Refresh()
    {
        SetTitle($"Form wählen · {BaseBuilder.MatName(_mat)}");
        int have = _h.Have(_shape, _mat);
        SetChips(("Gewählt", $"{BaseBuilder.ShapeName(_shape)}", null), ("Im Rucksack", have.ToString(), have > 0 ? UiStyle.Good : UiStyle.Bad));
        for (int k = 0; k < _catBtns.Count; k++) UiStyle.SetActive(_catBtns[k], k == _cat);
        var shapes = ShownShapes().ToList();
        // Gruppenreiter
        ClearChildren(_groups);
        var groups = _find.Length > 0 || Cats[_cat].cat == null ? new List<string>() : CatShapes().Select(i => Blocks.All[i].Group).Distinct().ToList();   // „Alle“: ohne Gruppenreiter (über 100 Gruppen)
        _groups.Visible = groups.Count > 1;
        if (groups.Count > 1)
        {
            _groups.AddChild(GroupBtn(null, "Alle", CatShapes().Count()));
            foreach (var g in groups) _groups.AddChild(GroupBtn(g, g, CatShapes().Count(i => Blocks.All[i].Group == g)));
        }
        if (Cats[_cat].cat == DoorCat && _find.Length == 0 && _h.Doors.Count > 0) { _groups.Visible = true; _groups.AddChild(GroupBtn(DoorGroup, DoorGroup, _h.Doors.Count)); }
        if (InDoors) { RefreshDoors(); return; }
        int pages = Math.Max(1, (shapes.Count + PerPage - 1) / PerPage);
        if (_page >= pages) _page = pages - 1;
        // Seite: Abschnitt je Gruppe mit Überschrift (wie die Familien im Vorbild nebeneinander)
        ClearChildren(_list);
        _cells.Clear();
        int known = shapes.Count(s => _h.Known(s, _mat));
        GridContainer grid = null; string cur = "\0";
        var onPage = shapes.Skip(_page * PerPage).Take(PerPage).ToList();
        int gOnPage = onPage.Select(x => Blocks.All[(int)x].Group).Distinct().Count();
        bool heads = _group == null && groups.Count > 1 && onPage.Count >= gOnPage * 4;   // kleine Gruppen: durchgehendes Raster (QS 6.12.)
        foreach (var s in onPage)
        {
            var g = Blocks.All[(int)s].Group;
            if (grid == null || (heads && g != cur))
            {
                if (heads)
                {
                    var h = UiStyle.Head(g, 13, UiStyle.Dim);
                    _list.AddChild(h);
                }
                grid = new GridContainer { Columns = Cols };
                grid.AddThemeConstantOverride("h_separation", 4); grid.AddThemeConstantOverride("v_separation", 4);
                _list.AddChild(grid);
                cur = g;
            }
            grid.AddChild(Cell1(s, _mat));
        }
        _pageLabel.Text = (_page + 1).ToString();
        _total.Text = $"{pages} {(pages == 1 ? "Seite" : "Seiten")} · {shapes.Count}";
        _count.Text = $"{shapes.Count} Formen · {known} herstellbar";
        _pageKnown = 0; foreach (var c in _cells) if (_h.Known(c.s, c.m)) _pageKnown++;
        _countKey = (_cat, _group, _find, _mat, _pageKnown);
        ShowSide();
        _sideKey = (_shape, _mat, have, _pageKnown);
    }

    /// <summary>Öffnungsblöcke als eigenes Raster (eine Seite), Material nach DoorMatOk.</summary>
    private void RefreshDoors()
    {
        if (_door == null && _h.Doors.Count > 0) { _door = _h.Doors[0].Key; if (!_h.DoorMatOk(_door, _mat)) _mat = FirstDoorMat(_door); }
        ClearChildren(_list);
        _cells.Clear();
        var grid = new GridContainer { Columns = Cols };
        grid.AddThemeConstantOverride("h_separation", 4); grid.AddThemeConstantOverride("v_separation", 4);
        _list.AddChild(grid);
        int known = 0;
        foreach (var d in _h.Doors)
        {
            if (_h.DoorKnown(d.Key, _mat)) known++;
            grid.AddChild(DoorCell(d));
        }
        _pageLabel.Text = "1";
        _total.Text = $"1 Seite · {_h.Doors.Count}";
        _count.Text = $"{_h.Doors.Count} Öffnungsblöcke · {known} in {BaseBuilder.MatName(_mat)} herstellbar";
        ShowDoorSide();
    }

    private ShapeCell DoorCell(ShapeDoor d)
    {
        bool ok = _h.DoorMatOk(d.Key, _mat), kn = ok && _h.DoorKnown(d.Key, _mat);
        int n = ok ? _h.DoorHave(d.Key, _mat) : 0;
        var tint = MatColors[(int)_mat].Lerp(UiStyle.Ink, 0.55f);
        var pic = UiStyle.FormPic("oeffnung_" + d.Key);   // Menübilder folgen nach QS-Freigabe (Block-Designer 8.12.)
        var slot = new ShapeCell(Cell)
        {
            CanDrag = false, Dim = !kn, Selected = d.Key == _door, Tex = pic ?? UiStyle.Icon(d.Opens ? "form_tuer" : "form_fenster"), Pic = pic != null,
            Tint = kn ? (pic != null ? Colors.White.Lerp(MatColors[(int)_mat], 0.5f) * 1.15f : tint) : new Color(tint, 0.35f),
            SizeText = $"{d.W}×{d.H}\t{DoorShort(d)}",
        };
        slot.Set(null, 0);
        slot.Background = d.Key == _door ? UiStyle.AccentDark : null;
        slot.CountText = n > 0 ? n.ToString() : null;
        slot.TooltipText = $"{d.Name} · {BaseBuilder.MatName(_mat)}\n{DoorCat} · {DoorGroup}\n{d.Units} × Formbausatz" + (!ok ? "\nIn diesem Material nicht baubar" : kn ? $"\nIm Rucksack: {n}" : "\nNoch nicht herstellbar");
        var key = d.Key;
        slot.Clicked = (sl, mb, _) =>
        {
            if (mb == MouseButton.Right) return;
            bool again = _door == key;
            _door = key;
            if (!_h.DoorMatOk(key, _mat)) _mat = FirstDoorMat(key);
            if (again) Apply(); else Refresh();
        };
        return slot;
    }

    private static string DoorShort(ShapeDoor d) => d.Name.Split(' ')[0];

    private BMat FirstDoorMat(string key) { foreach (var m in BaseBuilder.PlayerMats) if (_h.DoorMatOk(key, m)) return m; return _mat; }

    private void ShowDoorSide()
    {
        var d = DoorDef(_door);
        SetChips(("Gewählt", d?.Name ?? "–", null), ("Im Rucksack", d == null ? "0" : _h.DoorHave(d.Key, _mat).ToString(), d != null && _h.DoorHave(d.Key, _mat) > 0 ? UiStyle.Good : UiStyle.Bad));
        _name.Text = (d?.Name ?? "Öffnungsblock wählen").ToUpperInvariant();
        _name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var pic = d == null ? null : UiStyle.FormPic("oeffnung_" + d.Key);
        _preview.Texture = pic ?? UiStyle.Icon(d?.Opens == false ? "form_fenster" : "form_tuer");
        _preview.Modulate = pic != null ? Colors.White.Lerp(MatColors[(int)_mat], 0.5f) * 1.15f : MatColors[(int)_mat].Lerp(UiStyle.Ink, 0.55f);
        ClearChildren(_mats);
        foreach (var m in BaseBuilder.PlayerMats)
        {
            var b = UiStyle.Btn(BaseBuilder.MatName(m), false, 14);
            bool on = m == _mat;
            b.AddThemeStyleboxOverride("normal", UiStyle.Box(on ? UiStyle.AccentDark : UiStyle.SlotBg, on ? UiStyle.Accent : UiStyle.PanelBorder, 1, 2, 6));
            b.Icon = MatSwatch(m);
            b.Disabled = d == null || !_h.DoorMatOk(d.Key, m);
            if (b.Disabled && d != null) b.TooltipText = d.Opens ? $"{d.Name} gibt es aus Holz, Blech oder Stahl" : "Glasblock nur mit Holzrahmen";
            var mm = m;
            b.Pressed += () => { _mat = mm; Refresh(); };
            _mats.AddChild(b);
        }
        ClearChildren(_stats);
        if (d == null) return;
        int have = _h.DoorHave(d.Key, _mat);
        _stats.AddChild(Row("Gruppe", $"{DoorCat} · {DoorGroup}", null, "block"));
        _stats.AddChild(Row("Größe", $"{d.W} × {d.H} Blöcke", null, "stapel"));
        _stats.AddChild(Row("Kosten", $"{d.Units} × Formbausatz {BaseBuilder.MatName(_mat)}", null, "werk"));
        _stats.AddChild(Row("Öffnen", d.Opens ? "E öffnet und schließt" : "fest verglast", null, "auf"));
        _stats.AddChild(Row("Material", d.Opens ? "Holz, Blech oder Stahl" : "nur Holz (Rahmen)", null, "schild"));
        _stats.AddChild(Row("Hergestellt an", BaseBuilder.StationName(_mat), null, "werk"));
        _stats.AddChild(Row("Im Rucksack", have.ToString(), have > 0 ? UiStyle.Good : UiStyle.Bad, "rucksack"));
    }

    private Button GroupBtn(string g, string text, int n)
    {
        var b = UiStyle.Btn($"{text}  {n}", false, 13, true);
        bool on = g == _group;
        b.AddThemeStyleboxOverride("normal", UiStyle.Box(on ? UiStyle.AccentDark : UiStyle.SlotBg, on ? UiStyle.Accent : UiStyle.PanelBorder, 1, 2, 6));
        b.AddThemeColorOverride("font_color", on ? UiStyle.Bright : UiStyle.Dim);
        b.CustomMinimumSize = new Vector2(0, 28);
        b.Pressed += () => { _group = g; _page = 0; Refresh(); };
        return b;
    }

    /// <summary>Bild einer Form im Material: alte Grundformen mit echtem Materialbild, sonst Katalogbild in Materialfarbe.</summary>
    private static (Texture2D tex, bool pic, Color tint) Look(BShape s, BMat m)
    {
        var item = UiStyle.ItemPic(PicOf(s, m));
        if (item != null) return (item, true, Colors.White);
        var form = UiStyle.FormPic(Blocks.Keys[(int)s]);
        if (form != null) return (form, true, Colors.White.Lerp(MatColors[(int)m], 0.5f) * 1.15f);
        return (UiStyle.Icon(IconOf(s)), false, MatColors[(int)m].Lerp(UiStyle.Ink, 0.55f));
    }

    private ShapeCell Cell1(BShape s, BMat m)
    {
        bool kn = _h.Known(s, m);
        int n = _h.Have(s, m);
        var (tex, pic, tint) = Look(s, m);
        var slot = new ShapeCell(Cell) { CanDrag = false, Dim = !kn, Selected = s == _shape && m == _mat, Tex = tex, Pic = pic, Tint = kn ? tint : new Color(tint, 0.35f), SizeText = SizeLabel(s) };
        slot.Set(null, 0);
        slot.Background = s == _shape && m == _mat ? UiStyle.AccentDark : null;
        slot.CountText = n > 0 ? n.ToString() : null;
        if (_h.Favorites.Contains(Blocks.Keys[(int)s])) { slot.Caption = "★"; slot.CaptionTop = true; }
        var d = Blocks.All[(int)s];
        slot.TooltipText = $"{d.Name} · {BaseBuilder.MatName(m)}\n{d.Cat} · {d.Group}" + ((int)s >= Blocks.LegacyCount ? $"\n{d.Units} × Formbausatz" : "") + (kn ? $"\nIm Rucksack: {n}" : "\nNoch nicht herstellbar") + "\nRechtsklick: merken";
        var ss = s; var mm = m;
        slot.Clicked = (sl, mb, _) =>
        {
            if (mb == MouseButton.Right) { ToggleFav(ss); Refresh(); return; }
            bool again = _shape == ss && _mat == mm && _door == null;
            _shape = ss; _mat = mm; _door = null;
            if (again) Apply(); else Refresh();
        };
        _cells.Add((slot, s, m));
        return slot;
    }

    private void ShowSide()
    {
        _name.Text = $"{BaseBuilder.ShapeName(_shape)}".ToUpperInvariant();
        _name.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var (ptex, _, ptint) = Look(_shape, _mat);
        _preview.Texture = ptex;
        _preview.Modulate = ptint;
        ClearChildren(_mats);
        foreach (var m in BaseBuilder.PlayerMats)
        {
            var b = UiStyle.Btn(BaseBuilder.MatName(m), false, 14);
            bool on = m == _mat;
            b.AddThemeStyleboxOverride("normal", UiStyle.Box(on ? UiStyle.AccentDark : UiStyle.SlotBg, on ? UiStyle.Accent : UiStyle.PanelBorder, 1, 2, 6));
            b.Icon = MatSwatch(m);
            b.Disabled = !_h.Known(_shape, m);
            var mm = m;
            b.Pressed += () => { _mat = mm; Refresh(); };
            _mats.AddChild(b);
        }
        ClearChildren(_stats);
        int have = _h.Have(_shape, _mat);
        var dd = Blocks.All[(int)_shape];
        _stats.AddChild(Row("Gruppe", $"{dd.Cat} · {dd.Group}", null, "block"));
        if ((int)_shape >= Blocks.LegacyCount) _stats.AddChild(Row("Kosten", $"{dd.Units} × Formbausatz {BaseBuilder.MatName(_mat)}", null, "werk"));
        _stats.AddChild(Row("Haltbarkeit", $"{BaseBuilder.MaxHp(_shape, _mat):0}", null, "schild"));
        string item = BaseBuilder.ItemOf(_shape, _mat);
        if (LordSurvival.Actors.Inventory.Defs.TryGetValue(item, out var def)) _stats.AddChild(Row("Gewicht im Rucksack", UiStyle.Kg(def.Mass), null, "gewicht"));
        _stats.AddChild(Row("Last / Tragkraft", $"{UiStyle.Num(BaseBuilder.Mass(_shape, _mat), "0.0")} / {BaseBuilder.Capacity(_mat):0}", null, "stapel"));
        _stats.AddChild(Row("Kragarm", $"{BaseBuilder.Span(_mat)} Blöcke", null, "rang"));
        var up = BaseBuilder.UpgradeCost(_mat);
        _stats.AddChild(Row("Aufwerten", up is { } u ? $"{u.n} × {UiItems.Name(u.id)}" : "höchste Stufe", null, "auf"));
        _stats.AddChild(Row("Hergestellt an", BaseBuilder.StationName(_mat), null, "werk"));
        _stats.AddChild(Row("Im Rucksack", have.ToString(), have > 0 ? UiStyle.Good : UiStyle.Bad, "rucksack"));
    }

    /// <summary>Fach mit Formbild in Materialfarbe.</summary>
    private sealed partial class ShapeCell : Slot
    {
        public Texture2D Tex;
        public Color Tint = Colors.White;
        public bool Pic;   // gerendertes Blockbild (füllt das Fach) statt Strichsymbol
        public string SizeText;   // Neigung oder Maß (B×H×T in Blöcken), weil das Bild jede Form bildfüllend zeigt
        public ShapeCell(float size) : base(size) { }
        public override void _Draw()
        {
            base._Draw();
            if (Tex != null)
            {
                float s = Size.X * (Pic ? 0.8f : 0.62f);
                DrawTextureRect(Tex, new Rect2((Size.X - s) / 2, (Size.Y - s) / 2 + 3, s, s), false, Tint);
            }
            if (!string.IsNullOrEmpty(SizeText))
            {
                var f = UiStyle.CondBold;
                var parts = SizeText.Split('\t');
                if (parts.Length > 1)   // Unterscheidung gleich großer Formen unten im Fach (Bau-QS 6.12.)
                {
                    // ganz ausgeschrieben, Schrift wird bei langen Texten kleiner statt abgeschnitten (Bild-QS 6.12.)
                    var rows = parts[1].Split(", ");
                    if (rows.Length > 3) rows = new[] { rows[0], rows[1], string.Join(", ", rows.Skip(2)) };
                    if (rows.Length < 3)   // zu lange Zeile an der mittleren Lücke umbrechen statt winzig schreiben
                        rows = rows.SelectMany(r =>
                        {
                            if (f.GetStringSize(r, HorizontalAlignment.Left, -1, 11).X <= Size.X - 8 || !r.Contains(' ')) return new[] { r };
                            int mid = r.Length / 2, sp = Enumerable.Range(0, r.Length).Where(k => r[k] == ' ').OrderBy(k => Math.Abs(k - mid)).First();
                            return new[] { r[..sp], r[(sp + 1)..] };
                        }).Take(3).ToArray();
                    DrawRect(new Rect2(2, Size.Y - 4 - rows.Length * 11 - 4, Size.X - 4, rows.Length * 11 + 6), new Color(0, 0, 0, 0.45f));   // dunkles Band für Lesbarkeit (Bild-QS 6.12.)
                    for (int r = 0; r < rows.Length; r++)
                    {
                        int fs = 12;
                        while (fs > 9 && f.GetStringSize(rows[r], HorizontalAlignment.Left, -1, fs).X > Size.X - 8) fs--;
                        var bt = new Vector2(4, Size.Y - 6 - (rows.Length - 1 - r) * 11);
                        DrawStringOutline(f, bt, rows[r], HorizontalAlignment.Left, Size.X - 8, fs, 3, new Color(0, 0, 0, 0.85f));
                        DrawString(f, bt, rows[r], HorizontalAlignment.Left, Size.X - 8, fs, new Color("d8d2c4"));
                    }
                }
                var lines = parts[0].Split('\n');
                DrawRect(new Rect2(2, 2, Size.X - 4, lines.Length * 14 + 4), new Color(0, 0, 0, 0.45f));
                for (int i = 0; i < lines.Length; i++)
                {
                    var at = new Vector2(5, 15 + i * 14);
                    var col = i == 0 && lines.Length > 1 ? UiStyle.Gold : UiStyle.Bright;
                    DrawStringOutline(f, at, lines[i], HorizontalAlignment.Left, Size.X - 10, i == 0 && lines.Length > 1 ? 14 : 13, 4, new Color(0, 0, 0, 0.85f));
                    DrawString(f, at, lines[i], HorizontalAlignment.Left, Size.X - 10, i == 0 && lines.Length > 1 ? 14 : 13, col);
                }
            }
        }
    }

    private static readonly System.Text.RegularExpressions.Regex Deg = new(@"(\d+(?:,\d+)?)\s*°(?:\s*([⅛¼⅜½⅝¾⅞]|\d+[⅛¼⅜½⅝¾⅞]?)(?=[\s,]|$))?");
    /// <summary>Feldbeschriftung: Neigung aus dem Namen (Dachplatten, Rampen), sonst Maß in Blöcken B×H×T.</summary>
    public static string SizeLabel(BShape s)
    {
        if (_labels == null) BuildLabels();
        return _labels[(int)s];
    }

    private static string[] _labels;
    /// <summary>Gleiche Grundbeschriftung in einer Kategorie (z. B. Dicke ⅛ gegen ¼, Rand gegen mittig) bekommt die unterscheidenden Wörter aus Blocks.Names als dritte Zeile (Bau-QS 6.12.).</summary>
    private static void BuildLabels()
    {
        var l = new string[Blocks.Count];
        for (int i = 0; i < l.Length; i++) l[i] = BaseLabel((BShape)i);
        static string[] Words(string n) => n.Split(new[] { ' ', ',', '(', ')' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var g in Enumerable.Range(0, l.Length).GroupBy(i => Blocks.All[i].Cat + "|" + l[i]).Where(g => g.Count() > 1))
        {
            var ids = g.ToList();
            // Block-Designer d942753: eindeutige Namen, Unterscheidung steht hinter „ · “
            static string Head(string n) { int k = n.IndexOf(" · "); return k < 0 ? n : n[..k]; }
            static string Tail(string n) { int k = n.IndexOf(" · "); return k < 0 ? "" : n[(k + 3)..]; }
            var common = ids.Select(i => (IEnumerable<string>)Words(Head(Blocks.Names[i]))).Aggregate((a, b) => a.Intersect(b)).ToHashSet();
            var extra = ids.ToDictionary(i => i, i =>
            {
                var w = string.Join(" ", Words(Head(Blocks.Names[i])).Where(x => !common.Contains(x)));
                var t = Tail(Blocks.Names[i]);
                return t == "" ? w : w == "" ? t : w + ", " + t;
            });
            int n = 0;
            foreach (var i in ids)
            {
                var e = extra[i];
                if (ids.Count(j => extra[j] == e) > 1) e = (e == "" ? "" : e + " ") + "V" + (++n);
                if (e == "") continue;
                l[i] += "\t" + e;
            }
        }
        _labels = l;
    }

    /// <summary>
    /// Feldbeschriftungen aller Formen im Ladeablauf vorab bauen (Leistungsprüfer 9.12.: Regex-Aufbau und Maße aller Formen
    /// fielen sonst ins erste Öffnen des Formenmenüs). Gibt die Dauer in ms zurück.
    /// </summary>
    public static bool LabelsReady => _labels != null;
    public static double WarmLabels()
    {
        if (_labels != null) return 0;
        long t = System.Diagnostics.Stopwatch.GetTimestamp();
        BuildLabels();
        return (System.Diagnostics.Stopwatch.GetTimestamp() - t) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    }
    /// <summary>Anzahl Felder einer Kategorie, deren Beschriftung nicht eindeutig ist (Prüfwert für die Vorschau).</summary>
    public static int FallbackLabels() { if (_labels == null) BuildLabels(); return _labels.Count(x => System.Text.RegularExpressions.Regex.IsMatch(x, @"\tV\d+$| V\d+$")); }
    public static int AmbiguousLabels() { if (_labels == null) BuildLabels(); return Enumerable.Range(0, Blocks.Count).GroupBy(i => Blocks.All[i].Cat + "|" + _labels[i]).Count(g => g.Count() > 1); }

    private static string BaseLabel(BShape s)
    {
        var d = Blocks.All[(int)s];
        var m = Deg.Match(d.Name);
        var (a, b) = Blocks.Bounds((int)s, Vector3.Zero, 0);
        var z = b - a;
        string size = $"{Frac(z.X)}×{Frac(z.Y)}×{Frac(z.Z)}";
        if (!m.Success) return size;
        // Winkel, Plattendicke und Lage aus dem Namen (Block-Designer 6.12.: Varianten unterscheiden sich darin)
        string head = m.Groups[1].Value + "°" + (m.Groups[2].Success ? " " + m.Groups[2].Value : "") + (d.Name.Contains("mittig") ? " M" : "");
        return head + "\n" + size;   // Dachplatten/Rampen: Winkel und Maß (QS 6.12.)
    }

    private static string Frac(float v)
    {
        if (v > 0.001f && v < 0.0625f) return "<⅛";   // dünne Bretter (Ortgang, Leisten) nicht als 0 zeigen
        int e = (int)Math.Round(v * 8);
        int whole = e / 8, r = e % 8;
        string f = r switch { 1 => "⅛", 2 => "¼", 3 => "⅜", 4 => "½", 5 => "⅝", 6 => "¾", 7 => "⅞", _ => "" };
        return whole == 0 ? (f == "" ? "0" : f) : whole + f;
    }

    /// <summary>Bildname des Blocks im Bildstudio: bau_&lt;material&gt;_&lt;form&gt; (wie die Bauteil-Gegenstände).</summary>
    private static string PicOf(BShape s, BMat m) => (int)s < Blocks.LegacyCount ? $"bau_{m.ToString().ToLowerInvariant()}_{Blocks.Keys[(int)s]}" : null;

    private static readonly Dictionary<BMat, ImageTexture> _sw = new();
    private static Texture2D MatSwatch(BMat m)
    {
        if (_sw.TryGetValue(m, out var t)) return t;
        var img = Image.CreateEmpty(10, 10, false, Image.Format.Rgba8);
        img.Fill(MatColors[(int)m]);
        return _sw[m] = ImageTexture.CreateFromImage(img);
    }

    private void Apply()
    {
        if (_door != null && InDoors)
        {
            if (!_h.DoorKnown(_door, _mat)) { UiSound.Play("fehler"); return; }
            UiSound.Play("formenmenue_wahl");
            _h.ChooseDoor(_door, _mat);
            Close();
            return;
        }
        if (!_h.Known(_shape, _mat)) { UiSound.Play("fehler"); return; }
        UiSound.Play("formenmenue_wahl");
        _h.Choose(_shape, _mat);
        Close();
    }

    protected override bool OnKey(InputEventKey k)
    {
        if (InDoors)
        {
            if (k.Keycode is Key.Enter or Key.KpEnter) { Apply(); return true; }
            var ds = _h.Doors; int di = 0; for (int q = 0; q < ds.Count; q++) if (ds[q].Key == _door) di = q;
            if (ds.Count > 0 && k.Keycode is Key.Left or Key.Right) { di = (di + (k.Keycode == Key.Right ? 1 : ds.Count - 1)) % ds.Count; _door = ds[di].Key; if (!_h.DoorMatOk(_door, _mat)) _mat = FirstDoorMat(_door); Refresh(); return true; }
            return false;
        }
        var shapes = ShownShapes().ToList();
        int si = Math.Max(0, shapes.IndexOf(_shape));
        switch (k.Keycode)
        {
            case Key.Enter or Key.KpEnter: Apply(); return true;
            case Key.Left when shapes.Count > 0: _shape = shapes[(si + shapes.Count - 1) % shapes.Count]; Refresh(); return true;
            case Key.Right when shapes.Count > 0: _shape = shapes[(si + 1) % shapes.Count]; Refresh(); return true;
            case Key.Up: _mat = (BMat)(((int)_mat + 6) % 7); Refresh(); return true;
            case Key.Down: _mat = (BMat)(((int)_mat + 1) % 7); Refresh(); return true;
            case Key.Pageup: Page(-1); return true;
            case Key.Pagedown: Page(1); return true;
            case Key.R: ToggleFav(_shape); Refresh(); return true;
        }
        return false;
    }
}
