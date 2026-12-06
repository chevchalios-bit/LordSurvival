using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Händler (Kapitel 09 Handel, M5): Handelsposten in Kleinstädten, am Rand der Ruinenstadt und an einer Raststätte.
/// Eigene Mechanik nach dem Masterdokument: Öffnungszeiten, Schutzgebiet, Währung (Tauschmarken), Ankaufsgrenze je Tag,
/// Preisfaktor je Händler, Bestandswechsel alle drei Tage, Händlerstufe bestimmt das Angebot.
/// </summary>
public sealed class Trader
{
    public int Id, Settlement, Tier;
    public string Name, Place;
    public Vector3 Pos;          // Mitte des Verkaufsstands (Theke)
    public float Yaw;            // Blickrichtung der Theke
    public float PriceFactor;
    public const float SafeRadius = 22f;
    public const int OpenHour = 7, CloseHour = 19;
    public Vector2 P2 => new(Pos.X, Pos.Z);
}

/// <summary>Laufender Zustand eines Händlers (gespeichert).</summary>
public sealed class TraderState
{
    public int Period = -1;                       // Bestandsperiode (je 3 Spieltage)
    public Dictionary<string, int> Stock = new(); // Restbestand der laufenden Periode
    public int Day = -1;                          // Spieltag der Ankaufszählung
    public int BoughtToday;                       // heute vom Spieler angekauft (in Marken)
}

public static class Trade
{
    public const string Currency = "marken";
    public const int PeriodDays = 3;

    /// <summary>Grundwert je Gegenstand in Marken (Ankauf durch den Händler = 35 % davon, Verkauf = Wert × Preisfaktor).</summary>
    public static readonly Dictionary<string, int> Value = new()
    {
        ["konserve"] = 12, ["wasser"] = 10, ["brunnenwasser"] = 3, ["verband"] = 14, ["schiene"] = 22, ["stoff"] = 4,
        ["schrott"] = 5, ["holz"] = 3, ["rohr"] = 18, ["vorschlaghammer"] = 140, ["spitzhacke"] = 95, ["schaufel"] = 60,
        ["sicherung"] = 40, ["antibiotika"] = 75, ["forschungsakte"] = 160, ["laborbesteck"] = 70,
    };

    public static int SellPrice(Trader t, string id) => Math.Max(1, (int)MathF.Round(Value[id] * t.PriceFactor));
    public static int BuyPrice(Trader t, string id) => Math.Max(1, (int)MathF.Round(Value[id] * 0.35f / t.PriceFactor));
    public static int DailyLimit(Trader t) => 120 + 80 * t.Tier;
    public static bool IsOpen(double gameMinutes) { int h = (int)(gameMinutes / 60 % 24); return h >= Trader.OpenHour && h < Trader.CloseHour; }
    public static int DayOf(double gameMinutes) => (int)(gameMinutes / 1440);

    /// <summary>Angebot je Stufe: Grundversorgung, ab Stufe 2 Werkzeug und Arznei, ab 3 seltene Ware.</summary>
    public static Dictionary<string, int> RollStock(Trader t, int period, ulong seed)
    {
        var r = new Rng(Rng.Mix(seed, (ulong)(t.Id * 1009 + period * 7 + 1)));
        var s = new Dictionary<string, int>();
        void Add(string id, int min, int max, double chance = 1) { if (r.Chance(chance)) s[id] = r.Int(min, max + 1); }
        Add("konserve", 4, 10); Add("wasser", 4, 10); Add("verband", 2, 6); Add("stoff", 3, 8); Add("holz", 5, 12);
        Add("schiene", 1, 3, 0.7); Add("schrott", 3, 8, 0.6); Add("sicherung", 1, 2, 0.4);
        if (t.Tier >= 2) { Add("antibiotika", 1, 3, 0.8); Add("schaufel", 1, 1, 0.7); Add("spitzhacke", 1, 1, 0.5); Add("rohr", 1, 2, 0.6); }
        if (t.Tier >= 2) { Add("vorschlaghammer", 1, 1, 0.35); Add("laborbesteck", 1, 2, 0.3); }
        if (t.Tier == 1) { Add("schaufel", 1, 1, 0.35); Add("antibiotika", 1, 1, 0.3); }
        return s;
    }

    /// <summary>Bestand auf die laufende Periode bringen (Bestandswechsel), Tageszählung zurücksetzen.</summary>
    public static void Refresh(Trader t, TraderState st, double gameMinutes, ulong seed)
    {
        int day = DayOf(gameMinutes), period = day / PeriodDays;
        if (st.Period != period) { st.Period = period; st.Stock = RollStock(t, period, seed); }
        if (st.Day != day) { st.Day = day; st.BoughtToday = 0; }
    }

    /// <summary>Spieler kauft einen Gegenstand. Gibt eine Meldung zurück, null bei Erfolg.</summary>
    public static string Buy(Trader t, TraderState st, Inventory inv, string id)
    {
        if (!st.Stock.TryGetValue(id, out int left) || left <= 0) return "ausverkauft";
        int price = SellPrice(t, id);
        if (inv.Count(Currency) < price) return $"zu wenig Marken ({inv.Count(Currency)} von {price})";
        inv.Take(Currency, price); inv.Add(id, 1);
        st.Stock[id] = left - 1;
        return null;
    }

    /// <summary>Spieler verkauft einen Gegenstand. Ankaufsgrenze je Tag gilt.</summary>
    public static string Sell(Trader t, TraderState st, Inventory inv, string id)
    {
        if (!Value.ContainsKey(id)) return "nimmt der Händler nicht";
        if (inv.Count(id) <= 0) return "nicht im Gepäck";
        int price = BuyPrice(t, id);
        if (st.BoughtToday + price > DailyLimit(t)) return "für heute kauft der Händler nichts mehr an";
        inv.Take(id, 1); inv.Add(Currency, price);
        st.BoughtToday += price;
        return null;
    }

    private static readonly string[] Names = { "Brandt", "Kessler", "Wagner", "Lindner", "Ostermann", "Hoffmeister", "Rademacher", "Seidel" };

    /// <summary>Handelsposten setzen: je Kleinstadt einer, am Rand der Ruinenstadt einer, an einer Raststätte einer.</summary>
    public static void Place(WorldGen w, Rng r)
    {
        w.Traders.Clear();
        var hosts = new List<(int si, int tier, float rMin, float rMax)>();
        for (int si = 0; si < w.Settlements.Count; si++)
        {
            var s = w.Settlements[si];
            if (s.Type == SettlementType.Town) hosts.Add((si, 1, 8f, 60f));
            else if (s.Type == SettlementType.City) hosts.Add((si, 2, s.Radius * 0.72f, s.Radius * 1.0f));
        }
        var rest = w.Settlements.Select((s, i) => (s, i)).Where(x => x.s.Type == SettlementType.RestStop).OrderBy(x => x.s.Pos.Length()).FirstOrDefault();
        if (rest.s != null) hosts.Add((rest.i, 1, 10f, 40f));
        foreach (var (si, tier, rMin, rMax) in hosts)
        {
            var s = w.Settlements[si];
            float a0 = r.Range(0, MathF.Tau);
            bool done = false;
            for (float rad = rMin; rad <= rMax && !done; rad += 4f)
                for (int k = 0; k < 16 && !done; k++)
                {
                    float a = a0 + k * MathF.Tau / 16f;
                    float x = s.Pos.X + MathF.Cos(a) * rad, z = s.Pos.Y + MathF.Sin(a) * rad;
                    if (w.Obstacles.Inside(x, z, 5f) || w.Slope(x, z) > 0.2f || w.RoadMask(x, z) > 0.2f) continue;
                    if (w.DistanceToRoad(new Vector2(x, z), out var near) < (near?.Width ?? 0) / 2 + 3f) continue;
                    var (vi, vj) = w.VertexOf(x, z);
                    if (w.IsHole(vi, vj) || w.IsHole(vi - 1, vj - 1) || w.IsHole(vi - 1, vj) || w.IsHole(vi, vj - 1)) continue;
                    if (w.Bunkers.Any(b => b.Bounds.Grow(4f).HasPoint(new Vector3(x, b.Bounds.GetCenter().Y, z)))) continue;
                    if (w.Boards.Any(b => new Vector2(b.Pos.X, b.Pos.Z).DistanceTo(new Vector2(x, z)) < 8f)) continue;
                    // Theke zur nächsten Straße drehen, sonst zur Ortsmitte
                    var to = s.Pos;
                    w.DistanceToRoad(new Vector2(x, z), out var rd);
                    if (rd != null)
                    {
                        float best = float.MaxValue;
                        foreach (var p in rd.Points) { float d = p.DistanceTo(new Vector2(x, z)); if (d < best) { best = d; to = p; } }
                    }
                    float yaw = MathF.Atan2(to.X - x, to.Y - z);
                    int id = w.Traders.Count;
                    w.Traders.Add(new Trader
                    {
                        Id = id, Settlement = si, Tier = tier, Pos = new Vector3(x, w.Height(x, z), z), Yaw = yaw,
                        Name = "Handelsposten " + Names[(int)((w.SeedHash + (ulong)id * 13) % (ulong)Names.Length)],
                        Place = s.Type == SettlementType.RestStop ? "Raststätte" : s.Name,
                        PriceFactor = r.Range(0.9f, 1.15f),
                    });
                    done = true;
                }
        }
    }
}
