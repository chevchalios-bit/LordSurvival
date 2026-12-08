using System.Collections.Generic;
using System;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Bauernhaus aus Blöcken (POI-Bauer 1, ls-gen-3.1, BuildingKind.Farmhouse). Größer als das Wohnhaus, Erdgeschoss mit Räumen,
/// darüber Kniestock (1 m) und begehbarer Dachboden (Leiter und Luke), Giebelfenster, zwei Schornsteine. Vorbild: Farmhäuser in 7 Days
/// (Veranda über die ganze Front), realistischer. Varianten: 0 = Ziegel unten, Holz oben, Veranda über die ganze Front;
/// 1 = Putzhaus mit Veranda vor der Tür und Anbau (Waschküche/Werkstatt); 2 = Holzhaus mit Veranda über die ganze Front und Anbau.
/// Steht es in einem Hof (Building.YardGate ≥ 0), baut sein Plan auch Zaun, Hoftor und Mauersockel (Hof.Fence).
/// </summary>
internal static class Bauernhaus
{
    internal static void Plan(WorldGen w, Settlement s, Building b, Rng r)
    {
        b.Height = StoreyCells + 1 + 5;
        b.Style = LandBau.Variant(b, 3);   // vor dem Zuschnitt festhalten (Mitte verschiebt sich)
        int v = LandBau.Variant(b, 3);
        bool doorZ = b.DoorSide is 0 or 2;
        int depth = (int)MathF.Round(doorZ ? b.Size.Y : b.Size.X);
        if (depth >= 8) { b.Porch = 2; LandBau.Cut(b, b.DoorSide, 2); }
        else if (depth >= 7) { b.Porch = 1; LandBau.Cut(b, b.DoorSide, 1); }
        if (v == 0 && b.Porch > 0) return;
        int Wall(int sd) => (int)MathF.Round(sd is 0 or 2 ? b.Size.X : b.Size.Y);
        int Depth(int sd) => (int)MathF.Round(sd is 0 or 2 ? b.Size.Y : b.Size.X);
        var sides = new[] { (b.DoorSide + 1) % 4, (b.DoorSide + 3) % 4 }.Where(sd => Depth(sd) - 3 >= 7 && Wall(sd) >= 6).ToArray();
        if (sides.Length == 0) return;
        b.AnnexSide = sides[r.Int(0, sides.Length)];
        LandBau.Cut(b, b.AnnexSide, 3);
    }

    internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
    {
        int v = LandBau.Variant(b, 3);
        var mats = Materials(b, r);
        BMat ground = v switch { 0 => BMat.Ziegel, 1 => BMat.Putz, _ => BMat.Holz };
        BMat upper = v == 1 ? BMat.Putz : BMat.Holz;
        // Dachbodenboden: eine Zelle Reserve für die Luke (gleiche Spannweitenregel wie beim Spieler)
        int halfSpan = (int)MathF.Ceiling((MathF.Min(b.Size.X, b.Size.Y) - 1) / 2f) + 1;
        BMat ceil = BMat.Holz;   // Holzbalkendecke (Bild-QS 16:20: Beton wirkte fremd); wo die Spannweite nicht reicht, tragen Holzständer (Ceilposts)
        mats = (ground, ground, mats.inner, ceil, BMat.Holz, BMat.Ziegel, BMat.Holz);
        Foundation(w, p, p.X0, p.Z0, p.X1, p.Z1, mats.found, mats.floor);
        Walls(b, p, mats);
        if (b.Enterable) InnerWalls(b, p, mats.inner);
        // Kniestock 1 m mit Dachbodenboden darunter (Platte auf der Wandkrone), Fuge an der Wand mit Deckenstreifen geschlossen
        int knee = p.Yg + StoreyCells;
        LandBau.Ring(p, knee, upper);
        for (int x = p.X0 + 1; x < p.X1; x++)
            for (int z = p.Z0 + 1; z < p.Z1; z++) Put(p, x, knee, z, BShape.Platte, mats.ceiling, 0, Part.Decke);
        LandBau.EdgeStrips(p, knee, mats.ceiling);
        int top = knee + 1;
        var roofM = (upper, upper, mats.inner, mats.ceiling, BMat.Holz, mats.found, mats.floor);
        GableRoof(p, top, roofM, true);
        // keine zweite Decke 1 m über dem Dachboden: Platten und Streifen der Dachlage entfernen
        foreach (var k in p.Cells.Where(kv => kv.Key.y == top && kv.Value.Part == Part.Decke).Select(kv => kv.Key).ToList()) p.Cells.Remove(k);
        p.Extra.RemoveAll(e => e.c.y == top && e.cell.Part == Part.Decke);
        if (v != 1) SecondChimney(p, top);
        // Giebelfenster (1 × 1, Rahmen mit Glas) in beiden Giebeln, 1 m über dem Dachboden
        bool ridgeZ = (p.X1 - p.X0) <= (p.Z1 - p.Z0);
        int am = ridgeZ ? (p.X0 + p.X1) / 2 : (p.Z0 + p.Z1) / 2;
        foreach (int bb in ridgeZ ? new[] { p.Z0, p.Z1 } : new[] { p.X0, p.X1 })
        {
            var c = ridgeZ ? (am, top, bb) : (bb, top, am);
            if (p.Cells.TryGetValue(c, out var gc) && gc.Part == Part.Giebel) p.Cells[c] = new Cell(WindowFrame, BMat.Holz, ridgeZ ? 0 : 1, Part.Fenster);
        }
        // Veranda: über die ganze Front (Variante 0/2) oder vor der Tür
        int porch = 0;
        if (b.Porch > 0) porch = v == 1 ? Porch(w, b, p, mats) : FullPorch(w, b, p);
        if (b.AnnexSide >= 0) Annex(w, b, p, mats, r);
        if (b.Enterable) DoorSteps(w, b, p, BMat.Holz, mats.found, porch);
        Attic(b, p, knee, new Rng(Rng.Mix((ulong)b.HouseId + 23, 0xDAC4)));
        CeilPosts(b, p, knee, new[] { BMat.Beton, BMat.Stahlbeton, BMat.Stahl }.First(c => halfSpan <= BaseBuilder.Span(c) || c == BMat.Stahl));
        DiningSet(b, p, new Rng(Rng.Mix((ulong)b.HouseId + 7, 0x7AB1E)));
        if (b.YardGate >= 0) Hof.Fence(w, b, p);
    }

    /// <summary>Holzständer unter der Dachbodendecke, wo die Holzspannweite nicht reicht (Probe mit Settle auf einer Kopie), nie vor Öffnungen.</summary>
    private static void CeilPosts(Building b, PoiBlocks.Plan p, int knee, BMat fallback)
    {
        var keep = new HashSet<(int, int)>();
        foreach (var o in b.Openings) { keep.Add(((int)MathF.Floor(o.Pos.X), (int)MathF.Floor(o.Pos.Y))); keep.Add(((int)MathF.Floor(o.Inside.X), (int)MathF.Floor(o.Inside.Y))); }
        for (int it = 0; it < 8; it++)
        {
            var q = new PoiBlocks.Plan { State = p.State };
            foreach (var kv in p.Cells) q.Cells[kv.Key] = kv.Value;
            foreach (var g in p.Ground) q.Ground.Add(g);
            Settle(q);
            var drop = q.DroppedCells.Where(d => d.part == Part.Decke && d.c.y == knee).Select(d => d.c).ToList();
            if (drop.Count == 0) return;
            // Ständer unter der Mitte der nicht getragenen Fläche, auf der nächsten freien Zelle
            float mx = (float)drop.Average(d => d.x), mz = (float)drop.Average(d => d.z);
            bool placed = false;
            foreach (var c in drop.OrderBy(d => (d.x - mx) * (d.x - mx) + (d.z - mz) * (d.z - mz)))
            {
                if (keep.Contains((c.x, c.z))) continue;
                // Boden darunter: oberste Zelle unter der Decke (Fundament des Hauses oder des Anbaus)
                int y0 = knee - 1;
                while (y0 >= p.Yg - 3 && !p.Cells.ContainsKey((c.x, y0, c.z))) y0--;
                if (y0 < p.Yg - 3 || p.Cells[(c.x, y0, c.z)].Part != Part.Fundament) continue;
                LandBau.Post(p, c.x, c.z, y0 + 1, knee - y0 - 1);
                placed = true; break;
            }
            if (!placed)
            {
                // kein Stand für einen Ständer (z. B. über dem Kellerabgang): Decke wie bisher aus tragfähigerem Stoff
                foreach (var k in p.Cells.Where(kv => kv.Key.y == knee && kv.Value.Part == Part.Decke).Select(kv => kv.Key).ToList())
                { var cl = p.Cells[k]; cl.Mat = fallback; p.Cells[k] = cl; }
                for (int i = 0; i < p.Extra.Count; i++) if (p.Extra[i].c.y == knee) { var e = p.Extra[i]; e.cell.Mat = fallback; p.Extra[i] = e; }
                return;
            }
        }
    }

    /// <summary>Zweiter Schornstein am anderen Giebel (wie PoiBlocks.Chimney).</summary>
    private static void SecondChimney(PoiBlocks.Plan p, int y0)
    {
        bool ridgeZ = (p.X1 - p.X0) <= (p.Z1 - p.Z0);
        int a0 = ridgeZ ? p.X0 : p.Z0, a1 = ridgeZ ? p.X1 : p.Z1, b1 = ridgeZ ? p.Z1 : p.X1;
        int am = (a0 + a1) / 2, ridge = y0 + (a1 - a0) / 2;
        for (int y = y0 + 1; y <= ridge + 1; y++) { var k = ridgeZ ? (am, y, b1 - 1) : (b1 - 1, y, am); Put(p, k.Item1, k.Item2, k.Item3, BShape.Schornstein, BMat.Ziegel, 0, Part.Dach); }
        var c = ridgeZ ? (am, ridge + 2, b1 - 1) : (b1 - 1, ridge + 2, am);
        Put(p, c.Item1, c.Item2, c.Item3, BShape.Platte, BMat.Beton, 0, Part.Dach);
    }

    /// <summary>Holzveranda über die ganze Front (Vorbild Farmhaus): Dielen, Pfosten alle 3 m, Geländer bis auf den Zugang vor der Tür,
    /// Pultdach wie PoiBlocks.Porch (Unterkante am Rand ≥ 2,20 m).</summary>
    private static int FullPorch(WorldGen w, Building b, PoiBlocks.Plan p)
    {
        var door = b.Openings.FirstOrDefault(o => o.Door);
        if (!door.Door) return 0;
        var f = new LandBau.Frame(p, b.DoorSide);
        var o = f.Out;
        int P = b.Porch, rise = RiseRot(-o.x, -o.z);
        int du = Enumerable.Range(0, f.Wu + 1).FirstOrDefault(u => f.At(u, 0) == ((int)MathF.Floor(door.Pos.X), (int)MathF.Floor(door.Pos.Y)));
        for (int k = 1; k <= P; k++)
            for (int u = 0; u <= f.Wu; u++)
            {
                var c = f.At(u, 0); int x = c.x + o.x * k, z = c.z + o.z * k;
                Put(p, x, p.Yg - 1, z, BShape.Block, BMat.Holz, 0, Part.Fundament);
                Column(w, p, x, p.Yg - 1, z, BMat.Ziegel);
                bool post = k == P && (u == 0 || u == f.Wu || u % 3 == 0 && f.Wu - u >= 2);
                if (post) { Put(p, x, p.Yg, z, BShape.Saeule, BMat.Holz, 0, Part.Stuetze); Put(p, x, p.Yg + 1, z, BShape.Saeule, BMat.Holz, 0, Part.Stuetze); }
                else if (k == P && u != du) Put(p, x, p.Yg, z, Railing, BMat.Holz, f.WallRot(true), Part.Gelaender);
                else if (k < P && (u == 0 || u == f.Wu)) Put(p, x, p.Yg, z, Railing, BMat.Holz, f.WallRot(false), Part.Gelaender);
                var plate = P == 1 ? Plate(4, 8) : k == 1 ? Plate(6, 8) : Plate(4, 6);
                Put(p, x, p.Yg + 2, z, plate, BMat.Holz, rise, Part.Vordach);
                if (post) p.Extra.Add(((x, p.Yg + 2, z), new Cell(PostTop, BMat.Holz, PostTopRot, Part.Stuetze)));
            }
        return P;
    }

    /// <summary>Dachboden: Leiter an einer Wand im Erdgeschoss, Luke 1 × 1 im Dachbodenboden darüber, Truhe und Gerümpel oben.</summary>
    private static void Attic(Building b, PoiBlocks.Plan p, int knee, Rng r)
    {
        if (!b.Enterable) return;
        // Zelle an einer Außenwand, frei (keine Tür, kein Möbel, keine Kiste), nicht über einer Innenwand
        for (int t = 0; t < 4; t++)
        {
            var f = new LandBau.Frame(p, (b.DoorSide + 2 + t) % 4);
            for (int u = 2; u <= f.Wu - 2; u++)
            {
                var c = f.At(u, 1);
                if (p.Cells.ContainsKey((c.x, p.Yg, c.z)) || p.Cells.ContainsKey((c.x, p.Yg + 1, c.z))) continue;
                if (!FreeFloor(b, p, new Rect2(c.x + 0.05f, c.z + 0.05f, 0.9f, 0.9f))) continue;
                var wall = f.At(u, 0);
                if (b.Openings.Any(o => (int)MathF.Floor(o.Pos.X) == wall.x && (int)MathF.Floor(o.Pos.Y) == wall.z)) continue;
                if (!p.Cells.TryGetValue((c.x, knee, c.z), out var lc) || lc.Part != Part.Decke) continue;
                LandBau.Ladder(p, c.x, c.z, p.Yg, StoreyCells, f.Out);
                p.Cells.Remove((c.x, knee, c.z));
                if (p.State == PoiState.Ruine) return;
                // Dachboden: Truhe (Kiste) und abgestellte Kisten/Koffer
                var inner = f.At(f.Wu / 2, 2);
                p.ExtraCrates.Add((new Vector3(inner.x + 0.5f, knee + 0.2f, inner.z + 0.5f), "haus"));
                for (int i = 0; i < 3; i++)
                {
                    var g = f.At(r.Int(2, Math.Max(3, f.Wu - 1)), r.Int(2, Math.Max(3, f.Wv - 1)));
                    if (!p.Cells.TryGetValue((g.x, knee, g.z), out var gc) || gc.Part != Part.Decke || g == inner) continue;
                    foreach (var (pc, sz, mat) in LuggageParts(new Vector3(g.x + 0.5f, knee + 0.2f, g.z + 0.5f), r.Chance(0.5), r.Chance(0.5))) p.Props.Add((pc, sz, "Koffer", mat));
                }
                return;
            }
        }
    }
}
