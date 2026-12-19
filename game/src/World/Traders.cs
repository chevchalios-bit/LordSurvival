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
    public int Rep;                               // Ruf beim Händler (Punkte aus Aufträgen und Handel)
    public int Volume;                            // Handelsumsatz in Marken seit dem letzten Rufpunkt
}

public static class Trade
{
    public const string Currency = "marken";
    public const int PeriodDays = 3;

    /// <summary>Grundwert je Gegenstand in Marken (Ankauf durch den Händler = 35 % davon, Verkauf = Wert × Preisfaktor).</summary>
    public static readonly Dictionary<string, int> Value = new()
    {
        ["landanspruch"] = 300 /* Platzhalterwert, OFFEN: Vorbildwert nicht gelesen; wird nur nicht angeboten */, ["konserve"] = 12, ["wasser"] = 10, ["brunnenwasser"] = 3, ["verband"] = 14, ["schiene"] = 22, ["stoff"] = 4,
        ["schrott"] = 5, ["holz"] = 3, ["rohr"] = 18, ["vorschlaghammer"] = 140, ["spitzhacke"] = 95, ["schaufel"] = 60, ["axt"] = 80,
        ["sicherung"] = 40, ["antibiotika"] = 75, ["forschungsakte"] = 160, ["laborbesteck"] = 70,
        ["stein"] = 2, ["lehm"] = 2, ["naegel"] = 1, ["brett"] = 4, ["holzkohle"] = 4, ["blech"] = 12, ["kochtopf"] = 35, ["zement"] = 10,
        // Game Designer 7.12. (docs/SPIELREGELN.md R-H1): jeder handelbare Gegenstand hat einen Grundwert
        ["machete"] = 45, ["keule"] = 8, ["eintopf"] = 18, ["leere_flasche"] = 2, ["schatzkarte"] = 25,
        // Waffen-Designer 8.12. (Grundgerüst Makarov, Vorschlag zur Abnahme durch den Game Designer): Pistole über Vorschlaghammer, Patrone 2 Marken
        ["makarov_pm"] = 180, ["munition_9x18"] = 5,   // Patrone 5 (R-W3: Spitze 1 + Pulver 2 + Hülse 1 + Arbeit)
    };

    /// <summary>Nie handelbar: Währung selbst und Auftragsgut (gehört dem Auftraggeber).</summary>
    public static readonly HashSet<string> NotTradable = new() { "marken", "auftragsgut", "teichwasser" };   // Teichwasser: wertlos, nur abkochen
    /// <summary>Aufschlag für Arbeit auf den Zutatenwert bei hergestellten Gegenständen ohne festen Grundwert.</summary>
    public const float CraftMarkup = 1.15f;

    /// <summary>
    /// Hergestellte Gegenstände ohne festen Grundwert (Bauteile, Bausätze, Ziegel, Mörtel, Betonmischung) bekommen ihren Wert
    /// aus dem Rezept: Summe der Zutatenwerte × 1,15 je Stück, mindestens 1 (R-H2). Billigstes Rezept zählt.
    /// </summary>
    static Trade()
    {
        WeaponParts.AddValues(Value);   // Grundwerte der Waffenteile (R-W2)
        for (int pass = 0; pass < 4; pass++)
            foreach (var r in Craft.All)
            {
                string id = r.Out.id;
                if (NotTradable.Contains(id) || Value.ContainsKey(id) && pass == 0 || r.Station == StationKind.Werkbank && r.Category == "Wiederverwertung") continue;
                if (!r.In.All(x => Value.ContainsKey(x.id))) continue;
                int v = Math.Max(1, (int)MathF.Round(r.In.Sum(x => Value[x.id] * x.n) * CraftMarkup / Math.Max(1, r.Out.n)));
                if (!Value.TryGetValue(id, out int old) || (Derived.Contains(id) && v < old)) { Value[id] = v; Derived.Add(id); }
                if (!CraftValue.TryGetValue(id, out int cv) || v < cv) CraftValue[id] = v;
            }
    }
    /// <summary>Herstellwert (Zutaten × 1,15) je herstellbarem Gegenstand, billigstes Rezept.</summary>
    public static readonly Dictionary<string, int> CraftValue = new();
    /// <summary>Ankaufsgrundlage (R-H3): Händler kaufen Herstellbares höchstens zum Herstellwert an, sonst lohnt Herstellen und Verkaufen.</summary>
    public static int BuyBase(string id) => CraftValue.TryGetValue(id, out int cv) ? Math.Min(cv, Value[id]) : Value[id];
    /// <summary>Gegenstände, deren Grundwert aus dem Rezept stammt.</summary>
    public static readonly HashSet<string> Derived = new();

    /// <summary>Händlerruf: Stufen 0–4 ab 0/3/8/15/25 Punkten. Jede Stufe macht 4 % billiger und zahlt 4 % mehr; ab Stufe 2 Ware der nächsten Händlerstufe.</summary>
    public static readonly int[] RepSteps = { 0, 3, 8, 15, 25 };
    public static int RepLevel(int rep) { int l = 0; for (int i = 1; i < RepSteps.Length; i++) if (rep >= RepSteps[i]) l = i; return l; }
    public static string RepName(int lvl) => lvl switch { 0 => "unbekannt", 1 => "bekannt", 2 => "geschätzt", 3 => "vertraut", _ => "Stammkunde" };
    public const int VolumePerRep = 150;
    public static int SellPrice(Trader t, string id, int lvl = 0) => Math.Max(1, (int)MathF.Round(Value[id] * t.PriceFactor * (1f - 0.04f * lvl) * GameRules.TraderPrice));   // Einstellung haendler_preise: Spieler zahlt mehr bei >100 %
    /// <summary>Ankaufspreis; 0 = zu wenig wert, der Händler nimmt es nicht (R-H3, z. B. einzelne Nägel).</summary>
    public static int BuyPrice(Trader t, string id, int lvl = 0) => Math.Max(0, (int)MathF.Round(BuyBase(id) * 0.35f / t.PriceFactor * (1f + 0.04f * lvl) / GameRules.TraderPrice));   // …und bekommt weniger
    /// <summary>Umsatz zählt zum Ruf: je 150 Marken ein Punkt.</summary>
    public static void AddVolume(TraderState st, int marken)
    {
        st.Volume += marken;
        while (st.Volume >= VolumePerRep) { st.Volume -= VolumePerRep; st.Rep++; }
    }
    public static int DailyLimit(Trader t) => 120 + 80 * t.Tier;
    public static bool IsOpen(double gameMinutes) { int h = (int)(gameMinutes / 60 % 24); return h >= Trader.OpenHour && h < Trader.CloseHour; }
    public static int DayOf(double gameMinutes) => (int)(gameMinutes / 1440);

    /// <summary>Angebot je Stufe: Grundversorgung, ab Stufe 2 Werkzeug und Arznei, ab 3 seltene Ware.</summary>
    public static Dictionary<string, int> RollStock(Trader t, int period, ulong seed, int lvl = 0)
    {
        int tier = t.Tier + (lvl >= 2 ? 1 : 0);
        var r = new Rng(Rng.Mix(seed, (ulong)(t.Id * 1009 + period * 7 + 1)));
        var s = new Dictionary<string, int>();
        void Add(string id, int min, int max, double chance = 1) { if (r.Chance(chance)) s[id] = r.Int(min, max + 1); }
        Add("konserve", 4, 10); Add("wasser", 4, 10); Add("verband", 2, 6); Add("stoff", 3, 8); Add("holz", 5, 12);
        Add("schiene", 1, 3, 0.7); Add("schrott", 3, 8, 0.6); Add("sicherung", 1, 2, 0.4);
        Add("stein", 4, 12, 0.8); Add("naegel", 6, 20, 0.6); Add("kochtopf", 1, 1, 0.4); Add("brett", 4, 12, 0.5);
        if (tier >= 2) { Add("antibiotika", 1, 3, 0.8); Add("schaufel", 1, 1, 0.7); Add("spitzhacke", 1, 1, 0.5); Add("rohr", 1, 2, 0.6); }
        if (tier >= 2) { Add("vorschlaghammer", 1, 1, 0.35); Add("laborbesteck", 1, 2, 0.3); }
        if (tier >= 3) { Add("vorschlaghammer", 1, 2, 0.6); Add("forschungsakte", 1, 1, 0.25); Add("antibiotika", 2, 4, 0.9); }
        if (tier == 1) { Add("schaufel", 1, 1, 0.35); Add("antibiotika", 1, 1, 0.3); }
        // Waffen (R-W1, 8.12.): Patronen ab Stufe 2, Makarov selten ab Stufe 2, häufiger ab 3
        if (tier >= 2) { Add("munition_9x18", 10, 30, 0.7); Add("makarov_pm", 1, 1, tier >= 3 ? 0.35 : 0.15); }
        if (tier >= 2) { Add("teil_pistole_rahmen", 1, 1, 0.25); Add("teil_pistole_schlitten", 1, 1, 0.25); Add("teil_pistole_lauf", 1, 1, 0.2); Add("teil_pistole_magazin", 1, 2, 0.35); Add("teil_federsatz", 1, 3, 0.5); }   // R-W2
        if (tier >= 2) { Add("geschossspitze", 20, 60, 0.6); Add("patronenhuelse", 20, 60, 0.6); Add("schiesspulver", 20, 60, 0.5); Add("salpeter", 2, 6, 0.4); Add("schwefel", 2, 6, 0.4); }   // UL groupAmmoResources (R-W3)
        return s;
    }

    /// <summary>Bestand auf die laufende Periode bringen (Bestandswechsel), Tageszählung zurücksetzen.</summary>
    public static void Refresh(Trader t, TraderState st, double gameMinutes, ulong seed)
    {
        int day = DayOf(gameMinutes), period = day / PeriodDays;
        if (st.Period != period) { st.Period = period; st.Stock = RollStock(t, period, seed, RepLevel(st.Rep)); }
        if (st.Day != day) { st.Day = day; st.BoughtToday = 0; }
    }

    /// <summary>Spieler kauft einen Gegenstand. Gibt eine Meldung zurück, null bei Erfolg.</summary>
    public static string Buy(Trader t, TraderState st, Inventory inv, string id)
    {
        if (!st.Stock.TryGetValue(id, out int left) || left <= 0) return "ausverkauft";
        int price = SellPrice(t, id, RepLevel(st.Rep));
        if (inv.Count(Currency) < price) return $"zu wenig Marken ({inv.Count(Currency)} von {price})";
        inv.Take(Currency, price); inv.Add(id, 1);
        AddVolume(st, price);
        st.Stock[id] = left - 1;
        return null;
    }

    /// <summary>Spieler verkauft einen Gegenstand. Ankaufsgrenze je Tag gilt.</summary>
    public static string Sell(Trader t, TraderState st, Inventory inv, string id)
    {
        if (!Value.ContainsKey(id)) return "nimmt der Händler nicht";
        if (inv.Count(id) <= 0) return "nicht im Gepäck";
        int price = BuyPrice(t, id, RepLevel(st.Rep));
        if (price <= 0) return "zu wenig wert, nimmt der Händler nicht";
        if (st.BoughtToday + price > DailyLimit(t)) return "für heute kauft der Händler nichts mehr an";
        inv.Take(id, 1); inv.Add(Currency, price);
        AddVolume(st, price);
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
