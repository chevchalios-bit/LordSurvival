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
        var a = ZombieSpecies.All; var bad = new System.Collections.Generic.List<string>();
        if (a.Length < 3 || a.Length > 8 || a[0].Id != "schlurfer") bad.Add("Anzahl/Grundart");
        if (a[0].Hp != 100f || a[0].Speed != 1f || a[0].Size != 1f || a[0].Damage != 1f || a[0].Sense != 1f) bad.Add("Grundart nicht neutral");
        if (a.Select(x => x.Id).Distinct().Count() != a.Length) bad.Add("doppelte Kennung");
        if (a.Any(x => x.Hp <= 0 || x.Speed <= 0.2f || x.Size < 0.8f || x.Size > 1.3f || x.Sense <= 0 || x.AttackPause <= 0)) bad.Add("Wert außerhalb");
        if (a.Any(x => x.Ranged)) bad.Add("Fernangriff (Lord 17.12.: keine Wurf-/Spuckattacke)");
        if (a.Any(x => x.Id.Contains("spinne"))) bad.Add("Spinnenzombie (Lord 17.12.: nicht gewünscht)");
        return (bad.Count == 0, bad.Count == 0 ? $"{a.Length} Arten: {string.Join(", ", a.Select(x => x.Name))}" : string.Join("; ", bad));
    }

    private static (bool, string) Pick()
    {
        int n = 20000; var cp = new int[ZombieSpecies.All.Length]; var ch = new int[cp.Length];
        for (int k = 0; k < n; k++) { cp[ZombieSpecies.Pick(ZombieSpecies.HashU(k * 1.37f, k * 0.71f), false)]++; ch[ZombieSpecies.Pick(ZombieSpecies.HashU(k * 0.5f, k * 2.9f, 7), true)]++; }
        float sumP = ZombieSpecies.All.Sum(x => x.WeightPlace), sumH = ZombieSpecies.All.Sum(x => x.WeightHorde);
        bool ok = true; string d = "";
        for (int i = 0; i < cp.Length; i++)
        {
            float eP = ZombieSpecies.All[i].WeightPlace / sumP, eH = ZombieSpecies.All[i].WeightHorde / sumH;
            ok &= MathF.Abs(cp[i] / (float)n - eP) < 0.03f && MathF.Abs(ch[i] / (float)n - eH) < 0.03f;
            d += $"{ZombieSpecies.All[i].Name} {cp[i] * 100f / n:0}%/{ch[i] * 100f / n:0}% ";
        }
        return (ok, "Ort/Horde: " + d);
    }

    private static (bool, string) Switches()
    {
        // Wahrnehmung: Wütender (wild_bonus 1,6) hört nachts bei „nur Nacht“ weiter als bei „aus“; Schlurfer bleibt gleich
        var w = new LordSurvival.World.WorldGen(new LordSurvival.World.WorldConfig { Seed = "LORD-16" });
        var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        var rnd = new Random(1);
        int iw = sim.Spawn(10, 10, rnd, ZState.Idle, -1, long.MinValue, (byte)Array.FindIndex(ZombieSpecies.All, x => x.Id == "wuetender"));
        int isl = sim.Spawn(20, 20, rnd, ZState.Idle, -1, long.MinValue, 0);
        var wp = ZombieSpecies.All.First(x => x.Id == "wuetender");
        bool stats = iw >= 0 && sim.Hp[iw] == wp.Hp && sim.HpMax[iw] == wp.Hp && sim.Species[iw] != 0 && sim.Hp[isl] == 100f && sim.Species[isl] == 0;
        GameRules.Set("zombie_wahrnehmung", 2);
        bool ws = GameRules.WildSense == 2f;
        GameRules.Set("zombie_dichte", 200); GameRules.Set("wanderhorden", 0);
        bool sw = GameRules.ZombieDensity == 2f && !GameRules.Wanderhorden;
        GameRules.ResetAll();
        bool def = GameRules.ZombieDensity == 1f && GameRules.WildSense == 0f && GameRules.Wanderhorden;
        // Horden-Ereignis bei ausgeschalteten Wanderhorden: keine neue Horde
        var hd = new HordeDirector(w, w.SeedHash, 0);
        GameRules.Set("wanderhorden", 0);
        var h = hd.Update(1000, new Godot.Vector3(0, 0, 0), sim, rnd);
        GameRules.ResetAll();
        bool noH = h == null;
        return (stats && ws && sw && def && noH, $"Werte der Art im Sim {stats}, Wahrnehmung-Schalter {ws}, Dichte/Wanderhorden {sw}, Standard unverändert {def}, keine Horde bei aus {noH}");
    }
}
