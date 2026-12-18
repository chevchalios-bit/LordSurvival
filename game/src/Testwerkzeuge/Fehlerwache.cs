using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;

namespace LordSurvival;

/// <summary>
/// Automatische Fehlerberichte (Lord 8.12.: „Das sollte automatisch passieren“). Das Spiel schreibt selbst einen Bericht nach
/// &lt;Projekt&gt;/fehlerberichte/&lt;Zeit&gt;_&lt;Art&gt;/ (bericht.md + bild.jpg), wenn
/// <list type="bullet">
/// <item>eine Ausnahme oder ein Fehler im Log auftritt (eigener Godot-Logger, auch aus Hintergrund-Tasks),</item>
/// <item>die vorige Sitzung nicht sauber beendet wurde (Absturz, Abbruch): Bericht beim nächsten Start mit dem alten Log,</item>
/// <item>ein Bild länger als <see cref="FrameStats.FreezeMs"/> dauert (Freeze, eigener Bericht) oder Bilder über
/// <see cref="FrameStats.RucklerMs"/> auftreten (gezählt, höchstens ein gebündelter Bericht je Minute),</item>
/// <item>ein auffälliger Zustand erkannt wird (Figur unter dem Gelände, außerhalb der Welt, Position ungültig, Ladezeit über Ziel).</item>
/// </list>
/// F12 schreibt zusätzlich einen Bericht von Hand. Je Bericht: Seed, Version, Generator, Position, Blick, Tageszeit, Zombies,
/// Bildzeiten, Ruckler-Merkmale (RF_*), Belegung je Bild, Speicher, Log-Auszug. Grenzen: 30 Berichte je Sitzung, gleiche Fehler nur einmal
/// (danach gezählt), 200 Berichtsordner auf der Platte. Je Bild nur Zahlenvergleiche in vorab angelegten Puffern, keine Belegung.
/// </summary>
public partial class Main
{
    private int _fpFuellVorher; private double _fpPipeVorher; private bool _fpMessAn;
    private const int WacheMaxBerichte = 30, WacheMaxOrdner = 200, WacheRingBilder = 240;
    private FehlerLogger _logger;
    private bool _wacheAn, _wacheProbe;
    private int _wacheBerichte;
    private readonly Dictionary<string, int> _wacheGleiche = new();
    private readonly double[] _wacheRing = new double[WacheRingBilder];
    private readonly int[] _wacheRingFlags = new int[WacheRingBilder];
    private int _wacheRingKopf;
    private double _wacheMittel = FrameStats.BudgetMs, _wacheSeitStart, _wacheLetzterFreeze = -999, _wacheBuendelAb, _wacheZustandUhr;
    // Ruckler gebündelt: höchstens 32 je Minute festgehalten (Zeit, Dauer, Merkmale), vorab angelegt
    private readonly double[] _rucklerZeit = new double[32], _rucklerMs = new double[32];
    private readonly int[] _rucklerFlags = new int[32];
    private int _rucklerAnzahl, _rucklerGesamt, _freezeGesamt;
    private long _wacheBelegtVor, _wacheBelegtBild;
    private float _unterGrundSek;
    private int _wachePosTakt;
    /// <summary>Kosten je Bild (Ober-QS P1-2): Wache selbst und RucklerFlags (in ProcessGemessen), Stopwatch-Takte.</summary>
    internal long WacheRfTicks, WacheTicks, WacheBilder;
    /// <summary>Nach einem Bericht (Text bauen, Bild anstoßen) 2 s keine Ruckler/Freezes werten: der Bericht soll sich nicht selbst melden.</summary>
    private double _wacheRuheBis;
    private readonly HashSet<string> _zustandGemeldet = new();
    private string _berichtOrdner, _laeuftDatei;
    /// <summary>Berichte dieser Sitzung (für den Nachtlauf-Bericht): Art → Anzahl, und die Ordnernamen.</summary>
    internal readonly Dictionary<string, int> WacheArten = new();
    internal readonly List<string> WacheOrdner = new();

    private void WacheStart()
    {
        _berichtOrdner = ProjektOrdner("fehlerberichte");
        _laeuftDatei = Path.Combine(SaveRoot, "sitzung_laeuft.txt");
        try { Directory.CreateDirectory(_berichtOrdner); } catch { _berichtOrdner = Path.Combine(SaveRoot, "fehlerberichte"); Directory.CreateDirectory(_berichtOrdner); }
        _logger = new FehlerLogger();
        OS.AddLogger(_logger);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { _logger.Melden("Absturz (unbehandelte Ausnahme)", e.ExceptionObject?.ToString() ?? "?"); WacheAbsturzSofort(e.ExceptionObject?.ToString()); };
        TaskScheduler.UnobservedTaskException += (_, e) => { _logger.Melden("Ausnahme in Hintergrund-Task", e.Exception?.ToString() ?? "?"); e.SetObserved(); };
        _wacheProbe = OS.GetEnvironment("LS_FEHLERPROBE") == "1";
        _wacheAn = !string.Equals(OS.GetEnvironment("LS_FEHLERBERICHTE"), "aus", StringComparison.OrdinalIgnoreCase);

        // Absturz der letzten Sitzung: Merkdatei liegt noch da
        try
        {
            if (File.Exists(_laeuftDatei))
            {
                string vorher = File.ReadAllText(_laeuftDatei) + (File.Exists(_laeuftDatei + ".pos") ? "Zuletzt (alle 30 s): " + File.ReadAllText(_laeuftDatei + ".pos") : "");
                Bericht("absturz", "Die letzte Sitzung wurde nicht sauber beendet (Absturz, Einfrieren oder Abbruch)",
                    "Angaben der letzten Sitzung:\n```\n" + vorher.Trim() + "\n```\n\nLog der letzten Sitzung (Ende):\n```\n" + LogEnde(VorigesLog(), 120) + "\n```", false);
            }
            File.Delete(_laeuftDatei + ".pos");
            File.WriteAllText(_laeuftDatei, $"Start {DateTime.Now:yyyy-MM-dd HH:mm:ss}\nVersion {Version}\nArgumente {string.Join(" ", OS.GetCmdlineUserArgs())}\n");
        }
        catch (Exception e) { GD.PushWarning("Sitzungsmerker: " + e.Message); }
        try
        {
            foreach (var d in new DirectoryInfo(_berichtOrdner).GetDirectories().OrderByDescending(d => d.Name).Skip(WacheMaxOrdner)) d.Delete(true);
        }
        catch { }
    }

    /// <summary>Sauberes Ende (Knoten verlässt den Baum beim Beenden): Merkdatei weg. Bei Absturz bleibt sie und meldet sich beim nächsten Start.</summary>
    internal void WacheEnde()
    {
        if (WacheBilder > 0) GD.Print("FEHLERWACHE Kosten: " + WacheKostenText());
        try { if (_laeuftDatei != null) { File.Delete(_laeuftDatei); File.Delete(_laeuftDatei + ".pos"); } } catch { }
        if (_logger != null) { OS.RemoveLogger(_logger); _logger = null; }
    }

    /// <summary>Weltstart: Seed in die Merkdatei, damit ein Absturzbericht die Welt nennt.</summary>
    private void WacheWelt()
    {
        try { File.AppendAllText(_laeuftDatei, $"Welt {_w.Cfg.Seed} ({_w.Cfg.Generator}) ab {DateTime.Now:HH:mm:ss}\n"); } catch { }
        _wacheSeitStart = 0; _unterGrundSek = 0;
    }

    /// <summary>Je Bild (Werkzeug-Knoten, nach Main._Process): Bildzeit, Ruckler, Logger-Eingang, Zustand je Sekunde. Nur Zahlen, keine Belegung.</summary>
    private void WacheTick(double delta)
    {
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        WacheTickInnen(delta);
        WacheTicks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; WacheBilder++;
    }

    internal string WacheKostenText() => WacheBilder == 0 ? "keine Bilder" : string.Format(CultureInfo.GetCultureInfo("de-DE"),
        "Wache Ø {0:0.0} µs/Bild, RucklerFlags Ø {1:0.0} µs/Bild über {2} Bilder",
        WacheTicks * 1e6 / System.Diagnostics.Stopwatch.Frequency / WacheBilder, WacheRfTicks * 1e6 / System.Diagnostics.Stopwatch.Frequency / WacheBilder, WacheBilder);

    private void WacheTickInnen(double delta)
    {
        if (_logger != null && !_logger.Eingang.IsEmpty) WacheLogEingang();
        bool imSpiel = _playing && !_busy && !_paused;
        if (!imSpiel) { _wacheSeitStart = 0; return; }
        if (_w != null && _wacheSeitStart == 0) WacheWelt();
        _wacheSeitStart += delta;
        double ms = delta * 1000.0;
        long belegt = GC.GetAllocatedBytesForCurrentThread();
        _wacheBelegtBild = belegt - _wacheBelegtVor; _wacheBelegtVor = belegt;
        _wacheRing[_wacheRingKopf] = ms; _wacheRingFlags[_wacheRingKopf] = _frameFlags;
        _wacheRingKopf = (_wacheRingKopf + 1) % WacheRingBilder;
        if (!_wacheAn || _wacheSeitStart < 10) { _wacheMittel = ms; return; }   // Ladephase und Weltaufbau ausgenommen (Leistungsprüfer 8.12.)

        // Ruckler/Freeze nur, wenn das Spiel sonst flüssig läuft: in der Cloud (3–20 FPS) oder ohne Fenster wäre jedes Bild ein „Freeze“
        int fuellJetzt = _spurBild?.Fuellungen ?? 0, fuellDelta = fuellJetzt - _fpFuellVorher; _fpFuellVorher = fuellJetzt;
        double pipeJetzt = Performance.GetMonitor(Performance.Monitor.PipelineCompilationsCanvas) + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsMesh)
            + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsSurface) + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsDraw)
            + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsSpecialization);
        double pipeDelta = pipeJetzt - _fpPipeVorher; _fpPipeVorher = pipeJetzt;
        if (_fpPhase != null && !_fpMessAn) { _fpMessAn = true; RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true); }   // Zeichenzeit CPU/GPU je Bild für FPRUCKLER
        bool flüssig = _wacheMittel < FrameStats.RucklerMs && DisplayServer.GetName() != "headless" && _now >= _wacheRuheBis;
        if (flüssig && ms > FrameStats.RucklerMs)
        {
            _rucklerGesamt++;
            if (_fpPhase != null) GD.Print($"FPRUCKLER t={_now:0.0} s, {ms:0.0} ms, Merkmale {RucklerText(_frameFlags)}, Gelände-Uploads {_terrain?.LastUploads ?? 0}, Spuren-Füllungen {_spurBild?.Fuellungen ?? 0} (in diesem Bild {fuellDelta}), Prozess {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.0} ms, Physik {Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000:0.0} ms, Navigation {Performance.GetMonitor(Performance.Monitor.TimeNavigationProcess) * 1000:0.0} ms, Zeichnen CPU {RenderingServer.ViewportGetMeasuredRenderTimeCpu(GetViewport().GetViewportRid()):0.0} ms GPU {RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid()):0.0} ms, Shader-Pipelines neu {pipeDelta:0}, nach Probe-Zeile „{_fpPhase}“");   // Prozess/Physik = Godot-Messung des letzten Bildes: Rest bis zur Bildzeit = Zeichnen/GPU/Warten (Ober-QS 18.12. 0431j)   // Ursachenbeleg Fahrzeugproben (Ober-QS 18.12.)
            if (_rucklerAnzahl < _rucklerZeit.Length) { _rucklerZeit[_rucklerAnzahl] = _now; _rucklerMs[_rucklerAnzahl] = ms; _rucklerFlags[_rucklerAnzahl] = _frameFlags; _rucklerAnzahl++; }
            if (_rucklerAnzahl == 1) _wacheBuendelAb = _now + 60;
        }
        if (flüssig && ms > FrameStats.FreezeMs)
        {
            _freezeGesamt++;
            if (_now - _wacheLetzterFreeze > 10)
            {
                _wacheLetzterFreeze = _now;
                Bericht("freeze", string.Format(CultureInfo.GetCultureInfo("de-DE"), "Freeze: ein Bild dauerte {0:0.0} ms (Grenze {1:0.0} ms)", ms, FrameStats.FreezeMs), $"Merkmale des Bildes (RF_*): {(RucklerText(_frameFlags) is { Length: > 0 } t ? t : "ohne Zuordnung")}", true);
            }
        }
        if (_rucklerAnzahl > 0 && _now >= _wacheBuendelAb) WacheRucklerBuendel();
        _wacheMittel += (ms - _wacheMittel) * 0.02;   // gleitendes Mittel über ~50 Bilder

        // Selbstprobe für QS (LS_FEHLERPROBE=1): nach 12 s ein Fehler im Log und eine Ausnahme in einem Rückruf
        if (_wacheProbe && _wacheSeitStart >= 12) { _wacheProbe = false; GD.PushError("Fehlerprobe: absichtlicher Fehler im Log"); Callable.From(() => throw new InvalidOperationException("Fehlerprobe: absichtliche Ausnahme")).CallDeferred(); }
        _wacheZustandUhr += delta;
        if (_wacheZustandUhr >= 1.0) { WacheZustand((float)_wacheZustandUhr); _wacheZustandUhr = 0; }
    }

    private void WacheRucklerBuendel()
    {
        var sb = new StringBuilder();
        sb.Append($"Bilder über {FrameStats.RucklerMs:0.00} ms in der letzten Minute (höchstens {_rucklerZeit.Length} aufgeführt):\n\n| Spielzeit (s) | Dauer (ms) | Merkmale |\n|---|---|---|\n");
        for (int k = 0; k < _rucklerAnzahl; k++) sb.Append($"| {_rucklerZeit[k]:0.0} | {_rucklerMs[k]:0.00} | {(RucklerText(_rucklerFlags[k]) is { Length: > 0 } t ? t : "ohne")} |\n");
        double max = 0; for (int k = 0; k < _rucklerAnzahl; k++) max = Math.Max(max, _rucklerMs[k]);
        int n = _rucklerAnzahl;
        _rucklerAnzahl = 0;
        Bericht("ruckler", $"{n} Ruckler in einer Minute (längstes Bild {max:0.0} ms)", sb.ToString(), false);
    }

    /// <summary>Auffällige Zustände je Sekunde; jede Art höchstens einmal je Welt.</summary>
    private void WacheZustand(float dt)
    {
        if (_player == null || _w == null) return;
        var p = _player.GlobalPosition;
        // alle 30 s Position für einen möglichen Absturzbericht (eine kleine Datei, kein Messeinfluss)
        if (++_wachePosTakt >= 30)
        {
            _wachePosTakt = 0;
            string posText = string.Format(CultureInfo.InvariantCulture, "Position {0:0.0} {1:0.0} {2:0.0} · {3} · Blutmond {4} · Zombies {5}\n", p.X, p.Y, p.Z, _clock.Format(), _bm.ActiveDay >= 0 ? "aktiv" : "aus", _sim?.Active ?? 0);
            string posDatei = _laeuftDatei + ".pos";
            System.Threading.Tasks.Task.Run(() => { try { File.WriteAllText(posDatei, posText); } catch { } });   // P3 Code-QS: nicht im Hauptfaden schreiben
        }
        if (!float.IsFinite(p.X) || !float.IsFinite(p.Y) || !float.IsFinite(p.Z)) { Zustand("position_ungueltig", "Die Position der Figur ist ungültig (NaN/unendlich)"); return; }
        if (MathF.Abs(p.X) > _w.Half + 64 || MathF.Abs(p.Z) > _w.Half + 64) Zustand("ausserhalb", $"Die Figur ist außerhalb der Welt ({p.X:0}, {p.Z:0}, Weltrand ±{_w.Half:0} m)");
        float boden = _w.Height(p.X, p.Z);
        // unter dem Gelände, aber nicht im Bunker/Keller: 3 s lang mehr als 4 m darunter
        if (p.Y < boden - 4f && _w.BunkerAt(p) == null) { _unterGrundSek += dt; if (_unterGrundSek >= 3) Zustand("unter_gelaende", $"Die Figur steckt {boden - p.Y:0.0} m unter dem Gelände (nicht im Bunker)"); }
        else _unterGrundSek = 0;
    }

    private void Zustand(string art, string titel)
    {
        if (!_zustandGemeldet.Add(art)) return;
        Bericht(art, titel, "Auffälliger Zustand, automatisch erkannt.", true);
    }

    private void WacheLogEingang()
    {
        while (_logger.Eingang.TryDequeue(out var e))
        {
            string schluessel = e.ort + "|" + (e.text.Length > 80 ? e.text[..80] : e.text);
            if (_wacheGleiche.TryGetValue(schluessel, out int n)) { _wacheGleiche[schluessel] = n + 1; continue; }
            _wacheGleiche[schluessel] = 1;
            if (!_wacheAn) continue;
            string art = e.text.Contains("Exception", StringComparison.Ordinal) || e.text.StartsWith("Absturz") ? "ausnahme" : "fehler";
            Bericht(art, Kurz(e.text.Split('\n')[0], 140), $"Ort: `{e.ort}`\n\n```\n{e.text}\n```", true);
        }
    }

    private static string Kurz(string s, int n) => s.Length <= n ? s : s[..n] + " …";

    /// <summary>Bei einer unbehandelten Ausnahme endet der Prozess gleich: Bericht ohne Bild sofort im aufrufenden Faden schreiben.</summary>
    private void WacheAbsturzSofort(string text)
    {
        try
        {
            string ordner = Path.Combine(_berichtOrdner, $"{DateTime.Now:yyyyMMdd_HHmmss}_absturz");
            Directory.CreateDirectory(ordner);
            File.WriteAllText(Path.Combine(ordner, "bericht.md"), $"# Absturz (unbehandelte Ausnahme)\n\n{Version} · {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n\n```\n{text}\n```\n");
        }
        catch { }
    }

    /// <summary>
    /// Bericht schreiben: Text und Bild im Hauptfaden aufnehmen, Dateien im Hintergrund schreiben. Nur bei Ereignissen, nie je Bild.
    /// </summary>
    internal void Bericht(string art, string titel, string details, bool bild)
    {
        if (_berichtOrdner == null) return;
        WacheArten[art] = WacheArten.TryGetValue(art, out int a) ? a + 1 : 1;
        if (_wacheBerichte >= WacheMaxBerichte && art != "manuell") { if (_wacheBerichte == WacheMaxBerichte) GD.Print("FEHLERBERICHT: Grenze erreicht, weitere werden nur gezählt."); _wacheBerichte++; return; }
        _wacheBerichte++;
        string name = $"{DateTime.Now:yyyyMMdd_HHmmss}_{art}";
        string ordner = Path.Combine(_berichtOrdner, name);
        for (int k = 2; Directory.Exists(ordner); k++) ordner = Path.Combine(_berichtOrdner, name + "_" + k);
        WacheOrdner.Add(Path.GetFileName(ordner));
        string text;
        try { text = BerichtText(art, titel, details); }
        catch (Exception e) { text = $"# {titel}\n\n{details}\n\n(Kontext nicht lesbar: {e.Message})\n"; }
        bool mitBild = bild && DisplayServer.GetName() != "headless" && _playing && BildAsync(Path.Combine(ordner, "bild.jpg"));
        Task.Run(() =>
        {
            try
            {
                Directory.CreateDirectory(ordner);
                File.WriteAllText(Path.Combine(ordner, "bericht.md"), text + (mitBild ? "\n![Bild](bild.jpg)\n" : ""));
            }
            catch { }
        });
        _wacheRuheBis = _now + 2;
        GD.Print($"FEHLERBERICHT {art}: {titel} → {ordner}");
        if (_hud != null && _playing && art is "manuell") _hud.Message($"Fehlerbericht gespeichert: {ordner}", _now, 5);
    }

    /// <summary>
    /// Bild ohne Anhalten (Ober-QS P1-1): Viewport-Textur über RenderingDevice.TextureGetDataAsync zurücklesen, ein paar Bilder später
    /// kommt der Rückruf, das JPG entsteht im Hintergrund. Kein synchrones GetImage im Spiel (das wartet auf die GPU = möglicher Freeze).
    /// Ohne RenderingDevice (Compatibility) oder bei unbekanntem Format: kein Bild.
    /// </summary>
    private bool BildAsync(string datei)
    {
        try
        {
            var rd = RenderingServer.GetRenderingDevice();
            if (rd == null) return false;
            var tex = RenderingServer.TextureGetRdTexture(GetViewport().GetTexture().GetRid(), false);
            if (!tex.IsValid) return false;
            var f = rd.TextureGetFormat(tex);
            Image.Format bildFormat;
            switch (f.Format)
            {
                case RenderingDevice.DataFormat.R8G8B8A8Unorm: case RenderingDevice.DataFormat.R8G8B8A8Srgb: bildFormat = Image.Format.Rgba8; break;
                case RenderingDevice.DataFormat.R16G16B16A16Sfloat: bildFormat = Image.Format.Rgbah; break;
                default: GD.Print($"FEHLERBERICHT: Bildformat {f.Format} nicht unterstützt, Bericht ohne Bild"); return false;
            }
            int w = (int)f.Width, h = (int)f.Height;
            rd.TextureGetDataAsync(tex, 0, Callable.From<byte[]>(daten => Task.Run(() =>
            {
                try
                {
                    var img = Image.CreateFromData(w, h, false, bildFormat, daten);
                    if (bildFormat != Image.Format.Rgba8) { img.LinearToSrgb(); img.Convert(Image.Format.Rgba8); }
                    Directory.CreateDirectory(Path.GetDirectoryName(datei));
                    img.SaveJpg(datei, 0.85f);
                }
                catch { }
            })));
            return true;
        }
        catch { return false; }
    }

    private string BerichtText(string art, string titel, string details)
    {
        var c = CultureInfo.GetCultureInfo("de-DE");
        var sb = new StringBuilder();
        sb.Append($"# {titel}\n\n");
        sb.Append($"- Art: **{art}** · Zeit {DateTime.Now:yyyy-MM-dd HH:mm:ss} · Version **{Version}**\n");
        if (_w != null)
        {
            sb.Append($"- Welt: Seed **{_w.Cfg.Seed}** · Generator {_w.Cfg.Generator}{(_testwelt ? " · Testwelt" : "")}{(_nachtlaufAn ? " · Nachtlauf" : "")}\n");
            if (_player != null)
            {
                var p = _player.GlobalPosition;
                sb.Append(string.Format(c, "- Position: x {0:0.00} · y {1:0.00} · z {2:0.00} · Blick {3:0.0}° · Boden {4:0.00}\n", p.X, p.Y, p.Z, Mathf.RadToDeg(_player.Yaw), _w.Height(p.X, p.Z)));
                sb.Append(string.Format(c, "- Figur: Gesundheit {0:0}/{1:0} · tot {2} · Hand {3}\n", _player.Surv.Health, _player.Surv.HealthMax, _player.Surv.Dead, _player.Held ?? "leer"));
            }
            sb.Append($"- Spielzeit: {_clock.Format()} · gespielt {_realPlay / 60:0.0} min · Blutmond {(_bm.ActiveDay >= 0 ? $"aktiv, Welle {_bm.Wave}" : "aus")}\n");
            if (_sim != null) sb.Append($"- Zombies: aktiv {_sim.Active} · nah {_sim.CountNear} · jagend {_sim.CountChasing} · Horden {_hordes?.Hordes.Count ?? 0}\n");
        }
        sb.Append($"- System: {OS.GetName()} · CPU {OS.GetProcessorName()} · GPU {RenderingServer.GetVideoAdapterName()} · {DisplayServer.GetName()} · Grafik {_quality}\n");
        var gc = GC.GetGCMemoryInfo();
        sb.Append(string.Format(c, "- Speicher: verwaltet {0:0} MB (Heap {1:0} MB) · Godot statisch {2:0} MB (Spitze {3:0} MB) · GC 0/1/2 {4}/{5}/{6} · Belegung im letzten Bild {7:0.0} KB\n",
            GC.GetTotalMemory(false) / 1048576.0, gc.HeapSizeBytes / 1048576.0, OS.GetStaticMemoryUsage() / 1048576.0, OS.GetStaticMemoryPeakUsage() / 1048576.0,
            GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), _wacheBelegtBild / 1024.0));
        sb.Append(string.Format(c, "- Ruckler dieser Sitzung: {0} über {1:0.00} ms, {2} über {3:0.0} ms\n", _rucklerGesamt, FrameStats.RucklerMs, _freezeGesamt, FrameStats.FreezeMs));
        if (_w != null) sb.Append($"- Nachstellen: `--testwelt` bzw. Seed {_w.Cfg.Seed} laden und an die Position gehen (Debug-Menü F10 → Teleport)\n");
        sb.Append('\n');
        sb.Append("## Details\n\n").Append(details).Append("\n\n");

        // letzte Bildzeiten (ältestes zuerst) mit Merkmalen der langsamen Bilder
        var ms = new double[WacheRingBilder]; var fl = new int[WacheRingBilder];
        for (int k = 0; k < WacheRingBilder; k++) { int j = (_wacheRingKopf + k) % WacheRingBilder; ms[k] = _wacheRing[j]; fl[k] = _wacheRingFlags[j]; }
        var gueltig = ms.Where(x => x > 0).ToList();
        if (gueltig.Count > 0)
        {
            var s = FrameStats.Compute(gueltig);
            sb.Append($"## Bildzeiten (letzte {gueltig.Count} Bilder)\n\n```\n{s.ToText()}\n```\n\nLängste Bilder: {LaengsteBilder(ms, fl, 5)}\n\n");
            sb.Append("Verlauf (ms): ").Append(string.Join(" ", ms.Skip(WacheRingBilder - 60).Where(x => x > 0).Select(x => x.ToString("0.0", CultureInfo.InvariantCulture)))).Append("\n\n");
        }
        if (_measuring && _measureHauptCpu.Count > 0)
        {
            // Leistungsprüfer 8.12.: Hauptfaden-CPU (haupt_cpu) und Bot-Ereignisse der letzten gemessenen Bilder (neuestes zuletzt)
            int n = _measureHauptCpu.Count, von = Math.Max(0, n - 8);
            sb.Append("haupt_cpu der letzten Messbilder (ms): ").Append(string.Join(" ", Enumerable.Range(von, n - von).Select(i => _measureHauptCpu[i].ToString("0.00", CultureInfo.InvariantCulture)))).Append("\n\n");
        }
        if (_nachtlaufAn && _nlEreignisse.Count > 0)
        {
            int n = _nlEreignisse.Count; var ev = Enumerable.Range(Math.Max(0, n - 600), Math.Min(600, n)).Where(i => _nlEreignisse[i] != 0).Select(i => $"{NachtlaufEreignisText(i)} vor {n - 1 - i} Bildern").ToList();
            sb.Append("Nachtlauf-Bot: offenes Fenster ").Append(_nlFensterTakte >= 0 ? (_nlFensterFormen ? "Formenmenü" : _nlFensterRucksack ? "Rucksack" : "Kiste") : "keins").Append(" · Ereignisse der letzten 600 Bilder: ").Append(ev.Count > 0 ? string.Join(", ", ev) : "keine").Append("\n\n");
        }
        if (_measuring) sb.Append("## Speicherbelegung je Bild (AllocProbe)\n\n```\n").Append(AllocProbe.Report()).Append("```\n\n");
        if (_wacheGleiche.Count > 0)
            sb.Append("## Bisherige Fehler dieser Sitzung (Anzahl)\n\n").Append(string.Join("\n", _wacheGleiche.OrderByDescending(kv => kv.Value).Take(15).Select(kv => $"- {kv.Value}× {Kurz(kv.Key, 160)}"))).Append("\n\n");
        sb.Append("## Log (Ende)\n\n```\n").Append(LogEnde(Path.Combine(SaveRoot, "logs", "godot.log"), 80)).Append("\n```\n");
        return sb.ToString();
    }

    /// <summary>Letzte Zeilen einer Logdatei, auch während Godot sie noch schreibt.</summary>
    private static string LogEnde(string datei, int zeilen)
    {
        try
        {
            if (datei == null || !File.Exists(datei)) return "(kein Log gefunden)";
            using var fs = new FileStream(datei, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            long ab = Math.Max(0, fs.Length - 64 * 1024);
            fs.Seek(ab, SeekOrigin.Begin);
            using var r = new StreamReader(fs);
            var z = r.ReadToEnd().Replace("\r", "").Split('\n');
            return string.Join("\n", z.Skip(Math.Max(0, z.Length - zeilen)));
        }
        catch (Exception e) { return "(Log nicht lesbar: " + e.Message + ")"; }
    }

    /// <summary>Godot benennt beim Start das alte godot.log in godot&lt;Zeit&gt;.log um: das neueste davon ist das Log der vorigen Sitzung.</summary>
    private string VorigesLog()
    {
        try
        {
            var dir = new DirectoryInfo(Path.Combine(SaveRoot, "logs"));
            return dir.Exists ? dir.GetFiles("godot*.log").Where(f => f.Name != "godot.log").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault()?.FullName : null;
        }
        catch { return null; }
    }
}

/// <summary>
/// Hängt sich an Godots Log (Godot 4.5+): Fehler, Skript- und Shaderfehler (auch C#-Ausnahmen aus Rückrufen) landen in einer
/// Warteschlange, die der Hauptfaden leert. Wird aus beliebigen Fäden gerufen: hier keine Godot-Aufrufe, nur einreihen.
/// Warnungen und normale Ausgaben werden nicht überschrieben (keine Belegung je Print).
/// </summary>
public partial class FehlerLogger : Logger
{
    internal readonly ConcurrentQueue<(string text, string ort)> Eingang = new();

    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        if (errorType == (int)ErrorType.Warning) return;
        string text = string.IsNullOrEmpty(rationale) ? code : (string.IsNullOrEmpty(code) || rationale.Contains(code) ? rationale : rationale + "\n" + code);
        Melden(text ?? "?", $"{file}:{line} {function}");
    }

    internal void Melden(string text, string ort)
    {
        if (Eingang.Count < 64) Eingang.Enqueue((text, ort));
    }
}
