using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.Save;
using LordSurvival.Vfx;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Master 10g (Lord 7.12.): Blutmond nur mit Hordenzombies, reguläre Zombies ruhen; Stufenleiter, Wellen, Gruppenstufe, Leistung.</summary>
public static partial class TestRunner
{
    private static void BloodMoonHordeRules()
    {
        var problems = new List<string>();
        // Stufenleiter: aufsteigend, gleichzeitig 8 bei Stufe 1, wächst, nur Hordengruppen, ab 60 endlose letzte Welle
        var st = BloodMoon.S.Stages;
        bool ladder = BloodMoon.MaxAlive(1) == 8 && BloodMoon.StageFor(1).Stage == 1 && BloodMoon.StageFor(99).Stage == 90 && BloodMoon.StageFor(9999).Stage == st[^1].Stage;
        for (int k = 1; k < st.Length; k++) ladder &= st[k].Stage > st[k - 1].Stage && st[k].Waves[0].MaxAlive >= st[k - 1].Waves[0].MaxAlive;
        bool groups = st.All(s => s.Waves.All(w => w.Group.StartsWith("horde_") && BloodMoon.S.Groups.Any(g => g.Name == w.Group)));
        bool endless = st.All(s => s.Waves[^1].Endless == (s.Stage >= 60) && s.Waves.Take(s.Waves.Length - 1).All(w => !w.Endless));
        if (!ladder) problems.Add("Stufenleiter");
        if (!groups) problems.Add("Wellen mit Nicht-Hordengruppe");
        if (!endless) problems.Add("endlose Welle");
        // Gruppenstufe im Koop wie im Vorbild: 204, 91, 80, 60, 30, 5, 2, 1 → 279
        int party = BloodMoon.PartyLevel(new[] { 91, 1, 204, 30, 80, 5, 60, 2 });
        if (party != 279 || BloodMoon.PartyLevel(new[] { 40 }) != 40) problems.Add($"Gruppenstufe Koop {party}");

        // Nacht durchspielen (Stufe ~30, zwei Spieler): Wellen nacheinander, gleichzeitig ≤ Welle × Spieler, Pausen, nach der letzten Welle Ruhe
        ulong seed = 0xB10D;
        var s0 = new BloodMoonState();
        BloodMoon.Tick(s0, seed, 0, 0, 0, 0, 0, out _);
        int night = s0.NextDay;
        double t = BloodMoon.NightOf(night).start + 0.5;
        var ev = BloodMoon.Tick(s0, seed, t, 0, 25, 160, 4, out int sp, 0.5f, 2);
        int gl = s0.GroupLevel; var stage = BloodMoon.StageFor(gl);
        int cap = stage.Waves[0].MaxAlive * 2;
        bool start = ev == BloodMoon.Event.Start && s0.Players == 2 && sp == Math.Min(cap, stage.Waves[0].Num * 2);
        int alive = sp, maxAlive = alive, pauses = 0, wavesSeen = 1, lastWave = 1; bool pauseSpawn = false;
        var rnd = new Random(3);
        var groupSeq = new List<string> { BloodMoon.CurrentGroup(s0).Name };
        for (int step = 0; step < 20000 && s0.ActiveDay >= 0; step++)
        {
            t += 0.05;                                  // 3 Spielsekunden je Takt, Takt 0,5 s
            alive -= Math.Min(alive, rnd.Next(0, 4));
            bool inPause = s0.PauseLeft > 0;
            ev = BloodMoon.Tick(s0, seed, t, alive, 25, 160, 4, out sp, 0.5f, 2);
            if (ev == BloodMoon.Event.End) break;
            if (inPause && s0.PauseLeft > 0 && sp > 0) pauseSpawn = true;
            alive += sp; maxAlive = Math.Max(maxAlive, alive);
            if (s0.Wave != lastWave) { lastWave = s0.Wave; if (s0.Wave <= stage.Waves.Length) { wavesSeen++; groupSeq.Add(BloodMoon.CurrentGroup(s0).Name); } pauses++; }
        }
        bool allWaves = wavesSeen == stage.Waves.Length && s0.Wave == stage.Waves.Length + 1;
        if (!start) problems.Add($"Beginn (gespawnt {sp}, Spieler {s0.Players})");
        if (maxAlive > Math.Min(BloodMoon.S.AliveMax, cap)) problems.Add($"gleichzeitig {maxAlive} > {cap}");
        if (!allWaves || pauseSpawn || pauses < stage.Waves.Length - 1) problems.Add($"Wellen {wavesSeen}/{stage.Waves.Length}, Pausen {pauses}, Spawn in Pause {pauseSpawn}");

        // Einstellung „Hordenzombies je Spieler“ (Lord 8.12.): Standard 64 (Lord 8.12.), höchste Stufe 150; 8 begrenzt auf 8 je Spieler
        int keepEc = BloodMoon.EnemyCount;
        bool defOk = keepEc == 64 && BloodMoon.EnemyCountSteps[^1] == 150 && BloodMoon.MaxAlive(gl, 2) == Math.Min(BloodMoon.S.AliveMax, Math.Min(64, stage.Waves.Max(w => w.MaxAlive)) * 2)
                     && BloodMoon.MaxAlive(200, 1) == 64;
        BloodMoon.EnemyCount = 8;
        var s8 = new BloodMoonState(); BloodMoon.Tick(s8, seed, 0, 0, 0, 0, 0, out _);
        BloodMoon.Tick(s8, seed, BloodMoon.NightOf(s8.NextDay).start + 0.5, 0, 25, 160, 4, out int sp8, 0.5f, 2);
        int max8 = BloodMoon.MaxAlive(gl, 2);
        BloodMoon.EnemyCount = keepEc;
        if (!defOk || sp8 != 16 || max8 != 16) problems.Add($"Einstellung je Spieler (Standard {keepEc} unverändert {defOk}, 8 → {sp8}/{max8})");
        // Reguläre Zombies ruhen: kein Schritt, keine Wahrnehmung; Treffer oder Nähe weckt; nah Jagende bleiben wach; Ende weckt alle
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        var city = w.Settlements.First(x => x.Type == SettlementType.City);
        var r = new Rng(9);
        while (sim.Active < 400)
        {
            float a = r.Range(0, MathF.Tau), d = r.Range(5, city.CoreRadius);
            float x = city.Pos.X + MathF.Cos(a) * d, z = city.Pos.Y + MathF.Sin(a) * d;
            if (!w.Obstacles.Inside(x, z, 0.5f)) sim.Spawn(x, z, rnd, ZState.Wander);
        }
        var pl = new Vector3(city.Pos.X, w.Height(city.Pos.X, city.Pos.Y), city.Pos.Y);
        int chaser = -1;
        for (int i = 0; i < ZombieSim.Capacity && chaser < 0; i++)
            if (sim.State[i] != ZState.Free && new Vector2(sim.X[i] - pl.X, sim.Z[i] - pl.Z).Length() is > 6f and < 20f) chaser = i;
        if (chaser >= 0) sim.State[chaser] = ZState.Chase;
        int recsBefore = sim.Active;
        int rested = sim.RestRegulars();
        var sense = new ZombieSim.PlayerSense { Pos = pl, NoiseRadius = 60, SightRadius = 45, Valid = true };
        var x0 = new float[ZombieSim.Capacity]; Array.Copy(sim.X, x0, ZombieSim.Capacity);
        for (int k = 0; k < 120; k++) sim.Update(1f / 60f, sense, rnd);
        int moved = 0, chasing = 0;
        for (int i = 0; i < ZombieSim.Capacity; i++)
        {
            if (sim.State[i] == ZState.Free) continue;
            if (sim.Rest[i] == 1 && MathF.Abs(sim.X[i] - x0[i]) > 1e-4f) moved++;
            if (sim.Rest[i] == 1 && sim.State[i] == ZState.Chase && i != chaser) chasing++;   // der Jäger behält seinen Zustand für 4 Uhr
        }
        bool keptAwake = chaser < 0 || sim.Rest[chaser] == 1;   // Nachtrag I: auch nah Jagende sind aus
        int target = -1;
        for (int i = 0; i < ZombieSim.Capacity && target < 0; i++) if (sim.Rest[i] == 1) target = i;
        // Abgeschaltete (Lord 8.12.): nicht treffbar, auch nicht im Nahkampfkegel, hören nichts, keine Wache durch Nähe, nicht sichtbar
        float hp0 = sim.Hp[target];
        var rk = sim.Hit(target, HitZone.Chest, LordSurvival.Vfx.WoundType.Blunt, 10f, new Vector3(1, 0, 0), rnd);
        var eye = new Vector3(sim.X[target] - 1.2f, sim.Y[target] + 1.6f, sim.Z[target]);
        var sense2 = sense; sense2.Pos = new Vector3(eye.X, sim.Y[target], eye.Z);
        sim.Update(1f / 60f, sense2, rnd);
        int cone = sim.HitCone(eye, new Vector3(1, 0, 0), 2.4f, 0.55f, 10f, 0.15f);
        sim.Noise(new Vector3(sim.X[target], 0, sim.Z[target]), 50f);
        bool offOk = rk == ReactKind.None && sim.Hp[target] == hp0 && cone != target && sim.Rest[target] == 1 && sim.State[target] != ZState.Investigate;
        int visibleRegular = 0, visibleBefore = recsBefore;
        for (int i = 0; i < ZombieSim.Capacity; i++) if (sim.State[i] != ZState.Free && sim.BloodMark[i] == 0 && !sim.Off(i) && sim.Rest[i] != 2) visibleRegular++;
        // Laden mitten in der Nacht (Ober-QS 10g Änderung 2): ruhend und wach bleiben erhalten, RestRegulars legt Geweckte nicht wieder still
        var recs = new List<ZombieRec>();
        for (int i = 0; i < ZombieSim.Capacity; i++) if (sim.State[i] != ZState.Free) recs.Add(new ZombieRec { X = sim.X[i], Z = sim.Z[i], St = (int)ZState.Idle, Hid = -1, Rs = sim.Rest[i] });
        var json = System.Text.Json.JsonSerializer.Serialize(recs, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
        var back = System.Text.Json.JsonSerializer.Deserialize<List<ZombieRec>>(json, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
        var sim2 = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        int awakeSaved = recs.Count(z => z.Rs == 2), restSaved = recs.Count(z => z.Rs == 1), loadBad = 0;
        var idx = new List<int>();
        foreach (var z in back) { int i = sim2.Spawn(z.X, z.Z, rnd, (ZState)z.St, z.Hid); sim2.Rest[i] = (byte)z.Rs; idx.Add(i); }
        sim2.RestRegulars();
        for (int k = 0; k < idx.Count; k++) if (sim2.Rest[idx[k]] != recs[k].Rs) loadBad++;
        if (awakeSaved != 0 || restSaved < 300 || loadBad > 0) problems.Add($"Laden in der Nacht (wach {awakeSaved}, ruhend {restSaved}, abweichend {loadBad})");
        sim.WakeRested();
        bool endWakes = Enumerable.Range(0, ZombieSim.Capacity).All(i => sim.Rest[i] == 0);
        int visibleAfter = 0;
        for (int i = 0; i < ZombieSim.Capacity; i++) if (sim.State[i] != ZState.Free && !sim.Off(i)) visibleAfter++;
        if (rested != 400 || moved > 0 || chasing > 0) problems.Add($"Ruhe (stillgelegt {rested}, bewegt {moved}, jagen {chasing})");
        if (!keptAwake) problems.Add("nah Jagender blieb an (Nachtrag I: ohne Ausnahme)");
        if (!offOk || visibleRegular != 0 || !endWakes || visibleAfter != visibleBefore) problems.Add($"Abschalten (unberührbar {offOk}, sichtbar nachts {visibleRegular}, Ende {endWakes}, sichtbar danach {visibleAfter}/{visibleBefore})");
        Check("Blutmond 10g: nur Hordenzombies (Gruppen je Stufe), Wellen mit Pause, gleichzeitig je Spieler, Koop-Gruppenstufe, reguläre ruhen", problems.Count == 0,
            problems.Count == 0 ? string.Format(De, "Stufe {0} (2 Spieler): {1} Wellen {2}, gleichzeitig bis {3}/{4}; Koop 279; Einstellung Standard 64 (Stufe 200 → 64), 8 je Spieler → 16 bei 2 Spielern; {5} von 400 Ortszombies abgeschaltet (0 sichtbar, 0 bewegt, nicht treffbar, hören nichts), um 4 Uhr wieder alle 400 da, Laden erhält abgeschaltet/wach",
                gl, stage.Waves.Length, string.Join("→", groupSeq), maxAlive, cap, rested) : string.Join("; ", problems));
    }

    /// <summary>KI-Kosten der Hordennacht (L8): N jagende Hordenzombies nah am Spieler plus 1.500 Ortszombies, die ruhen bzw. (vorher) normal laufen.</summary>
    private static void BloodMoonHordeLoad()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var city = w.Settlements.First(x => x.Type == SettlementType.City);
        var pl = new Vector3(city.Pos.X, w.Height(city.Pos.X, city.Pos.Y), city.Pos.Y);
        var sense = new ZombieSim.PlayerSense { Pos = pl, NoiseRadius = 30, SightRadius = 25, Valid = true };
        int[] ns = { 100, 150, 200, 300, 400 };
        var rows = new List<string>();
        double avg150 = 0, p99150 = 0, before150 = 0, full150 = 0; long alloc = 0, al150;
        foreach (int mode in new[] { 0, 1, 2 })   // 0 vorher, 1 Ruhemodus, 2 Ruhemodus + vereinfachte Horden-KI
            foreach (int n in ns)
            {
                bool rest = mode >= 1;
                var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8)) { BloodSimple = mode == 2 };
                var rnd = new Random(n);
                var r = new Rng((ulong)n);
                while (sim.Active < 1500)
                {
                    float a = r.Range(0, MathF.Tau), d = r.Range(60, 900);
                    float x = city.Pos.X + MathF.Cos(a) * d, z = city.Pos.Y + MathF.Sin(a) * d;
                    if (MathF.Abs(x) < w.Half - 40 && MathF.Abs(z) < w.Half - 40 && !w.Obstacles.Inside(x, z, 0.5f)) sim.Spawn(x, z, rnd, ZState.Wander);
                }
                if (rest) sim.RestRegulars();
                for (int k = 0; k < n; k++)
                {
                    float a = r.Range(0, MathF.Tau), d = r.Range(BloodMoon.S.SpawnMinDistance, BloodMoon.S.SpawnMaxDistance);
                    int i = sim.Spawn(pl.X + MathF.Cos(a) * d, pl.Z + MathF.Sin(a) * d, rnd, ZState.Chase);
                    sim.BloodMark[i] = 1; sim.TX[i] = pl.X; sim.TZ[i] = pl.Z; sim.Timer[i] = 10f;
                }
                for (int t = 0; t < 90; t++) sim.Update(1f / 60f, sense, rnd);   // einschwingen, Horde rückt an
                // Code-QS P2 zu #49 (wie LP-10): bei 150 Median aus 3 Messblöcken, Einzelmessungen schwanken in der Cloud
                int reps = n == 150 ? 3 : 1;
                var avgs = new double[reps]; var p99s = new double[reps]; long al = 0;
                var times = new List<double>(400); var sw = new Stopwatch();
                for (int rep = 0; rep < reps; rep++)
                {
                    times.Clear();
                    long a0 = GC.GetAllocatedBytesForCurrentThread();
                    for (int t = 0; t < 300; t++) { sw.Restart(); sim.Update(1f / 60f, sense, rnd); sw.Stop(); times.Add(sw.Elapsed.TotalMilliseconds); }
                    al += GC.GetAllocatedBytesForCurrentThread() - a0;   // Messliste ist vorab angelegt
                    times.Sort();
                    avgs[rep] = times.Average(); p99s[rep] = times[(int)(times.Count * 0.99)];
                }
                Array.Sort(avgs); Array.Sort(p99s);
                double avg = avgs[reps / 2], p99 = p99s[reps / 2];
                rows.Add(string.Format(De, "{0} {1}: Ø {2:0.000}/p99 {3:0.000} ms, nah {4}", mode == 0 ? "vorher" : mode == 1 ? "Ruhe" : "einfach", n, avg, p99, sim.CountNear));
                if (n == 150) { if (mode == 2) { avg150 = avg; p99150 = p99; alloc = al; } else if (mode == 1) full150 = avg; else before150 = avg; }
            }
        // Vergleich vorher ↔ einfach bei 150 abwechselnd messen (Code-QS P2 8.12.: getrennte Läufe schwanken in der Cloud stärker als der Unterschied)
        {
            ZombieSim Make(int mode)
            {
                var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8)) { BloodSimple = mode == 2 };
                var rnd = new Random(150); var r = new Rng(150UL);
                while (sim.Active < 1500)
                {
                    float a = r.Range(0, MathF.Tau), d = r.Range(60, 900);
                    float x = city.Pos.X + MathF.Cos(a) * d, z = city.Pos.Y + MathF.Sin(a) * d;
                    if (MathF.Abs(x) < w.Half - 40 && MathF.Abs(z) < w.Half - 40 && !w.Obstacles.Inside(x, z, 0.5f)) sim.Spawn(x, z, rnd, ZState.Wander);
                }
                if (mode >= 1) sim.RestRegulars();
                for (int k = 0; k < 150; k++)
                {
                    float a = r.Range(0, MathF.Tau), d = r.Range(BloodMoon.S.SpawnMinDistance, BloodMoon.S.SpawnMaxDistance);
                    int i = sim.Spawn(pl.X + MathF.Cos(a) * d, pl.Z + MathF.Sin(a) * d, rnd, ZState.Chase);
                    sim.BloodMark[i] = 1; sim.TX[i] = pl.X; sim.TZ[i] = pl.Z; sim.Timer[i] = 10f;
                }
                for (int t = 0; t < 90; t++) sim.Update(1f / 60f, sense, rnd);
                return sim;
            }
            var sims = new[] { Make(0), Make(2) }; var rnds = new[] { new Random(1), new Random(2) };
            var blk = new double[2][] { new double[5], new double[5] }; var all = new List<double>(600); var sw2 = new Stopwatch();
            al150 = 0;
            for (int round = 0; round < 5; round++)
                for (int m = 0; m < 2; m++)
                {
                    double tot = 0; long q0 = GC.GetAllocatedBytesForCurrentThread();
                    for (int t = 0; t < 100; t++) { sw2.Restart(); sims[m].Update(1f / 60f, sense, rnds[m]); sw2.Stop(); tot += sw2.Elapsed.TotalMilliseconds; if (m == 1) all.Add(sw2.Elapsed.TotalMilliseconds); }
                    if (m == 1) al150 += GC.GetAllocatedBytesForCurrentThread() - q0;
                    blk[m][round] = tot / 100;
                }
            Array.Sort(blk[0]); Array.Sort(blk[1]); all.Sort();
            before150 = blk[0][2]; avg150 = blk[1][2]; p99150 = all[(int)(all.Count * 0.99)]; alloc = al150;
        }
        // L8-Budget KI (LEISTUNG.md): Ø 1,2 ms, p99 1,8 ms bei 150 Hordenzombies (Vorschlag Obergrenze); Ruhe muss günstiger sein als vorher
        Check("Blutmond 10g Leistung: 150 Hordenzombies + 1.500 ruhende Ortszombies im KI-Budget, Staffel 100–400", avg150 <= 1.2 && p99150 <= 1.8 && avg150 < before150 && alloc == 0,
            string.Format(De, "150 (Ruhe + einfache Horden-KI, abwechselnd gegen vorher, Median aus 5 × 100 Takten): Ø {0:0.000} ms, p99 {1:0.000} ms (nur Ruhe Ø {4:0.000}, vorher Ø {2:0.000}); Belegung {3} B in 500 Takten · ", avg150, p99150, before150, alloc, full150) + string.Join(" · ", rows));
    }

    /// <summary>Lord 8.12.: vereinfachte Horden-KI darf das Verhalten nicht sichtbar ändern: gleiche Ankunft am Spieler, Angriffe, kein Durchlaufen von Hindernissen.</summary>
    private static void BloodSimpleBehaviour()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var city = w.Settlements.First(x => x.Type == SettlementType.City);
        var pl = new Vector3(city.Pos.X, w.Height(city.Pos.X, city.Pos.Y), city.Pos.Y);
        var sense = new ZombieSim.PlayerSense { Pos = pl, NoiseRadius = 30, SightRadius = 25, Valid = true };
        var res = new (double meanArrive, int arrived, int attacks, int inside, int fast)[2];
        for (int mode = 0; mode < 2; mode++)
        {
            var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8)) { BloodSimple = mode == 1 };
            var rnd = new Random(21); var r = new Rng(21);
            var ids = new List<int>();
            while (ids.Count < 80)
            {
                float a = r.Range(0, MathF.Tau), d = r.Range(38, 60);
                float x = pl.X + MathF.Cos(a) * d, z = pl.Z + MathF.Sin(a) * d;
                if (w.Obstacles.Inside(x, z, 0.5f)) continue;
                int i = sim.Spawn(x, z, rnd, ZState.Chase); sim.BloodMark[i] = 1; ids.Add(i);
            }
            var arrive = new double[ZombieSim.Capacity]; int attacks = 0, inside = 0;
            for (int t = 0; t < 60 * 40; t++)
            {
                sim.Update(1f / 60f, sense, rnd);
                attacks += sim.Attacks.Count;
                foreach (int i in ids)
                {
                    if (arrive[i] == 0 && new Vector2(sim.X[i] - pl.X, sim.Z[i] - pl.Z).Length() < 3f) arrive[i] = t / 60.0;
                    if (sim.House[i] < 0 && w.Obstacles.Inside(sim.X[i], sim.Z[i], -0.15f)) inside++;
                }
            }
            var got = ids.Where(i => arrive[i] > 0).ToList();
            res[mode] = (got.Count > 0 ? got.Average(i => arrive[i]) : 999, got.Count, attacks, inside, sim.BloodFastSteps);
        }
        var (a0, n0, k0, in0, _) = res[0]; var (a1, n1, k1, in1, f1) = res[1];
        bool ok = n1 >= n0 - 2 && Math.Abs(a1 - a0) <= Math.Max(1.0, a0 * 0.1) && k1 >= k0 * 0.8 && in1 <= in0 && f1 > 0;
        Check("Blutmond: vereinfachte Horden-KI verhält sich wie die volle (Ankunft, Angriffe, Hindernisse)", ok,
            string.Format(De, "voll: {0} von 80 angekommen nach Ø {1:0.0} s, {2} Angriffe, in Hindernis {3}; einfach: {4} nach Ø {5:0.0} s, {6} Angriffe, in Hindernis {7}, vereinfachte Takte {8}",
                n0, a0, k0, in0, n1, a1, k1, in1, f1));
    }

    /// <summary>P2 Leistungsprüfer 8.12.: KI-Spitzen bei 600 Jägern im dichten Pulk am Spieler. Vergleicht Gedränge ohne und mit Nachbargrenze.</summary>
    private static void BloodCrowdSpikes()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var city = w.Settlements.First(x => x.Type == SettlementType.City);
        var pl = new Vector3(city.Pos.X, w.Height(city.Pos.X, city.Pos.Y), city.Pos.Y);
        var sense = new ZombieSim.PlayerSense { Pos = pl, NoiseRadius = 30, SightRadius = 25, Valid = true };
        const int M = 3;
        var row = new string[M]; double[] p99 = new double[M], mx = new double[M]; int[] cell = new int[M], overlap = new int[M];
        // Zeile 0 = Gedränge vor #46 (2 m, alle Nachbarn, Schub 0,5), Zeile 1 = #46 (Schub 1), Zeile 2 = Spiel seit LP-14 (Schub 0,75)
        float[] cells = { 2f, 1f, 1f }; int[] caps = { 0, 24, 24 }; float[] push = { 0.5f, 1f, 0.75f };
        for (int mode = 0; mode < M; mode++)
        {
            var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8)) { SepCap = caps[mode], HashCell = cells[mode], SepPush = push[mode] };
            var rnd = new Random(600); var r = new Rng(600);
            for (int k = 0; k < 600; k++)
            {
                float a = r.Range(0, MathF.Tau), d = r.Range(38, 60);
                int i = sim.Spawn(pl.X + MathF.Cos(a) * d, pl.Z + MathF.Sin(a) * d, rnd, ZState.Chase);
                sim.BloodMark[i] = 1;
            }
            var times = new List<double>(4000); var sw = new Stopwatch();
            for (int t = 0; t < 60 * 50; t++)
            {
                sw.Restart(); sim.Update(1f / 60f, sense, rnd); sw.Stop();
                if (t >= 60 * 15) { times.Add(sw.Elapsed.TotalMilliseconds); cell[mode] = Math.Max(cell[mode], sim.MaxCell); }
            }
            // Gedränge-Güte: Paare, die sich am Ende stark überlappen (< 0,3 m)
            var near = new List<int>();
            for (int i = 0; i < ZombieSim.Capacity; i++) if (sim.State[i] != ZState.Free && new Vector2(sim.X[i] - pl.X, sim.Z[i] - pl.Z).Length() < 12f) near.Add(i);
            foreach (int a in near) foreach (int b in near) if (a < b && new Vector2(sim.X[a] - sim.X[b], sim.Z[a] - sim.Z[b]).LengthSquared() < 0.09f) overlap[mode]++;
            times.Sort();
            p99[mode] = times[(int)(times.Count * 0.99)]; mx[mode] = times[^1];
            row[mode] = string.Format(De, "{0}: Ø {1:0.000}, p99 {2:0.000}, p99,9 {3:0.000}, Max {4:0.000} ms, größte Zelle {5}, nah {6}, Überlappungen < 0,3 m {7}",
                $"Zelle {cells[mode]} m, Grenze {caps[mode]}, Schub {push[mode]}", times.Average(), p99[mode], times[(int)(times.Count * 0.999)], mx[mode], cell[mode], near.Count, overlap[mode]);
        }
        // Spiel = Zeile 2. Cloud-CPU ist etwa 3× langsamer als der Referenz-PC: Maßstab ist der Gewinn gegen vorher (Zeile 0).
        // Sperrklinke Überlappungen (Ober-QS P1-1 zu #46, LP-14): nie mehr als vorher und nie über 169 (Stand vor #46).
        bool ok = p99[2] <= p99[0] * 0.7 && overlap[2] <= overlap[0] && overlap[2] <= 169;
        Check("Blutmond: 600 Jäger im Pulk ohne KI-Spitzen (Gedränge mit Nachbargrenze)", ok, string.Join(" · ", row));
    }

    /// <summary>LP-14: PushOut sucht nur noch in den Zellen, die der Kreis berührt. Ergebnis muss dem Suchen in allen Zellen im Umkreis gleichen.</summary>
    private static void ObstaclePushOutCells()
    {
        var g = new StaticGrid(16f); var all = new StaticGrid(16f) { PushMargin = 40f }; var r = new Rng(14);
        for (int k = 0; k < 400; k++)
        {
            float x = r.Range(-100, 100), z = r.Range(-100, 100), w = r.Range(0.2f, k % 20 == 0 ? 14f : 4f), d = r.Range(0.2f, 4f);
            float y0 = r.Range(-1f, 1f), y1 = r.Range(2f, 4f);
            g.Add(new Rect2(x, z, w, d), y0, y1); all.Add(new Rect2(x, z, w, d), y0, y1);
        }
        int missed = 0, differ = 0, moved = 0, n = 20000; const float rad = 0.35f;
        for (int k = 0; k < n; k++)
        {
            float x = r.Range(-110, 110), z = r.Range(-110, 110), y = r.Range(-1f, 1.5f);
            // Erwartung ohne Raster: berührt der Kreis irgendeine Box in Körperhöhe?
            bool touch = false;
            foreach (var b in g.Boxes)
            {
                if (y + 1.6f < b.Y0 || y > b.Y1 - 0.3f) continue;
                float px = Math.Clamp(x, b.X0, b.X1), pz = Math.Clamp(z, b.Z0, b.Z1);
                if ((x - px) * (x - px) + (z - pz) * (z - pz) < rad * rad) { touch = true; break; }
            }
            float nx = x, nz = z, ax = x, az = z;
            bool m = g.PushOut(ref nx, ref nz, rad, y, out int hit);
            all.PushOut(ref ax, ref az, rad, y, out _);
            if (m) moved++;
            if (touch != m || (m && hit < 0)) missed++;
            // gleiche Endlage wie mit allen Zellen (Reihenfolge kann bei doppelt eingetragenen Boxen minimal abweichen)
            if (MathF.Abs(nx - ax) > 0.02f || MathF.Abs(nz - az) > 0.02f) differ++;
        }
        Check("Hindernisse: Herausschieben prüft nur berührte Zellen und übersieht keine Box (LP-14)", missed == 0 && differ <= n / 1000 && moved > 500,
            $"{n} Kreise, verschoben {moved}, übersehen {missed}, Endlage anders als mit allen Zellen {differ}");
    }
}
