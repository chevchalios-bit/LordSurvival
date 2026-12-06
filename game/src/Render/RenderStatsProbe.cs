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
/// </summary>
public partial class RenderStatsProbe : Node
{
    private string _dir, _out;
    private readonly HashSet<string> _seen = new();
    private long _draws, _objs, _prims;
    private readonly List<string> _rows = new();

    public override void _Ready()
    {
        _dir = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "bilder"));
        Directory.CreateDirectory(_dir);
        _out = Path.Combine(_dir, "renderstats.md");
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
        if (Engine.GetProcessFrames() % 10 != 0) return;
        foreach (var f in Directory.GetFiles(_dir, "*.png"))
        {
            var n = Path.GetFileName(f);
            if (!_seen.Add(n)) continue;
            long vram = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / (1024 * 1024);
            _rows.Add($"| {Path.GetFileNameWithoutExtension(n)} | {_draws} | {_objs} | {_prims / 1000} | {vram} |");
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
            "Zeichenaufrufe und Objekte hängen nicht von der Grafikkarte ab; Zeiten nur am Referenz-PC messen.",
            "",
            "| Bild | Zeichenaufrufe | Objekte | Dreiecke (Tsd.) | Grafikspeicher (MB) |",
            "| --- | ---: | ---: | ---: | ---: |",
        };
        lines.AddRange(_rows);
        File.WriteAllLines(_out, lines);
    }
}
