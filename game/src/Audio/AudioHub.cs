using System;
using Godot;

namespace LordSurvival.Audio;

/// <summary>
/// Schmale Schnittstelle für Spiel und UI (abgestimmt mit dem Spiel-Thread 6.12.2026). Main legt den Knoten an:
/// <c>var hub = new AudioHub(); AddChild(hub);</c> und ruft je Bild Precip/Wind/Indoor, bei Ereignissen Lightning/Footstep.
/// UI spielt über <see cref="Ui"/>. Fehlende Klänge bleiben still.
/// </summary>
public partial class AudioHub : Node
{
    public static AudioHub Instance { get; private set; }
    public readonly SoundBank Bank = new();
    public WeatherAudio Weather { get; private set; }
    public AtmoAudio Atmo { get; private set; }
    AudioStreamPlayer3D[] _steps, _world;
    AudioStreamPlayer[] _ui;
    int _stepNext, _worldNext, _uiNext;

    /// <summary>Klangordner, die beim Start geladen werden (res://assets/sounds/…).</summary>
    public static readonly string[] Folders = { "wetter", "schritte", "oberflaeche", "atmo", "welt", "zombies", "waffen" };

    public override void _EnterTree()
    {
        Instance = this;
        AudioBuses.Ensure();
        // alles im Hintergrund laden (kein Start-Hänger); Wetterbetten entstehen, sobald ihr Klang da ist
        _t0 = Time.GetTicksUsec();
        int q = 0; foreach (var f in Folders) q += Bank.QueueFolder(f);
        GD.Print($"Klang: {q} Dateien zum Laden im Hintergrund angestellt in {(Time.GetTicksUsec() - _t0) / 1000.0:0.0} ms");
        Weather = new WeatherAudio { Name = "WeatherAudio" }; AddChild(Weather); Weather.Init(Bank);
        Atmo = new AtmoAudio { Name = "AtmoAudio" }; AddChild(Atmo); Atmo.Init(Bank);
        _steps = Pool3D(10, AudioBuses.Spieler, 25f);
        _world = Pool3D(16, AudioBuses.Welt, 40f);
        _ui = new AudioStreamPlayer[6];
        for (int i = 0; i < _ui.Length; i++) { _ui[i] = new AudioStreamPlayer { Bus = AudioBuses.UI }; AddChild(_ui[i]); }
    }

    ulong _t0;
    public override void _Process(double delta) { long sysT0 = LordSurvival.Core.SysTime.Start(); ProcessGemessen(delta); LordSurvival.Core.SysTime.Klang(sysT0); }

    private void ProcessGemessen(double delta)
    {
        if (Bank.Pending > 0 && Bank.Poll() == 0) GD.Print($"Klang: Hintergrundladen fertig nach {(Time.GetTicksUsec() - _t0) / 1000.0:0} ms");
    }

    public override void _ExitTree() { if (Instance == this) Instance = null; }

    AudioStreamPlayer3D[] Pool3D(int n, string bus, float maxDist)
    {
        var a = new AudioStreamPlayer3D[n];
        for (int i = 0; i < n; i++)
        {
            a[i] = new AudioStreamPlayer3D
            {
                Bus = bus, MaxDistance = maxDist, UnitSize = 3f,
                AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance,
                AttenuationFilterCutoffHz = 6000f, AttenuationFilterDb = -18f,   // Luftdämpfung: Ferne klingt dumpf
                DopplerTracking = AudioStreamPlayer3D.DopplerTrackingEnum.Disabled,
            };
            AddChild(a[i]);
        }
        return a;
    }

    // ---------- Wetter ----------
    /// <summary>Niederschlag 0..1 (Regen, Schnee). Schnee dämpft Regenbetten (Schneeklang folgt mit W4).</summary>
    public void Precip(float regen, float schnee) { Weather.Rain = regen * (1f - Math.Clamp(schnee, 0f, 1f)); Weather.Snow = schnee; Atmo.Rain = regen; }
    public void SetWind(float wind) { Weather.Wind = wind; Atmo.Wind = wind; }
    /// <summary>Innenanteil 0..1 (z. B. EnvController.IndoorFactor), Dachart über dem Spieler und Raumart für den Raumton.</summary>
    public void Indoor(float f, RoofKind roof = RoofKind.Holz, RoomKind room = RoomKind.Haus) { Weather.Indoor = f; Weather.Roof = roof; Atmo.Indoor = f; Atmo.Room = room; }

    // ---------- Umgebung (Atmo je Biom) ----------
    /// <summary>Je Bild oder alle paar Bilder: Biom-Gewichte am Spieler (7 Werte wie WorldGen.BiomeMaps, Summe etwa 1),
    /// Tageslicht 0..1 (Nacht 0), Stadtanteil 0..1 (in Orten), Nähe zu Bach/Fluss 0..1 (1 = am Ufer).</summary>
    public void Ambience(ReadOnlySpan<float> biome, float daylight, float town = 0f, float brook = 0f, float river = 0f)
    {
        for (int i = 0; i < AtmoAudio.BiomeCount; i++) Atmo.Biome[i] = i < biome.Length ? biome[i] : 0f;
        Atmo.Daylight = daylight; Atmo.Town = town; Atmo.Brook = brook; Atmo.River = river;
    }
    /// <summary>Blitz an Weltposition; Donner kommt nach Entfernung/343 s.</summary>
    public void Lightning(Vector3 pos) => Weather.Lightning(ListenerPos().DistanceTo(pos));
    /// <summary>Blitz ohne Ort (EnvController-Blitzlicht): Entfernung nach Gewitterstärke 0..1 gewürfelt.</summary>
    public void LightningRandom(float strength) => Weather.Lightning(Weather.RandomStrikeDistance(strength));

    /// <summary>Blitz mit Donner: wählt Entfernung, plant den Donner (Laufzeit d/343) und gibt die Blitzhelligkeit 0,25–1 zurück
    /// (nah = hell). Für EnvController: <c>_flash = AudioHub.Strike(0.8f);</c> Ohne AudioHub nur Helligkeit 1.</summary>
    public static float Strike(float strength)
    {
        var h = Instance; if (h == null) return 1f;
        float d = h.Weather.RandomStrikeDistance(strength);
        h.Weather.Lightning(d);
        return FlashForDistance(d);
    }

    /// <summary>Blitzhelligkeit nach Entfernung: ≤500 m voll, 6 km und mehr 0,25 (Wetterleuchten).</summary>
    public static float FlashForDistance(float d) => Mathf.Clamp(1f - (d - 500f) / 7300f, 0.25f, 1f);

    // ---------- Schritte ----------
    /// <summary>Untergrundnamen von Main.SurfaceUnderPlayer() (Spiel-Thread).</summary>
    public static readonly string[] Surfaces = { "beton", "holz", "metall", "ziegel", "erde", "gras", "laub", "kies", "sand", "asphalt", "wasser", "schlamm", "schnee", "teppich", "fliese", "stein" };

    /// <summary>Schrittklang. speed in m/s: unter 1,5 Schleichen, ab 4,5 Rennen (KLANGREGELN 3).</summary>
    public void Footstep(Vector3 pos, string surface, float speed, bool player = true)
    {
        var (key, db) = StepKey(surface, speed);
        var s = Bank.Pick(key) ?? Bank.Pick(StepKey(surface, 3f).key);
        if (s == null) return;
        var p = _steps[_stepNext++ % _steps.Length];
        p.Bus = player ? AudioBuses.Spieler : AudioBuses.Welt;
        p.GlobalPosition = pos; p.Stream = s; p.PitchScale = Bank.RandPitch(); p.VolumeDb = db + Bank.RandDb(); p.Play();
    }

    public static (string key, float db) StepKey(string surface, float speed)
    {
        string gait = speed < 1.5f ? "schleichen" : speed >= 4.5f ? "rennen" : "gehen";
        float db = gait == "schleichen" ? -8f : gait == "rennen" ? 3f : 0f;
        return ($"schritt_{surface}_{gait}", db);
    }

    // ---------- Allgemein ----------
    /// <summary>Einzelklang an Weltposition (Türen, Blöcke, Zerstörung …) auf Bus Welt.</summary>
    public void Play3D(string key, Vector3 pos, float volumeDb = 0f, float maxDist = 40f)
    {
        var s = Bank.Pick(key); if (s == null) return;
        var p = _world[_worldNext++ % _world.Length];
        p.GlobalPosition = pos; p.MaxDistance = maxDist; p.Stream = s; p.PitchScale = Bank.RandPitch(); p.VolumeDb = volumeDb + Bank.RandDb(); p.Play();
    }

    /// <summary>Oberflächenklänge an/aus (zum Vergleich im Spiel). Startschalter: -- --ohne-ui-klang. Einstellung kann die UI später setzen.</summary>
    public static bool UiKlang = !System.Array.Exists(OS.GetCmdlineUserArgs(), a => a == "--ohne-ui-klang");

    /// <summary>Oberflächenklang (Schlüssel aus ui/klang/UI_KLANGEREIGNISSE.md); art optional (waffe, stoff …).</summary>
    public static void Ui(string key, string art = null)
    {
        var h = Instance; if (h == null || !UiKlang) return;
        var s = (art != null && h.Bank.Has($"{key}_{art}") ? h.Bank.Pick($"{key}_{art}") : null) ?? h.Bank.Pick(key);
        if (s == null) return;
        var p = h._ui[h._uiNext++ % h._ui.Length];
        p.Stream = s; p.PitchScale = h.Bank.RandPitch(0.02f); p.VolumeDb = h.Bank.RandDb(0.8f); p.Play();
    }

    /// <summary>Lautstärken aus den Einstellungen (GameSettings.VolEffects/VolMusic/VolVoices, 0–100).</summary>
    public static void ApplyVolumes(int effects, int music, int voices)
    {
        AudioBuses.Ensure();
        AudioBuses.SetVolume(AudioBuses.Effekte, effects);
        AudioBuses.SetVolume(AudioBuses.UI, effects);
        AudioBuses.SetVolume(AudioBuses.Musik, music);
        AudioBuses.SetVolume(AudioBuses.Stimmen, voices);
    }

    Vector3 ListenerPos()
    {
        var cam = GetViewport()?.GetCamera3D();
        return cam != null ? cam.GlobalPosition : Vector3.Zero;
    }
}
