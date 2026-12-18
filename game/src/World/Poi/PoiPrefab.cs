using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// POI-Prefab (Stufe 1 des POI-Editors, Lord 13.12.): ein POI als Textdatei, damit Bots und der kommende POI-Editor Gebäude bauen können,
/// ohne C# zu schreiben. Das JSON-Format "ls-poi" (Version 1) bildet <see cref="PoiBlocks.Plan"/> eins zu eins ab:
///  - örtliche Koordinaten: x/z von 0 an der Ecke des Prefab-Rechtecks, die Haustür liegt an der +z-Seite (wie Entwürfe und PlanDrehung), y = 0 ist die Fußbodenhöhe
///    (Plan.Yg); das Fundament liegt bei y &lt; 0 (bis <see cref="MaxBelow"/> unter y = 0);
///  - Blöcke über eine Palette mit festen Katalogschlüsseln (Blocks.Find, z. B. "q_r8_r8_m2"), nie über Ganzzahl-Ids (die ändern sich mit der Listenlage);
///    Lage (rot 0..63 wie Cell.Rot), Baustoff (BMat) und Bauteilgruppe (Part) gehören zur Palette;
///  - Zellen kompakt als Ebenen (je Höhe ein Raster aus Zeichen der Palette) und/oder einzeln ("x,y,z,Palettenindex"); Zusatzteile (Plan.Extra) einzeln;
///  - Boden, Schutt, Türblätter, Kisten, Schläfer, Requisiten, Kleinkram, Deko und Fassaden wie im Plan.
/// Größe: höchstens <see cref="MaxWidth"/> × <see cref="MaxDepth"/> × <see cref="MaxHeight"/> Zellen (aus der Messung aller 7-Days-to-Die-V2.6-POIs, docs/POI_PREFAB_FORMAT.md).
/// <see cref="FromPlan"/> und <see cref="TryToPlan"/> sind Gegenstücke; ls-gen-3.0 bleibt unberührt (reine Zusatzdatei, nichts hier läuft im Generator).
/// </summary>
public sealed class PoiPrefab
{
    public const string FormatName = "ls-poi";
    public const int FormatVersion = 1;

    /// <summary>Größtes Prefab (Zellen). Größtes POI in 7 Days to Die V2.6: Stadtblock desert_town_blk_01 150 × 161 (X × Z), höchstes skyscraper_01 mit 108 Zellen,
    /// größte Einzelgebäude 100 × 100 (factory_01/02, hospital_01 …); auf saubere, großzügige Werte aufgerundet.</summary>
    public const int MaxWidth = 192, MaxDepth = 192, MaxHeight = 128;
    /// <summary>Tiefe unter y = 0 (Fundament, Keller).</summary>
    public const int MaxBelow = 32;

    // ---------------------------------------------------------------- Dateiaufbau (JSON)

    public sealed class SizeInfo
    {
        [JsonPropertyName("breite")] public int Breite { get; set; }
        [JsonPropertyName("tiefe")] public int Tiefe { get; set; }
        /// <summary>Zellen über y = 0 (höchste belegte Ebene + 1).</summary>
        [JsonPropertyName("hoehe")] public int Hoehe { get; set; }
        /// <summary>Zellen unter y = 0 (Fundament, Keller), 0 ohne.</summary>
        [JsonPropertyName("unter")] public int Unter { get; set; }
    }
    /// <summary>Grundfläche des Plans (Plan.X0..Z1, einschließlich) in Prefab-Koordinaten; fehlt sie, gilt das ganze Rechteck.</summary>
    public sealed class FootprintInfo
    {
        [JsonPropertyName("x0")] public int X0 { get; set; }
        [JsonPropertyName("z0")] public int Z0 { get; set; }
        [JsonPropertyName("x1")] public int X1 { get; set; }
        [JsonPropertyName("z1")] public int Z1 { get; set; }
    }
    public sealed class FlagInfo
    {
        [JsonPropertyName("tuer")] public bool Tuer { get; set; } = true;
        [JsonPropertyName("eigener_zustand")] public bool EigenerZustand { get; set; }
        [JsonPropertyName("first_quer")] public bool FirstQuer { get; set; }
        [JsonPropertyName("veranda_ganz")] public bool VerandaGanz { get; set; }
        [JsonPropertyName("flachdach")] public bool Flachdach { get; set; }
    }
    public sealed class PaletteEntry
    {
        /// <summary>Ein Zeichen (nicht "." und kein Leerzeichen) für die Ebenen-Raster; ohne Zeichen nur über den Index in "zellen"/"extra" nutzbar.</summary>
        [JsonPropertyName("z")] public string Z { get; set; }
        [JsonPropertyName("form")] public string Form { get; set; }
        [JsonPropertyName("stoff")] public string Stoff { get; set; } = "Holz";
        [JsonPropertyName("rot")] public int Rot { get; set; }
        [JsonPropertyName("teil")] public string Teil { get; set; } = "Wand";
    }
    public sealed class Layer
    {
        [JsonPropertyName("y")] public int Y { get; set; }
        /// <summary>Je z (0 an der Rückseite, tiefste Zeile = +z, Türseite) eine Zeile aus Breite Zeichen; "." = leer.</summary>
        [JsonPropertyName("zeilen")] public List<string> Zeilen { get; set; } = new();
    }
    public sealed class RubbleEntry
    {
        [JsonPropertyName("x")] public int X { get; set; }
        [JsonPropertyName("z")] public int Z { get; set; }
        [JsonPropertyName("form")] public string Form { get; set; }
        [JsonPropertyName("stoff")] public string Stoff { get; set; }
        [JsonPropertyName("rot")] public int Rot { get; set; }
    }
    public sealed class LeafEntry
    {
        [JsonPropertyName("x")] public float X { get; set; }
        [JsonPropertyName("z")] public float Z { get; set; }
        [JsonPropertyName("nx")] public float Nx { get; set; }
        [JsonPropertyName("nz")] public float Nz { get; set; }
        [JsonPropertyName("y")] public float Y { get; set; }
        [JsonPropertyName("offen")] public bool Offen { get; set; }
    }
    public sealed class CrateEntry
    {
        [JsonPropertyName("x")] public float X { get; set; }
        [JsonPropertyName("y")] public float Y { get; set; }
        [JsonPropertyName("z")] public float Z { get; set; }
        [JsonPropertyName("tabelle")] public string Tabelle { get; set; }
    }
    public sealed class SleeperEntry
    {
        [JsonPropertyName("x")] public float X { get; set; }
        [JsonPropertyName("y")] public float Y { get; set; }
        [JsonPropertyName("z")] public float Z { get; set; }
        [JsonPropertyName("art")] public string Art { get; set; }
    }
    /// <summary>Requisit oder Kleinkram: Quader aus Teilen (Mitte, Größe, Name, Baustoff der Mat-Liste).</summary>
    public sealed class BodyEntry
    {
        [JsonPropertyName("x")] public float X { get; set; }
        [JsonPropertyName("y")] public float Y { get; set; }
        [JsonPropertyName("z")] public float Z { get; set; }
        [JsonPropertyName("sx")] public float Sx { get; set; }
        [JsonPropertyName("sy")] public float Sy { get; set; }
        [JsonPropertyName("sz")] public float Sz { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("stoff")] public string Stoff { get; set; } = "Plaster";
    }
    public sealed class DecoEntry
    {
        [JsonPropertyName("x")] public float X { get; set; }
        [JsonPropertyName("y")] public float Y { get; set; }
        [JsonPropertyName("z")] public float Z { get; set; }
        [JsonPropertyName("nx")] public float Nx { get; set; }
        [JsonPropertyName("nz")] public float Nz { get; set; }
        [JsonPropertyName("set")] public string Set { get; set; }
    }
    public sealed class FacadeEntry
    {
        /// <summary>0 −z, 1 +x, 2 +z (Tür), 3 −x in örtlichen Achsen.</summary>
        [JsonPropertyName("seite")] public int Seite { get; set; }
        [JsonPropertyName("stoff")] public string Stoff { get; set; }
        [JsonPropertyName("achse")] public float Achse { get; set; }
        [JsonPropertyName("versatz")] public float Versatz { get; set; }
        [JsonPropertyName("bruestung")] public float Bruestung { get; set; }
        [JsonPropertyName("sturz")] public float Sturz { get; set; }
        [JsonPropertyName("geschosshoehe")] public float Geschosshoehe { get; set; }
        [JsonPropertyName("geschosse")] public int Geschosse { get; set; }
    }

    [JsonPropertyName("format")] public string Format { get; set; } = FormatName;
    [JsonPropertyName("version")] public int Version { get; set; } = FormatVersion;
    [JsonPropertyName("name")] public string Name { get; set; }
    [JsonPropertyName("autor")] public string Autor { get; set; }
    /// <summary>Gebäudeart (BuildingKind-Name, z. B. House) oder frei; nur Hinweis.</summary>
    [JsonPropertyName("art")] public string Art { get; set; }
    [JsonPropertyName("beschreibung")] public string Beschreibung { get; set; }
    /// <summary>Gebäudeplan im Repo (relativ zur Projektwurzel, z. B. "docs/poi_plaene/02_birkenhof.md"); nur Verknüpfung, ohne Einfluss auf den Bau.</summary>
    [JsonPropertyName("planDatei")] public string PlanDatei { get; set; }
    /// <summary>S19-Lore: true = einmaliges Wahrzeichen, false = wiederholbares Gebäude, fehlt = unbestimmt.</summary>
    [JsonPropertyName("einmalig")] public bool? Einmalig { get; set; }
    /// <summary>Werbetafeln des Gebäudes (S19, bb_01 … bb_85).</summary>
    [JsonPropertyName("werbetafeln")] public List<string> Werbetafeln { get; set; }
    /// <summary>Freie Schlagworte für Suche und Editor.</summary>
    [JsonPropertyName("tags")] public List<string> Tags { get; set; }
    /// <summary>Zustand, in dem das Prefab gezeichnet ist (PoiState-Name; üblich Intakt).</summary>
    [JsonPropertyName("zustand")] public string Zustand { get; set; } = "Intakt";
    /// <summary>Zustände, in denen das POI erscheinen darf (PoiState-Namen); fehlt = alle.</summary>
    [JsonPropertyName("zustaende")] public List<string> Zustaende { get; set; }
    [JsonPropertyName("groesse")] public SizeInfo Groesse { get; set; } = new();
    [JsonPropertyName("grundflaeche")] public FootprintInfo Grundflaeche { get; set; }
    [JsonPropertyName("flags")] public FlagInfo Flags { get; set; } = new();
    [JsonPropertyName("palette")] public List<PaletteEntry> Palette { get; set; } = new();
    [JsonPropertyName("ebenen")] public List<Layer> Ebenen { get; set; }
    /// <summary>Einzelzellen "x,y,z,Palettenindex" (überschreiben gleiche Zellen der Ebenen).</summary>
    [JsonPropertyName("zellen")] public List<string> Zellen { get; set; }
    /// <summary>Zusatzteile (Plan.Extra, Giebeldreieck unter der Schräge) "x,y,z,Palettenindex", Reihenfolge bleibt.</summary>
    [JsonPropertyName("extra")] public List<string> Extra { get; set; }
    /// <summary>Bodenanker (Plan.Ground) "x,y,z"; fehlt die Liste, gelten alle Zellen der untersten belegten Ebene als Boden; [] = keine.</summary>
    [JsonPropertyName("boden")] public List<string> Boden { get; set; }
    [JsonPropertyName("schutt")] public List<RubbleEntry> Schutt { get; set; }
    [JsonPropertyName("tueren")] public List<LeafEntry> Tueren { get; set; }
    [JsonPropertyName("kisten")] public List<CrateEntry> Kisten { get; set; }
    [JsonPropertyName("schlaefer")] public List<SleeperEntry> Schlaefer { get; set; }
    [JsonPropertyName("props")] public List<BodyEntry> Props { get; set; }
    [JsonPropertyName("kleinkram")] public List<BodyEntry> Kleinkram { get; set; }
    [JsonPropertyName("deko")] public List<DecoEntry> Deko { get; set; }
    [JsonPropertyName("fassaden")] public List<FacadeEntry> Fassaden { get; set; }

    // ---------------------------------------------------------------- JSON

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);
    /// <summary>Wirft JsonException bei kaputtem JSON; inhaltliche Prüfung macht <see cref="PoiPrefabValidator"/>.</summary>
    public static PoiPrefab FromJson(string json) => JsonSerializer.Deserialize<PoiPrefab>(json, JsonOptions) ?? throw new JsonException("leeres JSON");
    public void SaveToFile(string path) => File.WriteAllText(path, ToJson(), new System.Text.UTF8Encoding(false));
    public static PoiPrefab LoadFromFile(string path) => FromJson(File.ReadAllText(path));

    // ---------------------------------------------------------------- Hilfen

    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    const string PaletteChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
    /// <summary>Ab so vielen Zellen einer Höhe lohnt ein Raster (Ebene) statt Einzelzellen.</summary>
    const int LayerMin = 16;

    static List<T> NullIfEmpty<T>(List<T> l) => l == null || l.Count == 0 ? null : l;
    static string Tok(params int[] v) => string.Join(",", v.Select(i => i.ToString(Inv)));
    internal static bool ParseTok(string s, int n, out int[] v)
    {
        v = null;
        if (s == null) return false;
        var parts = s.Split(',');
        if (parts.Length != n) return false;
        var r = new int[n];
        for (int i = 0; i < n; i++) if (!int.TryParse(parts[i].Trim(), NumberStyles.Integer, Inv, out r[i])) return false;
        v = r; return true;
    }
    static int RotLocal(int rot, int q) => (rot & ~3) | ((rot + 4 - q) & 3);

    // ---------------------------------------------------------------- Plan → Prefab

    /// <summary>Prefab aus einem Plan. doorSide = Weltseite der Haustür des Plans (0 −z, 1 +x, 2 +z, 3 −x; 2 = Plan schon örtlich, Tür +z): der Plan wird in den
    /// örtlichen Rahmen (Tür +z, Ecke bei 0, y = 0 bei Plan.Yg) zurückgedreht. Statik, Dist und Entfallenes (Settle) werden nicht gespeichert; KeepFurniture/KeepCrates
    /// (Indizes in Generatordaten) und Schacht (HasShaft/ShaftCells) gehören zum Bauplatz und sind nicht Teil des Prefabs.</summary>
    public static PoiPrefab FromPlan(Plan p, int doorSide = 2, string name = null, string art = null)
    {
        int q = PlanDrehung.Schritte(doorSide);
        int ww = p.X1 - p.X0 + 1, wd = p.Z1 - p.Z0 + 1;
        bool odd = (q & 1) == 1;
        int fw = odd ? wd : ww, fd = odd ? ww : wd;
        var f = new PlanDrehung.Rahmen(q, new Vector2(fw / 2f, fd / 2f), new Vector2((p.X0 + p.X1 + 1) / 2f, (p.Z0 + p.Z1 + 1) / 2f));
        (int x, int y, int z) L((int x, int y, int z) c)
        {
            var h = f.Ort(new Vector2(c.x + 0.5f, c.z + 0.5f));
            return ((int)MathF.Floor(h.X), c.y - p.Yg, (int)MathF.Floor(h.Y));
        }
        // Grenzen aller Zellen im vorläufigen Rahmen (Grundfläche bei 0): was links/hinter der Grundfläche liegt, verschiebt den Ursprung
        int minX = 0, minZ = 0, maxX = fw - 1, maxZ = fd - 1, minY = int.MaxValue, maxY = int.MinValue;
        void Grow((int x, int y, int z) l, bool horizontal = true)
        {
            if (horizontal) { minX = Math.Min(minX, l.x); maxX = Math.Max(maxX, l.x); minZ = Math.Min(minZ, l.z); maxZ = Math.Max(maxZ, l.z); }
            minY = Math.Min(minY, l.y); maxY = Math.Max(maxY, l.y);
        }
        foreach (var k in p.Cells.Keys) Grow(L(k));
        foreach (var (k, _) in p.Extra) Grow(L(k));
        foreach (var k in p.Ground) Grow(L(k));
        foreach (var (x, z, _, _, _) in p.Rubble) Grow(L((x, p.Yg, z)));
        int sx = -minX, sz = -minZ;
        (int x, int y, int z) Lo((int x, int y, int z) c) { var l = L(c); return (l.x + sx, l.y, l.z + sz); }
        Vector3 LV(Vector3 v) { var h = f.Ort(new Vector2(v.X, v.Z)); return new Vector3(h.X + sx, v.Y - p.Yg, h.Y + sz); }
        Vector2 LD(Vector2 d) => PlanDrehung.Dreh(d, 4 - q);

        var pf = new PoiPrefab { Name = name, Art = art, Zustand = p.State.ToString() };
        pf.Groesse.Breite = maxX - minX + 1; pf.Groesse.Tiefe = maxZ - minZ + 1;
        pf.Groesse.Hoehe = minY == int.MaxValue ? 1 : Math.Max(1, maxY + 1); pf.Groesse.Unter = minY == int.MaxValue ? 0 : Math.Max(0, -minY);
        pf.Grundflaeche = new FootprintInfo { X0 = sx, Z0 = sz, X1 = sx + fw - 1, Z1 = sz + fd - 1 };
        pf.Flags = new FlagInfo { Tuer = p.Door, EigenerZustand = p.OwnState, FirstQuer = p.RidgeAcross, VerandaGanz = p.PorchFull, Flachdach = p.Flat };

        // Palette (Form, Stoff, Lage, Teil), häufigste zuerst mit Zeichen
        var palIdx = new Dictionary<(ushort, byte, int, byte), int>();
        var palCount = new List<int>();
        int Pal(Cell c)
        {
            int rot = RotLocal(c.Rot, q);
            var key = ((ushort)c.Shape, (byte)c.Mat, rot, (byte)c.Part);
            if (!palIdx.TryGetValue(key, out int i))
            {
                i = pf.Palette.Count; palIdx[key] = i; palCount.Add(0);
                pf.Palette.Add(new PaletteEntry { Form = Blocks.Keys[(int)c.Shape], Stoff = c.Mat.ToString(), Rot = rot, Teil = c.Part.ToString() });
            }
            palCount[i]++;
            return i;
        }
        var cells = p.Cells.Select(kv => (k: Lo(kv.Key), pi: Pal(kv.Value))).OrderBy(t => t.k.y).ThenBy(t => t.k.z).ThenBy(t => t.k.x).ToList();
        var extras = p.Extra.Select(e => (k: Lo(e.c), pi: Pal(e.cell))).ToList();
        var order = Enumerable.Range(0, pf.Palette.Count).OrderByDescending(i => palCount[i]).ThenBy(i => i).Take(PaletteChars.Length).ToList();
        var charOf = new Dictionary<int, char>();
        for (int i = 0; i < order.Count; i++) { charOf[order[i]] = PaletteChars[i]; pf.Palette[order[i]].Z = PaletteChars[i].ToString(); }

        var layers = new List<Layer>(); var single = new List<string>();
        foreach (var grp in cells.GroupBy(t => t.k.y).OrderBy(g => g.Key))
        {
            var list = grp.ToList();
            if (list.Count(t => charOf.ContainsKey(t.pi)) >= LayerMin)
            {
                var rows = Enumerable.Range(0, pf.Groesse.Tiefe).Select(_ => Enumerable.Repeat('.', pf.Groesse.Breite).ToArray()).ToArray();
                foreach (var t in list)
                    if (charOf.TryGetValue(t.pi, out char ch)) rows[t.k.z][t.k.x] = ch; else single.Add(Tok(t.k.x, t.k.y, t.k.z, t.pi));
                var lay = new Layer { Y = grp.Key };
                // nachgestellte leere Zeilen kürzen nicht (feste Zeilenzahl = Tiefe, lesbar als Grundriss)
                foreach (var r in rows) lay.Zeilen.Add(new string(r));
                layers.Add(lay);
            }
            else foreach (var t in list) single.Add(Tok(t.k.x, t.k.y, t.k.z, t.pi));
        }
        pf.Ebenen = NullIfEmpty(layers); pf.Zellen = NullIfEmpty(single);
        pf.Extra = NullIfEmpty(extras.Select(t => Tok(t.k.x, t.k.y, t.k.z, t.pi)).ToList());
        pf.Boden = p.Ground.Select(Lo).OrderBy(c => c.y).ThenBy(c => c.z).ThenBy(c => c.x).Select(c => Tok(c.x, c.y, c.z)).ToList();
        pf.Schutt = NullIfEmpty(p.Rubble.Select(r =>
        {
            var l = Lo((r.x, p.Yg, r.z));
            return new RubbleEntry { X = l.x, Z = l.z, Form = Blocks.Keys[(int)r.s], Stoff = r.m.ToString(), Rot = RotLocal(r.rot, q) };
        }).ToList());
        pf.Tueren = NullIfEmpty(p.Leaves.Select(l => { var v = LV(new Vector3(l.pos.X, l.y, l.pos.Y)); var d = LD(l.outDir); return new LeafEntry { X = v.X, Z = v.Z, Y = v.Y, Nx = d.X, Nz = d.Y, Offen = l.open }; }).ToList());
        pf.Kisten = NullIfEmpty(p.ExtraCrates.Select(c => { var v = LV(c.pos); return new CrateEntry { X = v.X, Y = v.Y, Z = v.Z, Tabelle = c.table }; }).ToList());
        pf.Schlaefer = NullIfEmpty(p.Sleepers.Select(c => { var v = LV(c.pos); return new SleeperEntry { X = v.X, Y = v.Y, Z = v.Z, Art = c.art }; }).ToList());
        BodyEntry Body((Vector3 c, Vector3 s, string name, Mat m) b)
        {
            var v = LV(b.c); var s = f.Groesse(b.s);
            return new BodyEntry { X = v.X, Y = v.Y, Z = v.Z, Sx = s.X, Sy = s.Y, Sz = s.Z, Name = b.name, Stoff = b.m.ToString() };
        }
        pf.Props = NullIfEmpty(p.Props.Select(Body).ToList());
        pf.Kleinkram = NullIfEmpty(p.Litter.Select(Body).ToList());
        pf.Deko = NullIfEmpty(p.Deko.Select(d => { var v = LV(d.pos); var o = LD(d.outDir); return new DecoEntry { X = v.X, Y = v.Y, Z = v.Z, Nx = o.X, Nz = o.Y, Set = d.set }; }).ToList());
        pf.Fassaden = NullIfEmpty(p.Fassaden.Select(fa => new FacadeEntry
        {
            Seite = (fa.Seite + 4 - q) & 3, Stoff = fa.Mat.ToString(), Achse = fa.Achse, Versatz = fa.Versatz, Bruestung = fa.Bruestung,
            Sturz = fa.Sturz, Geschosshoehe = fa.GeschossHoehe, Geschosse = fa.Geschosse,
        }).ToList());
        return pf;
    }

    // ---------------------------------------------------------------- Prefab → Plan

    /// <summary>Plan aus dem Prefab; wirft InvalidDataException mit allen Befunden, wenn etwas nicht lesbar ist (Formen, Stoffe, Zeichen, Zellen außerhalb).</summary>
    public Plan ToPlan(int x0 = 0, int yg = 0, int z0 = 0, int doorSide = 2)
    {
        var err = new List<string>();
        var p = TryToPlan(err, x0, yg, z0, doorSide);
        if (err.Count > 0) throw new InvalidDataException(string.Join("; ", err.Take(8)) + (err.Count > 8 ? $" (+{err.Count - 8} weitere)" : ""));
        return p;
    }

    /// <summary>Wie <see cref="ToPlan"/>, sammelt aber alle Befunde in err und liefert den lesbaren Teil (für den Prüfer). (x0, z0) = Ecke der Grundfläche im Weltplan,
    /// yg = Weltzelle von y = 0, doorSide = Weltseite der Haustür (2 = örtlich, Tür +z). Statik (Settle) läuft hier nicht.</summary>
    public Plan TryToPlan(List<string> err, int x0 = 0, int yg = 0, int z0 = 0, int doorSide = 2)
    {
        var p = new Plan { Yg = yg };
        int q = PlanDrehung.Schritte(doorSide);
        bool odd = (q & 1) == 1;
        int bw = Groesse?.Breite ?? 0, bd = Groesse?.Tiefe ?? 0, bh = Groesse?.Hoehe ?? 0, bu = Groesse?.Unter ?? 0;
        var g = Grundflaeche ?? new FootprintInfo { X0 = 0, Z0 = 0, X1 = Math.Max(0, bw - 1), Z1 = Math.Max(0, bd - 1) };
        int fw = Math.Max(1, g.X1 - g.X0 + 1), fd = Math.Max(1, g.Z1 - g.Z0 + 1), ww = odd ? fd : fw, wd = odd ? fw : fd;
        p.X0 = x0; p.Z0 = z0; p.X1 = x0 + ww - 1; p.Z1 = z0 + wd - 1;
        var f = new PlanDrehung.Rahmen(q, new Vector2((g.X0 + g.X1 + 1) / 2f, (g.Z0 + g.Z1 + 1) / 2f), new Vector2(x0 + ww / 2f, z0 + wd / 2f));
        Vector3 WV(float x, float y, float z) { var h = f.Welt(new Vector2(x, z)); return new Vector3(h.X, y + yg, h.Y); }
        (int x, int y, int z) WC(int x, int y, int z) { var (wx, wz) = f.Zelle(x, z); return (wx, y + yg, wz); }

        if (Enum.TryParse<PoiState>(Zustand ?? "Intakt", true, out var st) && Enum.IsDefined(st)) p.State = st;
        var fl = Flags ?? new FlagInfo();
        p.Door = fl.Tuer; p.OwnState = fl.EigenerZustand; p.RidgeAcross = fl.FirstQuer; p.PorchFull = fl.VerandaGanz; p.Flat = fl.Flachdach;

        // Palette lesen
        var pal = new List<Cell?>();
        var byChar = new Dictionary<char, int>();
        var palette = Palette ?? new List<PaletteEntry>();
        for (int i = 0; i < palette.Count; i++)
        {
            var e = palette[i];
            string w = $"palette[{i}]";
            int shape = Blocks.Find(e?.Form);
            if (shape < 0) { err.Add($"{w}: unbekannte Form '{e?.Form}' (Katalogschlüssel aus Blocks.cs)"); pal.Add(null); continue; }
            bool ok = true;
            if (!TryEnum(e.Stoff, out BMat mat)) { err.Add($"{w}: unbekannter Stoff '{e.Stoff}'"); ok = false; }
            if (!TryEnum(e.Teil, out Part part)) { err.Add($"{w}: unbekanntes Teil '{e.Teil}'"); ok = false; }
            if (e.Rot < 0 || e.Rot > 63) { err.Add($"{w}: rot {e.Rot} außerhalb 0..63"); ok = false; }
            if (!string.IsNullOrEmpty(e.Z))
            {
                if (e.Z.Length != 1 || e.Z[0] == '.' || e.Z[0] == ' ') err.Add($"{w}: Zeichen '{e.Z}' ungültig (genau ein Zeichen, nicht '.' oder Leerzeichen)");
                else if (!byChar.TryAdd(e.Z[0], i)) err.Add($"{w}: Zeichen '{e.Z}' doppelt vergeben");
            }
            pal.Add(ok ? new Cell((BShape)shape, mat, e.Rot, part) : null);
        }
        Cell Lage(Cell c) { c.Rot = (byte)f.Lage(c.Rot); return c; }
        void InBox(string what, int x, int y, int z)
        {
            if (x < 0 || x >= bw || z < 0 || z >= bd || y < -bu || y >= bh) err.Add($"{what}: Zelle {x},{y},{z} außerhalb der Größe {bw}×{bd}, Höhe {bh}, unter {bu}");
        }

        // Ebenen, dann Einzelzellen (überschreiben)
        var seenLayers = new HashSet<int>();
        var missing = new Dictionary<char, (int n, string first)>();
        foreach (var lay in Ebenen ?? new List<Layer>())
        {
            if (!seenLayers.Add(lay.Y)) err.Add($"ebenen: y={lay.Y} doppelt");
            var rows = lay.Zeilen ?? new List<string>();
            for (int z = 0; z < rows.Count; z++)
            {
                var row = rows[z] ?? "";
                for (int x = 0; x < row.Length; x++)
                {
                    char ch = row[x];
                    if (ch == '.' || ch == ' ') continue;
                    if (!byChar.TryGetValue(ch, out int pi))
                    {
                        missing[ch] = missing.TryGetValue(ch, out var mc) ? (mc.n + 1, mc.first) : (1, $"y={lay.Y} z={z} x={x}");
                        continue;
                    }
                    InBox($"ebenen y={lay.Y}", x, lay.Y, z);
                    if (pal[pi] is Cell c) p.Cells[WC(x, lay.Y, z)] = Lage(c);
                }
            }
        }
        foreach (var (ch, (cnt, first)) in missing.OrderBy(kv => kv.Key)) err.Add($"ebenen: Zeichen '{ch}' nicht in der Palette ({cnt} Zellen, erste bei {first})");
        int n = 0;
        foreach (var t in Zellen ?? new List<string>())
        {
            n++;
            if (!ParseTok(t, 4, out var v)) { err.Add($"zellen[{n - 1}]: '{t}' ist nicht 'x,y,z,Palettenindex'"); continue; }
            if (v[3] < 0 || v[3] >= pal.Count) { err.Add($"zellen[{n - 1}]: Palettenindex {v[3]} fehlt"); continue; }
            InBox($"zellen[{n - 1}]", v[0], v[1], v[2]);
            if (pal[v[3]] is Cell c) p.Cells[WC(v[0], v[1], v[2])] = Lage(c);
        }
        n = 0;
        foreach (var t in Extra ?? new List<string>())
        {
            n++;
            if (!ParseTok(t, 4, out var v)) { err.Add($"extra[{n - 1}]: '{t}' ist nicht 'x,y,z,Palettenindex'"); continue; }
            if (v[3] < 0 || v[3] >= pal.Count) { err.Add($"extra[{n - 1}]: Palettenindex {v[3]} fehlt"); continue; }
            InBox($"extra[{n - 1}]", v[0], v[1], v[2]);
            if (pal[v[3]] is Cell c) p.Extra.Add((WC(v[0], v[1], v[2]), Lage(c)));
        }
        // Boden: ohne Liste die unterste belegte Ebene
        if (Boden != null)
        {
            n = 0;
            foreach (var t in Boden)
            {
                n++;
                if (!ParseTok(t, 3, out var v)) { err.Add($"boden[{n - 1}]: '{t}' ist nicht 'x,y,z'"); continue; }
                InBox($"boden[{n - 1}]", v[0], v[1], v[2]);
                p.Ground.Add(WC(v[0], v[1], v[2]));
            }
        }
        else if (p.Cells.Count > 0)
        {
            int low = p.Cells.Keys.Min(k => k.y);
            foreach (var k in p.Cells.Keys) if (k.y == low) p.Ground.Add(k);
        }
        n = 0;
        foreach (var r in Schutt ?? new List<RubbleEntry>())
        {
            string w = $"schutt[{n++}]";
            int shape = Blocks.Find(r.Form);
            if (shape < 0) { err.Add($"{w}: unbekannte Form '{r.Form}'"); continue; }
            if (!TryEnum(r.Stoff, out BMat mat)) { err.Add($"{w}: unbekannter Stoff '{r.Stoff}'"); continue; }
            if (r.Rot < 0 || r.Rot > 63) { err.Add($"{w}: rot {r.Rot} außerhalb 0..63"); continue; }
            InBox(w, r.X, 0, r.Z);
            var (wx, wz) = f.Zelle(r.X, r.Z);
            p.Rubble.Add((wx, wz, (BShape)shape, f.Lage(r.Rot), mat));
        }
        foreach (var l in Tueren ?? new List<LeafEntry>())
        {
            var v = WV(l.X, l.Y, l.Z); var d = f.Richtung(new Vector2(l.Nx, l.Nz));
            p.Leaves.Add((new Vector2(v.X, v.Z), d, v.Y, l.Offen));
        }
        foreach (var c in Kisten ?? new List<CrateEntry>()) p.ExtraCrates.Add((WV(c.X, c.Y, c.Z), c.Tabelle));
        foreach (var c in Schlaefer ?? new List<SleeperEntry>()) p.Sleepers.Add((WV(c.X, c.Y, c.Z), c.Art));
        void Bodies(List<BodyEntry> src, List<(Vector3 c, Vector3 s, string name, Mat m)> dst, string what)
        {
            int k = 0;
            foreach (var b in src ?? new List<BodyEntry>())
            {
                if (!TryEnum(b.Stoff, out Mat m)) { err.Add($"{what}[{k}]: unbekannter Stoff '{b.Stoff}' (Plaster, Brick, Wood, Roof, Concrete, Facade, Steel, Carpet, Glass)"); k++; continue; }
                dst.Add((WV(b.X, b.Y, b.Z), f.Groesse(new Vector3(b.Sx, b.Sy, b.Sz)), b.Name, m)); k++;
            }
        }
        Bodies(Props, p.Props, "props"); Bodies(Kleinkram, p.Litter, "kleinkram");
        foreach (var d in Deko ?? new List<DecoEntry>()) p.Deko.Add((WV(d.X, d.Y, d.Z), f.Richtung(new Vector2(d.Nx, d.Nz)), d.Set));
        n = 0;
        foreach (var fa in Fassaden ?? new List<FacadeEntry>())
        {
            if (!TryEnum(fa.Stoff, out BMat mat)) { err.Add($"fassaden[{n}]: unbekannter Stoff '{fa.Stoff}'"); n++; continue; }
            if (fa.Seite < 0 || fa.Seite > 3) { err.Add($"fassaden[{n}]: seite {fa.Seite} außerhalb 0..3"); n++; continue; }
            p.Fassaden.Add(new Fassade { Seite = (fa.Seite + q) & 3, Mat = mat, Achse = fa.Achse, Versatz = fa.Versatz, Bruestung = fa.Bruestung, Sturz = fa.Sturz, GeschossHoehe = fa.Geschosshoehe, Geschosse = fa.Geschosse });
            n++;
        }
        return p;
    }

    static bool TryEnum<T>(string s, out T v) where T : struct, Enum
    {
        v = default;
        return !string.IsNullOrEmpty(s) && !char.IsDigit(s[0]) && s[0] != '-' && Enum.TryParse(s, true, out v) && Enum.IsDefined(v);
    }
    internal static bool TryParseEnum<T>(string s, out T v) where T : struct, Enum => TryEnum(s, out v);
}
