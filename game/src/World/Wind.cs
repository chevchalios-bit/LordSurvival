using System;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Gemeinsamer Wind für alle Systeme (Weltplan W4, Physik-Freigabe Lord 6.12.): Rauch, Stoff, Regen, Schnee, Bäume, Wasserwellen.
/// Ein Wert für alle, damit Regen, Rauch und Fahnen in dieselbe Richtung gehen.
/// Großwetter: Richtung dreht langsam, Stärke folgt dem Wetter (Storm 0..1, vom Wetter gesetzt). Örtlich: Böen,
/// mehr Wind in der Höhe und im offenen Gelände (Hochgebirge, Tagebau, Ödland), weniger im Wald.
/// Rein deterministisch aus Seed und Spielzeit, damit Speicherstände und Mehrfachaufrufe gleich bleiben.
/// </summary>
public static class Wind
{
    static ulong _seed = 1;
    static float _time;
    static WorldGen _w;
    static readonly Noise2 _n = new(0x3D1A5);

    /// <summary>Sturmstärke 0 (ruhig) bis 1 (Orkan); setzt das Wetter (EnvController), Standard leichter Wind.</summary>
    public static float Storm { get; set; } = 0.15f;

    /// <summary>Großwetter-Wind in m/s (x, z), ohne örtliche Einflüsse.</summary>
    public static Vector2 Global { get; private set; }

    public static void Init(WorldGen w, ulong seedHash) { _w = w; _seed = seedHash; _time = 0; Update(0); }

    /// <summary>Einmal je Bild: Zeit weiter, Sturmstärke weich zum Wetter hin (Gewitter böig, Nebel windstill).</summary>
    public static void Tick(float dt, LordSurvival.Env.WeatherKind weather)
    {
        float target = weather switch
        {
            LordSurvival.Env.WeatherKind.Nebel => 0.03f, LordSurvival.Env.WeatherKind.Klar => 0.1f, LordSurvival.Env.WeatherKind.Bewoelkt => 0.2f,
            LordSurvival.Env.WeatherKind.Regen => 0.35f, _ => 0.7f,
        };
        Storm += (target - Storm) * MathF.Min(1f, dt / 90f);
        Update(_time + dt);
    }

    /// <summary>Zeit in Sekunden setzen (Wind-Uhr).</summary>
    public static void Update(float gameSeconds)
    {
        _time = gameSeconds;
        float ph = (_seed % 1000) * 0.0063f;
        // Richtung: Westwind-Lage mit langsamer Drehung (Stunden), dazu etwas Pendeln
        float ang = MathF.PI + 0.9f * MathF.Sin(gameSeconds / 5400f + ph) + 0.35f * MathF.Sin(gameSeconds / 1300f + ph * 2.1f);
        float baseSpeed = 1.5f + Storm * 24f;   // 1,5 m/s ruhig … ~25 m/s Sturm
        Global = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * baseSpeed;
    }

    /// <summary>Wind an einer Stelle in m/s (x, y, z): Großwetter × Gelände × Böen. y bleibt klein (Aufwind an Hängen).</summary>
    public static Vector3 At(float x, float y, float z)
    {
        var g = Global;
        float exposure = 1f;
        if (_w != null)
        {
            float ground = _w.Height(x, z);
            float above = MathF.Max(0f, y - ground);
            exposure *= 0.55f + 0.45f * MathF.Min(1f, MathF.Log(1f + above) / MathF.Log(31f));   // Grenzschicht: am Boden schwächer
            exposure *= 1f - 0.45f * Math.Clamp(_w.Forest(x, z), 0f, 1f);                       // Wald bremst
            if (_w.Biomes != null)
                exposure *= 1f + 0.5f * _w.Biomes.Weight(x, z, Biome.Hochgebirge) + 0.25f * (_w.Biomes.Weight(x, z, Biome.Tagebau) + _w.Biomes.Weight(x, z, Biome.Oedland));
            exposure *= 1f + Math.Clamp((ground - 150f) / 400f, 0f, 0.6f);                     // höher = windiger
        }
        // Böen: wandern mit dem Wind über das Land
        float sp = g.Length();
        var dir = sp > 1e-3f ? g / sp : Vector2.Right;
        float u = (x * dir.X + z * dir.Y - sp * _time) * 0.012f, v = (-x * dir.Y + z * dir.X) * 0.02f;
        float gust = 1f + (0.25f + 0.35f * Storm) * _n.Fbm(u, v, 2);
        var h = g * exposure * gust;
        return new Vector3(h.X, 0f, h.Y);
    }
}
