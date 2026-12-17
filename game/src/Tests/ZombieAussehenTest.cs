using System;
using System.Collections.Generic;
using System.Linq;
using LordSurvival.Actors;
using LordSurvival.Core;

namespace LordSurvival.Tests;

/// <summary>
/// Platzhalter-Aussehen je Zombie-Art (Lord 17.12. „mach den besten Platzhalter“; Master v19 Kap. 03 „unterschiedliche Silhouetten und Kleidung,
/// Wiederholungen vermeiden“): jede Art hat ein Aussehen, Körper und Masken existieren, Frauen-/Männerarten auf passenden Körpern,
/// Packen in INSTANCE_CUSTOM verlustfrei (auch Halbgenauigkeit), Leichen behalten Art und Variante, die häufigen Arten sehen verschieden aus.
/// </summary>
public static class ZombieAussehenTest
{
    public static IEnumerable<(string, bool, string)> Run()
    {
        yield return Run1("ZombieAussehen Daten", Data);
        yield return Run1("ZombieAussehen Körper", Bodies);
        yield return Run1("ZombieAussehen Packen", Pack);
        yield return Run1("ZombieAussehen Leiche", Corpse);
    }
    private static (string, bool, string) Run1(string n, Func<(bool, string)> f)
    {
        try { var (ok, d) = f(); return (n, ok, d); } catch (Exception e) { return (n, false, e.Message); }
        finally { GameRules.ResetAll(); }
    }

    private static readonly string[] Frauen = { "zombieArlene", "zombieDarlene", "zombieMarlene", "zombieNurse", "zombiePartyGirl", "zombieFemaleFat", "zombieScreamer" };

    private static (bool, string) Data()
    {
        var d = ZombieAussehen.D; var arten = ZombieSpecies.All; var bad = new List<string>();
        var ids = d.Arten.Select(a => a.Id).ToList();
        foreach (var a in arten) if (!ids.Contains(a.Id)) bad.Add("ohne Aussehen: " + a.Id);
        foreach (var id in ids) if (!arten.Any(a => a.Id == id)) bad.Add("Aussehen ohne Art: " + id);
        if (ids.Distinct().Count() != ids.Count) bad.Add("doppelte Kennung");
        if (arten.Length > ZombieAussehen.MaxArten) bad.Add($"{arten.Length} Arten > {ZombieAussehen.MaxArten} Shader-Plätze");
        if (!d.Platzhalter) bad.Add("Platzhalter-Kennzeichen fehlt");
        foreach (var a in d.Arten)
        {
            foreach (var h in a.Oben.Farben.Concat(a.Unten.Farben).Concat(a.Kopf.Farben)) if (!ZombieAussehen.TryColor(h, out _, out _, out _)) bad.Add($"{a.Id}: Farbe {h}");
            if (a.Oben.Farben.Length == 0 || a.Unten.Farben.Length == 0) bad.Add(a.Id + ": ohne Kleidungsfarbe");
            if (!d.Muster.Contains(a.Oben.Muster) || !d.Muster.Contains(a.Unten.Muster)) bad.Add(a.Id + ": Muster unbekannt");
            if (!d.KopfArten.Contains(a.Kopf.Art) || !d.HautArten.Contains(a.Haut) || !d.Streifen.Contains(a.Streifen)) bad.Add(a.Id + ": Kopf/Haut/Streifen unbekannt");
            if (string.IsNullOrEmpty(a.Notiz)) bad.Add(a.Id + ": ohne Notiz (was Platzhalter ist)");
            if (a.Koerper.Length == 0) bad.Add(a.Id + ": ohne Körper");
        }
        // Vorbild-Merkmale (Plan Abschnitt 3): Boe kahl, Soldat Tarn oliv + Helm, Hazmat Maske, Feuerwehr/Arbeiter Reflexstreifen, Häftling orange, Demolition Brustladung
        ZombieAussehen.Art A(string id) => d.Arten.First(x => x.Id == id);
        if (ZombieAussehen.Of(0).Id != "zombieBoe" || A("zombieBoe").Kopf.Art != "kahl") bad.Add("Boe (Index 0) kahl");
        if (A("zombieSoldier").Oben.Muster != "tarn" || A("zombieSoldier").Kopf.Art != "helm") bad.Add("Soldat Tarn + Helm");
        if (A("zombieMaleHazmat").Kopf.Art != "maske" || A("zombieMaleHazmat").Oben.Muster != "schutz") bad.Add("Hazmat Maske + Schutzanzug");
        if (A("ulmZombieFirefighter").Streifen == "keine" || A("zombieUtilityWorker").Streifen == "keine") bad.Add("Reflexstreifen");
        if (!A("zombieDemolition").Brustladung) bad.Add("Demolition Brustladung");
        if (A("zombieBurnt").Haut != "verbrannt" || A("zombieFrostclaw").Haut != "frost" || A("zombieMutated").Haut != "mutiert") bad.Add("Hautarten");
        // Wiederholungen vermeiden: die zehn häufigsten Arten (Ort) haben je ein eigenes Aussehen
        float W(ZombieSpecies.Art a) => a.WeightPlace.Values.Sum();
        var top = arten.Where(a => a.Active).OrderByDescending(W).Take(10).ToList();
        string Sig(ZombieAussehen.Art a) => string.Join(",", a.Koerper) + "|" + a.Oben.Muster + a.Oben.Farben[0] + "|" + a.Unten.Muster + a.Unten.Farben[0] + "|" + a.Kopf.Art + "|" + a.BeineKurz + a.OberteilAus + a.KittelLang;
        var sigs = top.Select(a => Sig(A(a.Id))).ToList();
        if (sigs.Distinct().Count() != sigs.Count) bad.Add("häufige Arten mit gleichem Aussehen");
        int alle = d.Arten.Select(Sig).Distinct().Count();
        if (alle < d.Arten.Length) bad.Add($"nur {alle} verschiedene Aussehen für {d.Arten.Length} Arten");
        var (ob, un, ko, ha, fl) = ZombieAussehen.ShaderFelder();
        if (ob.Length != 144 * 4 || ha.Length != 48 * 4) bad.Add("Feldgrößen passen nicht zum Shader (144/48)");
        return (bad.Count == 0, bad.Count == 0 ? $"{d.Arten.Length} Arten mit Aussehen, {alle} verschieden, häufigste 10 verschieden ({string.Join(", ", top.Select(a => a.Name))}); PLATZHALTER" : string.Join("; ", bad));
    }

    private static (bool, string) Bodies()
    {
        var set = ZombieVatSet.Load(false); var bad = new List<string>();
        if (set == null) return (false, "assets/zombies fehlt");
        var names = set.Variants.Select(v => v.Name).ToHashSet();
        foreach (var n in names) if (!Godot.ResourceLoader.Exists($"{ZombieVatSet.Dir}/{n}_teile.png") && !Godot.FileAccess.FileExists($"{ZombieVatSet.Dir}/{n}_teile.png")) bad.Add("Maske fehlt: " + n);
        foreach (var a in ZombieAussehen.D.Arten)
        {
            foreach (var k in a.Koerper) if (!names.Contains(k)) bad.Add($"{a.Id}: Körper {k} fehlt");
            bool frau = Frauen.Contains(a.Id);
            if (frau && a.Koerper.Any(k => !k.StartsWith("zw_"))) bad.Add(a.Id + ": Frauenart auf Männerkörper");
            if (!frau && a.Id != "zombieBurnt" && a.Koerper.Any(k => k.StartsWith("zw_"))) bad.Add(a.Id + ": Männerart auf Frauenkörper");
        }
        var bodies = ZombieAussehen.Bodies(set);
        int boe = 0;
        for (int t = 0; t < 256; t++)
        {
            int b = ZombieAussehen.BodyOf(bodies, 0, t);
            if (!ZombieAussehen.Of(0).Koerper.Contains(set.Variants[b].Name)) boe++;
        }
        if (boe > 0) bad.Add($"Boe {boe}× auf fremdem Körper");
        // jede Art nutzt alle ihre Körper (Tönung verteilt)
        for (int s = 0; s < bodies.Length; s++)
        {
            var used = Enumerable.Range(0, 256).Select(t => ZombieAussehen.BodyOf(bodies, s, t)).Distinct().Count();
            if (used != bodies[s].Length) bad.Add($"Art {s}: {used}/{bodies[s].Length} Körper genutzt");
        }
        return (bad.Count == 0, bad.Count == 0 ? $"{names.Count} Körper mit Teile-Maske, Frauen-/Männerarten passend, Boe nur auf {string.Join("/", ZombieAussehen.Of(0).Koerper)}" : string.Join("; ", bad));
    }

    private static (bool, string) Pack()
    {
        int bad = 0; string first = null;
        for (int s = 0; s < ZombieAussehen.MaxArten; s++)
            for (int t = 0; t < 256; t += 3)
                for (int c = 0; c < 32; c += 5)
                    for (int v = 0; v < 5; v++)
                    {
                        // Halbgenauigkeit (Kompatibilitäts-Renderer) und volle Genauigkeit
                        foreach (bool half in new[] { false, true })
                        {
                            float r = ZombieAussehen.PackClip(c, v), b = ZombieAussehen.PackArt(s, t);
                            if (half) { r = (float)(Half)r; b = (float)(Half)b; }
                            ZombieAussehen.UnpackClip(r, out int c2, out int v2); ZombieAussehen.UnpackArt(b, out int s2, out int t2);
                            bool ok = c2 == c && v2 == v && s2 == s && (half ? Math.Abs(t2 - t) <= 10 : t2 == t);
                            if (!ok) { bad++; first ??= $"s{s} t{t} c{c} v{v} half={half} → s{s2} t{t2} c{c2} v{v2}"; }
                        }
                    }
        return (bad == 0, bad == 0 ? "Clip/Variante/Art exakt, Tönung exakt (voll) bzw. ±10/255 (halb)" : $"{bad} Fehler, z. B. {first}");
    }

    private static (bool, string) Corpse()
    {
        var w = new LordSurvival.World.WorldGen(new LordSurvival.World.WorldConfig { Seed = "LORD-AUSSEHEN" });
        var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        var rnd = new Random(3);
        int soldat = Array.FindIndex(ZombieSpecies.All, a => a.Id == "zombieSoldier");
        int i = sim.Spawn(0, 0, rnd, ZState.Idle, -1, long.MinValue, (byte)soldat, 2);
        sim.Kill(i);
        bool ok = sim.CorpseCount == 1 && sim.Corpses[0].Species == soldat && sim.Corpses[0].Variant == 2;
        return (ok, ok ? "Leiche behält Art (Soldat) und Variante (Radiated): gleicher Körper und gleiche Kleidung nach dem Tod" : $"Leiche Art {sim.Corpses[0].Species} Variante {sim.Corpses[0].Variant}");
    }
}
