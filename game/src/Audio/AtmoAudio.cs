using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.Audio;

/// <summary>Raumart drinnen, bestimmt den Grundton (Raumton) unter den gedämpften Außenbetten.</summary>
public enum RoomKind : byte { Haus, Keller, Halle }

/// <summary>
/// Umgebungsklang je Biom (assets/sounds/atmo/EINBAU.md): Schichten Grund-Wind, Leben (Vögel tags, Insekten nachts),
/// Moor, Stadt-Wind mit Blech, Wasser (Bach/Fluss) und Raumton drinnen. Die Schichten haben verschiedene Längen
/// (24–81 s), dadurch wiederholt sich die Mischung erst nach Minuten. Pegel stehen in den Dateien.
/// Biom-Reihenfolge wie WorldGen.BiomeMaps: 0 Buchenwald, 1 Aue/Moor, 2 Bergwald, 3 Brandgebiet, 4 Tagebau/Dünen, 5 Hochgebirge, 6 Ödland.
/// </summary>
public partial class AtmoAudio : Node
{
    public const int BiomeCount = 7;
    SoundBank _bank;
    readonly Dictionary<string, AudioStreamPlayer> _beds = new();
    readonly Dictionary<string, float> _gain = new();
    readonly Dictionary<string, float> _target = new();
    readonly List<string> _bedKeys = new();

    /// <summary>Biom-Gewichte am Hörer (Summe etwa 1); Länge 7.</summary>
    public readonly float[] Biome = { 1, 0, 0, 0, 0, 0, 0 };
    public float Daylight = 1f, Town, Brook, River, Indoor, Rain, Wind = 0.3f;
    public RoomKind Room = RoomKind.Haus;

    public static readonly string[] Keys =
    {
        "wind_wald_leicht_loop", "wind_offen_loop", "wind_gebirge_loop", "voegel_tag_loop", "insekten_nacht_loop",
        "moor_loop", "stadt_wind_blech_loop", "bach_loop", "fluss_loop", "raum_haus_loop", "raum_keller_loop", "raum_halle_loop",
    };

    // Schichtanteil (Leistung) je Biom: Windwald, Windoffen, Windgebirge, Vögel, Insekten, Moor
    static readonly float[,] Mix =
    {
        { 1.0f, 0.0f, 0.0f, 1.0f, 1.0f, 0.0f },   // Buchenwald
        { 0.7f, 0.0f, 0.0f, 0.6f, 1.0f, 1.0f },   // Aue/Moor
        { 0.8f, 0.0f, 0.4f, 0.6f, 0.5f, 0.0f },   // Bergwald
        { 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f },   // Brandgebiet: tot, nur Wind
        { 0.0f, 1.0f, 0.0f, 0.0f, 0.1f, 0.0f },   // Tagebau/Dünen
        { 0.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f },   // Hochgebirge
        { 0.0f, 0.8f, 0.0f, 0.1f, 0.3f, 0.0f },   // Ödland
    };

    public void Init(SoundBank bank) => _bank = bank;

    /// <summary>Zielpegel aller Schichten (reine Rechnung, testbar, ohne Speicheranforderung).</summary>
    public static void FillTargets(Dictionary<string, float> t, float[] biome, float daylight, float town, float brook, float river,
                                   float indoor, RoomKind room, float rain, float wind)
    {
        float ww = 0, wo = 0, wg = 0, vo = 0, ins = 0, mo = 0, sum = 0;
        for (int b = 0; b < BiomeCount && b < biome.Length; b++)
        {
            float w = Math.Max(0f, biome[b]); sum += w;
            ww += w * Mix[b, 0]; wo += w * Mix[b, 1]; wg += w * Mix[b, 2]; vo += w * Mix[b, 3]; ins += w * Mix[b, 4]; mo += w * Mix[b, 5];
        }
        if (sum > 1e-4f) { ww /= sum; wo /= sum; wg /= sum; vo /= sum; ins /= sum; mo /= sum; }
        daylight = Math.Clamp(daylight, 0f, 1f); town = Math.Clamp(town, 0f, 1f); rain = Math.Clamp(rain, 0f, 1f);
        float outside = 1f - 0.874f * Math.Clamp(indoor, 0f, 1f);     // innen −18 dB wie beim Wetter
        float nature = 1f - 0.7f * town;                                // in der toten Stadt weniger Natur
        float windMod = 0.6f + 0.6f * Math.Clamp(wind, 0f, 1f);         // stärkerer Wind = lauterer Grundwind
        float day = Smooth(daylight, 0.15f, 0.45f), night = Smooth(1f - daylight, 0.55f, 0.85f);
        float life = 1f - 0.85f * rain;                                 // bei Regen schweigen Vögel und Insekten fast
        t["wind_wald_leicht_loop"] = MathF.Sqrt(ww * nature) * windMod * outside;
        t["wind_offen_loop"] = MathF.Sqrt(wo * nature) * windMod * outside;
        t["wind_gebirge_loop"] = MathF.Sqrt(wg) * windMod * outside;
        t["voegel_tag_loop"] = MathF.Sqrt(vo * nature) * day * life * outside;
        t["insekten_nacht_loop"] = MathF.Sqrt(ins * nature) * night * life * outside;
        t["moor_loop"] = MathF.Sqrt(mo * nature) * outside;
        t["stadt_wind_blech_loop"] = MathF.Sqrt(town) * windMod * outside;
        t["bach_loop"] = Math.Clamp(brook, 0f, 1f) * outside;
        t["fluss_loop"] = Math.Clamp(river, 0f, 1f) * outside;
        float ind = Math.Clamp(indoor, 0f, 1f);
        t["raum_haus_loop"] = room == RoomKind.Haus ? ind : 0f;
        t["raum_keller_loop"] = room == RoomKind.Keller ? ind : 0f;
        t["raum_halle_loop"] = room == RoomKind.Halle ? ind : 0f;
    }

    static float Smooth(float x, float a, float b) { float u = Math.Clamp((x - a) / (b - a), 0f, 1f); return u * u * (3 - 2 * u); }

    void MakeBed(string key)
    {
        if (_beds.ContainsKey(key) || !_bank.Has(key)) return;
        var p = new AudioStreamPlayer { Stream = _bank.Pick(key), Bus = AudioBuses.Atmo, VolumeDb = -80f };
        AddChild(p); _beds[key] = p; _gain[key] = 0f; _target[key] = 0f; _bedKeys.Add(key);
    }

    public override void _Process(double delta) { long sysT0 = LordSurvival.Core.SysTime.Start(); ProcessGemessen(delta); LordSurvival.Core.SysTime.Klang(sysT0); }

    private void ProcessGemessen(double delta)
    {
        if (_bank == null) return;
        if (_bedKeys.Count < Keys.Length) foreach (var k in Keys) MakeBed(k);
        FillTargets(_target, Biome, Daylight, Town, Brook, River, Indoor, Room, Rain, Wind);
        float a = (float)Math.Clamp(delta / 3.0, 0, 1);     // ~3 s Überblendung (Biomwechsel ist langsam)
        for (int i = 0; i < _bedKeys.Count; i++)
        {
            string k = _bedKeys[i]; var p = _beds[k];
            float g = _gain[k] + (_target.TryGetValue(k, out var tg) ? tg - _gain[k] : -_gain[k]) * a;
            _gain[k] = g;
            if (g < 0.002f) { if (p.Playing) p.Stop(); continue; }
            if (!p.Playing) p.Play((float)(_bank.Next01() * Math.Max(0.1, p.Stream.GetLength() - 1)));
            p.VolumeDb = Mathf.LinearToDb(g);
        }
    }
}
