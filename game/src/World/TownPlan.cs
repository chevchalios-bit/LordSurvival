using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Zaunarten für Grundstücke (alle aus Katalogblöcken, Master v18 04d).</summary>
public enum FenceKind : byte { Lattenzaun, Jaegerzaun, Maschendraht, Bretterzaun, Koppelzaun, Bauzaun }

/// <summary>Befestigte Freiflächen im Ort.</summary>
public enum SquareKind : byte { Marktplatz, Dorfplatz, Parkplatz, Werkhof }

/// <summary>Nutzung eines Grundstücks.</summary>
public enum LotUse : byte { Wohnen, Hof, Laden, Supermarkt, Werkstatt, Industrie, Kirche, Oeffentlich, Tankstelle }

/// <summary>Grundstück eines Gebäudes (ab ls-gen-3.1): Ecken auf x,5 wie die Blockhäuser, Front = Türseite des Gebäudes.</summary>
public sealed class Parcel
{
    public Settlement Town;
    public Building Building;
    public Rect2 Rect;
    public LotUse Use;
    public FenceKind Back = FenceKind.Maschendraht;
    public bool OpenBack;
    public FenceKind? Front;          // null = offen zur Straße
    public bool FrontLow = true;
    public readonly List<Building> Extra = new();   // Nebengebäude im selben Grundstück (Schuppen, Scheune)
}

/// <summary>Zaunzelle im 1-m-Raster (Zellmitte x,5/z,5), entlang x (Rot 0) oder z (Rot 1).</summary>
public struct FenceCell
{
    public int X, Z; public bool AlongZ; public FenceKind Kind; public bool Low; public float Y; public Settlement Town;
}

public sealed class TownSquare
{
    public Settlement Town;
    public Rect2 Rect;
    public SquareKind Kind;
    public float Y;
}

/// <summary>
/// Stadtbild (Stadtplaner, ab ls-gen-3.1): Ortsgrundriss nach Gelände statt Kreisraster, Viertel mit sinnvoller Nachbarschaft
/// (Markt mit Kirche im Zentrum, Supermarkt mit Parkplatz, Werkstätten und Tankstelle an der Durchgangsstraße, Gewerbe an der
/// Hauptzufahrt, Höfe am Rand), Grundstücke mit Garten, Zaun, Einfahrt und – nicht überall – Garage.
/// Gebäudeformen baut der POI-Designer im Grundstück (Building.Lot, GarageSide). Ältere Generatorversionen bleiben unverändert.
/// </summary>
public sealed partial class WorldGen
{
    public bool TownPlan31 => Cfg.AtLeast("ls-gen-3.1");
    public readonly List<Parcel> Parcels = new();
    public readonly List<FenceCell> FenceCells = new();
    public readonly List<TownSquare> Squares = new();
    private readonly Dictionary<Settlement, TownGrid> _grids = new();

    private sealed class TownGrid
    {
        public float[] Xs, Zs;           // Rasterlinien relativ zur Ortsmitte (0 ist enthalten)
        public int Cx, Cz;               // Index der Linie 0
        public readonly HashSet<(int, int, int, int)> Edges = new();
        public Func<Vector2, bool> Inside;
        public float MainW, SideW;
        public float WidthX(int j) => j == Cz ? MainW : SideW;   // Straße entlang x auf Linie Zs[j]
        public float WidthZ(int i) => i == Cx ? MainW : SideW;
    }

    // ------------------------------------------------------------------ Straßenraster

    /// <summary>Ortsstraßen einer Kleinstadt oder Stadt: unregelmäßiges Raster, ausgefranster Rand, Sackgassen, breite Hauptachsen.</summary>
    private void PlanTownGrid31(Settlement s, Rng shared)
    {
        _industryDir[s] = MainApproach(s, shared);
        var r = new Rng(Rng.Mix(SeedHash, (ulong)s.Id + 0x57AD7_0031));
        bool city = s.Type == SettlementType.City;
        float pMin = city ? 50f : 40f, pMax = city ? 72f : 56f;
        float lim = s.Radius - 6f;
        float p1 = r.Range(0, MathF.Tau), p2 = r.Range(0, MathF.Tau), p3 = r.Range(0, MathF.Tau);
        float a1 = r.Range(0.05f, 0.11f), a2 = r.Range(0.04f, 0.09f), a3 = r.Range(0.02f, 0.05f);
        float Lim(Vector2 p)
        {
            var d = p - s.Pos; float th = MathF.Atan2(d.Y, d.X);
            return lim * MathF.Min(1f, 0.88f + a1 * MathF.Sin(2 * th + p1) + a2 * MathF.Sin(3 * th + p2) + a3 * MathF.Sin(5 * th + p3));
        }
        var g = new TownGrid { MainW = city ? 10f : 8f, SideW = city ? 7f : 6f };
        g.Inside = p => p.DistanceTo(s.Pos) <= Lim(p);
        float[] Lines()
        {
            var l = new List<float> { 0 };
            for (float x = 0; ;) { x += r.Range(pMin, pMax); if (x > lim) break; l.Add(x); }
            for (float x = 0; ;) { x -= r.Range(pMin, pMax); if (x < -lim) break; l.Add(x); }
            l.Sort(); return l.ToArray();
        }
        g.Xs = Lines(); g.Zs = Lines();
        g.Cx = Array.IndexOf(g.Xs, 0f); g.Cz = Array.IndexOf(g.Zs, 0f);
        Vector2 N(int i, int j) => s.Pos + new Vector2(g.Xs[i], g.Zs[j]);
        bool Ok(Vector2 a, Vector2 b)
        {
            if (!g.Inside(a) || !g.Inside(b)) return false;
            if (HasWater && (WaterDepth(a.X, a.Y) > 0.05f || WaterDepth(b.X, b.Y) > 0.05f || WaterDepth((a.X + b.X) / 2, (a.Y + b.Y) / 2) > 0.05f)) return false;
            return MathF.Abs(Height(a.X, a.Y) - Height(b.X, b.Y)) / a.DistanceTo(b) <= 0.14f;
        }
        int nx = g.Xs.Length, nz = g.Zs.Length;
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                if (i + 1 < nx && Ok(N(i, j), N(i + 1, j))) g.Edges.Add((i, j, i + 1, j));
                if (j + 1 < nz && Ok(N(i, j), N(i, j + 1))) g.Edges.Add((i, j, i, j + 1));
            }
        // Sackgassen und Lücken im Wohngebiet, ohne das Netz zu trennen; Hauptachsen bleiben
        foreach (var e in g.Edges.OrderBy(e => e.Item1 * 131 + e.Item2 * 17 + e.Item3 * 7 + e.Item4).ToList())
        {
            if (e.Item2 == e.Item4 && e.Item2 == g.Cz || e.Item1 == e.Item3 && e.Item1 == g.Cx) continue;
            var mid = (N(e.Item1, e.Item2) + N(e.Item3, e.Item4)) / 2;
            if (mid.DistanceTo(s.Pos) < lim * 0.45f || !r.Chance(city ? 0.07 : 0.11)) continue;
            g.Edges.Remove(e);
            if (!Connected(g)) g.Edges.Add(e);
        }
        // nur das mit der Mitte verbundene Netz behalten
        KeepCenterComponent(g);
        // zusammenhängende Abschnitte je Linie als Straßen anlegen
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx - 1;)
            {
                if (!g.Edges.Contains((i, j, i + 1, j))) { i++; continue; }
                int k = i; while (k < nx - 1 && g.Edges.Contains((k, j, k + 1, j))) k++;
                AddStreet(s, N(i, j), N(k, j), g.WidthX(j));
                i = k;
            }
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz - 1;)
            {
                if (!g.Edges.Contains((i, j, i, j + 1))) { j++; continue; }
                int k = j; while (k < nz - 1 && g.Edges.Contains((i, k, i, k + 1))) k++;
                AddStreet(s, N(i, j), N(i, k), g.WidthZ(i));
                j = k;
            }
        var ends = new List<Vector2>();
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int deg = Degree(g, i, j);
                if (deg > 0 && deg < 4) ends.Add(N(i, j));
            }
        if (ends.Count == 0) ends.Add(s.Pos);
        TrimApproaches(s, lim, ends);
        _grids[s] = g;
    }

    private static int Degree(TownGrid g, int i, int j) =>
        (g.Edges.Contains((i, j, i + 1, j)) ? 1 : 0) + (g.Edges.Contains((i - 1, j, i, j)) ? 1 : 0) + (g.Edges.Contains((i, j, i, j + 1)) ? 1 : 0) + (g.Edges.Contains((i, j - 1, i, j)) ? 1 : 0);

    private static HashSet<(int, int)> Reach(TownGrid g)
    {
        var seen = new HashSet<(int, int)>();
        var q = new Queue<(int, int)>();
        q.Enqueue((g.Cx, g.Cz)); seen.Add((g.Cx, g.Cz));
        while (q.Count > 0)
        {
            var (i, j) = q.Dequeue();
            foreach (var (a, b, ok) in new[] { (i + 1, j, g.Edges.Contains((i, j, i + 1, j))), (i - 1, j, g.Edges.Contains((i - 1, j, i, j))), (i, j + 1, g.Edges.Contains((i, j, i, j + 1))), (i, j - 1, g.Edges.Contains((i, j - 1, i, j))) })
                if (ok && seen.Add((a, b))) q.Enqueue((a, b));
        }
        return seen;
    }

    private static bool Connected(TownGrid g)
    {
        var seen = Reach(g);
        return g.Edges.All(e => seen.Contains((e.Item1, e.Item2)));
    }

    private static void KeepCenterComponent(TownGrid g)
    {
        var seen = Reach(g);
        g.Edges.RemoveWhere(e => !seen.Contains((e.Item1, e.Item2)));
    }

    // ------------------------------------------------------------------ Belegung Kleinstadt/Stadt

    private Parcel AddParcel(Settlement s, Building b, Rect2 lot, LotUse use)
    {
        b.Lot = lot;
        var p = new Parcel { Town = s, Building = b, Rect = lot, Use = use };
        Parcels.Add(p);
        return p;
    }

    private bool LotFree(Settlement s, Rect2 lot) =>
        !Parcels.Any(p => p.Town == s && p.Rect.Grow(-0.05f).Intersects(lot)) && !Squares.Any(q => q.Town == s && q.Rect.Intersects(lot)) && !RectOnRoad(lot, 0.3f);

    private void TownLayout31(Settlement s, Rng r, bool city)
    {
        var g = _grids[s];
        var ind = _industryDir.TryGetValue(s, out var dI) ? dI : new Vector2(1, 0);
        float lim = s.Radius - 6f;
        var blocks = new List<(int i, int j, Rect2 rect, bool[] front, District d, float rel)>();
        for (int i = 0; i < g.Xs.Length - 1; i++)
            for (int j = 0; j < g.Zs.Length - 1; j++)
            {
                var front = new[]
                {
                    g.Edges.Contains((i, j, i + 1, j)),           // 0 Nord (-Z)
                    g.Edges.Contains((i + 1, j, i + 1, j + 1)),   // 1 Ost (+X)
                    g.Edges.Contains((i, j + 1, i + 1, j + 1)),   // 2 Süd (+Z)
                    g.Edges.Contains((i, j, i, j + 1)),           // 3 West (-X)
                };
                if (!front.Any(f => f)) continue;
                float x0 = g.Xs[i] + (front[3] ? g.WidthZ(i) / 2 + 2f : 1f), x1 = g.Xs[i + 1] - (front[1] ? g.WidthZ(i + 1) / 2 + 2f : 1f);
                float z0 = g.Zs[j] + (front[0] ? g.WidthX(j) / 2 + 2f : 1f), z1 = g.Zs[j + 1] - (front[2] ? g.WidthX(j + 1) / 2 + 2f : 1f);
                var rect = new Rect2(s.Pos + new Vector2(x0, z0), new Vector2(x1 - x0, z1 - z0));
                var c = rect.GetCenter();
                if (!g.Inside(c) || rect.Size.X < 14 || rect.Size.Y < 14) continue;
                float rel = c.DistanceTo(s.Pos) / lim;
                var dir = (c - s.Pos).Normalized();
                District d = rel < (city ? 0.36f : 0.3f) ? District.Zentrum
                    : dir.Dot(ind) > 0.55f && rel > 0.45f ? District.Industrie
                    : rel < 0.58f && dir.Dot(ind) > 0.2f ? District.Gewerbe
                    : District.Wohnen;
                blocks.Add((i, j, rect, front, d, rel));
            }
        if (blocks.Count == 0) return;
        // Marktplatz: Block an der Mittelkreuzung mit den meisten Straßenseiten
        var center = blocks.Where(b => (b.i == g.Cx || b.i == g.Cx - 1) && (b.j == g.Cz || b.j == g.Cz - 1)).OrderByDescending(b => b.front.Count(f => f)).ThenBy(b => b.rect.GetCenter().DistanceTo(s.Pos)).FirstOrDefault();
        if (center.rect.Size != Vector2.Zero)
        {
            var sz = new Vector2(MathF.Min(center.rect.Size.X, city ? 44f : 34f), MathF.Min(center.rect.Size.Y, city ? 44f : 34f));
            // zur Kreuzung hin bündig, damit der Platz an den Hauptstraßen liegt
            var corner = s.Pos;
            var pos = new Vector2(corner.X >= center.rect.End.X - 1 ? center.rect.End.X - sz.X : center.rect.Position.X, corner.Y >= center.rect.End.Y - 1 ? center.rect.End.Y - sz.Y : center.rect.Position.Y);
            var sq = new Rect2(pos, sz);
            Squares.Add(new TownSquare { Town = s, Rect = sq, Kind = SquareKind.Marktplatz });
        }
        bool church = r.Chance(city ? 0.7 : 0.85), market = r.Chance(city ? 0.95 : 0.8);
        // Zentrum zuerst (Kirche am Markt, Supermarkt), dann Gewerbe, Industrie, Wohnen
        foreach (var bl in blocks.OrderBy(b => b.d == District.Zentrum ? 0 : b.d == District.Gewerbe ? 1 : b.d == District.Industrie ? 2 : 3).ThenBy(b => b.rel))
        {
            if (bl.i == center.i && bl.j == center.j)
            {
                // Rest des Marktblocks: Läden an den übrigen Straßenseiten
                PerimeterLots(s, r, bl.rect, bl.front, District.Zentrum, city);
                continue;
            }
            if (r.Chance(city ? 0.03 : 0.06) && bl.d == District.Wohnen) continue;   // Brache, Park
            switch (bl.d)
            {
                case District.Zentrum:
                    if (church && ChurchOnMarket(s, r, bl.rect, bl.front)) church = false;
                    else if (market && Supermarket(s, r, bl.rect, bl.front)) market = false;
                    if (city) CityBlocks31(s, r, bl.rect, bl.front, bl.rel);
                    else PerimeterLots(s, r, bl.rect, bl.front, District.Zentrum, city);
                    break;
                case District.Gewerbe:
                    if (market && Supermarket(s, r, bl.rect, bl.front)) market = false;
                    PerimeterLots(s, r, bl.rect, bl.front, District.Gewerbe, city);
                    break;
                case District.Industrie:
                    IndustryYard(s, r, bl.rect, bl.front);
                    break;
                default:
                    PerimeterLots(s, r, bl.rect, bl.front, District.Wohnen, city);
                    break;
            }
        }
    }

    private static Vector2 SideOut(int side) => side switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };

    /// <summary>Rechteck an einer Blockseite: Breite entlang der Seite ab Position t, Tiefe ins Blockinnere.</summary>
    private static Rect2 AlongSide(Rect2 blk, int side, float t, float w, float depth)
    {
        return side switch
        {
            0 => new Rect2(blk.Position.X + t, blk.Position.Y, w, depth),
            2 => new Rect2(blk.Position.X + t, blk.End.Y - depth, w, depth),
            3 => new Rect2(blk.Position.X, blk.Position.Y + t, depth, w),
            _ => new Rect2(blk.End.X - depth, blk.Position.Y + t, depth, w),
        };
    }

    /// <summary>Gebäuderechteck im Grundstück: Front an der Straßenseite mit Abstand, seitlich ab Position a.</summary>
    private static Rect2 InLot(Rect2 lot, int side, float setback, float a, float w, float d)
    {
        return side switch
        {
            0 => new Rect2(lot.Position.X + a, lot.Position.Y + setback, w, d),
            2 => new Rect2(lot.Position.X + a, lot.End.Y - setback - d, w, d),
            3 => new Rect2(lot.Position.X + setback, lot.Position.Y + a, d, w),
            _ => new Rect2(lot.End.X - setback - d, lot.Position.Y + a, d, w),
        };
    }

    private Building PlaceRect(Settlement s, BuildingKind kind, Rect2 rect, float h, Rng r, District d, bool enterable, int doorSide)
    {
        if (Overlaps(s, rect, 1.5f) || RectOnRoad(rect, 1.0f)) return null;
        if (Squares.Any(q => q.Town == s && q.Rect.Grow(1f).Intersects(rect))) return null;
        var b = MakeBuilding(s, kind, rect.GetCenter(), rect.Size, h, r, enterable);
        b.District = d; b.DoorSide = doorSide;
        s.Buildings.Add(b);
        return b;
    }

    /// <summary>Grundstücke rund um einen Block, je Straßenseite eine Reihe (Ecken: längere Seite zuerst).</summary>
    private void PerimeterLots(Settlement s, Rng r, Rect2 blk, bool[] front, District d, bool city)
    {
        var sides = Enumerable.Range(0, 4).Where(k => front[k]).OrderByDescending(k => k is 0 or 2 ? blk.Size.X : blk.Size.Y).ToList();
        foreach (int side in sides)
        {
            bool alongX = side is 0 or 2;
            float len = alongX ? blk.Size.X : blk.Size.Y, across = alongX ? blk.Size.Y : blk.Size.X;
            bool opposite = front[(side + 2) % 4];
            float depthMax = d switch { District.Zentrum => 22f, District.Gewerbe => 30f, _ => city ? 28f : 34f };
            float depth = MathF.Min(depthMax, opposite ? across / 2 : across);
            if (depth < 12f) continue;
            for (float t = 0; t < len - 8f;)
            {
                float w = d switch
                {
                    District.Zentrum => r.Range(10f, 15f),
                    District.Gewerbe => r.Range(20f, 28f),
                    _ => city ? r.Range(13f, 17f) : r.Range(14f, 20f),
                };
                if (t + w > len) w = len - t;
                if (len - t - w < 8f) w = len - t;   // kein Reststreifen
                var lot = AlongSide(blk, side, t, w, depth);
                t += w;
                if (!LotFree(s, lot)) continue;
                switch (d)
                {
                    case District.Zentrum: ShopLot(s, r, lot, side); break;
                    case District.Gewerbe: WorkshopLot(s, r, lot, side); break;
                    default: HomeLot(s, r, lot, side, city ? 0.35 : 0.45, false); break;
                }
            }
        }
    }

    /// <summary>Wohngrundstück: Haus mit Vorgarten, Garten hinten, Einfahrt seitlich, Garage bei einem Teil der Häuser.</summary>
    private Building HomeLot(Settlement s, Rng r, Rect2 lot, int side, double garageChance, bool village)
    {
        bool alongX = side is 0 or 2;
        float lotW = alongX ? lot.Size.X : lot.Size.Y, lotD = alongX ? lot.Size.Y : lot.Size.X;
        if (r.Chance(0.08)) return null;   // leeres Grundstück
        float w = r.Range(8f, 12f), d = MathF.Min(r.Range(8f, 11f), lotD - 9f);
        if (d < 7f) return null;
        bool garage = r.Chance(garageChance) && lotW >= 7.5f + 4f + 2.5f;
        w = garage ? MathF.Min(w, lotW - 4f - 2.5f) : MathF.Min(w, lotW - 3f);
        if (w < 7f) return null;
        float setback = r.Range(4f, 6.5f);
        // Einfahrtsseite: links oder rechts vom Haus (in Lot-Koordinaten a=0 ist die kleinere x- bzw. z-Seite)
        bool driveLow = r.Chance(0.5);
        float gw = garage ? 4f : 0f;
        if (garage) d = MathF.Max(d, MathF.Min(9f, lotD - 9f));
        if (garage && d < 8f) { garage = false; gw = 0; }
        // Garage liegt im Bauplatz (PoiPlan.Articulate schneidet sie an GarageSide ab, PoiBlocks.Garage baut sie, vorne bündig)
        float a = garage ? (driveLow ? 1f : lotW - 1f - gw - w) : (lotW - w) / 2;
        var rect = InLot(lot, side, setback, a, w + gw, d);
        var b = PlaceRect(s, BuildingKind.House, rect, r.Chance(0.45) ? 6.2f : 3.3f, r, District.Wohnen, true, side);
        if (b == null) return null;
        var p = AddParcel(s, b, lot, LotUse.Wohnen);
        if (garage) b.GarageSide = alongX ? (driveLow ? 3 : 1) : (driveLow ? 0 : 2);
        p.Front = r.Chance(village ? 0.45 : 0.35) ? null : r.Chance(0.5) ? FenceKind.Jaegerzaun : FenceKind.Lattenzaun;
        p.Back = village ? (r.Chance(0.5) ? FenceKind.Lattenzaun : FenceKind.Maschendraht) : (r.Chance(0.55) ? FenceKind.Maschendraht : FenceKind.Bretterzaun);
        p.OpenBack = r.Chance(0.15);   // offene Gärten ohne Zaun hinten und seitlich
        // Gartenschuppen hinten im Garten
        if (r.Chance(0.3) && lotD - setback - d > 9f)
        {
            var sh = InLot(lot, side, lotD - 5.5f, r.Range(1.5f, MathF.Max(1.6f, lotW - 6f)), 4f, 3.5f);
            var shed = PlaceRect(s, BuildingKind.Shed, sh, 2.6f, r, District.Wohnen, false, side);
            if (shed != null) { shed.Lot = lot; p.Extra.Add(shed); }
        }
        return b;
    }

    private void ShopLot(Settlement s, Rng r, Rect2 lot, int side)
    {
        bool alongX = side is 0 or 2;
        float lotW = alongX ? lot.Size.X : lot.Size.Y, lotD = alongX ? lot.Size.Y : lot.Size.X;
        float w = lotW - r.Range(0.8f, 2f), d = MathF.Min(r.Range(10f, 14f), lotD - 2f);
        var rect = InLot(lot, side, 0.5f, (lotW - w) / 2, w, d);
        var kind = r.Chance(0.8) ? BuildingKind.Shop : BuildingKind.Workshop;
        float h = r.Chance(0.5) ? 6.2f : 9.3f;
        var b = PlaceRect(s, kind, rect, h, r, District.Zentrum, kind == BuildingKind.Workshop || h < 8f, side);
        if (b == null) return;
        var p = AddParcel(s, b, lot, LotUse.Laden);
        p.Front = null; p.Back = FenceKind.Bretterzaun;   // Hinterhof
    }

    private void WorkshopLot(Settlement s, Rng r, Rect2 lot, int side)
    {
        bool alongX = side is 0 or 2;
        float lotW = alongX ? lot.Size.X : lot.Size.Y, lotD = alongX ? lot.Size.Y : lot.Size.X;
        float w = MathF.Min(lotW - 6f, r.Range(10f, 14f)), d = MathF.Min(lotD - 8f, r.Range(10f, 14f));
        if (w < 8f || d < 8f) return;
        // Werkstatt hinten, Hof mit Stellplätzen zur Straße
        var rect = InLot(lot, side, lotD - d - 1.5f, r.Chance(0.5) ? 1.5f : lotW - w - 1.5f, w, d);
        var b = PlaceRect(s, BuildingKind.Workshop, rect, 4.6f, r, District.Gewerbe, true, side);
        if (b == null) return;
        var p = AddParcel(s, b, lot, LotUse.Werkstatt);
        p.Front = FenceKind.Maschendraht; p.FrontLow = false; p.Back = FenceKind.Maschendraht;
        Squares.Add(new TownSquare { Town = s, Rect = InLot(lot, side, 1f, 1f, lotW - 2f, MathF.Max(4f, lotD - d - 4f)), Kind = SquareKind.Werkhof });
    }

    private bool Supermarket(Settlement s, Rng r, Rect2 blk, bool[] front)
    {
        int side = Enumerable.Range(0, 4).Where(k => front[k]).OrderByDescending(k => k is 0 or 2 ? blk.Size.X : blk.Size.Y).FirstOrDefault(-1);
        if (side < 0) return false;
        bool alongX = side is 0 or 2;
        float len = alongX ? blk.Size.X : blk.Size.Y, across = alongX ? blk.Size.Y : blk.Size.X;
        if (len < 34f || across < 40f) return false;
        float w = MathF.Min(len - 4f, r.Range(26f, 36f)), d = r.Range(20f, 26f);
        float park = MathF.Min(across - d - 2f, r.Range(16f, 22f));
        if (park < 14f) return false;
        var lot = AlongSide(blk, side, (len - w - 4f) / 2, w + 4f, d + park + 2f);
        if (!LotFree(s, lot)) return false;
        var rect = InLot(lot, side, park + 1f, 2f, w, d);
        var b = PlaceRect(s, BuildingKind.Shop, rect, 6.2f, r, District.Zentrum, true, side);
        if (b == null) return false;
        var p = AddParcel(s, b, lot, LotUse.Supermarkt);
        p.Front = null; p.Back = FenceKind.Maschendraht;
        Squares.Add(new TownSquare { Town = s, Rect = InLot(lot, side, 0f, 0f, w + 4f, park), Kind = SquareKind.Parkplatz });
        return true;
    }

    private bool ChurchOnMarket(Settlement s, Rng r, Rect2 blk, bool[] front)
    {
        var sq = Squares.FirstOrDefault(q => q.Town == s && q.Kind == SquareKind.Marktplatz);
        if (sq == null) return false;
        // Front zur Straßenseite, die dem Markt am nächsten liegt
        int side = Enumerable.Range(0, 4).Where(k => front[k]).OrderBy(k => (blk.GetCenter() + SideOut(k) * 10f).DistanceTo(sq.Rect.GetCenter())).FirstOrDefault(-1);
        if (side < 0) return false;
        bool alongX = side is 0 or 2;
        float len = alongX ? blk.Size.X : blk.Size.Y, across = alongX ? blk.Size.Y : blk.Size.X;
        float w = r.Range(12f, 16f), d = r.Range(24f, 30f);
        if (len < w + 8f || across < d + 6f) return false;
        var lot = AlongSide(blk, side, (len - w - 8f) / 2, w + 8f, d + 6f);
        if (!LotFree(s, lot)) return false;
        var b = PlaceRect(s, BuildingKind.Church, InLot(lot, side, 2f, 4f, w, d), 9f, r, District.Zentrum, true, side);
        if (b == null) return false;
        var p = AddParcel(s, b, lot, LotUse.Kirche);
        p.Front = null; p.Back = FenceKind.Maschendraht;
        return true;
    }

    private void CityBlocks31(Settlement s, Rng r, Rect2 blk, bool[] front, float rel)
    {
        // Stadtkern: geschlossene Blockrandbebauung entlang der Straßenseiten, Innenhof frei
        foreach (int side in Enumerable.Range(0, 4).Where(k => front[k]))
        {
            bool alongX = side is 0 or 2;
            float len = alongX ? blk.Size.X : blk.Size.Y;
            for (float t = 0; t < len - 8f;)
            {
                float w = MathF.Min(r.Range(12f, 20f), len - t);
                if (len - t - w < 8f) w = len - t;
                var lot = AlongSide(blk, side, t, w, MathF.Min(16f, (alongX ? blk.Size.Y : blk.Size.X) / 2));
                t += w;
                if (!LotFree(s, lot)) continue;
                float cf = 1f - Math.Clamp(rel, 0, 1);
                float h = (14f + 28f * (0.25f + 0.75f * cf)) * r.Range(0.55f, 1.1f);
                var b = PlaceRect(s, BuildingKind.CityBlock, lot.Grow(-0.8f), MathF.Round(h / 3.1f) * 3.1f, r, rel < 0.4f ? District.Zentrum : District.Gewerbe, false, side);
                if (b == null) continue;
                b.Ruined = r.Chance(0.55);
                var p = AddParcel(s, b, lot, LotUse.Laden); p.Front = null; p.Back = FenceKind.Bretterzaun;
            }
        }
    }

    private void IndustryYard(Settlement s, Rng r, Rect2 blk, bool[] front)
    {
        int side = Enumerable.Range(0, 4).Where(k => front[k]).OrderByDescending(k => k is 0 or 2 ? blk.Size.X : blk.Size.Y).FirstOrDefault(-1);
        if (side < 0) return;
        var lot = blk.Grow(-0.5f);
        if (!LotFree(s, lot)) return;
        bool alongX = side is 0 or 2;
        float len = alongX ? lot.Size.X : lot.Size.Y, across = alongX ? lot.Size.Y : lot.Size.X;
        int halls = len > 50f && r.Chance(0.5) ? 2 : 1;
        Building first = null;
        for (int k = 0; k < halls; k++)
        {
            float seg = len / halls;
            float w = MathF.Min(seg - 6f, r.Range(16f, 26f)), d = MathF.Min(across - 14f, r.Range(12f, 18f));
            if (w < 10f || d < 10f) continue;
            var kind = r.Chance(0.7) ? BuildingKind.Warehouse : BuildingKind.Workshop;
            var b = PlaceRect(s, kind, InLot(lot, side, across - d - 2f, seg * k + (seg - w) / 2, w, d), kind == BuildingKind.Warehouse ? r.Range(6.5f, 8f) : 4.6f, r, District.Industrie, true, side);
            if (b == null) continue;
            if (first == null) { first = b; var p = AddParcel(s, b, lot, LotUse.Industrie); p.Front = r.Chance(0.5) ? FenceKind.Bauzaun : FenceKind.Maschendraht; p.FrontLow = false; p.Back = FenceKind.Maschendraht; }
            else { b.Lot = lot; Parcels.Last(q => q.Building == first).Extra.Add(b); }
        }
        if (first != null) Squares.Add(new TownSquare { Town = s, Rect = InLot(lot, side, 1f, 2f, len - 4f, MathF.Max(6f, across - 20f)), Kind = SquareKind.Werkhof });
    }

    // ------------------------------------------------------------------ Dörfer, Weiler, Einzellagen

    /// <summary>Dorfplatz an der Ortsmitte, dann Grundstücke um alle Gebäude (wachsen bis Straße, Nachbar oder Höchstmaß).</summary>
    private void VillageParcels31(Settlement s, Rng r)
    {
        if (s.Type == SettlementType.Village)
        {
            for (float sz = 22f; sz >= 12f; sz -= 2f)
            {
                var sq = new Rect2(s.Pos - new Vector2(sz, sz) / 2, new Vector2(sz, sz));
                // an der Kreuzung: Platz darf an die Straße grenzen, aber kein Gebäude berühren
                if (s.Buildings.Any(b => b.Footprint.Grow(2f).Intersects(sq))) continue;
                Squares.Add(new TownSquare { Town = s, Rect = sq, Kind = SquareKind.Dorfplatz });
                break;
            }
        }
        for (int bi = 0; bi < s.Buildings.Count; bi++)
        {
            var b = s.Buildings[bi];
            if (Parcels.Any(p => p.Building == b || p.Extra.Contains(b))) continue;
            if (b.Kind is BuildingKind.Shed && s.Type is SettlementType.Village or SettlementType.Hamlet) continue;   // gehört zum Nachbarhaus
            var use = b.Kind switch
            {
                BuildingKind.Farmhouse or BuildingKind.Barn => LotUse.Hof, BuildingKind.Church => LotUse.Kirche, BuildingKind.Shop => LotUse.Laden,
                BuildingKind.FireStation => LotUse.Oeffentlich, BuildingKind.Workshop => LotUse.Werkstatt, BuildingKind.RestStop => LotUse.Tankstelle, BuildingKind.GasStation => LotUse.Tankstelle,
                _ => LotUse.Wohnen,
            };
            if (b.Kind is BuildingKind.Hut or BuildingKind.RestStop or BuildingKind.GasStation) continue;
            var extra = new List<Building>();
            // Hof: Scheune und Schuppen direkt dahinter gehören dazu
            if (use == LotUse.Hof || b.Kind == BuildingKind.House)
                for (int k = bi + 1; k < Math.Min(s.Buildings.Count, bi + 3); k++)
                {
                    var o = s.Buildings[k];
                    if (o.Kind is BuildingKind.Barn or BuildingKind.Shed && o.Center.DistanceTo(b.Center) < 30f) extra.Add(o);
                    else break;
                }
            bool home = b.Kind is BuildingKind.House or BuildingKind.Farmhouse;
            // Nebengebäude nur dazunehmen, wenn das gemeinsame Rechteck niemanden schneidet
            if (extra.Count > 0)
            {
                var all = extra.Aggregate(b.Plot, (a, o) => a.Merge(o.Plot));
                bool clash = RectOnRoad(all, 0.3f) || Parcels.Any(p => p.Town == s && p.Rect.Grow(-0.05f).Intersects(all))
                    || s.Buildings.Any(o => o != b && !extra.Contains(o) && o.Plot.Intersects(all));
                if (clash) extra.Clear();
            }
            var lot = GrowLot(s, b, extra, use == LotUse.Hof ? 22f : 12f, use == LotUse.Hof ? 10f : 4.5f, 7f);
            if (Parcels.Any(p => p.Town == s && p.Rect.Grow(-0.05f).Intersects(lot)) || RectOnRoad(lot, 0.6f)) continue;   // kein sauberes Grundstück: Gebäude bleibt ohne Zaun
            var p = AddParcel(s, b, lot, use);
            foreach (var o in extra) { o.Lot = lot; p.Extra.Add(o); }
            if (use == LotUse.Hof) { p.Back = FenceKind.Koppelzaun; p.Front = FenceKind.Koppelzaun; p.FrontLow = false; }
            else if (use == LotUse.Kirche) { p.Back = FenceKind.Maschendraht; p.Front = null; }
            else if (home) { p.Front = r.Chance(0.45) ? null : r.Chance(0.5) ? FenceKind.Jaegerzaun : FenceKind.Lattenzaun; p.Back = r.Chance(0.6) ? FenceKind.Lattenzaun : FenceKind.Maschendraht; }
            else { p.Front = null; p.Back = FenceKind.Bretterzaun; }
        }
    }

    /// <summary>Garagen außerhalb der Städte (vor PlanBlockPois): an einer Seitenwand neben der Front, nicht zur Straße und nicht an jedem Haus.</summary>
    private void PlanGarages31()
    {
        foreach (var s in Settlements)
        {
            if (s.Type is SettlementType.Town or SettlementType.City) continue;
            var r = new Rng(Rng.Mix(SeedHash, (ulong)s.Id + 0x6A7A6E));
            double chance = s.Type switch { SettlementType.Village => 0.32, SettlementType.Hamlet => 0.22, _ => 0.15 };
            foreach (var b in s.Buildings)
            {
                if (b.Kind is not (BuildingKind.House or BuildingKind.Farmhouse) || !r.Chance(chance)) continue;
                bool alongX = b.DoorSide is 0 or 2;
                foreach (int gs in r.Chance(0.5) ? (alongX ? new[] { 1, 3 } : new[] { 0, 2 }) : (alongX ? new[] { 3, 1 } : new[] { 2, 0 }))
                {
                    var o = SideOut(gs);
                    var probe = new Rect2(b.Center + o * ((gs is 1 or 3 ? b.Size.X : b.Size.Y) / 2 + 2f) - new Vector2(2, 2), new Vector2(4, 4));
                    if (RectOnRoad(probe, 0.5f)) continue;   // Garagentor nie direkt zur Fahrbahn der Seite
                    b.GarageSide = gs; break;
                }
            }
        }
    }

    /// <summary>Grundstück um ein Gebäude wachsen lassen: vorne bis 0,5 m vor die Straße, hinten und seitlich bis Höchstmaß, nie in Nachbarn.</summary>
    private Rect2 GrowLot(Settlement s, Building b, List<Building> extra, float back, float sideMax, float frontMax)
    {
        var lot = b.Plot;
        foreach (var o in extra) lot = lot.Merge(o.Plot);
        // Nachbarn halber Mindestabstand: zwei Grundstücke teilen sich den Zwischenraum
        var others = s.Buildings.Where(o => o != b && !extra.Contains(o)).Select(o => o.Plot.Grow(0.75f)).ToList();
        bool Free(Rect2 q) => !others.Any(o => o.Intersects(q)) && !RectOnRoad(q, 0.8f)
            && !Parcels.Any(p => p.Town == s && p.Rect.Grow(-0.05f).Intersects(q)) && !Squares.Any(p => p.Town == s && p.Rect.Intersects(q));
        int fs = b.DoorSide, bs = (fs + 2) % 4;
        var lim = new float[4];
        lim[fs] = frontMax; lim[bs] = back; lim[(fs + 1) % 4] = sideMax; lim[(fs + 3) % 4] = sideMax;
        var grown = new float[4];
        for (bool any = true; any;)
        {
            any = false;
            for (int k = 0; k < 4; k++)
            {
                if (grown[k] >= lim[k]) continue;
                const float st = 0.5f;
                var q = k switch
                {
                    0 => new Rect2(lot.Position.X, lot.Position.Y - st, lot.Size.X, lot.Size.Y + st),
                    1 => new Rect2(lot.Position.X, lot.Position.Y, lot.Size.X + st, lot.Size.Y),
                    2 => new Rect2(lot.Position.X, lot.Position.Y, lot.Size.X, lot.Size.Y + st),
                    _ => new Rect2(lot.Position.X - st, lot.Position.Y, lot.Size.X + st, lot.Size.Y),
                };
                // Streifen, der dazukommt, muss frei sein (das Gebäude selbst darf nah an Nachbarn stehen)
                var strip = k switch
                {
                    0 => new Rect2(lot.Position.X, lot.Position.Y - st, lot.Size.X, st),
                    1 => new Rect2(lot.End.X, lot.Position.Y, st, lot.Size.Y),
                    2 => new Rect2(lot.Position.X, lot.End.Y, lot.Size.X, st),
                    _ => new Rect2(lot.Position.X - st, lot.Position.Y, st, lot.Size.Y),
                };
                if (!Free(strip.Grow(-0.01f))) { grown[k] = lim[k]; continue; }
                lot = q; grown[k] += st; any = true;
            }
        }
        return lot;
    }

    // ------------------------------------------------------------------ Tankstelle an der Durchgangsstraße

    /// <summary>Tankstelle direkt an einer überörtlichen Straße am Ortseingang (ab 3.1), sonst false.</summary>
    private bool GasStationOnThroughRoad(Settlement s, Rng r)
    {
        var roads = Roads.Where(x => x.Class is RoadClass.Bundesstrasse or RoadClass.Landstrasse or RoadClass.Kreisstrasse or RoadClass.Umgehung).ToList();
        var spots = new List<(Vector2 p, Vector2 side)>();
        foreach (var road in roads)
            for (int k = 0; k < road.Points.Count - 1; k++)
            {
                var a = road.Points[k]; var b = road.Points[k + 1];
                float l = a.DistanceTo(b);
                for (float t = 0; t < l; t += 6f)
                {
                    var q = a.Lerp(b, t / MathF.Max(l, 1e-3f));
                    float d = q.DistanceTo(s.Pos);
                    if (d < s.Radius * 0.5f || d > s.Radius + 60f) continue;
                    var tan = (b - a).Normalized();
                    if (MathF.Abs(tan.X) > 0.5f && MathF.Abs(tan.Y) > 0.5f) continue;   // Diagonale: Grundstück stünde schräg zur Straße
                    var perp = new Vector2(-tan.Y, tan.X);
                    var side = MathF.Abs(perp.X) > MathF.Abs(perp.Y) ? new Vector2(MathF.Sign(perp.X), 0) : new Vector2(0, MathF.Sign(perp.Y));
                    spots.Add((q + side * (road.Width / 2), side));
                    spots.Add((q - side * (road.Width / 2), -side));
                }
            }
        for (int t = 0; t < 120 && spots.Count > 0; t++)
        {
            var (p, side) = spots[r.Int(0, spots.Count)];
            var lotSz = MathF.Abs(side.X) > 0.5f ? new Vector2(18, 24) : new Vector2(24, 18);
            var c = p + side * ((MathF.Abs(side.X) > 0.5f ? lotSz.X : lotSz.Y) / 2 + 2.5f);
            var rect = new Rect2(c - lotSz / 2, lotSz);
            if (Overlaps(s, rect, 2.5f) || RectOnRoad(rect, 0.8f) || !LotFree(s, rect)) continue;
            if (HasWater && WaterDepth(c.X, c.Y) > 0.05f) continue;
            var b = MakeBuilding(s, BuildingKind.GasStation, c, lotSz, 4.6f, r, true);
            b.District = District.Gewerbe;
            b.DoorSide = side.X < -0.5f ? 1 : side.X > 0.5f ? 3 : side.Y < -0.5f ? 2 : 0;   // Tür zur Straße
            s.Buildings.Add(b);
            var pc = new Parcel { Town = s, Building = b, Rect = rect, Use = LotUse.Tankstelle, Front = null, Back = FenceKind.Maschendraht };
            Parcels.Add(pc);
            return true;
        }
        return false;
    }

    // ------------------------------------------------------------------ Abschluss: Raster, Zäune, Plätze

    /// <summary>Nach PlanBlockPois: Grundstücke ins Raster, Zäune als Zellen, Plätze ins Gelände (befestigt, eben).</summary>
    private void FinishTownPlan31()
    {
        foreach (var p in Parcels)
        {
            if (p.Building.Kind == BuildingKind.GasStation && p.Building.Lot.Size != Vector2.Zero) { p.Rect = p.Building.Lot; continue; }
            var q = p.Rect;
            float x0 = MathF.Round(q.Position.X - 0.5f) + 0.5f, z0 = MathF.Round(q.Position.Y - 0.5f) + 0.5f;
            float x1 = MathF.Round(q.End.X - 0.5f) + 0.5f, z1 = MathF.Round(q.End.Y - 0.5f) + 0.5f;
            // Gebäude (nach dem Raster) muss ganz im Grundstück liegen
            foreach (var o in p.Extra.Append(p.Building))
            {
                var fp = o.Plot;
                if (fp.Position.X < x0) x0 = MathF.Floor(fp.Position.X - 0.5f) + 0.5f;
                if (fp.Position.Y < z0) z0 = MathF.Floor(fp.Position.Y - 0.5f) + 0.5f;
                if (fp.End.X > x1) x1 = MathF.Ceiling(fp.End.X - 0.5f) + 0.5f;
                if (fp.End.Y > z1) z1 = MathF.Ceiling(fp.End.Y - 0.5f) + 0.5f;
            }
            p.Rect = new Rect2(x0, z0, x1 - x0, z1 - z0);
            p.Building.Lot = p.Rect;
            foreach (var o in p.Extra) o.Lot = p.Rect;
        }
        foreach (var q in Squares)
        {
            var r = q.Rect;
            float x0 = MathF.Round(r.Position.X), z0 = MathF.Round(r.Position.Y);
            q.Rect = new Rect2(x0, z0, MathF.Round(r.Size.X), MathF.Round(r.Size.Y));
            StampSquare(q);
        }
        BuildFences();
    }

    private void StampSquare(TownSquare q)
    {
        var r = q.Rect;
        int i0 = Math.Max(0, (int)MathF.Ceiling((r.Position.X + Half) / Cell)), i1 = Math.Min(N - 1, (int)MathF.Floor((r.End.X + Half) / Cell));
        int j0 = Math.Max(0, (int)MathF.Ceiling((r.Position.Y + Half) / Cell)), j1 = Math.Min(N - 1, (int)MathF.Floor((r.End.Y + Half) / Cell));
        if (i1 < i0 || j1 < j0) return;
        float sum = 0; int n = 0;
        for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { sum += _h[j * N + i]; n++; }
        q.Y = sum / n;
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                int k = j * N + i;
                // Rand weich: äußerste Stützpunkte halb angleichen, innen eben
                bool edge = i == i0 || i == i1 || j == j0 || j == j1;
                _h[k] = edge ? (_h[k] + q.Y) / 2 : q.Y;
                _road[k] = (byte)Math.Max((int)_road[k], edge ? 160 : 250);   // Pflaster: knapp unter Fahrbahn-Asphalt (ohne Verschleißabschnitt)
            }
    }

    /// <summary>Zaunzellen entlang der Grundstücksgrenzen: vorne mit Tor vor der Haustür und offener Einfahrt, jede Zelle nur einmal.</summary>
    private void BuildFences()
    {
        var used = new HashSet<(int, int)>();
        var blocked = new Buckets();
        foreach (var s in Settlements) foreach (var b in s.Buildings) blocked.Add(b.Plot.Grow(0.4f));
        foreach (var q in Squares) blocked.Add(q.Rect);
        var allGaps = new Buckets();
        foreach (var p in Parcels)
        {
            var b = p.Building;
            var rect = p.Rect;
            int fs = b.DoorSide;
            // Tor vor der Haustür und Einfahrt (Garage bzw. Hofzufahrt) bleiben offen
            var gaps = new List<Rect2>();
            var door = b.Openings.FirstOrDefault(o => o.Door);
            var doorPos = door.Door ? door.Pos : b.Center + SideOut(fs) * ((fs is 0 or 2 ? b.Size.Y : b.Size.X) / 2);
            var outward = SideOut(fs);
            var across = new Vector2(MathF.Abs(outward.Y), MathF.Abs(outward.X));
            Rect2 Strip(Vector2 c, float hw) => new Rect2(c - across * hw, Vector2.Zero).Expand(c + across * hw + outward * 40f);
            gaps.Add(Strip(doorPos, 1.0f));
            if (b.GarageSide >= 0)
            {
                var g = b.GarageRect;
                var gc = g.GetCenter();
                gaps.Add(Strip(gc, 2.2f));
            }
            if (p.Use is LotUse.Hof or LotUse.Werkstatt or LotUse.Industrie)
            {
                // Hofeinfahrt mittig in der Front
                var fc = rect.GetCenter() + outward * ((fs is 0 or 2 ? rect.Size.Y : rect.Size.X) / 2);
                gaps.Add(Strip(fc - outward * 1f, 2.5f));
            }
            foreach (var gp in gaps) allGaps.Add(gp);
        }
        foreach (var p in Parcels)
        {
            var b = p.Building;
            var rect = p.Rect;
            int fs = b.DoorSide;
            var outward = SideOut(fs);
            int x0 = (int)MathF.Floor(rect.Position.X), x1 = (int)MathF.Floor(rect.End.X);
            int z0 = (int)MathF.Floor(rect.Position.Y), z1 = (int)MathF.Floor(rect.End.Y);
            // Seite 0: z = z0 (Zellen x0..x1), Seite 2: z = z1, Seite 3: x = x0 (z0..z1), Seite 1: x = x1
            for (int side = 0; side < 4; side++)
            {
                bool isFront = side == fs;
                FenceKind? kind = isFront ? p.Front : p.OpenBack ? null : p.Back;
                if (kind == null) continue;
                bool low = isFront && p.FrontLow;
                bool alongX = side is 0 or 2;
                int fixedC = side switch { 0 => z0, 2 => z1, 3 => x0, _ => x1 };
                int a0 = alongX ? x0 : z0, a1 = alongX ? x1 : z1;
                for (int a = a0; a <= a1; a++)
                {
                    int cx = alongX ? a : fixedC, cz = alongX ? fixedC : a;
                    var cc = new Vector2(cx + 0.5f, cz + 0.5f);
                    // Seitenzäune im Vorgarten niedrig wie die Front (bzw. offen, wenn die Front offen ist)
                    bool frontYard = !isFront && side != (fs + 2) % 4 && InFrontYard(b, cc);
                    if (frontYard && p.Front == null) continue;
                    if (allGaps.Hit(cc)) continue;
                    if (blocked.Hit(cc)) continue;
                    if (RectOnRoad(new Rect2(cc - new Vector2(0.5f, 0.5f), Vector2.One), 0.2f)) continue;
                    if (HasWater && WaterDepth(cc.X, cc.Y) > 0.02f) continue;
                    if (!used.Add((cx, cz))) continue;
                    FenceCells.Add(new FenceCell { Town = p.Town, X = cx, Z = cz, AlongZ = !alongX, Kind = frontYard ? (p.Front ?? kind.Value) : kind.Value, Low = low || frontYard && p.FrontLow, Y = Height(cc.X, cc.Y) });
                }
            }
        }
    }

    /// <summary>Rechtecke nach 16-m-Feldern, für schnelle Punktabfragen.</summary>
    private sealed class Buckets
    {
        private readonly Dictionary<(int, int), List<Rect2>> _b = new();
        public void Add(Rect2 r)
        {
            for (int j = (int)MathF.Floor(r.Position.Y / 16f); j <= (int)MathF.Floor(r.End.Y / 16f); j++)
                for (int i = (int)MathF.Floor(r.Position.X / 16f); i <= (int)MathF.Floor(r.End.X / 16f); i++)
                {
                    if (!_b.TryGetValue((i, j), out var l)) _b[(i, j)] = l = new List<Rect2>();
                    l.Add(r);
                }
        }
        public bool Hit(Vector2 p) => _b.TryGetValue(((int)MathF.Floor(p.X / 16f), (int)MathF.Floor(p.Y / 16f)), out var l) && l.Any(r => r.HasPoint(p));
    }

    private static bool InFrontYard(Building b, Vector2 c)
    {
        var fp = b.Plot;
        return b.DoorSide switch { 0 => c.Y < fp.Position.Y, 2 => c.Y > fp.End.Y, 3 => c.X < fp.Position.X, _ => c.X > fp.End.X };
    }

    /// <summary>Katalogform je Zaunart (Master v18 04d: herstellbare Blöcke).</summary>
    public static string FenceShapeId(FenceKind k, bool low) => k switch
    {
        FenceKind.Lattenzaun => low ? "lz_4_6_1_m" : "lz_8_6_0_m",
        FenceKind.Jaegerzaun => low ? "jgz_4_m" : "jgz_8_m",
        FenceKind.Bretterzaun => low ? "btz_4_m" : "btz_8_m",
        FenceKind.Koppelzaun => "kop_2_0",
        FenceKind.Bauzaun => "bz_m",
        _ => "md_m",
    };

    public static BMat FenceMat(FenceKind k) => k is FenceKind.Maschendraht or FenceKind.Bauzaun ? BMat.Stahl : BMat.Holz;

    /// <summary>Für Prüfungen: schneidet eine befestigte Fahrbahn das Rechteck?</summary>
    public bool LotOnRoad(Rect2 r, float margin) => RectOnRoad(r, margin);

    /// <summary>Bericht für das Generatorprotokoll.</summary>
    private void WriteTownPlanReport()
    {
        int homes = Parcels.Count(p => p.Use == LotUse.Wohnen), gar = Parcels.Count(p => p.Use == LotUse.Wohnen && p.Building.GarageSide >= 0);
        Log.AppendLine($"Stadtbild (ls-gen-3.1): {Parcels.Count} Grundstücke ({homes} Wohnen, {gar} mit Garage), {FenceCells.Count} Zaunzellen, Plätze: "
            + string.Join(", ", Squares.GroupBy(q => q.Kind).Select(g => $"{g.Key} {g.Count()}")));
    }
}
