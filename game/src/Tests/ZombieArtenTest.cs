using System;
using System.Linq;
using LordSurvival.Actors;
using LordSurvival.Core;

namespace LordSurvival.Tests;

/// <summary>Zombie-Arten als Daten (R28 vorgezogen, Lord 17.12.): Daten gültig, gewichtete Auswahl, Werte im Sim, drei Schalter verdrahtet.</summary>
public static class ZombieArtenTest
{
    public static System.Collections.Generic.IEnumerable<(string, bool, string)> Run()
    {
        yield return Run1("ZombieArten Daten", Data);
        yield return Run1("ZombieArten Auswahl", Pick);
        yield return Run1("ZombieArten Schalter", Switches);
    }
    private static (string, bool, string) Run1(string n, Func<(bool, string)> f)
    {
        try { var (ok, d) = f(); return (n, ok, d); } catch (Exception e) { return (n, false, e.Message); }
        finally { GameRules.ResetAll(); }
    }

    private static (bool, string) Data()
    {
        var a = ZombieSpecies.All; var v = ZombieSpecies.Variants; var bad = new System.Collections.Generic.List<string>();
        string[] must = { "slim", "normal", "fit", "strong", "utility", "biker", "soldat", "wight", "rancher", "schneezombie", "crawler", "hazmat", "burnt", "cop", "screamer", "demolition", "mutated" };
        foreach (var m in must) if (!a.Any(x => x.Id == m)) bad.Add("Vorbild-Art fehlt: " + m);
        string[] vm = { "keine", "feral", "radiated", "charged", "infernal" };
        if (!v.Select(x => x.Id).SequenceEqual(vm)) bad.Add("Varianten");
        var n = a.First(x => x.Id == "normal");
        if (n.Hp != 100f || n.Speed != 1f || n.Size != 1f || n.Damage != 1f) bad.Add("Normal nicht neutral");
        if (a[0].Id != "normal" || ZombieSpecies.VariantOf(0).Id != "keine") bad.Add("Index 0 muss Normal ohne Variante sein (Spielstände, alte Aufrufe)");
        if (a.Select(x => x.Id).Distinct().Count() != a.Length) bad.Add("doppelte Kennung");
        if (a.Any(x => x.Hp <= 0 || x.Speed <= 0.2f || x.Size < 0.8f || x.Size > 1.3f || x.AttackPause <= 0 || x.Armor < 0 || x.Armor > 0.9f)) bad.Add("Wert außerhalb");
        // Vorbild-Verhältnisse: Slim 125 : Normal 200 : Strong 450; Soldat 50 %, Utility/Biker 20 %; Radiated > 1000 (5× Normal)
        var sl = a.First(x => x.Id == "slim"); var st = a.First(x => x.Id == "strong");
        if (MathF.Abs(sl.Hp / n.Hp - 125f / 200f) > 0.02f || MathF.Abs(st.Hp / n.Hp - 450f / 200f) > 0.02f) bad.Add("Lebenverhältnis Slim/Strong");
        if (a.First(x => x.Id == "soldat").Armor != 0.5f || a.First(x => x.Id == "utility").Armor != 0.2f || a.First(x => x.Id == "biker").Armor != 0.2f) bad.Add("Rüstung");
        var rad = v.First(x => x.Id == "radiated");
        if (rad.Hp < 5f || rad.Regen <= 0 || MathF.Abs(rad.RegenTo - 0.8f) > 1e-4f) bad.Add("Radiated");
        if (v.First(x => x.Id == "charged").OnlyBodies is not { } cb || cb.Contains("strong") || v.First(x => x.Id == "infernal").OnlyBodies is not { } ib || ib.Contains("slim")) bad.Add("Charged/Infernal-Körper");
        // Lord 17.12.: kein Spinnenzombie; Rancher/Schneezombie ohne Wurf-/Spuckattacke (Datenfeld gibt es nicht, Hinweis im Text)
        if (a.Any(x => x.Id.Contains("spinne") || x.Id.Contains("spider"))) bad.Add("Spinnenzombie (Lord 17.12.: nicht gewünscht)");
        foreach (var id in new[] { "rancher", "schneezombie" }) { var r = a.First(x => x.Id == id); if (r.Note == null || !r.Note.Contains("KEINE")) bad.Add(id + " ohne Hinweis keine Fernattacke"); }
        if (a.Any(x => x.Id == "laeufer" || x.Id == "schlurfer" || x.Id == "dicker" || x.Id == "wuetender")) bad.Add("erfundene Art");
        return (bad.Count == 0, bad.Count == 0 ? $"{a.Length} Arten, {v.Length} Varianten (Vorbild), aktiv: {string.Join(", ", a.Where(x => x.WeightPlace + x.WeightHorde > 0).Select(x => x.Id))}" : string.Join("; ", bad));
    }

    private static (bool, string) Pick()
    {
        int n = 20000; var a = ZombieSpecies.All; var cp = new int[a.Length]; var ch = new int[a.Length]; int feralP = 0, feralH = 0; bool bodyOk = true;
        for (int k = 0; k < n; k++)
        {
            byte s1 = ZombieSpecies.Pick(ZombieSpecies.HashU(k * 1.37f, k * 0.71f), ZombieSpecies.HashU(k * 0.71f, k * 1.37f, 5), false, out byte v1); cp[s1]++; if (v1 == 1) feralP++;
            byte s2 = ZombieSpecies.Pick(ZombieSpecies.HashU(k * 0.5f, k * 2.9f, 7), ZombieSpecies.HashU(k * 2.9f, k * 0.5f, 5), true, out byte v2); ch[s2]++; if (v2 == 1) feralH++;
            foreach (var (s, v) in new[] { (s1, v1), (s2, v2) }) { var vv = ZombieSpecies.VariantOf(v); bodyOk &= vv.OnlyBodies == null || vv.OnlyBodies.Contains(a[s].Body); }
        }
        float sumP = a.Sum(x => x.WeightPlace), sumH = a.Sum(x => x.WeightHorde);
        bool ok = bodyOk; string d = "";
        for (int i = 0; i < a.Length; i++)
        {
            float eP = a[i].WeightPlace / sumP, eH = a[i].WeightHorde / sumH;
            ok &= MathF.Abs(cp[i] / (float)n - eP) < 0.03f && MathF.Abs(ch[i] / (float)n - eH) < 0.03f;
            ok &= (a[i].WeightPlace > 0 || cp[i] == 0) && (a[i].WeightHorde > 0 || ch[i] == 0);
            if (cp[i] + ch[i] > 0) d += $"{a[i].Id} {cp[i] * 100f / n:0}%/{ch[i] * 100f / n:0}% ";
        }
        ok &= feralH > feralP;   // Feral in Horden häufiger als an Orten
        return (ok, $"Ort/Horde: {d}· Feral Ort {feralP * 100f / n:0.0}% Horde {feralH * 100f / n:0.0}% · Variante passt zum Körper {bodyOk}");
    }

    private static (bool, string) Switches()
    {
        // Wahrnehmung: Feral (wild_bonus 1,6) hört nachts bei „nur Nacht“ weiter als bei „aus“; Normaler bleibt gleich
        var w = new LordSurvival.World.WorldGen(new LordSurvival.World.WorldConfig { Seed = "LORD-16" });
        var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        var rnd = new Random(1);
        int iw = sim.Spawn(10, 10, rnd, ZState.Idle, -1, long.MinValue, (byte)Array.FindIndex(ZombieSpecies.All, x => x.Id == "normal"), 2);   // Normal + Radiated
        int isl = sim.Spawn(20, 20, rnd, ZState.Idle, -1, long.MinValue, 0);
        int sol = Array.FindIndex(ZombieSpecies.All, x => x.Id == "soldat");
        int isd = sim.Spawn(30, 30, rnd, ZState.Idle, -1, long.MinValue, (byte)sol, 0);
        bool stats = iw >= 0 && MathF.Abs(sim.Hp[iw] - 500f) < 1f && sim.HpMax[iw] == sim.Hp[iw] && sim.Variant[iw] == 2 && sim.Hp[isl] == 100f && sim.Variant[isl] == 0;
        float hs0 = sim.Hp[isd]; sim.Damage(isd, 40f, new Godot.Vector3(30, 0, 30)); bool armor = MathF.Abs((hs0 - sim.Hp[isd]) - 20f) < 0.01f;   // Soldat 50 %
        sim.Hp[iw] = 100f; for (int k = 0; k < 40; k++) sim.Update(0.5f, new ZombieSim.PlayerSense { Pos = new Godot.Vector3(5000, 0, 5000), Valid = false }, rnd); bool regen = sim.Hp[iw] > 100f && sim.Hp[iw] <= 500f * 0.8f;   // Radiated regeneriert
        GameRules.Set("zombie_wahrnehmung", 2);
        bool ws = GameRules.WildSense == 2f;
        GameRules.Set("wanderhorden", 0);
        bool sw = !GameRules.Wanderhorden;
        GameRules.ResetAll();
        bool def = GameRules.WildSense == 0f && GameRules.Wanderhorden;
        // Horden-Ereignis bei ausgeschalteten Wanderhorden: keine neue Horde
        var hd = new HordeDirector(w, w.SeedHash, 0);
        GameRules.Set("wanderhorden", 0);
        var h = hd.Update(1000, new Godot.Vector3(0, 0, 0), sim, rnd);
        GameRules.ResetAll();
        bool noH = h == null;
        return (stats && armor && regen && ws && sw && def && noH, $"Werte Art+Variante im Sim {stats}, Rüstung Soldat {armor}, Regeneration {regen}, Wahrnehmung-Schalter {ws}, Wanderhorden {sw}, Standard unverändert {def}, keine Horde bei aus {noH}");
    }
}
