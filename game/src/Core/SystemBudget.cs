using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LordSurvival.Core;

/// <summary>
/// Budget je System nach docs/LEISTUNG.md (Leistungsprüfer, Master v18 10d/10e).
/// Je Bild werden die Zeiten der Systeme gesammelt; FinishMeasure schreibt Ø, p99 und Max gegen das Budget.
/// CPU-Hauptfaden und GPU laufen parallel, darum haben beide ein eigenes Gesamtbudget von 6,99 ms.
/// </summary>
public sealed class SystemBudget
{
    public readonly record struct Sys(string Name, string Thread, double BudgetMs);

    /// <summary>Reihenfolge = Spalten in der CSV. Änderungen nur durch den Leistungsprüfer, mit Datum in docs/LEISTUNG.md.</summary>
    public static readonly Sys[] Systems =
    {
        new("KI (Zombie-Sim)", "CPU", 1.20),
        new("Physik (ohne KI/VFX)", "CPU", 0.80),
        new("Klang", "CPU", 0.30),
        new("VFX (CPU)", "CPU", 0.30),
        new("Spiel-Logik und UI", "CPU", 1.20),
        new("Render-CPU", "CPU", 2.00),
        new("GPU gesamt", "GPU", 6.99),
    };

    public const int Count = 7;
    private readonly List<float>[] _v = new List<float>[Count];

    public SystemBudget() { for (int k = 0; k < Count; k++) _v[k] = new List<float>(16384); }

    public void Clear() { foreach (var l in _v) l.Clear(); }

    /// <param name="physMs">Physikschritt gesamt (Godot-Monitor), enthält KI und VFX-Strahlen.</param>
    /// <param name="procMs">Process gesamt (Godot-Monitor), enthält Klang und VFX.</param>
    public void Add(double kiMs, double physMs, double klangMs, double vfxMs, double procMs, double renderCpuMs, double gpuMs)
    {
        // VFX läuft in Process und Physics; der Anteil im Physikschritt ist klein, darum vom Process abgezogen
        _v[0].Add((float)kiMs);
        _v[1].Add((float)Math.Max(0, physMs - kiMs));
        _v[2].Add((float)klangMs);
        _v[3].Add((float)vfxMs);
        _v[4].Add((float)Math.Max(0, procMs - klangMs - vfxMs));
        _v[5].Add((float)renderCpuMs);
        _v[6].Add((float)gpuMs);
    }

    public string CsvHeader => "ki;physik;klang;vfx;logik;render_cpu;gpu";

    public string CsvRow(int i)
    {
        var c = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        for (int k = 0; k < Count; k++) { if (k > 0) sb.Append(';'); sb.Append(i < _v[k].Count ? _v[k][i].ToString("0.000", c) : ""); }
        return sb.ToString();
    }

    /// <summary>Markdown-Tabelle: Ø, p99, Max je System gegen Budget. Bewertung nach Ø (Budget) und p99 (≤ 1,5 × Budget).</summary>
    public string ToTable()
    {
        var c = CultureInfo.GetCultureInfo("de-DE");
        var sb = new StringBuilder();
        sb.AppendLine("| System | Faden | Budget ms | Ø ms | p99 ms | Max ms | Bewertung |");
        sb.AppendLine("|---|---|---:|---:|---:|---:|---|");
        for (int k = 0; k < Count; k++)
        {
            var l = _v[k];
            if (l.Count == 0) { sb.AppendLine($"| {Systems[k].Name} | {Systems[k].Thread} | {Systems[k].BudgetMs.ToString("0.00", c)} | – | – | – | ungetestet |"); continue; }
            var a = l.ToArray(); double sum = 0; foreach (var x in a) sum += x;
            Array.Sort(a);
            double avg = sum / a.Length, p99 = a[Math.Min(a.Length - 1, (int)Math.Ceiling(a.Length * 0.99) - 1)], max = a[^1];
            double b = Systems[k].BudgetMs;
            string v = avg <= b && p99 <= b * 1.5 ? "im Budget" : avg <= b ? "Ø im Budget, Spitzen darüber" : "über Budget";
            sb.AppendLine(string.Format(c, "| {0} | {1} | {2:0.00} | {3:0.000} | {4:0.000} | {5:0.00} | {6} |", Systems[k].Name, Systems[k].Thread, b, avg, p99, max, v));
        }
        return sb.ToString();
    }
}
