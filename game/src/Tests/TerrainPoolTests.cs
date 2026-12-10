using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>
/// LP-P1 gc1 (Leistungsprüfer 9.12.): Geländebau im Hintergrund belegt nach dem Aufwärmen fast keinen Speicher mehr
/// (Puffer je Auftrag im Pool, kein Task/Lambda/ToArray). Wiederverwendete Puffer liefern dasselbe Gelände wie frische.
/// </summary>
public static partial class TestRunner
{
    private static void TerrainJobPool()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        int mid = (int)(w.Cfg.Size / TerrainManager.ChunkSize) / 2;
        var tm = new TerrainManager(); tm.Init(w, null, null, null);
        var fresh = new TerrainManager(); fresh.Init(w, null, null, null);
        var parts = new List<string>();
        bool ok = true;
        // Aufwärmen: erster Auftrag legt seine Puffer an
        var warm = tm.BuildForTest(mid, mid, 0, true, true);
        // Wechsel der Stufen über denselben Pool-Auftrag, dann derselbe Abschnitt noch einmal
        var cases = new (int dx, int dz, int lod, bool col, bool trees)[]
        {
            (1, 0, 0, true, true), (2, 1, 2, false, false), (0, 3, 1, false, true), (-1, -1, 0, false, true), (1, 0, 0, true, true),
        };
        long worst = 0; ulong first = 0;
        for (int k = 0; k < cases.Length; k++)
        {
            var c = cases[k];
            var r = tm.BuildForTest(mid + c.dx, mid + c.dz, c.lod, c.col, c.trees);
            worst = Math.Max(worst, r.bytes);
            if (k == 0) first = r.sum;
            var f = fresh.BuildForTest(mid + c.dx, mid + c.dz, c.lod, c.col, c.trees);   // eigener Pool, aber bei jedem Fall anderer Vorlauf
            if (f.sum != r.sum) { ok = false; parts.Add($"Fall {k} weicht ab (Stufe {c.lod})"); }
            if (r.verts == 0 || r.indices == 0) { ok = false; parts.Add($"Fall {k} leer"); }
        }
        var again = tm.BuildForTest(mid + 1, mid, 0, true, true);
        if (again.sum != first) { ok = false; parts.Add("gleicher Abschnitt nach Stufenwechsel anders"); }
        if (worst > 1024) { ok = false; parts.Add($"Belegung {worst} B je Auftrag (Ziel ≤ 1 KB)"); }
        if (tm.PooledJobs != 1) { ok = false; parts.Add($"Pool {tm.PooledJobs} statt 1"); }
        tm.Free(); fresh.Free();
        Check("Gelände-Hintergrundbau (LP-P1 gc1, 10e): Puffer im Pool, ≤ 1 KB je Auftrag nach dem Aufwärmen, gleiches Gelände wie frisch", ok,
            ok ? $"erster Auftrag {warm.bytes / 1024} KB, danach höchstens {worst} B je Auftrag (5 Fälle, Stufen 0/1/2, Kollision, Bäume)" : string.Join("; ", parts));
    }
}
