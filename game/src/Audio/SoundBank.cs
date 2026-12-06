using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.Audio;

/// <summary>
/// Klangkatalog: Schlüssel → Varianten. Dateien liegen unter res://assets/sounds/&lt;ordner&gt;/&lt;schluessel&gt;_NN.ogg
/// (z. B. wetter/donner_nah_03.ogg) oder als Einzeldatei &lt;schluessel&gt;.ogg. Nie zweimal dieselbe Variante hintereinander,
/// Zufall Tonhöhe ±4 % und Lautstärke ±1,5 dB je Abspielen (KLANGREGELN 5). Fehlende Schlüssel bleiben still (einmal gemeldet).
/// </summary>
public sealed class SoundBank
{
    public const string Root = "res://assets/sounds/";
    readonly Dictionary<string, AudioStream[]> _sets = new();
    readonly Dictionary<string, int> _last = new();
    readonly HashSet<string> _missing = new();
    readonly Random _rng;

    public SoundBank(int seed = 0x50D) { _rng = new Random(seed); }

    /// <summary>Liest einen Ordner ein und gruppiert nach Schlüssel (Name ohne _NN und ohne _loop-Endung bleibt erhalten).</summary>
    public int LoadFolder(string folder)
    {
        string path = Root + folder.TrimEnd('/') + "/";
        using var dir = DirAccess.Open(path);
        if (dir == null) return 0;
        var groups = new SortedDictionary<string, List<string>>();
        foreach (var f0 in dir.GetFiles())
        {
            string f = f0.EndsWith(".import") ? f0[..^7] : f0;   // exportierte Spiele listen nur .import
            if (!f.EndsWith(".ogg") || f.StartsWith("00_")) continue;
            string stem = f[..^4];
            string key = StripIndex(stem);
            if (!groups.TryGetValue(key, out var l)) groups[key] = l = new List<string>();
            if (!l.Contains(path + f)) l.Add(path + f);
        }
        int n = 0;
        foreach (var (key, files) in groups)
        {
            files.Sort(StringComparer.Ordinal);
            var arr = new List<AudioStream>();
            foreach (var p in files) if (ResourceLoader.Load(p) is AudioStream s) { if (key.EndsWith("_loop") && s is AudioStreamOggVorbis o) o.Loop = true; arr.Add(s); }
            if (arr.Count > 0) { _sets[key] = arr.ToArray(); n += arr.Count; }
        }
        return n;
    }

    static string StripIndex(string stem)
    {
        int u = stem.LastIndexOf('_');
        if (u > 0 && u < stem.Length - 1 && int.TryParse(stem[(u + 1)..], out _)) return stem[..u];
        return stem;
    }

    public bool Has(string key) => _sets.ContainsKey(key);
    public int Count(string key) => _sets.TryGetValue(key, out var a) ? a.Length : 0;
    public IEnumerable<string> Keys => _sets.Keys;

    /// <summary>Nächste Variante ohne direkte Wiederholung; null, wenn der Schlüssel fehlt.</summary>
    public AudioStream Pick(string key)
    {
        if (!_sets.TryGetValue(key, out var a))
        {
            if (_missing.Add(key)) GD.Print($"Klang fehlt: {key}");
            return null;
        }
        if (a.Length == 1) return a[0];
        int last = _last.TryGetValue(key, out var l) ? l : -1;
        int i = _rng.Next(a.Length - (last >= 0 ? 1 : 0));
        if (last >= 0 && i >= last) i++;
        _last[key] = i;
        return a[i];
    }

    public float RandPitch(float spread = 0.04f) => 1f + ((float)_rng.NextDouble() * 2f - 1f) * spread;
    public float RandDb(float spread = 1.5f) => ((float)_rng.NextDouble() * 2f - 1f) * spread;
    public double Next01() => _rng.NextDouble();
}
