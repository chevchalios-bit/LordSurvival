using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>
/// POI-Prefab (Stufe 1 POI-Editor, ls-poi v1): Hin- und Rückweg Plan → JSON → Plan ist verlustfrei (Zellen, Extra, Boden, Schutt, Türblätter, Kisten, Schläfer,
/// Requisiten, Kleinkram, Deko, Fassaden, Flags) für echte Entwürfe (Musterhaus und Bauernhaus, mehrere Türseiten), Drehung zurück und wieder hin ändert nichts,
/// der Prüfer lässt sie durch (Statik, Palette, Beutetabellen) und weist Übergröße, unbekannte Form, Lage, Beutetabelle und Zellen ohne Halt ab. Ein von Hand
/// geschriebenes Prefab (Ebenen) wird gelesen. Einbindung im TestRunner: foreach (var (n, ok, d) in PoiPrefabTest.Run()) Check(n, ok, d);
/// </summary>
public static class PoiPrefabTest
{
    const float Eps = 1e-4f;

    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var only = System.Environment.GetEnvironmentVariable("LS_TEST");
        if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains("PoiPrefabTest")) return res;
        void Try(string name, Func<(bool, string)> f)
        {
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/"))); }
        }
        Try("POI-Prefab: Größengrenzen decken das größte 7-Days-POI (150 × 161, Höhe 108)", () =>
        {
            bool ok = PoiPrefab.MaxWidth >= 161 && PoiPrefab.MaxDepth >= 161 && PoiPrefab.MaxHeight >= 108 && PoiPrefab.MaxBelow >= 16;
            return (ok, $"{PoiPrefab.MaxWidth} × {PoiPrefab.MaxDepth} × {PoiPrefab.MaxHeight}, unter {PoiPrefab.MaxBelow}");
        });
        Try("POI-Prefab: glb:<name>[:grad[:zustand]] – Lesen, Prüfen, Hin- und Rückweg, Zustand", () =>
        {
            var errs = new List<string>();
            // Aufbau
            foreach (var (s, ok) in new[] { ("glb:kommode_1", true), ("glb:kommode_1:90", true), ("glb:kommode_1:-45.5:zerstoert", true), ("glb:kommode_1::fehlt", true), ("glb:", false), ("glb:a b", false),
                ("glb:x:abc", false), ("glb:x:400", false), ("glb:x:0:kaputt", false), ("glb:x:0:intakt:zuviel", false) })
                if (PoiGlb.TryParse(s, out _, out _) != ok) errs.Add($"{s}: Lesen {(ok ? "abgelehnt" : "angenommen")}");
            if (PoiGlb.TryParse("glb:kommode_1:90:zerstoert", out var e1, out _) && (e1.Name != "kommode_1" || e1.Grad != 90 || e1.Zustand != "zerstoert")) errs.Add("Felder falsch gelesen");
            // Zustand: auto folgt dem POI-Zustand, Kippung wächst mit der Beschädigung, intakt/fehlt gerade
            if (PoiGlb.Wirksam("auto", PoiState.Intakt) != "intakt" || PoiGlb.Wirksam("auto", PoiState.Zerstoert) != "beschaedigt" || PoiGlb.Wirksam("auto", PoiState.Ruine) != "zerstoert" || PoiGlb.Wirksam("fehlt", PoiState.Intakt) != "fehlt")
                errs.Add("Zustand auto falsch");
            var k0 = PoiGlb.Kippung("intakt", Vector3.Zero); var k1 = PoiGlb.Kippung("beschaedigt", new Vector3(1, 0, 1)); var k2 = PoiGlb.Kippung("zerstoert", new Vector3(1, 0, 1));
            if (k0 != (0, 0, 0) || MathF.Abs(k2.kippX) <= MathF.Abs(k1.kippX) || k2.runter <= k1.runter || k1.runter <= 0) errs.Add($"Kippung: {k0} {k1} {k2}");
            // Prüfer: bekanntes Modell ok, unbekanntes und falsche Schreibweise Fehler
            string blk = Blocks.Keys[(int)BShape.Block];
            PoiPrefab Mini(string set) { var pf = PoiPrefab.FromJson(MiniJson(blk)); pf.Deko = new List<PoiPrefab.DecoEntry> { new() { X = 1, Y = 0, Z = 1, Nz = 1, Set = set } }; return pf; }
            string vorh = PoiGlb.Namen().FirstOrDefault();
            if (vorh == null) errs.Add("kein GLB-Modell in den Suchordnern (Import fehlt?)");
            else
            {
                var ok = PoiPrefabValidator.Pruefen(Mini($"glb:{vorh}:90:zerstoert"));
                if (!ok.Ok) errs.Add("bekanntes Modell abgelehnt: " + ok);
                if (PoiGlb.Find(vorh) == null) errs.Add("Find findet vorhandenes Modell nicht");
                // Hin- und Rückweg: Prefab → Plan → Prefab behält den Eintrag
                var plan = Mini($"glb:{vorh}:90:zerstoert").TryToPlan(new List<string>());
                var back = PoiPrefab.FromPlan(plan);
                if (back.Deko == null || back.Deko.Count != 1 || back.Deko[0].Set != $"glb:{vorh}:90:zerstoert") errs.Add("Hin- und Rückweg verliert den glb-Eintrag");
            }
            foreach (var (set, needle) in new[] { ("glb:gibt_es_nicht_xyz", "gibt_es_nicht_xyz"), ("glb:x:abc", "Drehung"), ("glb:x:0:kaputt", "Zustand"), ("glb:a b", "ungültig") })
            {
                var r = PoiPrefabValidator.Pruefen(Mini(set));
                if (r.Ok || !r.Fehler.Any(x => x.Contains(needle))) errs.Add($"{set}: nicht abgelehnt ({r})");
            }
            return (errs.Count == 0, errs.Count == 0 ? $"Aufbau, Zustand, Kippung, Prüfer, Hin- und Rückweg ok ({PoiGlb.Namen().Count} Modelle auffindbar)" : string.Join("; ", errs));
        });
        var plans = new List<(string label, PoiBlocks.Plan p, int door)>();
        Try("POI-Prefab: Entwürfe für den Hin- und Rückweg (Musterhaus, Bauernhaus)", () =>
        {
            foreach (var seed in new[] { "LORD-16", "E5", "F6", "G7" })
            {
                var w = new WorldGen(new WorldConfig { Seed = seed, Generator = "ls-gen-3.1" });
                int taken = 0;
                foreach (var s in w.Settlements)
                    for (int bi = 0; bi < s.Buildings.Count && taken < 5; bi++)
                    {
                        var b = s.Buildings[bi];
                        if (b.State != PoiState.Intakt || (b.Kind != BuildingKind.House && b.Kind != BuildingKind.Farmhouse)) continue;
                        if (!PoiBlocks.Handles(w, b.Kind)) continue;
                        if (w.Bunkers.Any(x => x.Settlement == w.Settlements.IndexOf(s) && x.Building == bi)) continue;
                        if (b.Kind == BuildingKind.House) Musterhaus.Prepare(b);
                        var p = PoiBlocks.Design(w, b, null, new Rng(Rng.Mix(w.SeedHash, (ulong)(s.Id * 1000 + bi) + 0xB10C)));
                        plans.Add(($"{seed}/{b.Kind}#{bi}/Tür {b.DoorSide}", p, b.DoorSide)); taken++;
                    }
            }
            // Drehung deckt der nächste Test für alle vier Seiten ab, auch wenn der Generator bei diesen Seeds nur Türseite 2 liefert
            return (plans.Count >= 4, $"{plans.Count} Entwürfe, Türseiten {string.Join(",", plans.Select(x => x.door).Distinct().OrderBy(x => x))}");
        });
        Try("POI-Prefab: Plan → JSON → Plan verlustfrei, Prüfer lässt durch", () =>
        {
            var bad = new List<string>(); int cells = 0, extra = 0, props = 0, deko = 0; long bytes = 0; float maxDev = 0;
            foreach (var (label, p, door) in plans)
            {
                var pf = PoiPrefab.FromPlan(p, door, label, "Test");
                string json = pf.ToJson(); bytes += json.Length;
                var back = PoiPrefab.FromJson(json);
                if (back.ToJson() != json) { bad.Add($"{label}: JSON nicht stabil"); continue; }
                var p2 = back.ToPlan(p.X0, p.Yg, p.Z0, door);
                var diff = Compare(p, p2, ref maxDev);
                if (diff != null) bad.Add($"{label}: {diff}");
                var rep = PoiPrefabValidator.Pruefen(back);
                if (!rep.Ok) bad.Add($"{label}: Prüfer: {rep}");
                cells += p.Cells.Count; extra += p.Extra.Count; props += p.Props.Count; deko += p.Deko.Count;
            }
            return (bad.Count == 0 && cells > 0, bad.Count == 0 ? $"{plans.Count} Entwürfe, {cells} Zellen, {extra} Extra, {props} Requisiten, {deko} Deko, {bytes / 1024} KB JSON, größte Abweichung {maxDev:0.0000e0} m" : string.Join(" | ", bad.Take(4)));
        });
        Try("POI-Prefab: Drehung (alle vier Türseiten) und zurück ändert nichts", () =>
        {
            var bad = new List<string>(); float maxDev = 0;
            foreach (var (label, p, door) in plans.Take(4))
            {
                var local = PoiPrefab.FromPlan(p, door, label);
                for (int side = 0; side < 4; side++)
                {
                    var rot = local.ToPlan(7, 3, -5, side);
                    var again = PoiPrefab.FromPlan(rot, side, label);
                    var q = again.ToPlan(0, 0, 0, 2); var q0 = local.ToPlan(0, 0, 0, 2);
                    var diff = Compare(q0, q, ref maxDev);
                    if (diff != null) bad.Add($"{label} Seite {side}: {diff}");
                    if (rot.Cells.Count != p.Cells.Count) bad.Add($"{label} Seite {side}: Zellenzahl {rot.Cells.Count} statt {p.Cells.Count}");
                }
            }
            return (bad.Count == 0, bad.Count == 0 ? $"{Math.Min(4, plans.Count)} Entwürfe × 4 Seiten, Abweichung {maxDev:0.0000e0} m" : string.Join(" | ", bad.Take(4)));
        });
        Try("POI-Prefab: Prüfer weist ab (Übergröße, unbekannte Form, Lage, Stoff, Beutetabelle, Zelle außerhalb, Zellen ohne Halt)", () =>
        {
            var errs = new List<string>();
            string blk = Blocks.Keys[(int)BShape.Block];
            PoiPrefab Mini() => PoiPrefab.FromJson(MiniJson(blk));
            var okRep = PoiPrefabValidator.Pruefen(Mini());
            if (!okRep.Ok) errs.Add("Grundprefab abgelehnt: " + okRep);
            void Expect(string was, Action<PoiPrefab> change, string needle)
            {
                var pf = Mini(); change(pf);
                var rep = PoiPrefabValidator.Pruefen(pf);
                if (rep.Ok || !rep.Fehler.Any(e => e.Contains(needle))) errs.Add($"{was}: nicht abgelehnt ({rep})");
            }
            Expect("Breite über Grenze", pf => pf.Groesse.Breite = PoiPrefab.MaxWidth + 1, "breite");
            Expect("Tiefe über Grenze", pf => pf.Groesse.Tiefe = PoiPrefab.MaxDepth + 1, "tiefe");
            Expect("Höhe über Grenze", pf => pf.Groesse.Hoehe = PoiPrefab.MaxHeight + 1, "hoehe");
            Expect("unbekannte Form", pf => pf.Palette[0].Form = "gibt_es_nicht_xyz", "gibt_es_nicht_xyz");
            Expect("rot 64", pf => pf.Palette[0].Rot = 64, "rot");
            Expect("unbekannter Stoff", pf => pf.Palette[0].Stoff = "Marzipan", "Marzipan");
            Expect("unbekanntes Teil", pf => pf.Palette[0].Teil = "Nix", "Nix");
            Expect("falsche Version", pf => pf.Version = 2, "version");
            Expect("falsches Format", pf => pf.Format = "xyz", "format");
            Expect("Beutetabelle", pf => pf.Kisten = new() { new PoiPrefab.CrateEntry { X = 1, Y = 0, Z = 1, Tabelle = "keine_tabelle_xyz" } }, "keine_tabelle_xyz");
            Expect("Zelle außerhalb", pf => pf.Zellen = new() { "50,0,1,0" }, "außerhalb");
            Expect("Palettenindex fehlt", pf => pf.Zellen = new() { "1,0,1,9" }, "Palettenindex");
            Expect("Zellen ohne Halt (Zelle schwebt)", pf => { pf.Groesse.Hoehe = 12; pf.Zellen = new() { "1,9,1,0" }; }, "Statik");
            Expect("Zeichen nicht in Palette", pf => pf.Ebenen[0].Zeilen[0] = "?...", "nicht in der Palette");
            // Datei: kaputtes JSON und Rundlauf über Datei
            var broken = PoiPrefabValidator.PruefenJson("{ nicht json");
            if (broken.Ok) errs.Add("kaputtes JSON nicht abgelehnt");
            return (errs.Count == 0, errs.Count == 0 ? "14 Fälle abgelehnt, Grundprefab und kaputtes JSON richtig behandelt" : string.Join(" | ", errs.Take(5)));
        });
        Try("POI-Prefab: von Hand geschriebenes Prefab (Ebenen, Palette) wird gelesen und geprüft; Datei speichern/laden", () =>
        {
            var pf = PoiPrefab.FromJson(MiniJson(Blocks.Keys[(int)BShape.Block]));
            var rep = PoiPrefabValidator.Pruefen(pf);
            var p = pf.ToPlan();
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ls_poi_test_" + Guid.NewGuid().ToString("N") + ".poi.json");
            try
            {
                pf.SaveToFile(path);
                var back = PoiPrefab.LoadFromFile(path);
                var rep2 = PoiPrefabValidator.PruefenDatei(path);
                float dev = 0;
                bool same = Compare(p, back.ToPlan(), ref dev) == null;
                // 3×3 Fußboden + 7 Wandzellen
                bool ok = rep.Ok && rep2.Ok && same && p.Cells.Count == 9 + 7 && p.Ground.Count == 9 && p.Door;
                return (ok, $"{p.Cells.Count} Zellen, Boden {p.Ground.Count}, Prüfer {rep}, Datei {rep2}");
            }
            finally { try { System.IO.File.Delete(path); } catch { } }
        });
        Try("POI-Prefab: Planverknüpfung (planDatei, einmalig, werbetafeln, tags) in JSON und Prüfer, ohne sie bleibt das JSON unverändert", () =>
        {
            var errs = new List<string>();
            string blk = Blocks.Keys[(int)BShape.Block];
            var pf = PoiPrefab.FromJson(MiniJson(blk));
            string plain = pf.ToJson();
            foreach (var n in new[] { "planDatei", "einmalig", "werbetafeln", "tags" }) if (plain.Contains("\"" + n + "\"")) errs.Add($"{n} im JSON ohne Wert");
            pf.PlanDatei = "docs/poi_plaene/02_birkenhof.md"; pf.Einmalig = true; pf.Werbetafeln = new() { "bb_12", "bb_85" }; pf.Tags = new() { "hof", "wahrzeichen" };
            var rep = PoiPrefabValidator.Pruefen(pf);
            if (!rep.Ok || rep.Warnungen.Count != 0) errs.Add("gültige Angaben: " + rep + " / " + string.Join("; ", rep.Warnungen));
            var back = PoiPrefab.FromJson(pf.ToJson());
            if (back.PlanDatei != pf.PlanDatei || back.Einmalig != true || !back.Werbetafeln.SequenceEqual(pf.Werbetafeln) || !back.Tags.SequenceEqual(pf.Tags)) errs.Add("Rundlauf der Angaben");
            pf.Einmalig = false;
            if (PoiPrefab.FromJson(pf.ToJson()).Einmalig != false) errs.Add("einmalig=false geht verloren");
            void Warn(string was, Action<PoiPrefab> change, string needle)
            {
                var x = PoiPrefab.FromJson(MiniJson(blk)); change(x);
                var r = PoiPrefabValidator.Pruefen(x);
                if (!r.Ok) errs.Add($"{was}: sollte nur warnen, hat Fehler ({r})");
                else if (!r.Warnungen.Any(w => w.Contains(needle))) errs.Add($"{was}: keine Warnung mit '{needle}'");
            }
            Warn("planDatei ..", x => x.PlanDatei = "docs/../geheim/x.md", "..");
            Warn("planDatei absolut", x => x.PlanDatei = "/etc/passwd.md", "absolut");
            Warn("planDatei Laufwerk", x => x.PlanDatei = "C:\\x\\plan.md", "absolut");
            Warn("planDatei Endung", x => x.PlanDatei = "docs/poi_plaene/plan.txt", ".md");
            Warn("planDatei Ordner", x => x.PlanDatei = "docs/anderswo/plan.md", "poi_plaene");
            Warn("planDatei leer", x => x.PlanDatei = " ", "leer");
            Warn("werbetafel Muster", x => x.Werbetafeln = new() { "bb_1" }, "bb_XX");
            Warn("werbetafel Großschreibung", x => x.Werbetafeln = new() { "BB_12" }, "bb_XX");
            Warn("werbetafel zu groß", x => x.Werbetafeln = new() { "bb_86" }, "außerhalb");
            Warn("werbetafel 00", x => x.Werbetafeln = new() { "bb_00" }, "außerhalb");
            Warn("werbetafel doppelt", x => x.Werbetafeln = new() { "bb_12", "bb_12" }, "doppelt");
            Warn("tag leer", x => x.Tags = new() { "" }, "leer");
            Warn("tag doppelt", x => x.Tags = new() { "Hof", "hof" }, "doppelt");
            return (errs.Count == 0, errs.Count == 0 ? "Rundlauf ok, 13 Warnfälle ohne Fehler, ohne Angaben kein Feld im JSON" : string.Join(" | ", errs.Take(5)));
        });
        Try("POI-Katalog (--poi-katalog): Grenzen, Formen, Baustoffe, Teile, Beutetabellen, Deko, Pläne (Zählung gegen Code und Daten)", () =>
        {
            var errs = new List<string>();
            var j = PoiKatalog.Erzeugen();
            int Count(string k) => j[k].AsArray().Count;
            if (j["format"]?.GetValue<string>() != PoiKatalog.FormatName) errs.Add("format");
            var g = j["grenzen"];
            if (g["MaxWidth"].GetValue<int>() != PoiPrefab.MaxWidth || g["MaxDepth"].GetValue<int>() != PoiPrefab.MaxDepth || g["MaxHeight"].GetValue<int>() != PoiPrefab.MaxHeight || g["MaxBelow"].GetValue<int>() != PoiPrefab.MaxBelow) errs.Add("grenzen");
            if (Count("kategorien") != Blocks.Categories.Length) errs.Add("kategorien");
            var formen = j["formen"].AsArray();
            if (formen.Count != Blocks.All.Count || formen.Count < 1000) errs.Add($"formen {formen.Count} statt {Blocks.All.Count}");
            var keys = new HashSet<string>();
            foreach (var f in formen)
            {
                string key = f["schluessel"]?.GetValue<string>();
                if (key == null || !keys.Add(key) || Blocks.Find(key) < 0 || f["name"] == null || f["kategorie"] == null || f["kategorieIndex"].GetValue<int>() < 0 || f["legacy"] == null) { errs.Add($"Form {key} kaputt oder doppelt"); break; }
            }
            if (formen.Count(f => f["legacy"].GetValue<bool>()) != Blocks.All.Count(d => d.Legacy)) errs.Add("legacy");
            if (Count("baustoffe") != Enum.GetNames<BMat>().Length || !j["baustoffe"].AsArray().Any(x => x.GetValue<string>() == "Holz")) errs.Add("baustoffe");
            if (Count("teile") != Enum.GetNames<PoiBlocks.Part>().Length || !j["teile"].AsArray().Any(x => x.GetValue<string>() == "Fundament")) errs.Add("teile");
            if (Count("beutetabellen") != Actors.LootData.D.Tables.Count || !j["beutetabellen"].AsArray().Any(x => x.GetValue<string>() == "haus")) errs.Add("beutetabellen");
            if (j["deko"]?["poiNamen"] == null || j["deko"]["teile"] == null || j["deko"]["moebel"] == null || j["deko"]["setArten"] == null) errs.Add("deko-Felder");
            // Pläne: Zählung gegen den echten Ordner und ein kleiner Probe-Ordner (Titel, bb_XX, README ausgelassen)
            string real = PoiKatalog.PlanOrdner();
            if (System.IO.Directory.Exists(real))
            {
                int mds = System.IO.Directory.GetFiles(real, "*.md").Count(f => !System.IO.Path.GetFileName(f).Equals("README.md", StringComparison.OrdinalIgnoreCase));
                if (Count("plaene") != mds) errs.Add($"plaene {Count("plaene")} statt {mds}");
            }
            string tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ls_katalog_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                System.IO.Directory.CreateDirectory(tmp);
                System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "README.md"), "# Index\nbb_01\n");
                System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "01_probe.md"), "Vorspann\n# Probehof\ntext bb_12 und bb_03 und bb_12, aber nicht xbb_99 oder bb_1\n");
                System.IO.File.WriteAllText(System.IO.Path.Combine(tmp, "02_ohne.md"), "kein Titel\n");
                var pl = PoiKatalog.Plaene(tmp);
                if (pl.Count != 2) errs.Add($"Probe-Pläne {pl.Count} statt 2 (README zählt nicht)");
                else
                {
                    if (pl[0]["datei"].GetValue<string>() != "01_probe.md" || pl[0]["titel"].GetValue<string>() != "Probehof" || pl[0]["pfad"].GetValue<string>() != "docs/poi_plaene/01_probe.md") errs.Add("Probe-Plan Datei/Titel/Pfad");
                    if (string.Join(",", pl[0]["werbetafeln"].AsArray().Select(x => x.GetValue<string>())) != "bb_03,bb_12") errs.Add("Probe-Plan werbetafeln");
                    if (pl[1]["titel"] != null || pl[1]["werbetafeln"].AsArray().Count != 0) errs.Add("Probe-Plan ohne Titel");
                }
                string outp = System.IO.Path.Combine(tmp, "katalog.json");
                PoiKatalog.Schreiben(outp, PoiKatalog.Erzeugen(tmp));
                using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(outp));
                if (doc.RootElement.GetProperty("formen").GetArrayLength() != Blocks.All.Count || doc.RootElement.GetProperty("plaene").GetArrayLength() != 2) errs.Add("geschriebene Datei");
            }
            finally { try { System.IO.Directory.Delete(tmp, true); } catch { } }
            return (errs.Count == 0, errs.Count == 0 ? $"{formen.Count} Formen, {Count("baustoffe")} Baustoffe, {Count("teile")} Teile, {Count("beutetabellen")} Beutetabellen, {j["deko"]["poiNamen"].AsArray().Count} Deko-Namen, {j["deko"]["moebel"].AsArray().Count} Möbel, {Count("plaene")} Pläne" : string.Join(" | ", errs.Take(5)));
        });
        Try("POI-Kommandozeile: --poi-pruefen (Exit 0 gültig, 1 Fehler, 2 Aufruf), Bericht, --poi-katalog, ohne Schalter null", () =>
        {
            var errs = new List<string>();
            string tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ls_cli_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                System.IO.Directory.CreateDirectory(tmp);
                string blk = Blocks.Keys[(int)BShape.Block];
                string ok = System.IO.Path.Combine(tmp, "gut.lspoi.json"), bad = System.IO.Path.Combine(tmp, "kaputt.lspoi.json"), rpt = System.IO.Path.Combine(tmp, "bericht.json");
                System.IO.File.WriteAllText(ok, MiniJson(blk));
                System.IO.File.WriteAllText(bad, MiniJson(blk).Replace("\"form\": \"" + blk + "\"", "\"form\": \"gibt_es_nicht_xyz\""));
                if (PoiCli.Handle(new[] { "--test" }) != null) errs.Add("ohne Schalter nicht null");
                if (PoiCli.Handle(new[] { "--poi-pruefen", ok }) != 0) errs.Add("gültig ≠ 0");
                if (PoiCli.Handle(new[] { "--poi-pruefen", bad, "--bericht", rpt }) != 1) errs.Add("fehlerhaft ≠ 1");
                if (!System.IO.File.Exists(rpt) || System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(rpt)).RootElement.GetProperty("ok").GetBoolean()) errs.Add("Bericht fehlt oder ok=true");
                if (PoiCli.Handle(new[] { "--poi-pruefen" }) != 2) errs.Add("Datei fehlt ≠ 2");
                if (PoiCli.Handle(new[] { "--poi-pruefen", System.IO.Path.Combine(tmp, "gibtsnicht.json") }) != 2) errs.Add("nicht gefunden ≠ 2");
                string kat = System.IO.Path.Combine(tmp, "k", "katalog.json");
                if (PoiCli.Handle(new[] { "--poi-katalog", kat }) != 0 || !System.IO.File.Exists(kat)) errs.Add("katalog ≠ 0 oder Datei fehlt");
            }
            finally { try { System.IO.Directory.Delete(tmp, true); } catch { } }
            return (errs.Count == 0, errs.Count == 0 ? "gültig 0, fehlerhaft 1 (Bericht ok=false), Aufruffehler 2, Katalog geschrieben, kein Schalter → null" : string.Join(" | ", errs));
        });
        Try("POI-Editor: leeres Prefab, Blöcke setzen/entfernen, R/H/N, Pipette, Rückgängig/Wiederholen", () =>
        {
            var errs = new List<string>();
            var s = new LordSurvival.Tools.PoiEditor.PoiEditorState();
            s.NewEmpty(8, 6, "Test", "docs/poi_plaene/02_birkenhof.md");
            if (s.Cells.Count != 0 || s.SizeW != 8 || s.SizeD != 6) errs.Add("NewEmpty");
            s.ShapeKey = "block"; s.Mat = BMat.Beton; s.Part = PoiBlocks.Part.Fundament;
            for (int x = 0; x < 4; x++) for (int z = 0; z < 3; z++) s.SetCell((x, 0, z));
            s.ShapeKey = "wand"; s.Mat = BMat.Ziegel; s.Part = PoiBlocks.Part.Wand;
            s.SetCell((0, 1, 0));
            if (s.Cells.Count != 13) errs.Add($"Zellen {s.Cells.Count} statt 13");
            int r0 = s.Rot; s.RotateYaw(); if (s.Rot != Blocks.NextYaw(r0)) errs.Add("R");
            for (int i = 0; i < 3; i++) s.RotateYaw(); if (s.Rot != r0) errs.Add("R ×4 nicht zurück");
            s.TiltTop(); if (((s.Rot >> 2) & 7) != 1) errs.Add("H"); for (int i = 0; i < 5; i++) s.TiltTop(); if (s.Rot != r0) errs.Add("H ×6 nicht zurück");
            s.ToggleMirror(); if (!Blocks.Mirrored(s.Rot)) errs.Add("N"); s.ToggleMirror();
            s.ShapeKey = "halb"; s.Mat = BMat.Holz;
            if (!s.PickCell((0, 1, 0)) || s.ShapeKey != "wand" || s.Mat != BMat.Ziegel || s.Part != PoiBlocks.Part.Wand) errs.Add("Pipette");
            s.RemoveCell((0, 1, 0)); if (s.Cells.ContainsKey((0, 1, 0))) errs.Add("RemoveCell");
            s.Undo(); if (!s.Cells.ContainsKey((0, 1, 0))) errs.Add("Undo");
            s.Redo(); if (s.Cells.ContainsKey((0, 1, 0))) errs.Add("Redo");
            for (int i = 0; i < 70; i++) s.SetCell((5, 0, 5), new PoiBlocks.Cell(BShape.Block, (BMat)(i % 2), 0, PoiBlocks.Part.Wand));
            if (s.UndoCount != LordSurvival.Tools.PoiEditor.PoiEditorState.UndoMax) errs.Add($"Undo-Tiefe {s.UndoCount}");
            var pf = s.ToPrefab();
            if (pf.PlanDatei != "docs/poi_plaene/02_birkenhof.md" || pf.Name != "Test") errs.Add("Metadaten");
            return (errs.Count == 0, errs.Count == 0 ? $"13 Zellen, R/H/N zyklisch, Pipette, Undo/Redo, Tiefe {s.UndoCount}" : string.Join(" | ", errs));
        });
        Try("POI-Editor: Türen, Kisten, Schläfer, Deko setzen/entfernen; Statik markiert Zellen ohne Halt", () =>
        {
            var errs = new List<string>();
            var s = new LordSurvival.Tools.PoiEditor.PoiEditorState();
            s.NewEmpty(6, 6);
            s.ShapeKey = "block"; s.Mat = BMat.Beton; s.Part = PoiBlocks.Part.Fundament;
            for (int x = 0; x < 3; x++) for (int z = 0; z < 3; z++) s.SetCell((x, 0, z));
            string table = LootData.D.Tables.Keys.First();
            s.LootTable = table; s.SleeperArt = "bauer"; s.DekoSet = "busch";
            s.AddDoor((1, 1, 2)); s.AddCrate((1, 1, 1)); s.AddSleeper((2, 1, 1)); s.AddDeko((0, 1, 0));
            if (s.Leaves.Count != 1 || s.ExtraCrates.Count != 1 || s.Sleepers.Count != 1 || s.Deko.Count != 1) errs.Add("hinzufügen");
            var ok = s.Check();
            if (!ok.Report.Ok || ok.Unsupported.Count != 0) errs.Add("Grundhaus: " + ok.Report + $", ohne Halt {ok.Unsupported.Count}");
            s.SetCell((1, 6, 1));   // schwebt
            var bad = s.Check();
            if (!bad.Unsupported.Contains((1, 6, 1)) || bad.Unsupported.Count != 1 || bad.Report.Ok) errs.Add($"schwebende Zelle nicht erkannt ({bad.Unsupported.Count})");
            s.RemoveCell((1, 6, 1));
            if (!s.RemoveDoorNear((1, 1, 2)) || !s.RemoveCrateNear((1, 1, 1)) || !s.RemoveSleeperNear((2, 1, 1)) || !s.RemoveDekoNear((0, 1, 0))) errs.Add("entfernen");
            if (s.RemoveCrateNear((5, 5, 5))) errs.Add("entfernt ohne Treffer");
            s.Undo(); if (s.Deko.Count != 1) errs.Add("Undo Deko");
            // Strahl: von oben auf (1,0,1) trifft Zelle, Geist darüber
            bool hit = LordSurvival.Tools.PoiEditor.PoiEditorState.Raycast(new Vector3(1.5f, 10f, 1.5f), Vector3.Down, c => s.Cells.ContainsKey(c), 0, out var h, out var place, out bool hc);
            if (!hit || !hc || h != (1, 0, 1) || place != (1, 1, 1)) errs.Add($"Strahl {h} {place}");
            hit = LordSurvival.Tools.PoiEditor.PoiEditorState.Raycast(new Vector3(5.5f, 10f, 5.5f), Vector3.Down, c => s.Cells.ContainsKey(c), 0, out _, out place, out hc);
            if (!hit || hc || place != (5, 0, 5)) errs.Add($"Arbeitsebene {place}");
            var zs = s.PreviewState(PoiState.Ruine);
            if (s.Cells.Count != 9) errs.Add("Vorschau ändert Arbeitsstand");
            return (errs.Count == 0, errs.Count == 0 ? $"Tür/Kiste ({table})/Schläfer/Deko, Statik: 1 schwebende Zelle rot, Strahl und Arbeitsebene, Ruine-Vorschau {zs.Cells.Count} Zellen ohne Änderung" : string.Join(" | ", errs));
        });
        Try("POI-Editor: aus Plan (docs/poi_plaene) und Generator-POI exportieren, JSON-Rundlauf", () =>
        {
            var errs = new List<string>();
            var plans = LordSurvival.Tools.PoiEditor.PoiEditorState.Plans();
            if (plans.Count < 78) errs.Add($"nur {plans.Count} Pläne");
            var bh = plans.FirstOrDefault(p => p.Datei.StartsWith("02_"));
            var s = new LordSurvival.Tools.PoiEditor.PoiEditorState();
            if (bh == null) errs.Add("02_birkenhof fehlt");
            else
            {
                s.NewFromPlan(bh);
                if (s.SizeW != bh.LotBreite || s.SizeD != bh.LotTiefe || s.Meta.PlanDatei != bh.Pfad || s.Meta.Art != "Farmhouse" || s.Meta.Einmalig != false) errs.Add($"Plan: {s.SizeW}×{s.SizeD} {s.Meta.Art} {s.Meta.Einmalig}");
                if (!LordSurvival.Tools.PoiEditor.PoiEditorState.PlanText(bh).Contains("#")) errs.Add("Plantext");
            }
            int planned = plans.Count(p => p.LotBreite > 0);
            var s2 = new LordSurvival.Tools.PoiEditor.PoiEditorState();
            if (!s2.ExportFromGamePoi(BuildingKind.House)) errs.Add("Export House");
            int n = s2.Cells.Count;
            var pf = s2.ToPrefab();
            var rep = PoiPrefabValidator.Pruefen(pf);
            if (!rep.Ok) errs.Add("Prüfer: " + rep);
            var back = PoiPrefab.FromJson(pf.ToJson());
            var s3 = new LordSurvival.Tools.PoiEditor.PoiEditorState();
            s3.LoadFromPrefab(back);
            if (s3.Cells.Count != n || s3.Cells.Any(kv => !s2.Cells.TryGetValue(kv.Key, out var c) || !CellEq(c, kv.Value))) errs.Add("Rundlauf Zellen");
            { var ja = pf.ToJson().Split('\n'); var jb = s3.ToPrefab().ToJson().Split('\n'); int dl = Enumerable.Range(0, Math.Min(ja.Length, jb.Length)).FirstOrDefault(i => ja[i] != jb[i], -1); if (dl >= 0 || ja.Length != jb.Length) errs.Add($"JSON nicht stabil (Zeile {dl}: {(dl >= 0 ? ja[dl].Trim() : "")} / {(dl >= 0 ? jb[dl].Trim() : "")}, {ja.Length}/{jb.Length} Zeilen)"); }
            var c2 = s2.Check();
            if (c2.Unsupported.Count != 0) errs.Add($"Export: {c2.Unsupported.Count} ohne Halt");
            return (errs.Count == 0, errs.Count == 0 ? $"{plans.Count} Pläne ({planned} mit Lot), Birkenhof {bh?.LotBreite}×{bh?.LotTiefe}; House exportiert: {n} Blöcke, Prüfer OK, JSON stabil" : string.Join(" | ", errs));
        });
        Try("POI-Editor: fest im Spiel (Hauptmenü → Editoren → POI-Editor), Rückweg ins Hauptmenü, Start per --poi-editor bleibt", () =>
        {
            var errs = new List<string>();
            string haupt = LordSurvival.Tools.PoiEditor.PoiEditorScene.HauptmenueSzene();
            string soll = ProjectSettings.GetSetting("application/run/main_scene", "").AsString();
            if (haupt != soll || !ResourceLoader.Exists(haupt)) errs.Add($"Hauptmenü-Szene {haupt} (project.godot: {soll})");
            if (!ResourceLoader.Exists(LordSurvival.Tools.PoiEditor.PoiEditorScene.ScenePath)) errs.Add("poi_editor.tscn fehlt");
            string menue = System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://src/UI/Menu/MainMenu.cs"));
            if (!menue.Contains("ShowEditors") || !menue.Contains("PoiEditorScene.ScenePath")) errs.Add("Hauptmenü ohne Editoren → POI-Editor");
            if (menue.Contains("Karten- und Gebäudeeditor · kommt später")) errs.Add("Editoren noch gesperrt");
            string ed = System.IO.File.ReadAllText(ProjectSettings.GlobalizePath("res://src/Tools/PoiEditor/PoiEditorScene.cs"));
            if (!ed.Contains("Btn(top, \"Hauptmenü\"") || !ed.Contains("Key.Escape")) errs.Add("Editor ohne Hauptmenü-Knopf/Esc");
            bool vorher = LordSurvival.Tools.PoiEditor.PoiEditorScene.ZurueckZumHauptmenue;
            LordSurvival.Tools.PoiEditor.PoiEditorScene.ZurueckZumHauptmenue = true;
            if (LordSurvival.Tools.PoiEditor.PoiEditorScene.Starten(null, new[] { "--poi-editor" })) errs.Add("nach Rückkehr startet --poi-editor den Editor erneut");
            LordSurvival.Tools.PoiEditor.PoiEditorScene.ZurueckZumHauptmenue = vorher;
            if (LordSurvival.Tools.PoiEditor.PoiEditorScene.Starten(null, new[] { "--smoke" })) errs.Add("ohne --poi-editor übernommen");
            var s = new LordSurvival.Tools.PoiEditor.PoiEditorState();
            s.NewEmpty(6, 6);
            if (s.Dirty) errs.Add("neu ist Dirty");
            s.SetCell((1, 0, 1)); if (!s.Dirty) errs.Add("Setzen nicht Dirty");
            return (errs.Count == 0, errs.Count == 0 ? $"Hauptmenü-Szene {haupt}, Editor-Szene vorhanden, Menüeintrag Editoren → POI-Editor, Hauptmenü-Knopf + Esc, Rückkehr sperrt Neustart per --poi-editor" : string.Join(" | ", errs));
        });
        return res;
    }

    /// <summary>3×3 Fundament (y −1, Beton, Boden), 3×3 Ring aus Wänden (y 0, Mitte frei) mit Palettenzeichen B/W und eine Einzelzelle.</summary>
    static string MiniJson(string blockKey) => $@"{{
  ""format"": ""ls-poi"", ""version"": 1, ""name"": ""Mini"", ""zustand"": ""Intakt"",
  ""groesse"": {{ ""breite"": 3, ""tiefe"": 3, ""hoehe"": 2, ""unter"": 1 }},
  ""palette"": [
    {{ ""z"": ""B"", ""form"": ""{blockKey}"", ""stoff"": ""Beton"", ""rot"": 0, ""teil"": ""Fundament"" }},
    {{ ""z"": ""W"", ""form"": ""{blockKey}"", ""stoff"": ""Ziegel"", ""rot"": 0, ""teil"": ""Wand"" }}
  ],
  ""ebenen"": [
    {{ ""y"": -1, ""zeilen"": [ ""BBB"", ""BBB"", ""BBB"" ] }},
    {{ ""y"": 0, ""zeilen"": [ ""WWW"", ""W.W"", ""W.."" ] }}
  ],
  ""zellen"": [ ""2,0,2,1"" ]
}}";

    /// <summary>null = gleich, sonst der erste Unterschied. Zellen und Listen exakt, Fließkommawerte auf Eps genau (maxDev sammelt).</summary>
    static string Compare(PoiBlocks.Plan a, PoiBlocks.Plan b, ref float maxDev)
    {
        float dev = 0;
        var r = CompareCore(a, b, ref dev);
        maxDev = MathF.Max(maxDev, dev);
        return r;
    }

    static string CompareCore(PoiBlocks.Plan a, PoiBlocks.Plan b, ref float devRef)
    {
        float maxDev = 0;
        string r = CompareInner(a, b, v => maxDev = MathF.Max(maxDev, v));
        devRef = maxDev; return r;
    }

    static string CompareInner(PoiBlocks.Plan a, PoiBlocks.Plan b, Action<float> note)
    {
        if (a.X0 != b.X0 || a.Z0 != b.Z0 || a.X1 != b.X1 || a.Z1 != b.Z1 || a.Yg != b.Yg) return $"Rahmen {a.X0},{a.Z0},{a.X1},{a.Z1},{a.Yg} ≠ {b.X0},{b.Z0},{b.X1},{b.Z1},{b.Yg}";
        if (a.Cells.Count != b.Cells.Count) return $"Zellen {a.Cells.Count} ≠ {b.Cells.Count}";
        foreach (var (k, c) in a.Cells)
            if (!b.Cells.TryGetValue(k, out var d) || !CellEq(c, d)) return $"Zelle {k} verschieden";
        if (a.Extra.Count != b.Extra.Count) return $"Extra {a.Extra.Count} ≠ {b.Extra.Count}";
        for (int i = 0; i < a.Extra.Count; i++) if (a.Extra[i].c != b.Extra[i].c || !CellEq(a.Extra[i].cell, b.Extra[i].cell)) return $"Extra {i} verschieden";
        if (!a.Ground.SetEquals(b.Ground)) return $"Boden {a.Ground.Count} ≠ {b.Ground.Count}";
        if (!a.Rubble.SequenceEqual(b.Rubble)) return $"Schutt {a.Rubble.Count} ≠ {b.Rubble.Count}";
        if (a.Door != b.Door || a.OwnState != b.OwnState || a.RidgeAcross != b.RidgeAcross || a.PorchFull != b.PorchFull || a.Flat != b.Flat) return "Flags";
        if (a.State != b.State) return "Zustand";
        string L<T>(string n, List<T> x, List<T> y, Func<T, T, bool> eq)
        {
            if (x.Count != y.Count) return $"{n} {x.Count} ≠ {y.Count}";
            for (int i = 0; i < x.Count; i++) if (!eq(x[i], y[i])) return $"{n} {i} verschieden";
            return null;
        }
        bool V3(Vector3 u, Vector3 v) { float d = (u - v).Length(); note(d); return d <= Eps; }
        bool V2(Vector2 u, Vector2 v) { float d = (u - v).Length(); note(d); return d <= Eps; }
        bool Body((Vector3 c, Vector3 s, string name, Mat m) u, (Vector3 c, Vector3 s, string name, Mat m) v) => V3(u.c, v.c) && V3(u.s, v.s) && u.name == v.name && u.m == v.m;
        return L("Requisiten", a.Props, b.Props, Body) ?? L("Kleinkram", a.Litter, b.Litter, Body)
            ?? L("Deko", a.Deko, b.Deko, (u, v) => V3(u.pos, v.pos) && V2(u.outDir, v.outDir) && u.set == v.set)
            ?? L("Türblätter", a.Leaves, b.Leaves, (u, v) => V2(u.pos, v.pos) && V2(u.outDir, v.outDir) && MathF.Abs(u.y - v.y) <= Eps && u.open == v.open)
            ?? L("Kisten", a.ExtraCrates, b.ExtraCrates, (u, v) => V3(u.pos, v.pos) && u.table == v.table)
            ?? L("Schläfer", a.Sleepers, b.Sleepers, (u, v) => V3(u.pos, v.pos) && u.art == v.art)
            ?? L("Fassaden", a.Fassaden, b.Fassaden, (u, v) => u.Seite == v.Seite && u.Mat == v.Mat && u.Achse == v.Achse && u.Versatz == v.Versatz && u.Bruestung == v.Bruestung && u.Sturz == v.Sturz && u.GeschossHoehe == v.GeschossHoehe && u.Geschosse == v.Geschosse);
    }

    static bool CellEq(PoiBlocks.Cell c, PoiBlocks.Cell d) => c.Shape == d.Shape && c.Mat == d.Mat && c.Rot == d.Rot && c.Part == d.Part;
}
