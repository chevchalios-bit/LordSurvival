using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>
/// Tankstelle, Ausstattung (Poi/TankstelleDetails.cs, Lord 12.12.: gut aussehen, detailreich, sinnvoll aufgebaut): in allen Seeds und drei Zuständen
/// über ls-gen-3.1. Prüft: Preisstele (gut erhalten: Mast aus ≥ 6 Stahlsäulen mit Tafel oberhalb 3 m; zerstört/Ruine: kürzer oder liegend),
/// Vordachblende und Leuchten, Poller und Anfahrschutz, Zubehör an den Zapfinseln, Vorbau am Kassenhaus (≥ 2 Arten, nie vor Tür/Tor),
/// alle Teile liegen auf dem Grundstück, nichts schwebt (jedes Teil hat Halt), Aufbau bei gleichem Seed gleich.
/// </summary>
public static partial class TestRunner
{
    private static void PoiTankstelleTest()
    {
        var problems = new List<string>();
        int n = 0, intakt = 0, totemOk = 0, namesMin = 99, namesMax = 0;
        var seenNames = new HashSet<string>();
        foreach (var seed in GewerbeSeeds)
            foreach (var (w, s, b, bi) in GewerbeBuildings(seed, BuildingKind.GasStation))
            {
                n++;
                var rng = (ulong)(s.Id * 1000 + bi) + 0xB10C;
                var p = PoiBlocks.Design(w, b, null, new Rng(Rng.Mix(w.SeedHash, rng)));
                var p2 = PoiBlocks.Design(w, b, null, new Rng(Rng.Mix(w.SeedHash, rng)));
                string id = $"{seed}/{s.Name}#{bi} {b.State}";
                if (p.Props.Count != p2.Props.Count || p.Cells.Count != p2.Cells.Count) problems.Add($"{id}: Aufbau bei gleichem Seed nicht gleich");
                var lot = b.Lot.Grow(1.5f);
                // eigene Teile der Ausstattung (andere Teile wie der Hinterhof gehören zu Gewerbe.Unsterile)
                var eigen = new HashSet<string> { "Preisstele", "Vordachblende", "Poller", "Anfahrschutz", "Feuerlöscher", "Luftstation", "Entlüftung", "Müllcontainer", "Eistruhe", "Eisschild", "Zeitungsständer", "Lüfter", "Lüfterhaube", "Antenne", "Abzieher", "Kanisterstapel", "Kanister", "Koffer" };
                foreach (var (c, sz, name, _) in p.Props)
                {
                    if (eigen.Contains(name) && !lot.HasPoint(new Vector2(c.X, c.Z))) { problems.Add($"{id}: {name} liegt außerhalb des Grundstücks bei {c}"); break; }
                    if (!Gewerbe.Held(p, c, sz, name)) { problems.Add($"{id}: {name} schwebt bei {c}"); break; }
                }
                var names = p.Props.Select(q => q.name).ToHashSet();
                foreach (var q in names) seenNames.Add(q);
                var stele = p.Props.Where(q => q.name == "Preisstele").ToList();
                if (stele.Count == 0) { problems.Add($"{id}: keine Preisstele"); continue; }
                // Mast: Säulenzellen übereinander
                int mast = p.Cells.Where(kv => kv.Value.Part == PoiBlocks.Part.Stuetze && kv.Value.Mat == BMat.Stahl).GroupBy(kv => (kv.Key.x, kv.Key.z)).Select(gp => gp.Count()).DefaultIfEmpty(0).Max();
                float lowest = stele.Min(q => q.c.Y - q.s.Y / 2) - p.Yg;
                if (b.State == PoiState.Intakt)
                {
                    intakt++;
                    if (lowest < 3.0f) problems.Add($"{id}: Preisstele hängt zu tief ({lowest:0.00} m)");
                    if (mast < 6) problems.Add($"{id}: Stelenmast nur {mast} Zellen");
                    if (!names.Contains("Vordachblende")) problems.Add($"{id}: keine Vordachblende");
                    if (p.Props.Count(q => q.name == "Poller") < 2) problems.Add($"{id}: weniger als 2 Poller");
                    if (p.Props.Count(q => q.name == "Anfahrschutz") < 4) problems.Add($"{id}: kaum Anfahrschutz an den Stützen");
                    if (p.Props.Count(q => q.name == "Lampe") < 2) problems.Add($"{id}: keine Leuchten unter dem Vordach");
                    var vorbau = new[] { "Eistruhe", "Bank", "Holzstapel", "Reifenstapel", "Fass", "Kiste", "Zeitungsständer", "Kanister" }.Count(q => names.Contains(q));
                    namesMin = Math.Min(namesMin, vorbau); namesMax = Math.Max(namesMax, vorbau);
                    if (vorbau < 2 && !p.Deko.Any(d => d.set == "m:bank_holz")) problems.Add($"{id}: Vorbau am Kassenhaus fast leer ({vorbau})");
                    if (stele.Max(q => q.c.Y + q.s.Y / 2) > p.Yg + 6.5f) problems.Add($"{id}: Preisstele höher als der Mast");
                    totemOk++;
                    // Ausbau 12.12.: Name, lesbare Preise, Asphalt + 2 Zufahrten, Innenbereich (Kasse, Kunden-WC, Regale, Kühlschränke)
                    if (!Tankstelle.Names.Contains(b.Name) || b.Name != Tankstelle.NameOf(b)) problems.Add($"{id}: kein Name ({b.Name})");
                    if (b.Name != Tankstelle.Names[Tankstelle.FormOf(b) % Tankstelle.Names.Length]) problems.Add($"{id}: Marke passt nicht zur Bauform ({b.Name})");
                    var texte = p.Deko.Where(d => d.set.StartsWith("text:")).Select(d => d.set[(d.set.IndexOf('|') + 1)..]).ToList();
                    var preise = Tankstelle.PricesOf(b).Select(q => Tankstelle.Euro(q.cent)).ToList();
                    if (preise.Distinct().Count() < 3 || preise.Any(q => !texte.Contains(q))) problems.Add($"{id}: Preise nicht lesbar ({string.Join("/", preise)})");
                    if (!texte.Contains(b.Name)) problems.Add($"{id}: Name nicht angeschrieben");
                    int asph = p.Deko.Count(d => d.set.StartsWith("asphalt:") && !d.set.EndsWith(":gehweg"));
                    if (asph < 3 || Tankstelle.Aprons(w, b).Count < 2) problems.Add($"{id}: Asphalt/Zufahrten fehlen ({asph})");
                    if (!p.Deko.Any(d => d.set.EndsWith(":gehweg"))) problems.Add($"{id}: kein Gehweg vor dem Kassenhaus");
                    if (!Tankstelle.Paved(w, b.Lot.GetCenter().X, b.Lot.GetCenter().Y)) problems.Add($"{id}: Gras auf dem Vorplatz");
                    if (!names.Contains("Kasse")) problems.Add($"{id}: keine Kasse");
                    if (Tankstelle.FormOf(b) != 2 && !p.Deko.Any(d => d.set == "m:wc")) problems.Add($"{id}: kein Kunden-WC");
                    if (!p.Deko.Any(d => d.set.StartsWith("m:kuehlschrank") || d.set.StartsWith("fab:regal_drinks"))) problems.Add($"{id}: keine Kühlschränke");
                    if (!p.Deko.Any(d => d.set.StartsWith("fab:"))) problems.Add($"{id}: keine Fab-Teile innen");
                    if (p.Litter.Any(q => q.name == "Teppich")) problems.Add($"{id}: Teppich im Tankstellenshop");
                    if (p.Props.Any(q => q.name == "Getränkeautomat")) problems.Add($"{id}: Automat-Klotz");
                    var yd = Tankstelle.Yard(w, b);
                    if (!Tankstelle.Paved(w, yd.Position.X + 0.3f, yd.Position.Y + 0.3f) || !Tankstelle.Paved(w, yd.End.X - 0.3f, yd.End.Y - 0.3f)) problems.Add($"{id}: Asphalt reicht nicht bis zur Hofkante");
                }
                else if (lowest >= 3.0f && mast < 5) problems.Add($"{id}: Tafel steht ohne Mast ({mast} Zellen)");
                // Teile vor Türen/Toren: 1 m Streifen vor jeder Tür frei (BAUANLEITUNG §12)
                foreach (var o in b.Openings.Where(o => o.Door))
                {
                    var at = o.Pos + o.Out * 0.9f;
                    foreach (var (c, sz, name, _) in p.Props)
                    {
                        if (!eigen.Contains(name) || name is "Vordachblende" or "Lüfter" or "Lüfterhaube" or "Antenne") continue;
                        if (c.Y - sz.Y / 2 > p.Yg + 2.2f) continue;
                        if (MathF.Abs(c.X - at.X) < sz.X / 2 + 0.3f && MathF.Abs(c.Z - at.Y) < sz.Z / 2 + 0.3f && b.Footprint.Grow(1.8f).HasPoint(new Vector2(c.X, c.Z)) && !b.Footprint.HasPoint(new Vector2(c.X, c.Z)))
                        { problems.Add($"{id}: {name} steht vor einer Tür bei {c}"); break; }
                    }
                }
            }
        Check("Tankstelle: Ausstattung (Preisstele, Vordachblende, Poller, Vorbau), 3 Zustände, nichts schwebt",
            problems.Count == 0 && intakt > 0,
            problems.Count == 0 ? $"{n} Tankstellen in {GewerbeSeeds.Length} Seeds, {intakt} gut erhalten mit Stele, Vorbau-Arten {namesMin}–{namesMax}, Teile: {string.Join(", ", seenNames.OrderBy(x => x).Take(60))}"
                                : string.Join(" | ", problems.Take(8)));
    }
}
