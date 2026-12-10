using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Umfeld gegen „steril“ (Lord 8.12. 18:27, Liste S in lordsurvival/poi/GEGEN_STERIL.md, ab ls-gen-3.1): Streugut-Ring ums Haus (S1),
/// Lattenzaun mit Lücken (S2), Plattenweg von der Tür zur Straße (S3), vernagelte Fenster (S6), Anker für Bewuchs/Deko-Sets (S8).
/// Gemeinsamer Baustein des POI-Designers; die Bauer rufen die Teile einzeln aus ihrem Entwurf (Apply nur für die Grundarten).
/// Requisiten sind vorerst Kästen mit Namen; das Deko-Set-Modul ersetzt sie später nach Namen durch Modelle.
/// </summary>
internal static class Umfeld
{
    public static bool Applies(WorldGen w, Building b) =>
        w.Cfg.AtLeast("ls-gen-3.1") && b.Kind is BuildingKind.House or BuildingKind.Hut or BuildingKind.GasStation && b.Yard.Size == Vector2.Zero && Musterhaus.Target != b;

    /// <summary>Alles zusammen für Wohnhaus, Hütte, Tankstelle (vor Settle aufrufen, der Zaun besteht aus Blöcken).</summary>
    public static void Apply(WorldGen w, Building b, Plan p)
    {
        var u = new Ctx(w, b, p);
        Boarded(u);
        var path = Path(u);
        if (b.Kind != BuildingKind.GasStation && u.R.Chance(b.Kind == BuildingKind.Hut ? 0.45 : 0.7)) Fence(u, path);
        Ring(u);
        Anchors(u);
    }

    /// <summary>Arbeitsstand: Gelände, belegte Flächen (Nachbarn, Straßen, Requisiten), eigener Zufallsstrom.</summary>
    internal sealed class Ctx
    {
        public readonly WorldGen W; public readonly Building B; public readonly Plan P; public readonly Rng R;
        public readonly List<Rect2> Others = new(), Taken = new();
        public readonly List<(Vector2 a, Vector2 b, float half)> Roads = new();
        public Ctx(WorldGen w, Building b, Plan p)
        {
            W = w; B = b; P = p; R = new Rng(Rng.Mix((ulong)b.HouseId + 41, 0x0F3E1D));
            var area = b.Plot.Grow(14f);
            if (PreviewPlinth is null)
            {
                foreach (var s in w.Settlements)
                    foreach (var o in s.Buildings)
                        if (o != b && o.Plot.Grow(1f).Intersects(area)) Others.Add(o.Plot.Grow(1f));
                foreach (var rd in w.Roads)
                    for (int i = 1; i < rd.Points.Count; i++)
                        if (area.Grow(rd.Width).HasPoint(rd.Points[i]) || area.Grow(rd.Width).HasPoint(rd.Points[i - 1]))
                            Roads.Add((rd.Points[i - 1], rd.Points[i], rd.Width / 2 + 0.4f));
            }
            foreach (var (c, sz, _, _) in p.Props) Taken.Add(new Rect2(c.X - sz.X / 2, c.Z - sz.Z / 2, sz.X, sz.Z));
        }
        public float Ground(float x, float z) => PreviewPlinth is float pp ? P.Yg - pp : W.Height(x, z);
        /// <summary>Tiefster Geländepunkt unter einer Fläche (Requisit sinkt eher ein, als dass es schwebt).</summary>
        public float Low(Rect2 q) => MathF.Min(MathF.Min(Ground(q.Position.X, q.Position.Y), Ground(q.End.X, q.Position.Y)),
            MathF.Min(Ground(q.Position.X, q.End.Y), Ground(q.End.X, q.End.Y)));
        public bool OnRoad(Vector2 v)
        {
            foreach (var (a, c, h) in Roads)
            {
                var d = c - a; float t = d.LengthSquared() < 1e-4f ? 0 : Math.Clamp((v - a).Dot(d) / d.LengthSquared(), 0, 1);
                if ((a + d * t).DistanceTo(v) < h) return true;
            }
            return false;
        }
        public bool Free(Rect2 q, bool wall = false)
        {
            if (!wall && q.Intersects(B.Plot.Grow(0.05f))) return false;
            if (wall && q.Intersects(B.Plot.Grow(-0.05f))) return false;
            if (Others.Any(o => o.Intersects(q)) || Taken.Any(t => t.Grow(0.1f).Intersects(q))) return false;
            if (OnRoad(q.GetCenter()) || OnRoad(q.Position) || OnRoad(q.End)) return false;
            foreach (var o in B.Openings.Where(o => o.Door))
            {
                // Türgang 1,6 m breit, 3 m vor die Tür frei
                var a = o.Pos; var e = o.Pos + o.Out * 3.2f;
                var gang = new Rect2(MathF.Min(a.X, e.X), MathF.Min(a.Y, e.Y), MathF.Abs(e.X - a.X), MathF.Abs(e.Y - a.Y)).Grow(0.8f);
                if (gang.Intersects(q)) return false;
            }
            return true;
        }
        public void Prop(Vector2 at, Vector3 sz, string name, Mat m, bool litter = false, float lift = 0)
        {
            var q = new Rect2(at.X - sz.X / 2, at.Y - sz.Z / 2, sz.X, sz.Z);
            var c = new Vector3(at.X, Low(q) + sz.Y / 2 - 0.02f + lift, at.Y);
            if (litter) P.Litter.Add((c, sz, name, m)); else P.Props.Add((c, sz, name, m));
            Taken.Add(q);
        }
    }

    /// <summary>S6: Bretter quer über Fenster außen (Intakt 1 Fenster bei 40 % der Häuser, Zerstört 45 %, Ruine 20 % – dort fehlt meist der Rahmen).</summary>
    internal static void Boarded(Ctx u)
    {
        double share = u.P.State switch { PoiState.Intakt => 0, PoiState.Zerstoert => 0.45, _ => 0.2 };
        var wins = u.B.Openings.Where(o => !o.Door).ToList();
        if (wins.Count == 0) return;
        var pick = wins.Where(_ => u.R.Chance(share)).ToList();
        if (u.P.State == PoiState.Intakt && u.R.Chance(0.4)) pick.Add(wins[u.R.Int(0, wins.Count)]);
        foreach (var o in pick.Distinct())
        {
            var face = o.Pos + o.Out * 0.16f;
            bool alongX = MathF.Abs(o.Out.Y) > 0.5f;
            if (DekoModelle.Has("Brett vernagelt"))
            {
                // Modell deckt das ganze Fenster (Deko-Satz): eins je Fenster, mittig in der Tiefe → halbe Tiefe vor die Wand
                var at1 = face + o.Out * 0.02f;
                u.P.Props.Add((new Vector3(at1.X, u.P.Yg + 1.5f, at1.Y), alongX ? new Vector3(1.0f, 1.0f, 0.03f) : new Vector3(0.03f, 1.0f, 1.0f), "Brett vernagelt", Mat.Wood));
                continue;
            }
            int n = u.R.Int(2, 4);
            for (int i = 0; i < n; i++)
            {
                float y = u.P.Yg + 1.15f + i * (0.7f / Math.Max(1, n - 1)) + u.R.Range(-0.05f, 0.05f);
                float len = u.R.Range(1.05f, 1.25f), off = u.R.Range(-0.08f, 0.08f);
                var at = face + (alongX ? new Vector2(off, 0) : new Vector2(0, off)) + o.Out * (0.016f + i * 0.001f);
                var sz = alongX ? new Vector3(len, 0.14f, 0.03f) : new Vector3(0.03f, 0.14f, len);
                u.P.Props.Add((new Vector3(at.X, y, at.Y), sz, "Brett vernagelt", Mat.Wood));
            }
        }
    }

    /// <summary>S3: Plattenweg aus Trittplatten von der Haustür (vor den Stufen) bis zur nächsten Straße, höchstens 14 m. Gibt die Wegpunkte zurück.</summary>
    internal static List<Vector2> Path(Ctx u)
    {
        var pts = new List<Vector2>();
        var door = u.B.Openings.FirstOrDefault(o => o.Door);
        if (!door.Door) return pts;
        Vector2 target = door.Pos + door.Out * 14f; float best = float.MaxValue;
        foreach (var (a, c, _) in u.Roads)
            foreach (var v in new[] { a, c, (a + c) / 2 })
            {
                float d = v.DistanceTo(door.Pos);
                if (d < best && (v - door.Pos).Dot(door.Out) > 0) { best = d; target = v; }
            }
        // erst gerade aus der Tür (Stufen, Veranda), dann zur Straße
        var start = door.Pos + door.Out * (u.B.Porch > 0 ? u.B.Porch + 1.4f : 1.6f);
        var p = start;
        for (int i = 0; i < 18 && !u.OnRoad(p); i++)
        {
            if (!u.Others.Any(o => o.HasPoint(p)) && !u.B.Plot.Grow(0.1f).HasPoint(p))
            {
                pts.Add(p);
                var sz = new Vector3(u.R.Range(0.5f, 0.65f), 0.05f, u.R.Range(0.45f, 0.6f));
                if (!(u.P.State == PoiState.Ruine && u.R.Chance(0.3)))   // verfallen: Platten fehlen
                    u.P.Litter.Add((new Vector3(p.X + u.R.Range(-0.06f, 0.06f), u.Ground(p.X, p.Y) + 0.005f, p.Y + u.R.Range(-0.06f, 0.06f)), sz, "Trittplatte", Mat.Brick));
            }
            var dir = (target - p).Normalized();
            if (i < 2) dir = door.Out;
            p += dir * 0.8f;
        }
        return pts;
    }

    /// <summary>S2: Lattenzaun 2–3 m um das Grundstück, Tor-Lücke am Weg, Lücken je Zustand. Nur wo Gelände nah am Raster liegt (kein Sockel).</summary>
    internal static void Fence(Ctx u, List<Vector2> path)
    {
        int latten = Blocks.Find("lz_8_6_1_m"), post = Blocks.Find("lzp_1");
        if (latten < 0) return;
        var q = u.B.Plot.Grow(u.R.Int(2, 4));
        int x0 = (int)MathF.Floor(q.Position.X), z0 = (int)MathF.Floor(q.Position.Y), x1 = (int)MathF.Ceiling(q.End.X) - 1, z1 = (int)MathF.Ceiling(q.End.Y) - 1;
        bool gapHouse = u.R.Chance(0.35);
        double missing = u.P.State switch { PoiState.Intakt => gapHouse ? 0.08 : 0, PoiState.Zerstoert => 0.25, _ => 0.5 };
        int run = 0;
        for (int side = 0; side < 4; side++)
        {
            var f = new LandBau.Frame(x0, z0, x1, z1, side);
            for (int k = 0; k <= f.Wu; k++)
            {
                var c = f.At(k, 0);
                var cv = new Vector2(c.x + 0.5f, c.z + 0.5f);
                var cell = new Rect2(c.x, c.z, 1, 1);
                if (path.Any(pp => pp.DistanceTo(cv) < 1.3f)) continue;                                   // Durchgang am Weg
                if (u.OnRoad(cv) || u.Others.Any(o => o.Intersects(cell)) || u.Taken.Any(t => t.Intersects(cell))) { run = 0; continue; }
                float h = u.Ground(cv.X, cv.Y);
                int y = (int)MathF.Ceiling(h - 0.25f);
                if (MathF.Abs(u.Low(cell) - h) > 0.3f) continue;                                          // steil: lieber Lücke als schwebendes Feld
                if (u.P.Cells.ContainsKey((c.x, y, c.z))) continue;
                bool corner = k == 0 || k == f.Wu;
                if (!corner && u.R.Chance(missing)) { run = 0; continue; }
                Put(u.P, c.x, y, c.z, corner && post >= 0 ? (BShape)post : (BShape)latten, BMat.Holz, f.WallRot(true), Part.Gelaender);
                u.P.Ground.Add((c.x, y, c.z));
                run++;
            }
        }
    }

    /// <summary>S1: Streugut-Ring 0–5 m ums Gebäude: Intakt ≥ 8, Zerstört ≥ 12, Ruine ≥ 15 Teile. Große Teile an der Wand (Holzstapel, Bretter,
    /// Paletten), freie Teile im Hof (Fass, Reifen, Kisten, Säcke, Eimer), Kleinkram ohne Kollision.</summary>
    internal static void Ring(Ctx u)
    {
        int want = u.P.State switch { PoiState.Intakt => 9, PoiState.Zerstoert => 13, _ => 16 };
        int placed = 0;
        var plot = u.B.Plot;
        // je Seite (ohne Türseite zuerst) Wandteile
        var sides = Enumerable.Range(0, 4).OrderBy(s => s == u.B.DoorSide ? 1 : 0).ThenBy(_ => u.R.Next()).ToList();
        foreach (int s in sides)
        {
            if (placed >= want) break;
            int n = s == u.B.DoorSide ? 1 : u.R.Int(1, 3);
            for (int i = 0; i < n; i++)
            {
                string kind = new[] { "Holzstapel", "Bretter", "Palette", "Holzstapel", "Muelltonne" }[u.R.Int(0, 5)];
                var (sz, m) = kind switch
                {
                    "Holzstapel" => (new Vector3(u.R.Range(1.2f, 2.2f), u.R.Range(0.6f, 1.1f), 0.5f), Mat.Wood),
                    "Bretter" => (new Vector3(u.R.Range(0.6f, 1.0f), 1.9f, 0.08f), Mat.Wood),
                    "Palette" => (new Vector3(1.2f, 0.8f, 0.14f), Mat.Wood),
                    _ => (new Vector3(0.6f, 1.0f, 0.6f), Mat.Steel),
                };
                for (int tries = 0; tries < 6; tries++)
                {
                    float t = u.R.Range(0.15f, 0.85f);
                    Vector2 at; Vector3 rs = sz;
                    switch (s)
                    {
                        case 0: at = new Vector2(Mathf.Lerp(plot.Position.X, plot.End.X, t), plot.Position.Y - sz.Z / 2 - 0.03f); break;
                        case 2: at = new Vector2(Mathf.Lerp(plot.Position.X, plot.End.X, t), plot.End.Y + sz.Z / 2 + 0.03f); break;
                        case 1: rs = new Vector3(sz.Z, sz.Y, sz.X); at = new Vector2(plot.End.X + sz.Z / 2 + 0.03f, Mathf.Lerp(plot.Position.Y, plot.End.Y, t)); break;
                        default: rs = new Vector3(sz.Z, sz.Y, sz.X); at = new Vector2(plot.Position.X - sz.Z / 2 - 0.03f, Mathf.Lerp(plot.Position.Y, plot.End.Y, t)); break;
                    }
                    var rect = new Rect2(at.X - rs.X / 2, at.Y - rs.Z / 2, rs.X, rs.Z);
                    if (!u.Free(rect, true)) continue;
                    u.Prop(at, rs, kind, m);
                    placed++;
                    break;
                }
            }
        }
        // freie Teile im Hof, 0,8–5 m vor der Wand
        var loose = new (string name, Vector3 sz, Mat m, bool litter)[]
        {
            ("Fass", new(0.6f, 0.9f, 0.6f), Mat.Steel, false), ("Reifen", new(0.66f, 0.22f, 0.66f), Mat.Steel, false), ("Reifenstapel", new(0.66f, 0.66f, 0.66f), Mat.Steel, false),
            ("Kiste", new(0.6f, 0.4f, 0.45f), Mat.Wood, false), ("Muellsack", new(0.5f, 0.45f, 0.45f), Mat.Carpet, false), ("Eimer", new(0.3f, 0.34f, 0.3f), Mat.Steel, true),
            ("Brett", new(1.4f, 0.03f, 0.16f), Mat.Wood, true), ("Ziegelbrocken", new(0.3f, 0.12f, 0.22f), Mat.Brick, true), ("Papier", new(0.3f, 0.01f, 0.22f), Mat.Plaster, true),
            ("Dose", new(0.07f, 0.12f, 0.07f), Mat.Steel, true), ("Lumpen", new(0.5f, 0.04f, 0.4f), Mat.Carpet, true), ("Flasche", new(0.08f, 0.26f, 0.08f), Mat.Glass, true),
        };
        for (int tries = 0; placed < want && tries < want * 12; tries++)
        {
            var (name, sz, m, litter) = loose[u.R.Int(0, loose.Length)];
            if (name == "Ziegelbrocken" && u.P.State == PoiState.Intakt) continue;
            float d = u.R.Range(0.6f, 5f);
            int s = u.R.Int(0, 4);
            float t = u.R.Range(-0.1f, 1.1f);
            var at = s switch
            {
                0 => new Vector2(Mathf.Lerp(plot.Position.X, plot.End.X, t), plot.Position.Y - d),
                2 => new Vector2(Mathf.Lerp(plot.Position.X, plot.End.X, t), plot.End.Y + d),
                1 => new Vector2(plot.End.X + d, Mathf.Lerp(plot.Position.Y, plot.End.Y, t)),
                _ => new Vector2(plot.Position.X - d, Mathf.Lerp(plot.Position.Y, plot.End.Y, t)),
            };
            var rs = u.R.Chance(0.5) ? new Vector3(sz.Z, sz.Y, sz.X) : sz;
            if (!u.Free(new Rect2(at.X - rs.X / 2, at.Y - rs.Z / 2, rs.X, rs.Z))) continue;
            u.Prop(at, rs, name, m, litter);
            placed++;
        }
    }

    /// <summary>S8: Anker für Bewuchs und Deko-Sets (Busch am Sockel je Fassade, Efeu an einer Wand bei 30 %), gefüllt vom Deko-/Welt-Modul.</summary>
    internal static void Anchors(Ctx u)
    {
        var plot = u.B.Plot;
        for (int s = 0; s < 4; s++)
        {
            var o = s switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
            float t = u.R.Range(0.2f, 0.8f);
            var at = s switch
            {
                0 => new Vector2(Mathf.Lerp(plot.Position.X, plot.End.X, t), plot.Position.Y - 0.45f),
                2 => new Vector2(Mathf.Lerp(plot.Position.X, plot.End.X, t), plot.End.Y + 0.45f),
                1 => new Vector2(plot.End.X + 0.45f, Mathf.Lerp(plot.Position.Y, plot.End.Y, t)),
                _ => new Vector2(plot.Position.X - 0.45f, Mathf.Lerp(plot.Position.Y, plot.End.Y, t)),
            };
            if (u.Free(new Rect2(at - new Vector2(0.4f, 0.4f), new Vector2(0.8f, 0.8f)), true))
                u.P.Deko.Add((new Vector3(at.X, u.Ground(at.X, at.Y), at.Y), o, "busch_sockel"));
            if (u.R.Chance(u.P.State == PoiState.Intakt ? 0.3 : 0.5))
                u.P.Deko.Add((new Vector3(at.X, u.P.Yg, at.Y) - new Vector3(o.X, 0, o.Y) * 0.3f, o, "efeu_wand"));
        }
        if (u.P.State != PoiState.Intakt) u.P.Deko.Add((new Vector3(plot.GetCenter().X, u.P.Yg + StoreyCells, plot.GetCenter().Y), Vector2.Up, "moos_dach"));
    }
}
