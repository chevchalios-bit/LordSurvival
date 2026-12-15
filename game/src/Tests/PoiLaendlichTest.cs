using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>
/// Prüfungen der ländlichen POIs (POI-Bauer 1, ls-gen-3.1): Bauernhaus, Scheune, Stall, Schuppen, Unterstand und Hof als Gruppe.
/// Je Art: drei Zustände und mindestens drei Varianten, Statik wie Spielerbauten (gut erhalten verliert 0 Zellen), Öffnungen frei und aus ganzen
/// Blöcken (kein Teilblock-Sturz), Boden ohne Loch, Außenhülle geschlossen bis auf Öffnungen, gegliedert (kein Quader), gleicher Entwurf bei gleichem Seed.
/// Einbindung im TestRunner: foreach (var (n, ok, d) in PoiLaendlichTest.Run()) Check(n, ok, d);
/// </summary>
public static class PoiLaendlichTest
{
    private static readonly BuildingKind[] Kinds = { BuildingKind.Farmhouse, BuildingKind.Barn, BuildingKind.Stable, BuildingKind.Shed, BuildingKind.Shelter };
    public static readonly string[] Seeds = { "LORD-16", "E5", "F6", "G7", "H8", "K9" };

    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var only = System.Environment.GetEnvironmentVariable("LS_TEST");
        if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains("PoiLaendlichTest")) return res;
        void Try(string name, Func<(bool, string)> f)
        {
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/"))); }
        }
        var missing = new[] { "lz_8_6_1_m", "kop_3_0", "gi_6_m", "lt_h" }.Where(k => Blocks.Find(k) < 0).ToList();
        if (missing.Count > 0) { res.Add(("POI ländlich: Katalogformen", false, "fehlen: " + string.Join(", ", missing))); return res; }
        var worlds = Seeds.Select(s => new WorldGen(new WorldConfig { Seed = s, Generator = "ls-gen-3.1" })).ToList();
        Try("POI ländlich: Bauernhaus, Scheune, Stall, Schuppen, Unterstand (3 Zustände, ≥3 Varianten, Statik, Öffnungen, Hülle)", () => Buildings(worlds));
        Try("POI ländlich: Hof als Gruppe (Zaun, Tor 4 m, Gebäude im Hof-Lot ohne Überlappung)", () => Farms(worlds));
        return res;
    }

    private static PoiBlocks.Plan DesignOf(WorldGen w, Settlement s, int bi)
    {
        var b = s.Buildings[bi];
        var bunker = w.Bunkers.FirstOrDefault(x => x.Settlement == w.Settlements.IndexOf(s) && x.Building == bi && x.Entrance != BunkerEntrance.Well);
        return PoiBlocks.Design(w, b, bunker, new Rng(Rng.Mix(w.SeedHash, (ulong)(s.Id * 1000 + bi) + 0xB10C)));
    }

    private static (bool, string) Buildings(List<WorldGen> worlds)
    {
        var problems = new List<string>();
        var seen = new Dictionary<(BuildingKind, PoiState), int>();
        var variants = new Dictionary<BuildingKind, HashSet<int>>();
        int n = 0, maxCells = 0, litterB = 0, s1Min = int.MaxValue, farmhouses = 0; long cells = 0, litterN = 0;
        var dekoSets = new HashSet<string>();
        var lintel = PoiBlocks.Lintel;
        foreach (var w in worlds)
            foreach (var s in w.Settlements)
                for (int bi = 0; bi < s.Buildings.Count; bi++)
                {
                    var b = s.Buildings[bi];
                    if (!Kinds.Contains(b.Kind)) continue;
                    if (!PoiBlocks.Handles(w, b.Kind)) { problems.Add($"{w.Cfg.Seed}: {b.Kind} nicht aus Blöcken"); continue; }
                    n++;
                    seen[(b.Kind, b.State)] = seen.GetValueOrDefault((b.Kind, b.State)) + 1;
                    if (!variants.TryGetValue(b.Kind, out var vs)) variants[b.Kind] = vs = new HashSet<int>();
                    vs.Add(LandBau.Variant(b, 3));
                    var p = DesignOf(w, s, bi);
                    cells += p.Cells.Count; maxCells = Math.Max(maxCells, p.Cells.Count);
                    string id = $"{w.Cfg.Seed}/{s.Name}/{b.Kind}#{bi} {b.State} V{LandBau.Variant(b, 3)}";
                    if (problems.Count > 40) continue;
                    if (b.State == PoiState.Intakt && (p.Dropped > 0 || p.Removed > 0)) problems.Add($"{id}: gut erhalten, aber {p.Dropped} ohne Halt ({string.Join(" ", p.DroppedCells.Take(4).Select(d => $"{d.part}{d.c}"))}; Yg {p.Yg}), {p.Removed} entfernt");
                    if (b.State != PoiState.Intakt && p.Removed == 0) problems.Add($"{id}: Zustand ohne Wirkung");
                    if (p.Cells.Values.Any(c => c.Shape == lintel)) problems.Add($"{id}: Teilblock-Sturz (MASSSTAB 3.2)");
                    for (int x = p.X0 + 1; x < p.X1; x++)
                        for (int z = p.Z0 + 1; z < p.Z1; z++)
                            if (!p.Cells.ContainsKey((x, p.Yg - 1, z)) && !(p.HasShaft && p.ShaftCells.HasPoint(new Vector2(x + 0.5f, z + 0.5f)))) { problems.Add($"{id}: Loch im Boden bei {x},{z}"); x = p.X1; break; }
                    // Öffnungen frei (Tür/Tor 2 Lagen, Fenster mit Rahmen), führen hinein
                    foreach (var o in b.Openings)
                    {
                        var c = ((int)MathF.Floor(o.Pos.X), p.Yg + 1, (int)MathF.Floor(o.Pos.Y));
                        if (p.Cells.TryGetValue(c, out var oc) && !(!o.Door && oc.Part == PoiBlocks.Part.Fenster)) problems.Add($"{id}: {(o.Door ? "Tür" : "Fenster")} zugesetzt bei {c}");
                        if (o.Door && p.Cells.ContainsKey((c.Item1, p.Yg, c.Item3))) problems.Add($"{id}: Türschwelle zugesetzt");
                        if (!b.Interior.HasPoint(o.Inside)) problems.Add($"{id}: Öffnung führt nicht hinein");
                        if (!o.Door && p.State == PoiState.Intakt && !p.Cells.ContainsKey(c)) problems.Add($"{id}: Fenster ohne Rahmen");
                    }
                    // Streugut (Lord 14:38, W3_ueberwuchert): vorhanden, nie vor Türen/Toren, nicht in Bauteilen
                    var litter = p.Props.Concat(p.Litter).Where(q => q.name is "Fass" or "Blech" or "Eimer" or "Kanister" or "Sack" or "Brett" or "Papier" or "Dose" or "Stroh").ToList();
                    litterN += litter.Count; litterB++;
                    if (litter.Count == 0) problems.Add($"{id}: ohne Streugut");
                    foreach (var o in b.Openings.Where(o => o.Door))
                        if (litter.Any(q => q.name != "Stroh" && new Vector2(q.c.X, q.c.Z).DistanceTo(o.Outside) < 0.9f)) { problems.Add($"{id}: Streugut vor Tür/Tor"); break; }
                    // Liste S1 (GEGEN_STERIL.md): Umfeldring 0–5 m belegt
                    {
                        var ring = b.Footprint.Grow(5f);
                        int outN = p.Props.Concat(p.Litter).Count(q => !b.Footprint.HasPoint(new Vector2(q.c.X, q.c.Z)) && ring.HasPoint(new Vector2(q.c.X, q.c.Z)));
                        int need = b.State switch { PoiState.Intakt => 8, PoiState.Zerstoert => 12, _ => 15 };
                        s1Min = Math.Min(s1Min, outN);
                        if (outN < need) problems.Add($"{id}: Umfeld nur {outN} Teile (S1 ≥ {need})");
                    }
                    // Schläfer (Roadmap R28): Zombie-Art „bauer“, mindestens ein Platz
                    if (b.ZombieArt != "bauer" || p.Sleepers.Count == 0) problems.Add($"{id}: ohne Schläfer/Zombie-Art ({b.ZombieArt}, {p.Sleepers.Count})");
                    // Grundplatten (gemeinsame Prüfung #18 f366f48): keine Betonfläche auf Bodenhöhe mit freier Kante > 0,55 m über Gelände
                    var slabs = PoiBlocks.FreeSlabEdges(w, p, 0.20f);   // Ober-QS 17:10: Beton-Grenze 0,20 m
                    if (slabs.Count > 0) problems.Add($"{id}: Grundplatte {string.Join(" ", slabs.Take(2))}");
                    // Torflügel (Katalog-Tore, PR #47) ragen in keinen Block
                    foreach (var q in p.Props.Where(q => q.name == "Torfluegel"))
                    {
                        var mn = q.c - q.s / 2 + Vector3.One * 0.02f; var mx = q.c + q.s / 2 - Vector3.One * 0.02f;
                        bool hit = false;
                        for (int x = (int)MathF.Floor(mn.X); x <= (int)MathF.Floor(mx.X) && !hit; x++)
                            for (int y = (int)MathF.Floor(mn.Y); y <= (int)MathF.Floor(mx.Y) && !hit; y++)
                                for (int z = (int)MathF.Floor(mn.Z); z <= (int)MathF.Floor(mx.Z) && !hit; z++)
                                    if (p.Cells.TryGetValue((x, y, z), out var hc) && hc.Part is not (PoiBlocks.Part.Fundament or PoiBlocks.Part.Vordach or PoiBlocks.Part.Dach)) hit = true;
                        if (hit) { problems.Add($"{id}: Torflügel im Block"); break; }
                    }
                    if (p.State != PoiState.Intakt) continue;
                    // Hülle: nur Öffnungen (Türen, Tore, Fenster) offen; der Unterstand ist vorn offen
                    if (b.Kind != BuildingKind.Shelter)
                    {
                        int gaps = 0;
                        for (int y = p.Yg; y < p.Yg + PoiBlocks.StoreyCells; y++)
                            for (int x = p.X0; x <= p.X1; x++)
                                for (int z = p.Z0; z <= p.Z1; z++)
                                {
                                    if (x != p.X0 && x != p.X1 && z != p.Z0 && z != p.Z1) continue;
                                    if (p.Cells.ContainsKey((x, y, z))) continue;
                                    if (Near(b, x, z)) continue;
                                    gaps++;
                                }
                        if (gaps > 0) problems.Add($"{id}: {gaps} Lücken in der Außenwand");
                    }
                    if (!p.Cells.Values.Any(c => c.Shape is BShape.Dachfirst or BShape.Schraege)) problems.Add($"{id}: kein Satteldach");
                    if (!p.Cells.Values.Any(c => c.Shape == PoiBlocks.EaveOver)) problems.Add($"{id}: Traufe ohne Dachüberstand");
                    // Gliederung je Art (Master 01d: kein ungegliederter Quader)
                    switch (b.Kind)
                    {
                        case BuildingKind.Barn:
                            if (!p.Cells.Values.Any(c => c.Part == PoiBlocks.Part.Stuetze)) problems.Add($"{id}: Scheune ohne Ständer/Leiter");
                            if (!p.Cells.Values.Any(c => c.Part == PoiBlocks.Part.Decke)) problems.Add($"{id}: Scheune ohne Heuboden");
                            if (b.Openings.Count(o => o.Door) < 2) problems.Add($"{id}: Scheune ohne Tor");
                            if (p.Props.Count(q => q.name == "Torfluegel") < 2) problems.Add($"{id}: Scheunentor ohne Flügel");
                            break;
                        case BuildingKind.Stable:
                            if (p.Cells.Values.Count(c => c.Part == PoiBlocks.Part.Gelaender) < 4) problems.Add($"{id}: Stall ohne Boxen");
                            break;
                        case BuildingKind.Farmhouse:
                        {
                            // Musterhaus-Körper (Lord 10.12.): Brennzelle 1 × 1 × 1 frei hinter der Kaminöffnung (S-Feuerstelle), Platz für Schornstein
                            // hinten und Veranda vorn frei von Nachbargebäuden, Deko-Vielfalt je Haus (S-Vielfalt)
                            var back = b.DoorSide switch { 0 => new Vector2(0, 1), 1 => new Vector2(-1, 0), 2 => new Vector2(0, -1), _ => new Vector2(1, 0) };
                            var reach = b.Plot.Merge(new Rect2(b.Footprint.GetCenter() + back * (MathF.Abs(back.X) > 0 ? b.Size.X : b.Size.Y) / 2 + back * 1.5f - Vector2.One * 0.5f, Vector2.One));
                            foreach (var o2 in s.Buildings) if (o2 != b && o2.Plot.Grow(0.3f).Intersects(reach.Grow(-0.3f))) { problems.Add($"{id}: Bauernhaus überdeckt {o2.Kind}"); break; }
                            // Feuerstelle INNEN (Lord 15.12., Kamin-Referenzen): Brennzelle 1 × 1 × 1 im Grundriss auf Fußbodenhöhe frei, Boden und Decke (Sturz) vorhanden,
                            // beidseitig Wangen (Wand) auf Fußbodenhöhe, Rückwand (Wand) dahinter, kein Gegenstand darin; Außen keine Zelle vor der Rückwand frei nötig
                            bool Wand(int x, int z) => p.Cells.TryGetValue((x, p.Yg, z), out var wc) && wc.Part == PoiBlocks.Part.Wand;
                            bool fire = Enumerable.Range(p.X0, p.X1 - p.X0 + 1).Any(x => Enumerable.Range(p.Z0, p.Z1 - p.Z0 + 1).Any(z =>
                                !p.Cells.ContainsKey((x, p.Yg, z)) && (p.Cells.ContainsKey((x, p.Yg - 1, z)) || (p.HasShaft && p.ShaftCells.HasPoint(new Vector2(x + 0.5f, z + 0.5f)))) && p.Cells.ContainsKey((x, p.Yg + 1, z))   // über dem Kellerschacht trägt die Schachtdecke den Boden
                                && ((Wand(x - 1, z) && Wand(x + 1, z) && (Wand(x, z - 1) || Wand(x, z + 1))) || (Wand(x, z - 1) && Wand(x, z + 1) && (Wand(x - 1, z) || Wand(x + 1, z))))
                                && !p.Props.Any(q => MathF.Abs(q.c.X - x - 0.5f) < 0.5f + q.s.X / 2 - 0.01f && MathF.Abs(q.c.Z - z - 0.5f) < 0.5f + q.s.Z / 2 - 0.01f && q.c.Y - q.s.Y / 2 < p.Yg + 1 && q.c.Y + q.s.Y / 2 > p.Yg)));
                            if (!fire) problems.Add($"{id}: keine freie Brennzelle 1 × 1 × 1 (Feuerstelle innen: Wangen, Rückwand, Boden, Sturz)");
                            dekoSets.Add(string.Join(",", p.Deko.Where(d => d.set.StartsWith("dm:")).Select(d => d.set).OrderBy(x => x)));
                            farmhouses++;
                        }
                            if (!p.Cells.Values.Any(c => c.Shape == BShape.Schornstein)) problems.Add($"{id}: Bauernhaus ohne Schornstein");
                            if (b.Porch == 0 && b.AnnexSide < 0) problems.Add($"{id}: Bauernhaus ohne Veranda und Anbau");
                            if (!p.Cells.Values.Any(c => c.Part == PoiBlocks.Part.Fenster && c.Shape == PoiBlocks.WindowFrame)) problems.Add($"{id}: Bauernhaus ohne Fenster");
                            int mess = p.Props.Count(q => q.name is "Kleidung" or "Papier" or "Tasche" or "Koffer");
                            if (mess < 3) problems.Add($"{id}: gut erhalten, aber kaum Spuren der Flucht ({mess})");
                            break;
                        case BuildingKind.Shelter:
                            if (p.Cells.Values.Count(c => c.Part == PoiBlocks.Part.Stuetze) < 4) problems.Add($"{id}: Unterstand ohne Pfosten");
                            break;
                    }
                    // gleicher Seed → gleicher Entwurf (Zustand nach Laden gleich)
                    var q2 = DesignOf(w, s, bi);
                    if (q2.Cells.Count != p.Cells.Count || q2.Cells.Any(kv => !p.Cells.TryGetValue(kv.Key, out var c0) || c0.Shape != kv.Value.Shape || c0.Rot != kv.Value.Rot)) problems.Add($"{id}: Entwurf nicht reproduzierbar");
                }
        bool dekoSatz = DekoModelle.Teile().Any();   // Deko-Satz (PR #63) kommt mit dem Musterhaus auf main
        if (dekoSatz && farmhouses >= 4 && dekoSets.Count < farmhouses / 2) problems.Add($"S-Vielfalt: nur {dekoSets.Count} verschiedene Deko-Sätze in {farmhouses} Bauernhäusern");
        foreach (var k in Kinds)
        {
            foreach (var st in new[] { PoiState.Intakt, PoiState.Zerstoert, PoiState.Ruine })
                if (seen.GetValueOrDefault((k, st)) == 0) problems.Add($"{k} {st} kommt in keiner Welt vor");
            if (variants.GetValueOrDefault(k)?.Count is not >= 3) problems.Add($"{k}: nur {variants.GetValueOrDefault(k)?.Count ?? 0} Varianten");
        }
        string detail = $"{n} Gebäude, Ø {(n > 0 ? cells / n : 0)} Blöcke (max. {maxCells}), Ø {(litterB > 0 ? (float)litterN / litterB : 0):0.0} Streugut-Teile, Umfeld min. {s1Min}, Bauernhäuser gut erhalten {farmhouses} mit {(dekoSatz ? dekoSets.Count.ToString() : "– (Deko-Satz #63 fehlt)")} verschiedenen Deko-Sätzen; " + string.Join(", ", seen.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key.Item1} {kv.Key.Item2} {kv.Value}"));
        return (problems.Count == 0, problems.Count == 0 ? detail : string.Join("; ", problems.Take(12)) + $" ({problems.Count} Befunde) · " + detail);
    }

    private static bool Near(Building b, int x, int z) => b.Openings.Any(o => MathF.Floor(o.Pos.X) == x && MathF.Floor(o.Pos.Y) == z) || InGate(b, x, z);

    /// <summary>Wandzelle in einem Tor (Scheune 4–5 breit, Stall-Doppeltür, Schuppen-Doppeltür): gehört zu einer Tür-Öffnung derselben Wand im Abstand ≤ 2.</summary>
    private static bool InGate(Building b, int x, int z)
    {
        if (b.Kind is not (BuildingKind.Barn or BuildingKind.Stable or BuildingKind.Shed)) return false;
        foreach (var o in b.Openings.Where(o => o.Door))
        {
            int ox = (int)MathF.Floor(o.Pos.X), oz = (int)MathF.Floor(o.Pos.Y);
            bool alongX = MathF.Abs(o.Out.Y) > 0.5f;
            if (alongX ? z == oz && Math.Abs(x - ox) <= 2 : x == ox && Math.Abs(z - oz) <= 2) return true;
        }
        return false;
    }

    private static (bool, string) Farms(List<WorldGen> worlds)
    {
        var problems = new List<string>();
        int farms = 0, fences = 0, layouts = 0, zaunEnden = 0;
        float zaunFuss = 0;
        var forms = new HashSet<string>();
        foreach (var w in worlds)
            foreach (var s in w.Settlements.Where(s => s.Type == SettlementType.Farm))
            {
                farms++;
                var house = s.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Farmhouse);
                if (house == null || house.YardGate < 0) { problems.Add($"{w.Cfg.Seed}/{s.Name}: kein Bauernhaus mit Hof"); continue; }
                var yard = house.Yard;
                if (yard.Size.X < 30 || yard.Size.Y < 30) problems.Add($"{s.Name}: Hof-Lot zu klein {yard.Size}");
                forms.Add(string.Join(",", s.Buildings.Select(b => b.Kind).OrderBy(k => k)) + "/" + string.Join(",", s.Buildings.Select(b => $"{MathF.Round(b.Center.X - yard.Position.X)}")));
                layouts++;
                for (int i = 0; i < s.Buildings.Count; i++)
                {
                    var a = s.Buildings[i];
                    if (!yard.Grow(0.01f).Encloses(a.Plot)) problems.Add($"{s.Name}: {a.Kind} ragt aus dem Hof-Lot");
                    for (int j = i + 1; j < s.Buildings.Count; j++)
                        if (a.Plot.Grow(0.9f).Intersects(s.Buildings[j].Plot)) problems.Add($"{s.Name}: {a.Kind} und {s.Buildings[j].Kind} zu dicht");
                }
                var p = DesignOf(w, s, s.Buildings.IndexOf(house));
                int fc = p.Cells.Count(kv => kv.Value.Part == PoiBlocks.Part.Gelaender && !(kv.Key.x >= p.X0 - 3 && kv.Key.x <= p.X1 + 3 && kv.Key.z >= p.Z0 - 3 && kv.Key.z <= p.Z1 + 3));
                fences += fc;
                if (house.State != PoiState.Ruine && fc < 60) problems.Add($"{s.Name}: Zaun fehlt ({fc} Felder)");
                // Nachtrag S-Anschluss (Lord 9.12., Bau/Welt P1 hof_e5): Ecken geschlossen, keine offenen Enden, Zaunfuß ≤ 2 cm auf dem Gelände
                if (house.State != PoiState.Ruine)
                {
                    var zc = MusterhausAussen.ZaunCheck(p, (x, z) => w.Height(x, z));
                    zaunEnden += zc.enden; zaunFuss = MathF.Max(zaunFuss, zc.fuss);
                    if (zc.enden > 0) problems.Add($"{s.Name} ({house.State}): {zc.enden} offene Zaunenden");
                    if (house.State == PoiState.Intakt && zc.ecken != 4) problems.Add($"{s.Name}: {zc.ecken} Zaunecken statt 4");
                    if (zc.fuss > 0.02f) problems.Add($"{s.Name}: Zaunfuß {zc.fuss:0.00} m über Gelände");
                }
                // Tor: 4 Zellen frei in der Mitte der Torseite
                var f = new LandBau.Frame((int)yard.Position.X, (int)yard.Position.Y, (int)yard.End.X - 1, (int)yard.End.Y - 1, house.YardGate);
                for (int u = f.Wu / 2 - Hof.GateW / 2; u < f.Wu / 2 + Hof.GateW / 2; u++)
                {
                    var c = f.At(u, 0);
                    if (p.Cells.Any(kv => kv.Key.x == c.x && kv.Key.z == c.z && kv.Value.Part == PoiBlocks.Part.Gelaender)) { problems.Add($"{s.Name}: Hoftor zugesetzt"); break; }
                }
            }
        if (farms == 0) problems.Add("keine Höfe");
        string detail = $"{farms} Höfe, {forms.Count} verschiedene Anordnungen, Ø {(farms > 0 ? fences / farms : 0)} Zaunfelder, offene Zaunenden {zaunEnden}, Zaunfuß max {zaunFuss:0.000} m";
        return (problems.Count == 0, problems.Count == 0 ? detail : string.Join("; ", problems.Take(12)) + $" ({problems.Count} Befunde) · " + detail);
    }
}
