using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.World;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.Tools.PoiEditor;

/// <summary>
/// POI-Editor (Stufe 3, scenes/poi_editor.tscn): Szene, Werkzeugleiste, Katalog links, Metadaten/Plan/Prüfung rechts, 3D-Ansicht in der Mitte.
/// Start: Hauptmenü → Editoren → POI-Editor, tools\poi_editor.ps1 [-Datei x.lspoi.json] oder Godot -- --poi-editor [datei]; LS_POI_EDITOR_DATEI lädt eine Datei, LS_POI_EDITOR_SMOKE=1 baut Szene,
/// Oberfläche und ein Bild, meldet "POI-Editor SMOKE OK" und beendet mit 0.
/// Tasten: R drehen, H kippen, N spiegeln, Strg+Z/Strg+Y, Strg+S, Strg+O, Linksklick setzen, Rechtsklick (ohne Ziehen)/X/Entf entfernen, Mittelklick Pipette,
/// Bild auf/ab Y-Schnitt, rechte Maus ziehen schauen, WASD + Q/E fliegen, Umschalt schneller, Mausrad Tempo (mit Strg: Y-Schnitt).
/// </summary>
public partial class PoiEditorScene : Node3D
{
    public const string ScenePath = "res://scenes/poi_editor.tscn";

    /// <summary>Aus Main._Ready: --poi-editor [datei] wechselt in den Editor. true = übernommen.</summary>
    public static bool Starten(Node main, string[] args)
    {
        int i = Array.IndexOf(args, "--poi-editor");
        if (i < 0 || ZurueckZumHauptmenue) return false;
        if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) System.Environment.SetEnvironmentVariable("LS_POI_EDITOR_DATEI", Path.GetFullPath(args[i + 1]));
        main.GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, ScenePath);
        return true;
    }

    /// <summary>Gesetzt, wenn „Hauptmenü“ aus einem per --poi-editor gestarteten Editor zurückführt: Main._Ready zeigt dann das Hauptmenü statt erneut den Editor.</summary>
    public static bool ZurueckZumHauptmenue;

    /// <summary>Hauptmenü des Spiels: die in project.godot eingestellte Startszene.</summary>
    public static string HauptmenueSzene()
    {
        string s = ProjectSettings.GetSetting("application/run/main_scene", "").AsString();
        return string.IsNullOrEmpty(s) ? "res://scenes/Main.tscn" : s;
    }

    public readonly PoiEditorState S = new();
    PoiEditorView3D _view;
    int _builtVersion = -1;
    PoiState _preview = PoiState.Intakt;
    (int x, int y, int z)? _target, _placeAt;
    bool _rmbDown, _rmbDragged;
    Vector2 _rmbStart;
    bool _smoke;
    int _frames;

    // Oberfläche
    Label _status, _badge, _rotLabel, _stats;
    OptionButton _cat, _mat, _part, _loot, _deko, _sleeper, _plan, _sliceMode, _state;
    LineEdit _search, _name, _art, _autor, _wt, _tags, _variante;
    ItemList _shapes, _errors;
    SpinBox _sizeW, _sizeD, _sizeH, _sizeU;
    CheckBox _einmalig, _einmaligSet;
    RichTextLabel _planText;
    HSlider _sliceY;
    FileDialog _openDlg, _saveDlg;
    ConfirmationDialog _leaveDlg;
    bool _leaveAfterSave;
    string _savedMeta = "";
    List<string> _lootTables = new(), _dekoSets = new();
    readonly Dictionary<PoiEditMode, Button> _modeButtons = new();
    bool _uiSync;
    List<string> _cats = new();

    public override void _Ready()
    {
        _smoke = System.Environment.GetEnvironmentVariable("LS_POI_EDITOR_SMOKE") == "1";
        _view = new PoiEditorView3D { Name = "Ansicht" };
        AddChild(_view);
        _lootTables = LootData.D.Tables.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList();
        S.LootTable = _lootTables.FirstOrDefault() ?? "";
        BuildDekoSets();
        BuildUi();
        string datei = System.Environment.GetEnvironmentVariable("LS_POI_EDITOR_DATEI");
        if (!string.IsNullOrEmpty(datei) && File.Exists(datei)) Open(datei);
        else
        {
            S.NewEmpty(12, 10, "Neues POI");
            if (!string.IsNullOrEmpty(datei)) Status($"Datei nicht gefunden: {datei}");
        }
        if (_smoke && S.Cells.Count == 0)
        {
            // kleines Probehaus: Boden, eine Wand, eine Kiste, ein Schläfer, eine Tür
            S.ShapeKey = "block"; S.Mat = BMat.Beton; S.Part = Part.Fundament;
            for (int x = 0; x < 6; x++) for (int z = 0; z < 5; z++) S.SetCell((x, -1, z));
            S.ShapeKey = "wand"; S.Mat = BMat.Ziegel; S.Part = Part.Wand;
            for (int x = 0; x < 6; x++) for (int y = 0; y < 3; y++) S.SetCell((x, y, 0));
            S.AddCrate((2, 0, 2)); S.AddSleeper((3, 0, 3)); S.Mode = PoiEditMode.Tuer; S.AddDoor((1, 0, 4)); S.Mode = PoiEditMode.Block;
            S.ShapeKey = "block";
        }
        SyncMetaToUi();
        _view.SetView("Reset", S.SizeW, S.SizeD, S.SizeH);
    }

    void BuildDekoSets()
    {
        // Grundarten aus dem Prüfer (eine Quelle), Möbel und Einzelteile live aus dem Katalog: neue Modelle erscheinen ohne Editor-Änderung
        _dekoSets = PoiPrefabValidator.DekoPrefixes.Where(p => !p.EndsWith(":")).ToList();
        try
        {
            var deko = PoiKatalog.Erzeugen()["deko"]!.AsObject();
            foreach (var m in deko["moebel"]!.AsArray()) _dekoSets.Add("m:" + (string)m);
            foreach (var t in deko["teile"]!.AsArray()) _dekoSets.Add("dm:" + (string)t!["id"]);
            foreach (var g in PoiGlb.Namen()) _dekoSets.Add(PoiGlb.Vorsilbe + g);   // eigene GLB-Blöcke (Q15–Q17), Drehung/Zustand über das Feld „eigenes Deko-Set“
        }
        catch (Exception e) { GD.PushWarning("POI-Editor: Deko-Katalog: " + e.Message); }
        S.DekoSet = _dekoSets[0];
    }

    // ------------------------------------------------------------ Oberfläche
    static Button Btn(Control parent, string text, Action a, string tip = null)
    {
        var b = new Button { Text = text, TooltipText = tip ?? "", FocusMode = Control.FocusModeEnum.None };
        b.Pressed += a; parent.AddChild(b); return b;
    }
    static Label Lbl(Control parent, string text) { var l = new Label { Text = text }; parent.AddChild(l); return l; }
    static OptionButton Opt(Control parent, IEnumerable<string> items, Action<int> changed)
    {
        var o = new OptionButton { FocusMode = Control.FocusModeEnum.None, FitToLongestItem = false, ClipText = true };
        foreach (var s in items) o.AddItem(s);
        o.ItemSelected += i => changed((int)i);
        parent.AddChild(o); return o;
    }
    static LineEdit Edit(Control parent, string label, Action<string> changed)
    {
        var row = new HBoxContainer(); parent.AddChild(row);
        row.AddChild(new Label { Text = label, CustomMinimumSize = new Vector2(92, 0) });
        var e = new LineEdit { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        e.TextChanged += t => changed(t);
        row.AddChild(e); return e;
    }
    static SpinBox Spin(Control parent, string label, int min, int max, Action<int> changed)
    {
        var s = new SpinBox { MinValue = min, MaxValue = max, Step = 1, Prefix = label };
        s.ValueChanged += v => changed((int)v);
        parent.AddChild(s); return s;
    }
    static PanelContainer Panel(Color bg)
    {
        var p = new PanelContainer();
        p.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = bg, ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 4, ContentMarginBottom = 4 });
        return p;
    }

    void BuildUi()
    {
        var layer = new CanvasLayer { Name = "Oberflaeche" };
        AddChild(layer);
        var root = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(root);
        var panelCol = new Color(0.125f, 0.165f, 0.192f, 0.94f);

        // Werkzeugleiste
        var topP = Panel(panelCol); root.AddChild(topP);
        var top = new HFlowContainer(); topP.AddChild(top);
        Btn(top, "Neu", () => { S.NewEmpty(12, 10); AfterLoad(); }, "Leeres POI 12 × 10");
        Btn(top, "Aus Plan", NewFromSelectedPlan, "Neues POI aus dem rechts gewählten Plan (Größe aus dem Lot)");
        Btn(top, "Öffnen", () => _openDlg.PopupCentered(new Vector2I(900, 600)), "Strg+O");
        Btn(top, "Speichern", Save, "Strg+S");
        Btn(top, "Speichern unter", () => _saveDlg.PopupCentered(new Vector2I(900, 600)));
        var kinds = Enum.GetNames<BuildingKind>();
        var kindSel = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        foreach (var k in kinds) kindSel.AddItem(k);
        top.AddChild(kindSel);
        Btn(top, "Aus Spiel-POI", () =>
        {
            var k = Enum.Parse<BuildingKind>(kinds[Math.Max(0, kindSel.Selected)]);
            if (S.ExportFromGamePoi(k)) { AfterLoad(); Status($"{k} aus LORD-16 übernommen ({S.Cells.Count} Blöcke)"); }
            else Status($"{k}: kein Generator-POI aus Blöcken in LORD-16 (ls-gen-3.1)");
        }, "Generator-POI dieser Art (Welt LORD-16) in den Editor holen");
        Btn(top, "↶", () => { if (S.Undo()) Status("Rückgängig"); }, "Strg+Z");
        Btn(top, "↷", () => { if (S.Redo()) Status("Wiederholt"); }, "Strg+Y");
        foreach (var v in new[] { "N", "O", "S", "W", "Oben", "Reset" }) { string vv = v; Btn(top, vv, () => _view.SetView(vv, S.SizeW, S.SizeD, S.SizeH), "Kamera " + vv); }
        _state = Opt(top, Enum.GetNames<PoiState>(), i => { _preview = (PoiState)i; _builtVersion = -1; Status(_preview == PoiState.Intakt ? "Bearbeiten" : $"Vorschau {_preview} (nur Ansicht, Bearbeiten in Intakt)"); });
        _sliceMode = Opt(top, new[] { "Alle Ebenen", "Bis Y", "Nur Y" }, i => { _view.Slice = (PoiSliceMode)i; _builtVersion = -1; });
        _sliceY = new HSlider { MinValue = -PoiPrefab.MaxBelow, MaxValue = PoiPrefab.MaxHeight - 1, Step = 1, CustomMinimumSize = new Vector2(140, 0), FocusMode = Control.FocusModeEnum.None };
        _sliceY.ValueChanged += v => { _view.SliceY = (int)v; _builtVersion = -1; Status($"Y-Schnitt {(int)v}"); };
        top.AddChild(_sliceY);
        var fig = new CheckBox { Text = "1,80 m", ButtonPressed = true, FocusMode = Control.FocusModeEnum.None };
        fig.Toggled += on => { _view.ShowFigure = on; _builtVersion = -1; };
        top.AddChild(fig);
        Btn(top, "Prüfen", () => { _builtVersion = -1; RefreshCheck(true); });
        _badge = Lbl(top, "–");
        Btn(top, "Hauptmenü", RequestLeave, "Zurück ins Hauptmenü des Spiels (Esc); fragt bei ungespeicherten Änderungen nach");

        // Mitte: links, Ansicht (frei), rechts
        var mid = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(mid);
        var leftP = Panel(panelCol); leftP.CustomMinimumSize = new Vector2(330, 0); mid.AddChild(leftP);
        var left = new VBoxContainer(); leftP.AddChild(left);
        Lbl(left, "Werkzeug");
        var modes = new HFlowContainer(); left.AddChild(modes);
        foreach (var (m, t) in new[] { (PoiEditMode.Block, "Block"), (PoiEditMode.Boden, "Boden"), (PoiEditMode.Tuer, "Tür"), (PoiEditMode.Kiste, "Kiste"), (PoiEditMode.Schlaefer, "Schläfer"), (PoiEditMode.Deko, "Deko") })
        {
            var mm = m;
            var b = Btn(modes, t, () => SetMode(mm));
            b.ToggleMode = true; _modeButtons[m] = b;
        }
        // Kategorien live aus Blocks.Categories plus jede weitere Kategorie neuer Formen (Blocks.All), damit nichts versteckt bleibt
        _cats = Blocks.Categories.Concat(Blocks.All.Select(d => d.Cat).Where(c => c != null && !Blocks.Categories.Contains(c)).Distinct()).ToList();
        _cat = Opt(left, new[] { "Alle" }.Concat(_cats), _ => FillShapes());
        _search = new LineEdit { PlaceholderText = "Suche (Name oder Schlüssel)", ClearButtonEnabled = true };
        _search.TextChanged += _ => FillShapes();
        left.AddChild(_search);
        _shapes = new ItemList { SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 220) };
        _shapes.ItemSelected += i => { S.ShapeKey = (string)_shapes.GetItemMetadata((int)i); SetMode(PoiEditMode.Block); };
        left.AddChild(_shapes);
        Lbl(left, "Baustoff / Teil");
        _mat = Opt(left, Enum.GetNames<BMat>(), i => S.Mat = (BMat)i);
        _part = Opt(left, Enum.GetNames<Part>(), i => S.Part = (Part)i);
        Lbl(left, "Kiste (beute.json) / Deko / Schläfer");
        _loot = Opt(left, _lootTables, i => S.LootTable = _lootTables[i]);
        _deko = Opt(left, _dekoSets, i => S.DekoSet = _dekoSets[i]);
        var dekoEigen = new LineEdit { PlaceholderText = "eigenes Deko-Set (z. B. dm:neues_teil)", ClearButtonEnabled = true };
        dekoEigen.TextChanged += s => { if (!string.IsNullOrWhiteSpace(s)) { S.DekoSet = s.Trim(); SetMode(PoiEditMode.Deko); } else S.DekoSet = _dekoSets[Math.Max(0, _deko.Selected)]; };
        left.AddChild(dekoEigen);
        _sleeper = Opt(left, PoiEditorState.SchlaeferArten.Select(a => a == "" ? "standard" : a), i => S.SleeperArt = PoiEditorState.SchlaeferArten[i]);
        _rotLabel = Lbl(left, "");
        var rr = new HBoxContainer(); left.AddChild(rr);
        Btn(rr, "R drehen", () => S.RotateYaw()); Btn(rr, "H kippen", () => S.TiltTop()); Btn(rr, "N spiegeln", () => S.ToggleMirror());

        mid.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });

        var rightP = Panel(panelCol); rightP.CustomMinimumSize = new Vector2(380, 0); mid.AddChild(rightP);
        var tabs = new TabContainer(); rightP.AddChild(tabs);
        var meta = new VBoxContainer { Name = "Prefab & Plan" }; tabs.AddChild(meta);
        _name = Edit(meta, "name", t => { if (!_uiSync) { S.Meta.Name = t; S.Dirty = true; } });
        _art = Edit(meta, "art (kind)", t => { if (!_uiSync) S.Meta.Art = string.IsNullOrWhiteSpace(t) ? null : t.Trim(); });
        _variante = Edit(meta, "variante", t => { if (!_uiSync) SetVariante(t); });
        _autor = Edit(meta, "autor", t => { if (!_uiSync) S.Meta.Autor = string.IsNullOrWhiteSpace(t) ? null : t; });
        var sz = new HFlowContainer(); meta.AddChild(sz);
        _sizeW = Spin(sz, "X ", 1, PoiPrefab.MaxWidth, v => { if (!_uiSync) { S.SizeW = v; _builtVersion = -1; } });
        _sizeD = Spin(sz, "Z ", 1, PoiPrefab.MaxDepth, v => { if (!_uiSync) { S.SizeD = v; _builtVersion = -1; } });
        _sizeH = Spin(sz, "H ", 1, PoiPrefab.MaxHeight, v => { if (!_uiSync) { S.SizeH = v; _builtVersion = -1; } });
        _sizeU = Spin(sz, "U ", 0, PoiPrefab.MaxBelow, v => { if (!_uiSync) { S.SizeU = v; _builtVersion = -1; } });
        var plans = PoiEditorState.Plans();
        _plan = Opt(meta, new[] { "(kein Plan)" }.Concat(plans.Select(p => p.Datei)), i =>
        {
            if (_uiSync) return;
            S.Meta.PlanDatei = i == 0 ? null : plans[i - 1].Pfad; S.Dirty = true;
            ShowPlan(i == 0 ? null : plans[i - 1]);
        });
        var er = new HBoxContainer(); meta.AddChild(er);
        _einmaligSet = new CheckBox { Text = "einmalig angeben" }; er.AddChild(_einmaligSet);
        _einmalig = new CheckBox { Text = "einmalig (Wahrzeichen)" }; er.AddChild(_einmalig);
        void EinmaligChanged(bool _) { if (!_uiSync) S.Meta.Einmalig = _einmaligSet.ButtonPressed ? _einmalig.ButtonPressed : null; }
        _einmaligSet.Toggled += EinmaligChanged; _einmalig.Toggled += EinmaligChanged;
        _wt = Edit(meta, "werbetafeln", t => { if (!_uiSync) S.Meta.Werbetafeln = Split(t); });
        _tags = Edit(meta, "tags", t => { if (!_uiSync) S.Meta.Tags = Split(t).Where(x => !x.StartsWith("variante:")).Concat(VarTag()).ToList() is { Count: > 0 } l ? l : null; });
        _planText = new RichTextLabel { SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 240), ScrollActive = true, SelectionEnabled = true };
        meta.AddChild(_planText);

        var pr = new VBoxContainer { Name = "Prüfung & Statistik" }; tabs.AddChild(pr);
        _stats = Lbl(pr, ""); _stats.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _errors = new ItemList { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        pr.AddChild(_errors);

        var botP = Panel(panelCol); root.AddChild(botP);
        _status = Lbl(botP, "POI-Editor bereit");

        _openDlg = new FileDialog { FileMode = FileDialog.FileModeEnum.OpenFile, Access = FileDialog.AccessEnum.Filesystem, Filters = new[] { "*.lspoi.json, *.json ; ls-poi" }, Title = "POI öffnen" };
        _openDlg.FileSelected += Open;
        _saveDlg = new FileDialog { FileMode = FileDialog.FileModeEnum.SaveFile, Access = FileDialog.AccessEnum.Filesystem, Filters = new[] { "*.lspoi.json ; ls-poi" }, Title = "POI speichern unter" };
        _saveDlg.FileSelected += SaveAs;
        try { string dir = Path.Combine(PoiKatalog.Projektwurzel(), "docs"); _openDlg.CurrentDir = dir; _saveDlg.CurrentDir = dir; } catch (Exception) { }
        layer.AddChild(_openDlg); layer.AddChild(_saveDlg);
        string verb = "zurück";
        _leaveDlg = new ConfirmationDialog { Title = "Ungespeicherte Änderungen", OkButtonText = "Speichern und " + verb, CancelButtonText = "Abbrechen" };
        _leaveDlg.AddButton("Ohne Speichern " + verb, true, "verwerfen");
        _leaveDlg.Confirmed += () => { _leaveAfterSave = true; Save(); };   // „Speichern unter“ abgebrochen → im Editor bleiben
        _leaveDlg.CustomAction += a => { if (a == "verwerfen") { _leaveDlg.Hide(); LeaveNow(); } };
        _leaveDlg.Canceled += () => _leaveAfterSave = false;
        _saveDlg.Canceled += () => _leaveAfterSave = false;
        layer.AddChild(_leaveDlg);
        FillShapes();
        SetMode(PoiEditMode.Block);
    }

    static List<string> Split(string t) => (t ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).Where(s => s.Length > 0).ToList() is { Count: > 0 } l ? l : null;
    IEnumerable<string> VarTag() => string.IsNullOrWhiteSpace(_variante?.Text) ? Enumerable.Empty<string>() : new[] { "variante:" + _variante.Text.Trim() };
    void SetVariante(string t)
    {
        var l = (S.Meta.Tags ?? new List<string>()).Where(x => !x.StartsWith("variante:")).ToList();
        if (!string.IsNullOrWhiteSpace(t)) l.Add("variante:" + t.Trim());
        S.Meta.Tags = l.Count > 0 ? l : null;
    }

    void FillShapes()
    {
        _shapes.Clear();
        string cat = _cat.Selected <= 0 ? null : _cats[_cat.Selected - 1];
        string q = _search.Text?.Trim() ?? "";
        int n = 0;
        foreach (var d in Blocks.All)
        {
            if (cat != null && d.Cat != cat) continue;
            if (q.Length > 0 && d.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 && d.Key.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
            int i = _shapes.AddItem($"{d.Name}  [{d.Key}]");
            _shapes.SetItemMetadata(i, d.Key);
            if (d.Key == S.ShapeKey) _shapes.Select(i);
            n++;
        }
        Status($"{n} Formen");
    }

    void SetMode(PoiEditMode m)
    {
        S.Mode = m;
        foreach (var (k, b) in _modeButtons) b.SetPressedNoSignal(k == m);
        _placeAt = null;
    }

    void SyncMetaToUi()
    {
        _uiSync = true;
        _name.Text = S.Meta.Name ?? ""; _art.Text = S.Meta.Art ?? ""; _autor.Text = S.Meta.Autor ?? "";
        _variante.Text = S.Meta.Tags?.FirstOrDefault(t => t.StartsWith("variante:"))?[9..] ?? "";
        _wt.Text = string.Join(", ", S.Meta.Werbetafeln ?? new List<string>());
        _tags.Text = string.Join(", ", (S.Meta.Tags ?? new List<string>()).Where(t => !t.StartsWith("variante:")));
        _einmaligSet.ButtonPressed = S.Meta.Einmalig.HasValue; _einmalig.ButtonPressed = S.Meta.Einmalig == true;
        _sizeW.Value = S.SizeW; _sizeD.Value = S.SizeD; _sizeH.Value = S.SizeH; _sizeU.Value = S.SizeU;
        var plans = PoiEditorState.Plans();
        int pi = S.Meta.PlanDatei == null ? -1 : plans.FindIndex(p => string.Equals(p.Pfad, S.Meta.PlanDatei.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase));
        _plan.Selected = pi + 1;
        ShowPlan(pi >= 0 ? plans[pi] : null);
        _uiSync = false;
        _savedMeta = MetaSnapshot();
    }
    /// <summary>Alle Angaben, die ins Prefab geschrieben werden, aber nicht über Dirty laufen (Metadaten, Größe).</summary>
    string MetaSnapshot()
    {
        var m = S.Meta;
        return string.Join("\u0001", m.Name, m.Art, m.Autor, m.Beschreibung, m.PlanDatei, m.Einmalig, m.Zustand,
            m.Werbetafeln == null ? null : string.Join(",", m.Werbetafeln), m.Tags == null ? null : string.Join(",", m.Tags),
            S.SizeW, S.SizeD, S.SizeH, S.SizeU);
    }
    /// <summary>Ungespeicherte Änderungen: Bausteine (Dirty) oder Metadaten/Größe seit dem letzten Laden, Speichern oder Neu.</summary>
    public bool HasUnsaved() => S.Dirty || MetaSnapshot() != _savedMeta;
    void ShowPlan(PoiPlanInfo pi) => _planText.Text = pi == null ? "Kein Plan verknüpft. Plan wählen oder „Aus Plan“." : PoiEditorState.PlanText(pi);

    void NewFromSelectedPlan()
    {
        var plans = PoiEditorState.Plans();
        int i = _plan.Selected - 1;
        if (i < 0 || i >= plans.Count) { Status("Erst rechts einen Plan wählen"); return; }
        S.NewFromPlan(plans[i]);
        AfterLoad();
        Status($"Neu aus Plan {plans[i].Datei}: {S.SizeW} × {S.SizeD}{(plans[i].LotBreite > PoiPrefab.MaxWidth ? " (Lot auf 192 gekürzt)" : "")}");
    }

    void AfterLoad() { _builtVersion = -1; SyncMetaToUi(); _view.SetView("Reset", S.SizeW, S.SizeD, S.SizeH); }

    void Open(string path)
    {
        try { S.LoadFile(path); AfterLoad(); Status($"Geöffnet: {path} ({S.Cells.Count} Blöcke){(S.LoadErrors.Count > 0 ? $", {S.LoadErrors.Count} Lesefehler" : "")}"); }
        catch (Exception e) { Status("Öffnen fehlgeschlagen: " + e.Message); }
    }
    void Save() { if (string.IsNullOrEmpty(S.Datei)) _saveDlg.PopupCentered(new Vector2I(900, 600)); else SaveAs(S.Datei); }
    void SaveAs(string path)
    {
        if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) path += ".lspoi.json";
        try { S.SaveFile(path); _savedMeta = MetaSnapshot(); if (_leaveAfterSave) { LeaveNow(); return; } var r = S.Check().Report; Status($"Gespeichert: {path} – {(r.Ok ? "OK" : r.Fehler.Count + " Fehler")}, {r.Warnungen.Count} Warnungen"); }
        catch (Exception e) { _leaveAfterSave = false; Status("Speichern fehlgeschlagen: " + e.Message); }
    }

    // ------------------------------------------------------------ Zurück ins Hauptmenü / Beenden
    void RequestLeave()
    {
        if (_leaveDlg.Visible || _openDlg.Visible || _saveDlg.Visible) return;
        if (HasUnsaved())
        {
            _leaveDlg.DialogText = $"Das POI „{S.Meta.Name}“ hat ungespeicherte Änderungen.\n" + "Vor der Rückkehr ins Hauptmenü speichern?";
            _leaveDlg.PopupCentered();
            return;
        }
        LeaveNow();
    }

    void LeaveNow()
    {
        _leaveAfterSave = false;
        System.Environment.SetEnvironmentVariable("LS_POI_EDITOR_DATEI", null);
        Input.MouseMode = Input.MouseModeEnum.Visible;
        GetTree().Paused = false;
        if (Array.IndexOf(OS.GetCmdlineUserArgs(), "--poi-editor") >= 0) ZurueckZumHauptmenue = true;   // Start per Aufruf: Hauptmenü nicht wieder in den Editor springen lassen
        GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, HauptmenueSzene());
    }

    void Status(string s) { if (_status != null) _status.Text = s; if (_smoke) GD.Print("POI-Editor: " + s); }

    void RefreshCheck(bool verbose = false)
    {
        var c = S.Check(); var r = c.Report;
        _badge.Text = !r.Ok ? $"✖ {r.Fehler.Count} Fehler" : r.Warnungen.Count > 0 ? $"⚠ {r.Warnungen.Count} Warnungen" : "✔ OK";
        _badge.AddThemeColorOverride("font_color", !r.Ok ? new Color("ff7d5e") : r.Warnungen.Count > 0 ? new Color("e07a2e") : new Color("74d37c"));
        _stats.Text = $"Blöcke {S.Cells.Count}, Boden {c.EffectiveGround.Count}{(S.Ground.Count == 0 ? " (unterste Ebene)" : "")}, Türen {S.Leaves.Count}, Kisten {S.ExtraCrates.Count}, Schläfer {S.Sleepers.Count}, Deko {S.Deko.Count}, Requisiten {S.Props.Count}\n" +
            $"Größe {S.SizeW} × {S.SizeD}, Höhe {S.SizeH}, unter {S.SizeU} (Grenze {PoiPrefab.MaxWidth} × {PoiPrefab.MaxDepth} × {PoiPrefab.MaxHeight}, {PoiPrefab.MaxBelow} unter)\nOhne Halt: {c.Unsupported.Count}";
        _errors.Clear();
        foreach (var e in r.Fehler) _errors.AddItem("✖ " + e);
        foreach (var w in r.Warnungen) _errors.AddItem("⚠ " + w);
        foreach (var u in c.Unsupported.OrderBy(k => k.y).ThenBy(k => k.z).ThenBy(k => k.x).Take(200)) _errors.AddItem($"ohne Halt: {u.x},{u.y},{u.z}");
        if (verbose) Status($"Prüfung: {r}");
    }

    // ------------------------------------------------------------ Bild
    public override void _Process(double delta)
    {
        float dt = (float)delta;
        bool typing = GetViewport().GuiGetFocusOwner() is LineEdit or SpinBox;
        if (!typing && !_smoke)
        {
            var mv = Vector3.Zero;
            if (Input.IsKeyPressed(Key.W)) mv.Z -= 1; if (Input.IsKeyPressed(Key.S) && !Input.IsKeyPressed(Key.Ctrl)) mv.Z += 1;
            if (Input.IsKeyPressed(Key.A)) mv.X -= 1; if (Input.IsKeyPressed(Key.D)) mv.X += 1;
            if (Input.IsKeyPressed(Key.E)) mv.Y += 1; if (Input.IsKeyPressed(Key.Q)) mv.Y -= 1;
            if (mv != Vector3.Zero) _view.Fly(mv.Normalized(), dt, Input.IsKeyPressed(Key.Shift));
        }
        if (_builtVersion != S.Version + (int)_preview * 1000003)
        {
            _builtVersion = S.Version + (int)_preview * 1000003;
            var plan = _preview == PoiState.Intakt ? S.Plan : S.PreviewState(_preview);
            var check = _preview == PoiState.Intakt ? S.Check() : null;
            _view.Rebuild(plan, check, Math.Max(S.SizeW, 1), Math.Max(S.SizeD, 1), Math.Max(S.SizeH, 1), S.SizeU);
            RefreshCheck();
        }
        UpdateTarget(GetViewport().GetMousePosition());
        _rotLabel.Text = S.RotText();
        if (_smoke && ++_frames == 3)
        {
            var r = S.Check().Report;
            GD.Print($"POI-Editor SMOKE OK: Szene {GetTree().CurrentScene?.Name}, {S.Cells.Count} Blöcke, {_view.BlockMeshes} Blocknetze, {_shapes.ItemCount} Formen, {PoiEditorState.Plans().Count} Pläne, {_lootTables.Count} Beutetabellen, {_dekoSets.Count} Deko-Sets, Prüfung {(r.Ok ? "OK" : r.Fehler.Count + " Fehler")}, ohne Halt {S.Check().Unsupported.Count}");
            GetTree().Quit(0);
        }
    }

    void UpdateTarget(Vector2 mouse)
    {
        if (_view.Cam == null) return;
        var o = _view.Cam.ProjectRayOrigin(mouse); var d = _view.Cam.ProjectRayNormal(mouse);
        var cells = _preview == PoiState.Intakt ? S.Cells : null;
        int workY = _view.Slice == PoiSliceMode.Alle ? 0 : _view.SliceY;
        bool ok = PoiEditorState.Raycast(o, d, c => cells != null && cells.ContainsKey(c) && _view.Visible3(c), workY, out var hit, out var place, out bool hitCell);
        _target = ok && hitCell ? hit : null;
        var ph = ok ? (S.Mode == PoiEditMode.Boden ? (hitCell ? hit : ((int, int, int)?)null) : place) : null;
        if (ph != _placeAt || S.Version != _ghostVersion)
        {
            _placeAt = ph; _ghostVersion = S.Version;
            _view.SetGhost(_preview == PoiState.Intakt ? _placeAt : null, S.Mode == PoiEditMode.Block ? Blocks.Find(S.ShapeKey) : -1, S.Rot);
        }
    }
    int _ghostVersion = -1;

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton mb)
        {
            if (mb.ButtonIndex == MouseButton.Right)
            {
                if (mb.Pressed) { _rmbDown = true; _rmbDragged = false; _rmbStart = mb.Position; }
                else { _rmbDown = false; if (!_rmbDragged) EraseAtTarget(); }
                return;
            }
            if (!mb.Pressed) return;
            if (mb.ButtonIndex == MouseButton.Left && _placeAt is { } p && Editable()) { if (S.Place(p)) Status($"{S.Mode} gesetzt bei {p.x},{p.y},{p.z}"); }
            else if (mb.ButtonIndex == MouseButton.Middle && _target is { } t) { if (S.PickCell(t)) { SyncSelection(); Status($"Pipette: {S.ShapeKey}, {S.Mat}, {S.Part}, rot {S.Rot}"); } }
            else if (mb.ButtonIndex == MouseButton.WheelUp) { if (mb.CtrlPressed) StepSlice(1); else _view.MoveSpeed = Math.Min(80, _view.MoveSpeed * 1.2f); }
            else if (mb.ButtonIndex == MouseButton.WheelDown) { if (mb.CtrlPressed) StepSlice(-1); else _view.MoveSpeed = Math.Max(1, _view.MoveSpeed / 1.2f); }
        }
        else if (e is InputEventMouseMotion mm && _rmbDown)
        {
            if (mm.Position.DistanceTo(_rmbStart) > 4) _rmbDragged = true;
            if (_rmbDragged) _view.Look(mm.Relative);
        }
        else if (e is InputEventKey k && k.Pressed && !k.Echo)
        {
            if (k.Keycode == Key.Escape && !k.CtrlPressed) { RequestLeave(); return; }
            if (k.CtrlPressed)
            {
                if (k.Keycode == Key.Z) S.Undo(); else if (k.Keycode == Key.Y) S.Redo();
                else if (k.Keycode == Key.S) Save(); else if (k.Keycode == Key.O) _openDlg.PopupCentered(new Vector2I(900, 600));
                return;
            }
            switch (k.Keycode)
            {
                case Key.R: S.RotateYaw(); break;
                case Key.H: S.TiltTop(); break;
                case Key.N: S.ToggleMirror(); break;
                case Key.X: case Key.Delete: EraseAtTarget(); break;
                case Key.Pageup: StepSlice(1); break;
                case Key.Pagedown: StepSlice(-1); break;
            }
        }
    }

    bool Editable() { if (_preview != PoiState.Intakt) { Status("Zustand-Vorschau: zum Bearbeiten auf Intakt stellen"); return false; } return true; }
    void EraseAtTarget()
    {
        if (!Editable()) return;
        var c = S.Mode == PoiEditMode.Block || S.Mode == PoiEditMode.Boden ? _target : _placeAt ?? _target;
        if (c is { } t && S.Erase(t)) Status($"Entfernt bei {t.x},{t.y},{t.z}");
    }
    void StepSlice(int d)
    {
        if (_view.Slice == PoiSliceMode.Alle) { _view.Slice = PoiSliceMode.BisY; _sliceMode.Selected = 1; }
        _sliceY.Value = Math.Clamp(_view.SliceY + d, -PoiPrefab.MaxBelow, PoiPrefab.MaxHeight - 1);
    }
    void SyncSelection()
    {
        _mat.Selected = (int)S.Mat; _part.Selected = (int)S.Part;
        SetMode(PoiEditMode.Block);
        for (int i = 0; i < _shapes.ItemCount; i++) if ((string)_shapes.GetItemMetadata(i) == S.ShapeKey) { _shapes.Select(i); _shapes.EnsureCurrentIsVisible(); break; }
    }
}
