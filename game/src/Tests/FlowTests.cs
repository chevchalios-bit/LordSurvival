using System;
using System.Diagnostics;
using LordSurvival.Core;
using LordSurvival.Physics;

namespace LordSurvival.Tests;

/// <summary>Master v19 Kap. 10 / 10c / 10d: gemeinsames Flussfeld der Horde (Gegner-KI, 15.12.).</summary>
public static partial class TestRunner
{
    private static void Settle(FlowField f, float tx, float tz)
    {
        for (int k = 0; k < 400 && (k == 0 || f.Rebuilds == 0 || f.Valid == false); k++) f.Update(tx, tz, 0.016f, 2000);
        // fertigen Aufbau abwarten
        int r0 = f.Rebuilds;
        for (int k = 0; k < 400 && f.Rebuilds == r0; k++) f.Update(tx, tz, 2.1f, 2000);
    }

    /// <summary>Folgt dem Feld von (x,z) bis zum Ziel; liefert Schritte und ob angekommen. Zählt Schritte durch gesperrte Zellen.</summary>
    private static (int steps, bool arrived, int wallSteps) Follow(FlowField f, float x, float z, float tx, float tz, Func<int, int, byte> s)
    {
        int steps = 0, wall = 0;
        while (steps < 1000)
        {
            if (MathF.Abs(x - tx) < 1.2f && MathF.Abs(z - tz) < 1.2f) return (steps, true, wall);
            if (!f.TryDir(x, z, out float dx, out float dz)) return (steps, false, wall);
            x += dx * 0.5f; z += dz * 0.5f; steps++;
            if (s((int)MathF.Floor(x), (int)MathF.Floor(z)) != FlowField.Free) wall++;
        }
        return (steps, false, wall);
    }

    private static void FlowFieldTest()
    {
        // Wand x=0 von z=-30..30 mit Lücke bei z=20..21 (fest), Ziel rechts, Zombie links
        byte Wall(int x, int z) => x == 0 && z >= -30 && z <= 30 && !(z >= 20 && z <= 21) ? FlowField.Blocked : FlowField.Free;
        var f = new FlowField { Sampler = Wall };
        Settle(f, 20.5f, 0.5f);
        var (st, ok, wl) = Follow(f, -20.5f, 0.5f, 20.5f, 0.5f, Wall);
        Check("Flussfeld: Horde findet die Lücke in einer festen Wand", ok && wl == 0 && st > 60, $"angekommen {ok}, Schritte {st}, Schritte in der Wand {wl}");

        // zerstörbare Wand: kurz durchschlagen billiger als 40 m Umweg
        byte Soft(int x, int z) => x == 0 && z >= -30 && z <= 30 ? FlowField.Soft : FlowField.Free;
        var f2 = new FlowField { Sampler = Soft };
        Settle(f2, 20.5f, 0.5f);
        var (st2, ok2, _) = Follow(f2, -20.5f, 0.5f, 20.5f, 0.5f, (x, z) => FlowField.Free);
        Check("Flussfeld: zerstörbare Wand wird durchbrochen statt umgangen", ok2 && st2 < 90, $"angekommen {ok2}, Schritte {st2}");

        // Block zerstört → Feld neu: feste Wand ohne Lücke, dann Lücke aufgehen
        bool open = false;
        byte Gate(int x, int z) => x == 0 && !(open && z == 0) ? FlowField.Blocked : FlowField.Free;
        var f3 = new FlowField { Sampler = Gate };
        Settle(f3, 20.5f, 0.5f);
        bool closed = !f3.TryDir(-5.5f, 0.5f, out _, out _);
        open = true; f3.MarkDirty(); Settle(f3, 20.5f, 0.5f);
        var (st3, ok3, _) = Follow(f3, -20.5f, 0.5f, 20.5f, 0.5f, Gate);
        Check("Flussfeld: zerstörter Block öffnet den Weg nach MarkDirty", closed && ok3, $"vorher ohne Weg {closed}, nachher angekommen {ok3} in {st3} Schritten");

        // 0 B je Takt im laufenden Betrieb (Aufbau, Tausch, Abfragen)
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        float sx = 0;
        for (int k = 0; k < 600; k++)
        {
            f.Update(20.5f + (k % 40) * 0.2f, 0.5f, 0.016f, 3000);
            for (int q = 0; q < 100; q++) if (f.TryDir(-20f + q * 0.3f, 3f, out float dx, out float dz)) sx += dx + dz;
        }
        long alloc = GC.GetAllocatedBytesForCurrentThread() - a0;
        Check("Flussfeld: 0 B Speicherbelegung je Takt (Prüfliste P)", alloc == 0, $"{alloc} B bei 600 Takten und 60000 Abfragen ({sx:0})");

        // Kosten: 150 Zombies je Takt abfragen, Aufbau in Zeitscheiben
        var sw = Stopwatch.StartNew(); int rb0 = f.Rebuilds;
        for (int k = 0; k < 2000; k++) f.Update(20.5f + (k / 400) * 5f, 0.5f, 0.016f, 3000);
        double buildMs = sw.Elapsed.TotalMilliseconds / 2000;
        sw.Restart(); int hits = 0;
        for (int k = 0; k < 2000; k++) for (int q = 0; q < 150; q++) if (f.TryDir(-25f + q * 0.3f, 2f + (k % 7), out _, out _)) hits++;
        double qMs = sw.Elapsed.TotalMilliseconds / 2000;
        Check("Flussfeld: Zeitscheibe und 150 Abfragen je Takt unter 1 ms (Kap. 10d)", buildMs + qMs < 1.0 && f.Rebuilds > rb0, $"Aufbau {buildMs:0.000} ms/Takt, 150 Abfragen {qMs:0.000} ms, {f.Rebuilds - rb0} Neuaufbauten");
    }

    /// <summary>Kap. 10d (Code-QS-Fund 15.12.): Weltabfragen je Takt gedeckelt, Zellen bleiben über Neuaufbauten im Zwischenspeicher.</summary>
    private static void FlowFieldSampleBudget()
    {
        int calls = 0;
        byte Count(int x, int z) { calls++; return x == 0 && z != 5 ? FlowField.Blocked : FlowField.Free; }
        var f = new FlowField { Sampler = Count };
        int maxPer = 0, updates = 0;
        while (f.Rebuilds == 0 && updates < 2000) { int c0 = calls; f.Update(20.5f, 0.5f, 0.008f, 3000); maxPer = Math.Max(maxPer, calls - c0); updates++; }
        int first = calls;
        // gleiches Fenster, Ziel 5 m weiter: Neuaufbau ohne neue Weltabfragen
        int r0 = f.Rebuilds, c1 = calls;
        for (int k = 0; k < 2000 && f.Rebuilds == r0; k++) f.Update(25.5f, 0.5f, 0.008f, 3000);
        int again = calls - c1;
        // Hindernis geändert → frisch abfragen
        f.MarkDirty(); int r1 = f.Rebuilds, c2 = calls;
        for (int k = 0; k < 2000 && f.Rebuilds == r1; k++) f.Update(25.5f, 0.5f, 0.008f, 3000);
        int dirty = calls - c2;
        Check("Flussfeld: Weltabfragen je Takt gedeckelt (Deckel + 8 Nachbarn), Zwischenspeicher bei gleichem Fenster, frisch nach Änderung (10d)",
            maxPer <= f.SampleBudget + 8 && f.Rebuilds >= 2 && again == 0 && dirty > first / 2,
            $"erster Aufbau {first} Abfragen in {updates} Takten (max {maxPer} je Takt), zweiter {again}, nach Änderung {dirty}");
    }

    /// <summary>Kap. 10f/04d: Körperpool nimmt nur die nächsten, hält die Obergrenze, schläfrige zuerst verdrängt.</summary>
    private static void BodyPoolPolicyTest()
    {
        bool[] busy = new bool[4], sl = new bool[4]; float[] d = new float[4];
        int a = PoolPolicy.Pick(busy, d, sl, 10f);
        for (int i = 0; i < 4; i++) { busy[i] = true; d[i] = 5f + i * 5f; }   // 5,10,15,20
        int far = PoolPolicy.Pick(busy, d, sl, 8f);        // voll: der entfernteste (20 m) weicht
        int none = PoolPolicy.Pick(busy, d, sl, 30f);      // neuer ist der fernste: abgelehnt
        sl[1] = true;
        int sleepy = PoolPolicy.Pick(busy, d, sl, 8f);     // Schläfer zuerst
        Check("Körperpool: frei → Platz, voll → fernster weicht, neuer Fernster abgelehnt, Schläfer zuerst", a == 0 && far == 3 && none == -1 && sleepy == 1, $"{a} {far} {none} {sleepy}");
    }
}
