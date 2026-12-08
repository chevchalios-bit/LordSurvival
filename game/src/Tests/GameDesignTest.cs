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
        Try("Regel R-W1/R-W3: Patronen findbar, Makarov selten, Händler, Munitionskette nach Undead Legacy", WeaponSources);
        Try("Regel R-W2: Makarov aus Teilen am Ballistiktisch, Teile findbar und handelbar, Montage ohne Handelsgewinn", WeaponPartsRule);
        Try("Regel R-L2: Beutedatei vollständig, gültig und reproduzierbar", LootDataValid);
        Try("Regel R-L3: Gebäudezustand ändert die Beute (gut erhalten > zerstört > völlig zerstört)", LootStates);
        Try("Regel R-E1: Einstellungsliste gültig (Schlüssel eindeutig, Standard im Bereich)", SettingsValid);
        Try("Regel R-E1: Standardwerte ändern nichts am bisherigen Spiel", SettingsDefaultsIdentity);
        Try("Regel R-E1: geänderte Einstellungen wirken (Beute, Hunger, Durst, Zombietempo, Uhr, Blutmond)", SettingsTakeEffect);
        Try("Regel R-X1: Erfahrungskurve wie Undead Legacy (18.473 × 1,0405 je Stufe, Deckel ab 60, 1 Skillpunkt je Stufe)", XpCurve);
        Try("Regel R-X2: Erfahrungsquellen (Zombie 500, Aufträge steigend, Einstellung Erfahrung wirkt, Spielstand)", XpSourcesRule);
        Try("Regel R-X3: Beutestufe aus Stufe, Biom und Ort wie Undead Legacy", LootStageRule);
        return res;
    }

    private static (bool, string) XpCurve()
    {
        long a = Progression.XpToNext(1), b = Progression.XpToNext(2), c60 = Progression.XpToNext(60), c200 = Progression.XpToNext(200);
        var p = new PlayerXp(); int ups = p.Add((int)(a + b + 5));
        bool ok = a == 18473 && b == 19221 && c60 == c200 && c60 > 150000 && c60 < 200000 && ups == 2 && p.Level == 3 && p.Xp == 5 && p.SkillPoints == 2;
        int kills = (int)Math.Ceiling(a / (double)Progression.KillXp(false));
        return (ok, $"Stufe 1→2 {a}, 2→3 {b}, ab 60 {c60}; {kills} Zombies bis Stufe 2; Aufstieg 2 Stufen → {p.Level}, Rest {p.Xp}, Punkte {p.SkillPoints}");
    }

    private static (bool, string) XpSourcesRule()
    {
        try
        {
            GameSettings.ResetAll();
            var q = Enumerable.Range(1, 6).Select(Progression.QuestXp).ToArray();
            bool rising = q.Zip(q.Skip(1), (x, y) => y > x).All(v => v);
            int k = Progression.KillXp(false);
            GameSettings.Set("erfahrung_faktor", 200); int k2 = Progression.KillXp(false);
            GameSettings.ResetAll();
            var p = new PlayerXp(); p.Add(30000);
            var o = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            var back = System.Text.Json.JsonSerializer.Deserialize<PlayerXp>(System.Text.Json.JsonSerializer.Serialize(p, o), o);
            bool save = back.Level == p.Level && back.Xp == p.Xp && back.SkillPoints == p.SkillPoints;
            bool ok = k == 500 && k2 == 1000 && rising && q[0] == 1000 && save;
            return (ok, $"Zombie {k} (200 %: {k2}), Aufträge {string.Join("/", q)}, Spielstand Stufe {back.Level} Rest {back.Xp} ok={save}");
        }
        finally { GameSettings.ResetAll(); }
    }

    private static (bool, string) LootStageRule()
    {
        int forest = Progression.LootStage(10, Biome.Buchenwald), burnt = Progression.LootStage(10, Biome.Brandgebiet), mine = Progression.LootStage(10, Biome.Tagebau);
        int snow = Progression.LootStage(10, Biome.Hochgebirge), waste = Progression.LootStage(10, Biome.Oedland);
        int t5 = Progression.LootStage(10, Biome.Buchenwald, 5), start = Progression.LootStage(1, Biome.Buchenwald);
        bool ok = start == 1 && forest == 10 && burnt == 20 && mine == 30 && snow == 40 && waste == 50 && t5 == 27 && waste > snow;
        return (ok, $"Stufe 10: Wald {forest}, Brand {burnt}, Tagebau {mine}, Hochgebirge {snow}, Ödland {waste}; Wald Ort-Stufe 5: {t5}; Start {start}");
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

    private static (bool, string) LootDataValid()
    {
        // Seit 8.12. weicht die Datei bewusst von der alten Code-Fassung ab (Waffen, R-W1); der Umzugsnachweis (0 Abweichungen auf 8.500 Kisten) steht in PR #27.
        var bad = new List<string>();
        foreach (var table in Inventory.LootTables)
            if (!LootData.D.Tables.ContainsKey(table)) bad.Add("fehlt " + table);
        foreach (var (name, t) in LootData.D.Tables)
            foreach (var e in t.Entries)
                if (e.W <= 0 || e.Min < 1 || e.Max < e.Min || !Inventory.Defs.ContainsKey(e.Id)) bad.Add($"{name}:{e.Id}");
        int diff = 0, n = 0;
        foreach (var table in Inventory.LootTables)
            for (ulong s = 1; s <= 300; s++)
            {
                ulong seed = Rng.Mix(s, (ulong)table.Length); n++;
                var a = Inventory.RollLoot(seed, table); var b = Inventory.RollLoot(seed, table);
                if (a.Count != b.Count || a.Any(kv => b.GetValueOrDefault(kv.Key) != kv.Value)) diff++;
            }
        return (bad.Count == 0 && diff == 0, bad.Count == 0 ? $"{LootData.D.Tables.Count} Tabellen gültig, {n} Kisten doppelt gewürfelt, {diff} abweichend" : string.Join(", ", bad.Take(8)));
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

    private static (bool, string) WeaponSources()
    {
        int boxes = 0, ammoBoxes = 0, pistols = 0, ammo = 0;
        foreach (var table in Inventory.LootTables)
            for (ulong s = 1; s <= 1000; s++)
            {
                var l = Inventory.RollLoot(Rng.Mix(s, 31), table, LootState.Normal); boxes++;
                if (l.TryGetValue("munition_9x18", out var a)) { ammoBoxes++; ammo += a; }
                pistols += l.GetValueOrDefault("makarov_pm");
            }
        float ammoPct = 100f * ammoBoxes / boxes, pistolPct = 100f * pistols / boxes;
        var t = new Trader { PriceFactor = 1f, Tier = 3 };
        bool trader = Enumerable.Range(0, 20).Any(p => Trade.RollStock(t, p, 77).ContainsKey("makarov_pm")) && Trade.RollStock(new Trader { PriceFactor = 1f, Tier = 1 }, 0, 77).GetValueOrDefault("makarov_pm") == 0;
        var rec = Craft.All.FirstOrDefault(r => r.Out.id == "munition_9x18");
        // UL (R-W3): Patrone = Spitze + Pulver + Hülse am Ballistiktisch, Pulver an der Chemiestation, Spitzen/Hülsen an der Schmiede
        bool chain = Craft.All.Any(r => r.Out.id == "schiesspulver" && r.Station == StationKind.Chemie) && Craft.All.Any(r => r.Out.id == "geschossspitze" && r.Station == StationKind.Schmiede)
            && Craft.All.Any(r => r.Out.id == "patronenhuelse" && r.Station == StationKind.Schmiede) && Craft.Kits.GetValueOrDefault("ballistiktisch") == StationKind.Ballistik;
        bool craft = rec != null && rec.Station == StationKind.Ballistik && rec.In.Select(x => x.id).OrderBy(x => x).SequenceEqual(new[] { "geschossspitze", "patronenhuelse", "schiesspulver" }) && chain && Craft.Knowledge.ContainsKey(rec.Knowledge ?? "");
        // selten: Patronen in 3–12 % der Kisten, Pistole in 0,2–1,5 % der Kisten
        bool ok = ammoPct is >= 3f and <= 12f && pistolPct is >= 0.2f and <= 1.5f && trader && craft;
        return (ok, $"Patronen in {ammoPct:0.0} % der Kisten (Ø {(ammoBoxes > 0 ? ammo / (float)ammoBoxes : 0):0.0}), Makarov {pistolPct:0.00} %, Händler ab Stufe 2 {trader}, Kette nach UL (Ballistiktisch, Chemie, Schmiede) {craft}");
    }

    private static (bool, string) WeaponPartsRule()
    {
        var rec = Craft.All.FirstOrDefault(r => r.Out.id == "makarov_pm");
        string[] need = { "teil_pistole_rahmen", "teil_pistole_schlitten", "teil_pistole_lauf", "teil_pistole_magazin", "teil_federsatz" };
        bool recipe = rec != null && rec.Station == StationKind.Ballistik && rec.Knowledge == "pistolenbau" && need.All(n => rec.In.Any(x => x.id == n));
        bool defs = need.All(n => Inventory.Defs.ContainsKey(n) && Trade.Value.ContainsKey(n));
        var found = new HashSet<string>();
        foreach (var table in Inventory.LootTables)
            for (ulong s = 1; s <= 600; s++) foreach (var id in Inventory.RollLoot(Rng.Mix(s, 53), table).Keys) found.Add(id);
        bool loot = need.All(found.Contains);
        bool spring = !Craft.All.Any(r => r.Out.id == "teil_federsatz");   // UL: Federn nur Fund oder Händler
        int craftValue = Trade.CraftValue.GetValueOrDefault("makarov_pm"), value = Trade.Value["makarov_pm"];
        bool fair = craftValue > 0 && craftValue <= value && craftValue >= value * 0.8f;
        bool futureTables = LootData.D.Tables.ContainsKey("polizei") && LootData.D.Tables.ContainsKey("waffenschrank");
        bool ok = recipe && defs && loot && spring && fair && futureTables;
        return (ok, $"Montage Ballistiktisch mit Wissen {recipe}, Teile bewertet {defs}, alle Teile als Beute {loot}, Federsatz nur Fund/Händler {spring}, Herstellwert {craftValue} zu Grundwert {value}, Tabellen Polizei/Waffenschrank {futureTables}");
    }

    private static readonly string[] WiredKeys = { "tageslaenge", "blutmond_intervall", "blutmond_fenster", "blutmond_warnung", "blutmond_gegner_max", "zombie_tempo_tag", "zombie_tempo_nacht", "beute_menge", "hunger_faktor", "durst_faktor", "erfahrung_faktor", "hordenzombies_je_spieler" };

    private static (bool, string) SettingsValid()
    {
        var all = GameSettings.D.Settings; var bad = new List<string>();
        foreach (var g in all.GroupBy(d => d.Key).Where(g => g.Count() > 1)) bad.Add("doppelt " + g.Key);
        foreach (var d in all)
        {
            if (string.IsNullOrEmpty(d.Name) || string.IsNullOrEmpty(d.Category)) bad.Add("ohne Name/Kategorie " + d.Key);
            float v = GameSettings.DefaultOf(d);
            if (d.Range is { Length: 2 } && (v < d.Range[0] || v > d.Range[1] || d.Range[0] >= d.Range[1])) bad.Add($"{d.Key} {v} außerhalb {d.Range[0]}–{d.Range[1]}");
            if (d.Type == "auswahl" && (d.Options == null || d.Options.Length < 2)) bad.Add("Auswahl ohne Optionen " + d.Key);
        }
        var wired = all.Where(d => d.Wired).Select(d => d.Key).OrderBy(k => k).ToArray();
        if (!wired.SequenceEqual(WiredKeys.OrderBy(k => k))) bad.Add("eingebaut: " + string.Join(",", wired));
        return (bad.Count == 0 && all.Count >= 30, bad.Count == 0 ? $"{all.Count} Einstellungen, {wired.Length} eingebaut" : string.Join("; ", bad.Take(6)));
    }

    private static (bool, string) SettingsDefaultsIdentity()
    {
        GameSettings.ResetAll();
        var bm = new BloodMoonSettings(); var clock = new WorldClock();
        GameSettings.Apply(clock, bm);
        var bad = new List<string>();
        void Eq(string k, float code) { if (GameSettings.Get(k) != code) bad.Add($"{k} {GameSettings.Get(k)}≠{code}"); }
        Eq("tageslaenge", (float)clock.RealMinutesPerDay); Eq("blutmond_intervall", bm.Interval); Eq("blutmond_fenster", bm.Window);
        Eq("blutmond_warnung", bm.WarnHour); Eq("blutmond_gegner_max", bm.AliveMax);
        Eq("tageslaenge", 60f); Eq("blutmond_intervall", 7); Eq("blutmond_gegner_max", 150);
        if (GameSettings.ZombieSpeedDay != 1f || GameSettings.ZombieSpeedNight != 1f || GameSettings.LootAmount != 1f || GameSettings.HordePerPlayer != 1f || GameSettings.HungerRate != 1f || GameSettings.ThirstRate != 1f) bad.Add("Faktor ≠ 1");
        return (bad.Count == 0, bad.Count == 0 ? "Uhr 60 min/Tag, Blutmond alle 7±1 Tage ab 18 Uhr Warnung, 150 Gegner, alle Faktoren 100 %" : string.Join("; ", bad));
    }

    private static int LootSum(int n) { int sum = 0; for (ulong s = 1; s <= (ulong)n; s++) foreach (var c in Inventory.RollLoot(s * 104729UL, "_standard").Values) sum += c; return sum; }

    private static (bool, string) SettingsTakeEffect()
    {
        try
        {
            GameSettings.ResetAll();
            int baseLoot = LootSum(3000);
            GameSettings.Set("beute_menge", 200); int dbl = LootSum(3000);
            float lootRatio = dbl / (float)baseLoot;
            GameSettings.Set("hunger_faktor", 0); GameSettings.Set("durst_faktor", 200);
            var sv = new Survival(); float f0 = sv.Food, w0 = sv.Water; sv.Tick(1f, false, 60);
            var sv1 = new Survival(); GameSettings.Set("durst_faktor", 100); sv1.Tick(1f, false, 60);
            bool hungerOk = sv.Food == f0 && MathF.Abs((w0 - sv.Water) - 2f * (w0 - sv1.Water)) < 1e-3f;
            GameSettings.Set("zombie_tempo_nacht", 150);
            bool zOk = GameSettings.ZombieSpeedNight == 1.5f && GameSettings.ZombieSpeedDay == 1f;
            int h0 = BloodMoon.MaxAlive(40, 1); GameSettings.Set("hordenzombies_je_spieler", 200); int h2 = BloodMoon.MaxAlive(40, 1), hCap = BloodMoon.MaxAlive(40, 8);
            bool hOk = h2 == Math.Min(BloodMoon.S.AliveMax, 2 * h0) && hCap == BloodMoon.S.AliveMax && BloodMoon.Pp(BloodMoon.EndlessNum) == BloodMoon.EndlessNum;
            zOk &= hOk;
            float clamped = GameSettings.Set("tageslaenge", 1000);
            GameSettings.Set("blutmond_intervall", 14); GameSettings.Set("blutmond_gegner_max", 64);
            var clock = new WorldClock(); var bm = new BloodMoonSettings(); GameSettings.Apply(clock, bm);
            bool applyOk = clamped == 240f && clock.RealMinutesPerDay == 240 && bm.Interval == 14 && bm.AliveMax == 64 && bm.Window == 1;
            bool saveOk = GameSettings.SaveUser().Contains("blutmond_intervall") && !GameSettings.SaveUser().Contains("blutmond_fenster");
            GameSettings.ResetAll(); bool loadOk = GameSettings.LoadUser("{\"beute_menge\": 50, \"gibt_es_nicht\": 3}") == null && GameSettings.LootAmount == 0.5f;
            bool ok = lootRatio > 1.8f && lootRatio < 2.2f && hungerOk && zOk && applyOk && saveOk && loadOk;
            return (ok, $"Beute ×{lootRatio:0.00} bei 200 %, Hunger 0 % ok={hungerOk}, Durst 200 % doppelt, Zombies nachts 150 % und Horde je Spieler 200 % ({h0}→{h2}, 8 Spieler gedeckelt {hCap}) ok={zOk}, Tageslänge 1000→{clamped}, Uhr/Blutmond übernommen={applyOk}, Datei nur Geändertes={saveOk}, Laden={loadOk}");
        }
        finally { GameSettings.ResetAll(); }
    }
}
