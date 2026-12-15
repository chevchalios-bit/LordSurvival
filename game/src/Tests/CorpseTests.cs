using System;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Physics;
using LordSurvival.Vfx;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Master v19 Kap. 10f („Bei Tod geht die Figur vollständig in die Ragdoll über“) und 04d: Anschluss des Körperpools (15.12.).</summary>
public static partial class TestRunner
{
    /// <summary>Attrappe des Pools: Platz = Leiche, Lage frei setzbar.</summary>
    private sealed class FakeBodies : ICorpseBodies, IPoolView
    {
        public readonly bool[] Busy = new bool[4];
        public readonly int[] Own = { -1, -1, -1, -1 };
        public readonly Vector3[] P = new Vector3[4];
        public Vector2 LastKick; public int Taken, Freed;
        public int Take(int corpse, float x, float y, float z, float heading, Vector2 kick)
        {
            LastKick = kick;
            for (int i = 0; i < 4; i++) if (!Busy[i]) { Busy[i] = true; Own[i] = corpse; P[i] = new Vector3(x, y + CorpsePhysics.CorpseHalfH, z); Taken++; return i; }
            return -1;
        }
        public void Free(int slot, int corpse) { if (Busy[slot] && Own[slot] == corpse) { Busy[slot] = false; Own[slot] = -1; Freed++; } }
        public bool IsBusy(int i) => Busy[i];
        public int Owner(int i) => Own[i];
        public Vector3 Pos(int i) => P[i];
        public float Yaw(int i) => 1.25f;
    }

    private static void CorpseBodyLink()
    {
        var (w, sim, at) = ReactWorld();
        var fb = new FakeBodies();
        sim.CorpseBodies = fb;
        var rnd = new Random(5);
        // Schlag von -X nach +X tötet: Leiche bekommt Körper, Stoß zeigt in Schlagrichtung
        int z = sim.Spawn(at.X, at.Y, rnd, ZState.Chase);
        sim.Hit(z, HitZone.Chest, WoundType.Blunt, 60f, new Vector3(1, 0, 0), rnd);
        sim.Damage(z, 500f, new Vector3(at.X - 2f, 0, at.Y));
        ref var c0 = ref sim.Corpses[0];
        bool linked = c0.Body == 1 && fb.Taken == 1 && fb.LastKick.X > 0.5f && MathF.Abs(fb.LastKick.Y) < 0.05f;
        // ohne Treffer (Fernschaden): Stoß vom Angreifer weg
        int z2 = sim.Spawn(at.X + 3f, at.Y, rnd, ZState.Chase);
        sim.Damage(z2, 500f, new Vector3(at.X + 3f, 0, at.Y - 4f));
        bool fallback = fb.LastKick.Y > 0.3f;
        // Puppe bewegt sich → Leiche folgt (Lage, Höhe ohne halbe Kastenhöhe, Richtung)
        fb.P[0] = new Vector3(at.X + 1.4f, 7f, at.Y + 0.3f);
        int moved = CorpsePhysics.Sync(sim.Corpses, sim.CorpseCount, fb, CorpsePhysics.CorpseHalfH);
        bool follows = moved == 2 && MathF.Abs(sim.Corpses[0].X - (at.X + 1.4f)) < 1e-4f && MathF.Abs(sim.Corpses[0].Y - (7f - CorpsePhysics.CorpseHalfH)) < 1e-4f && sim.Corpses[0].Heading == 1.25f;
        // Platz frei bzw. von anderer Leiche belegt → Leiche bleibt an letzter Stelle liegen
        fb.Busy[0] = false;
        CorpsePhysics.Sync(sim.Corpses, sim.CorpseCount, fb, CorpsePhysics.CorpseHalfH);
        fb.Busy[0] = true; fb.Own[0] = 99; fb.P[0] = new Vector3(0, 0, 0);
        CorpsePhysics.Sync(sim.Corpses, sim.CorpseCount, fb, CorpsePhysics.CorpseHalfH);
        bool keeps = sim.Corpses[0].Body == 0 && MathF.Abs(sim.Corpses[0].X - (at.X + 1.4f)) < 1e-4f;
        Check("Leichenkörper: Tod holt Puppe, Stoß in Schlagrichtung, Leiche folgt der Puppe und bleibt danach liegen (10f)",
            linked && fallback && follows && keeps,
            string.Format(De, "verbunden {0} (Stoß {1:0.00}/{2:0.00}), Fernschaden-Stoß {3}, folgt {4} ({5} bewegt), bleibt liegen {6}", linked, fb.LastKick.X, fb.LastKick.Y, fallback, follows, moved, keeps));

        // Ring-Überlauf und Clear geben Körper frei; Pool voll → Leiche ohne Körper (Body 0)
        fb.Busy[0] = false; fb.Own[0] = -1;
        sim.Clear(); int freedClear = fb.Freed;
        for (int k = 0; k < ZombieSim.CorpseCap + 3; k++) { int q = sim.Spawn(at.X + (k % 5), at.Y + (k / 5) * 0.1f, rnd, ZState.Idle); if (q >= 0) sim.Kill(q); }
        int withBody = 0; for (int c = 0; c < sim.CorpseCount; c++) if (sim.Corpses[c].Body > 0) withBody++;
        Check("Leichenkörper: höchstens Pool-Größe, Ring-Überlauf und Clear geben Plätze frei",
            freedClear >= 1 && withBody <= 4 && fb.Freed >= freedClear + 3 && sim.CorpseCount == ZombieSim.CorpseCap,
            $"Clear frei {freedClear}, mit Körper {withBody}, frei insgesamt {fb.Freed}, Leichen {sim.CorpseCount}");

        // Stoß: kräftiger Schlag ~1,6 m/s, Explosion gedeckelt bei 7 m/s
        var i1 = CorpsePhysics.KickImpulse(new Vector2(1f, 0f), 70f);
        var i9 = CorpsePhysics.KickImpulse(new Vector2(0f, 9f), 70f);
        Check("Leichenkörper: Stoß nach Wucht, Explosion gedeckelt", MathF.Abs(i1.X / 70f - 1.6f) < 0.01f && i1.Y > 0 && MathF.Abs(i9.Z / 70f - 7f) < 0.01f,
            string.Format(De, "Schlag {0:0.00} m/s, Explosion {1:0.00} m/s", i1.X / 70f, i9.Z / 70f));

        // 0 B je Bild: Abgleich aller Leichen (vorher aufwärmen: Stufen-JIT belegt beim ersten Umkompilieren)
        for (int k = 0; k < 300; k++) CorpsePhysics.Sync(sim.Corpses, sim.CorpseCount, fb, CorpsePhysics.CorpseHalfH);
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        int s = 0;
        for (int k = 0; k < 2000; k++) s += CorpsePhysics.Sync(sim.Corpses, sim.CorpseCount, fb, CorpsePhysics.CorpseHalfH);
        long alloc = GC.GetAllocatedBytesForCurrentThread() - a0;
        Check("Leichenkörper: 0 B Speicherbelegung je Bild (Prüfliste P)", alloc == 0, $"{alloc} B bei 2000 Abgleichen ({s})");
        sim.CorpseBodies = null;
    }

    /// <summary>Ober-QS 15.12.: echter Tod im Sim-Takt (Treffer, Schaden, Kill, Leichenkörper, Ersatz) ohne Speicherbelegung; Standardstufe sicher bis zur PC-Messung.</summary>
    private static void CorpseDeathInTick()
    {
        var (w, sim, at) = ReactWorld();
        var fb = new FakeBodies();
        sim.CorpseBodies = fb;
        var rnd = new Random(9);
        var sense = new ZombieSim.PlayerSense { Pos = new Vector3(at.X, w.Height(at.X, at.Y), at.Y), NoiseRadius = 30f, SightRadius = 40f, Valid = true };
        var ids = new int[40];
        for (int k = 0; k < ids.Length; k++) ids[k] = sim.Spawn(at.X + (k % 8) * 1.5f - 6f, at.Y + 6f + (k / 8) * 1.5f, rnd, ZState.Chase);
        var hitDir = new Vector3(1, 0, 0);
        void Round(int n)
        {
            for (int t = 0; t < n; t++)
            {
                sim.Update(1f / 60f, sense, rnd);
                int k = t % ids.Length;
                if (ids[k] >= 0 && sim.State[ids[k]] != ZState.Free)
                {
                    sim.Hit(ids[k], HitZone.Chest, WoundType.Blunt, 70f, hitDir, rnd);
                    sim.Damage(ids[k], 1e6f, sense.Pos);
                }
                ids[k] = sim.Spawn(at.X + (k % 8) * 1.5f - 6f, at.Y + 6f + (k / 8) * 1.5f, rnd, ZState.Chase);
                CorpsePhysics.Sync(sim.Corpses, sim.CorpseCount, fb, CorpsePhysics.CorpseHalfH);
                if ((t & 7) == 0) for (int s = 0; s < 4; s++) if (fb.Busy[s]) { fb.Busy[s] = false; fb.Own[s] = -1; }   // Puppen schlafen ein, Plätze frei
            }
        }
        Round(400);   // aufwärmen (Stufen-JIT, Ring füllt sich)
        int taken0 = fb.Taken;
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        Round(600);
        long alloc = GC.GetAllocatedBytesForCurrentThread() - a0;
        int taken = fb.Taken - taken0;
        int std = new LordSurvival.UI.Menu.GameSettings().Koerperphysik;
        Check("Leichenkörper: Tod im Sim-Takt (Treffer, Kill, Körper, Ersatz) 0 B; Standard bis PC-Messung niedrig (Ober-QS 15.12.)",
            alloc == 0 && taken > 100 && std == 1 && LordSurvival.UI.Menu.GameSettings.KoerperLeichen[std] == 8,
            $"{alloc} B bei 600 Takten mit 600 Toden, {taken} Körper geholt, Standardstufe {std} ({LordSurvival.UI.Menu.GameSettings.KoerperLeichen[std]} Leichen/{LordSurvival.UI.Menu.GameSettings.KoerperTruemmer[std]} Brocken)");
        sim.CorpseBodies = null;
    }

    /// <summary>Echter Pool im Szenenbaum: Aufbau, Obergrenze, Schlaf, Freigabe, Trümmer-Haken, 0 B je Takt.</summary>
    private static void BodyPoolLive()
    {
        if (Engine.GetMainLoop() is not SceneTree tree) { Check("Körperpool im Baum", false, "kein SceneTree"); return; }
        // Wurzel ist beim Testlauf (Main._Ready) belegt → an die laufende Szene hängen (wie WaffenTest)
        Node host = tree.CurrentScene ?? tree.Root.GetChild(tree.Root.GetChildCount() - 1);
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        var player = new Node3D();
        host.AddChild(player);
        var cp = CorpsePhysics.Create(sim, 2, 3);
        cp.Player = player;
        host.AddChild(cp);
        int a = cp.Take(0, 1, 0, 0, 0, new Vector2(1, 0));
        int b = cp.Take(1, 5, 0, 0, 0, Vector2.Zero);
        int far = cp.Take(2, 30, 0, 0, 0, Vector2.Zero);     // voll, weiter weg als alle → abgelehnt
        int near = cp.Take(3, 2, 0, 0, 0, Vector2.Zero);     // voll, näher → verdrängt den bei 5 m
        bool cap = a >= 0 && b >= 0 && far == -1 && near == b && cp.Bodies.Owner(b) == 3 && cp.Bodies.Active == 2;
        // ohne Physikschritt bleibt die Geschwindigkeit 0 → ruht, friert nach RestSec ein, nach MaxLife frei
        for (int k = 0; k < 100; k++) cp.Bodies.Tick(0.02f, Vector3.Zero);
        bool slept = cp.Bodies.Slept == 2 && cp.Bodies.Active == 2;
        for (int k = 0; k < 500; k++) cp.Bodies.Tick(0.02f, Vector3.Zero);
        bool freed = cp.Bodies.Active == 0;
        // Trümmer-Haken an Structure
        var pc = new Piece { Id = 7, Kind = PieceKind.Box, Mat = Mat.Brick, C = new Vector3(3, 1.5f, 0), S = new Vector3(1, 3, 0.3f) };
        bool hooked = Structure.Broken != null;
        Structure.Broken?.Invoke(null, pc);
        var carpet = new Piece { Id = 8, Kind = PieceKind.Box, Mat = Mat.Carpet, C = new Vector3(3, 0, 0), S = new Vector3(2, 0.02f, 2) };
        Structure.Broken?.Invoke(null, carpet);
        bool debris = cp.DebrisSpawned == 1 && cp.Debris.Active == 1;
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        for (int k = 0; k < 600; k++) { cp.Bodies.Tick(0.016f, Vector3.Zero); cp.Debris.Tick(0.016f, Vector3.Zero); CorpsePhysics.Sync(sim.Corpses, sim.CorpseCount, cp.Bodies, CorpsePhysics.CorpseHalfH); }
        long alloc = GC.GetAllocatedBytesForCurrentThread() - a0;
        long spawned = cp.DebrisSpawned;
        host.RemoveChild(cp); host.RemoveChild(player);
        bool unhooked = Structure.Broken == null;
        cp.Free(); player.Free();
        Check("Körperpool im Baum: Obergrenze/Verdrängung, Schlaf, Freigabe, Brocken nur für feste Bauteile, Haken ab und an, 0 B je Takt (10f/04d)",
            cap && slept && freed && hooked && debris && unhooked && alloc == 0,
            $"Obergrenze {cap} ({a}/{b}/{far}/{near}), geschlafen {slept}, frei {freed}, Haken {hooked}/{unhooked}, Brocken {spawned}, {alloc} B in 600 Takten");
    }
}
