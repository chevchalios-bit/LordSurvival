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

    private static int Idx(string id) => Array.FindIndex(ZombieSpecies.All, x => x.Id == id);

    private static (bool, string) Data()
    {
        var a = ZombieSpecies.All; var v = ZombieSpecies.Variants; var bad = new System.Collections.Generic.List<string>();
        string[] must = { "zombieBoe", "zombieArlene", "zombieSoldier", "zombieBiker", "zombieUtilityWorker", "zombieRancher", "zombiePlagueSpitter", "zombieChuck", "zombieFrostclaw", "zombieFatCop", "zombieScreamer", "zombieDemolition", "zombieMutated", "zombieMaleHazmat", "zombieBurnt", "zombieSteveCrawler", "ulmZombieFirefighter" };
        foreach (var m in must) if (Idx(m) < 0) bad.Add("Vorbild-Art fehlt: " + m);
        if (!v.Select(x => x.Id).SequenceEqual(new[] { "keine", "feral", "radiated", "charged", "infernal" })) bad.Add("Varianten");
        if (a[0].Id != "zombieBoe" || ZombieSpecies.VariantOf(0).Id != "keine") bad.Add("Index 0 muss Boe ohne Variante sein (Spielstände, alte Aufrufe)");
        ref readonly var n = ref ZombieSpecies.StatOf(0, 0);
        if (MathF.Abs(n.Hp - 100f) > 0.01f || MathF.Abs(n.Speed - 1f) > 1e-4f || MathF.Abs(n.Damage - 1f) > 1e-4f || MathF.Abs(n.Size - 1f) > 1e-4f || MathF.Abs(n.Block - 1f) > 1e-4f) bad.Add($"Boe nicht neutral (Leben {n.Hp})");
        if (a.Select(x => x.Id).Distinct().Count() != a.Length) bad.Add("doppelte Kennung");
        // echte Vorbildwerte (entityclasses.xml): Arlene 125, Boe 200, Biker 600; Radiated Boe 900; Rüstung Soldat 50 %, Utility/Biker 20 %, Feuerwehr 50 %
        float L(string id, int var) => ZombieSpecies.StatOf((byte)Idx(id), (byte)var).Hp / ZombieSpecies.D.LifeScale;
        if (L("zombieArlene", 0) != 125f || L("zombieBoe", 0) != 200f || L("zombieBiker", 0) != 600f || L("zombieBoe", 2) != 900f || L("zombieArlene", 1) != 500f) bad.Add("Lebenswerte des Vorbilds");
        if (a[Idx("zombieSoldier")].Armor != 0.5f || a[Idx("zombieUtilityWorker")].Armor != 0.2f || a[Idx("zombieBiker")].Armor != 0.2f || a[Idx("ulmZombieFirefighter")].Armor != 0.5f) bad.Add("Rüstung");
        if (ZombieSpecies.StatOf((byte)Idx("zombieBoe"), 2).Regen <= 0f || ZombieSpecies.StatOf((byte)Idx("zombieBoe"), 0).Regen != 0f) bad.Add("Radiated-Regeneration");
        if (L("zombieDemolition", 0) != 2000f) bad.Add("Demolition 2000 (UL)");
        if (a.Any(x => x.Id.ToLowerInvariant().Contains("spider"))) bad.Add("Spinnenzombie (Lord 17.12.: nicht gewünscht)");
        foreach (var id in new[] { "zombieRancher", "zombiePlagueSpitter", "zombieChuck", "zombieFrostclaw" }) { var r = a[Idx(id)]; if (!r.Active || r.Note == null || !r.Note.Contains("KEINE")) bad.Add(id + ": Art bleibt, aber ohne Wurf-/Spuckattacke (Lord)"); }
        if (a.Where(x => !x.Active).Any(x => x.Note == null)) bad.Add("offene Art ohne Hinweis");
        return (bad.Count == 0, bad.Count == 0 ? $"{a.Length} Arten aus dem Vorbild, {a.Count(x => x.Active)} aktiv, {a.Count(x => !x.Active)} offen ({string.Join(", ", a.Where(x => !x.Active).Select(x => x.Name))})" : string.Join("; ", bad));
    }

    private static (bool, string) Pick()
    {
        var a = ZombieSpecies.All; int nv = ZombieSpecies.Variants.Length; int n = 40000;
        var cp = new int[a.Length * nv]; var ch = new int[a.Length * nv]; bool exists = true;
        for (int k = 0; k < n; k++)
        {
            byte s1 = ZombieSpecies.Pick(ZombieSpecies.HashU(k * 1.37f, k * 0.71f), false, out byte v1); cp[s1 * nv + v1]++;
            byte s2 = ZombieSpecies.Pick(ZombieSpecies.HashU(k * 0.5f, k * 2.9f, 7), true, out byte v2); ch[s2 * nv + v2]++;
            exists &= ZombieSpecies.Exists(s1, v1) && ZombieSpecies.Exists(s2, v2) && a[s1].Active && a[s2].Active;
        }
        float WP(int i, int v) => a[i].Active && a[i].WeightPlace.TryGetValue(ZombieSpecies.Variants[v].Id, out var w) ? w : 0f;
        float WH(int i, int v) => a[i].Active && a[i].WeightHorde.TryGetValue(ZombieSpecies.Variants[v].Id, out var w) ? w : 0f;
        float sP = 0, sH = 0; for (int i = 0; i < a.Length; i++) for (int v = 0; v < nv; v++) { sP += WP(i, v); sH += WH(i, v); }
        bool ok = exists; float maxDev = 0; int feralP = 0, radP = 0, radH = 0;
        for (int i = 0; i < a.Length; i++)
            for (int v = 0; v < nv; v++)
            {
                maxDev = MathF.Max(maxDev, MathF.Max(MathF.Abs(cp[i * nv + v] / (float)n - WP(i, v) / sP), MathF.Abs(ch[i * nv + v] / (float)n - WH(i, v) / sH)));
                if (WP(i, v) == 0 && cp[i * nv + v] > 0) ok = false; if (WH(i, v) == 0 && ch[i * nv + v] > 0) ok = false;
                if (v == 1) feralP += cp[i * nv + v]; if (v == 2) { radP += cp[i * nv + v]; radH += ch[i * nv + v]; }
            }
        ok &= maxDev < 0.01f && radH > radP;   // Radiated nur in Horden (Vorbild: Orts-/Nachtgruppen haben keine)
        return (ok, $"größte Abweichung Soll/Ist {maxDev * 100:0.00} %-Punkte, Feral an Orten {feralP * 100f / n:0.0} %, Radiated Ort {radP * 100f / n:0.0} % / Horde {radH * 100f / n:0.0} %, nur aktive Arten und vorhandene Varianten {exists}");
    }

    private static (bool, string) Switches()
    {
        // Wahrnehmung: Feral (wild_bonus 1,6) hört nachts bei „nur Nacht“ weiter als bei „aus“; Normaler bleibt gleich
        var w = new LordSurvival.World.WorldGen(new LordSurvival.World.WorldConfig { Seed = "LORD-16" });
        var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        var rnd = new Random(1);
        int iw = sim.Spawn(10, 10, rnd, ZState.Idle, -1, long.MinValue, (byte)Idx("zombieBoe"), 2);   // Boe + Radiated
        int isl = sim.Spawn(20, 20, rnd, ZState.Idle, -1, long.MinValue, 0);
        int sol = Idx("zombieSoldier");
        int isd = sim.Spawn(30, 30, rnd, ZState.Idle, -1, long.MinValue, (byte)sol, 0);
        bool stats = iw >= 0 && MathF.Abs(sim.Hp[iw] - 450f) < 1f && sim.HpMax[iw] == sim.Hp[iw] && sim.Variant[iw] == 2 && sim.Hp[isl] == 100f && sim.Variant[isl] == 0;
        float hs0 = sim.Hp[isd]; sim.Damage(isd, 40f, new Godot.Vector3(30, 0, 30)); bool armor = MathF.Abs((hs0 - sim.Hp[isd]) - 20f) < 0.01f;   // Soldat 50 %
        sim.Hp[iw] = 100f; for (int k = 0; k < 40; k++) sim.Update(0.5f, new ZombieSim.PlayerSense { Pos = new Godot.Vector3(5000, 0, 5000), Valid = false }, rnd); bool regen = sim.Hp[iw] > 100f && sim.Hp[iw] <= 450f * 0.8f;   // Radiated regeneriert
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
