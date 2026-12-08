using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Hof als Gruppe (POI-Bauer 1, ab ls-gen-3.1): Bauernhaus, Scheune, Stall, Schuppen und Unterstand um einen offenen Hof im Hof-Lot,
/// Zaun ringsum, Hoftor 4 m an der Zufahrt, Mauersockel wo das Gelände abfällt. Das Hof-Lot (≥ 44 × 34 m, Torseite zur Zufahrt) legt
/// der Welt-Designer fest (bis dahin hier aus dem Feldweg-Ende); die Anordnung darin ist Sache dieses Bauers (Absprache 8.12.).
/// </summary>
internal static class Hof
{
    public const int Width = 44, Depth = 34, GateW = 4;

    /// <summary>Ort im Hof-Lot: u entlang der Torseite, v von der Torseite nach innen.</summary>
    public static Vector2 Local(Rect2 lot, int gate, float u, float v) => gate switch
    {
        0 => new Vector2(lot.Position.X + u, lot.Position.Y + v),
        2 => new Vector2(lot.End.X - u, lot.End.Y - v),
        1 => new Vector2(lot.End.X - v, lot.Position.Y + u),
        _ => new Vector2(lot.Position.X + v, lot.End.Y - u),
    };

    /// <summary>Seite der Welt zu einer örtlichen Richtung: 0 = −v (zum Tor), 1 = +u, 2 = +v, 3 = −u.</summary>
    public static int WorldSide(int gate, int local) => (gate + local) % 4;

    /// <summary>Anordnungen (u0, v0, du, dv, Tür örtlich): 0 Dreiseithof, 1 Winkelhof, 2 Haufenhof. Maße in m, der Hof bleibt um das Tor frei.</summary>
    public static readonly (BuildingKind kind, int u0, int v0, int du, int dv, int door)[][] Layouts =
    {
        new[]
        {
            (BuildingKind.Farmhouse, 3, 4, 12, 11, 1), (BuildingKind.Barn, 12, 21, 18, 12, 0), (BuildingKind.Stable, 32, 4, 8, 14, 3),
            (BuildingKind.Shed, 3, 21, 5, 5, 1), (BuildingKind.Shelter, 32, 23, 9, 6, 3),
        },
        new[]
        {
            (BuildingKind.Farmhouse, 3, 3, 13, 10, 1), (BuildingKind.Barn, 3, 17, 13, 15, 1), (BuildingKind.Stable, 24, 24, 14, 7, 0),
            (BuildingKind.Shelter, 32, 5, 9, 6, 3), (BuildingKind.Shed, 37, 15, 5, 5, 3),
        },
        new[]
        {
            (BuildingKind.Farmhouse, 28, 3, 12, 11, 3), (BuildingKind.Stable, 3, 4, 14, 7, 2), (BuildingKind.Barn, 10, 21, 18, 12, 0),
            (BuildingKind.Shelter, 31, 23, 10, 6, 0), (BuildingKind.Shed, 3, 23, 5, 5, 1),
        },
    };

    /// <summary>Zaun, Hoftor und Mauersockel des Hofs (gebaut mit dem Plan des Bauernhauses): Lattenzaun an der Torseite, Koppelzaun sonst,
    /// Pfosten an den Ecken und am Tor. Jede Zaunzelle steht auf dem Gelände; wo es tiefer liegt, trägt ein Mauersockel aus Ziegel
    /// (Stützmauer am Hang). Zerstört fehlen Felder, völlig zerstört bleibt wenig (ApplyState).</summary>
    public static void Fence(WorldGen w, Building b, PoiBlocks.Plan p)
    {
        var lot = b.Yard;
        int x0 = (int)MathF.Round(lot.Position.X), z0 = (int)MathF.Round(lot.Position.Y);
        int x1 = x0 + (int)MathF.Round(lot.Size.X) - 1, z1 = z0 + (int)MathF.Round(lot.Size.Y) - 1;
        var f = new LandBau.Frame(x0, z0, x1, z1, b.YardGate);
        int g0 = f.Wu / 2 - GateW / 2;
        int latten = Blocks.Find("lz_8_6_1_m"), koppel = Blocks.Find("kop_3_0");
        if (latten < 0 || koppel < 0) return;
        var rg = new Rng(Rng.Mix((ulong)b.HouseId + 29, 0xF3C3));
        float Ground(int x, int z) => PreviewPlinth is float pp ? p.Yg - pp : w.Height(x + 0.5f, z + 0.5f);
        void Cell(int x, int z, BShape s, int rot, int height)
        {
            float h = Ground(x, z);
            int y = (int)MathF.Ceiling(h - 0.25f);
            float lo = PreviewPlinth is float ? h : MathF.Min(MathF.Min(w.Height(x, z), w.Height(x + 1, z)), MathF.Min(w.Height(x, z + 1), w.Height(x + 1, z + 1)));
            int bottom = y;
            if (y - lo > 0.3f) bottom = Math.Max(y - 6, (int)MathF.Floor(lo));
            for (int yy = bottom; yy < y; yy++) Put(p, x, yy, z, BShape.Block, yy == y - 1 ? BMat.Holz : BMat.Ziegel, 0, Part.Fundament);   // oberste Lage Holzsockel (Ziegel-Oberseite wirkte als weißes Band)
            for (int k = 0; k < height; k++) Put(p, x, y + k, z, s, BMat.Holz, rot, Part.Gelaender);
            p.Ground.Add((x, bottom, z));
        }
        for (int side = 0; side < 4; side++)
        {
            var sf = new LandBau.Frame(x0, z0, x1, z1, (b.YardGate + side) % 4);
            for (int u = 0; u <= sf.Wu; u++)
            {
                var c = sf.At(u, 0);
                bool corner = u == 0 || u == sf.Wu;
                if (side == 0 && u >= g0 && u < g0 + GateW) continue;                     // Toröffnung 4 m
                if (side == 0 && (u == g0 - 1 || u == g0 + GateW)) { Cell(c.x, c.z, BShape.Saeule, 0, 2); continue; }   // Torpfosten
                if (corner) { Cell(c.x, c.z, BShape.Saeule, 0, 1); continue; }
                if (p.State == PoiState.Zerstoert && rg.Chance(0.2)) continue;            // fehlende Zaunfelder
                Cell(c.x, c.z, (BShape)(side == 0 ? latten : koppel), sf.WallRot(true), 1);
            }
        }
        // Hoftor (Katalog hoftor_4x1, PR #47): Flügel offen nach außen auf dem Geländeniveau der Tormitte
        var gm = f.At(g0 + GateW / 2, 0);
        LandBau.GateLeaves(p, f, g0, GateW, "hoftor_4x1", (int)MathF.Ceiling(Ground(gm.x, gm.z) - 0.25f));
    }
}

public sealed partial class WorldGen
{
    /// <summary>Hof als Gruppe ab ls-gen-3.1: ersetzt die verstreuten Hofgebäude (alter Ablauf hat den gemeinsamen Zufallsstrom schon
    /// verbraucht, übrige Orte bleiben gleich) durch eine Anordnung um den Hof. Hof-Lot aus dem Ende des Feldwegs: Tor 6 m vor dem Hofpunkt.</summary>
    private void LayoutFarm(Settlement s)
    {
        var r = new Rng(Rng.Mix(SeedHash, (ulong)s.Id + 0x40F4A3));
        var dir = new Vector2(0, 1);
        foreach (var road in Roads)
        {
            if (road.Points.Count < 2) continue;
            if (road.Points[0].DistanceTo(s.Pos) < 4f) { dir = road.Points[Math.Min(4, road.Points.Count - 1)] - road.Points[0]; break; }
            if (road.Points[^1].DistanceTo(s.Pos) < 4f) { dir = road.Points[Math.Max(0, road.Points.Count - 5)] - road.Points[^1]; break; }
        }
        int gate = LandBau.SideToward(Vector2.Zero, dir);
        var o = gate switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
        var size = gate is 0 or 2 ? new Vector2(Hof.Width, Hof.Depth) : new Vector2(Hof.Depth, Hof.Width);
        var c = s.Pos - o * (Hof.Depth / 2f - 6f);
        var lot = new Rect2(MathF.Round(c.X - size.X / 2), MathF.Round(c.Y - size.Y / 2), size);
        s.Buildings.Clear();
        var layout = Hof.Layouts[r.Int(0, Hof.Layouts.Length)];
        bool mirror = r.Chance(0.5);
        foreach (var (kind, u0, v0, du, dv, door) in layout)
        {
            // kleine Streuung der Maße (ganze Meter), gespiegelt entlang u
            int ju = Math.Max(4, du - r.Int(0, 3)), jv = Math.Max(4, dv - r.Int(0, 2));
            float uc = u0 + ju / 2f, vc = v0 + jv / 2f;
            int dr = door;
            if (mirror) { uc = Hof.Width - uc; if (door is 1 or 3) dr = 4 - door; }
            var cw = Hof.Local(lot, gate, uc, vc);
            var sz = gate is 0 or 2 ? new Vector2(ju, jv) : new Vector2(jv, ju);
            var b = MakeBuilding(s, kind, cw, sz, 6f, r, true);
            b.DoorSide = Hof.WorldSide(gate, dr);
            b.Yard = lot; b.YardGate = gate;
            s.Buildings.Add(b);
        }
        // Zaun und Tor gehören zum Bauernhaus: nur dort bleibt YardGate gesetzt
        foreach (var b in s.Buildings) if (b.Kind != BuildingKind.Farmhouse) b.YardGate = -1;
    }
}
