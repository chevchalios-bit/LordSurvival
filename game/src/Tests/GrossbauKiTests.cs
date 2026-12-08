using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Zombies in Großbauten (Polizeiwache, Feuerwache, Schule; POI-Bauer 3, 8.12.): Schläfer je Geschoss, Wege über Laufraster und Treppen.</summary>
public static partial class TestRunner
{
    private static List<int> GrossProbe(WorldGen w, int perKind)
    {
        var hs = new List<int>();
        foreach (var kind in new[] { BuildingKind.Police, BuildingKind.FireStation, BuildingKind.School })
            for (int nr = 0; nr < perKind; nr++)
            {
                var b = Grossbau.Probebau(w, kind, PoiState.Intakt, nr);
                PoiBlocks.PlanKinds[kind](w, null, b, new Rng((ulong)nr + 1));
                if (PoiBlocks.KindOpenings.TryGetValue(kind, out var op)) op(b, new Rng((ulong)nr + 7));
                b.HouseId = w.Houses.Count; w.Houses.Add(b);
                hs.Add(b.HouseId);
            }
        return hs;
    }

    private static bool OnWalk(GrossbauDaten g, float x, float z, int s, bool allowStair)
    {
        int cx = (int)MathF.Floor(x) - g.X0, cz = (int)MathF.Floor(z) - g.Z0;
        if ((uint)cx >= (uint)g.W || (uint)cz >= (uint)g.D || (uint)s >= (uint)g.StoreyY.Length) return false;
        byte v = g.Walk[(s * g.D + cz) * g.W + cx];
        return v is GrossbauDaten.Boden or GrossbauDaten.Durchgang || (allowStair && v == GrossbauDaten.Treppe);
    }

    private static void GrossbauSleepersAndPaths()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.1" });
        var hs = GrossProbe(w, 3);
        var problems = new List<string>();
        var rows = new List<string>();
        int sleepers = 0, upper = 0, offWalk = 0, reached = 0, tries = 0, left = 0, wallHits = 0, stairs = 0;
        double worstMs = 0; long alloc = 0;
        foreach (int h in hs)
        {
            var b = w.Houses[h]; var g = b.Gross;
            if (g?.Walk == null) { problems.Add($"{b.Kind}: keine Laufdaten"); continue; }
            int top = g.Rooms.Count > 0 ? g.Rooms.Max(r => r.Storey) : 0;   // höchstes Geschoss mit Räumen (Feuerwache: Schlauchturm nur über Leiter)
            // 1) Schläfer: alle Geschosse, nur Bodenzellen, Höhe des Geschosses
            var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8)); var pop = new Population(w, sim); var rnd = new Random(h);
            int made = pop.SleepInGross(h, 40, (ulong)h * 77 + 1, rnd);
            sleepers += made;
            for (int i = 0; i < ZombieSim.Capacity; i++)
            {
                if (sim.State[i] == ZState.Free) continue;
                if (sim.Storey[i] > 0) upper++;
                if (!OnWalk(g, sim.X[i], sim.Z[i], sim.Storey[i], false) || MathF.Abs(sim.Y[i] - g.StoreyY[sim.Storey[i]]) > 0.01f) offWalk++;
            }
            // 2) geweckt im obersten Geschoss, Spieler im Erdgeschoss: über Treppen hinunter bis an den Spieler
            var roomsTop = g.Rooms.Where(r => r.Storey == top).ToList();
            var roomsGround = g.Rooms.Where(r => r.Storey == 0).OrderByDescending(r => r.Rect.Area).ToList();
            if (roomsTop.Count == 0 || roomsGround.Count == 0) { problems.Add($"{b.Kind}: Räume fehlen (Geschosse {g.StoreyY.Length}, Räume je Geschoss {string.Join("/", Enumerable.Range(0, g.StoreyY.Length).Select(s => g.Rooms.Count(r => r.Storey == s)))}: {string.Join(",", g.Rooms.Select(r => r.Name + r.Storey))})"); continue; }
            var tgt = Cellish(g, roomsGround[0], 0);
            var sense = new ZombieSim.PlayerSense { Pos = new Vector3(tgt.X, g.StoreyY[0], tgt.Y), NoiseRadius = 30, SightRadius = 25, Valid = true, House = h, Sheltered = false, Bunker = -1 };
            var chase = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
            var ids = new List<int>();
            foreach (var room in roomsTop.Take(4))
            {
                var at = Cellish(g, room, top);
                int i = chase.Spawn(at.X, at.Y, rnd, ZState.Chase);
                chase.House[i] = (short)h; chase.Storey[i] = (byte)top; chase.Y[i] = g.StoreyY[top]; chase.Timer[i] = 120f; chase.TX[i] = tgt.X; chase.TZ[i] = tgt.Y;
                ids.Add(i); tries++;
            }
            var sw = new Stopwatch(); var done = new HashSet<int>();
            for (int t = 0; t < 60 * 90 && done.Count < ids.Count; t++)
            {
                long a0 = GC.GetAllocatedBytesForCurrentThread();
                sw.Restart(); chase.Update(1f / 60f, sense, rnd); sw.Stop();
                if (t > 2) alloc += GC.GetAllocatedBytesForCurrentThread() - a0;
                if (t > 2) worstMs = Math.Max(worstMs, sw.Elapsed.TotalMilliseconds);   // erste Takte: Felder anlegen, JIT
                foreach (int i in ids)
                {
                    if (done.Contains(i)) continue;
                    bool onStair = MathF.Abs(chase.Y[i] - g.StoreyY[Math.Min(chase.Storey[i], g.StoreyY.Length - 1)]) > 0.05f;
                    if (!onStair && !OnWalk(g, chase.X[i], chase.Z[i], chase.Storey[i], true)) wallHits++;
                    if (chase.Storey[i] == 0 && new Vector2(chase.X[i] - tgt.X, chase.Z[i] - tgt.Y).Length() < 1.6f) { done.Add(i); reached++; }
                }
            }
            stairs += chase.GrossStairUses;
            rows.Add($"{b.Kind} {g.StoreyY.Length} G.: {done.Count}/{ids.Count} am Spieler, Treppen {chase.GrossStairUses}");
            // 3) Spieler draußen: geweckte Figuren im Obergeschoss finden hinaus
            var outside = b.Openings.First(o => o.Door).Outside + b.Openings.First(o => o.Door).Out * 4f;
            var sOut = new ZombieSim.PlayerSense { Pos = new Vector3(outside.X, w.Height(outside.X, outside.Y), outside.Y), NoiseRadius = 40, SightRadius = 25, Valid = true, House = -1, Bunker = -1 };
            var ex = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
            var at2 = Cellish(g, roomsTop[0], top);
            int e = ex.Spawn(at2.X, at2.Y, rnd, ZState.Chase);
            ex.House[e] = (short)h; ex.Storey[e] = (byte)top; ex.Y[e] = g.StoreyY[top]; ex.Timer[e] = 120f;
            for (int t = 0; t < 60 * 90 && ex.House[e] >= 0; t++) ex.Update(1f / 60f, sOut, rnd);
            if (ex.House[e] < 0) left++; else problems.Add($"{b.Kind}: nicht hinaus (Geschoss {ex.Storey[e]}, {ex.X[e]:0.0}/{ex.Z[e]:0.0})");
        }
        if (upper == 0) problems.Add("keine Schläfer in Obergeschossen");
        if (offWalk > 0) problems.Add($"{offWalk} Schläfer nicht auf Bodenzellen");
        if (reached < tries) problems.Add($"nur {reached}/{tries} am Spieler");
        if (wallHits > 0) problems.Add($"{wallHits} Takte in Wand/Loch");
        if (alloc > 0) problems.Add($"Belegung {alloc} B");
        Check("Großbauten: Schläfer in allen Geschossen, geweckte Zombies über Treppen zum Spieler und hinaus, nie in Wänden", problems.Count == 0,
            string.Format(De, "Schläfer {0} (oben {1}), am Spieler {2}/{3}, Treppengänge {4}, hinaus {5}/{6}, langsamster Takt {7:0.000} ms, Belegung {8} B · ", sleepers, upper, reached, tries, stairs, left, hs.Count, worstMs, alloc)
            + string.Join(" · ", rows) + (problems.Count > 0 ? " · FEHLER: " + string.Join(", ", problems.Take(8)) : ""));
    }

    /// <summary>Liste P (Ober-QS zu #56): Kosten der Blockwege je Feld und je Schritt, 150 Hordenzombies stürmen einen Großbau (ein gemeinsames Feld je Gebäude, Z.979).</summary>
    private static void GrossbauNavLoad()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.1" });
        var hs = GrossProbe(w, 5);
        var problems = new List<string>();
        // 1) Feld neu bauen: jeder Großbau, Ziel in jeder Bodenzelle eines Raums (Mittel und schlimmster Fall)
        var sw = new Stopwatch(); double sum = 0, worst = 0; int builds = 0, worstH = hs[0];
        long buildAlloc = 0;
        foreach (int h in hs)
        {
            var g = w.Houses[h].Gross;
            var nav = new BlockNav(g.X0, g.Z0, g.W, g.D, g.StoreyY.Length, g.Walk, Math.Max(4, g.Links.Count));
            foreach (var l in g.Links) nav.AddLink(l.Foot, l.Exit, l.Lower, 6, l.Ladder);
            nav.Begin(); nav.AddSource(nav.Cell(Cellish(g, g.Rooms[0], g.Rooms[0].Storey).X, Cellish(g, g.Rooms[0], g.Rooms[0].Storey).Y, g.Rooms[0].Storey)); nav.Flood();   // Aufwärmen (JIT)
            long a0 = GC.GetAllocatedBytesForCurrentThread();
            for (int ri = 0; ri < g.Rooms.Count; ri++)
            {
                var room = g.Rooms[ri];
                var c = Cellish(g, room, room.Storey);
                for (int rep = 0; rep < 3; rep++)
                {
                    sw.Restart(); nav.Begin(); nav.AddSource(nav.Cell(c.X + rep, c.Y, room.Storey)); nav.Flood(); sw.Stop();
                    double us = sw.Elapsed.TotalMilliseconds * 1000; sum += us; builds++;
                    if (us > worst) { worst = us; worstH = h; }
                }
            }
            buildAlloc += GC.GetAllocatedBytesForCurrentThread() - a0;
        }
        var gw = w.Houses[worstH].Gross; string worstAt = $"{w.Houses[worstH].Kind} {gw.W}×{gw.D}×{gw.StoreyY.Length}";
        // 2) Schritt je Figur (Step) im Mittel
        var g0 = w.Houses[hs[^1]].Gross;
        var n0 = new BlockNav(g0.X0, g0.Z0, g0.W, g0.D, g0.StoreyY.Length, g0.Walk, Math.Max(4, g0.Links.Count));
        foreach (var l in g0.Links) n0.AddLink(l.Foot, l.Exit, l.Lower, 6, l.Ladder);
        var tc = Cellish(g0, g0.Rooms[0], g0.Rooms[0].Storey); n0.Build(tc.X, tc.Y, g0.Rooms[0].Storey);
        var pts = g0.Rooms.Select(r => (Cellish(g0, r, r.Storey), (int)r.Storey)).ToArray();
        sw.Restart(); int steps = 0;
        for (int k = 0; k < 20000; k++) { var (pt, st) = pts[k % pts.Length]; n0.Step(pt.X, pt.Y, st, out _, out _, out _); steps++; }
        sw.Stop(); double stepUs = sw.Elapsed.TotalMilliseconds * 1000 / steps;
        // 3) 150 Hordenzombies stürmen die größte Schule, Spieler im obersten Geschoss
        int hb = hs.Where(h => w.Houses[h].Kind == BuildingKind.School).OrderByDescending(h => w.Houses[h].Gross.W * w.Houses[h].Gross.D * w.Houses[h].Gross.StoreyY.Length).First();
        var b = w.Houses[hb]; var gb = b.Gross;
        int top = gb.Rooms.Max(r => r.Storey);
        var proom = gb.Rooms.Where(r => r.Storey == top).OrderByDescending(r => r.Rect.Area).First();
        var pp = Cellish(gb, proom, top);
        var sense = new ZombieSim.PlayerSense { Pos = new Vector3(pp.X, gb.StoreyY[top], pp.Y), NoiseRadius = 30, SightRadius = 25, Valid = true, House = hb, Bunker = -1 };
        var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8)); var rnd = new Random(150); var r2 = new Rng(150);
        for (int k = 0; k < 150; k++)
        {
            float a = r2.Range(0, MathF.Tau), d = r2.Range(25, 45);
            int i = sim.Spawn(b.Center.X + MathF.Cos(a) * d, b.Center.Y + MathF.Sin(a) * d, rnd, ZState.Chase);
            sim.BloodMark[i] = 1;
        }
        var times = new List<double>(6000); long al = 0; int inside = 0, upstairs = 0, maxInside = 0;
        for (int t = 0; t < 60 * 70; t++)
        {
            long q0 = GC.GetAllocatedBytesForCurrentThread();
            sw.Restart(); sim.Update(1f / 60f, sense, rnd); sw.Stop();
            if (t > 60) { times.Add(sw.Elapsed.TotalMilliseconds); al += GC.GetAllocatedBytesForCurrentThread() - q0; }
            if (t % 60 == 0)
            {
                inside = 0; upstairs = 0;
                for (int i = 0; i < ZombieSim.Capacity; i++) if (sim.State[i] != ZState.Free && sim.House[i] == hb) { inside++; if (sim.Storey[i] == top) upstairs++; }
                maxInside = Math.Max(maxInside, inside);
            }
        }
        times.Sort();
        double avg = times.Average(), p99 = times[(int)(times.Count * 0.99)], mx = times[^1];
        if (buildAlloc != 0) problems.Add($"Feldaufbau belegt {buildAlloc} B");
        if (al != 0) problems.Add($"Sturm belegt {al} B");
        if (maxInside < 50) problems.Add($"nur {maxInside} drinnen");
        if (upstairs == 0) problems.Add("keiner oben beim Spieler");
        // Cloud ≈ 3× langsamer als der Referenz-PC: L8 KI Ø 1,2 / p99 1,8 ms am PC → hier großzügig 3,6 / 5,4 ms
        if (avg > 3.6 || p99 > 5.4) problems.Add("über dem KI-Budget (Cloud ×3)");
        Check("Großbauten Leistung: Feldaufbau je Ziel, Schritt je Figur, 150 Hordenzombies stürmen eine Schule (ein Feld je Gebäude)", problems.Count == 0,
            string.Format(De, "Feld neu: Ø {0:0} µs, schlimmster {1:0} µs ({2}), {3} Felder, {4} B; Schritt Ø {5:0.00} µs; Sturm 150 auf {6} ({7}×{8}×{9}): Ø {10:0.000}, p99 {11:0.000}, Max {12:0.000} ms, drinnen max {13}, am Ende oben {14}, Belegung {16} B",
                sum / builds, worst, worstAt, builds, buildAlloc, stepUs, b.Kind, gb.W, gb.D, gb.StoreyY.Length, avg, p99, mx, maxInside, upstairs, 0, al)
            + (problems.Count > 0 ? " · FEHLER: " + string.Join(", ", problems) : ""));
    }

    /// <summary>Mitte einer Bodenzelle nahe der Raummitte.</summary>
    private static Vector2 Cellish(GrossbauDaten g, SleepRoom r, int s)
    {
        var c = r.Rect.GetCenter();
        for (int rad = 0; rad < 8; rad++)
            for (int dz = -rad; dz <= rad; dz++)
                for (int dx = -rad; dx <= rad; dx++)
                {
                    float x = MathF.Floor(c.X) + dx + 0.5f, z = MathF.Floor(c.Y) + dz + 0.5f;
                    if (OnWalk(g, x, z, s, false)) return new Vector2(x, z);
                }
        return c;
    }
}
