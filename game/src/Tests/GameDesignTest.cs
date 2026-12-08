using System;
using System.Collections.Generic;
using System.Linq;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>
/// Regeltests des Game Designers (docs/SPIELREGELN.md): je Regel eine Prüfung, ohne Grafik und ohne Welt.
/// Einbindung im TestRunner: foreach (var (n, ok, d) in GameDesignTest.Run()) Check(n, ok, d);
/// </summary>
public static class GameDesignTest
{
    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var only = System.Environment.GetEnvironmentVariable("LS_TEST");
        void Try(string name, Func<(bool, string)> f)
        {
            if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains("GameDesignTest")) return;
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/"))); }
        }
        Try("Regel R-H1: jeder handelbare Gegenstand hat einen Grundwert", AllTradable);
        Try("Regel R-H2/R-H3: Wert aus dem Rezept, Ankauf höchstens Herstellwert, kein Handelsgewinn", NoArbitrage);
        Try("Regel R-B1: Belohnungswahl gleichwertig, Wert steigt mit der Stufe", RewardBalance);
        Try("Regel R-V3: Kochen bringt 0–40 % mehr Nährwert (Abkochen ist Reinigung, R-V2)", CookingBalance);
        Try("Regel R-V4: Eintopf macht satt, satt heilt schneller", WellFed);
        Try("Regel R-L1: Beutetabellen nennen nur bekannte, bewertete Gegenstände", LootKnown);
        Try("Regel R-S1: Lauftempo Ducken < Gehen < Sprint, Ducken 1,3 m/s", () => (Player.CrouchSpeed == 1.3f && Player.CrouchSpeed < Player.WalkSpeed && Player.WalkSpeed < Player.SprintSpeed, $"Ducken {Player.CrouchSpeed} · Gehen {Player.WalkSpeed} · Sprint {Player.SprintSpeed} m/s"));
        Try("Regel R-L2: Beute aus game/data/beute.json würfelt wie die alte Fassung im Code", LootSameAsLegacy);
        Try("Regel R-L3: Gebäudezustand ändert die Beute (gut erhalten > zerstört > völlig zerstört)", LootStates);
        return res;
    }

    private static (bool, string) AllTradable()
    {
        var missing = Inventory.Defs.Keys.Where(id => !Trade.NotTradable.Contains(id) && !Trade.Value.ContainsKey(id)).ToList();
        return (missing.Count == 0, missing.Count == 0 ? $"{Trade.Value.Count} Grundwerte, davon {Trade.Derived.Count} aus Rezepten" : "ohne Wert: " + string.Join(", ", missing.Take(12)));
    }

    private static (bool, string) NoArbitrage()
    {
        // Günstigster Händler (Preisfaktor 0,9) und bester Ruf (Stufe 4): Zutaten kaufen, herstellen, Ergebnis verkaufen darf nie Gewinn bringen.
        var t = new Trader { PriceFactor = 0.9f, Tier = 3 };
        int worst = 0; string worstId = "";
        foreach (var r in Craft.All)
        {
            if (!Trade.Value.ContainsKey(r.Out.id) || r.In.Any(x => !Trade.Value.ContainsKey(x.id))) continue;
            int cost = r.In.Sum(x => Trade.SellPrice(t, x.id, 4) * x.n);
            int gain = Trade.BuyPrice(t, r.Out.id, 4) * r.Out.n;
            if (gain - cost > worst) { worst = gain - cost; worstId = r.Id; }
        }
        bool derivedOk = Trade.Derived.Contains("bau_holz_block") && Trade.Value["bau_holz_block"] >= (4 * Trade.Value["brett"] + 4 * Trade.Value["naegel"]);
        return (worst == 0 && derivedOk, worst == 0 ? $"kein Rezept mit Gewinn, Holzblock {Trade.Value["bau_holz_block"]} Marken" : $"Gewinn {worst} Marken mit {worstId}");
    }

    private static int RewardValue(Reward rw) => rw.Items.Where(x => x.id != Trade.Currency).Sum(x => Trade.Value[x.id] * x.n);

    private static (bool, string) RewardBalance()
    {
        bool ok = true; float prev = 0; var parts = new List<string>();
        for (int tier = 1; tier <= QuestGen.MaxTier; tier++)
        {
            var vals = QuestGen.RewardsFor(tier).Select(RewardValue).ToArray();
            float mean = (float)vals.Average();
            bool even = vals.All(v => MathF.Abs(v - mean) <= 0.15f * mean);
            bool rising = mean >= prev * 1.3f;
            if (!even || !rising) ok = false;
            parts.Add($"S{tier} {string.Join("/", vals)}{(even ? "" : " ungleich")}{(rising ? "" : " fällt")}");
            prev = mean;
        }
        return (ok, string.Join(", ", parts));
    }

    private static float Food(string id) => Survival.Nutrition.TryGetValue(id, out var n) ? n.food + n.water : 0f;

    private static (bool, string) CookingBalance()
    {
        bool ok = true; var parts = new List<string>();
        foreach (var r in Craft.All.Where(r => r.Station == StationKind.Lagerfeuer && Survival.Nutrition.ContainsKey(r.Out.id) && r.Out.id != "wasser"))
        {
            float inV = r.In.Sum(x => Food(x.id) * x.n), outV = Food(r.Out.id) * r.Out.n;
            float f = outV / MathF.Max(1f, inV);
            if (f < 1f || f > 1.4f) ok = false;
            parts.Add($"{r.Id} ×{f:0.00}");
        }
        return (ok && parts.Count > 0, string.Join(", ", parts));
    }

    private static (bool, string) WellFed()
    {
        var a = new Survival { Health = 50, Food = 80, Water = 80 };
        var b = new Survival { Health = 50, Food = 80, Water = 80 };
        b.Add(EffectType.WellFed, Survival.WellFedSeconds, "Eintopf", 1);
        a.Tick(60f, false, 0); b.Tick(60f, false, 0);
        float ga = a.Health - 50f, gb = b.Health - 50f;
        b.Tick(Survival.WellFedSeconds, false, 0);
        bool ends = !b.Has(EffectType.WellFed);
        bool ok = gb > ga * 1.4f && ends;
        return (ok, $"Heilung 60 s: normal +{ga:0.0}, satt +{gb:0.0}, endet nach {Survival.WellFedSeconds / 60:0} min {(ends ? "ja" : "nein")}");
    }

    private static (bool, string) LootKnown()
    {
        var bad = new HashSet<string>(); int n = 0;
        foreach (var table in Inventory.LootTables)
            for (ulong s = 1; s <= 200; s++)
                foreach (var id in Inventory.RollLoot(s * 7919UL + (ulong)table.Length, table).Keys)
                {
                    n++;
                    if (!Inventory.Defs.ContainsKey(id) || !Trade.Value.ContainsKey(id) && id != Trade.Currency) bad.Add($"{table}:{id}");
                }
        return (bad.Count == 0, bad.Count == 0 ? $"{Inventory.LootTables.Length} Tabellen, {n} Funde geprüft" : string.Join(", ", bad.Take(10)));
    }

    private static (bool, string) LootSameAsLegacy()
    {
        int diff = 0, n = 0;
        foreach (var table in Inventory.LootTables.Append("unbekannt"))
            for (ulong s = 1; s <= 500; s++)
            {
                ulong seed = Rng.Mix(s, (ulong)table.Length);
                var a = Inventory.RollLoot(seed, table); var b = LegacyRollLoot(seed, table); n++;
                if (a.Count != b.Count || a.Any(kv => !b.TryGetValue(kv.Key, out var v) || v != kv.Value)) diff++;
            }
        return (diff == 0 && LootData.D.Tables.Count >= Inventory.LootTables.Length, $"{n} Kisten verglichen, {diff} abweichend, {LootData.D.Tables.Count} Tabellen geladen");
    }

    private static float LootValue(string table, LootState st)
    {
        float sum = 0;
        for (ulong s = 1; s <= 2000; s++)
            foreach (var (id, n) in Inventory.RollLoot(Rng.Mix(s, 77), table, st))
                if (Trade.Value.TryGetValue(id, out var v)) sum += v * n;
        return sum / 2000f;
    }

    private static (bool, string) LootStates()
    {
        bool ok = true; var parts = new List<string>();
        foreach (var t in new[] { "haus", "kueche", "werkstatt", "laden" })
        {
            float g = LootValue(t, LootState.GutErhalten), z = LootValue(t, LootState.Zerstoert), v = LootValue(t, LootState.VoelligZerstoert);
            if (!(g > z && z > v)) ok = false;
            parts.Add($"{t} {g:0}/{z:0}/{v:0}");
        }
        // Pflichtfund bleibt in jedem Zustand (Sicherung vor der Stromsperre)
        bool req = Enum.GetValues<LootState>().All(st => Inventory.RollLoot(9, "bunker_sicherung", st).GetValueOrDefault("sicherung") >= 1);
        return (ok && req, "Marken je Kiste gut/zerstört/völlig: " + string.Join(", ", parts) + (req ? ", Pflichtfund bleibt" : ", Pflichtfund FEHLT"));
    }

    // Eingefrorene alte Fassung aus Inventory.cs (bis 7.12.), nur als Vergleich für R-L2.
    private static Dictionary<string, int> LegacyRollLoot(ulong seed, string table)
    {
        var r = new Rng(seed);
        var res = new Dictionary<string, int>();
        (string id, float w, int min, int max)[] entries = table switch
        {
            "haus" => new[] { ("leere_flasche", 10f, 1, 2), ("schatzkarte", 2f, 1, 1), ("marken", 8f, 2, 8), ("konserve", 25f, 1, 2), ("wasser", 22f, 1, 2), ("verband", 10f, 1, 2), ("stoff", 20f, 1, 3), ("schrott", 15f, 1, 2), ("holz", 10f, 1, 3), ("schiene", 3f, 1, 1) },
            "scheune" => new[] { ("axt", 6f, 1, 1), ("holz", 35f, 2, 5), ("schrott", 25f, 1, 3), ("stoff", 15f, 1, 2), ("konserve", 10f, 1, 1), ("wasser", 8f, 1, 1), ("schaufel", 5f, 1, 1), ("spitzhacke", 3f, 1, 1), ("stein", 12f, 1, 4) },
            "laden" => new[] { ("marken", 15f, 4, 15), ("konserve", 40f, 1, 4), ("wasser", 35f, 1, 3), ("verband", 10f, 1, 2) },
            "bunker_vorrat" => new[] { ("konserve", 40f, 2, 5), ("wasser", 40f, 2, 4), ("verband", 10f, 1, 3), ("schaufel", 4f, 1, 1) },
            "bunker_technik" => new[] { ("schrott", 30f, 1, 4), ("sicherung", 8f, 1, 1), ("vorschlaghammer", 6f, 1, 1), ("spitzhacke", 6f, 1, 1), ("stoff", 10f, 1, 2) },
            "bunker_kranken" => new[] { ("verband", 35f, 2, 5), ("schiene", 20f, 1, 2), ("antibiotika", 25f, 1, 3), ("wasser", 10f, 1, 2) },
            "bunker_lager" => new[] { ("schatzkarte", 5f, 1, 1), ("marken", 10f, 5, 20), ("konserve", 25f, 1, 3), ("wasser", 20f, 1, 3), ("stoff", 15f, 1, 3), ("schrott", 15f, 1, 3), ("spitzhacke", 4f, 1, 1), ("vorschlaghammer", 4f, 1, 1) },
            "keller" => new[] { ("schatzkarte", 4f, 1, 1), ("konserve", 35f, 1, 4), ("brunnenwasser", 20f, 1, 3), ("holz", 20f, 1, 3), ("schrott", 15f, 1, 2), ("schaufel", 5f, 1, 1), ("stoff", 10f, 1, 2) },
            "bunker_labor" => new[] { ("antibiotika", 25f, 1, 3), ("verband", 20f, 1, 4), ("laborbesteck", 20f, 1, 2), ("forschungsakte", 8f, 1, 1), ("schrott", 15f, 1, 2) },
            "bunker_archiv" => new[] { ("forschungsakte", 25f, 1, 2), ("stoff", 20f, 1, 3), ("sicherung", 10f, 1, 1), ("schrott", 10f, 1, 2) },
            "bunker_geheim" => new[] { ("schatzkarte", 12f, 1, 1), ("marken", 20f, 20, 60), ("forschungsakte", 45f, 1, 3), ("antibiotika", 30f, 2, 4), ("vorschlaghammer", 10f, 1, 1), ("laborbesteck", 20f, 1, 2), ("konserve", 20f, 2, 5) },
            "bunker_sicherung" => new[] { ("schrott", 30f, 1, 2), ("stoff", 20f, 1, 2) },
            "kueche" => new[] { ("leere_flasche", 15f, 1, 3), ("kochtopf", 6f, 1, 1), ("konserve", 40f, 1, 3), ("wasser", 30f, 1, 3), ("stoff", 10f, 1, 1), ("schrott", 8f, 1, 1) },
            "schlafzimmer" => new[] { ("schatzkarte", 3f, 1, 1), ("marken", 10f, 2, 10), ("stoff", 35f, 1, 3), ("verband", 20f, 1, 2), ("schiene", 6f, 1, 1), ("antibiotika", 4f, 1, 1), ("wasser", 10f, 1, 1) },
            "lager" => new[] { ("stein", 10f, 1, 3), ("holz", 25f, 1, 4), ("schrott", 25f, 1, 3), ("stoff", 15f, 1, 2), ("konserve", 12f, 1, 2), ("wasser", 10f, 1, 2), ("schaufel", 3f, 1, 1) },
            "werkstatt" => new[] { ("axt", 5f, 1, 1), ("schrott", 40f, 1, 3), ("stoff", 30f, 1, 2), ("konserve", 15f, 1, 1), ("wasser", 15f, 1, 1), ("spitzhacke", 5f, 1, 1), ("vorschlaghammer", 5f, 1, 1), ("schaufel", 6f, 1, 1) },
            _ => new[] { ("schrott", 40f, 1, 3), ("stoff", 30f, 1, 2), ("konserve", 15f, 1, 1), ("wasser", 15f, 1, 1) },
        };
        if (table == "bunker_sicherung") res["sicherung"] = 1;   // Pflichtfund vor der Stromsperre (01b)
        int rolls = r.Int(1, 4);
        float total = entries.Sum(e => e.w) + 20f; // 20 = nichts
        for (int k = 0; k < rolls; k++)
        {
            float x = r.Range(0, total), acc = 0;
            foreach (var e in entries)
            {
                acc += e.w;
                if (x < acc) { res[e.id] = (res.TryGetValue(e.id, out var c) ? c : 0) + r.Int(e.min, e.max + 1); break; }
            }
        }
        return res;
    }
}
