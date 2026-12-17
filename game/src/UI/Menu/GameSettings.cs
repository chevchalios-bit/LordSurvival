using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LordSurvival.UI.Menu;

/// <summary>
/// Einstellungen des Spielers (Master v18 Kap. 10e/12): gespeichert in user://einstellungen.cfg.
/// Was die Engine direkt kann (Fenster, Bildrate, Lautstärke, Tastenbelegung), wendet Apply() selbst an;
/// den Rest (Qualität, Sichtfeld, Gore, Maus …) liest das Spiel über IMenuHost.ApplySettings.
/// </summary>
public sealed class GameSettings
{
    public const string Path = "user://einstellungen.cfg";

    // Grafik und Effekte
    public int Quality;               // 0 Hoch (Referenz), 1 Mittel, 2 Niedrig – wie bisher im Menü
    public int Fov = 80;
    public int HordePerPlayer = 8;    // Index in BloodMoon.EnemyCountSteps (8 = 64, Lord 8.12.; höchstens 150), wie Blood Moon Enemy Count
    public int Gore;                  // 0 voll, 1 reduziert, 2 aus
    public int Effects = 2;           // 0 niedrig … 3 ultra
    public bool ScreenBlood = true;
    public int CameraShake = 1;       // 0 voll, 1 schwach, 2 aus
    // Endgrafik (Master v19 04a/04b, Nachtrag M; Lord 8.12.: jeder Effekt einzeln in Stufen)
    public int Farbabstimmung = 1;    // 0 neutral (ACES, wie bisher), 1 natürlich (AgX + Farb-LUT + Sonnenfarbe nach Kelvin)
    public int Wolken = 1;            // 0 einfach, 1 geschichtet
    public int Schwaden = 1;          // Nebelschwaden: 0 aus, 1 niedrig, 2 hoch
    public int Koerperphysik = 1;     // Leichen- und Trümmerphysik: Index in KoerperLeichen/KoerperTruemmer (aus/niedrig/mittel/hoch); Standard niedrig (8/8) bis zur PC-Messung (Ober-QS 15.12.), Ziel hoch = Master v19 10f „Startwert 32 gleichzeitig“
    public int ZombieShadows = 3;     // Index in ZombieShadowCounts: aus/12/24/50/alle; Standard 50 (Leistungsprüfer 8.12.: +0,19 ms p99 gegenüber 24)
    // Anzeige
    public int Resolution = 1;        // Index in Resolutions
    public int FpsCap;                // Index in FpsCaps (0 = aus)
    // Oberfläche
    public int TextSize = 1;          // 90/100/125/150 %
    public bool PerfOverlay;
    public bool Subtitles = true;
    /// <summary>Fahrzeug-HUD (Tacho) beim Fahren (Lord 17.12.) und seine Größe: 0 klein, 1 mittel, 2 groß (Standard).</summary>
    public bool FahrzeugHud = true;
    public int FahrzeugHudGroesse = 2;
    /// <summary>Oberflächenklänge an/aus (Sound-Designer 6.12.: AudioHub.UiKlang).</summary>
    public bool UiSounds = true;
    // Ton (0..100)
    public int VolMaster = 80, VolEffects = 100, VolMusic = 60, VolVoices = 100;
    // Steuerung
    public float MouseSens = 1f;      // Faktor auf den Grundwert des Spielers
    public bool InvertY;
    public float PadSens = 1f;
    public bool Vibration = true;
    // Tastenbelegung: Aktion → physische Taste (nur geänderte)
    public Dictionary<string, Key> Bindings = new();

    public static readonly Vector2I[] Resolutions = { new(1920, 1080), new(2560, 1440), new(3840, 2160) };
    public static readonly int[] FpsCaps = { 0, 60, 120, 141, 144, 165 };
    public static readonly int[] KoerperLeichen = { 0, 8, 16, 32 }, KoerperTruemmer = { 0, 8, 16, 24 };
    public static readonly int[] ZombieShadowCounts = { 0, 12, 24, 50, int.MaxValue };
    public static readonly float[] TextScales = { 0.9f, 1f, 1.25f, 1.5f };
    public float TextScale => TextScales[Math.Clamp(TextSize, 0, TextScales.Length - 1)];

    private static GameSettings _current;
    public static GameSettings Current => _current ??= Load();
    /// <summary>Nur für Tests: Einstellungen setzen, ohne die Datei zu schreiben.</summary>
    public static void SetzeFuerTest(GameSettings s) => _current = s;

    public static GameSettings Load()
    {
        var cf = new ConfigFile();
        if (cf.Load(Path) != Error.Ok) return new GameSettings();
        return LoadFrom(cf);
    }

    /// <summary>Werte aus einer Einstellungsdatei; fehlende Schlüssel (neue Optionen, ältere Datei) behalten still ihren Standard
    /// (Ober-QS 8.12.: GetValue ohne Standard schrieb für HordePerPlayer/UiSounds Fehlermeldungen ins Log).</summary>
    public static GameSettings LoadFrom(ConfigFile cf)
    {
        var s = new GameSettings();
        foreach (var f in typeof(GameSettings).GetFields().Where(f => !f.IsStatic && !f.IsLiteral && f.Name != nameof(Bindings)))
        {
            if (!cf.HasSectionKey("einstellungen", f.Name)) continue;
            var v = cf.GetValue("einstellungen", f.Name);
            if (v.VariantType == Variant.Type.Nil) continue;
            if (f.FieldType == typeof(int)) f.SetValue(s, v.AsInt32());
            else if (f.FieldType == typeof(float)) f.SetValue(s, v.AsSingle());
            else if (f.FieldType == typeof(bool)) f.SetValue(s, v.AsBool());
        }
        if (cf.HasSection("tasten"))
            foreach (var a in cf.GetSectionKeys("tasten")) s.Bindings[a] = (Key)cf.GetValue("tasten", a).AsInt64();
        return s;
    }

    public void Save()
    {
        var cf = new ConfigFile();
        foreach (var f in typeof(GameSettings).GetFields().Where(f => !f.IsStatic && !f.IsLiteral && f.Name != nameof(Bindings)))
        {
            var v = f.GetValue(this);
            cf.SetValue("einstellungen", f.Name, v switch { int i => i, float fl => fl, bool b => b, _ => default });
        }
        foreach (var (a, k) in Bindings) cf.SetValue("tasten", a, (long)k);
        cf.Save(Path);
        _current = this;
    }

    public GameSettings Clone()
    {
        var c = (GameSettings)MemberwiseClone();
        c.Bindings = new Dictionary<string, Key>(Bindings);
        return c;
    }

    /// <summary>Was ohne Spielcode geht: Fenstergröße, Bildratenlimit, Lautstärke, Tastenbelegung.</summary>
    public void Apply()
    {
        Engine.MaxFps = FpsCaps[Math.Clamp(FpsCap, 0, FpsCaps.Length - 1)];
        if (DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Windowed && DisplayServer.GetName() != "headless")
        {
            var r = Resolutions[Math.Clamp(Resolution, 0, Resolutions.Length - 1)];
            var screen = DisplayServer.ScreenGetSize();
            if (r.X <= screen.X && r.Y <= screen.Y) DisplayServer.WindowSetSize(r);
        }
        int master = AudioServer.GetBusIndex("Master");
        if (master >= 0) AudioServer.SetBusVolumeDb(master, VolMaster <= 0 ? -80f : Mathf.LinearToDb(VolMaster / 100f));
        Audio.AudioHub.ApplyVolumes(VolEffects, VolMusic, VolVoices);
        Audio.AudioHub.UiKlang = UiSounds && !Array.Exists(OS.GetCmdlineUserArgs(), x => x == "--ohne-ui-klang");
        ApplyBindings();
    }

    public void ApplyBindings()
    {
        foreach (var (a, k) in Bindings)
        {
            if (!InputMap.HasAction(a)) continue;
            foreach (var e in InputMap.ActionGetEvents(a).OfType<InputEventKey>().ToList()) InputMap.ActionEraseEvent(a, e);
            InputMap.ActionAddEvent(a, new InputEventKey { PhysicalKeycode = k });
        }
    }

    /// <summary>Aktionen mit deutschem Namen für die Belegungsliste (Reihenfolge wie im Spiel).</summary>
    public static readonly (string action, string name)[] Actions =
    {
        ("vor", "Vorwärts"), ("zurueck", "Rückwärts"), ("links", "Links"), ("rechts", "Rechts"), ("springen", "Springen / Hochziehen"),
        ("sprinten", "Sprinten"), ("ducken", "Ducken / Rutschen"), ("interagieren", "Benutzen / Durchsuchen"), ("lampe", "Lampe / Fahrzeuglicht"), ("hupe", "Klingel / Hupe"),
        ("nachladen", "Nachladen"), ("rucksack", "Rucksack / Herstellen"), ("karte", "Karte"), ("tagebuch", "Tagebuch"), ("bauen", "Bauen"), ("bau_form", "Bauen: Form"),
        ("bau_material", "Bauen: Material"), ("bau_drehen", "Bauen: Drehen"), ("bau_rueckbau", "Bauen: Rückbau"), ("bau_reparieren", "Bauen: Reparieren"),
        ("bau_aufwerten", "Bauen: Aufwerten"), ("bau_kippen", "Bauen: Kippen"), ("bau_spiegeln", "Bauen: Spiegeln"), ("leistung", "Leistungsanzeige"),
    };

    /// <summary>Grundbelegung wie Main.RegisterInput (für Anzeige, solange eine Aktion noch nicht registriert ist).</summary>
    public static readonly Dictionary<string, Key> Defaults = new()
    {
        ["vor"] = Key.W, ["zurueck"] = Key.S, ["links"] = Key.A, ["rechts"] = Key.D, ["springen"] = Key.Space, ["sprinten"] = Key.Shift,
        ["ducken"] = Key.C, ["interagieren"] = Key.E, ["lampe"] = Key.F, ["hupe"] = Key.X, ["nachladen"] = Key.R, ["rucksack"] = Key.Tab, ["karte"] = Key.M, ["tagebuch"] = Key.J,
        ["bauen"] = Key.B, ["bau_form"] = Key.Q, ["bau_material"] = Key.T, ["bau_drehen"] = Key.R, ["bau_rueckbau"] = Key.X,
        ["bau_reparieren"] = Key.G, ["bau_aufwerten"] = Key.U, ["bau_kippen"] = Key.H, ["bau_spiegeln"] = Key.N, ["leistung"] = Key.F3,
    };

    public static string KeyName(string action)
    {
        if (!InputMap.HasAction(action)) return Defaults.TryGetValue(action, out var d) ? OS.GetKeycodeString(d) : "–";
        var keys = InputMap.ActionGetEvents(action).OfType<InputEventKey>().Select(k => OS.GetKeycodeString(k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode)).ToList();
        return keys.Count == 0 ? "–" : string.Join(" / ", keys);
    }
}
