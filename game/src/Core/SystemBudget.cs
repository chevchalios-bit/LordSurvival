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
        new("Physik-Skripte (Main, ohne KI)", "CPU", 0.80),
        new("Klang", "CPU", 0.30),
        new("VFX (CPU)", "CPU", 0.30),
        new("Spiel-Logik (Main._Process)", "CPU", 1.00),
        new("Render-CPU", "CPU", 1.80),
        new("GPU gesamt", "GPU", 6.99),
        new("Physikschritt (Godot-Monitor, nur Info)", "CPU", 0),
        new("Speicher neu belegt je Bild (KB)", "GC", 0),
    };

    public const int Count = 9;
    private readonly List<float>[] _v = new List<float>[Count];

    public SystemBudget() { for (int k = 0; k < Count; k++) _v[k] = new List<float>(16384); }

    /// <summary>Leeren und Platz für den ganzen Lauf vorab belegen, damit die Listen während der Messung nicht wachsen (sonst verfälscht das alloc_kb).</summary>
    public void Clear(int expectedFrames = 0)
    {
        foreach (var l in _v) { l.Clear(); if (expectedFrames > 0) l.EnsureCapacity(expectedFrames); }
    }

    /// <summary>Vorab belegte Bilder je Lauf: 300 FPS als obere Grenze (gemessen 7.12.: Ø 202, Kurzprobe 224) plus 10 % Puffer.</summary>
    public static int FramesFor(double seconds) => (int)Math.Ceiling(seconds * 300 * 1.1) + 64;

    public int Capacity => _v[0].Capacity;

    /// <param name="physSkriptMs">Main._PhysicsProcess mit Stoppuhr, enthält die KI.</param>
    /// <param name="logikMs">Main._Process mit Stoppuhr (eigene Messung; der Godot-Monitor TimeProcess misst das ganze Bild samt Warten und taugt dafür nicht).</param>
    /// <param name="physGodotMs">Godot-Monitor TimePhysicsProcess, nur zur Information (enthält Engine-Physik, Werte nicht bildgenau).</param>
    public void Add(double kiMs, double physSkriptMs, double klangMs, double vfxMs, double logikMs, double renderCpuMs, double gpuMs, double physGodotMs, double allocKb)
    {
        _v[0].Add((float)kiMs);
        _v[1].Add((float)Math.Max(0, physSkriptMs - kiMs));
        _v[2].Add((float)klangMs);
        _v[3].Add((float)vfxMs);
        _v[4].Add((float)logikMs);
        _v[5].Add((float)renderCpuMs);
        _v[6].Add((float)gpuMs);
        _v[7].Add((float)physGodotMs);
        _v[8].Add((float)allocKb);
    }

    public string CsvHeader => "ki;physik;klang;vfx;logik;render_cpu;gpu;physik_godot;alloc_kb";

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
            if (b <= 0) { sb.AppendLine(string.Format(c, "| {0} | {1} | – | {2:0.000} | {3:0.000} | {4:0.00} | Info |", Systems[k].Name, Systems[k].Thread, avg, p99, max)); continue; }
            string v = avg <= b && p99 <= b * 1.5 ? "im Budget" : avg <= b ? "Ø im Budget, Spitzen darüber" : "über Budget";
            sb.AppendLine(string.Format(c, "| {0} | {1} | {2:0.00} | {3:0.000} | {4:0.000} | {5:0.00} | {6} |", Systems[k].Name, Systems[k].Thread, b, avg, p99, max, v));
        }
        return sb.ToString();
    }
}
