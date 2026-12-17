using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Messstrecke (docs/LEISTUNG.md L2–L8): Wege je Szene fest, lang genug, fein genug; MessFahrt ohne Belegung; kein Hänger bei Weg ohne Länge.</summary>
public static partial class TestRunner
{
    private static void MessstreckeWege()
    {
        var a = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var b = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var mins = new Dictionary<string, float> { ["stadt"] = 900, ["dorf"] = 600, ["wildnis"] = 400, ["regen"] = 600, ["blutmond"] = 600, ["durchquerung"] = 1000, ["hordenstart"] = 600 };
        var parts = new List<string>();
        bool ok = true;
        foreach (var (szene, min) in mins)
        {
            var w1 = Main.MessWeg(a, szene, out float t1);
            var w2 = Main.MessWeg(b, szene, out float t2);
            if (w1 == null || w2 == null) { ok = false; parts.Add(szene + " kein Weg"); continue; }
            float len = Main.WegLaenge(w1), maxAbst = 0;
            for (int k = 1; k < w1.Count; k++) maxAbst = MathF.Max(maxAbst, w1[k - 1].DistanceTo(w1[k]));
            bool gleich = w1.Count == w2.Count && t1 == t2 && w1.SequenceEqual(w2);
            bool sOk = len >= min && maxAbst <= 2.001f && gleich && t1 > 0;
            ok &= sOk;
            parts.Add(string.Format(De, "{0} {1:0} m/{2} P., Abstand ≤ {3:0.00} m{4}", szene, len, w1.Count, maxAbst, gleich ? "" : ", WEG ABWEICHEND"));
        }
        Check("Messstrecke: Wege je Szene fest (gleicher Seed), Mindestlänge, Punktabstand ≤ 2 m", ok, string.Join("; ", parts));
    }

    /// <summary>Shader-Ruckeln (Leistungsprüfer 15.12.): Pipeline-Zeile, Erst-Ereignisse einmalig, Hook im Normalbetrieb null.</summary>
    private static void MessstreckeShaderEreignis()
    {
        string t = Main.PipelineText(1, 2, 3, 4, 5);
        int m = 0;
        bool a = Main.EreignisNeu(ref m, "erster_treffer"), b = Main.EreignisNeu(ref m, "erster_treffer");
        bool c = Main.EreignisNeu(ref m, "erste_explosion"), d = Main.EreignisNeu(ref m, "erster_zombie_tod"), e = Main.EreignisNeu(ref m, "unbekannt");
        bool ok = t == "Canvas 1, Mesh 2, Surface 3, Draw 4, Specialization 5" && a && !b && c && d && !e && Main.MessEreignis == null;
        Check("Messstrecke: Pipeline-Compilation-Zeile vor/nach erstem Treffer, Explosion, Zombie-Tod (nur unter Messschalter, Hook sonst null)", ok,
            $"{t}; neu {a}/{b}/{c}/{d}/{e}; Hook {(Main.MessEreignis == null ? "null" : "gesetzt")}");
    }

    private static void MessstreckeFahrt()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var weg = Main.MessWeg(w, "dorf", out float tempo);
        int aufrufe = 0; Vector2 letzte = default;
        var fahrt = new MessFahrt { Weg = weg, Tempo = tempo };
        fahrt.Setzen = (p, d) => { aufrufe++; letzte = p; };
        for (int k = 0; k < 30; k++) fahrt._Process(1.0 / 300);   // Einschwingen (erste Längenberechnung)
        aufrufe = 0;
        long vor = GC.GetAllocatedBytesForCurrentThread();
        for (int k = 0; k < 600; k++) fahrt._Process(1.0 / 300);
        long belegt = GC.GetAllocatedBytesForCurrentThread() - vor;
        bool bewegt = letzte.DistanceTo(weg[0]) > 1f;
        fahrt.Free();

        // Weg ohne Länge (alle Punkte gleich, z. B. Radius 0): Aufteilen liefert null, MessFahrt kehrt sofort zurück
        var null0 = Main.Aufteilen(new List<Vector2> { new(5, 5), new(5, 5), new(5, 5) }, 600f);
        var stand = new MessFahrt { Weg = new List<Vector2> { new(5, 5), new(5, 5) }, Tempo = 6.5f };
        int standAufrufe = 0; stand.Setzen = (p, d) => standAufrufe++;
        for (int k = 0; k < 10; k++) stand._Process(1.0 / 60);
        stand.Free();

        Check("Messstrecke: MessFahrt 600 Bilder ohne Belegung, kein Hänger bei Weg ohne Länge",
            belegt == 0 && aufrufe == 600 && bewegt && null0 == null && standAufrufe == 0,
            $"belegt {belegt} B, {aufrufe} Aufrufe, Weg ohne Länge → {(null0 == null ? "abgewiesen" : "ANGENOMMEN")}, Stillstand {standAufrufe} Aufrufe");
    }

    private static void RucklerGrenzen()
    {
        var glatt = new List<double>(); for (int k = 0; k < 3000; k++) glatt.Add(5.0);
        var ruck = new List<double>(glatt) { [100] = 15.0, [2000] = 40.0 };
        var a = LordSurvival.Core.FrameStats.Compute(glatt);
        var b = LordSurvival.Core.FrameStats.Compute(ruck);
        string t = Main.RucklerText(8 | 128 | 1024);
        bool ok = a.RucklerFrei && a.Ruckler == 0 && !b.RucklerFrei && b.Ruckler == 2 && b.Freezes == 1 && t == "upload+shader+horde"
                  && b.ToText().Contains("FREEZE") && a.ToText().Contains("ruckelfrei");
        Check("Ruckler-Prüfung R: p99,9 ≤ 8,33 ms, kein Bild über 13,99 ms, Freeze ab 33,3 ms; Ursachen-Merkmale", ok,
            $"{b.RucklerText}; Merkmale {t}");
    }

    private static void HauptfadenCpu()
    {
        var sw = new System.Diagnostics.Stopwatch();
        double a = LordSurvival.Core.ThreadCpu.Ms();
        long vor = GC.GetAllocatedBytesForCurrentThread();
        double x = 0; sw.Start();
        while (sw.ElapsedMilliseconds < 30) x += Math.Sqrt(x + 1);
        double b = LordSurvival.Core.ThreadCpu.Ms();
        for (int k = 0; k < 1000; k++) LordSurvival.Core.ThreadCpu.Ms();
        long belegt = GC.GetAllocatedBytesForCurrentThread() - vor;
        double d = b - a;
        bool ok = a >= 0 && d >= 15 && d <= 200 && belegt == 0 && Main.RucklerText(4096) == "wartet" && x > 0;
        // Merkmal „wartet“ nur bei Rucklern ohne GPU-Erklärung (PC-Lauf O: sonst ~10.000 Bilder je Lauf)
        bool w = Main.WartetMerkmal(50, 10, 3) && !Main.WartetMerkmal(10, 2, 3) && !Main.WartetMerkmal(50, 10, 30) && !Main.WartetMerkmal(50, -1, 3) && !Main.WartetMerkmal(50, 30, 3);
        ok &= w;
        Check("Hauptfaden-CPU-Zeit (LP-13: wartet/verdrängt erkennen), ohne Belegung", ok,
            string.Format(De, "30 ms Rechnen → {0:0.0} ms CPU, 1000 Abfragen {1} B, Merkmal wartet {2}", d, belegt, w ? "ok" : "FEHLER"));
    }
}
