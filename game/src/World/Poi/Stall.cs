using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Stall (Viehstall) aus Blöcken (POI-Bauer 1, ls-gen-3.1, neue Art BuildingKind.Stable). Eingeschossig, Satteldach, Heuboden über der Decke.
/// Innen: Futtergang an der Längsseite mit der Tür, Boxen an der Rückwand (Bretterwand 1 m + Gitter darüber), Krippen, Stroh;
/// Stalltür 1 × 2 in der Längsseite, Doppeltür 2 × 2 im Giebel zum Gang. Varianten: 0 = Ziegel, 1 = Putz mit Futterkammer (Anbau),
/// 2 = Holz auf Ziegelsockel mit offener Remise an der Rückseite.
/// </summary>
internal static class Stall
{
    internal static void Plan(WorldGen w, Settlement s, Building b, Rng r)
    {
        b.Height = StoreyCells + 4;
        b.Style = LandBau.Variant(b, 3);   // vor dem Zuschnitt festhalten (Mitte verschiebt sich)
        // Tür in die Längsseite (Futtergang)
        bool doorZ = b.DoorSide is 0 or 2;
        float wall = doorZ ? b.Size.X : b.Size.Y, depth = doorZ ? b.Size.Y : b.Size.X;
        if (wall < depth) b.DoorSide = (b.DoorSide + 1) % 4;
        int v = LandBau.Variant(b, 3);
        doorZ = b.DoorSide is 0 or 2;
        wall = doorZ ? b.Size.X : b.Size.Y; depth = doorZ ? b.Size.Y : b.Size.X;
        if (v == 1 && wall - 3 >= 9) { b.AnnexSide = (b.DoorSide + 1) % 4; LandBau.Cut(b, b.AnnexSide, 3); }
        if (v == 2)
        {
            // Remise hinten; ist der Stall dafür zu flach, an den Giebel gegenüber der Doppeltür
            if (depth - 3 >= 6) { b.AnnexSide = (b.DoorSide + 2) % 4; LandBau.Cut(b, b.AnnexSide, 3); }
            else if (wall - 3 >= 8) { b.AnnexSide = (b.DoorSide + 1) % 4; LandBau.Cut(b, b.AnnexSide, 3); }
        }
    }

    /// <summary>Boxenreihe: Frontlinie v = Wv − 3 (Boxen 2 Zellen tief), Ständer alle 3 m.</summary>
    private static int BoxLine(LandBau.Frame f) => f.Wv - 3;

    internal static void Openings(Building b, Rng r)
    {
        b.Openings.Clear(); b.Cuts = Array.Empty<float>(); b.InnerDoor = Array.Empty<float>();
        if (!b.Enterable) return;
        var (x0, z0, x1, z1) = LandBau.Box(b);
        var f = new LandBau.Frame(x0, z0, x1, z1, b.DoorSide);
        int ud = f.Wu / 2;
        b.Openings.Add(new Opening(f.Pos(ud, 0), f.OutV, true));
        // Doppeltür 2 × 2 im Giebel bei u = 0 (zum Futtergang)
        var g = new LandBau.Frame(x0, z0, x1, z1, (b.DoorSide + 3) % 4);
        foreach (int vv in new[] { 1, 2 }) b.Openings.Add(new Opening(new Vector2(f.At(0, vv).x + 0.5f, f.At(0, vv).z + 0.5f), g.OutV, true));
        // viele kleine Fenster: vorn alle 3 m (nicht neben der Tür), hinten über jeder Box
        for (int u = 2; u <= f.Wu - 2; u += 3) if (Math.Abs(u - ud) >= 2) b.Openings.Add(new Opening(f.Pos(u, 0), f.OutV, false));
        if (b.AnnexSide != (b.DoorSide + 2) % 4)
        {
            var bk = new LandBau.Frame(x0, z0, x1, z1, (b.DoorSide + 2) % 4);
            for (int u = 2; u <= bk.Wu - 2; u += 3) b.Openings.Add(new Opening(bk.Pos(u, 0), bk.OutV, false));
        }
    }

    internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
    {
        int v = LandBau.Variant(b, 3);
        var f = new LandBau.Frame(p, b.DoorSide);
        BMat wallM = v switch { 0 => BMat.Ziegel, 1 => BMat.Putz, _ => BMat.Holz };
        var m = (wall: wallM, corner: wallM, inner: BMat.Holz, ceiling: BMat.Holz, roof: BMat.Holz, found: BMat.Ziegel, floor: BMat.Beton);
        Foundation(w, p, p.X0, p.Z0, p.X1, p.Z1, m.found, m.floor);
        Walls(b, p, m);
        if (v == 2)
            foreach (var k in p.Cells.Where(kv => kv.Key.y == p.Yg && kv.Value.Part is Part.Wand or Part.Ecke or Part.Fensterbank).Select(kv => kv.Key).ToList())
                p.Cells[k] = p.Cells[k] with { Mat = BMat.Ziegel };
        // Doppeltür 2 × 2 ganze Blöcke im Giebel (u = 0), Sturz = volle Wandlage
        foreach (int vv in new[] { 1, 2 }) { var c = f.At(0, vv); p.Cells.Remove((c.x, p.Yg, c.z)); p.Cells.Remove((c.x, p.Yg + 1, c.z)); }
        int top = p.Yg + StoreyCells;
        // Giebeldreieck aus Holz: die helle Oberseite der Ziegel-Giebelsteine stach am Ortgang durchs Dach (Bau/Welt R54 P1)
        GableRoof(p, top, m with { wall = BMat.Holz, corner = BMat.Holz }, false);

        // Boxen: Ständer an der Boxenfront (tragen auch die Decke), Trennwände Brett + Gitter, Boxentür offen
        int vb = BoxLine(f);
        var bars = (BShape)Math.Max(0, Blocks.Find("gi_6_m"));
        var posts = new List<int>();
        for (int u = 3; u <= f.Wu - 2; u += 3) posts.Add(u);
        foreach (int u in posts)
        {
            var c = f.At(u, vb); LandBau.Post(p, c.x, c.z, p.Yg, StoreyCells);
            for (int vv = vb + 1; vv < f.Wv; vv++)
            {
                var d = f.At(u, vv);
                Put(p, d.x, p.Yg, d.z, WallMid, BMat.Holz, f.WallRot(false), Part.Gelaender);
                Put(p, d.x, p.Yg + 1, d.z, bars, BMat.Stahl, f.WallRot(false), Part.Gelaender);
            }
        }
        for (int u = 1; u < f.Wu; u++)
        {
            if (posts.Contains(u) || posts.Contains(u - 1)) continue;   // Boxentür gleich neben dem Ständer
            var c = f.At(u, vb);
            Put(p, c.x, p.Yg, c.z, WallMid, BMat.Holz, f.WallRot(true), Part.Gelaender);
            Put(p, c.x, p.Yg + 1, c.z, bars, BMat.Stahl, f.WallRot(true), Part.Gelaender);
        }
        // Leiter zum Heuboden am anderen Giebel, Luke in der Decke
        {
            var c = f.At(f.Wu - 1, 1);
            LandBau.Ladder(p, c.x, c.z, p.Yg, StoreyCells, f.U);
            p.Cells.Remove((c.x, top, c.z));
            p.Extra.RemoveAll(e => e.c == (c.x, top, c.z));
        }

        if (b.AnnexSide >= 0)
        {
            if (v == 1) Annex(w, b, p, m, r);
            else Scheune.LeanTo(w, b, p, b.AnnexSide, 3, false);
        }
        if (b.Enterable) DoorSteps(w, b, p, BMat.Ziegel, m.found, 0);
        var gf = new LandBau.Frame(p, (b.DoorSide + 3) % 4);
        int gu = Enumerable.Range(0, gf.Wu + 1).FirstOrDefault(u => gf.At(u, 0) == f.At(0, 1) || gf.At(u, 0) == f.At(0, 2));
        LandBau.GateRamp(w, p, gf, gu, 2, BMat.Holz);
        LandBau.GateLeaves(p, gf, gu, 2, "doppeltuer_2x2");

        if (p.State == PoiState.Ruine) return;
        var rr = new Rng(Rng.Mix((ulong)b.HouseId + 13, 0x57A11));
        // Krippen an der Rückwand, Stroh in den Boxen, Heu auf dem Boden
        var edges = posts.Prepend(0).Append(f.Wu).Distinct().ToList();
        for (int i = 0; i + 1 < edges.Count; i++)
        {
            float um = (edges[i] + edges[i + 1]) / 2f;
            var a = f.At(0, f.Wv - 1);
            var dir = f.U;
            var at = new Vector3(a.x + 0.5f + dir.x * um, p.Yg, a.z + 0.5f + dir.z * um) - new Vector3(f.Out.x, 0, f.Out.z) * 0.15f;
            LandBau.Trough(p, at, f.WallRot(true) == 0, MathF.Max(0.8f, edges[i + 1] - edges[i] - 1.4f));
            var sc = f.At((int)um, f.Wv - 2);
            if (rr.Chance(0.8)) LandBau.Straw(p, new Vector2(sc.x + 0.5f, sc.z + 0.5f), new Vector2(rr.Range(0.8f, 1.6f), rr.Range(0.8f, 1.4f)), p.Yg);
        }
        float loft = top + 0.2f;
        for (int u = 2; u <= f.Wu - 3; u += 3)
        {
            if (rr.Chance(0.35)) continue;
            var c = f.At(u, f.Wv - 2);
            if (p.Cells.ContainsKey((c.x, top, c.z))) LandBau.Bales(p, new Vector3(c.x + 0.5f, loft, c.z + 0.5f), f.WallRot(true) != 0, rr.Int(1, 3), 3);
        }
        var tc = f.At(1, f.Wv - 4 >= 2 ? 3 : 1);
        if (vb > 3) LandBau.Tools(p, new Vector3(tc.x + 0.5f, p.Yg, tc.z + 0.5f) - new Vector3(f.U.x, 0, f.U.z) * 0.3f, (-f.Out.x, -f.Out.z));
    }
}
