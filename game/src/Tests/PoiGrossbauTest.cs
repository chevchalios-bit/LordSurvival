using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Großbauten aus Blöcken (POI-Bauer 3, Master v18 01d, 04d, 04f, 09; lordsurvival/poi/BAUANLEITUNG.md 5).</summary>
public static partial class TestRunner
{
    private static void PoiGrossbauTest()
    {
        const string name = "Großbauten aus Blöcken (Polizeiwache, Feuerwache, Schule, Krankenhaus, Gefängnis, Militär, Bunker-Oberbau, 3 Zustände, Bauformen, begehbar, Statik)";
        var keys = new[] { "wv_x_4", "wv_t_4", "wv_em_4", "q_r8_r8_m2", "lk_1_6", "lt_hm", "lt_s", "gi_8_m", "sf_k_m", "gl_5_8_m", "trf_2_4", "trf_2_0", "ru_s_1", "ru_b_1" };
        var missing = keys.Where(k => Blocks.Find(k) < 0).ToList();
        if (missing.Count > 0) { Check(name, false, "Katalogformen fehlen: " + string.Join(", ", missing)); return; }
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.1" });
        var problems = new List<string>();
        var forms = new Dictionary<BuildingKind, HashSet<int>>();
        int n = 0, cells = 0, maxCells = 0, umfeld = 0, leaves = 0, crates = 0, endRooms = 0, storeys = 0;
        PoiBlocks.PreviewPlinth = 0.3f;
        try
        {
            foreach (var kind in new[] { BuildingKind.Police, BuildingKind.FireStation, BuildingKind.School, BuildingKind.Hospital, BuildingKind.Prison, BuildingKind.MilitaryBase, BuildingKind.BunkerTop })
                for (int nr = 0; nr < 12; nr++)
                    foreach (var st in new[] { PoiState.Intakt, PoiState.Zerstoert, PoiState.Ruine })
                    {
                        var b = Grossbau.Probebau(w, kind, st, nr);
                        if (!PoiBlocks.Handles(w, kind)) { problems.Add($"{kind}: nicht angemeldet (ls-gen-3.1)"); break; }
                        var p = PoiBlocks.Design(w, b, null, new Rng(Rng.Mix(w.SeedHash, (ulong)nr * 31 + 0xB10C)));
                        var info = Grossbau.Letzte;
                        var p2 = PoiBlocks.Design(w, b, null, new Rng(Rng.Mix(w.SeedHash, (ulong)nr * 31 + 0xB10C)));
                        string id = $"{kind}#{nr} {st} Form {info.Form}";
                        n++; cells += p.Cells.Count; maxCells = Math.Max(maxCells, p.Cells.Count);
                        if (p.Cells.Count != p2.Cells.Count || p.Cells.Any(kv => !p2.Cells.TryGetValue(kv.Key, out var c2) || c2.Shape != kv.Value.Shape)) problems.Add($"{id}: nicht reproduzierbar");
                        if (!p.OwnState) problems.Add($"{id}: OwnState fehlt");
                        // Liste S1 (GEGEN_STERIL.md): Umfeldring 0–5 m belegt, intakt ≥ 8, zerstört ≥ 12, Ruine ≥ 15 Teile (ohne Kleinkram)
                        {
                            var fp0 = info.Fp[0];
                            int um = p.Props.Count(q => q.s.Y > 0.1f && !fp0.Contains(((int)MathF.Floor(q.c.X), (int)MathF.Floor(q.c.Z)))
                                && fp0.Any(f => MathF.Abs(f.x + 0.5f - q.c.X) <= 6f && MathF.Abs(f.z + 0.5f - q.c.Z) <= 6f));
                            int soll = st switch { PoiState.Ruine => 15, PoiState.Zerstoert => 12, _ => 8 };
                            if (um < soll) problems.Add($"{id}: Umfeld nur {um} Teile (S1 ≥ {soll})");
                            umfeld += um;
                        }
                        if (st == PoiState.Intakt)
                        {
                            if (!forms.TryGetValue(kind, out var fs)) forms[kind] = fs = new HashSet<int>();
                            fs.Add(info.Form);
                            storeys = Math.Max(storeys, info.Geschosse);
                            if (p.Dropped > 0 || p.Removed > 0) problems.Add($"{id}: gut erhalten, aber {p.Dropped} ohne Halt ({string.Join(" ", p.DroppedCells.Take(4).Select(d => $"{d.part}({d.c.x - p.X0},{d.c.y - p.Yg},{d.c.z - p.Z0})"))}, Seite {b.DoorSide}, {p.X1 - p.X0}×{p.Z1 - p.Z0}), {p.Removed} entfernt");
                            bool klein = kind == BuildingKind.BunkerTop;   // Bunker-Oberbau: auch eingeschossig, nur Leiter
                            if (info.Geschosse < (klein ? 1 : 2)) problems.Add($"{id}: nur {info.Geschosse} Geschoss");
                            // kein Quader: Grundfläche kleiner als ihr Hüllrechteck oder Geschosse unterschiedlich groß
                            var f0 = info.Fp[0];
                            int bx = f0.Max(k => k.x) - f0.Min(k => k.x) + 1, bz = f0.Max(k => k.z) - f0.Min(k => k.z) + 1;
                            if (f0.Count == bx * bz && info.Fp.All(f => f.Count == f0.Count)) problems.Add($"{id}: ungegliederter Quader");
                            // Hülle geschlossen bis auf Öffnungen (je Geschoss, 3 Höhen)
                            int gaps = 0;
                            for (int s = 0; s < info.Geschosse; s++)
                                foreach (var (x, z) in info.Aussen[s])
                                    for (int dy = 0; dy < Grossbau.G; dy++)
                                    {
                                        if (p.Cells.ContainsKey((x, p.Yg + Grossbau.G * s + dy, z))) continue;
                                        var op = info.Ops.TryGetValue((x, z, s), out var o) ? o : Grossbau.Op.KeinFenster;
                                        if ((op == Grossbau.Op.Tor && (dy < 3 || (info.Ops.TryGetValue((x, z, s + 1), out var ob) && ob == Grossbau.Op.TorOben))) || (dy < 2 && op is Grossbau.Op.Tuer or Grossbau.Op.Doppeltuer or Grossbau.Op.Durchgang or Grossbau.Op.Gittertuer)) continue;
                                        gaps++;
                                    }
                            if (gaps > 0) problems.Add($"{id}: {gaps} Lücken in der Außenhülle");
                            // Öffnungen aus ganzen Blöcken: Tür 2 Zellen frei mit Sturz, Tor 3 frei, Fenster = Rahmen über Brüstung unter Sturz
                            foreach (var ((x, z, s), op) in info.Ops)
                            {
                                int y = p.Yg + Grossbau.G * s;
                                bool c0 = p.Cells.ContainsKey((x, y, z)), c1 = p.Cells.ContainsKey((x, y + 1, z)), c2 = p.Cells.ContainsKey((x, y + 2, z));
                                switch (op)
                                {
                                    case Grossbau.Op.Tuer or Grossbau.Op.Doppeltuer or Grossbau.Op.Durchgang or Grossbau.Op.Gittertuer:
                                        if (c0 || c1 || !c2) { problems.Add($"{id}: Tür {x},{z} G{s} nicht 1 × 2 mit Sturz"); } break;
                                    case Grossbau.Op.Tor:
                                        if (c0 || c1 || c2) problems.Add($"{id}: Tor {x},{z} zugesetzt"); break;
                                    case Grossbau.Op.TorOben:
                                        if (!c0 || p.Cells.ContainsKey((x, y - 1, z))) problems.Add($"{id}: Tor {x},{z} oben nicht 4 m mit Sturz"); break;
                                    case Grossbau.Op.Fenster:
                                        if (!c0 || !c2 || !p.Cells.TryGetValue((x, y + 1, z), out var fc) || fc.Part != PoiBlocks.Part.Fenster) problems.Add($"{id}: Fenster {x},{z} G{s} nicht 1 × 1 über Brüstung"); break;
                                }
                            }
                            // begehbar: vom Eingang aus jedes Geschoss und jeder Raum (Türen, Durchgänge, Treppenläufe)
                            var start = info.Ops.Where(kv => kv.Key.s == 0 && kv.Value == Grossbau.Op.Doppeltuer).Select(kv => kv.Key).OrderBy(k => k).FirstOrDefault();
                            var reach = Reach(p, info, start);
                            for (int s = 0; s < info.Geschosse; s++) if (!reach.Any(k => k.s == s)) problems.Add($"{id}: Geschoss {s} nicht erreichbar");
                            foreach (var (rect, s, raum) in info.Raeume)
                            {
                                bool any = false;
                                foreach (var k in reach) if (k.s == s && rect.Grow(-0.4f).HasPoint(new Vector2(k.x + 0.5f, k.z + 0.5f))) { any = true; break; }
                                if (!any) problems.Add($"{id}: Raum {raum.Art} G{s} nicht erreichbar");
                            }
                            if (!p.Cells.Values.Any(c => c.Part == PoiBlocks.Part.Fenster)) problems.Add($"{id}: keine Fenster");
                            if (p.Sleepers.Count < info.Geschosse) problems.Add($"{id}: nur {p.Sleepers.Count} Schläferplätze");
                            if (kind != BuildingKind.School && string.IsNullOrEmpty(b.ZombieArt)) problems.Add($"{id}: Zombie-Art fehlt");
                            var kanten = PoiBlocks.FreeSlabEdges(w, p);
                            if (kanten.Count > 0) problems.Add($"{id}: {kanten.Count} freie Betonkanten über Gelände ({kanten[0]})");
                            if (p.Leaves.Count == 0 || p.Leaves.Any(l => !l.open)) problems.Add($"{id}: Türblätter fehlen oder zu (fluchtartig verlassen = offen)");
                            if (!p.ExtraCrates.Any(c => c.table == info.EndTabelle)) problems.Add($"{id}: Endraum ohne {info.EndTabelle}");
                            if (!p.Props.Any(pr => pr.name is "Papier" or "Akte" or "Kleidung" or "Stuhl")) problems.Add($"{id}: keine Fluchtspuren");
                            // Daten für die Gegner-KI: Planung im Generator = Bau, Geschosshöhen, Räume, Treppen
                            var bp = Grossbau.Probebau(w, kind, st, nr);
                            PoiBlocks.PlanKinds[kind](w, null, bp, new Rng(1));
                            var gd = bp.Gross;
                            int nRooms = info.Raeume.Count(q => q.raum.Art is not ("Treppe" or "Turm"));
                            if (gd == null || gd.Rooms.Count != nRooms || gd.StoreyY.Length != info.Geschosse) problems.Add($"{id}: Großbau-Daten fehlen oder weichen ab ({gd?.Rooms.Count} von {nRooms} Räumen)");
                            else if (Math.Abs(gd.StoreyY[0] - p.Yg) > 0.01f) problems.Add($"{id}: StoreyY[0] {gd.StoreyY[0]} ≠ Fußboden {p.Yg}");
                            else if (!klein && gd.Links.Count(l => !l.Ladder) < 1) problems.Add($"{id}: keine Treppe in den Daten");
                            else if (gd.Walk == null || gd.Walk.Length != info.Geschosse * gd.W * gd.D) problems.Add($"{id}: Laufraster fehlt");
                            else
                            {
                                // Laufraster passt zum Bau: Haupttür = Tür, jedes Geschoss hat Boden und Treppe, Außenwände ohne Öffnung fest
                                var dt = start;
                                byte At(int x, int z, int s) => x < gd.X0 || z < gd.Z0 || x >= gd.X0 + gd.W || z >= gd.Z0 + gd.D ? (byte)255 : gd.Walk[s * gd.W * gd.D + (z - gd.Z0) * gd.W + (x - gd.X0)];
                                if (At(dt.x, dt.z, 0) != GrossbauDaten.Durchgang || !gd.Doors.Contains(dt)) problems.Add($"{id}: Laufraster: Haupttür {dt} nicht als Tür");
                                for (int s = 0; s < info.Geschosse; s++)
                                {
                                    int n1 = 0, n3 = 0;
                                    for (int q = 0; q < gd.W * gd.D; q++) { var v = gd.Walk[s * gd.W * gd.D + q]; if (v == GrossbauDaten.Boden) n1++; if (v == GrossbauDaten.Treppe) n3++; }
                                    if (n1 == 0 || (n3 == 0 && !(klein && info.Geschosse == 1))) problems.Add($"{id}: Laufraster G{s}: {n1} Boden, {n3} Treppe");
                                    int falsch = info.Aussen[s].Count(k => !info.Ops.ContainsKey((k.x, k.z, s)) && At(k.x, k.z, s) != GrossbauDaten.Fest);
                                    if (falsch > 0) problems.Add($"{id}: Laufraster G{s}: {falsch} Außenwandzellen nicht fest");
                                }
                            }
                            leaves += p.Leaves.Count; crates += p.ExtraCrates.Count; endRooms += info.Raeume.Count(r => r.raum.End);
                        }
                        else
                        {
                            if (p.Removed == 0) problems.Add($"{id}: Zustand ohne Wirkung");
                            if (st == PoiState.Ruine && p.Cells.Keys.Any(k => k.y >= p.Yg + 9)) problems.Add($"{id}: Ruine zu hoch");
                            if (st == PoiState.Ruine && p.Leaves.Count > 0) problems.Add($"{id}: Ruine mit Türblatt");
                        }
                        // alles getragen (Statik wie Spielerbauten): jede Zelle hat eine Spannweite, jede außer Boden Träger
                        foreach (var k in p.Cells.Keys)
                            if (!p.Dist.ContainsKey(k)) { problems.Add($"{id}: Zelle {k} ohne Statik"); break; }
                    }
        }
        finally { PoiBlocks.PreviewPlinth = null; }
        foreach (var (k, fs) in forms) if (fs.Count < 3) problems.Add($"{k}: nur Bauformen {string.Join(",", fs.OrderBy(f => f))} (mindestens 3 verschiedene)");
        Check(name, problems.Count == 0, problems.Count > 0 ? string.Join("; ", problems.Take(8)) + (problems.Count > 8 ? $" … ({problems.Count})" : "")
            : $"{n} Entwürfe, Ø {cells / Math.Max(1, n)} Blöcke (max. {maxCells}), bis {storeys} Geschosse, Bauformen {string.Join(" ", forms.Select(kv => kv.Key + ":" + string.Join(",", kv.Value.OrderBy(f => f))))}, {leaves} Türblätter, {crates} Kisten, {endRooms} Endräume (gut erhalten), Umfeld Ø {umfeld / Math.Max(1, n)} Teile (S1)");
    }

    /// <summary>Begehbare Bodenzellen (x, z, Geschoss) ab dem Eingang: frei in Fuß- und Kopfhöhe (oder Treppe/Schutt/Leiter), Nachbarn über Kanten, Geschosse über Treppenläufe.</summary>
    private static HashSet<(int x, int z, int s)> Reach(PoiBlocks.Plan p, Grossbau.Info info, (int x, int z, int s) start)
    {
        bool Pass(int x, int z, int s)
        {
            if (s < 0 || s >= info.Geschosse) return false;
            if (!info.Fp[s].Contains((x, z)) && !(s == 0 && x > p.X0 && x < p.X1 - 1 && z > p.Z0 && z < p.Z1 - 1)) return false;   // Erdgeschoss: auch über den Hof (Gefängnis, Türme)
            int y = p.Yg + Grossbau.G * s;
            foreach (int yy in new[] { y, y + 1 })
                if (p.Cells.TryGetValue((x, yy, z), out var c) && c.Part is PoiBlocks.Part.Wand or PoiBlocks.Part.Ecke or PoiBlocks.Part.Innenwand or PoiBlocks.Part.Fensterbank or PoiBlocks.Part.Fenster or PoiBlocks.Part.Gelaender && c.Shape != (BShape)Blocks.Find("lt_hm")) return false;
            return true;
        }
        var seen = new HashSet<(int, int, int)>();
        var q = new Queue<(int x, int z, int s)>();
        if (Pass(start.x, start.z, 0)) { seen.Add(start); q.Enqueue(start); }
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var nb = (c.x + dx, c.z + dz, c.s);
                if (!seen.Contains(nb) && Pass(nb.Item1, nb.Item2, nb.Item3)) { seen.Add(nb); q.Enqueue(nb); }
            }
            foreach (var (lo, hi) in info.Laeufe)
            {
                if ((c.x, c.z, c.s) == lo && !seen.Contains(hi) && Pass(hi.x, hi.z, hi.s)) { seen.Add(hi); q.Enqueue(hi); }
                if ((c.x, c.z, c.s) == hi && !seen.Contains(lo)) { seen.Add(lo); q.Enqueue(lo); }
            }
        }
        return seen;
    }

    /// <summary>Leistungsprüfer 8.12.: Polizei 0 nah unter 60 Draw Calls (Türblätter und Kisten als Instanzen); Tür umschalten legt keinen Knoten an, 0 B.</summary>
    private static void PoiGrossbauLeistungTest()
    {
        const string name = "Großbauten: Draw Calls nah, Türen als Instanzen ohne Belegung";
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.1" });
        var b = Grossbau.Probebau(w, BuildingKind.Police, PoiState.Intakt, 0);
        var st = new Structure(77, "POI", 5);
        var iw = new InteractWorld();
        PoiBlocks.Build(st, b, w.Settlements[0], new List<BuildingFactory.ContainerInfo>(), w, iw, null, new Rng(Rng.Mix(w.SeedHash, 0xB10C)));
        if (Structure.Mats == null) Structure.InitMaterials();
        var root = st.Instantiate();
        var (dc, tr, _, _) = ListePStufen.Zaehlen(root);
        var problems = new List<string>();
        if (dc[0] >= 60) problems.Add($"nah {dc[0]} Draw Calls (Soll < 60)");
        var doors = iw.All.Where(i => i.Kind == IKind.Door).ToList();
        if (doors.Count == 0 || doors.Any(d => d.Batch == null)) problems.Add("Türblätter nicht als Instanzen");
        int nodes = 0; void Cnt(Node n) { nodes++; foreach (var c in n.GetChildren()) Cnt(c); }
        Cnt(root); int before = nodes;
        foreach (var d in doors) { iw.SetState(d, 1 - d.State); iw.SetState(d, 1 - d.State); }   // Aufwärmen
        long a0 = System.GC.GetAllocatedBytesForCurrentThread();
        for (int k = 0; k < 50; k++) foreach (var d in doors) iw.SetState(d, 1 - d.State);
        long bytes = System.GC.GetAllocatedBytesForCurrentThread() - a0;
        nodes = 0; Cnt(root);
        if (nodes != before) problems.Add($"Umschalten legt Knoten an ({before} → {nodes})");
        if (bytes > 0) problems.Add($"Umschalten belegt {bytes} B");
        var mmT = doors.Count > 0 && doors[0].Batch != null ? doors[0].Batch.Node.Multimesh.GetInstanceTransform(doors[0].Inst) : default;
        var soll = doors.Count > 0 ? doors[0].Pivot.Transform * doors[0].Body.Transform : default;
        if (doors.Count > 0 && DisplayServer.GetName() != "headless" && !mmT.IsEqualApprox(soll))   // ohne Grafik speichert die Dummy-MultiMesh keine Transforms
            problems.Add("Instanzbild folgt dem Türblatt nicht");
        root.Free();
        Check(name, problems.Count == 0, problems.Count == 0 ? $"Polizei 0 nah {dc[0]} Draw Calls / {tr[0]} Dreiecke, mittel {dc[1]}, fern {dc[2]}; {doors.Count} Türen, je 50 × umgeschaltet, {bytes} B, Knoten gleich" : string.Join("; ", problems));
    }
}
