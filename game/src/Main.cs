using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.Env;
using LordSurvival.Save;
using LordSurvival.UI;
using LordSurvival.World;

namespace LordSurvival;

/// <summary>Hauptprogramm: Spielablauf, Weltaufbau, Speichern, Leistungsmessung.</summary>
public partial class Main : Node3D
{
    public const string Version = "M2-0.43.1-cp";

    private Hud _hud;
    private WorldGen _w;
    private Node3D _worldRoot;
    private TerrainManager _terrain;
    private GrassField _grass;
    private EnvController _env;
    private ZombieSim _sim;
    /// <summary>Strom, Fallen, Geschütze (Master v19 S22, 10g).</summary>
    private LordSurvival.Power.PowerGame _power;
    private HordeDirector _hordes;
    private Population _pop;
    private ZombieRenderer _zr;
    private LordSurvival.Physics.CorpsePhysics _corpsePhys;
    private Player _player;
    private SaveSystem _saves;
    private readonly WorldClock _clock = new();
    private readonly List<BuildingFactory.ContainerInfo> _containers = new();
    private readonly HashSet<int> _looted = new();
    private readonly Containers _boxes = new();   // Kisteninhalte (Board V9, World/Containers.cs)
    private readonly List<Structure> _structs = new();
    private InteractWorld _iw = new();
    private readonly HashSet<int> _bunkersFound = new();
    private readonly HashSet<int> _bunkersPopulated = new();
    private QuestLog _quests = new();
    private float _questWave;
    private Interactable[] _houseDoor = Array.Empty<Interactable>();
    private double _doorMsg;
    private (int active, int done) _smokeQuest = (-1, 0);
    private bool _dialogOpen;
    private Interactable _lookInteract;
    private readonly Seating _seats = new();   // Sitzmöbel (Board M2-28, World/Seating.cs)
    private readonly Random _rnd = new();
    private readonly FrameStats _frames = new(1200);
    private readonly Stopwatch _simWatch = new();
    private double _simMs, _simMsMax;
    private bool _playing, _paused, _busy;
    private double _realPlay, _sinceSave, _now;
    private float _tSlow, _tAnnounce, _tHud, _tPerf, _tIndoor;
    private bool _indoors;
    private float _tLook;
    private string _prompt;
    private int _kills;
    private long _xpLost;   // Erfahrung, die der letzte Tod gekostet hat (Todesbild)
    private PlayerXp _xp = new();   // R-X1 Erfahrung und Stufe nach UL
    private BloodMoonState _bm = new();   // Blutmond (Kapitel 10)
    private float _tBlood; private double _bloodMsg;
    private Vector2 _spawn;
    private string _place = "";
    private readonly HashSet<int> _discovered = new();
    private List<TreasureMap> _maps = new();
    private StationState _hand = new() { Kind = StationKind.Hand };
    private List<StationState> _stations = new();
    private int _bed = -1;   // Bettplatz (Kapitel 02 Tod, 04 Basis)
    private readonly Dictionary<int, Interactable> _stationIt = new();
    private HashSet<string> _known = new();
    private BaseBuilder _build;
    private bool _buildMode;
    private BShape _bShape = BShape.Block;
    private string _bDoor;   // Öffnungsblock (BuildDoors, M2-27h) statt Form; null = Form aus dem Katalog
    private BMat _bMat = BMat.Holz;
    private int _bRot;
    private MeshInstance3D _ghost;
    private int _ghostKey = -1;
    private StandardMaterial3D _ghostOk, _ghostBad;
    private (int x, int y, int z) _bCell;
    private bool _bValid, _bGrounded;
    private string _bWhy;
    private int _craftedTools;
    private int _mapSerial;
    private readonly Dictionary<int, Node3D> _mapMarks = new();
    private HashSet<string> _challengesDone = new();
    private float _tChallenge;

    // Durchsuchen
    private int _searchId = -1; private float _searchT; private const float SearchTime = 1.3f;

    // Messlauf
    private bool _measuring; private double _measureLeft; private readonly List<double> _measure = new();
    private string _measureName = "";
    private int _quality;
    private string _lastSaveInfo = "noch keine";
    private bool _autoQuit;
    private double _autoSeconds = 60;   // --sekunden N: Dauer des automatischen Messlaufs (10d: 600 s)
    private readonly SystemBudget _sysBudget = new();
    private long _allocPrev;
    private int _gc0, _gc1, _gc2, _prevUploads, _prevSpawned;
    private bool _prevSlow;
    private readonly Dictionary<string, int> _spikeCauses = new();
    private readonly List<(int vis, int near, int chase, int draws, int up, int queue, int gc)> _measureExtra = new(16384);
    private int _gcAtStart;
    // Ruckler-Ursachen (Lord 8.12.: keine Nachladeruckler/Freezes, vor allem in der Hordennacht): Zustand des vorigen Bildes, ohne Belegung
    private int _prevBlood, _physSteps;
    private double _pipePrev, _nodesPrev;
    private readonly List<int> _measureFlags = new(16384);
    private readonly List<float> _measureHauptCpu = new(16384);
    private readonly List<float> _measureWand = new(16384);

    public override void _Ready()
    {
        RegisterInput();
        LordSurvival.Core.ThreadCpu.Vorbereiten(); // Eichen (Windows 20 ms) beim Laden, nicht im ersten Spielbild

        // VFX-Einhängepunkt 8: Blut passt sich dem getroffenen Bauteil-Material an (docs/VFX.md)
        LordSurvival.Vfx.VfxSystem.SurfaceResolver = r =>
        {
            if (r["collider"].AsGodotObject() is not Node c || !c.HasMeta("structure")) return null;
            int sid = c.GetMeta("structure").AsInt32();
            var st = _build != null && sid == _build.St.Id ? _build.St : sid >= 0 && sid < _structs.Count ? _structs[sid] : null;
            int pid = st?.PieceFromHit(r) ?? -1;
            return pid >= 0 ? LordSurvival.Vfx.VfxCatalog.FromMat(st.Pieces[pid].Mat) : null;
        };
        var args = OS.GetCmdlineUserArgs();
        // Klang (Sound-Designer 15.12.): AudioHub war noch nirgends im Spiel eingehängt, ohne ihn bleiben Schuss, Fahrzeuge, Hülsen und UI stumm.
        // Nicht im Testlauf (Dummy-Treiber, Messläufe wie bisher) und mit --ohne-klang abschaltbar.
        if (!args.Contains("--test") && !args.Contains("--ohne-klang") && LordSurvival.Audio.AudioHub.Instance == null) AddChild(new LordSurvival.Audio.AudioHub { Name = "AudioHub" });
        // Kapitel 10d: keine blockierenden Gen2-Sammlungen im laufenden Spiel; volle Bereinigung nur bei Ladepausen
        if (!args.Contains("--test")) System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;
        LoadBalance(args.Contains("--test"));
        LoadSettings(args.Contains("--test"));
        if (LordSurvival.World.PoiCli.Handle(args) is int poiCode) { GetTree().Quit(poiCode); return; }   // --poi-katalog / --poi-pruefen (World/Poi/PoiCli.cs)
        if (LordSurvival.Tools.PoiEditor.PoiEditorScene.Starten(this, args)) return;   // --poi-editor [datei] (Tools/PoiEditor, scenes/poi_editor.tscn)
        if (args.Contains("--test"))
        {
            string outDir = ProjectSettings.GlobalizePath("res://").TrimEnd('/', '\\');
            outDir = Path.GetFullPath(Path.Combine(outDir, "..", "tests", "results"));
            bool ok = Tests.TestRunner.RunAll(outDir);
            GetTree().Quit(ok ? 0 : 1);
            return;
        }

        Art.Init();
        Structure.InitMaterials();
        _hud = new Hud();
        AddChild(_hud);
        _hud.Show(false);
        InitUi();
        _hud.BtnNew.Pressed += () => StartWorld(_hud.SeedEdit.Text.Trim(), null, false);
        _hud.BtnStress.Pressed += () => StartWorld(_hud.SeedEdit.Text.Trim(), null, true);
        _hud.BtnContinue.Pressed += ContinueLast;
        _hud.BtnResume.Pressed += () => SetPaused(false);
        _hud.BtnSave.Pressed += () => SaveNow(true);
        _hud.BtnQuit.Pressed += Quit;
        _hud.BtnRespawn.Pressed += () => Respawn(false);
        _hud.BtnRespawnBed.Pressed += () => Respawn(true);
        RefreshMenu();
        ShowMenu(true);
        GetTree().AutoAcceptQuit = false;
        TestwerkzeugeStart(args);   // Fehlerwache, Ladezeiten, Debug-Menü, --testwelt/--nachtlauf/--ladezeit (src/Testwerkzeuge/)
        if (args.Contains("--smoke")) RunSmoke();
        if (args.Contains("--fahrradprobe")) RunFahrradprobe();
        else if (args.Contains("--motorradprobe")) RunFahrradprobe("motorrad");
        else if (args.Contains("--quadprobe")) RunFahrradprobe("quad");   // Vierrad (Vehicles/Vehicle.Vierrad.cs)   // Master v19 Kap. 11a (Vehicles/Main.Fahrradprobe.cs)
        if (args.Contains("--ausruestungsprobe")) RunAusruestungsprobe();
        if (args.Contains("--torprobe")) RunTorprobe();
        if (args.Contains("--bilder")) RunBilder();
        if (args.Contains("--messlauf")) MessstreckeStart(args);
        else if (args.Contains("--pflichttest"))
        {
            // automatischer Pflichttest mit Grafik: Qualität Hoch, Vollbild-Auflösung des Monitors, 60 s Messung, Ergebnis schreiben, beenden
            _autoQuit = true;
            int si = Array.IndexOf(args, "--sekunden");
            if (si >= 0 && si + 1 < args.Length && double.TryParse(args[si + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var sek) && sek >= 10) _autoSeconds = sek;
            _hud.QualityOpt.Selected = 0;
            // Messung der echten Leistung: exklusives Vollbild ohne VSync, sonst begrenzt der Bildtakt des Monitors (Lauf 7.12.: 143 Hz)
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen);
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
            Engine.MaxFps = 0;
            StartWorld("LORD-16", null, true);
        }
    }

    /// <summary>Rauchtest ohne Fenster: Welt aufbauen, Pflichttest-Szene simulieren, speichern, neu laden, beenden.</summary>
    // G-Rauch (Ober-QS 8.12.): Zeilen mit FEHLT, FEHLER, FAIL oder einer Ausnahme zählen als Fehlschlag, Rauchtest endet dann mit Code 1
    private int _smokeFails;
    private readonly List<string> _smokeFailLines = new();
    private static readonly string[] SmokeFailWords = { "FEHLT", "FEHLER", "FAIL", "Exception", "Ausnahme" };
    /// <summary>Regel G-Rauch: zählt diese Rauchtest-Zeile als Fehlschlag?</summary>
    public static bool SmokeLineFails(string line) { foreach (var w in SmokeFailWords) if (line.Contains(w, StringComparison.Ordinal)) return true; return false; }
    private void SmokeLine(string line)
    {
        GD.Print(line);
        if (SmokeLineFails(line)) { _smokeFails++; _smokeFailLines.Add(line); }
    }

    /// <summary>Freie, flache Stelle ohne Straße, Gebäude, Hindernis und Wald nahe dem Start (Rauchtest).</summary>
    private Vector3 SmokeFreeSpot()
    {
        var p = new Vector3(_spawn.X + 25, 0, _spawn.Y + 25);
        for (int k = 0; k < 400; k++)
        {
            float x = _spawn.X + 25 + (k % 20) * 9f, z = _spawn.Y + 25 + (k / 20) * 9f;
            if (_w.RoadMask(x, z) > 0.01f || _w.Obstacles.Find(x, z, 8f) >= 0 || _w.Slope(x, z) > 0.25f || _w.Forest(x, z) > 0.15f || _w.SettlementAt(x, z, 12f) != null) continue;
            p = new Vector3(x, 0, z); break;
        }
        p.Y = _w.Height(p.X, p.Z) + 0.2f;
        return p;
    }

    /// <summary>Längstes von n folgenden Bildern (Hauptfaden, ms), für gestuftes Fensteröffnen.</summary>
    private async System.Threading.Tasks.Task<double> SmokeWorstFrame(int n)
    {
        double worst = 0;
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < n; i++)
        {
            sw.Restart();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            worst = Math.Max(worst, sw.Elapsed.TotalMilliseconds);
        }
        return worst;
    }

    private async void RunSmoke()
    {
        _smokeLog = new SmokeLogger(); OS.AddLogger(_smokeLog);   // G-Rauch: auch Ausnahmen aus _Process anderer Knoten zählen
        try { await RunSmokeInner(); }
        catch (Exception e)
        {
            SmokeLine("RAUCHTEST Ausnahme: " + e.GetType().Name + ": " + e.Message);
            GD.Print("RAUCHTEST Stapel: " + e.StackTrace);   // Fundstelle für Code-QS
            SmokeEnd();
        }
    }

    private SmokeLogger _smokeLog;
    private void SmokeEnd()
    {
        if (_smokeLog != null)
        {
            OS.RemoveLogger(_smokeLog);
            if (_smokeLog.Errors > 0)
            {
                _smokeFails += _smokeLog.Errors;
                _smokeFailLines.Add($"Motor meldete {_smokeLog.Errors} Fehler/Ausnahmen, erste: " + string.Join(" | ", _smokeLog.First));
            }
            // Ober-QS 8.12.: fehlende Importdateien zählen nur in der Cloud nicht; auf dem PC (Import vollständig) sind sie ein echter Fehler
            bool strict = SmokeLogger.StrictEnvironment(OS.GetName(), System.Environment.GetEnvironmentVariable("LS_RAUCH_STRENG"));
            if (strict && _smokeLog.Environment > 0) { _smokeFails += _smokeLog.Environment; _smokeFailLines.Add($"{_smokeLog.Environment} fehlende Importdateien (streng: {OS.GetName()})"); }
            GD.Print($"RAUCHTEST Motorfehler: {_smokeLog.Errors}, fehlende Importdateien {_smokeLog.Environment} ({(strict ? "streng, zählt" : "Cloud, zählt nicht")})");
        }
        GD.Print(_smokeFails == 0 ? "RAUCHTEST: Ende · alles ok" : $"RAUCHTEST: Ende · {_smokeFails} FEHLSCHLÄGE:\n  " + string.Join("\n  ", _smokeFailLines));
        GetTree().Quit(_smokeFails == 0 ? 0 : 1);
    }

    private async Task RunSmokeInner()
    {
        GD.Print("RAUCHTEST: Start");
        StartWorld("LORD-16", null, true);
        while (!_playing) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (System.Environment.GetEnvironmentVariable("LS_SMOKE") == "belegung")
        {
            // LP-6 (Leistungsprüfer): Belegung je Bild beim Laufen durch die Welt (Nachladen von Gelände, Gras, Bauteilen)
            for (int f = 0; f < 60; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            LordSurvival.Core.AllocProbe.Start();
            Input.ActionPress("vor"); Input.ActionPress("sprinten");
            var walk = System.Diagnostics.Stopwatch.StartNew();
            for (int f = 0; f < 2400; f++)
            {
                if (f % 300 == 0) _player.SetLook(_player.Yaw + 0.6f, 0f);   // Bogen, damit neue Chunks kommen
                _player.Surv.Stamina = 100;
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            Input.ActionRelease("vor"); Input.ActionRelease("sprinten");
            LordSurvival.Core.AllocProbe.Stop();
            SmokeLine($"RAUCHTEST Belegung beim Laufen ({walk.Elapsed.TotalSeconds:0} s, Spieler {_player.GlobalPosition}):\n" + LordSurvival.Core.AllocProbe.Report());
            SmokeEnd(); return;
        }
        for (int f = 0; f < 600; f++)
        {
            if (f == 120) Input.ActionPress("vor");
            if (f == 200) Input.ActionPress("sprinten");
            if (f == 300) { Input.ActionRelease("sprinten"); Input.ActionPress("springen"); }
            if (f == 302) Input.ActionRelease("springen");
            if (f == 400) _clock.Skip(13 * 60);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
        Input.ActionRelease("vor");
        var ladder = await SmokeLadder();
        if (System.Environment.GetEnvironmentVariable("LS_SMOKE") == "leiter") { SmokeEnd(); return; }
        await SmokeVault();
        if (System.Environment.GetEnvironmentVariable("LS_SMOKE") == "vault") { SmokeEnd(); return; }
        await SmokeEdge();
        if (System.Environment.GetEnvironmentVariable("LS_SMOKE") == "rand") { SmokeEnd(); return; }
        await SmokeM2();
        // Blutmond: zur nächsten Nacht springen, Wellen erscheinen, Speichern mitten in der Nacht
        {
            UpdateBloodMoon(_player.GlobalPosition);
            double target = BloodMoon.NightOf(_bm.NextDay).start + 2;
            if (target > _clock.GameMinutes) _clock.Skip(target - _clock.GameMinutes);
            for (int f = 0; f < 150; f++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            int bz = Enumerable.Range(0, ZombieSim.Capacity).Count(i => _sim.State[i] != ZState.Free && _sim.BloodMark[i] != 0);
            _smokeBlood = (_bm.ActiveDay, bz);
            SmokeLine($"RAUCHTEST M5 Blutmond: Tag {_bm.ActiveDay + 1} {_clock.Format()}, Gruppenstufe {_bm.GroupLevel}, Budget {_bm.Budget}, Welle {_bm.Wave}, erzeugt {_bm.Spawned}, aktiv {bz} (höchstens {BloodMoon.MaxAlive(_bm.GroupLevel)}), ruhend {_sim.Resting} (stillgelegt {_bm.Rested}), Himmel rot {_env.BloodTint:0.00}");
        }
        SmokeLine($"RAUCHTEST: {_sim.Active} Zombies, nah {_sim.CountNear}, Horden {_hordes.Hordes.Count}, Chunks {_terrain.LoadedChunks}, Spieler {_player.GlobalPosition}, Gesundheit {_player.Surv.Health:0}, Sim {_simMs:0.000} ms");
        _saves.Write(Snapshot(), true);   // Puffer einmal wachsen lassen, dann messen (LP-11)
        long sa0 = GC.GetAllocatedBytesForCurrentThread();
        var snap = Snapshot();
        long sa1 = GC.GetAllocatedBytesForCurrentThread();
        var savedStates = new Dictionary<int, int>(snap.InteractStates);
        _smokeStates = savedStates.Count;   // Code-QS 0.41: Zählung im Moment des Speicherns (vorher am Ende von M2, danach konnten Blutmond-Zombies noch Türen öffnen)
        long sa2 = GC.GetAllocatedBytesForCurrentThread();
        var file = _saves.Write(snap, true);
        long sa3 = GC.GetAllocatedBytesForCurrentThread();
        SmokeLine("RAUCHTEST: gespeichert " + file);
        SmokeLine($"RAUCHTEST Sicherung (LP-11): Abbild {(sa1 - sa0) / 1024} KB, Schreiben {(sa3 - sa2) / 1024} KB, Datei {new FileInfo(file).Length / 1024} KB, Zombies {snap.Zombies.Count}");
        var res = _saves.LoadNewest();
        int zBefore = _sim.Active;
        StartWorld(res.Data.Seed, res, false);
        while (_busy || !_playing) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        {
            // Spielstand-Treue: direkt nach dem Laden jeden Zustand mit dem gespeicherten vergleichen
            var diff = _iw.All.Where(i => (savedStates.TryGetValue(i.Id, out var v) ? v : 0) != i.State)
                .Select(i => $"{i.Kind}#{i.Id} {(savedStates.TryGetValue(i.Id, out var v) ? v : 0)}→{i.State}").ToList();
            _smokeStatesLoaded = _iw.All.Count(i => i.State != 0);
            SmokeLine($"RAUCHTEST Spielstand-Treue: Zustände direkt nach Laden {_smokeStatesLoaded} (gespeichert {savedStates.Count}), Abweichungen {diff.Count}{(diff.Count > 0 ? " FEHLER: " + string.Join(", ", diff.Take(8)) : "")}");
        }
        for (int f = 0; f < 30; f++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        SmokeLine($"RAUCHTEST: geladen, Zombies vorher {zBefore}, nachher {_sim.Active}, Spieler {_player.GlobalPosition}");
        SmokeLine($"RAUCHTEST M4 nach Laden: Stationen {_stations.Count(x => !x.Removed)} (vorher {_smokeStations}), Objekte {_stationIt.Count}, Bauteile {_build.Alive} (vorher {_smokeBuilds})");
        SmokeLine($"RAUCHTEST M2 nach Laden: Zustände {_smokeStatesLoaded} (gespeichert {_smokeStates}, 30 Takte später {_iw.All.Count(i => i.State != 0)}), zerstörte Bauteile {_structs.Where(x => !x.PlayerBuilt).Sum(x => x.Pieces.Count(pc => !pc.Alive))} (vorher {_smokeDead}), Grabungen {_w.Edits.Count} (vorher {_smokeEdits}), Strom {_iw.Powered.Count}, Bunkerzombies {Enumerable.Range(0, ZombieSim.Capacity).Count(i => _sim.State[i] != ZState.Free && _sim.BunkerId[i] >= 0)} (vorher {_smokeBz})");
        SmokeLine($"RAUCHTEST M2 nach Laden: Auftrag aktiv {_quests.Active} (vorher {_smokeQuest.active}), erledigt {_quests.Done.Count} (vorher {_smokeQuest.done}), Fortschritt {_quests.Progress:0} s");
        SmokeLine($"RAUCHTEST M5 Blutmond nach Laden: Nacht {_bm.ActiveDay} (vorher {_smokeBlood.day}), Blutmondgegner {Enumerable.Range(0, ZombieSim.Capacity).Count(i => _sim.State[i] != ZState.Free && _sim.BloodMark[i] != 0)} (vorher {_smokeBlood.n}), kein Neustart {_bm.Wave >= 1 && _bm.ActiveDay == _smokeBlood.day}");
            if (_containers.Count >= 2)
            {
                // Leistungsprüfer 8.12. P1: Kistenfenster öffnen ohne Neuaufbau (Ziel < 200 neue Knoten, < 1 ms Hauptfaden am PC)
                var res2 = new List<string>();
                { long b0 = NodesTotal(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); res2.Add($"Grundrauschen 1 Bild +{NodesTotal() - b0} Knoten, schlechtestes von 4 Bildern ohne Fenster {await SmokeWorstFrame(4):0.0} ms"); }
                for (int k = 0; k < 3; k++)
                {
                    int ci = k % 2;
                    long n0 = NodesTotal();
                    var sw = Stopwatch.StartNew();
                    OpenContainerWindow(ci);
                    double ms = sw.Elapsed.TotalMilliseconds;
                    double fms = await SmokeWorstFrame(4);   // gestuftes Öffnen: schlechtestes der nächsten 4 Bilder
                    long dn = NodesTotal() - n0;
                    CloseDialog();
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    res2.Add($"{(k == 0 ? "erstes" : "wieder")} {ms:0.00} ms (Beute {BoxLootMs:0.0}/Binden {BoxBindMs:0.0}/Einblenden {BoxOpenMs:0.0} (Klang {UI.Kit.UiWindow.SoundMs:0.0}, Anzeige aus {HudHideMs:0.0}) · Kiste {UI.Loot.ContainerWindow.FillBoxMs:0.0}/Rucksack {UI.Loot.ContainerWindow.FillInvMs:0.0}/Info {UI.Loot.ContainerWindow.FillInfoMs:0.0}, schlechtestes Bild danach {fms:0.0}) +{dn} Knoten (Fenster {CountNodes(_boxWin)})");
                    if (dn >= 200) res2.Add("FEHLER zu viele Knoten");
                }
                SmokeLine("RAUCHTEST Kistenfenster: " + string.Join(", ", res2));
                // Leistungsprüfer 8.12. P1: Rucksackfenster ebenso wiederverwendet (vorab im Ladeablauf vorgewärmt)
                var res3 = new List<string>();
                for (int k = 0; k < 3; k++)
                {
                    long m0 = NodesTotal();
                    var sw2 = Stopwatch.StartNew(); OpenCraftWindow(-1); double cms = sw2.Elapsed.TotalMilliseconds;
                    double cfm = await SmokeWorstFrame(4);
                    long cdn = NodesTotal() - m0;
                    CloseDialog(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    res3.Add($"{cms:0.00} ms (Liste {CraftWindow.FillListMs:0.0}/Info {CraftWindow.FillInfoMs:0.0}/Rucksack {CraftWindow.FillInvMs:0.0} · Kategorien {CraftWindow.ProfCats:0.0}/Plätze {CraftWindow.ProfList:0.0}/Rest {CraftWindow.ProfRest:0.0}, schlechtestes Bild danach {cfm:0.0}) +{cdn} Knoten (Fenster {CountNodes(_bagWin)})");
                    if (cdn >= 200) res3.Add("FEHLER zu viele Knoten");
                }
                SmokeLine("RAUCHTEST Rucksackfenster: " + string.Join(", ", res3));
                // Ober-QS/Leistungsprüfer 10.12. P1 Regel R: Formenmenü vorgebaut, erstes Öffnen ohne Neuaufbau (PC vorher 75,6 ms, Knotenaufbau)
                var res4 = new List<string>();
                for (int k = 0; k < 3; k++)
                {
                    long s0 = NodesTotal();
                    var sw4 = Stopwatch.StartNew(); OpenShapeMenu(); double sms = sw4.Elapsed.TotalMilliseconds;
                    double sfm = await SmokeWorstFrame(4);
                    long sdn = NodesTotal() - s0;
                    bool rebuilt = UI.Build.ShapeMenu.LastReopenRebuilt;
                    CloseDialog(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                    res4.Add($"{(k == 0 ? "erstes" : "wieder")} {sms:0.00} ms (teuerstes Teilbild {UI.Build.ShapeMenu.LastReopenMs:0.0} ms: Felder {UI.Build.ShapeMenu.ReopenCellsMs:0.0}/Zählung {UI.Build.ShapeMenu.ReopenCountMs:0.0}/Seite {UI.Build.ShapeMenu.ReopenSideMs:0.0}{(rebuilt ? ", Neuaufbau" : "")}, schlechtestes Bild danach {sfm:0.0}) +{sdn} Knoten (Fenster {CountNodes(_shapeWin)})");
                    if (sdn >= 200 || rebuilt) res4.Add("FEHLER Neuaufbau beim Öffnen");
                }
                SmokeLine("RAUCHTEST Formenmenü: " + string.Join(", ", res4));
                GD.Print($"RAUCHTEST Info Vorwärmen im Ladeablauf: {UI.Kit.UiWarm.Textures} Bilder/Symbole, {WarmSounds} Klänge, {WarmMs:0.0} ms, Formenmenü-Beschriftungen {WarmShapeMs:0.0} ms");
            }
            {
                // Code-QS 8.12. P2-1/P2-2: Tod wird sofort gesichert (leerer Rucksack, Rucksack in der Welt, Figur tot); Wiedereinstieg mit Schutzzeit
                _player.Inv.Add("verband", 1); int bp0 = _backpacks.Count;
                _player.Surv.Health = 0; Die();
                try { _saveTask?.Wait(8000); } catch (Exception) { }
                var dd = _saves.LoadNewest()?.Data;
                bool saved = dd != null && dd.Health <= 0 && (dd.Inventory == null || dd.Inventory.Count == 0) && dd.Backpacks.Count == bp0 + 1;
                // P2-2: Todesstand laden → Wiedereinstieg über den echten Ladeweg (CallDeferred Respawn)
                var dres = _saves.LoadNewest();
                StartWorld(dres.Data.Seed, dres, false);
                while (_busy || !_playing) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                for (int f = 0; f < 5; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                bool back = !_player.Surv.Dead && _player.Surv.Health >= 60 && _player.Surv.Protect > 0 && !DeathOpen;
                SmokeLine($"RAUCHTEST Tod: sofort gesichert {saved} (HP {dd?.Health:0}, Rucksäcke {dd?.Backpacks.Count} vorher {bp0}), Wiedereinstieg {back}{(saved && back ? "" : " FEHLER")}");
            }
        SmokeEnd();
    }

    private int _smokeStatesLoaded;
    private int _smokeStates, _smokeDead, _smokeEdits, _smokeBz;
    private int _smokeStations;
    private int _smokeBuilds;
    private (int day, int n) _smokeBlood;

    /// <summary>Ansichtsbilder für Lord (Kapitel 13a, Bericht): feste Blickpunkte rendern und als PNG ablegen, dann beenden.</summary>
    private async void RunBilder()
    {
        string welt = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--welt="))?.Substring(7) ?? "LORD-16";
        StartWorld(welt, null, true);
        while (!_playing) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _hud.Visible = false;
        _sim.Clear();
        _pop.Density = 0;
        string dir = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "bilder"));
        Directory.CreateDirectory(dir);
        float YawTo(Vector2 from, Vector2 to) { var d = (to - from).Normalized(); return MathF.Atan2(-d.X, -d.Y); }
        async Task ShotWet(string name, Vector2 eye, float eyeH, Vector2 look, float pitch)
        {
            await Shot(name, eye, eyeH, look, pitch, true);
        }
        Action pin = null;   // hält Figuren für ein Bild an Ort und Haltung fest
        async Task Shot(string name, Vector2 eye, float eyeH, Vector2 look, float pitch, bool wet = false, double hour = 11.5, WeatherKind? wxo = null, float wetAmt = -1f, float? floorY = null, float fov = 0f)
        {
            if (System.Environment.GetEnvironmentVariable("LS_BILD") is { Length: > 0 } only && !only.Split(',').Any(o => o.Trim() is var t && (t.StartsWith('=') ? name == t[1..] : name.Contains(t)))) return;   // „=name“ = genau dieses Bild   // nur bestimmte Bilder (Komma-Liste)
            _clock.GameMinutes = hour * 60; _clock.Paused = true;
            var wx = wxo ?? (wet ? WeatherKind.Regen : WeatherKind.Klar);
            _env.Weather = wx; _env.Target = wx; _env.Wetness = wetAmt >= 0 ? wetAmt : wet ? 1f : 0f; _env.NextChangeHours = 1e9;
            (_env.Cloud, _env.RainAmt, _env.FogAmt) = EnvController.Params(wx); _env.Rain.Emitting = _env.RainAmt > 0.15f;
            float gy = floorY ?? _w.Height(eye.X, eye.Y);
            await Teleport(new Vector3(eye.X, gy + 0.3f, eye.Y), YawTo(eye, look), pitch);
            float fov0 = _player.Cam.Fov;
            if (fov > 0) _player.Cam.Fov = fov;   // Liste M: Maßstabsbild mit FOV ≤ 50°
            for (int f = 0; f < 90; f++)
            {
                _sim.Clear(); _player.Surv.Health = _player.Surv.HealthMax;   // Bau/Welt-QS 0.41: keine Zombies, Figur stirbt nicht während der Aufnahme
                _player.GlobalPosition = new Vector3(eye.X, gy + eyeH - 1.66f, eye.Y); _player.ResetMotion();
                pin?.Invoke();
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng(Path.Combine(dir, name + ".png"));
            _player.Cam.Fov = fov0;
            GD.Print("BILD: " + name);
        }
        // Maßstab M-46a (Ober-QS 9.12.): Lagerfeuer 1 × 1 mit Figur 1,80 m und Blockraster, Tag und Nacht; --alt = alte Maße (vorher)
        if (OS.GetCmdlineUserArgs().Contains("--nur-lagerfeuer"))
        {
            bool alt = OS.GetCmdlineUserArgs().Contains("--alt");
            if (alt) (FireRingR, FireStoneR, FireLogLen) = (0.55f, 0.13f, 0.7f);
            string tag = alt ? "vorher" : "nachher";
            var c = SmokeFreeSpot();
            int cx = (int)MathF.Floor(c.X), cz = (int)MathF.Floor(c.Z);
            float gy = _w.Height(cx + 0.5f, cz + 0.5f);
            _stations.Add(new StationState { Kind = StationKind.Lagerfeuer, X = cx + 0.5f, Y = gy, Z = cz + 0.5f });
            int fi = _stations.Count - 1;
            BuildStation(fi);
            var lineMat = new StandardMaterial3D { AlbedoColor = new Color(0.1f, 0.6f, 1f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
            for (int k = -2; k <= 3; k++)   // Blockraster 5 × 5 Felder um die Feuerzelle
            {
                _worldRoot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(5f, 0.01f, 0.015f), Material = lineMat }, Position = new Vector3(cx + 0.5f, gy + 0.02f, cz + k) });
                _worldRoot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.015f, 0.01f, 5f), Material = lineMat }, Position = new Vector3(cx + k, gy + 0.02f, cz + 0.5f) });
            }
            var figMat = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.45f, 0.05f) };
            _worldRoot.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.22f, Height = 1.8f, Material = figMat }, Position = new Vector3(cx + 1.5f, _w.Height(cx + 1.5f, cz + 0.5f) + 0.9f, cz + 0.5f) });
            var glow = _stationIt[fi].Pivot.GetNodeOrNull<OmniLight3D>("Glut");
            var eye = new Vector2(cx + 0.5f, cz + 3.6f); var look = new Vector2(cx + 0.9f, cz + 0.5f);
            var bed = _stationIt[fi].Pivot.GetNodeOrNull<Node3D>("GlutBett");
            pin = () => { bool night = _clock.GameMinutes > 20 * 60; if (glow != null) glow.LightEnergy = night ? 2.5f : 0f; if (bed != null) bed.Visible = night; };
            await Shot($"lagerfeuer_{tag}_tag", eye, 1.9f, look, -0.42f, hour: 11, fov: 50);
            await Shot($"lagerfeuer_{tag}_nacht", eye, 1.9f, look, -0.42f, hour: 22.5, fov: 50);
            pin = null;
            GD.Print($"LAGERFEUER {tag}: Durchmesser {2 * (FireRingR + FireStoneR):0.00} m, Zelle ({cx}, {cz})");
            GetTree().Quit(); return;
        }
        // Großlandschaft (Weltplan W1): Seeufer, Flusstal, Gebirge, Luftbild; Seed über --welt=SEED
        if (OS.GetCmdlineUserArgs().Contains("--nur-landschaft") && _w.Land != null)
        {
            var L = _w.Land; string tag = welt;
            // Gebirge: höchster Punkt, Blick aus dem Flachland
            int top = L.M / 2 * L.M + L.M / 2;
            for (int k = 0; k < L.H.Length; k++)
            {
                float fx = (k % L.M) / (float)(L.M - 1) * 2 - 1, fz = (k / L.M) / (float)(L.M - 1) * 2 - 1;
                if (MathF.Max(MathF.Abs(fx), MathF.Abs(fz)) < 0.78f && L.Mountain[k] > 0.3f && L.H[k] > L.H[top]) top = k;
            }
            var peak = new Vector2(-L.Half + (top % L.M) * Landscape.C, -L.Half + (top / L.M) * Landscape.C);
            var away = (-peak).Normalized(); if (away.LengthSquared() < 0.1f) away = new Vector2(1, 0);
            var eyeM = peak + away * 650f;
            await Shot($"land_{tag}_gebirge", eyeM, 1.7f, peak, 0.10f, hour: 11);
            // Luftbild über dem Gebirge und den Tälern
            await Shot($"land_{tag}_luftbild", peak + away * 650f + new Vector2(away.Y, -away.X) * 250f, 180f, peak - away * 200f, -0.42f, hour: 14);
            // Fluss: breitester Lauf, Blick vom Ufer flussabwärts
            var riv = L.Rivers.OrderByDescending(r => r.Width.Max()).FirstOrDefault();
            if (riv != null && riv.Count > 12)
            {
                int k = riv.Count / 2;
                var a = new Vector2(riv.X[k], riv.Z[k]); var b = new Vector2(riv.X[Math.Min(riv.Count - 1, k + 10)], riv.Z[Math.Min(riv.Count - 1, k + 10)]);
                var rdir = (b - a).Normalized(); var side = new Vector2(-rdir.Y, rdir.X);
                var eye = a + side * (riv.Width[k] * 0.5f + 7f) - rdir * 15f;
                await Shot($"land_{tag}_fluss", eye, 1.8f, b, -0.08f, hour: 10);
            }
            // See: größter See, Blick vom Ufer über das Wasser
            var lake = L.Lakes.OrderByDescending(l => l.AreaM2).FirstOrDefault();
            if (lake != null)
            {
                var c = new Vector2(lake.Cx, lake.Cz);
                var rdir = new Vector2(0.6f, 0.8f); Vector2 shore = c;
                for (float d = 0; d < 1500; d += 4) { var q = c + rdir * d; if (_w.WaterDepth(q.X, q.Y) <= 0) { shore = q + rdir * 10f; break; } }
                await Shot($"land_{tag}_see", shore, 1.8f, c, -0.04f, hour: 17.5);
            }
            GetTree().Quit(); return;
        }
        // Neue Oberfläche im Spiel (UI-PR #3, Master v18 12a): Spielanzeige, Rucksack, Werkbank, Karte, Pausenmenü
        if (OS.GetCmdlineUserArgs().Contains("--nur-ui"))
        {
            _hud.Visible = true;
            async Task Cap(string name)
            {
                for (int f = 0; f < 30; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, name + ".png"));
                GD.Print("BILD: " + name);
            }
            var inv = _player.Inv;
            foreach (var (id, n) in new (string, int)[] { ("holz", 14), ("stoff", 6), ("schrott", 5), ("naegel", 40), ("konserve", 3), ("wasser", 2), ("verband", 4), ("forschungsakte", 1) }) inv.Add(id, n);
            inv.Add("axt", 1, 3); inv.Add("keule", 1, 1);
            _player.Quick[0] = "verband"; _player.Quick[1] = "konserve"; _player.Quick[2] = "wasser";
            if (OS.GetCmdlineUserArgs().Contains("--nur-kisten")) { await KistenBilder(Cap); GetTree().Quit(); return; }   // Board V9
            if (OS.GetCmdlineUserArgs().Contains("--nur-kistenzustand")) { await KistenZustandBilder(Cap); GetTree().Quit(); return; }   // Board V9b
            var e0 = _spawn + new Vector2(4, 4);
            await Shot("ui_hud", e0, 1.66f, e0 + new Vector2(12, -4), -0.04f, hour: 10);
            _hud.Message("Vorschau der neuen Spielanzeige.", _now, 30);
            await Cap("ui_hud_meldung");
            OpenCraftWindow(-1); await Cap("ui_rucksack"); CloseDialog();
            OpenCraftWindow(-1); (_window as UI.CraftWindow)?.OpenItemMenu("keule"); await Cap("ui_rucksack_ausruesten"); CloseDialog();   // 0.41 Rechtsklick „Ausrüsten“ (Bild-QS)
            inv.Add("werkbank", 1); PlaceStation("werkbank");
            Craft.Enqueue(_stations[^1], Craft.Get("brett"), inv, _known);
            OpenCraftWindow(_stations.Count - 1); await Cap("ui_werkbank"); CloseDialog();
            try { _aerialTask?.Wait(120000); } catch (Exception ex) { GD.PushWarning("Luftbild: " + ex.Message); }
            _waypoints.Add(new UI.Map.MapPoint { Name = "Vorschau-Wegpunkt", Pos = _spawn + new Vector2(300, -200), Own = true });
            OpenMap(); await Cap("ui_karte"); CloseDialog();
            if (_w.Traders.Count > 0) { _clock.GameMinutes = 10 * 60; OpenTradeWindow(0); await Cap("ui_haendler"); CloseDialog(); }
            { var bq = _w.Quests.First(q => q.Trader < 0); OpenBoard(bq.Settlement); await Cap("ui_aushang"); CloseDialog(); }
            _player.Surv.Health = 0; Die(); await Cap("ui_tod"); Respawn(false);
            SetPaused(true); await Cap("ui_pause"); SetPaused(false);
            GetTree().Quit(); return;
        }
        // Blockkatalog (Board M2-27, Kapitel 04/04a): alle Formen × Materialien und ein kleines Blockhaus
        // 0.41 (QS 18:01, Lords PC-Funde 0.40): Innenraum im Bunker am Hof aus Lords Blickwinkel, Tageslicht; Vergleich Blaustich/gestreckte Texturen
        // Bau-QS 0.41 (Lord-Fund Erde im Raum): je Hausart ein Innenbild auf Bodenhöhe, Ecke zur Tür mit Schwelle
        if (OS.GetCmdlineUserArgs().Contains("--nur-hausinnen"))
        {
            var sp = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
            foreach (var g in _w.Houses.Where(h => !h.Ruined).GroupBy(h => h.Kind))
            {
                var h = g.OrderBy(x => x.Center.DistanceTo(sp)).First();
                var inr = h.Interior.Grow(-0.45f);
                var door = h.DoorSide switch { 0 => new Vector2(h.Center.X + h.DoorOffset, inr.Position.Y), 1 => new Vector2(inr.End.X, h.Center.Y + h.DoorOffset), 2 => new Vector2(h.Center.X + h.DoorOffset, inr.End.Y), _ => new Vector2(inr.Position.X, h.Center.Y + h.DoorOffset) };
                // Auge in der von der Tür abgewandten Ecke, tief (0,9 m), Blick zur Türschwelle
                var eye = new Vector2(door.X < h.Center.X ? inr.End.X : inr.Position.X, door.Y < h.Center.Y ? inr.End.Y : inr.Position.Y);
                await Shot($"haus_innen_{h.Kind.ToString().ToLowerInvariant()}", eye, 0.9f, door, -0.18f, hour: 11, floorY: h.GroundY);
            }
            GetTree().Quit(); return;
        }
        if (OS.GetCmdlineUserArgs().Contains("--nur-bunker"))
        {
            var sp = new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
            var near = _w.Bunkers.Where(b => b.Level == 0).OrderBy(b => b.Shaft.DistanceTo(sp)).ToList();
            var shelfTypes = new[] { "Vorratslager", "Lager", "Vorratskammer", "Werkstatt", "Versorgung", "Keller" };
            var bkL = near.FirstOrDefault(b => b.Rooms.Any(r => shelfTypes.Contains(r.Type)));   // Holzregale wie in Lords Bunker
            var list = new List<(Bunker, string)> { (near[0], "start"), (bkL, "regal") };
            // Ober-QS 0.41: die Beta-Anlagen mit Durchsicht nachprüfen (LS_BUNKER=45,40 → alle Räume, 6 Richtungen)
            if (System.Environment.GetEnvironmentVariable("LS_BUNKER") is { Length: > 0 } ids)
            {
                list.Clear();
                foreach (var idS in ids.Split(','))
                {
                    if (!int.TryParse(idS.Trim(), out int id) || id < 0 || id >= _w.Bunkers.Count) continue;
                    var bb = _w.Bunkers[id];
                    for (int ri = 0; ri < bb.Rooms.Count && ri < 4; ri++)
                    {
                        var wr = bb.WorldRect(bb.Rooms[ri]);
                        var eye = wr.GetCenter();
                        if (bb.ShaftRect.Grow(0.5f).HasPoint(eye)) eye.X = wr.Position.X + 0.6f;
                        foreach (var (dn, dv, pitch) in new[] { ("N", new Vector2(0, -1), 0.15f), ("O", new Vector2(1, 0), 0.15f), ("S", new Vector2(0, 1), 0.15f), ("W", new Vector2(-1, 0), 0.15f), ("oben", new Vector2(0, -1), 1.35f), ("unten", new Vector2(0, -1), -1.35f) })
                            await Shot($"bunker{id}_raum{ri}_{dn}", eye, 1.6f, eye + dv * 4, pitch, floorY: bb.FloorY);
                    }
                }
            }
            foreach (var (bk, tag) in list)
            {
            if (bk == null) continue;
            var rooms = bk.Rooms.Select(r => bk.WorldRect(r)).OrderByDescending(r => r.Area).ToList();
            if (tag == "regal") rooms = bk.Rooms.Where(r => shelfTypes.Contains(r.Type)).Select(r => bk.WorldRect(r)).ToList();
            for (int k = 0; k < Math.Min(3, rooms.Count); k++)
            {
                var r = rooms[k].Grow(-0.5f);
                var a = r.Position; var c = r.End;
                await Shot($"bunker_{tag}_{k}_ecke", a, 1.66f, c, -0.08f, floorY: bk.FloorY);
                var m = new Vector2(r.Position.X, r.GetCenter().Y); var m2 = new Vector2(r.End.X, r.GetCenter().Y);
                if (r.Size.Y > r.Size.X) { m = new Vector2(r.GetCenter().X, r.Position.Y); m2 = new Vector2(r.GetCenter().X, r.End.Y); }
                await Shot($"bunker_{tag}_{k}_laengs", m, 1.66f, m2, -0.05f, floorY: bk.FloorY);
            }
            }
            GetTree().Quit(); return;
        }
        if (OS.GetCmdlineUserArgs().Contains("--nur-bloecke"))
        {
            Vector2? spot = null;
            for (int k = 0; k < 6000 && spot == null; k++)
            {
                float x = -1300 + (k % 70) * 37f, z = -1300 + (k / 70) * 37f;
                bool ok = true;
                for (int a = -2; a <= 26 && ok; a += 4) for (int b = -2; b <= 16 && ok; b += 3)
                    ok = _w.Slope(x + a, z + b) < 0.2f && _w.Forest(x + a, z + b) < 0.1f && _w.RoadMask(x + a, z + b) < 0.01f;
                if (ok && _w.SettlementAt(x, z, 80f) == null) spot = new Vector2(x, z);
            }
            GD.Print("BLOECKE: Platz " + (spot?.ToString() ?? "keiner"));
            var s0 = spot ?? new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z);
            int bx = (int)MathF.Floor(s0.X), bz = (int)MathF.Floor(s0.Y);
            float hmax = -1e9f;
            for (int a = -1; a <= 24; a++) for (int b = -1; b <= 14; b++) hmax = MathF.Max(hmax, _w.Height(bx + a, bz + b));
            int y0 = (int)MathF.Floor(hmax);
            var mats = new[] { BMat.Holz, BMat.Ziegel, BMat.Putz, BMat.Beton, BMat.Stahlbeton, BMat.Blech, BMat.Stahl };
            int ns = System.Enum.GetValues<BShape>().Length;
            for (int a = -1; a <= ns * 2; a++) for (int b = -1; b <= mats.Length * 2 - 1; b++)
                _build.Add(new BuildRec { X = bx + a, Y = y0, Z = bz + b, Shape = BShape.Block, Mat = BMat.Beton, Hp = 1e9f, Grounded = true });
            for (int m = 0; m < mats.Length; m++)
                for (int sh = 0; sh < ns; sh++)
                    _build.Add(new BuildRec { X = bx + sh * 2, Y = y0 + 1, Z = bz + m * 2, Shape = (BShape)sh, Mat = mats[m], Rot = sh == (int)BShape.Wand ? 0 : 2, Hp = 1e9f, Grounded = true });
            // Blockhaus 5×5 aus Ziegel: Fensterrahmen, Türlücke, Holztreppe, Satteldach aus Schrägen
            int hx = bx + 3, hz = bz + mats.Length * 2 + 3;
            for (int a = -1; a <= 5; a++) for (int b = -1; b <= 5; b++)
                _build.Add(new BuildRec { X = hx + a, Y = y0, Z = hz + b, Shape = BShape.Block, Mat = BMat.Beton, Hp = 1e9f, Grounded = true });
            for (int y = 1; y <= 3; y++)
                for (int a = 0; a < 5; a++) for (int b = 0; b < 5; b++)
                {
                    bool rim = a == 0 || a == 4 || b == 0 || b == 4;
                    if (!rim) continue;
                    if (b == 0 && a == 2 && y <= 1) continue;   // Tür: 1 × 2 Blöcke frei (Maßstab M-04, lichte Höhe 2 m statt gestapelter Türrahmen mit Sturz)
                    bool win = y == 2 && ((b == 0 && (a == 1 || a == 3)) || ((a == 0 || a == 4) && b == 2));
                    int rot = (a == 0 || a == 4) && b != 0 && b != 4 ? 1 : 0;
                    _build.Add(new BuildRec { X = hx + a, Y = y0 + y, Z = hz + b, Shape = win ? BShape.Fenster : BShape.Block, Mat = win ? BMat.Holz : BMat.Putz, Rot = rot, Hp = 1e9f, Grounded = true });
                }
            for (int st = 0; st < 3; st++) _build.Add(new BuildRec { X = hx + 3, Y = y0 + 1 + st, Z = hz + 1 + st, Shape = BShape.Treppe, Mat = BMat.Holz, Rot = 0, Hp = 1e9f, Grounded = true });
            for (int a = 0; a < 5; a++)
            {
                void R(int dy, int b, BShape sh, int rot) => _build.Add(new BuildRec { X = hx + a, Y = y0 + 4 + dy, Z = hz + b, Shape = sh, Mat = BMat.Holz, Rot = rot, Hp = 1e9f, Grounded = true });
                R(0, 0, BShape.Schraege, 0); R(0, 4, BShape.Schraege, 2);
                R(0, 1, BShape.Block, 0); R(0, 3, BShape.Block, 0); R(1, 1, BShape.Schraege, 0); R(1, 3, BShape.Schraege, 2);
                R(0, 2, BShape.Block, 0); R(1, 2, BShape.Block, 0); R(2, 2, BShape.Dachfirst, 0);
            }
            // Zerstörungsstufen: je Material eine Reihe heil, 75, 50, 25, 10 %
            var dmgMats = new[] { BMat.Holz, BMat.Ziegel, BMat.Beton, BMat.Blech, BMat.Stahlbeton, BMat.Putz, BMat.Stahl };
            int dz = bz - 5;
            for (int a = -1; a <= 10; a++) for (int b = -1; b <= dmgMats.Length * 4 - 1; b++)
                _build.Add(new BuildRec { X = bx + a, Y = y0, Z = dz - b, Shape = BShape.Block, Mat = BMat.Beton, Hp = 1e9f, Grounded = true });
            var dmgFrac = new[] { 1f, 0.7f, 0.45f, 0.2f, 0.06f };
            for (int m = 0; m < dmgMats.Length; m++)
                for (int k = 0; k < dmgFrac.Length; k++)
                {
                    _build.Add(new BuildRec { X = bx + k * 2, Y = y0 + 1, Z = dz - m * 4, Shape = BShape.Block, Mat = dmgMats[m], Hp = 1e9f, Grounded = true });
                    var pc = _build.St.Pieces[_build.PieceOfRec(_build.Recs.Count - 1)];
                    pc.Hp = pc.MaxHp * dmgFrac[k]; _build.St.Touch(pc.Id);
                }
            _build.Settle();
            // Liste M: Maßstabsfigur 1,80 m (Spielerkapsel Ø 0,64 m) links neben jeder Schadensreihe, in der Ebene der Blöcke
            for (int m = 0; m < dmgMats.Length; m++)
            {
                var fig = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.32f, Height = 1.8f }, Name = "Massstabsfigur_1_80m" };
                fig.MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.3f, 0.3f, 0.32f), Roughness = 0.8f };   // dunkler: in der Cloud überstrahlt Hellgrau
                AddChild(fig); fig.GlobalPosition = new Vector3(bx - 0.9f, y0 + 1f + 0.9f, dz - m * 4 + 0.5f);
            }
            float EyeH(Vector2 e, float up) => y0 + 1f + up - _w.Height(e.X, e.Y);
            var cat = new Vector2(bx + ns, bz + mats.Length);
            var e1 = new Vector2(bx + ns, bz - 9); await Shot("bloecke_katalog", e1, EyeH(e1, 3.5f), cat, -0.42f, hour: 10.5);
            var e2 = new Vector2(bx + 6, bz - 3.5f); await Shot("bloecke_formen", e2, EyeH(e2, 1.5f), new Vector2(bx + 6, bz + 1), -0.3f, hour: 14);
            var e3 = new Vector2(bx - 5, bz - 5); await Shot("bloecke_schraeg", e3, EyeH(e3, 4f), cat, -0.35f, hour: 16);
            var hc = new Vector2(hx + 2.5f, hz + 2.5f);
            var e4 = hc + new Vector2(-7, -10); await Shot("blockhaus", e4, EyeH(e4, 2.2f), hc, -0.08f, hour: 11);
            var e5 = hc + new Vector2(-1.2f, -1.2f); await Shot("blockhaus_innen", e5, EyeH(e5, 1.7f), hc + new Vector2(1.2f, 2f), 0.05f, hour: 11);
            var dc = new Vector2(bx + 4.5f, dz - 3.5f);
            var e6 = new Vector2(bx + 4.5f, dz + 4.5f); await Shot("bloecke_schaden", e6, EyeH(e6, 1.6f), dc, -0.25f, hour: 10.5);
            var e7 = new Vector2(bx + 8.5f, dz + 2.2f); await Shot("bloecke_schaden_nah", e7, EyeH(e7, 1.4f), new Vector2(bx + 8.5f, dz - 1), -0.35f, hour: 15);
            // Nahaufnahmen je Material, Stufe 0–4 von links nach rechts (QS 6.12. 16:56)
            for (int m = 0; m < dmgMats.Length; m++)
            {
                var em = new Vector2(bx + 4.5f, dz - m * 4 + 3.6f);
                string mn = BaseBuilder.MatName(dmgMats[m]).ToLowerInvariant();
                await Shot("bloecke_schaden_" + mn, em, EyeH(em, 1.3f), new Vector2(bx + 4.5f, dz - m * 4 + 0.5f), -0.3f, hour: 14);
                // Bau-QS 0.41: Nahaufnahme je Stufe 1–4 von vorn, Stufe 3–4 zusätzlich von hinten im Gegenlicht (Abend)
                for (int k = 1; k < dmgFrac.Length; k++)
                {
                    var bc = new Vector2(bx + k * 2 + 0.5f, dz - m * 4 + 0.5f);
                    // Bau/Welt-QS 0.41: bildfüllend aus ≤ 1,5 m (1,5 m zur Blockmitte), FOV 50°
                    var ef = bc + new Vector2(0.4f, 1.45f);
                    await Shot($"bloecke_schaden_{mn}_s{k}", ef, EyeH(ef, 0.85f), bc, -0.22f, hour: 14, fov: 50f);
                    if (k >= 3)
                    {
                        var eb = bc + new Vector2(-0.4f, -1.45f);
                        await Shot($"bloecke_schaden_{mn}_s{k}_gegenlicht", eb, EyeH(eb, 0.85f), bc, -0.22f, hour: 18.2, fov: 50f);
                    }
                }
            }
            GetTree().Quit(); return;
        }
        // Gewässer (ls-gen-2.0): Weiher vom Ufer, Abendlicht, Regen, aus dem Wasser, Löschteich am Dorf
        if (_w.Ponds.Count > 0 && (OS.GetCmdlineUserArgs().Contains("--nur-wasser") || !OS.GetCmdlineUserArgs().Contains("--nur-himmel")) && !OS.GetCmdlineUserArgs().Contains("--nur-gebaeude") && !OS.GetCmdlineUserArgs().Contains("--nur-zombies"))
        {
            var big = _w.Ponds.Where(p => p.Kind != PondKind.Loeschteich).OrderByDescending(p => p.R * p.Stretch).First();
            Vector2 Shore(Pond pd, float ang, float extra) { var d = new Vector2(MathF.Cos(ang), MathF.Sin(ang)); return pd.Center + d * (_w.PondEdge(pd, pd.Center.X + d.X * 100f, pd.Center.Y + d.Y * 100f) + extra); }
            // Ufer mit dem höchsten Blickpunkt wählen (Blick über das Wasser)
            float bestA = 0, bestH = float.MinValue;
            for (int k = 0; k < 16; k++) { var q = Shore(big, k * MathF.Tau / 16f, 9f); float h = _w.Height(q.X, q.Y) - _w.Forest(q.X, q.Y) * 20f; if (h > bestH && _w.Obstacles.Inside(q.X, q.Y, 2f) == false) { bestH = h; bestA = k * MathF.Tau / 16f; } }
            var e0 = Shore(big, bestA, 9f);
            await Shot("weiher", e0, 1.7f, big.Center - (e0 - big.Center) * 0.4f, -0.12f, hour: 10.5);
            await Shot("weiher_ufer", Shore(big, bestA + 0.5f, 2.5f), 1.6f, Shore(big, bestA + 1.6f, 0f), -0.18f, hour: 15);
            await Shot("weiher_abend", e0, 1.7f, big.Center, -0.05f, hour: 18.8);
            await Shot("weiher_regen", e0, 1.7f, big.Center, -0.1f, wet: true);
            var sw = big.Center.Lerp(e0, 0.45f);
            await Shot("schwimmen", sw, big.Level - _w.Height(sw.X, sw.Y) + 0.25f, Shore(big, bestA + MathF.PI, 0f), 0.02f, hour: 12);
            var fire = _w.Ponds.FirstOrDefault(p => p.Kind == PondKind.Loeschteich);
            if (fire != null)
            {
                var s = _w.Settlements[fire.Settlement];
                var dirv = (fire.Center - s.Pos).Normalized();
                await Shot("loeschteich", fire.Center + dirv * (fire.R + 14f) + new Vector2(-dirv.Y, dirv.X) * 4f, 1.7f, fire.Center - dirv * 4f, -0.1f, hour: 11);
            }
            if (OS.GetCmdlineUserArgs().Contains("--nur-wasser")) { GetTree().Quit(); return; }
        }
        // Himmel, Nebel, Gras (M6-03/04): offene Wiese am Waldrand
        Vector2? mead = null;
        for (int k = 0; k < 4000 && mead == null; k++)
        {
            float x = -1200 + (k % 63) * 38f, z = -1200 + (k / 63) * 38f;
            if (_w.Forest(x, z) < 0.1f && _w.Forest(x + 90, z) > 0.5f && _w.Slope(x, z) < 0.2f && _w.SettlementAt(x, z, 40f) == null && _w.RoadMask(x, z) < 0.01f && GrassField.Density(_w, x, z) > 0.8f) mead = new Vector2(x, z);
        }
        if (mead != null && !OS.GetCmdlineUserArgs().Contains("--nur-gebaeude") && !OS.GetCmdlineUserArgs().Contains("--nur-zombies"))
        {
            var m0 = mead.Value;
            Vector2 SunLook(double hour) { _clock.GameMinutes = hour * 60; float az = _clock.SunAzimuth; return m0 + new Vector2(MathF.Cos(az), 0.35f).Normalized() * 100f; }
            await Shot("wiese", m0, 1.7f, m0 + new Vector2(60, 25), -0.22f, hour: 14);
            await Shot("wiese_nah", m0 + new Vector2(3, 1), 0.55f, m0 + new Vector2(40, 10), -0.04f, hour: 15.5);
            await Shot("himmel_wolken", m0, 1.7f, m0 + new Vector2(-50, 40), 0.55f, hour: 13, wxo: WeatherKind.Bewoelkt);
            await Shot("abend", m0, 1.7f, SunLook(18.9), 0.1f, hour: 18.9);
            await Shot("nacht", m0, 1.7f, m0 + new Vector2(-40, -60), 0.6f, hour: 23.5);
            await Shot("morgennebel", m0, 1.7f, m0 + new Vector2(90, 0), 0.0f, hour: 6.8, wetAmt: 0.8f);
            if (OS.GetCmdlineUserArgs().Contains("--nur-himmel")) { GetTree().Quit(); return; }
        }
        // 0) Zombiemodelle: Gruppe auf einer Landstraße, gehend, jagend, schlafend; dazu eine Nahansicht
        var zr = _w.Roads.Where(r => r.Class == RoadClass.Landstrasse && r.Spans.Count == 0 && r.Points.Count > 30).OrderByDescending(r => r.Points.Count).FirstOrDefault();
        if (zr != null && !OS.GetCmdlineUserArgs().Contains("--nur-gebaeude"))
        {
            int mid = zr.Points.Count / 2;
            var zp = zr.Points[mid]; var zd = (zr.Points[mid + 2] - zr.Points[mid - 2]).Normalized(); var zs = new Vector2(-zd.Y, zd.X);
            var eye0 = zp - zd * 24f;
            float[] offs = { -2.2f, -0.6f, 1.1f, 2.6f, -1.5f, 0.4f, 2.0f };
            for (int k = 0; k < offs.Length; k++)
            {
                var q = zp + zs * offs[k] + zd * (k < 4 ? 0f : 3.5f);
                int zi = _sim.Spawn(q.X, q.Y, _rnd, k % 3 == 0 ? ZState.Chase : ZState.Wander);
                if (zi < 0) continue;
                _sim.Y[zi] = _w.Height(q.X, q.Y); _sim.Tint[zi] = (byte)(k * 37 + 11); _sim.Heading[zi] = MathF.Atan2(-zd.X, -zd.Y);
            }
            _clock.GameMinutes = 11.5 * 60;
            await Shot("zombies", eye0, 1.7f, zp, 0.05f);
            _sim.Clear();
            int zn = _sim.Spawn(zp.X, zp.Y, _rnd, ZState.Idle);
            var eyeN = zp - zd * 2.8f + zs * 0.7f;
            float faceN = MathF.Atan2(eyeN.X - zp.X, eyeN.Y - zp.Y);
            if (zn >= 0) { _sim.Tint[zn] = 77; pin = () => { _sim.X[zn] = zp.X; _sim.Z[zn] = zp.Y; _sim.Y[zn] = _w.Height(zp.X, zp.Y); _sim.Heading[zn] = faceN; _sim.State[zn] = ZState.Wander; _sim.Moving[zn] = 0.6f; }; }
            await Shot("zombie_nah", eyeN, 1.6f, zp + Vector2.Zero, -0.08f);
            await Shot("zombie_seite", zp + zs * 3.2f, 1.2f, zp, -0.02f);
            if (zn >= 0 && _zr.UsesModels)
            {
                // Angriff (Mitte des Schlags) und Rennen in der Jagd
                pin = () => { _sim.X[zn] = zp.X; _sim.Z[zn] = zp.Y; _sim.Y[zn] = _w.Height(zp.X, zp.Y); _sim.Heading[zn] = faceN; _sim.State[zn] = ZState.Chase; _sim.Moving[zn] = 0f; _sim.AttackCd[zn] = 0.75f; };
                await Shot("zombie_angriff", eyeN, 1.6f, zp, -0.08f);
                pin = () => { _sim.X[zn] = zp.X; _sim.Z[zn] = zp.Y; _sim.Y[zn] = _w.Height(zp.X, zp.Y); _sim.Heading[zn] = faceN; _sim.State[zn] = ZState.Chase; _sim.Moving[zn] = 3.4f; _sim.AttackCd[zn] = 0f; };
                await Shot("zombie_rennen", zp + zs * 3.6f + zd * 0.5f, 1.3f, zp, -0.02f);
            }
            pin = null;
            // Kleidung und Gefallene: Reihe von Figuren verschiedener Varianten, dazu drei Getötete
            _sim.Clear();
            var row = new List<int>();
            for (int k = 0; k < 8; k++)
            {
                var q = zp + zs * (-4.2f + k * 1.2f);
                int zi = _sim.Spawn(q.X, q.Y, _rnd, ZState.Idle);
                if (zi < 0) continue;
                _sim.Tint[zi] = (byte)(k * 31 + 5); row.Add(zi);
            }
            var eyeR = zp - zd * 7.5f;
            float faceR = MathF.Atan2(eyeR.X - zp.X, eyeR.Y - zp.Y);
            pin = () => { for (int k = 0; k < row.Count; k++) { var q = zp + zs * (-4.2f + k * 1.2f); int zi = row[k]; _sim.X[zi] = q.X; _sim.Z[zi] = q.Y; _sim.Y[zi] = _w.Height(q.X, q.Y); _sim.Heading[zi] = faceR; _sim.State[zi] = ZState.Idle; _sim.Moving[zi] = 0f; } };
            await Shot("zombie_kleidung", eyeR, 1.7f, zp, -0.05f);
            pin = null; _sim.Clear();
            for (int k = 0; k < 3; k++)
            {
                var q = zp - zd * 2.5f + zs * (-1.5f + k * 1.5f);
                int zi = _sim.Spawn(q.X, q.Y, _rnd, ZState.Idle);
                if (zi < 0) continue;
                _sim.Y[zi] = _w.Height(q.X, q.Y); _sim.Tint[zi] = (byte)(k * 53 + 9); _sim.Heading[zi] = k * 2.1f;
                _sim.Kill(zi);
            }
            for (int c = 0; c < _sim.CorpseCount; c++) _sim.Corpses[c].Age = 5f;
            await Shot("zombie_gefallen", zp - zd * 6.5f + zs * 1.5f, 1.7f, zp - zd * 2.5f, -0.3f);
            _sim.Clear();
            // Blutmondnacht (Beta-Hinweis „fast schwarz“): Gegner auf 10–20 m sichtbar
            var bm = new List<int>();
            for (int k = 0; k < 6; k++)
            {
                var q = zp + zs * (-3f + k * 1.3f) + zd * (k % 2 == 0 ? 0f : 5f);
                int zi = _sim.Spawn(q.X, q.Y, _rnd, ZState.Chase);
                if (zi < 0) continue;
                _sim.Tint[zi] = (byte)(k * 41 + 3); bm.Add(zi);
            }
            float faceB = MathF.Atan2(-zd.X, -zd.Y);
            pin = () => { _env.BloodTint = 1f; for (int k = 0; k < bm.Count; k++) { var q = zp + zs * (-3f + k * 1.3f) + zd * (k % 2 == 0 ? 0f : 5f); int zi = bm[k]; _sim.X[zi] = q.X; _sim.Z[zi] = q.Y; _sim.Y[zi] = _w.Height(q.X, q.Y); _sim.Heading[zi] = faceB; _sim.Moving[zi] = 1.2f; _sim.State[zi] = ZState.Chase; } };
            await Shot("blutmond", zp - zd * 14f, 1.7f, zp, 0.02f, hour: 23.2);
            pin = null; _env.BloodTint = 0f; _sim.Clear();
            if (OS.GetCmdlineUserArgs().Contains("--nur-zombies")) { GetTree().Quit(); return; }
        }
        // Gebäude und Materialien (M6): Dorfstraße, Hauswand von nah, Stadtblöcke, dazu dieselbe Straße bei Regen
        var vil = _w.Settlements.Where(x => x.Type == SettlementType.Village).OrderByDescending(x => x.Buildings.Count).FirstOrDefault();
        if (vil != null)
        {
            var hb = vil.Buildings.Where(b => b.Kind is BuildingKind.House or BuildingKind.Farmhouse && !b.Ruined).OrderBy(b => b.Center.DistanceTo(vil.Pos)).FirstOrDefault();
            if (hb != null)
            {
                var doorDir = hb.DoorSide switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
                var front = hb.Center + doorDir * (hb.Size.Dot(new Vector2(MathF.Abs(doorDir.X), MathF.Abs(doorDir.Y))) / 2);
                var side = new Vector2(-doorDir.Y, doorDir.X);
                await Shot("dorf", front + doorDir * 16f + side * 7f, 1.7f, hb.Center, 0.05f);
                await Shot("hauswand", front + doorDir * 3.2f + side * 1.5f, 1.6f, front + side * 0.5f + Vector2.Zero, 0.1f);
                _env.Weather = WeatherKind.Regen;
                await ShotWet("dorf_regen", front + doorDir * 16f + side * 7f, 1.7f, hb.Center, 0.05f);
            }
        }
        var cityS = _w.Settlements.FirstOrDefault(x => x.Type == SettlementType.City);
        if (cityS != null)
        {
            var blk = cityS.Buildings.Where(b => b.Kind == BuildingKind.CityBlock).OrderBy(b => b.Center.DistanceTo(cityS.Pos + new Vector2(60, 60))).FirstOrDefault();
            if (blk != null)
            {
                // freien Standpunkt auf der Straße vor dem Block suchen
                Vector2? eyeC = null;
                foreach (var sdir in new[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) })
                    foreach (float off in new[] { 6f, 9f, 12f })
                    {
                        var e = blk.Center + sdir * (MathF.Abs(sdir.X) * blk.Size.X / 2 + MathF.Abs(sdir.Y) * blk.Size.Y / 2 + off) + new Vector2(sdir.Y, -sdir.X) * (blk.Size.Length() * 0.45f);
                        if (eyeC == null && _w.Obstacles.Find(e.X, e.Y, 2.5f) < 0) eyeC = e;
                    }
                if (eyeC != null) await Shot("stadt", eyeC.Value, 1.7f, blk.Center, 0.3f);
            }
        }
        // Bäume (M6): Waldrand von der Wiese aus, dazu Laubbaum und Fichte von nah
        Vector2? edge = null;
        for (int k = 0; k < 4000 && edge == null; k++)
        {
            float x = -1200 + (k % 63) * 38f, z = -1200 + (k / 63) * 38f;
            if (_w.Forest(x, z) < 0.12f && _w.Forest(x + 90, z) > 0.55f && _w.Slope(x, z) < 0.25f && _w.SettlementAt(x, z, 30f) == null && _w.RoadMask(x, z) < 0.01f) edge = new Vector2(x, z);
        }
        if (edge != null)
        {
            _clock.GameMinutes = 16 * 60;
            await Shot("wald", edge.Value, 1.7f, edge.Value + new Vector2(90, 0), 0.1f);
            await Shot("wald_nah", edge.Value + new Vector2(70, 0), 1.7f, edge.Value + new Vector2(100, 8), 0.3f);
        }
        // Handelsposten (M5): Stand mit Theke, Schild und Händler
        if (_w.Traders.Count > 0)
        {
            var tr = _w.Traders.FirstOrDefault(t => _w.Settlements[t.Settlement].Type == SettlementType.Town) ?? _w.Traders[0];
            var fwd = new Vector2(MathF.Sin(tr.Yaw), MathF.Cos(tr.Yaw));
            var side = new Vector2(fwd.Y, -fwd.X);
            await Shot("handel", tr.P2 + fwd * 7.5f + side * 2.5f, 1.7f, tr.P2 + fwd * 0.3f, 0.12f);
        }
        // Automat (M5-03) an einer Hauswand
        var vmS = _w.Vending.FirstOrDefault(v => _w.Settlements[v.Settlement].Type == SettlementType.Town) ?? _w.Vending.FirstOrDefault();
        if (vmS != null)
        {
            var vf = new Vector2(MathF.Sin(vmS.Yaw), MathF.Cos(vmS.Yaw));
            var vs = new Vector2(vf.Y, -vf.X);
            await Shot("automat", vmS.P2 + vf * 3.2f + vs * 1.4f, 1.65f, vmS.P2 + vf * 0.3f, -0.05f);
        }
        if (OS.GetCmdlineUserArgs().Contains("--nur-gebaeude")) { GetTree().Quit(); return; }
        // 1) Autobahnbrücke von der unterquerenden Straße aus, dazu von der Seite
        if (_w.Bridges.Count > 0)
        {
            var br = _w.Bridges.OrderByDescending(x => x.DeckY - x.UnderY).First();
            var u = br.Unders[0];
            var eye = u.p - u.dir * 38f;
            await Shot("bruecke", eye, 1.7f, u.p + Vector2.Up * 0, 0.12f);
            var up2 = new Vector2(-u.dir.Y, u.dir.X);
            var eye2 = u.p - u.dir * 70f + up2 * 25f;
            await Shot("bruecke_seite", eye2, 8f, u.p, -0.02f);
        }
        // Treppe ins Obergeschoss
        var hs = _w.Houses.Where(h => h.Stair != null).OrderBy(h => h.Center.Length()).FirstOrDefault();
        if (hs != null)
        {
            var sr = hs.Stair;
            var sideV = new Vector2(-sr.Dir.Y, sr.Dir.X);
            if ((hs.Interior.GetCenter() - sr.Low).Dot(sideV) < 0) sideV = -sideV;
            var mid2 = (sr.Low + sr.High) / 2;
            var eye = mid2 + sideV * 3.2f - sr.Dir * 1.5f;
            var ir2 = hs.Interior.Grow(-0.4f);
            eye = new Vector2(Math.Clamp(eye.X, ir2.Position.X, ir2.End.X), Math.Clamp(eye.Y, ir2.Position.Y, ir2.End.Y));
            _clock.GameMinutes = 11.5 * 60;
            await Shot("treppe", eye, 1.65f + (hs.GroundY - _w.Height(eye.X, eye.Y)), mid2 + sr.Dir * 0.5f, 0.25f);
        }
        // 2) Ortsschild und 3) Ausfahrtschild
        Vector2 EyeFor(RoadProp sp, float dist, float side) => sp.Pos + sp.Dir * dist + new Vector2(-sp.Dir.Y, sp.Dir.X) * side;
        bool Free(Vector2 e) => _w.Obstacles.Find(e.X, e.Y, 4f) < 0 && MathF.Abs(_w.Height(e.X, e.Y) - _w.Height(e.X + 1, e.Y)) < 0.5f;
        var town = _w.RoadProps.Where(p => p.Kind == PropKind.Ortsschild && Free(EyeFor(p, 12f, 3f))).OrderBy(p => p.Text.Length).FirstOrDefault();
        if (town != null) await Shot("ortsschild", EyeFor(town, 12f, 3f), 1.7f, town.Pos, 0.12f);
        var exit = _w.RoadProps.FirstOrDefault(p => p.Kind == PropKind.Ausfahrtschild);
        if (exit != null) await Shot("ausfahrtschild", EyeFor(exit, 24f, 6f), 1.7f, exit.Pos, 0.2f);
        // Wegweiser an einer Kreuzung außerorts, aus Sicht des ankommenden Fahrers
        var way = _w.RoadProps.Where(p => p.Kind == PropKind.Wegweiser && Free(EyeFor(p, 14f, 4.5f))).OrderByDescending(p => p.Text.Split('\n').Length).FirstOrDefault();
        if (way != null)
        {
            _clock.GameMinutes = 12 * 60;
            await Shot("wegweiser", EyeFor(way, 14f, 4.5f), 1.7f, way.Pos + Vector2.Zero, 0.15f);
            await Shot("wegweiser_nah", EyeFor(way, 6f, 1.2f), 2.2f, way.Pos, 0.1f);
        }
        // 4) Autobahnende mit Trümmersperre
        var block = _w.RoadProps.FirstOrDefault(p => p.Kind == PropKind.Betonsperre);
        var abEnd = _w.Roads.FirstOrDefault(r => r.Class == RoadClass.Autobahn);
        if (block != null && abEnd != null)
        {
            var end = abEnd.Points[0]; var inward = (abEnd.Points[2] - abEnd.Points[0]).Normalized();
            await Shot("autobahnende", end + inward * 45f, 2.2f, end, 0.02f);
        }
        // 5) Verschleiß: dieselbe Landstraße in drei Zuständen nebeneinander
        var land = _w.Roads.Where(r => r.Class == RoadClass.Landstrasse && r.Spans.Count == 0 && r.SecCount > 12).OrderByDescending(r => r.SecCount).FirstOrDefault();
        if (land != null)
        {
            int b0 = land.SecBase + land.SecCount / 2 - 4;
            float[] demo = { 0.05f, 0.05f, 0.05f, 0.45f, 0.45f, 0.7f, 0.7f, 0.95f, 0.95f, 0.95f };
            for (int q = 0; q < demo.Length; q++) { var sec = _w.RoadSections[b0 + q]; sec.Wear = demo[q]; sec.Level = RoadWear.LevelOf(demo[q]); }
            var a = _w.RoadSections[b0].Pos; var bb = _w.RoadSections[b0 + 8].Pos;
            var dirr = (bb - a).Normalized();
            var perp = new Vector2(-dirr.Y, dirr.X);
            _terrain.Clear();
            for (int q = 0; q < 4; q++)
            {
                var sp = _w.RoadSections[b0 + q * 2 + 1].Pos;
                await Shot($"verschleiss_{q + 1}", sp - dirr * 9f, 1.8f, sp, -0.28f);
            }
            await Shot("verschleiss_oben", (a + bb) / 2 + perp * 40f, 30f, (a + bb) / 2, -0.55f);
        }
        GD.Print("BILDER fertig: " + dir);
        GetTree().Quit();
    }

    private async Task Frames(int n) { for (int f = 0; f < n; f++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }

    /// <summary>Bilder für Board V9: Beutekiste im Haus (Hinweis, Fenster) und eigene Lagerkiste (Modell nah, Fenster).</summary>
    private async Task KistenBilder(Func<string, Task> cap)
    {
        var sp = new Vector3(_spawn.X, 0, _spawn.Y);
        foreach (var ci in _containers.Where(c => !c.Table.StartsWith("bunker")).OrderBy(c => new Vector2(c.Pos.X - sp.X, c.Pos.Z - sp.Z).Length()).Take(40))
        {
            await Teleport(ci.Pos + new Vector3(0, 1.5f, 0));
            for (int k = 0; k < 8; k++)
            {
                float a = k * MathF.Tau / 8;
                var dir = new Vector3(MathF.Sin(a), 0, MathF.Cos(a));
                var eye = ci.Pos + dir * 1.7f + new Vector3(0, 1.26f, 0);
                var r = Ray(eye, ci.Pos + new Vector3(0, 0.2f, 0));
                if (r.Count == 0 || r["collider"].AsGodotObject() is not Node n || !n.HasMeta("container") || n.GetMeta("container").AsInt32() != ci.Id) continue;
                var down = PhysicsRayQueryParameters3D.Create(eye, eye - new Vector3(0, 2.2f, 0));
                down.Exclude = RayExclude;
                var fl = GetWorld3D().DirectSpaceState.IntersectRay(down);
                if (fl.Count == 0 || MathF.Abs(((Vector3)fl["position"]).Y - (ci.Pos.Y - 0.4f)) > 0.3f) continue;   // Boden im selben Raum
                var feet = new Vector3(eye.X, ci.Pos.Y - 0.4f, eye.Z);
                var to = ci.Pos - (feet + new Vector3(0, 1.66f, 0));
                float yaw = MathF.Atan2(-to.X, -to.Z), pitch = MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length());
                await Teleport(feet, yaw, pitch);
                double until = _now + 11;   // Begrüßungs- und Pflichttest-Meldung (nur Stresswelt der Bilder) ablaufen lassen
                while (_now < until)
                {
                    // Figur kann von der Wand weggeschoben werden: Blick jedes Bild von der echten Kamera aus auf die Kiste richten
                    _player.ResetMotion();
                    to = ci.Pos + new Vector3(0, 0.25f, 0) - (_player.GlobalPosition + new Vector3(0, 1.66f, 0));
                    _player.SetLook(MathF.Atan2(-to.X, -to.Z), MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()));
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }
                await cap("kiste_welt_hinweis");
                _looted.Add(ci.Id); OpenContainerWindow(ci.Id); await cap("ui_kiste_fenster"); CloseDialog();
                goto lager;
            }
        }
        GD.Print("BILD: keine freie Kiste gefunden");
        lager:
        // eigene Lagerkiste im Freien am Start, 1,8 m vor der Figur
        var e0 = _spawn + new Vector2(4, 4);
        await Teleport(new Vector3(e0.X, _w.Height(e0.X, e0.Y) + 0.2f, e0.Y), 0.7f, -0.45f);
        for (int f = 0; f < 30; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        _player.Inv.Add("lagerkiste", 1);
        PlaceStation("lagerkiste");
        int si = _stations.Count - 1;
        // Messlauf der Stresswelt und Aufstell-Meldung ablaufen lassen (Bild-QS P2: kein Balken über der Kiste)
        double wEnd = _now + 15;
        while (!_measuring && _now < wEnd) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        wEnd = _now + 6;
        while (_now < wEnd) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var box = _boxes.Storage(si);
        foreach (var (id, n) in new (string, int)[] { ("holz", 40), ("brett", 24), ("naegel", 150), ("schrott", 18), ("konserve", 6), ("stein", 30), ("lehm", 12) }) box.Add(id, n);
        box.Add("spitzhacke", 1, 4);
        var c = new Vector3(_stations[si].X, _stations[si].Y, _stations[si].Z);
        foreach (var (dist, h, name) in new[] { (2.1f, 1.66f, "lagerkiste_welt"), (1.25f, 1.3f, "lagerkiste_nah") })
        {
            var off = new Vector3(1.1f, 0, 1.6f).Normalized() * dist;
            var feet = c + off; feet.Y = _w.Height(feet.X, feet.Z);
            var to = c + new Vector3(0, 0.35f, 0) - (feet + new Vector3(0, h, 0));
            for (int f = 0; f < 25; f++) { _player.GlobalPosition = feet; _player.ResetMotion(); _player.SetLook(MathF.Atan2(-to.X, -to.Z), MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length())); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
            await cap(name);
        }
        OpenContainerWindow(-1, si); await cap("ui_lagerkiste"); CloseDialog();
    }

    /// <summary>
    /// Board V9b: je Kistenzustand die nächste Beutekiste in einem echten Haus (Ort im Spiel), Blick aus Augenhöhe von 1,7 m und 3 m,
    /// Figur im selben Raum. Bilder kiste_&lt;zustand&gt;_nah / _raum.
    /// </summary>
    private async Task KistenZustandBilder(Func<string, Task> cap)
    {
        var sp = new Vector3(_spawn.X, 0, _spawn.Y);
        if (System.Environment.GetEnvironmentVariable("LS_KISTEN_PRUEFUNG") == "1")
        {
            // Prüflauf (headless): Ragen Deckel oder lose Bretter offener/zerschlagener Kisten in eine Wand oder ein Möbel?
            await Frames(5);
            int n = 0, bad = 0, walls = 0;
            foreach (var ci in _containers.Where(c => c.Look is CrateLook.Offen or CrateLook.Zerstoert))
            {
                var box = CrateModels.BoxOf(ci.Look);
                var fw = new Vector3(MathF.Sin(ci.Yaw), 0, MathF.Cos(ci.Yaw));
                var rt = new Vector3(fw.Z, 0, -fw.X);
                n++;
                foreach (var (d, need) in new[] { (fw, box.End.Z), (rt, box.End.X), (-fw, -box.Position.Z), (-rt, -box.Position.X) })
                    foreach (float h in new[] { 0.05f, 0.63f })
                    {
                        var o = ci.Pos + new Vector3(0, h - 0.4f, 0);
                        var q = PhysicsRayQueryParameters3D.Create(o, o + d * 3f);
                        var r = GetWorld3D().DirectSpaceState.IntersectRay(q);
                        while (r.Count > 0 && r["collider"].AsGodotObject() is CollisionObject3D co && co.HasMeta("container") && co.GetMeta("container").AsInt32() == ci.Id)
                        { if (n <= 3 && h < 0.1f) GD.Print($"KISTEN-DREHUNG {ci.Id} soll {Mathf.RadToDeg(ci.Yaw):0} ist {Mathf.RadToDeg(((Node3D)co).GlobalRotation.Y):0} basisZ {((Node3D)co).GlobalBasis.Z}"); q.Exclude = new Godot.Collections.Array<Rid>(q.Exclude) { co.GetRid() }; r = GetWorld3D().DirectSpaceState.IntersectRay(q); }
                        float dist = r.Count == 0 ? 99f : ((Vector3)r["position"] - o).Length();
                        if (dist < 1.2f) walls++;
                        if (dist < need - 0.03f) { bad++; GD.Print($"KISTEN-PRUEFUNG: Kiste {ci.Id} {ci.Look} ragt {need - dist:0.00} m in {((Node)r["collider"].AsGodotObject()).Name} bei {ci.Pos}"); goto next; }
                    }
                next:;
            }
            // Steckt der Kistenkörper selbst in etwas (Möbel, Wand, Zugang)? Kasten 5 cm kleiner als der Körper, 5 cm über dem Boden
            int inside = 0;
            var probe = new BoxShape3D { Size = new Vector3(0.9f, 0.5f, 0.57f) };
            foreach (var ci in _containers)
            {
                var sq = new PhysicsShapeQueryParameters3D { Shape = probe, Transform = new Transform3D(new Basis(Vector3.Up, ci.Yaw), ci.Pos + new Vector3(0, -0.4f + 0.06f + 0.25f, 0)) };
                foreach (var hit in GetWorld3D().DirectSpaceState.IntersectShape(sq, 8))
                    if (hit["collider"].AsGodotObject() is CollisionObject3D co && !(co.HasMeta("container") && co.GetMeta("container").AsInt32() == ci.Id))
                    { inside++; GD.Print($"KISTEN-PRUEFUNG: Kiste {ci.Id} ({ci.Table}) steckt in {co.Name} {co.GetParent()?.Name} bei {ci.Pos}"); break; }
            }
            GD.Print($"KISTEN-PRUEFUNG: {_containers.Count} Kisten, {inside} stecken in etwas");
            GD.Print($"KISTEN-PRUEFUNG: {n} offene/zerschlagene Kisten, {bad} ragen in Wand oder Möbel ({walls} Strahlen trafen innerhalb 1,2 m eine Wand oder ein Möbel)");
            GetTree().Quit(); return;
        }
        bool first = true;
        for (int li = 0; li < 4   /* Trümmer sind nie Beutekiste */; li++)
        {
            var look = (CrateLook)li;
            var only = System.Environment.GetEnvironmentVariable("LS_KISTEN_NUR");   // z. B. "2,3": nur offen und zerstört
            if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(li.ToString())) continue;
            bool done = false;
            foreach (var ci in _containers.Where(c => c.Look == look && c.Room.Size != Vector2.Zero   /* nur Häuser, Bunker haben keinen Raum */
                && (look < CrateLook.Offen || c.Room.Grow(-0.3f).HasPoint(new Vector2(c.Pos.X, c.Pos.Z) + new Vector2(MathF.Sin(c.Yaw), MathF.Cos(c.Yaw)) * 2.6f)))   // offen/zerstört: Platz vor der Kiste für den Blick auf Deckel und Bretter
                .OrderBy(c => new Vector2(c.Pos.X - sp.X, c.Pos.Z - sp.Z).Length()).Take(60))
            {
                await Teleport(ci.Pos + new Vector3(0, 1.5f, 0));
                foreach (float dist in new[] { 3.0f, 1.7f })
                {
                    // zuerst schräg von vorn (Vorderseite +Z der Kiste, dort liegen Deckel und Bretter), dann die übrigen Richtungen
                    foreach (int k in Enumerable.Range(0, 16).OrderBy(k => Math.Min((k + 15) % 16, 16 - (k + 15) % 16)))
                    {
                        float a = ci.Yaw + k * MathF.Tau / 16;
                        var dir = new Vector3(MathF.Sin(a), 0, MathF.Cos(a));
                        var eye = ci.Pos + dir * dist + new Vector3(0, 1.26f, 0);
                        var r = Ray(eye, ci.Pos + new Vector3(0, 0.1f, 0));
                        if (r.Count == 0 || r["collider"].AsGodotObject() is not Node n || !n.HasMeta("container") || n.GetMeta("container").AsInt32() != ci.Id) continue;
                        var down = PhysicsRayQueryParameters3D.Create(eye, eye - new Vector3(0, 2.2f, 0));
                        down.Exclude = RayExclude;
                        var fl = GetWorld3D().DirectSpaceState.IntersectRay(down);
                        if (fl.Count == 0 || MathF.Abs(((Vector3)fl["position"]).Y - (ci.Pos.Y - 0.4f)) > 0.3f) continue;
                        var feet = new Vector3(eye.X, ci.Pos.Y - 0.4f, eye.Z);
                        if (ci.Room.Size != Vector2.Zero && !ci.Room.Grow(-0.3f).HasPoint(new Vector2(feet.X, feet.Z))) continue;   // Figur im selben Raum wie die Kiste
                        await Teleport(feet);
                        double until = _now + 6.5;   // Entdeckt-/Bunker-Meldungen (5–6 s) ablaufen lassen
                        if (first)
                        {
                            // Begrüßung und Messlauf-Meldung der Bilderwelt ablaufen lassen (Bild-QS: keine Meldung über der Kiste)
                            double wEnd = _now + 15;
                            while (!_measuring && _now < wEnd) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                            // Messlauf der Bilderwelt (1 min) ganz abwarten, auch die Ergebnis-Meldung (15 s)
                            wEnd = _now + 90;
                            while (_measuring && _now < wEnd) { _player.ResetMotion(); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
                            until = _now + 16;
                        }
                        first = false;
                        while (_now < until)
                        {
                            _player.ResetMotion();
                            var to = ci.Pos - (_player.GlobalPosition + new Vector3(0, 1.66f, 0));
                            _player.SetLook(MathF.Atan2(-to.X, -to.Z), MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()));
                            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                        }
                        // Figur kann aus einer Wand oder von Möbeln geschoben worden sein: nur aufnehmen, wenn die Kamera die Kiste frei sieht
                        var cam = _player.GlobalPosition + new Vector3(0, 1.66f, 0);
                        var chk = PhysicsRayQueryParameters3D.Create(cam, ci.Pos);
                        chk.Exclude = RayExclude;
                        var hit = GetWorld3D().DirectSpaceState.IntersectRay(chk);
                        var back = PhysicsRayQueryParameters3D.Create(ci.Pos + new Vector3(0, 0.45f, 0), cam);
                        back.Exclude = RayExclude;
                        var bh = GetWorld3D().DirectSpaceState.IntersectRay(back);
                        // auch knapp über dem Boden frei (sonst stünde die Figur draußen und sähe durchs Fenster hinein)
                        var low = PhysicsRayQueryParameters3D.Create(ci.Pos + new Vector3(0, -0.25f, 0) + dir * 0.9f, _player.GlobalPosition + new Vector3(0, 0.15f, 0));
                        low.Exclude = RayExclude;
                        var lh = GetWorld3D().DirectSpaceState.IntersectRay(low);
                        bool clear = hit.Count > 0 && hit["collider"].AsGodotObject() is Node hn && hn.HasMeta("container") && hn.GetMeta("container").AsInt32() == ci.Id
                            && (bh.Count == 0 || bh["collider"].AsGodotObject() is Node bn && bn.HasMeta("container"))
                            && lh.Count == 0
                            && new Vector2(_player.GlobalPosition.X - feet.X, _player.GlobalPosition.Z - feet.Z).Length() < 0.3f;
                        if (!clear) continue;
                        GD.Print($"KISTEN-BILD {ci.Id} {look} yaw {Mathf.RadToDeg(ci.Yaw):0} k {k} kiste {ci.Pos} figur {_player.GlobalPosition} vorn {new Vector3(MathF.Sin(ci.Yaw), 0, MathF.Cos(ci.Yaw))}");
                        Node3D fig = dist > 2 ? KistenMassstab(ci, _player.GlobalPosition) : null;   // Liste M: 1,80-m-Kapsel und 1-m-Block neben der Kiste
                        if (fig != null) await Frames(3);
                        await cap($"kiste_{CrateModels.FileOf(look)[11..]}_{(dist > 2 ? "raum" : "nah")}");
                        fig?.QueueFree();
                        if (dist < 2)
                        {
                            // Seitenansicht auf Bodenhöhe (Bild-QS): eigene Kamera 0,45 m über dem Boden, quer zur Blickrichtung
                            var vw = new Vector3(ci.Pos.X - _player.GlobalPosition.X, 0, ci.Pos.Z - _player.GlobalPosition.Z).Normalized();
                            var sd = new Vector3(-vw.Z, 0, vw.X);
                            foreach (float sg in new[] { 1f, -1f })
                            {
                                var camPos = new Vector3(ci.Pos.X, ci.Pos.Y + 0.05f, ci.Pos.Z) + sd * sg * 2.0f - vw * 0.4f;
                                if (ci.Room.Size != Vector2.Zero && !ci.Room.Grow(-0.2f).HasPoint(new Vector2(camPos.X, camPos.Z))) continue;
                                var sq2 = PhysicsRayQueryParameters3D.Create(camPos, ci.Pos + new Vector3(0, -0.1f, 0));
                                var hr = GetWorld3D().DirectSpaceState.IntersectRay(sq2);
                                if (hr.Count == 0 || hr["collider"].AsGodotObject() is not Node hn2 || !hn2.HasMeta("container") || hn2.GetMeta("container").AsInt32() != ci.Id) continue;
                                var oldCam = GetViewport().GetCamera3D();
                                var sc = new Camera3D { Fov = 60, Current = true };
                                AddChild(sc);
                                sc.LookAtFromPosition(camPos, ci.Pos + new Vector3(0, -0.15f, 0), Vector3.Up);
                                await Frames(4);
                                await cap($"kiste_{CrateModels.FileOf(look)[11..]}_boden");
                                sc.QueueFree(); oldCam?.MakeCurrent();
                                await Frames(2);
                                break;
                            }
                        }
                            if (dist > 2 && look >= CrateLook.Offen)
                            {
                                // Blick schräg von vorn auf Deckel und lose Bretter (Vorderseite +Z der Kiste), Augenhöhe 1,6 m
                                var fwd = new Vector3(MathF.Sin(ci.Yaw), 0, MathF.Cos(ci.Yaw));
                                var rgt = new Vector3(fwd.Z, 0, -fwd.X);
                                foreach (var (fo, so) in new[] { (2.4f, 0.8f), (2.4f, -0.8f), (2.0f, 0f), (1.7f, 0.5f), (1.7f, -0.5f) })
                                {
                                    var camPos = new Vector3(ci.Pos.X, ci.Pos.Y + 1.2f, ci.Pos.Z) + fwd * fo + rgt * so;
                                    if (!ci.Room.Grow(-0.25f).HasPoint(new Vector2(camPos.X, camPos.Z))) continue;
                                    var rh = Ray(camPos, ci.Pos + fwd * 0.2f);
                                    if (rh.Count > 0 && !(rh["collider"].AsGodotObject() is Node rn && rn.HasMeta("container") && rn.GetMeta("container").AsInt32() == ci.Id)) continue;
                                    var oldCam = GetViewport().GetCamera3D();
                                    var vc = new Camera3D { Fov = 70, Current = true };
                                    AddChild(vc);
                                    vc.LookAtFromPosition(camPos, ci.Pos + fwd * 0.35f + new Vector3(0, -0.3f, 0), Vector3.Up);
                                    await Frames(4);
                                    await cap($"kiste_{CrateModels.FileOf(look)[11..]}_vorn");
                                    vc.QueueFree(); oldCam?.MakeCurrent();
                                    await Frames(2);
                                    break;
                                }
                            }
                        done = true;
                        break;
                    }
                }
                if (done) break;
            }
            if (!done) GD.Print($"BILD: keine freie Kiste im Zustand {look}");
        }
    }

    /// <summary>
    /// Maßstabsfigur für Kistenbilder (QS-Liste M): Spielerkapsel 1,80 m und 1-m-Block, nur sichtbar, ohne Kollision.
    /// Steht seitlich neben der Kiste auf freiem Boden im selben Raum; null, wenn kein Platz ist.
    /// </summary>
    private Node3D KistenMassstab(BuildingFactory.ContainerInfo ci, Vector3 cam)
    {
        var view = new Vector3(ci.Pos.X - cam.X, 0, ci.Pos.Z - cam.Z).Normalized();
        var side = new Vector3(-view.Z, 0, view.X);
        var floorY = ci.Pos.Y - 0.4f;
        var space = GetWorld3D().DirectSpaceState;
        foreach (var (sgn, off, back) in new[] { (1f, 1.55f, 0.3f), (-1f, 1.55f, 0.3f), (1f, 1.2f, 1.1f), (-1f, 1.2f, 1.1f), (1f, 0.6f, 1.4f), (-1f, 0.6f, 1.4f) })
        {
            var c = new Vector3(ci.Pos.X, floorY, ci.Pos.Z) + side * sgn * off - view * back;
            if (ci.Room.Size != Vector2.Zero && !ci.Room.Grow(-0.35f).HasPoint(new Vector2(c.X, c.Z))) continue;
            var sq = new PhysicsShapeQueryParameters3D { Shape = new BoxShape3D { Size = new Vector3(1.95f, 1.7f, 1.05f) }, Transform = new Transform3D(Basis.LookingAt(view), c + Basis.LookingAt(view) * new Vector3(0.15f, 0.95f, 0)) };
            sq.Exclude = new Godot.Collections.Array<Rid>();
            bool blocked = false;
            foreach (var h in space.IntersectShape(sq, 4)) if (!(h["collider"].AsGodotObject() is Node hn && hn.HasMeta("container") && hn.GetMeta("container").AsInt32() == ci.Id)) blocked = true;
            if (blocked) continue;   // Kiste liegt mit 1,55 m Abstand außerhalb des Prüfkastens
            var root = new Node3D { Position = c, Basis = Basis.LookingAt(view) };
            var grey = new StandardMaterial3D { AlbedoColor = new Color(0.62f, 0.62f, 0.6f), Roughness = 0.8f };
            root.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.3f, Height = 1.8f, Material = grey }, Position = new Vector3(-0.35f, 0.9f, 0) });
            root.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = Vector3.One, Material = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.72f, 0.66f), Roughness = 0.9f } }, Position = new Vector3(0.45f, 0.5f, 0) });
            AddChild(root);
            return root;
        }
        return null;
    }

    private async Task Teleport(Vector3 p, float yaw = 0, float pitch = 0)
    {
        _terrain.LoadBlocking(p, 120f);
        _grass?.UpdateAround(p, true);
        _player.GlobalPosition = p; _player.ResetMotion(); _player.SetLook(yaw, pitch);
        await Frames(2);
    }

    /// <summary>M2-Rauchtest: Bunkerzugang, Leiter, Zerstörung mit Statik, Graben, Strom, Speicherstand.</summary>
    /// <summary>Beta P1-1 (0.40): Sprint gegen 1-m-Block → oben (Master v18 02 Bewegung/Parkour). Zwei Fälle: ebener Block, halb eingesunkener Block.</summary>
    /// <summary>B41-1 (Betatest P1, Bunker 13): von oben mit „vor“ und Blick nach unten auf die Leiter steigen, je Zugangsart.</summary>
    private async Task<List<string>> SmokeLadder()
    {
        var res = new List<string>();
        var kinds = new[] { BunkerEntrance.Boards, BunkerEntrance.Carpet, BunkerEntrance.Cellar };
        foreach (var kind in kinds)
        {
            var bk = _w.Bunkers.FirstOrDefault(b => b.Entrance == kind && b.Tier >= 1 && b.Tier <= 3) ?? _w.Bunkers.FirstOrDefault(b => b.Entrance == kind);
            if (bk == null) continue;
            foreach (var it in _iw.All.Where(i => i.Bunker == bk.Id && i.Kind is IKind.Carpet or IKind.Hatch or IKind.Boards or IKind.Grate).ToList()) _iw.SetState(it, 1);
            var c3 = new Vector3(bk.Shaft.X, bk.TopY, bk.Shaft.Y);
            var space = GetWorld3D().DirectSpaceState;
            // was liegt über der Schachtmitte?
            var mid = space.IntersectRay(PhysicsRayQueryParameters3D.Create(c3 + Vector3.Up * 1.2f, c3 + Vector3.Down * 1.0f));
            string midHit = mid.Count == 0 ? "frei" : $"{((Vector3)mid["position"]).Y - bk.TopY:+0.00;-0.00} m ({((Node)mid["collider"]).Name}{(((Node)mid["collider"]).HasMeta("interact") ? $" Objekt {_iw.All[(int)((Node)mid["collider"]).GetMeta("interact")].Kind} Zustand {_iw.All[(int)((Node)mid["collider"]).GetMeta("interact")].State}" : (((Node)mid["collider"]).HasMeta("structure") ? " Bauwerk" : ""))})";
            Vector3 start = default; bool ok = false;
            foreach (var d in new[] { Vector3.Back, Vector3.Left, Vector3.Right, Vector3.Forward })   // Luken klappen nach -Z auf: von dort zuletzt
            {
                var p = c3 + d * 2.0f;
                var r = space.IntersectRay(PhysicsRayQueryParameters3D.Create(p + Vector3.Up * 1.5f, p + Vector3.Down * 1.5f));
                if (r.Count == 0 || MathF.Abs(((Vector3)r["position"]).Y - bk.TopY) > 1.2f) continue;
                start = (Vector3)r["position"] + Vector3.Up * 0.05f; ok = true; break;
            }
            if (!ok) { res.Add($"{kind}: kein Standpunkt"); continue; }
            var to = c3 - start;
            for (int f = 0; f < 10; f++) { _player.GlobalPosition = start; _player.ResetMotion(); _player.SetLook(MathF.Atan2(-to.X, -to.Z), -0.9f); await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
            bool on = false; float minD = 99f;
            Input.ActionPress("vor");
            for (int f = 0; f < 720; f++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                on |= _player.OnLadder;
                minD = MathF.Min(minD, new Vector2(_player.GlobalPosition.X - bk.Shaft.X, _player.GlobalPosition.Z - bk.Shaft.Y).Length());
                if (_player.GlobalPosition.Y < bk.FloorY + 0.4f && _player.IsOnFloor()) break;
            }
            Input.ActionRelease("vor");
            bool down = _player.GlobalPosition.Y < bk.FloorY + 0.4f;
            {
                // was trägt die Figur am Ende? (Strahl unter den Füßen)
                var pp = _player.GlobalPosition;
                var hb = space.IntersectRay(PhysicsRayQueryParameters3D.Create(pp + Vector3.Up * 0.5f, pp + Vector3.Down * 0.5f, 0xFFFFFFFF, new Godot.Collections.Array<Rid> { _player.GetRid() }));
                if (hb.Count > 0) { var n = (Node)hb["collider"]; midHit += $"; unter der Figur {((Vector3)hb["position"]).Y - bk.TopY:+0.00;-0.00} m {n.Name}{(n.HasMeta("interact") ? $" Objekt {_iw.All[(int)n.GetMeta("interact")].Kind} Zustand {_iw.All[(int)n.GetMeta("interact")].State}" : "")} {n.GetParent()?.Name}"; }
                else midHit += "; unter der Figur nichts";
                midHit += $"; Figur bei {pp.X - bk.Shaft.X:0.00}/{pp.Z - bk.Shaft.Y:0.00}, Schacht {bk.ShaftRect.Size.X:0.00} m";
            }
            res.Add($"{kind} (Bunker {bk.Id}): {(down ? "unten angekommen" : "NICHT unten")}, auf Leiter {on}, kleinster Abstand Schachtmitte {minD:0.0} m, über Schachtmitte {midHit}, Höhe {_player.GlobalPosition.Y - bk.FloorY:0.0} m");
        }
        foreach (var l in res) SmokeLine("RAUCHTEST Leiter " + l);
        if (res.Any(l => !l.Contains("unten angekommen"))) GD.PrintErr("RAUCHTEST FEHLER Leiter: Einstieg von oben scheitert (B41-1)");
        return res;
    }

    /// <summary>Weltrand (Lord 9.12. 10:15, Nachtrag S9): echte Figur 70 m vor dem Ostrand – Schaden, Schub zur Mitte, Meldung; Schub nicht durch eine Wand.</summary>
    private async Task SmokeEdge()
    {
        var sv = _player.Surv;
        var home = _player.GlobalPosition;
        float h0 = sv.Health, p0 = sv.Protect;
        var msg = _player.Message; int msgs = 0;
        _player.Message = m => { if (m == Player.RadMessage) msgs++; msg?.Invoke(m); };
        float half = _player.WorldHalf, x = half - 70f, z = 0f;
        var start = new Vector3(x, _w.Height(x, z) + 0.1f, z);
        await Teleport(start, MathF.PI / 2);
        sv.Protect = 0f; sv.Health = 100f;
        for (int f = 0; f < 120; f++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        float dmg = 100f - sv.Health, moved = start.X - _player.GlobalPosition.X;
        bool open = dmg > 0.5f && moved > 0.5f && msgs >= 1 && _player.Radiation > 0f;
        // Wand 0,6 m zur Mitte hin: Schub darf nicht hindurch
        await Teleport(start, MathF.PI / 2);
        sv.Health = 100f;
        float wallX = start.X - 0.9f;
        var wall = new StaticBody3D { Position = new Vector3(wallX, start.Y + 2f, z) };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.3f, 4f, 6f) } });
        AddChild(wall);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        float minX = float.MaxValue;
        for (int f = 0; f < 180; f++) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); minX = MathF.Min(minX, _player.GlobalPosition.X); }
        bool held = minX > wallX + 0.15f;
        wall.QueueFree();
        sv.Health = h0; sv.Protect = p0; _player.Message = msg;
        await Teleport(home, 0);
        string line = $"Weltrand: 2 s bei 70 m Schaden {dmg:0.0}, Schub {moved:0.00} m zur Mitte, Meldungen {msgs}; Wand hält {held} (Figur min. {minX - wallX:0.00} m vor der Wand)";
        if (!(open && held)) line += " FEHLER";
        SmokeLine("RAUCHTEST " + line);
    }

    private async Task SmokeVault()
    {
        _player.Inv.Add("bau_holz_block", 4);
        Player.MeasureLedge = true; Player.LedgeAllocBytes = 0; Player.LedgeCalls = 0;   // B41-3: Kantenprüfung ohne Speicherbelegung
        foreach (var (want, sprint) in new[] { (1.0f, true), (0.35f, true), (0.35f, false) })
        {
            // ebene Stelle nahe dem Start, an der die Blockoberkante want über dem Boden liegt
            Vector3 feet = default; (int x, int y, int z) cell = default; bool found = false;
            for (int k = 0; k < 400 && !found; k++)
            {
                float x = _spawn.X + 20 + (k % 20) * 3, z = _spawn.Y + 20 + (k / 20) * 3;
                float g0 = _w.Height(x, z), g1 = _w.Height(x, z - 6f);
                if (MathF.Abs(g0 - g1) > 0.15f || _w.WaterDepth(x, z) > 0 || _w.WaterDepth(x, z - 6f) > 0) continue;
                int top = (int)MathF.Floor(g0 + want + 0.0001f);
                float rel = top - g0;
                if (MathF.Abs(rel - want) > 0.12f) continue;
                cell = BaseBuilder.CellOf(new Vector3(x, top - 0.5f, z));
                if (_build.TryPlace(cell, BShape.Block, BMat.Holz, 0, true, _player.Inv) != null) continue;
                feet = new Vector3(cell.x + 0.5f, 0, cell.z + 0.5f + (sprint ? 6f : 2.5f));   // Gehen (2,2 m/s) erreicht den Block in 2 s nur aus 2,5 m feet.Y = _w.Height(feet.X, feet.Z) + 0.1f;
                found = true;
            }
            if (!found) { SmokeLine($"RAUCHTEST Bewegung: kein Platz für Block {want:0.00} m"); continue; }
            await Teleport(feet, 0, 0);
            for (int i = 0; i < 60 && !_player.IsOnFloor(); i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);   // Code-QS: erst landen, dann Ausgangshöhe messen
            float y0 = _player.GlobalPosition.Y, yMax = y0; bool climbed = false;
            Input.ActionPress("vor"); if (sprint) Input.ActionPress("sprinten");
            for (int i = 0; i < (sprint ? 240 : 360); i++) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); yMax = MathF.Max(yMax, _player.GlobalPosition.Y); climbed |= _player.Climbing; }
            Input.ActionRelease("vor"); Input.ActionRelease("sprinten");
            bool ok = climbed && yMax - y0 >= want * 0.7f;   // Code-QS 0.41: Kletterbewegung UND tatsächlich oben
            SmokeLine($"RAUCHTEST Bewegung: {(sprint ? "Sprint" : "Gehen")} gegen Block {want:0.00} m hoch → überwunden {ok} (Kletterbewegung {climbed}, Höhe +{yMax - y0:0.00} m){(ok ? "" : " FEHLER")}");
        }
        Player.MeasureLedge = false;
        SmokeLine($"RAUCHTEST Kantenprüfung (B41-3): {Player.LedgeCalls} Aufrufe, {Player.LedgeAllocBytes} B belegt{(Player.LedgeCalls > 0 && Player.LedgeAllocBytes <= 0 ? "" : " FEHLER")}");
        // Code-QS 0.41 / Maßstab M-01: geduckt unter einem 1-m-Spalt durch, Aufstehen unter der Decke verweigert
        {
            _player.Inv.Add("bau_holz_block", 6);
            bool done = false;
            for (int k = 0; k < 400 && !done; k++)
            {
                float x = _spawn.X - 20 - (k % 20) * 4, z = _spawn.Y + 20 + (k / 20) * 4;
                float g0 = _w.Height(x, z);
                if (MathF.Abs(g0 - _w.Height(x, z - 4f)) > 0.1f || MathF.Abs(g0 - _w.Height(x + 1, z)) > 0.1f || MathF.Abs(g0 - _w.Height(x - 1, z)) > 0.1f || _w.WaterDepth(x, z) > 0) continue;
                int gy = (int)MathF.Ceiling(g0);
                if (gy - g0 > 0.08f) continue;   // Boden muss fast genau auf der Rasterkante liegen (Spalt 1,0 m)
                var c0 = BaseBuilder.CellOf(new Vector3(x, gy + 0.5f, z));
                var cells = new[] { (c0.x - 1, c0.y, c0.z), (c0.x - 1, c0.y + 1, c0.z), (c0.x + 1, c0.y, c0.z), (c0.x + 1, c0.y + 1, c0.z), (c0.x, c0.y + 1, c0.z) };
                bool okPlace = true;
                foreach (var c in cells) okPlace &= _build.TryPlace(c, BShape.Block, BMat.Holz, 0, true, _player.Inv) == null;
                if (!okPlace) continue;
                done = true;
                float gapTop = c0.y + 1f - g0;
                // a) unter der Decke stehen bleiben wollen: Aufstehen muss verweigert werden
                // Ducken schaltet um (7-Days-Abgleich 17.12.): erst an, unter der Decke wieder „aus“ drücken → Aufstehen wird verweigert
                Input.ActionPress("ducken");
                for (int i = 0; i < 10; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                Input.ActionRelease("ducken");
                for (int i = 0; i < 5; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                await Teleport(new Vector3(c0.x + 0.5f, g0 + 0.05f, c0.z + 0.5f), 0, 0);
                for (int i = 0; i < 20; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                Input.ActionPress("ducken");
                for (int i = 0; i < 5; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                Input.ActionRelease("ducken");
                for (int i = 0; i < 30; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                bool stillCrouch = _player.Crouching;
                // b) geduckt hindurchgehen (von +Z nach -Z)
                await Teleport(new Vector3(c0.x + 0.5f, g0 + 0.05f, c0.z + 3.5f), 0, 0);
                Input.ActionPress("ducken");
                for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                Input.ActionRelease("ducken"); Input.ActionPress("vor");
                for (int i = 0; i < 720; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);   // 6 s: Ducken 1,3 m/s (R-S1) braucht für 3,9 m ≈ 3 s
                Input.ActionRelease("vor");
                Input.ActionPress("ducken"); await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); Input.ActionRelease("ducken");   // wieder aufstehen (Umschalter)
                bool through = _player.GlobalPosition.Z < c0.z - 0.4f;
                SmokeLine($"RAUCHTEST Bewegung: geduckt unter Spalt {gapTop:0.00} m → durch {through}, Aufstehen unter Decke verweigert {stillCrouch}{(through && stillCrouch ? "" : " FEHLER")}");
            }
        // Spielweg-Proben 17.12. (Code-QS P1): Tab nach Fenster-zu, Ducken-Umschalter, Durchsuchen
        {
            async Task Tap(string a) { Input.ActionPress(a); await Frames(3); Input.ActionRelease(a); await Frames(3); }
            async Task TabKey() { var ev = new InputEventKey { Keycode = Godot.Key.Tab, PhysicalKeycode = Godot.Key.Tab, Pressed = true }; GetViewport().PushInput(ev); await Frames(12); }
            await Teleport(SmokeFreeSpot()); await Frames(10);
            if (_dialogOpen) CloseDialog();
            // Tab: öffnen, mit Tab schließen, wieder öffnen (dreimal). Ohne Fokus-Freigabe verschluckt Godot den zweiten Tab.
            int tabOk = 0;
            for (int k = 0; k < 3; k++)
            {
                await TabKey(); bool opened = _dialogOpen && _window == _bagWin;
                await TabKey(); bool closed = !_dialogOpen;
                GD.Print($"TABPROBE {k}: auf {opened} (Dialog {_dialogOpen}, Fenster {_window?.GetType().Name}, Fokus {GetViewport().GuiGetFocusOwner()?.GetType().Name}) zu {closed}");
                if (opened && closed) tabOk++;
            }
            if (_dialogOpen) CloseDialog();
            // Ducken: antippen = geduckt bleiben, nochmal antippen = aufstehen (Halten-Verhalten würde nach dem Loslassen aufstehen)
            await Tap("ducken"); await Frames(20); bool dOn = _player.Crouching;
            await Tap("ducken"); await Frames(30); bool dOff = !_player.Crouching;
            // Durchsuchen
            bool sOpen = false, sBar = false, sLook = false, sDone = false, sAway = false; string sInfo = "keine Kiste";
            var ci = _containers.FirstOrDefault(c => !c.Table.StartsWith("bunker"));
            if (ci != null)
            {
                await Teleport(ci.Pos + new Vector3(0, 0.1f, 1.0f)); await Frames(5);
                _looted.Remove(ci.Id);
                StartSearch(ci.Id); await Frames(6);
                sOpen = _dialogOpen && _window == _boxWin && _searchId == ci.Id;
                sBar = _searchT > 0 && _searchT < SearchTime;
                _player.SetLook(MathF.PI + 0.5f, 0.6f); await Frames(2);   // Kamera weit weg von der Kiste
                bool lookAway = LookContainer(out _) != ci.Id;             // Gegenprobe: das alte Verhalten hätte hier abgebrochen
                sLook = lookAway && _searchId == ci.Id;
                var until = _now + 2.5f;
                while (_now < until && _searchId >= 0) await Frames(2);
                sDone = _looted.Contains(ci.Id) && _dialogOpen && _window == _boxWin;
                CloseDialog();
                OpenContainerWindow(ci.Id); await Frames(5);
                await Teleport(ci.Pos + new Vector3(14f, 0.5f, 0)); await Frames(20);
                sAway = !_dialogOpen;
                if (_dialogOpen) CloseDialog();
                sInfo = $"Fenster sofort {sOpen}, Balken läuft {sBar}, Kamera weg (alte Regel hätte abgebrochen) {lookAway}, Suche läuft weiter {sLook}, fertig {sDone}, schließt bei 14 m {sAway}";
            }
            bool all = tabOk == 3 && dOn && dOff && sOpen && sBar && sLook && sDone && sAway;
            SmokeLine($"RAUCHTEST Spielweg 17.12.: Tab 3× auf/zu {tabOk}/3, Ducken an {dOn} aus {dOff}, Durchsuchen: {sInfo}{(all ? "" : " FEHLER")}");
        }
            if (!done) SmokeLine("RAUCHTEST Bewegung: kein ebener Platz für den Spalt-Test");
        }
    }

    private async Task SmokeM2()
    {
        // a) Teppichluke öffnen
        var bk = _w.Bunkers.First(b => b.Entrance == BunkerEntrance.Carpet);
        var carpet = _iw.All.First(i => i.Bunker == bk.Id && i.Kind == IKind.Carpet);
        var hatch = _iw.All.First(i => i.Bunker == bk.Id && i.Kind == IKind.Hatch);
        Interact(carpet); Interact(hatch);
        SmokeLine($"RAUCHTEST M2: Bunker {bk.Id} Stufe {bk.Tier}, Teppich {carpet.State}, Luke {hatch.State}, entdeckt {_bunkersFound.Contains(bk.Id)}");
        // b) im Raum stehen: Boden trägt, keine Rettung an die Oberfläche
        var r0 = bk.WorldRect(bk.Rooms[0]);
        var inRoom = new Vector3(r0.GetCenter().X, bk.FloorY + 0.3f, r0.GetCenter().Y);
        if (bk.ShaftRect.Grow(0.6f).HasPoint(r0.GetCenter())) inRoom.X = r0.Position.X + 0.9f;
        await Teleport(inRoom);
        await Frames(90);
        float yRoom = _player.GlobalPosition.Y;
        SmokeLine($"RAUCHTEST M2: im Bunker Y {yRoom:0.00} (Boden {bk.FloorY:0.00}), im Bunker erkannt {_w.BunkerAt(_player.GlobalPosition) != null}, geschützt {_player.InCavity(_player.GlobalPosition)}");
        // c) Leiter hoch
        await Teleport(new Vector3(bk.Shaft.X, bk.FloorY + 0.1f, bk.Shaft.Y + 0.1f), MathF.PI, 0.2f);
        Input.ActionPress("vor");
        float maxY = -1e9f;
        for (int f = 0; f < 480; f++) { await Frames(1); maxY = MathF.Max(maxY, _player.GlobalPosition.Y); }
        Input.ActionRelease("vor");
        await Frames(30);
        SmokeLine($"RAUCHTEST M2: Leiter von {bk.FloorY:0.0} bis {maxY:0.0} (Hausboden {bk.TopY:0.0}), jetzt {_player.GlobalPosition.Y:0.0}, auf Leiter {_player.OnLadder}");
        // c2) Leiter runter: ersetzt durch SmokeLadder (Boards/Carpet/Cellar von oben, B41-1)

        // d) Wand einschlagen, dann Decke ohne Träger
        var st = _structs[bk.Settlement];
        var house = _w.Settlements[bk.Settlement].Buildings[bk.Building];
        // ab ls-gen-3.0 bestehen Häuser aus Blöcken (Shaped/Box je Zelle, ~1 m hoch) statt geschosshoher Wandkästen (Code-QS 8.12. P1)
        float wallH = 2.5f;
        Piece wall = null;
        foreach (float h in new[] { 2.5f, 0.9f })
        {
            wall = st.Pieces.Where(pc => pc.Alive && (pc.Kind == PieceKind.Box || pc.Kind == PieceKind.Shaped) && pc.Collide && !pc.Indestructible && pc.S.Y > h && pc.Mat != Mat.Concrete
                                          && pc.C.Y - pc.S.Y / 2 < bk.TopY + 0.5f && pc.S.X * pc.S.Z < 2.5f
                                          && pc.C.Y - pc.S.Y / 2 > _w.Height(pc.C.X, pc.C.Z) + 0.2f && pc.C.Y < _w.Height(pc.C.X, pc.C.Z) + 2.2f   // über Gelände, in Schlaghöhe
                                          && new Vector2(pc.C.X, pc.C.Z).DistanceTo(house.Center) < house.Size.Length() / 2 + 1)
                .OrderByDescending(pc => new Vector2(pc.C.X, pc.C.Z).DistanceSquaredTo(house.Center)).FirstOrDefault();   // Außenwand
            if (wall != null) { wallH = h; break; }
        }
        if (wall == null) { SmokeLine("RAUCHTEST M2: Wand einschlagen FEHLT (keine zerstörbare Wand am Haus gefunden)"); goto Graben; }
        GD.Print($"RAUCHTEST Info Wand: Art {wall.Kind}, Stoff {wall.Mat}, Mitte {wall.C}, Größe {wall.S}, Hp {wall.Hp}, Hausmitte {house.Center}");
        var hc = new Vector3(house.Center.X, 0, house.Center.Y);
        var nrm = new Vector3(wall.C.X - hc.X, 0, wall.C.Z - hc.Z);
        bool alongX = MathF.Abs(wall.S.X - wall.S.Z) < 0.01f ? MathF.Abs(nrm.X) > MathF.Abs(nrm.Z) : wall.S.X < wall.S.Z;   // Block 1×1: Seite nach der größeren Abweichung von der Hausmitte
        nrm = alongX ? new Vector3(MathF.Sign(nrm.X), 0, 0) : new Vector3(0, 0, MathF.Sign(nrm.Z));
        var stand = new Vector3(wall.C.X, 0, wall.C.Z) + nrm * 1.6f;
        stand.Y = _w.Height(stand.X, stand.Z) + 0.2f;
        await Teleport(stand);
        _player.Inv.Add("vorschlaghammer", 1);
        int hits = 0;
        while (wall.Alive && hits < 400)   // Vorbild-Werte: Ziegelwand 1.200 / Vorschlaghammer ≈ 16 je Schlag
        {
            var cam = _player.Cam.GlobalPosition;
            var target = wall.S.Y < 1.5f ? wall.C : new Vector3(wall.C.X, MathF.Min(cam.Y, wall.C.Y + wall.S.Y / 2 - 0.2f), wall.C.Z);
            _player.Surv.Stamina = 100;
            if (hits == 0)
            {
                var rw = Ray(cam, cam + (target - cam).Normalized() * 2.6f);
                string what = "nichts";
                if (rw.Count > 0 && rw["collider"].AsGodotObject() is Node cn)
                {
                    int pid0 = cn.HasMeta("structure") && cn.GetMeta("structure").AsInt32() == bk.Settlement ? st.PieceFromHit(rw) : -2;
                    what = $"{cn.Name} bei {(Vector3)rw["position"]}, Teil {pid0} (Wand {wall.Id})";
                }
                GD.Print($"RAUCHTEST Info Wand-Strahl: Kamera {cam}, Ziel {target}, trifft {what}");
            }
            HandleSwing(cam, (target - cam).Normalized());
            hits++;
        }
        await Frames(10);
        int deadBefore = st.Pieces.Count(pc => !pc.Alive);
        int collapsed = 0;
        foreach (var pc in st.Pieces.ToList())
            if (pc.Alive && !pc.Indestructible && (pc.Kind == PieceKind.Box || pc.Kind == PieceKind.Shaped) && pc.Supports.Length == 1 && pc.S.Y > wallH && new Vector2(pc.C.X, pc.C.Z).DistanceTo(house.Center) < house.Size.Length() / 2 + 0.5f)
                collapsed += st.Kill(pc.Id);
        st.RequestRebuild();
        await Frames(20);
        SmokeLine($"RAUCHTEST M2: Wand nach {hits} Schlägen {(wall.Alive ? "steht FEHLER" : "zerstört")}, danach Einsturz {collapsed} Teile, Ort jetzt {st.Pieces.Count(pc => !pc.Alive)} zerstört, Neuaufbau läuft {st.Busy}");

    Graben:
        // e) Graben
        // freie, flache Stelle ohne Straße, Gebäude und Bäume in Schlagrichtung suchen
        var dig = new Vector3(_spawn.X + 25, 0, _spawn.Y + 25);
        for (int k = 0; k < 200; k++)
        {
            float dx = 25 + (k % 10) * 9f, dz = 25 + (k / 10) * 9f;
            float x = _spawn.X + dx, z = _spawn.Y + dz;
            if (_w.RoadMask(x, z) > 0.01f || _w.RoadMask(x, z - 2) > 0.01f || _w.Obstacles.Find(x, z, 5f) >= 0 || _w.Slope(x, z) > 0.3f || _w.Forest(x, z) > 0.15f || _w.SettlementAt(x, z, 5f) != null) continue;
            dig = new Vector3(x, 0, z); break;
        }
        dig.Y = _w.Height(dig.X, dig.Z) + 0.2f;
        await Teleport(dig);
        _player.Inv.Add("spitzhacke", 1);
        for (int k = 0; k < 6; k++)
        {
            _player.Surv.Stamina = 100;
            var cam = _player.Cam.GlobalPosition;
            HandleSwing(cam, (new Vector3(0, -1.2f, -1f)).Normalized());
            await Frames(3);
        }
        await Frames(60);
        SmokeLine($"RAUCHTEST M2: Grabungen {_w.Edits.Count}, Spieler Y {_player.GlobalPosition.Y:0.00}, Boden {_w.Height(_player.GlobalPosition.X, _player.GlobalPosition.Z):0.00}");

        // f) Strom in Stufe 3
        var b3 = _w.Bunkers.FirstOrDefault(b => b.LockedRoom >= 0);
        if (b3 != null)
        {
            var sw = _iw.All.First(i => i.Bunker == b3.Id && i.Kind == IKind.Switch);
            var sd = _iw.All.First(i => i.Bunker == b3.Id && i.Kind == IKind.SecDoor);
            Interact(sd); int sd0 = sd.State;
            Interact(sw); int sw0 = sw.State;
            _player.Inv.Add("sicherung", 1);
            Interact(sw); Interact(sd);
            SmokeLine($"RAUCHTEST M2: Stufe 3 Tür ohne Strom {sd0}, Schalter ohne Sicherung {sw0}, mit Sicherung {sw.State}, Strom {_iw.Powered.Contains(b3.Id)}, Tür {sd.State}, Lichter {(_iw.BunkerLights.TryGetValue(b3.Id, out var l) ? l.Count(x => x.Visible) : 0)}");
        }
        // g) Stollenmund: Tür auf, in den Block, Leiter runter
        var bp = _w.Bunkers.FirstOrDefault(b => b.Entrance == BunkerEntrance.Portal);
        if (bp != null)
        {
            var pd = _iw.All.First(i => i.Bunker == bp.Id && i.Kind == IKind.Door);
            Interact(pd);
            var inside = new Vector3(bp.Shaft.X, bp.TopY + 0.3f, bp.Shaft.Y);
            await Teleport(inside + new Vector3(0, 0, 0.1f), 0, -1.2f);
            Input.ActionPress("vor");
            await Frames(400);
            Input.ActionRelease("vor");
            await Frames(30);
            SmokeLine($"RAUCHTEST M2: Stollen {bp.Id} Stufe {bp.Tier}, Tür {pd.State}, Spieler Y {_player.GlobalPosition.Y:0.0} (Boden Anlage {bp.FloorY:0.0}, Block {bp.TopY:0.0}), im Bunker {_w.BunkerAt(_player.GlobalPosition) != null}");
        }
        // g2) Tiefenkomplex (Stufe 5): über den inneren Leiterschacht eine Ebene tiefer
        var deep = _w.Bunkers.Where(b => b.Tier == 5 && b.Entrance == BunkerEntrance.Inner).OrderByDescending(b => b.Level).FirstOrDefault();
        if (deep != null)
        {
            var up = _w.Bunkers[deep.Above];
            await Teleport(new Vector3(deep.Shaft.X, deep.TopY + 0.3f, deep.Shaft.Y + 0.1f), 0, -1.2f);
            bool ladder = _player.OnLadder;
            Input.ActionPress("vor");
            await Frames(420);
            Input.ActionRelease("vor");
            await Frames(30);
            var here = _w.BunkerAt(_player.GlobalPosition);
            SmokeLine($"RAUCHTEST M2: Tiefenkomplex {deep.Complex}, von Ebene {up.Level + 1} ({up.FloorY:0.0}) nach {deep.TierName} ({deep.FloorY:0.0}): Spieler Y {_player.GlobalPosition.Y:0.0}, erkannt {(here == null ? "nein" : here.TierName)}, Leiter oben {ladder}");
        }
        // g4) Obergeschoss (M2-20b): im zweigeschossigen Haus die Treppe hinauf
        var two = _w.Houses.Where(h => h.Stair != null).OrderBy(h => h.Center.Length()).FirstOrDefault();
        if (two != null)
        {
            var sr = two.Stair;
            var doorH = _houseDoor[two.HouseId]; if (doorH != null && doorH.State == 0) Interact(doorH);
            await Teleport(new Vector3(sr.Foot.X, two.GroundY + 0.2f, sr.Foot.Y), MathF.Atan2(-sr.Dir.X, -sr.Dir.Y), 0);
            await Frames(20);
            Input.ActionPress("vor");
            float maxUp = 0;
            for (int f = 0; f < 360; f++) { await Frames(1); maxUp = MathF.Max(maxUp, _player.GlobalPosition.Y); }
            Input.ActionRelease("vor");
            await Frames(30);
            float yUp = _player.GlobalPosition.Y;
            SmokeLine($"RAUCHTEST M2: Obergeschoss Haus {two.HouseId}, Treppe {sr.Run:0.0} m, Spieler Y {yUp:0.00} (Erdgeschoss {two.GroundY:0.00}, oben {two.UpperY:0.00}), oben angekommen {yUp > two.UpperY - 0.3f}, im Haus {_w.HouseAt(_player.GlobalPosition.X, _player.GlobalPosition.Y, _player.GlobalPosition.Z) == two.HouseId}");
        }
        // g3) Autobahnbrücke: auf der Autobahn über die Platte gehen
        if (_w.Bridges.Count > 0)
        {
            var br = _w.Bridges[0];
            var start = br.Center - br.Dir * (br.Length / 2 + 6f) + new Vector2(-br.Dir.Y, br.Dir.X) * 5f;   // auf einer Fahrbahn, neben der Mittelwand
            await Teleport(new Vector3(start.X, _w.Height(start.X, start.Y) + 1.2f, start.Y), MathF.Atan2(-br.Dir.X, -br.Dir.Y), 0);
            Input.ActionPress("vor");
            float minY = float.MaxValue, maxBY = float.MinValue; bool mid = false;
            for (int f = 0; f < 3000; f++)
            {
                await Frames(1);
                var pp = _player.GlobalPosition;
                float along = (new Vector2(pp.X, pp.Z) - br.Center).Dot(br.Dir);
                if (MathF.Abs(along) < br.Length / 2 - 4f) { minY = MathF.Min(minY, pp.Y); maxBY = MathF.Max(maxBY, pp.Y); if (MathF.Abs(along) < 3f) mid = true; }
                if (along > br.Length / 2 + 4f) break;
            }
            Input.ActionRelease("vor");
            SmokeLine($"RAUCHTEST M2: Brücke 0 von {_w.Bridges.Count}, Autobahn {br.DeckY:0.0} über {br.Under?.Name} {br.UnderY:0.0}, Spieler auf der Platte Y {minY:0.0}–{maxBY:0.0}, Mitte erreicht {mid}");
        }
        // h) Auftrag: Aushang lesen, Bergung annehmen, Gut holen, abgeben, Belohnung wählen; zweiten Auftrag offen lassen
        var qb = _w.Quests.FirstOrDefault(q => q.Type == QuestType.Bergen);
        if (qb != null)
        {
            var board = _iw.All.First(i => i.Kind == IKind.Board && i.Tag == qb.Settlement);
            Interact(board);
            bool dlg = _window is UI.Quests.QuestWindow;
            var qv = ViewOf(qb, 0);
            SmokeLine($"RAUCHTEST UI: Auftragsfenster {dlg}, Angebot {qv.Title} Stufe {qv.Tier} {qv.Kind}, Ziele {qv.Goals.Count}, Belohnungen {qv.Rewards.Count}, {qv.Meters:0} m {qv.Dir}");
            AcceptQuest(qb);
            var cargo = _iw.All.First(i => i.Kind == IKind.Cargo && i.Tag == qb.Id);
            await Teleport(cargo.Pivot.GlobalPosition + new Vector3(0, 0.3f, 1.2f));
            await Frames(10);
            Interact(cargo);
            UpdateQuest(_player.GlobalPosition);
            int stage = _quests.Stage;
            float before = _player.Inv.Mass;
            OpenBoard(qb.Settlement);
            CompleteQuest(qb, qb.Rewards[2]);
            float after = _player.Inv.Mass;
            var q2 = _w.Quests.First(q => q.Settlement != qb.Settlement && _quests.IsOpen(q));
            AcceptQuest(q2);
            UpdateQuest(_player.GlobalPosition);
            SmokeLine($"RAUCHTEST M2: Auftrag {qb.Id} ({qb.Type}) Aushang offen {dlg}, Gut {cargo.State}, Stufe nach Aufnahme {stage}, erledigt {_quests.Done.Contains(qb.Id)}, Last {before:0.0} → {after:0.0} kg (Gut ab, Belohnung dazu), Gut abgegeben {_player.Inv.Count("auftragsgut") == 0}, zweiter Auftrag {q2.Id} ({q2.Type}) aktiv {_quests.Active == q2.Id}, Dialog zu {!_hud.Dialog.Visible && _window == null}");
            // h2) Handelsposten: Theke vorhanden, Dialog öffnet tagsüber, Kauf mit Marken, nachts geschlossen
            if (_w.Traders.Count > 0)
            {
                var tr = _w.Traders[0];
                var desk = _iw.All.FirstOrDefault(i => i.Kind == IKind.Trader && i.Tag == tr.Id);
                double keepMin = _clock.GameMinutes;
                _clock.GameMinutes = Math.Floor(_clock.GameMinutes / 1440) * 1440 + 10 * 60;
                int m0 = _player.Inv.Count(Trade.Currency);
                _player.Inv.Add(Trade.Currency, 200);
                OpenTrader(tr.Id);
                bool tdlg = _hud.Dialog.Visible;
                var tst = _traders[tr.Id];
                var cheap = tst.Stock.Where(kv => kv.Value > 0).OrderBy(kv => Trade.SellPrice(tr, kv.Key)).First().Key;
                string err = Trade.Buy(tr, tst, _player.Inv, cheap);
                CloseDialog();
                _clock.GameMinutes = Math.Floor(_clock.GameMinutes / 1440) * 1440 + 22 * 60;
                bool closed = !Trade.IsOpen(_clock.GameMinutes);
                _clock.GameMinutes = keepMin;
                SmokeLine($"RAUCHTEST M5: {tr.Name} in {tr.Place}, Theke {desk != null}, Dialog {tdlg}, Kauf {cheap} {(err ?? "ok")}, Marken {m0 + 200} → {_player.Inv.Count(Trade.Currency)}, nachts geschlossen {closed}");
                // h3) Händlervermittlung: Auftrag beim Händler annehmen, abgeben, Ruf steigt
                var tq = _w.Quests.FirstOrDefault(q => q.Trader == tr.Id && q.Type == QuestType.Raeumen && q.MinRepLevel == 0 && _quests.IsOpen(q));
                if (tq != null)
                {
                    int keepActive = _quests.Active, keepStage = _quests.Stage;
                    _quests.Active = -1;
                    _clock.GameMinutes = Math.Floor(_clock.GameMinutes / 1440) * 1440 + 10 * 60;
                    OpenTraderQuests(tr.Id);
                    bool qdlg = _window is UI.Quests.QuestWindow;
                    AcceptQuest(tq);
                    bool acc = _quests.Active == tq.Id;
                    UpdateQuest(_player.GlobalPosition);
                    _quests.Stage = QuestLog.Ready;
                    int rep0 = _traders[tr.Id].Rep, mk0 = _player.Inv.Count(Trade.Currency);
                    OpenTraderQuests(tr.Id);
                    CompleteQuest(tq, tq.Rewards[0]);
                    SmokeLine($"RAUCHTEST M5: Händlerauftrag {tq.Id} Stufe {tq.Tier} Dialog {qdlg}, angenommen {acc}, erledigt {_quests.Done.Contains(tq.Id)}, Ruf {rep0} → {_traders[tr.Id].Rep}, Marken {mk0} → {_player.Inv.Count(Trade.Currency)}");
                    _clock.GameMinutes = keepMin;
                    _quests.Active = keepActive; _quests.Stage = keepStage;
                }
                // h4) Automat: kaufen, ohne Werkzeug nicht aufbrechbar
                if (_w.Vending.Count > 0)
                {
                    var vst = _vend[0];
                    var vbox = _iw.All.FirstOrDefault(i => i.Kind == IKind.Vending && i.Tag == 0);
                    Interact(vbox);
                    bool vdlg = _hud.Dialog.Visible;
                    CloseDialog();
                    var ware = vst.Stock.First(kv => kv.Value > 0).Key;
                    int vk0 = _player.Inv.Count(ware);
                    string ve = Vending.Buy(vst, _player.Inv, ware);
                    SmokeLine($"RAUCHTEST M5: Automat {_w.Vending[0].Kind} Dialog {vdlg}, Kauf {ware} {(ve ?? "ok")}, {vk0} → {_player.Inv.Count(ware)}, Automaten {_w.Vending.Count}");
                }
                // h5) Schatzkarte lesen, hingehen, graben; Tagebuch öffnen
                {
                    var here = _player.GlobalPosition;
                    _player.Inv.Add(Treasure.Item, 1);
                    ReadMaps(here);
                    var tm = _maps.LastOrDefault();
                    bool marked = tm != null && _mapMarks.ContainsKey(tm.Serial);
                    bool found = false; int stabs = 0;
                    if (tm != null)
                    {
                        await Teleport(new Vector3(tm.X + 1.2f, _w.Height(tm.X + 1.2f, tm.Z) + 0.3f, tm.Z));
                        UpdateTreasure(_player.GlobalPosition);
                        for (; stabs < 8 && !tm.Found; stabs++)
                        {
                            _w.Dig(tm.X, tm.Z, 0.35f, out int dvi, out int dvj);
                            DigForTreasure(tm.Spot, dvi, dvj);
                        }
                        found = tm.Found;
                    }
                    OpenJournal();
                    bool jdlg = _hud.Dialog.Visible;
                    CloseDialog();
                    SmokeLine($"RAUCHTEST M5: Schatzkarte {(tm == null ? "unlesbar" : tm.Hint)}, Steinhaufen {marked}, ausgegraben {found} nach {stabs} Stichen, Tagebuch {jdlg}, Herausforderungen {_challengesDone.Count}");
                    await Teleport(here);
                }
                // h6) Herstellung: Handarbeit, Werkbank aufstellen, Bretter herstellen, Ausgabe nehmen
                {
                    var inv = _player.Inv;
                    // ab ls-gen-3.0 stehen um den Händler Blockhäuser: Stationen auf freier, flacher Fläche aufstellen (Code-QS 8.12. P1)
                    await Teleport(SmokeFreeSpot());
                    inv.Add("stoff", 2); inv.Add("holz", 12); inv.Add("schrott", 6);
                    int vb0 = inv.Count("verband");
                    OpenInventory(); bool hdlg = _hud.Dialog.Visible; OpenCraft(-1); hdlg &= _hud.Dialog.Visible;
                    Craft.Enqueue(_hand, Craft.Get("verband"), inv, _known);
                    Craft.Enqueue(_hand, Craft.Get("werkbank"), inv, _known);
                    TickCrafting(70f);
                    bool kit = inv.Count("werkbank") == 1;
                    PlaceStation("werkbank");
                    int wi = _stations.Count - 1;
                    bool placed = wi >= 0 && _stationIt.ContainsKey(wi) && inv.Count("werkbank") == 0;
                    if (!placed) { SmokeLine($"RAUCHTEST M4: Werkbank aufstellen FEHLT bei {_player.GlobalPosition}"); goto Bauen; }
                    Interact(_stationIt[wi]);
                    bool wdlg = _hud.Dialog.Visible || _window is CraftWindow;
                    CloseDialog();
                    inv.Add("holz", 2);
                    string ce = Craft.Enqueue(_stations[wi], Craft.Get("brett"), inv, _known);
                    TickCrafting(12f);
                    int out0 = _stations[wi].Output.GetValueOrDefault("brett");
                    int br0 = inv.Count("brett");
                    Craft.Collect(_stations[wi], inv);
                    // Bauteil an der Werkbank herstellen (Kapitel 08), Schmiede aufstellen und Bestand einlegen
                    inv.Add("naegel", 4);
                    string cb = Craft.Enqueue(_stations[wi], Craft.Get("bau_holz_block"), inv, _known);
                    TickCrafting(15f);
                    Craft.Collect(_stations[wi], inv);
                    int blk = inv.Count("bau_holz_block");
                    inv.Add("schmiede", 1); inv.Add("schrott", 6); inv.Add("holzkohle", 2);
                    _player.GlobalPosition += new Vector3(3f, 0, 0);   // B41-7: Stationen belegen ihre Felder, nicht übereinander aufstellen
                    PlaceStation("schmiede");
                    int si = _stations.Count - 1;
                    int dep = Craft.Deposit(_stations[si], inv, "schrott") + Craft.Deposit(_stations[si], inv, "holzkohle");
                    OpenCraft(si); bool sdlg = _hud.Dialog.Visible && _hud.Dialog.Visible; CloseDialog();
                    _player.GlobalPosition += new Vector3(3f, 0, 0);   // B41-7: Stationen belegen ihre Felder, nicht übereinander aufstellen
                    inv.Add("schlafsack", 1); PlaceStation("schlafsack");
                    SmokeLine($"RAUCHTEST M4: Schlafplatz {(_bed == _stations.Count - 1 ? "als Wiedereinstieg gesetzt" : "FEHLT FEHLER")}, Knopf am Todesbild {(_bed >= 0)}");
                    OpenCraftWindow(-1); bool uiw = _window is CraftWindow; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); CloseDialog();
                    OpenCraftWindow(si); bool uis = _window is CraftWindow; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); CloseDialog();
                    bool uit = false;
                    if (_w.Traders.Count > 0) { OpenTradeWindow(0); uit = _window is UI.Trade.TradeWindow; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); CloseDialog(); }
                    SmokeLine($"RAUCHTEST UI: Händlerfenster {uit}");
                    SmokeLine($"RAUCHTEST UI: Rucksackfenster {uiw}, Stationsfenster {uis}, geschlossen {_window == null && !_dialogOpen}, Kompassmarken {CompassMarks().Count}, Kartenpunkte {MapPoints().Count}");
                    SmokeLine($"RAUCHTEST M4: Holzblock an Werkbank {(cb ?? "ok")} → {blk}, Schmiede {_stations[si].Kind} Bestand {dep}, Dialog {sdlg}");
                    SmokeLine($"RAUCHTEST M4: Rucksack + Reiter Herstellen {hdlg}, Verband {vb0} → {inv.Count("verband")}, Bausatz {kit}, Werkbank aufgestellt {placed}, Dialog {wdlg}, Bretter {(ce ?? "ok")} Ausgabe {out0}, Gepäck {br0} → {inv.Count("brett")}");
                    _smokeStations = _stations.Count(x => !x.Removed);
                }
            Bauen:
                // h7) Bauen: Baumodus, Blockturm mit Kragarm, Stütze einschlagen, Einsturz, wieder aufbauen
                {
                    var inv = _player.Inv;
                    inv.Add("bau_holz_block", 6); inv.Add("bau_holz_boden", 4); inv.Add("blech", 2);
                    SetBuildMode(true);
                    UpdateBuildTarget();
                    string bpr = BuildPrompt();
                    var pp = _player.GlobalPosition;
                    var c0 = BaseBuilder.CellOf(new Vector3(pp.X + 3f, _w.Height(pp.X + 3f, pp.Z) + 0.3f, pp.Z));
                    string e0 = _build.TryPlace(c0, BShape.Block, BMat.Holz, 0, GroundedAt(c0), inv);
                    string e1 = _build.TryPlace((c0.x, c0.y + 1, c0.z), BShape.Block, BMat.Holz, 0, false, inv);
                    string e2 = _build.TryPlace((c0.x + 1, c0.y + 1, c0.z), BShape.Platte, BMat.Holz, 0, false, inv);
                    int built = _build.Alive;
                    var res = _build.St.Damage(_build.PieceOfRec(_build.Recs.Count - 3), 1000f);
                    int fell = _build.Settle();
                    string e3 = _build.TryPlace(c0, BShape.Block, BMat.Holz, 0, GroundedAt(c0), inv);
                    string up = _build.Upgrade(_build.Recs.Count - 1, inv);
                    _build.Settle();
                    SmokeLine($"RAUCHTEST M4: Aufwerten {(up ?? "ok")} → {BaseBuilder.MatName(_build.Recs[^1].Mat)}, Halt nach Graben-Markierung {_build.Recs[^1].Grounded}");
                    SetBuildMode(false);
                    SmokeLine($"RAUCHTEST M4: Bauen Prompt „{bpr[..Math.Min(40, bpr.Length)]}…“, Setzen {(e0 ?? "ok")}/{(e1 ?? "ok")}/{(e2 ?? "ok")}, Teile {built}, Stütze zerstört {res.Destroyed}, eingestürzt {fell}, neu {(e3 ?? "ok")}, jetzt {_build.Alive}");
                    _smokeBuilds = _build.Alive;
                }
                // h7b) Tür wählen, setzen, öffnen (M2-27h, Ober-QS P1-2): Weg über das Formenmenü (IShapeHost wie ShapeMenu.Apply), Vorschau, Setzen, E
                {
                    var inv = _player.Inv;
                    inv.Add("bau_holz_satz", 4);
                    OpenShapeMenu();
                    var host = (UI.Build.IShapeHost)this;
                    int listed = host.Doors.Count;
                    bool known = host.DoorKnown("tuer_1x2", BMat.Holz);
                    host.ChooseDoor("tuer_1x2", BMat.Holz);
                    CloseDialog();
                    SetBuildMode(true);
                    UpdateBuildTarget();
                    string dpr = BuildPrompt();
                    var pp = _player.GlobalPosition;
                    var c0 = BaseBuilder.CellOf(new Vector3(pp.X - 3f, _w.Height(pp.X - 3f, pp.Z) + 0.3f, pp.Z + 2f));
                    string pe = _build.TryPlaceDoor(c0, _bDoor ?? "?", _bMat, 0, GroundedAt(c0), inv);
                    int di = _build.Recs.FindLastIndex(r => r.Door == "tuer_1x2");
                    int boxes = _w.Obstacles.Boxes.Count, pieces = _build.St.Pieces.Count;
                    string t1 = di >= 0 ? _build.ToggleDoor(di) : "nicht gesetzt";
                    bool opened = di >= 0 && _build.Recs[di].Open;
                    string t2 = di >= 0 ? _build.ToggleDoor(di) : "nicht gesetzt";
                    bool same = _w.Obstacles.Boxes.Count == boxes && _build.St.Pieces.Count == pieces;
                    SetBuildMode(false);
                    _bDoor = null;
                    bool ok = listed == BuildDoors.All.Length && known && dpr.Contains("Tür") && pe == null && t1 == null && opened && t2 == null && !_build.Recs[di].Open && same;
                    SmokeLine($"RAUCHTEST M4 Tür: Menü {listed} Öffnungsblöcke, bekannt {known}, Prompt „{dpr[..Math.Min(48, dpr.Length)]}…“, Setzen {pe ?? "ok"}, öffnen {t1 ?? "ok"} → offen {opened}, schließen {t2 ?? "ok"}, Teile/Hindernisse gleich {same}{(ok ? "" : " FEHLER")}");
                    _smokeBuilds = _build.Alive;
                }
                // h8) Blockkatalog: geformte Blöcke, Kollision je 16-m-Abschnitt, Treffer findet das Teil, nach Zerstören frei
                {
                    var pp = _player.GlobalPosition;
                    int gx = (int)MathF.Floor(pp.X) - 6, gz = (int)MathF.Floor(pp.Z) - 6;
                    int gy = (int)MathF.Floor(_w.Height(gx, gz)) + 3;
                    var swc = System.Diagnostics.Stopwatch.StartNew();
                    int first = _build.Recs.Count;
                    for (int a = 0; a < 8; a++) for (int b = 0; b < 8; b++)
                        _build.Add(new BuildRec { X = gx - a, Y = gy, Z = gz - b, Shape = (BShape)(3 + (a + b) % 7), Mat = BMat.Ziegel, Rot = a & 3, Hp = 500, Grounded = true });
                    double addMs = swc.Elapsed.TotalMilliseconds;
                    await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                    await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                    // Halbblock (Form 3) bei a=0,b=0: von oben treffen
                    int rec0 = first, pid0 = _build.PieceOfRec(rec0);
                    Godot.Collections.Dictionary Down() { var q = PhysicsRayQueryParameters3D.Create(new Vector3(gx + 0.5f, gy + 0.9f, gz + 0.5f), new Vector3(gx + 0.5f, gy - 0.2f, gz + 0.5f)); q.Exclude = new Godot.Collections.Array<Rid> { _player.GetRid() }; return GetWorld3D().DirectSpaceState.IntersectRay(q); }
                    var h1 = Down();
                    int hitPid = h1.Count > 0 && h1["collider"].AsGodotObject() == _build.St.Body ? _build.St.PieceFromHit(h1) : -1;
                    float hitY = h1.Count > 0 ? ((Vector3)h1["position"]).Y - gy : -1;
                    _build.St.Kill(pid0);
                    await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                    await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                    var h2 = Down();
                    bool freed = h2.Count == 0 || h2["collider"].AsGodotObject() != _build.St.Body || _build.St.PieceFromHit(h2) != pid0;
                    SmokeLine($"RAUCHTEST Blockwelt: 64 Formblöcke in {addMs:0} ms, Abschnitte {_build.St.ChunkCount}, Treffer Teil {hitPid == pid0} (Höhe {hitY:0.00}), nach Zerstören frei {freed}");
                    for (int k = first + 1; k < _build.Recs.Count; k++) if (_build.Recs[k].Alive) _build.St.Kill(_build.PieceOfRec(k), false);
                    _build.Settle();
                }
            }
            // h9) Strom, Fallen, Geschütze (Master v19 S22/10g, Prüfliste W Spielnachweis): echter Spielweg Rucksack „Aufstellen“ →
            //     Fenster „Strom und Verteidigung“ (Benzin, Einschalten, Munition, Einrasten, Anschließen) → Turm dreht und schießt auf Zombie
            {
                var inv = _player.Inv;
                var spot = SmokeFreeSpot();
                await Teleport(spot);
                string gen = "generator_benzin_2", tur = "geschuetz_smg";
                inv.Add(gen, 1); inv.Add(tur, 1); inv.Add("munition_9x18", 120); inv.Add("benzin", 25);
                OpenInventory(); bool pg = _hud.Press($"Aufstellen: {Inventory.Defs[gen].Name}");
                await Teleport(spot + new Vector3(2.4f, 0, 0));
                OpenInventory(); bool pt = _hud.Press($"Aufstellen: {Inventory.Defs[tur].Name}");
                var pw = _power.World; int ti = pw.Turrets.Count - 1;
                string gn = LordSurvival.Power.PowerData.DeviceName(gen), tn = pw.Turrets.Def[Math.Max(ti, 0)]?.Name ?? "?";
                OpenPower();
                bool pb1 = _hud.Press($"{gn}: Benzin nachfüllen"), pb2 = _hud.Press($"{gn}: einschalten"), pb3 = _hud.Press($"{tn}: Munition einlegen"),
                     pb4 = (ti >= 0 && pw.Turrets.Locked[ti]) || _hud.Press($"{tn}: Munition einrasten"), pb5 = _hud.Press($"{tn}: an nächste Stromquelle anschließen");
                CloseDialog();
                int ammo0 = ti >= 0 ? pw.Turrets.Ammo[ti].Total : 0;
                // Zombie 10 m vor dem Turm (Blickrichtung beim Aufstellen = Turmrichtung)
                var sf = -_player.Cam.GlobalTransform.Basis.Z; sf.Y = 0; sf = sf.Normalized();
                var tp = ti >= 0 ? new Vector3(pw.Turrets.X[ti], pw.Turrets.Y[ti], pw.Turrets.Z[ti]) : _player.GlobalPosition;
                int zi = _sim.Spawn(tp.X + sf.X * 10f, tp.Z + sf.Z * 10f, _rnd, ZState.Idle);
                float hp0 = zi >= 0 ? _sim.Hp[zi] : 0; int kills0 = _power.Kills;
                for (int k = 0; k < 600 && zi >= 0 && _sim.State[zi] != ZState.Free && _sim.Hp[zi] >= hp0; k++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                bool hit = zi >= 0 && (_sim.State[zi] == ZState.Free || _sim.Hp[zi] < hp0);
                int ammo1 = ti >= 0 ? pw.Turrets.Ammo[ti].Total : 0;
                bool powered = ti >= 0 && pw.Grid.Powered[pw.Turrets.Node[ti]];
                bool ok = pg && pt && ti >= 0 && pb1 && pb2 && pb3 && pb4 && pb5 && powered && hit && ammo1 < ammo0;
                SmokeLine($"RAUCHTEST Strom (W): Aufstellen Generator/Turm {pg}/{pt}, Fenster Benzin/Ein/Munition/Einrasten/Anschließen {pb1}/{pb2}/{pb3}/{pb4}/{pb5}, Strom {powered}, Turm schießt {ammo0}→{ammo1}, Zombie getroffen {hit} (HP {hp0:0}→{(zi >= 0 && _sim.State[zi] != ZState.Free ? _sim.Hp[zi] : 0):0}, Tote {_power.Kills - kills0}){(ok ? "" : " FEHLER")}");
                if (zi >= 0 && _sim.State[zi] != ZState.Free) _sim.Remove(zi);
                OpenPower(); while (_hud.Press($"{tn}: abbauen") || _hud.Press($"{gn}: abbauen")) { }
                CloseDialog();
            }
            // i) Gebäudeauftrag mit Stufe: Wächter erscheinen beim Annähern, alle besiegen → erfüllt
            var qg = _w.Quests.Where(q => q.AtBuilding && q.Type == QuestType.Raeumen && _quests.IsOpen(q)).OrderByDescending(q => q.Tier).First();
            AbandonQuest(q2);
            AcceptQuest(qg);
            var near = qg.TargetPos + new Vector2(25, 25);
            await Teleport(new Vector3(near.X, _w.Height(near.X, near.Y) + 0.5f, near.Y));
            UpdateQuest(_player.GlobalPosition);
            int guards = Enumerable.Range(0, ZombieSim.Capacity).Count(i => _sim.State[i] != ZState.Free && _sim.QuestMark[i] != 0);
            float hp = Enumerable.Range(0, ZombieSim.Capacity).Where(i => _sim.State[i] != ZState.Free && _sim.QuestMark[i] != 0).Select(i => _sim.Hp[i]).DefaultIfEmpty(0).Max();
            for (int i = 0; i < ZombieSim.Capacity; i++) if (_sim.State[i] != ZState.Free && _sim.QuestMark[i] != 0) _sim.Kill(i);
            UpdateQuest(_player.GlobalPosition);
            SmokeLine($"RAUCHTEST M2: Gebäudeauftrag {qg.Id} Stufe {qg.Tier} ({qg.Place}), Wächter {guards}/{qg.Count}, Lebenspunkte {hp:0}, nach Besiegen Stufe {_quests.Stage} (2 = erfüllt), zweiter Auftrag gescheitert {_quests.Failed.Contains(q2.Id)}");
            // j) Reparatur: Teile mitbringen, Gerät instand setzen → erfüllt; Verteidigen: Zeit am Ziel, Wellen kommen
            CompleteQuest(qg, qg.Rewards[0]);
            var qr = _w.Quests.FirstOrDefault(q => q.Type == QuestType.Reparieren && _quests.IsOpen(q));
            if (qr != null)
            {
                AcceptQuest(qr);
                foreach (var (id, n) in qr.Needs) _player.Inv.Add(id, n);
                var dev = _iw.All.First(i => i.Kind == IKind.Device && i.Tag == qr.Id);
                await Teleport(qr.DevicePos + new Vector3(0, 0.3f, 0) + new Basis(Vector3.Up, qr.DeviceYaw) * new Vector3(0, 0, 1.2f));
                string pr = Prompt(dev);
                Interact(dev);
                UpdateQuest(_player.GlobalPosition);
                SmokeLine($"RAUCHTEST M2: Reparatur {qr.Id} Stufe {qr.Tier} ({qr.Device}), Hinweis „{pr}“, Gerät {dev.State}, Stufe {_quests.Stage} (2 = erfüllt)");
                CompleteQuest(qr, qr.Rewards[1]);
            }
            var qd = _w.Quests.FirstOrDefault(q => q.Type == QuestType.Verteidigen && _quests.IsOpen(q));
            if (qd != null)
            {
                AcceptQuest(qd);
                await Teleport(new Vector3(qd.TargetPos.X + 4, _w.Height(qd.TargetPos.X + 4, qd.TargetPos.Y + 4) + 0.5f, qd.TargetPos.Y + 4));
                for (int k = 0; k < 31; k++) UpdateQuest(_player.GlobalPosition);
                int wave = Enumerable.Range(0, ZombieSim.Capacity).Count(i => _sim.State[i] != ZState.Free && _sim.QuestMark[i] != 0);
                SmokeLine($"RAUCHTEST M2: Verteidigen {qd.Id} Stufe {qd.Tier}, Fortschritt {_quests.Progress:0}/{qd.Hold:0} s, Angreifer {wave} (3 Wellen à {1 + qd.Tier} erwartet)");
            }
            _smokeQuest = (_quests.Active, _quests.Done.Count);
        }
        _smokeStates = _iw.All.Count(i => i.State != 0);
        _smokeDead = _structs.Where(x => !x.PlayerBuilt).Sum(x => x.Pieces.Count(pc => !pc.Alive));
        _smokeEdits = _w.Edits.Count;
        _smokeBz = Enumerable.Range(0, ZombieSim.Capacity).Count(i => _sim.State[i] != ZState.Free && _sim.BunkerId[i] >= 0);
        SmokeLine($"RAUCHTEST M2: Bunkerzombies {_smokeBz} in {_bunkersPopulated.Count} Anlagen, Treffer auf Spieler im Bunker möglich: {_player.Surv.Health:0} Gesundheit");
        await Teleport(new Vector3(_spawn.X, _w.Height(_spawn.X, _spawn.Y) + 0.3f, _spawn.Y));
    }

    private static void RegisterInput()
    {
        void Key(string a, params Key[] keys)
        {
            if (!InputMap.HasAction(a)) InputMap.AddAction(a);
            foreach (var k in keys) InputMap.ActionAddEvent(a, new InputEventKey { PhysicalKeycode = k });
        }
        Key("vor", Godot.Key.W, Godot.Key.Up);
        Key("zurueck", Godot.Key.S, Godot.Key.Down);
        Key("links", Godot.Key.A, Godot.Key.Left);
        Key("rechts", Godot.Key.D, Godot.Key.Right);
        Key("springen", Godot.Key.Space);
        Key("sprinten", Godot.Key.Shift);
        Key("ducken", Godot.Key.C, Godot.Key.Ctrl);
        Key("interagieren", Godot.Key.E);
        Key("lampe", Godot.Key.F);
        Key("rucksack", Godot.Key.Tab, Godot.Key.I);
        Key("bauen", Godot.Key.B);
        Key("bau_form", Godot.Key.Q);
        Key("bau_material", Godot.Key.T);
        Key("bau_drehen", Godot.Key.R);
        Key("nachladen", Godot.Key.R);   // Schusswaffe nachladen (außerhalb des Baumodus)
        Key("bau_rueckbau", Godot.Key.X);
        Key("bau_reparieren", Godot.Key.G);
        Key("bau_aufwerten", Godot.Key.U);
        Key("bau_kippen", Godot.Key.H);
        Key("bau_spiegeln", Godot.Key.N);
        Key("tagebuch", Godot.Key.J);
        Key("karte", Godot.Key.M);
        Key("ausruestung", Godot.Key.P);   // Ausrüstungsfenster (Lord 17.12.)
        Key("bau_formen", Godot.Key.V);
        if (!InputMap.ActionGetEvents("bau_formen").Any(x => x is InputEventMouseButton)) InputMap.ActionAddEvent("bau_formen", new InputEventMouseButton { ButtonIndex = MouseButton.Middle });
        if (!InputMap.HasAction("guertel_benutzen")) { InputMap.AddAction("guertel_benutzen"); InputMap.ActionAddEvent("guertel_benutzen", new InputEventMouseButton { ButtonIndex = MouseButton.Right }); }
        Key("slot1", Godot.Key.Key1); Key("slot2", Godot.Key.Key2); Key("slot3", Godot.Key.Key3); Key("slot4", Godot.Key.Key4); Key("slot5", Godot.Key.Key5); Key("slot6", Godot.Key.Key6);
        Key("slot7", Godot.Key.Key7); Key("slot8", Godot.Key.Key8); Key("slot9", Godot.Key.Key9); Key("slot10", Godot.Key.Key0);
        Key("menue", Godot.Key.Escape);
        Key("leistung", Godot.Key.F3);
        Key("messlauf", Godot.Key.F4);
        Key("debug_horde", Godot.Key.F6);
        Key("debug_zeit", Godot.Key.F7);
        Key("debug_blutmond", Godot.Key.F8);
        Key("debug_wetter", Godot.Key.F9);
        if (!InputMap.HasAction("angriff")) InputMap.AddAction("angriff");
        InputMap.ActionAddEvent("angriff", new InputEventMouseButton { ButtonIndex = MouseButton.Left });
    }

    private string SaveRoot => ProjectSettings.GlobalizePath("user://");

    /// <summary>Einstellbare Balancewerte (10c): user://balance/blutmond.json; beim ersten Start mit den Startwerten angelegt.</summary>
    private void LoadBalance(bool test)
    {
        if (test) return;   // Tests laufen immer mit den Startwerten
        try
        {
            string dir = Path.Combine(SaveRoot, "balance"); Directory.CreateDirectory(dir);
            string f = Path.Combine(dir, "blutmond.json");
            if (!File.Exists(f))
                File.WriteAllText(f, System.Text.Json.JsonSerializer.Serialize(new BloodMoonSettings(), new System.Text.Json.JsonSerializerOptions { IncludeFields = true, WriteIndented = true }));
            else if (BloodMoon.Load(File.ReadAllText(f)) is { } err) GD.PushWarning($"blutmond.json nicht übernommen ({err}), Startwerte gelten.");
        }
        catch (Exception e) { GD.PushWarning("Balancewerte: " + e.Message); }
    }
    /// <summary>Spieleinstellungen (R-E1): user://spieleinstellungen.json, nur geänderte Schlüssel; Tests immer mit Standard.</summary>
    private void LoadSettings(bool test)
    {
        if (test) return;
        try
        {
            string f = Path.Combine(SaveRoot, "spieleinstellungen.json");
            if (File.Exists(f) && GameRules.LoadUser(File.ReadAllText(f)) is { } err) GD.PushWarning($"spieleinstellungen.json nicht übernommen ({err}), Standard gilt.");
            GameRules.Apply(_clock, BloodMoon.S);
        }
        catch (Exception e) { GD.PushWarning("Spieleinstellungen: " + e.Message); }
    }
    private string LastWorldFile => Path.Combine(SaveRoot, "letzte_welt.txt");

    private void RefreshMenu()
    {
        _hud.BtnResume.Visible = _playing;
        _hud.BtnSave.Visible = _playing;
        _hud.BtnContinue.Disabled = !File.Exists(LastWorldFile);
        _hud.MenuInfo.Text = $"Version {Version} · Meilenstein 1 · Verlassenes Tal vor der Ruinenstadt\nLetzte Sicherung: {_lastSaveInfo}" + AenderungenMenueText();
    }

    // ------------------------------------------------------------------ Weltaufbau

    private void ContinueLast()
    {
        try
        {
            string folder = File.ReadAllText(LastWorldFile).Trim();
            var ss = new SaveSystem(SaveRoot, folder);
            var res = ss.LoadNewest();
            if (res.Data == null) { _hud.MenuInfo.Text = "Kein gültiger Stand gefunden. " + string.Join("; ", res.Defective); ShowMenu(true); SetStatus(_hud.MenuInfo.Text); return; }
            StartWorld(res.Data.Seed, res, false);
        }
        catch (Exception e) { _hud.MenuInfo.Text = "Laden fehlgeschlagen: " + e.Message; ShowMenu(true); SetStatus(_hud.MenuInfo.Text); }
    }

    private async void StartWorld(string seed, SaveSystem.LoadResult load, bool stress)
    {
        if (_busy) return;
        _busy = true;
        if (string.IsNullOrEmpty(seed)) seed = "LORD-16";
        _hud.MenuInfo.Text = $"Welt \"{seed}\" wird erzeugt …";
        ShowMenu(false); SetStatus(_hud.MenuInfo.Text);
        _quality = _hud.QualityOpt.Selected;
        var cfg = new WorldConfig { Seed = seed };
        if (load?.Data != null)
        {
            cfg.Size = load.Data.WorldSize;
            // Migration: ein älterer Stand behält seinen Generator, die Welt bleibt genau dieselbe
            if (WorldConfig.Supported.Contains(load.Data.Generator)) cfg.Generator = load.Data.Generator;
        }
        var sw = Stopwatch.StartNew();
        var w = await Task.Run(() => new WorldGen(cfg));
        GD.Print(w.Log.ToString());
        GD.Print($"Weltgenerierung {sw.ElapsedMilliseconds} ms");
        WriteLog("generator_" + SaveSystem.Sanitize(seed) + ".txt", w.Log + $"\nDauer {sw.ElapsedMilliseconds} ms\n");

        // laufenden Stand sichern, bevor eine andere Welt geladen wird
        if (_playing && _player != null && !_player.Surv.Dead)
        {
            try { _saveTask?.Wait(3000); _saves.Write(Snapshot(), false); } catch (Exception e) { GD.PushWarning("Sicherung vor Weltwechsel fehlgeschlagen: " + e.Message); }
        }
        TearDown();
        _w = w;
        _worldRoot = new Node3D { Name = "Welt" };
        AddChild(_worldRoot);
        _containers.Clear(); _looted.Clear(); _boxes.Clear(); _discovered.Clear(); _kills = 0; _xp = new PlayerXp(); _bm = new BloodMoonState();
        _maps = new(); _mapSerial = 0; _mapsChecked = false; _mapMarks.Clear(); _waypoints.Clear(); _challengesDone = new(); _hud.SetTreasure(null);
        _hand = new StationState { Kind = StationKind.Hand }; _stations = new(); _stationIt.Clear(); _known = new(); _craftedTools = 0; _bed = -1;
        DropPooledWindows();   // Rucksackfenster hält die Hand-Station der alten Welt; PrebuildWindows baut neu
        _traders = _w.Traders.Select(_ => new TraderState()).ToList();
        _vend = _w.Vending.Select(Vending.NewState).ToList();
        _iw = new InteractWorld(); _quests = new QuestLog(); _dialogOpen = false; _hud.HideDialog(); _hud.SetQuest(null); _structs.Clear(); _bunkersFound.Clear(); _bunkersPopulated.Clear();
        var swB = Stopwatch.StartNew();
        foreach (var s in _w.Settlements) { var st = BuildingFactory.Build(_w, s, _structs.Count, _containers, _iw); _structs.Add(st); _worldRoot.AddChild(st.Instantiate()); }
        foreach (var bk in _w.Bunkers) { var st = BunkerFactory.Build(_w, bk, _structs.Count, _containers, _iw); _structs.Add(st); _worldRoot.AddChild(st.Instantiate()); }
        for (int bi = 0; bi < _w.Bridges.Count; bi++) { var st = BridgeFactory.Build(_w, _w.Bridges[bi], _structs.Count, bi); _structs.Add(st); _worldRoot.AddChild(st.Instantiate()); }
        { var st = RoadPropFactory.Build(_w, _structs.Count); _structs.Add(st); _worldRoot.AddChild(st.Instantiate()); RoadPropFactory.AddSignFaces(_w, _worldRoot); }
        _build = new BaseBuilder(_w, _structs.Count) { GroundProbe = GroundedAt, Reserved = StationAt }; _structs.Add(_build.St); _worldRoot.AddChild(_build.St.Instantiate());
        _buildMode = false; _ghost = null;
        GD.Print($"Gebäude und Bunker: {_structs.Sum(x => x.Pieces.Count)} Bauteile, {_iw.All.Count} bewegliche Objekte, {_w.Bunkers.Count} Bunker, {swB.ElapsedMilliseconds} ms");

        _env = new EnvController();
        _worldRoot.AddChild(_env);
        _clock.GameMinutes = 7.5 * 60; _clock.Paused = false;
        _env.QualityShadowDistance = _quality == 0 ? 160f : _quality == 1 ? 110f : 70f;
        _env.Init(_w.SeedHash, _clock.TotalHours, Art.Terrain);
        ApplyQuality();

        _terrain = new TerrainManager();
        _worldRoot.AddChild(_terrain);
        _terrain.Init(_w, Art.Terrain, Art.PineMesh(), Art.BroadMesh());
        if (_quality == 2) { _terrain.ViewDistance = 1000; _terrain.TreeDistance = 420; }
        _grass = new GrassField();
        _worldRoot.AddChild(_grass);
        _grass.Init(_w);
        if (_quality != 0) _grass.SetRadius(_quality == 1 ? 34f : 24f);
        _env.GrassMat = _grass.Mat;
        _grass.Cleared = FireCellAt;   // kein Gras im Lagerfeuer
        if (_w.Ponds.Count > 0) _worldRoot.AddChild(WaterMesh.Build(_w));   // Gewässer (ls-gen-2.0)
        if (_w.Land != null) _worldRoot.AddChild(LandWaterMesh.Build(_w));   // Seen und Flüsse (ls-gen-2.5)
        // Schneegrenze: alte Welten 150 m, Großlandschaft (ls-gen-2.5) erst im Hochgebirge; mit Weltplan W2 übernimmt das Biom
        Wind.Init(_w, _w.SeedHash);   // gemeinsamer Wind (Weltplan W4): Rauch, Stoff, Regen, Schnee
        Art.Terrain?.SetShaderParameter("snow_line", _w.Biomes != null ? _w.Biomes.SnowLine : 150f);

        _hordes = new HordeDirector(_w, _w.SeedHash, _clock.TotalHours);
        _sim = new ZombieSim(_w, _hordes);
        foreach (var t in _w.Traders) _sim.SafeZones.Add((t.P2, Trader.SafeRadius));   // Schutzgebiete der Handelsposten
        _houseDoor = new Interactable[_w.Houses.Count];
        foreach (var it in _iw.All) if (it.Kind == IKind.Door && it.Bunker < 0 && it.Tag >= 0 && it.Tag < _houseDoor.Length) _houseDoor[it.Tag] = it;
        _sim.DoorPassable = h => _houseDoor[h] == null || _houseDoor[h].State != 0;
        _sim.OnDied += i => { MessEreignis?.Invoke("erster_zombie_tod"); _kills++; if (_sim.BloodMark[i] != 0) _bm.Killed++; GainXp(Progression.KillXp(_sim.BloodMark[i] != 0)); DropZombieBag(i); };
        _sim.IsBuildBox = box => _build != null && _build.RecOfBox(box) >= 0;
        _power = new LordSurvival.Power.PowerGame(_w, _sim, _build) { PlayerHit = PowerHitPlayer };
        _iw.HasPower = GateHasPower;   // Tore mit Strom (Master v20 Z.1889/Z.2302): Torantrieb "tuer_strom" im Netz, versorgt, nahe am Tor
        _pop = new Population(_w, _sim);
        _zr = new ZombieRenderer();
        // Zombiemodelle mit Animation (assets/zombies), sonst die eigene Gliederfigur als Ersatz
        var vat = OS.GetCmdlineUserArgs().Contains("--alte-zombies") ? null : ZombieVatSet.Load();
        if (vat != null) _zr.InitModels(_sim, vat); else _zr.Init(_sim, ZombieModel.Build(), ZombieModel.Build(true));
        _worldRoot.AddChild(_zr);

        _player = new Player { Sim = _sim };
        _worldRoot.AddChild(_player);
        _vehicles.Clear(); _riderArms = null; _vehHold = null; _starterBike = load?.Data == null;   // Fahrzeuge hingen an der alten Welt
        _player.OnPlace = PlaceVehicle;
        _player.OnSticker = ApplySticker;
        // Leichen- und Trümmerphysik (Master v19 Kap. 10f/04d): feste Pools, Größe nach Einstellung, gilt ab Laden der Welt
        {
            var gs = LordSurvival.UI.Menu.GameSettings.Current;
            int kp = Math.Clamp(gs.Koerperphysik, 0, LordSurvival.UI.Menu.GameSettings.KoerperLeichen.Length - 1);
            int nl = LordSurvival.UI.Menu.GameSettings.KoerperLeichen[kp], nt = LordSurvival.UI.Menu.GameSettings.KoerperTruemmer[kp];
            if (nl > 0 || nt > 0)
            {
                _corpsePhys = LordSurvival.Physics.CorpsePhysics.Create(_sim, nl, nt);
                _corpsePhys.Player = _player;
                _worldRoot.AddChild(_corpsePhys);
            }
        }
        // Effekte (VFX V1, docs/VFX.md): Blut, Splitter, Staub; gepoolt mit festen Budgets
        // Neue Welt nach Laden/Neustart: das Effektsystem der alten Welt ist erst am Bildende frei (QueueFree) → nicht wiederverwenden (sonst ohne Effekte)
        if (LordSurvival.Vfx.VfxSystem.I == null || !IsInstanceValid(LordSurvival.Vfx.VfxSystem.I) || !_worldRoot.IsAncestorOf(LordSurvival.Vfx.VfxSystem.I))
        {
            _worldRoot.AddChild(new LordSurvival.Vfx.VfxSystem(_sim, LordSurvival.Vfx.VfxSettings.LoadOrCreate(Path.Combine(SaveRoot, "balance"))));
            _sim.OnSpawned += zi => LordSurvival.Vfx.VfxSystem.I?.ZombieSpawned(zi);
            _sim.LostMask = zi => LordSurvival.Vfx.VfxSystem.I?.Gore?.Mask[zi] ?? 0;   // Gliedverlust → kriechen/einhändig (10f)
        }
        _player.Message = m => _hud.Message(m, _now);
        _player.WorldHalf = _w.Half;
        _player.GroundHeight = _w.Height;
        _player.WaterLevel = (x, z) => _w.WaterLevelAt(x, z);
        _player.OnSwing = HandleSwing;
        _player.OnLadderAt = _iw.OnLadder;
        _player.LadderBoxAt = _iw.LadderBoxAt;
        _player.InCavity = p => _w.BunkerAt(p) != null;
        _player.OnHit = () => { _hud.Hurt(0.35f); if (_dialogOpen) CloseDialog(); };

        string folder = load?.File != null ? Path.GetFileName(Path.GetDirectoryName(load.File)) : SaveSystem.NewWorldFolder(seed);
        _saves = new SaveSystem(SaveRoot, folder);
        File.WriteAllText(LastWorldFile, folder);

        // Startpunkt: Hof nahe der Kartenmitte (Kapitel 01c: frühe Erkundung); ab ls-gen-2.5 ein Hof im Buchenwald (Weltplan)
        var farm = _w.StartSettlement();
        _spawn = farm.Pos + new Vector2(farm.Radius * 0.5f, 6);
        Vector3 start = new(_spawn.X, _w.Height(_spawn.X, _spawn.Y) + 0.3f, _spawn.Y);
        float yaw = 0, pitch = 0;

        if (load?.Data != null)
        {
            ApplySave(load.Data);
            start = new Vector3(load.Data.PX, load.Data.PY + 0.2f, load.Data.PZ);
            yaw = load.Data.Yaw; pitch = load.Data.Pitch;
            if (load.UsedFallback) _hud.Message($"Ein neuerer Stand war beschädigt ({string.Join("; ", load.Defective)}). Geladen wurde der Stand vom {DateTime.Parse(load.Data.CreatedUtc).ToLocalTime():dd.MM. HH:mm:ss}. Fortschritt seitdem kann fehlen.", _now, 15);
            if (_player.Surv.Dead) CallDeferred(nameof(Respawn), true);   // Code-QS 8.12. P2-2: Argument fehlte → kein Wiedereinstieg
        }
        _player.AutoBelt(true);   // Waffe in den Gürtel und in die Hand (Lord-Fund 18:07)
        if (stress)
        {
            var city = _w.Settlements.FirstOrDefault(s => s.Type == SettlementType.City);
            if (city != null)
            {
                var dir = (-city.Pos).Normalized();
                if (dir.LengthSquared() < 0.1f) dir = new Vector2(0, 1);
                var edge = city.Pos + dir * (city.CoreRadius + 110f);
                start = new Vector3(edge.X, _w.Height(edge.X, edge.Y) + 0.3f, edge.Y);
                yaw = MathF.Atan2(dir.X, dir.Y);
            }
        }
        _terrain.LoadBlocking(start, 200f);
        _player.GlobalPosition = start; if (_player.IsInsideTree()) _player.ResetPhysicsInterpolation();
        _player.SetLook(yaw, pitch);
        _pop.Update(start, _clock.TotalHours, _rnd);
        if (stress) SetupStressTest();
        else if (_messSzene != null) MessstreckeSetup();
        else if (_testweltStartOffen && load == null) { _testweltStartOffen = false; TestweltSetup(); }

        _realPlay = load?.Data?.RealPlaySeconds ?? 0;
        _sinceSave = 0;
        PrebuildWindows();
        await PreloadAround(_player.GlobalPosition);
        _playing = true; _busy = false;
        // LP-17: nach dem Ladebild keine Physik-Nachholschritte aus einem langen ersten Bild (3 s lang höchstens 1 Schritt je Bild)
        int restoreSteps = PhysicsStepsToRestore(Engine.MaxPhysicsStepsPerFrame);   // Code-QS P2: Doppelstart macht 1 nicht dauerhaft
        Engine.MaxPhysicsStepsPerFrame = 1;
        GetTree().CreateTimer(3.0).Timeout += () => Engine.MaxPhysicsStepsPerFrame = restoreSteps;
        SetStatus(null);
        PrepareMap();
        _hud.Show(true);
        SetPaused(false);
        _hud.Message($"{farm.Name}. {_clock.Format()}. Seed \"{seed}\".", _now, 8);
        if (!stress && load == null) _hud.Message("In den Häusern stehen Kisten mit Vorräten (E). Horden kündigen sich über Geräusche an.", _now, 10);
    }

    /// <summary>Ladebild-Dauer LP-17 (Rauchtest/Messlauf-Info): Geländevorladen und Speicherbereinigung in ms, Abschnitte.</summary>
    public static double PreloadMs, PreloadGcMs, PreloadVfxMs; public static int PreloadChunks;
    private static int _physStepsOrig = -1;
    /// <summary>LP-17 / Code-QS P2: Wert, auf den die Physik-Kappe nach 3 s zurückgeht. Der Ausgangswert wird nur beim ersten Start gemerkt,
    /// ein zweiter Start während der Kappe (aktueller Wert 1) übernimmt ihn also nicht.</summary>
    public static int PhysicsStepsToRestore(int current) { if (_physStepsOrig < 1) _physStepsOrig = current; return _physStepsOrig; }

    /// <summary>
    /// LP-17 (Leistungsprüfer 9.12., Regel R: 7–9 s nach Spielstart Ruckler aus Upload, Gen1 und Physik-Nachholern):
    /// Gelände in Sichtweite und Gras im Ladebild fertig aufbauen und hochladen (höchstens 20 s), danach eine volle
    /// Speicherbereinigung, solange noch das Ladebild steht.
    /// </summary>
    private async Task PreloadAround(Vector3 p)
    {
        SetStatus("Gelände wird geladen …");
        var sw = Stopwatch.StartNew();
        int maxUp = _terrain.MaxUploadsPerFrame; ulong budget = _terrain.UploadBudgetUs;
        _terrain.MaxUploadsPerFrame = 16; _terrain.UploadBudgetUs = 12000;
        int calm = 0;
        while (sw.ElapsedMilliseconds < 20000)
        {
            bool done = _terrain.PreloadStep(p);
            calm = done ? calm + 1 : 0;
            if (calm >= 3) break;   // drei Abtastungen in Folge ohne fehlende Abschnitte
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        _terrain.MaxUploadsPerFrame = maxUp; _terrain.UploadBudgetUs = budget;
        _grass?.UpdateAround(p, true);
        // LP-17-Rest (Leistungsprüfer 10.12.): Treffer-, Blut- und Todeseffekte einmal vor der Kamera, Bluttexturen fest im Abziehbild-Atlas
        var swv = Stopwatch.StartNew();
        var cam = GetViewport().GetCamera3D();
        var fwd = cam != null ? -cam.GlobalBasis.Z : Vector3.Forward;
        var at = (cam?.GlobalPosition ?? p) + fwd * 3f;
        LordSurvival.Vfx.VfxSystem.I?.WarmUp(at, fwd);
        var baumProbe = LordSurvival.World.TreeModels.PipelineProbe(at);   // Stufe 5: Birken-/Impostor-Pipelines im Ladebild
        AddChild(baumProbe);
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);   // Pipelines und Atlas im Ladebild anlegen
        LordSurvival.Vfx.VfxSystem.I?.WarmClear();   // Probewolken weg, bevor gespielt wird
        baumProbe.QueueFree();
        PreloadVfxMs = swv.Elapsed.TotalMilliseconds;
        PreloadMs = sw.Elapsed.TotalMilliseconds; PreloadChunks = _terrain.LoadedChunks;
        var sg = Stopwatch.StartNew();
        GC.Collect(2, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        PreloadGcMs = sg.Elapsed.TotalMilliseconds;
        GD.Print($"Ladebild: Gelände vorgeladen in {PreloadMs:0} ms ({PreloadChunks} Abschnitte, Warteschlange {_terrain.PendingJobs}), Effekte vorgewärmt in {PreloadVfxMs:0} ms (Bäume {LordSurvival.World.TreeModels.VorwaermMs:0} ms, {LordSurvival.Vfx.VfxSystem.I?.AtlasAnchored ?? 0} Bluttexturen im Atlas), Speicherbereinigung {PreloadGcMs:0} ms");
    }

    private void SetupStressTest()
    {
        var city = _w.Settlements.First(s => s.Type == SettlementType.City);
        // Pflichttest 10c: 250 Ortszombies im Zentrum + einwandernde Horde mit 350 Mitgliedern
        int have = _sim.CountWithin(city.Pos, city.CoreRadius);
        var r = new Rng(_w.SeedHash ^ 0x600);
        for (int k = have; k < 250; k++)
        {
            for (int t = 0; t < 10; t++)
            {
                float a = r.Range(0, MathF.Tau), d = r.Range(0, city.CoreRadius);
                float x = city.Pos.X + MathF.Cos(a) * d, z = city.Pos.Y + MathF.Sin(a) * d;
                if (_w.Obstacles.Inside(x, z, 0.5f)) continue;
                _sim.Spawn(x, z, _rnd);
                break;
            }
        }
        _hordes.Spawn(3, 350, _clock.TotalHours, new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z), _sim, _rnd, city.Pos);
        _hud.Message($"Pflichttest: {_sim.CountWithin(city.Pos, city.CoreRadius + 400)} Zombies im Stadtbereich, Horde mit 350 unterwegs. Messlauf startet in 5 s.", _now, 10);
        WaitStreamingThenMeasure("pflichttest_600", 0);
    }

    /// <summary>Messung erst starten, wenn das Gelände fertig geladen ist (Kaltstart getrennt erfassen, Kapitel 10d), höchstens 45 s warten.</summary>
    private void WaitStreamingThenMeasure(string name, int waited)
    {
        GetTree().CreateTimer(1).Timeout += () =>
        {
            if (!_playing) { if (_busy) WaitStreamingThenMeasure(name, waited); return; }   // LP-17: Ladebild läuft noch (Vorladen) → weiter warten
            bool ready = _terrain.PendingJobs == 0 && waited >= 5;
            if (ready || waited >= 45)
            {
                WriteLog("messlaeufe.txt", $"Kaltstart bis Messbeginn: {waited} s (Gelände-Warteschlange {_terrain.PendingJobs}, Chunks {_terrain.LoadedChunks})\n", true);
                StartMeasure(name, _autoQuit ? _autoSeconds : 60);
            }
            else WaitStreamingThenMeasure(name, waited + 1);
        };
    }

    private void ApplyQuality()
    {
        var vp = GetViewport();
        switch (_quality)
        {
            case 0: vp.Scaling3DScale = 1f; vp.Msaa3D = Viewport.Msaa.Disabled; vp.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa; _env.Env.SsaoEnabled = true; _env.Env.VolumetricFogEnabled = true; break;
            case 1: vp.Scaling3DScale = 0.85f; _env.Env.SsaoEnabled = true; _env.Env.VolumetricFogEnabled = true; break;
            default: vp.Scaling3DScale = 0.7f; _env.Env.SsaoEnabled = false; _env.Env.VolumetricFogEnabled = false; break;
        }
        RenderingServer.DirectionalShadowAtlasSetSize(_quality == 0 ? 4096 : 2048, true);
    }

    private void TearDown()
    {
        _playing = false;
        _worldRoot?.QueueFree();
        _worldRoot = null; _backpacks.Clear();
    }

    // ------------------------------------------------------------------ Spielschleife

    /// <summary>
    /// Tab-Fehler 17.12. (Wurzel): Die vorgebauten, nur ausgeblendeten Fenster (Formenmenü, Rucksack, Kiste) halten den GUI-Fokus
    /// auch im Spiel ohne Fenster. Godot gibt Tab dann an den Fokuswechsel (und Leertaste/Enter an das fokussierte Feld), bevor
    /// _UnhandledInput es sieht. Läuft vor der GUI: ohne offenes Fenster, Pause und Todesbild gibt der Hauptknoten den Fokus ab.
    /// </summary>
    public override void _Input(InputEvent e)
    {
        if (_playing && !_dialogOpen && !_paused && !DeathOpen && e is InputEventKey { Pressed: true, Echo: false })
            UI.Kit.UiFocus.Release(GetViewport());
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey k && k.Pressed && !k.Echo && k.Keycode == Godot.Key.Enter && k.AltPressed)
        {
            bool full = DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
            DisplayServer.WindowSetMode(full ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (!_playing) return;
        if (e is InputEventMouseMotion) return;   // LP-5: Mausbewegung löst keine Aktion aus, spart die Prüfkette je Bewegungsereignis
        if (DeathOpen) return;
        if (e.IsActionPressed(LordSurvival.Core.SN.S("menue")) && _dialogOpen) { CloseDialog(); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed(LordSurvival.Core.SN.S("menue"))) { SetPaused(!_paused); GetViewport().SetInputAsHandled(); return; }
        if (_paused) return;
        if (_dialogOpen)
        {
            if (e.IsActionPressed(LordSurvival.Core.SN.S("interagieren")) || e.IsActionPressed(LordSurvival.Core.SN.S("menue")) || e.IsActionPressed(LordSurvival.Core.SN.S("rucksack")) || (e.IsActionPressed(LordSurvival.Core.SN.S("karte")) && _window is UI.Map.MapWindow)) { CloseDialog(); GetViewport().SetInputAsHandled(); }
            return;
        }
        if (e is InputEventMouseButton mb && mb.Pressed && Input.MouseMode != Input.MouseModeEnum.Captured) Input.MouseMode = Input.MouseModeEnum.Captured;
        if (e.IsActionPressed(LordSurvival.Core.SN.S("lampe"))) _player.ToggleLamp();
        if (e.IsActionPressed(LordSurvival.Core.SN.S("bauen")) && !_dialogOpen) { SetBuildMode(!_buildMode); GetViewport().SetInputAsHandled(); return; }
        if (_buildMode && !_dialogOpen)
        {
            if (e.IsActionPressed(LordSurvival.Core.SN.S("angriff"))) { PlaceBuild(); GetViewport().SetInputAsHandled(); return; }
            if (e.IsActionPressed(LordSurvival.Core.SN.S("bau_formen"))) { OpenShapeMenu(); GetViewport().SetInputAsHandled(); return; }
            if (e.IsActionPressed(LordSurvival.Core.SN.S("bau_form"))) { _bDoor = null; _bShape = (BShape)(((int)_bShape + 1) % Blocks.Count); return; }
            if (e.IsActionPressed(LordSurvival.Core.SN.S("bau_kippen"))) { _bRot = Blocks.NextUp(_bRot); return; }
            if (e.IsActionPressed(LordSurvival.Core.SN.S("bau_spiegeln"))) { _bRot = Blocks.ToggleMirror(_bRot); return; }
            if (e.IsActionPressed(LordSurvival.Core.SN.S("bau_material"))) { _bMat = BaseBuilder.PlayerMats[(System.Array.IndexOf(BaseBuilder.PlayerMats, _bMat) + 1) % BaseBuilder.PlayerMats.Length]; return; }
            if (e.IsActionPressed(LordSurvival.Core.SN.S("bau_drehen"))) { _bRot = Blocks.NextYaw(_bRot); return; }
            if (e.IsActionPressed(LordSurvival.Core.SN.S("bau_rueckbau"))) { BuildAction(true); return; }
            if (e.IsActionPressed(LordSurvival.Core.SN.S("bau_reparieren"))) { BuildAction(false); return; }
            if (e.IsActionPressed(LordSurvival.Core.SN.S("bau_aufwerten"))) { UpgradeBuild(); return; }
        }
        if (e.IsActionPressed(LordSurvival.Core.SN.S("rucksack")) && !_dialogOpen) { OpenCraftWindow(-1); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed(LordSurvival.Core.SN.S("ausruestung")) && !_dialogOpen) { OpenCharacterWindow(); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed(LordSurvival.Core.SN.S("karte")) && !_dialogOpen) { OpenMap(); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed(LordSurvival.Core.SN.S("tagebuch")) && !_dialogOpen) { OpenJournalWindow(); GetViewport().SetInputAsHandled(); return; }
        for (int sl = 1; sl <= Player.QuickSlots; sl++) if (e.IsActionPressed(LordSurvival.Core.SN.Slot[sl])) { string qs = _player.SelectSlot(sl); _hud.Message($"Gürtel {sl % 10}: {(qs == null ? "leer" : Inventory.Defs[qs].Name + " · rechte Maustaste benutzt")}", _now, 1.2f); }   // QS-A34: Tasten wählen nur
        // Mausrad wählt den aktiven Gürtelplatz, rechte Maustaste benutzt ihn (QS-V5, 12a)
        if (!_buildMode && e is InputEventMouseButton wb && wb.Pressed && wb.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            int dir = wb.ButtonIndex == MouseButton.WheelDown ? 1 : -1;
            _player.ActiveSlot = (_player.ActiveSlot + dir + Player.QuickSlots) % Player.QuickSlots;
            string q = _player.Quick[_player.ActiveSlot];
            _hud.Message($"Gürtel {(_player.ActiveSlot + 1) % 10}: {(q == null ? "leer" : Inventory.Defs[q].Name + $" ({_player.Inv.Count(q)})")}", _now, 1.2f);
            GetViewport().SetInputAsHandled(); return;
        }
        if (e.IsActionPressed(LordSurvival.Core.SN.S("guertel_benutzen"))) { _player.Consume(_player.ActiveSlot + 1); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed(LordSurvival.Core.SN.S("leistung"))) _hud.PerfVisible = !_hud.PerfVisible;
        if (e.IsActionPressed(LordSurvival.Core.SN.S("messlauf"))) { if (Input.IsKeyPressed(Godot.Key.Shift)) StartMeasure("teststrecke_10min", 600); else StartMeasure("messlauf"); }
        if (e.IsActionPressed(LordSurvival.Core.SN.S("interagieren")) && ToggleOwnDoor()) { GetViewport().SetInputAsHandled(); return; }   // M2-27h
        if (e.IsActionPressed(LordSurvival.Core.SN.S("interagieren"))) BeginSearch();
        if (e.IsActionPressed(LordSurvival.Core.SN.S("debug_horde")))
        {
            HordeDirector.SampleEvent(new Rng((ulong)_rnd.NextInt64()), out int cls, out int size, out _);
            var h = _hordes.Spawn(cls, size, _clock.TotalHours, new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z), _sim, _rnd);
            _hud.Message($"Debug: Horde {h.Id} mit {h.Size} Mitgliedern gestartet (Klasse {cls + 1}).", _now);
        }
        if (e.IsActionPressed(LordSurvival.Core.SN.S("debug_zeit"))) { _clock.Skip(60); _hud.Message("Debug: +1 Spielstunde.", _now, 3); }
        if (e.IsActionPressed(LordSurvival.Core.SN.S("debug_blutmond")) && _bm.ActiveDay < 0)
        {
            // Messszene „Blutmond“ (10d): zur nächsten Blutmondnacht springen
            if (_bm.NextDay < 0) BloodMoon.Tick(_bm, _w.SeedHash, _clock.GameMinutes, 0, 0, _kills, _quests.Done.Count, out _);
            double t = BloodMoon.NightOf(_bm.NextDay).start + 1;
            if (t > _clock.GameMinutes) _clock.Skip(t - _clock.GameMinutes);
            _hud.Message("Debug: Sprung zur Blutmondnacht.", _now, 3);
        }
        if (e.IsActionPressed(LordSurvival.Core.SN.S("debug_wetter")))
        {
            // Messszene „Regen mit Nebel“ (10d): Regen mit dichtem Nebel für eine Spielstunde halten
            _env.Weather = WeatherKind.Regen; _env.Target = WeatherKind.Regen; _env.NextChangeHours = _clock.TotalHours + 1;
            (_env.Cloud, _env.RainAmt, _env.FogAmt) = EnvController.Params(WeatherKind.Regen);
            _env.FogAmt = MathF.Max(_env.FogAmt, EnvController.Params(WeatherKind.Nebel).Item3); _env.Rain.Emitting = true;
            _hud.Message("Debug: Regen mit Nebel.", _now, 3);
        }
    }

    private void SetPaused(bool p)
    {
        _paused = p;
        _clock.Paused = p;
        _player.Frozen = p;
        ShowMenu(p || !_playing);
        Input.MouseMode = p ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        RefreshMenu();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) Quit();
    }

    private void Quit()
    {
        if (_playing && !_player.Surv.Dead)
        {
            // abschließender Stand beim regulären Beenden, Abschluss bestätigen (Kapitel 13b)
            try { _saveTask?.Wait(5000); var f = _saves.Write(Snapshot(), false); GD.Print("Abschlussstand geschrieben und geprüft: " + f); }
            catch (Exception e) { GD.PushError("Abschlussstand fehlgeschlagen: " + e.Message); }
        }
        GetTree().Quit();
    }

    public override void _PhysicsProcess(double delta) { _physSteps++; long sysT0 = LordSurvival.Core.SysTime.Start(); PhysicsProcessGemessen(delta); LordSurvival.Core.SysTime.PhysikSkript(sysT0); }

    private void PhysicsProcessGemessen(double delta)
    {
        if (!_playing || _paused) return;
        float dt = (float)delta;
        LordSurvival.Core.AllocProbe.Begin();
        Wind.Tick(dt, _env.Weather);
        var p = _player.GlobalPosition;
        _simWatch.Restart();
        var inBunker = _w.BunkerAt(p);
        int house = inBunker != null ? -1 : _w.HouseAt(p.X, p.Y, p.Z);
        _sim.Update(dt, new ZombieSim.PlayerSense
        {
            Pos = p, NoiseRadius = _player.NoiseRadius, SightRadius = _player.SightRadius(_env.Daylight), Valid = !_player.Surv.Dead && !MessVergleich,
            Sheltered = inBunker != null || (house < 0 && _w.Obstacles.Inside(p.X, p.Z, -0.2f)),
            Bunker = inBunker?.Id ?? -1, House = house,
        }, _rnd);
        _simWatch.Stop();
        if (SysTime.On) SysTime.KiMs += _simWatch.Elapsed.TotalMilliseconds;
        _simMs = _simMs * 0.95 + _simWatch.Elapsed.TotalMilliseconds * 0.05;
        _simMsMax = Math.Max(_simMsMax * 0.999, _simWatch.Elapsed.TotalMilliseconds);
        LordSurvival.Core.AllocProbe.Mark(1, "Zombie-Simulation (Physiktakt)");

        foreach (var dh in _sim.DoorHits)
        {
            var door = _houseDoor[dh.House];
            if (door == null || door.State != 0) continue;
            float dd = door.BasePos.DistanceTo(p);
            if (_iw.Damage(door, dh.Damage * GameRules.BlockDmgZombie, out float fr))
            {
                if (dd < 60f) _hud.Message("Krachend gibt eine Tür nach. Sie kommen rein!", _now, 4);
            }
            else if (dd < 40f && _now > _doorMsg) { _doorMsg = _now + 6; _hud.Message($"Etwas hämmert gegen die Tür ({fr * 100:0} %).", _now, 3); }
        }
        // Zombies schlagen auf eigene Bauten ein (Kapitel 04/10)
        foreach (var (box, zi, dmg) in _sim.BuildHits)
        {
            int rec = _build.RecOfBox(box);
            if (rec < 0) continue;
            var res = _build.St.Damage(_build.PieceOfRec(rec), dmg * (_sim.BloodMark[zi] != 0 ? GameRules.BlockDmgBlood : GameRules.BlockDmgZombie));   // 7DtD BlockDamageAI / AIBM
            var zp = new Vector3(_sim.X[zi], _sim.Y[zi] + 1.2f, _sim.Z[zi]);
            if (zp.DistanceTo(p) < 30f) { var bp = _build.St.Pieces[_build.PieceOfRec(rec)].C; var bd = (bp - zp).Normalized(); LordSurvival.Vfx.VfxSystem.I?.Impact(zp + bd * 0.5f, -bd, bd, LordSurvival.Vfx.VfxCatalog.FromMat(_build.St.Pieces[_build.PieceOfRec(rec)].Mat), 0.5f); }
            if (_now > _bloodMsg && new Vector2(_sim.X[zi] - p.X, _sim.Z[zi] - p.Z).Length() < 50f)
            { _bloodMsg = _now + 8; _hud.Message(res.Destroyed ? "Ein Bauteil bricht unter den Schlägen!" : "Sie schlagen auf deine Bauten ein.", _now, 3); }
        }
        _power.Tick(dt, p, !_player.Surv.Dead, _env.Daylight, _env.Cloud, Wind.Storm, (float)_clock.HourOfDay);
        _tBlood -= dt;
        if (_tBlood <= 0) { _tBlood = 0.5f; UpdateBloodMoon(p); }
        foreach (var a in _sim.Attacks)
        {
            if (_player.Surv.Dead) break;
            _player.Surv.Damage(a.Damage);
            _hud.Hurt(0.25f);
            if (_dialogOpen) CloseDialog();
            if (_rnd.NextDouble() < 0.25) { _player.Surv.Add(EffectType.Bleeding, -1, "Zombiebiss"); _hud.Message("Blutung! Verband anlegen.", _now, 4); }
            if (_rnd.NextDouble() < 0.15) { bool fresh = !_player.Surv.Has(EffectType.Infection); _player.Surv.Infect("Zombiebiss"); if (fresh) _hud.Message("Die Wunde entzündet sich: Infektion. Antibiotika helfen.", _now, 5); }
        }
        _player.Surv.Tick(dt, _player.Sprinting, dt * _clock.GameMinutesPerRealSecond);
        if (_player.Surv.Dead) Die();
        LordSurvival.Core.AllocProbe.Mark(2, "Treffer, Türen, Blutmond, Überleben (Physiktakt)");
    }

    public override void _Process(double delta) { long sysT0 = LordSurvival.Core.SysTime.Start(); ProcessGemessen(delta); LordSurvival.Core.SysTime.Logik(sysT0); }

    private void ProcessGemessen(double delta)
    {
        _now += delta;
        if (!_playing || _paused) return;
        float dt = (float)delta;
        LordSurvival.Core.AllocProbe.Begin();
        LordSurvival.Core.AllocProbe.Frame();
        _frames.Add(delta * 1000.0);
        _seats.Update(_player);   // Aufstehen bei Bewegung (M2-28)
        VehicleFrame(dt);   // Fahrrad: E halten, Arme am Lenker (Master v19 Kap. 11)
        int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
        if (_measuring || _wacheAn) { long rfT0 = Stopwatch.GetTimestamp(); _frameFlags = RucklerFlags(g0, g1, g2, delta * 1000.0); WacheRfTicks += Stopwatch.GetTimestamp() - rfT0; }   // auch für automatische Fehlerberichte (Ruckler-Merkmale), Kosten gemessen (Ober-QS P1-2)
        if (_measuring && !_messAnlauf && delta * 1000.0 > FrameStats.BudgetMs)
        {
            // Ursache des langsamen Bildes zuordnen (Zustand des vorherigen Bildes)
            // ohne neue Objekte, damit die Messung selbst keinen Müll für die Speicherbereinigung erzeugt
            bool any = false;
            if (g2 != _gc2) { CountCause("GC Gen2"); any = true; } else if (g1 != _gc1) { CountCause("GC Gen1"); any = true; } else if (g0 != _gc0) { CountCause("GC Gen0"); any = true; }
            if (_prevUploads > 0) { CountCause("Gelände-Upload"); any = true; }
            if (_prevSpawned > 0) { CountCause("Bevölkerung"); any = true; }
            if (_prevSlow) { CountCause("Sekunden-Takt"); any = true; }
            if (_saving) { CountCause("Speichern"); any = true; }
            if ((_frameFlags & RF_Shader) != 0) { CountCause("Shader-Kompilieren"); any = true; }
            if ((_frameFlags & RF_Physik) != 0) { CountCause("Physik-Nachholschritte (≥3)"); any = true; }
            if ((_frameFlags & RF_Knoten) != 0) { CountCause("Knoten angelegt/entfernt (≥200)"); any = true; }
            if ((_frameFlags & RF_Horde) != 0) { CountCause("Horden-Spawn"); any = true; }
            if ((_frameFlags & RF_Wartet) != 0) { CountCause("Hauptfaden wartet/verdrängt (CPU < 50 % der Bildzeit)"); any = true; }
            if (!any) CountCause((_frameFlags & RF_Gpu) != 0 ? "GPU (Rendern)" : "ohne Zuordnung (Render-CPU?)");
        }
        _gc0 = g0; _gc1 = g1; _gc2 = g2;
        _prevUploads = _terrain?.LastUploads ?? 0; _prevSpawned = 0; _prevSlow = false; _prevBlood = 0; _physSteps = 0;
        if (_measuring)
        {
            // LP-13: Das erste Bild nach Messbeginn (25–26 ms, Szenenwechsel/Physik-Anlauf) zählt nicht in R
            if (_messAnlauf) { _messAnlauf = false; _wandPrev = 0; _allocPrev = GC.GetTotalAllocatedBytes(false); SysTime.Reset(); goto MessRest; }
            _measure.Add(delta * 1000.0);
            _measureFlags.Add(_frameFlags);
            _measureHauptCpu.Add(_hauptCpu);
            _measureWand.Add(_wandMs);
            if (_nachtlaufAn) NachtlaufEreignisBild();   // L11: was der Bot in diesem Bild tat (Spalte ereignis)
            if (_messSzene != null) MessTick(_autoSeconds - _measureLeft);
            _measureExtra.Add((_zr.VisibleCount, _sim.CountNear, _sim.CountChasing, (int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame), _prevUploads, _terrain.PendingJobs, g0 - _gcAtStart));
            var vp = GetViewport().GetViewportRid();
            long alloc = GC.GetTotalAllocatedBytes(false);
            _sysBudget.Add(SysTime.KiMs, SysTime.PhysikSkriptMs, SysTime.KlangMs, SysTime.VfxMs, SysTime.LogikMs,
                RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp), RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp),
                Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0, (alloc - _allocPrev) / 1024.0);
            _allocPrev = alloc;
            SysTime.Reset();
            MessRest:
            _measureLeft -= delta;
            if (_measureLeft <= 0) FinishMeasure();
        }
        _realPlay += delta; _sinceSave += delta;
        _clock.Advance(delta);
        if (!_clock.Paused) TickCrafting((float)(delta * _clock.GameMinutesPerRealSecond));
        LordSurvival.Core.AllocProbe.Mark(3, "Messung, Uhr, Herstellung");

        var p = _player.GlobalPosition;
        var cam = _player.Cam;
        _tIndoor -= dt;
        if (_tIndoor <= 0) { _tIndoor = 0.1f; _indoors = Indoors(cam.GlobalPosition); }
        bool indoors = _indoors;
        LordSurvival.Core.AllocProbe.Mark(4, "Innen-Prüfung (Strahl)");
        _env.Tick(dt, _clock, cam.GlobalPosition, indoors);
        _iw.Tick(dt);   // Handkurbeln (Tore ohne Strom)
        LordSurvival.Core.AllocProbe.Mark(5, "Umgebung (EnvController.Tick)");
        _terrain.UpdateAround(p, _player.Velocity);
        LordSurvival.Core.AllocProbe.Mark(6, "Gelände (UpdateAround)");
        _grass.UpdateAround(p);
        LordSurvival.Core.AllocProbe.Mark(7, "Gras (UpdateAround)");
        _zr.Refresh(cam);
        LordSurvival.Core.AllocProbe.Mark(8, "Zombie-Darstellung (Refresh)");

        _tSlow -= dt;
        if (_tSlow <= 0)
        {
            _tSlow = 1f;
            _prevSlow = true;
            // 10g: in der Blutmondnacht keine neuen Ortszombies und keine Wanderhorden, nur Hordenzombies
            bool bmNight = _bm.ActiveDay >= 0;
            _prevSpawned = bmNight ? 0 : _pop.Update(p, _clock.TotalHours, _rnd);
            UpdateRoadWear();
            PopulateBunkers(p);
            UpdateQuest(p);
            ReadMaps(p);
            UpdateTreasure(p);
            CheckChallenges();
            var bkHere = _w.BunkerAt(p);
            if (bkHere != null && _bunkersFound.Add(bkHere.Id))
                _hud.Message(bkHere.Tier == 0 ? "Keller" : $"Bunker entdeckt: Stufe {bkHere.Tier} · {bkHere.TierName} ({bkHere.Rooms.Count(r => !r.Corridor)} Räume)", _now, bkHere.Tier == 0 ? 3 : 7);
            var h = bmNight ? null : _hordes.Update(_clock.TotalHours, p, _sim, _rnd);
            if (h != null) GD.Print($"Horde {h.Id}: {h.Size} Mitglieder, Route {h.Length:0} m");
            WaterMesh.Mat?.SetShaderParameter(LordSurvival.Core.SN.S("rain"), _env.RainAmt);
            var wmsg = _env.UpdateWeather(_clock.TotalHours);
            if (wmsg != null) _hud.Message(wmsg, _now, 7);
            UpdatePlace(p);
        }
        LordSurvival.Core.AllocProbe.Mark(9, "Sekundentakt (Bevölkerung, Aufträge, Horden, Wetter)");
        _tAnnounce -= dt;
        if (_tAnnounce <= 0)
        {
            _tAnnounce = 2f;
            var msg = _hordes.CheckAnnounce(p, _sim);
            if (msg != null) _hud.Message(msg, _now, 9);
        }

        LordSurvival.Core.AllocProbe.Mark(10, "Hordenansage");
        foreach (var st in _structs) if (st.Poll()) break;   // höchstens ein Netz-Upload je Bild
        LordSurvival.Core.AllocProbe.Mark(11, "Gebäudenetze (Poll)");
        _tLook -= dt;
        if (_tLook <= 0 || _searchId >= 0) { _tLook = 0.1f; _prompt = UpdateSearch(_searchId >= 0 ? dt : 0.1f); }
        string prompt = _prompt;
        if (_buildMode) { UpdateBuildTarget(); prompt = BuildPrompt(); }
        LordSurvival.Core.AllocProbe.Mark(12, "Suche/Blickziel, Baumodus");
        { int fell = _build.Settle(); if (fell > 0) { _player.Noise(40f, 1.5f); _hud.Message(_build.LastOverload >= 0 ? $"Überlastet! {fell} Bauteile brechen ein." : $"Ohne Halt stürzen {fell} Bauteile ein!", _now, 4); _build.LastOverload = -1; } }
        LordSurvival.Core.AllocProbe.Mark(13, "Bauten (Settle)");
        _tHud -= dt;
        if (_tHud <= 0)
        {
            _tHud = 0.1f;
            float yaw = -_player.Yaw;
            float deg = (yaw * 180f / MathF.PI % 360 + 360) % 360;
            string compass = $"{Compass.Abbr(yaw)}  {deg:000}°";
            string weather = EnvController.WeatherName(_env.Weather) + (_env.Wetness > 0.3f ? ", nasser Boden" : "");
            string bmTxt = _bm.ActiveDay >= 0 ? $" · BLUTMOND Welle {_bm.Wave}, {_bm.Killed}/{_bm.Budget}" : BloodMoon.Phase(_bm, _clock.GameMinutes) == BloodMoonPhase.Warning ? " · Blutmond heute Nacht" : "";
            _hud.View?.SetMarkers(CompassMarks());
            _hud.View?.SetActiveSlot(_player.ActiveSlot);
            _player.AutoBelt();
            _hud.UpdateHud(_now, 0.1f, _player, $"{_clock.Format()} · {weather}{bmTxt}", _place, compass, _env.WarningText, prompt, _searchId >= 0 ? _searchT / SearchTime : 0);
        }
        LordSurvival.Core.AllocProbe.Mark(14, "HUD-Text, Kompass, Gürtel (alle 0,1 s)");
        _tPerf -= dt;
        if (_tPerf <= 0) { _tPerf = 0.25f; UpdatePerf(); }
        LordSurvival.Core.AllocProbe.Mark(15, "Leistungsanzeige (alle 0,25 s)");

        if (_sinceSave >= 300) SaveNow(false);
    }

    private PhysicsRayQueryParameters3D _rq;
    private Godot.Collections.Array<Rid> _rqEx;
    private Godot.Collections.Array<Rid> RayExclude { get { if (_rq == null) Ray(Vector3.Zero, Vector3.Zero); return _rqEx; } }

    /// <summary>Strahl ohne den Spieler; eine wiederverwendete Abfrage statt PhysicsRayQueryParameters3D.Create je Strahl (LP-5).</summary>
    private Godot.Collections.Dictionary Ray(Vector3 from, Vector3 to)
    {
        if (_rq == null) { _rq = new PhysicsRayQueryParameters3D(); _rqEx = new Godot.Collections.Array<Rid> { _player.GetRid() }; _rq.Exclude = _rqEx; }
        _rq.From = from; _rq.To = to;
        return GetWorld3D().DirectSpaceState.IntersectRay(_rq);
    }

    private bool Indoors(Vector3 cam)
    {
        return Ray(cam, cam + Vector3.Up * 12f).Count > 0;
    }

    private void UpdatePlace(Vector3 p)
    {
        var s = _w.SettlementAt(p.X, p.Z, 40);
        var zone = _w.ZoneAt(p.X, p.Z);
        string zn = zone switch
        {
            ZoneType.CityCore => "Innenstadt", ZoneType.CityResidential => "Wohnviertel", ZoneType.Town => "Kleinstadt",
            ZoneType.Village => "Dorf", _ => "Wildnis",
        };
        float h = p.Y;
        _place = (s != null ? s.Name + " · " : "") + $"{zn} · Höhe {h:0} m";
        if (s != null && _discovered.Add(s.Id)) _hud.Message("Entdeckt: " + s.Name, _now, 5);
    }

    // ------------------------------------------------------------------ Beute

    private Node _lookBackpack;

    private int LookContainer(out Vector3 at)
    {
        at = default;
        var cam = _player.Cam;
        var from = cam.GlobalPosition;
        var r = Ray(from, from - cam.GlobalTransform.Basis.Z * 2.6f);
        if (r.Count == 0) return -1;
        var col = r["collider"].AsGodotObject() as Node;
        at = (Vector3)r["position"];
        if (col == null) return -1;
        if (col.HasMeta("backpack")) { _lookBackpack = col; return -2; }
        if (col.HasMeta("interact")) { _lookInteract = _iw.All[col.GetMeta("interact").AsInt32()]; return -3; }
        return col.HasMeta("container") ? col.GetMeta("container").AsInt32() : -1;
    }

    private void BeginSearch()
    {
        if (VehicleBegin()) return;   // Fahrrad auf-/absteigen, aufheben (Master v19 Kap. 11, Vehicles/Main.Fahrzeuge.cs)
        int id = LookContainer(out var lookAt);
        if (_seats.Use(_player, _w, id, lookAt)) return;   // Hinsetzen/Aufstehen (M2-28)
        if (id == -2) { TakeBackpack(_lookBackpack); return; }
        if (id == -3) { Interact(_lookInteract); return; }
        if (id < 0) { if (WaterInReach()) FillBottle(); return; }
        if (_looted.Contains(id)) { OpenContainerWindow(id); return; }
        StartSearch(id);
    }

    /// <summary>Durchsuchen starten (wie 7 Days): Fenster sofort offen, Balken läuft, Inhalt erscheint am Ende.</summary>
    private void StartSearch(int id)
    {
        _searchId = id; _searchT = 0;
        OpenContainerWindow(id, -1, true);
    }

    private string UpdateSearch(float dt)
    {
        int look = LookContainer(out _);
        // Kistenfenster schließt sich bei Entfernung (wie 7 Days)
        if (_dialogOpen && _window == _boxWin && _boxWin != null && _player.Cam.GlobalPosition.DistanceTo(_boxPos) > BoxReach)
        { _searchId = -1; CloseDialog(); return "Zu weit weg"; }
        if (_searchId >= 0)
        {
            // Kamerabewegung bricht nicht ab; nur Fenster schließen (E, Tab, Esc) oder weggehen
            if (!_dialogOpen || _window != _boxWin) { _searchId = -1; return "Durchsuchen abgebrochen"; }
            _searchT += dt;
            if (_searchT >= SearchTime)
            {
                int sid = _searchId;
                _searchId = -1;
                _looted.Add(sid);
                _boxWin.SetSearch(1f);
                _player.Noise(5f, 0.5f);
                return null;
            }
            _boxWin.SetSearch(_searchT / SearchTime);
            return "Durchsuchen …";
        }
        if (VehiclePrompt() is string vp) return vp;
        if (look == -2) return "E: Rucksack aufnehmen";
        if (look == -3) return Prompt(_lookInteract);
        if (look >= 0) return _boxes.Prompt(look, _looted.Contains(look));
        if (WaterInReach()) return _player.Inv.Count("leere_flasche") > 0 ? $"E: Flasche füllen (Teichwasser, {_player.Inv.Count("leere_flasche")} leer)" : "Wasser · zum Schöpfen fehlt eine leere Flasche";
        return null;
    }

    /// <summary>Wasser in Reichweite: unter den Füßen oder 1,5 m voraus (Kapitel 02: Wasserquellen).</summary>
    private bool WaterInReach()
    {
        if (!_w.HasWater) return false;
        var p = _player.GlobalPosition; var f = -_player.Cam.GlobalTransform.Basis.Z; f.Y = 0;
        var a = p + f.Normalized() * 1.5f;
        return _w.WaterDepth(p.X, p.Z) > 0.15f || _w.WaterDepth(a.X, a.Z) > 0.15f;
    }

    /// <summary>Schöpfen: jede leere Flasche wird mit Teichwasser gefüllt (ungefiltert, abkochen am Lagerfeuer).</summary>
    private void FillBottle()
    {
        var inv = _player.Inv;
        int n = inv.Count("leere_flasche");
        if (n == 0) { _hud.Message("Zum Schöpfen brauchst du eine leere Flasche.", _now, 3); return; }
        inv.Take("leere_flasche", n); inv.Add("teichwasser", n);
        _hud.Message($"{n} Flasche{(n > 1 ? "n" : "")} mit Teichwasser gefüllt. Vor dem Trinken besser abkochen.", _now, 4);
        _player.Noise(4f, 0.4f);
    }

    // ------------------------------------------------------------------ Tod

    private sealed class Backpack { public StaticBody3D Body; public Dictionary<string, int> Items; public Dictionary<string, List<float[]>> Durables; public bool Bag; }
    private readonly List<Backpack> _backpacks = new();

    private void Die()
    {
        if (DeathOpen) return;
        if (_dialogOpen) CloseDialog();
        ShowMenu(false);
        ShowDeathScreen();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _player.Frozen = true;
        _player.ResetMotion();
        _xpLost = _xp.DeathPenalty(GameRules.Get("tod_erfahrungsmalus"));   // Master 02 Tod: Erfahrungsmalus (Einstellung, Standard 0 %)
        // Rucksack mit Inventar an der Todesstelle (Kapitel 02 "Tod"); frühere Rucksäcke bleiben bestehen
        string lossMode = GameRules.DeathLossMode();   // Einstellung tod_verlust: nichts / alles / alles löschen (Gürtel/Rucksack wirken wie „alles“, bis es Gürtelgruppen gibt)
        if (_player.Inv.Items.Count > 0 && lossMode != "nichts")
        {
            if (lossMode != "alles löschen") PlaceBackpack(_player.GlobalPosition, new Dictionary<string, int>(_player.Inv.Items), _player.Inv.ExportDurables());
            _player.Inv.Items.Clear(); _player.Inv.Inst.Clear();
        }
        // Code-QS 8.12. P2-1: Tod sofort sichern (leerer Rucksack, Rucksack an der Todesstelle, Figur tot → beim Laden Wiedereinstieg),
        // sonst bringt Beenden am Todesbild den Stand vor dem Tod zurück
        SaveNow(false, afterDeath: true);
    }

    /// <summary>Beutestufe an einer Stelle (R-X3, wie UL): Spielerstufe, Biom und Ort-Stufe.</summary>
    private int LootStageAt(Vector3 pos, int placeTier) => Progression.LootStage(_xp.Level, _w.Biomes?.At(pos.X, pos.Z) ?? Biome.Buchenwald, placeTier);

    /// <summary>Zombie-Beutel (R-L4, UL zPackReg): 10 % je Kill, in der Blutmondnacht seltener (Master 10c); Inhalt nach Beutestufe.</summary>
    private void DropZombieBag(int i)
    {
        ulong seed = Rng.Mix(_w.SeedHash, (ulong)_kills * 7919UL + 0xBA6);
        if (!LootData.BagDrops(seed, _sim.BloodMark[i] != 0)) return;
        var pos = new Vector3(_sim.X[i], _sim.Y[i], _sim.Z[i]);
        var items = Inventory.RollLoot(seed, "zombie_beutel", LootState.Normal, LootStageAt(pos, 0));
        if (items.Count > 0) PlaceBackpack(pos, items, null, true);
    }

    private void PlaceBackpack(Vector3 pos, Dictionary<string, int> items, Dictionary<string, List<float[]>> dur = null, bool bag = false)
    {
        var body = new StaticBody3D { Position = pos + new Vector3(0, 0.25f, 0) };
        body.SetMeta("backpack", _backpacks.Count);
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.6f, 0.5f, 0.4f) } });
        if (bag) body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.4f, 0.3f, 0.3f), Material = new StandardMaterial3D { AlbedoColor = new Color(0.30f, 0.27f, 0.18f) } }, Position = new Vector3(0, -0.1f, 0) });   // Platzhalter Beutel (Modell: Asset-Thread)
        else body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.6f, 0.5f, 0.4f), Material = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.18f, 0.08f), EmissionEnabled = true, Emission = new Color(0.25f, 0.05f, 0f) } } });
        _worldRoot.AddChild(body);
        _backpacks.Add(new Backpack { Body = body, Items = items, Durables = dur, Bag = bag });
    }

    private void TakeBackpack(Node body)
    {
        var bp = _backpacks.Find(b => b.Body == body);
        if (bp == null) return;
        _player.Inv.AddAll(bp.Items.Where(kv => Inventory.Defs.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value), bp.Durables);
        _hud.Message($"{(bp.Bag ? "Beutel" : "Rucksack")} aufgenommen. Last jetzt {_player.Inv.Mass:0.0} kg.", _now, 4);
        _backpacks.Remove(bp);
        bp.Body.QueueFree();
    }

    /// <summary>Blutmond (Kapitel 10): eigener Zeitplan, Warnung, Wellen um den Spieler, Ersatzspawns, Ende im Morgengrauen.</summary>
    private void UpdateBloodMoon(Vector3 p)
    {
        int alive = 0;
        // 10g: reguläre Zombies ruhen in der Blutmondnacht (auch später erzeugte, z. B. Bunker); wer schon nah jagt, bleibt wach
        if (_bm.ActiveDay >= 0 && BloodMoon.S.RestRegulars) _sim.RestRegulars();
        for (int i = 0; i < ZombieSim.Capacity; i++)
        {
            if (_sim.State[i] == ZState.Free || _sim.BloodMark[i] == 0) continue;
            if (_bm.ActiveDay >= 0 && new Vector2(_sim.X[i] - p.X, _sim.Z[i] - p.Z).Length() > BloodMoon.ReplaceDistance) { _sim.Remove(i); BloodMoon.Replace(_bm); continue; }
            alive++;
        }
        int day = BloodMoon.DayOf(_clock.GameMinutes);
        var ev = BloodMoon.Tick(_bm, _w.SeedHash, _clock.GameMinutes, alive, day, _kills, _quests.Done.Count, out int spawn);
        switch (ev)
        {
            case BloodMoon.Event.Warn: _hud.Message("Der Mond geht heute blutrot auf. Ab 22 Uhr kommen sie von allen Seiten. Verschanze dich!", _now, 10); break;
            case BloodMoon.Event.Start: if (BloodMoon.S.RestRegulars) _bm.Rested = _sim.RestRegulars(); _hud.Message($"Blutmond! Welle 1 · Gruppenstufe {_bm.GroupLevel}. Halte bis 4 Uhr durch.", _now, 8); _player.Noise(200f, 3f); break;
            case BloodMoon.Event.End:
                _sim.WakeRested();   // Ruhende übernehmen wieder
                for (int i = 0; i < ZombieSim.Capacity; i++) if (_sim.State[i] != ZState.Free && _sim.BloodMark[i] != 0) { _sim.BloodMark[i] = 0; _sim.State[i] = ZState.Idle; _sim.HomeX[i] = _sim.X[i]; _sim.HomeZ[i] = _sim.Z[i]; }
                _hud.Message($"Der Morgen graut. Der Blutmond ist vorbei: {_bm.Killed} erledigt. Nächster in etwa {BloodMoon.Interval} Tagen.", _now, 8);
                break;
        }
        int wave = _bm.Wave;
        if (spawn > 0) SpawnBlood(p, spawn);
        if (_bm.ActiveDay >= 0 && _bm.Wave != wave) _hud.Message($"Blutmond: Welle {_bm.Wave}.", _now, 4);
        _env.BloodTint = Mathf.MoveToward(_env.BloodTint, BloodMoon.Phase(_bm, _clock.GameMinutes) switch { BloodMoonPhase.Night => 1f, BloodMoonPhase.Warning => 0.35f, _ => 0f }, 0.02f);
    }

    private void SpawnBlood(Vector3 p, int n)
    {
        var grp = BloodMoon.CurrentGroup(_bm);
        float tough = BloodMoon.Toughness(_bm.GroupLevel) * grp.HpMul;
        for (int k = 0; k < n; k++)
        {
            float x = p.X, z = p.Z;
            for (int t = 0; t < 12; t++)
            {
                float a = (float)(_rnd.NextDouble() * Math.Tau), r = BloodMoon.S.SpawnMinDistance + (float)_rnd.NextDouble() * (BloodMoon.S.SpawnMaxDistance - BloodMoon.S.SpawnMinDistance);
                x = p.X + MathF.Cos(a) * r; z = p.Z + MathF.Sin(a) * r;
                if (MathF.Abs(x) < _w.Half - 20 && MathF.Abs(z) < _w.Half - 20 && !_w.Obstacles.Inside(x, z, 0.5f)) break;
            }
            int i = _sim.Spawn(x, z, _rnd, ZState.Chase);
            if (i < 0) return;
            _prevBlood++;
            _sim.BloodMark[i] = 1;
            _sim.Hp[i] *= tough;
            _sim.Speed[i] *= grp.SpeedMul * (_rnd.NextDouble() < grp.SprintShare ? 1.35f : 1f);
            _sim.TX[i] = p.X; _sim.TZ[i] = p.Z; _sim.Timer[i] = 10f;
        }
    }

    private void Respawn(bool atBed)
    {
        _hud.Death.Visible = false;
        _deathScreen?.QueueFree(); _deathScreen = null;
        _player.Surv.ApplyRespawn();   // Schutzzeit wie im Vorbild, sonst im Blutmond sofort wieder tot (Code-QS P1, Master v18 10g)
        var target = new Vector3(_spawn.X, _w.Height(_spawn.X, _spawn.Y) + 0.5f, _spawn.Y);
        if (atBed && _bed >= 0)
        {
            var b = _stations[_bed];
            target = new Vector3(b.X + MathF.Sin(b.Yaw) * 0.9f, b.Y + 0.5f, b.Z + MathF.Cos(b.Yaw) * 0.9f);
        }
        _terrain.LoadBlocking(target, 80f);
        _player.ResetMotion();
        _player.GlobalPosition = target; _player.ResetPhysicsInterpolation();
        _player.Frozen = false;
        _paused = false; _clock.Paused = false;
        Input.MouseMode = Input.MouseModeEnum.Captured;
        foreach (var bp in _backpacks)
        {
            var p = bp.Body.GlobalPosition;
            float d = new Vector2(p.X - target.X, p.Z - target.Z).Length();
            _hud.Message($"Wiedereinstieg{(atBed && _bed >= 0 ? " am Schlafplatz" : "")}. Rucksack {d:0} m Richtung {Compass.Name(MathF.Atan2(p.X - target.X, -(p.Z - target.Z)))}.", _now, 8);
        }
    }

    // ------------------------------------------------------------------ Speichern

    // ------------------------------------------------------------ Straßenverschleiß (M2-25)
    private double _wearAt = -1;
    private readonly List<int> _wearChanged = new();

    /// <summary>Einmal je Sekunde: Nutzung durch ziehende Horden, alle 15 Spielminuten Zeit und Witterung; geänderte Abschnitte neu einfärben.</summary>
    private void UpdateRoadWear()
    {
        double now = _clock.TotalHours;
        if (_wearAt < 0 || now < _wearAt) _wearAt = now;
        _wearChanged.Clear();
        for (int i = 0; i < ZombieSim.Capacity; i++)
            if (_sim.State[i] != ZState.Free && _sim.HordeId[i] >= 0 && _sim.Moving[i] > 0.1f)
                RoadWear.AddUsage(_w, _sim.X[i], _sim.Z[i], 1f, _wearChanged);
        if (now - _wearAt >= 0.25) { _wearChanged.AddRange(RoadWear.Advance(_w, now - _wearAt, _env.Weather)); _wearAt = now; }
        foreach (int si in _wearChanged)
        {
            var sp = _w.RoadSections[si].Pos;
            foreach (var (ox, oz) in new[] { (-18f, -18f), (18f, -18f), (-18f, 18f), (18f, 18f) })
            {
                var (vi, vj) = _w.VertexOf(sp.X + ox, sp.Y + oz);
                _terrain.Invalidate(vi, vj);
            }
        }
    }

    private SaveData Snapshot()
    {
        var d = new SaveData
        {
            Seed = _w.Cfg.Seed, WorldSize = _w.Cfg.Size, Generator = _w.Cfg.Generator,
            GameMinutes = _clock.GameMinutes, RealPlaySeconds = _realPlay,
            Weather = _env.Weather.ToString(), Wetness = _env.Wetness, NextWeatherHours = _env.NextChangeHours,
            PX = _player.GlobalPosition.X, PY = _player.GlobalPosition.Y, PZ = _player.GlobalPosition.Z, Yaw = _player.Yaw, Pitch = _player.Pitch,
            Health = _player.Surv.Health, Stamina = _player.Surv.Stamina, Food = _player.Surv.Food, Water = _player.Surv.Water,
            Inventory = new Dictionary<string, int>(_player.Inv.Items), Durables = _player.Inv.ExportDurables(), Rounds = new Dictionary<string, int>(_player.Rounds),
            LootedContainers = _looted.ToList(), Containers = _boxes.Export(),
            NextHordeId = _hordes.NextId, NextHordeHours = _hordes.NextEventHours,
            Kills = _kills, Xp = _xp, BloodMoon = _bm, Power = _power.Save(), SpawnX = _spawn.X, SpawnZ = _spawn.Y,
            Builds = _build.Export(), Maps = _maps.ToList(), MapSerial = _mapSerial, MapItems = true, Hand = _hand, Stations = _stations.ToList(), Vehicles = ExportVehicles(), Known = _known.ToList(), Quick = _player.Quick.ToArray(), Equipped = _player.Equipped, Bed = _bed, CraftedTools = _craftedTools, ChallengesDone = _challengesDone.ToList(), Discovered = _discovered.ToList(), Waypoints = _waypoints.Select(x => new WaypointRec { Name = x.Name, X = x.Pos.X, Z = x.Pos.Y }).ToList(),
            RoadWear = RoadWear.Export(_w),
        };
        foreach (var e in _player.Surv.Effects) d.Effects.Add(((int)e.Type, e.Remaining, e.Stacks, e.Source, e.Level));
        for (int i = 0; i < ZombieSim.Capacity; i++)
        {
            if (_sim.State[i] == ZState.Free) continue;
            var st = _sim.State[i] == ZState.Chase || _sim.State[i] == ZState.Investigate ? (_sim.HordeId[i] >= 0 ? ZState.Horde : ZState.Idle) : _sim.State[i];
            d.Zombies.Add(new ZombieRec
            {
                X = _sim.X[i], Z = _sim.Z[i], H = _sim.Heading[i], Hp = _sim.Hp[i], Sp = _sim.Speed[i], S = _sim.RouteS[i], Lat = _sim.Lat[i],
                HX = _sim.HomeX[i], HZ = _sim.HomeZ[i], Sc = _sim.Scale[i], St = (int)st, Hid = _sim.HordeId[i], Tint = _sim.Tint[i], Tile = _sim.Tile[i], B = _sim.BunkerId[i] + 1, Q = _sim.QuestMark[i], Bm = _sim.BloodMark[i], Ho = _sim.House[i] + 1, Fl = _sim.Storey[i], Sl = _sim.Sleep[i], Sa = _sim.Species[i], Sv = _sim.Variant[i],
                Mm = _sim.Maimed[i], Rs = _sim.Rest[i], Gm = LordSurvival.Vfx.VfxSystem.I?.Gore?.Mask[i] ?? 0,
            });
        }
        foreach (var h in _hordes.Hordes.Values)
            d.Hordes.Add(new HordeRec
            {
                Id = h.Id, Cls = h.SizeClass, Size = h.Size, Alive = h.Alive, Losses = h.Losses, Speed = h.Speed, Width = h.Width, Spawned = h.SpawnedAtHours,
                RouteX = h.Route.Select(v => v.X).ToArray(), RouteZ = h.Route.Select(v => v.Y).ToArray(),
            });
        foreach (var (k, t) in _pop.Tiles)
            d.Tiles.Add(new TileRec { Key = k, Target = t.Target, Alive = t.Alive, Killed = t.Killed, Repop = t.Repopulated, Last = t.LastActivityHours });
        foreach (var bp in _backpacks)
        {
            var bpos = bp.Body.GlobalPosition;
            d.Backpacks.Add(new BackpackRec { X = bpos.X, Y = bpos.Y - 0.25f, Z = bpos.Z, Items = new Dictionary<string, int>(bp.Items), Durables = bp.Durables });
        }
        d.WeatherTarget = _env.Target.ToString(); d.WarningText = _env.WarningText;
        foreach (var st in _structs)
            foreach (var pc in st.Pieces)
                if (!st.PlayerBuilt && pc.Kind != PieceKind.Rubble && !pc.Indestructible && pc.Hp < pc.MaxHp) d.PieceHp.Add(new[] { st.Id, pc.Id, pc.Alive ? Math.Max(1, (int)(pc.Hp * 10)) : 0 });
        foreach (var it in _iw.All)
        {
            if (it.State != 0) d.InteractStates[it.Id] = it.State;
            if (it.MaxHp > 0 && it.Hp < it.MaxHp) d.InteractHp[it.Id] = it.Hp;
        }
        foreach (var (k, v) in _w.Edits) d.TerrainEdits[k] = v;
        d.DugHoles = _w.DugHoles.ToList();
        d.FelledTrees = _terrain.Felled.ToList();
        d.BunkersFound = _bunkersFound.ToList();
        d.Powered = _iw.Powered.ToList();
        d.BunkersPopulated = _bunkersPopulated.ToList();
        d.Traders = _traders.ToList();
        d.Vending = _vend.ToList();
        d.QuestActive = _quests.Active; d.QuestStage = _quests.Stage; d.QuestAccepted = _quests.AcceptedHours; d.QuestSpawned = _quests.Spawned;
        d.QuestProgress = _quests.Progress; d.QuestVisited = _quests.Visited; d.QuestWave = _questWave;
        d.QuestsDone = _quests.Done.ToList(); d.QuestsFailed = _quests.Failed.ToList();
        d.QuestRewards = new Dictionary<int, string>(_quests.Chosen);
        return d;
    }

    /// <summary>Fallen treffen auch den Spieler (7 Days), Geschütze nur bei Zielwahl „Selbst“.</summary>
    private void PowerHitPlayer(float dmg)
    {
        if (_player.Surv.Dead) return;
        _player.Surv.Damage(dmg);
        _hud.Hurt(0.2f);
    }

    private void ApplySave(SaveData d)
    {
        _clock.GameMinutes = d.GameMinutes;
        if (Enum.TryParse<WeatherKind>(d.Weather, out var wk)) { _env.Weather = wk; _env.Target = wk; }
        _env.Wetness = d.Wetness; _env.NextChangeHours = d.NextWeatherHours;
        var s = _player.Surv;
        s.Health = d.Health; s.Stamina = d.Stamina; s.Food = d.Food; s.Water = d.Water;
        s.Effects.Clear();
        foreach (var e in d.Effects) s.Effects.Add(new Effect { Type = (EffectType)e.type, Remaining = e.rem, Stacks = e.stacks, Source = e.src, Level = e.level });
        _player.Inv.Items.Clear();
        foreach (var (k, v) in d.Inventory) if (Inventory.Defs.ContainsKey(k)) _player.Inv.Add(k, v);
        _player.Inv.LoadDurables(d.Durables);
        _player.Rounds.Clear();
        if (d.Rounds != null) foreach (var kv in d.Rounds)
        {
            // Nur bekannte Schusswaffen, höchstens ein volles Magazin
            if (!LordSurvival.Weapons.WeaponDefs.All.TryGetValue(kv.Key, out var wd) || !wd.Fern) continue;
            int n = LordSurvival.Weapons.Ballistik.SavedRounds(kv.Value, wd.Magazin);
            if (n > 0) _player.Rounds[kv.Key] = n;
        }
        foreach (var id in d.LootedContainers) _looted.Add(id);
        _boxes.Import(d.Containers, _looted);
        ApplyWorldChanges(d);
        RoadWear.Import(_w, d.RoadWear);
        _kills = d.Kills;
        _xp = d.Xp ?? PlayerXp.FromLegacy(d.Kills);
        _bm = d.BloodMoon ?? new BloodMoonState();
        _maps = d.Maps?.ToList() ?? new(); _mapSerial = d.MapSerial; _mapsChecked = d.MapItems;   // neuer Stand: nichts auffüllen (Verkauf bleibt verkauft)
        _challengesDone = new HashSet<string>(d.ChallengesDone ?? new());
        if (d.Discovered != null) foreach (int x in d.Discovered) _discovered.Add(x);
        _waypoints.Clear();
        if (d.Waypoints != null) foreach (var wp in d.Waypoints) _waypoints.Add(new UI.Map.MapPoint { Name = wp.Name, Pos = new Vector2(wp.X, wp.Z), Own = true });
        foreach (var mk in _mapMarks.Values) mk.QueueFree();
        _mapMarks.Clear();
        foreach (var m in _maps.Where(m => !m.Found)) AddMapMark(m);
        _hand = d.Hand ?? new StationState { Kind = StationKind.Hand };
        if (d.Builds != null && _build.Alive == 0) foreach (var br in d.Builds) _build.Add(br);
        _power.Load(d.Power);   // nach den Bauteilen: Geräte binden sich an ihren Block
        _known = new HashSet<string>(d.Known ?? new()); _craftedTools = d.CraftedTools;
        _player.Equipped = d.Equipped != null && Inventory.Defs.ContainsKey(d.Equipped) ? d.Equipped : null;
        if (d.Quick is { Length: > 0 }) _player.Quick = Enumerable.Range(0, Player.QuickSlots).Select(k => k < d.Quick.Length && d.Quick[k] != null && Inventory.Defs.ContainsKey(d.Quick[k]) ? d.Quick[k] : null).ToArray();   // alte Stände mit 6 Plätzen auffüllen
        foreach (var it in _stationIt.Values) if (GodotObject.IsInstanceValid(it.Pivot)) it.Pivot.QueueFree();
        _stationIt.Clear();
        _stations = d.Stations?.ToList() ?? new();
        Craft.PurgeRemoved(_hand, _player.Inv); foreach (var st0 in _stations) Craft.PurgeRemoved(st0);   // R-C1: entfernte Rezepte (z. B. „braten“) erstatten
        _bed = d.Bed >= 0 && d.Bed < _stations.Count && !_stations[d.Bed].Removed && _stations[d.Bed].Kind == StationKind.Schlafplatz ? d.Bed : -1;
        for (int i = 0; i < _stations.Count; i++) if (!_stations[i].Removed) BuildStation(i);
        RestoreVehicles(d.Vehicles);
        if (d.SpawnX != 0 || d.SpawnZ != 0) _spawn = new Vector2(d.SpawnX, d.SpawnZ);

        _hordes.Hordes.Clear();
        foreach (var hr in d.Hordes)
        {
            var h = new Horde
            {
                Id = hr.Id, SizeClass = hr.Cls, Size = hr.Size, Alive = 0, Losses = hr.Losses, Speed = hr.Speed, Width = hr.Width, SpawnedAtHours = hr.Spawned,
                Route = hr.RouteX.Select((x, k) => new Vector2(x, hr.RouteZ[k])).ToArray(),
            };
            h.BuildCum();
            _hordes.Hordes[h.Id] = h;
        }
        _hordes.NextId = d.NextHordeId; _hordes.NextEventHours = d.NextHordeHours;

        _sim.Clear();
        foreach (var z in d.Zombies)
        {
            int i = _sim.Spawn(z.X, z.Z, _rnd, (ZState)z.St, z.Hid, z.Tile, (byte)Math.Clamp(z.Sa, 0, ZombieSpecies.All.Length - 1), (byte)Math.Clamp(z.Sv, 0, ZombieSpecies.Variants.Length - 1));
            if (i < 0) break;
            _sim.Heading[i] = z.H; _sim.Hp[i] = z.Hp; _sim.Speed[i] = z.Sp; _sim.RouteS[i] = z.S; _sim.Lat[i] = z.Lat;
            _sim.HomeX[i] = z.HX; _sim.HomeZ[i] = z.HZ; _sim.Scale[i] = z.Sc; _sim.Tint[i] = (byte)z.Tint;
            if (z.B > 0 && z.B - 1 < _w.Bunkers.Count) _sim.PlaceInBunker(i, _w.Bunkers[z.B - 1]);
            _sim.QuestMark[i] = (byte)z.Q;
            _sim.BloodMark[i] = (byte)z.Bm;
            _sim.Maimed[i] = (byte)z.Mm;   // Gliedverlust bleibt nach dem Laden (10f)
            _sim.Rest[i] = (byte)z.Rs;     // Ruhende ruhen weiter, Geweckte bleiben wach (10g)
            if (z.Gm != 0 && LordSurvival.Vfx.VfxSystem.I?.Gore is { } gs) gs.Mask[i] = (ushort)Math.Clamp(z.Gm, 0, LordSurvival.Vfx.VfxGore.MaxMask);
            if (z.Ho > 0 && z.Ho <= _w.Houses.Count && z.B == 0) { _sim.House[i] = (short)(z.Ho - 1); var hz = _w.Houses[z.Ho - 1]; _sim.Storey[i] = (byte)(hz.Stair != null && z.Fl == 1 ? 1 : 0); _sim.Y[i] = hz.GroundY + _sim.Storey[i] * Building.StoreyH; _sim.Sleep[i] = (byte)z.Sl; }
            if (z.Hid >= 0 && _hordes.Hordes.TryGetValue(z.Hid, out var h)) h.Alive++;
        }
        _pop.Tiles.Clear();
        foreach (var t in d.Tiles)
            _pop.Tiles[t.Key] = new Population.TileState { Spawned = true, Target = t.Target, Alive = t.Alive, Killed = t.Killed, Repopulated = t.Repop, LastActivityHours = t.Last };
        foreach (var bp in d.Backpacks) PlaceBackpack(new Vector3(bp.X, bp.Y, bp.Z), new Dictionary<string, int>(bp.Items), bp.Durables);
        if (Enum.TryParse<WeatherKind>(d.WeatherTarget, out var wt)) _env.Target = wt;
        _env.WarningText = d.WarningText;
        if (d.Generator != _w.Cfg.Generator)
            _hud.Message($"Achtung: Stand stammt von Generator {d.Generator}, aktuell {WorldConfig.GeneratorVersion}. Orte und Behälter können abweichen.", _now, 15);
    }

    private bool _saving;
    private Task _saveTask;

    private void SaveNow(bool manual, bool afterDeath = false)
    {
        if (!_playing) return;
        if (afterDeath) { try { _saveTask?.Wait(5000); } catch (Exception) { } _saving = false; }
        else if (_saving || _player.Surv.Dead || DeathOpen) return;
        _sinceSave = 0;
        var sw = Stopwatch.StartNew();
        SaveData snap;
        try { snap = Snapshot(); }
        catch (Exception e) { _hud.Message("Sicherung fehlgeschlagen (Momentaufnahme): " + e.Message, _now, 10); return; }
        double snapMs = sw.Elapsed.TotalMilliseconds;
        _saving = true;
        var ss = _saves;
        // Schreiben im Hintergrund; der bisherige Stand bleibt bis zur erfolgreichen Prüfung gültig
        _saveTask = Task.Run(() =>
        {
            try { return (ss.Write(snap, manual), (string)null); }
            catch (Exception e) { return ((string)null, e.Message); }
        }).ContinueWith(t =>
        {
            var (file, err) = t.Result;
            CallDeferred(nameof(OnSaved), file ?? "", err ?? "", snapMs, manual);
        });
    }

    private void OnSaved(string file, string err, double snapMs, bool manual)
    {
        _saving = false;
        if (err.Length > 0) { _hud.Message("WARNUNG: Speichern fehlgeschlagen. " + err, _now, 12); return; }
        _lastSaveInfo = $"{DateTime.Now:HH:mm:ss} · {Path.GetFileName(file)} · Momentaufnahme {snapMs:0.0} ms";
        _hud.Message((manual ? "Gespeichert: " : "Automatisch gespeichert: ") + Path.GetFileName(file), _now, 3);
        WriteLog("speicherungen.txt", $"{DateTime.Now:o};{file};{snapMs:0.00} ms Momentaufnahme;{_sim.Active} Zombies\n", true);
    }

    // ------------------------------------------------------------------ Leistung

    private void CountCause(string c) => _spikeCauses[c] = _spikeCauses.TryGetValue(c, out var n) ? n + 1 : 1;

    private void StartMeasure(string name, double seconds = 60)
    {
        if (_measuring) return;
        LordSurvival.Core.AllocProbe.Start();
        _measuring = true; _messAnlauf = true; _measureLeft = seconds; _measure.Clear(); _measureName = name; _spikeCauses.Clear(); _measureExtra.Clear(); _measureFlags.Clear(); _measureHauptCpu.Clear(); _measureWand.Clear(); _gcAtStart = GC.CollectionCount(0);
        int cap = SystemBudget.FramesFor(seconds); _sysBudget.Clear(cap); _measure.EnsureCapacity(cap); _measureExtra.EnsureCapacity(cap); _measureFlags.EnsureCapacity(cap); _measureHauptCpu.EnsureCapacity(cap); _measureWand.EnsureCapacity(cap); RucklerFlags(GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2)); SysTime.Reset(); SysTime.On = true; _allocPrev = GC.GetTotalAllocatedBytes(false);
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        _hud.Message($"Messlauf läuft {seconds / 60:0.#} min. Bitte normal weiterspielen oder die Szene beobachten.", _now, 5);
    }

    private void FinishMeasure()
    {
        _measuring = false;
        LordSurvival.Core.AllocProbe.Stop();
        string alloc = LordSurvival.Core.AllocProbe.Report();
        GD.Print(alloc);
        SysTime.On = false;
        string sysTable = _sysBudget.ToTable();
        var s = FrameStats.Compute(_measure);
        string causes = _spikeCauses.Count == 0 ? "keine" : string.Join(", ", _spikeCauses.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}"));
        string head = $"{_measureName} · {Version} · {DateTime.Now:yyyy-MM-dd HH:mm} · Grafik {_hud.QualityOpt.GetItemText(_quality)}{MessGrafikStufe()} · " +
                      $"{DisplayServer.WindowGetSize().X}×{DisplayServer.WindowGetSize().Y} · VSync {DisplayServer.WindowGetVsyncMode()} · {DisplayServer.WindowGetMode()} · Zombies aktiv {_sim.Active} (Blutmond {MessBlutCount()}, ruhend {_sim.Resting}, nah {_sim.CountNear}, jagend {_sim.CountChasing}), sichtbar {_zr.VisibleCount} · Blutmondnacht {(_bm.ActiveDay >= 0 ? "aktiv" : "AUS")} · " +
                      $"GPU {RenderingServer.GetVideoAdapterName()} · CPU {OS.GetProcessorName()}";
        string file = Path.Combine(SaveRoot, "leistung", $"{_measureName}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        FrameStats.WriteCsv(file, _measure, head + "\n" + s.ToText() + "\nUrsachen langsamer Bilder: " + causes, _measureExtra.Select((e, i) => $"{e.vis};{e.near};{e.chase};{e.draws};{e.up};{e.queue};{e.gc};{_sysBudget.CsvRow(i)};{(i < _measureFlags.Count ? RucklerText(_measureFlags[i]) : "")};{(i < _measureHauptCpu.Count ? _measureHauptCpu[i].ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) : "")};{(i < _measureWand.Count ? _measureWand[i].ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) : "")}{(_nachtlaufAn ? ";" + NachtlaufEreignisText(i) : "")}").ToList(), "sichtbar;nah;jagend;drawcalls;uploads;warteschlange;gc0;" + _sysBudget.CsvHeader + ";ursachen;haupt_cpu;wand_ms" + (_nachtlaufAn ? ";ereignis" : ""));   // Nachtlauf L11: Spalte ereignis (Leistungsprüfer 8.12.)
        WriteLog("messlaeufe.txt", $"{_measureName}: {s.RucklerText}\nLängste Bilder: {LaengsteBilder(_measure, _measureFlags, 10)}\n", true);
        // bei automatischen Läufen keine Meldung: sie läge sonst mitten in den Messbildern für Discord
        if (!_autoQuit) _hud.Message($"Messlauf fertig: p99 {s.P99Ms:0.00} ms, 1-%-Low {s.OnePercentLowFps:0} FPS, Max {s.MaxMs:0.0} ms → {s.Verdict}. Datei: {file}", _now, 15);
        WriteLog("messlaeufe.txt", head + "\n" + s.ToText() + "\nUrsachen langsamer Bilder: " + causes + "\nBudget je System (docs/LEISTUNG.md):\n" + sysTable + alloc + "Datei: " + file + "\n\n", true);
        if (_nachtlaufAn) { NachtlaufMessungFertig(s, head, causes); return; }   // Nachtlauf L11: nächste Phase statt Bilder und Ende
        if (_autoQuit)
        {
            // Ergebnis zusätzlich ins Projekt legen, damit es versioniert und übergeben wird
            try
            {
                string res = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results"));
                Directory.CreateDirectory(res);
                File.WriteAllText(Path.Combine(res, $"{(_messSzene == null ? "pflichttest" : "messlauf_" + _messSzene)}_{DateTime.Now:yyyyMMdd_HHmm}.md"),
                    (_messSzene == null ? "# Pflichttest 600 Zombies (Kapitel 10c/10d)\n\n" : $"# Messstrecke {_messSzene} (Kapitel 10d, docs/LEISTUNG.md)\n\n") + head + "\n\n```\n" + s.ToText() + "\n```\n\nUrsachen langsamer Bilder: " + causes + "\n\n" +
                    $"Zombie-Sim Ø {_simMs:0.000} ms, Spitze {_simMsMax:0.00} ms · Draw Calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} · Chunks {_terrain.LoadedChunks}\n" +
                    $"Physik: aktive Körper {Performance.GetMonitor(Performance.Monitor.Physics3DActiveObjects):0}, Kollisionspaare {Performance.GetMonitor(Performance.Monitor.Physics3DCollisionPairs):0}, Inseln {Performance.GetMonitor(Performance.Monitor.Physics3DIslandCount):0}, Knoten {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount):0}, Objekte {Performance.GetMonitor(Performance.Monitor.ObjectCount):0}\n" +
                    $"Speicher: verwaltet {GC.GetTotalMemory(false) / 1048576.0:0} MB, Gen0/1/2 {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}, statisch {Performance.GetMonitor(Performance.Monitor.MemoryStatic) / 1048576.0:0} MB\n\n" +
                    "## Budget je System (docs/LEISTUNG.md)\n\n" + sysTable + "\n## Speicherbelegung je Abschnitt (LP-1/LP-5)\n\n```\n" + alloc + "```\n");
                File.Copy(file, Path.Combine(res, Path.GetFileName(file)), true);
            }
            catch (Exception e) { GD.PushError(e.Message); }
            // Messbilder zeigen die Werte der Messung, nicht die Bildphase danach (Bildspeichern hob p99,9/Max auf 41/50 ms, PC 8.12.)
            _messFest = $"MESSUNG Ø {s.AvgFps:0} FPS · 1-%-Low {s.OnePercentLowFps:0}\n" +
                        $"p99 {s.P99Ms:0.00} ms · p99,9 {s.P999Ms:0.00} · max {s.MaxMs:0.0}\n";
            MessBilderUndEnde(_messSzene == null ? "pflichttest" : "messlauf_" + _messSzene);
        }
    }

    /// <summary>Feste Kopfzeilen der Leistungsanzeige nach Messende (Messbilder), sonst null.</summary>
    private string _messFest;

    private void UpdatePerf()
    {
        if (!_hud.PerfVisible) { _hud.SetPerf(""); return; }
        var s = _frames.Compute();
        double cpu = Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0;
        double phys = Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0;
        long draws = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        long vram = (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / (1024 * 1024);
        double mem = OS.GetStaticMemoryUsage() / (1024.0 * 1024.0);
        string budget = s.P99Ms <= FrameStats.BudgetMs ? "im Budget" : "über Budget";
        _hud.SetPerf(
            (_messFest ?? $"Ø {s.AvgFps:0} FPS · 1-%-Low {s.OnePercentLowFps:0}\n" +
            $"p99 {s.P99Ms:0.00} ms · p99,9 {s.P999Ms:0.00} · max {s.MaxMs:0.0}\n") +
            $"Ziel {FrameStats.BudgetText}: {budget} ({s.OverBudget} Bilder darüber)\n" +
            $"Logik {cpu:0.00} ms · Physik {phys:0.00} ms\n" +
            $"Zombie-Sim {_simMs:0.00} ms (Spitze {_simMsMax:0.0})\n" +
            $"Zombies {_sim.Active} · nah {_sim.CountNear} · mittel {_sim.CountMid} · fern {_sim.CountFar}\n" +
            $"sichtbar {_zr.VisibleCount} · jagen {_sim.CountChasing} · Horden {_hordes.Hordes.Count}\n" +
            $"Draw Calls {draws} · VRAM {vram} MB · RAM {mem:0} MB\n" +
            $"Chunks {_terrain.LoadedChunks} (Warteschlange {_terrain.PendingJobs}) · Bäume {_terrain.TreeInstances}\n" +
            $"Nächste Horde in {Math.Max(0, _hordes.NextEventHours - _clock.TotalHours):0.0} Spielstunden (Debug)" +
            (_measuring ? $"\nMESSLAUF {_measureLeft:0} s" : ""));
    }

    private void WriteLog(string name, string text, bool append = false)
    {
        try
        {
            string dir = Path.Combine(SaveRoot, "logs");
            Directory.CreateDirectory(dir);
            string f = Path.Combine(dir, name);
            if (append) File.AppendAllText(f, text); else File.WriteAllText(f, text);
        }
        catch (Exception e) { GD.PushWarning("Log nicht schreibbar: " + e.Message); }
    }

    // ------------------------------------------------------------------ M2: Zerstörung, Graben, Zugänge

    private void ApplyWorldChanges(SaveData d)
    {
        // Bauteil- und Objektnummern gelten nur für dieselbe Generatorversion
        if (d.Generator != _w.Cfg.Generator) { GD.PushWarning($"Weltänderungen aus {d.Generator} verworfen"); return; }
        foreach (var (k, h) in d.TerrainEdits) _w.SetHeightAtIndex(k % _w.N, k / _w.N, _w.PadAt(k) is float pad ? MathF.Min(h, pad) : h);   // alte Stände: nie über den Abtrag unter Häusern
        foreach (var c in d.DugHoles) _w.SetDugHole(c);
        _terrain.SetFelled(d.FelledTrees ?? new List<long>());
        var touched = new HashSet<Structure>();
        foreach (var e in d.PieceHp.OrderBy(e => e[0]).ThenBy(e => e[1]))
        {
            if (e.Length < 3 || e[0] < 0 || e[0] >= _structs.Count) continue;
            var st = _structs[e[0]];
            if (e[1] < 0 || e[1] >= st.Pieces.Count) continue;
            var lp = st.Pieces[e[1]];
            if (e[2] == 0) st.Kill(e[1]);
            else lp.Hp = SaveSystem.LegacyPieceHp(e[2] / 10f, lp.Mat, lp.MaxHp, d.HpLegacy);   // Format ≤ 3: anteilig auf Vorbild-Werte
            touched.Add(st);
        }
        foreach (var st in touched) st.RebuildNow();
        foreach (var b in d.Powered) _iw.PowerOn(b);
        foreach (var (id, hp) in d.InteractHp)
        {
            if (id < 0 || id >= _iw.All.Count) continue;
            var it = _iw.All[id];
            it.Hp = SaveSystem.LegacyInteractHp(hp, it.Kind, it.Kind == IKind.Door && it.Bunker >= 0 && it.MaxHp == BunkerFactory.BunkerDoorHp, it.MaxHp, d.HpLegacy);   // Format ≤ 3: anteilig
        }
        ApplyInteractStates(d.InteractStates);
        foreach (var b in d.BunkersFound) _bunkersFound.Add(b);
        foreach (var b in d.BunkersPopulated) _bunkersPopulated.Add(b);
        SyncLocks();
        if (d.Traders != null && d.Traders.Count == _w.Traders.Count) _traders = d.Traders.ToList();
        if (d.Vending != null && d.Vending.Count == _w.Vending.Count) _vend = d.Vending.ToList();
        // Aufträge: Nummern gelten ebenfalls nur für dieselbe Generatorversion
        int nq = _w.Quests.Count;
        _quests.Active = d.QuestActive >= 0 && d.QuestActive < nq ? d.QuestActive : -1;
        _quests.Stage = _quests.Active >= 0 ? d.QuestStage : 0;
        _quests.AcceptedHours = d.QuestAccepted;
        _quests.Spawned = _quests.Active >= 0 && d.QuestSpawned;
        _quests.Progress = d.QuestProgress; _quests.Visited = d.QuestVisited; _questWave = (float)d.QuestWave;
        foreach (var q in d.QuestsDone) if (q >= 0 && q < nq) _quests.Done.Add(q);
        foreach (var q in d.QuestsFailed) if (q >= 0 && q < nq) _quests.Failed.Add(q);
        foreach (var (k, v) in d.QuestRewards) _quests.Chosen[k] = v;
    }

    /// <summary>Werkzeug für ein Bauteil: Holz am besten mit der Axt, Mauerwerk und Beton mit Vorschlaghammer oder Spitzhacke (Werkzeugklasse, Kapitel 05).</summary>
    /// <summary>Werkstoffklasse eines Objekts (Türen/Bretter/Luken/Regale Holz, Gitter/Sicherheitstür Metall).</summary>
    private static Harvest.ToolClass ClassOf(IKind k) => k is IKind.Grate or IKind.SecDoor ? Harvest.ToolClass.Metal : Harvest.ToolClass.Wood;

    private string StructureTool(Mat? m = null) => StructureTool(m is Mat mm ? Harvest.ClassFor(mm) : Harvest.ToolClass.Wood);

    /// <summary>Bestes vorhandenes Werkzeug nach Vorbild-Schaden je Sekunde (Axt für Holz, Spitzhacke für Stein und Metall).</summary>
    private string StructureTool(Harvest.ToolClass c)
    {
        var inv = _player.Inv;
        string best = null; float bd = Harvest.BlockDamage(null, c);
        foreach (var t in Harvest.BlockTools) if (inv.Count(t) > 0 && Harvest.BlockDamage(t, c) > bd) { best = t; bd = Harvest.BlockDamage(t, c); }
        return best;
    }

    private float StructureDamage(Mat? m = null) => StructureDamage(m is Mat mm ? Harvest.ClassFor(mm) : Harvest.ToolClass.Wood);

    /// <summary>Blockschaden je Schlag nach Vorbild (Harvest.BlockDamage), mal Werkzeugqualität.</summary>
    private float StructureDamage(Harvest.ToolClass c)
    {
        var t = StructureTool(c);
        float d = Harvest.BlockDamage(t, c) * GameRules.BlockDmgPlayer;   // Einstellung blockschaden_spieler (7DtD BlockDamagePlayer)
        if (t != null) { d *= _player.Inv.Effect(t); WearTool(t); }
        return d;
    }

    /// <summary>Verschleiß eines Einsatzes; meldet Bruch und starke Abnutzung.</summary>
    private void WearTool(string id)
    {
        var inv = _player.Inv;
        if (inv.Wear(id)) { _hud.Message($"{Inventory.Defs[id].Name} ist zerbrochen.", _now, 4); return; }
        if (inv.Best(id) is { Cond: < 0.25f and > 0.24f }) _hud.Message($"{Inventory.Defs[id].Name} ist stark abgenutzt. An der Werkbank instand setzen.", _now, 4);
    }

    // ---- Abbau (Kapitel 05, QS-A13)
    private readonly Dictionary<long, float> _treeHp = new();
    private readonly Dictionary<long, float> _treeWoodAcc = new();
    private readonly Rng _harvestRng = new(0xA13);

    private string BestOf(string[] tools) { foreach (var t in tools) if (_player.Inv.Count(t) > 0) return t; return null; }

    /// <summary>Baum fällen: Schaden nach Werkzeug, Holz je Schlag anteilig, beim Fallen bleibt ein Stumpf.</summary>
    private void ChopTree(Node shape, Vector3 at)
    {
        long key = shape.GetMeta("tree").AsInt64();
        float sc = shape.GetMeta("tree_scale").AsSingle();
        bool pine = shape.GetMeta("tree_pine").AsBool();
        string tool = BestOf(Harvest.TreeTools);
        float hpMax = Harvest.TreeHp(sc);
        float hp = _treeHp.TryGetValue(key, out var h) ? h : hpMax;
        float dmg = Harvest.TreeDamage(tool);
        if (tool != null) { dmg *= _player.Inv.Effect(tool); WearTool(tool); }
        float done = MathF.Min(hp, dmg);
        hp -= done;
        { var cd = _player.Cam.GlobalTransform.Basis.Z; LordSurvival.Vfx.VfxSystem.I?.Harvest(at, cd, -cd, LordSurvival.Vfx.Surface.Bark, 0.8f); }
        // Holz je Schlag (wie beim Vorbild), Rest beim Fallen
        float wood = Harvest.TreeWood(sc, pine) * Harvest.WoodShare(tool ?? "") * done / hpMax * (tool != null ? Math.Clamp(_player.Inv.Effect(tool), 0.5f, 1.5f) : 1f);
        float acc = _treeWoodAcc.GetValueOrDefault(key) + wood;
        int give = (int)MathF.Floor(acc);
        if (hp <= 0.01f) give = (int)MathF.Round(acc);
        _treeWoodAcc[key] = acc - give;
        if (give > 0) _player.Inv.Add("holz", give);
        _player.Noise(14f, 0.8f);
        if (hp <= 0.01f)
        {
            _treeHp.Remove(key); _treeWoodAcc.Remove(key);
            _terrain.Fell(key, at);
            LordSurvival.Vfx.VfxSystem.I?.Break(at, LordSurvival.Vfx.Surface.Bark, 1.5f);
            _player.Noise(35f, 1.5f);
            _hud.Message($"Baum gefällt.{(give > 0 ? $" +{give} Holz" : "")}" + (tool != "axt" ? " Mit einer Axt bekommst du mehr Holz." : ""), _now, 3);
            return;
        }
        _treeHp[key] = hp;
        _hud.Message($"Baum: {hp / hpMax * 100:0} %{(give > 0 ? $" · +{give} Holz" : "")}" + (tool == null ? " · mit bloßen Händen kaum möglich" : tool != "axt" ? " · eine Axt wäre besser" : ""), _now, 1.5f);
    }

    /// <summary>Werkstoff aus einem zerstörten Bauteil, Möbel oder Trümmerteil (Kapitel 05).</summary>
    private string PieceYield(Piece pc)
    {
        string tool = StructureTool(pc.Mat);
        float q = tool != null ? _player.Inv.Effect(tool) : 1f;
        float vol = pc.Kind == PieceKind.Gable ? pc.S.X * pc.S.Z * pc.Rise * 0.5f : pc.S.X * pc.S.Y * pc.S.Z;
        var got = Harvest.PieceYield(pc.Mat, vol, tool ?? "", q, _harvestRng);
        foreach (var (id, n) in got) _player.Inv.Add(id, n);
        return got.Count == 0 ? "" : " +" + string.Join(", +", got.Select(g => $"{g.n} {Inventory.Defs[g.id].Name}"));
    }

    private static string MatName(Mat m) => m switch
    {
        Mat.Wood => "Holz", Mat.Brick => "Mauerwerk", Mat.Plaster => "Putzwand", Mat.Concrete => "Beton", Mat.Roof => "Dach", Mat.Steel => "Stahl", Mat.Glass => "Glas", _ => "Bauteil",
    };

    /// <summary>Schlag ohne Zombietreffer: Bauteil, Tür/Regal/Luke oder Gelände (Graben).</summary>
    private void HandleSwing(Vector3 from, Vector3 dir)
    {
        var r = Ray(from, from + dir * 2.6f);
        if (r.Count == 0) return;
        var col = r["collider"].AsGodotObject() as Node;
        var at = (Vector3)r["position"];
        if (col == null) return;
        if (col.HasMeta("structure") && col is StaticBody3D body)
        {
            var st = _structs[col.GetMeta("structure").AsInt32()];
            int pid = st.PieceFromHit(r);
            if (pid < 0) return;
            var pc = st.Pieces[pid];
            var res = st.Damage(pc.Id, StructureDamage(pc.Mat));
            var vs = LordSurvival.Vfx.VfxCatalog.FromMat(pc.Mat);
            LordSurvival.Vfx.VfxSystem.I?.Harvest(at, (Vector3)r["normal"], dir, vs, 0.7f);
            if (res.Destroyed) LordSurvival.Vfx.VfxSystem.I?.Break(at, vs);
            else if (res.NewStage > 0) LordSurvival.Vfx.VfxSystem.I?.Break(at, vs, 0.25f + 0.1f * res.NewStage);   // Zerstörungsstufe: Brocken und Staub
            if (res.Indestructible) { _hud.Message(pc.Mat == Mat.Facade ? "Stahlbeton. Ohne Sprengstoff kein Durchkommen." : "Zu massiv für Handwerkzeug.", _now, 2); return; }
            if (res.Destroyed && st != _build.St) _build.MarkDirty(at);   // Bauten auf dem Gebäude prüfen
            if (res.Destroyed)
            {
                _player.Noise(res.Collapsed > 0 ? 45f : 22f, 1.5f);
                string y = st.PlayerBuilt ? "" : PieceYield(pc);
                _hud.Message(res.Collapsed > 0 ? $"{MatName(pc.Mat)} eingeschlagen{y}. Ohne Träger stürzen {res.Collapsed} Bauteile ein!" : $"{MatName(pc.Mat)} eingeschlagen.{y}", _now, 4);
            }
            else _hud.Message($"{MatName(pc.Mat)}: {res.Fraction * 100:0} %" + (res.NewStage > 0 ? $" · Schadensstufe {res.NewStage}/{Structure.Stages}" : "") + (_player.Inv.Count("vorschlaghammer") == 0 ? " · mit Vorschlaghammer geht es schneller" : ""), _now, 1.5f);
            return;
        }
        if (col.HasMeta("interact"))
        {
            var it = _iw.All[col.GetMeta("interact").AsInt32()];
            if (it.MaxHp <= 0) return;
            LordSurvival.Vfx.VfxSystem.I?.Harvest(at, (Vector3)r["normal"], dir, LordSurvival.Vfx.Surface.Wood, 0.6f);
            if (_iw.Damage(it, StructureDamage(ClassOf(it.Kind)), out float fr)) { _player.Noise(25f, 1f); _hud.Message("Eingeschlagen. Der Weg ist frei.", _now, 3); OnOpened(it); SyncLocks(); }
            else _hud.Message($"{KindName(it.Kind)}: {fr * 100:0} %", _now, 1.5f);
            return;
        }
        if (col.HasMeta("terrain") && col is StaticBody3D tb && tb.ShapeOwnerGetOwner(tb.ShapeFindOwner(r["shape"].AsInt32())) is Node tn && tn.HasMeta("tree"))
        {
            ChopTree(tn, at);
            return;
        }
        if (col.HasMeta("terrain"))
        {
            var inv = _player.Inv;
            // mit bloßen Händen geht es langsam und kostet mehr Kraft (Startquelle für Stein und Lehm, Kapitel 07)
            string digTool = inv.Count("spitzhacke") > 0 ? "spitzhacke" : inv.Count("schaufel") > 0 ? "schaufel" : null;
            float amount = digTool == "spitzhacke" ? 0.45f : digTool == "schaufel" ? 0.35f : 0.12f;
            if (digTool != null) amount *= inv.Effect(digTool);
            if (!_player.Surv.UseStamina(amount < 0.2f ? 7f : 4f)) return;
            LordSurvival.Vfx.VfxSystem.I?.Harvest(at, (Vector3)r["normal"], dir, LordSurvival.Vfx.Surface.Earth, 0.6f);
            var res = _w.Dig(at.X, at.Z, amount, out int vi, out int vj);
            switch (res)
            {
                case WorldGen.DigResult.Building: _hud.Message("Hier steht ein Fundament im Weg.", _now, 2); return;
                case WorldGen.DigResult.TooDeep: _hud.Message("Tiefer geht es hier nicht: Fels und Grundwasser.", _now, 2); return;
                case WorldGen.DigResult.OpenedBunker: _hud.Message("Unter der Erde: eine Betondecke! Mit schwerem Werkzeug lässt sie sich durchschlagen.", _now, 6); break;
            }
            _terrain.Invalidate(vi, vj);
            if (digTool != null) WearTool(digTool);
            _build.MarkDirty(at);   // Bauten am Grabloch verlieren vielleicht den Boden
            _grass.Invalidate(-_w.Half + vi * WorldGen.Cell, -_w.Half + vj * WorldGen.Cell);
            _player.Noise(10f, 0.5f);
            // Ertrag (Kap. 08: Rohstoffe aus dem Boden): Spitzhacke bricht Stein, Schaufel fördert Lehm
            // Ertrag: Spitzhacke bricht Stein, Schaufel fördert Lehm und lose Steine, von Hand nur lose Steine und etwas Lehm
            bool pick = inv.Count("spitzhacke") > 0, shovel = inv.Count("schaufel") > 0;
            float roll = GD.Randf();
            string got = pick ? (roll < 0.55f ? "stein" : null) : shovel ? (roll < 0.45f ? "lehm" : roll < 0.7f ? "stein" : null) : (roll < 0.35f ? "stein" : roll < 0.5f ? "lehm" : null);
            if (got != null) { inv.Add(got, 1); _hud.Message($"+1 {Inventory.Defs[got].Name}", _now, 1.2f); }
            DigForTreasure(new Vector2(at.X, at.Z), vi, vj);
        }
    }

    private static string KindName(IKind k) => k switch
    {
        IKind.Door => "Tür", IKind.Hatch => "Luke", IKind.Shelf => "Regal", IKind.Boards => "Bretter", IKind.Grate => "Gitter", IKind.SecDoor => "Sicherheitstür", _ => "Objekt",
    };

    /// <summary>Tor hat Strom, wenn ein versorgter Torantrieb ("tuer_strom", 5 W) im Netz höchstens 4 m vom Tor sitzt (ohne Schleife über Zeichen, 0 B).</summary>
    private bool GateHasPower(Interactable it)
    {
        var g = _power.World.Grid; var c = it.BasePos + it.AnimCenter;
        for (int i = 0; i < g.Count; i++)
        {
            if (g.Removed[i] || !g.Powered[i] || g.Kind[i] != LordSurvival.Power.PKind.Consumer || g.DefId[i] != "tuer_strom") continue;
            float dx = g.X[i] - c.X, dy = g.Y[i] - c.Y, dz = g.Z[i] - c.Z;
            if (dx * dx + dy * dy + dz * dz <= 16f) return true;
        }
        return false;
    }

    private void ApplyInteractStates(IEnumerable<KeyValuePair<int, int>> states)
    {
        _iw.Snap = true;   // animierte Tore springen in die gespeicherte Stellung, ohne den Clip zu spielen
        foreach (var (id, state) in states) if (id >= 0 && id < _iw.All.Count) _iw.SetState(_iw.All[id], state);
        _iw.Snap = false;
    }

    private string Prompt(Interactable it)
    {
        if (it.State == Interactable.Destroyed) return null;
        if (it.Anim != null)
        {
            var drv = LordSurvival.Power.DoorPower.Resolve(it.Mode, _iw.HasPower?.Invoke(it) ?? false);
            if (drv == LordSurvival.Power.DoorPower.Drive.Gesperrt) return it.PromptCache[0] ??= $"{it.Text}: braucht Strom";   // Texte je Zustand einmal bauen (Regel R: 0 B je Bild)
            if (drv == LordSurvival.Power.DoorPower.Drive.Kurbel)
            {
                if (it.Cranking) return it.PromptCache[1] ??= "E: Kurbel anhalten";
                return it.Crank < 0.5f ? (it.PromptCache[2] ??= $"E: {it.Text} mit der Handkurbel öffnen") : (it.PromptCache[3] ??= $"E: {it.Text} mit der Handkurbel schließen");
            }
            return it.Anim.IsPlaying() ? null : it.State == 0 ? (it.PromptCache[4] ??= $"E: {it.Text} öffnen") : (it.PromptCache[5] ??= $"E: {it.Text} schließen");
        }
        bool power = it.Bunker >= 0 && _iw.Powered.Contains(it.Bunker);
        return it.Kind switch
        {
            IKind.Door => it.Bunker >= 0 ? (it.State == 0 ? it.Text + " E: aufziehen" : "E: Stahltür schließen") : it.State == 0 ? "E: Tür öffnen" : "E: Tür schließen",
            IKind.Carpet => it.Text + " E: Teppich zurückschlagen",
            IKind.Hatch => it.State == 0 ? "E: Luke öffnen" : "E: Luke schließen",
            IKind.Shelf => it.State == 0 ? it.Text + " E: Regal verschieben" : "E: Regal zurückschieben",
            IKind.Boards => it.Text + " E: Bretter entfernen",
            IKind.Grate => it.Text + " E: Gitter öffnen",
            IKind.Switch => it.State == 1 ? "Stromverteiler: Strom ein" : _player.Inv.Count("sicherung") > 0 ? "E: Sicherung einsetzen und Strom einschalten" : "Stromverteiler: Sicherung fehlt",
            IKind.SecDoor => !power ? "Sicherheitstür. Ohne Strom bewegt sie sich nicht." : it.State == 0 ? "E: Sicherheitstür öffnen" : "E: Sicherheitstür schließen",
            IKind.Note => "E: Notiz lesen",
            IKind.Station when _stations[it.Tag].Kind == StationKind.Lagerkiste => $"E: {_boxes.StorageName(it.Tag)} öffnen",
            IKind.Station => $"E: {it.Text} benutzen" + (_stations[it.Tag].Output.Count > 0 ? " · Ausgabe abholen" : _stations[it.Tag].Queue.Count > 0 ? " · arbeitet" : ""),
            IKind.Vending => _vend[it.Tag].Broken ? $"{it.Text} – aufgebrochen, leer" : $"E: {it.Text} – kaufen",
            IKind.Trader => Trade.IsOpen(_clock.GameMinutes) ? $"E: {it.Text} – handeln" + (_quests.Active >= 0 && _w.Quests[_quests.Active].Trader == it.Tag && _quests.Stage == QuestLog.Ready ? " · Auftrag abgeben" : "") : $"{it.Text} – geschlossen (geöffnet {Trader.OpenHour}–{Trader.CloseHour} Uhr)",
            IKind.Board => $"E: {it.Text} lesen" + (_quests.Active >= 0 && _w.Quests[_quests.Active].Settlement == it.Tag && _quests.Stage == QuestLog.Ready ? " · Auftrag abgeben" : ""),
            IKind.Cargo => _quests.Active == it.Tag ? $"E: {Cap(it.Text)} an dich nehmen" : "Ein verschnürtes Bündel mit Namensschild. Es gehört jemandem.",
            IKind.Device => it.State == 1 ? $"{Cap(it.Text)}: läuft wieder" : _quests.Active == it.Tag ? (HasNeeds(_w.Quests[it.Tag]) ? $"E: {Cap(it.Text)} reparieren" : $"{Cap(it.Text)}: es fehlen {NeedsText(_w.Quests[it.Tag])}") : $"{Cap(it.Text)}, defekt",
            _ => it.Text,
        };
    }

    private void Interact(Interactable it)
    {
        if (it == null || it.State == Interactable.Destroyed) return;
        if (it.Anim != null)
        {
            if (it.Anim.IsPlaying() && !it.Cranking) return;   // Tor läuft noch
            if (it.State == 1 && !it.Cranking && Blocking(it)) { _hud.Message("Du stehst im Weg.", _now, 2); return; }
            var hint = _iw.Bedienen(it);
            if (hint != null) _hud.Message(hint, _now, 3);
            else _player.Noise(6f, 0.4f);
            return;
        }
        switch (it.Kind)
        {
            case IKind.Door or IKind.Hatch:
                if (it.State == 1 && Blocking(it)) { _hud.Message("Du stehst im Weg.", _now, 2); return; }
                _iw.SetState(it, it.State == 0 ? 1 : 0);
                _player.Noise(6f, 0.4f);
                if (it.State == 1) OnOpened(it);
                break;
            case IKind.Carpet:
                _iw.SetState(it, 1);
                _hud.Message("Unter dem Teppich: eine Stahlluke im Boden!", _now, 5);
                break;
            case IKind.Shelf:
                if (!_player.Surv.UseStamina(15f)) { _hud.Message("Zu erschöpft, um das Regal zu bewegen.", _now, 3); return; }
                _iw.SetState(it, it.State == 0 ? 1 : 0);
                _player.Noise(14f, 1f);
                if (it.State == 1) _hud.Message("Hinter dem Regal: eine Luke im Boden.", _now, 5);
                break;
            case IKind.Boards:
                _iw.SetState(it, 1);
                _player.Inv.Add("holz", 2);
                _player.Noise(10f, 0.8f);
                _hud.Message("Unter den Brettern führt ein Schacht mit Leiter in die Tiefe. (+2 Holz)", _now, 5);
                OnOpened(it);
                break;
            case IKind.Grate:
                _iw.SetState(it, 1);
                _player.Noise(10f, 0.8f);
                _hud.Message("Im Brunnen führt eine Leiter hinab. Kein Wasser, nur kühle Luft.", _now, 5);
                OnOpened(it);
                break;
            case IKind.Switch:
                if (it.State == 1) return;
                if (!_player.Inv.Take("sicherung")) { _hud.Message("Im Verteiler fehlt eine Sicherung. Vielleicht liegt eine in einem der Räume.", _now, 4); return; }
                _iw.SetState(it, 1);
                _player.Noise(20f, 2f);
                _hud.Message("Der Generator springt an. Licht! Die Sicherheitstür hat jetzt Strom.", _now, 6);
                break;
            case IKind.SecDoor:
                if (it.Bunker < 0 || !_iw.Powered.Contains(it.Bunker)) { _hud.Message("Ohne Strom bewegt sich die Sicherheitstür nicht.", _now, 3); return; }
                if (it.State == 1 && Blocking(it)) { _hud.Message("Du stehst im Weg.", _now, 2); return; }
                _iw.SetState(it, it.State == 0 ? 1 : 0);
                SyncLocks();
                _player.Noise(12f, 1f);
                break;
            case IKind.Board:
                OpenBoard(it.Tag);
                break;
            case IKind.Station:
                if (_stations[it.Tag].Kind == StationKind.Lagerkiste) OpenContainerWindow(-1, it.Tag); else OpenCraftWindow(it.Tag);
                break;
            case IKind.Vending:
                OpenVending(it.Tag);
                break;
            case IKind.Trader:
                if (!Trade.IsOpen(_clock.GameMinutes)) { _hud.Message($"Geschlossen. Der Handelsposten öffnet um {Trader.OpenHour} Uhr.", _now, 4); return; }
                OpenTradeWindow(it.Tag);
                break;
            case IKind.Cargo:
                if (_quests.Active != it.Tag) { _hud.Message("Auf dem Schild steht ein Name. Am Aushang im Ort sucht vielleicht jemand danach.", _now, 5); return; }
                _iw.SetState(it, 1);
                _player.Inv.Add("auftragsgut", 1);
                _quests.Stage = QuestLog.Carried;
                UpdateQuest(_player.GlobalPosition);
                _hud.Message($"{Cap(it.Text)} eingesteckt (2,5 kg). {ReturnText(_w.Quests[it.Tag])}.", _now, 7);
                break;
            case IKind.Device:
                if (it.State == 1) return;
                var dq = _w.Quests[it.Tag];
                if (_quests.Active != it.Tag) { _hud.Message($"{Cap(it.Text)} ist kaputt. Am Aushang im Ort sucht vielleicht jemand Hilfe dafür.", _now, 5); return; }
                if (!HasNeeds(dq)) { _hud.Message($"Für die Reparatur fehlen {NeedsText(dq)}.", _now, 5); return; }
                if (!_player.Surv.UseStamina(20f)) { _hud.Message("Zu erschöpft zum Schrauben.", _now, 3); return; }
                foreach (var (id, n) in dq.Needs) _player.Inv.Take(id, n);
                _iw.SetState(it, 1);
                _player.Noise(25f, 2f);
                _hud.Message($"{Cap(it.Text)} läuft wieder. Das war laut, sieh dich um.", _now, 6);
                UpdateQuest(_player.GlobalPosition);
                break;
            case IKind.Note:
                if (it.State == 0) _iw.SetState(it, 2);
                _hud.Message(it.Text, _now, 12);
                break;
            default:
                if (it.Text != null) _hud.Message(it.Text, _now, 6);
                break;
        }
    }

    /// <summary>Würde das Schließen die Figur einklemmen?</summary>
    private bool Blocking(Interactable it)
    {
        var p = _player.GlobalPosition;
        if (it.Anim != null)   // Tor/Tür als Modell: steht der Spieler im Torbereich (Maße des Modells + 0,5 m), schließt es nicht
        {
            var loc = it.Pivot.ToLocal(p) - it.AnimCenter; var h = it.AnimSize * 0.5f;
            return MathF.Abs(loc.X) < h.X + 0.5f && MathF.Abs(loc.Z) < h.Z + 0.5f && loc.Y > -h.Y - 0.2f && loc.Y < h.Y + 0.2f;
        }
        var closed = it.BasePos + (it.Kind == IKind.Door ? new Basis(Vector3.Up, it.BaseYaw) * it.Body.Position : Vector3.Zero);
        var d = new Vector2(p.X - closed.X, p.Z - closed.Z).Length();
        return d < (it.Kind == IKind.Hatch ? 0.95f : 0.9f) && p.Y < closed.Y + 1.0f && p.Y > closed.Y - 2.4f;
    }

    /// <summary>Bunkerbewohner beim ersten Annähern erzeugen (Stufe 1: selten, 2: wenige, 3: mittlere Dichte). Danach bleiben sie im Spielstand.</summary>
    private void PopulateBunkers(Vector3 p)
    {
        foreach (var b in _w.Bunkers)
        {
            if (_bunkersPopulated.Contains(b.Id)) continue;
            if (new Vector2(p.X, p.Z).DistanceTo(b.Shaft) > 90f) continue;
            _bunkersPopulated.Add(b.Id);
            var rnd = new Random((int)(Rng.Mix(_w.SeedHash, (ulong)b.Id + 31337) & 0x7FFFFFFF));
            int n = b.Tier switch { 0 => rnd.Next(0, 3), 1 => rnd.Next(0, 2), 2 => rnd.Next(1, 4), 3 => rnd.Next(6, 11), 4 => rnd.Next(7, 13), _ => rnd.Next(8, 15) };
            var rooms = Enumerable.Range(0, b.Rooms.Count).Where(k => !b.Rooms[k].Corridor && k != b.SecretRoom && (k != 0 || b.Rooms.Count == 1)).ToList();
            for (int k = 0; k < n && rooms.Count > 0; k++) _sim.SpawnInBunker(b, rooms[rnd.Next(rooms.Count)], rnd);
        }
    }

    private void SyncLocks()
    {
        foreach (var it in _iw.All)
            if (it.Kind == IKind.SecDoor && it.Bunker >= 0) _w.Bunkers[it.Bunker].LockOpen = it.State != 0;
    }

    private void OnOpened(Interactable it)
    {
        if (it.Bunker < 0 || it.Bunker >= _w.Bunkers.Count) return;
        if (it.Kind is IKind.Hatch or IKind.Boards or IKind.Grate or IKind.Door)
        {
            var bk = _w.Bunkers[it.Bunker];
            if (bk.Tier > 0 && _bunkersFound.Add(bk.Id)) _hud.Message($"Zugang gefunden: Stufe {bk.Tier} · {bk.TierName}", _now, 6);
        }
    }

    // ------------------------------------------------------------------ Aufträge (Kapitel 09)

    private static string Cap(string t) => string.IsNullOrEmpty(t) ? t : char.ToUpper(t[0]) + t[1..];

    private QuestFacts FactsFor(QuestDef q)
    {
        int alive = 0;
        if (q.AtBuilding) { for (int i = 0; i < ZombieSim.Capacity; i++) if (_sim.State[i] != ZState.Free && _sim.QuestMark[i] != 0) alive++; }
        else if (q.Bunker >= 0) { for (int i = 0; i < ZombieSim.Capacity; i++) if (_sim.State[i] != ZState.Free && _sim.BunkerId[i] == q.Bunker) alive++; }
        return new QuestFacts
        {
            Found = q.Bunker >= 0 && _bunkersFound.Contains(q.Bunker),
            Populated = q.AtBuilding ? (q.Count == 0 || _quests.Spawned) : q.Bunker >= 0 && _bunkersPopulated.Contains(q.Bunker),
            Powered = q.Bunker >= 0 && _iw.Powered.Contains(q.Bunker),
            Carrying = _player.Inv.Count("auftragsgut") > 0, Alive = alive,
            HasItems = q.Item != null && _player.Inv.Count(q.Item) >= q.Count,
            Repaired = q.Type == QuestType.Reparieren && _iw.All.Any(i => i.Kind == IKind.Device && i.Tag == q.Id && i.State == 1),
        };
    }

    private bool HasNeeds(QuestDef q) => q.Needs == null || q.Needs.All(x => _player.Inv.Count(x.id) >= x.n);
    private string NeedsText(QuestDef q) => q.Needs == null ? "" : string.Join(", ", q.Needs.Where(x => _player.Inv.Count(x.id) < x.n).Select(x => $"{x.n - _player.Inv.Count(x.id)} × {Inventory.Defs[x.id].Name}"));

    /// <summary>Verteidigen: Zeit am Ziel zählen, Wellen aus allen Richtungen schicken.</summary>
    private void TickDefend(QuestDef q, Vector2 me)
    {
        if (_quests.Stage == QuestLog.Ready) return;
        if (me.DistanceTo(q.TargetPos) > 25f) return;
        _quests.Progress += 1f;
        if (_quests.Progress < _questWave) return;
        _questWave = _quests.Progress + 15f;
        var rnd = new Random((int)(Rng.Mix(_w.SeedHash, (ulong)(q.Id * 1000 + (int)_quests.Progress)) & 0x7FFFFFFF));
        int n = 1 + q.Tier, made = 0;
        float tough = QuestGen.Toughness[Math.Clamp(q.Tier, 1, QuestGen.MaxTier)];
        for (int k = 0; k < n * 4 && made < n; k++)
        {
            float a = (float)(rnd.NextDouble() * Math.Tau), r = 50f + (float)rnd.NextDouble() * 10f;
            float x = q.TargetPos.X + MathF.Cos(a) * r, z = q.TargetPos.Y + MathF.Sin(a) * r;
            if (_w.Obstacles.Inside(x, z, 0.4f)) continue;
            int i = _sim.Spawn(x, z, rnd, ZState.Investigate);
            if (i < 0) break;
            _sim.TX[i] = q.TargetPos.X; _sim.TZ[i] = q.TargetPos.Y; _sim.Timer[i] = 60f;
            _sim.Hp[i] = 100f * tough;
            _sim.QuestMark[i] = 1;
            made++;
        }
        if (made > 0) _hud.Message($"Eine Welle kommt: {made} Befallene!", _now, 3);
    }

    /// <summary>Erkunden: Wegpunkte im Umkreis von 35 m abhaken.</summary>
    private void TickScout(QuestDef q, Vector2 me)
    {
        for (int k = 0; k < q.Waypoints.Length; k++)
        {
            if ((_quests.Visited & (1 << k)) != 0) continue;
            var st = _w.Settlements[q.Waypoints[k]];
            if (me.DistanceTo(st.Pos) > 35f) continue;
            _quests.Visited |= 1 << k;
            _hud.Message($"{st.Name} erkundet ({System.Numerics.BitOperations.PopCount((uint)_quests.Visited)}/{q.Waypoints.Length}).", _now, 5);
        }
    }

    private int NextWaypoint(QuestDef q, Vector2 me)
    {
        int best = -1; float bd = float.MaxValue;
        for (int k = 0; k < q.Waypoints.Length; k++)
        {
            if ((_quests.Visited & (1 << k)) != 0) continue;
            float d = me.DistanceTo(_w.Settlements[q.Waypoints[k]].Pos);
            if (d < bd) { bd = d; best = k; }
        }
        return best;
    }

    private string TimeLeft(QuestDef q)
    {
        if (q.TimeLimit <= 0) return null;
        double left = _quests.Active == q.Id ? _quests.AcceptedHours + q.TimeLimit - _clock.TotalHours : q.TimeLimit;
        int h = (int)Math.Max(0, left), m = (int)Math.Max(0, (left - h) * 60);
        return $"{h}:{m:00} h";
    }

    /// <summary>Befallene am Zielgebäude erst beim Annähern erzeugen (Stufe bestimmt Anzahl und Zähigkeit).</summary>
    private void SpawnQuestGuards(QuestDef q)
    {
        var bd = _w.Settlements[q.TargetSettlement].Buildings[q.TargetBuilding];
        var rnd = new Random((int)(Rng.Mix(_w.SeedHash, (ulong)q.Id + 777) & 0x7FFFFFFF));
        int made = 0;
        for (int k = 0; k < q.Count * 4 && made < q.Count; k++)
        {
            float a = (float)(rnd.NextDouble() * Math.Tau), r = MathF.Max(bd.Size.X, bd.Size.Y) * 0.5f + 2f + (float)rnd.NextDouble() * 7f;
            float x = bd.Center.X + MathF.Cos(a) * r, z = bd.Center.Y + MathF.Sin(a) * r;
            if (_w.Obstacles.Inside(x, z, 0.4f)) continue;
            int i = _sim.Spawn(x, z, rnd, ZState.Idle);
            if (i < 0) break;
            float tough = QuestGen.Toughness[Math.Clamp(q.Tier, 1, QuestGen.MaxTier)];
            _sim.Hp[i] = 100f * tough; _sim.Scale[i] *= 0.95f + 0.1f * tough;
            _sim.QuestMark[i] = 1;
            made++;
        }
        _quests.Spawned = true;
        if (made < q.Count) GD.PushWarning($"Auftrag {q.Id}: nur {made}/{q.Count} Gegner erzeugt");
        _hud.Message($"Um {QuestGen.KindName(bd.Kind)} treiben sich {made} Befallene herum (Stufe {q.Tier}: {QuestGen.TierNames[q.Tier]}).", _now, 6);
    }

    private void ClearQuestMarks() { for (int i = 0; i < ZombieSim.Capacity; i++) _sim.QuestMark[i] = 0; }

    /// <summary>Stand prüfen und Zielzeile setzen (Teilziele mit Richtung und Entfernung).</summary>
    private void UpdateQuest(Vector3 p)
    {
        if (_quests.Active < 0) { _hud.SetQuest(null); return; }
        var q = _w.Quests[_quests.Active];
        var me = new Vector2(p.X, p.Z);
        if (_quests.Expired(q, _clock.TotalHours))
        {
            _quests.Abandon(q);
            ClearQuestMarks();
            if (q.Type == QuestType.Bergen) _player.Inv.Take("auftragsgut");
            _hud.Message($"Zu spät: {q.Title} ist gescheitert. {q.Giver} hat nicht länger gewartet.", _now, 8);
            _hud.SetQuest(null);
            return;
        }
        if (q.Type == QuestType.Verteidigen) TickDefend(q, me);
        if (q.Type == QuestType.Erkunden) TickScout(q, me);
        if (q.AtBuilding && q.Count > 0 && !_quests.Spawned && me.DistanceTo(q.TargetPos) < 140f) SpawnQuestGuards(q);
        var f = FactsFor(q);
        if (_quests.Evaluate(q, f)) _hud.Message($"Auftrag erfüllt: {q.Title}. {ReturnText(q)}.", _now, 8);
        var home = ReturnPos(q);
        string goal; Vector2 target = q.TargetPos; bool vague = false;
        if (_quests.Stage == QuestLog.Ready) { goal = q.Trader >= 0 ? "zurück zum Händler" : "zurück zum Aushang"; target = home; }
        else
        {
            switch (q.Type)
            {
                case QuestType.Suche: goal = "Zugang finden"; vague = true; break;
                case QuestType.Raeumen when q.AtBuilding: goal = _quests.Spawned ? $"noch {f.Alive} von {q.Count} Befallenen" : $"zu {QuestGen.KindName(_w.Settlements[q.TargetSettlement].Buildings[q.TargetBuilding].Kind)}"; break;
                case QuestType.Raeumen: goal = f.Populated && _w.BunkerAt(p)?.Id == q.Bunker ? $"noch {f.Alive} Befallene in der Anlage" : "Anlage aufsuchen und räumen"; break;
                case QuestType.Bergen: goal = _quests.Stage == QuestLog.Carried ? "Auftragsgut zurückholen (Rucksack an der Todesstelle)" : $"{q.Cargo} finden" + (q.AtBuilding && _quests.Spawned && f.Alive > 0 ? $" · {f.Alive} Wächter" : ""); break;
                case QuestType.Liefern: goal = $"{Inventory.Defs[q.Item].Name} sammeln ({_player.Inv.Count(q.Item)}/{q.Count})"; target = home; break;
                case QuestType.Verteidigen:
                    goal = me.DistanceTo(q.TargetPos) <= 25f ? $"Stellung halten {_quests.Progress:0}/{q.Hold:0} s" : $"zu {q.Place} (im Umkreis von 25 m bleiben)"; break;
                case QuestType.Erkunden:
                {
                    int k = NextWaypoint(q, me);
                    int seen = System.Numerics.BitOperations.PopCount((uint)_quests.Visited);
                    if (k >= 0) { var st = _w.Settlements[q.Waypoints[k]]; target = st.Pos; goal = $"{st.Name} erkunden ({seen}/{q.Waypoints.Length})"; }
                    else goal = "alles erkundet";
                    break;
                }
                case QuestType.Reparieren:
                    goal = HasNeeds(q) ? $"{q.Device} reparieren" : $"Teile besorgen: {NeedsText(q)}";
                    if (q.Count > 0 && _quests.Spawned && f.Alive > 0) goal += $" · {f.Alive} Befallene";
                    break;
                case QuestType.Strom: goal = "Strom wiederherstellen"; break;
                default: goal = "Auftrag erledigen"; break;
            }
            if (q.Combo && _quests.Stage == QuestLog.Running) goal = (q.Bunker >= 0 && _iw.Powered.Contains(q.Bunker) ? "Sicherheitstür öffnen, " : "Strom herstellen, dann ") + goal;
        }
        var tl = TimeLeft(q);
        if (tl != null && _quests.Stage != QuestLog.Ready) goal += $" · noch {tl}";
        string dir = QuestGen.Direction(me, target, out float dist);
        string where = vague ? (dist < 120 ? "Suchgebiet erreicht" : $"Suchgebiet etwa {MathF.Round(dist / 50) * 50:0} m {dir}") : dist < 15 ? "hier" : $"{dist:0} m {dir}";
        _hud.SetQuest($"Auftrag (Stufe {q.Tier}): {q.Title} · {goal} · {where}");
    }

    private void OpenBoard(int si) => OpenQuestWindow(si, -1);

    private List<TraderState> _traders = new();
    private List<VendState> _vend = new();

    // ------------------------------------------------------------------ Herstellung (Kapitel 08)

    // ------------------------------------------------------------------ Bauen (Kapitel 04)

    private void SetBuildMode(bool on)
    {
        _buildMode = on;
        _player.BuildMode = on;
        if (_ghost == null)
        {
            _ghostOk = new StandardMaterial3D { AlbedoColor = new Color(0.4f, 0.9f, 0.45f, 0.35f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
            _ghostBad = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.3f, 0.25f, 0.35f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
            _ghost = new MeshInstance3D { Mesh = new BoxMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _worldRoot.AddChild(_ghost);
        }
        _ghost.Visible = on;
        _hud.Message(on ? "Baumodus: Linksklick setzen · Q Form · T Material · R drehen · X Rückbau · G reparieren · B beenden" : "Baumodus beendet.", _now, on ? 6 : 2);
    }

    private Godot.Collections.Dictionary RayFromCam(float len)
    {
        var cam = _player.Cam;
        var from = cam.GlobalPosition;
        return Ray(from, from - cam.GlobalTransform.Basis.Z * len);
    }

    /// <summary>Eigenes Bauteil unter dem Fadenkreuz (Index in BaseBuilder.Recs) oder -1.</summary>
    private int LookBuildRec()
    {
        var r = RayFromCam(5f);
        if (r.Count == 0 || r["collider"].AsGodotObject() is not StaticBody3D body || !body.HasMeta("structure")) return -1;
        if (body.GetMeta("structure").AsInt32() != _build.St.Id) return -1;
        int pid = _build.St.PieceFromHit(r);
        return pid < 0 ? -1 : _build.RecOfPiece(pid);
    }

    private bool GroundedAt((int x, int y, int z) c)
    {
        float cx = (c.x + 0.5f) * BaseBuilder.Cell, cz = (c.z + 0.5f) * BaseBuilder.Cell, by = c.y * BaseBuilder.Cell;
        float h = _w.Height(cx, cz);
        if (h >= by - 0.6f && h <= by + 0.95f) return true;
        // auf einem Gebäude der Welt (Boden, Mauer, Dach)
        var r = Ray(new Vector3(cx, by + 0.05f, cz), new Vector3(cx, by - 0.6f, cz));
        return r.Count > 0 && r["collider"].AsGodotObject() is Node n && n.HasMeta("structure") && n.GetMeta("structure").AsInt32() != _build.St.Id;
    }

    private void UpdateBuildTarget()
    {
        var r = RayFromCam(5f);
        Vector3 target;
        if (r.Count > 0) target = (Vector3)r["position"] + (Vector3)r["normal"] * 0.5f * BaseBuilder.Cell;
        else { var cam = _player.Cam; target = cam.GlobalPosition - cam.GlobalTransform.Basis.Z * 3.5f; }
        _bCell = BaseBuilder.CellOf(target);
        _bGrounded = GroundedAt(_bCell);
        _bWhy = null;
        var pp = _player.GlobalPosition;
        var feet = BaseBuilder.CellOf(pp + new Vector3(0, 0.2f, 0)); var head = BaseBuilder.CellOf(pp + new Vector3(0, 1.5f, 0));
        if (_bDoor != null && BuildDoors.Find(_bDoor) is { } bd)
        {
            // ohne Zuteilung je Bild (Ober-QS P2-2): Zellbereich rechnerisch statt Liste
            var (clo, chi) = BuildDoors.Bounds(bd, _bCell, _bRot & 3);
            _bWhy = BuildDoors.Covers(bd, _bCell, _bRot & 3, feet) || BuildDoors.Covers(bd, _bCell, _bRot & 3, head) ? "du stehst im Weg" : _build.CanPlaceDoor(_bCell, _bDoor, _bMat, _bRot & 3, _bGrounded, _player.Inv);
            _bValid = _bWhy == null;
            if (_ghostKey != -1) { _ghost.Mesh = new BoxMesh(); _ghostKey = -1; }
            var lo = new Vector3(clo.x, clo.y, clo.z) * BaseBuilder.Cell;
            var hi = new Vector3(chi.x, chi.y, chi.z) * BaseBuilder.Cell;
            ((BoxMesh)_ghost.Mesh).Size = (hi - lo) * 1.02f;
            _ghost.GlobalPosition = (lo + hi) / 2;
            _ghost.MaterialOverride = _bValid ? _ghostOk : _ghostBad;
            return;
        }
        if (_bCell == feet || _bCell == head) _bWhy = "du stehst im Weg";
        else if (_build.Occupied(_bCell)) _bWhy = "hier steht schon etwas";
        else if (_build.SpanIfPlaced(_bCell, _bMat, _bGrounded, _bShape) < 0) _bWhy = $"kein Halt (höchstens {BaseBuilder.Span(_bMat)} Felder auskragend)";
        else _bWhy = _build.Missing(_bShape, _bMat, _player.Inv);
        _bValid = _bWhy == null;
        var rec = new BuildRec { X = _bCell.x, Y = _bCell.y, Z = _bCell.z, Shape = _bShape, Rot = _bRot };
        if (BaseBuilder.IsShaped(_bShape, _bRot))
        {
            int key = (int)_bShape * 64 + _bRot;
            if (_ghostKey != key)
            {
                var mb = new MeshBuilder();
                Blocks.Mesh(mb, (int)_bShape, Vector3.Zero, _bRot, Colors.White);
                _ghost.Mesh = mb.Commit(null);
                _ghostKey = key;
            }
            var o = new Vector3(_bCell.x, _bCell.y, _bCell.z) * BaseBuilder.Cell;
            _ghost.GlobalPosition = o;
            _ghost.Scale = Vector3.One;
        }
        else
        {
            if (_ghostKey != -1) { _ghost.Mesh = new BoxMesh(); _ghostKey = -1; }
            var (c, s) = BaseBuilder.Geometry(rec);
            ((BoxMesh)_ghost.Mesh).Size = s * 1.02f;
            _ghost.GlobalPosition = c;
        }
        _ghost.MaterialOverride = _bValid ? _ghostOk : _ghostBad;
    }

    private string BuildPrompt()
    {
        string cost = string.Join(", ", BaseBuilder.Cost(_bShape, _bMat, _player.Inv).Select(x => $"{x.n} {Inventory.Defs[x.id].Name} ({_player.Inv.Count(x.id)})"));
        if (BuildDoors.Find(_bDoor) is { } cd) cost = $"{cd.Units} {Inventory.Defs[BaseBuilder.KitOf(_bMat)].Name} ({_player.Inv.Count(BaseBuilder.KitOf(_bMat))})";
        string look = "";
        int li = LookBuildRec();
        if (li >= 0)
        {
            var pc = _build.St.Pieces[_build.PieceOfRec(li)];
            var lr = _build.Recs[li];
            float load = _build.Loads().GetValueOrDefault(li);
            var up = BaseBuilder.UpgradeCost(lr.Mat);
            if (BuildDoors.Find(lr.Door) is { } ld) { look = $" · anvisiert: {ld.Name} {BaseBuilder.MatName(lr.Mat)} {pc.Hp / pc.MaxHp * 100:0} % (E {(lr.Open ? "schließen" : "öffnen")}, X Rückbau, G reparieren)"; }
            else
            look = $" · anvisiert: {BaseBuilder.ShapeName(lr.Shape)} {BaseBuilder.MatName(lr.Mat)} {pc.Hp / pc.MaxHp * 100:0} %, Last {load:0.#}/{BaseBuilder.Capacity(lr.Mat):0} (X Rückbau, G reparieren" + (up is { } u ? $", U aufwerten: {u.n} {Inventory.Defs[u.id].Name}" : "") + ")";
        }
        if (BuildDoors.Find(_bDoor) is { } pd) return $"Bauen: {pd.Name} aus {BaseBuilder.MatName(_bMat)} {"↑→↓←"[_bRot & 3]} · {cost}" + (_bValid ? " · Linksklick setzen" : $" · {_bWhy}") + look;
        return $"Bauen: {BaseBuilder.ShapeName(_bShape)} aus {BaseBuilder.MatName(_bMat)}{(_bShape == BShape.Wand ? ((_bRot & 1) == 0 ? " ═" : " ║") : BaseBuilder.IsShaped(_bShape, _bRot) ? $" {"↑→↓←"[_bRot & 3]}{LageText(_bRot)}" : "")} · {cost}" + (_bValid ? " · Linksklick setzen" : $" · {_bWhy}") + look;
    }

    private static string LageText(int rot) => (((rot >> 2) & 7) switch { 1 => " kopfüber", 2 or 3 or 4 or 5 => " gekippt", _ => "" }) + (Blocks.Mirrored(rot) ? " gespiegelt" : "");

    private void PlaceBuild()
    {
        UpdateBuildTarget();
        if (!_bValid) { _hud.Message($"Nicht möglich: {_bWhy}.", _now, 2); return; }
        var e = _bDoor != null ? _build.TryPlaceDoor(_bCell, _bDoor, _bMat, _bRot & 3, _bGrounded, _player.Inv) : _build.TryPlace(_bCell, _bShape, _bMat, _bRot, _bGrounded, _player.Inv);
        if (e != null) { _hud.Message($"Nicht möglich: {e}.", _now, 2); return; }
        _player.Noise(12f, 0.5f);
    }

    /// <summary>M2-27h: E auf eine eigene Tür, Luke oder ein Tor öffnet/schließt (nur bei Interaktion gerechnet).</summary>
    private bool ToggleOwnDoor()
    {
        // Strahl hier statt über LookBuildRec: die Stalltür braucht das getroffene Teil (Hälfte).
        // Kein neues Mitglied in Main – jedes weitere Feld/jede Methode kostet im Belegungs-Rauchtest ~0,8 KB/Bild (P-Ganz, 8.12.).
        var ray = RayFromCam(5f);
        if (ray.Count == 0 || ray["collider"].AsGodotObject() is not StaticBody3D body || !body.HasMeta("structure") || body.GetMeta("structure").AsInt32() != _build.St.Id) return false;
        int hitPiece = _build.St.PieceFromHit(ray);
        int li = hitPiece < 0 ? -1 : _build.RecOfPiece(hitPiece);
        if (li < 0 || _build.Recs[li].Door == null) return false;
        var e = _build.ToggleDoor(li, hitPiece);
        _hud.Message(e ?? (_build.Recs[li].Open ? "Geöffnet." : "Geschlossen."), _now, 1.5f);
        if (e == null) _player.Noise(6f, 0.3f);
        return true;
    }

    /// <summary>Öffnungsblock zum Bauen wählen (Formenmenü, M2-27h); null = zurück zur Form.</summary>
    public void ChooseDoor(string key, BMat m) { _bDoor = BuildDoors.Find(key)?.Key; _bMat = m; _ghostKey = -2; }

    private void BuildAction(bool dismantle)
    {
        int li = LookBuildRec();
        if (li < 0) { _hud.Message("Kein eigenes Bauteil anvisiert.", _now, 2); return; }
        if (dismantle) { bool whole = _build.Dismantle(li, _player.Inv); _hud.Message(whole ? "Zurückgebaut, das Bauteil ist wieder im Rucksack." : "Zu beschädigt: nur Bruchmaterial zurück.", _now, 3); _player.Noise(10f, 0.5f); }
        else { var e = _build.Repair(li, _player.Inv); _hud.Message(e == null ? "Repariert (+50 %)." : $"Nicht möglich: {e}.", _now, 2); }
    }

    private void UpgradeBuild()
    {
        int li = LookBuildRec();
        if (li < 0) { _hud.Message("Kein eigenes Bauteil anvisiert.", _now, 2); return; }
        var e = _build.Upgrade(li, _player.Inv);
        _hud.Message(e == null ? $"Aufgewertet: jetzt {BaseBuilder.MatName(_build.Recs[^1].Mat)}." : $"Nicht möglich: {e}.", _now, 2);
        if (e == null) _player.Noise(14f, 0.6f);
    }

    private StationState StationOf(int idx) => idx < 0 ? _hand : _stations[idx];

    private void TickCrafting(float minutes)
    {
        foreach (var o in Craft.Tick(_hand, minutes, _player.Inv))
            _hud.Message($"Fertig: {o.n} × {Inventory.Defs[o.id].Name}.", _now, 3);
        for (int i = 0; i < _stations.Count; i++)
        {
            var st = _stations[i];
            if (st.Removed || st.Queue.Count == 0) continue;
            foreach (var o in Craft.Tick(st, minutes))
            {
                var r = Craft.All.First(x => x.Out.id == o.id && x.Station == Craft.RecipeKind(st.Kind));
                if (st.Kind == StationKind.Schmiede && r.Category is "Werkzeug" or "Waffen") LearnByPractice();
            }
            UpdateStationLight(i);
        }
    }

    private void LearnByPractice()
    {
        _craftedTools++;
        if (_craftedTools >= 5 && _known.Add("schmieden")) _hud.Message("Gelernt: Schmieden. Vorschlaghämmer lassen sich jetzt herstellen.", _now, 6);
    }

    private string RecipeLine(Recipe r) => $"{string.Join(" + ", r.In.Select(x => $"{x.n} {Inventory.Defs[x.id].Name}"))} → {r.Out.n} {Inventory.Defs[r.Out.id].Name} · {r.Minutes:0} min";

    /// <summary>Herstellungsdialog: Hand (idx -1) oder aufgestellte Station.</summary>
    private string _craftFilter;
    private void OpenCraft(int idx, string note = null)
    {
        var st = StationOf(idx);
        var inv = _player.Inv;
        var sb = new System.Text.StringBuilder();
        if (note != null) sb.Append(note).Append("\n\n");
        var buttons = new List<(string, Action)>();
        if (idx < 0) { buttons.Add(("Reiter: Rucksack", () => OpenInventory())); buttons.Add(("▸ Reiter: Herstellen", () => OpenCraft(-1))); }
        if (st.Queue.Count > 0)
        {
            sb.Append("In Arbeit:\n");
            for (int k = 0; k < st.Queue.Count; k++)
            {
                var j = st.Queue[k]; var r = Craft.Find(j.Recipe); if (r == null) continue;
                sb.Append($"{k + 1}. {r.Name} × {j.Count}" + (k == 0 ? $" ({j.Done / r.Minutes * 100:0} %)" : "") + "\n");
                int kk = k;
                buttons.Add(($"Abbrechen: {r.Name} × {j.Count} (Zutaten zurück)", () => { Craft.Cancel(st, kk, inv); OpenCraft(idx, "Abgebrochen, Zutaten zurück im Gepäck."); }));
            }
        }
        if (idx >= 0)
        {
            if (st.Output.Count > 0)
            {
                sb.Append("Ausgabe: " + string.Join(", ", st.Output.Select(x => $"{x.Value} × {Inventory.Defs[x.Key].Name}")) + (st.Output.Count >= StationState.OutputSlots ? " (voll, Station wartet)" : "") + "\n");
                buttons.Insert(0, ("Ausgabe nehmen", () => { int n = Craft.Collect(st, inv); OpenCraft(idx, $"{n} Teile eingesteckt. Last {inv.Mass:0.0} kg."); }));
            }
            if (st.Kind == StationKind.Schlafplatz)
            {
                sb.Append(_bed == idx ? "Dein Wiedereinstieg nach dem Tod ist hier.\n" : "Nicht dein Wiedereinstieg.\n");
                if (_bed != idx) buttons.Add(("Hier wieder einsteigen", () => { _bed = idx; OpenCraft(idx, "Wiedereinstieg auf diesen Schlafplatz gelegt."); }));
            }
            if (st.Kind == StationKind.Werkbank)
                foreach (var (did, list) in inv.Inst.ToList())
                    foreach (var du in list.Where(x => x.Cond < 0.99f).Take(3).ToList())
                    {
                        var (cid, cn) = Craft.MaintainCost(did); string dd = did; var dref = du;
                        buttons.Add(($"[Wartung] {Inventory.Defs[did].Name} ({Inventory.QualityName(du.Q)}, {du.Cond * 100:0} %) instand setzen: {cn} {Inventory.Defs[cid].Name} ({inv.Count(cid)})", () =>
                        {
                            if (!inv.Take(cid, cn)) { OpenCraft(idx, $"Fehlt: {cn} × {Inventory.Defs[cid].Name}."); return; }
                            dref.Cond = 1f; OpenCraft(idx, $"{Inventory.Defs[dd].Name} instand gesetzt.");
                        }));
                    }
            var acc = Craft.Accepts(st.Kind);
            if (acc.Length > 0)
            {
                string stock = st.Stock.Count == 0 ? "leer" : string.Join(", ", st.Stock.Select(x => $"{x.Value} × {Inventory.Defs[x.Key].Name}"));
                if (st.Kind == StationKind.Schmiede) sb.Append($"Schmiedebestand: {stock}. Schrott und Holzkohle werden aus dem Bestand genommen.\n");
                else sb.Append($"Feuerstelle: {stock}. Brennzeit noch {Craft.FuelMinutes(st):0} min" + (st.Burn > 0 ? " (brennt)" : "") + ". Kochen braucht einen Kochtopf.\n");
                foreach (var fid in acc)
                    if (inv.Count(fid) > 0)
                    {
                        string fc = fid;
                        buttons.Insert(0, ($"Einlegen: {(Craft.FireTools.Contains(fid) ? "" : "alle ")}{Inventory.Defs[fid].Name} ({inv.Count(fid)})", () => { int n = Craft.Deposit(st, inv, fc); OpenCraft(idx, $"{n} × {Inventory.Defs[fc].Name} eingelegt."); }));
                        // Beta-Hinweis: nicht immer alles einlegen müssen (Holz wird auch als Zutat gebraucht)
                        if (!Craft.FireTools.Contains(fid) && inv.Count(fid) > 5) buttons.Insert(0, ($"Einlegen: 5 {Inventory.Defs[fid].Name}", () => { int n = Craft.Deposit(st, inv, fc, 5); OpenCraft(idx, $"{n} × {Inventory.Defs[fc].Name} eingelegt."); }));
                    }
                if (st.Stock.Count > 0) buttons.Add(("Bestand entnehmen", () => { int n = Craft.Withdraw(st, inv); OpenCraft(idx, $"{n} Teile entnommen."); }));
            }
        }
        else
        {
            sb.Append("Herstellen aus dem Rucksack. Läuft nebenbei weiter, auch unterwegs.\n");
        }
        sb.Append($"\nGepäck {inv.Mass:0.0}/{inv.Capacity:0} kg");
        var cats = Craft.All.Where(r => r.Station == Craft.RecipeKind(st.Kind) && (r.Knowledge == null || _known.Contains(r.Knowledge))).Select(r => r.Category).Distinct().ToList();
        if (_craftFilter != null && !cats.Contains(_craftFilter)) _craftFilter = null;
        if (cats.Count > 1)
        {
            buttons.Add(((_craftFilter == null ? "▸ " : "") + "Filter: alle", () => { _craftFilter = null; OpenCraft(idx); }));
            foreach (var c in cats) { string cc = c; buttons.Add(((_craftFilter == c ? "▸ " : "") + $"Filter: {c}", () => { _craftFilter = cc; OpenCraft(idx); })); }
        }
        foreach (var r in Craft.All.Where(r => r.Station == Craft.RecipeKind(st.Kind) && (_craftFilter == null || r.Category == _craftFilter)))
        {
            var miss = Craft.Missing(r, inv, _known, 1, st);
            var rr = r;
            if (miss != null)
            {
                if (r.Knowledge != null && !_known.Contains(r.Knowledge)) continue;   // unbekannte Rezepte nur im Tagebuch
                buttons.Add(($"[{r.Category}] {r.Name}: {RecipeLine(r)} – {miss}", () => OpenCraft(idx, $"{rr.Name}: {miss}.")));
                continue;
            }
            buttons.Add(($"[{r.Category}] {r.Name}: {RecipeLine(r)}", () => { var e = Craft.Enqueue(st, rr, inv, _known); OpenCraft(idx, e == null ? $"Eingereiht: {rr.Name}." : $"Nicht möglich: {e}."); }));
            if (Craft.Missing(r, inv, _known, 5, st) == null)
                buttons.Add(($"   … × 5", () => { var e = Craft.Enqueue(st, rr, inv, _known, 5); OpenCraft(idx, e == null ? $"Eingereiht: 5 × {rr.Name}." : $"Nicht möglich: {e}."); }));
        }
        if (idx >= 0 && st.Queue.Count == 0 && st.Output.Count == 0 && st.Stock.Count == 0)
            buttons.Add(("Abbauen (Bausatz zurück ins Gepäck)", () => RemoveStation(idx)));
        buttons.Add(("Schließen", CloseDialog));
        _hud.ShowDialog(idx < 0 ? "Rucksack · Herstellen" : Craft.StationName(st.Kind), sb.ToString().TrimEnd(), buttons);
        _dialogOpen = true;
        _player.Frozen = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Rucksack (Taste Tab/I): Inhalt mit Masse, Benutzen, Aufstellen, Lesen; Reiter Herstellen.</summary>
    private void OpenInventory(string note = null)
    {
        var inv = _player.Inv;
        var sb = new System.Text.StringBuilder();
        if (note != null) sb.Append(note).Append("\n\n");
        sb.Append($"Last {inv.Mass:0.0} / {inv.Capacity:0} kg" + (inv.Encumbrance > 0 ? " · überladen, du bist langsamer" : "") + "\n\n");
        foreach (var (id, n) in inv.Items.Where(kv => kv.Value > 0).OrderByDescending(kv => Inventory.Defs[kv.Key].Mass * kv.Value))
        {
            var d = Inventory.Defs[id];
            string dur = inv.Inst.TryGetValue(id, out var dl) ? " · " + string.Join(", ", dl.OrderByDescending(x => x.Q).Select(x => $"{Inventory.QualityName(x.Q)} {x.Cond * 100:0} %")) : "";
            sb.Append($"{n} × {d.Name} · {d.Mass * n:0.0} kg · {d.Use}{dur}\n");
        }
        if (inv.Items.Count == 0) sb.Append("Der Rucksack ist leer.\n");
        if (_hand.Queue.Count > 0) sb.Append($"\nIn Arbeit: {string.Join(", ", _hand.Queue.Where(j => Craft.Find(j.Recipe) != null).Select(j => $"{Craft.Find(j.Recipe).Name} × {j.Count}"))}");
        var buttons = new List<(string, Action)> { ("▸ Reiter: Rucksack", () => OpenInventory()), ("Reiter: Herstellen", () => OpenCraft(-1)) };
        sb.Append("\nSchnellleiste: " + string.Join(" · ", _player.Quick.Select((q, k) => $"{k + 1} {(q == null ? "leer" : Inventory.Defs[q].Name)}")));
        foreach (var uid in Player.Usable)
            if (inv.Count(uid) > 0) { string uc = uid; buttons.Add(($"Benutzen: {Inventory.Defs[uid].Name}" + (uid == "brunnenwasser" ? " (Ruhrgefahr)" : ""), () => { _player.Use(uc); OpenInventory(); })); }
        buttons.Add(("Schnellleiste belegen …", () => OpenQuickbar()));
        foreach (var kit in Craft.Kits.Keys)
            if (inv.Count(kit) > 0) { string kc = kit; buttons.Add(($"Aufstellen: {Inventory.Defs[kit].Name}", () => PlaceStation(kc))); }
        foreach (var (iid, _) in inv.Items)
            if (LordSurvival.Power.PowerData.DeviceName(iid) != null && Inventory.Defs.ContainsKey(iid) && !LordSurvival.Power.PowerData.D.Consumers.Any(c => c.Id == iid))
            { string dc = iid; buttons.Add(($"Aufstellen: {Inventory.Defs[iid].Name}", () => PlacePowerDevice(dc))); }
        buttons.Add(("Strom und Verteidigung in der Nähe …", () => OpenPower()));
        if (inv.Count("forschungsakte") > 0 && Craft.Knowledge.Keys.Any(k => k != "schmieden" && !_known.Contains(k)))
            buttons.Add(("Lesen: Forschungsunterlagen (Wissen)", () =>
            {
                var k = Craft.Knowledge.Keys.First(x => x != "schmieden" && !_known.Contains(x));
                inv.Take("forschungsakte", 1); _known.Add(k);
                OpenInventory($"Gelernt: {Craft.Knowledge[k].name}.");
            }));
        buttons.Add(("Schließen", CloseDialog));
        _hud.ShowDialog("Rucksack", sb.ToString().TrimEnd(), buttons);
        _dialogOpen = true;
        _player.Frozen = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Schnellleiste belegen: jeder Klick legt den nächsten benutzbaren Gegenstand auf den Platz.</summary>
    private void OpenQuickbar()
    {
        var q = _player.Quick;
        var opts = new List<string> { null }; opts.AddRange(Player.Usable);
        var buttons = new List<(string, Action)>();
        for (int k = 0; k < q.Length; k++)
        {
            int kk = k;
            string cur = q[k] == null ? "leer" : $"{Inventory.Defs[q[k]].Name} ({_player.Inv.Count(q[k])})";
            buttons.Add(($"Platz {k + 1}: {cur} – wechseln", () => { int i = opts.IndexOf(q[kk]); q[kk] = opts[(i + 1) % opts.Count]; OpenQuickbar(); }));
        }
        buttons.Add(("Zurück zum Rucksack", () => OpenInventory()));
        buttons.Add(("Schließen", CloseDialog));
        _hud.ShowDialog("Schnellleiste", "Tasten 1–9 und 0 benutzen den belegten Gegenstand. Essen nimmt Eintopf, wenn keine Konserve da ist.", buttons);
        _dialogOpen = true; _player.Frozen = true; Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Belegt eine aufgestellte Station dieses Bau-Feld? (B41-7)</summary>
    private bool StationAt((int x, int y, int z) c)
    {
        foreach (var st in _stations) if (Craft.StationCovers(st, c)) return true;
        return false;
    }

    private void PlaceStation(string kit)
    {
        var cam = _player.Cam;
        var f = -cam.GlobalTransform.Basis.Z; f.Y = 0; f = f.Normalized();
        var p = _player.GlobalPosition + f * 1.8f;
        if (_w.Obstacles.Inside(p.X, p.Z, 0.6f) && !_indoors) { OpenInventory("Hier ist kein Platz zum Aufstellen."); return; }
        float y = _indoors ? _player.GlobalPosition.Y : _w.Height(p.X, p.Z);
        // B41-7 / Maßstab M-27: Stationen stehen auf dem Feldraster und belegen ihre Grundfläche (Werkbank 2 × 1)
        // M2-29b: der Kamin rastet vorher in eine Feuerzelle ein (Zellmitte, Blick aus der Öffnung), die Zelle ist frei
        var st0 = new StationState { Kind = Craft.Kits[kit], X = p.X, Y = y, Z = p.Z, Yaw = MathF.Atan2(-f.X, -f.Z) };
        string fpNote = Fireplace.Snap(_build, st0);
        if (!Craft.StationFits(st0.Kind, st0.X, st0.Y, st0.Z, st0.Yaw, _stations, _build.Occupied, out float sx, out float sz, out float syaw))
        { OpenInventory("Hier ist kein Platz zum Aufstellen."); return; }
        if (!_player.Inv.Take(kit, 1)) return;
        var st = new StationState { Kind = st0.Kind, X = sx, Y = st0.Y, Z = sz, Yaw = syaw };
        _stations.Add(st);
        BuildStation(_stations.Count - 1);
        CloseDialog();
        if (st.Kind == StationKind.Schlafplatz) { _bed = _stations.Count - 1; _hud.Message("Schlafsack ausgelegt. Hier steigst du nach dem Tod wieder ein.", _now, 5); return; }
        _hud.Message(fpNote ?? $"{Craft.StationName(st.Kind)} aufgestellt. E zum Benutzen.", _now, fpNote != null ? 6 : 4);
    }

    /// <summary>Falle, Geschütz, Erzeuger oder Batterie als Block vor dem Spieler aufstellen (Master v19 S22, 10g; Feldraster wie Stationen).</summary>
    private void PlacePowerDevice(string id)
    {
        var f = -_player.Cam.GlobalTransform.Basis.Z; f.Y = 0; f = f.Normalized();
        var p = _player.GlobalPosition + f * 1.8f;
        float y = _indoors ? _player.GlobalPosition.Y : _w.Height(p.X, p.Z);
        var cell = BaseBuilder.CellOf(new Vector3(p.X, y + 0.05f, p.Z));
        if (_w.Obstacles.Inside(p.X, p.Z, 0.1f) && !_indoors) { OpenInventory("Hier ist kein Platz zum Aufstellen."); return; }
        float yaw = MathF.Atan2(f.X, f.Z) * 57.29578f;
        if (!_player.Inv.Take(id, 1)) return;
        string why = _power.PlaceAny(cell, id, yaw, !_indoors);
        if (why != null) { _player.Inv.Add(id, 1); OpenInventory($"Aufstellen nicht möglich: {why}."); return; }
        CloseDialog();
        _hud.Message($"{Inventory.Defs[id].Name} aufgestellt. Im Rucksack: „Strom und Verteidigung in der Nähe“.", _now, 5);
    }

    /// <summary>Bedienfenster für Anlagen im Umkreis von 6 m: Zustand, Munition einlegen/sperren, Benzin, Ein/Aus, Leitung, Abbauen.
    /// Vorläufig im Dialogstil, bis das UL-Fenster des UI-Threads kommt (docs/STROM_FALLEN_GESCHUETZE.md Abschnitt 11).</summary>
    private void OpenPower(string note = null)
    {
        var w = _power.World; var g = w.Grid; var inv = _player.Inv;
        var sb = new System.Text.StringBuilder();
        if (note != null) sb.Append(note).Append("\n\n");
        var buttons = new List<(string, Action)> { ("◂ Zurück zum Rucksack", () => OpenInventory()) };
        var near = _power.Near(_player.GlobalPosition, 6f);
        if (near.Count == 0) sb.Append("Keine Anlage im Umkreis von 6 m.");
        foreach (var (art, idx, dist) in near.Take(6))
        {
            int i = idx;
            if (art == 0)
            {
                string name = LordSurvival.Power.PowerData.DeviceName(g.DefId[i]) ?? g.DefId[i];
                string fuel = g.Kind[i] == LordSurvival.Power.PKind.Generator ? $", Benzin {g.Fuel[i]:0.0}/{g.FuelMax[i]:0}" : g.Kind[i] == LordSurvival.Power.PKind.Battery ? $", Ladung {(g.ChargeMax[i] > 0 ? g.Charge[i] / g.ChargeMax[i] * 100 : 0):0} %" : "";
                sb.Append($"{name} ({dist:0.0} m): {(g.On[i] ? "an" : "aus")}{fuel}\n");
                buttons.Add(($"{name}: {(g.On[i] ? "ausschalten" : "einschalten")}", () => { g.On[i] = !g.On[i]; OpenPower(); }));
                if (g.Kind[i] == LordSurvival.Power.PKind.Generator && inv.Count("benzin") > 0)
                    buttons.Add(($"{name}: Benzin nachfüllen", () => { int n = Math.Min(inv.Count("benzin"), (int)Math.Ceiling(g.FuelMax[i] - g.Fuel[i])); if (n > 0) { inv.Take("benzin", n); g.AddFuel(i, n); } OpenPower(); }));
                buttons.Add(($"{name}: abbauen", () => { _power.Dismantle(0, i, inv); OpenPower("Abgebaut."); }));
            }
            else if (art == 1)
            {
                var t = w.Turrets; var d = t.Def[i];
                sb.Append($"{d.Name} ({dist:0.0} m): {(g.Powered[t.Node[i]] ? "Strom" : "kein Strom")}, Munition {t.Ammo[i].Total}{(t.Locked[i] ? " eingerastet" : " nicht eingerastet")}, Haltbarkeit {t.Hp(i):0}\n");
                buttons.Add(($"{d.Name}: Munition einlegen", () => { foreach (var m in d.Ammo) { int have = inv.Count(m); if (have <= 0) continue; int rest = t.Ammo[i].Add(m, have, d.Ammo); inv.Take(m, have - rest); } OpenPower(); }));
                buttons.Add(($"{d.Name}: Munition {(t.Locked[i] ? "entsperren" : "einrasten")}", () => { t.Locked[i] = !t.Locked[i]; OpenPower(); }));
                buttons.Add(($"{d.Name}: an nächste Stromquelle anschließen", () => OpenPower(_power.ConnectNearest(t.Node[i]) ?? "Angeschlossen.")));
                buttons.Add(($"{d.Name}: abbauen", () => { _power.Dismantle(1, i, inv); OpenPower("Abgebaut."); }));
            }
            else
            {
                var t = w.Traps; var d = t.Def[i];
                bool ammo = d.Ammo != null && d.Ammo.Count > 0;
                sb.Append($"{d.Name} ({dist:0.0} m): {(d.Watt <= 0 ? "ohne Strom" : g.Powered[t.Node[i]] ? "Strom" : "kein Strom")}{(ammo ? $", Munition {t.Ammo[i].Total}" : "")}, Haltbarkeit {t.Hp(i):0}\n");
                if (ammo) buttons.Add(($"{d.Name}: Munition einlegen", () => { foreach (var m in d.Ammo) { int have = inv.Count(m); if (have <= 0) continue; int rest = t.Ammo[i].Add(m, have, d.Ammo); inv.Take(m, have - rest); } OpenPower(); }));
                if (d.Watt > 0) buttons.Add(($"{d.Name}: an nächste Stromquelle anschließen", () => OpenPower(_power.ConnectNearest(t.Node[i]) ?? "Angeschlossen.")));
                buttons.Add(($"{d.Name}: abbauen", () => { _power.Dismantle(2, i, inv); OpenPower("Abgebaut."); }));
            }
        }
        _hud.ShowDialog("Strom und Verteidigung", sb.ToString().TrimEnd(), buttons);
        _dialogOpen = true; _player.Frozen = true; Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void RemoveStation(int idx)
    {
        var st = _stations[idx];
        st.Removed = true;
        if (_bed == idx) _bed = -1;
        _player.Inv.Add(Craft.KitOf(st.Kind), 1);
        Craft.Withdraw(st, _player.Inv);
        _boxes.RemoveStorage(idx);
        if (_stationIt.Remove(idx, out var it)) it.Pivot.QueueFree();
        CloseDialog();
        _hud.Message($"{Craft.StationName(st.Kind)} abgebaut.", _now, 3);
    }

    private static StandardMaterial3D _stoneMat, _ashMat, _metalMat;
    // Lagerfeuer = 1 × 1 Block wie im Vorbild (Lord 9.12. 06:07, Maßstab M-46a): Steinkranz Ø ≤ 0,95 m (vorher 1,36 m)
    public const float FireRingR0 = 0.34f, FireStoneR0 = 0.10f, FireLogLen0 = 0.62f, FireLogTilt = 0.9f;
    // nur der Bildmodus --nur-lagerfeuer --alt setzt die alten Maße für das Vorher-Bild (1,36 m)
    private static float FireRingR = FireRingR0, FireStoneR = FireStoneR0, FireLogLen = FireLogLen0;
    /// <summary>Liegt (x, z) in der Zelle eines Lagerfeuers? (Gras ausnehmen, Bild-QS 9.12. P1)</summary>
    private bool FireCellAt(float x, float z) => FireCellIn(_stations, x, z);
    public static bool FireCellIn(List<StationState> stations, float x, float z)
    {
        foreach (var st in stations)
            if (st.Kind == StationKind.Lagerfeuer && !st.Removed && MathF.Abs(x - st.X) < 0.6f && MathF.Abs(z - st.Z) < 0.6f) return true;
        return false;
    }
    /// <summary>Größter Durchmesser des Lagerfeuers (Steinkranz oder schräge Scheite) in m.</summary>
    public static float FireDiameter() => MathF.Max(2 * (FireRingR0 + FireStoneR0), 2 * (MathF.Sin(FireLogTilt) * FireLogLen0 / 2 + 0.06f));

    private StandardMaterial3D _emberMat;
    private void BuildStation(int idx)
    {
        var st = _stations[idx];
        _stoneMat ??= new StandardMaterial3D { AlbedoColor = new Color(0.4f, 0.39f, 0.37f), Roughness = 0.95f };
        _ashMat ??= new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.11f, 0.1f), Roughness = 1f };
        _metalMat ??= new StandardMaterial3D { AlbedoColor = new Color(0.3f, 0.31f, 0.32f), Metallic = 0.7f, Roughness = 0.45f };
        var pos = new Vector3(st.X, st.Y, st.Z);
        Interactable it;
        if (st.Kind == StationKind.Kamin) it = Fireplace.Build(_worldRoot, _iw, st, _build);   // Kamin (M2-29)
        else if (st.Kind == StationKind.Lagerfeuer)
        {
            for (int q = 0; q < 4; q++) _grass?.Invalidate(st.X + ((q & 1) == 0 ? -0.6f : 0.6f), st.Z + ((q & 2) == 0 ? -0.6f : 0.6f));   // Felder ohne Gras in der Feuerzelle neu aufbauen
            it = _iw.Create(_worldRoot, IKind.Station, pos, st.Yaw, new Vector3(0, 0.12f, 0), new Vector3(0.9f, 0.24f, 0.9f), _ashMat, "Lagerfeuer");
            // Kollision bleibt der Kasten in der Zelle; sichtbar nur ein flaches Aschebett innerhalb des Steinkranzes (M-46a)
            if (it.Body.GetChildCount() > 1 && it.Body.GetChild(1) is MeshInstance3D ash)
            {
                ash.Mesh = new CylinderMesh { TopRadius = FireRingR - 0.02f, BottomRadius = FireRingR, Height = 0.05f, RadialSegments = 12, Material = _ashMat };
                ash.Position = new Vector3(0, -0.095f, 0);
            }
            for (int k = 0; k < 9; k++)
            {
                float a = k * MathF.Tau / 9f;
                it.Pivot.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = FireStoneR, Height = FireStoneR * 1.5f, RadialSegments = 6, Rings = 3, Material = _stoneMat }, Position = new Vector3(MathF.Cos(a) * FireRingR, 0.07f, MathF.Sin(a) * FireRingR) });
            }
            for (int k = 0; k < 3; k++)
                it.Pivot.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.06f, Height = FireLogLen, Material = Art.Wood }, Position = new Vector3(0, 0.22f, 0), Rotation = new Vector3(FireLogTilt, k * 2.1f, 0) });
            var light = new OmniLight3D { Name = "Glut", Position = new Vector3(0, 0.5f, 0), LightColor = new Color(1f, 0.55f, 0.25f), LightEnergy = 0f, OmniRange = 7f, ShadowEnabled = false };
            it.Pivot.AddChild(light);
            // Glutbett im Kreuz und an den Scheitenden (Bild-QS 9.12. P1: Stirnseiten nachts reinschwarz); leuchtet nur, wenn das Feuer brennt
            _emberMat ??= new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.08f, 0.03f), EmissionEnabled = true, Emission = new Color(1f, 0.35f, 0.08f), EmissionEnergyMultiplier = 2.2f, Roughness = 1f };
            var ember = new Node3D { Name = "GlutBett", Visible = false };
            ember.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.14f, Height = 0.12f, RadialSegments = 8, Rings = 3, Material = _emberMat }, Position = new Vector3(0, 0.05f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            for (int k = 0; k < 3; k++)
            {
                // unteres Scheitende: Mitte 0,22 m hoch, um FireLogTilt gekippt, halbe Länge nach unten
                var rot = new Basis(Vector3.Up, k * 2.1f) * new Basis(Vector3.Right, FireLogTilt);
                var end = new Vector3(0, 0.22f, 0) + rot * new Vector3(0, -FireLogLen / 2, 0);
                ember.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.055f, Height = 0.09f, RadialSegments = 6, Rings = 3, Material = _emberMat }, Position = end, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                var top = new Vector3(0, 0.22f, 0) + rot * new Vector3(0, FireLogLen / 2, 0);
                ember.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.05f, Height = 0.08f, RadialSegments = 6, Rings = 3, Material = _emberMat }, Position = top, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            }
            it.Pivot.AddChild(ember);
        }
        else if (st.Kind == StationKind.Schmiede)
        {
            // gemauerte Esse mit Rauchabzug, Amboss davor
            it = _iw.Create(_worldRoot, IKind.Station, pos, st.Yaw, new Vector3(0, 0.5f, -0.2f), new Vector3(1.4f, 1.0f, 1.0f), _stoneMat, "Schmiede");
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.7f, 0.12f, 0.5f), Material = _ashMat }, Position = new Vector3(0, 1.04f, -0.2f) });
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.18f, BottomRadius = 0.3f, Height = 1.6f, Material = _metalMat }, Position = new Vector3(0, 1.8f, -0.4f) });
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.55f, 0.22f, 0.25f), Material = _metalMat }, Position = new Vector3(0.95f, 0.72f, 0.4f) });
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.25f, 0.6f, 0.25f), Material = Art.Wood }, Position = new Vector3(0.95f, 0.3f, 0.4f) });
            it.Pivot.AddChild(new OmniLight3D { Name = "Glut", Position = new Vector3(0, 1.3f, 0.1f), LightColor = new Color(1f, 0.5f, 0.2f), LightEnergy = 0f, OmniRange = 6f, ShadowEnabled = false });
        }
        else if (st.Kind == StationKind.Chemie)
        {
            it = _iw.Create(_worldRoot, IKind.Station, pos, st.Yaw, new Vector3(0, 0.45f, 0), new Vector3(1.4f, 0.9f, 0.7f), _metalMat, "Chemiestation");
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.45f, 0.04f, 0.75f), Material = _ashMat }, Position = new Vector3(0, 0.92f, 0) });
            for (int k = 0; k < 3; k++)
                it.Pivot.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.09f, Height = 0.28f, Material = new StandardMaterial3D { AlbedoColor = new Color(0.6f, 0.75f, 0.7f, 0.5f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha } }, Position = new Vector3(-0.45f + k * 0.3f, 1.08f, 0.1f) });
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.4f, 0.35f, 0.3f), Material = _metalMat }, Position = new Vector3(0.45f, 1.12f, -0.1f) });
        }
        else if (st.Kind == StationKind.Schlafplatz)
        {
            it = _iw.Create(_worldRoot, IKind.Station, pos, st.Yaw, new Vector3(0, 0.06f, 0), new Vector3(0.8f, 0.12f, 2.0f), new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.3f, 0.22f), Roughness = 1f }, "Schlafplatz");
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.16f, BottomRadius = 0.16f, Height = 0.75f, Material = Art.Wood }, Position = new Vector3(0, 0.16f, -0.8f), Rotation = new Vector3(0, 0, MathF.PI / 2) });
        }
        else if (st.Kind == StationKind.Lagerkiste) it = Containers.BuildStorage(_iw, _worldRoot, pos, st.Yaw);
        else if (st.Kind == StationKind.Ballistik)
        {
            // Ballistiktisch (UL-Station für Waffen und Munition, R-W3): Platzhalter bis zum Modell, Metallplatte mit Schraubstock und Ladepresse
            it = _iw.Create(_worldRoot, IKind.Station, pos, st.Yaw, new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.9f, 0.75f), _metalMat, "Ballistiktisch");
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.65f, 0.05f, 0.8f), Material = _metalMat }, Position = new Vector3(0, 0.93f, 0) });
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.2f, 0.16f, 0.14f), Material = _metalMat }, Position = new Vector3(-0.6f, 1.04f, 0.2f) });
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.08f, Height = 0.45f, Material = _metalMat }, Position = new Vector3(0.55f, 1.18f, -0.1f) });
        }
        else if (st.Kind == StationKind.Betonmischer)
        {
            it = _iw.Create(_worldRoot, IKind.Station, pos, st.Yaw, new Vector3(0, 0.3f, 0), new Vector3(1.2f, 0.6f, 0.9f), _metalMat, "Betonmischer");
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.32f, BottomRadius = 0.5f, Height = 0.8f, Material = new StandardMaterial3D { AlbedoColor = new Color(0.62f, 0.4f, 0.12f), Metallic = 0.4f, Roughness = 0.6f } }, Position = new Vector3(0, 1.0f, 0), Rotation = new Vector3(0.6f, 0, 0) });
        }
        else
        {
            it = _iw.Create(_worldRoot, IKind.Station, pos, st.Yaw, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.9f, 0.8f), Art.Wood, "Werkbank");
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.9f, 0.06f, 0.85f), Material = Art.Wood }, Position = new Vector3(0, 0.93f, 0) });
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.2f, 0.16f, 0.14f), Material = _metalMat }, Position = new Vector3(0.75f, 1.04f, 0.25f) });   // Schraubstock
            it.Pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.8f, 0.7f, 0.04f), Material = Art.Wood }, Position = new Vector3(0, 1.3f, -0.4f) });          // Werkzeugwand
        }
        it.Tag = idx;
        _stationIt[idx] = it;
        UpdateStationLight(idx);
    }

    private void UpdateStationLight(int idx)
    {
        if (!_stationIt.TryGetValue(idx, out var it) || _stations[idx].Kind is not (StationKind.Lagerfeuer or StationKind.Schmiede or StationKind.Kamin)) return;
        var l = it.Pivot.GetNodeOrNull<OmniLight3D>("Glut");
        if (l != null) l.LightEnergy = _stations[idx].Queue.Count > 0 ? 1.6f : 0f;
        if (it.Pivot.GetNodeOrNull<Node3D>("GlutBett") is { } eb) eb.Visible = _stations[idx].Queue.Count > 0;
    }

    // ------------------------------------------------------------------ Schatzkarten und Herausforderungen (Kapitel 09)

    /// <summary>Gefundene Schatzkarten werden sofort gelesen: Versteck festlegen, Steinhaufen setzen.</summary>
    private void ReadMaps(Vector3 p)
    {
        int open = _maps.Count(x => !x.Found);
        if (!_mapsChecked)
        {
            _mapsChecked = true;   // alter Spielstand: gelesene Karten waren verbraucht, nun bleiben sie im Rucksack
            int miss = Treasure.Missing(_player.Inv.Count(Treasure.Item), open);
            if (miss > 0) _player.Inv.Add(Treasure.Item, miss);
        }
        int n = Treasure.Unread(_player.Inv.Count(Treasure.Item), open);
        for (int k = 0; k < n; k++)
        {
            var m = Treasure.Make(_w, _w.SeedHash, ++_mapSerial, new Vector2(p.X, p.Z));
            if (m == null) { _hud.Message("Die Karte ist zu verwittert, um sie zu lesen.", _now, 4); continue; }
            _maps.Add(m);
            AddMapMark(m);
            _hud.Message($"Schatzkarte gelesen: {m.Hint}.", _now, 8);
        }
    }

    private bool _mapsChecked;

    private void AddMapMark(TreasureMap m)
    {
        var mk = Treasure.Marker(_w, m);
        _worldRoot.AddChild(mk);
        _mapMarks[m.Serial] = mk;
    }

    private void UpdateTreasure(Vector3 p)
    {
        var me = new Vector2(p.X, p.Z);
        var m = _maps.Where(x => !x.Found).OrderBy(x => x.Spot.DistanceTo(me)).FirstOrDefault();
        if (m == null) { _hud.SetTreasure(null); return; }
        string dir = QuestGen.Direction(me, m.Spot, out float dist);
        int open = _maps.Count(x => !x.Found);
        string where = dist < 40 ? "Suchgebiet erreicht: Steinhaufen suchen und daneben graben" : $"etwa {MathF.Round(dist / 50f) * 50f:0} m {dir}";
        _hud.SetTreasure($"Schatzkarte{(open > 1 ? $" (1 von {open})" : "")}: {m.Hint} · {where}");
    }

    private void DigForTreasure(Vector2 at, int vi, int vj)
    {
        foreach (var m in _maps.Where(x => !x.Found))
        {
            float d = at.DistanceTo(m.Spot);
            if (d > Treasure.NearRadius) continue;
            if (d > Treasure.FindRadius) { _hud.Message("Der Boden ist hier locker aufgeschüttet.", _now, 2); return; }
            if (_w.DugDepth(vi, vj) < Treasure.Depth) { _hud.Message("Die Schaufel klingt dumpf auf etwas Hartem. Tiefer graben.", _now, 2); return; }
            m.Found = true;
            _player.Inv.Take(Treasure.Item, 1);   // die benutzte Karte verlässt den Rucksack erst mit dem Fund
            if (_mapMarks.Remove(m.Serial, out var mk)) mk.QueueFree();
            var loot = Treasure.Loot(m);
            foreach (var (k, v) in loot) _player.Inv.Add(k, v);
            _hud.Message($"Versteck ausgegraben: {string.Join(", ", loot.Select(x => $"{x.Value}× {Inventory.Defs[x.Key].Name}"))}.", _now, 8);
            _player.Noise(12f, 1f);
            UpdateTreasure(_player.GlobalPosition);
            CheckChallenges();
            return;
        }
    }

    private int ChallengeStat(string s) => s switch
    {
        "kills" => _kills, "orte" => _discovered.Count, "auftraege" => _quests.Done.Count, "schaetze" => _maps.Count(m => m.Found),
        "anlagen" => _bunkersFound.Count(id => _w.Bunkers[id].Tier > 0), "tage" => (int)(_clock.GameMinutes / 1440),
        "ruf" => _traders.Count == 0 ? 0 : _traders.Max(t => Trade.RepLevel(t.Rep)), _ => 0,
    };

    private void CheckChallenges()
    {
        foreach (var c in Challenges.Check(ChallengeStat, _challengesDone))
        {
            _challengesDone.Add(c.Id);
            _player.Inv.Add(Trade.Currency, c.Reward);
            _hud.Message($"Herausforderung geschafft: {c.Title} ({c.Target} {Challenges.StatName(c.Stat)}). +{c.Reward} Tauschmarken.", _now, 7);
        }
    }

    /// <summary>Tagebuch (Taste J): Herausforderungen mit Fortschritt, offene Schatzkarten.</summary>
    private void OpenJournal()
    {
        var sb = new System.Text.StringBuilder("Herausforderungen\n");
        foreach (var c in Challenges.All)
        {
            bool done = _challengesDone.Contains(c.Id);
            sb.Append($"{(done ? "✓" : "·")} {c.Title}: {Math.Min(ChallengeStat(c.Stat), c.Target)}/{c.Target} {Challenges.StatName(c.Stat)} · {c.Reward} Marken\n");
        }
        var open = _maps.Where(m => !m.Found).ToList();
        sb.Append($"\nSchatzkarten: {open.Count} offen, {_maps.Count(m => m.Found)} ausgegraben\n");
        foreach (var m in open) sb.Append($"· {m.Hint}\n");
        _hud.ShowDialog("Tagebuch", sb.ToString().TrimEnd(), new List<(string, Action)> { ("Schließen", CloseDialog) });
        _dialogOpen = true;
        _player.Frozen = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Automat (Kapitel 09 Handel): kaufen mit Marken, Tag und Nacht; aufbrechen mit schwerem Werkzeug ist laut.</summary>
    private void OpenVending(int id, string note = null)
    {
        var vm = _w.Vending[id];
        var st = _vend[id];
        var inv = _player.Inv;
        var sb = new System.Text.StringBuilder();
        if (note != null) sb.Append(note).Append("\n\n");
        var buttons = new List<(string, Action)>();
        if (st.Broken) sb.Append("Die Front ist aufgebogen, die Fächer sind leer.");
        else
        {
            sb.Append($"{Vending.KindName(vm.Kind)} mit Notstrom. Das Display nimmt Tauschmarken. Du hast {inv.Count(Trade.Currency)}.");
            if (!st.Stock.Any(kv => kv.Value > 0)) sb.Append("\nAlle Fächer sind leer.");
            foreach (var (iid, n) in st.Stock.Where(kv => kv.Value > 0).OrderBy(kv => Vending.Price(kv.Key)))
            {
                string idc = iid;
                buttons.Add(($"Kaufen: {Inventory.Defs[iid].Name} – {Vending.Price(iid)} Marken (noch {n})", () => { var e = Vending.Buy(st, inv, idc); OpenVending(id, e == null ? $"Klonk. {Inventory.Defs[idc].Name} liegt in der Ausgabe." : $"Nicht möglich: {e}."); }));
            }
            if (st.Stock.Any(kv => kv.Value > 0))
                buttons.Add(("Aufbrechen (schweres Werkzeug, sehr laut)", () =>
                {
                    int got = Vending.Break(st, inv);
                    if (got < 0) { OpenVending(id, "Mit bloßen Händen geht das nicht. Vorschlaghammer, Spitzhacke oder ein Rohr wären nötig."); return; }
                    _player.Noise(Vending.BreakNoise, 3f);
                    CloseDialog();
                    _hud.Message($"Aufgebrochen: {got} Teile eingesteckt. Das Scheppern war weit zu hören.", _now, 6);
                }));
        }
        buttons.Add(("Schließen", CloseDialog));
        _hud.ShowDialog(Vending.KindName(vm.Kind), sb.ToString(), buttons);
        _dialogOpen = true;
        _player.Frozen = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Abgabeort eines Auftrags: Aushang der Siedlung oder vermittelnder Händler.</summary>
    private Vector2 ReturnPos(QuestDef q)
    {
        if (q.Trader >= 0) return _w.Traders[q.Trader].P2;
        var b = _w.Boards.First(x => x.Settlement == q.Settlement);
        return new Vector2(b.Pos.X, b.Pos.Z);
    }
    private string ReturnPlace(QuestDef q) => q.Trader >= 0 ? $"{_w.Traders[q.Trader].Name}, {_w.Traders[q.Trader].Place}" : $"Aushang in {_w.Settlements[q.Settlement].Name}";
    private string ReturnText(QuestDef q) => q.Trader >= 0 ? $"Zurück zum {_w.Traders[q.Trader].Name} ({_w.Traders[q.Trader].Place})" : $"Zurück zum Aushang in {_w.Settlements[q.Settlement].Name}";

    /// <summary>Händlervermittlung: Aufträge des Handelspostens annehmen und dort abgeben. Ab Stufe 5 erst mit Ruf.</summary>
    private void OpenTraderQuests(int id) => OpenQuestWindow(-1, id);

    /// <summary>Handelsdialog (Kapitel 09 Handel): Kaufen aus dem Bestand, Verkaufen bis zur Ankaufsgrenze.</summary>
    private void OpenTrader(int id, string note = null)
    {
        var t = _w.Traders[id];
        var st = _traders[id];
        Trade.Refresh(t, st, _clock.GameMinutes, _w.SeedHash);
        var inv = _player.Inv;
        int left = Trade.DailyLimit(t) - st.BoughtToday;
        int nextDay = (st.Period + 1) * Trade.PeriodDays - Trade.DayOf(_clock.GameMinutes);
        var sb = new System.Text.StringBuilder();
        if (note != null) sb.Append(note).Append("\n\n");
        sb.Append($"{t.Name} · {t.Place} · Stufe {t.Tier}\nDu hast {inv.Count(Trade.Currency)} Tauschmarken. Heute kauft der Händler noch für {left} Marken an. ");
        sb.Append(nextDay <= 1 ? "Morgen kommt neue Ware." : $"Neue Ware in {nextDay} Tagen.");
        sb.Append("\nSchutzgebiet: Im Umkreis des Postens greifen keine Befallenen an.");
        int lvl = Trade.RepLevel(st.Rep);
        sb.Append($"\nRuf: {Trade.RepName(lvl)}" + (lvl < Trade.RepSteps.Length - 1 ? $" ({st.Rep}/{Trade.RepSteps[lvl + 1]} bis „{Trade.RepName(lvl + 1)}“)" : "") + (lvl > 0 ? $", Preise {lvl * 4} % günstiger" : ""));
        var buttons = new List<(string, Action)>();
        var act = _quests.Active >= 0 ? _w.Quests[_quests.Active] : null;
        int openQ = _w.Quests.Count(q => q.Trader == id && _quests.IsOpen(q));
        if (act != null && act.Trader == id && _quests.Stage == QuestLog.Ready) buttons.Add(("Auftrag abgeben", () => OpenTraderQuests(id)));
        else buttons.Add(($"Aufträge ({openQ} offen)", () => OpenTraderQuests(id)));
        foreach (var (iid, n) in st.Stock.Where(kv => kv.Value > 0).OrderBy(kv => Trade.SellPrice(t, kv.Key, lvl)))
        {
            string idc = iid;
            buttons.Add(($"Kaufen: {Inventory.Defs[iid].Name} – {Trade.SellPrice(t, iid, lvl)} Marken (noch {n})", () => { var e = Trade.Buy(t, st, inv, idc); OpenTrader(id, e == null ? $"Gekauft: {Inventory.Defs[idc].Name}." : $"Nicht möglich: {e}."); }));
        }
        foreach (var (iid, n) in inv.Items.Where(kv => Trade.Value.ContainsKey(kv.Key) && kv.Value > 0).OrderByDescending(kv => Trade.BuyPrice(t, kv.Key, lvl)).ToList())
        {
            string idc = iid;
            buttons.Add(($"Verkaufen: {Inventory.Defs[iid].Name} – {Trade.BuyPrice(t, iid, lvl)} Marken (du hast {n})", () => { var e = Trade.Sell(t, st, inv, idc); OpenTrader(id, e == null ? $"Verkauft: {Inventory.Defs[idc].Name}." : $"Nicht möglich: {e}."); }));
        }
        buttons.Add(("Schließen", CloseDialog));
        _hud.ShowDialog($"Handel · {t.Name}", sb.ToString(), buttons);
        _dialogOpen = true;
        _player.Frozen = true;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void CloseDialog()
    {
        CloseWindow();
        _hud.HideDialog();
        _dialogOpen = false;
        if (!_paused) { _player.Frozen = false; Input.MouseMode = Input.MouseModeEnum.Captured; }
    }

    private void AcceptQuest(QuestDef q, bool close = true)
    {
        _quests.Accept(q, _clock.TotalHours);
        _questWave = 0;
        if (close) CloseDialog();
        _hud.Message($"Auftrag angenommen: {q.Title}.", _now, 5);
        UpdateQuest(_player.GlobalPosition);
    }

    private void AbandonQuest(QuestDef q)
    {
        _quests.Abandon(q);
        ClearQuestMarks();
        if (q.Type == QuestType.Bergen) _player.Inv.Take("auftragsgut");
        _hud.Message($"Auftrag aufgegeben: {q.Title}.", _now, 4);
        _hud.SetQuest(null);
    }

    /// <summary>Erfahrung gutschreiben (R-X1); bei Stufenaufstieg kurze Meldung.</summary>
    private void GainXp(int xp)
    {
        int ups = _xp.Add(xp);
        if (ups > 0 && _hud != null) _hud.Message($"Stufe {_xp.Level} erreicht. Skillpunkte: {_xp.SkillPoints}.", _now, 5);
    }

    private string CompleteQuest(QuestDef q, Reward r, bool close = true)
    {
        if (q.Type == QuestType.Bergen && !_player.Inv.Take("auftragsgut")) { if (close) CloseDialog(); return "Das Auftragsgut fehlt im Rucksack."; }
        if (q.Type == QuestType.Liefern && !_player.Inv.Take(q.Item, q.Count)) { if (close) CloseDialog(); return $"Es fehlen {Inventory.Defs[q.Item].Name}."; }
        ClearQuestMarks();
        foreach (var (id, n) in r.Items) _player.Inv.Add(id, n);
        _quests.Complete(q, r);
        GainXp(Progression.QuestXp(q.Tier));
        if (q.Trader >= 0) _traders[q.Trader].Rep += 1 + q.Tier / 2;   // Händlerruf
        if (close) CloseDialog();
        _hud.SetQuest(null);
        _hud.Message($"Belohnung: {r.Label}. Last jetzt {_player.Inv.Mass:0.0} kg.", _now, 6);
        return null;
    }
}
