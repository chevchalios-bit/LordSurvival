using System;
using System.Diagnostics;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.Tests;

/// <summary>Wegsuche auf dem Blockraster (Großbauten, Plan Gegner-KI Schritt 4): Wände, Innentür, Treppe, Leiter, Kosten.</summary>
public static partial class TestRunner
{
    /// <summary>Probegebäude 20 × 12, zwei Geschosse: unten Trennwand x = 10 mit Tür bei z = 6, Treppe links, oben ein Saal mit Leiterschacht.</summary>
    private static BlockNav NavProbe()
    {
        const int W = 20, D = 12, S = 2;
        var walk = new byte[W * D * S];
        for (int s = 0; s < S; s++)
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    bool outer = x == 0 || z == 0 || x == W - 1 || z == D - 1;
                    byte v = outer ? BlockNav.Solid : BlockNav.Floor;
                    if (s == 0 && x == 10 && !outer) v = z == 6 ? BlockNav.Door : BlockNav.Solid;
                    walk[(s * D + z) * W + x] = v;
                }
        // Treppenloch oben über dem Lauf (x 2–4, z 3–5), unten ist der Lauf selbst Treppe
        for (int z = 3; z <= 5; z++) for (int x = 2; x <= 4; x++) { walk[(0 * D + z) * W + x] = BlockNav.Stair; walk[(1 * D + z) * W + x] = BlockNav.NoFloor; }
        var nav = new BlockNav(100, 200, W, D, S, walk);
        nav.AddLink(new Vector2(103.5f, 202.5f), new Vector2(103.5f, 206.5f), 0, 6, false);   // Antritt vor dem Lauf, Austritt hinter dem Loch
        nav.AddLink(new Vector2(117.5f, 201.5f), new Vector2(117.5f, 201.5f), 0, 3, true);    // Leiterschacht rechts (noch nicht nutzbar)
        return nav;
    }

    private static void BlockNavPaths()
    {
        var nav = NavProbe();
        var problems = new System.Collections.Generic.List<string>();
        // 1) rechts unten → oben rechts: durch die Innentür, über die Treppe (Leiter gesperrt)
        nav.Build(115.5f, 208.5f, 1);
        float x = 116.5f, z = 203.5f; int s = 0; float walked = 0, t = 0; bool door = false, stair = false, inWall = false;
        for (; t < 40f; t += 1f / 60f)
        {
            if (!nav.Step(x, z, s, out float gx, out float gz, out int link)) { problems.Add($"kein Weg bei {x:0.0}/{z:0.0}/{s}"); break; }
            if (link >= 0)
            {
                var (a, b) = nav.LinkCells(link);
                int other = nav.Cell(x, z, s) == a ? b : a;
                var o = nav.Center(other); walked += 6; x = o.X; z = o.Y; s = nav.StoreyOf(other); stair = true; continue;
            }
            float dx = gx - x, dz = gz - z, d = MathF.Sqrt(dx * dx + dz * dz);
            if (d < 0.02f) break;
            float st = MathF.Min(d, 3f / 60f); x += dx / d * st; z += dz / d * st; walked += st;
            nav.Clamp(ref x, ref z, s);
            int c = nav.Cell(x, z, s);
            if (!nav.Passable(c)) inWall = true;
            if (s == 0 && MathF.Floor(x) == 110 && MathF.Floor(z) == 206) door = true;
        }
        if (!door) problems.Add("nicht durch die Innentür");
        if (!stair) problems.Add("Treppe nicht genommen");
        if (inWall) problems.Add("in fester Zelle");
        if (s != 1 || new Vector2(x - 115.5f, z - 208.5f).Length() > 0.6f) problems.Add($"Ziel verfehlt ({x:0.0}/{z:0.0}, Geschoss {s})");
        // 2) Leiter erst nutzbar, wenn freigeschaltet: Weg über die Leiter ist dann kürzer
        nav.Build(117.5f, 203.5f, 1);
        ushort viaStair = nav.Dist(nav.Cell(117.5f, 201.5f, 0));
        nav.LaddersUsable = true; nav.Build(117.5f, 204.5f, 1); nav.Build(117.5f, 203.5f, 1);
        ushort viaLadder = nav.Dist(nav.Cell(117.5f, 201.5f, 0));
        if (!(viaLadder < viaStair)) problems.Add($"Leiter: {viaLadder} nicht kürzer als Treppe {viaStair}");
        // 3) Kein Weg in einen abgeschlossenen Raum: Step meldet false
        var walk2 = (byte[])nav.Walk.Clone(); walk2[(0 * 12 + 6) * 20 + 10] = BlockNav.Solid;
        var shut = new BlockNav(100, 200, 20, 12, 2, walk2); shut.Build(115.5f, 205.5f, 0);
        if (shut.Step(105.5f, 205.5f, 0, out _, out _, out _)) problems.Add("Weg durch geschlossene Wand");
        // 4) Kosten: Großbau 60 × 40 × 4 Geschosse, Feld neu bauen
        var big = new BlockNav(0, 0, 60, 40, 4, BigWalk(60, 40, 4));
        for (int s2 = 0; s2 < 3; s2++) big.AddLink(new Vector2(5.5f, 5.5f + s2), new Vector2(5.5f, 9.5f + s2), s2, 6, false);
        var sw = Stopwatch.StartNew(); long a0 = GC.GetAllocatedBytesForCurrentThread();
        for (int k = 0; k < 50; k++) big.Build(30.5f + (k % 20), 20.5f, k % 4);
        sw.Stop(); long al = GC.GetAllocatedBytesForCurrentThread() - a0;
        double ms = sw.Elapsed.TotalMilliseconds / 50;
        if (al != 0) problems.Add($"Belegung {al} B");
        Check("Blockwege: Innentür, Treppe, Leiter erst nach Freigabe, kein Weg durch Wände, Feldaufbau ohne Belegung", problems.Count == 0,
            string.Format(De, "Weg {0:0.0} m in {1:0.0} s, Tür {2}, Treppe {3}; Leiter {4} statt {5}; Feld 60×40×4 {6:0.000} ms, {7} B", walked, t, door, stair, viaLadder, viaStair, ms, al)
            + (problems.Count > 0 ? " · FEHLER: " + string.Join(", ", problems) : ""));
    }

    private static byte[] BigWalk(int w, int d, int s)
    {
        var a = new byte[w * d * s];
        for (int k = 0; k < s; k++)
            for (int z = 0; z < d; z++)
                for (int x = 0; x < w; x++)
                {
                    bool wall = x == 0 || z == 0 || x == w - 1 || z == d - 1 || (z == 12 && x % 8 != 4) || (x % 10 == 0 && z > 12 && z % 6 != 3);
                    a[(k * d + z) * w + x] = wall ? BlockNav.Solid : BlockNav.Floor;
                }
        return a;
    }
}
