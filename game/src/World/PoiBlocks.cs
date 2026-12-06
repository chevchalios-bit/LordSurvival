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
public static class PoiBlocks
{
    public const int StoreyCells = 3;
    public static bool Handles(BuildingKind k) => k is BuildingKind.House or BuildingKind.Hut or BuildingKind.GasStation;

    public struct Cell
    {
        public BShape Shape; public BMat Mat; public byte Rot;
        public Part Part;
        public Cell(BShape s, BMat m, int rot, Part p) { Shape = s; Mat = m; Rot = (byte)(rot & 3); Part = p; }
    }

    /// <summary>Bauteilgruppe (für Zustände und Prüfungen).</summary>
    public enum Part : byte { Fundament, Wand, Ecke, Fensterbank, Innenwand, Decke, Dach, Giebel, Vordach, Stuetze, Insel }

    public sealed class Plan
    {
        public int X0, Z0, X1, Z1, Yg;
        public readonly Dictionary<(int x, int y, int z), Cell> Cells = new();
        /// <summary>Zusatzteil in derselben Zelle wie ein Dachteil (Giebeldreieck unter der Schräge), getragen von diesem.</summary>
        public readonly Dictionary<(int x, int y, int z), Cell> Extra = new();
        public readonly HashSet<(int x, int y, int z)> Ground = new();
        /// <summary>Spannweite je Zelle nach der Statik (0 = steht auf dem Boden).</summary>
        public readonly Dictionary<(int x, int y, int z), int> Dist = new();
        /// <summary>Schutt aus Katalogformen (ru_s_* Schutthaufen, ru_b_* abgeschlagene Blöcke) auf dem Boden, je Zelle höchstens einer.</summary>
        public readonly List<(int x, int z, BShape s, int rot, BMat m)> Rubble = new();
        public readonly List<(Vector3 c, Vector3 s, string name)> Props = new();   // Koffer, Zapfsäulen …
        public readonly List<int> KeepFurniture = new(), KeepCrates = new();
        public bool Door = true;
        public Rect2 ShaftCells, HoleRect;    // Zellen ohne Fundament über einem Bunkerschacht und die Öffnung darin
        public bool HasShaft;
        public float ShaftSlabBottom;
        public int Removed;                   // durch den Zustand entfernte Zellen
        public int Dropped;                   // ohne Halt entfallen
        public readonly List<((int x, int y, int z) c, Part part)> DroppedCells = new();
        public PoiState State;
    }

    private static bool IsRafter(BShape s) => BaseBuilder.IsRafter(new BuildRec { Shape = s });
    /// <summary>Giebelwand 45° in Wandstärke (steigt bei Drehung 0 nach +x, dünn in z) und Giebelspitze unter dem First (Formenkatalog M2-27b).</summary>
    /// <summary>Wandecke mittig (Katalog wv_em_4, Schenkel nach +x und +z, Drehung wie Blocks.Rotate).</summary>
    public static BShape WallCorner => (BShape)Blocks.Find("wv_em_4");
    /// <summary>Dachplatte 45°, 0,25 m (Katalog dp_0_8_2), liegt wie die Schräge.</summary>
    public static BShape RoofPlate => (BShape)Blocks.Find("dp_0_8_2");
    public static BShape GableWall => (BShape)Blocks.Find("gw_0_8_w");
    public static BShape GableTop => (BShape)Blocks.Find("gwf_4_w");

    public static Vector3 CellCenter((int x, int y, int z) c) => new(c.x + 0.5f, c.y + 0.5f, c.z + 0.5f);

    // ------------------------------------------------------------------ Entwurf

    public static Plan Design(WorldGen w, Building b, Bunker bunker, Rng r)
    {
        var p = new Plan { State = b.State };
        var fp = b.Footprint;
        p.X0 = (int)MathF.Round(fp.Position.X - 0.5f); p.Z0 = (int)MathF.Round(fp.Position.Y - 0.5f);
        p.X1 = p.X0 + (int)MathF.Round(b.Size.X); p.Z1 = p.Z0 + (int)MathF.Round(b.Size.Y);
        p.Yg = (int)MathF.Round(b.GroundY);
        var mats = Materials(b, r);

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

        Foundation(w, p, p.X0, p.Z0, p.X1, p.Z1, mats.found, mats.floor);
        Walls(b, p, mats);
        if (b.Enterable) InnerWalls(b, p, mats.inner);
        int top = p.Yg + StoreyCells;
        if (b.Kind == BuildingKind.GasStation) { FlatRoof(p, top, mats); Canopy(w, b, p, r); }
        else GableRoof(p, top, mats);

        // über dem Keller oder Schacht tragen die feste Kellerdecke bzw. Platte (unzerstörbar, wie bisher)
        if (p.HasShaft)
            foreach (var k in p.Cells.Keys.Where(k => k.y == p.Yg && p.ShaftCells.HasPoint(new Vector2(k.x + 0.5f, k.z + 0.5f))).ToList()) p.Ground.Add(k);
        p.KeepFurniture.AddRange(Enumerable.Range(0, b.Furniture.Count));
        p.KeepCrates.AddRange(Enumerable.Range(0, b.Crates.Count));
        ApplyState(b, p, r);
        Settle(p);
        return p;
    }

    private static (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) Materials(Building b, Rng r)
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
                return (wall, wall, BMat.Putz, Ceiling(BMat.Holz), r.Chance(0.7) ? BMat.Holz : BMat.Blech, BMat.Beton, BMat.Holz);   // Dach Ziegel erst mit Dachziegel-Material des TA (Ziegel wirkt auf Schrägen wie Putz)
            }
        }
    }

    private static void Put(Plan p, int x, int y, int z, BShape s, BMat m, int rot, Part part) => p.Cells[(x, y, z)] = new Cell(s, m, rot, part);

    /// <summary>Fundament: unter dem ganzen Grundriss eine Lage Blöcke (Oberkante = Boden), am Hang bis ins Gelände verlängert.</summary>
    private static void Foundation(WorldGen w, Plan p, int x0, int z0, int x1, int z1, BMat m, BMat floor)
    {
        for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                if (p.HasShaft && p.ShaftCells.HasPoint(new Vector2(x + 0.5f, z + 0.5f))) continue;
                float hmin = MathF.Min(MathF.Min(w.Height(x, z), w.Height(x + 1, z)), MathF.Min(w.Height(x, z + 1), w.Height(x + 1, z + 1)));
                int bottom = Math.Clamp((int)MathF.Floor(hmin) - 1, p.Yg - 7, p.Yg - 1);
                bool inside = x > x0 && x < x1 && z > z0 && z < z1;
                // oberste Lage innen = Fußboden (Wohnhaus/Hütte Holzdielen), sonst Beton
                for (int y = bottom; y <= p.Yg - 1; y++) Put(p, x, y, z, BShape.Block, inside && y == p.Yg - 1 ? floor : m, 0, Part.Fundament);
                p.Ground.Add((x, bottom, z));
            }
    }

    private static bool IsOpening(Building b, int x, int z, bool door)
    {
        var c = new Vector2(x + 0.5f, z + 0.5f);
        foreach (var o in b.Openings) if (o.Door == door && o.Pos.DistanceTo(c) < 0.3f) return true;
        return false;
    }

    /// <summary>Außenwände: Ecken als Wandecke (wv_em_4), dazwischen Wandblöcke auf der Zellmitte; Tür 1 × 2 Zellen, Fenster 1 × 1 Zelle über 1,0 m Brüstung mit Sturz.</summary>
    private static void Walls(Building b, Plan p, (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) m)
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
                        if (dy == 0) Put(p, x, y, z, BShape.Wand, m.wall, rot, Part.Fensterbank);      // Brüstung 1,0 m (Maßstab M-06: 0,9–1,0 m)
                        if (dy == 1) continue;                                                        // Öffnung 1,0 × 1,0 m, Sturz bei 2,0 m
                        if (dy == 2) Put(p, x, y, z, BShape.Wand, m.wall, rot, Part.Wand);            // Sturz
                        continue;
                    }
                    Put(p, x, y, z, BShape.Wand, m.wall, rot, Part.Wand);
                }
        }
    }

    /// <summary>Trennwände auf Zellmitten mit einem Durchgang (1 × 2 Zellen) je Wand.</summary>
    private static void InnerWalls(Building b, Plan p, BMat m)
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

    /// <summary>Satteldach aus Schrägen (Traufe 0,5 m über die Wand), First als Dachfirst, Giebel aus Wandblöcken, darunter die Decke.</summary>
    private static void GableRoof(Plan p, int y0, (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) m)
    {
        for (int x = p.X0 + 1; x < p.X1; x++)
            for (int z = p.Z0 + 1; z < p.Z1; z++) Put(p, x, y0, z, BShape.Platte, m.ceiling, 0, Part.Decke);
        bool ridgeZ = (p.X1 - p.X0) <= (p.Z1 - p.Z0);   // First über der langen Seite
        int a0 = ridgeZ ? p.X0 : p.Z0, a1 = ridgeZ ? p.X1 : p.Z1;   // quer zum First
        int b0 = ridgeZ ? p.Z0 : p.X0, b1 = ridgeZ ? p.Z1 : p.X1;   // längs des Firsts
        void P(int a, int y, int bb, BShape s, BMat mm, int rot, Part part) { if (ridgeZ) Put(p, a, y, bb, s, mm, rot, part); else Put(p, bb, y, a, s, mm, rot, part); }
        // Schräge steigt bei Drehung 0 nach +z, 1 nach −x, 2 nach −z, 3 nach +x
        int rotLow = ridgeZ ? 3 : 0, rotHigh = ridgeZ ? 1 : 2, rotFirst = ridgeZ ? 1 : 0;
        for (int k = 0; ; k++)
        {
            int l = a0 + k, h = a1 - k, y = y0 + k;
            if (l > h) break;
            for (int bb = b0; bb <= b1; bb++)
            {
                if (l == h) { P(l, y, bb, BShape.Dachfirst, m.roof, rotFirst, Part.Dach); continue; }
                // Über den Stirnwänden dünne Dachplatte statt Schräge: Ortgang 0,25 m, darunter sieht man die Giebelwand (keine Sägezähne)
                // Traufe (unterste Reihe über den Längswänden) ebenso als Dachplatte mit Deckenplatte darunter: innen kein Dachstreifen an der Decke, außen Untersicht
                var slope = bb == b0 || bb == b1 || k == 0 ? RoofPlate : BShape.Schraege;
                P(l, y, bb, slope, m.roof, rotLow, Part.Dach);
                P(h, y, bb, slope, m.roof, rotHigh, Part.Dach);
                if (k == 0 && bb != b0 && bb != b1)
                    foreach (int a in new[] { l, h }) p.Extra[ridgeZ ? (a, y, bb) : (bb, y, a)] = new Cell(BShape.Platte, m.ceiling, 0, Part.Decke);
            }
            // Giebeldreiecke in den Schrägen über den Stirnwänden (schließen die Treppenstufen des Giebels)
            foreach (int bb in new[] { b0, b1 })
            {
                void X(int a, BShape sh, int rot) { var key = ridgeZ ? (a, y, bb) : (bb, y, a); p.Extra[key] = new Cell(sh, m.wall, rot, Part.Giebel); }
                if (l == h) X(l, GableTop, ridgeZ ? 0 : 1);
                else { X(l, GableWall, ridgeZ ? 0 : 1); X(h, GableWall, ridgeZ ? 2 : 3); }
            }
            // Giebel an beiden Stirnseiten unter der Schräge
            for (int a = l + 1; a < h; a++)
            {
                P(a, y, b0, BShape.Wand, m.wall, ridgeZ ? 0 : 1, Part.Giebel);
                P(a, y, b1, BShape.Wand, m.wall, ridgeZ ? 0 : 1, Part.Giebel);
                if (k == 0)
                    foreach (int bb in new[] { b0, b1 })
                    {
                        // Deckenplatte in der Giebelzelle: schließt den Streifen zwischen Wand (Zellmitte) und Decke (Zellkante), außen ein schmales Gesims
                        var key = ridgeZ ? (a, y, bb) : (bb, y, a);
                        p.Extra[key] = new Cell(BShape.Platte, m.ceiling, 0, Part.Decke);
                    }
            }
        }
    }

    /// <summary>Flachdach: Decke als Platte, ringsum eine Attika aus vollen Blöcken.</summary>
    private static void FlatRoof(Plan p, int y0, (BMat wall, BMat corner, BMat inner, BMat ceiling, BMat roof, BMat found, BMat floor) m)
    {
        for (int x = p.X0; x <= p.X1; x++)
            for (int z = p.Z0; z <= p.Z1; z++)
            {
                bool edge = x == p.X0 || x == p.X1 || z == p.Z0 || z == p.Z1;
                if (edge) Put(p, x, y0, z, BShape.Block, m.roof, 0, Part.Dach);
                else Put(p, x, y0, z, BShape.Platte, m.ceiling, 0, Part.Decke);
            }
    }

    /// <summary>Tankstelle: Vorplatz aus Beton, Vordach aus Blech auf Stahlstützen (4 m lichte Höhe), Zapfinseln mit Zapfsäulen.</summary>
    private static void Canopy(WorldGen w, Building b, Plan p, Rng r)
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
            var ps = alongX ? new Vector3(0.55f, 1.7f, 0.35f) : new Vector3(0.35f, 1.7f, 0.55f);
            p.Props.Add((pc + new Vector3(0, ps.Y / 2, 0), ps, "Zapfsäule"));
        }
    }

    // ------------------------------------------------------------------ Zustände

    private static bool Above(Part part) => part is Part.Wand or Part.Ecke or Part.Fensterbank or Part.Innenwand or Part.Decke or Part.Dach or Part.Giebel or Part.Vordach or Part.Stuetze;

    private static void Remove(Plan p, (int x, int y, int z) c, Rng r, float rubble)
    {
        if (!p.Cells.TryGetValue(c, out var cell)) return;
        p.Cells.Remove(c);
        p.Removed++;
        if (r.Chance(rubble)) AddRubble(p, c, r, cell.Mat);
    }

    private static void AddRubble(Plan p, (int x, int y, int z) c, Rng r, BMat m)
    {
        var key = r.Chance(0.7) ? $"ru_s_{r.Int(1, 13)}" : $"ru_b_{r.Int(1, 7)}";
        int id = Blocks.Find(key);
        if (id < 0) return;
        p.Rubble.Add((c.x, c.z, (BShape)id, r.Int(0, 4), m));
    }

    private static BMat WallMat(Plan p) => p.Cells.Values.Where(v => v.Part == Part.Wand).Select(v => v.Mat).DefaultIfEmpty(BMat.Putz).First();

    private static void ApplyState(Building b, Plan p, Rng r)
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
                        var s = r2.Chance(0.5) ? new Vector3(0.7f, 0.25f, 0.45f) : new Vector3(0.5f, 0.35f, 0.3f);
                        p.Props.Add((new Vector3(at.X, p.Yg + s.Y / 2, at.Y), s, "Koffer"));
                    }
                    var room = b.RoomRect(b.RoomCount - 1).Grow(-0.8f);
                    if (room.Size.X > 0.5f && room.Size.Y > 0.5f)
                    {
                        var ch = room.Position + new Vector2((float)r2.Next() * room.Size.X, (float)r2.Next() * room.Size.Y);
                        foreach (var (c, sz, _) in PoiFurniture.FallenChair(new Vector3(ch.X, p.Yg, ch.Y))) p.Props.Add((c, sz, "Stuhl"));
                    }
                }
                break;
            case PoiState.Zerstoert:
            {
                // Wandlöcher, eingebrochene Dach- und Deckenstücke, Trümmer; ein Teil der Möbel fehlt
                var walls = p.Cells.Where(kv => kv.Value.Part is Part.Wand or Part.Giebel).Select(kv => kv.Key).OrderBy(k => k).ToList();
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
                var cols = p.Cells.Where(kv => kv.Value.Part is Part.Wand or Part.Ecke or Part.Innenwand or Part.Fensterbank or Part.Stuetze).Select(kv => (kv.Key.x, kv.Key.z)).Distinct().OrderBy(k => k).ToList();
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
    public static Plan Build(Structure st, Building b, Settlement s, List<BuildingFactory.ContainerInfo> containers, WorldGen w, InteractWorld iw, Bunker bunker, Rng r)
    {
        var p = Design(w, b, bunker, r);
        var ids = new Dictionary<(int, int, int), int>();
        foreach (var c in p.Cells.Keys.OrderBy(k => p.Dist[k]).ThenBy(k => k.y).ThenBy(k => k.x).ThenBy(k => k.z))
        {
            var cell = p.Cells[c];
            var sup = SupportsOf(p, c).Select(k => ids[k]).ToArray();
            ids[c] = st.Add(new Piece
            {
                Kind = PieceKind.Shaped, ShapeId = (ushort)cell.Shape, Rot4 = cell.Rot, Mat = BaseBuilder.PieceMat(cell.Mat), Block = (sbyte)cell.Mat,
                C = CellCenter(c), S = Vector3.One, FloorY = MathF.Min(c.y, p.Yg), MaxHp = BaseBuilder.MaxHp(cell.Shape, cell.Mat),
                Supports = sup, Need = 1,
            });
        }
        foreach (var (c, cell) in p.Extra.OrderBy(k => k.Key))
        {
            if (!ids.TryGetValue(c, out int host)) continue;   // Dachteil fehlt (Zustand, Statik)
            st.Add(new Piece
            {
                Kind = PieceKind.Shaped, ShapeId = (ushort)cell.Shape, Rot4 = cell.Rot, Mat = BaseBuilder.PieceMat(cell.Mat), Block = (sbyte)cell.Mat,
                C = CellCenter(c), S = Vector3.One, FloorY = p.Yg, MaxHp = BaseBuilder.MaxHp(cell.Shape, cell.Mat), Supports = new[] { host }, Need = 1,
            });
        }
        float floor = p.Yg;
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
        foreach (var (c, sz, name) in p.Props)
        {
            int id = st.Box(name == "Zapfsäule" ? Mat.Steel : name == "Stuhl" ? Mat.Wood : Mat.Carpet, c, sz, floor, true);
            st.Pieces[id].Detail = true;
            w.Obstacles.Add(new Rect2(new Vector2(c.X - sz.X / 2, c.Z - sz.Z / 2), new Vector2(sz.X, sz.Z)), c.Y - sz.Y / 2, c.Y + sz.Y / 2);
        }
        // Türblatt (1 × 2 Zellen), Angel an der linken Laibung
        var door = b.Openings.FirstOrDefault(o => o.Door);
        if (b.Enterable && p.Door && door.Door)
        {
            bool alongX = MathF.Abs(door.Out.Y) > 0.5f;
            var axis = alongX ? new Vector3(1, 0, 0) : new Vector3(0, 0, 1);
            const float dw = 1.0f, dh = 2.0f;
            var hinge = new Vector3(door.Pos.X, floor + (dh - 0.05f) / 2, door.Pos.Y) - axis * (dw / 2 - 0.03f);
            var leaf = iw.Create(st.Root, IKind.Door, hinge, alongX ? 0 : -MathF.PI / 2, new Vector3((dw - 0.06f) / 2, 0, 0), new Vector3(dw - 0.08f, dh - 0.08f, 0.06f), Art.Wood);
            leaf.Tag = b.HouseId;
            int side = b.DoorSide;
            leaf.OpenYaw = side is 0 or 3 ? MathF.PI / 2 * 0.95f : -MathF.PI / 2 * 0.95f;
            // fluchtartig verlassen: Haustür steht offen (Ausgangszustand, siehe Interactable.Initial)
            if (p.State == PoiState.Intakt) { leaf.Initial = 1; iw.SetState(leaf, 1); }
        }
        // Behälter und Möbel (vom Generator geplant), je nach Zustand ausgedünnt
        foreach (int i in p.KeepCrates) { var (pos, table) = b.Crates[i]; BuildingFactory.AddCrate(st.Root, containers, w, new Vector3(pos.X, floor + 0.4f, pos.Y), table); }
        foreach (int i in p.KeepFurniture)
        {
            // Möbel aus Teilen, jedes Teil mit eigener Kollision (Kollision nach Form); gut erhalten: Schranktüren offen
            foreach (var (c, sz, mat) in PoiFurniture.Parts(b.Furniture[i], b.Interior, floor, p.State == PoiState.Intakt))
            {
                int fid = st.Box(mat, c, sz, floor, true);
                st.Pieces[fid].Detail = true;
            }
        }
        if (bunker != null) BuildingFactory.Entrance(st, b, bunker, iw, r, floor);
        return p;
    }
}
