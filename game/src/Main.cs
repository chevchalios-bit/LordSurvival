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
    public const string Version = "M1-0.1.0";

    private Hud _hud;
    private WorldGen _w;
    private Node3D _worldRoot;
    private TerrainManager _terrain;
    private EnvController _env;
    private ZombieSim _sim;
    private HordeDirector _hordes;
    private Population _pop;
    private ZombieRenderer _zr;
    private Player _player;
    private SaveSystem _saves;
    private readonly WorldClock _clock = new();
    private readonly List<BuildingFactory.ContainerInfo> _containers = new();
    private readonly HashSet<int> _looted = new();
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
    private Vector2 _spawn;
    private string _place = "";
    private readonly HashSet<int> _discovered = new();

    // Durchsuchen
    private int _searchId = -1; private float _searchT; private const float SearchTime = 1.3f;

    // Messlauf
    private bool _measuring; private double _measureLeft; private readonly List<double> _measure = new();
    private string _measureName = "";
    private int _quality;
    private string _lastSaveInfo = "noch keine";
    private bool _autoQuit;
    private int _gc0, _gc1, _gc2, _prevUploads, _prevSpawned;
    private bool _prevSlow;
    private readonly Dictionary<string, int> _spikeCauses = new();
    private readonly List<(int vis, int near, int chase, int draws, int up, int queue, int gc)> _measureExtra = new(16384);
    private int _gcAtStart;

    public override void _Ready()
    {
        RegisterInput();
        var args = OS.GetCmdlineUserArgs();
        // Kapitel 10d: keine blockierenden Gen2-Sammlungen im laufenden Spiel; volle Bereinigung nur bei Ladepausen
        if (!args.Contains("--test")) System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;
        if (args.Contains("--test"))
        {
            string outDir = ProjectSettings.GlobalizePath("res://").TrimEnd('/', '\\');
            outDir = Path.GetFullPath(Path.Combine(outDir, "..", "tests", "results"));
            bool ok = Tests.TestRunner.RunAll(outDir);
            GetTree().Quit(ok ? 0 : 1);
            return;
        }

        Art.Init();
        _hud = new Hud();
        AddChild(_hud);
        _hud.Show(false);
        _hud.BtnNew.Pressed += () => StartWorld(_hud.SeedEdit.Text.Trim(), null, false);
        _hud.BtnStress.Pressed += () => StartWorld(_hud.SeedEdit.Text.Trim(), null, true);
        _hud.BtnContinue.Pressed += ContinueLast;
        _hud.BtnResume.Pressed += () => SetPaused(false);
        _hud.BtnSave.Pressed += () => SaveNow(true);
        _hud.BtnQuit.Pressed += Quit;
        _hud.BtnRespawn.Pressed += Respawn;
        RefreshMenu();
        GetTree().AutoAcceptQuit = false;
        if (args.Contains("--smoke")) RunSmoke();
        if (args.Contains("--pflichttest"))
        {
            // automatischer Pflichttest mit Grafik: Qualität Hoch, Vollbild-Auflösung des Monitors, 60 s Messung, Ergebnis schreiben, beenden
            _autoQuit = true;
            _hud.QualityOpt.Selected = 0;
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
            StartWorld("LORD-16", null, true);
        }
    }

    /// <summary>Rauchtest ohne Fenster: Welt aufbauen, Pflichttest-Szene simulieren, speichern, neu laden, beenden.</summary>
    private async void RunSmoke()
    {
        GD.Print("RAUCHTEST: Start");
        StartWorld("LORD-16", null, true);
        while (!_playing) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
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
        GD.Print($"RAUCHTEST: {_sim.Active} Zombies, nah {_sim.CountNear}, Horden {_hordes.Hordes.Count}, Chunks {_terrain.LoadedChunks}, Spieler {_player.GlobalPosition}, Gesundheit {_player.Surv.Health:0}, Sim {_simMs:0.000} ms");
        var file = _saves.Write(Snapshot(), true);
        GD.Print("RAUCHTEST: gespeichert " + file);
        var res = _saves.LoadNewest();
        int zBefore = _sim.Active;
        StartWorld(res.Data.Seed, res, false);
        while (_busy || !_playing) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        for (int f = 0; f < 30; f++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        GD.Print($"RAUCHTEST: geladen, Zombies vorher {zBefore}, nachher {_sim.Active}, Spieler {_player.GlobalPosition}");
        GD.Print("RAUCHTEST: Ende");
        GetTree().Quit(0);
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
        Key("slot1", Godot.Key.Key1); Key("slot2", Godot.Key.Key2); Key("slot3", Godot.Key.Key3); Key("slot4", Godot.Key.Key4);
        Key("menue", Godot.Key.Escape);
        Key("leistung", Godot.Key.F3);
        Key("messlauf", Godot.Key.F4);
        Key("debug_horde", Godot.Key.F6);
        Key("debug_zeit", Godot.Key.F7);
        if (!InputMap.HasAction("angriff")) InputMap.AddAction("angriff");
        InputMap.ActionAddEvent("angriff", new InputEventMouseButton { ButtonIndex = MouseButton.Left });
    }

    private string SaveRoot => ProjectSettings.GlobalizePath("user://");
    private string LastWorldFile => Path.Combine(SaveRoot, "letzte_welt.txt");

    private void RefreshMenu()
    {
        _hud.BtnResume.Visible = _playing;
        _hud.BtnSave.Visible = _playing;
        _hud.BtnContinue.Disabled = !File.Exists(LastWorldFile);
        _hud.MenuInfo.Text = $"Version {Version} · Meilenstein 1 · Verlassenes Tal vor der Ruinenstadt\nLetzte Sicherung: {_lastSaveInfo}";
    }

    // ------------------------------------------------------------------ Weltaufbau

    private void ContinueLast()
    {
        try
        {
            string folder = File.ReadAllText(LastWorldFile).Trim();
            var ss = new SaveSystem(SaveRoot, folder);
            var res = ss.LoadNewest();
            if (res.Data == null) { _hud.MenuInfo.Text = "Kein gültiger Stand gefunden. " + string.Join("; ", res.Defective); return; }
            StartWorld(res.Data.Seed, res, false);
        }
        catch (Exception e) { _hud.MenuInfo.Text = "Laden fehlgeschlagen: " + e.Message; }
    }

    private async void StartWorld(string seed, SaveSystem.LoadResult load, bool stress)
    {
        if (_busy) return;
        _busy = true;
        if (string.IsNullOrEmpty(seed)) seed = "LORD-16";
        _hud.MenuInfo.Text = $"Welt \"{seed}\" wird erzeugt …";
        _quality = _hud.QualityOpt.Selected;
        float density = _hud.DensityOpt.Selected switch { 1 => 0.5f, 2 => 0.25f, _ => 1f };
        var cfg = new WorldConfig { Seed = seed, ZombieDensity = density };
        if (load?.Data != null) cfg.Size = load.Data.WorldSize;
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
        _containers.Clear(); _looted.Clear(); _discovered.Clear(); _kills = 0;
        foreach (var s in _w.Settlements) _worldRoot.AddChild(BuildingFactory.Build(_w, s, _containers));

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

        _hordes = new HordeDirector(_w, _w.SeedHash, _clock.TotalHours);
        _sim = new ZombieSim(_w, _hordes);
        _sim.OnDied += _ => _kills++;
        _pop = new Population(_w, _sim) { Density = density };
        _zr = new ZombieRenderer();
        _zr.Init(_sim, Art.ZombieMesh());
        _worldRoot.AddChild(_zr);

        _player = new Player { Sim = _sim };
        _worldRoot.AddChild(_player);
        _player.Message = m => _hud.Message(m, _now);
        _player.WorldHalf = _w.Half;
        _player.GroundHeight = _w.Height;
        _player.OnHit = () => _hud.Hurt(0.35f);

        string folder = load?.File != null ? Path.GetFileName(Path.GetDirectoryName(load.File)) : SaveSystem.NewWorldFolder(seed);
        _saves = new SaveSystem(SaveRoot, folder);
        File.WriteAllText(LastWorldFile, folder);

        // Startpunkt: Hof nahe der Kartenmitte (Kapitel 01c: frühe Erkundung)
        var farm = _w.Settlements.Where(s => s.Type == SettlementType.Farm).OrderBy(s => s.Pos.Length()).FirstOrDefault()
                   ?? _w.Settlements.OrderBy(s => s.Pos.Length()).First();
        _spawn = farm.Pos + new Vector2(farm.Radius * 0.5f, 6);
        Vector3 start = new(_spawn.X, _w.Height(_spawn.X, _spawn.Y) + 0.3f, _spawn.Y);
        float yaw = 0, pitch = 0;

        if (load?.Data != null)
        {
            ApplySave(load.Data);
            start = new Vector3(load.Data.PX, load.Data.PY + 0.2f, load.Data.PZ);
            yaw = load.Data.Yaw; pitch = load.Data.Pitch;
            if (load.UsedFallback) _hud.Message($"Ein neuerer Stand war beschädigt ({string.Join("; ", load.Defective)}). Geladen wurde der Stand vom {DateTime.Parse(load.Data.CreatedUtc).ToLocalTime():dd.MM. HH:mm:ss}. Fortschritt seitdem kann fehlen.", _now, 15);
            if (_player.Surv.Dead) { _player.Surv.Health = 1; CallDeferred(nameof(Respawn)); }
        }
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
        _player.GlobalPosition = start;
        _player.SetLook(yaw, pitch);
        _pop.Update(start, _clock.TotalHours, _rnd);
        if (stress) SetupStressTest();

        _realPlay = load?.Data?.RealPlaySeconds ?? 0;
        _sinceSave = 0;
        _playing = true; _busy = false;
        _hud.Show(true);
        SetPaused(false);
        _hud.Message($"{farm.Name}. {_clock.Format()}. Seed \"{seed}\".", _now, 8);
        if (!stress && load == null) _hud.Message("In den Häusern stehen Kisten mit Vorräten (E). Horden kündigen sich über Geräusche an.", _now, 10);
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
            if (!_playing) return;
            bool ready = _terrain.PendingJobs == 0 && waited >= 5;
            if (ready || waited >= 45)
            {
                WriteLog("messlaeufe.txt", $"Kaltstart bis Messbeginn: {waited} s (Gelände-Warteschlange {_terrain.PendingJobs}, Chunks {_terrain.LoadedChunks})\n", true);
                StartMeasure(name);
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

    public override void _UnhandledInput(InputEvent e)
    {
        if (!_playing) return;
        if (_hud.Death.Visible) return;
        if (e.IsActionPressed("menue")) { SetPaused(!_paused); GetViewport().SetInputAsHandled(); return; }
        if (_paused) return;
        if (e is InputEventMouseButton mb && mb.Pressed && Input.MouseMode != Input.MouseModeEnum.Captured) Input.MouseMode = Input.MouseModeEnum.Captured;
        if (e.IsActionPressed("lampe")) _player.ToggleLamp();
        if (e.IsActionPressed("slot1")) _player.Consume(1);
        if (e.IsActionPressed("slot2")) _player.Consume(2);
        if (e.IsActionPressed("slot3")) _player.Consume(3);
        if (e.IsActionPressed("slot4")) _player.Consume(4);
        if (e.IsActionPressed("leistung")) _hud.PerfVisible = !_hud.PerfVisible;
        if (e.IsActionPressed("messlauf")) StartMeasure("messlauf");
        if (e.IsActionPressed("interagieren")) BeginSearch();
        if (e.IsActionPressed("debug_horde"))
        {
            HordeDirector.SampleEvent(new Rng((ulong)_rnd.NextInt64()), out int cls, out int size, out _);
            var h = _hordes.Spawn(cls, size, _clock.TotalHours, new Vector2(_player.GlobalPosition.X, _player.GlobalPosition.Z), _sim, _rnd);
            _hud.Message($"Debug: Horde {h.Id} mit {h.Size} Mitgliedern gestartet (Klasse {cls + 1}).", _now);
        }
        if (e.IsActionPressed("debug_zeit")) { _clock.Skip(60); _hud.Message("Debug: +1 Spielstunde.", _now, 3); }
    }

    private void SetPaused(bool p)
    {
        _paused = p;
        _clock.Paused = p;
        _player.Frozen = p;
        _hud.Menu.Visible = p || !_playing;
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

    public override void _PhysicsProcess(double delta)
    {
        if (!_playing || _paused) return;
        float dt = (float)delta;
        var p = _player.GlobalPosition;
        _simWatch.Restart();
        _sim.Update(dt, new ZombieSim.PlayerSense
        {
            Pos = p, NoiseRadius = _player.NoiseRadius, SightRadius = _player.SightRadius(_env.Daylight), Valid = !_player.Surv.Dead,
            Sheltered = _w.Obstacles.Inside(p.X, p.Z, -0.2f),
        }, _rnd);
        _simWatch.Stop();
        _simMs = _simMs * 0.95 + _simWatch.Elapsed.TotalMilliseconds * 0.05;
        _simMsMax = Math.Max(_simMsMax * 0.999, _simWatch.Elapsed.TotalMilliseconds);

        foreach (var a in _sim.Attacks)
        {
            if (_player.Surv.Dead) break;
            _player.Surv.Damage(a.Damage);
            _hud.Hurt(0.25f);
            if (_rnd.NextDouble() < 0.25) { _player.Surv.Add(EffectType.Bleeding, -1, "Zombiebiss"); _hud.Message("Blutung! Verband mit Taste 3.", _now, 4); }
        }
        _player.Surv.Tick(dt, _player.Sprinting, dt * _clock.GameMinutesPerRealSecond);
        if (_player.Surv.Dead) Die();
    }

    public override void _Process(double delta)
    {
        _now += delta;
        if (!_playing || _paused) return;
        float dt = (float)delta;
        _frames.Add(delta * 1000.0);
        int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
        if (_measuring && delta * 1000.0 > FrameStats.BudgetMs)
        {
            // Ursache des langsamen Bildes zuordnen (Zustand des vorherigen Bildes)
            // ohne neue Objekte, damit die Messung selbst keinen Müll für die Speicherbereinigung erzeugt
            bool any = false;
            if (g2 != _gc2) { CountCause("GC Gen2"); any = true; } else if (g1 != _gc1) { CountCause("GC Gen1"); any = true; } else if (g0 != _gc0) { CountCause("GC Gen0"); any = true; }
            if (_prevUploads > 0) { CountCause("Gelände-Upload"); any = true; }
            if (_prevSpawned > 0) { CountCause("Bevölkerung"); any = true; }
            if (_prevSlow) { CountCause("Sekunden-Takt"); any = true; }
            if (_saving) { CountCause("Speichern"); any = true; }
            if (!any) CountCause("ohne Zuordnung (Rendern?)");
        }
        _gc0 = g0; _gc1 = g1; _gc2 = g2;
        _prevUploads = _terrain?.LastUploads ?? 0; _prevSpawned = 0; _prevSlow = false;
        if (_measuring)
        {
            _measure.Add(delta * 1000.0);
            _measureExtra.Add((_zr.VisibleCount, _sim.CountNear, _sim.CountChasing, (int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame), _prevUploads, _terrain.PendingJobs, g0 - _gcAtStart));
            _measureLeft -= delta;
            if (_measureLeft <= 0) FinishMeasure();
        }
        _realPlay += delta; _sinceSave += delta;
        _clock.Advance(delta);

        var p = _player.GlobalPosition;
        var cam = _player.Cam;
        _tIndoor -= dt;
        if (_tIndoor <= 0) { _tIndoor = 0.1f; _indoors = Indoors(cam.GlobalPosition); }
        bool indoors = _indoors;
        _env.Tick(dt, _clock, cam.GlobalPosition, indoors);
        _terrain.UpdateAround(p, _player.Velocity);
        _zr.Refresh(cam);

        _tSlow -= dt;
        if (_tSlow <= 0)
        {
            _tSlow = 1f;
            _prevSlow = true;
            _prevSpawned = _pop.Update(p, _clock.TotalHours, _rnd);
            var h = _hordes.Update(_clock.TotalHours, p, _sim, _rnd);
            if (h != null) GD.Print($"Horde {h.Id}: {h.Size} Mitglieder, Route {h.Length:0} m");
            var wmsg = _env.UpdateWeather(_clock.TotalHours);
            if (wmsg != null) _hud.Message(wmsg, _now, 7);
            UpdatePlace(p);
        }
        _tAnnounce -= dt;
        if (_tAnnounce <= 0)
        {
            _tAnnounce = 2f;
            var msg = _hordes.CheckAnnounce(p, _sim);
            if (msg != null) _hud.Message(msg, _now, 9);
        }

        _tLook -= dt;
        if (_tLook <= 0 || _searchId >= 0) { _tLook = 0.1f; _prompt = UpdateSearch(_searchId >= 0 ? dt : 0.1f); }
        string prompt = _prompt;
        _tHud -= dt;
        if (_tHud <= 0)
        {
            _tHud = 0.1f;
            float yaw = -_player.Yaw;
            float deg = (yaw * 180f / MathF.PI % 360 + 360) % 360;
            string compass = $"{Compass.Abbr(yaw)}  {deg:000}°";
            string weather = EnvController.WeatherName(_env.Weather) + (_env.Wetness > 0.3f ? ", nasser Boden" : "");
            _hud.UpdateHud(_now, 0.1f, _player, $"{_clock.Format()} · {weather}", _place, compass, _env.WarningText, prompt, _searchId >= 0 ? _searchT / SearchTime : 0);
        }
        _tPerf -= dt;
        if (_tPerf <= 0) { _tPerf = 0.25f; UpdatePerf(); }

        if (_sinceSave >= 300) SaveNow(false);
    }

    private bool Indoors(Vector3 cam)
    {
        var q = PhysicsRayQueryParameters3D.Create(cam, cam + Vector3.Up * 12f);
        q.Exclude = new Godot.Collections.Array<Rid> { _player.GetRid() };
        return GetWorld3D().DirectSpaceState.IntersectRay(q).Count > 0;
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
        var q = PhysicsRayQueryParameters3D.Create(from, from - cam.GlobalTransform.Basis.Z * 2.6f);
        q.Exclude = new Godot.Collections.Array<Rid> { _player.GetRid() };
        var r = GetWorld3D().DirectSpaceState.IntersectRay(q);
        if (r.Count == 0) return -1;
        var col = r["collider"].AsGodotObject() as Node;
        at = (Vector3)r["position"];
        if (col == null) return -1;
        if (col.HasMeta("backpack")) { _lookBackpack = col; return -2; }
        return col.HasMeta("container") ? col.GetMeta("container").AsInt32() : -1;
    }

    private void BeginSearch()
    {
        int id = LookContainer(out _);
        if (id == -2) { TakeBackpack(_lookBackpack); return; }
        if (id < 0) return;
        if (_looted.Contains(id)) { _hud.Message("Schon durchsucht. Leer.", _now, 3); return; }
        _searchId = id; _searchT = 0;
    }

    private string UpdateSearch(float dt)
    {
        int look = LookContainer(out _);
        if (_searchId >= 0)
        {
            if (look != _searchId) { _searchId = -1; return "Durchsuchen abgebrochen"; }
            _searchT += dt;
            if (_searchT >= SearchTime)
            {
                var info = _containers[_searchId];
                var loot = Inventory.RollLoot(info.Seed, info.Table);
                _looted.Add(_searchId);
                _searchId = -1;
                if (loot.Count == 0) { _hud.Message("Nichts Brauchbares.", _now, 3); return null; }
                float before = _player.Inv.Mass;
                var parts = new List<string>();
                foreach (var (k, v) in loot) { _player.Inv.Add(k, v); parts.Add($"{v}× {Inventory.Defs[k].Name}"); }
                _hud.Message($"Gefunden: {string.Join(", ", parts)}. Last {before:0.0} → {_player.Inv.Mass:0.0} kg (Tragfähigkeit {_player.Inv.Capacity:0} kg).", _now, 6);
                _player.Noise(5f, 0.5f);
            }
            return "Durchsuchen …";
        }
        if (look == -2) return "E: Rucksack aufnehmen";
        if (look >= 0) return _looted.Contains(look) ? "Kiste (leer)" : "E: Kiste durchsuchen";
        return null;
    }

    // ------------------------------------------------------------------ Tod

    private sealed class Backpack { public StaticBody3D Body; public Dictionary<string, int> Items; }
    private readonly List<Backpack> _backpacks = new();

    private void Die()
    {
        if (_hud.Death.Visible) return;
        _hud.Death.Visible = true;
        _hud.Menu.Visible = false;
        _hud.DeathText.Text = $"Gestorben am {_clock.Format()}.\nDein Rucksack liegt an der Todesstelle.";
        Input.MouseMode = Input.MouseModeEnum.Visible;
        _player.Frozen = true;
        _player.ResetMotion();
        // Rucksack mit Inventar an der Todesstelle (Kapitel 02 "Tod"); frühere Rucksäcke bleiben bestehen
        if (_player.Inv.Items.Count > 0)
        {
            PlaceBackpack(_player.GlobalPosition, new Dictionary<string, int>(_player.Inv.Items));
            _player.Inv.Items.Clear();
        }
    }

    private void PlaceBackpack(Vector3 pos, Dictionary<string, int> items)
    {
        var body = new StaticBody3D { Position = pos + new Vector3(0, 0.25f, 0) };
        body.SetMeta("backpack", _backpacks.Count);
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.6f, 0.5f, 0.4f) } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.6f, 0.5f, 0.4f), Material = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.18f, 0.08f), EmissionEnabled = true, Emission = new Color(0.25f, 0.05f, 0f) } } });
        _worldRoot.AddChild(body);
        _backpacks.Add(new Backpack { Body = body, Items = items });
    }

    private void TakeBackpack(Node body)
    {
        var bp = _backpacks.Find(b => b.Body == body);
        if (bp == null) return;
        foreach (var (k, v) in bp.Items) _player.Inv.Add(k, v);
        _hud.Message($"Rucksack aufgenommen. Last jetzt {_player.Inv.Mass:0.0} kg.", _now, 4);
        _backpacks.Remove(bp);
        bp.Body.QueueFree();
    }

    private void Respawn()
    {
        _hud.Death.Visible = false;
        var s = _player.Surv;
        s.Health = 60; s.Stamina = 60; s.Food = MathF.Max(s.Food, 40); s.Water = MathF.Max(s.Water, 40);
        s.Effects.Clear();
        var target = new Vector3(_spawn.X, _w.Height(_spawn.X, _spawn.Y) + 0.5f, _spawn.Y);
        _terrain.LoadBlocking(target, 80f);
        _player.ResetMotion();
        _player.GlobalPosition = target;
        _player.Frozen = false;
        _paused = false; _clock.Paused = false;
        Input.MouseMode = Input.MouseModeEnum.Captured;
        foreach (var bp in _backpacks)
        {
            var p = bp.Body.GlobalPosition;
            float d = new Vector2(p.X - _spawn.X, p.Z - _spawn.Y).Length();
            _hud.Message($"Wiedereinstieg. Rucksack {d:0} m Richtung {Compass.Name(MathF.Atan2(p.X - _spawn.X, -(p.Z - _spawn.Y)))}.", _now, 8);
        }
    }

    // ------------------------------------------------------------------ Speichern

    private SaveData Snapshot()
    {
        var d = new SaveData
        {
            Seed = _w.Cfg.Seed, WorldSize = _w.Cfg.Size, Generator = WorldConfig.GeneratorVersion,
            GameMinutes = _clock.GameMinutes, RealPlaySeconds = _realPlay,
            Weather = _env.Weather.ToString(), Wetness = _env.Wetness, NextWeatherHours = _env.NextChangeHours,
            PX = _player.GlobalPosition.X, PY = _player.GlobalPosition.Y, PZ = _player.GlobalPosition.Z, Yaw = _player.Yaw, Pitch = _player.Pitch,
            Health = _player.Surv.Health, Stamina = _player.Surv.Stamina, Food = _player.Surv.Food, Water = _player.Surv.Water,
            Inventory = new Dictionary<string, int>(_player.Inv.Items),
            LootedContainers = _looted.ToList(),
            NextHordeId = _hordes.NextId, NextHordeHours = _hordes.NextEventHours,
            Kills = _kills, SpawnX = _spawn.X, SpawnZ = _spawn.Y,
        };
        foreach (var e in _player.Surv.Effects) d.Effects.Add(((int)e.Type, e.Remaining, e.Stacks, e.Source));
        for (int i = 0; i < ZombieSim.Capacity; i++)
        {
            if (_sim.State[i] == ZState.Free) continue;
            var st = _sim.State[i] == ZState.Chase || _sim.State[i] == ZState.Investigate ? (_sim.HordeId[i] >= 0 ? ZState.Horde : ZState.Idle) : _sim.State[i];
            d.Zombies.Add(new ZombieRec
            {
                X = _sim.X[i], Z = _sim.Z[i], H = _sim.Heading[i], Hp = _sim.Hp[i], Sp = _sim.Speed[i], S = _sim.RouteS[i], Lat = _sim.Lat[i],
                HX = _sim.HomeX[i], HZ = _sim.HomeZ[i], Sc = _sim.Scale[i], St = (int)st, Hid = _sim.HordeId[i], Tint = _sim.Tint[i], Tile = _sim.Tile[i],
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
            d.Backpacks.Add(new BackpackRec { X = bpos.X, Y = bpos.Y - 0.25f, Z = bpos.Z, Items = new Dictionary<string, int>(bp.Items) });
        }
        d.WeatherTarget = _env.Target.ToString(); d.WarningText = _env.WarningText;
        return d;
    }

    private void ApplySave(SaveData d)
    {
        _clock.GameMinutes = d.GameMinutes;
        if (Enum.TryParse<WeatherKind>(d.Weather, out var wk)) { _env.Weather = wk; _env.Target = wk; }
        _env.Wetness = d.Wetness; _env.NextChangeHours = d.NextWeatherHours;
        var s = _player.Surv;
        s.Health = d.Health; s.Stamina = d.Stamina; s.Food = d.Food; s.Water = d.Water;
        s.Effects.Clear();
        foreach (var e in d.Effects) s.Effects.Add(new Effect { Type = (EffectType)e.type, Remaining = e.rem, Stacks = e.stacks, Source = e.src });
        _player.Inv.Items.Clear();
        foreach (var (k, v) in d.Inventory) if (Inventory.Defs.ContainsKey(k)) _player.Inv.Add(k, v);
        foreach (var id in d.LootedContainers) _looted.Add(id);
        _kills = d.Kills;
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
            int i = _sim.Spawn(z.X, z.Z, _rnd, (ZState)z.St, z.Hid, z.Tile);
            if (i < 0) break;
            _sim.Heading[i] = z.H; _sim.Hp[i] = z.Hp; _sim.Speed[i] = z.Sp; _sim.RouteS[i] = z.S; _sim.Lat[i] = z.Lat;
            _sim.HomeX[i] = z.HX; _sim.HomeZ[i] = z.HZ; _sim.Scale[i] = z.Sc; _sim.Tint[i] = (byte)z.Tint;
            if (z.Hid >= 0 && _hordes.Hordes.TryGetValue(z.Hid, out var h)) h.Alive++;
        }
        _pop.Tiles.Clear();
        foreach (var t in d.Tiles)
            _pop.Tiles[t.Key] = new Population.TileState { Spawned = true, Target = t.Target, Alive = t.Alive, Killed = t.Killed, Repopulated = t.Repop, LastActivityHours = t.Last };
        foreach (var bp in d.Backpacks) PlaceBackpack(new Vector3(bp.X, bp.Y, bp.Z), new Dictionary<string, int>(bp.Items));
        if (Enum.TryParse<WeatherKind>(d.WeatherTarget, out var wt)) _env.Target = wt;
        _env.WarningText = d.WarningText;
        if (d.Generator != WorldConfig.GeneratorVersion)
            _hud.Message($"Achtung: Stand stammt von Generator {d.Generator}, aktuell {WorldConfig.GeneratorVersion}. Orte und Behälter können abweichen.", _now, 15);
    }

    private bool _saving;
    private Task _saveTask;

    private void SaveNow(bool manual)
    {
        if (_saving || !_playing || _player.Surv.Dead || _hud.Death.Visible) return;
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

    private void StartMeasure(string name)
    {
        if (_measuring) return;
        _measuring = true; _measureLeft = 60; _measure.Clear(); _measureName = name; _spikeCauses.Clear(); _measureExtra.Clear(); _gcAtStart = GC.CollectionCount(0);
        _hud.Message("Messlauf läuft 60 s. Bitte normal weiterspielen oder die Szene beobachten.", _now, 5);
    }

    private void FinishMeasure()
    {
        _measuring = false;
        var s = FrameStats.Compute(_measure);
        string causes = _spikeCauses.Count == 0 ? "keine" : string.Join(", ", _spikeCauses.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value}"));
        string head = $"{_measureName} · {Version} · {DateTime.Now:yyyy-MM-dd HH:mm} · Grafik {_hud.QualityOpt.GetItemText(_quality)} · " +
                      $"{DisplayServer.WindowGetSize().X}×{DisplayServer.WindowGetSize().Y} · Zombies aktiv {_sim.Active}, sichtbar {_zr.VisibleCount} · " +
                      $"GPU {RenderingServer.GetVideoAdapterName()} · CPU {OS.GetProcessorName()}";
        string file = Path.Combine(SaveRoot, "leistung", $"{_measureName}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        FrameStats.WriteCsv(file, _measure, head + "\n" + s.ToText() + "\nUrsachen langsamer Bilder: " + causes, _measureExtra.Select(e => $"{e.vis};{e.near};{e.chase};{e.draws};{e.up};{e.queue};{e.gc}").ToList(), "sichtbar;nah;jagend;drawcalls;uploads;warteschlange;gc0");
        _hud.Message($"Messlauf fertig: p99 {s.P99Ms:0.00} ms, 1-%-Low {s.OnePercentLowFps:0} FPS, Max {s.MaxMs:0.0} ms → {s.Verdict}. Datei: {file}", _now, 15);
        WriteLog("messlaeufe.txt", head + "\n" + s.ToText() + "\nUrsachen langsamer Bilder: " + causes + "\nDatei: " + file + "\n\n", true);
        if (_autoQuit)
        {
            // Ergebnis zusätzlich ins Projekt legen, damit es versioniert und übergeben wird
            try
            {
                string res = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results"));
                Directory.CreateDirectory(res);
                File.WriteAllText(Path.Combine(res, $"pflichttest_{DateTime.Now:yyyyMMdd_HHmm}.md"),
                    "# Pflichttest 600 Zombies (Kapitel 10c/10d)\n\n" + head + "\n\n```\n" + s.ToText() + "\n```\n\nUrsachen langsamer Bilder: " + causes + "\n\n" +
                    $"Zombie-Sim Ø {_simMs:0.000} ms, Spitze {_simMsMax:0.00} ms · Draw Calls {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} · Chunks {_terrain.LoadedChunks}\n");
                File.Copy(file, Path.Combine(res, Path.GetFileName(file)), true);
            }
            catch (Exception e) { GD.PushError(e.Message); }
            GetTree().Quit(0);
        }
    }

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
            $"Ø {s.AvgFps:0} FPS · 1-%-Low {s.OnePercentLowFps:0}\n" +
            $"p99 {s.P99Ms:0.00} ms · p99,9 {s.P999Ms:0.00} · max {s.MaxMs:0.0}\n" +
            $"Ziel 8,33 ms: {budget} ({s.OverBudget} Bilder darüber)\n" +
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
}
