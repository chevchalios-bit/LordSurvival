using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Eine gefundene Schatzkarte (gespeichert): vergrabenes Versteck an einer festen Stelle.</summary>
public sealed class TreasureMap
{
    public int Serial;
    public float X, Z;          // Versteck
    public int Tier;            // 1–3: Umfang der Beute
    public string Hint;
    public bool Found;
    public Vector2 Spot => new(X, Z);
}

/// <summary>
/// Schatzkarten (Kapitel 09: „Herausforderungen und Schatzkarten unabhängig verfolgen“). Eine Karte aus einer Kiste
/// zeigt ein Versteck 250–900 m entfernt im offenen Gelände, beschrieben nach dem nächsten Ort und der Umgebung.
/// Am Versteck liegt ein kleiner Steinhaufen; graben (mindestens 0,8 m tief, höchstens 2,5 m daneben) legt die Kiste frei.
/// </summary>
public static class Treasure
{
    public const string Item = "schatzkarte";
    public const float FindRadius = 2.5f, Depth = 0.8f, NearRadius = 8f;

    /// <summary>
    /// Die Karte bleibt als Gegenstand im Rucksack, bis ihr Versteck ausgegraben ist (Lord 17.12.: „Schatzkarte nicht im Rucksack“).
    /// Je offene Karte gehört ein Stück im Rucksack; nur Stücke darüber sind neu und müssen noch gelesen werden.
    /// </summary>
    public static int Unread(int held, int open) => Math.Max(0, held - open);

    /// <summary>Alter Spielstand: Karten wurden früher beim Lesen verbraucht → fehlende Stücke für offene Karten nachlegen.</summary>
    public static int Missing(int held, int open) => Math.Max(0, open - held);

    public static TreasureMap Make(WorldGen w, ulong seed, int serial, Vector2 from)
    {
        var r = new Rng(Rng.Mix(seed ^ 0x5C4A7, (ulong)serial));
        for (int k = 0; k < 400; k++)
        {
            float a = r.Range(0, MathF.Tau), d = r.Range(250f, 900f);
            var p = from + new Vector2(MathF.Cos(a), MathF.Sin(a)) * d;
            if (MathF.Abs(p.X) > w.Half - 60 || MathF.Abs(p.Y) > w.Half - 60) continue;
            if (w.Obstacles.Inside(p.X, p.Y, 12f) || w.RoadMask(p.X, p.Y) > 0.01f || w.Slope(p.X, p.Y) > 0.3f) continue;
            if (w.SettlementAt(p.X, p.Y, 30f) != null) continue;
            if (w.Bunkers.Any(b => b.Bounds.Grow(8f).HasPoint(new Vector3(p.X, b.Bounds.GetCenter().Y, p.Y)))) continue;
            if (w.Height(p.X, p.Y) > 135f) continue;
            int tier = r.Chance(0.15) ? 3 : r.Chance(0.4) ? 2 : 1;
            return new TreasureMap { Serial = serial, X = p.X, Z = p.Y, Tier = tier, Hint = Describe(w, p) };
        }
        return null;
    }

    public static string Describe(WorldGen w, Vector2 p)
    {
        Settlement best = null; float bd = float.MaxValue;
        foreach (var s in w.Settlements)
        {
            if (s.Type is not (SettlementType.Town or SettlementType.City or SettlementType.Village or SettlementType.Hamlet or SettlementType.Farm)) continue;
            float d = s.Pos.DistanceTo(p);
            if (d < bd) { bd = d; best = s; }
        }
        float f = w.Forest(p.X, p.Y);
        string land = f > 0.55f ? "mitten im Wald" : f > 0.2f ? "am Waldrand" : "auf freiem Feld";
        if (best == null) return $"Ein Kreuz {land}, unter einem Steinhaufen";
        string dir = QuestGen.Direction(best.Pos, p, out float dist);
        return $"Ein Kreuz {land}, etwa {MathF.Round(dist / 50f) * 50f:0} m {dir} von {best.Name}, unter einem Steinhaufen";
    }

    public static Dictionary<string, int> Loot(TreasureMap m)
    {
        var r = new Rng(Rng.Mix(0x7EA5, (ulong)m.Serial * 31 + (ulong)m.Tier));
        var res = new Dictionary<string, int> { [Trade.Currency] = r.Int(30, 61) * m.Tier };
        void Add(string id, int a, int b, double ch = 1) { if (r.Chance(ch)) res[id] = res.GetValueOrDefault(id) + r.Int(a, b + 1); }
        Add("konserve", 2, 4); Add("verband", 1, 3);
        if (m.Tier >= 2) { Add("antibiotika", 1, 2); Add("sicherung", 1, 1, 0.5); Add("spitzhacke", 1, 1, 0.3); }
        if (m.Tier >= 3) { Add("vorschlaghammer", 1, 1, 0.6); Add("forschungsakte", 1, 1, 0.5); Add("laborbesteck", 1, 2, 0.5); }
        return res;
    }

    /// <summary>Steinhaufen als Markierung am Versteck.</summary>
    public static Node3D Marker(WorldGen w, TreasureMap m)
    {
        var root = new Node3D { Position = new Vector3(m.X, w.Height(m.X, m.Z), m.Z) };
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.42f, 0.41f, 0.39f), Roughness = 0.9f };
        var r = new Rng((ulong)m.Serial * 977 + 5);
        for (int k = 0; k < 7; k++)
        {
            float a = r.Range(0, MathF.Tau), d = k == 0 ? 0 : r.Range(0.15f, 0.45f), s = r.Range(0.16f, 0.3f) * (k == 0 ? 1.4f : 1f);
            root.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = s, Height = s * 1.3f, RadialSegments = 7, Rings = 4, Material = mat },
                Position = new Vector3(MathF.Cos(a) * d, s * 0.4f + (k == 0 ? 0.1f : 0), MathF.Sin(a) * d),
                Rotation = new Vector3(r.Range(-0.4f, 0.4f), a, 0), VisibilityRangeEnd = 120f,
            });
        }
        return root;
    }
}

/// <summary>Herausforderung (Kapitel 09): festes Ziel über das ganze Spiel, Lohn in Tauschmarken.</summary>
public sealed record Challenge(string Id, string Title, string Stat, int Target, int Reward);

public static class Challenges
{
    public static readonly Challenge[] All =
    {
        new("kill25", "Erste Gegenwehr", "kills", 25, 30),
        new("kill150", "Aufräumer", "kills", 150, 80),
        new("kill600", "Hordenbrecher", "kills", 600, 200),
        new("orte5", "Kundschafter", "orte", 5, 25),
        new("orte20", "Landvermesser", "orte", 20, 90),
        new("auftr3", "Verlässlich", "auftraege", 3, 40),
        new("auftr12", "Gefragt", "auftraege", 12, 120),
        new("schatz1", "Kartenleser", "schaetze", 1, 30),
        new("schatz5", "Schatzgräber", "schaetze", 5, 120),
        new("bunker3", "Tiefgänger", "anlagen", 3, 60),
        new("tage3", "Drei Nächte", "tage", 3, 40),
        new("tage10", "Zäh", "tage", 10, 150),
        new("handel", "Stammkunde", "ruf", 3, 60),
    };

    public static string StatName(string s) => s switch
    {
        "kills" => "Befallene erledigt", "orte" => "Orte entdeckt", "auftraege" => "Aufträge erledigt", "schaetze" => "Verstecke ausgegraben",
        "anlagen" => "Anlagen betreten", "tage" => "Tage überlebt", "ruf" => "höchste Rufstufe bei einem Händler", _ => s,
    };

    /// <summary>Neu erreichte Herausforderungen (noch nicht in <paramref name="done"/>).</summary>
    public static List<Challenge> Check(Func<string, int> stat, HashSet<string> done)
        => All.Where(c => !done.Contains(c.Id) && stat(c.Stat) >= c.Target).ToList();
}
