using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Scheune aus Blöcken (POI-Bauer 1, POI-Plan P2, ls-gen-3.1). Vorbild: Holzscheunen auf Ziegel-/Steinsockel wie in 7 Days, realistischer.
/// Ständerbau: Tenne (Durchfahrt) unter dem offenen Dach, Heuböden auf Pfosten links und rechts, Tor 4 × 3 bzw. 5 × 3 ganze Blöcke
/// (MASSSTAB 3.2), Schlupftür 1 × 2, Ladeluke im Giebel, Leiter zum Heuboden. Varianten (stabil je Lage):
/// 0 = Durchfahrtsscheune (Tor vorn und hinten, Sockel 1 Lage Ziegel), 1 = reine Holzscheune mit offener Remise (Pultdach) an der Längsseite,
/// 2 = Scheune mit hohem Ziegelsockel (2 Lagen) und geschlossener Remise.
/// </summary>
internal static class Scheune
{
    public const int WallCells = 4;

    /// <summary>Tor auf der Seite f: Breite 4 (ab 14 m Wandlänge 5), mittig.</summary>
    public static (int u0, int w) Gate(LandBau.Frame f) { int gw = f.Wu >= 14 ? 5 : 4; return ((f.Wu - gw + 1) / 2, gw); }

    internal static void Plan(WorldGen w, Settlement s, Building b, Rng r)
    {
        b.Height = WallCells + 5;
        b.Style = LandBau.Variant(b, 3);   // vor dem Zuschnitt festhalten (Mitte verschiebt sich)
        int v = LandBau.Variant(b, 3);
        // Remise an einer Seite ohne Tor (Variante 1 und 2), nur wo die Scheune danach mindestens 10 × 10 m bleibt
        if (v == 0) return;
        var sides = new[] { (b.DoorSide + 1) % 4, (b.DoorSide + 3) % 4 };
        int sd = sides[r.Int(0, 2)];
        float across = sd is 0 or 2 ? b.Size.Y : b.Size.X;
        float along = sd is 0 or 2 ? b.Size.X : b.Size.Y;
        if (across - 3 >= 10 && along >= 10) { b.AnnexSide = sd; LandBau.Cut(b, sd, 3); }
    }

    internal static void Openings(Building b, Rng r)
    {
        b.Openings.Clear(); b.Cuts = Array.Empty<float>(); b.InnerDoor = Array.Empty<float>();
        if (!b.Enterable) return;
        var (x0, z0, x1, z1) = LandBau.Box(b);
        var f = new LandBau.Frame(x0, z0, x1, z1, b.DoorSide);
        var (u0, gw) = Gate(f);
        // Schlupftür neben dem Tor (erste Tür = Türblatt)
        int ud = u0 - 2 >= 1 ? u0 - 2 : u0 + gw + 1;
        b.Openings.Add(new Opening(f.Pos(ud, 0), f.OutV, true));
        b.Openings.Add(new Opening(f.Pos(u0 + gw / 2, 0), f.OutV, true));
        if (LandBau.Variant(b, 3) == 0)
        {
            var bk = new LandBau.Frame(x0, z0, x1, z1, (b.DoorSide + 2) % 4);
            var (bu, bw) = Gate(bk);
            b.Openings.Add(new Opening(bk.Pos(bu + bw / 2, 0), bk.OutV, true));
        }
        // kleine Fenster in den Seitenwänden (nicht zur Remise), etwa alle 4 m
        foreach (int sd in new[] { (b.DoorSide + 1) % 4, (b.DoorSide + 3) % 4 })
        {
            if (sd == b.AnnexSide) continue;
            var sf = new LandBau.Frame(x0, z0, x1, z1, sd);
            for (int u = 3; u <= sf.Wu - 3; u += 4) b.Openings.Add(new Opening(sf.Pos(u, 0), sf.OutV, false));
        }
    }

    internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
    {
        int v = LandBau.Variant(b, 3);
        var f = new LandBau.Frame(p, b.DoorSide);
        var m = LandBau.Wood;
        Foundation(w, p, p.X0, p.Z0, p.X1, p.Z1, m.found, BMat.Holz);   // Tenne Bohlen, Unterbau Ziegel (Bruchstein folgt)
        Walls(b, p, m);
        LandBau.Ring(p, p.Yg + 3, m.wall);
        int brick = v == 1 ? 0 : v == 2 ? 2 : 1;
        foreach (var k in p.Cells.Where(kv => kv.Key.y >= p.Yg && kv.Key.y < p.Yg + brick && kv.Value.Part is Part.Wand or Part.Ecke or Part.Fensterbank).Select(kv => kv.Key).ToList())
            p.Cells[k] = p.Cells[k] with { Mat = BMat.Ziegel };

        // Tore 3 Lagen hoch aus ganzen Blöcken, darüber die volle Wandlage (kein Teilblock-Sturz)
        var (u0, gw) = Gate(f);
        LandBau.Carve(p, f, u0, gw, 3);
        LandBau.Frame? back = null;
        if (v == 0) { var bk = new LandBau.Frame(p, (b.DoorSide + 2) % 4); var (bu, bw) = Gate(bk); LandBau.Carve(p, bk, bu, bw, 3); back = bk; }

        int top = p.Yg + WallCells;
        GableRoof(p, top, m, false);

        // Tenne bis unters Dach offen: Bodenplatten des Heubodens über dem Torstreifen entfernen
        int uA = u0 - 1, uB = u0 + gw;
        for (int u = u0; u < u0 + gw; u++)
            for (int vv = 1; vv < f.Wv; vv++) { var c = f.At(u, vv); p.Cells.Remove((c.x, top, c.z)); }
        p.Extra.RemoveAll(e => e.c.y == top && e.cell.Part == Part.Decke && InStrip(f, e.c, u0, gw));
        // Ständer unter den Heuböden (alle 3 m), Heuboden-Kante mit Geländer
        var posts = new List<int>();
        for (int vv = 3; vv <= f.Wv - 2; vv += 3) posts.Add(vv);
        foreach (int uu in new[] { uA, uB })
        {
            foreach (int vv in posts) { var c = f.At(uu, vv); LandBau.Post(p, c.x, c.z, p.Yg, WallCells); }
            for (int vv = 1; vv < f.Wv; vv++)
            {
                var c = f.At(uu, vv);
                if (p.Cells.TryGetValue((c.x, top, c.z), out var lc) && lc.Part == Part.Decke) p.Extra.Add(((c.x, top, c.z), new Cell(Railing, BMat.Holz, f.WallRot(false), Part.Gelaender)));
            }
        }
        // Leiter zum Heuboden (an einem Ständer), Luke darüber
        {
            var c = f.At(uA, 2);
            var to = f.At(uA, 3);
            LandBau.Ladder(p, c.x, c.z, p.Yg, WallCells, (to.x - c.x, to.z - c.z));
            p.Cells.Remove((c.x, top, c.z));
            p.Extra.RemoveAll(e => e.c == (c.x, top, c.z));
        }
        // Ladeluke 1 × 1 im Giebel über dem Tor (nur wenn das Tor im Giebel liegt)
        if (f.Wu <= f.Wv)
        {
            var c = f.At(u0 + gw / 2, 0);
            if (p.Cells.TryGetValue((c.x, top + 1, c.z), out var gc) && gc.Part == Part.Giebel) p.Cells.Remove((c.x, top + 1, c.z));
        }

        if (b.AnnexSide >= 0) LeanTo(w, b, p, b.AnnexSide, 3, v == 2);
        if (b.Enterable) DoorSteps(w, b, p, BMat.Ziegel, m.found, 0);
        LandBau.GateRamp(w, p, f, u0, gw, BMat.Holz);
        LandBau.GateLeaves(p, f, u0, gw, gw >= 5 ? "scheunentor_5x3" : "scheunentor_4x3");
        if (back is LandBau.Frame bf) { var (bu, bw) = Gate(bf); LandBau.GateRamp(w, p, bf, bu, bw, BMat.Holz); LandBau.GateLeaves(p, bf, bu, bw, bw >= 5 ? "scheunentor_5x3" : "scheunentor_4x3"); }

        if (p.State == PoiState.Ruine) return;
        // Heu und Stroh: Ballenstapel auf den Heuböden, ein Stapel in der Tenne, Wagen, Werkzeug
        var rr = new Rng(Rng.Mix((ulong)b.HouseId + 11, 0x5C4E));
        float loft = top + 0.2f;
        foreach (int uu in new[] { 1, f.Wu - 1 })
            for (int vv = 2; vv <= f.Wv - 2; vv += 3)
            {
                if (rr.Chance(0.3)) continue;
                var c = f.At(uu + (uu == 1 ? 1 : -1), vv);
                if (!p.Cells.ContainsKey((c.x, top, c.z))) continue;
                LandBau.Bales(p, new Vector3(c.x + 0.5f, loft, c.z + 0.5f), f.WallRot(false) == 0, rr.Int(1, 4), 3);
            }
        var cc = f.At(u0 + gw / 2, f.Wv / 2);
        if (p.State == PoiState.Intakt || rr.Chance(0.5)) LandBau.Cart(p, new Vector3(cc.x + 0.5f, p.Yg, cc.z + 0.5f), f.WallRot(false) == 0, p.State != PoiState.Intakt);
        var bc = f.At(u0 + gw / 2, f.Wv - 2);
        LandBau.Bales(p, new Vector3(bc.x + 0.5f, p.Yg, bc.z + 0.5f), f.WallRot(true) == 0, 2, 4);
        var tc = f.At(uB + 1, 1);
        LandBau.Tools(p, new Vector3(tc.x + 0.5f, p.Yg, tc.z + 0.5f) + new Vector3(f.U.x, 0, f.U.z) * 0.2f, f.U);
        for (int i = 0; i < 4; i++) { var sc = f.At(u0 + rr.Int(0, gw), rr.Int(2, f.Wv - 2)); LandBau.Straw(p, new Vector2(sc.x + 0.5f, sc.z + 0.5f), new Vector2(rr.Range(0.6f, 1.4f), rr.Range(0.6f, 1.4f)), p.Yg); }
    }

    private static bool InStrip(LandBau.Frame f, (int x, int y, int z) c, int u0, int gw)
    {
        for (int u = u0; u < u0 + gw; u++)
            for (int vv = 1; vv < f.Wv; vv++) if (f.At(u, vv) == (c.x, c.z)) return true;
        return false;
    }

    /// <summary>Remise mit Pultdach an der Seite side (depth Zellen nach außen): Pfosten vorn alle 3 m, Pultdach (7°) steigt zur Wand,
    /// Unterkante außen 3,0 m (≥ 2,20 m, Maßstab M-35). closed = Stirnseiten zu, sonst offen. Boden = Gelände.</summary>
    internal static void LeanTo(WorldGen w, Building b, PoiBlocks.Plan p, int side, int depth, bool closed)
    {
        var f = new LandBau.Frame(p, side);
        var o = f.Out;
        int rise = RiseRot(-o.x, -o.z);
        for (int u = 0; u <= f.Wu; u++)
            for (int k = 1; k <= depth; k++)
            {
                var c = f.At(u, 0); int x = c.x + o.x * k, z = c.z + o.z * k;
                Put(p, x, p.Yg + 3, z, Plate(depth - k, depth + 1 - k), BMat.Holz, rise, Part.Vordach);
                bool end = u == 0 || u == f.Wu;
                // Boden der Remise ist das Gelände (keine Platte, Nachtrag H); Pfosten und Stirnwände stehen auf Ziegelpfeilern bis ins Gelände
                bool post = k == depth && (end || u % 3 == 0), wall = closed && end && k < depth;
                if (post || wall) { Put(p, x, p.Yg - 1, z, BShape.Block, BMat.Ziegel, 0, Part.Fundament); Column(w, p, x, p.Yg - 1, z, BMat.Ziegel); }
                if (post) LandBau.Post(p, x, z, p.Yg, 3);
                else if (wall)
                    for (int y = p.Yg; y < p.Yg + 3; y++) Put(p, x, y, z, WallMid, BMat.Holz, f.WallRot(false), Part.Wand);
            }
        // Brennholz an der Scheunenwand unter der Remise
        if (p.State != PoiState.Ruine)
        {
            var a = f.At(f.Wu / 2, 0);
            LandBau.Firewood(p, new Vector3(a.x + 0.5f + o.x * 0.9f, p.Yg, a.z + 0.5f + o.z * 0.9f), o.x == 0, Math.Min(6f, f.Wu - 3), 1.2f);
        }
    }
}
