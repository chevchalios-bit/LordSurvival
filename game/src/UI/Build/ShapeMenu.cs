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
    HashSet<int> Favorites { get; }
    void Choose(BShape s, BMat m);
    void Close();
}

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
    public static readonly Color[] MatColors = { new("9a6b45"), new("8a8f94"), new("9a9a92"), new("a85a40"), new("c8c0a8"), new("5a6a7a"), new("6a7078") };

    private readonly IShapeHost _h;
    private BShape _shape;
    private BMat _mat;
    private int _cat;
    private string _find = "";
    private readonly List<Button> _catBtns = new();
    private GridContainer _grid;
    private Label _count, _name;
    private TextureRect _preview;
    private HFlowContainer _mats;
    private VBoxContainer _stats;
    private readonly List<(Slot slot, BShape s, BMat m)> _cells = new();

    public ShapeMenu(IShapeHost h) : base(h.Close)
    {
        _h = h; _shape = h.Shape; _mat = h.Mat;
        CloseKeys = new[] { Key.Tab };
        BuildFrame("block", "Form wählen");
        Body.AddChild(BuildGrid());
        Body.AddChild(BuildSide());
    }

    public override void _Ready()
    {
        base._Ready();
        Refresh();
        _cells.FirstOrDefault(c => c.s == _shape && c.m == _mat).slot?.CallDeferred(Control.MethodName.GrabFocus);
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
            b.Pressed += () => { _cat = kk; Refresh(); };
            _catBtns.Add(b);
            cats.AddChild(b);
        }
        row.AddChild(cats);
        var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        v.AddThemeConstantOverride("separation", 8);
        row.AddChild(v);
        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 8);
        var find = new LineEdit { PlaceholderText = "Form suchen", ClearButtonEnabled = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        find.AddThemeFontOverride("font", UiStyle.Body);
        find.AddThemeFontSizeOverride("font_size", 14);
        find.AddThemeStyleboxOverride("normal", UiStyle.Box(UiStyle.SlotBg, UiStyle.PanelBorder, 1, 2, 6));
        find.AddThemeStyleboxOverride("focus", UiStyle.Box(UiStyle.SlotBg, UiStyle.Accent, 1, 2, 6));
        find.TextChanged += s => { _find = s; Refresh(); };
        top.AddChild(find);
        _count = UiStyle.Text("", 14, UiStyle.Faint); _count.VerticalAlignment = VerticalAlignment.Center;
        top.AddChild(_count);
        v.AddChild(top);
        _grid = new GridContainer { Columns = 13 };
        _grid.AddThemeConstantOverride("h_separation", 4); _grid.AddThemeConstantOverride("v_separation", 4);
        var sc = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        sc.AddChild(_grid);
        v.AddChild(sc);
        var help = UiStyle.Text("Zeilen: Material · Spalten: Form · Klick wählt, Doppelklick oder Enter übernimmt · Rechtsklick merkt · Ausgegraut: noch nicht herstellbar", 13, UiStyle.Faint);
        help.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        v.AddChild(help);
        return p;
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

    private IEnumerable<BShape> ShownShapes()
    {
        var c = Cats[_cat];
        IEnumerable<int> ids = c.name == "Gemerkt" ? Enumerable.Range(0, Blocks.Count).Where(i => _h.Favorites.Contains(i))
            : c.cat == null ? Enumerable.Range(0, Blocks.LegacyCount)
            : Enumerable.Range(0, Blocks.Count).Where(i => Blocks.All[i].Cat == c.cat);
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
        ClearChildren(_grid);
        _cells.Clear();
        bool wide = shapes.Count > WideLimit;
        _grid.Columns = wide ? 10 : shapes.Count + 1;
        if (!wide) _grid.AddChild(UiStyle.Gap(96, 0));
        if (!wide) foreach (var s in shapes)
        {
            var l = UiStyle.Text(BaseBuilder.ShapeName(s), 11, UiStyle.Faint);
            l.CustomMinimumSize = new Vector2(Cell, 0); l.HorizontalAlignment = HorizontalAlignment.Center;
            l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.ClipText = true;
            _grid.AddChild(l);
        }
        int known = 0;
        foreach (var m in Enum.GetValues<BMat>())
        {
            if (wide && m != _mat) continue;
            if (!wide)
            {
                var ml = new HBoxContainer { CustomMinimumSize = new Vector2(96, Cell) };
                ml.AddThemeConstantOverride("separation", 6);
                ml.AddChild(new ColorRect { Color = MatColors[(int)m], CustomMinimumSize = new Vector2(10, 10), SizeFlagsVertical = SizeFlags.ShrinkCenter });
                var mt = UiStyle.Text(BaseBuilder.MatName(m), 13, m == _mat ? UiStyle.Ink : UiStyle.Dim, m == _mat ? UiStyle.BodyBold : UiStyle.Body);
                mt.VerticalAlignment = VerticalAlignment.Center; mt.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; mt.ClipText = true; mt.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                ml.AddChild(mt);
                _grid.AddChild(ml);
            }
            foreach (var s in shapes)
            {
                bool kn = _h.Known(s, m);
                if (kn) known++;
                int n = _h.Have(s, m);
                var slot = new ShapeCell(Cell) { CanDrag = false, Dim = !kn, Selected = s == _shape && m == _mat, Tex = UiStyle.ItemPic(PicOf(s, m)) ?? UiStyle.Icon(IconOf(s)), Pic = UiStyle.ItemPic(PicOf(s, m)) != null, Tint = kn ? (UiStyle.ItemPic(PicOf(s, m)) != null ? Colors.White : MatColors[(int)m].Lerp(UiStyle.Ink, 0.55f)) : new Color(1, 1, 1, 0.3f) };
                slot.Set(null, 0);
                slot.Background = s == _shape && m == _mat ? UiStyle.AccentDark : null;
                slot.CountText = n > 0 ? n.ToString() : null;
                if (_h.Favorites.Contains((int)s)) { slot.Caption = "★"; slot.CaptionTop = true; }
                slot.TooltipText = $"{BaseBuilder.ShapeName(s)} · {BaseBuilder.MatName(m)}" + ((int)s >= Blocks.LegacyCount ? $"\n{Blocks.All[(int)s].Units} × Formbausatz" : "") + (kn ? $"\nIm Rucksack: {n}" : "\nNoch nicht herstellbar") + "\nRechtsklick: merken";
                var ss = s; var mm = m;
                slot.Clicked = (sl, mb, _) =>
                {
                    if (mb == MouseButton.Right) { if (!_h.Favorites.Remove((int)ss)) _h.Favorites.Add((int)ss); Refresh(); return; }
                    bool again = _shape == ss && _mat == mm;
                    _shape = ss; _mat = mm;
                    if (again) Apply(); else Refresh();
                };
                _grid.AddChild(slot);
                _cells.Add((slot, s, m));
            }
        }
        _count.Text = $"{shapes.Count} Formen · {known} herstellbar";
        ShowSide();
    }

    private void ShowSide()
    {
        _name.Text = $"{BaseBuilder.ShapeName(_shape)}".ToUpperInvariant();
        var pic = UiStyle.ItemPic(PicOf(_shape, _mat));
        _preview.Texture = pic ?? UiStyle.Icon(IconOf(_shape));
        _preview.Modulate = pic != null ? Colors.White : MatColors[(int)_mat].Lerp(UiStyle.Ink, 0.5f);
        ClearChildren(_mats);
        foreach (var m in Enum.GetValues<BMat>())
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
        public ShapeCell(float size) : base(size) { }
        public override void _Draw()
        {
            base._Draw();
            if (Tex == null) return;
            float s = Size.X * (Pic ? 0.86f : 0.62f);
            DrawTextureRect(Tex, new Rect2((Size.X - s) / 2, (Size.Y - s) / 2 - 2, s, s), false, Tint);
        }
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
        if (!_h.Known(_shape, _mat)) return;
        _h.Choose(_shape, _mat);
        Close();
    }

    protected override bool OnKey(InputEventKey k)
    {
        var shapes = ShownShapes().ToList();
        int si = Math.Max(0, shapes.IndexOf(_shape));
        switch (k.Keycode)
        {
            case Key.Enter or Key.KpEnter: Apply(); return true;
            case Key.Left when shapes.Count > 0: _shape = shapes[(si + shapes.Count - 1) % shapes.Count]; Refresh(); return true;
            case Key.Right when shapes.Count > 0: _shape = shapes[(si + 1) % shapes.Count]; Refresh(); return true;
            case Key.Up: _mat = (BMat)(((int)_mat + 6) % 7); Refresh(); return true;
            case Key.Down: _mat = (BMat)(((int)_mat + 1) % 7); Refresh(); return true;
            case Key.R: if (!_h.Favorites.Remove((int)_shape)) _h.Favorites.Add((int)_shape); Refresh(); return true;
        }
        return false;
    }
}
