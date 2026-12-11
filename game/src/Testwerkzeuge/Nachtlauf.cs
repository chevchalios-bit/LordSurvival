using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;

namespace LordSurvival;

/// <summary>
/// Nachtlauf L11 (Lord 8.12., docs/LEISTUNG.md): <c>-- --nachtlauf [--tage N] [--tagesminuten M]</c>.
/// Ein Bot spielt in der festen Testwelt N Spieltage (Standard 3, je M = 20 echte Minuten): läuft zwischen Dorf und Hof,
/// durchsucht Kisten und nimmt alles, kämpft gegen nahe Zombies, springt bei Hindernissen und meldet, wo er feststeckt.
/// Am letzten Tag um 22 Uhr beginnt die Hordennacht (Blutmond) bis 4 Uhr.
/// Je Spieltag ein Messlauf über die vorhandene Messung (StartMeasure/FinishMeasure, gleiche Zeilen in messlaeufe.txt, Prüfregel R),
/// die Hordennacht als eigene Phase. Der Bericht liegt in tests/results/nachtlauf/&lt;Datum&gt;/NACHTLAUF.md und wird nach jeder Phase
/// fortgeschrieben, so bleibt bei einem Absturz der Stand bis dahin erhalten (das Startskript ergänzt dann „ABSTURZ“).
/// Figur unverwundbar (sonst verfälscht der Todesbildschirm die Messung). Keine Abfragen von außen während des Laufs.
/// </summary>
public partial class Main
{
    private bool _nachtlaufAn, _nlBereit;
    private int _nlTage = 3;
    private double _nlTagesMinuten = 20;
    private string _nlOrdner, _nlLetzteWelt;
    private readonly List<(string name, double spielMinuten)> _nlPhasen = new();
    private int _nlPhase = -1;
    private readonly List<string> _nlErgebnisse = new();
    private readonly List<string> _nlFest = new();
    private DateTime _nlStart;
    private int _nlKillsStart, _nlKisten, _nlFeststecken, _nlTode, _nlSchlaege;
    private string _nlLadezeit = "noch nicht gemessen";
    // Bot-Zustand (vorab angelegt, keine Belegung je Takt)
    private readonly List<int> _nlZiele = new();
    private int _nlZiel, _nlTakt, _nlHaengt, _nlFensterTakte = -1;
    private Vector3 _nlLetztePos;
    private float _nlPruefUhr, _nlSchlagPause;
    private static MethodInfo _nlAngriff, _nlAllesNehmen;
    // Ereignisse je gemessenem Bild (Leistungsprüfer 8.12.: Spalte „ereignis“, Sprünge getrennt ausweisen)
    private const int NlKisteAuf = 1, NlKisteZu = 2, NlTeleport = 4, NlNachtsprung = 8, NlSicherung = 16, NlRucksackAuf = 32, NlRucksackZu = 64, NlFormenAuf = 128, NlFormenZu = 256, NlZombieTot = 512;
    private static readonly string[] NlEreignisNamen = { "kiste_auf", "kiste_zu", "teleport", "nachtsprung", "sicherung", "rucksack_auf", "rucksack_zu", "formen_auf", "formen_zu", "zombie_tot" };
    private int _nlKillsBild;   // Zählerstand im vorigen Messbild (zombie_tot, Leistungsprüfer 10.12.)
    // Formenmenü im Baumodus (Leistungsprüfer 9.12.: Vorwärmen am PC belegen): einmal je Spieltag bei 50 %
    private double _nlFormenZeit = -1;
    private int _nlFormen;
    private bool _nlFensterFormen;
    // Rucksack (Leistungsprüfer 8.12.: gepooltes Fenster am PC prüfen): je Tag 2×, in der Hordennacht 1×, Zeitpunkte in Messsekunden
    private readonly List<double> _nlRucksackZeiten = new();
    private int _nlRucksackNaechster, _nlRucksack;
    private bool _nlFensterRucksack;
    private double _nlPhaseSek;
    private string _nlLetzteZeile = "";
    private int _nlEreignis;
    private readonly List<ushort> _nlEreignisse = new();
    /// <summary>Bilder bis so lange nach Teleport/Nachtsprung zählen als „Nachladen nach Sprung“, nicht ins p99/p99,9.</summary>
    private const double NlSprungFensterMs = 500;

    private void NachtlaufStart(string[] args)
    {
        _nachtlaufAn = true; _testwelt = true; _testweltStartOffen = true; _testweltHordeNach = 0;
        int i = Array.IndexOf(args, "--tage");
        if (i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int t) && t >= 1) _nlTage = Math.Min(t, 14);
        i = Array.IndexOf(args, "--tagesminuten");
        if (i >= 0 && i + 1 < args.Length && double.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out double m) && m >= 1) _nlTagesMinuten = m;
        _nlStart = DateTime.Now;
        _nlOrdner = ProjektOrdner(Path.Combine("tests", "results", "nachtlauf", _nlStart.ToString("yyyy-MM-dd_HHmm")));
        Directory.CreateDirectory(_nlOrdner);
        try { _nlLetzteWelt = File.Exists(LastWorldFile) ? File.ReadAllText(LastWorldFile) : null; } catch { }
        // wie die Messstrecke: Grafik Hoch, exklusives Vollbild ohne VSync (echte Bildrate am PC)
        _hud.QualityOpt.Selected = 0;
        if (DisplayServer.GetName() != "headless")
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen);
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        }
        Engine.MaxFps = 0;
        // Cloud mit 3–20 FPS: Godot kappt sonst auf 6 Physikschritte je Bild und die Spielzeit läuft langsamer (Beta-Tester)
        if (DisplayServer.GetName() == "headless" || RenderingServer.GetVideoAdapterName().Contains("llvmpipe", StringComparison.OrdinalIgnoreCase)) Engine.MaxPhysicsStepsPerFrame = 40;
        _nlAngriff = typeof(Player).GetMethod("Attack", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        _nlAllesNehmen = typeof(UI.Loot.ContainerWindow).GetMethod("TakeAll", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        GD.Print($"NACHTLAUF: {_nlTage} Spieltage à {_nlTagesMinuten:0.#} min, Bericht {_nlOrdner}");
        _nlWelt = true;   // StartWorld nimmt für den Nachtlauf den aktuellen Weltstand (NachtlaufGenerator)
        StartWorld(TestweltSeed, null, false);
    }

    internal void NachtlaufLadezeit() => _nlLadezeit = LadezeitText();

    /// <summary>Je Bild: warten, bis die Welt steht und das Gelände geladen ist, dann Phasen planen und die erste Messung starten.</summary>
    private void NachtlaufTick(double delta)
    {
        if (!_playing || _busy || _nlBereit || _terrain == null) return;
        if (_terrain.PendingJobs > 0 || _wacheSeitStart < 5) return;
        _nlBereit = true;
        _clock.RealMinutesPerDay = _nlTagesMinuten;
        _player.Surv.HealthMax = 1e9f; _player.Surv.Health = 1e9f;
        _nlKillsStart = _kills;
        // Phasen: volle Tage ab jetzt (8 Uhr), am letzten Tag bis 22 Uhr, dann Hordennacht bis 4:10 Uhr
        double jetzt = _clock.GameMinutes % 1440;
        for (int d = 1; d < _nlTage; d++) _nlPhasen.Add(($"nachtlauf_tag{d}", 1440));
        _nlPhasen.Add(($"nachtlauf_tag{_nlTage}", Math.Max(60, 22 * 60 - jetzt - 2)));
        _nlPhasen.Add(("nachtlauf_hordennacht", 6 * 60 + 10));
        NachtlaufZiele();
        NachtlaufBericht(false);
        NachtlaufNaechstePhase();
    }

    private void NachtlaufNaechstePhase()
    {
        _nlPhase++;
        if (_nlPhase >= _nlPhasen.Count) { NachtlaufEnde(); return; }
        var (name, spielMin) = _nlPhasen[_nlPhase];
        bool nacht = name.EndsWith("hordennacht");
        if (nacht) HordennachtJetzt();
        double sek = spielMin / _clock.GameMinutesPerRealSecond;
        GD.Print($"NACHTLAUF: Phase {name}, {spielMin / 60:0.#} Spielstunden = {sek / 60:0.#} min");
        _nlEreignisse.Clear(); _nlEreignisse.Capacity = Math.Max(_nlEreignisse.Capacity, SystemBudget.FramesFor(sek));
        // Phasenwechsel: FinishMeasure schreibt die CSV (bis 40 MB) und räumt Listen ab → GC-Lauf im Folgebild; kein Fehlerbericht dafür
        _wacheRuheBis = _now + 2;
        StartMeasure(name, sek);
        _nlKillsBild = _kills;   // Kills zwischen den Phasen nicht als zombie_tot im ersten Bild zählen (Code-QS P2)
        if (nacht) _nlEreignis |= NlNachtsprung;
        _nlRucksackZeiten.Clear(); _nlRucksackNaechster = 0; _nlPhaseSek = sek;
        if (nacht) _nlRucksackZeiten.Add(sek * 0.5); else { _nlRucksackZeiten.Add(sek * 0.3); _nlRucksackZeiten.Add(sek * 0.7); }
        _nlFormenZeit = nacht ? -1 : sek * 0.5;
    }

    /// <summary>Je gemessenem Bild aus ProcessGemessen: Ereignis des Bots (seit dem letzten Bild) festhalten. Keine Belegung (Liste vorab groß).</summary>
    private void NachtlaufEreignisBild()
    {
        int e = _nlEreignis | (_saving ? NlSicherung : 0) | (_kills != _nlKillsBild ? NlZombieTot : 0);
        _nlKillsBild = _kills;
        _nlEreignisse.Add((ushort)e);
        _nlEreignis = 0;
    }

    private string NachtlaufEreignisText(int i)
    {
        if (i < 0 || i >= _nlEreignisse.Count || _nlEreignisse[i] == 0) return "";
        int e = _nlEreignisse[i];
        return string.Join("+", Enumerable.Range(0, NlEreignisNamen.Length).Where(k => (e & (1 << k)) != 0).Select(k => NlEreignisNamen[k]));
    }

    /// <summary>Aus FinishMeasure (statt Bilder und Beenden): Ergebnis der Phase festhalten, Bericht fortschreiben, nächste Phase.
    /// Bilder bis 0,5 s nach Teleport/Nachtsprung gehen nicht ins Urteil (Nachladen nach Sprung, getrennt ausgewiesen); Kistenfenster zählen mit.</summary>
    private void NachtlaufMessungFertig(FrameStats.Summary sAlle, string kopf, string ursachen)
    {
        var c = CultureInfo.GetCultureInfo("de-DE");
        var gewertet = new List<double>(_measure.Count);
        int sprungBilder = 0; double sprungMax = 0, rest = 0;
        for (int i = 0; i < _measure.Count; i++)
        {
            if (i < _nlEreignisse.Count && (_nlEreignisse[i] & (NlTeleport | NlNachtsprung)) != 0) rest = NlSprungFensterMs;
            if (rest > 0) { sprungBilder++; sprungMax = Math.Max(sprungMax, _measure[i]); rest -= _measure[i]; continue; }
            gewertet.Add(_measure[i]);
        }
        var s = FrameStats.Compute(gewertet);
        string sprung = string.Format(c, "Nachladen nach Sprung: Max {0:0.0} ms ({1} Bilder bis {2:0} ms nach Teleport/Nachtsprung, nicht im Urteil)", sprungMax, sprungBilder, NlSprungFensterMs);
        // längste Bilder mit Merkmalen und Ereignis dieses und des vorigen Bildes
        double t0 = 0; var zeit = new double[_measure.Count];
        for (int i = 0; i < _measure.Count; i++) { t0 += _measure[i]; zeit[i] = t0 / 1000.0; }
        string laengste = string.Join(", ", Enumerable.Range(0, _measure.Count).OrderByDescending(i => _measure[i]).Take(10).OrderBy(i => i).Select(i =>
            string.Format(c, "{0:0.00} ms @ {1:0.0} s [{2}] Ereignis {3}/vorher {4}", _measure[i], zeit[i], i < _measureFlags.Count && RucklerText(_measureFlags[i]) is { Length: > 0 } rf ? rf : "ohne",
                NachtlaufEreignisText(i) is { Length: > 0 } e1 ? e1 : "–", NachtlaufEreignisText(i - 1) is { Length: > 0 } e0 ? e0 : "–")));
        WriteLog("messlaeufe.txt", $"{_measureName} (gewertet ohne Sprünge): {s.RucklerText}\n{sprung}\nLängste Bilder mit Ereignis: {laengste}\n\n", true);
        _nlErgebnisse.Add(string.Format(c, "| {0} | {1:0.0} | {2:0.0} | {3:0.00} | {4:0.00} | {5:0.0} | {6} | {7} | {8} | {9} |",
            _measureName.Replace("nachtlauf_", ""), s.Seconds / 60, s.AvgFps, s.P99Ms, s.P999Ms, s.MaxMs, s.Ruckler, s.Freezes, s.RucklerFrei ? "ruckelfrei" : (s.Freezes > 0 ? "FREEZE" : "RUCKLER"), ursachen));
        _nlDetails.Append($"### {_measureName}\n\n{kopf}\n\nGewertet (ohne Nachladen nach Sprung):\n\n```\n{s.ToText()}\n```\n\n{sprung}\n\nAlle Bilder: p99 {sAlle.P99Ms.ToString("0.00", c)} ms, p99,9 {sAlle.P999Ms.ToString("0.00", c)} ms, Max {sAlle.MaxMs.ToString("0.0", c)} ms\n\nLängste Bilder (mit Ereignis dieses/vorigen Bildes): {laengste}\n\n");
        _nlLetzteZeile = string.Format(c, "Nachtlauf {0}: Ø {1:0} FPS · p99 {2:0.00} ms · p99,9 {3:0.00} ms · max {4:0.0} ms · {5}", _measureName.Replace("nachtlauf_", ""), s.AvgFps, s.P99Ms, s.P999Ms, s.MaxMs, s.RucklerFrei ? "ruckelfrei" : (s.Freezes > 0 ? "FREEZE" : "RUCKLER"));
        NachtlaufBericht(false);
        NachtlaufNaechstePhase();
    }

    private readonly StringBuilder _nlDetails = new();

    private void NachtlaufEnde()
    {
        _nachtlaufAn = false;
        _wacheRuheBis = _now + 30;   // letzte CSV, Bericht und Endbild: kein Fehlerbericht mehr
        bool fehler = WacheArten.Keys.Any(k => k is "ausnahme" or "fehler" or "absturz" or "freeze");
        NachtlaufBericht(true);
        // Spielstand des Bots nicht als „letzte Welt“ stehen lassen (Weiterspielen soll Lords Welt laden)
        try { if (_nlLetzteWelt != null) File.WriteAllText(LastWorldFile, _nlLetzteWelt); } catch { }
        GD.Print("NACHTLAUF: Ende" + (fehler ? " mit Fehlerberichten" : ""));
        NachtlaufBildUndEnde(fehler ? 2 : 0);
    }

    /// <summary>Leistungsprüfer 8.12.: am Ende ein Bild mit Leistungsanzeige und den Werten der Hordennacht für Discord
    /// (wie MessBilderUndEnde, erst nach der Messung). Ablage tests/results/nachtlauf/&lt;Datum&gt;/nachtlauf_bild.jpg.</summary>
    private async void NachtlaufBildUndEnde(int code)
    {
        try
        {
            if (DisplayServer.GetName() != "headless" && _nlOrdner != null)
            {
                if (_dialogOpen) CloseDialog();
                _hud.Visible = true; _hud.PerfVisible = true;
                _hud.Message(_nlLetzteZeile, _now, 30f);
                double bis = _now + 3;
                while (_now < bis) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                GetViewport().GetTexture().GetImage().SaveJpg(Path.Combine(_nlOrdner, "nachtlauf_bild.jpg"), 0.85f);
            }
        }
        catch (Exception e) { GD.PushError("Nachtlauf-Bild: " + e.Message); }
        GetTree().Quit(code);
    }

    private void NachtlaufBericht(bool fertig)
    {
        var c = CultureInfo.GetCultureInfo("de-DE");
        var sb = new StringBuilder();
        sb.Append($"# Nachtlauf L11 · {Version} · {_nlStart:yyyy-MM-dd HH:mm}\n\n");
        sb.Append(fertig ? "**Stand: ENDE** (sauber beendet)\n\n" : $"**Stand: läuft** (Phase {Math.Max(0, _nlPhase) + 1} von {_nlPhasen.Count}, Zwischenstand {DateTime.Now:HH:mm})\n\n");
        sb.Append($"- Testwelt Seed {TestweltSeed} · {_nlTage} Spieltage à {_nlTagesMinuten:0.#} min · Hordennacht am letzten Tag 22–4 Uhr\n");
        sb.Append($"- System: CPU {OS.GetProcessorName()} · GPU {RenderingServer.GetVideoAdapterName()} · {DisplayServer.GetName()}{(DisplayServer.GetName() == "headless" ? " (ohne Bild: FPS nicht aussagekräftig, nur Stabilität)" : "")}\n");
        sb.Append($"- Laufzeit {(DateTime.Now - _nlStart).TotalMinutes:0} min · Ladezeit: {_nlLadezeit}\n");
        sb.Append($"- Kosten der Fehlerwache: {WacheKostenText()}\n");
        sb.Append($"- Bot: {_kills - _nlKillsStart} Zombies erledigt, {_nlSchlaege} Schläge, {_nlKisten} Kisten durchsucht, {_nlRucksack}× Rucksack, {_nlFormen}× Formenmenü, {_nlFeststecken}× festgesteckt, {_nlTode} Tode\n");
        sb.Append(string.Format(c, "- Speicher am Ende: verwaltet {0:0} MB · Godot statisch Spitze {1:0} MB · GC 0/1/2 {2}/{3}/{4}\n",
            GC.GetTotalMemory(false) / 1048576.0, OS.GetStaticMemoryPeakUsage() / 1048576.0, GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2)));
        int berichte = WacheArten.Values.Sum();
        sb.Append($"- Fehlerberichte: {(berichte == 0 ? "keine" : string.Join(", ", WacheArten.Select(kv => $"{kv.Key} {kv.Value}")))}\n\n");
        sb.Append(string.Format(c, "## Phasen (Prüfregel R: p99,9 ≤ {0:0.00} ms, kein Bild über {1:0.00} ms)\n\n", FrameStats.P999LimitMs, FrameStats.RucklerMs));
        sb.Append("Gewertet ohne Bilder bis 0,5 s nach Teleport/Nachtsprung (stehen je Phase als „Nachladen nach Sprung“ unten); Kistenfenster zählen mit. CSV mit Spalten haupt_cpu und ereignis unter user://leistung/.\n\n");
        sb.Append("| Phase | min | Ø FPS | p99 ms | p99,9 ms | Max ms | Ruckler | Freezes | R | Ursachen |\n|---|---|---|---|---|---|---|---|---|---|\n");
        foreach (var z in _nlErgebnisse) sb.Append(z).Append('\n');
        if (WacheOrdner.Count > 0) sb.Append("\n## Fehlerberichte (Ordner fehlerberichte/)\n\n").Append(string.Join("\n", WacheOrdner.Select(o => "- " + o))).Append('\n');
        if (_nlFest.Count > 0) sb.Append("\n## Wo der Bot festsaß (x, z)\n\n").Append(string.Join("\n", _nlFest.Select(o => "- " + o))).Append('\n');
        sb.Append("\n## Einzelwerte je Phase\n\n").Append(_nlDetails);
        try { File.WriteAllText(Path.Combine(_nlOrdner, "NACHTLAUF.md"), sb.ToString()); }
        catch (Exception e) { GD.PushError("Nachtlauf-Bericht: " + e.Message); }
    }

    /// <summary>Ziele des Bots: alle Kisten in Dorf und Hof (Haus-Behälter), als Rundweg nach nächstem Nachbarn ab dem Start.</summary>
    private void NachtlaufZiele()
    {
        _nlZiele.Clear();
        var offen = new List<int>();
        for (int k = 0; k < _containers.Count; k++)
        {
            var p = new Vector2(_containers[k].Pos.X, _containers[k].Pos.Z);
            if (_containers[k].Table.StartsWith("bunker")) continue;
            if (p.DistanceTo(_testDorf.Pos) <= _testDorf.Radius + 20 || (_testHof != null && p.DistanceTo(_testHof.Pos) <= _testHof.Radius + 20)) offen.Add(k);
        }
        var cur = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
        while (offen.Count > 0)
        {
            int best = 0; float bd = float.MaxValue;
            for (int k = 0; k < offen.Count; k++) { var p = new Vector2(_containers[offen[k]].Pos.X, _containers[offen[k]].Pos.Z); float d = p.DistanceSquaredTo(cur); if (d < bd) { bd = d; best = k; } }
            _nlZiele.Add(offen[best]); cur = new Vector2(_containers[offen[best]].Pos.X, _containers[offen[best]].Pos.Z); offen.RemoveAt(best);
        }
        _nlZiel = 0; _nlLetztePos = _player.GlobalPosition;
        GD.Print($"NACHTLAUF: {_nlZiele.Count} Kisten in {_testDorf.Name} und {_testHof?.Name}");
    }

    /// <summary>Bot je Physiktakt: kämpfen, sonst zur nächsten Kiste laufen und durchsuchen; Feststecken erkennen.</summary>
    private void NachtlaufPhysik(double delta)
    {
        if (!_playing || _busy || _player == null) return;
        if (_player.Surv.Dead) { _nlTode++; Respawn(false); _player.Surv.HealthMax = 1e9f; _player.Surv.Health = 1e9f; return; }
        if (!_nlBereit) return;
        float dt = (float)delta;
        _nlTakt++;
        _player.Surv.Health = _player.Surv.HealthMax; _player.Surv.Food = 90; _player.Surv.Water = 90; _player.Surv.Stamina = _player.Surv.StaminaMax;

        if (_nlFensterTakte >= 0)
        {
            // geöffnetes Behälterfenster: einen Moment offen lassen (UI-Pfad mitprüfen), alles nehmen, schließen
            if (--_nlFensterTakte == 30 && _window is UI.Loot.ContainerWindow cw) _nlAllesNehmen?.Invoke(cw, null);
            if (_nlFensterTakte <= 0) { _nlFensterTakte = -1; if (_window != null || _dialogOpen) { CloseDialog(); _nlEreignis |= _nlFensterFormen ? NlFormenZu : _nlFensterRucksack ? NlRucksackZu : NlKisteZu; } if (_nlFensterFormen) SetBuildMode(false); _nlFensterRucksack = false; _nlFensterFormen = false; }
            NlLoslassen();
            return;
        }

        var p = _player.GlobalPosition;
        // Kampf: nächster Zombie innerhalb 2,6 m (alle 6 Takte gesucht)
        _nlSchlagPause -= dt;
        if (_nlTakt % 6 == 0 && _sim != null)
        {
            int best = -1; float bd = 2.6f * 2.6f;
            for (int i = 0; i < ZombieSim.Capacity; i++)
            {
                if (_sim.State[i] == ZState.Free) continue;
                float dx = _sim.X[i] - p.X, dz = _sim.Z[i] - p.Z, d = dx * dx + dz * dz;
                if (d < bd) { bd = d; best = i; }
            }
            if (best >= 0)
            {
                NlLoslassen();
                _player.SetLook(MathF.Atan2(-(_sim.X[best] - p.X), -(_sim.Z[best] - p.Z)), -0.15f);
                if (_nlSchlagPause <= 0 && _nlAngriff != null) { _nlAngriff.Invoke(_player, null); _nlSchlaege++; _nlSchlagPause = 0.45f; }
                return;
            }
        }
        if (_nlSchlagPause > 0.2f) return;   // noch im Schlag

        // Rucksack öffnen (gleicher Weg wie Taste Tab), einen Moment offen lassen, schließen
        if (_measuring && _nlRucksackNaechster < _nlRucksackZeiten.Count && _nlPhaseSek - _measureLeft >= _nlRucksackZeiten[_nlRucksackNaechster] && !_dialogOpen)
        {
            _nlRucksackNaechster++; _nlRucksack++;
            NlLoslassen();
            OpenCraftWindow(-1); _nlEreignis |= NlRucksackAuf; _nlFensterRucksack = true; _nlFensterTakte = 60;
            return;
        }
        // Formenmenü öffnen (gleicher Weg wie Taste B, dann V/Mausrad-Klick im Baumodus), offen lassen, schließen, Baumodus aus
        if (_measuring && _nlFormenZeit >= 0 && _nlPhaseSek - _measureLeft >= _nlFormenZeit && !_dialogOpen)
        {
            _nlFormenZeit = -1; _nlFormen++;
            NlLoslassen();
            SetBuildMode(true); OpenShapeMenu(); _nlEreignis |= NlFormenAuf; _nlFensterFormen = true; _nlFensterTakte = 60;
            return;
        }

        if (_nlZiele.Count == 0) { NlLoslassen(); return; }
        int ziel = _nlZiele[_nlZiel % _nlZiele.Count];
        var zp = _containers[ziel].Pos;
        var zu = new Vector2(zp.X - p.X, zp.Z - p.Z);
        float dist = zu.Length();
        if (dist < 1.8f)
        {
            NlLoslassen();
            _player.SetLook(MathF.Atan2(-zu.X, -zu.Y), -0.3f);
            if (!_looted.Contains(ziel)) { _looted.Add(ziel); _nlKisten++; OpenContainerWindow(ziel); _nlEreignis |= NlKisteAuf; _nlFensterTakte = 60; }
            _nlZiel++; _nlHaengt = 0;
            return;
        }
        _player.SetLook(MathF.Atan2(-zu.X, -zu.Y), 0f);
        Input.ActionPress(SN.S("vor"));
        if (dist > 20) Input.ActionPress(SN.S("sprinten")); else Input.ActionRelease(SN.S("sprinten"));

        // Feststecken: alle 3 s weniger als 0,7 m vorangekommen → springen; nach 4 Prüfungen Sprung ans Ziel und merken
        _nlPruefUhr += dt;
        if (_nlPruefUhr >= 3f)
        {
            _nlPruefUhr = 0;
            if (new Vector2(p.X - _nlLetztePos.X, p.Z - _nlLetztePos.Z).Length() < 0.7f)
            {
                _nlHaengt++;
                Input.ActionPress(SN.S("springen"));
                if (_nlHaengt >= 4)
                {
                    _nlFeststecken++;
                    if (_nlFest.Count < 25) _nlFest.Add(string.Format(CultureInfo.InvariantCulture, "{0:0.0}, {1:0.0} (auf dem Weg zur Kiste {2}, {3:0} m entfernt)", p.X, p.Z, ziel, dist));
                    var neu = new Vector3(zp.X, _w.Height(zp.X, zp.Z) + 0.3f, zp.Z);
                    _player.GlobalPosition = neu; _player.ResetMotion(); _nlEreignis |= NlTeleport;
                    _nlHaengt = 0; _nlZiel++;
                }
            }
            else _nlHaengt = 0;
            _nlLetztePos = p;
        }
        else if (_nlPruefUhr > 0.2f) Input.ActionRelease(SN.S("springen"));
        // Rundweg fertig: alle Kisten wieder als undurchsucht zählen lassen und von vorn (Beute bleibt leer, Laufen und Kämpfen gehen weiter)
        if (_nlZiel >= _nlZiele.Count) _nlZiel = 0;
    }

    private static void NlLoslassen()
    {
        Input.ActionRelease(SN.S("vor")); Input.ActionRelease(SN.S("sprinten")); Input.ActionRelease(SN.S("springen"));
    }
}
