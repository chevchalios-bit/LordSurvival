using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using LordSurvival.Core;
using LordSurvival.World;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.Tools.PoiEditor;

/// <summary>Setzmodus des POI-Editors.</summary>
public enum PoiEditMode { Block, Boden, Tuer, Kiste, Schlaefer, Deko }

/// <summary>Eintrag aus docs/poi_plaene (Index über PoiKatalog.Plaene plus Kopfzeilen des Plans).</summary>
public sealed class PoiPlanInfo
{
    public string Datei, Pfad, Titel, Kind;
    public List<string> Werbetafeln = new();
    public int LotBreite, LotTiefe;
    public bool? Einmalig;
}

/// <summary>
/// POI-Editor Stufe 3 (Lord 13.12.2026): reines Modell ohne Oberfläche, damit es headless testbar ist. Hält einen <see cref="Plan"/> in örtlichen Koordinaten
/// (x/z ab 0, Haustür +z, y = 0 Fußboden; identisch mit den Prefab-Koordinaten), die Auswahl (Form, Stoff, Teil, Lage, Modus, Beutetabelle, Deko, Schläfer),
/// Rückgängig/Wiederholen (Schnappschüsse, bis 50 Schritte), die Live-Prüfung (PoiPrefabValidator + Zellen ohne Halt über PoiBlocks.Settle) und die Planverknüpfung.
/// </summary>
public sealed class PoiEditorState
{
    public const int UndoMax = 50;
    public static readonly string[] SchlaeferArten = { "", "polizist", "feuerwehr", "arzt", "soldat", "bauer", "arbeiter", "camper" };

    public Plan Plan { get; private set; } = NewPlan();
    public Dictionary<(int x, int y, int z), Cell> Cells => Plan.Cells;
    public HashSet<(int x, int y, int z)> Ground => Plan.Ground;
    public List<(Vector2 pos, Vector2 outDir, float y, bool open)> Leaves => Plan.Leaves;
    public List<(Vector3 pos, string table)> ExtraCrates => Plan.ExtraCrates;
    public List<(Vector3 pos, string art)> Sleepers => Plan.Sleepers;
    public List<(Vector3 pos, Vector2 outDir, string set)> Deko => Plan.Deko;
    public List<(Vector3 c, Vector3 s, string name, Mat m)> Props => Plan.Props;
    public List<(int x, int z, BShape s, int rot, BMat m)> Rubble => Plan.Rubble;

    /// <summary>Metadaten (bleiben beim Speichern erhalten).</summary>
    public PoiPrefab Meta { get; private set; } = new();
    /// <summary>Wunschgröße (wächst beim Speichern mit dem Inhalt); Grundfläche (Tür/Drehung im Spiel).</summary>
    public int SizeW = 12, SizeD = 12, SizeH = 8, SizeU = 1;
    public int FootX0, FootZ0, FootX1 = 11, FootZ1 = 11;

    // Auswahl
    public string ShapeKey = "block";
    public BMat Mat = BMat.Holz;
    public Part Part = Part.Wand;
    public int Rot;
    public PoiEditMode Mode = PoiEditMode.Block;
    public string LootTable = "haus";
    public string DekoSet = "busch";
    public string SleeperArt = "";
    public string Datei;
    public bool Dirty;
    public int Version { get; private set; }

    static Plan NewPlan() => new Plan { X0 = 0, Z0 = 0, X1 = 11, Z1 = 11, Yg = 0 };

    // ------------------------------------------------------------ Rückgängig
    readonly List<Plan> _undo = new(), _redo = new();
    public int UndoCount => _undo.Count;
    public int RedoCount => _redo.Count;
    void Push()
    {
        _undo.Add(Copy(Plan));
        if (_undo.Count > UndoMax) _undo.RemoveAt(0);
        _redo.Clear();
    }
    void Changed() { Dirty = true; Version++; _check = null; }
    public bool Undo()
    {
        if (_undo.Count == 0) return false;
        _redo.Add(Plan); Plan = _undo[^1]; _undo.RemoveAt(_undo.Count - 1); Changed(); return true;
    }
    public bool Redo()
    {
        if (_redo.Count == 0) return false;
        _undo.Add(Plan); Plan = _redo[^1]; _redo.RemoveAt(_redo.Count - 1); Changed(); return true;
    }

    /// <summary>Tiefe Kopie aller Plan-Daten, die das Prefab trägt.</summary>
    public static Plan Copy(Plan s)
    {
        var p = new Plan { X0 = s.X0, Z0 = s.Z0, X1 = s.X1, Z1 = s.Z1, Yg = s.Yg, Door = s.Door, OwnState = s.OwnState, State = s.State, RidgeAcross = s.RidgeAcross, PorchFull = s.PorchFull, Flat = s.Flat };
        foreach (var kv in s.Cells) p.Cells[kv.Key] = kv.Value;
        p.Extra.AddRange(s.Extra); foreach (var g in s.Ground) p.Ground.Add(g);
        p.Rubble.AddRange(s.Rubble); p.Props.AddRange(s.Props); p.Litter.AddRange(s.Litter); p.Fassaden.AddRange(s.Fassaden);
        p.Leaves.AddRange(s.Leaves); p.ExtraCrates.AddRange(s.ExtraCrates); p.Sleepers.AddRange(s.Sleepers); p.Deko.AddRange(s.Deko);
        return p;
    }

    // ------------------------------------------------------------ Neu / Laden / Speichern
    public void NewEmpty(int w, int d, string name = null, string planDatei = null)
    {
        w = Math.Clamp(w, 1, PoiPrefab.MaxWidth); d = Math.Clamp(d, 1, PoiPrefab.MaxDepth);
        Plan = new Plan { X0 = 0, Z0 = 0, X1 = w - 1, Z1 = d - 1, Yg = 0 };
        Meta = new PoiPrefab { Name = name ?? "Neues POI", PlanDatei = planDatei };
        SizeW = w; SizeD = d; SizeH = 8; SizeU = 1; FootX0 = 0; FootZ0 = 0; FootX1 = w - 1; FootZ1 = d - 1;
        _undo.Clear(); _redo.Clear(); Datei = null; Changed(); Dirty = false;
    }

    public void LoadFromPrefab(PoiPrefab pf, string datei = null)
    {
        var g = pf.Grundflaeche ?? new PoiPrefab.FootprintInfo { X0 = 0, Z0 = 0, X1 = Math.Max(0, (pf.Groesse?.Breite ?? 1) - 1), Z1 = Math.Max(0, (pf.Groesse?.Tiefe ?? 1) - 1) };
        var err = new List<string>();
        var p = pf.TryToPlan(err, g.X0, 0, g.Z0, 2);   // örtlich = Prefab-Koordinaten
        p.State = PoiState.Intakt;
        Plan = p;
        Meta = pf;
        SizeW = Math.Max(1, pf.Groesse?.Breite ?? 1); SizeD = Math.Max(1, pf.Groesse?.Tiefe ?? 1); SizeH = Math.Max(1, pf.Groesse?.Hoehe ?? 1); SizeU = Math.Max(0, pf.Groesse?.Unter ?? 0);
        FootX0 = g.X0; FootZ0 = g.Z0; FootX1 = g.X1; FootZ1 = g.Z1;
        _undo.Clear(); _redo.Clear(); Datei = datei; Changed(); Dirty = false;
        LoadErrors = err;
    }
    public List<string> LoadErrors = new();

    public void LoadFile(string path) => LoadFromPrefab(PoiPrefab.LoadFromFile(path), path);
    public void SaveFile(string path) { ToPrefab().SaveToFile(path); Datei = path; Dirty = false; }

    /// <summary>Prefab aus dem Arbeitsstand; Metadaten (Name, Art, Plan, Werbetafeln, Tags, Zustände …) bleiben erhalten.</summary>
    public PoiPrefab ToPrefab()
    {
        var p = Copy(Plan);
        // feste Reihenfolge (y, z, x): Palette und Zeichen hängen nicht von der Bearbeitungsreihenfolge ab → stabiles JSON
        var sorted = p.Cells.OrderBy(kv => kv.Key.y).ThenBy(kv => kv.Key.z).ThenBy(kv => kv.Key.x).ToList();
        p.Cells.Clear(); foreach (var kv in sorted) p.Cells[kv.Key] = kv.Value;
        p.State = Enum.TryParse<PoiState>(Meta.Zustand ?? "Intakt", true, out var zs) ? zs : PoiState.Intakt;
        // Rahmen = ganze Wunschfläche ab 0 → örtliche Koordinaten bleiben unverändert (FromPlan verschiebt nicht)
        p.X0 = 0; p.Z0 = 0; p.X1 = Math.Max(SizeW, FootX1 + 1) - 1; p.Z1 = Math.Max(SizeD, FootZ1 + 1) - 1;
        var pf = PoiPrefab.FromPlan(p, 2, Meta.Name, Meta.Art);
        pf.Autor = Meta.Autor; pf.Beschreibung = Meta.Beschreibung; pf.PlanDatei = Meta.PlanDatei; pf.Einmalig = Meta.Einmalig;
        pf.Werbetafeln = Meta.Werbetafeln is { Count: > 0 } wt ? wt.ToList() : null;
        pf.Tags = Meta.Tags is { Count: > 0 } tg ? tg.ToList() : null;
        pf.Zustaende = Meta.Zustaende; pf.Zustand = Meta.Zustand ?? "Intakt";
        pf.Groesse.Hoehe = Math.Max(pf.Groesse.Hoehe, SizeH); pf.Groesse.Unter = Math.Max(pf.Groesse.Unter, SizeU);
        if (FootX0 >= 0 && FootZ0 >= 0 && FootX1 >= FootX0 && FootZ1 >= FootZ0 && FootX1 < pf.Groesse.Breite && FootZ1 < pf.Groesse.Tiefe)
            pf.Grundflaeche = new PoiPrefab.FootprintInfo { X0 = FootX0, Z0 = FootZ0, X1 = FootX1, Z1 = FootZ1 };
        if (Plan.Ground.Count == 0) pf.Boden = null;   // ohne Anker: unterste Ebene trägt (wie im Format beschrieben)
        return pf;
    }

    /// <summary>Vorhandenes Generator-POI (BuildingKind) als Startpunkt: erstes intaktes Gebäude dieser Art in der Welt seed (ls-gen-3.1), örtlich gedreht.</summary>
    public bool ExportFromGamePoi(BuildingKind kind, string seed = "LORD-16")
    {
        var w = new WorldGen(new WorldConfig { Seed = seed, Generator = "ls-gen-3.1" });
        if (!PoiBlocks.Handles(w, kind)) return false;
        foreach (var s in w.Settlements)
            for (int bi = 0; bi < s.Buildings.Count; bi++)
            {
                var b = s.Buildings[bi];
                if (b.Kind != kind || b.State != PoiState.Intakt) continue;
                if (w.Bunkers.Any(x => x.Settlement == w.Settlements.IndexOf(s) && x.Building == bi)) continue;
                if (kind == BuildingKind.House) Musterhaus.Prepare(b);
                var p = PoiBlocks.Design(w, b, null, new Rng(Rng.Mix(w.SeedHash, (ulong)(s.Id * 1000 + bi) + 0xB10C)));
                var pf = PoiPrefab.FromPlan(p, b.DoorSide, $"{kind} aus {seed}", kind.ToString());
                pf.Tags = new List<string> { "export:" + seed };
                LoadFromPrefab(pf);
                Dirty = true;
                return true;
            }
        return false;
    }

    // ------------------------------------------------------------ Zellen
    public static bool InLimits((int x, int y, int z) c) => c.x >= 0 && c.z >= 0 && c.x < PoiPrefab.MaxWidth && c.z < PoiPrefab.MaxDepth && c.y >= -PoiPrefab.MaxBelow && c.y < PoiPrefab.MaxHeight;
    public Cell CurrentCell() => new((BShape)Math.Max(0, Blocks.Find(ShapeKey)), Mat, Rot, Part);

    public bool SetCell((int x, int y, int z) c) => SetCell(c, CurrentCell());
    public bool SetCell((int x, int y, int z) c, Cell cell)
    {
        if (!InLimits(c)) return false;
        if (Cells.TryGetValue(c, out var old) && old.Shape == cell.Shape && old.Mat == cell.Mat && old.Rot == cell.Rot && old.Part == cell.Part) return false;
        Push(); Cells[c] = cell; Grow(c); Changed(); return true;
    }
    void Grow((int x, int y, int z) c)
    {
        SizeW = Math.Max(SizeW, c.x + 1); SizeD = Math.Max(SizeD, c.z + 1); SizeH = Math.Max(SizeH, c.y + 1); SizeU = Math.Max(SizeU, -c.y);
    }
    public bool RemoveCell((int x, int y, int z) c)
    {
        if (!Cells.ContainsKey(c)) return false;
        Push(); Cells.Remove(c); Ground.Remove(c); Changed(); return true;
    }
    public bool ToggleGround((int x, int y, int z) c)
    {
        if (!Cells.ContainsKey(c) && !Ground.Contains(c)) return false;
        Push(); if (!Ground.Remove(c)) Ground.Add(c); Changed(); return true;
    }
    /// <summary>Pipette: Form, Stoff, Teil und Lage der Zelle übernehmen.</summary>
    public bool PickCell((int x, int y, int z) c)
    {
        if (!Cells.TryGetValue(c, out var cell)) return false;
        ShapeKey = Blocks.Keys[(int)cell.Shape]; Mat = cell.Mat; Part = cell.Part; Rot = cell.Rot; Mode = PoiEditMode.Block; Version++;
        return true;
    }
    public void RotateYaw() { Rot = Blocks.NextYaw(Rot); Version++; }
    public void TiltTop() { Rot = Blocks.NextUp(Rot); Version++; }
    public void ToggleMirror() { Rot = Blocks.ToggleMirror(Rot); Version++; }
    public string RotText() => $"Drehung {(Rot & 3) * 90}°, Oberseite {new[] { "oben", "kopfüber", "+z", "−z", "−x", "+x" }[Math.Min(5, (Rot >> 2) & 7)]}{(Blocks.Mirrored(Rot) ? ", gespiegelt" : "")} (rot {Rot})";

    /// <summary>Richtung nach außen aus der Hochachsen-Drehung der Auswahl (0 = +z).</summary>
    public Vector2 YawDir() { var d = new Vector2(0, 1); for (int k = 0; k < (Rot & 3); k++) d = new Vector2(-d.Y, d.X); return d; }

    // ------------------------------------------------------------ Türen, Kisten, Schläfer, Deko
    public void AddDoor((int x, int y, int z) c, bool open = false) { Push(); Leaves.Add((new Vector2(c.x + 0.5f, c.z + 0.5f), YawDir(), c.y, open)); Grow(c); Changed(); }
    public void AddCrate((int x, int y, int z) c, string table = null) { Push(); ExtraCrates.Add((new Vector3(c.x + 0.5f, c.y, c.z + 0.5f), table ?? LootTable)); Grow(c); Changed(); }
    public void AddSleeper((int x, int y, int z) c, string art = null) { Push(); Sleepers.Add((new Vector3(c.x + 0.5f, c.y, c.z + 0.5f), art ?? SleeperArt)); Grow(c); Changed(); }
    public void AddDeko((int x, int y, int z) c, string set = null) { Push(); Deko.Add((new Vector3(c.x + 0.5f, c.y, c.z + 0.5f), YawDir(), set ?? DekoSet)); Grow(c); Changed(); }

    static int Nearest<T>(List<T> l, Func<T, Vector3> pos, Vector3 at, float r)
    {
        int best = -1; float bd = r * r;
        for (int i = 0; i < l.Count; i++) { float d = pos(l[i]).DistanceSquaredTo(at); if (d <= bd) { bd = d; best = i; } }
        return best;
    }
    static Vector3 At((int x, int y, int z) c) => new(c.x + 0.5f, c.y, c.z + 0.5f);
    bool RemoveNear<T>(List<T> l, Func<T, Vector3> pos, (int x, int y, int z) c, float r = 0.9f)
    {
        int i = Nearest(l, pos, At(c), r);
        if (i < 0) return false;
        Push(); l.RemoveAt(i); Changed(); return true;
    }
    public bool RemoveDoorNear((int x, int y, int z) c) => RemoveNear(Leaves, l => new Vector3(l.pos.X, l.y, l.pos.Y), c, 1.2f);
    public bool RemoveCrateNear((int x, int y, int z) c) => RemoveNear(ExtraCrates, k => k.pos, c);
    public bool RemoveSleeperNear((int x, int y, int z) c) => RemoveNear(Sleepers, k => k.pos, c);
    public bool RemoveDekoNear((int x, int y, int z) c) => RemoveNear(Deko, k => k.pos, c);

    /// <summary>Setzen nach Modus (Klick links).</summary>
    public bool Place((int x, int y, int z) c)
    {
        if (!InLimits(c)) return false;
        switch (Mode)
        {
            case PoiEditMode.Block: return SetCell(c);
            case PoiEditMode.Boden: return ToggleGround(c);
            case PoiEditMode.Tuer: AddDoor(c); return true;
            case PoiEditMode.Kiste: AddCrate(c); return true;
            case PoiEditMode.Schlaefer: AddSleeper(c); return true;
            case PoiEditMode.Deko: AddDeko(c); return true;
        }
        return false;
    }
    /// <summary>Entfernen nach Modus (Klick rechts, X, Entf).</summary>
    public bool Erase((int x, int y, int z) c) => Mode switch
    {
        PoiEditMode.Tuer => RemoveDoorNear(c),
        PoiEditMode.Kiste => RemoveCrateNear(c),
        PoiEditMode.Schlaefer => RemoveSleeperNear(c),
        PoiEditMode.Deko => RemoveDekoNear(c),
        PoiEditMode.Boden => Ground.Contains(c) && ToggleGround(c),
        _ => RemoveCell(c),
    };

    // ------------------------------------------------------------ Prüfung
    public sealed class CheckResult
    {
        public ValidationReport Report;
        public HashSet<(int x, int y, int z)> Unsupported = new();
        public HashSet<(int x, int y, int z)> EffectiveGround = new();
    }
    CheckResult _check;
    /// <summary>Live-Prüfung (zwischengespeichert bis zur nächsten Änderung).</summary>
    public CheckResult Check()
    {
        if (_check != null) return _check;
        var r = new CheckResult { Report = PoiPrefabValidator.Pruefen(ToPrefab()) };
        var p = Copy(Plan);
        if (p.Ground.Count == 0 && p.Cells.Count > 0)
        {
            int low = p.Cells.Keys.Min(k => k.y);
            foreach (var k in p.Cells.Keys) if (k.y == low) p.Ground.Add(k);
        }
        foreach (var g in p.Ground) r.EffectiveGround.Add(g);
        var before = p.Cells.Keys.ToList();
        PoiBlocks.Settle(p);
        foreach (var k in before) if (!p.Cells.ContainsKey(k)) r.Unsupported.Add(k);
        return _check = r;
    }

    /// <summary>Zustand ohne Änderung des Arbeitsstands (Vorschau Intakt/Zerstoert/Ruine): Kopie, ApplyState wie in der Vorschau, Statik.</summary>
    public Plan PreviewState(PoiState state, ulong seed = 0x9F1E5EEDUL)
    {
        var pf = ToPrefab();
        pf.Zustand = state.ToString();
        var err = new List<string>();
        var p = pf.TryToPlan(err, pf.Grundflaeche?.X0 ?? 0, 0, pf.Grundflaeche?.Z0 ?? 0, 2);
        p.State = state;
        if (p.Ground.Count == 0 && p.Cells.Count > 0) { int low = p.Cells.Keys.Min(k => k.y); foreach (var k in p.Cells.Keys) if (k.y == low) p.Ground.Add(k); }
        var fp = new Rect2(p.X0, p.Z0, p.X1 - p.X0 + 1, p.Z1 - p.Z0 + 1);
        var b = new Building { Kind = BuildingKind.House, Center = fp.GetCenter(), Size = fp.Size, BaseY = -0.1f, DoorSide = 2, State = state, Lot = fp, Enterable = false };
        if (state != PoiState.Intakt && !p.OwnState) PoiBlocks.ApplyState(b, p, new Rng(seed));
        PoiBlocks.Settle(p);
        return p;
    }

    // ------------------------------------------------------------ Pläne
    static List<PoiPlanInfo> _plans;
    public static List<PoiPlanInfo> Plans(string ordner = null, bool reload = false)
    {
        if (_plans != null && !reload && ordner == null) return _plans;
        var res = new List<PoiPlanInfo>();
        ordner ??= PoiKatalog.PlanOrdner();
        foreach (var n in PoiKatalog.Plaene(ordner))
        {
            var o = n.AsObject();
            var pi = new PoiPlanInfo { Datei = (string)o["datei"], Pfad = (string)o["pfad"], Titel = (string)o["titel"] };
            foreach (var t in o["werbetafeln"]!.AsArray()) pi.Werbetafeln.Add((string)t);
            try
            {
                string text = File.ReadAllText(Path.Combine(ordner, pi.Datei));
                var lot = Regex.Match(text, @"Lot[^\n]{0,40}?(\d+)\s*[×x]\s*(\d+)");
                if (lot.Success) { pi.LotBreite = int.Parse(lot.Groups[1].Value); pi.LotTiefe = int.Parse(lot.Groups[2].Value); }
                var k = Regex.Match(text, @"BuildingKind:\*\*\s*`?(\w+)");
                if (k.Success) pi.Kind = k.Groups[1].Value;
                var h = Regex.Match(text, @"Häufigkeit:\*\*\s*(\w+)");
                if (h.Success) pi.Einmalig = h.Groups[1].Value.StartsWith("Einmalig", StringComparison.OrdinalIgnoreCase) ? true : h.Groups[1].Value.StartsWith("Wiederholbar", StringComparison.OrdinalIgnoreCase) ? false : null;
            }
            catch (IOException) { }
            res.Add(pi);
        }
        if (ordner == PoiKatalog.PlanOrdner()) _plans = res;
        return res;
    }
    public static string PlanText(PoiPlanInfo pi)
    {
        try { return File.ReadAllText(Path.Combine(PoiKatalog.Projektwurzel(), pi.Pfad.Replace('/', Path.DirectorySeparatorChar))); }
        catch (IOException e) { return "Plan nicht lesbar: " + e.Message; }
    }

    /// <summary>Neues leeres Prefab aus einem Plan: Größe aus dem Lot (auf die Grenzen gekürzt), Name, Art, einmalig, Werbetafeln.</summary>
    public void NewFromPlan(PoiPlanInfo pi)
    {
        int w = pi.LotBreite > 0 ? pi.LotBreite : 16, d = pi.LotTiefe > 0 ? pi.LotTiefe : 16;
        NewEmpty(Math.Min(w, PoiPrefab.MaxWidth), Math.Min(d, PoiPrefab.MaxDepth), pi.Titel ?? pi.Datei, pi.Pfad);
        Meta.Art = string.IsNullOrEmpty(pi.Kind) ? null : pi.Kind;
        Meta.Einmalig = pi.Einmalig;
        Meta.Werbetafeln = pi.Werbetafeln.Count > 0 ? pi.Werbetafeln.ToList() : null;
    }

    // ------------------------------------------------------------ Strahl (Zielzelle)
    /// <summary>Zellraster-Strahl (DDA) gegen sichtbare Zellen; liefert getroffene Zelle und die leere Nachbarzelle davor (Geisterzelle).
    /// Ohne Treffer: Schnitt mit der Arbeitsebene y = workY.</summary>
    public static bool Raycast(Vector3 o, Vector3 dir, Func<(int x, int y, int z), bool> solid, int workY, out (int x, int y, int z) hit, out (int x, int y, int z) place, out bool hitCell, float maxDist = 400f)
    {
        hit = default; place = default; hitCell = false;
        dir = dir.Normalized();
        int x = (int)MathF.Floor(o.X), y = (int)MathF.Floor(o.Y), z = (int)MathF.Floor(o.Z);
        int sx = Math.Sign(dir.X), sy = Math.Sign(dir.Y), sz = Math.Sign(dir.Z);
        float Next(float p, int c, int s, float d) => d == 0 ? float.MaxValue : ((s > 0 ? c + 1 - p : p - c) / MathF.Abs(d));
        float tx = Next(o.X, x, sx, dir.X), ty = Next(o.Y, y, sy, dir.Y), tz = Next(o.Z, z, sz, dir.Z);
        float dx = dir.X == 0 ? float.MaxValue : 1f / MathF.Abs(dir.X), dy = dir.Y == 0 ? float.MaxValue : 1f / MathF.Abs(dir.Y), dz = dir.Z == 0 ? float.MaxValue : 1f / MathF.Abs(dir.Z);
        var prev = (x, y, z); float t = 0;
        for (int i = 0; i < 2000 && t < maxDist; i++)
        {
            if (solid((x, y, z))) { hit = (x, y, z); place = prev; hitCell = true; return true; }
            prev = (x, y, z);
            if (tx < ty && tx < tz) { x += sx; t = tx; tx += dx; }
            else if (ty < tz) { y += sy; t = ty; ty += dy; }
            else { z += sz; t = tz; tz += dz; }
        }
        // Arbeitsebene (Oberkante der Zellen unter workY)
        if (MathF.Abs(dir.Y) > 1e-4f)
        {
            float tt = (workY - o.Y) / dir.Y;
            if (tt > 0 && tt < maxDist)
            {
                var pt = o + dir * tt;
                place = ((int)MathF.Floor(pt.X), workY, (int)MathF.Floor(pt.Z)); hit = place;
                return true;
            }
        }
        return false;
    }
}
