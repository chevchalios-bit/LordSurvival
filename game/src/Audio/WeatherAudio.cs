using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.Audio;

/// <summary>Dachart über dem Spieler, bestimmt die Innenfassung des Regens (EINBAU.md Wetter).</summary>
public enum RoofKind : byte { Holz, Metall, Massiv }

/// <summary>
/// Wetterklang nach assets/sounds/wetter/EINBAU.md: Regenbetten in Stufen (gleichleistungs überblendet), Wind,
/// Donner nach Entfernung mit Laufzeit d/343 s, Innenfassung mit Dach-/Fensterregen und gedämpftem Donner.
/// Pegel stehen in den Dateien (Pegelplan), hier wird nur überblendet, nicht neu angeglichen.
/// </summary>
public partial class WeatherAudio : Node
{
    public const float SpeedOfSound = 343f;
    SoundBank _bank;
    readonly Dictionary<string, AudioStreamPlayer> _beds = new();
    readonly Dictionary<string, float> _gain = new();      // aktuell, linear
    readonly Dictionary<string, float> _target = new();    // Ziel, linear
    readonly AudioStreamPlayer[] _thunder = new AudioStreamPlayer[4];
    int _thunderNext;
    readonly List<(double at, float dist)> _pending = new();
    double _time;

    public float Rain, Snow, Wind, Indoor;
    public RoofKind Roof = RoofKind.Holz;

    static readonly string[] Outdoor = { "regen_leicht_loop", "regen_mittel_loop", "regen_stark_loop", "sturm_regen_loop", "wind_boeen_laub_loop", "wind_stark_loop" };
    static readonly string[] Inside = { "regen_dach_holz_innen_loop", "regen_dach_metall_innen_loop", "regen_fenster_innen_loop" };

    public void Init(SoundBank bank)
    {
        _bank = bank;
        foreach (var k in Outdoor) MakeBed(k, AudioBuses.Wetter);
        foreach (var k in Inside) MakeBed(k, AudioBuses.Atmo);   // nicht durch den Innen-Tiefpass
        for (int i = 0; i < _thunder.Length; i++) { _thunder[i] = new AudioStreamPlayer { Bus = AudioBuses.Wetter }; AddChild(_thunder[i]); }
    }

    void MakeBed(string key, string bus)
    {
        var s = _bank.Pick(key);
        if (s == null) return;
        var p = new AudioStreamPlayer { Stream = s, Bus = bus, VolumeDb = -80f, Autoplay = false };
        AddChild(p);
        _beds[key] = p; _gain[key] = 0f; _target[key] = 0f;
    }

    /// <summary>Dreiecksgewicht um eine Stufe, als Leistung (gleichleistungs-Überblendung).</summary>
    static float Tri(float x, float center, float width) => MathF.Sqrt(Math.Clamp(1f - MathF.Abs(x - center) / width, 0f, 1f));

    /// <summary>Zielpegel aus Niederschlag, Wind und Innenanteil (reine Rechnung, testbar).</summary>
    public static Dictionary<string, float> Targets(float rain, float wind, float indoor, RoofKind roof)
    {
        rain = Math.Clamp(rain, 0f, 1f); wind = Math.Clamp(wind, 0f, 1f); indoor = Math.Clamp(indoor, 0f, 1f);
        float outside = 1f - 0.874f * indoor;                 // innen −18 dB
        bool storm = rain > 0.65f && wind > 0.6f;
        var t = new Dictionary<string, float>
        {
            ["regen_leicht_loop"] = rain < 0.03f ? 0f : Tri(rain, 0.2f, 0.3f) * outside,
            ["regen_mittel_loop"] = Tri(rain, 0.5f, 0.3f) * outside,
            ["regen_stark_loop"] = (storm ? 0.5f : 1f) * Tri(Math.Min(rain, 0.85f), 0.85f, 0.35f) * outside,
            ["sturm_regen_loop"] = storm ? MathF.Sqrt(Math.Clamp((wind - 0.6f) / 0.25f, 0f, 1f)) * outside : 0f,
            ["wind_boeen_laub_loop"] = Tri(wind, 0.45f, 0.35f) * outside,
            ["wind_stark_loop"] = MathF.Sqrt(Math.Clamp((wind - 0.6f) / 0.3f, 0f, 1f)) * outside,
        };
        float r = MathF.Sqrt(rain) * indoor;
        t["regen_dach_holz_innen_loop"] = roof == RoofKind.Holz ? r : 0f;
        t["regen_dach_metall_innen_loop"] = roof == RoofKind.Metall ? r : 0f;
        t["regen_fenster_innen_loop"] = roof == RoofKind.Massiv ? r : 0f;
        return t;
    }

    /// <summary>Ein Blitz in dist Metern: Donner folgt nach dist/343 s (KLANGREGELN 4).</summary>
    public void Lightning(float dist) => _pending.Add((_time + Math.Max(0f, dist) / SpeedOfSound, dist));

    /// <summary>Donnerschlüssel für Entfernung und Innenanteil; fern bleibt fern (EINBAU.md).</summary>
    public static (string key, float extraDb) ThunderKey(float dist, float indoor)
    {
        if (dist > 3000f) return ("donner_fern", indoor > 0.5f ? -6f : 0f);
        if (indoor > 0.5f) return ("donner_innen", 0f);
        return (dist < 1000f ? "donner_nah" : "donner_mittel", 0f);
    }

    /// <summary>Zufällige Einschlagsentfernung: starkes Gewitter liegt näher.</summary>
    public float RandomStrikeDistance(float strength)
    {
        double u = _bank.Next01();
        double near = 0.15 + 0.35 * Math.Clamp(strength, 0f, 1f);   // Anteil nah+mittel
        return (float)(u < near * 0.4 ? 300 + u * 1500 : u < near ? 1000 + u * 3000 : 3000 + u * 6000);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        AudioBuses.SetWetterInnen(Indoor);
        foreach (var (k, v) in Targets(Rain, Wind, Indoor, Roof)) _target[k] = v;
        float a = (float)Math.Clamp(delta / 1.5, 0, 1);     // ~1,5 s Überblendung
        foreach (var (k, p) in _beds)
        {
            float g = _gain[k] + (_target[k] - _gain[k]) * a;
            _gain[k] = g;
            if (g < 0.002f) { if (p.Playing) p.Stop(); continue; }
            if (!p.Playing) p.Play((float)(_bank.Next01() * Math.Max(0.1, p.Stream.GetLength() - 1)));
            p.VolumeDb = Mathf.LinearToDb(g);
        }
        for (int i = _pending.Count - 1; i >= 0; i--)
        {
            if (_pending[i].at > _time) continue;
            var (key, extra) = ThunderKey(_pending[i].dist, Indoor);
            _pending.RemoveAt(i);
            var s = _bank.Pick(key);
            if (s == null) continue;
            var pl = _thunder[_thunderNext++ % _thunder.Length];
            pl.Bus = key == "donner_innen" ? AudioBuses.Atmo : AudioBuses.Wetter;
            pl.Stream = s; pl.PitchScale = _bank.RandPitch(); pl.VolumeDb = -MathF.Abs(_bank.RandDb()) + extra; pl.Play();   // Donner liegt schon an −1 dBTP: nur leiser streuen
        }
    }
}
