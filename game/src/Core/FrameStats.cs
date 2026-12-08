using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace LordSurvival.Core;

/// <summary>
/// Bildzeit-Auswertung nach Kapitel 10d: Durchschnitt, langsamstes Einsekundenfenster, 1-%-Low,
/// 99. und 99,9. Perzentil, längstes Einzelbild, Anteil über dem Bildbudget (BudgetMs).
/// </summary>
public sealed class FrameStats
{
    /// <summary>Leistungsziel (Master v18 10d): 143 echte FPS, Bildbudget 6,99 ms. Einzige Stelle für das Ziel.</summary>
    public const double TargetFps = 143.0;
    public const double BudgetMs = 1000.0 / TargetFps;
    /// <summary>Ruckler-Grenzen (Lord 8.12.: keine Nachladeruckler und Freezes, vor allem in der Hordennacht; docs/LEISTUNG.md Prüfregel R):
    /// p99,9 höchstens 8,33 ms (120 FPS), kein Bild über zwei Bildbudgets (13,99 ms = ein verlorenes Bild), Freeze ab 33,3 ms.</summary>
    public const double P999LimitMs = 1000.0 / 120.0;
    public const double RucklerMs = 2 * BudgetMs;
    public const double FreezeMs = 1000.0 / 30.0;
    public static string BudgetText => BudgetMs.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " ms";

    public sealed class Summary
    {
        public int Frames;
        public double Seconds, AvgFps, AvgMs, OnePercentLowFps, P99Ms, P999Ms, MaxMs, SlowestSecondFps;
        public int OverBudget, SecondsBelowTarget, Ruckler, Freezes;
        /// <summary>Prüfregel R: p99,9 ≤ 8,33 ms, kein Bild über 13,99 ms (damit auch kein Freeze).</summary>
        public bool RucklerFrei => Frames > 0 && P999Ms <= P999LimitMs && Ruckler == 0;
        public string RucklerText => string.Format(CultureInfo.GetCultureInfo("de-DE"),
            "Ruckler-Prüfung R: p99,9 {0:0.00} ms (Grenze {1:0.00}), Bilder über {2:0.00} ms: {3}, Freezes über {4:0.0} ms: {5}, Max {6:0.00} ms → {7}",
            P999Ms, P999LimitMs, RucklerMs, Ruckler, FreezeMs, Freezes, MaxMs, RucklerFrei ? "ruckelfrei" : (Freezes > 0 ? "FREEZE" : "RUCKLER"));
        public bool Reached => Frames > 0 && P99Ms <= BudgetMs && MaxMs <= BudgetMs;

        public string Verdict => Frames == 0 ? "ungetestet" : (P99Ms <= BudgetMs ? (MaxMs <= BudgetMs ? "erreicht (inkl. Maximum)" : "p99 erreicht, Ausreißer vorhanden") : "unterschritten");

        public string ToText()
        {
            var c = CultureInfo.GetCultureInfo("de-DE");
            return string.Format(c,
                "Bilder {0} in {1:0.0} s\nØ {2:0.0} FPS ({3:0.00} ms)\n1-%-Low {4:0.0} FPS\np99 {5:0.00} ms · p99,9 {6:0.00} ms\nMax {7:0.00} ms\nÜber {12}: {8} Bilder\nLangsamste Sekunde {9:0.0} FPS\nSekunden unter {13}: {10}\nErgebnis: {11}\n{14}",
                Frames, Seconds, AvgFps, AvgMs, OnePercentLowFps, P99Ms, P999Ms, MaxMs, OverBudget, SlowestSecondFps, SecondsBelowTarget, Verdict, BudgetText, TargetFps, RucklerText);
        }
    }

    private readonly double[] _ring;
    private int _count, _head;

    public FrameStats(int capacity = 1200) { _ring = new double[capacity]; }

    public void Add(double ms)
    {
        _ring[_head] = ms;
        _head = (_head + 1) % _ring.Length;
        if (_count < _ring.Length) _count++;
    }

    public double[] Snapshot()
    {
        var a = new double[_count];
        for (int k = 0; k < _count; k++) a[k] = _ring[(_head - _count + k + _ring.Length) % _ring.Length];
        return a;
    }

    public Summary Compute() => Compute(Snapshot());

    public static Summary Compute(IReadOnlyList<double> frames)
    {
        var s = new Summary { Frames = frames.Count };
        if (frames.Count == 0) return s;
        double sum = 0, max = 0;
        var sorted = new double[frames.Count];
        for (int k = 0; k < frames.Count; k++)
        {
            double f = frames[k];
            sum += f; max = Math.Max(max, f); sorted[k] = f;
            if (f > BudgetMs) s.OverBudget++;
            if (f > RucklerMs) s.Ruckler++;
            if (f > FreezeMs) s.Freezes++;
        }
        Array.Sort(sorted);
        s.Seconds = sum / 1000.0;
        s.AvgMs = sum / frames.Count;
        s.AvgFps = 1000.0 / s.AvgMs;
        s.MaxMs = max;
        s.P99Ms = Percentile(sorted, 0.99);
        s.P999Ms = Percentile(sorted, 0.999);
        int n1 = Math.Max(1, frames.Count / 100);
        double worst = 0;
        for (int k = sorted.Length - n1; k < sorted.Length; k++) worst += sorted[k];
        s.OnePercentLowFps = 1000.0 / (worst / n1);

        // Einsekundenfenster
        double acc = 0; int cnt = 0; double slowest = double.MaxValue;
        foreach (var f in frames)
        {
            acc += f; cnt++;
            if (acc >= 1000.0)
            {
                double fps = cnt * 1000.0 / acc;
                slowest = Math.Min(slowest, fps);
                if (fps < TargetFps) s.SecondsBelowTarget++;
                acc = 0; cnt = 0;
            }
        }
        s.SlowestSecondFps = slowest == double.MaxValue ? s.AvgFps : slowest;
        return s;
    }

    private static double Percentile(double[] sorted, double p)
    {
        if (sorted.Length == 0) return 0;
        double idx = p * (sorted.Length - 1);
        int lo = (int)Math.Floor(idx), hi = Math.Min(sorted.Length - 1, lo + 1);
        return sorted[lo] + (sorted[hi] - sorted[lo]) * (idx - lo);
    }

    public static void WriteCsv(string path, IReadOnlyList<double> frames, string header, IReadOnlyList<string> extra = null, string extraHeader = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# " + header.Replace("\n", " | "));
        sb.AppendLine("bild;ms" + (extraHeader != null ? ";" + extraHeader : ""));
        for (int k = 0; k < frames.Count; k++)
        {
            sb.Append(k).Append(';').Append(frames[k].ToString("0.000", CultureInfo.InvariantCulture));
            if (extra != null && k < extra.Count) sb.Append(';').Append(extra[k]);
            sb.AppendLine();
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, sb.ToString());
    }
}
