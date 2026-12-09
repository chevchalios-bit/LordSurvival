using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Zaunarten für Grundstücke (alle aus Katalogblöcken, Master v18 04d).</summary>
public enum FenceKind : byte { Lattenzaun, Jaegerzaun, Maschendraht, Bretterzaun, Koppelzaun, Bauzaun, Gitter }

/// <summary>Befestigte Freiflächen im Ort.</summary>
public enum SquareKind : byte { Marktplatz, Dorfplatz, Parkplatz, Werkhof, Wendehammer, Schulhof, Anlieferung }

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

    // ------------------------------------------------------------------ Belegung Kleinstadt/Stadt

    private Parcel AddParcel(Settlement s, Building b, Rect2 lot, LotUse use)
    {
        b.Lot = lot;
        if (b.LotAccess < 0) b.LotAccess = b.DoorSide;
        var p = new Parcel { Town = s, Building = b, Rect = lot, Use = use };
        Parcels.Add(p);
        return p;
    }

    private bool LotFree(Settlement s, Rect2 lot) =>
        !Parcels.Any(p => p.Town == s && p.Rect.Grow(-0.05f).Intersects(lot)) && !Squares.Any(q => q.Town == s && q.Rect.Intersects(lot)) && !RectOnRoad(lot, 0.3f);

    private static Vector2 SideOut(int side) => side switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };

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
        if (TownPlan31) { w = Math.Clamp(MathF.Round(w), 8f, 12f); d = MathF.Round(d); }   // Welt 8.12.: Laden 8–12 × 10–14 m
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
        if (TownPlan31) { w = MathF.Round(MathF.Min(lotW - 4f, r.Range(10f, 15f))); d = MathF.Round(MathF.Min(lotD - 8f, r.Range(10f, 14f))); if (w < 10f || d < 10f) return; }   // Welt 8.12.: 10–15 × 10–14 m, ≥ 6 m Vorhof
        if (w < 8f || d < 8f) return;
        // Werkstatt hinten, Hof mit Stellplätzen zur Straße
        var rect = InLot(lot, side, lotD - d - 1.5f, r.Chance(0.5) ? 1.5f : lotW - w - 1.5f, w, d);
        var b = PlaceRect(s, BuildingKind.Workshop, rect, 4.6f, r, District.Gewerbe, true, side);
        if (b == null) return;
        var p = AddParcel(s, b, lot, LotUse.Werkstatt);
        p.Front = FenceKind.Maschendraht; p.FrontLow = false; p.Back = FenceKind.Maschendraht;
        Squares.Add(new TownSquare { Town = s, Rect = InLot(lot, side, 1f, 1f, lotW - 2f, MathF.Max(4f, lotD - d - 4f)), Kind = SquareKind.Werkhof });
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
        // Lord 9.12. S-Straße: Parkplätze und Werkhöfe schließen direkt an die Fahrbahn an (Grünstreifen davor wird mit befestigt)
        foreach (var q in Squares.Where(x => x.Kind is SquareKind.Parkplatz or SquareKind.Werkhof))
        {
            Rect2 best = q.Rect; float bestExt = float.MaxValue;
            for (int sd = 0; sd < 4; sd++)
            {
                var o = SideOut(sd);
                for (float ext = 0f; ext <= 12f; ext += 0.5f)
                {
                    var r2 = q.Rect.Expand(q.Rect.GetCenter() + o * ((sd is 1 or 3 ? q.Rect.Size.X : q.Rect.Size.Y) / 2 + ext));
                    if (RectOnRoad(r2, 0.3f)) { if (ext < bestExt) { bestExt = ext; best = r2; } break; }   // bis 0,3 m an den Fahrbahnrand
                    if (Settlements.Any(t => t.Buildings.Any(b => b.Plot.Intersects(r2)))) break;
                }
            }
            if (bestExt < float.MaxValue) q.Rect = best;
        }
        foreach (var q in Squares)
        {
            var r = q.Rect;
            float x0 = MathF.Round(r.Position.X), z0 = MathF.Round(r.Position.Y);
            q.Rect = new Rect2(x0, z0, MathF.Round(r.Size.X), MathF.Round(r.Size.Y));
            if (q.Kind is SquareKind.Parkplatz or SquareKind.Werkhof)   // Parkplatz/Hof nach außen runden, damit der Anschluss an die Fahrbahn bleibt
            {
                float px0 = MathF.Floor(r.Position.X), pz0 = MathF.Floor(r.Position.Y);
                q.Rect = new Rect2(px0, pz0, MathF.Ceiling(r.End.X) - px0, MathF.Ceiling(r.End.Y) - pz0);
            }
            StampSquare(q);
        }
        BuildFences();
        StampDoorWalks31();
        PlantTownTrees31();
    }

    /// <summary>S-Straße (Bild-QS R2): Plattenweg von jeder Haustür gerade zur Straße, wie die Betonwege vor den Häusern im Vorbild.
    /// Nur Geländemaske (Pflaster), keine eigene Geometrie, Höhe unverändert. Scheunen, Schuppen, Ställe, Unterstände und Stadtblöcke ausgenommen; Hütten bekommen einen Erdpfad.</summary>
    private void StampDoorWalks31()
    {
        _faceSegs = null;
        foreach (var s in Settlements)
            foreach (var b in s.Buildings.Where(x => x.Kind is not (BuildingKind.Barn or BuildingKind.Shed or BuildingKind.Stable or BuildingKind.Shelter or BuildingKind.CityBlock)))
                foreach (var dr in b.Openings.Where(o => o.Door))
                {
                    var from = dr.Pos + dr.Out * 0.6f;
                    float t = RayToRoad(from, dr.Out, 50f);
                    if (t == float.MaxValue || t < 1f) continue;
                    for (float u = 0; u <= t + 0.5f; u += 0.5f)
                    {
                        var q = from + dr.Out * u;
                        int i = Math.Clamp((int)MathF.Round((q.X + Half) / Cell), 0, N - 1), j = Math.Clamp((int)MathF.Round((q.Y + Half) / Cell), 0, N - 1);
                        int k = j * N + i;
                        if (b.Kind == BuildingKind.Hut) _dirt[k] = (byte)Math.Max((int)_dirt[k], 215);   // Hütte: Trampelpfad aus Erde statt Platten
                        else _road[k] = (byte)Math.Max((int)_road[k], 250);   // wie Platzpflaster (Bild-QS R3: 200 nur grauer Schleier)
                    }
                }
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
        // Straßenstücke nach 16-m-Feldern (gleiches Ergebnis wie RectOnRoad, aber ohne alle Straßen je Zaunzelle abzusuchen)
        var segs = new Dictionary<(int, int), List<(Vector2 a, Vector2 b, float pad)>>();
        foreach (var road in Roads)
        {
            if (road.Unpaved) continue;
            float pad = road.Width / 2 + 0.2f, ex = pad + 1f;
            for (int k = 0; k < road.Points.Count - 1; k++)
            {
                var a = road.Points[k]; var e = road.Points[k + 1];
                for (int j = (int)MathF.Floor((MathF.Min(a.Y, e.Y) - ex) / 16f); j <= (int)MathF.Floor((MathF.Max(a.Y, e.Y) + ex) / 16f); j++)
                    for (int i = (int)MathF.Floor((MathF.Min(a.X, e.X) - ex) / 16f); i <= (int)MathF.Floor((MathF.Max(a.X, e.X) + ex) / 16f); i++)
                    {
                        if (!segs.TryGetValue((i, j), out var l)) segs[(i, j)] = l = new();
                        l.Add((a, e, pad));
                    }
            }
        }
        bool CellOnRoad(Vector2 cc)
        {
            if (!segs.TryGetValue(((int)MathF.Floor(cc.X / 16f), (int)MathF.Floor(cc.Y / 16f)), out var l)) return false;
            var rect = new Rect2(cc - new Vector2(0.5f, 0.5f), Vector2.One);
            foreach (var (a, b, pad) in l)
            {
                var g = rect.Grow(pad);
                if (MathF.Max(a.X, b.X) < g.Position.X || MathF.Min(a.X, b.X) > g.End.X || MathF.Max(a.Y, b.Y) < g.Position.Y || MathF.Min(a.Y, b.Y) > g.End.Y) continue;
                int n = Math.Max(1, (int)(a.DistanceTo(b) / 1.0f));
                for (int t = 0; t <= n; t++) if (g.HasPoint(a.Lerp(b, t / (float)n))) return true;
            }
            return false;
        }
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
        // Friedhof: Gitterzaun ringsum, Spielplatz: niedriger Lattenzaun; je ein Tor in der Mitte der Seite zur nächsten Straße
        foreach (var g in Greens)
        {
            if (g.Kind == GreenKind.Park) continue;
            var kind = g.Kind == GreenKind.Friedhof ? FenceKind.Gitter : FenceKind.Lattenzaun;
            var rc = g.Rect;
            int gx0 = (int)MathF.Floor(rc.Position.X), gx1 = (int)MathF.Floor(rc.End.X), gz0 = (int)MathF.Floor(rc.Position.Y), gz1 = (int)MathF.Floor(rc.End.Y);
            DistanceToRoad(rc.GetCenter(), out _);
            var gate = new Rect2(rc.GetCenter() - new Vector2(2f, 2f), new Vector2(4f, 4f));
            for (int x = gx0; x <= gx1; x++) for (int z = gz0; z <= gz1; z++)
            {
                if (x != gx0 && x != gx1 && z != gz0 && z != gz1) continue;
                var cc = new Vector2(x + 0.5f, z + 0.5f);
                bool midX = MathF.Abs(cc.X - rc.GetCenter().X) < 1.6f, midZ = MathF.Abs(cc.Y - rc.GetCenter().Y) < 1.6f;
                if (midX || midZ) continue;   // Tore an allen vier Seiten
                if (blocked.Hit(cc) || CellOnRoad(cc) || !used.Add((x, z))) continue;
                FenceCells.Add(new FenceCell { Town = g.Town, X = x, Z = z, AlongZ = x == gx0 || x == gx1, Kind = kind, Low = g.Kind == GreenKind.Spielplatz, Y = Height(cc.X, cc.Y) });
            }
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
                    if (CellOnRoad(cc)) continue;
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
        FenceKind.Gitter => "gi_6_m",
        _ => "md_m",
    };

    public static BMat FenceMat(FenceKind k) => k is FenceKind.Maschendraht or FenceKind.Bauzaun or FenceKind.Gitter ? BMat.Stahl : BMat.Holz;

    /// <summary>Für Prüfungen: schneidet eine befestigte Fahrbahn das Rechteck?</summary>
    public bool LotOnRoad(Rect2 r, float margin) => RectOnRoad(r, margin);

    /// <summary>Bericht für das Generatorprotokoll.</summary>
    private void WriteTownPlanReport()
    {
        int homes = Parcels.Count(p => p.Use == LotUse.Wohnen), gar = Parcels.Count(p => p.Use == LotUse.Wohnen && p.Building.GarageSide >= 0);
        Log.AppendLine($"Stadtbild (ls-gen-3.1): {Parcels.Count} Grundstücke ({homes} Wohnen, {gar} mit Garage), {FenceCells.Count} Zaunzellen, Plätze: "
            + string.Join(", ", Squares.GroupBy(q => q.Kind).Select(g => $"{g.Key} {g.Count()}")) + $", Kreisverkehre {Roundabouts.Count}, Grün: " + string.Join(", ", Greens.GroupBy(q => q.Kind).Select(g => $"{g.Key} {g.Count()}")));
    }
}
