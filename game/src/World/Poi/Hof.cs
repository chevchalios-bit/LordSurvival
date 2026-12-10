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
            (BuildingKind.Farmhouse, 5, 4, 10, 8, 1), (BuildingKind.Barn, 12, 21, 18, 12, 0), (BuildingKind.Stable, 32, 4, 8, 14, 3),
            (BuildingKind.Shed, 3, 21, 5, 5, 1), (BuildingKind.Shelter, 32, 23, 9, 6, 3),
        },
        new[]
        {
            (BuildingKind.Farmhouse, 5, 4, 10, 8, 1), (BuildingKind.Barn, 3, 17, 13, 15, 1), (BuildingKind.Stable, 24, 24, 14, 7, 0),
            (BuildingKind.Shelter, 32, 5, 9, 6, 3), (BuildingKind.Shed, 37, 15, 5, 5, 3),
        },
        new[]
        {
            (BuildingKind.Farmhouse, 28, 4, 10, 8, 3), (BuildingKind.Stable, 3, 4, 14, 7, 2), (BuildingKind.Barn, 10, 21, 18, 12, 0),
            (BuildingKind.Shelter, 31, 23, 10, 6, 0), (BuildingKind.Shed, 3, 23, 5, 5, 1),
        },
    };

    /// <summary>Zaunfelder wie am Musterhaus (Lord 10.12. Maßstab): Latten am Rand, volle Höhe; Ecke immer lze_8.</summary>
    static readonly (string name, double weight)[] ZaunPool = { ("lz_8_6_0_r", 3), ("lz_8_6_1_r", 2), ("lz_8_4_0_r", 1.5) };

    /// <summary>Zaun und Hoftor des Hofs (gebaut mit dem Plan des Bauernhauses) nach der Musterhaus-Lösung (Nachtrag S-Anschluss, Lord 9.12.):
    /// Lattenzaun am Rand ringsum, Eckstück lze_8 an allen vier Ecken, Latten laufen bis ins Gelände (Zaunsockel je Latte), Pfosten an jeder
    /// Höhenstufe, an jeder Lücke und an den Ecken, kräftige Torpfosten am 4-m-Hoftor. Zerstört fehlen Felder (Lücken mit Pfosten an beiden Enden),
    /// völlig zerstört bleibt wenig (ApplyState). Prüfung: MusterhausAussen.ZaunCheck (offene Enden 0, Fuß ≤ 2 cm).</summary>
    public static void Fence(WorldGen w, Building b, PoiBlocks.Plan p)
    {
        var lot = b.Yard;
        int x0 = (int)MathF.Round(lot.Position.X), z0 = (int)MathF.Round(lot.Position.Y);
        int x1 = x0 + (int)MathF.Round(lot.Size.X) - 1, z1 = z0 + (int)MathF.Round(lot.Size.Y) - 1;
        var f = new LandBau.Frame(x0, z0, x1, z1, b.YardGate);
        int g0 = f.Wu / 2 - GateW / 2;
        var rg = new Rng(Rng.Mix((ulong)b.HouseId + 29, 0xF3C3));
        string zaunName = ZaunPool[0].name;
        { double sum = ZaunPool.Sum(z => z.weight), t = rg.Range(0f, 1f) * sum; foreach (var (n, wt) in ZaunPool) { if (t < wt) { zaunName = n; break; } t -= wt; } }
        int latten = Blocks.Find(zaunName), corner = Blocks.Find("lze_8");
        if (latten < 0 || corner < 0) return;
        var u = new Umfeld.Ctx(w, b, p);
        int nl = zaunName.Contains("_4_") ? 4 : 6;
        var zaunY = new Dictionary<(int, int), int>();
        void Pfosten(Vector2 at, int y, float t, float hoch, string name)
        {
            float fb = u.Low(new Rect2(at - new Vector2(t / 2, t / 2), new Vector2(t, t))), top = y + hoch;
            p.Props.Add((new Vector3(at.X, (fb - 0.05f + top) / 2, at.Y), new Vector3(t, top - fb + 0.05f, t), name, Mat.Wood));
        }
        for (int side = 0; side < 4; side++)
        {
            int sd = (b.YardGate + side) % 4;
            var sf = new LandBau.Frame(x0, z0, x1, z1, sd);
            var o = sf.Out; var uu = sf.U;
            int prevY = int.MinValue;
            // Kante zwischen Zelle k−1 und k auf der Lattenlinie
            Vector2 Kante(int k) { var c = sf.At(k, 0); return new Vector2(c.x + 0.5f, c.z + 0.5f) - new Vector2(uu.x, uu.z) * 0.5f + new Vector2(o.x, o.z) * 0.45f; }
            for (int k = 0; k <= sf.Wu; k++)
            {
                var c = sf.At(k, 0);
                bool ecke = k == 0 || k == sf.Wu;
                bool tor = side == 0 && k >= g0 && k < g0 + GateW;
                bool luecke = !ecke && !tor && p.State == PoiState.Zerstoert && rg.Chance(0.12);   // fehlende Zaunfelder (S-Zaunlücken)
                if (tor || luecke)
                {
                    if (prevY != int.MinValue && !tor) Pfosten(Kante(k), prevY, 0.12f, 1.05f, "Zaunpfosten");   // Ende vor der Lücke
                    prevY = int.MinValue;
                    continue;
                }
                var strip = Musterhaus.ZaunStreifen(c.x, c.z, o);
                float hi = MathF.Max(MathF.Max(u.Ground(strip.Position.X, strip.Position.Y), u.Ground(strip.End.X, strip.Position.Y)), MathF.Max(u.Ground(strip.Position.X, strip.End.Y), u.Ground(strip.End.X, strip.End.Y)));
                int y = (int)MathF.Ceiling(hi - 0.05f);
                if (ecke && zaunY.TryGetValue((c.x, c.z), out int yc)) y = yc;
                else if (ecke)
                {
                    int rr = c.x == x0 ? (c.z == z0 ? 2 : 1) : (c.z == z0 ? 3 : 0);
                    Put(p, c.x, y, c.z, (BShape)corner, BMat.Holz, rr, Part.Gelaender);
                }
                else Put(p, c.x, y, c.z, (BShape)latten, BMat.Holz, (sd + 2) & 3, Part.Gelaender);
                zaunY[(c.x, c.z)] = y;
                p.Ground.Add((c.x, y, c.z));
                float lo = u.Low(strip);
                if (y - lo > 0.02f)
                {
                    // Latten laufen bis ins Gelände (Musterhaus R1l): je Latte ein Stück gleicher Breite unter dem Zaunblock
                    var sc = strip.GetCenter(); bool alongX = o.x == 0; float hgt = y - lo + 0.05f;
                    for (int li = 0; li < nl; li++)
                    {
                        float t = (li + 0.5f) / nl - 0.5f, bw = 0.6f / nl;
                        var sz = alongX ? new Vector3(bw, hgt, 0.1f) : new Vector3(0.1f, hgt, bw);
                        p.Props.Add((new Vector3(sc.X + (alongX ? t : 0), lo - 0.05f + hgt / 2, sc.Y + (alongX ? 0 : t)), sz, "Zaunsockel", Mat.Wood));
                    }
                }
                if (prevY == int.MinValue && k > 0 && !(side == 0 && k == g0 + GateW)) Pfosten(Kante(k), y, 0.12f, 1.05f, "Zaunpfosten");          // Anfang nach Lücke/Tor
                else if (prevY != int.MinValue && prevY != y) Pfosten(Kante(k), Math.Max(prevY, y), 0.12f, 1.05f, "Zaunpfosten");   // Höhenstufe
                prevY = y;
            }
        }
        // Eckpfosten außen an allen vier Ecken (fasst Latten- und Sockelenden)
        foreach (var (ex, ez, ox, oz) in new[] { (x0, z0, -1, -1), (x1, z0, 1, -1), (x0, z1, -1, 1), (x1, z1, 1, 1) })
            if (zaunY.TryGetValue((ex, ez), out int yy))
                Pfosten(new Vector2(ex + 0.5f + ox * 0.45f, ez + 0.5f + oz * 0.45f), yy, 0.12f, 1.05f, "Zaunpfosten");
        // Torpfosten 16 cm, 1,35 m an beiden Seiten des Hoftors
        {
            var o = f.Out; var uu = f.U;
            foreach (int k in new[] { g0, g0 + GateW })
            {
                var c = f.At(k, 0);
                var at = new Vector2(c.x + 0.5f, c.z + 0.5f) - new Vector2(uu.x, uu.z) * 0.5f + new Vector2(o.x, o.z) * 0.45f;
                var nb = f.At(k == g0 ? g0 - 1 : g0 + GateW, 0);
                int yy = zaunY.TryGetValue((nb.x, nb.z), out int y1) ? y1 : (int)MathF.Ceiling(u.Ground(at.X, at.Y) - 0.05f);
                Pfosten(at, yy, 0.16f, 1.35f, "Torpfosten");
            }
        }
        // Hoftor (Katalog hoftor_4x1, PR #47): Flügel offen nach außen, Angel auf der Lattenlinie, Geländeniveau der Tormitte
        var gm = f.At(g0 + GateW / 2, 0);
        LandBau.GateLeaves(p, f, g0, GateW, "hoftor_4x1", (int)MathF.Ceiling(u.Ground(gm.x + 0.5f, gm.z + 0.5f) - 0.05f), 0.05f);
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
            if (kind == BuildingKind.Farmhouse) { ju = du; jv = dv; }   // Musterhaus-Körper 10 × 8 fest (Bauernhaus.Plan), Veranda/Schornstein außerhalb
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
