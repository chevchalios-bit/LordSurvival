using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace LordSurvival.Render;

/// <summary>
/// Messhilfe der Optik-Rolle (Plan T9): startet die normale Spielszene (Main.tscn) als Kind und zählt je Bild
/// Zeichenaufrufe, Objekte, Dreiecke und Grafikspeicher. Sobald der Bildermodus (-- --bilder) ein Bild speichert,
/// wird der Stand dieses Bildes in tests/results/bilder/renderstats.md geschrieben. Main bleibt unverändert.
/// Start: godot --path game res://assets/materials/renderstats.tscn -- --bilder [--nur-...]
/// Vergleich mit und ohne Verdeckungs-Culling im selben Build: Umgebungsvariable LS_OCC=0 schaltet es ab.
/// Bilder werden zusätzlich nach bilder/occ_an bzw. occ_aus kopiert (gleiche Ansichten nebeneinanderlegen).
/// Zeiten: Bildzeit CPU (Performance) und GPU (gemessene Renderzeit des Viewports). In der Cloud rechnet lavapipe
/// auf der CPU, die Werte taugen dort nur zum Vergleich an/aus, nicht als FPS für den Referenz-PC.
/// </summary>
public partial class RenderStatsProbe : Node
{
    private string _dir, _out;
    private readonly HashSet<string> _seen = new();
    private long _draws, _objs, _prims;
    private readonly List<string> _rows = new();
    private bool _occ = true;
    private string _mode = "occ_an";
    private double _cpu, _gpu;
    private readonly Queue<(double c, double g)> _times = new();

    public override void _Ready()
    {
        _dir = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "bilder"));
        Directory.CreateDirectory(_dir);
        // LS_OCC=1 an, LS_OCC=0 aus, sonst wie Projekteinstellung (seit QS-Auflage 6.12. standardmäßig aus bis zur PC-Messung)
        var env = OS.GetEnvironment("LS_OCC");
        _occ = env == "1" || (env != "0" && (bool)ProjectSettings.GetSetting("rendering/occlusion_culling/use_occlusion_culling", false));
        _mode = _occ ? "occ_an" : "occ_aus";
        GetViewport().UseOcclusionCulling = _occ;
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        Directory.CreateDirectory(Path.Combine(_dir, _mode));
        _out = Path.Combine(_dir, "renderstats_" + _mode + ".md");
        foreach (var f in Directory.GetFiles(_dir, "*.png")) _seen.Add(Path.GetFileName(f));
        AddChild(GD.Load<PackedScene>("res://scenes/Main.tscn").Instantiate());
        Write();
    }

    public override void _Process(double delta)
    {
        long d = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        if (d > 0)
        {
            _draws = d;
            _objs = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalObjectsInFrame);
            _prims = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame);
        }
        // Mittel der letzten 30 Bilder
        var rid = GetViewport().GetViewportRid();
        _times.Enqueue((RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid) + Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0, RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid)));
        while (_times.Count > 30) _times.Dequeue();
        if (Engine.GetProcessFrames() % 10 != 0) return;
        double sc = 0, sg = 0; foreach (var (c, g) in _times) { sc += c; sg += g; }
        _cpu = sc / _times.Count; _gpu = sg / _times.Count;
        foreach (var f in Directory.GetFiles(_dir, "*.png"))
        {
            var n = Path.GetFileName(f);
            if (!_seen.Add(n)) continue;
            long vram = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / (1024 * 1024);
            _rows.Add($"| {Path.GetFileNameWithoutExtension(n)} | {_draws} | {_objs} | {_prims / 1000} | {vram} | {_cpu:F1} | {_gpu:F1} |");
            try { File.Copy(f, Path.Combine(_dir, _mode, n), true); } catch (Exception) { }
            Write();
        }
    }

    private void Write()
    {
        var lines = new List<string>
        {
            "# Renderstatistik je Vorschaubild (Optik T9)",
            "",
            $"Stand {DateTime.Now:yyyy-MM-dd HH:mm}, Renderer {RenderingServer.GetCurrentRenderingMethod()}, {DisplayServer.WindowGetSize()}.",
            $"Verdeckungs-Culling: {(_occ ? "an" : "aus")}. Zeichenaufrufe und Objekte hängen nicht von der Grafikkarte ab; Zeiten in der Cloud (lavapipe) nur zum Vergleich.",
            "",
            "| Bild | Zeichenaufrufe | Objekte | Dreiecke (Tsd.) | Grafikspeicher (MB) | CPU ms | GPU ms |",
            "| --- | ---: | ---: | ---: | ---: | ---: | ---: |",
        };
        lines.AddRange(_rows);
        File.WriteAllLines(_out, lines);
    }
}
