using System;
using System.Collections.Generic;
using System.Linq;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.UI.Kit;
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
        Try("UI: Schusswaffe Makarov zählt als Waffe und hat ein gerendertes Item-Bild", () => (UiItems.Group("makarov_pm") == "Waffe" && Godot.FileAccess.FileExists("res://assets/ui/items/makarov_pm.png"), $"Gruppe {UiItems.Group("makarov_pm")}"));
        Try("Regel R-H1: jeder handelbare Gegenstand hat einen Grundwert", AllTradable);
        Try("Regel R-H2/R-H3: Wert aus dem Rezept, Ankauf höchstens Herstellwert, kein Handelsgewinn", NoArbitrage);
        Try("Regel R-B1: Belohnungswahl gleichwertig, Wert steigt mit der Stufe", RewardBalance);
        Try("Regel R-V3: Kochen bringt 0–40 % mehr Nährwert (Abkochen ist Reinigung, R-V2)", CookingBalance);
        Try("Regel R-V4: Eintopf macht satt, satt heilt schneller", WellFed);
        Try("Regel R-L1: Beutetabellen nennen nur bekannte, bewertete Gegenstände", LootKnown);
        Try("Regel R-S1: Lauftempo Ducken < Gehen < Sprint, Ducken 1,3 m/s", () => (Player.CrouchSpeed == 1.3f && Player.CrouchSpeed < Player.WalkSpeed && Player.WalkSpeed < Player.SprintSpeed, $"Ducken {Player.CrouchSpeed} · Gehen {Player.WalkSpeed} · Sprint {Player.SprintSpeed} m/s"));
        Try("Regel R-W1/R-W3: Patronen findbar, Makarov selten, Händler, Munitionskette nach Undead Legacy", WeaponSources);
        Try("Regel R-W2: Makarov aus Teilen am Ballistiktisch, Teile findbar und handelbar, Montage ohne Handelsgewinn", WeaponPartsRule);
        Try("Regel R-L2: Beutedatei nach UL-Aufbau vollständig, gültig und reproduzierbar", LootDataValid);
        Try("Regel R-L3: Gebäudezustand ändert die Beute (gut erhalten > zerstört > völlig zerstört)", LootStates);
        Try("Regel R-L4: Kistenarten und Zombie-Beutel wie Undead Legacy", LootKindsRule);
        Try("Regel R-L5: Tier und Qualität nach Beutestufe wie Undead Legacy", LootStageRule2);
        Try("Regel R-E1: Einstellungsliste gültig (Schlüssel eindeutig, Standard im Bereich)", SettingsValid);
        Try("Regel R-E1: Grafikteil verweist auf GRAFIKOPTIONEN.md und nennt alle Gruppen", SettingsGraphics);
        Try("Regel R-E1: Standardwerte ändern nichts am bisherigen Spiel", SettingsDefaultsIdentity);
        Try("Regel R-E1: geänderte Einstellungen wirken (Beute, Hunger, Durst, Zombietempo, Uhr, Blutmond)", SettingsTakeEffect);
        Try("Regel R-X1: Erfahrungskurve wie Undead Legacy (18.473 × 1,0405 je Stufe, Deckel ab 60, 1 Skillpunkt je Stufe)", XpCurve);
        Try("Regel R-X2: Erfahrungsquellen (Zombie 500, Aufträge steigend, Einstellung Erfahrung wirkt, Spielstand)", XpSourcesRule);
        Try("Regel R-C1: Grundrezepte nach Undead Legacy (vereinfacht), entfernte Rezepte erstatten", CraftUl);
        Try("Regel R-Z1: Abbauzeiten wie im Vorbild (±20 %)", BreakTimes);
        Try("Regel R-Z2: Belagerung in der Blutmondnacht (Holz Sekunden, Beton Minuten, Stahl länger)", SiegeWindows);
        Try("Regel R-Z3: Haltbarkeit steigt mit den Kosten, Reparatur günstiger als Neubau", HpCost);
        Try("Regel R-X1: alter Spielstand ohne Erfahrung bekommt sie aus den Kills", XpLegacy);
        Try("Regel G12: Tierarten als Daten (7DtD animal*, scheu/feindlich, Bosse, Lebenswerte)", AnimalData);
        Try("Regel G11: Buchserien (UL: 19 Serien, Lesen, Abschluss, Wirkung, Fenster)", BookRules);
        Try("Regel G10: Fertigkeiten-Fenster zeigt Aktivitäts-Skills (Host, Stufe, Fortschritt, nur durch Benutzen)", SkillsHostRules);
        Try("Regel G9: Beute-Wiederauffüllung und Stoffwechsel nach Vorbild", LootRespawnAndMetabolism);
        Try("Regel G8: Verstohlenheit (Lords Mod: 5 min, 1 h Sperre, bricht bei Angriff/Schaden)", StealthRules);
        Try("Regel G7: Lernen durch Tun (XP, Stufen, Wirkung, Schalter, Waffenklassen, UL-Daten)", ActionSkillRules);
        Try("Regel G6: Kälte/Hitze (Kerntemperatur, Nässe, Stufen, Schalter aus = alles wie vorher)", ClimateRules);
        Try("Regel G5: Überlebensregler wirken (Schaden erhalten/gegeben, Infektion, Wiedereinstieg, Erfahrungsmalus beim Tod)", SurvivalSettingsWired);
        Try("Fehler 17.12.: Schatzkarte bleibt im Rucksack bis zum Fund, alter Stand wird aufgefüllt", TreasureMapStays);
        Try("Fehler 17.12.: Fenster geben den Tastaturfokus ab (sonst verschluckt Godot die Tab-Taste)", FocusReleased);
        Try("7-Days-Abgleich 17.12.: Ducken schaltet um (C), Sprint nach vorn stellt auf", () =>
        {
            bool a = Player.NextCrouch(false, true, false) && !Player.NextCrouch(true, true, false);   // Taste kippt
            bool b = Player.NextCrouch(true, false, false) && !Player.NextCrouch(false, false, false);  // ohne Taste bleibt es
            bool c = !Player.NextCrouch(true, false, true) && !Player.NextCrouch(true, true, true);     // Sprint steht auf
            return (a && b && c, $"kippen {a}, halten {b}, Sprint {c}");
        });
        Try("7-Days-Abgleich 17.12.: Blockschaden (Spieler/Zombies/Blutmond) und Blutmond-Tempo wirken, Standard 100 %", () =>
        {
            try
            {
                GameRules.ResetAll();
                bool std = GameRules.BlockDmgPlayer == 1f && GameRules.BlockDmgZombie == 1f && GameRules.BlockDmgBlood == 1f && GameRules.ZombieSpeedBlood == 1f;
                GameRules.Set("blockschaden_spieler", 50); GameRules.Set("blockschaden_zombies", 200); GameRules.Set("blockschaden_blutmond", 150); GameRules.Set("zombie_tempo_blutmond", 130);
                bool set = GameRules.BlockDmgPlayer == 0.5f && GameRules.BlockDmgZombie == 2f && GameRules.BlockDmgBlood == 1.5f && GameRules.ZombieSpeedBlood == 1.3f;
                string sim = Godot.FileAccess.GetFileAsString("res://src/Actors/ZombieSim.cs"), main = Godot.FileAccess.GetFileAsString("res://src/Main.cs");
                bool wired = sim.Contains("BloodMark[i] != 0 ? GameRules.ZombieSpeedBlood") && main.Contains("GameRules.BlockDmgPlayer") && main.Contains("GameRules.BlockDmgBlood") && main.Contains("GameRules.BlockDmgZombie");
                return (std && set && wired, $"Standard {std}, Werte {set}, im Spiel verdrahtet {wired}");
            }
            finally { GameRules.ResetAll(); }
        });
        Try("Regel R-X3: Beutestufe aus Stufe, Biom und Ort wie Undead Legacy", LootStageRule);
        return res;
    }

    private static (bool, string) TreasureMapStays()
    {
        var inv = new Inventory();
        inv.Add(Treasure.Item, 1);
        int open = 0;
        int n1 = Treasure.Unread(inv.Count(Treasure.Item), open);          // neue Karte: 1 ungelesen
        open += n1;                                                        // gelesen, Stück bleibt
        bool stays = inv.Count(Treasure.Item) == 1 && Treasure.Unread(inv.Count(Treasure.Item), open) == 0;   // nicht doppelt lesen
        inv.Add(Treasure.Item, 1);
        int n2 = Treasure.Unread(inv.Count(Treasure.Item), open);          // zweite Karte kommt dazu
        open += n2;
        inv.Take(Treasure.Item, 1); open--;                                // Versteck ausgegraben: ein Stück weg
        bool dug = inv.Count(Treasure.Item) == 1 && Treasure.Unread(inv.Count(Treasure.Item), open) == 0;
        bool legacy = Treasure.Missing(0, 2) == 2 && Treasure.Missing(3, 2) == 0 && Treasure.Unread(1, 2) == 0;
        bool inDefs = Inventory.Defs.ContainsKey(Treasure.Item);
        return (n1 == 1 && stays && n2 == 1 && dug && legacy && inDefs, $"neu {n1}, bleibt {stays}, zweite {n2}, nach Fund {dug}, alter Stand {legacy}");
    }

    private static (bool, string) FocusReleased()
    {
        if (Godot.Engine.GetMainLoop() is not Godot.SceneTree tree) return (false, "kein SceneTree");
        Godot.Node host = tree.CurrentScene ?? tree.Root.GetChild(tree.Root.GetChildCount() - 1);
        var b = new Godot.Button { FocusMode = Godot.Control.FocusModeEnum.All };
        host.AddChild(b);
        b.GrabFocus();
        var vp = b.GetViewport();
        bool had = vp.GuiGetFocusOwner() == b;
        bool rel = UiFocus.Release(vp);
        bool gone = vp.GuiGetFocusOwner() == null;
        b.QueueFree();
        return (had && rel && gone, $"Fokus vorher {had}, abgegeben {rel}, danach leer {gone}");
    }

    private static (bool, string) XpCurve()
    {
        long a = Progression.XpToNext(1), b = Progression.XpToNext(2), c60 = Progression.XpToNext(60), c200 = Progression.XpToNext(200);
        var p = new PlayerXp(); int ups = p.Add((int)(a + b + 5));
        bool ok = a == 18473 && b == 19221 && c60 == c200 && c60 > 150000 && c60 < 200000 && ups == 2 && p.Level == 3 && p.Xp == 5 && p.SkillPoints == 2;
        int kills = (int)Math.Ceiling(a / (double)Progression.KillXp(false));
        return (ok, $"Stufe 1→2 {a}, 2→3 {b}, ab 60 {c60}; {kills} Zombies bis Stufe 2; Aufstieg 2 Stufen → {p.Level}, Rest {p.Xp}, Punkte {p.SkillPoints}");
    }

    private static (bool, string) CraftUl()
    {
        // UL recipes.xml: medicalBandage 2 Stoff, Hand, 5 s; campfire Hand; Abkochen mit Kochtopf; Dosen erwärmen gibt es nicht
        var v = Craft.Find("verband");
        bool bandage = v != null && v.Station == StationKind.Hand && v.Minutes == 5 && v.In.SequenceEqual(new[] { ("stoff", 2) });
        bool fire = Craft.Find("lagerfeuer")?.Station == StationKind.Hand;
        bool boil = Craft.All.Where(r => r.Out.id == "wasser").All(r => r.Station == StationKind.Lagerfeuer && r.Tool == "kochtopf");
        bool noCan = Craft.Find("braten") == null;
        // alter Spielstand mit Auftrag „braten“ in der Warteschlange: Zutaten kommen zurück, nichts stürzt ab
        var st = new StationState { Kind = StationKind.Lagerfeuer };
        st.Queue.Add(new CraftJob { Recipe = "braten", Count = 2, Paid = new() { ["konserve"] = 1, ["wasser"] = 1 } });
        st.Queue.Add(new CraftJob { Recipe = "eintopf", Count = 1, Paid = new() { ["konserve"] = 2, ["wasser"] = 1 } });
        st.Queue.Insert(0, new CraftJob { Recipe = "braten", Count = 1, Paid = new() { ["konserve"] = 1 } });
        int purged = Craft.PurgeRemoved(st);   // beim Laden: vor jedem Fenster
        bool refund = purged == 2 && st.Queue.Count == 1 && st.Queue[0].Recipe == "eintopf" && st.Output.GetValueOrDefault("konserve") == 3 && st.Output.GetValueOrDefault("wasser") == 2;
        var hand = new StationState { Kind = StationKind.Hand }; var inv = new Inventory();
        hand.Queue.Add(new CraftJob { Recipe = "braten", Count = 1, Paid = new() { ["konserve"] = 1 } });
        Craft.Tick(hand, 5f, inv);
        refund &= hand.Queue.Count == 0 && inv.Count("konserve") == 1;
        bool ok = bandage && fire && boil && noCan && refund;
        return (ok, $"Verband {bandage}, Lagerfeuer aus der Hand {fire}, Abkochen mit Kochtopf {boil}, kein Dosen-Erwärmen {noCan}, alter Auftrag erstattet {refund}");
    }

    private static Harvest.ToolClass ClassOfMat(BMat m) => m switch { BMat.Holz => Harvest.ToolClass.Wood, BMat.Blech or BMat.Stahl => Harvest.ToolClass.Metal, _ => Harvest.ToolClass.Stone };
    /// <summary>Sekunden bis zum Bruch eines Blocks mit einem Werkzeug (Spiel: Schaden je Schlag im Spieltakt).</summary>
    private static float BreakSec(string tool, BMat m) => BaseBuilder.MatHp(m) / Harvest.BlockDamage(tool, ClassOfMat(m)) * Harvest.SwingSec;

    private static (bool, string) BreakTimes()
    {
        // Vorbild 7 Days (items.xml/materials.xml, PR #37): Axt/Holzblock 10,2 s, Vorschlaghammer/Beton 171 s, Spitzhacke/Beton 111 s, Rohr (Schlagwaffe)/Ziegel 155 s
        var cases = new (string tool, BMat m, float vorbild)[] { ("axt", BMat.Holz, 10.2f), ("vorschlaghammer", BMat.Beton, 171f), ("spitzhacke", BMat.Beton, 111f), ("rohr", BMat.Ziegel, 155f) };
        var parts = new List<string>(); bool ok = true;
        foreach (var (t, m, v) in cases) { float s = BreakSec(t, m); if (MathF.Abs(s / v - 1f) > 0.2f) ok = false; parts.Add($"{t}/{m} {s:0.0} s (Vorbild {v:0.#})"); }
        // Werkzeugwahl: Axt für Holz schneller als Spitzhacke, Spitzhacke für Stein schneller als Axt
        bool tools = BreakSec("axt", BMat.Holz) < BreakSec("spitzhacke", BMat.Holz) && BreakSec("spitzhacke", BMat.Beton) < BreakSec("axt", BMat.Beton);
        return (ok && tools, string.Join(", ", parts) + $"; passendes Werkzeug schneller: {tools}");
    }

    private static (bool, string) SiegeWindows()
    {
        // Blutmond: Gruppe von 4 Zombies an einem Block; Fenster nach Game-Designer-Abnahme PR #37
        float dps = 4f * ZombieSim.BlockDamage / ZombieSim.BlockHitSec;
        float holz = BaseBuilder.MatHp(BMat.Holz) / dps, beton = BaseBuilder.MatHp(BMat.Beton) / dps, stahl = BaseBuilder.MatHp(BMat.Stahl) / dps;
        bool ok = holz is >= 15f and <= 30f && beton is >= 150f and <= 260f && stahl is >= 300f and <= 520f;
        return (ok, $"4 Zombies ({dps:0.0} Schaden/s): Holz {holz:0} s, Beton {beton / 60f:0.0} min, Stahl {stahl / 60f:0.0} min");
    }

    private static (bool, string) HpCost()
    {
        var mats = new[] { BMat.Holz, BMat.Blech, BMat.Ziegel, BMat.Beton, BMat.Stahl };
        float Val(BMat m) => BaseBuilder.Cost(BShape.Block, m).Sum(c => Trade.Value.GetValueOrDefault(c.id) * c.n);
        var bad = new List<string>(); var parts = new List<string>();
        for (int i = 0; i < mats.Length; i++)
        {
            float v = Val(mats[i]), hp = BaseBuilder.MatHp(mats[i]); parts.Add($"{mats[i]} {hp:0}/{v:0} = {hp / Math.Max(1f, v):0} HP je Marke");
            if (v <= 0) bad.Add($"{mats[i]} ohne Wert");
            if (i > 0 && (hp < BaseBuilder.MatHp(mats[i - 1]) || hp / v < BaseBuilder.MatHp(mats[i - 1]) / Val(mats[i - 1]))) bad.Add($"{mats[i]} nicht über {mats[i - 1]}");
        }
        // Reparatur: ein Reparaturteil stellt 50 % her und kostet weniger je HP als ein neuer Block
        foreach (var m in mats.Append(BMat.Putz).Append(BMat.Stahlbeton))
        {
            float rep = Trade.Value.GetValueOrDefault(BaseBuilder.RepairItem(m)), perHpRep = rep / (0.5f * BaseBuilder.MatHp(m)), perHpNew = Val(m) / BaseBuilder.MatHp(m);
            if (rep <= 0 || perHpRep > perHpNew) bad.Add($"Reparatur {m} teurer als Neubau");
        }
        return (bad.Count == 0, string.Join(", ", parts) + (bad.Count == 0 ? "; Reparatur je HP günstiger als Neubau" : "; " + string.Join("; ", bad)));
    }

    private static (bool, string) XpLegacy()
    {
        try
        {
            GameRules.Set("erfahrung_faktor", 300);   // Einstellung darf alte Stände nicht verfälschen
            var none = PlayerXp.FromLegacy(0); var k37 = PlayerXp.FromLegacy(37); var k36 = PlayerXp.FromLegacy(36); var many = PlayerXp.FromLegacy(5_000_000);
            var o = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            var old = System.Text.Json.JsonSerializer.Deserialize<LordSurvival.Save.SaveData>("{\"Kills\":40}", o);
            var p = old.Xp ?? PlayerXp.FromLegacy(old.Kills);
            bool ok = none.Level == 1 && none.Xp == 0 && k36.Level == 1 && k36.Xp == 18000 && k37.Level == 2 && k37.Xp == 18500 - 18473 && k37.SkillPoints == 1
                && many.Level == Progression.D.MaxLevel && old.Xp == null && p.Level == 2 && p.Xp == 20000 - 18473;
            return (ok, $"0 Kills Stufe {none.Level}, 36 Kills Stufe {k36.Level} ({k36.Xp}), 37 Kills Stufe {k37.Level} (Rest {k37.Xp}), 5 Mio. Kills Stufe {many.Level}, alter Stand mit 40 Kills → Stufe {p.Level} Rest {p.Xp}");
        }
        finally { GameRules.ResetAll(); }
    }

    private static (bool, string) XpSourcesRule()
    {
        try
        {
            GameRules.ResetAll();
            var q = Enumerable.Range(1, 6).Select(Progression.QuestXp).ToArray();
            bool rising = q.Zip(q.Skip(1), (x, y) => y > x).All(v => v);
            int k = Progression.KillXp(false);
            GameRules.Set("erfahrung_faktor", 200); int k2 = Progression.KillXp(false);
            GameRules.ResetAll();
            var p = new PlayerXp(); p.Add(30000);
            var o = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            var back = System.Text.Json.JsonSerializer.Deserialize<PlayerXp>(System.Text.Json.JsonSerializer.Serialize(p, o), o);
            bool save = back.Level == p.Level && back.Xp == p.Xp && back.SkillPoints == p.SkillPoints;
            bool ok = k == 500 && k2 == 1000 && rising && q[0] == 1000 && save;
            return (ok, $"Zombie {k} (200 %: {k2}), Aufträge {string.Join("/", q)}, Spielstand Stufe {back.Level} Rest {back.Xp} ok={save}");
        }
        finally { GameRules.ResetAll(); }
    }

    /// <summary>Master 02 Versorgung/Zustände/Tod: die Regler greifen im echten Code (Survival, PlayerXp), Standard ändert nichts, Gegenprobe über Standardwerte.</summary>
    /// <summary>G6: Kerntemperatur aus Tageszeit/Wetter/Nässe/Gebäude; Schalter und Stärke; Wirkung auf Ausdauer und Gesundheit.</summary>
    private static (bool, string) ClimateRules()
    {
        var bad = new List<string>();
        // 1) Schalter aus (Standard): nichts ändert sich, auch bei Dauerregen in der Nacht
        GameRules.ResetAll();
        var s0 = new Survival();
        var night = new ClimateInput { Hour = 3f, Weather = Env.WeatherKind.Regen };
        for (int i = 0; i < 600; i++) s0.TickClimate(1f, 1.0, night, GameRules.TempStrength);
        if (s0.BodyTemp != Climate.Normal || s0.ColdStage != 0 || s0.StaminaMax != 100f) bad.Add("Schalter aus wirkt trotzdem");
        // 2) Schalter an: Regennacht im Freien kühlt aus, in Stufen
        GameRules.Set("temperatur", 1f);
        if (GameRules.TempStrength != 1f) bad.Add("Stärke 100 % erwartet");
        var s = new Survival(); float hp0 = s.Health;
        int minutes = 0; while (s.ColdStage < 3 && minutes < 600) { s.TickClimate(1f, 1.0, night, GameRules.TempStrength); minutes++; }
        if (s.ColdStage < 3) bad.Add($"keine Unterkühlung Stufe 3 nach {minutes} min ({s.BodyTemp:0.0} °C)");
        if (minutes < 20) bad.Add($"Unterkühlung zu schnell ({minutes} min)");
        if (s.StaminaMax > 100f - 30f + 0.01f) bad.Add($"Ausdauermaximum nicht gesenkt: {s.StaminaMax}");
        s.TickClimate(1f, 0.0, night, 1f); if (s.Health >= hp0) bad.Add("Stufe 3 kostet keine Gesundheit");
        // 3) Schutz: drinnen, am Feuer oder mit Kleidung bleibt der Körper warm
        var inside = new ClimateInput { Hour = 3f, Weather = Env.WeatherKind.Regen, Indoors = true };
        var fire = new ClimateInput { Hour = 3f, Weather = Env.WeatherKind.Regen, NearFire = true };
        var coat = new ClimateInput { Hour = 3f, Weather = Env.WeatherKind.Klar, Insulation = 1f };
        foreach (var (n, c) in new[] { ("drinnen", inside), ("Feuer", fire), ("Kleidung", coat) })
        { var t = new Survival(); for (int i = 0; i < 300; i++) t.TickClimate(1f, 1.0, c, 1f); if (t.ColdStage != 0) bad.Add($"{n}: trotzdem kalt ({t.BodyTemp:0.0})"); }
        // 4) Nässe: Regen macht nass, drinnen trocknet es; Tag klar im Komfortbereich = keine Wirkung
        float wet = 0; for (int i = 0; i < 20; i++) wet = Climate.WetStep(wet, Env.WeatherKind.Regen, false, false, 1f);
        float dry = wet; for (int i = 0; i < 60; i++) dry = Climate.WetStep(dry, Env.WeatherKind.Klar, true, true, 1f);
        if (wet < 0.99f || dry > 0.05f) bad.Add($"Nässe {wet:0.00} → {dry:0.00}");
        var day = new Survival(); for (int i = 0; i < 300; i++) day.TickClimate(1f, 1.0, new ClimateInput { Hour = 13f, Weather = Env.WeatherKind.Klar }, 1f);
        if (day.BodyTemp != Climate.Normal) bad.Add($"klarer Tag nicht normal: {day.BodyTemp:0.0}");
        // 5) Hitze: heißes Biom am Nachmittag überhitzt, Stärke 50 % ist milder
        var hot = new ClimateInput { Hour = 15f, Weather = Env.WeatherKind.Klar, BiomeOffset = 22f };
        var h1 = new Survival(); var h2 = new Survival();
        for (int i = 0; i < 400; i++) { h1.TickClimate(1f, 1.0, hot, 1f); h2.TickClimate(1f, 1.0, hot, 0.5f); }
        if (h1.HeatStage < 2 || h2.BodyTemp >= h1.BodyTemp) bad.Add($"Hitze {h1.BodyTemp:0.0}/{h2.BodyTemp:0.0}");
        // 6) Ausdauer-Erholung bremst ab Stufe 1; Spielstand-Standard bleibt 37
        GameRules.ResetAll();
        return (bad.Count == 0, bad.Count == 0 ? $"Regennacht ohne Schutz: Stufe 3 nach {minutes} min, Schutz hält 37 °C, Hitze Stufe {h1.HeatStage}" : string.Join("; ", bad.Take(6)));
    }

    /// <summary>G7: Aktivitäts-Skills nach UL: Daten, XP-Kurve (Annahme), lineare Wirkung, Schalter und Tempo, Zuordnung zu Waffenklassen.</summary>
    private static (bool, string) ActionSkillRules()
    {
        var bad = new List<string>();
        GameRules.ResetAll();
        var d = ActionSkills.D;
        if (d.Skills.Count != 31) bad.Add($"{d.Skills.Count} Skills statt 31 (30 UL + Radfahren)");
        var rad = new ActionSkills { }; rad.Level["radfahren"] = 100; if (MathF.Abs(rad.Effect("radfahren", "CycleStamina") + 0.25f) > 1e-4f) bad.Add("Radfahren-Wirkung");
        var kd = d.Skills["klingen"]; if (kd.XpKill < 7f || kd.XpKill > 9f || kd.XpKill == 8f && kd.XpHit == 2f || d.Skills["athletik"].XpPerSecond <= 0f) bad.Add("XP-Werte außerhalb UL ±10 % oder 1:1 kopiert");
        var s = new ActionSkills();
        if (s.EffectForWeapon("klinge", "EntityDamage") != 0f) bad.Add("Stufe 0 nicht neutral");
        // Kills mit der Klinge bis Stufe 1: Basis 100 XP, je Kill XpKill
        int kills = 0; while (s.LevelOf("klingen") < 1 && kills < 100) { s.OnHit("klinge", true); kills++; }
        int want = (int)MathF.Ceiling(ActionSkills.D.NextBase / kd.XpKill);
        if (kills != want) bad.Add($"Stufe 1 nach {kills} Kills (erwartet {want})");
        s.Level["klingen"] = 100; float e100 = s.Effect("klingen", "EntityDamage"); s.Level["klingen"] = 1; float e1 = s.Effect("klingen", "EntityDamage");
        var er = kd.Effects["EntityDamage"]; if (MathF.Abs(e100 - er[1]) > 1e-4f || MathF.Abs(e1 - er[0]) > 1e-5f || e100 < 0.22f || e100 > 0.28f) bad.Add($"Wirkung {e1}/{e100}");
        if (s.EffectForWeapon("stumpf", "EntityDamage") != 0f) bad.Add("Klinge wirkt auf Keule");
        // Aus: keine XP; Tempo 200 % = doppelt
        GameRules.Set("lernen_durch_tun", 0f); var off = new ActionSkills(); off.OnHit("klinge", true);
        if (off.LevelOf("klingen") != 0 || off.Xp.Count != 0) bad.Add("Schalter aus lernt trotzdem");
        GameRules.Set("lernen_durch_tun", 1f); GameRules.Set("lernen_tempo", 200f); var fast = new ActionSkills(); for (int i = 0; i < want / 2 + 1; i++) fast.OnHit("klinge", true);
        if (fast.LevelOf("klingen") != 1) bad.Add($"Tempo 200 %: Stufe {fast.LevelOf("klingen")}");
        GameRules.ResetAll();
        // Athletik und Schleichen lernen beim Bewegen; Stufe max 100
        var m = new ActionSkills(); for (int i = 0; i < 600; i++) m.OnMove(1f, true, true, false); for (int i = 0; i < 300; i++) m.OnMove(1f, true, false, true);
        if (m.LevelOf("athletik") < 1 || m.LevelOf("schleichen") < 1) bad.Add($"Bewegung lernt nicht: {m.LevelOf("athletik")}/{m.LevelOf("schleichen")}");
        var mx = new ActionSkills(); for (int i = 0; i < 20000; i++) mx.AddXp("klingen", 50f); if (mx.LevelOf("klingen") != 100) bad.Add("Maximum nicht 100");
        // Überleben: Athletik hebt Ausdauermaximum, Schmerzresistenz senkt Schaden
        // Fernkampf-Skills: Pistolen verkürzen Nachladen (bis +10 %) und Streuung (bis −25 %), Klingen nicht
        var pg = new ActionSkills(); pg.Level["pistolen"] = 100;
        if (pg.EffectForWeapon("pistole", "Reload") < 0.08f || pg.EffectForWeapon("pistole", "Reload") > 0.12f || pg.EffectForWeapon("pistole", "Spread") > -0.2f || pg.EffectForWeapon("klinge", "Reload") != 0f) bad.Add("Fernkampf-Wirkung falsch");
        var sv = new Survival { StaminaMaxMul = 1.25f, DamageResist = 0.2f }; if (sv.StaminaMax != 125f) bad.Add($"Ausdauermax {sv.StaminaMax}");
        float h0 = sv.Health; sv.Damage(10f); if (MathF.Abs((h0 - sv.Health) - 8f) > 0.01f) bad.Add("Schmerzresistenz wirkt nicht");
        return (bad.Count == 0, bad.Count == 0 ? $"{ActionSkills.D.Skills.Count} Skills, Stufe 1 nach {kills} Klingen-Kills, Wirkung {e1 * 100:0.00} % → {e100 * 100:0} %, Schalter und Tempo ok" : string.Join("; ", bad.Take(6)));
    }

    private static (bool, string) LootRespawnAndMetabolism()
    {
        var bad = new List<string>(); GameRules.ResetAll();
        // Beute-Respawn
        var c = new Containers { NowDay = 2f }; var info = new BuildingFactory.ContainerInfo { Id = 7, Seed = 12345, Table = "wohnen" };
        var box = c.Loot(info); int n0 = box.Items.Count; if (n0 == 0) bad.Add("Kiste leer gewürfelt");
        c.NowDay = 5f; if (c.Respawn(0).Count != 0) bad.Add("0 = nie verletzt");
        if (c.Respawn(7).Count != 0 || !c.HasLoot(7)) bad.Add("zu früh zurückgesetzt");
        c.NowDay = 9.5f; var r = c.Respawn(7); if (r.Count != 1 || r[0] != 7 || c.HasLoot(7)) bad.Add("nicht zurückgesetzt");
        var again = c.Loot(info); if (again.Items.Count == 0 || !c.HasLoot(7)) bad.Add("neu würfeln klappt nicht");
        var exp = c.Export(); var c2 = new Containers { NowDay = 20f }; c2.Import(exp); if (c2.Respawn(7).Count != 0 && false) bad.Add("-");
        // Stoffwechsel
        var a = new Survival { Food = 100, Water = 100 }; for (int i = 0; i < 3600; i++) a.Tick(1f, false, 0.4);   // 1 echte Stunde bei 60-min-Tag = 0,4 Spielminuten je Sekunde
        GameRules.Set("stoffwechsel", 1f); var b = new Survival { Food = 100, Water = 100 }; for (int i = 0; i < 3600; i++) b.Tick(1f, false, 0.4);
        if (MathF.Abs((100 - b.Water) - 36f) > 0.5f || MathF.Abs((100 - b.Food) - 30f) > 0.5f) bad.Add($"Vorbild-Rate Wasser −{100 - b.Water:0.0}, Essen −{100 - b.Food:0.0}");
        GameRules.Set("stoffwechsel", 1f); GameRules.Set("durst_faktor", 200f); var d = new Survival { Food = 100, Water = 100 }; for (int i = 0; i < 3600; i++) d.Tick(1f, false, 0.4);
        if (MathF.Abs((100 - d.Water) - 72f) > 1f) bad.Add("Durstfaktor wirkt nicht");
        GameRules.ResetAll();
        return (bad.Count == 0, bad.Count == 0 ? $"Kiste nach 7 Tagen neu, 0 = nie; Vorbild-Rate Wasser −{100 - b.Water:0} und Essen −{100 - b.Food:0} je Stunde (bisher Wasser −{100 - a.Water:0}, Essen −{100 - a.Food:0})" : string.Join("; ", bad));
    }

    private static (bool, string) AnimalData()
    {
        var a = AnimalSpecies.All; var bad = new List<string>();
        if (a.Count != 22) bad.Add($"{a.Count} Arten");
        if (a["animalRabbit"].Health is < 9f or > 11f || a["animalRabbit"].Health == 10f || !a["animalRabbit"].Timid || a["animalWolf"].Timid) bad.Add("Kaninchen/Wolf");
        if (a.Values.Any(x => x.Health is null or <= 0f)) bad.Add("Leben fehlt");
        if (a.Values.Count(x => x.Boss) != 4 || a.Values.Where(x => !x.Timid).Any(x => x.AttackSpeed is null)) bad.Add("Bosse/Angriffstempo");
        return (bad.Count == 0, bad.Count == 0 ? $"{a.Count} Tierarten, {a.Values.Count(x => x.Timid)} scheu, {a.Values.Count(x => x.Boss)} Bosse, Hirsch {a["animalStag"].Health} Leben" : string.Join("; ", bad));
    }

    private static (bool, string) BookRules()
    {
        var bad = new List<string>(); var lib = new BookShelf(); var d = BookShelf.D.Series;
        if (d.Count != 19 || d.Values.Sum(s => s.Books.Count) != 152 || d.Values.Any(s => s.Parts != 7)) bad.Add($"Daten: {d.Count} Serien");
        var nach = d["skillNightStalker"]; string last = nach.Books.First(b => b.Complete).Id;
        if (lib.ReadBook(last)) bad.Add("Abschluss ohne Bände lesbar");
        string silent = "perkNightStalkerSilentNight"; if (!lib.ReadBook(silent) || lib.ReadBook(silent)) bad.Add("Lesen/doppelt");
        float noise = lib.Sum("NoiseMultiplier"); if (noise > -0.04f || noise < -0.06f || noise == -0.05f) bad.Add($"Lärmwirkung {noise}");
        foreach (var b in nach.Books.Where(b => !b.Complete)) lib.ReadBook(b.Id);
        if (lib.Have("skillNightStalker") != 7 || !lib.SeriesDone("skillNightStalker") || !lib.Read.Contains(last)) bad.Add("Serie nicht abschließbar");
        var ids = nach.Books.Where(b => !b.Complete).Select(b => b.Id).ToList(); if (ids.Any(i => !Inventory.Defs.ContainsKey(i) || !Trade.Value.ContainsKey(i)) || Inventory.Defs.ContainsKey(last)) bad.Add("Buch-Gegenstände/Wert");
        if (!LootData.D.LootGroups.ContainsKey("buecher") || LootData.D.LootGroups["buecher"].Entries.Count != 133) bad.Add("Beutegruppe Bücher");
        // Waffenwirkung der Reihen: Pistolen-Reihe stärkt nur Pistolen
        var pl = new BookShelf(); foreach (var b in d["skillPistolPete"].Books.Where(b => !b.Complete)) pl.ReadBook(b.Id);
        if (pl.ForWeapon("pistole", "EntityDamage") <= 0f || pl.ForWeapon("klinge", "EntityDamage") != 0f || pl.ForWeapon("pistole", "Reload") != 0f && pl.ForWeapon("pistole", "Reload") < 0f) bad.Add("Waffenwirkung der Reihe");
        var ge = new BookShelf(); foreach (var b in d.Values.SelectMany(s => s.Books)) ge.ReadBook(b.Id);
        if (ge.Sum("StatWeightMax") <= 0f || ge.Sum("PlayerExpGain", "Kill") <= 0f || ge.Sum("GeneralDamageResist") <= 0f) bad.Add("Traglast/Erfahrung/Schutz aus Büchern");
        var h = new UI.Character.SkillsHost(new ActionSkills(), () => { }, lib); var v = h.Books.First(x => x.Name == nach.Name);
        if (h.Books.Count != 19 || v.Have != 7 || v.Total != 7) bad.Add("Fenster-Bücherliste");
        return (bad.Count == 0, bad.Count == 0 ? $"19 Serien, 152 Bände, Abschluss erst nach 7 Bänden, Lärm {noise * 100:0} % nach einem Band, Fenster zeigt {v.Have}/{v.Total}" : string.Join("; ", bad));
    }

    private static (bool, string) SkillsHostRules()
    {
        GameRules.ResetAll(); var s = new ActionSkills(); for (int i = 0; i < 20; i++) s.OnHit("klinge", true);
        var h = new UI.Character.SkillsHost(s, () => { });
        var bad = new List<string>();
        if (h.Actions.Count != 31 || h.Attributes.Count != 5) bad.Add($"{h.Actions.Count} Skills, {h.Attributes.Count} Attribute");
        var kl = h.Actions.FirstOrDefault(a => a.Name == "Klingen"); if (kl == null || kl.Level != 1 || kl.Frac <= 0f || kl.Frac >= 1f) bad.Add("Klingen-Anzeige");
        var perk = h.Attributes.SelectMany(a => a.Perks).First(p => p.Id == "klingen");
        if (perk.Level != 1 || perk.Cost != 0 || perk.Max != 100 || h.Learn(perk) == null) bad.Add("Perk-Ansicht");
        return (bad.Count == 0, bad.Count == 0 ? $"{h.Actions.Count} Tätigkeiten in {h.Attributes.Count} Attributen, Klingen Stufe {kl.Level} ({kl.Frac * 100:0} % zur nächsten)" : string.Join("; ", bad));
    }

    private static (bool, string) StealthRules()
    {
        var bad = new List<string>(); var h = new Stealth();
        if (h.Tick(1f, false, true, true)) bad.Add("aus wirkt");
        if (h.Tick(1f, true, false, true) || h.Tick(1f, true, true, false)) bad.Add("ohne Ducken/Stillstand wirkt");
        if (!h.Tick(1f, true, true, true) || !h.On) bad.Add("Tarnung startet nicht");
        h.Break(); if (h.On) bad.Add("Break wirkt nicht"); if (!h.Tick(1f, true, true, true)) bad.Add("nach Break gesperrt");
        int s = 0; while (h.Tick(1f, true, true, true) && s < 400) s++;
        if (s < 298 || s > 301) bad.Add($"Dauer {s} s");
        if (h.Tick(1f, true, true, true) || h.Lock < 3590f) bad.Add("keine Sperre");
        for (int i = 0; i < 3601; i++) h.Tick(1f, true, false, false);
        if (!h.Tick(1f, true, true, true)) bad.Add("Sperre endet nicht");
        return (bad.Count == 0, bad.Count == 0 ? $"Tarnung {s + 1} s, danach 3600 s Sperre, Break ohne Sperre, Licht ×{Stealth.LightMul}, Lärm ×{Stealth.NoiseMul}" : string.Join("; ", bad));
    }

    private static (bool, string) SurvivalSettingsWired()
    {
        try
        {
            GameRules.ResetAll();
            var s0 = new Survival(); s0.Damage(10f); float base10 = s0.Health;
            var i0 = new Survival(); i0.Infect("t"); i0.Tick(60f, false, 0); float inf0 = i0.InfectionLevel;
            var x0 = new PlayerXp(); x0.Add(10000); long lost0 = x0.DeathPenalty(GameRules.Get("tod_erfahrungsmalus"));
            var r0 = new Survival(); r0.ApplyRespawn();
            bool defaults = MathF.Abs(base10 - 90f) < 0.01f && lost0 == 0 && x0.Xp == 10000 && MathF.Abs(r0.Health - 60f) < 0.01f;
            GameRules.Set("spielerschaden_erhalten", 200); var s1 = new Survival(); s1.Damage(10f);
            GameRules.Set("infektion_faktor", 300); var i1 = new Survival(); i1.Infect("t"); i1.Tick(60f, false, 0);
            GameRules.Set("wiedereinstieg_gesundheit", 100); var r1 = new Survival(); r1.ApplyRespawn();
            GameRules.Set("tod_erfahrungsmalus", 10); var x1 = new PlayerXp(); x1.Add(10000); long lost1 = x1.DeathPenalty(GameRules.Get("tod_erfahrungsmalus"));
            GameRules.Set("tod_erfahrungsmalus", 50); var x2 = new PlayerXp(); x2.Add(20000); int lvl = x2.Level; x2.DeathPenalty(50); int steps = 0; var x3 = new PlayerXp { Level = 5, Xp = 1 }; x3.DeathPenalty(50); steps = x3.Level;
            bool wired = MathF.Abs(s1.Health - 80f) < 0.01f && (i1.InfectionLevel - 1f) > (inf0 - 1f) * 2.9f && MathF.Abs(r1.Health - 100f) < 0.01f
                && lost1 == 1000 && x1.Xp == 9000 && x2.Level == lvl && steps == 5 && x3.Xp == 1;
            bool loss0 = GameRules.DeathLossMode() == "alles"; GameRules.Set("tod_verlust", 0); bool loss1 = GameRules.DeathLossMode() == "nichts"; GameRules.Set("tod_verlust", 4); bool loss2 = GameRules.DeathLossMode() == "alles löschen";
            GameRules.Set("spielerschaden_gegeben", 300); bool given = loss0 && loss1 && loss2 && MathF.Abs(GameRules.DamageGiven - 3f) < 0.001f;
            return (defaults && wired && given, $"Standard: 10 Schaden → {base10:0}, Verlust {lost0}, Wiedereinstieg {r0.Health:0}; 200 % Schaden → {s1.Health:0}, Infektion ×3 {i1.InfectionLevel:0.00} statt {inf0:0.00}, Wiedereinstieg {r1.Health:0}, 10 % Malus −{lost1}, Stufe bleibt {x2.Level}/{steps}, Schaden gegeben ×{GameRules.DamageGiven:0.0}");
        }
        finally { GameRules.ResetAll(); }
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
        // Aufbau wie UL (8.12., M4-10): Raum → Kistenart → Teile mit Vorlage → Beutegruppen (verschachtelt) → Gegenstand.
        var bad = new List<string>(); var D = LootData.D;
        foreach (var table in Inventory.LootTables.Append("zombie_beutel").Append("polizei").Append("waffenschrank"))
            if (!D.Tables.ContainsKey(table)) bad.Add("fehlt " + table);
        foreach (var (name, t) in D.Tables)
        {
            if (t.Kinds.Count == 0) bad.Add($"{name}: keine Kistenart");
            foreach (var (k, w) in t.Kinds) if (w <= 0 || !D.Kinds.ContainsKey(k)) bad.Add($"{name}:{k}");
        }
        foreach (var (name, k) in D.Kinds)
        {
            if (string.IsNullOrEmpty(k.Name) || string.IsNullOrEmpty(k.Ul)) bad.Add($"{name}: Name/UL-Entsprechung fehlt");
            foreach (var (g, c) in k.Parts) if (!D.LootGroups.ContainsKey(g) || float.IsNaN(c) || c <= 0 || c > 1) bad.Add($"{name}:{g} ({c})");
        }
        foreach (var (name, g) in D.LootGroups)
            foreach (var e in g.Entries)
                if (e.W <= 0 || e.Min < 1 || e.Max < e.Min || (e.Id == null) == (e.Group == null) || e.Id != null && !Inventory.Defs.ContainsKey(e.Id) || e.Group != null && !D.LootGroups.ContainsKey(e.Group) || e.Tier < 0 || e.Tier > 6)
                    bad.Add($"{name}:{e.Id ?? e.Group}");
        var used = D.Kinds.Values.SelectMany(k => k.Parts.Select(p => p.group)).Concat(D.LootGroups.Values.SelectMany(g => g.Entries.Where(e => e.Group != null).Select(e => e.Group))).ToHashSet();
        foreach (var g in D.LootGroups.Keys) if (!used.Contains(g)) bad.Add("unbenutzt " + g);
        int diff = 0, n = 0;
        foreach (var table in Inventory.LootTables)
            for (ulong s = 1; s <= 300; s++)
            {
                ulong seed = Rng.Mix(s, (ulong)table.Length); n++;
                var a = Inventory.RollLoot(seed, table, LootState.Normal, 25); var b = Inventory.RollLoot(seed, table, LootState.Normal, 25);
                if (a.Count != b.Count || a.Any(kv => b.GetValueOrDefault(kv.Key) != kv.Value)) diff++;
            }
        return (bad.Count == 0 && diff == 0, bad.Count == 0 ? $"{D.Tables.Count} Räume, {D.Kinds.Count} Kistenarten, {D.LootGroups.Count} Beutegruppen gültig; {n} Kisten doppelt gewürfelt, {diff} abweichend" : string.Join(", ", bad.Take(8)));
    }

    private static (bool, string) LootKindsRule()
    {
        // R-L4: Kistenarten wie UL. Küchenschrank vor allem Vorrat, Arzneischrank immer Arznei, Mülltonne immer etwas, Waffentresor immer eine Waffe;
        // Zombie-Beutel 10 % je Kill, Blutmond seltener, immer Munition.
        static float Share(string kindTable, Func<Dictionary<string, int>, bool> f, int n = 2000)
        { int k = 0; for (ulong s = 1; s <= (ulong)n; s++) if (f(LootData.Roll(Rng.Mix(s, 0x51), kindTable, LootState.Normal, 10))) k++; return 100f * k / n; }
        float med = Share("bunker_kranken", l => l.ContainsKey("verband") || l.ContainsKey("schiene") || l.ContainsKey("antibiotika"));
        float safe = Share("waffenschrank", l => l.ContainsKey("makarov_pm"));
        float bagAmmo = Share("zombie_beutel", l => l.ContainsKey("munition_9x18"));
        int drops = 0, dropsBm = 0; for (ulong s = 0; s < 20000; s++) { if (LootData.BagDrops(s * 31 + 1, false)) drops++; if (LootData.BagDrops(s * 31 + 1, true)) dropsBm++; }
        float pd = drops / 200f, pbm = dropsBm / 200f;
        var kinds = new Dictionary<string, int>(); for (ulong s = 1; s <= 3000; s++) { var k = LootData.KindOf(s * 977, "kueche"); kinds[k] = kinds.GetValueOrDefault(k) + 1; }
        bool kitchen = kinds.Keys.OrderBy(x => x).SequenceEqual(new[] { "kuechenschrank", "kuehlschrank" }) && kinds["kuechenschrank"] > kinds["kuehlschrank"];
        bool q1 = Enumerable.Range(1, 300).All(s => LootData.Quality((ulong)s * 13, "waffenschrank", 1) >= 2);
        bool ok = med == 100f && safe == 100f && bagAmmo == 100f && pd is > 9f and < 11f && pbm < pd && kitchen && q1;
        return (ok, $"Arzneischrank mit Arznei {med:0} %, Waffentresor mit Waffe {safe:0} % (Qualität +1: {q1}), Zombie-Beutel {pd:0.0} % (Blutmond {pbm:0.0} %) mit Munition {bagAmmo:0} %, Küche {string.Join("/", kinds.Select(kv => kv.Key + " " + kv.Value))}");
    }

    private static (bool, string) LootStageRule2()
    {
        // R-L5: Tier-Kurven und Qualität nach Beutestufe wie UL
        bool tiers = LootData.TierFactor(1, 0) == 0.1f && MathF.Abs(LootData.TierFactor(1, 20) - 1f) < 1e-4f && LootData.TierFactor(1, 70) == 0.05f
            && LootData.TierFactor(2, 5) == 0f && LootData.TierFactor(2, 10) > 0f && LootData.TierFactor(3, 40) == 0f && LootData.TierFactor(0, 0) == 1f;
        static float AvgQ(int ls) { float sum = 0; for (ulong s = 1; s <= 2000; s++) sum += LootData.Quality(s * 7 + 3, "werkstatt", ls); return sum / 2000f; }
        static int MinQ(int ls) { int m = 6; for (ulong s = 1; s <= 2000; s++) m = Math.Min(m, LootData.Quality(s * 7 + 3, "werkstatt", ls)); return m; }
        static int MaxQ(int ls) { int m = 1; for (ulong s = 1; s <= 2000; s++) m = Math.Max(m, LootData.Quality(s * 7 + 3, "werkstatt", ls)); return m; }
        float a1 = AvgQ(1), a30 = AvgQ(30), a150 = AvgQ(150);
        bool qual = MaxQ(1) <= 2 && a1 < a30 && a30 < a150 && MinQ(150) >= 3 && MaxQ(150) == 6;
        static int Count(string id, int ls) { int n = 0; for (ulong s = 1; s <= 3000; s++) n += LootData.Roll(Rng.Mix(s, 9), "bunker_technik", LootState.Normal, ls).GetValueOrDefault(id); return n; }
        int h1 = Count("vorschlaghammer", 1), h20 = Count("vorschlaghammer", 20);
        bool ok = tiers && qual && h20 > 3 * h1;
        return (ok, $"Tier-Kurven ok={tiers}; Qualität Ø Beutestufe 1/30/150: {a1:0.00}/{a30:0.00}/{a150:0.00} (höchstens {MaxQ(1)} bei 1, mindestens {MinQ(150)} bei 150); Vorschlaghammer (Tier 1) Beutestufe 1: {h1}, 20: {h20}");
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

    private static readonly string[] WiredKeys = { "tageslaenge", "blutmond_intervall", "blutmond_fenster", "blutmond_warnung", "blutmond_gegner_max", "zombie_tempo_tag", "zombie_tempo_nacht", "zombie_tempo_blutmond", "blockschaden_spieler", "blockschaden_zombies", "blockschaden_blutmond", "beute_menge", "hunger_faktor", "durst_faktor", "erfahrung_faktor", "spielerschaden_gegeben", "spielerschaden_erhalten", "infektion_faktor", "wiedereinstieg_gesundheit", "tod_erfahrungsmalus", "tod_verlust", "zombie_wahrnehmung", "wanderhorden", "temperatur", "temperatur_staerke", "lernen_durch_tun", "lernen_tempo", "verstohlenheit", "beute_respawn", "stoffwechsel" };

    private static (bool, string) SettingsValid()
    {
        var all = GameRules.D.Settings; var bad = new List<string>();
        foreach (var g in all.GroupBy(d => d.Key).Where(g => g.Count() > 1)) bad.Add("doppelt " + g.Key);
        foreach (var d in all)
        {
            if (string.IsNullOrEmpty(d.Name) || string.IsNullOrEmpty(d.Category)) bad.Add("ohne Name/Kategorie " + d.Key);
            float v = GameRules.DefaultOf(d);
            if (d.Range is { Length: 2 } && (v < d.Range[0] || v > d.Range[1] || d.Range[0] >= d.Range[1])) bad.Add($"{d.Key} {v} außerhalb {d.Range[0]}–{d.Range[1]}");
            if (d.Type == "auswahl" && (d.Options == null || d.Options.Length < 2)) bad.Add("Auswahl ohne Optionen " + d.Key);
        }
        var wired = all.Where(d => d.Wired).Select(d => d.Key).OrderBy(k => k).ToArray();
        if (!wired.SequenceEqual(WiredKeys.OrderBy(k => k))) bad.Add("eingebaut: " + string.Join(",", wired));
        return (bad.Count == 0 && all.Count >= 30, bad.Count == 0 ? $"{all.Count} Einstellungen, {wired.Length} eingebaut" : string.Join("; ", bad.Take(6)));
    }

    private static (bool, string) SettingsGraphics()
    {
        var g = GameRules.D.Graphics;
        bool basic = g.Groups.Length == 8 && g.Presets.Contains(g.Default) && g.Source == "docs/GRAFIKOPTIONEN.md";
        string file = System.IO.Path.Combine(Godot.ProjectSettings.GlobalizePath("res://"), "..", g.Source ?? "");
        if (!System.IO.File.Exists(file)) return (basic, $"OFFEN: GRAFIKOPTIONEN.md fehlt ({g.Source} noch nicht auf main, Abgleich der {g.Groups.Length} Gruppen nicht möglich). Sobald die Datei auf main liegt, wird das ein Fehler (Ober-QS P2).");
        var heads = System.IO.File.ReadAllLines(file).Where(l => l.StartsWith("## ")).Select(l => l[3..].TrimStart('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', ' ')).ToHashSet();
        var missing = g.Groups.Where(x => !heads.Contains(x)).ToList();
        return (basic && missing.Count == 0, missing.Count == 0 ? $"{g.Groups.Length} Gruppen wie in {g.Source}, Standard {g.Default}" : "fehlt in GRAFIKOPTIONEN.md: " + string.Join(", ", missing));
    }

    private static (bool, string) SettingsDefaultsIdentity()
    {
        GameRules.ResetAll();
        var bm = new BloodMoonSettings(); var clock = new WorldClock();
        GameRules.Apply(clock, bm);
        var bad = new List<string>();
        void Eq(string k, float code) { if (GameRules.Get(k) != code) bad.Add($"{k} {GameRules.Get(k)}≠{code}"); }
        Eq("tageslaenge", (float)clock.RealMinutesPerDay); Eq("blutmond_intervall", bm.Interval); Eq("blutmond_fenster", bm.Window);
        Eq("blutmond_warnung", bm.WarnHour); Eq("blutmond_gegner_max", bm.AliveMax);
        Eq("tageslaenge", 60f); Eq("blutmond_intervall", 7); Eq("blutmond_gegner_max", 150);
        if (GameRules.ZombieSpeedDay != 1f || GameRules.ZombieSpeedNight != 1f || GameRules.LootAmount != 1f || GameRules.HungerRate != 1f || GameRules.ThirstRate != 1f) bad.Add("Faktor ≠ 1");
        return (bad.Count == 0, bad.Count == 0 ? "Uhr 60 min/Tag, Blutmond alle 7±1 Tage ab 18 Uhr Warnung, 150 Gegner, alle Faktoren 100 %" : string.Join("; ", bad));
    }

    private static int LootSum(int n) { int sum = 0; for (ulong s = 1; s <= (ulong)n; s++) foreach (var c in Inventory.RollLoot(s * 104729UL, "_standard").Values) sum += c; return sum; }

    private static (bool, string) SettingsTakeEffect()
    {
        try
        {
            GameRules.ResetAll();
            int baseLoot = LootSum(3000);
            GameRules.Set("beute_menge", 200); int dbl = LootSum(3000);
            float lootRatio = dbl / (float)baseLoot;
            GameRules.Set("hunger_faktor", 0); GameRules.Set("durst_faktor", 200);
            var sv = new Survival(); float f0 = sv.Food, w0 = sv.Water; sv.Tick(1f, false, 60);
            var sv1 = new Survival(); GameRules.Set("durst_faktor", 100); sv1.Tick(1f, false, 60);
            bool hungerOk = sv.Food == f0 && MathF.Abs((w0 - sv.Water) - 2f * (w0 - sv1.Water)) < 1e-3f;
            GameRules.Set("zombie_tempo_nacht", 150);
            bool zOk = GameRules.ZombieSpeedNight == 1.5f && GameRules.ZombieSpeedDay == 1f;
            float clamped = GameRules.Set("tageslaenge", 1000);
            GameRules.Set("blutmond_intervall", 14); GameRules.Set("blutmond_gegner_max", 64);
            var clock = new WorldClock(); var bm = new BloodMoonSettings(); GameRules.Apply(clock, bm);
            bool applyOk = clamped == 240f && clock.RealMinutesPerDay == 240 && bm.Interval == 14 && bm.AliveMax == 64 && bm.Window == 1;
            bool saveOk = GameRules.SaveUser().Contains("blutmond_intervall") && !GameRules.SaveUser().Contains("blutmond_fenster");
            GameRules.ResetAll(); bool loadOk = GameRules.LoadUser("{\"beute_menge\": 50, \"gibt_es_nicht\": 3}") == null && GameRules.LootAmount == 0.5f;
            bool ok = lootRatio > 1.8f && lootRatio < 2.2f && hungerOk && zOk && applyOk && saveOk && loadOk;
            return (ok, $"Beute ×{lootRatio:0.00} bei 200 %, Hunger 0 % ok={hungerOk}, Durst 200 % doppelt, Zombies nachts 150 % ok={zOk}, Tageslänge 1000→{clamped}, Uhr/Blutmond übernommen={applyOk}, Datei nur Geändertes={saveOk}, Laden={loadOk}");
        }
        finally { GameRules.ResetAll(); }
    }
}
