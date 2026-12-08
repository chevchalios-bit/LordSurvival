using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival;

/// <summary>
/// Testwerkzeuge fürs Grundgerüst (Lord 8.12.): feste Testwelt, automatische Fehlerberichte, Nachtlauf, Ladezeiten,
/// Debug-Menü, Spielstand-Sicherung vor neuer Version, Änderungsprotokoll. Alles in eigenen Dateien unter src/Testwerkzeuge/;
/// in Main.cs stehen nur die Einhängepunkte (TestwerkzeugeStart, TestweltSetup, NachtlaufMessungFertig, WacheBild).
/// Nichts davon belegt im Normalbetrieb Speicher je Bild (Master 10d, keine GC-Ruckler).
/// </summary>
public partial class Main
{
    /// <summary>Knoten, der auch im Menü und in der Pause tickt (Fehlerwache, Ladezeiten, Debug-Menü).</summary>
    private Testwerkzeug _werkzeug;

    /// <summary>Aus _Ready nach dem Aufbau des Menüs: Wache an, Ladezeit Start→Menü, Sicherung bei neuer Version, Startarten.</summary>
    private void TestwerkzeugeStart(string[] args)
    {
        _werkzeug = new Testwerkzeug { Name = "Testwerkzeug", Spiel = this, ProcessMode = ProcessModeEnum.Always };
        AddChild(_werkzeug);
        WacheStart();
        LadezeitMenueBereit();
        VersionsWechsel();
        DebugMenueInit();
        // Hauptmenü: Knopf „Testwelt“ direkt unter „Neue Welt“ (feste Szene für Tests, Lord 8.12.)
        if (_hud.BtnNew?.GetParent() is Node menue)
        {
            var knopf = new Button { Text = "Testwelt (fester Seed, Hordennacht nach 5 min)", CustomMinimumSize = _hud.BtnNew.CustomMinimumSize, Theme = _hud.BtnNew.Theme };
            knopf.Pressed += () => TestweltStart(System.Array.Empty<string>());
            menue.AddChild(knopf);
            menue.MoveChild(knopf, _hud.BtnNew.GetIndex() + 1);
        }
        if (args.Contains("--nachtlauf")) NachtlaufStart(args);
        else if (args.Contains("--testwelt") || args.Contains("--ladezeit")) TestweltStart(args);
    }

    /// <summary>
    /// Ordner neben dem Projekt (Repo-Wurzel): beim Start aus dem Projekt res://.., beim Export der Ordner über der Exe (builds\..).
    /// So liegen Berichte am PC immer unter I:\LordSurvival\…
    /// </summary>
    internal static string ProjektOrdner(string unter)
    {
        string basis = OS.HasFeature("template") ? Path.GetDirectoryName(OS.GetExecutablePath()) : ProjectSettings.GlobalizePath("res://");
        return Path.GetFullPath(Path.Combine(basis, "..", unter));
    }

    // ------------------------------------------------------------------ Ladezeiten

    /// <summary>Ziele (Vorschlag, docs/LEISTUNG.md L12): Start bis Menü, Weltaufbau bis spielbar, bis Gelände im Umkreis fertig.</summary>
    internal const double LadeZielMenue = 5, LadeZielSpielbar = 20, LadeZielGelaende = 30;
    private double _ladeMenue = -1, _ladeSpielbar = -1, _ladeGelaende = -1;
    private readonly Stopwatch _ladeUhr = new();
    private bool _ladeLief, _ladeGespielt;
    private string _ladeSeed;

    private void LadezeitMenueBereit()
    {
        try { _ladeMenue = (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds; }
        catch { _ladeMenue = Time.GetTicksMsec() / 1000.0; }
    }

    /// <summary>Je Bild aus dem Werkzeug-Knoten, ohne Belegung: Weltaufbau erkennen (_busy) und Ende des Geländeladens.</summary>
    private void LadezeitTick()
    {
        if (_busy && !_ladeLief) { _ladeLief = true; _ladeGespielt = false; _ladeSpielbar = _ladeGelaende = -1; _ladeUhr.Restart(); return; }
        if (!_ladeLief) return;
        if (!_busy && _playing && !_ladeGespielt) { _ladeGespielt = true; _ladeSpielbar = _ladeUhr.Elapsed.TotalSeconds; _ladeSeed = _w?.Cfg.Seed; }
        if (_ladeGespielt && _terrain != null && _terrain.PendingJobs == 0)
        {
            _ladeGelaende = _ladeUhr.Elapsed.TotalSeconds;
            _ladeLief = false;
            LadezeitFertig();
        }
        else if (_ladeUhr.Elapsed.TotalSeconds > 300) { _ladeLief = false; _ladeGelaende = _ladeUhr.Elapsed.TotalSeconds; LadezeitFertig(); }
    }

    internal string LadezeitText() => string.Format(System.Globalization.CultureInfo.GetCultureInfo("de-DE"),
        "Start bis Menü {0:0.0} s (Ziel ≤ {3:0} s) · Welt spielbar {1:0.0} s (Ziel ≤ {4:0} s) · Gelände fertig {2:0.0} s (Ziel ≤ {5:0} s)",
        _ladeMenue, _ladeSpielbar, _ladeGelaende, LadeZielMenue, LadeZielSpielbar, LadeZielGelaende);

    internal bool LadezeitImZiel => _ladeMenue <= LadeZielMenue && _ladeSpielbar >= 0 && _ladeSpielbar <= LadeZielSpielbar && _ladeGelaende <= LadeZielGelaende;

    private void LadezeitFertig()
    {
        string zeile = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss};{Version};{_ladeSeed};{_ladeMenue:0.00};{_ladeSpielbar:0.00};{_ladeGelaende:0.00};{OS.GetProcessorName()};{RenderingServer.GetVideoAdapterName()}\n";
        try
        {
            string f = Path.Combine(SaveRoot, "logs", "ladezeiten.csv");
            Directory.CreateDirectory(Path.GetDirectoryName(f));
            if (!File.Exists(f)) File.WriteAllText(f, "zeit;version;seed;menue_s;spielbar_s;gelaende_s;cpu;gpu\n");
            File.AppendAllText(f, zeile);
        }
        catch (Exception e) { GD.PushWarning("Ladezeiten nicht schreibbar: " + e.Message); }
        GD.Print("LADEZEIT: " + LadezeitText());
        if (!LadezeitImZiel && !_nachtlaufAn && !_ladezeitLauf && DisplayServer.GetName() != "headless") Bericht("ladezeit", "Ladezeit über dem Ziel", LadezeitText(), true);
        if (_nachtlaufAn) NachtlaufLadezeit();
        if (_ladezeitLauf) LadezeitLaufEnde();
    }

    /// <summary>--ladezeit: Testwelt laden, Werte nach tests/results/ladezeit_*.md schreiben, beenden (Code 0 = im Ziel, 1 = darüber).</summary>
    private bool _ladezeitLauf;

    private void LadezeitLaufEnde()
    {
        bool ok = LadezeitImZiel;
        try
        {
            string res = ProjektOrdner(Path.Combine("tests", "results"));
            Directory.CreateDirectory(res);
            File.WriteAllText(Path.Combine(res, $"ladezeit_{DateTime.Now:yyyyMMdd_HHmm}.md"),
                $"# Ladezeiten (L12, docs/LEISTUNG.md)\n\n{Version} · Seed {_ladeSeed} · {DateTime.Now:yyyy-MM-dd HH:mm} · CPU {OS.GetProcessorName()} · GPU {RenderingServer.GetVideoAdapterName()} · {DisplayServer.GetName()}\n\n" +
                $"{LadezeitText()}\n\nErgebnis: {(ok ? "im Ziel" : "ÜBER DEM ZIEL")}\n");
        }
        catch (Exception e) { GD.PushError("Ladezeit-Ergebnis: " + e.Message); }
        GetTree().Quit(ok ? 0 : 1);
    }

    // ------------------------------------------------------------------ Spielstand-Sicherung und Änderungsprotokoll

    private string _neuSeitVersion;

    /// <summary>
    /// Läuft eine neue Version zum ersten Mal, werden vorher alle Spielstände nach user://sicherung_versionen/&lt;alte Version&gt;_&lt;Datum&gt;/ kopiert
    /// (die letzten 5 Sicherungen bleiben). Danach zeigt das Menü „Neu in dieser Version“.
    /// </summary>
    private void VersionsWechsel()
    {
        try
        {
            string merk = Path.Combine(SaveRoot, "letzte_version.txt");
            string alt = File.Exists(merk) ? File.ReadAllText(merk).Trim() : null;
            if (alt == Version) return;
            string saves = Path.Combine(SaveRoot, "saves");
            if (alt != null && Directory.Exists(saves) && Directory.EnumerateFiles(saves, "*", SearchOption.AllDirectories).Any())
            {
                string root = Path.Combine(SaveRoot, "sicherung_versionen");
                string ziel = Path.Combine(root, $"{LordSurvival.Save.SaveSystem.Sanitize(alt)}_{DateTime.Now:yyyyMMdd_HHmmss}");
                KopiereOrdner(saves, ziel);
                foreach (var d in new DirectoryInfo(root).GetDirectories().OrderByDescending(d => d.CreationTimeUtc).Skip(5)) d.Delete(true);
                GD.Print($"Spielstände von {alt} gesichert nach {ziel}");
            }
            File.WriteAllText(merk, Version);
            _neuSeitVersion = alt ?? "";
        }
        catch (Exception e) { GD.PushError("Spielstand-Sicherung vor neuer Version fehlgeschlagen: " + e.Message); }
    }

    internal static void KopiereOrdner(string von, string nach)
    {
        Directory.CreateDirectory(nach);
        foreach (var f in Directory.GetFiles(von)) File.Copy(f, Path.Combine(nach, Path.GetFileName(f)), true);
        foreach (var d in Directory.GetDirectories(von)) KopiereOrdner(d, Path.Combine(nach, Path.GetFileName(d)));
    }

    /// <summary>Änderungsprotokoll aus game/data/aenderungen.md (eingebettet, auch im Export): Abschnitt der aktuellen Version.</summary>
    internal static string Aenderungen(string version, int maxZeilen = 14)
    {
        try
        {
            using var s = typeof(Main).Assembly.GetManifestResourceStream("LordSurvival.data.aenderungen.md");
            if (s == null) return null;
            using var r = new StreamReader(s);
            var zeilen = r.ReadToEnd().Replace("\r", "").Split('\n');
            int start = Array.FindIndex(zeilen, z => z.StartsWith("## ") && z.Contains(version));
            if (start < 0) return null;
            var teil = zeilen.Skip(start + 1).TakeWhile(z => !z.StartsWith("## ")).Where(z => z.Trim().Length > 0).Take(maxZeilen);
            return string.Join("\n", teil.Select(z => z.TrimStart().StartsWith("- ") ? "• " + z.TrimStart()[2..] : z));
        }
        catch { return null; }
    }

    /// <summary>Text für das Hauptmenü (unter der Versionszeile): neu seit der letzten gespielten Version.</summary>
    internal string AenderungenMenueText()
    {
        if (_neuSeitVersion == null) return "";
        string a = Aenderungen(Version);
        return a == null ? "" : $"\n\nNeu in {Version}:\n{a}";
    }
}

/// <summary>Tickt immer (auch Menü/Pause): Fehlerwache, Ladezeiten, Debug-Menü, Nachtlauf-Bot. Keine Belegung je Bild.</summary>
public partial class Testwerkzeug : Node
{
    public Main Spiel;
    public override void _Process(double delta) => Spiel?.WerkzeugTick(delta);
    public override void _PhysicsProcess(double delta) => Spiel?.WerkzeugPhysik(delta);
    public override void _ExitTree() => Spiel?.WacheEnde();
}

public partial class Main
{
    internal void WerkzeugTick(double delta)
    {
        LadezeitTick();
        WacheTick(delta);
        DebugMenueTick();
        if (_nachtlaufAn) NachtlaufTick(delta);
    }

    internal void WerkzeugPhysik(double delta)
    {
        if (_nachtlaufAn) NachtlaufPhysik(delta);
        if (_testweltHordeNach > 0) TestweltHordeTick(delta);
        if ((DebugUnverwundbar || _nachtlaufAn) && _player != null) _player.Surv.Protect = 1f;   // Nachtlauf: schon ab Weltstart (Cloud-Lauf 8.12.: Tod vor Phasenbeginn)
    }
}
