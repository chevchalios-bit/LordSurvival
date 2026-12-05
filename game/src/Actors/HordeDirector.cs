using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Actors;

/// <summary>Eine wandernde Horde (Kapitel 10b): eigenständiges Weltereignis mit Route, Mitgliedern und Verlusten.</summary>
public sealed class Horde
{
    public int Id;
    public int SizeClass;          // 0..3
    public int Size;
    public int Alive;
    public int Losses;
    public float Speed;            // m/s
    public float Width;
    public double SpawnedAtHours;
    public bool Announced;
    public Vector2[] Route = Array.Empty<Vector2>();
    public float[] Cum = Array.Empty<float>();
    public float Length;

    public void BuildCum()
    {
        Cum = new float[Route.Length];
        for (int k = 1; k < Route.Length; k++) Cum[k] = Cum[k - 1] + Route[k].DistanceTo(Route[k - 1]);
        Length = Cum.Length > 0 ? Cum[^1] : 0;
    }

    public Vector2 PointAt(float s, float lat)
    {
        int seg = 0;
        if (s <= 0) seg = 0;
        else if (s >= Length) seg = Route.Length - 2;
        else while (seg < Route.Length - 2 && Cum[seg + 1] < s) seg++;
        var a = Route[seg]; var b = Route[seg + 1];
        float segLen = MathF.Max(0.01f, Cum[seg + 1] - Cum[seg]);
        float t = (s - Cum[seg]) / segLen; // darf <0 oder >1 sein (Vorlauf/Auslauf)
        var dir = (b - a) / segLen;
        var perp = new Vector2(-dir.Y, dir.X);
        return a + dir * (t * segLen) + perp * lat;
    }
}

public sealed class HordeDirector
{
    // Kapitel 10b: 55 % 40–79, 30 % 80–149, 12 % 150–249, 3 % 250–400
    public static readonly float[] ClassWeights = { 0.55f, 0.30f, 0.12f, 0.03f };
    public static readonly int[] ClassMin = { 40, 80, 150, 250 };
    public static readonly int[] ClassMax = { 79, 149, 249, 400 };
    public const float MinIntervalHours = 6f, MaxIntervalHours = 24f;

    public readonly Dictionary<int, Horde> Hordes = new();
    public double NextEventHours;
    public int NextId = 1;
    public int MaxParallel = 3;
    private readonly WorldGen _w;
    private readonly Rng _rng;

    public HordeDirector(WorldGen w, ulong seed, double nowHours)
    {
        _w = w;
        _rng = new Rng(seed ^ 0x40D0E5);
        NextEventHours = nowHours + _rng.Range(MinIntervalHours, MaxIntervalHours);
    }

    public Horde Get(int id) => Hordes.TryGetValue(id, out var h) ? h : null;

    /// <summary>Mitglied hat das Routenende erreicht und verlässt die Region (kein Verlust).</summary>
    public void ReportExit(int id)
    {
        if (Hordes.TryGetValue(id, out var h)) h.Alive--;
    }

    public void ReportLoss(int id)
    {
        if (Hordes.TryGetValue(id, out var h)) { h.Losses++; h.Alive--; }
    }

    public static void SampleEvent(Rng r, out int cls, out int size, out float intervalHours)
    {
        double x = r.Next(), acc = 0;
        cls = 3;
        for (int c = 0; c < 4; c++) { acc += ClassWeights[c]; if (x < acc) { cls = c; break; } }
        size = r.Int(ClassMin[cls], ClassMax[cls] + 1);
        intervalHours = r.Range(MinIntervalHours, MaxIntervalHours);
    }

    /// <summary>Prüft die Weltuhr und startet bei Fälligkeit einen neuen Zug.</summary>
    public Horde Update(double nowHours, Vector3 player, ZombieSim sim, Random rnd)
    {
        // aufgelöste Horden entfernen
        List<int> dead = null;
        foreach (var h in Hordes.Values) if (h.Alive <= 0) (dead ??= new()).Add(h.Id);
        if (dead != null) foreach (int id in dead) Hordes.Remove(id);

        if (nowHours < NextEventHours) return null;
        SampleEvent(_rng, out int cls, out int size, out float interval);
        if (Hordes.Count >= MaxParallel) { NextEventHours = nowHours + 1.0; return null; } // verschieben statt verwerfen
        NextEventHours = nowHours + interval;
        return Spawn(cls, size, nowHours, new Vector2(player.X, player.Z), sim, rnd);
    }

    public Horde Spawn(int cls, int size, double nowHours, Vector2 player, ZombieSim sim, Random rnd, Vector2? forcedVia = null)
    {
        float limit = _w.Half - 240f;
        Vector2 via;
        if (forcedVia.HasValue) via = forcedVia.Value;
        else
        {
            var near = _w.Settlements.FindAll(s => s.Pos.DistanceTo(player) < 1000 && s.Type is not SettlementType.Hut);
            if (near.Count > 0 && _rng.Chance(0.6)) via = near[_rng.Int(0, near.Count)].Pos;
            else via = player + new Vector2(_rng.Range(-650, 650), _rng.Range(-650, 650));
        }
        via = new Vector2(Math.Clamp(via.X, -limit, limit), Math.Clamp(via.Y, -limit, limit));

        Vector2 start = default, end = default;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            float ang = _rng.Range(0, MathF.Tau);
            var dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
            start = Clamp(via - dir * _rng.Range(800, 1100), limit);
            end = Clamp(via + dir * _rng.Range(1000, 1400), limit);
            // Ausgangspunkt außerhalb direkter Sicht
            if (start.DistanceTo(player) > 380 && start.DistanceTo(via) > 300) break;
        }

        var route = new List<Vector2> { start };
        route.Add(SnapToRoad(start.Lerp(via, 0.5f) + Jitter(140)));
        route.Add(via);
        route.Add(SnapToRoad(via.Lerp(end, 0.5f) + Jitter(140)));
        route.Add(end);

        var h = new Horde
        {
            Id = NextId++, SizeClass = cls, Size = size, Alive = 0, SpawnedAtHours = nowHours,
            Speed = _rng.Range(0.9f, 1.4f), Width = 6f + MathF.Sqrt(size) * 2.2f,
            Route = route.ToArray(),
        };
        h.BuildCum();
        Hordes[h.Id] = h;

        for (int k = 0; k < size; k++)
        {
            double part = rnd.NextDouble();
            float s = part < 0.12 ? _rng.Range(15, 45) : part < 0.87 ? _rng.Range(-55, 10) : _rng.Range(-180, -70);
            float lat = (float)((rnd.NextDouble() + rnd.NextDouble() - 1.0) * h.Width);
            var p = h.PointAt(s, lat);
            int i = sim.Spawn(p.X, p.Y, rnd, ZState.Horde, h.Id);
            if (i < 0) break;
            sim.RouteS[i] = s; sim.Lat[i] = lat;
            h.Alive++;
        }
        h.Size = h.Alive;
        return h;
    }

    private Vector2 Jitter(float r) => new(_rng.Range(-r, r), _rng.Range(-r, r));
    private static Vector2 Clamp(Vector2 p, float l) => new(Math.Clamp(p.X, -l, l), Math.Clamp(p.Y, -l, l));

    private Vector2 SnapToRoad(Vector2 p)
    {
        Vector2 best = p; float bd = 220f;
        foreach (var road in _w.Roads)
        {
            if (road.Overgrown) continue;
            foreach (var q in road.Points)
            {
                float d = q.DistanceTo(p);
                if (d < bd) { bd = d; best = q; }
            }
        }
        return best;
    }

    /// <summary>Ankündigung über Geräusche, ohne automatische Kenntnis der Spielerposition (Kapitel 10b, Wahrnehmung).</summary>
    public string CheckAnnounce(Vector3 player, ZombieSim sim)
    {
        if (Hordes.Count == 0) return null;
        var nearest = new Dictionary<int, (float d, float x, float z)>();
        for (int i = 0; i < ZombieSim.Capacity; i++)
        {
            int id = sim.HordeId[i];
            if (id < 0 || sim.State[i] == ZState.Free) continue;
            float dx = sim.X[i] - player.X, dz = sim.Z[i] - player.Z, d = dx * dx + dz * dz;
            if (!nearest.TryGetValue(id, out var cur) || d < cur.d) nearest[id] = (d, sim.X[i], sim.Z[i]);
        }
        foreach (var (id, v) in nearest)
        {
            var h = Get(id);
            if (h == null) continue;
            float dist = MathF.Sqrt(v.d);
            if (!h.Announced && dist < 230f)
            {
                h.Announced = true;
                string dir = Compass.Name(MathF.Atan2(v.x - player.X, -(v.z - player.Z)));
                string size = h.Size >= 150 ? "Hunderte Schritte" : "Viele Schritte";
                return $"{size} und entfernte Stimmen aus Richtung {dir}. Eine Horde zieht vorbei.";
            }
            if (h.Announced && dist > 450f) h.Announced = false;
        }
        return null;
    }

    public float NearestHordeDistance(Vector3 player, ZombieSim sim)
    {
        float best = float.MaxValue;
        for (int i = 0; i < ZombieSim.Capacity; i += 3)
        {
            if (sim.HordeId[i] < 0 || sim.State[i] == ZState.Free) continue;
            float dx = sim.X[i] - player.X, dz = sim.Z[i] - player.Z;
            best = MathF.Min(best, dx * dx + dz * dz);
        }
        return MathF.Sqrt(best);
    }
}

public static class Compass
{
    private static readonly string[] Names = { "Norden", "Nordosten", "Osten", "Südosten", "Süden", "Südwesten", "Westen", "Nordwesten" };
    private static readonly string[] Short = { "N", "NO", "O", "SO", "S", "SW", "W", "NW" };

    /// <summary>Winkel im Uhrzeigersinn ab Norden (-Z), Radiant.</summary>
    public static string Name(float ang) => Names[Index(ang)];
    public static string Abbr(float ang) => Short[Index(ang)];

    private static int Index(float ang)
    {
        float deg = ang * 180f / MathF.PI;
        deg = (deg % 360 + 360) % 360;
        return (int)MathF.Round(deg / 45f) % 8;
    }
}
