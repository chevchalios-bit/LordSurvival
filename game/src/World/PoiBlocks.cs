using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// POIs aus Blöcken (Master v18 01d, 04d; docs/POI.md): baut Hütte, Wohnhaus und Tankstelle aus denselben Blöcken wie Spielerbauten
/// (Blocks.Shapes, BMat, BaseBuilder.MaxHp/Span). Jede Vorlage gibt es in drei Zuständen (PoiState). Die Statik folgt derselben Regel
/// wie bei Spielerbauten: senkrecht trägt ohne Verlust, seitlich kostet jede Zelle eine Spannweite je Material. Was keinen Halt hat,
/// entfällt schon beim Erzeugen; jedes Teil trägt seine Träger (Structure.Supports), Einsturz läuft über die Orts-Structure.
/// Design() ist reine Rechnung ohne Szene (Tests), Build() legt die Teile an.
/// </summary>
public static partial class PoiBlocks
{
    public const int StoreyCells = 3;
    /// <summary>Grundarten von ls-gen-3.0 (Hütte, Wohnhaus, Tankstelle).</summary>
    public static bool Handles(BuildingKind k) => k is BuildingKind.House or BuildingKind.Hut or BuildingKind.GasStation;
    /// <summary>Baut diese Welt die Art aus Blöcken? Grundarten ab ls-gen-3.0, angemeldete Arten (Kinds) erst ab ls-gen-3.1, damit 3.0-Welten gleich bleiben.</summary>
    /// <summary>Art baut ein eigener Entwurf aus Poi/Arten.cs (ab ls-gen-3.1): alle angemeldeten Arten außerhalb des Kerns, dazu die
    /// Tankstelle (POI-Bauer 2, POI-Designer 10.12.: Tankstelle.cs ersetzt ab 3.1 den Kernbau; 3.0 bleibt bit-gleich).</summary>
    public static bool Own(WorldGen w, BuildingKind k) => w.Cfg.AtLeast("ls-gen-3.1") && Kinds.ContainsKey(k) && (!Handles(k) || k == BuildingKind.GasStation);
    public static bool Handles(WorldGen w, BuildingKind k) => w.BlockHouses && (Handles(k) || w.Cfg.AtLeast("ls-gen-3.1") && Kinds.ContainsKey(k));

    /// <summary>Entwurf einer weiteren Gebäudeart (Bau-Threads, lordsurvival/poi/BAUANLEITUNG.md): füllt den Plan mit Fundament, Wänden,
    /// Dach … über die internen Bausteine. Sockel (TrimPlinth), Zustand (ApplyState) und Statik (Settle) laufen danach hier.</summary>
    public delegate void KindDesign(WorldGen w, Building b, Plan p, Rng r);
    /// <summary>Angemeldete Arten (Poi/Arten.cs). Leer = Verhalten wie ls-gen-3.0.</summary>
    public static readonly Dictionary<BuildingKind, KindDesign> Kinds = new();
    /// <summary>Planung je angemeldeter Art im Generator (PlanBlockPois, nach SnapToGrid) statt Articulate und Geschosshöhe:
    /// setzt Height, Veranda, Anbau … Ohne Eintrag gilt Articulate wie beim Wohnhaus.</summary>
    public delegate void KindPlan(WorldGen w, Settlement s, Building b, Rng r);
    public static readonly Dictionary<BuildingKind, KindPlan> PlanKinds = new();
    /// <summary>Öffnungen und Raumteilung je angemeldeter Art statt PlanOpeningsGrid und PlanPartitions: Openings (erste Tür = Türblatt 1 × 2,
    /// Tore als weitere Türen), Cuts/InnerDoor. Ohne Eintrag gelten PlanOpeningsGrid und PlanPartitions.</summary>
    public delegate void KindOpener(Building b, Rng r);
    public static readonly Dictionary<BuildingKind, KindOpener> KindOpenings = new();
    /// <summary>Eigene Öffnungen und Räume für diese Art (nur ab ls-gen-3.1).</summary>
    public static bool OwnOpenings(WorldGen w, BuildingKind k) => Handles(w, k) && Own(w, k) && KindOpenings.ContainsKey(k);
    static PoiBlocks() { RegisterKinds(); }
    static partial void RegisterKinds();

    public struct Cell
    {
        public BShape Shape; public BMat Mat; public byte Rot;
        public Part Part;
        public Cell(BShape s, BMat m, int rot, Part p) { Shape = s; Mat = m; Rot = (byte)(rot & 63); Part = p; }
    }

    /// <summary>Bauteilgruppe (für Zustände und Prüfungen).</summary>
    /// <summary>Eine Außenseite für das Fassaden-LOD: Seite 0 −z, 1 +x, 2 +z, 3 −x (Weltachsen); Fensterachsen im Abstand Achse m ab Versatz m
    /// (gezählt ab der Weltzelle 0 entlang der Seite), Brüstung und Sturz über dem Fußboden jedes Geschosses, Geschosshöhe, Anzahl Geschosse.</summary>
    public struct Fassade
    {
        public int Seite; public BMat Mat; public float Achse, Versatz, Bruestung, Sturz, GeschossHoehe; public int Geschosse;
    }

    public enum Part : byte { Fundament, Wand, Ecke, Fensterbank, Innenwand, Decke, Dach, Giebel, Vordach, Stuetze, Insel, Fenster, Gelaender }

    public sealed class Plan
    {
        public int X0, Z0, X1, Z1, Yg;
        public readonly Dictionary<(int x, int y, int z), Cell> Cells = new();
        /// <summary>Zusatzteil in derselben Zelle wie ein Dachteil (Giebeldreieck unter der Schräge), getragen von diesem.</summary>
        public readonly List<((int x, int y, int z) c, Cell cell)> Extra = new();
        public readonly HashSet<(int x, int y, int z)> Ground = new();
        /// <summary>Spannweite je Zelle nach der Statik (0 = steht auf dem Boden).</summary>
        public readonly Dictionary<(int x, int y, int z), int> Dist = new();
        /// <summary>Schutt aus Katalogformen (ru_s_* Schutthaufen, ru_b_* abgeschlagene Blöcke) auf dem Boden, je Zelle höchstens einer.</summary>
        public readonly List<(int x, int z, BShape s, int rot, BMat m)> Rubble = new();
        public readonly List<(Vector3 c, Vector3 s, string name, Mat m)> Props = new();   // Koffer, Zapfsäulen … aus Teilen
        public readonly List<(Vector3 c, Vector3 s, string name, Mat m)> Litter = new();  // Kleinkram (Papier, Dosen, Bretter …): ohne Kollision und ohne Hindernis
        public readonly List<int> KeepFurniture = new(), KeepCrates = new();
        /// <summary>Fassadendaten für das Fassaden-LOD (TA T9, 8.12.): je Außenseite Baustoff und Fensterraster; Zustand steht in State.
        /// Leer = Bauart füllt es noch nicht (TA liest dann aus Cells).</summary>
        public readonly List<Fassade> Fassaden = new();
        public bool Door = true;
        /// <summary>Haupteingang als gerahmte Glastür (Alurahmen, getönte Scheibe, Quergriff) statt Holzblatt (Tankstelle v10).</summary>
        public bool GlassDoor;
        /// <summary>Angemeldete Art regelt Zustand und Einrichtung selbst (mehrgeschossig): nach design() entfallen Generator-Möbel/-Kisten
        /// (b.Furniture, b.Crates) und ApplyState; TrimPlinth und Settle laufen weiter.</summary>
        public bool OwnState;
        /// <summary>Weitere Türblätter 1 × 2 Zellen (Innentüren, Hintertüren, Doppeltür = zwei Einträge): Mitte der Türzelle, Normale der Wand,
        /// Fußbodenhöhe, offen (fluchtartig verlassen). Build legt sie wie die Haustür an (Angel links, Tag = HouseId).</summary>
        public readonly List<(Vector2 pos, Vector2 outDir, float y, bool open)> Leaves = new();
        public Rect2 ShaftCells, HoleRect;    // Zellen ohne Fundament über einem Bunkerschacht und die Öffnung darin
        public bool HasShaft;
        public float ShaftSlabBottom;
        public int Removed;                   // durch den Zustand entfernte Zellen
        public int Dropped;                   // ohne Halt entfallen
        public readonly List<((int x, int y, int z) c, Part part)> DroppedCells = new();
        public PoiState State;
        /// <summary>Gestaltungsvarianten (Ober-QS R4 P1: Generator streut zu wenig): First quer statt längs (Giebel zur Langseite),
        /// Veranda über die ganze Fassade, Flachdach mit Attika (Putzbungalow).</summary>
        public bool RidgeAcross, PorchFull, Flat;
        /// <summary>Zusätzliche Kisten (Anbau), Tisch der Beutetabelle.</summary>
        public readonly List<(Vector3 pos, string table)> ExtraCrates = new();
        /// <summary>Schläferplätze (Roadmap R28): Position und Zombie-Art (leer = Building.ZombieArt). Spawn baut die Gegner-KI.</summary>
        public readonly List<(Vector3 pos, string art)> Sleepers = new();
        /// <summary>Anker für Bewuchs und Deko-Sets (Liste S8, ab ls-gen-3.1): Fußpunkt, Normale nach außen, Set-Name (busch_sockel, efeu_wand,
        /// moos_dach). Der Generator zeichnet sie nicht; das Deko-/Welt-Modul füllt sie.</summary>
        public readonly List<(Vector3 pos, Vector2 outDir, string set)> Deko = new();
    }

    internal static bool IsRafter(BShape s) => BaseBuilder.IsRafter(new BuildRec { Shape = s });
    /// <summary>Giebelwand 45° in Wandstärke (steigt bei Drehung 0 nach +x, dünn in z) und Giebelspitze unter dem First (Formenkatalog M2-27b).</summary>
    /// <summary>Wandecke mittig (Katalog wv_em_4, Schenkel nach +x und +z, Drehung wie Blocks.Rotate).</summary>
    public static BShape WallCorner => (BShape)Blocks.Find("wv_em_4");
    /// <summary>Dachplatte 45°, 0,25 m (Katalog dp_0_8_2), liegt wie die Schräge.</summary>
    public static BShape RoofPlate => (BShape)Blocks.Find("dp_0_8_2");
    /// <summary>Giebelwand 45° ¼ m mittig: Katalog r_0_8_vm (gw_0_8_m fällt als Duplikat weg), steigt bei Drehung 0 nach +z → GableRot.</summary>
    /// <summary>Giebeldreieck unter der Ortgangplatte: Oberkante 1/8 unter der Dachfläche (r_0_7), sonst Durchstoß am Ortgang (Bau/Welt R52 P1-1).</summary>
    public static BShape GableWall => (BShape)Blocks.Find("r_0_7_vm");
    /// <summary>Drehung der Giebelwand: r wie früher gw (Drehung 0 steigt nach +x, dünn in z).</summary>
    public static int GableRot(int r) => (r + 3) & 3;
    public static BShape GableTop => (BShape)Blocks.Find("gwf_4_m");
    /// <summary>Außenwand ¼ m mittig (Katalog q_r8_r8_m2, 0,375–0,625 wie Wandecke wv_em_4 und Giebel gw_*_m: keine Fuge an der Ecke).</summary>
    public static BShape WallMid => (BShape)Blocks.Find("q_r8_r8_m2");
    /// <summary>Dachüberstand 45° mit Stirnbrett (dpu_2) und Zwickel unter dem Zellübergang (dpz_2), wie Schaubild Haus.</summary>
    public static BShape EaveOver => (BShape)Blocks.Find("dpu_2");
    public static BShape Gusset => (BShape)Blocks.Find("dpz_2");
    /// <summary>Deckenstreifen ¼ m dick, halbe Zelltiefe: Katalog q_r8_r4_r2 gekippt (q_r8_r2_r4 fällt als Duplikat weg). StripRot(r): Hälfte zeigt bei r=0 nach −z, 1 +x, 2 +z, 3 −x.</summary>
    public static BShape CeilStrip => (BShape)Blocks.Find("q_r8_r4_r2");
    public static int StripRot(int r) => 12 | ((r + 2) & 3);
    /// <summary>Flache Außentreppe 2 Stufen (0,25 m Steigung, 0,5 m Auftritt): oberer und unterer Teil.</summary>
    public static BShape StepHigh => (BShape)Blocks.Find("trf_2_4");
    public static BShape StepLow => (BShape)Blocks.Find("trf_2_0");
    /// <summary>Sprossenfenster mittig (Rahmen 0,375–0,625 wie die Außenwand), Holz; Scheibe als Glas-Teil.</summary>
    public static BShape WindowFrame => (BShape)Blocks.Find("sf_k_m");
    public static BShape WallT => (BShape)Blocks.Find("wv_t_4");
    /// <summary>Sockel bündig: Block bis 0,625 m (Außenseite der Wand auf Zellmitte) bzw. Ecke in beide Richtungen.</summary>
    public static BShape PlinthEdge => (BShape)Blocks.Find("q_r8_r8_r5");
    public static BShape PlinthCorner => (BShape)Blocks.Find("q_r8_r5_r5");
    /// <summary>Sockel aus Ziegel wie in Lords Vorbildern (Ober-QS R4: heller Betonstreifen wirkte wie Platte).</summary>
    public const BMat PlinthMat = BMat.Ziegel;
    /// <summary>Torsturz: halbe Wand ¼ m mittig, kopfüber (obere Hälfte der Zelle).</summary>
    public static BShape Lintel => (BShape)Blocks.Find("q_r8_r4_m2");
    public static int LintelRot(int r) => (1 << 2) | (r & 3);
    /// <summary>Verandageländer mit durchlaufendem Handlauf (1,0 m, 5 Stäbe, mittig) statt Einzelpfosten (Bau/Welt R3 P2 „Stehtische“).</summary>
    public static BShape Railing => (BShape)Blocks.Find("gl_5_8_m");
    /// <summary>Dachplatte flach: Fuß/Kopf in Achteln (dp_{y0}_{y1}_2), sonst Platte.</summary>
    public static BShape Plate(int y0, int y1) { int i = Blocks.Find($"dp_{y0}_{y1}_2"); return i >= 0 ? (BShape)i : BShape.Platte; }
    /// <summary>Pfostenkopf ¼ × ½ × ¼ m mittig, unten (Veranda, unter der Dachplatte): Katalog q_r4_m2_m2 gekippt (Lage PostTopRot).</summary>
    public static BShape PostTop => (BShape)Blocks.Find("q_r4_m2_m2");
    public const int PostTopRot = 4 << 2;
    /// <summary>Nur Vorschau: Sockelhöhe über der Vorschau-Ebene statt Gelände (PoiVorschau.Sockel).</summary>
    public static float? PreviewPlinth;
    /// <summary>Nur Vorschau: Schnitthöhe (Weltzelle) für Grundrissbilder, darüber wird nichts gebaut.</summary>
    public static float? SchnittY;

    public static Vector3 CellCenter((int x, int y, int z) c) => new(c.x + 0.5f, c.y + 0.5f, c.z + 0.5f);

    // ------------------------------------------------------------------ Entwurf

    public static Plan Design(WorldGen w, Building b, Bunker bunker, Rng r)
    {
        var p = new Plan { State = b.State };
        var fp = b.Footprint;
        p.X0 = (int)MathF.Round(fp.Position.X - 0.5f); p.Z0 = (int)MathF.Round(fp.Position.Y - 0.5f);
        p.X1 = p.X0 + (int)MathF.Round(b.Size.X); p.Z1 = p.Z0 + (int)MathF.Round(b.Size.Y);
        p.Yg = (int)MathF.Round(b.GroundY);
        // Bunkerzugang im Haus: dort kein Fundament, sondern eine Platte mit Öffnung (wie bisher)
        if (bunker != null)
        {
            var hole = bunker.Entrance == BunkerEntrance.Cellar ? bunker.WorldRect(bunker.Rooms[0]).Grow(0.15f) : bunker.ShaftRect;
            p.HasShaft = true;
            p.HoleRect = bunker.ShaftRect;
            int hx0 = (int)MathF.Floor(hole.Position.X), hz0 = (int)MathF.Floor(hole.Position.Y), hx1 = (int)MathF.Ceiling(hole.End.X), hz1 = (int)MathF.Ceiling(hole.End.Y);
            p.ShaftCells = new Rect2(hx0, hz0, hx1 - hx0, hz1 - hz0);
            p.ShaftSlabBottom = bunker.Entrance == BunkerEntrance.Cellar ? b.BaseY - 0.3f : p.Yg - 1f;
        }

        KindDesign design = null;
        bool own = Own(w, b.Kind) && Kinds.TryGetValue(b.Kind, out design);
        if (Musterhaus.Target == b) { own = true; design = Musterhaus.Design; }   // Vorschau: Musterhaus (Lord 8.12. 19:21)
        if (own) design!(w, b, p, r);
        else
        {
            var mats = Materials(b, r);
            // Varianten aus eigenem Strom, damit Zustand und Möbel je Haus gleich bleiben
            var vr = new Rng(Rng.Mix((ulong)b.HouseId + 11, 0x5A71A));
            int shortSide = Math.Min(p.X1 - p.X0, p.Z1 - p.Z0), longSide = Math.Max(p.X1 - p.X0, p.Z1 - p.Z0);
            if (b.Kind is BuildingKind.House or BuildingKind.Hut)
            {
                p.Flat = b.Kind == BuildingKind.House && mats.wall == BMat.Putz && (b.Porch > 0 || b.AnnexSide >= 0 || b.GarageSide >= 0) && vr.Chance(0.12);   // nur gegliedert, nie als Kasten
                p.RidgeAcross = !p.Flat && longSide > shortSide && longSide <= 11 && vr.Chance(0.4);
                p.PorchFull = vr.Chance(0.45) && b.Porch > 0;
                // First quer: die Decke liegt dann auf den Traufwänden der Schmalseiten auf und muss die halbe Langseite überspannen
                int half = (int)MathF.Ceiling((longSide - 1) / 2f);
                if ((p.RidgeAcross || p.Flat) && half > BaseBuilder.Span(mats.ceiling))
                    mats.ceiling = half <= BaseBuilder.Span(BMat.Beton) ? BMat.Beton : half <= BaseBuilder.Span(BMat.Stahlbeton) ? BMat.Stahlbeton : BMat.Stahl;
            }
            Foundation(w, p, p.X0, p.Z0, p.X1, p.Z1, mats.found, mats.floor);
            Walls(b, p, mats);
            if (b.Enterable) InnerWalls(b, p, mats.inner);
            int top = p.Yg + StoreyCells;
            if (b.Kind == BuildingKind.GasStation) { FlatRoof(p, top, mats); Canopy(w, b, p, r); }
            else if (p.Flat) { FlatRoof(p, top, mats, mats.wall); FlatChimney(p, top); }   // Attika in Wandfarbe (Bild: Holzrand wirkte wie Kiste)
            else GableRoof(p, top, mats, b.Kind == BuildingKind.House || r.Chance(0.5));
            int porch = Porch(w, b, p, mats);
            if (b.AnnexSide >= 0) Annex(w, b, p, mats, r);
            if (b.GarageSide >= 0) Garage(w, b, p, mats, r);
            if (b.Enterable) DoorSteps(w, b, p, mats.wall == BMat.Holz || porch > 0 ? BMat.Holz : PlinthMat, PlinthMat, porch);   // Ober-QS R4c P2: Stufen und Wangen gemauert wie der Sockel, keine weißen Betonblöcke   // Bild-QS R3 P2: Holzstufen an Holzhaus und Veranda
        }

        TrimPlinth(p);

        // über dem Keller oder Schacht tragen die feste Kellerdecke bzw. Platte (unzerstörbar, wie bisher)
        if (p.HasShaft)
            foreach (var k in p.Cells.Keys.Where(k => k.y == p.Yg && p.ShaftCells.HasPoint(new Vector2(k.x + 0.5f, k.z + 0.5f))).ToList()) p.Ground.Add(k);
        if (!p.OwnState)
        {
            p.KeepFurniture.AddRange(Enumerable.Range(0, b.Furniture.Count));
            p.KeepCrates.AddRange(Enumerable.Range(0, b.Crates.Count));
            if (own)
            {
                // angemeldete Arten: Möbel und Kisten nicht dort, wo der Entwurf Pfosten, Leitern, Boxen oder Innenwände auf den Boden stellt
                bool Blocked(Rect2 q)
                {
                    for (int x = (int)MathF.Floor(q.Position.X); x < (int)MathF.Ceiling(q.End.X); x++)
                        for (int z = (int)MathF.Floor(q.Position.Y); z < (int)MathF.Ceiling(q.End.Y); z++)
                            if (p.Cells.TryGetValue((x, p.Yg, z), out var c) && c.Part is Part.Stuetze or Part.Gelaender or Part.Innenwand) return true;
                    return false;
                }
                p.KeepFurniture.RemoveAll(i => Blocked(b.Furniture[i].Rect));
                p.KeepCrates.RemoveAll(i => Blocked(new Rect2(b.Crates[i].pos - new Vector2(0.55f, 0.4f), new Vector2(1.1f, 0.8f))));
            }
            if (!own) DiningSet(b, p, new Rng(Rng.Mix((ulong)b.HouseId + 7, 0x7AB1E)));
            ApplyState(b, p, r);
        }
        if (!own && Umfeld.Applies(w, b)) Umfeld.Apply(w, b, p);   // Liste S gegen „steril“ (Lord 8.12. 18:27), nur ls-gen-3.1
        Settle(p);
        return p;
    }

    internal static (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) Materials(Building b, Rng r)
    {
        int halfSpan = (int)MathF.Ceiling((MathF.Min(b.Size.X, b.Size.Y) - 1) / 2f);
        // Decke: das Material muss die halbe Raumbreite überspannen (gleiche Regel wie beim Spieler); Innenwände helfen zusätzlich
        BMat Ceiling(BMat pref) => halfSpan <= BaseBuilder.Span(pref) ? pref : halfSpan <= BaseBuilder.Span(BMat.Beton) ? BMat.Beton : halfSpan <= BaseBuilder.Span(BMat.Stahlbeton) ? BMat.Stahlbeton : BMat.Stahl;
        switch (b.Kind)
        {
            case BuildingKind.Hut:
                return (BMat.Holz, BMat.Holz, BMat.Holz, Ceiling(BMat.Holz), BMat.Holz, BMat.Beton, BMat.Holz);
            case BuildingKind.GasStation:
                return (r.Chance(0.5) ? BMat.Putz : BMat.Beton, BMat.Beton, BMat.Putz, Ceiling(BMat.Stahlbeton), BMat.Stahlbeton, BMat.Beton, BMat.Beton);
            default:
            {
                var wall = r.Chance(0.6) ? BMat.Putz : BMat.Ziegel;
                return (wall, wall, BMat.Putz, Ceiling(BMat.Holz), BMat.Holz, BMat.Beton, BMat.Holz);   // Dach Holz: Ziegel wirkt auf Schrägen wie Putz, Blech ist auf Schrägen überbelichtet (Bild-QS R2-4, TA); Dachziegel-Material folgt
            }
        }
    }

    internal static void Put(Plan p, int x, int y, int z, BShape s, BMat m, int rot, Part part) => p.Cells[(x, y, z)] = new Cell(s, m, rot, part);

    /// <summary>Fundament: unter dem ganzen Grundriss eine Lage Blöcke (Oberkante = Boden), am Hang bis ins Gelände verlängert.</summary>
    internal static void Foundation(WorldGen w, Plan p, int x0, int z0, int x1, int z1, BMat m, BMat floor)
    {
        for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                if (p.HasShaft && p.ShaftCells.HasPoint(new Vector2(x + 0.5f, z + 0.5f))) continue;
                float hmin = MathF.Min(MathF.Min(w.Height(x, z), w.Height(x + 1, z)), MathF.Min(w.Height(x, z + 1), w.Height(x + 1, z + 1)));
                int bottom = Math.Clamp((int)MathF.Floor(hmin) - 1, p.Yg - 7, p.Yg - 1);
                bool inside = x > x0 && x < x1 && z > z0 && z < z1;
                // oberste Lage innen = Fußboden (Wohnhaus/Hütte Holzdielen), sonst Beton
                // Nachtrag R: sichtbarer Sockel außen gemauert (am Hang keine Betonwand)
                var edge = !inside && m == BMat.Beton && w.Cfg.AtLeast("ls-gen-3.1") ? PlinthMat : m;   // 3.0 bleibt bit-gleich (Code-QS 9.12.)
                for (int y = bottom; y <= p.Yg - 1; y++) Put(p, x, y, z, BShape.Block, inside && y == p.Yg - 1 ? floor : inside ? m : edge, 0, Part.Fundament);
                p.Ground.Add((x, bottom, z));
            }
    }

    /// <summary>Sockel bündig mit der Fassade (Lord 8.12.: keine umlaufende „Grundplatte“, wie 7 Days): Fundamentblöcke unter Außenwänden
    /// werden zur freien Seite auf 0,625 m gekürzt (Wand auf Zellmitte, Außenseite bei 0,625 m), Ecken in beide Richtungen.
    /// Wo außen etwas anschließt (Veranda, Stufe, Anbauboden), bleibt der volle Block.</summary>
    internal static void TrimPlinth(Plan p)
    {
        var cols = p.Cells.Where(kv => kv.Key.y == p.Yg && kv.Value.Part is Part.Wand or Part.Ecke or Part.Fensterbank && kv.Value.Shape != BShape.Block).Select(kv => (kv.Key.x, kv.Key.z)).ToHashSet();
        foreach (var (k, cell) in p.Cells.Where(kv => kv.Value.Part == Part.Fundament && kv.Value.Shape == BShape.Block && kv.Key.y < p.Yg).Select(kv => (kv.Key, kv.Value)).ToList())
        {
            if (!cols.Contains((k.x, k.z))) continue;
            // innen (Grundriss, z. B. Kellerdecke über dem Bunker) zählt nicht als frei: nur die Außenseite wird bündig gekürzt
            bool Inside(int x, int z) => x > p.X0 && x < p.X1 && z > p.Z0 && z < p.Z1;
            bool Free(int dx, int dz) => !p.Cells.ContainsKey((k.x + dx, k.y, k.z + dz)) && !Inside(k.x + dx, k.z + dz);
            bool e = Free(1, 0), wv = Free(-1, 0), so = Free(0, 1), no = Free(0, -1);
            // längs der Wand frei (Kelleröffnung am Rand): nur die Seite nach außen zählt
            if (e && wv) { e = k.x >= (p.X0 + p.X1) / 2; wv = !e; }
            if (so && no) { so = k.z >= (p.Z0 + p.Z1) / 2; no = !so; }
            int n = (e ? 1 : 0) + (wv ? 1 : 0) + (so ? 1 : 0) + (no ? 1 : 0);
            if (n == 1)
            {
                // Grundform hält z 0..0,625 (frei nach −z wird gekürzt, wenn gedreht): rot 0 frei +z, 1 frei −x, 2 frei −z, 3 frei +x
                int rot = so ? 0 : wv ? 1 : no ? 2 : 3;
                p.Cells[k] = new Cell(PlinthEdge, PlinthMat, rot, Part.Fundament);
            }
            else if (n == 2 && (e || wv) && (so || no))
            {
                // Ecke bündig in beide Richtungen (Bau/Welt + Ober-QS R4 P1): q_r5_r8_r5 ist als Duplikat entfallen → q_r8_r5_r5 mit Oberseite nach −x (Lage 16)
                int yaw = wv && so ? 0 : wv && no ? 1 : e && no ? 2 : 3;
                p.Cells[k] = new Cell(PlinthCorner, PlinthMat, (4 << 2) | yaw, Part.Fundament);
            }
            else if (n == 0)
            {
                // Innenecke (Wand-T-Stoß Haus/Anbau, Bau/Welt R52 P1-3): nur das freie Viertel diagonal fehlt → L aus zwei gekürzten Kanten
                foreach (var (dx, dz) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
                {
                    if (!Free(dx, dz)) continue;
                    int rx = dx > 0 ? 3 : 1, rz = dz > 0 ? 0 : 2;
                    p.Cells[k] = new Cell(PlinthEdge, PlinthMat, rx, Part.Fundament);
                    p.Extra.Add((k, new Cell(PlinthEdge, PlinthMat, rz, Part.Fundament)));
                    break;
                }
            }
        }
    }

    /// <summary>Gemeinsame Prüfung „keine Grundplatte“ (Lord 8.12., Nachtrag H; Ober-QS R4c): Betonflächen auf Bodenhöhe (Vorplatz, Boden,
    /// Rampe) dürfen nicht mit freier Kante höher als <paramref name="max"/> über dem Gelände stehen. Gemauerte Sockel, Stufen und Pfeiler
    /// (PlinthMat) gelten als Stützmauer und sind erlaubt. Liefert je Verstoß einen Text; für alle Bau-Threads im eigenen Test aufrufen.</summary>
    public static List<string> FreeSlabEdges(WorldGen w, Plan p, float max = 0.20f)
    {
        var bad = new List<string>();
        foreach (var (k, c) in p.Cells)
        {
            if (k.y != p.Yg - 1 || c.Part != Part.Fundament || c.Mat == PlinthMat || c.Mat == BMat.Holz) continue;
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                if (p.Cells.ContainsKey((k.x + dx, k.y, k.z + dz))) continue;
                if (k.x + dx >= p.X0 && k.x + dx <= p.X1 && k.z + dz >= p.Z0 && k.z + dz <= p.Z1) continue;   // zum Grundriss hin (Keller-/Schachtöffnung unter der Wand), von außen nicht sichtbar
                float ex = k.x + 0.5f + dx * 0.6f, ez = k.z + 0.5f + dz * 0.6f;
                float drop = p.Yg - w.Height(ex, ez);
                if (drop > max) { bad.Add($"Kante {c.Mat}/{c.Shape} bei {k.x},{k.z} nach {dx},{dz} {drop:0.00} m über Gelände, darüber {(p.Cells.TryGetValue((k.x, k.y + 1, k.z), out var up) ? up.Part.ToString() : "-")}, Grundriss {p.X0},{p.Z0}–{p.X1},{p.Z1}, Nachbarn {string.Join("", new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }.Select(o => p.Cells.TryGetValue((k.x + o.Item1, k.y, k.z + o.Item2), out var nb) ? nb.Part.ToString()[0] : '.'))}, unten {(p.Cells.TryGetValue((k.x, k.y - 1, k.z), out var dn) ? dn.Shape.ToString() : "-")}"); break; }
            }
        }
        return bad;
    }

    internal static bool IsOpening(Building b, int x, int z, bool door)
    {
        var c = new Vector2(x + 0.5f, z + 0.5f);
        foreach (var o in b.Openings) if (o.Door == door && o.Pos.DistanceTo(c) < 0.3f) return true;
        return false;
    }

    /// <summary>Außenwände: Ecken als Wandecke (wv_em_4), dazwischen Wandblöcke auf der Zellmitte; Tür 1 × 2 Zellen, Fenster 1 × 1 Zelle über 1,0 m Brüstung mit Sturz.</summary>
    internal static void Walls(Building b, Plan p, (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) m)
    {
        for (int y = p.Yg; y < p.Yg + StoreyCells; y++)
        {
            int dy = y - p.Yg;
            for (int x = p.X0; x <= p.X1; x++)
                for (int z = p.Z0; z <= p.Z1; z++)
                {
                    bool ex = x == p.X0 || x == p.X1, ez = z == p.Z0 || z == p.Z1;
                    if (!ex && !ez) continue;
                    if (ex && ez)
                    {
                        // Wandecke mittig aus dem Katalog: Schenkel liegen auf der Zellmitte wie die Wände, Fassade bleibt bündig
                        int cr = x == p.X0 ? (z == p.Z0 ? 0 : 3) : (z == p.Z0 ? 1 : 2);
                        Put(p, x, y, z, WallCorner, m.wall, cr, Part.Ecke); continue;
                    }
                    int rot = ez ? 0 : 1;   // Nord/Süd verläuft in x, Ost/West in z
                    if (b.Enterable && IsOpening(b, x, z, true) && dy < 2) continue;                 // Tür
                    if (b.Enterable && IsOpening(b, x, z, false))
                    {
                        if (dy == 0) Put(p, x, y, z, WallMid, m.wall, rot, Part.Fensterbank);      // Brüstung 1,0 m (Maßstab M-06: 0,9–1,0 m)
                        if (dy == 1) { Put(p, x, y, z, WindowFrame, BMat.Holz, rot, Part.Fenster); continue; }   // Sprossenfenster 1,0 × 1,0 m mit Scheibe, Sturz bei 2,0 m
                        if (dy == 2) Put(p, x, y, z, WallMid, m.wall, rot, Part.Wand);            // Sturz
                        continue;
                    }
                    Put(p, x, y, z, WallMid, m.wall, rot, Part.Wand);
                }
        }
    }

    /// <summary>Außentreppe vor der Haustür (Ober-QS: Sockel ohne Stufe): flache Treppenteile (2 Stufen je 0,5 m Steigung, 0,25 m Stufe)
    /// vom Boden bis zum Gelände, darunter Fundament bis ins Gelände. Entfällt, wo schon Fundament liegt (Tankstellen-Vorplatz).
    /// skip = Zellen vor der Tür, die schon begehbar auf Bodenhöhe liegen (Veranda).</summary>
    internal static void DoorSteps(WorldGen w, Building b, Plan p, BMat m, BMat found, int skip)
    {
        var door = b.Openings.FirstOrDefault(o => o.Door);
        if (!door.Door) return;
        StepsAt(w, p, ((int)MathF.Floor(door.Pos.X), (int)MathF.Floor(door.Pos.Y)), ((int)MathF.Round(door.Out.X), (int)MathF.Round(door.Out.Y)), m, skip, found);
    }

    internal static void StepsAt(WorldGen w, Plan p, (int x, int z) d, (int x, int z) o, BMat m, int skip, BMat? found = null)
    {
        if (!w.Cfg.AtLeast("ls-gen-3.1"))
        {
            // ls-gen-3.0 ist seit #18 eingefroren (Code-QS 9.12.): alte Außentreppe unverändert
            int rot0 = RiseRot(-o.x, -o.z);
            for (int k = 0; k < 4; k++)
            {
                int x = d.x + o.x * (k + 1 + skip), z = d.z + o.z * (k + 1 + skip);
                float hmin = MathF.Min(MathF.Min(w.Height(x, z), w.Height(x + 1, z)), MathF.Min(w.Height(x, z + 1), w.Height(x + 1, z + 1)));
                float ground = PreviewPlinth is float pp0 ? p.Yg - pp0 : hmin;
                float top = p.Yg - 0.5f * k;
                if (top - ground < 0.15f) break;
                int y = p.Yg - 1 - k / 2;
                if (p.Cells.ContainsKey((x, y, z))) break;
                Put(p, x, y, z, k % 2 == 0 ? StepHigh : StepLow, m, rot0, Part.Fundament);
                Column(w, p, x, y, z, found ?? m);
            }
            return;
        }
        // Nachtrag R (Lord 8.12. 20:26/20:27): Treppe reicht bis auf den Boden, liegt an, Unterbau gemauert bis ins Gelände.
        // Bis 2 Zellen (1 m) gerade aus der Tür; tiefer: gemauertes Podest vor der Tür und Lauf an der Wand entlang (steht nicht ab).
        BMat under = found is BMat fm && fm != BMat.Beton ? fm : PlinthMat;
        float Ground(int x, int z) => PreviewPlinth is float pp ? p.Yg - pp
            : MathF.Min(MathF.Min(w.Height(x, z), w.Height(x + 1, z)), MathF.Min(w.Height(x, z + 1), w.Height(x + 1, z + 1)));
        int fx = d.x + o.x * (1 + skip), fz = d.z + o.z * (1 + skip);
        bool turn = p.Yg - Ground(fx, fz) > 1.15f && !p.Cells.ContainsKey((fx, p.Yg - 1, fz));
        if (!turn)
        {
            Run(w, p, (fx, fz), o, m, under, 0, 12);
            return;
        }
        // Podest (eine Zelle, gemauert, Oberkante Fußboden), dann Lauf seitlich entlang der Fassade zur tieferen Seite
        Put(p, fx, p.Yg - 1, fz, BShape.Block, under, 0, Part.Fundament);
        Column(w, p, fx, p.Yg - 1, fz, under, 16);
        // Seite wählen, auf der der Lauf am frühesten im Gelände ankommt (Steilkante: nie zur Abbruchseite, sonst endet er in der Luft)
        int Reach((int x, int z) s0, (int x, int z) q)
        {
            for (int k = 0; k < 40; k++)
                if (p.Yg - 0.5f * k - Ground(s0.x + q.x * k, s0.z + q.z * k) < 0.09f) return k;
            return 99;
        }
        var sides = new[] { (o.z, -o.x), (-o.z, o.x) }
            .Where(q => !p.Cells.ContainsKey((fx + q.Item1, p.Yg - 1, fz + q.Item2)))
            .OrderBy(q => Reach((fx + q.Item1, fz + q.Item2), q)).ToList();
        if (sides.Count == 0) return;
        var qd = sides[0];
        Run(w, p, (fx + qd.Item1, fz + qd.Item2), qd, m, under, 0, 40);
    }

    /// <summary>Treppenlauf ab Zelle s in Richtung o (steigt zurück zu s − o), je Zelle 0,5 m, bis die Stufe im Gelände ankommt; Unterbau bis ins Gelände.</summary>
    static void Run(WorldGen w, Plan p, (int x, int z) s, (int x, int z) o, BMat m, BMat under, int k0, int max)
    {
        int rot = RiseRot(-o.x, -o.z);
        for (int k = k0; k < max; k++)
        {
            int x = s.x + o.x * k, z = s.z + o.z * k;
            float hmin = MathF.Min(MathF.Min(w.Height(x, z), w.Height(x + 1, z)), MathF.Min(w.Height(x, z + 1), w.Height(x + 1, z + 1)));
            float ground = PreviewPlinth is float pp ? p.Yg - pp : hmin;
            float top = p.Yg - 0.5f * k;
            if (top - ground < 0.09f) break;                       // Stufe reicht ins Gelände; letzte Steigung (Oberkante − 0,25 − Gelände) bleibt < 0,34 m (MASSSTAB 3.3)
            int y = p.Yg - 1 - k / 2;
            if (p.Cells.ContainsKey((x, y, z))) break;
            Put(p, x, y, z, k % 2 == 0 ? StepHigh : StepLow, m, rot, Part.Fundament);
            Column(w, p, x, y, z, under, 40);
        }
    }

    /// <summary>Test Nachtrag R: größte letzte Steigung (unterer Auftritt der untersten Stufe über dem Gelände davor) sowie größter Spalt unter Stufen (m).</summary>
    public static (float endDrop, float gap) StairCheck(WorldGen w, Plan p)
    {
        float endDrop = 0, gap = 0;
        var steps = p.Cells.Where(kv => kv.Value.Shape == StepHigh || kv.Value.Shape == StepLow).ToList();
        foreach (var (c, cell) in steps)
        {
            float hmin = MathF.Min(MathF.Min(w.Height(c.x, c.z), w.Height(c.x + 1, c.z)), MathF.Min(w.Height(c.x, c.z + 1), w.Height(c.x + 1, c.z + 1)));
            // Unterbau: unterste Zelle der Säule unter der Stufe
            int y = c.y - 1; while (p.Cells.ContainsKey((c.x, y, c.z))) y--;
            gap = MathF.Max(gap, (y + 1) - hmin);
            // Laufende: Nachbar in Laufrichtung (weg vom Haus) ohne Stufe → Oberkante dieser Stufe über Gelände dort
            var dir = (cell.Rot & 3) switch { 0 => (0, -1), 1 => (1, 0), 2 => (0, 1), _ => (-1, 0) };   // fällt entgegen der Steigrichtung
            var n = (c.x + dir.Item1, c.z + dir.Item2);
            if (steps.Any(t => t.Key.x == n.Item1 && t.Key.z == n.Item2)) continue;
            // trf_2_*: zwei Auftritte je Zelle à 0,25 m; die unterste Steigung reicht vom Gelände bis zum unteren Auftritt (Oberkante − 0,25)
            float top = c.y + (cell.Shape == StepHigh ? 1f : 0.5f) - 0.25f;
            float hn = MathF.Min(MathF.Min(w.Height(n.Item1, n.Item2), w.Height(n.Item1 + 1, n.Item2)), MathF.Min(w.Height(n.Item1, n.Item2 + 1), w.Height(n.Item1 + 1, n.Item2 + 1)));
            endDrop = MathF.Max(endDrop, top - hn);
        }
        return (endDrop, gap);
    }

    /// <summary>Drehung für Schräge, Dachplatte, Treppe: steigt bei 0 nach +z, 1 nach −x, 2 nach −z, 3 nach +x.</summary>
    internal static int RiseRot(int dx, int dz) => dz > 0 ? 0 : dx < 0 ? 1 : dz < 0 ? 2 : 3;

    /// <summary>Fundament unter einer Zelle bis ins Gelände (Oberkante = Unterkante von y).</summary>
    internal static void Column(WorldGen w, Plan p, int x, int y, int z, BMat m, int depth = 6)
    {
        float hmin = MathF.Min(MathF.Min(w.Height(x, z), w.Height(x + 1, z)), MathF.Min(w.Height(x, z + 1), w.Height(x + 1, z + 1)));
        int bottom = Math.Clamp((int)MathF.Floor(hmin) - 1, y - depth, y);
        for (int yy = bottom; yy < y; yy++) Put(p, x, yy, z, BShape.Block, m, 0, Part.Fundament);
        p.Ground.Add((x, bottom, z));
    }

    /// <summary>Veranda vor der Haustür (Vorbild: Holzveranda mit Pultdach): Holzdielen auf Bodenhöhe, Pfosten an den Außenecken,
    /// Geländer ringsum außer am Zugang, Pultdach aus flachen Dachplatten (lichte Höhe am Rand 2,23 m, Maßstab M-35), das an Traufe bzw. Giebel anschließt.
    /// Gibt die Tiefe zurück (Zellen).</summary>
    internal static int Porch(WorldGen w, Building b, Plan p, (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) m)
    {
        var door = b.Openings.FirstOrDefault(o => o.Door);
        if (b.Porch <= 0 || !door.Door) return 0;
        int ox = (int)MathF.Round(door.Out.X), oz = (int)MathF.Round(door.Out.Y);
        int dx = (int)MathF.Floor(door.Pos.X), dz = (int)MathF.Floor(door.Pos.Y);
        bool uX = oz != 0;   // Veranda läuft entlang x
        int lo = uX ? p.X0 : p.Z0, hi = uX ? p.X1 : p.Z1, dc = uX ? dx : dz;
        int u0 = p.PorchFull ? lo : Math.Max(lo, dc - 2), u1 = p.PorchFull ? hi : Math.Min(hi, dc + 2), P = b.Porch;   // Vorbild: Veranda über die ganze Fassade
        int rise = RiseRot(-ox, -oz);
        for (int k = 1; k <= P; k++)
            for (int u = u0; u <= u1; u++)
            {
                int x = uX ? u : dx + ox * k, z = uX ? dz + oz * k : u;
                Put(p, x, p.Yg - 1, z, BShape.Block, BMat.Holz, 0, Part.Fundament);   // Dielen
                Column(w, p, x, p.Yg - 1, z, PlinthMat);   // Verandapfeiler gemauert (Lords Vorbilder: Ziegel-/Bruchsteinpfeiler)
                bool post = k == P && (u == u0 || u == u1 || (u1 - u0 > 6 && (u - u0) % 4 == 0 && u1 - u >= 2 && Math.Abs(u - dc) >= 1));
                if (post)
                {
                    Put(p, x, p.Yg, z, BShape.Saeule, BMat.Holz, 0, Part.Stuetze);
                    Put(p, x, p.Yg + 1, z, BShape.Saeule, BMat.Holz, 0, Part.Stuetze);
                }
                else if (k == P && u != dc) Put(p, x, p.Yg, z, Railing, BMat.Holz, uX ? 0 : 1, Part.Gelaender);
                else if (k < P && (u == u0 || u == u1)) Put(p, x, p.Yg, z, Railing, BMat.Holz, uX ? 1 : 0, Part.Gelaender);
                // Pultdach: steigt zur Wand, oben bündig mit der Wandkrone (Traufe 3,0 m)
                // Maßstab M-35: Unterkante am Rand ≥ 2,20 m (Traufregel M-20) → Platten ab 2,5 m, Neigung 14° (2 Zellen) bzw. 27° (1 Zelle)
                var plate = P == 1 ? Plate(4, 8) : k == 1 ? Plate(6, 8) : Plate(4, 6);
                Put(p, x, p.Yg + 2, z, plate, m.roof, rise, Part.Vordach);
                if (post) p.Extra.Add(((x, p.Yg + 2, z), new Cell(PostTop, BMat.Holz, PostTopRot, Part.Stuetze)));   // Pfostenkopf bis unter die Platte
            }
        return P;
    }

    /// <summary>Anbau mit Pultdach an einem Giebelende (Schuppen/Abstellraum, Vorbild 7 Days): 4 Zellen breit, 3 tief, bündig mit einer
    /// Längsfassade, eigene Tür außen, Pultdach steigt zum Haus. Anschluss an die Hauswand mit Wand-T-Stößen. Eine Kiste innen.</summary>
    internal static void Annex(WorldGen w, Building b, Plan p, (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) m, Rng r)
    {
        if (!Wing(w, b, p, m, r, b.AnnexSide, 3, new[] { 4, 3, 5 }, false)) b.AnnexSide = -1;
    }

    /// <summary>Garage an einem Giebelende (Lord 7.12.: Garagen an manchen Häusern): 6 Zellen lang, 4 tief (3 m licht), bündig mit der
    /// Hausfront, Tor 3 × 2 m zur Straßenseite (5,75 m lichte Fahrlänge, Maßstab M-36), Pultdach. Nur an Seiten quer zur Haustür.</summary>
    internal static void Garage(WorldGen w, Building b, Plan p, (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) m, Rng r)
    {
        if (!Wing(w, b, p, m, r, b.GarageSide, 4, new[] { 6 }, true)) b.GarageSide = -1;   // Maßstab M-36: 6 m Fahrlänge, Tor nur zur Front
    }

    /// <summary>Flügel an einer Seite ohne Haustür (Giebel- oder Traufseite): Seitenwände, Außenwand, Ecken, T-Stöße an der Hauswand, Betonboden, Pultdach, Tür oder Tor, Stufe.</summary>
    internal static bool Wing(WorldGen w, Building b, Plan p, (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) m, Rng r, int side, int depth, int[] lens, bool garage)
    {
        bool uX = side is 0 or 2;                     // Giebelwand läuft entlang x
        int s = side is 1 or 2 ? 1 : -1;              // nach außen
        int bE = side switch { 0 => p.Z0, 2 => p.Z1, 1 => p.X1, _ => p.X0 };
        int lo = uX ? p.X0 : p.Z0, hi = uX ? p.X1 : p.Z1;
        (int x, int z) C(int u, int k) => uX ? (u, bE + s * k) : (bE + s * k, u);
        bool Open(int u) { var c = C(u, 0); return b.Openings.Any(o => (int)MathF.Floor(o.Pos.X) == c.x && (int)MathF.Floor(o.Pos.Y) == c.z); }
        // Garage bündig mit der Hausfront (Türseite), sonst zufällige Ecke
        bool front = garage && b.DoorSide != side && b.DoorSide != (side + 2) % 4;
        if (garage && !front) return false;
        int frontU = b.DoorSide switch { 0 => p.Z0, 2 => p.Z1, 1 => p.X1, _ => p.X0 };
        int uC = front ? frontU : r.Chance(0.5) ? lo : hi, su = uC == lo ? 1 : -1, uJ = int.MinValue;
        foreach (int len in lens)
        {
            int j = uC + su * len;
            if (j < lo || j > hi || (j > lo && j < hi && Open(j))) continue;
            uJ = j; break;
        }
        if (uJ == int.MinValue) return false;
        int uMin = Math.Min(uC, uJ), uMax = Math.Max(uC, uJ), uMid = uC + su * (Math.Abs(uJ - uC) / 2);
        int minX = uX ? uMin : Math.Min(bE + s, bE + depth * s), maxX = uX ? uMax : Math.Max(bE + s, bE + depth * s);
        int minZ = uX ? Math.Min(bE + s, bE + depth * s) : uMin, maxZ = uX ? Math.Max(bE + s, bE + depth * s) : uMax;
        // an der Traufseite: Dachüberstand im Flügel entfällt (der Flügel schließt unter der Traufe an)
        for (int u = uMin; u <= uMax; u++) { var c = C(u, 1); if (p.Cells.TryGetValue((c.x, p.Yg + StoreyCells - 1, c.z), out var e) && e.Part == Part.Dach) p.Cells.Remove((c.x, p.Yg + StoreyCells - 1, c.z)); }
        // Boden: Beton, Oberkante = Hausboden
        for (int u = uMin; u <= uMax; u++)
            for (int k = 1; k <= depth; k++) { var c = C(u, k); Put(p, c.x, p.Yg - 1, c.z, BShape.Block, m.found, 0, Part.Fundament); Column(w, p, c.x, p.Yg - 1, c.z, m.found); }
        int rotU = uX ? 0 : 1, rotO = uX ? 1 : 0;
        // T-Stoß: Steg (Drehung 0 nach +z, 1 −x, 2 −z, 3 +x)
        int Stem(int dx, int dz) => dz > 0 ? 0 : dx < 0 ? 1 : dz < 0 ? 2 : 3;
        for (int y = p.Yg; y < p.Yg + StoreyCells; y++)
        {
            int dy = y - p.Yg;
            for (int u = uMin + 1; u < uMax; u++)
            {
                var c = C(u, depth);
                if (!front && (garage ? dy < 3 && Math.Abs(u - uMid) <= 1 : dy < 2 && u == uMid)) continue;   // Tür bzw. Tor 3 Zellen
                Put(p, c.x, y, c.z, WallMid, m.wall, rotU, Part.Wand);
            }
            foreach (int u in new[] { uC, uJ })
                for (int k = 1; k < depth; k++)
                {
                    // Garagentor in der Hausfront 3 × 3 ganze Blöcke ohne Sturz (Lord 8.12.: Öffnungen wie 7 Days, Maßstab M-39); Pultdach liegt darüber ab 3,0 m
                    if (front && u == uC) continue;
                    var c = C(u, k);
                    Put(p, c.x, y, c.z, WallMid, m.wall, rotO, Part.Wand);
                }
            foreach (int u in new[] { uC, uJ })
            {
                var c = C(u, depth);
                Put(p, c.x, y, c.z, WallCorner, m.wall, c.x == minX ? (c.z == minZ ? 0 : 3) : (c.z == minZ ? 1 : 2), Part.Ecke);
            }
            // Anschlüsse an die Hauswand: innen T-Stoß mit Steg nach außen, an einer Hausecke T-Stoß mit Steg ins Haus
            foreach (int u in new[] { uC, uJ })
            {
                var c = C(u, 0);
                bool corner = u == lo || u == hi;
                int into = u == lo ? 1 : -1;
                int rot = corner ? (uX ? Stem(into, 0) : Stem(0, into)) : (uX ? Stem(0, s) : Stem(s, 0));
                Put(p, c.x, y, c.z, WallT, m.wall, rot, Part.Ecke);
            }
        }
        // Pultdach, steigt zum Haus (Anbau 3 Zellen 7°, Garage 4 Zellen 7°)
        int rise = RiseRot(uX ? 0 : -s, uX ? -s : 0);
        for (int u = uMin; u <= uMax; u++)
            for (int k = 1; k <= depth; k++) { var c = C(u, k); Put(p, c.x, p.Yg + StoreyCells, c.z, Plate(depth - k, depth + 1 - k), m.roof, rise, Part.Dach); }
        if (!front) { var dc = C(uMid, depth); StepsAt(w, p, dc, uX ? (0, s) : (s, 0), PlinthMat, 0, PlinthMat); }
        else for (int k = 1; k < depth; k++)
        {
            // Garagentor: flache Einfahrtsrampe statt Stufen, wo das Gelände knapp unter dem Boden liegt (Nachtrag H: kein Plattenrand vor dem Tor)
            var gc = C(uC, k); var o = uX ? (-su, 0) : (0, -su);
            int rx = gc.x + o.Item1, rz = gc.z + o.Item2;
            float hmin = MathF.Min(MathF.Min(w.Height(rx, rz), w.Height(rx + 1, rz)), MathF.Min(w.Height(rx, rz + 1), w.Height(rx + 1, rz + 1)));
            float ground = PreviewPlinth is float pp ? p.Yg - pp : hmin;
            if (p.Yg - ground <= 0.2f && !p.Cells.ContainsKey((rx, p.Yg - 1, rz)))   // Rampe nur fast bündig (Ober-QS: Betonkante ≤ 0,20 m), sonst gemauerte Stufen
            {
                Put(p, rx, p.Yg - 1, rz, Plate(4, 8), m.found, RiseRot(-o.Item1, -o.Item2), Part.Fundament);
                Column(w, p, rx, p.Yg - 1, rz, m.found);
            }
            else StepsAt(w, p, gc, (o.Item1, o.Item2), PlinthMat, 0, PlinthMat);
        }
        if (front && b.State != PoiState.Ruine)
        {
            // Sektionaltor als Blatt in der Torebene (Bau/Welt R52 P2: Garage ohne Tor); gut erhalten halb hochgezogen (fluchtartig verlassen)
            float lift = b.State == PoiState.Intakt ? 1.2f : 0f, kc0 = bE + s * (depth / 2f) + 0.5f, uc0 = uC + 0.5f;
            float hgt = StoreyCells - lift - 0.04f, cy = p.Yg + lift + hgt / 2 + 0.02f, len = depth - 1 - 0.04f;
            var c = uX ? new Vector3(uc0, cy, kc0) : new Vector3(kc0, cy, uc0);
            var sz = uX ? new Vector3(0.06f, hgt, len) : new Vector3(len, hgt, 0.06f);
            p.Props.Add((c, sz, "Garagentor", Mat.Steel));
        }
        var kc = C(uJ - su, depth - 1);
        if (b.State != PoiState.Ruine) p.ExtraCrates.Add((new Vector3(kc.x + 0.5f, p.Yg, kc.z + 0.5f), "werkstatt"));
        return true;
    }

    /// <summary>Trennwände auf Zellmitten mit einem Durchgang (1 × 2 Zellen) je Wand.</summary>
    internal static void InnerWalls(Building b, Plan p, BMat m)
    {
        for (int k = 0; k < b.Cuts.Length; k++)
        {
            int cut = (int)MathF.Floor(b.Cuts[k]), door = (int)MathF.Floor(b.InnerDoor[k]);
            for (int y = p.Yg; y < p.Yg + StoreyCells; y++)
            {
                if (b.CutX)
                    for (int z = p.Z0 + 1; z < p.Z1; z++) { if (z == door && y < p.Yg + 2) continue; Put(p, cut, y, z, BShape.Wand, m, 1, Part.Innenwand); }
                else
                    for (int x = p.X0 + 1; x < p.X1; x++) { if (x == door && y < p.Yg + 2) continue; Put(p, x, y, cut, BShape.Wand, m, 0, Part.Innenwand); }
            }
        }
    }

    /// <summary>Satteldach aus Schrägen, Ortgang und Traufe aus Katalog-Dachplatten wie im Schaubild Haus (BlockShowcase.House, Bau/Welt-QS):
    /// Traufe = Dachplatte über der Wand + Dachüberstand dpu (halbe Zelle, Stirnbrett) davor, Ortgang = Dachplatten über den Giebelwänden
    /// (0,375 m Überstand). Unter jedem Zellübergang ein Zwickel dpz, damit die Untersicht glatt durchläuft (keine Treppenstufen).
    /// Giebel aus Viertelwänden mittig, darunter die Decke.</summary>
    internal static void GableRoof(Plan p, int y0, (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) m, bool chimney)
    {
        for (int x = p.X0 + 1; x < p.X1; x++)
            for (int z = p.Z0 + 1; z < p.Z1; z++) Put(p, x, y0, z, BShape.Platte, m.ceiling, 0, Part.Decke);
        bool ridgeZ = RidgeZ(p);
        int a0 = ridgeZ ? p.X0 : p.Z0, a1 = ridgeZ ? p.X1 : p.Z1;   // quer zum First
        int b0 = ridgeZ ? p.Z0 : p.X0, b1 = ridgeZ ? p.Z1 : p.X1;   // längs des Firsts
        (int, int, int) K(int a, int y, int bb) => ridgeZ ? (a, y, bb) : (bb, y, a);
        void P(int a, int y, int bb, BShape s, BMat mm, int rot, Part part) { var k = K(a, y, bb); Put(p, k.Item1, k.Item2, k.Item3, s, mm, rot, part); }
        void E(int a, int y, int bb, BShape s, BMat mm, int rot, Part part) => p.Extra.Add((K(a, y, bb), new Cell(s, mm, rot, part)));
        // Schräge steigt bei Drehung 0 nach +z, 1 nach −x, 2 nach −z, 3 nach +x
        int rotLow = ridgeZ ? 3 : 0, rotHigh = ridgeZ ? 1 : 2, rotFirst = ridgeZ ? 1 : 0;
        // Viertelplatte am Zellboden, halbe Tiefe zur Hausmitte (q_r8_r2_r4 liegt bei Drehung 0 an −z): schließt innen den Streifen zwischen Wand und Decke
        int inLow = StripRot(ridgeZ ? 1 : 2), inHigh = StripRot(ridgeZ ? 3 : 0), inB0 = StripRot(ridgeZ ? 2 : 1), inB1 = StripRot(ridgeZ ? 0 : 3);
        // Traufe: Dachüberstand vor der Wand und Zwickel unter der untersten Dachplatte, über die ganze Länge samt Ortgang
        for (int bb = b0; bb <= b1; bb++)
        {
            P(a0 - 1, y0 - 1, bb, EaveOver, m.roof, rotLow, Part.Dach);
            P(a1 + 1, y0 - 1, bb, EaveOver, m.roof, rotHigh, Part.Dach);
            E(a0, y0 - 1, bb, Gusset, m.roof, rotLow, Part.Dach);
            E(a1, y0 - 1, bb, Gusset, m.roof, rotHigh, Part.Dach);
        }
        for (int k = 0; ; k++)
        {
            int l = a0 + k, h = a1 - k, y = y0 + k;
            if (l > h) break;
            bool nextPlates = l + 2 <= h;   // nächste Reihe sind noch Dachplatten (kein First)
            for (int bb = b0; bb <= b1; bb++)
            {
                if (l == h) { P(l, y, bb, BShape.Dachfirst, m.roof, rotFirst, Part.Dach); continue; }
                bool verge = bb == b0 || bb == b1;
                // Ortgang und Traufe als Dachplatte (0,25 m), im Dachraum Schrägen
                var slope = verge || k == 0 ? RoofPlate : BShape.Schraege;
                P(l, y, bb, slope, m.roof, rotLow, Part.Dach);
                P(h, y, bb, slope, m.roof, rotHigh, Part.Dach);
                // Zwickel am Ortgang unter der nächsthöheren Platte (Untersicht glatt)
                if (verge && nextPlates) { E(l + 1, y, bb, Gusset, m.roof, rotLow, Part.Dach); E(h - 1, y, bb, Gusset, m.roof, rotHigh, Part.Dach); }
                if (k == 0 && !verge) { E(l, y, bb, CeilStrip, m.ceiling, inLow, Part.Decke); E(h, y, bb, CeilStrip, m.ceiling, inHigh, Part.Decke); }
            }
            // Giebeldreiecke unter den Ortgangplatten (schließen die Treppenstufen des Giebels), mittig in Wandstärke ¼
            foreach (int bb in new[] { b0, b1 })
            {
                if (l == h) E(l, y, bb, GableTop, m.wall, ridgeZ ? 0 : 1, Part.Giebel);
                else { E(l, y, bb, GableWall, m.wall, GableRot(ridgeZ ? 0 : 1), Part.Giebel); E(h, y, bb, GableWall, m.wall, GableRot(ridgeZ ? 2 : 3), Part.Giebel); }
            }
            // Giebel an beiden Stirnseiten unter der Schräge
            for (int a = l + 1; a < h; a++)
            {
                P(a, y, b0, WallMid, m.wall, ridgeZ ? 0 : 1, Part.Giebel);
                P(a, y, b1, WallMid, m.wall, ridgeZ ? 0 : 1, Part.Giebel);
                // Deckenstreifen innen zwischen Giebelwand und Decke (nur zur Hausmitte, außen kein Gesims)
                if (k == 0) { E(a, y, b0, CeilStrip, m.ceiling, inB0, Part.Decke); E(a, y, b1, CeilStrip, m.ceiling, inB1, Part.Decke); }
            }
        }
        if (chimney) Chimney(p, y0);
    }

    /// <summary>Schornstein aus Ziegel (Katalog „schornstein“) über dem First nahe einer Giebelwand, mit Abdeckplatte.</summary>
    internal static void Chimney(Plan p, int y0)
    {
        bool ridgeZ = RidgeZ(p);
        int a0 = ridgeZ ? p.X0 : p.Z0, a1 = ridgeZ ? p.X1 : p.Z1, b0 = ridgeZ ? p.Z0 : p.X0;
        int am = (a0 + a1) / 2, top = y0 + (a1 - a0) / 2;
        for (int y = y0 + 1; y <= top + 1; y++) { var k = ridgeZ ? (am, y, b0 + 1) : (b0 + 1, y, am); Put(p, k.Item1, k.Item2, k.Item3, BShape.Schornstein, BMat.Ziegel, 0, Part.Dach); }
        var c = ridgeZ ? (am, top + 2, b0 + 1) : (b0 + 1, top + 2, am);
        Put(p, c.Item1, c.Item2, c.Item3, BShape.Platte, BMat.Beton, 0, Part.Dach);
    }

    /// <summary>First über der langen Seite, bei RidgeAcross quer dazu (Giebel zur Langseite).</summary>
    internal static bool RidgeZ(Plan p) => ((p.X1 - p.X0) <= (p.Z1 - p.Z0)) ^ p.RidgeAcross;

    /// <summary>Schornstein auf dem Flachdach: zwei Zellen über der Decke nahe einer Ecke, mit Abdeckplatte.</summary>
    internal static void FlatChimney(Plan p, int y0)
    {
        int x = p.X0 + 2, z = p.Z1 - 2;
        for (int y = y0 + 1; y <= y0 + 2; y++) Put(p, x, y, z, BShape.Schornstein, BMat.Ziegel, 0, Part.Dach);
        Put(p, x, y0 + 3, z, BShape.Platte, BMat.Beton, 0, Part.Dach);
    }

    /// <summary>Flachdach: Decke als Platte, ringsum eine Attika aus vollen Blöcken.</summary>
    internal static void FlatRoof(Plan p, int y0, (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) m, BMat? parapet = null)
    {
        for (int x = p.X0; x <= p.X1; x++)
            for (int z = p.Z0; z <= p.Z1; z++)
            {
                bool edge = x == p.X0 || x == p.X1 || z == p.Z0 || z == p.Z1;
                if (edge) Put(p, x, y0, z, BShape.Block, parapet ?? m.roof, 0, Part.Dach);
                else Put(p, x, y0, z, BShape.Platte, m.ceiling, 0, Part.Decke);
            }
    }

    /// <summary>Tankstelle: Vorplatz aus Beton, Vordach aus Blech auf Stahlstützen (4 m lichte Höhe), Zapfinseln mit Zapfsäulen.</summary>
    internal static void Canopy(WorldGen w, Building b, Plan p, Rng r)
    {
        if (b.Lot.Size == Vector2.Zero) return;
        int lx0 = (int)MathF.Round(b.Lot.Position.X - 0.5f), lz0 = (int)MathF.Round(b.Lot.Position.Y - 0.5f);
        int lx1 = lx0 + (int)b.Lot.Size.X, lz1 = lz0 + (int)b.Lot.Size.Y;
        // Vorplatz: Teil des Grundstücks vor dem Verkaufsraum
        int fx0 = lx0, fz0 = lz0, fx1 = lx1, fz1 = lz1;
        switch (b.DoorSide)
        {
            case 0: fz1 = p.Z0 - 1; break;
            case 2: fz0 = p.Z1 + 1; break;
            case 1: fx0 = p.X1 + 1; break;
            default: fx1 = p.X0 - 1; break;
        }
        if (fx1 - fx0 < 4 || fz1 - fz0 < 4) return;
        // Vorplatz als Fundament (Oberkante = Boden)
        for (int x = fx0; x <= fx1; x++)
            for (int z = fz0; z <= fz1; z++)
            {
                float hmin = MathF.Min(MathF.Min(w.Height(x, z), w.Height(x + 1, z)), MathF.Min(w.Height(x, z + 1), w.Height(x + 1, z + 1)));
                int bottom = Math.Clamp((int)MathF.Floor(hmin) - 1, p.Yg - 7, p.Yg - 1);
                for (int y = bottom; y <= p.Yg - 1; y++) Put(p, x, y, z, BShape.Block, BMat.Beton, 0, Part.Fundament);
                p.Ground.Add((x, bottom, z));
            }
        // Vordach mit 1 m Abstand zum Rand
        int cx0 = fx0 + 1, cx1 = fx1 - 1, cz0 = fz0 + 1, cz1 = fz1 - 1;
        int roofY = p.Yg + 4;
        var posts = new List<(int x, int z)>();
        int nx = Math.Max(1, (cx1 - cx0 + 4) / 5), nz = Math.Max(1, (cz1 - cz0 + 4) / 5);
        for (int i = 0; i <= nx; i++)
            for (int k = 0; k <= nz; k++)
                posts.Add((cx0 + 1 + (cx1 - cx0 - 2) * i / nx, cz0 + 1 + (cz1 - cz0 - 2) * k / nz));
        foreach (var (x, z) in posts)
            for (int y = p.Yg; y < roofY; y++) Put(p, x, y, z, BShape.Saeule, BMat.Stahl, 0, Part.Stuetze);
        for (int x = cx0; x <= cx1; x++)
            for (int z = cz0; z <= cz1; z++) Put(p, x, roofY, z, BShape.Platte, BMat.Blech, 0, Part.Vordach);
        // Blende rundum (Balken an der Oberkante der Randzellen darunter)
        for (int x = cx0; x <= cx1; x++) { Put(p, x, roofY - 1, cz0, BShape.Balken, BMat.Blech, 0, Part.Vordach); Put(p, x, roofY - 1, cz1, BShape.Balken, BMat.Blech, 0, Part.Vordach); }
        for (int z = cz0 + 1; z < cz1; z++) { Put(p, cx0, roofY - 1, z, BShape.Balken, BMat.Blech, 1, Part.Vordach); Put(p, cx1, roofY - 1, z, BShape.Balken, BMat.Blech, 1, Part.Vordach); }
        foreach (var (x, z) in posts) Put(p, x, roofY - 1, z, BShape.Saeule, BMat.Stahl, 0, Part.Stuetze);
        // Zapfinseln quer zur Zufahrt, je Insel zwei Zapfsäulen
        bool alongX = b.DoorSide is 0 or 2;
        int islands = Math.Clamp(((alongX ? cx1 - cx0 : cz1 - cz0) - 2) / 4, 1, 3);
        int mid = alongX ? (cz0 + cz1) / 2 : (cx0 + cx1) / 2;
        for (int i = 0; i < islands; i++)
        {
            int a = (alongX ? cx0 : cz0) + 2 + i * 4 + (((alongX ? cx1 - cx0 : cz1 - cz0) - 2 - islands * 4) / 2);
            for (int d = -1; d <= 1; d++)
            {
                int x = alongX ? a : mid + d, z = alongX ? mid + d : a;
                if (posts.Contains((x, z))) continue;
                Put(p, x, p.Yg, z, BShape.Halbblock, BMat.Beton, 0, Part.Insel);
            }
            var pc = alongX ? new Vector3(a + 0.5f, p.Yg + 0.5f, mid + 0.5f) : new Vector3(mid + 0.5f, p.Yg + 0.5f, a + 0.5f);
            foreach (var (c, sz, mat) in PumpParts(pc, alongX)) p.Props.Add((c, sz, "Zapfsäule", mat));
        }
    }

    /// <summary>Zapfsäule aus Teilen (Bild-QS: kein glatter Kasten): Sockel, Gehäuse, Anzeigeband mit Scheiben, Kopf, Zapfpistolen in
    /// Halterungen und Schläuche auf beiden Seiten. at = Mitte Oberkante Zapfinsel; acrossX = Bedienseiten zeigen nach ±x.</summary>
    public const float EfeuBreite = 2.6f, EfeuHoehe = 4.4f;   // Efeumatte efeu_wand (Breite änderbar per "efeu_wand:<breite>")

    public static List<(Vector3 c, Vector3 s, Mat m)> PumpParts(Vector3 at, bool acrossX)
    {
        var res = new List<(Vector3, Vector3, Mat)>();
        // u = entlang der Insel, v = zur Bedienseite
        void P(float u, float v, float y0, float su, float sv, float sy, Mat m)
            => res.Add((at + (acrossX ? new Vector3(v, y0 + sy / 2, u) : new Vector3(u, y0 + sy / 2, v)), acrossX ? new Vector3(sv, sy, su) : new Vector3(su, sy, sv), m));
        P(0, 0, 0, 0.62f, 0.42f, 0.1f, Mat.Concrete);            // Sockel
        // Bild-QS R3 P1: Front las sich als schwarzer Kasten → helles Gehäuse (Putz), nur Anzeigefeld und Schläuche dunkel
        P(0, 0, 0.1f, 0.52f, 0.32f, 0.85f, Mat.Plaster);         // Gehäuse
        P(0, 0, 0.95f, 0.46f, 0.28f, 0.4f, Mat.Plaster);         // Anzeigeband
        foreach (int sv in new[] { -1, 1 })
        {
            P(0, sv * 0.16f, 1.06f, 0.30f, 0.02f, 0.16f, Mat.Roof);                // Anzeige (Zählwerk)
            P(0, sv * 0.1475f, 1.0f, 0.38f, 0.015f, 0.3f, Mat.Steel);            // Anzeigerahmen
            P(0, sv * 0.165f, 0.35f, 0.4f, 0.02f, 0.35f, Mat.Plaster);           // Wartungsklappe (vorstehend)
            P(0, sv * 0.18f, 0.5f, 0.12f, 0.02f, 0.03f, Mat.Steel);              // Griff
            foreach (int su in new[] { -1, 1 })
            {
                P(su * 0.2f, sv * 0.2f, 0.92f, 0.08f, 0.08f, 0.16f, Mat.Steel);    // Halterung mit Zapfpistole
                P(su * 0.2f, sv * 0.26f, 0.98f, 0.05f, 0.08f, 0.05f, Mat.Roof);    // Zapfpistole
                P(su * 0.27f, sv * 0.18f, 0.45f, 0.035f, 0.035f, 1.15f, Mat.Roof); // Schlauch
            }
        }
        P(0, 0, 1.35f, 0.62f, 0.38f, 0.35f, Mat.Facade);         // Kopf
        P(0, 0, 1.7f, 0.66f, 0.42f, 0.04f, Mat.Steel);           // Abdeckung
        return res;
    }

    /// <summary>Koffer oder Reisetasche aus Teilen (fluchtartig verlassen): Schale, Mittelnaht, Griff, Füße bzw. Tasche mit Riemen.</summary>
    // Bild-QS R4 P2: Koffer nicht mehr rote Kästen (Dachmaterial), sondern Stoffbezug mit Stahlrahmen, Tasche mit Lederriemen
    public static List<(Vector3 c, Vector3 s, Mat m)> LuggageParts(Vector3 at, bool suitcase, bool turned)
    {
        var res = new List<(Vector3, Vector3, Mat)>();
        void P(float x, float z, float y0, float sx, float sz, float sy, Mat m)
            => res.Add((at + (turned ? new Vector3(z, y0 + sy / 2, x) : new Vector3(x, y0 + sy / 2, z)), turned ? new Vector3(sz, sy, sx) : new Vector3(sx, sy, sz), m));
        if (suitcase)
        {
            // liegender Hartschalenkoffer 0,7 × 0,45 × 0,25 m
            P(0, 0, 0.03f, 0.7f, 0.45f, 0.11f, Mat.Carpet);
            P(0, 0, 0.14f, 0.71f, 0.46f, 0.02f, Mat.Steel);   // Naht mit Rahmen
            P(0, 0, 0.16f, 0.7f, 0.45f, 0.1f, Mat.Carpet);
            P(0.36f, 0, 0.1f, 0.025f, 0.16f, 0.03f, Mat.Steel); // Griff an der Schmalseite
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) P(sx * 0.3f, sz * 0.18f, 0, 0.05f, 0.05f, 0.03f, Mat.Steel);
        }
        else
        {
            // Reisetasche 0,5 × 0,3 × 0,3 m mit Bodenleiste und Tragriemen
            P(0, 0, 0, 0.5f, 0.3f, 0.04f, Mat.Carpet);
            P(0, 0, 0.04f, 0.5f, 0.3f, 0.24f, Mat.Carpet);
            P(0, 0, 0.28f, 0.44f, 0.24f, 0.03f, Mat.Carpet);
            foreach (int sx in new[] { -1, 1 }) P(sx * 0.1f, 0, 0.31f, 0.03f, 0.2f, 0.06f, Mat.Wood);
            P(0, 0, 0.34f, 0.23f, 0.03f, 0.03f, Mat.Wood);
        }
        return res;
    }

    // ------------------------------------------------------------------ Zustände

    internal static bool Above(Part part) => part is Part.Wand or Part.Ecke or Part.Fensterbank or Part.Fenster or Part.Innenwand or Part.Decke or Part.Dach or Part.Giebel or Part.Vordach or Part.Stuetze or Part.Gelaender;

    internal static void Remove(Plan p, (int x, int y, int z) c, Rng r, float rubble)
    {
        if (!p.Cells.TryGetValue(c, out var cell)) return;
        p.Cells.Remove(c);
        p.Removed++;
        if (r.Chance(rubble)) AddRubble(p, c, r, cell.Part is Part.Decke or Part.Fundament ? WallMat(p) : cell.Mat);   // Bild-QS: kein heller Betonschutt aus der Decke
    }

    internal static void AddRubble(Plan p, (int x, int y, int z) c, Rng r, BMat m)
    {
        var key = r.Chance(0.7) ? $"ru_s_{r.Int(1, 13)}" : $"ru_b_{r.Int(1, 7)}";
        int id = Blocks.Find(key);
        if (id < 0) return;
        p.Rubble.Add((c.x, c.z, (BShape)id, r.Int(0, 4), m));
    }

    /// <summary>Freie Bodenfläche im Erdgeschoss: ganz in einem Raum, keine Wandzelle, kein Möbel, keine Kiste, kein Requisit,
    /// Tür-Innenpunkt und Innentürdurchgänge bleiben frei (Durchgang 1,4 m).</summary>
    internal static bool FreeFloor(Building b, Plan p, Rect2 q)
    {
        bool inRoom = false;
        for (int k = 0; k < b.RoomCount && !inRoom; k++) inRoom = b.RoomRect(k).Grow(0.01f).Encloses(q);
        if (!inRoom) return false;
        for (int x = (int)MathF.Floor(q.Position.X); x < (int)MathF.Ceiling(q.End.X); x++)
            for (int z = (int)MathF.Floor(q.Position.Y); z < (int)MathF.Ceiling(q.End.Y); z++)
            {
                if (p.Cells.TryGetValue((x, p.Yg, z), out var cell) && cell.Part is Part.Wand or Part.Ecke or Part.Innenwand or Part.Fensterbank or Part.Insel) return false;   // Insel: Einbauten der Bau-Threads (Regal, Tresen); 3.0-Häuser haben innen keine
                for (int k = 0; k < b.Cuts.Length; k++)
                {
                    int cut = (int)MathF.Floor(b.Cuts[k]), door = (int)MathF.Floor(b.InnerDoor[k]);
                    int a = b.CutX ? x : z, c = b.CutX ? z : x;
                    if (Math.Abs(a - cut) <= 1 && c == door) return false;
                }
            }
        foreach (var f in b.Furniture) if (f.Rect.Grow(0.15f).Intersects(q)) return false;
        foreach (var (pos, _) in b.Crates) if (new Rect2(pos - new Vector2(0.6f, 0.6f), new Vector2(1.2f, 1.2f)).Intersects(q)) return false;
        foreach (var (pos, _) in p.ExtraCrates) if (new Rect2(new Vector2(pos.X, pos.Z) - new Vector2(0.6f, 0.6f), new Vector2(1.2f, 1.2f)).Intersects(q)) return false;
        foreach (var o in b.Openings.Where(o => o.Door)) if (new Rect2(o.Inside - new Vector2(0.7f, 0.7f), new Vector2(1.4f, 1.4f)).Intersects(q)) return false;
        if (p.HasShaft && p.HoleRect.Grow(0.4f).Intersects(q)) return false;   // Kellerdecke ist begehbar, nur die Öffnung frei halten
        foreach (var (c, sz, _, _) in p.Props) if (new Rect2(new Vector2(c.X - sz.X / 2, c.Z - sz.Z / 2), new Vector2(sz.X, sz.Z)).Grow(0.05f).Intersects(q)) return false;
        return true;
    }

    /// <summary>Freien Platz der Größe sz suchen (Mitte), zuerst im größten Raum.</summary>
    internal static Vector2? FindFloor(Building b, Plan p, Vector2 sz, Rng r, int tries = 40)
    {
        var rooms = Enumerable.Range(0, b.RoomCount).OrderByDescending(k => b.RoomRect(k).Area).ToList();
        for (int t = 0; t < tries; t++)
        {
            var room = b.RoomRect(rooms[t * rooms.Count / tries]);
            float mx = room.Size.X - sz.X, mz = room.Size.Y - sz.Y;
            if (mx < 0 || mz < 0) continue;
            var c = room.Position + sz / 2 + new Vector2((float)r.Next() * mx, (float)r.Next() * mz);
            if (FreeFloor(b, p, new Rect2(c - sz / 2, sz))) return c;
        }
        return null;
    }

    /// <summary>Wohnhaus und Hütte: Esstisch mit Stühlen, wo der Generator keinen Tisch gestellt hat (Bau/Welt + Bild-QS R3: Haus innen leer).
    /// Gut erhalten: gedeckt, ein Stuhl zurückgeschoben (fluchtartig verlassen). Zerstört: ohne Gedeck, ein Stuhl fehlt.</summary>
    internal static void DiningSet(Building b, Plan p, Rng r)
    {
        if (!b.Enterable || b.Kind is not (BuildingKind.House or BuildingKind.Hut) || p.State == PoiState.Ruine) return;
        if (b.Furniture.Any(f => f.Name == "Tisch")) return;
        bool alongX = r.Chance(0.5);
        var tbl = alongX ? new Vector2(1.2f, 0.8f) : new Vector2(0.8f, 1.2f);
        var area = tbl + (alongX ? new Vector2(0, 1.3f) : new Vector2(1.3f, 0));   // Stühle an den Längsseiten
        if (FindFloor(b, p, area, r) is not Vector2 c) return;
        var rect = new Rect2(c - tbl / 2, tbl);
        foreach (var (pc, sz, m) in PoiFurniture.Parts(new Furniture(rect, 0.75f, "Tisch"), b.Interior, p.Yg, false)) p.Props.Add((pc, sz, "Tisch", m));
        var side = alongX ? new Vector2(0, 1) : new Vector2(1, 0);
        var along = alongX ? new Vector2(1, 0) : new Vector2(0, 1);
        int i = 0;
        foreach (int sd in new[] { -1, 1 })
            foreach (float u in new[] { -0.3f, 0.3f })
            {
                i++;
                if (p.State == PoiState.Zerstoert && i == 2) continue;
                bool pushed = p.State == PoiState.Intakt && i == 3;   // zurückgeschoben
                var at = c + along * u + side * sd * (0.55f + (pushed ? 0.3f : 0f));
                foreach (var (pc, sz, m) in PoiFurniture.Chair(new Vector3(at.X, p.Yg, at.Y), -side * sd)) p.Props.Add((pc, sz, "Stuhl", m));
            }
        if (p.State != PoiState.Intakt) return;
        // Gedeck: Teller, Becher, Flasche, ein Topf in der Mitte
        float top = p.Yg + 0.75f;
        foreach (int sd in new[] { -1, 1 })
            foreach (float u in new[] { -0.3f, 0.3f })
            {
                var at = c + along * u + side * sd * 0.22f;
                p.Props.Add((new Vector3(at.X, top + 0.01f, at.Y), new Vector3(0.22f, 0.02f, 0.22f), "Teller", Mat.Plaster));
                var cup = at + along * 0.15f - side * sd * 0.08f;
                if (r.Chance(0.6)) p.Props.Add((new Vector3(cup.X, top + 0.05f, cup.Y), new Vector3(0.07f, 0.1f, 0.07f), "Becher", Mat.Plaster));
            }
        p.Props.Add((new Vector3(c.X, top + 0.08f, c.Y), new Vector3(0.24f, 0.16f, 0.24f), "Topf", Mat.Steel));
        var bt = c + along * 0.45f;
        p.Props.Add((new Vector3(bt.X, top + 0.14f, bt.Y), new Vector3(0.08f, 0.28f, 0.08f), "Flasche", Mat.Glass));
    }

    /// <summary>Fluchtartig verlassen (Lord, Bau/Welt + Bild-QS R3): Kleidung und Papiere am Boden, geöffnete Tasche mit verstreutem Inhalt.</summary>
    internal static void Clutter(Building b, Plan p, Rng r)
    {
        int clothes = r.Int(3, 6), papers = r.Int(4, 9);
        Mat[] cloth = { Mat.Carpet, Mat.Plaster, Mat.Steel };
        for (int i = 0; i < clothes; i++)
        {
            bool ax = r.Chance(0.5);
            var sz = ax ? new Vector2(r.Range(0.35f, 0.6f), r.Range(0.25f, 0.45f)) : new Vector2(r.Range(0.25f, 0.45f), r.Range(0.35f, 0.6f));
            if (FindFloor(b, p, sz, r, 20) is not Vector2 c) continue;
            var m = cloth[r.Int(0, cloth.Length)];
            p.Props.Add((new Vector3(c.X, p.Yg + 0.015f, c.Y), new Vector3(sz.X, 0.03f, sz.Y), "Kleidung", m));
            if (r.Chance(0.5)) p.Props.Add((new Vector3(c.X + sz.X * 0.15f, p.Yg + 0.04f, c.Y - sz.Y * 0.1f), new Vector3(sz.X * 0.6f, 0.025f, sz.Y * 0.5f), "Kleidung", m));   // zusammengeschoben
        }
        for (int i = 0; i < papers; i++)
        {
            bool ax = r.Chance(0.5);
            var sz = ax ? new Vector2(0.3f, 0.21f) : new Vector2(0.21f, 0.3f);
            if (FindFloor(b, p, sz, r, 15) is not Vector2 c) continue;
            p.Props.Add((new Vector3(c.X, p.Yg + 0.003f, c.Y), new Vector3(sz.X, 0.004f, sz.Y), "Papier", Mat.Plaster));
        }
        // offene Reisetasche, Inhalt daneben verstreut
        if (FindFloor(b, p, new Vector2(1.0f, 0.8f), r, 20) is Vector2 bc)
        {
            foreach (var (c, sz, m) in LuggageParts(new Vector3(bc.X - 0.2f, p.Yg, bc.Y), false, false)) if (c.Y < p.Yg + 0.29f) p.Props.Add((c, sz, "Tasche", m));   // ohne Deckel
            p.Props.Add((new Vector3(bc.X + 0.3f, p.Yg + 0.015f, bc.Y + 0.2f), new Vector3(0.35f, 0.03f, 0.3f), "Kleidung", Mat.Carpet));
            p.Props.Add((new Vector3(bc.X + 0.25f, p.Yg + 0.05f, bc.Y - 0.2f), new Vector3(0.2f, 0.1f, 0.14f), "Dose", Mat.Steel));
        }
    }

    internal static BMat WallMat(Plan p) => p.Cells.Values.Where(v => v.Part == Part.Wand).Select(v => v.Mat).DefaultIfEmpty(BMat.Putz).First();

    internal static void ApplyState(Building b, Plan p, Rng r)
    {
        var r2 = new Rng(Rng.Mix(r.NextU(), 0x57A7E));
        switch (p.State)
        {
            case PoiState.Intakt:
                // fluchtartig verlassen: Koffer und Taschen nahe der Tür, ein umgekippter Stuhl
                if (b.Enterable && b.Openings.FirstOrDefault(o => o.Door) is { Door: true } d)
                {
                    int n = r2.Int(1, 3);
                    for (int i = 0; i < n; i++)
                    {
                        var at = d.Inside + new Vector2(r2.Range(-1f, 1f), r2.Range(-1f, 1f)) * 0.8f;
                        if (!b.Interior.Grow(-0.4f).HasPoint(at)) continue;
                        foreach (var (c, sz, mat) in LuggageParts(new Vector3(at.X, p.Yg, at.Y), r2.Chance(0.5), r2.Chance(0.5))) p.Props.Add((c, sz, "Koffer", mat));
                    }
                    var room = b.RoomRect(b.RoomCount - 1).Grow(-0.8f);
                    if (room.Size.X > 0.5f && room.Size.Y > 0.5f)
                    {
                        var ch = room.Position + new Vector2((float)r2.Next() * room.Size.X, (float)r2.Next() * room.Size.Y);
                        foreach (var (c, sz, _) in PoiFurniture.FallenChair(new Vector3(ch.X, p.Yg, ch.Y))) p.Props.Add((c, sz, "Stuhl", Mat.Wood));
                    }
                    Clutter(b, p, r2);
                }
                break;
            case PoiState.Zerstoert:
            {
                // Wandlöcher, eingebrochene Dach- und Deckenstücke, Trümmer; ein Teil der Möbel fehlt
                var walls = p.Cells.Where(kv => kv.Value.Part is Part.Wand or Part.Giebel or Part.Fenster).Select(kv => kv.Key).OrderBy(k => k).ToList();
                int holes = r2.Int(2, 5);
                for (int i = 0; i < holes && walls.Count > 0; i++)
                {
                    var c = walls[r2.Int(0, walls.Count)];
                    int rad = r2.Int(1, 3);
                    foreach (var k in walls.Where(k => p.Cells.ContainsKey(k) && Math.Abs(k.x - c.x) + Math.Abs(k.z - c.z) <= rad && Math.Abs(k.y - c.y) <= rad - (Math.Abs(k.x - c.x) + Math.Abs(k.z - c.z) == rad ? 1 : 0)).ToList())
                        Remove(p, k, r2, 0.5f);
                }
                var roof = p.Cells.Where(kv => kv.Value.Part is Part.Dach or Part.Vordach).Select(kv => kv.Key).OrderBy(k => k).ToList();
                int rh = r2.Int(1, 4);
                for (int i = 0; i < rh && roof.Count > 0; i++)
                {
                    var c = roof[r2.Int(0, roof.Count)];
                    int rad = r2.Int(1, 3);
                    foreach (var k in roof.Where(k => Math.Abs(k.x - c.x) <= rad && Math.Abs(k.z - c.z) <= rad).ToList()) Remove(p, k, r2, 0.3f);
                    if (r2.Chance(0.6))
                        foreach (var k in p.Cells.Where(kv => kv.Value.Part == Part.Decke && Math.Abs(kv.Key.x - c.x) <= rad - 1 && Math.Abs(kv.Key.z - c.z) <= rad - 1).Select(kv => kv.Key).ToList())
                            Remove(p, k, r2, 0.6f);
                }
                p.KeepFurniture.RemoveAll(_ => r2.Chance(0.3));
                p.Door = r2.Chance(0.5);
                for (int i = r2.Int(2, 6); i > 0; i--) AddRubble(p, ((int)MathF.Floor(b.Center.X + r2.Range(-b.Size.X, b.Size.X) * 0.4f), p.Yg, (int)MathF.Floor(b.Center.Y + r2.Range(-b.Size.Y, b.Size.Y) * 0.4f)), r2, WallMat(p));
                break;
            }
            case PoiState.Ruine:
            {
                // Grundmauern in wechselnder Höhe (0–3 Zellen), kein Dach, keine Decke, viel Schutt
                foreach (var k in p.Cells.Where(kv => kv.Value.Part is Part.Dach or Part.Decke or Part.Giebel or Part.Vordach).Select(kv => kv.Key).OrderBy(k => k).ToList()) Remove(p, k, r2, 0.25f);
                var cols = p.Cells.Where(kv => kv.Value.Part is Part.Wand or Part.Ecke or Part.Innenwand or Part.Fensterbank or Part.Fenster or Part.Stuetze or Part.Gelaender).Select(kv => (kv.Key.x, kv.Key.z)).Distinct().OrderBy(k => k).ToList();
                int h = r2.Int(0, 4);
                foreach (var (x, z) in cols)
                {
                    h = Math.Clamp(h + r2.Int(-1, 2), 0, 3);
                    for (int y = p.Yg + h; y < p.Yg + 6; y++)
                        if (p.Cells.TryGetValue((x, y, z), out var cell) && Above(cell.Part)) Remove(p, (x, y, z), r2, 0.35f);
                }
                p.KeepFurniture.RemoveAll(_ => r2.Chance(0.7));
                p.Door = false;
                for (int i = r2.Int(4, 10); i > 0; i--) AddRubble(p, ((int)MathF.Floor(b.Center.X + r2.Range(-b.Size.X, b.Size.X) * 0.45f), p.Yg, (int)MathF.Floor(b.Center.Y + r2.Range(-b.Size.Y, b.Size.Y) * 0.45f)), r2, WallMat(p));
                break;
            }
        }
    }

    // ------------------------------------------------------------------ Statik

    /// <summary>Halt wie bei Spielerbauten (BaseBuilder.Solve): vom Boden aus senkrecht ohne Verlust, seitlich +1 je Zelle bis zur Spannweite
    /// des Materials. Zellen ohne Halt entfallen.</summary>
    public static void Settle(Plan p)
    {
        p.Dist.Clear();
        var pq = new PriorityQueue<(int, int, int), (int, int)>();
        foreach (var g in p.Ground.OrderBy(k => k)) if (p.Cells.ContainsKey(g)) { p.Dist[g] = 0; pq.Enqueue(g, (0, g.y)); }
        var done = new HashSet<(int, int, int)>();
        while (pq.TryDequeue(out var c, out var pr))
        {
            if (!done.Add(c)) continue;
            int d = pr.Item1;
            void Relax((int x, int y, int z) n, int nd)
            {
                if (!p.Cells.TryGetValue(n, out var cell)) return;
                if (nd > BaseBuilder.Span(cell.Mat)) return;
                if (p.Dist.TryGetValue(n, out int old) && old <= nd) return;
                p.Dist[n] = nd; pq.Enqueue(n, (nd, n.y));
            }
            Relax((c.Item1, c.Item2 + 1, c.Item3), d);
            // Sparren: Schräge und First liegen schräg darüber auf (wie BaseBuilder.Solve)
            foreach (var n in new[] { (c.Item1 + 1, c.Item2 + 1, c.Item3), (c.Item1 - 1, c.Item2 + 1, c.Item3), (c.Item1, c.Item2 + 1, c.Item3 + 1), (c.Item1, c.Item2 + 1, c.Item3 - 1) })
                if (p.Cells.TryGetValue(n, out var nc) && IsRafter(nc.Shape)) Relax(n, d);
            Relax((c.Item1 + 1, c.Item2, c.Item3), d + 1);
            Relax((c.Item1 - 1, c.Item2, c.Item3), d + 1);
            Relax((c.Item1, c.Item2, c.Item3 + 1), d + 1);
            Relax((c.Item1, c.Item2, c.Item3 - 1), d + 1);
        }
        foreach (var k in p.Cells.Keys.Where(k => !p.Dist.ContainsKey(k)).OrderBy(k => k).ToList()) { p.DroppedCells.Add((k, p.Cells[k].Part)); p.Cells.Remove(k); p.Dropped++; }
    }

    /// <summary>Träger einer Zelle: darunter (gleiche oder kleinere Spannweite), seitlich mit kleinerer Spannweite, bei Schräge/First auch schräg darunter. Kreisfrei.</summary>
    public static List<(int x, int y, int z)> SupportsOf(Plan p, (int x, int y, int z) c)
    {
        var res = new List<(int, int, int)>();
        if (p.Ground.Contains(c)) return res;
        int d = p.Dist[c];
        var below = (c.x, c.y - 1, c.z);
        if (p.Dist.TryGetValue(below, out int db) && db <= d) res.Add(below);
        foreach (var n in new[] { (c.x + 1, c.y, c.z), (c.x - 1, c.y, c.z), (c.x, c.y, c.z + 1), (c.x, c.y, c.z - 1) })
            if (p.Dist.TryGetValue(n, out int dn) && dn < d) res.Add(n);
        if (IsRafter(p.Cells[c].Shape))
            foreach (var n in new[] { (c.x + 1, c.y - 1, c.z), (c.x - 1, c.y - 1, c.z), (c.x, c.y - 1, c.z + 1), (c.x, c.y - 1, c.z - 1) })
                if (p.Dist.TryGetValue(n, out int dn) && dn <= d) res.Add(n);
        return res;
    }

    // ------------------------------------------------------------------ Aufbau

    /// <summary>Teile in die Orts-Structure schreiben: Blöcke als geformte Teile (Kollision je 16-m-Abschnitt), Träger nach Statik,
    /// Möbel, Behälter, Tür, Requisiten und Trümmer.</summary>
    /// <summary>Material der Farbflächen: "beton" = Blockmaterial Beton mit Tönung und Schmutz (Ruß mit Struktur wie Kamin #68),
    /// "koernig" = körnige Asche (Rauschtextur, dreiplanar), sonst glatt.</summary>
    static readonly Dictionary<(BMat, Color, byte), Material> _verkleidung = new();
    static Material FarbMaterial(string art, Color c, float rough, byte haus = 0)
    {
        if (art == "beton" && Art.BlockMaterial(BMat.Beton) is ShaderMaterial sm)
        {
            var d = (ShaderMaterial)sm.Duplicate();
            d.SetShaderParameter("farbe", new Vector3(c.R, c.G, c.B));
            d.SetShaderParameter("schmutz", 0.9f);
            return d;
        }
        if (art == "ziegel" && Art.BlockMaterial(BMat.Ziegel) is ShaderMaterial zm)
        {
            // verrußter Ziegel: Mauerwerk bleibt lesbar, Tönung linear (blauer gewichtet, damit der Rotstich neutral wird)
            var d = (ShaderMaterial)zm.Duplicate();
            d.SetShaderParameter("farbe", new Vector3(c.R, c.G, c.B));
            d.SetShaderParameter("schmutz", 0.9f);
            return d;
        }
        // Innenverkleidung (Musterhaus R1k, bis Anstrich je Blockseite kommt): Blockmaterial nach BMat-Namen, Tönung, Haus-Kennung wie die Wände
        // "bmat_<BMat>[_<Raum>]": Raum > 0 gibt eine eigene Kennung (Tapetenmuster/Flecken je Raum), 0 = Haus-Kennung
        int raum = 0;
        if (art.StartsWith("bmat_") && art.LastIndexOf('_') > 4 && int.TryParse(art[(art.LastIndexOf('_') + 1)..], out raum)) art = art[..art.LastIndexOf('_')];
        if (raum > 0) haus = (byte)(1 + (haus + raum * 53) % 255);
        if (art.StartsWith("bmat_") && Enum.TryParse<BMat>(art[5..], true, out var bm) && Art.BlockMaterial(bm) is ShaderMaterial vm)
        {
            var key = (bm, c, haus);
            if (_verkleidung.TryGetValue(key, out var gemerkt)) return gemerkt;
            var d = (ShaderMaterial)vm.Duplicate();
            _verkleidung[key] = d;
            if (c.R >= 0) d.SetShaderParameter("farbe", new Vector3(c.R, c.G, c.B));   // v12 Tankstelle: Tönung < 0 = Blocktönung wie die Wandzelle
            d.SetShaderParameter("haus_fest", (float)haus);
            return d;
        }
        if (art == "koernig")
            return new StandardMaterial3D { AlbedoColor = c, AlbedoTexture = Art.Noise(0.05f, 5, false, 31), NormalEnabled = true, NormalTexture = Art.Noise(0.05f, 5, true, 32), Roughness = rough, Uv1Triplanar = true, Uv1Scale = new Vector3(6, 6, 6) };
        return new StandardMaterial3D { AlbedoColor = c, Roughness = rough };
    }

    /// <summary>Wrack ohne eigene Rost-Textur: Lack stumpf, dunkler und bräunlich (bis TA-Rostmaterial kommt).</summary>
    static void Verwittern(Node n)
    {
        if (n is MeshInstance3D mi && mi.Mesh != null)
            for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
                if ((mi.GetSurfaceOverrideMaterial(s) ?? mi.Mesh.SurfaceGetMaterial(s)) is BaseMaterial3D m)
                {
                    var d = (BaseMaterial3D)m.Duplicate();
                    d.AlbedoColor = d.AlbedoColor * new Color(0.52f, 0.45f, 0.38f);
                    d.Roughness = 0.92f; d.Metallic *= 0.4f;
                    mi.SetSurfaceOverrideMaterial(s, d);
                }
        foreach (var c in n.GetChildren()) Verwittern(c);
    }

    public static Plan Build(Structure st, Building b, Settlement s, List<BuildingFactory.ContainerInfo> containers, WorldGen w, InteractWorld iw, Bunker bunker, Rng r)
    {
        var p = Design(w, b, bunker, r);
        if (SchnittY is float cut)
        {
            // Nur Vorschau (Grundriss je Geschoss, Bau/Welt S-Stellung): alles ab der Schnitthöhe weglassen
            foreach (var k in p.Cells.Keys.Where(k => k.y >= cut).ToList()) p.Cells.Remove(k);
            p.Extra.RemoveAll(e => e.c.y >= cut);
            p.Props.RemoveAll(e => e.c.Y - e.s.Y / 2 >= cut); p.Litter.RemoveAll(e => e.c.Y - e.s.Y / 2 >= cut);
            p.Deko.RemoveAll(e => e.pos.Y >= cut); p.Leaves.RemoveAll(e => e.y >= cut);
            p.ExtraCrates.RemoveAll(e => e.Item1.Y >= cut); p.Sleepers.RemoveAll(e => e.Item1.Y >= cut);
        }
        st.HausTag = Structure.HausHash(new Vector3(b.Center.X, 0, b.Center.Y));   // Haus-Kennung je Gebäude für den Shader (CUSTOM0.g, TA Lackfarbe), nur Optik
        var ids = new Dictionary<(int, int, int), int>();
        foreach (var c in p.Cells.Keys.OrderBy(k => p.Dist[k]).ThenBy(k => k.y).ThenBy(k => k.x).ThenBy(k => k.z))
        {
            var cell = p.Cells[c];
            var sup = SupportsOf(p, c).Where(ids.ContainsKey).Select(k => ids[k]).ToArray();
            ids[c] = st.Add(new Piece
            {
                Kind = PieceKind.Shaped, ShapeId = (ushort)cell.Shape, Rot4 = cell.Rot, Mat = BaseBuilder.PieceMat(cell.Mat), Block = (sbyte)cell.Mat,
                C = CellCenter(c), S = Vector3.One, FloorY = MathF.Min(c.y, p.Yg), MaxHp = BaseBuilder.MaxHp(cell.Shape, cell.Mat),
                Supports = sup, Need = 1,
            });
        }
        foreach (var (c, cell) in p.Extra.OrderBy(k => k.c))
        {
            if (!ids.TryGetValue(c, out int host)) continue;   // Dachteil fehlt (Zustand, Statik)
            st.Add(new Piece
            {
                Kind = PieceKind.Shaped, ShapeId = (ushort)cell.Shape, Rot4 = cell.Rot, Mat = BaseBuilder.PieceMat(cell.Mat), Block = (sbyte)cell.Mat,
                C = CellCenter(c), S = Vector3.One, FloorY = p.Yg, MaxHp = BaseBuilder.MaxHp(cell.Shape, cell.Mat), Supports = new[] { host }, Need = 1,
            });
        }
        float floor = p.Yg;
        // Fensterscheiben (Glas) im Sprossenfenster: gut erhalten alle, zerstört ein Teil, Ruine keine
        var rg = new Rng(Rng.Mix((ulong)b.HouseId + 1, 0x61A55));
        foreach (var (c, cell) in p.Cells.Where(kv => kv.Value.Part == Part.Fenster).OrderBy(kv => kv.Key).Select(kv => (kv.Key, kv.Value)))
        {
            if (p.State == PoiState.Ruine || (p.State == PoiState.Zerstoert && rg.Chance(0.7))) continue;
            var size = (cell.Rot & 1) == 0 ? new Vector3(0.76f, 0.76f, 0.012f) : new Vector3(0.012f, 0.76f, 0.76f);
            st.Box(Mat.Glass, CellCenter(c), size, floor, true, new[] { ids[c] });
        }
        // Kisten als Instanzen je Modell (Leistungsprüfer 8.12.): drinnen 40 m ohne Schatten, draußen 160 m
        var kistenInnen = new List<(CrateLook, Transform3D)>(); var kistenAussen = new List<(CrateLook, Transform3D)>();
        foreach (var (pos, table) in p.ExtraCrates)
            BuildingFactory.AddCrate(st.Root, containers, w, pos + new Vector3(0, 0.4f, 0), table, batch: b.Footprint.Grow(0.3f).HasPoint(new Vector2(pos.X, pos.Z)) ? kistenInnen : kistenAussen);
        // Bunkerzugang: Platte mit Öffnung wie bisher (Keller: dünne Platte über dem Kellerraum)
        if (p.HasShaft)
            st.SlabWithHole(Mat.Concrete, p.ShaftCells, p.ShaftSlabBottom, floor, p.HoleRect, floor, null, 1, true);
        // Schutt: Katalogformen auf freien Bodenzellen über dem Fundament, nie in Tür- oder Innenpunkt-Zelle
        var used = new HashSet<(int, int)>();
        foreach (var o in b.Openings.Where(o => o.Door)) { used.Add(((int)MathF.Floor(o.Pos.X), (int)MathF.Floor(o.Pos.Y))); used.Add(((int)MathF.Floor(o.Inside.X), (int)MathF.Floor(o.Inside.Y))); }
        foreach (var (x, z, shape, rot, mat) in p.Rubble)
        {
            if (!used.Add((x, z)) || p.Cells.ContainsKey((x, p.Yg, z)) || !ids.TryGetValue((x, p.Yg - 1, z), out int under)) continue;
            st.Add(new Piece
            {
                Kind = PieceKind.Shaped, ShapeId = (ushort)shape, Rot4 = (byte)rot, Mat = BaseBuilder.PieceMat(mat), Block = (sbyte)mat,
                C = CellCenter((x, p.Yg, z)), S = Vector3.One, FloorY = p.Yg, MaxHp = BaseBuilder.MaxHp(shape, mat), Supports = new[] { under }, Need = 1,
            });
        }
        // Deko-Modelle statt Kästen, wo der Deko-Satz einen Namen kennt (PR #63; ohne Satz bleibt der Kasten)
        float YawOf(Vector3 c, Vector3 sz, string name)
        {
            if (DekoModelle.WallParts.Contains(name))
            {
                var q = new Vector2(c.X, c.Z);
                // an der Fassade (± 0,6 m um den Grundriss): nach außen bzw. innen zur Raummitte; sonst am Grundstücksrand
                var pl = b.Footprint.Grow(0.6f).HasPoint(q) ? b.Footprint : b.Plot;
                float dl = MathF.Abs(q.X - pl.Position.X), dr = MathF.Abs(q.X - pl.End.X), dn = MathF.Abs(q.Y - pl.Position.Y), ds = MathF.Abs(q.Y - pl.End.Y);
                float m = MathF.Min(MathF.Min(dl, dr), MathF.Min(dn, ds));
                var n = m == dl ? new Vector2(-1, 0) : m == dr ? new Vector2(1, 0) : m == dn ? new Vector2(0, -1) : new Vector2(0, 1);
                if (pl.Grow(pl == b.Footprint ? -0.45f : -0.05f).HasPoint(q)) n = -n;   // innen (Bilderrahmen): zur Raummitte
                return MathF.Atan2(n.X, n.Y);
            }
            ulong hh = Rng.Mix((ulong)(long)(c.X * 100) * 31 + (ulong)(long)(c.Z * 100), 0xDE10);
            return (sz.X >= sz.Z ? 0 : MathF.PI / 2) + ((hh % 1000) / 1000f - 0.5f) * 0.6f;
        }
        ulong SeedOf(Vector3 c) => Rng.Mix((ulong)(long)(c.X * 97) * 131 + (ulong)(long)(c.Z * 89), (ulong)b.HouseId + 0x5EED);
        foreach (var (c, sz, name, mat) in p.Props)
        {
            float yaw = YawOf(c, sz, name);
            if (DekoModelle.Place(st.Root, name, c - new Vector3(0, sz.Y / 2, 0), yaw, SeedOf(c)) != null)
            {
                foreach (var (kr, ky0, ky1) in DekoKollision.Boxen(name, c, sz, yaw, SeedOf(c))) w.Obstacles.Add(kr, ky0, ky1);   // Kollision nach Form (Ober-QS A1)
                continue;
            }
            int id = st.Box(mat, c, sz, floor, true);
            st.Pieces[id].Detail = true;
            st.Pieces[id].Innen = !name.StartsWith("Tor") && b.Footprint.Grow(0.3f).HasPoint(new Vector2(c.X, c.Z));   // Innenleben ab 40 m aus, Außenrequisiten (Zapfsäulen, Streugut) bis 90 m
            w.Obstacles.Add(new Rect2(new Vector2(c.X - sz.X / 2, c.Z - sz.Z / 2), new Vector2(sz.X, sz.Z)), c.Y - sz.Y / 2, c.Y + sz.Y / 2);
        }
        // Deko-Anker mit vorhandenem Modell zeichnen (Fahrzeugwracks; Bewuchs folgt vom TA/Welt)
        foreach (var (pos, dir, set) in p.Deko)
        {
            if (set.StartsWith("m:"))
            {
                // Möbelmodell (Asset-Thread): Ursprung unten mittig (Hängeleuchte am Deckenpunkt), Vorderseite +Z; Kollision steckt im Modell
                // Optional "m:<datei>:<kippX°>:<kippZ°>" (Inneneinrichter 9.12.): umgestürzte Möbel als echtes Modell (pos = Ursprung nach dem Kippen)
                var mf = set[2..].Split(':'); string file = mf[0];
                float kx = mf.Length > 1 ? Mathf.DegToRad(float.Parse(mf[1], System.Globalization.CultureInfo.InvariantCulture)) : 0f;
                float kz = mf.Length > 2 ? Mathf.DegToRad(float.Parse(mf[2], System.Globalization.CultureInfo.InvariantCulture)) : 0f;
                var mod = GD.Load<PackedScene>($"res://assets/moebel_muster/{file}.glb").Instantiate<Node3D>();
                mod.Position = pos; mod.Rotation = new Vector3(kx, MathF.Atan2(dir.X, dir.Y), kz); mod.Name = file;
                foreach (var g in mod.FindChildren("*", "GeometryInstance3D", true, false)) ((GeometryInstance3D)g).VisibilityRangeEnd = 40f;   // Innenleben ab 40 m aus (Liste P)
                st.Root.AddChild(mod);
                float ly = file switch { "haengeleuchte" => -0.38f, "stehlampe_holz" => 1.45f, "tischlampe" or "tischlampe_buero" => 0.45f, _ => float.NaN };
                if (!float.IsNaN(ly))
                    st.Root.AddChild(new OmniLight3D
                    {
                        Position = pos + new Vector3(0, ly, 0), LightColor = new Color(1f, 0.78f, 0.52f), LightEnergy = p.State == PoiState.Intakt ? (file.StartsWith("tischlampe") ? 0.4f : 0.9f) : 0f,
                        OmniRange = file.StartsWith("tischlampe") ? 2.5f : 4.5f, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 25f, DistanceFadeLength = 5f, Name = "Lampe",
                    });
                continue;
            }
            if (set.StartsWith("text:"))
            {
                // Lesbare Schrift (Tankstelle 12.12.: Preise, Name): "text:r:g:b:pixel:font:hell|TEXT" ("\\n" = Zeilenumbruch), Fußpunkt = Mitte der Schrift,
                // Lesefläche (+Z) zeigt nach dir. hell=1: selbstleuchtend (beleuchtete Tafel), sonst schattiert wie Farbe auf Blech
                int bar = set.IndexOf('|'); var f = set[5..bar].Split(':'); float F(int i) => float.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture);
                st.Root.AddChild(new Label3D
                {
                    Text = set[(bar + 1)..].Replace("\\n", "\n"), Position = pos, Rotation = new Vector3(0, MathF.Atan2(dir.X, dir.Y), 0),
                    Modulate = new Color(F(0), F(1), F(2)), PixelSize = F(3), FontSize = (int)F(4), OutlineSize = 0, DoubleSided = false,
                    Shaded = !(f.Length > 5 && f[5] == "1"), AlphaCut = Label3D.AlphaCutMode.Discard, VisibilityRangeEnd = 140f, Name = "Schrift",
                });
                continue;
            }
            if (set.StartsWith("fab:"))
            {
                static Vector3? FabKollision(string n, Vector3 size) => n is "leuchte" or "ws_licht" or "ws_rolltor" or "kolben_r18_rolltor" or "kolben_fab_tuerrahmen_r18" or "kolben_r19_tueranschlag" or "ws_buehne" or "ws_hebebuehne" or "plakat" or "preisschild" or "terminal" or "trenner" or "korb" or "korb_alt"
                    || size.Y < 0.45f ? null : new Vector3(MathF.Max(size.X, 0.1f), size.Y, MathF.Max(size.Z, 0.1f));
                // Fab-Modell (game/assets/fab_ts, Tankstelle 12.12.): "fab:<datei>[:skala]", Fußpunkt unten mittig = pos (nach der Hülle
                // ausgerichtet, die Fab-Dateien haben verschiedene Ursprünge), Vorderseite +Z nach dir; Kleinteile ohne Kollision, ab 40 m aus
                var ff = set[4..].Split(':'); string fp = $"res://assets/fab_ts/{ff[0]}.glb";
                if (!ResourceLoader.Exists(fp)) continue;
                var fps = GD.Load<PackedScene>(fp); var mod = fps?.Instantiate<Node3D>();   // v9: kaputtes Modell bricht den POI-Bau nie ab
                if (mod == null) { GD.PushWarning("fab: Modell nicht ladbar: " + fp); continue; }
                var hull = FabHuelle(mod);
                // Skala: Zahl = Faktor, "h1.9" = Zielhöhe in m, "w1.2" = größte Grundseite in m (Fab-Dateien haben verschiedene Einheiten)
                float sc = 1f;
                if (ff.Length > 1)
                {
                    string a1 = ff[1]; float Tv(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
                    if (a1.StartsWith('h')) sc = Tv(a1[1..]) / MathF.Max(hull.Size.Y, 0.001f);
                    else if (a1.StartsWith('w')) sc = Tv(a1[1..]) / MathF.Max(MathF.Max(hull.Size.X, hull.Size.Z), 0.001f);
                    else sc = Tv(a1);
                }
                bool oben = ff.Contains("top");   // ":top" (v8): pos = Oberkante der Hülle (Deckenleuchten bündig an der Decke)
                bool orig = ff.Contains("orig");   // v14 ":orig": Modell-Ursprung = pos (Kolben-R18/R19-Zarge, -Anschlag, -Rolltor: Ursprung unten mittig auf der Wandachse)
                var off = orig ? Vector3.Zero : new Vector3(-(hull.Position.X + hull.Size.X / 2), oben ? -(hull.Position.Y + hull.Size.Y) : -hull.Position.Y, -(hull.Position.Z + hull.Size.Z / 2));
                var holder = new Node3D { Position = pos, Rotation = new Vector3(0, MathF.Atan2(dir.X, dir.Y), 0), Scale = Vector3.One * sc, Name = ff[0] };
                mod.Position = off; holder.AddChild(mod);
                float vr = ff[0] is "zapfsaeule" or "automat" or "tonne" ? 120f : 40f;
                foreach (var gi in mod.FindChildren("*", "GeometryInstance3D", true, false)) ((GeometryInstance3D)gi).VisibilityRangeEnd = vr;
                st.Root.AddChild(holder);
                // v9 ":offen": Modell mit Clip „open“ (3DAssets.dev Rolltor) im geöffneten Endzustand
                if (ff.Contains("offen"))
                    foreach (var an in mod.FindChildren("*", "AnimationPlayer", true, false))
                    {
                        var ap = (AnimationPlayer)an;
                        var nm = ap.GetAnimationList().FirstOrDefault(a => a.ToLowerInvariant().Contains("open"));
                        if (nm == null) continue;
                        var anim = ap.GetAnimation(nm); anim.LoopMode = Animation.LoopModeEnum.None;
                        ap.Play(nm); ap.Seek(anim.Length, true); ap.Pause();
                    }
                // v12 ":ohnesockel" (Tankstelle, Rolltor): Betonschwelle des Moduls (4 m breit, ragte neben der 3-m-Öffnung als weiße Streifen heraus) aus
                if (ff.Contains("ohnesockel"))
                    foreach (var sn in mod.FindChildren("*module_0", "Node3D", true, false)) ((Node3D)sn).Visible = false;
                // Kollision nach Modell-Hülle (v7, Lord: nicht durch Zapfsäulen, Regale, Automaten, Kühler laufen); Deckenleuchten, Plakate, Kleinwaren ohne
                if (FabKollision(ff[0], hull.Size * sc) is Vector3 cs)
                {
                    var body = new StaticBody3D { Position = pos, Rotation = holder.Rotation, Name = ff[0] + "_Kollision" };
                    body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = cs }, Position = new Vector3(0, cs.Y / 2, 0) });
                    st.Root.AddChild(body);
                }
                continue;
            }
            if (set.StartsWith("asphalt:"))
            {
                // Bodenbelag dem Gelände folgend (Tankstelle 12.12., Lord: Asphalt unter Gebäude, Zapfsäulen und Zufahrten): "asphalt:x0:z0:x1:z1[:gehweg]",
                // kein Block, keine Kollision (FreeSlabEdges unberührt), 3 cm über dem Gelände; das Gras spart GrassField.Density über Tankstelle.Paved aus
                var f = set.Split(':'); float F(int i) => float.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture);
                st.Root.AddChild(AsphaltDecke(w, new Rect2(F(1), F(2), F(3) - F(1), F(4) - F(2)), f.Length > 5 ? f[5] : "", b.Footprint));
                continue;
            }
            if (set.StartsWith("dm:"))
            {
                // Bestimmtes Deko-Teil aus dem Deko-Satz (PR #63) mit fester Blickrichtung (Inneneinrichter 9.12.: Varianten je Raum gezielt wählen,
                // Bilder an Innenwänden richtig herum). Fußpunkt = pos, Vorderseite +Z zeigt nach dir. Fehlt der Satz, entfällt das Teil.
                DekoModelle.PlaceId(st.Root, set[3..], pos, MathF.Atan2(dir.X, dir.Y));
                continue;
            }
            if (set.StartsWith("raumspiegel:"))
            {
                // Spiegelung für Räume mit Metall/Glanz (TA 4ecd3eb2): "raumspiegel:sx:sy:sz" = lichtes Innenmaß, pos = Raummitte
                var f = set.Split(':'); float F(int i) => float.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture);
                LordSurvival.Render.RaumSpiegelung.Setze(st.Root, pos, new Vector3(F(1), F(2), F(3)));
                continue;
            }
            if (set.StartsWith("farbe:"))
            {
                // Schlichte Farbfläche ohne Kollision (Ruß, Asche, Glutreste im Brennraum; Hohlraumregel Liste A: Albedo lin ≥ 0,06, neutral):
                // "farbe:r:g:b:rauheit:sx:sy:sz", Mitte = pos, Drehung um y aus dir
                var f = set.Split(':'); float F(int i) => float.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture);
                var mi = new MeshInstance3D
                {
                    // Form aus dem 10. Feld: "haufen" = flache Kuppe (Asche), "brocken" = kantiger Klumpen (Holzkohle), "scheit" = Rundholz
                    // längs x; Drehung 11. Feld = Kippung um x in Grad (Brocken/Scheite schräg); sonst Quader
                    Mesh = (f.Length > 9 ? f[9] : "") switch
                    {
                        "haufen" => new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 9, Rings = 4 },
                        "brocken" => new SphereMesh { Radius = 0.5f, Height = 1f, RadialSegments = 5, Rings = 3 },
                        "scheit" => new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 1f, RadialSegments = 7, Rings = 1 },
                        _ => new BoxMesh { Size = new Vector3(F(5), F(6), F(7)) },
                    },
                    Position = pos, Rotation = new Vector3(0, MathF.Atan2(dir.X, dir.Y), 0), Name = "Farbflaeche",
                    MaterialOverride = FarbMaterial(f.Length > 8 ? f[8] : "", new Color(F(1), F(2), F(3)), F(4), st.HausTag), VisibilityRangeEnd = 40f,
                };
                if (f.Length > 9 && f[9] is "haufen" or "brocken" or "scheit")
                {
                    var kipp = f.Length > 10 ? Mathf.DegToRad(F(10)) : 0f;
                    // Zylinder steht längs y: für Scheite liegend (längs x) drehen, Größe sx = Länge, sy/sz = Durchmesser
                    var b0 = f[9] == "scheit" ? new Basis(Vector3.Forward, MathF.PI / 2) : Basis.Identity;
                    var sc = f[9] == "scheit" ? new Vector3(F(6), F(5), F(7)) : new Vector3(F(5), F(6), F(7));
                    mi.Basis = new Basis(Vector3.Up, MathF.Atan2(dir.X, dir.Y)) * new Basis(Vector3.Right, kipp) * b0 * Basis.FromScale(sc);
                }
                st.Root.AddChild(mi);
                continue;
            }
            if (set == "baum_laub")
            {
                st.Root.AddChild(new MeshInstance3D { Mesh = TreeModels.Broad((int)(SeedOf(pos) % 997)), Position = pos, Rotation = new Vector3(0, (SeedOf(pos) % 628) / 100f, 0), Name = "Hofbaum" });
                continue;
            }
            if (set.StartsWith("busch:") || set.StartsWith("unkraut:") || set.StartsWith("erde:"))
            {
                // TA-Bewuchs (Art.Busch/Unkraut: Kreuzquads, Fuß im Ursprung; Art.ErdFleck: Decal länge × breite, Länge entlang dir)
                var a = set.Split(':');
                var gr = new Vector2(float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture));
                int sd = (int)(SeedOf(pos) % 100003);
                Node3D n = a[0] switch { "busch" => Art.Busch(gr, sd), "unkraut" => Art.Unkraut(gr, sd), _ => Art.ErdFleck(gr, sd) };
                float yaw = MathF.Atan2(dir.X, dir.Y) + (a[0] == "erde" ? 0f : (sd % 628) / 100f);
                n.Position = pos; n.Rotation = new Vector3(0, yaw, 0); n.Name = a[0];
                st.Root.AddChild(n);
                continue;
            }
            if (set.StartsWith("handlauf:"))
            {
                // Treppengeländer als Schrägteile: Fuß = Antrittkante (pos, Höhe Boden), Lauf in Richtung dir, Länge × Höhe in m (a[1], a[2]).
                // Handlauf 0,95 m über den Stufenkanten, Stäbe alle ~0,33 m (eine je Stufe), Antritts- und Austrittspfosten.
                var a = set.Split(':');
                float len = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), rise = float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture);
                var d3 = new Vector3(dir.X, 0, dir.Y);
                float yaw = MathF.Atan2(-dir.Y, dir.X), pitch = MathF.Atan2(rise, len), slope = MathF.Sqrt(len * len + rise * rise);
                const float hr = 0.95f;
                var mid = pos + d3 * (len / 2) + new Vector3(0, rise / 2 + hr, 0);
                if (!(a.Length > 4 && a[4] == "nur")) st.BoxYaw(Mat.Wood, mid, new Vector3(slope + 0.1f, 0.05f, 0.06f), yaw, pos.Y, false, pitch);   // Längsachse x: Piece.Rot = Gieren um y, dann Neigen um z
                // Wange (Bild-QS/Ober-QS R1c): geschlossene Seitenwange von der Zellstufe unter dem Lauf bis knapp über die Auftritte,
                // deckt die Dreiecke zwischen hohler Laufunterseite und Verschlag; senkrechte Höhe 1,1 m, Mitte 0,45 m unter der Stufenlinie
                if (a.Length > 3 && a[3] == "wange")
                {
                    // Oberkante 0,4 m über der Linie der inneren Stufenecken (über den Stufennasen, keine Kerben), Unterkante 1,0 m darunter
                    float hv = 1.4f, hp = hv * len / slope;   // senkrecht → quer zur Neigung
                    // oben 0,6 m kürzer: endet unter der Bodenkante oben statt durch den Boden zu ragen (unten läuft sie in den Boden)
                    var along = (d3 * len + new Vector3(0, rise, 0)) / slope;
                    var wm = pos + d3 * (len / 2) + new Vector3(0, rise / 2 - 0.3f, 0) - along * 0.3f;
                    st.BoxYaw(Mat.Wood, wm, new Vector3(slope - 0.6f, hp, 0.03f), yaw, pos.Y, true, pitch);
                }
                if (a.Length > 4 && a[4] == "nur") continue;
                if (a.Length > 3 && a[3] == "wand")
                {
                    // Wandhandlauf (Bild-QS R1j: Lauf 1 an der Außenwand ohne Handlauf): nur Holm mit Wandhaltern je ~0,8 m, ohne Stäbe
                    int nh = Math.Max(2, (int)MathF.Round(len / 0.8f));
                    for (int i = 0; i <= nh; i++)
                    {
                        float t = 0.15f + (len - 0.3f) * i / nh;
                        var wv = new Vector3(-dir.Y, 0, dir.X) * (a.Length > 4 && a[4] == "links" ? -1 : 1);
                        st.Box(Mat.Steel, pos + d3 * t + new Vector3(0, t * rise / len + hr - 0.05f, 0) + wv * 0.035f, new Vector3(0.02f, 0.05f, 0.02f) + new Vector3(MathF.Abs(wv.X), 0, MathF.Abs(wv.Z)) * 0.05f, pos.Y, false);
                    }
                    continue;
                }
                // Stäbe im Abstand der Brüstungen (Bild-QS R1j P2: Treppe 0,33 m, Brüstung 0,12 m → beide ~0,12 m)
                int n = Math.Max(1, (int)MathF.Round(len / 0.12f));
                for (int i = 0; i <= n; i++)
                {
                    float t = i * len / n, tread = MathF.Min(rise, MathF.Ceiling(t * 3 - 0.01f) / 3f * (rise / len));   // Auftritt unter dem Stab
                    float rail = t * (rise / len) + hr;
                    bool post = i == 0 || i == n;
                    var sz = post ? new Vector3(0.08f, rail - tread + 0.08f, 0.08f) : new Vector3(0.03f, rail - tread, 0.03f);
                    var c = pos + d3 * MathF.Max(0.05f, MathF.Min(len - 0.05f, t)) + new Vector3(0, tread + sz.Y / 2, 0);
                    st.Box(Mat.Wood, c, sz, pos.Y, post);
                }
                continue;
            }
            if (set == "efeu_wand" || set.StartsWith("efeu_wand:"))
            {
                // TA-Efeumatte (Art.Efeu): Ebene XY, Vorderseite +Z, 4 cm vor der Wand, Unterkante auf dem Boden; "efeu_wand:<breite>" (§12: schmaler neben Öffnungen)
                float ib = set.Length > 10 && float.TryParse(set[10..], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var bw) ? bw : EfeuBreite;
                var ivy = Art.Efeu(new Vector2(ib, EfeuHoehe), 1.0f, true);
                float yaw = MathF.Atan2(dir.X, dir.Y);
                ivy.Rotation = new Vector3(0, yaw, 0);
                ivy.Position = pos + new Vector3(dir.X, 0, dir.Y) * 0.04f + new Vector3(0, 2.2f, 0);
                ivy.Name = "Efeu";
                st.Root.AddChild(ivy);
                continue;
            }
            string path = set switch { "wrack_pkw" => "res://assets/fahrzeuge/fahrzeug_gelaendewagen.glb", _ => null };
            if (path == null || !ResourceLoader.Exists(path)) continue;
            var car = GD.Load<PackedScene>(path).Instantiate<Node3D>();
            car.Position = pos; car.Rotation = new Vector3(0, MathF.Atan2(dir.X, dir.Y) + 0.25f, 0); car.Name = "Wrack";
            Verwittern(car);
            st.Root.AddChild(car);
        }
        // Lampen (S17, Ober-QS-Auflage Liste P): warmes Licht nur nah, ohne Schatten, aus ab 30 m
        foreach (var (c, sz, name, _) in p.Props)
            if (name == "Lampe")
                st.Root.AddChild(new OmniLight3D
                {
                    Position = c + new Vector3(0, sz.Y / 2 - 0.15f, 0), LightColor = new Color(1f, 0.78f, 0.52f), LightEnergy = p.State == PoiState.Intakt ? 0.9f : 0f,
                    OmniRange = 4.5f, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 25f, DistanceFadeLength = 5f, Name = "Lampe",
                });
        foreach (var (c, sz, lname, mat) in p.Litter)
        {
            if (DekoModelle.Place(st.Root, lname, c - new Vector3(0, sz.Y / 2, 0), YawOf(c, sz, lname), SeedOf(c)) != null) continue;
            int lid = st.Box(mat, c, sz, floor, false);
            st.Pieces[lid].Detail = true;
            st.Pieces[lid].Innen = lname is not ("Zierleiste" or "Fensterladen") && b.Footprint.Grow(0.3f).HasPoint(new Vector2(c.X, c.Z));   // Kleinkram drinnen ab 40 m aus, draußen bis 90 m
        }
        // Türblätter eines POIs: ein Bild (MultiMesh), je Tür nur Drehpunkt und Kollision (Leistungsprüfer 8.12.)
        var tuerBild = InteractWorld.NewBatch(st.Root, new Vector3(1.0f - 0.08f, 2.0f - 0.08f, 0.06f), Art.Wood);
        // Türblatt (1 × 2 Zellen), Angel an der linken Laibung
        var door = b.Openings.FirstOrDefault(o => o.Door);
        if (b.Enterable && p.Door && door.Door)
        {
            bool alongX = MathF.Abs(door.Out.Y) > 0.5f;
            var axis = alongX ? new Vector3(1, 0, 0) : new Vector3(0, 0, 1);
            const float dw = 1.0f, dh = 2.0f;
            var hinge = new Vector3(door.Pos.X, floor + (dh - 0.05f) / 2, door.Pos.Y) - axis * (dw / 2 - 0.03f);
            var leaf = p.GlassDoor ? GlasTuer(iw, st.Root, hinge, alongX ? 0 : -MathF.PI / 2, dw, dh)
                : iw.Create(st.Root, IKind.Door, hinge, alongX ? 0 : -MathF.PI / 2, new Vector3((dw - 0.06f) / 2, 0, 0), new Vector3(dw - 0.08f, dh - 0.08f, 0.06f), Art.Wood, batch: tuerBild);
            leaf.Tag = b.HouseId;
            int side = b.DoorSide;
            leaf.OpenYaw = side is 0 or 3 ? MathF.PI / 2 * 0.95f : -MathF.PI / 2 * 0.95f;
            if (p.GlassDoor) leaf.OpenYaw = -leaf.OpenYaw;   // v12 Tankstelle: Glastür schwenkt nach innen in den Laden statt schräg vor die Fassade
            // fluchtartig verlassen: Haustür steht offen (Ausgangszustand, siehe Interactable.Initial)
            if (p.State == PoiState.Intakt && System.Environment.GetEnvironmentVariable("LS_TUER_ZU") != "1") { leaf.Initial = 1; iw.SetState(leaf, 1); }   // LS_TUER_ZU nur Vorschau (Gegenlichtbild Anschlag)
        }
        // v14 Tankstelle: Kolben-R18-Türblatt (Door Pack Free, verwittert) statt Brett, wenn die Kolben-Zarge gesetzt ist
        PackedScene kolbenBlatt = p.Deko.Any(q => q.set.StartsWith("fab:kolben_fab_tuerrahmen_r18")) && ResourceLoader.Exists("res://assets/fab_ts/kolben_fab_tuerblatt_r18.glb")
            ? GD.Load<PackedScene>("res://assets/fab_ts/kolben_fab_tuerblatt_r18.glb") : null;
        void KolbenBlatt(Interactable lf)
        {
            foreach (var old in lf.Body.GetChildren()) if (old is MeshInstance3D mi) { mi.Visible = false; mi.QueueFree(); }
            var vis = kolbenBlatt.Instantiate<Node3D>(); vis.Name = "Tuerblatt_Kolben_R18";
            foreach (var gm in vis.FindChildren("*", "GeometryInstance3D", true, false)) ((GeometryInstance3D)gm).VisibilityRangeEnd = 55f;
            lf.Body.AddChild(vis);
        }
        // weitere Türblätter der angemeldeten Arten (Plan.Leaves)
        foreach (var (lpos, lout, ly, lopen) in p.Leaves)
        {
            bool alongX = MathF.Abs(lout.Y) > 0.5f;
            var axis = alongX ? new Vector3(1, 0, 0) : new Vector3(0, 0, 1);
            var hinge = new Vector3(lpos.X, ly + (2.0f - 0.05f) / 2, lpos.Y) - axis * (1.0f / 2 - 0.03f);
            var leaf = iw.Create(st.Root, IKind.Door, hinge, alongX ? 0 : -MathF.PI / 2, new Vector3((1.0f - 0.06f) / 2, 0, 0), new Vector3(1.0f - 0.08f, 2.0f - 0.08f, 0.06f), Art.Wood, batch: kolbenBlatt == null ? tuerBild : null);
            if (kolbenBlatt != null) KolbenBlatt(leaf);
            leaf.Tag = b.HouseId;
            leaf.OpenYaw = lout.X + lout.Y < 0 ? MathF.PI / 2 * 0.95f : -MathF.PI / 2 * 0.95f;   // wie die Haustür: öffnet nach innen
            if (lopen) { leaf.Initial = 1; iw.SetState(leaf, 1); }
        }
        // Behälter und Möbel (vom Generator geplant), je nach Zustand ausgedünnt
        iw.Seal(tuerBild);
        foreach (int i in p.KeepCrates) { var (pos, table) = b.Crates[i]; BuildingFactory.AddCrate(st.Root, containers, w, new Vector3(pos.X, floor + 0.4f, pos.Y), table, batch: kistenInnen); }
        KistenInstanzen.Add(st.Root, kistenInnen, true);
        KistenInstanzen.Add(st.Root, kistenAussen, false);
        foreach (int i in p.KeepFurniture)
        {
            // Möbel aus Teilen, jedes Teil mit eigener Kollision (Kollision nach Form); gut erhalten: Schranktüren offen
            foreach (var (c, sz, mat) in PoiFurniture.Parts(b.Furniture[i], b.Interior, floor, p.State == PoiState.Intakt))
            {
                int fid = st.Box(mat, c, sz, floor, true);
                st.Pieces[fid].Detail = true;
                st.Pieces[fid].Innen = true;
            }
        }
        if (bunker != null) BuildingFactory.Entrance(st, b, bunker, iw, r, floor);
        st.HausTag = 0;
        return p;
    }

    private static StandardMaterial3D _glasScheibe, _glasAlu, _glasGriff;

    /// <summary>Gerahmte Glastür (Tankstelle v10): Scheibe als getönte, durchsichtige Fläche, dunkler Alurahmen (Pfosten, Querholme, hoher Sockelholm),
    /// Quergriff beidseitig auf zwei Haltern. Kollision und Drehpunkt wie das Holzblatt (Angel links), alles hängt am Körper der Tür.</summary>
    private static Interactable GlasTuer(InteractWorld iw, Node parent, Vector3 hinge, float yaw, float dw, float dh)
    {
        _glasScheibe ??= new StandardMaterial3D
        {
            AlbedoColor = new Color(0.58f, 0.74f, 0.80f, 0.20f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.04f, Metallic = 0.2f,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel,
        };
        _glasAlu ??= new StandardMaterial3D { AlbedoColor = new Color(0.11f, 0.12f, 0.13f), Roughness = 0.42f, Metallic = 0.85f };
        _glasGriff ??= new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.74f, 0.76f), Roughness = 0.28f, Metallic = 1.0f };
        var size = new Vector3(dw - 0.08f, dh - 0.08f, 0.06f);
        var leaf = iw.Create(parent, IKind.Door, hinge, yaw, new Vector3((dw - 0.06f) / 2, 0, 0), size, _glasScheibe);
        const float f = 0.07f, t = 0.075f;
        void Bar(Vector3 pos, Vector3 sz, Material m) => leaf.Body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = sz, Material = m }, Position = pos, VisibilityRangeEnd = 110f });
        Bar(new Vector3(-size.X / 2 + f / 2, 0, 0), new Vector3(f, size.Y, t), _glasAlu);
        Bar(new Vector3(size.X / 2 - f / 2, 0, 0), new Vector3(f, size.Y, t), _glasAlu);
        Bar(new Vector3(0, size.Y / 2 - f / 2, 0), new Vector3(size.X, f, t), _glasAlu);
        Bar(new Vector3(0, -size.Y / 2 + 0.11f, 0), new Vector3(size.X, 0.22f, t), _glasAlu);
        Bar(new Vector3(0, -size.Y * 0.08f, 0), new Vector3(size.X - 2 * f, 0.045f, 0.05f), _glasAlu);   // Querholm auf Griffhöhe
        foreach (float sg in new[] { -1f, 1f })
        {
            leaf.Body.AddChild(new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.017f, BottomRadius = 0.017f, Height = 0.64f, RadialSegments = 10, Material = _glasGriff },
                Position = new Vector3(0, -size.Y * 0.08f, sg * 0.1f), Rotation = new Vector3(0, 0, MathF.PI / 2), VisibilityRangeEnd = 60f,
            });
            foreach (float px in new[] { -0.27f, 0.27f })
                Bar(new Vector3(px, -size.Y * 0.08f, sg * 0.065f), new Vector3(0.03f, 0.03f, 0.07f), _glasGriff);
        }
        return leaf;
    }

    /// <summary>Hülle aller Meshes eines Fab-Modells im Modellraum (für den Fußpunkt unten mittig).</summary>
    private static Aabb FabHuelle(Node3D mod)
    {
        Aabb? box = null;
        void Walk(Node n, Transform3D t)
        {
            var tt = n is Node3D n3 ? t * n3.Transform : t;
            if (n is MeshInstance3D mi && mi.Mesh != null) { var a = tt * mi.Mesh.GetAabb(); box = box is Aabb bb ? bb.Merge(a) : a; }
            foreach (var ch in n.GetChildren()) Walk(ch, tt);
        }
        foreach (var ch in mod.GetChildren()) Walk(ch, Transform3D.Identity);
        return box ?? new Aabb(Vector3.Zero, Vector3.Zero);
    }

    private static StandardMaterial3D _asphaltMat, _gehwegMat;
    /// <summary>Asphalt/Gehweg als Netz über dem Gelände (Raster 0,5 m), Aussparung unter dem Gebäude.</summary>
    private static MeshInstance3D AsphaltDecke(WorldGen w, Rect2 r, string art, Rect2 skip)
    {
        bool geh = art == "gehweg";
        float lift = geh ? 0.06f : 0.03f, step = 0.5f;
        int nx = Math.Max(1, (int)MathF.Ceiling(r.Size.X / step)), nz = Math.Max(1, (int)MathF.Ceiling(r.Size.Y / step));
        float dx = r.Size.X / nx, dz = r.Size.Y / nz;
        var s = new SurfaceTool(); s.Begin(Mesh.PrimitiveType.Triangles);
        var inner = skip.Grow(-0.35f);
        Vector3 V(float x, float z) => new(x, w.Height(x, z) + lift, z);
        Vector3 N(float x, float z) => new Vector3(w.Height(x - 0.3f, z) - w.Height(x + 0.3f, z), 0.6f, w.Height(x, z - 0.3f) - w.Height(x, z + 0.3f)).Normalized();
        void P(float x, float z) { s.SetNormal(N(x, z)); s.SetUV(new Vector2(x, z) / 3.5f); s.AddVertex(V(x, z)); }
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                float x0 = r.Position.X + i * dx, z0 = r.Position.Y + j * dz, x1 = x0 + dx, z1 = z0 + dz;
                if (skip.Size != Vector2.Zero && inner.HasPoint(new Vector2((x0 + x1) / 2, (z0 + z1) / 2))) continue;
                P(x0, z0); P(x1, z0); P(x1, z1);
                P(x0, z0); P(x1, z1); P(x0, z1);
            }
        ref var mat = ref geh ? ref _gehwegMat : ref _asphaltMat;
        mat ??= new StandardMaterial3D
        {
            AlbedoColor = geh ? new Color(0.62f, 0.6f, 0.56f) : new Color(0.2f, 0.2f, 0.205f), Roughness = geh ? 0.9f : 0.94f,
            AlbedoTexture = new NoiseTexture2D
            {
                Width = 256, Height = 256, Seamless = true,
                Noise = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular, Frequency = geh ? 0.05f : 0.12f, FractalOctaves = 3 },
                ColorRamp = new Gradient { Colors = new[] { new Color(0.72f, 0.72f, 0.72f), new Color(1f, 1f, 1f) }, Offsets = new[] { 0f, 1f } },
            },
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        return new MeshInstance3D { Mesh = s.Commit(), MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Name = geh ? "Gehweg" : "Asphalt", VisibilityRangeEnd = 160f };
    }
}
