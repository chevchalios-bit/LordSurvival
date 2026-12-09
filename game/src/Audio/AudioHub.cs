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
    AudioStreamPlayer3D[] _steps, _world, _zomb, _weap, _shot, _hand;
    AudioStreamPlayer[] _ui;
    int _stepNext, _worldNext, _uiNext, _zombNext, _weapNext, _shotNext, _handNext;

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
        _zomb = Pool3D(12, AudioBuses.Zombies, 50f);   // Stimmenbegrenzung Zombies 12 (KLANGREGELN 5)
        _weap = Pool3D(8, AudioBuses.Waffen, 30f);     // Nahkampf
        _shot = Pool3D(6, AudioBuses.Waffen, 400f);
        _hand = Pool3D(4, AudioBuses.Spieler, 12f);    // Waffenhandhabung (Nachladen, Zielen, Bewegung)    // Schüsse eigener Pool: ein Treffer schneidet nie einen Schuss ab (Ober-QS P2)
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

    // ---------- Grundgerüst-Ereignisse (Sound-Designer 8.12.2026) ----------
    // Aufruf aus dem Spiel: AudioHub.Instance?.Zombie(pos, ZombieLaut.Angriff) usw. Fehlende Klänge bleiben still.

    /// <summary>Zombiestimme. Röcheln = Leerlauf (leise, wird bei voller Stimmenzahl weggelassen), Knurren = bemerkt/verfolgt, Angriff, Tod.</summary>
    public void Zombie(Vector3 pos, ZombieLaut laut)
    {
        var s = Bank.Pick(ZombieKey(laut)); if (s == null) return;
        var p = Free(_zomb, ref _zombNext, steal: laut != ZombieLaut.Roecheln); if (p == null) return;
        p.GlobalPosition = pos; p.MaxDistance = 50f; p.UnitSize = 4f; p.Stream = s;
        p.PitchScale = Bank.RandPitch(); p.VolumeDb = Bank.RandDb(); p.Play();
    }

    /// <summary>Nahkampftreffer (Schlag trifft Körper) an der Trefferstelle.</summary>
    public void MeleeHit(Vector3 pos) => PlayOn(_weap, ref _weapNext, "nahkampf_treffer", pos, 30f, 3f);

    /// <summary>Tür auf/zu. metal = Metalltür (Bunker, Gewerbe), sonst Holz.</summary>
    public void Door(Vector3 pos, bool metal, bool open) => Play3D(DoorKey(metal, open), pos, 0f, 40f);

    /// <summary>Schuss an der Mündung, hörbar bis 400 m. waffe = Schlüsselteil (Item-Id, z. B. makarov_pm): Dateien schuss_&lt;waffe&gt;_NN.ogg in waffen/.</summary>
    public void Shot(Vector3 pos, string waffe = "makarov_pm")
    {
        // ab 80 m der Fernklang (Knall ohne Mechanik, Raum), sonst nah; Spiel dämpft zusätzlich nach Entfernung
        string key = ListenerPos().DistanceSquaredTo(pos) > FernAb * FernAb && Bank.Has(ShotFarKey(waffe)) ? ShotFarKey(waffe) : ShotKey(waffe);
        PlayOn(_shot, ref _shotNext, key, pos, 400f, 12f);
    }
    public const float FernAb = 80f;

    /// <summary>Waffenhandhabung aus Lords Mods (Lord 8.12.): ereignis = WaffenKlang.*; gibt es keinen Klang der Waffe, gilt der allgemeine waffe_&lt;ereignis&gt;.</summary>
    public void Handling(Vector3 pos, string waffe, string ereignis)
    {
        var key = HandlingKey(waffe, ereignis);
        if (!Bank.Has(key)) key = HandlingKey("waffe", ereignis);
        PlayOn(_hand, ref _handNext, key, pos, 12f, 2f);
    }

    // Schlüssel vorab angelegt: je Ereignis keine neue Zeichenkette (Ober-QS P-Ganz, 0 B je Aufruf, Test „Klang: Ereignisse ohne Belegung“)
    static readonly string[] ZombieKeys = { "zombie_roecheln", "zombie_knurren", "zombie_angriff", "zombie_tod" };
    static readonly string[] DoorKeys = { "tuer_holz_zu", "tuer_holz_auf", "tuer_metall_zu", "tuer_metall_auf" };
    static readonly System.Collections.Generic.Dictionary<string, string> ShotKeys = new() { ["makarov_pm"] = "schuss_makarov_pm" };
    static readonly System.Collections.Generic.Dictionary<string, string> ShotFarKeys = new() { ["makarov_pm"] = "schuss_makarov_pm_fern" };
    static readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, string>> HandKeys = new();
    public static string ShotFarKey(string waffe)
    {
        if (!ShotFarKeys.TryGetValue(waffe, out var k)) ShotFarKeys[waffe] = k = "schuss_" + waffe + "_fern";
        return k;
    }
    /// <summary>Einmal je Waffe und Ereignis angelegt, danach 0 B.</summary>
    public static string HandlingKey(string waffe, string ereignis)
    {
        if (!HandKeys.TryGetValue(waffe, out var d)) HandKeys[waffe] = d = new();
        if (!d.TryGetValue(ereignis, out var k)) d[ereignis] = k = waffe + "_" + ereignis;
        return k;
    }
    public static string ZombieKey(ZombieLaut l) => ZombieKeys[(int)l & 3];
    public static string DoorKey(bool metal, bool open) => DoorKeys[(metal ? 2 : 0) + (open ? 1 : 0)];
    /// <summary>Neue Waffen einmalig beim ersten Schuss eintragen (danach 0 B).</summary>
    public static string ShotKey(string waffe)
    {
        if (!ShotKeys.TryGetValue(waffe, out var k)) ShotKeys[waffe] = k = "schuss_" + waffe;
        return k;
    }

    void PlayOn(AudioStreamPlayer3D[] pool, ref int next, string key, Vector3 pos, float maxDist, float unit)
    {
        var s = Bank.Pick(key); if (s == null) return;
        var p = Free(pool, ref next, steal: true);
        p.GlobalPosition = pos; p.MaxDistance = maxDist; p.UnitSize = unit; p.Stream = s;
        p.PitchScale = Bank.RandPitch(); p.VolumeDb = Bank.RandDb(); p.Play();
    }

    /// <summary>Freien Spieler nehmen; sind alle belegt, den nächsten im Ring stehlen (oder null, wenn steal = false).</summary>
    static AudioStreamPlayer3D Free(AudioStreamPlayer3D[] pool, ref int next, bool steal)
    {
        for (int i = 0; i < pool.Length; i++)
        {
            var q = pool[(next + i) % pool.Length];
            if (!q.Playing) { next = (next + i + 1) % pool.Length; return q; }
        }
        if (!steal) return null;
        var r = pool[next]; next = (next + 1) % pool.Length; return r;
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

    /// <summary>
    /// Oberflächenklänge im Ladeablauf einmal stumm anspielen (Leistungsprüfer 9.12.: erster Kistenklang kostete 5 ms beim
    /// ersten Öffnen – Dekoder und Abspielweg werden beim ersten Play angelegt). Spielt je Schlüssel jede Variante mit −80 dB.
    /// </summary>
    public static int WarmUi(params string[] prefixes)
    {
        var h = Instance; if (h == null || !UiKlang) return 0;
        int n = 0;
        foreach (var key in h.Bank.Keys)
        {
            bool hit = false;
            foreach (var pre in prefixes) if (key.StartsWith(pre)) { hit = true; break; }
            if (!hit) continue;
            for (int i = 0; i < h.Bank.Count(key); i++)
            {
                var st = h.Bank.Pick(key); if (st == null) continue;
                var p = h._ui[h._uiNext++ % h._ui.Length];
                p.Stream = st; p.VolumeDb = -80f; p.Play(); p.Stop();
                n++;
            }
        }
        return n;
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

/// <summary>Zombiestimmen fürs Grundgerüst (AudioHub.Zombie).</summary>
public enum ZombieLaut { Roecheln = 0, Knurren = 1, Angriff = 2, Tod = 3 }

/// <summary>Ereignisse der Waffenhandhabung (Dateien &lt;waffe&gt;_&lt;ereignis&gt;_NN.ogg bzw. waffe_&lt;ereignis&gt;_NN.ogg in waffen/).</summary>
public static class WaffenKlang
{
    public const string Leer = "leer", MagazinRaus = "magazin_raus", MagazinRein = "magazin_rein", MagazinAnschlag = "magazin_anschlag",
        VerschlussZurueck = "verschluss_zurueck", VerschlussVor = "verschluss_vor", ZielenRein = "zielen_rein", ZielenRaus = "zielen_raus",
        Ziehen = "ziehen", Wegstecken = "wegstecken", BewegungLeicht = "bewegung_leicht", BewegungSchwer = "bewegung_schwer", Drehen = "drehen";
}
