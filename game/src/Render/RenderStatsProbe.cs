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
    // Verlauf je Bild mit Uhrzeit: Ein Screenshot wird dem Stand zugeordnet, der kurz vor seinem Schreibzeitpunkt galt
    // (PC-Lauf 6.12.: Zuordnung beim Finden lag um eine Ansicht daneben, weil die Kamera schon weiter war).
    private readonly Queue<(DateTime t, long d, long o, long p, double c, double g)> _hist = new();
    private DateTime _start;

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
        _start = DateTime.Now;   // alte PNG im Ordner zählen nicht (Erkennung über Schreibzeit statt Name)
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
        // Median statt Mittel: Lade-Ruckler verfälschen sonst die Bildzeit
        var cs = new List<double>(); var gs = new List<double>();
        foreach (var (c, g) in _times) { cs.Add(c); gs.Add(g); }
        cs.Sort(); gs.Sort();
        _cpu = cs[cs.Count / 2]; _gpu = gs[gs.Count / 2];
        _hist.Enqueue((DateTime.Now, _draws, _objs, _prims, _cpu, _gpu));
        while (_hist.Count > 240) _hist.Dequeue();
        if (Engine.GetProcessFrames() % 5 != 0) return;
        Scan();
    }

    // Beim Beenden noch einmal suchen: Das letzte Bild (automat) fehlte, weil das Spiel direkt danach schließt.
    public override void _ExitTree() => Scan();

    private void Scan()
    {
        foreach (var f in Directory.GetFiles(_dir, "*.png"))
        {
            var n = Path.GetFileName(f);
            var wt = File.GetLastWriteTime(f);
            if (wt < _start || !_seen.Add(n + wt.Ticks)) continue;
            var h = (t: DateTime.MinValue, d: _draws, o: _objs, p: _prims, c: _cpu, g: _gpu);
            foreach (var e in _hist) if (e.t <= wt) h = e;   // letzter Stand vor dem Schreiben
            long vram = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / (1024 * 1024);
            _rows.Add($"| {Path.GetFileNameWithoutExtension(n)} | {h.d} | {h.o} | {h.p / 1000} | {vram} | {h.c:F1} | {h.g:F1} |");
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
