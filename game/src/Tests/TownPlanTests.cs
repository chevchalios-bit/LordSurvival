using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Stadtbild ab ls-gen-3.1 (Stadtplaner): Messwerte über 20 Seeds, auf Wunsch Ortspläne als JPG (LS_ORTSPLAN=Ordner).</summary>
public static partial class TestRunner
{
    public static readonly string[] TownSeeds = { "LORD-16", "A1", "B2", "C3", "D4", "E5", "F6", "G7", "H8", "K9", "M10", "N11", "P12", "Q13", "R14", "S15", "T16", "U17", "V18", "W19" };

    private static void TownPlanTest()
    {
        var problems = new List<string>();
        string planDir = System.Environment.GetEnvironmentVariable("LS_ORTSPLAN");
        int towns = 0, markets = 0, villages = 0, dorfplatz = 0, homes = 0, garages = 0, frontOk = 0, frontAll = 0, gas = 0, gasOk = 0, church = 0, churchOk = 0;
        int lotOverlap = 0, lotRoad = 0, outside = 0, fenceInHouse = 0, fenceOnRoad = 0, doorBlocked = 0, fences = 0, supermarkets = 0, parking = 0;
        var report = new System.Text.StringBuilder();
        int rounds = 0, citiesRound = 0, cities = 0, townsRound = 0, townsN = 0, parks = 0, townsPark = 0, curved = 0, lanes = 0, steep = 0, segs = 0;
        double axisLen = 0, allLen = 0;
        var civicOk = new Dictionary<BuildingKind, int>(); var civicMiss = new List<string>(); int civicBad = 0; int trees = 0, treeBad = 0, wrecks = 0, wreckBad = 0; double townStreetM = 0; var genMs = new List<double>(); int sDoors = 0, sDoorBad = 0, sGar = 0, sGarBad = 0, sPark = 0, sParkBad = 0; string sEx = ""; int townHouses = 0, townHouseN = 0, poles = 0, poleBad = 0, wires = 0, wireBad = 0, wireLow = 0, poleTowns = 0, poleTownsOk = 0; float ringCv = 0; int ringN = 0, treeInHouse = 0;
        var seedsRun = System.Environment.GetEnvironmentVariable("LS_TOWNSEEDS") is { Length: > 0 } ss ? ss.Split(',') : TownSeeds;   // Fehlersuche: nur diese Seeds
        foreach (var seed in seedsRun)
        {
            var genSw = System.Diagnostics.Stopwatch.StartNew();
            var w = new WorldGen(new WorldConfig { Seed = seed });
            genMs.Add(genSw.Elapsed.TotalMilliseconds);
            if (Array.IndexOf(TownSeeds, seed) < 8)
            {
                var sf = StreetFacing(w);
                sDoors += sf.doors; sDoorBad += sf.doorBad; sGar += sf.gar; sGarBad += sf.garBad; sPark += sf.park; sParkBad += sf.parkBad;
                if (sf.ex.Length > 0 && sEx.Length < 3000) sEx += $"{seed}: {sf.ex} [{string.Join(" / ", w.Log.ToString().Split('\n').Where(l => l.StartsWith("S-Straße:")))}] ";
            }
            // Strommasten (Lord Z01/Z19): nicht in Gebäuden/auf Fahrbahn, Leitungen nicht durch Häuser
            var allB = w.Settlements.SelectMany(t => t.Buildings).ToList();
            foreach (var pm in w.RoadProps.Where(x => x.Kind == PropKind.Strommast))
            {
                poles++;
                if (allB.Any(b => b.Plot.HasPoint(pm.Pos)) || w.RoadMask(pm.Pos.X, pm.Pos.Y) > 0.3f) poleBad++;
            }
            foreach (var (a, b, sag) in w.PowerWires)
            {
                wires++;
                for (float u = 0.15f; u <= 0.85f; u += 0.1f)
                {
                    var q = a.Lerp(b, u) - Vector3.Up * (4f * sag * u * (1f - u));
                    if (allB.Any(bb => bb.Footprint.Grow(-0.3f).HasPoint(new Vector2(q.X, q.Z)) && q.Y < bb.BaseY + bb.Height + 1.5f)) { wireBad++; break; }
                    if (u <= 0.85f && q.Y - w.Height(q.X, q.Z) < (w.RoadMask(q.X, q.Z) > 0.3f ? 5.0f : 3.5f)) { wireLow++; break; }
                }
            }
            foreach (var ts in w.Settlements.Where(x => x.Type is SettlementType.Village or SettlementType.Town or SettlementType.City))
            { poleTowns++; if (w.RoadProps.Any(x => x.Kind == PropKind.Strommast && x.Pos.DistanceTo(ts.Pos) < ts.Radius)) poleTownsOk++; }
            foreach (var ts in w.Settlements.Where(x => x.Type == SettlementType.Town)) { townHouses += ts.Buildings.Count(b => b.Kind == BuildingKind.House); townHouseN++; }
            if (!w.TownPlan31) { problems.Add($"{seed}: kein ls-gen-3.1"); continue; }
            fences += w.FenceCells.Count;
            trees += w.TownTrees.Count;
            foreach (var wp in w.RoadProps.Where(x => x.Kind == PropKind.Wrack && x.Text != ""))
            {
                wrecks++;
                if (w.Settlements.Any(st => st.Buildings.Any(b => b.Plot.HasPoint(wp.Pos)))) wreckBad++;
            }
            foreach (var rd in w.Roads.Where(x => x.Class == RoadClass.Ortsstrasse && !x.Name.StartsWith("Kreisverkehr")))
                for (int k = 0; k < rd.Points.Count - 1; k++) townStreetM += rd.Points[k].DistanceTo(rd.Points[k + 1]);
            foreach (var t in w.TownTrees)
                if (w.Settlements.SelectMany(x => x.Buildings).Any(b => b.Plot.Grow(0.8f).HasPoint(t.P)) || w.DistanceToRoad(t.P, out var trd) < trd.Width * 0.5f + 1f) treeBad++;
            // Natürliches Ortsbild (Lord 7.12.): Ortsstraßen geschwungen, nicht nur Achsen, folgen dem Gelände
            foreach (var rd in w.Roads.Where(x => x.Class == RoadClass.Ortsstrasse && !x.Name.StartsWith("Kreisverkehr") && x.Points.Count > 2))
            {
                lanes++;
                var a = rd.Points[0]; var b = rd.Points[^1];
                float dev = rd.Points.Max(q => SegDist(q, a, b));
                if (dev > 3f) curved++;
                for (int k = 0; k < rd.Points.Count - 1; k++)
                {
                    var d = rd.Points[k + 1] - rd.Points[k]; float l = d.Length(); if (l < 0.01f) continue;
                    allLen += l;
                    if (MathF.Min(MathF.Abs(d.X), MathF.Abs(d.Y)) / l < 0.05f) axisLen += l;
                    segs++; if (MathF.Abs(rd.Heights[k + 1] - rd.Heights[k]) / l > 0.12f) steep++;
                }
            }
            foreach (var s in w.Settlements)
            {
                var ps = w.Parcels.Where(p => p.Town == s).ToList();
                for (int i = 0; i < ps.Count; i++)
                {
                    for (int j = i + 1; j < ps.Count; j++) if (ps[i].Rect.Grow(-0.3f).Intersects(ps[j].Rect)) { lotOverlap++; if (lotOverlap <= 6) problems.Add($"Ü {seed} {s.Type} {ps[i].Use}/{ps[j].Use} {ps[i].Rect}×{ps[j].Rect}"); }
                    if (ps[i].Use != LotUse.Tankstelle && w.LotOnRoad(ps[i].Rect, -0.2f)) { lotRoad++; if (lotRoad <= 4) problems.Add($"F {seed} {s.Type} {ps[i].Use} {ps[i].Rect}"); }
                    foreach (var b in ps[i].Extra.Append(ps[i].Building))
                        if (!ps[i].Rect.Grow(0.05f).Encloses(b.Plot)) outside++;
                    if (ps[i].Use == LotUse.Wohnen)
                    {
                        var b = ps[i].Building;
                        homes++; if (b.GarageSide >= 0) garages++;
                        // Front des Grundstücks an der Straße
                        var o = b.DoorSide switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
                        var r = ps[i].Rect;
                        var fm = r.GetCenter() + o * ((b.DoorSide is 0 or 2 ? r.Size.Y : r.Size.X) / 2);
                        float d = w.DistanceToRoad(fm, out var rd);
                        frontAll++;
                        if (rd != null && d < rd.Width / 2 + 11.5f) frontOk++;   // Gehweg 2 m, an schrägen Straßen bis 8 m zurückgesetzt
                    }
                }
                if (s.Type is SettlementType.Town or SettlementType.City)
                {
                    towns++;
                    bool rb = w.Roundabouts.Any(x => x.Town == s);
                    if (rb) rounds++;
                    if (s.Type == SettlementType.City) { cities++; if (rb) citiesRound++; } else { townsN++; if (rb) townsRound++; }
                    int pk = w.Greens.Count(g => g.Town == s && g.Kind == GreenKind.Park);
                    parks += pk; if (pk > 0) townsPark++;
                    var mp = w.Squares.FirstOrDefault(q => q.Town == s && q.Kind == SquareKind.Marktplatz);
                    if (mp != null) markets++; else problems.Add($"{seed}: {s.Name} ohne Marktplatz");
                    int sm = s.Buildings.Count(b => b.Kind == BuildingKind.Supermarket);
                    if (sm >= 1 && sm <= (s.Type == SettlementType.City ? 2 : 1)) supermarkets++;
                    else if (civicMiss.Count < 8) civicMiss.Add($"{seed}: {s.Name} Supermärkte {sm}");
                    foreach (var k in new[] { BuildingKind.FireStation, BuildingKind.Police, BuildingKind.School })
                        if (s.Buildings.Any(b => b.Kind == k)) civicOk[k] = civicOk.GetValueOrDefault(k) + 1;
                    if (s.Type == SettlementType.City && s.Buildings.Any(b => b.Kind == BuildingKind.Hospital)) civicOk[BuildingKind.Hospital] = civicOk.GetValueOrDefault(BuildingKind.Hospital) + 1;
                    // Maße nach Welt 8.12. und Zufahrtsseite für die Bau-Threads
                    foreach (var b in s.Buildings.Where(b => WorldGen.Civics.ContainsKey(b.Kind) && b.Kind != BuildingKind.FireStation || b.Kind == BuildingKind.FireStation && b.Lot.Size != Vector2.Zero))
                    {
                        var c = WorldGen.Civics[b.Kind];
                        bool alongX = b.DoorSide is 0 or 2;
                        float bw = alongX ? b.Size.X : b.Size.Y, bd = alongX ? b.Size.Y : b.Size.X;
                        if (bw < c.WMin - 0.6f || bw > c.WMax + 0.6f || bd < c.DMin - 0.6f || bd > c.DMax + 0.6f || b.LotAccess < 0 || !b.Lot.Grow(0.05f).Encloses(b.Footprint))
                        { civicBad++; if (civicMiss.Count < 8) civicMiss.Add($"{seed}: {b.Kind} {bw:0}×{bd:0}"); }
                    }
                    parking += w.Squares.Count(q => q.Town == s && q.Kind == SquareKind.Parkplatz);
                    var ch = s.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Church);
                    if (ch != null && mp != null) { church++; if (Dist(ch.Footprint, mp.Rect) < 45f) churchOk++; }
                }
                if (s.Type == SettlementType.Village) { villages++; if (w.Squares.Any(q => q.Town == s && q.Kind == SquareKind.Dorfplatz)) dorfplatz++; }
                foreach (var g in s.Buildings.Where(b => b.Kind == BuildingKind.GasStation && s.Type == SettlementType.Town))
                {
                    gas++;
                    float best = float.MaxValue;
                    foreach (var rd in w.Roads.Where(x => x.Class is RoadClass.Bundesstrasse or RoadClass.Landstrasse or RoadClass.Kreisstrasse or RoadClass.Umgehung))
                        for (int k = 0; k < rd.Points.Count - 1; k++) best = MathF.Min(best, SegDist(g.Lot.Size != Vector2.Zero ? g.Lot.GetCenter() : g.Center, rd.Points[k], rd.Points[k + 1]) - rd.Width / 2);
                    if (best < 16f) gasOk++;
                }
            }
            var fcs = new HashSet<(int, int)>(w.FenceCells.Select(f => (f.X, f.Z)));
            foreach (var f in w.FenceCells)
            {
                var c = new Vector2(f.X + 0.5f, f.Z + 0.5f);
                if (w.Settlements.Any(s => s.Buildings.Any(b => b.Plot.HasPoint(c)))) fenceInHouse++;
                if (w.LotOnRoad(new Rect2(c - new Vector2(0.45f, 0.45f), new Vector2(0.9f, 0.9f)), 0f)) fenceOnRoad++;
            }
            foreach (var p in w.Parcels.Where(p => p.Use == LotUse.Wohnen && p.Front != null))
            {
                var b = p.Building; var door = b.Openings.FirstOrDefault(o => o.Door);
                if (!door.Door) continue;
                // Weg von der Tür gerade hinaus bis zur Grundstücksgrenze: keine Zaunzelle
                for (float t = 0.5f; t < 20f; t += 0.5f)
                {
                    var q = door.Pos + door.Out * t;
                    if (!p.Rect.Grow(0.6f).HasPoint(q)) break;
                    if (fcs.Contains(((int)MathF.Floor(q.X), (int)MathF.Floor(q.Y)))) { doorBlocked++; break; }
                }
            }
            // Bau/Welt R51 P1: Waldrand um den Ort kein Kreis – Streuung des Rodungsrands über 36 Richtungen
            foreach (var s in w.Settlements.Where(x => x.Type is SettlementType.Village or SettlementType.Hamlet).Take(4))
            {
                var radii = new List<float>();
                for (int a = 0; a < 36; a++)
                {
                    var dir = new Vector2(MathF.Cos(a * MathF.Tau / 36), MathF.Sin(a * MathF.Tau / 36));
                    float last = 0;
                    for (float d = s.Radius * 0.5f; d < s.Radius + 50f; d += 2f) if (w.TreeCleared(s.Pos.X + dir.X * d, s.Pos.Y + dir.Y * d)) last = d;
                    radii.Add(last);
                }
                float mean = radii.Average(), sd = MathF.Sqrt(radii.Average(v => (v - mean) * (v - mean)));
                ringCv += sd / mean; ringN++;
                foreach (var b in s.Buildings)
                {
                    // Mitte und Ecken von Grundfläche und Grundstück (Tankstelle: Vordach) müssen baumfrei sein
                    var rs = b.Lot.Size.X > 0 ? new[] { b.Plot, b.Lot } : new[] { b.Plot };
                    bool bad = !w.TreeCleared(b.Center.X, b.Center.Y);
                    foreach (var r in rs) foreach (var c in new[] { r.Position, r.End, new Vector2(r.Position.X, r.End.Y), new Vector2(r.End.X, r.Position.Y) }) bad |= !w.TreeCleared(c.X, c.Y);
                    if (bad) treeInHouse++;
                }
            }
            if (planDir != null && Array.IndexOf(TownSeeds, seed) < 6)
            {
                Directory.CreateDirectory(planDir);
                foreach (var s in w.Settlements.Where(x => x.Type is SettlementType.Town or SettlementType.City).Concat(w.Settlements.Where(x => x.Type == SettlementType.Village).Take(2))
                             .Concat(w.Settlements.Where(x => x.Type == SettlementType.Hamlet).Take(2)).Concat(w.Settlements.Where(x => x.Type is SettlementType.Hut or SettlementType.ForestHouse or SettlementType.Farm).Take(3)))
                    TownPlanImage(w, s, Path.Combine(planDir, $"ortsplan_{seed}_{s.Type}_{Safe(s.Name)}.jpg"));
            }
            report.AppendLine($"{seed}: {w.Parcels.Count} Grundstücke, {w.FenceCells.Count} Zaunzellen, Plätze " + string.Join(", ", w.Squares.GroupBy(q => q.Kind).Select(g => $"{g.Key} {g.Count()}")));
        }
        float garShare = homes > 0 ? garages / (float)homes : 0, frontShare = frontAll > 0 ? frontOk / (float)frontAll : 0;
        float curvedShare = lanes > 0 ? curved / (float)lanes : 0, axisShare = allLen > 0 ? (float)(axisLen / allLen) : 1;
        if (curvedShare < 0.5f) problems.Add($"nur {curvedShare:P0} der Ortsstraßen geschwungen (Soll ≥ 50 %)");
        if (axisShare > 0.35f) problems.Add($"{axisShare:P0} der Straßenlänge achsgerade (Soll ≤ 35 %, kein Schachbrett)");
        if (segs > 0 && steep > segs * 0.02f) problems.Add($"{steep}/{segs} Straßenstücke steiler als 12 %");
        if (cities > 0 && citiesRound < cities) problems.Add($"Kreisverkehr nur in {citiesRound}/{cities} Städten");
        if (townsPark < towns * 0.9f) problems.Add($"Park nur in {townsPark}/{towns} Orten");
        if (lotOverlap > 0) problems.Add($"{lotOverlap} Grundstücke überlappen");
        if (lotRoad > 0) problems.Add($"{lotRoad} Grundstücke auf der Fahrbahn");
        if (outside > 0) problems.Add($"{outside} Gebäude ragen aus dem Grundstück");
        if (fenceInHouse > 0) problems.Add($"{fenceInHouse} Zaunzellen im Gebäude");
        if (fenceOnRoad > 0) problems.Add($"{fenceOnRoad} Zaunzellen auf der Fahrbahn");
        if (doorBlocked > 0) problems.Add($"{doorBlocked} Haustüren hinter Zaun ohne Tor");
        if (garShare < 0.2f || garShare > 0.55f) problems.Add($"Garagenanteil {garShare:P0} (Soll 20–55 %, nicht an jedem Haus)");
        if (frontShare < 0.9f) problems.Add($"Wohngrundstücke an der Straße {frontShare:P0} (Soll ≥ 90 %, Front ≤ 11,5 m vom Fahrbahnrand)");
        if (gas > 0 && gasOk < gas * 0.8f) problems.Add($"Tankstellen an Durchgangsstraße {gasOk}/{gas}");
        if (church > 0 && churchOk < church * 0.8f) problems.Add($"Kirche am Markt {churchOk}/{church}");
        if (supermarkets < towns) problems.Add($"Supermarkt je Ort {supermarkets}/{towns}: " + string.Join(", ", civicMiss));
        foreach (var k in new[] { BuildingKind.FireStation, BuildingKind.Police, BuildingKind.School })
            if (civicOk.GetValueOrDefault(k) < towns * 0.9f) problems.Add($"{k} in {civicOk.GetValueOrDefault(k)}/{towns} Orten");
        if (civicOk.GetValueOrDefault(BuildingKind.Hospital) < cities * 0.9f) problems.Add($"Krankenhaus in {civicOk.GetValueOrDefault(BuildingKind.Hospital)}/{cities} Städten");
        if (civicBad > 0) problems.Add($"{civicBad} Großbauten außerhalb der Maße/ohne Lot: " + string.Join(", ", civicMiss));
        double wPer100 = wrecks / Math.Max(1.0, townStreetM / 100.0);
        if (wPer100 < 1.5) problems.Add($"nur {wPer100:0.0} Wracks je 100 m Ortsstraße (Soll mehrere, Lord Z16)");
        if (wreckBad > 0) problems.Add($"{wreckBad} Wracks in Gebäuden");
        float ringCvM = ringN > 0 ? ringCv / ringN : 0;
        if (ringCvM < 0.06f) problems.Add($"Waldrand um Dörfer fast kreisrund (Streuung {ringCvM:P0}, Soll ≥ 6 %)");
        if (treeInHouse > 0) problems.Add($"{treeInHouse} Gebäude ohne Baumrodung");
        if (wireLow > 0) problems.Add($"{wireLow} Leitungen zu tief (M-44: Fahrbahn ≥ 5,0 m, Gelände ≥ 3,5 m)");
        // Lord 9.12. S-Straße (P1, Ober-QS): jede Haustür hat einen Weg davor
        if (sDoorBad > 0) problems.Add($"{sDoorBad} von {sDoors} Haustüren ohne Weg davor ({sEx})");
        if (sGarBad > 0) problems.Add($"{sGarBad} von {sGar} Garagentoren ohne Straße davor");
        if (sParkBad > 0) problems.Add($"{sParkBad} von {sPark} Parkplätzen ohne Straßenanschluss");
        if (poleBad > 0) problems.Add($"{poleBad} Strommasten in Gebäuden oder auf der Fahrbahn");
        if (wireBad > 0) problems.Add($"{wireBad} von {wires} Leitungen durch Gebäude");
        if (poleTownsOk < poleTowns * 0.9f) problems.Add($"Strommasten nur in {poleTownsOk}/{poleTowns} Orten");
        if (treeBad > 0) problems.Add($"{treeBad} Ortsbäume in Gebäuden oder auf der Fahrbahn");
        if (trees < towns * 20) problems.Add($"zu wenige Ortsbäume {trees}");
        string natural = $"Wracks {wrecks} ({wPer100:0.0} je 100 m Ortsstraße, in Gebäuden {wreckBad}); Großbauten: Supermarkt {supermarkets}/{towns}, Feuerwache {civicOk.GetValueOrDefault(BuildingKind.FireStation)}, Polizei {civicOk.GetValueOrDefault(BuildingKind.Police)}, Schule {civicOk.GetValueOrDefault(BuildingKind.School)} (je von {towns}), Krankenhaus {civicOk.GetValueOrDefault(BuildingKind.Hospital)}/{cities}; Ortsbild: Ortsbäume {trees} (in Bauten/auf Fahrbahn {treeBad}), Waldrand-Streuung Dörfer {ringCvM:P0}, Häuser je Kleinstadt Ø {(townHouseN > 0 ? townHouses / (float)townHouseN : 0):0}, Ausrichtung zur Straße (8 Seeds): Türen {sDoors - sDoorBad}/{sDoors}, Garagentore {sGar - sGarBad}/{sGar}, Parkplätze {sPark - sParkBad}/{sPark}; Strommasten {poles} (in {poleTownsOk}/{poleTowns} Orten, falsch {poleBad}), Leitungen {wires} (durch Häuser {wireBad}, zu tief {wireLow}), Weltgenerierung Median {genMs.OrderBy(v => v).ElementAt(genMs.Count / 2) / 1000:0.0} s (max {genMs.Max() / 1000:0.0} s), {curvedShare:P0} der Ortsstraßen geschwungen, {axisShare:P0} achsgerade, steil {steep}/{segs}, Kreisverkehr Städte {citiesRound}/{cities}, Kleinstädte {townsRound}/{townsN}, Parks {parks} (in {townsPark}/{towns} Orten), ";
        string detail = natural + $"20 Seeds: {towns} Städte (Markt {markets}, Supermarkt {supermarkets}, Parkplätze {parking}, Kirche am Markt {churchOk}/{church}), Dörfer mit Dorfplatz {dorfplatz}/{villages}, "
            + $"Wohngrundstücke {homes} (Garage {garShare:P0}, an der Straße {frontShare:P0}), Tankstelle an Durchgangsstraße {gasOk}/{gas}, Zaunzellen {fences}, "
            + $"Überlappung {lotOverlap}, auf Fahrbahn {lotRoad}, Gebäude außerhalb {outside}, Zaun im Haus {fenceInHouse}, Zaun auf Fahrbahn {fenceOnRoad}, Tür ohne Tor {doorBlocked}";
        if (planDir != null) File.WriteAllText(Path.Combine(planDir, "stadtbild_bericht.txt"), detail + "\n\n" + report + (problems.Count > 0 ? "\nProbleme: " + string.Join("; ", problems) : ""));
        Check("Stadtbild (ls-gen-3.1): natürliches Ortsbild (Kurven, Kreisverkehr, Parks), Markt, Grundstücke, Zäune mit Tor, Garagen nicht überall, Tankstelle an der Durchgangsstraße", problems.Count == 0,
            detail + (problems.Count > 0 ? " · " + string.Join(", ", problems.Take(8)) : ""));
    }

    private static string Safe(string n) => new string(n.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());

    private static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a; float l2 = ab.LengthSquared();
        float t = l2 > 0 ? Math.Clamp((p - a).Dot(ab) / l2, 0, 1) : 0;
        return p.DistanceTo(a + ab * t);
    }

    private static float Dist(Rect2 a, Rect2 b)
    {
        float dx = MathF.Max(0, MathF.Max(a.Position.X - b.End.X, b.Position.X - a.End.X));
        float dz = MathF.Max(0, MathF.Max(a.Position.Y - b.End.Y, b.Position.Y - a.End.Y));
        return MathF.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>Ortsplan von oben (0,5 m je Pixel): Gelände, Straßen, Plätze, Grundstücke, Zäune, Gebäude nach Art, Garagen.</summary>
    public static void TownPlanImage(WorldGen w, Settlement s, string path)
    {
        float ext = MathF.Max(s.Radius + 40f, 110f), mpp = MathF.Min(0.5f, ext * 2f / 1600f);   // ≥ 1600 px (Bild-QS 9.12.)
        int px = (int)(ext * 2 / mpp);
        var img = Image.CreateEmpty(px, px, false, Image.Format.Rgb8);
        var o = s.Pos - new Vector2(ext, ext);
        for (int j = 0; j < px; j++)
            for (int i = 0; i < px; i++)
            {
                float x = o.X + (i + 0.5f) * mpp, z = o.Y + (j + 0.5f) * mpp;
                float h = w.Height(x, z), hx = w.Height(x + 1, z) - h, hz = w.Height(x, z + 1) - h;
                float shade = Math.Clamp(0.85f - (hx + hz) * 0.8f, 0.5f, 1.1f);
                var c = new Color(0.56f, 0.66f, 0.44f).Lerp(new Color(0.30f, 0.42f, 0.26f), Math.Clamp(w.Forest(x, z), 0, 1));
                if (w.HasWater && w.WaterDepth(x, z) > 0.05f) c = new Color(0.3f, 0.48f, 0.7f);
                img.SetPixel(i, j, new Color(c.R * shade, c.G * shade, c.B * shade));
            }
        (int, int) P(Vector2 p) => ((int)((p.X - o.X) / mpp), (int)((p.Y - o.Y) / mpp));
        void Fill(Rect2 r, Color c)
        {
            var (i0, j0) = P(r.Position); var (i1, j1) = P(r.End);
            for (int j = Math.Max(0, j0); j < Math.Min(px, j1); j++) for (int i = Math.Max(0, i0); i < Math.Min(px, i1); i++) img.SetPixel(i, j, c);
        }
        void Frame(Rect2 r, Color c)
        {
            var (i0, j0) = P(r.Position); var (i1, j1) = P(r.End);
            for (int i = Math.Max(0, i0); i < Math.Min(px, i1); i++) { if (j0 >= 0 && j0 < px) img.SetPixel(i, j0, c); if (j1 - 1 >= 0 && j1 - 1 < px) img.SetPixel(i, j1 - 1, c); }
            for (int j = Math.Max(0, j0); j < Math.Min(px, j1); j++) { if (i0 >= 0 && i0 < px) img.SetPixel(i0, j, c); if (i1 - 1 >= 0 && i1 - 1 < px) img.SetPixel(i1 - 1, j, c); }
        }
        foreach (var p in w.Parcels.Where(p => p.Town == s)) Fill(p.Rect, p.Use is LotUse.Wohnen or LotUse.Hof ? new Color(0.5f, 0.68f, 0.38f) : new Color(0.6f, 0.62f, 0.55f));
        foreach (var road in w.Roads)
        {
            var col = road.Class == RoadClass.Ortsstrasse ? new Color(0.42f, 0.42f, 0.44f) : road.Unpaved ? new Color(0.6f, 0.48f, 0.32f) : new Color(0.32f, 0.32f, 0.34f);
            for (int k = 0; k < road.Points.Count - 1; k++)
            {
                var a = road.Points[k]; var b = road.Points[k + 1];
                if (a.DistanceTo(s.Pos) > ext + 60 && b.DistanceTo(s.Pos) > ext + 60) continue;
                float l = a.DistanceTo(b);
                for (float t = 0; t <= l; t += mpp)
                {
                    var q = a.Lerp(b, t / MathF.Max(l, 1e-3f));
                    var (ci, cj) = P(q); int rr = (int)(road.Width / 2 / mpp);
                    for (int dj = -rr; dj <= rr; dj++) for (int di = -rr; di <= rr; di++)
                        if (di * di + dj * dj <= rr * rr && ci + di >= 0 && cj + dj >= 0 && ci + di < px && cj + dj < px) img.SetPixel(ci + di, cj + dj, col);
                }
            }
        }
        foreach (var q in w.Squares.Where(q => q.Town == s))
            Fill(q.Rect, q.Kind switch { SquareKind.Marktplatz => new Color(0.78f, 0.7f, 0.55f), SquareKind.Dorfplatz => new Color(0.74f, 0.68f, 0.52f), SquareKind.Parkplatz => new Color(0.28f, 0.28f, 0.3f), SquareKind.Wendehammer => new Color(0.42f, 0.42f, 0.44f), _ => new Color(0.5f, 0.5f, 0.48f) });
        foreach (var g in w.Greens.Where(g => g.Town == s))
        {
            Fill(g.Rect, g.Kind switch { GreenKind.Park => new Color(0.35f, 0.6f, 0.3f), GreenKind.Friedhof => new Color(0.42f, 0.5f, 0.38f), _ => new Color(0.75f, 0.7f, 0.4f) });
            Frame(g.Rect, new Color(0.15f, 0.3f, 0.12f));
        }
        foreach (var rb in w.Roundabouts.Where(x => x.Town == s))
        {
            var (ci, cj) = P(rb.Center); int rr = (int)(rb.Island / mpp);
            for (int dj = -rr; dj <= rr; dj++) for (int di = -rr; di <= rr; di++) if (di * di + dj * dj <= rr * rr) img.SetPixel(Math.Clamp(ci + di, 0, px - 1), Math.Clamp(cj + dj, 0, px - 1), new Color(0.4f, 0.65f, 0.35f));
        }
        foreach (var p in w.Parcels.Where(p => p.Town == s)) Frame(p.Rect, new Color(0.36f, 0.48f, 0.3f));
        foreach (var f in w.FenceCells.Where(f => f.Town == s))
            Fill(new Rect2(f.X + 0.25f, f.Z + 0.25f, 0.5f, 0.5f), f.Kind switch { FenceKind.Maschendraht or FenceKind.Bauzaun or FenceKind.Gitter => new Color(0.75f, 0.78f, 0.82f), FenceKind.Koppelzaun => new Color(0.55f, 0.35f, 0.18f), _ => new Color(0.95f, 0.9f, 0.75f) });
        foreach (var b in s.Buildings)
        {
            var col = b.Kind switch
            {
                BuildingKind.House => new Color(0.75f, 0.3f, 0.25f), BuildingKind.Farmhouse => new Color(0.7f, 0.4f, 0.2f), BuildingKind.Barn or BuildingKind.Shed => new Color(0.5f, 0.32f, 0.2f),
                BuildingKind.Church => new Color(0.95f, 0.95f, 0.95f), BuildingKind.Shop => new Color(0.25f, 0.45f, 0.8f), BuildingKind.Workshop => new Color(0.55f, 0.35f, 0.65f),
                BuildingKind.Warehouse => new Color(0.45f, 0.45f, 0.5f), BuildingKind.GasStation => new Color(0.95f, 0.8f, 0.1f), BuildingKind.CityBlock => new Color(0.6f, 0.55f, 0.6f),
                BuildingKind.FireStation => new Color(0.9f, 0.1f, 0.1f), _ => new Color(0.6f, 0.6f, 0.6f),
            };
            Fill(b.Footprint, col);
            Frame(b.Footprint, new Color(0.1f, 0.1f, 0.1f));
            if (b.GarageSide >= 0) { var g = b.GarageRect; Fill(g, new Color(0.35f, 0.35f, 0.35f)); Frame(g, new Color(0.1f, 0.1f, 0.1f)); }
            var door = b.Openings.FirstOrDefault(x => x.Door);
            if (door.Door) Fill(new Rect2(door.Pos - new Vector2(0.75f, 0.75f), new Vector2(1.5f, 1.5f)), new Color(1f, 0.95f, 0.2f));
        }
        // Wracks als dunkle Striche (Bau/Welt R51: beschrifteter Lageplan)
        foreach (var rp in w.RoadProps.Where(q => q.Kind == PropKind.Wrack && q.Pos.DistanceTo(s.Pos) < ext))
        {
            var d = rp.Dir.LengthSquared() > 0 ? rp.Dir.Normalized() : Vector2.Right;
            for (float t = -rp.Len / 2; t <= rp.Len / 2; t += 0.4f) Fill(new Rect2(rp.Pos + d * t - new Vector2(0.8f, 0.8f), new Vector2(1.6f, 1.6f)), new Color(0.08f, 0.08f, 0.1f));
        }
        // Maßstab 50 m unten links
        Fill(new Rect2(o + new Vector2(8, ext * 2 - 10), new Vector2(50, 1.5f)), new Color(0, 0, 0));
        img.SaveJpg(path, 0.85f);
        // Beschriftung als Beiblatt (Pixel x, y, Text) für die Abgabe-Bilder
        var lab = new System.Text.StringBuilder();
        string Px(Vector2 v) => $"{(int)((v.X - o.X) / mpp)};{(int)((v.Y - o.Y) / mpp)}";
        foreach (var b in s.Buildings.Where(b => b.Kind is not (BuildingKind.House or BuildingKind.Shed or BuildingKind.Barn)))
            lab.AppendLine($"{Px(b.Center)};{b.Kind switch { BuildingKind.Supermarket => "Supermarkt", BuildingKind.FireStation => "Feuerwache", BuildingKind.Police => "Polizei", BuildingKind.School => "Schule", BuildingKind.Hospital => "Krankenhaus", BuildingKind.Church => "Kirche", BuildingKind.Shop => "Laden", BuildingKind.Workshop => "Werkstatt", BuildingKind.GasStation => "Tankstelle", BuildingKind.Warehouse => "Lager", BuildingKind.Farmhouse => "Hof", BuildingKind.CityBlock => "Block", _ => b.Kind.ToString() }}");
        foreach (var q in w.Squares.Where(q => q.Town == s && q.Kind is SquareKind.Marktplatz or SquareKind.Dorfplatz or SquareKind.Schulhof)) lab.AppendLine($"{Px(q.Rect.GetCenter())};{q.Kind}");
        foreach (var g in w.Greens.Where(g => g.Town == s)) lab.AppendLine($"{Px(g.Rect.GetCenter())};{g.Kind}");
        foreach (var rb in w.Roundabouts.Where(r => r.Town == s)) lab.AppendLine($"{Px(rb.Center)};Kreisverkehr");
        File.WriteAllText(path + ".txt", lab.ToString());
    }
}

public static partial class TestRunner
{
    /// <summary>Prüfsumme über Gelände, Straßen und Gebäude einer Welt (für „alte Welten bleiben gleich“).</summary>
    public static ulong TownHash(WorldGen w)
    {
        ulong h = w.HeightHash();
        void Mix(float v) { unchecked { h = (h ^ (ulong)BitConverter.SingleToInt32Bits(v)) * 0x100000001B3UL; } }
        foreach (var r in w.Roads) { Mix(r.Width); Mix((float)r.Class); foreach (var p in r.Points) { Mix(p.X); Mix(p.Y); } }
        foreach (var s in w.Settlements)
            foreach (var b in s.Buildings) { Mix((float)b.Kind); Mix(b.Center.X); Mix(b.Center.Y); Mix(b.Size.X); Mix(b.Size.Y); Mix(b.DoorSide); Mix((float)b.State); Mix(b.Lot.Position.X); Mix(b.Lot.Size.X); Mix(b.Porch); Mix(b.AnnexSide); }
        return h;
    }

    /// <summary>Lord 9.12. Prüfliste S-Straße: Tür, Garagentor und Parkplatz sehen bzw. berühren eine Straße.</summary>
    private static (int doors, int doorBad, int gar, int garBad, int park, int parkBad, string ex) StreetFacing(WorldGen w)
    {
        var segs = w.Roads.Where(rd => !rd.Overgrown).SelectMany(rd => Enumerable.Range(0, Math.Max(0, rd.Points.Count - 1)).Select(k => (a: rd.Points[k], e: rd.Points[k + 1], hw: rd.Width / 2 + 0.5f))).ToList();
        bool Ray(Vector2 from, Vector2 dir, float max)
        {
            var near = segs.Where(x => MathF.Min(x.a.DistanceTo(from), x.e.DistanceTo(from)) < max + x.a.DistanceTo(x.e)).ToList();
            for (float t = 0.5f; t < max; t += 0.5f)
            {
                var q = from + dir * t;
                foreach (var (a, e, hw) in near) { var ab = e - a; float u = Math.Clamp((q - a).Dot(ab) / MathF.Max(ab.LengthSquared(), 1e-4f), 0, 1); if ((a + ab * u).DistanceTo(q) < hw) return true; }
            }
            return false;
        }
        // „Weg vor der Tür“: Zufahrt beginnt vor der Wandmitte, die Tür kann bis 3 m daneben liegen
        bool NearRoad(Vector2 p, float extra) => segs.Any(x => { var ab = x.e - x.a; float u = Math.Clamp((p - x.a).Dot(ab) / MathF.Max(ab.LengthSquared(), 1e-4f), 0, 1); return (x.a + ab * u).DistanceTo(p) < x.hw + extra; });
        bool NearRect(Rect2 r, float tol) => segs.Any(x => { if (MathF.Min(x.a.DistanceTo(r.GetCenter()), x.e.DistanceTo(r.GetCenter())) > 80f + x.a.DistanceTo(x.e)) return false; int n = Math.Max(1, (int)(x.a.DistanceTo(x.e) / 0.5f)); for (int k = 0; k <= n; k++) { var p = x.a.Lerp(x.e, k / (float)n); float dx = MathF.Max(0, MathF.Max(r.Position.X - p.X, p.X - r.End.X)), dz = MathF.Max(0, MathF.Max(r.Position.Y - p.Y, p.Y - r.End.Y)); if (MathF.Sqrt(dx * dx + dz * dz) - (x.hw - 0.5f) <= tol) return true; } return false; });
        int doors = 0, doorBad = 0, gar = 0, garBad = 0, park = 0, parkBad = 0; string ex = ""; var parkGaps = new List<float>();
        foreach (var s in w.Settlements)
            foreach (var b in s.Buildings.Where(x => x.Kind is not (BuildingKind.Barn or BuildingKind.Shed or BuildingKind.Stable or BuildingKind.Shelter or BuildingKind.CityBlock)))
            {
                // jeder Eingang, auch Tankstelle/Gewerbe ohne Türöffnung: dann Mitte der Zufahrtsseite (Bau/Welt R64)
                var dr = b.Openings.FirstOrDefault(o => o.Door);
                if (!dr.Door)
                {
                    var fp0 = b.Plot; int sd0 = b.LotAccess >= 0 ? b.LotAccess : b.DoorSide;
                    var o0 = sd0 switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
                    dr = new Opening(fp0.GetCenter() + o0 * ((sd0 is 1 or 3 ? fp0.Size.X : fp0.Size.Y) / 2), o0, true);
                }
                doors++;
                bool viaYard = w.Squares.Any(q => q.Kind is not (SquareKind.Wendehammer) && q.Rect.Grow(0.6f).HasPoint(dr.Pos + dr.Out * 1f) && NearRect(q.Rect, 1.5f));   // befestigter Hof/Parkplatz vor der Tür, an die Straße angeschlossen
                if (!viaYard && !Ray(dr.Pos, dr.Out, 50f) && !NearRoad(dr.Pos + dr.Out * 1.5f, 3f)) { doorBad++; int bs = -1; for (int sd = 0; sd < 4 && bs < 0; sd++) { var oo = sd switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) }; if (Ray(b.Center, oo, 60f)) bs = sd; } if (ex.Length < 600) ex += $"{s.Type}/{b.Kind} Tür{b.DoorSide} frei{bs} pos{dr.Pos}; "; }
                if (b.GarageSide >= 0)
                {
                    gar++;
                    var g = b.GarageRect; var o = dr.Out;
                    var gate = g.GetCenter() + o * ((MathF.Abs(o.X) > 0.5f ? g.Size.X : g.Size.Y) / 2);
                    if (!Ray(gate, o, 50f)) garBad++;
                }
            }
        foreach (var q in w.Squares.Where(x => x.Kind == SquareKind.Parkplatz))
        {
            park++;
            // Abstand Parkplatzrand – Fahrbahnrand ≤ 1,5 m (direkt angeschlossen)
            float gap = float.MaxValue;
            foreach (var (a, e, hw) in segs)
            {
                if (MathF.Min(a.DistanceTo(q.Rect.GetCenter()), e.DistanceTo(q.Rect.GetCenter())) > 80f + a.DistanceTo(e)) continue;
                int n = Math.Max(1, (int)(a.DistanceTo(e) / 0.5f));
                for (int k = 0; k <= n; k++)
                {
                    var p = a.Lerp(e, k / (float)n);
                    float dx = MathF.Max(0, MathF.Max(q.Rect.Position.X - p.X, p.X - q.Rect.End.X)), dz = MathF.Max(0, MathF.Max(q.Rect.Position.Y - p.Y, p.Y - q.Rect.End.Y));
                    gap = MathF.Min(gap, MathF.Sqrt(dx * dx + dz * dz) - (hw - 0.5f));
                }
            }
            parkGaps.Add(gap);
            if (gap > 1.5f) parkBad++;
        }
        if (parkBad > 0) ex += "Parkplatz-Abstände " + string.Join(" ", parkGaps.Where(g => g > 1.5f).Take(12).Select(g => g.ToString("0.0"))) + "; ";
        return (doors, doorBad, gar, garBad, park, parkBad, ex);
    }

    private static void TownOldWorldTest()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.0" });
        ulong h = TownHash(w);
        GD.Print($"Hash ls-gen-3.0 LORD-16 (Orte): {h:X16}");
        Check("Alte Welten bleiben gleich: ls-gen-3.0 (Straßen, Gebäude, Gelände) unverändert durch das Stadtbild 3.1", h == OldHash30Towns && w.Parcels.Count == 0 && w.FenceCells.Count == 0,
            $"3.0: {h:X16} (Soll {OldHash30Towns:X16}), Grundstücke {w.Parcels.Count}, Zaunzellen {w.FenceCells.Count}");
    }
    const ulong OldHash30Towns = 0xE72750182FC17E92UL;   // Stand main 4c74477a (Garagen-Vorfeld PadApron, Händlerhöhe), dort per Probe gegengerechnet 9.12.; vorher 67A1D88F97CE3E92 (POI 86467f30)
}
