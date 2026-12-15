using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>
/// Gewerbebauten aus Blöcken (POI-Bauer 2, POI-Plan P3, Master v18 01d/04d, MASSSTAB 3.2): Laden (Dorfladen, Bäckerei, Apotheke),
/// Werkstatt, Raststätte, Supermarkt über mehrere Seeds und alle drei Zustände mit ls-gen-3.1.
/// Prüft: gültige Statik (gut erhalten 0 Zellen verloren), Boden geschlossen, Außenhülle geschlossen bis auf Öffnungen, Öffnungen aus
/// ganzen Blöcken und frei, Stufe vor hohem Sockel, nur herstellbare Katalogblöcke, Träger vorhanden, Fluchtspuren und Einbauten,
/// gegliederter Baukörper (kein Quader), je Art drei Varianten, Aufbau bei gleichem Seed gleich.
/// </summary>
public static partial class TestRunner
{
    internal static readonly string[] GewerbeSeeds = { "LORD-16", "E5", "F6", "G7", "H8", "K9" };

    /// <summary>Gebäude einer Art aus einer 3.1-Welt; Supermärkte, solange der Welt-Designer sie noch nicht verteilt, als Ersatz auf dem
    /// Grundstück eines Ladens in einer Kleinstadt (nur Test und Vorschau).</summary>
    internal static IEnumerable<(WorldGen w, Settlement s, Building b, int bi)> GewerbeBuildings(string seed, BuildingKind kind)
    {
        var w = new WorldGen(new WorldConfig { Seed = seed, Generator = "ls-gen-3.1" });
        Gewerbe.StandIns(w, kind);
        foreach (var s in w.Settlements)
            for (int bi = 0; bi < s.Buildings.Count; bi++)
                if (s.Buildings[bi].Kind == kind)
                {
                    var b = s.Buildings[bi];
                    if (kind is not (BuildingKind.RestStop or BuildingKind.Supermarket or BuildingKind.GasStation)) { yield return (w, s, b, bi); continue; }
                    // Ersatzplätze sind wenige: jedes Gebäude in allen drei Zuständen prüfen
                    var st0 = b.State;
                    foreach (var st in Enum.GetValues<PoiState>()) { b.State = st; b.Ruined = st == PoiState.Ruine; yield return (w, s, b, bi); }
                    b.State = st0; b.Ruined = st0 == PoiState.Ruine;
                }
    }

    private static void PoiGewerbeTest()
    {
        var problems = new List<string>();
        var kinds = new[] { BuildingKind.Shop, BuildingKind.Workshop, BuildingKind.RestStop, BuildingKind.Supermarket, BuildingKind.GasStation };
        var seen = new Dictionary<(string art, PoiState st), int>();
        var forms = new Dictionary<string, HashSet<string>>();
        int n = 0, cellsMax = 0, flight = 0, intakt = 0;
        foreach (var seed in GewerbeSeeds)
            foreach (var kind in kinds)
                foreach (var (w, s, b, bi) in GewerbeBuildings(seed, kind))
                {
                    if (!PoiBlocks.Own(w, b.Kind)) { problems.Add($"{seed}: {kind} nicht angemeldet"); break; }
                    n++;
                    var bunker = w.Bunkers.FirstOrDefault(x => x.Settlement == w.Settlements.IndexOf(s) && x.Building == bi && x.Entrance != BunkerEntrance.Well);
                    var p = PoiBlocks.Design(w, b, bunker, new Rng(Rng.Mix(w.SeedHash, (ulong)(s.Id * 1000 + bi) + 0xB10C)));
                    string art = kind == BuildingKind.Shop ? Laden.ArtOf(b).ToString() : kind.ToString();
                    var gates = kind switch { BuildingKind.Workshop => Werkstatt.GateCells(b), BuildingKind.Supermarket => Supermarkt.GateCells(b), BuildingKind.GasStation => Tankstelle.GateCells(b), _ => new HashSet<(int x, int z)>() };
                    string id = $"{seed}/{s.Name}/{art}#{bi} {b.State}";
                    seen[(art, b.State)] = seen.GetValueOrDefault((art, b.State)) + 1;
                    cellsMax = Math.Max(cellsMax, p.Cells.Count);
                    // Bauform (Variante): Dachform und Gliederung
                    bool gable = p.Cells.Values.Any(c => c.Shape == BShape.Dachfirst || c.Shape == BShape.Schraege);
                    bool vordach = p.Cells.Values.Any(c => c.Part == PoiBlocks.Part.Vordach);
                    bool stuetzen = p.Cells.Values.Any(c => c.Part == PoiBlocks.Part.Stuetze);
                    int parapet = p.Cells.Keys.Where(k => k.y > p.Yg + PoiBlocks.StoreyCells).Select(k => k.y).DefaultIfEmpty(0).Max();
                    string form = gable ? "Satteldach" : stuetzen ? "Vordach auf Stützen" : vordach ? "Markise + Schaufassade" : "Flachdach";
                    if (!forms.ContainsKey(art)) forms[art] = new HashSet<string>();
                    if (b.State == PoiState.Intakt) forms[art].Add(form + $" {(int)b.Size.X}×{(int)b.Size.Y}");
                    if (b.State == PoiState.Intakt && !gable && !vordach) problems.Add($"{id}: ungegliederter Quader (kein Satteldach, kein Vordach)");

                    if (b.State == PoiState.Intakt && (p.Dropped > 0 || p.Removed > 0)) problems.Add($"{id}: gut erhalten, aber {p.Dropped} ohne Halt ({string.Join(" ", p.DroppedCells.Take(4).Select(d => $"{d.part}{d.c}"))}), {p.Removed} entfernt");
                    if (b.State != PoiState.Intakt && p.Removed == 0) problems.Add($"{id}: Zustand ohne Wirkung");
                    for (int x = p.X0 + 1; x < p.X1; x++)
                        for (int z = p.Z0 + 1; z < p.Z1; z++)
                            if (!p.Cells.ContainsKey((x, p.Yg - 1, z)) && !(p.HasShaft && p.ShaftCells.HasPoint(new Vector2(x + 0.5f, z + 0.5f)))) { problems.Add($"{id}: Loch im Boden bei {x},{z}"); x = p.X1; break; }
                    int doors = 0, windows = 0;
                    foreach (var o in b.Openings)
                    {
                        var c = ((int)MathF.Floor(o.Pos.X), p.Yg + 1, (int)MathF.Floor(o.Pos.Y));
                        if (o.Door) doors++; else windows++;
                        if (p.Cells.TryGetValue(c, out var oc0) && !(!o.Door && oc0.Part == PoiBlocks.Part.Fenster)) problems.Add($"{id}: {(o.Door ? "Tür" : "Fenster")} zugesetzt");
                        if (o.Door && p.Cells.ContainsKey((c.Item1, p.Yg, c.Item3))) problems.Add($"{id}: Türschwelle zugesetzt");
                        if (!b.Interior.HasPoint(o.Inside)) problems.Add($"{id}: Öffnung führt nicht hinein");
                        // Laufweg hinter der Tür frei (kein Einbau)
                        var ins = ((int)MathF.Floor(o.Inside.X), p.Yg, (int)MathF.Floor(o.Inside.Y));
                        if (o.Door && p.Cells.TryGetValue(ins, out var ic) && ic.Part == PoiBlocks.Part.Insel) problems.Add($"{id}: Einbau hinter der Tür");
                        if (o.Door)
                        {
                            var oc = ((int)MathF.Floor(o.Pos.X + o.Out.X), (int)MathF.Floor(o.Pos.Y + o.Out.Y));
                            float gh = MathF.Min(MathF.Min(w.Height(oc.Item1, oc.Item2), w.Height(oc.Item1 + 1, oc.Item2)), MathF.Min(w.Height(oc.Item1, oc.Item2 + 1), w.Height(oc.Item1 + 1, oc.Item2 + 1)));
                            if (b.State == PoiState.Intakt && p.Yg - gh > 0.35f && !p.Cells.ContainsKey((oc.Item1, p.Yg - 1, oc.Item2))) problems.Add($"{id}: Sockel {p.Yg - gh:0.00} m vor der Tür ohne Stufe");
                        }
                    }
                    if (doors < 2) problems.Add($"{id}: {doors} Türen (Ladentür + Hintertür erwartet)");
                    if (b.State == PoiState.Intakt)
                    {
                        intakt++;
                        // Außenhülle geschlossen bis auf Öffnungen (alle Geschosszellen der Außenwand)
                        int top = p.Cells.Where(kv => kv.Value.Part is PoiBlocks.Part.Wand or PoiBlocks.Part.Ecke).Select(kv => kv.Key.y).DefaultIfEmpty(p.Yg).Max();
                        int gaps = 0;
                        for (int y = p.Yg; y <= top; y++)
                            for (int x = p.X0; x <= p.X1; x++)
                                for (int z = p.Z0; z <= p.Z1; z++)
                                {
                                    if (x != p.X0 && x != p.X1 && z != p.Z0 && z != p.Z1) continue;
                                    if (p.Cells.ContainsKey((x, y, z))) continue;
                                    if (y < p.Yg + 2 && b.Openings.Any(o => o.Door && MathF.Floor(o.Pos.X) == x && MathF.Floor(o.Pos.Y) == z)) continue;
                                    if (y < p.Yg + 3 && gates.Contains((x, z))) continue;   // Tor 3 m hoch, Sturz darüber
                                    gaps++;
                                }
                        if (gaps > 0) problems.Add($"{id}: {gaps} Lücken in der Außenwand");
                        // Decke/Dach geschlossen über jeder Innenzelle
                        for (int x = p.X0 + 1; x < p.X1; x++)
                            for (int z = p.Z0 + 1; z < p.Z1; z++)
                                if (!p.Cells.Keys.Any(k => k.x == x && k.z == z && k.y >= p.Yg + PoiBlocks.StoreyCells && p.Cells[k].Part is PoiBlocks.Part.Decke or PoiBlocks.Part.Dach)) { problems.Add($"{id}: Decke offen bei {x},{z} [rel {x - p.X0},{z - p.Z0} von {p.X1 - p.X0}×{p.Z1 - p.Z0}, Tür {b.DoorSide}, Säule: {string.Join("", Enumerable.Range(p.Yg, 8).Select(yy => p.Cells.TryGetValue((x, yy, z), out var cc) ? cc.Part.ToString()[0] : (char)46))} N:{string.Join("/", new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }.Select(dd => string.Join("", Enumerable.Range(p.Yg, 8).Select(yy => p.Cells.TryGetValue((x + dd.Item1, yy, z + dd.Item2), out var cc) ? cc.Part.ToString()[0] : (char)46))))}]"); x = p.X1; break; }
                        // Öffnungen nur aus ganzen Blöcken (MASSSTAB 3.2): kein Teilblock-Sturz, Fenster mit Rahmen
                        if (p.Cells.Values.Any(c => c.Shape == PoiBlocks.Lintel)) problems.Add($"{id}: Teilblock-Sturz");
                        if (windows > 0 && !p.Cells.Values.Any(c => c.Part == PoiBlocks.Part.Fenster)) problems.Add($"{id}: Fenster ohne Rahmen");
                        // fluchtartig verlassen und eingerichtet
                        int mess = p.Props.Count(q => q.name is "Kleidung" or "Papier" or "Tasche" or "Koffer" or "Korb" or "Ware");
                        int fixtures = p.Cells.Values.Count(c => c.Part == PoiBlocks.Part.Insel) + 2 * p.Deko.Count(d => d.set.StartsWith("fab:regal_"));   // Fab-Regale (Tankstelle v6) zählen wie zwei Regalzellen
                        if (mess >= 3) flight++; else problems.Add($"{id}: kaum Spuren der Flucht ({mess})");
                        if (fixtures < 6) problems.Add($"{id}: kaum Einbauten ({fixtures})");
                        if (p.ExtraCrates.Count == 0) problems.Add($"{id}: keine Kiste");
                        if (!p.Props.Any(q => q.name == "Schild")) problems.Add($"{id}: kein Schild");
                    }
                    foreach (var cell in p.Cells.Values.Concat(p.Extra.Select(e => e.cell)))
                        if (!Craft.All.Any(rc => rc.Id == BaseBuilder.ItemOf(cell.Shape, cell.Mat))) { problems.Add($"{id}: {Blocks.All[(int)cell.Shape].Key}/{cell.Mat} ohne Rezept"); break; }
                    // keine Grundplatte: Betonfläche mit freier Kante höchstens 0,55 m über dem Gelände (POI-Designer f366f48)
                    var slabs = PoiBlocks.FreeSlabEdges(w, p);
                    if (slabs.Count > 0) problems.Add($"{id}: Grundplatte {slabs.Count}× ({string.Join(" ", slabs.Take(2))})");
                    // Schläfer (R28): mindestens einer, Art gesetzt, auf freiem Boden innen
                    if (p.Sleepers.Count == 0 || b.ZombieArt.Length == 0) problems.Add($"{id}: keine Schläfer/Zombie-Art");
                    foreach (var (sp, _) in p.Sleepers)
                        if (!b.Interior.HasPoint(new Vector2(sp.X, sp.Z)) || p.Cells.ContainsKey(((int)MathF.Floor(sp.X), p.Yg, (int)MathF.Floor(sp.Z)))) { problems.Add($"{id}: Schläfer nicht auf freiem Boden bei {sp}"); break; }
                    // Liste S (GEGEN_STERIL): S1 Umfeldring 0–5 m, S6 Fenster, S8 Bewuchs-Anker, S10 umgekippt + Putzschaden
                    {
                        var ring = b.Footprint.Grow(5f);
                        int s1 = p.Props.Concat(p.Litter).Count(t => ring.HasPoint(new Vector2(t.c.X, t.c.Z)) && !b.Footprint.HasPoint(new Vector2(t.c.X, t.c.Z)) && t.s.X * t.s.Z > 0.08f);
                        int s1min = b.State switch { PoiState.Intakt => 8, PoiState.Zerstoert => 12, _ => 15 };
                        if (s1 < s1min) problems.Add($"{id}: S1 Umfeld nur {s1} Teile (Soll {s1min})");
                        if (b.State == PoiState.Intakt && !p.Props.Any(t => t.name == "Brett vernagelt")) problems.Add($"{id}: S6 kein vernageltes Fenster");
                        if (!p.Deko.Any(d => d.set == "busch_sockel")) problems.Add($"{id}: S8 kein Busch am Sockel");
                        if (b.State != PoiState.Ruine && !p.Props.Any(t => t.name == "Regal umgekippt")) problems.Add($"{id}: S10 kein umgekipptes Regal");
                        if (!p.Litter.Any(t => t.name == "Putzschaden")) problems.Add($"{id}: S10 kein Putzschaden");
                        if (!p.Props.Concat(p.Litter).Any(t => t.name.StartsWith("Lampe")) && !p.Deko.Any(d => d.set == "m:haengeleuchte")) problems.Add($"{id}: S17 keine Lampe");
                        if (!p.Litter.Any(t => t.name is "Teppich" or "Fliesen" or "Fußmatte")) problems.Add($"{id}: S16 kein Bodenbelag");
                    }
                    // nichts schwebt: jeder Gegenstand über 0,3 m hat einen Block unter oder neben sich (Regal, Tresen, Wand, Säule …)
                    foreach (var (pc, psz, pname, _) in p.Props)
                        if (!Gewerbe.Held(p, pc, psz, pname)) { problems.Add($"{id}: {pname} schwebt bei {pc.X:0.0},{pc.Y - psz.Y / 2:0.0},{pc.Z:0.0}"); break; }
                    // Möbelmodelle (Musterhaus-Muster): stehen auf Boden, Hängeleuchten unter Decke, Haustechnik an einer Wandzelle (nichts schwebt, §7)
                    foreach (var (dp, dd, set) in p.Deko.Where(d => d.set.StartsWith("m:")))
                    {
                        string f = set[2..].Split(':')[0];
                        var cell = ((int)MathF.Floor(dp.X), (int)MathF.Floor(dp.Z));
                        if (f is "klima_wand" or "klima_wand_rost" or "zaehlerkasten" or "sat_schuessel" or "spiegel_blind")   // Spiegel hängt an der Wand (Tankstelle v8 Kunden-WC)
                        {
                            var wc = ((int)MathF.Floor(dp.X - dd.X * 0.5f), (int)MathF.Floor(dp.Y + 0.05f), (int)MathF.Floor(dp.Z - dd.Y * 0.5f));
                            if (!p.Cells.ContainsKey(wc)) { problems.Add($"{id}: {f} ohne Wand bei {dp.X:0.0},{dp.Y:0.0},{dp.Z:0.0}"); break; }
                        }
                        else if (f == "haengeleuchte") { if (!p.Cells.ContainsKey((cell.Item1, (int)MathF.Round(dp.Y), cell.Item2))) { problems.Add($"{id}: Hängeleuchte ohne Decke"); break; } }
                        else if (dp.Y > p.Yg + 0.3f) { problems.Add($"{id}: {f} schwebt ({dp.Y - p.Yg:0.00} m)"); break; }
                    }
                    if (b.State == PoiState.Intakt && !p.Deko.Any(d => d.set.StartsWith("m:klima"))) problems.Add($"{id}: §7 kein Klimagerät");
                    foreach (var c in p.Cells.Keys)
                        if (!p.Ground.Contains(c) && PoiBlocks.SupportsOf(p, c).Count == 0) { problems.Add($"{id}: Zelle {c} ohne Träger"); break; }
                    if (problems.Count > 16) break;
                }
        foreach (var a in Enum.GetNames<Laden.Art>().Append("Workshop").Append("RestStop").Append("Supermarket").Append("GasStation"))
        {
            foreach (var st in Enum.GetValues<PoiState>()) if (!seen.ContainsKey((a, st))) problems.Add($"{a} {st} kommt in {GewerbeSeeds.Length} Seeds nicht vor");
            if (!forms.TryGetValue(a, out var f) || f.Count < 3) problems.Add($"{a}: nur {(f?.Count ?? 0)} Varianten gut erhalten ({string.Join(", ", f ?? new HashSet<string>())})");
        }
        // gleicher Seed → gleicher Aufbau (Speichern/Laden je Ort und Teilnummer)
        {
            var wa = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.1" }); var wb = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.1" });
            int si = wa.Settlements.FindIndex(s => s.Buildings.Any(b => b.Kind == BuildingKind.Shop));
            if (si >= 0)
            {
                var sa = BuildingFactory.Build(wa, wa.Settlements[si], 0, new List<BuildingFactory.ContainerInfo>(), new InteractWorld());
                var sb = BuildingFactory.Build(wb, wb.Settlements[si], 0, new List<BuildingFactory.ContainerInfo>(), new InteractWorld());
                bool same = sa.Pieces.Count == sb.Pieces.Count && sa.Pieces.Zip(sb.Pieces).All(t => t.First.C == t.Second.C && t.First.ShapeId == t.Second.ShapeId && t.First.Block == t.Second.Block && t.First.Supports.SequenceEqual(t.Second.Supports));
                if (!same) problems.Add($"Ortsaufbau mit Läden nicht gleich bei gleichem Seed ({sa.Pieces.Count}/{sb.Pieces.Count})");
                sa.Root.Free(); sb.Root.Free();
            }
        }
        string detail = $"{n} Gebäude, gut erhalten {intakt} (Fluchtspuren {flight}), max. {cellsMax} Zellen; Varianten: " + string.Join("; ", forms.Select(kv => $"{kv.Key}: {kv.Value.Count}"));
        Check("Gewerbe aus Blöcken (Laden: Dorfladen, Bäckerei, Apotheke; Werkstatt; Raststätte; Supermarkt; 3 Zustände, ≥ 3 Varianten)", problems.Count == 0, problems.Count == 0 ? detail : string.Join("; ", problems.Take(16)) + " · " + detail);
    }
}
