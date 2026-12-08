using System;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Schuppen aus Blöcken (POI-Bauer 1, ls-gen-3.1, BuildingKind.Shed): 4–6 m, Satteldach ohne Decke (Sparren sichtbar).
/// Varianten: 0 = Holzschuppen mit Tür 1 × 2, Seitenfenster und Brennholz an der Seitenwand, 1 = Ziegelschuppen mit Doppeltür 2 × 2
/// (Geräte), 2 = Holzschuppen mit Vordach über der Tür und Fenster hinten.
/// </summary>
internal static class Schuppen
{
    internal static void Plan(WorldGen w, Settlement s, Building b, Rng r)
    {
        b.Height = StoreyCells + 3;
        b.Style = LandBau.Variant(b, 3);   // vor dem Zuschnitt festhalten (Mitte verschiebt sich)
        bool doorZ = b.DoorSide is 0 or 2;
        float depth = doorZ ? b.Size.Y : b.Size.X;
        if (LandBau.Variant(b, 3) == 2 && depth >= 6) { b.Porch = 1; LandBau.Cut(b, b.DoorSide, 1); }
    }

    internal static void Openings(Building b, Rng r)
    {
        b.Openings.Clear(); b.Cuts = Array.Empty<float>(); b.InnerDoor = Array.Empty<float>();
        if (!b.Enterable) return;
        var (x0, z0, x1, z1) = LandBau.Box(b);
        var f = new LandBau.Frame(x0, z0, x1, z1, b.DoorSide);
        int v = LandBau.Variant(b, 3);
        if (v == 1)
        {
            int u0 = Math.Max(1, (f.Wu - 1) / 2);
            b.Openings.Add(new Opening(f.Pos(u0, 0), f.OutV, true));
            b.Openings.Add(new Opening(f.Pos(u0 + 1, 0), f.OutV, true));
            return;
        }
        b.Openings.Add(new Opening(f.Pos(f.Wu / 2, 0), f.OutV, true));
        var sf = new LandBau.Frame(x0, z0, x1, z1, v == 0 ? (b.DoorSide + 1) % 4 : (b.DoorSide + 2) % 4);
        b.Openings.Add(new Opening(sf.Pos(sf.Wu / 2, 0), sf.OutV, false));
    }

    internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
    {
        int v = LandBau.Variant(b, 3);
        var f = new LandBau.Frame(p, b.DoorSide);
        BMat wallM = v == 1 ? BMat.Ziegel : BMat.Holz;
        var m = (wall: wallM, corner: wallM, inner: BMat.Holz, ceiling: BMat.Holz, roof: BMat.Holz, found: BMat.Ziegel, floor: v == 1 ? BMat.Beton : BMat.Holz);
        Foundation(w, p, p.X0, p.Z0, p.X1, p.Z1, m.found, m.floor);
        Walls(b, p, m);
        if (v == 1) { int u0 = Math.Max(1, (f.Wu - 1) / 2); LandBau.Carve(p, f, u0, 2, 2); }
        int top = p.Yg + StoreyCells;
        // Giebeldreieck aus Holz: die helle Oberseite der Ziegel-Giebelsteine stach am Ortgang durchs Dach (Bau/Welt R54 P1)
        GableRoof(p, top, m with { wall = BMat.Holz, corner = BMat.Holz }, false);
        // keine Decke: Sparren sichtbar (kleiner Schuppen), Schrägen liegen auf den Wänden
        foreach (var k in p.Cells.Where(kv => kv.Key.y == top && kv.Value.Part == Part.Decke).Select(kv => kv.Key).ToList()) p.Cells.Remove(k);
        p.Extra.RemoveAll(e => e.cell.Part == Part.Decke);
        int porch = b.Porch > 0 ? Porch(w, b, p, m) : 0;
        if (b.Enterable)
        {
            if (v == 1) { int u0 = Math.Max(1, (f.Wu - 1) / 2); LandBau.GateRamp(w, p, f, u0, 2, BMat.Holz); LandBau.GateLeaves(p, f, u0, 2, "doppeltuer_2x2"); }
            else DoorSteps(w, b, p, BMat.Holz, m.found, porch);
        }
        if (p.State == PoiState.Ruine) return;
        var rr = new Rng(Rng.Mix((ulong)b.HouseId + 17, 0x5C0B));
        // Brennholz außen an der fensterlosen Seitenwand (Variante 0/2), Werkzeug innen
        if (v != 1)
        {
            var sf = new LandBau.Frame(p, (b.DoorSide + 3) % 4);
            var a = f.At(0, f.Wv / 2);
            var o = sf.Out;
            LandBau.Firewood(p, new Vector3(a.x + 0.5f + o.x * 0.75f, p.Yg - 0.3f, a.z + 0.5f + o.z * 0.75f), o.x == 0, MathF.Max(1.5f, f.Wv - 1.5f), 1.1f);
        }
        var tc = f.At(1, f.Wv - 1);
        LandBau.Tools(p, new Vector3(tc.x + 0.5f, p.Yg, tc.z + 0.5f) - new Vector3(f.Out.x, 0, f.Out.z) * 0.25f, f.U);
        if (rr.Chance(0.6)) { var bc = f.At(f.Wu - 1, f.Wv - 1); LandBau.Bales(p, new Vector3(bc.x + 0.3f, p.Yg, bc.z + 0.3f), f.WallRot(true) == 0, 1, 1); }
    }
}
