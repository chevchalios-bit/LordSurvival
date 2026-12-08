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
            var sense = new ZombieSim.PlayerSense { Pos = new Vector3(tgt.X, g.StoreyY[0], tgt.Y), NoiseRadius = 30, SightRadius = 25, Valid = true, House = h, Sheltered = false };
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
            var sOut = new ZombieSim.PlayerSense { Pos = new Vector3(outside.X, w.Height(outside.X, outside.Y), outside.Y), NoiseRadius = 40, SightRadius = 25, Valid = true, House = -1 };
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
