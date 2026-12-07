using System;
using System.Collections.Generic;
using System.Linq;
using LordSurvival.Actors;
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
}
