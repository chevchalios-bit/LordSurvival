using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Core;
using LordSurvival.Env;

namespace LordSurvival.World;

/// <summary>
/// Straßenabschnitt (M2-25, Kapitel 01a): Zustand 0 = intakt bis 1 = zerfallen.
/// Asphalt: Risse → Schlaglöcher → Bewuchs aus den Rändern; Feldwege: Spurrinnen und Gras in der Mitte.
/// </summary>
public sealed class RoadSection
{
    public const float Length = 25f;
    public int Road;
    public RoadClass Class;
    public Vector2 Pos;
    public float Wear0;      // Zustand bei Spielbeginn (Jahre ohne Pflege, je nach Klasse und Lage)
    public float Wear;       // aktueller Zustand
    public byte Level;       // sichtbare Stufe (0..15), bei Wechsel wird das Gelände neu aufgebaut
}

public sealed partial class WorldGen
{
    public readonly List<RoadSection> RoadSections = new();
    private ushort[] _roadSec;   // je Geländepunkt: Abschnitt + 1 (0 = keine Straße)

    private void BuildRoadSections()
    {
        _roadSec = new ushort[N * N];
        var r = new Rng(SeedHash ^ 0x0A5FA17);
        for (int ri = 0; ri < Roads.Count; ri++)
        {
            var road = Roads[ri];
            float total = 0;
            for (int k = 1; k < road.Points.Count; k++) total += road.Points[k - 1].DistanceTo(road.Points[k]);
            road.SecBase = RoadSections.Count;
            road.SecCount = Math.Max(1, (int)MathF.Ceiling(total / RoadSection.Length));
            float baseW = road.Class switch
            {
                RoadClass.Autobahn => 0.22f, RoadClass.Rampe => 0.28f, RoadClass.Bundesstrasse or RoadClass.Umgehung => 0.26f,
                RoadClass.Landstrasse => 0.32f, RoadClass.Kreisstrasse => 0.38f, RoadClass.Ortsstrasse => 0.3f,
                RoadClass.Feldweg => 0.45f, _ => 0.6f,
            };
            float roadVar = r.Range(-0.08f, 0.08f);
            for (int q = 0; q < road.SecCount; q++)
            {
                var pos = PointAlong(road, (q + 0.5f) * RoadSection.Length);
                var st = SettlementAt(pos.X, pos.Y);
                float town = st == null ? 0f : st.Type == SettlementType.City ? 0.18f : 0.05f;   // Ruinenstadt: Trümmer, Brände
                float w = Math.Clamp(baseW + roadVar + town + r.Range(-0.1f, 0.1f), 0.02f, 0.95f);
                RoadSections.Add(new RoadSection { Road = ri, Class = road.Class, Pos = pos, Wear0 = w, Wear = w, Level = RoadWear.LevelOf(w) });
            }
        }
        Log.AppendLine($"Straßenabschnitte für Verschleiß: {RoadSections.Count}");
    }

    private static Vector2 PointAlong(Road road, float sAt)
    {
        float acc = 0;
        for (int k = 0; k < road.Points.Count - 1; k++)
        {
            float l = road.Points[k].DistanceTo(road.Points[k + 1]);
            if (acc + l >= sAt) return road.Points[k].Lerp(road.Points[k + 1], Math.Clamp((sAt - acc) / MathF.Max(l, 1e-4f), 0, 1));
            acc += l;
        }
        return road.Points[^1];
    }

    /// <summary>Abschnitt an einem Geländepunkt (-1 = keine Straße).</summary>
    public int SectionAtIndex(int i, int j) => _roadSec[Math.Clamp(j, 0, N - 1) * N + Math.Clamp(i, 0, N - 1)] - 1;

    public int SectionAt(float x, float z)
    {
        var (i, j) = VertexOf(x, z);
        return SectionAtIndex(i, j);
    }

    /// <summary>Verschleiß am Geländepunkt für die Geländefarbe (Kanal B).</summary>
    public float WearAtIndex(int i, int j)
    {
        int s = SectionAtIndex(i, j);
        return s < 0 ? 0f : RoadSections[s].Wear;
    }
}

/// <summary>Fortschreibung des Straßenzustands über Spielzeit, Witterung und Nutzung (M2-25).</summary>
public static class RoadWear
{
    public static byte LevelOf(float w) => (byte)Math.Clamp((int)(w * 16f), 0, 15);

    /// <summary>Grundrate je Spieltag bei klarem Wetter (Feldwege und Pfade wachsen schneller zu).</summary>
    public static float BaseRate(RoadClass c) => c switch
    {
        // abgestimmt auf eine Spielzeit von einigen Monaten: bei klarem Wetter etwa eine sichtbare Stufe je 1–2 Monate, bei Regen doppelt so schnell
        RoadClass.Autobahn => 0.0006f, RoadClass.Rampe or RoadClass.Bundesstrasse or RoadClass.Umgehung => 0.0008f,
        RoadClass.Landstrasse or RoadClass.Ortsstrasse => 0.0009f, RoadClass.Kreisstrasse => 0.001f,
        RoadClass.Feldweg => 0.0016f, _ => 0.002f,
    };

    public static float WeatherFactor(WeatherKind k) => k switch
    {
        WeatherKind.Regen => 2.2f, WeatherKind.Gewitter => 4f, WeatherKind.Nebel => 1.15f, _ => 1f,
    };

    /// <summary>
    /// Zeit und Witterung: Wasser dringt durch vorhandene Risse ein, darum beschleunigt sich der Zerfall mit dem Zustand.
    /// freezeThaw (0..1) ist der Anteil an Frost-Tau-Wechseln, sobald es Temperatur und Jahreszeiten gibt (M6); bis dahin 0.
    /// Gibt die Abschnitte zurück, deren sichtbare Stufe sich geändert hat.
    /// </summary>
    public static List<int> Advance(WorldGen w, double hours, WeatherKind weather, float freezeThaw = 0f)
    {
        var changed = new List<int>();
        if (hours <= 0) return changed;
        float days = (float)(hours / 24.0), wf = WeatherFactor(weather) + 3f * freezeThaw;
        for (int i = 0; i < w.RoadSections.Count; i++)
        {
            var s = w.RoadSections[i];
            if (s.Wear >= 1f) continue;
            s.Wear = MathF.Min(1f, s.Wear + BaseRate(s.Class) * (1f + 1.5f * s.Wear) * wf * days);
            Mark(s, i, changed);
        }
        return changed;
    }

    /// <summary>Nutzung: Zombie-Sekunden (Horden) oder später Fahrzeuglast auf einem Abschnitt.</summary>
    public static int AddUsage(WorldGen w, float x, float z, float zombieSeconds, List<int> changed)
    {
        int si = w.SectionAt(x, z);
        if (si < 0) return -1;
        var s = w.RoadSections[si];
        bool soft = s.Class is RoadClass.Feldweg or RoadClass.Pfad;
        s.Wear = MathF.Min(1f, s.Wear + zombieSeconds * (soft ? 2.5e-6f : 1e-6f));
        Mark(s, si, changed);
        return si;
    }

    private static void Mark(RoadSection s, int i, List<int> changed)
    {
        byte lv = LevelOf(s.Wear);
        if (lv == s.Level) return;
        s.Level = lv;
        changed?.Add(i);
    }

    /// <summary>Unebenheit für Fahrzeuge (M3): Schlaglöcher ab mittlerem Zustand.</summary>
    public static float Roughness(WorldGen w, float x, float z)
    {
        int si = w.SectionAt(x, z);
        return si < 0 ? 0f : Math.Clamp((w.RoadSections[si].Wear - 0.45f) / 0.55f, 0f, 1f);
    }

    public static string Export(WorldGen w)
    {
        var b = new byte[w.RoadSections.Count];
        for (int i = 0; i < b.Length; i++) b[i] = (byte)MathF.Round(w.RoadSections[i].Wear * 255f);
        return Convert.ToBase64String(b);
    }

    public static bool Import(WorldGen w, string data)
    {
        if (string.IsNullOrEmpty(data)) return false;
        byte[] b;
        try { b = Convert.FromBase64String(data); } catch (FormatException) { return false; }
        if (b.Length != w.RoadSections.Count) return false;   // andere Weltfassung: Ausgangszustand behalten
        for (int i = 0; i < b.Length; i++) { var s = w.RoadSections[i]; s.Wear = b[i] / 255f; s.Level = LevelOf(s.Wear); }
        return true;
    }
}
