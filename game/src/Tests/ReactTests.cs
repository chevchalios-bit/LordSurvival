using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.Vfx;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Master v18 10f / Board M1-16c: Trefferreaktionen (wanken, stolpern, fallen, aufstehen, kriechen, einhändig).</summary>
public static partial class TestRunner
{
    private static (WorldGen w, ZombieSim sim, Vector2 at) ReactWorld()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        // freie, ebene Stelle in der Wildnis (kein Haus, kein Hindernis, kein Wasser)
        var r = new Rng(77);
        for (int k = 0; k < 20000; k++)
        {
            var p = new Vector2(r.Range(-900, 900), r.Range(-900, 900));
            bool ok = true;
            for (int a = 0; a < 8 && ok; a++)
            {
                var q = p + new Vector2(MathF.Cos(a * 0.785f), MathF.Sin(a * 0.785f)) * 9f;
                ok = !w.Obstacles.Inside(q.X, q.Y, 1f) && w.HouseAt(q.X, w.Height(q.X, q.Y) + 0.5f, q.Y) < 0 && (!w.HasWater || w.WaterDepth(q.X, q.Y) <= 0f)
                     && MathF.Abs(w.Height(q.X, q.Y) - w.Height(p.X, p.Y)) < 1.2f;
            }
            if (ok && !w.Obstacles.Inside(p.X, p.Y, 1f)) return (w, sim, p);
        }
        throw new Exception("keine freie Stelle gefunden");
    }

    private struct ReactTrace { public ReactKind Kind; public float PitchPeak, RollPeak, Moved, DownTime, Back; public bool Fell, Recovered; }

    /// <summary>Ein Zombie, ein Treffer von vorn, 4 s Verlauf mitschreiben.</summary>
    private static ReactTrace TraceHit(ZombieSim sim, Vector2 at, HitZone zone, WoundType wt, float dmg, int seed, float hpAfter = 70f)
    {
        sim.Clear();
        var rnd = new Random(seed);
        int i = sim.Spawn(at.X, at.Y, rnd);
        sim.Heading[i] = 0f;                       // blickt nach +Z
        sim.Hp[i] = hpAfter;
        var sense = new ZombieSim.PlayerSense { Pos = new Vector3(at.X, sim.Y[i], at.Y + 2.5f), Valid = false };
        var start = new Vector2(sim.X[i], sim.Z[i]);
        var t = new ReactTrace { Kind = sim.Hit(i, zone, wt, dmg, new Vector3(0, 0, -1), rnd) };   // Schlag von vorn (Richtung −Z)
        for (int k = 0; k < 60 * 8; k++)
        {
            sim.Update(1f / 60f, sense, rnd);
            sim.State[i] = ZState.Idle; sim.Timer[i] = 99f;   // nicht von selbst loslaufen
            t.PitchPeak = MathF.Max(t.PitchPeak, MathF.Abs(sim.LeanPitch[i]));
            t.RollPeak = MathF.Max(t.RollPeak, MathF.Abs(sim.LeanRoll[i]));
            if (sim.React[i] == ReactKind.Down) { t.Fell = true; t.DownTime += 1f / 60f; }
            if (k == 20) t.Back = start.Y - sim.Z[i];   // + = vom Schläger weg (nach −Z)
        }
        t.Moved = new Vector2(sim.X[i], sim.Z[i]).DistanceTo(start);
        t.Recovered = sim.React[i] == ReactKind.None;
        return t;
    }

    private static void HitReactionTest()
    {
        var (w, sim, at) = ReactWorld();
        // Abnahme 10f: derselbe Zombie an Kopf, Rumpf und Bein (gleicher Schlag): drei sichtbar verschiedene Reaktionen
        var head = TraceHit(sim, at, HitZone.Head, WoundType.Blunt, 35f, 3);
        var chest = TraceHit(sim, at, HitZone.Chest, WoundType.Blunt, 35f, 3);
        var leg = TraceHit(sim, at, HitZone.LegR, WoundType.Blunt, 35f, 3);
        string Fmt(string n, ReactTrace r) => string.Format(De, "{0} {1}: Neigung {2:0.00}/{3:0.00} rad, {4:0.00} m weg{5}", n, r.Kind, r.PitchPeak, r.RollPeak, r.Moved, r.Fell ? string.Format(De, ", lag {0:0.0} s", r.DownTime) : "");
        // verschieden = andere Reaktionsart oder deutlich andere Neigung/Strecke; Kopf schnellt stärker zurück als der Rumpf
        static bool Differ(ReactTrace a, ReactTrace b) => a.Kind != b.Kind || MathF.Abs(a.PitchPeak - b.PitchPeak) > 0.08f || MathF.Abs(a.RollPeak - b.RollPeak) > 0.08f || MathF.Abs(a.Moved - b.Moved) > 0.25f;
        bool distinct = Differ(head, chest) && Differ(head, leg) && Differ(chest, leg) && head.PitchPeak >= chest.PitchPeak && head.PitchPeak > 0.15f;
        Check("Trefferreaktion Kopf/Rumpf/Bein unterscheiden sich (10f Abnahme)", distinct && head.Recovered && chest.Recovered,
            Fmt("Kopf", head) + "; " + Fmt("Rumpf", chest) + "; " + Fmt("Bein", leg));

        // Richtung: Schlag von vorn kippt nach hinten und treibt vom Schläger weg
        var hard = TraceHit(sim, at, HitZone.Chest, WoundType.Blunt, 45f, 1, 100f);
        for (int seed = 2; seed < 40 && hard.Kind != ReactKind.Stagger; seed++) hard = TraceHit(sim, at, HitZone.Chest, WoundType.Blunt, 45f, seed, 100f);
        Check("Trefferreaktion Richtung: kippt und stolpert vom Schlag weg", hard.Kind == ReactKind.Stagger && hard.Back > 0.15f && hard.PitchPeak > 0.15f,
            string.Format(De, "{0}, nach 0,33 s {1:0.00} m zurück, Neigung {2:0.00} rad", hard.Kind, hard.Back, hard.PitchPeak));

        // Fallen und wieder aufstehen; Explosion wirft immer um
        var down = TraceHit(sim, at, HitZone.LegL, WoundType.Blunt, 60f, 1, 20f);
        var boom = TraceHit(sim, at, HitZone.Chest, WoundType.Explosion, 40f, 2);
        Check("Trefferreaktion Fallen, Liegen, Aufstehen", down.Kind == ReactKind.Down && down.DownTime is > 1.5f and < 3.4f && down.Recovered
            && boom.Kind == ReactKind.Down && boom.Recovered,
            string.Format(De, "Bein schwer: {0}, lag {1:0.0} s, wieder auf: {2}; Explosion: {3}, lag {4:0.0} s, wieder auf: {5}", down.Kind, down.DownTime, down.Recovered ? "ja" : "nein", boom.Kind, boom.DownTime, boom.Recovered ? "ja" : "nein"));

        // Folgen für das Verhalten: ohne Bein kriechen, ohne Arm einhändig
        sim.Clear();
        var rnd = new Random(9);
        int lost = 0;
        sim.LostMask = _ => lost;
        int z = sim.Spawn(at.X, at.Y, rnd);
        var target = new Vector3(at.X, sim.Y[z], at.Y + 7f);
        var sense = new ZombieSim.PlayerSense { Pos = target, NoiseRadius = 30f, SightRadius = 40f, Valid = true };
        for (int k = 0; k < 30; k++) sim.Update(1f / 60f, sense, rnd);
        lost = 1 << VfxGore.ShinL;
        var kind = sim.Hit(z, HitZone.LegL, WoundType.Blade, 50f, new Vector3(0, 0, -1), rnd);
        bool fell = kind == ReactKind.Down;
        for (int k = 0; k < 60 * 4; k++) sim.Update(1f / 60f, sense, rnd);   // liegt bis 3,2 s, dann kriecht er
        var p0 = new Vector2(sim.X[z], sim.Z[z]);
        for (int k = 0; k < 60 * 3; k++) sim.Update(1f / 60f, sense, rnd);
        float crawl = new Vector2(sim.X[z], sim.Z[z]).DistanceTo(p0) / 3f;
        bool crawling = sim.React[z] == ReactKind.None && (sim.Maimed[z] & ZombieSim.MaimCrawl) != 0 && crawl > 0.1f && crawl <= ZombieSim.CrawlSpeed + 0.02f;

        // Arm ab: Angriffe schwächer und seltener
        sim.Clear(); lost = 0;
        int a = sim.Spawn(at.X, at.Y, rnd);
        var close = new ZombieSim.PlayerSense { Pos = new Vector3(at.X, sim.Y[a] + 0f, at.Y + 1.0f), NoiseRadius = 30f, SightRadius = 40f, Valid = true };
        float full = 0, one = 0; int nFull = 0, nOne = 0;
        for (int k = 0; k < 60 * 6; k++) { sim.Update(1f / 60f, close, rnd); foreach (var at2 in sim.Attacks) { full += at2.Damage; nFull++; } sim.X[a] = at.X; sim.Z[a] = at.Y; }
        lost = 1 << VfxGore.LowerArmR;
        sim.UpdateMaim(a);
        for (int k = 0; k < 60 * 6; k++) { sim.Update(1f / 60f, close, rnd); foreach (var at2 in sim.Attacks) { one += at2.Damage; nOne++; } sim.X[a] = at.X; sim.Z[a] = at.Y; }
        // Gore-Maske nach dem Laden leer: Gliedverlust bleibt trotzdem (Maimed wird gespeichert, wächst nie nach)
        lost = 0; sim.UpdateMaim(a);
        bool kept = (sim.Maimed[a] & ZombieSim.MaimOneArm) != 0;
        // Treffer unterbricht den Angriff: nach dem Wanken kein Schlag, solange die Reaktion läuft
        sim.Clear();
        int b = sim.Spawn(at.X, at.Y, rnd);
        int blocked = 0; float reactT = 0;
        for (int k = 0; k < 60; k++) { sim.Update(1f / 60f, close, rnd); sim.X[b] = at.X; sim.Z[b] = at.Y; }
        sim.AttackCd[b] = 1.0f;                                   // mitten im Angriff
        sim.Hit(b, HitZone.Chest, WoundType.Bullet, 20f, new Vector3(0, 0, -1), rnd);
        bool cut = sim.AttackCd[b] <= 0.2f;
        while (sim.React[b] != ReactKind.None && reactT < 2f) { sim.Update(1f / 60f, close, rnd); reactT += 1f / 60f; if (sim.React[b] != ReactKind.None) blocked += sim.Attacks.Count; sim.X[b] = at.X; sim.Z[b] = at.Y; }
        Check("Treffer unterbricht den Angriff, Gliedverlust bleibt erhalten (Code-QS P2)", cut && blocked == 0 && reactT > 0.2f && kept,
            string.Format(De, "Angriffssperre auf ≤ 0,2 s gekürzt: {0}, Schläge während {1:0.00} s Wanken: {2}; einhändig nach leerer Gore-Maske: {3}", cut ? "ja" : "nein", reactT, blocked, kept ? "ja" : "nein"));
        sim.LostMask = null;
        Check("Gliedverlust: ohne Bein kriechen, ohne Arm einhändig (10f)", fell && crawling && nOne > 0 && nFull > 0 && one < full * 0.6f,
            string.Format(De, "Bein ab: {0}, kriecht {1:0.00} m/s (max {2:0.00}); Arm ab: {3} Schläge {4:0} Schaden statt {5} Schläge {6:0} in 6 s",
                fell ? "fällt" : kind.ToString(), crawl, ZombieSim.CrawlSpeed, nOne, one, nFull, full));
    }

    /// <summary>Verteilung der Reaktionen je Zone und Waffenart (je 2.000 Treffer): plausibel abgestuft.</summary>
    private static void HitReactionMix()
    {
        var zones = new[] { HitZone.Head, HitZone.Chest, HitZone.ArmR, HitZone.LegL };
        var weapons = new[] { (WoundType.Blunt, 40f, "Keule 40"), (WoundType.Blade, 40f, "Klinge 40"), (WoundType.Bullet, 45f, "Kugel 45"), (WoundType.Buckshot, 60f, "Schrot 60"), (WoundType.Explosion, 80f, "Explosion 80") };
        var r = new Rng(4242);
        var parts = new List<string>();
        var share = new Dictionary<(HitZone, WoundType), float[]>();
        foreach (var (wt, dmg, name) in weapons)
            foreach (var z in zones)
            {
                var c = new float[5];
                for (int k = 0; k < 2000; k++) c[(int)ZombieSim.Decide(z, wt, dmg, r.Range(0.1f, 1f), r.Range(0f, 1f))]++;
                for (int k = 0; k < 5; k++) c[k] /= 2000f;
                share[(z, wt)] = c;
            }
        foreach (var (wt, dmg, name) in weapons)
            parts.Add(name + ": " + string.Join(", ", zones.Select(z => { var c = share[(z, wt)]; return string.Format(De, "{0} {1:0}/{2:0}/{3:0} %", z, c[1] * 100, c[2] * 100, c[3] * 100); })));
        float D(HitZone z, WoundType w) => share[(z, w)][(int)ReactKind.Down];
        float S(HitZone z, WoundType w) => share[(z, w)][(int)ReactKind.Stagger];
        bool ok = D(HitZone.LegL, WoundType.Blunt) > D(HitZone.Chest, WoundType.Blunt) + 0.15f     // Beine fallen am leichtesten
                  && D(HitZone.Chest, WoundType.Explosion) > 0.99f                                  // Explosion wirft um
                  && share[(HitZone.Chest, WoundType.Bullet)][(int)ReactKind.Flinch] > 0.9f        // Pistolentreffer im Rumpf: zurückschnellen
                  && S(HitZone.Chest, WoundType.Buckshot) + D(HitZone.Chest, WoundType.Buckshot) > 0.9f   // Schrot aus der Nähe stößt zurück
                  && D(HitZone.ArmR, WoundType.Blunt) == 0f;                                        // Armtreffer werfen nicht um
        Check("Trefferreaktion Verteilung je Zone und Waffe (Wanken/Stolpern/Fallen)", ok, string.Join("; ", parts));
    }

    /// <summary>600-Zombie-Begegnung (10c/10f): viele gleichzeitige Treffer, Fallende und Stolpernde, CPU je Takt.</summary>
    private static void HitReactionLoad()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var hd = new HordeDirector(w, w.SeedHash, 8);
        var sim = new ZombieSim(w, hd);
        var rnd = new Random(11);
        var city = w.Settlements.First(s => s.Type == SettlementType.City);
        var r = new Rng(3);
        while (sim.Active < 250)
        {
            float a = r.Range(0, MathF.Tau), d = r.Range(0, city.CoreRadius);
            float x = city.Pos.X + MathF.Cos(a) * d, z = city.Pos.Y + MathF.Sin(a) * d;
            if (!w.Obstacles.Inside(x, z, 0.5f)) sim.Spawn(x, z, rnd);
        }
        hd.Spawn(3, 350, 8, city.Pos + new Vector2(120, 0), sim, rnd, city.Pos);
        var player = new Vector3(city.Pos.X + 40, w.Height(city.Pos.X + 40, city.Pos.Y), city.Pos.Y);
        var sense = new ZombieSim.PlayerSense { Pos = player, NoiseRadius = 28, SightRadius = 45, Valid = true };
        for (int t = 0; t < 120; t++) sim.Update(1f / 60f, sense, rnd);   // einschwingen
        var times = new List<double>(); var hitTimes = new List<double>();
        var sw = new Stopwatch();
        int maxDown = 0, maxBusy = 0;
        var zones = Enum.GetValues<HitZone>();
        var wts = Enum.GetValues<WoundType>();
        long hitAlloc = 0, tickAlloc = 0;
        for (int t = 0; t < 600; t++)
        {
            long a0 = GC.GetAllocatedBytesForCurrentThread();
            // je Takt 3 Treffer an nahen Figuren (180/s, Feuergefecht mit Schrot und Explosionen), ohne Tod
            sw.Restart();
            for (int h = 0; h < 3; h++)
            {
                int i = rnd.Next(ZombieSim.Capacity);
                for (int k = 0; k < 64 && (sim.State[i] == ZState.Free || sim.Lod[i] != 0); k++) i = rnd.Next(ZombieSim.Capacity);
                if (sim.State[i] == ZState.Free) continue;
                sim.Hit(i, zones[rnd.Next(zones.Length)], wts[rnd.Next(wts.Length)], 20f + (float)rnd.NextDouble() * 60f, new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f), rnd);
            }
            sw.Stop(); hitTimes.Add(sw.Elapsed.TotalMilliseconds);
            long a1 = GC.GetAllocatedBytesForCurrentThread();
            sw.Restart();
            sim.Update(1f / 60f, sense, rnd);
            sw.Stop();
            long a2 = GC.GetAllocatedBytesForCurrentThread();
            if (t >= 120) { hitAlloc += a1 - a0; tickAlloc += a2 - a1; }   // erst nach dem Einschwingen (JIT-Stufen belegen einmalig)
            times.Add(sw.Elapsed.TotalMilliseconds);
            int down = 0, busy = 0;
            for (int i = 0; i < ZombieSim.Capacity; i++) { if (sim.State[i] == ZState.Free) continue; if (sim.React[i] is ReactKind.Down or ReactKind.GetUp) down++; if (sim.React[i] != ReactKind.None) busy++; }
            maxDown = Math.Max(maxDown, down); maxBusy = Math.Max(maxBusy, busy);
        }
        // Belegung von Sim.Hit allein: 100.000 Treffer an einer Figur
        int probe = 0; while (sim.State[probe] == ZState.Free) probe++;
        var pdir = new Vector3(0.3f, 0, -0.9f);
        for (int k = 0; k < 2000; k++) sim.Hit(probe, zones[k % zones.Length], wts[k % wts.Length], 30f, pdir, rnd);
        long b0 = GC.GetAllocatedBytesForCurrentThread();
        for (int k = 0; k < 100000; k++) sim.Hit(probe, zones[k % zones.Length], wts[k % wts.Length], 30f, pdir, rnd);
        long pureHit = GC.GetAllocatedBytesForCurrentThread() - b0;
        times.Sort(); hitTimes.Sort();
        double avg = times.Average(), p99 = times[(int)(times.Count * 0.99)], hp99 = hitTimes[(int)(hitTimes.Count * 0.99)];
        // Budget KI nach LEISTUNG.md L8 (Lord 7.12. 07:07): Ø 1,2 ms, p99 1,8 ms je Bild; Treffer ohne Speicherbelegung (GC-Ruckler LP-1/LP-5)
        Check("Trefferreaktionen bei 600 Zombies, 180 Treffer/s, CPU und Speicher je Takt", avg + hitTimes.Average() <= 1.2 && p99 + hp99 <= 1.8 && pureHit == 0 && maxDown > 20,
            string.Format(De, "{0} aktiv, Takt Ø {1:0.000} ms, p99 {2:0.000} ms, Treffer p99 {3:0.000} ms (Budget Ø 1,2 / p99 1,8 ms); Belegung 100.000 Treffer {8} B (Messlisten des Tests {4} B), Takt {5:0} B je Takt; gleichzeitig am Boden bis {6}, in Reaktion bis {7}",
                sim.Active, avg, p99, hp99, hitAlloc, tickAlloc / 480.0, maxDown, maxBusy, pureHit));
    }

    /// <summary>
    /// Ober-QS-Auflage 1 zu PR #25: Fehlen umfallen_lebend/aufstehen (alter VAT-Satz), greift der Ablauf wie bei Leichen auf main
    /// (Liegeposen umfallen_k/liegen_k); jeder gewählte Clip existiert im Satz, nie Platz 0 (Ruhepose) durch einen fehlenden Namen.
    /// </summary>
    private static void ReactClipFallback()
    {
        var set = ZombieVatSet.Load(false);
        if (set == null) { Check("Trefferreaktion Clips: fehlender Clip → alter Ablauf, keine Ruhepose (Ober-QS Auflage 1)", false, "kein VAT-Satz"); return; }
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        var rnd = new Random(3);
        var states = new (ReactKind k, float t, byte crawl, byte fwd)[]
        {
            (ReactKind.Down, 0.1f, 0, 0), (ReactKind.Down, 0.6f, 0, 1), (ReactKind.Down, 1.2f, 0, 0), (ReactKind.Down, 2.6f, 0, 1), (ReactKind.Down, 2.6f, 1, 0),
            (ReactKind.GetUp, 0.1f, 0, 0), (ReactKind.GetUp, 0.7f, 0, 1), (ReactKind.Flinch, 0.1f, 0, 0), (ReactKind.Stagger, 0.3f, 0, 0), (ReactKind.None, 0f, 1, 0),
        };
        int checks = 0, missing = 0, restPose = 0, oldPath = 0, oldWant = 0, newPath = 0, newWant = 0;
        var bad = new List<string>();
        foreach (bool fake in new[] { false, true })
            foreach (var vd0 in set.Variants)
            {
                // fake = Satz mit den neuen Clips (Namen auf vorhandene Plätze gelegt), sonst der Satz wie geliefert
                var vd = new ZombieVatSet.Variant { Name = vd0.Name, Lods = vd0.Lods, FallTime = vd0.FallTime, WalkSpeed = vd0.WalkSpeed, ShuffleSpeed = vd0.ShuffleSpeed, RunSpeed = vd0.RunSpeed };
                foreach (var kv in vd0.ClipIndex) vd.ClipIndex[kv.Key] = kv.Value;
                vd.Poses.AddRange(vd0.Poses);
                bool hadOwn = vd.ClipIndex.ContainsKey("umfallen_lebend");
                if (fake)
                {
                    if (hadOwn) continue;
                    foreach (var n in new[] { "umfallen_lebend", "umfallen_lebend_vorn" }) vd.ClipIndex[n] = vd.ClipIndex["umfallen"];
                    foreach (var n in new[] { "liegen_lebend", "liegen_lebend_vorn" }) vd.ClipIndex[n] = vd.ClipIndex["liegen"];
                    foreach (var n in new[] { "aufstehen", "aufstehen_vorn" }) vd.ClipIndex[n] = vd.ClipIndex["umfallen"];
                }
                bool withNew = fake || hadOwn;
                foreach (var st in states)
                {
                    sim.Clear();
                    int i = sim.Spawn(0, 0, rnd);
                    sim.React[i] = st.k; sim.ReactT[i] = st.t; sim.Maimed[i] = st.crawl; sim.FallFwd[i] = st.fwd; sim.FallHeading[i] = 1f;
                    string name = ZombieAnim.Pick(false, false, 0.5f, 0f, false);
                    ZombieAnim.React(set, vd, sim, i, ref name, out float rt);
                    checks++;
                    if (!vd.ClipIndex.ContainsKey(name)) { missing++; if (bad.Count < 4) bad.Add($"{vd.Name} {st.k} {st.t}: {name} fehlt"); }
                    bool lying = st.k is ReactKind.Down or ReactKind.GetUp;
                    if (lying && (name == "idle" || rt < 0f)) { restPose++; if (bad.Count < 4) bad.Add($"{vd.Name} {st.k} {st.t}: {name} ohne Zeit"); }
                    if (!lying || st.crawl != 0) continue;
                    if (withNew) { newWant++; if (name.Contains("lebend") || name.StartsWith("aufstehen")) newPath++; }
                    else { oldWant++; if (name.StartsWith("umfallen") || name.StartsWith("liegen")) oldPath++; }
                }
            }
        Check("Trefferreaktion Clips: fehlender Clip → alter Ablauf, keine Ruhepose (Ober-QS Auflage 1)", missing == 0 && restPose == 0 && oldPath == oldWant && newPath == newWant && newWant > 0,
            string.Format(De, "{0} Prüfungen über {1} Varianten: fehlende Namen {2}, Ruhepose {3}; ohne neue Clips Liegeposen wie Leichen auf main {4}/{5}; mit neuen Clips genutzt {6}/{7}{8}",
                checks, set.Variants.Count, missing, restPose, oldPath, oldWant, newPath, newWant, bad.Count > 0 ? "; " + string.Join(", ", bad) : ""));
    }
}
