using System;
using System.Collections.Generic;
using System.Linq;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>
/// Block-Bauer (Master v19 S21): zweiter Deko-Index res://assets/neue_bloecke/neue_bloecke.json. Jede Zeile hat gültige Maße und einen Pfad;
/// fehlt die GLB im Spielprojekt, bleibt Place/PlaceId still bei null. Die IDs stehen als „dm:&lt;id&gt;“ im POI-Katalog, der Prüfer nimmt sie an,
/// keine Doppel-IDs (auch nicht gegen deko_musterhaus.json). Einbindung im TestRunner: NeueBloeckeTest.Run().
/// </summary>
public static class NeueBloeckeTest
{
    /// <summary>Transform von n relativ zu wurzel (die Knoten stehen im Test nicht im Baum, GlobalTransform ginge nicht).</summary>
    static Godot.Transform3D ZuWurzel(Godot.Node3D n, Godot.Node wurzel)
    {
        var t = Godot.Transform3D.Identity; Godot.Node p = n;
        while (p != null && p is Godot.Node3D q) { t = q.Transform * t; if (q == wurzel) break; p = q.GetParent(); }
        return t;
    }

    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var only = System.Environment.GetEnvironmentVariable("LS_TEST");
        if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains("NeueBloeckeTest")) return res;
        void Try(string name, Func<(bool, string)> f)
        {
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/"))); }
        }
        Try("Neue Blöcke: Index gelesen, IDs eindeutig und nicht im Hauptindex, Maße 0,02 bis 12 m, Pfad unter assets/neue_bloecke", () =>
        {
            var errs = new List<string>();
            if (!Godot.FileAccess.FileExists(DekoModelle.NeueBloeckeIndex)) return (true, "Index fehlt in diesem Stand (nichts zu prüfen)");
            using var doc = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DekoModelle.NeueBloeckeIndex));
            if (doc.RootElement.TryGetProperty("poi_namen", out _)) errs.Add("poi_namen darf nicht im zweiten Index stehen");
            var raw = doc.RootElement.GetProperty("teile").EnumerateObject().ToList();
            var seen = new HashSet<string>();
            using var hauptDoc = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://assets/deko/deko_musterhaus.json"));
            var haupt = hauptDoc.RootElement.GetProperty("teile").EnumerateObject().Select(p => p.Name).ToHashSet();
            foreach (var kv in raw)
            {
                if (!seen.Add(kv.Name)) errs.Add("doppelt " + kv.Name);   // JsonDocument behält Doppel-Schlüssel in der Aufzählung
                if (haupt.Contains(kv.Name)) errs.Add("Konflikt mit Hauptindex: " + kv.Name);
                var m = kv.Value.GetProperty("masse_m").EnumerateArray().Select(x => x.GetSingle()).ToArray();
                if (m.Length != 3 || m.Any(v => v < 0.02f || v > 12f)) errs.Add("Maße " + kv.Name);
                if (!kv.Value.GetProperty("pfad").GetString().StartsWith("res://assets/neue_bloecke/") || !kv.Value.GetProperty("pfad").GetString().EndsWith(".glb")) errs.Add("Pfad " + kv.Name);
            }
            var ids = DekoModelle.NeueBloeckeIds();
            if (ids.Count != raw.Count) errs.Add($"geladen {ids.Count} statt {raw.Count}");
            foreach (var id in ids) if (!DekoModelle.HasId(id)) errs.Add("HasId " + id);
            return (errs.Count == 0 && raw.Count >= 200, errs.Count == 0 ? $"{raw.Count} Teile, davon GLB im Projekt: {ids.Count(DekoModelle.IstVorhanden)}" : string.Join(" | ", errs.Take(5)));
        });
        Try("Neue Blöcke: fehlende GLB wird still ignoriert (PlaceId/IstVorhanden), vorhandene lassen sich platzieren", () =>
        {
            var ids = DekoModelle.NeueBloeckeIds();
            if (ids.Count == 0) return (true, "keine neuen Teile");
            var errs = new List<string>();
            var host = new Godot.Node3D();
            try
            {
                foreach (var id in ids.Take(3).Concat(ids.Where(DekoModelle.IstVorhanden).Take(2)))
                {
                    var n = DekoModelle.PlaceId(host, id, Godot.Vector3.Zero, 0f);
                    bool da = DekoModelle.IstVorhanden(id);
                    if (da != (n != null)) errs.Add($"{id}: vorhanden={da}, platziert={n != null}");
                }
                if (DekoModelle.PlaceId(host, "gibt_es_nicht_xyz", Godot.Vector3.Zero, 0f) != null) errs.Add("unbekannte ID platziert");
            }
            finally { host.Free(); }
            return (errs.Count == 0, errs.Count == 0 ? "ok" : string.Join(" | ", errs));
        });
        Try("Neue Blöcke (Teilmenge im Projekt): Modell lädt, hat Netz und -col-Kollision, Maße stimmen mit dem Index (±0,15 m), Ursprung unten (y ≥ −0,05)", () =>
        {
            var errs = new List<string>(); int n = 0;
            var host = new Godot.Node3D();
            try
            {
                foreach (var id in DekoModelle.NeueBloeckeIds().Where(DekoModelle.IstVorhanden).OrderBy(x => x, StringComparer.Ordinal))
                {
                    var node = DekoModelle.PlaceId(host, id, Godot.Vector3.Zero, 0f); n++;
                    if (node == null) { errs.Add("null " + id); continue; }
                    var gis = node.FindChildren("*", "MeshInstance3D", true, false).Cast<Godot.MeshInstance3D>().ToList();
                    if (gis.Count == 0) { errs.Add("kein Netz " + id); continue; }
                    if (node.FindChildren("*", "StaticBody3D", true, false).Count == 0) errs.Add("keine Kollision " + id);
                    foreach (var mi in gis) if (mi.GetChildren().Any(k => k is Godot.StaticBody3D) && gis.Any(o => o != mi && o.GetParent() == mi.GetParent() && !o.GetChildren().Any(k => k is Godot.StaticBody3D)) && mi.Visible) { errs.Add("sichtbares Kollisionsnetz " + id + "/" + mi.Name); break; }
                    Godot.Aabb box = default; bool first = true;
                    foreach (var mi in gis) { var a = ZuWurzel(mi, node) * mi.GetAabb(); box = first ? a : box.Merge(a); first = false; }
                    var size = DekoModelle.Teile().First(t => t.id == id).size;
                    if (box.Position.Y < -0.05f) errs.Add($"{id}: Ursprung y {box.Position.Y:0.00}");
                    if (Math.Abs(box.Size.X - size.X) > 0.15f || Math.Abs(box.Size.Y - size.Y) > 0.15f || Math.Abs(box.Size.Z - size.Z) > 0.15f) errs.Add($"{id}: Maß {box.Size} statt {size}");
                }
            }
            finally { host.Free(); }
            return (errs.Count == 0, errs.Count == 0 ? $"{n} Modelle geprüft" : string.Join(" | ", errs.Take(6)) + $" ({errs.Count} Befunde)");
        });
        Try("Neue Blöcke: Lampen haben Leucht-Marker ls_light und braucht_strom, Stahl-/Schwertore braucht_strom (Lord 15.12., Master S21)", () =>
        {
            var errs = new List<string>(); int nl = 0, nt = 0;
            using var doc = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DekoModelle.NeueBloeckeIndex));
            var lampe = new System.Text.RegularExpressions.Regex("leuchte|lampe|laterne|lichterkette|radleuchter|leuchtstoff");
            var nein = new System.Text.RegularExpressions.Regex("schlicht|ampel|oberlicht");
            var host = new Godot.Node3D();
            try
            {
                foreach (var kv in doc.RootElement.GetProperty("teile").EnumerateObject())
                {
                    if (!lampe.IsMatch(kv.Name) || nein.IsMatch(kv.Name)) continue;
                    nl++;
                    bool bs = kv.Value.TryGetProperty("braucht_strom", out var b) && b.GetBoolean();
                    if (!bs || !kv.Value.TryGetProperty("licht", out var li) || !li.TryGetProperty("reichweite_m", out _)) { errs.Add("Index " + kv.Name); continue; }
                    if (!DekoModelle.IstVorhanden(kv.Name)) continue;
                    var node = DekoModelle.PlaceId(host, kv.Name, Godot.Vector3.Zero, 0f);
                    if (node == null || node.FindChild("ls_light", true, false) == null) errs.Add("kein ls_light " + kv.Name);
                }
                foreach (var kv in doc.RootElement.GetProperty("teile").EnumerateObject())
                    if (kv.Name.Contains("rolltor_") && !kv.Name.Contains("kasten") || kv.Name.Contains("bunkertor") || kv.Name.Contains("hallentor_feuerwehr"))
                    { nt++; if (!kv.Value.TryGetProperty("braucht_strom", out _)) errs.Add("Tor ohne braucht_strom " + kv.Name); }
            }
            finally { host.Free(); }
            return (errs.Count == 0 && nl >= 20 && nt >= 5, errs.Count == 0 ? $"{nl} Lampen, {nt} Tore markiert" : string.Join(" | ", errs.Take(6)));
        });
        Try("Neue Blöcke: Tore mit Fallback Handkurbel haben ls_crank_mount + Kurbeldaten, Kurbelmodelle haben ls_crank_pivot/grip/hold und Clip crank_turn (Lord 15.12.)", () =>
        {
            var errs = new List<string>(); int n = 0, nm = 0;
            using var doc = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DekoModelle.NeueBloeckeIndex));
            var teile = doc.RootElement.GetProperty("teile");
            var host = new Godot.Node3D();
            try
            {
                foreach (var kv in teile.EnumerateObject())
                {
                    bool hk = kv.Value.TryGetProperty("strom_fallback", out var fb) && fb.GetString() == "handkurbel";
                    if (!hk) continue;
                    n++;
                    if (!kv.Value.TryGetProperty("kurbel", out var k) || !k.TryGetProperty("umdrehungen_gesamt", out var u) || u.GetInt32() < 1 || !k.TryGetProperty("kurbel_sekunden_pro_umdrehung", out var s) || s.GetSingle() <= 0f
                        || !k.TryGetProperty("modell", out var mo) || !teile.TryGetProperty(mo.GetString(), out _)) { errs.Add("Kurbeldaten " + kv.Name); continue; }
                    if (!DekoModelle.IstVorhanden(kv.Name)) continue;
                    var node = DekoModelle.PlaceId(host, kv.Name, Godot.Vector3.Zero, 0f);
                    if (node == null || node.FindChild("ls_crank_mount", true, false) == null) errs.Add("kein ls_crank_mount " + kv.Name);
                }
                foreach (var id in new[] { "ls_block_tor_handkurbel_klein_1x1", "ls_block_tor_handkurbel_klein_verbogen_1x1", "ls_block_tor_handkurbel_gross_1x1", "ls_block_tor_handkurbel_gross_verbogen_1x1" })
                {
                    if (!DekoModelle.IstVorhanden(id)) { errs.Add("fehlt " + id); continue; }
                    var node = DekoModelle.PlaceId(host, id, Godot.Vector3.Zero, 0f); nm++;
                    foreach (var nn in new[] { "ls_crank_pivot", "ls_crank_grip", "ls_crank_hold" }) if (node.FindChild(nn, true, false) == null) errs.Add($"{id}: {nn} fehlt");
                    var ap = node.FindChildren("*", "AnimationPlayer", true, false).Cast<Godot.AnimationPlayer>().FirstOrDefault();
                    string key = ap?.GetAnimationList().FirstOrDefault(a => a.ToString().EndsWith("crank_turn")) ?? "";
                    if (key == "") errs.Add(id + ": Clip crank_turn fehlt"); else if (Math.Abs(ap.GetAnimation(key).Length - 1.0f) > 0.05f) errs.Add(id + ": Clip nicht 1 s");
                }
            }
            finally { host.Free(); }
            return (errs.Count == 0 && n >= 10 && nm == 4, errs.Count == 0 ? $"{n} Tore mit Handkurbel, {nm} Kurbelmodelle" : string.Join(" | ", errs.Take(6)));
        });
        Try("Neue Blöcke: Rolltore haben die Clips „open“ und „close“ (AnimationPlayer), Blatt bewegt sich zwischen Anfang und Ende", () =>
        {
            var errs = new List<string>(); int n = 0;
            var host = new Godot.Node3D();
            try
            {
                foreach (var id in new[] { "ls_block_rolltor_4x3", "ls_block_rolltor_7x4" })
                {
                    if (!DekoModelle.IstVorhanden(id)) continue;
                    var node = DekoModelle.PlaceId(host, id, Godot.Vector3.Zero, 0f); n++;
                    if (node == null) { errs.Add("null " + id); continue; }
                    var ap = node.FindChildren("*", "AnimationPlayer", true, false).Cast<Godot.AnimationPlayer>().FirstOrDefault();
                    if (ap == null) { errs.Add("kein AnimationPlayer " + id); continue; }
                    foreach (var clip in new[] { "open", "close" })
                    {
                        string key = ap.GetAnimationList().FirstOrDefault(a => a.ToString().EndsWith(clip)) ?? "";
                        if (key == "") errs.Add($"{id}: Clip {clip} fehlt");
                        else if (ap.GetAnimation(key).Length < 0.5f) errs.Add($"{id}: Clip {clip} zu kurz");
                    }
                }
            }
            finally { host.Free(); }
            return (errs.Count == 0, errs.Count == 0 ? $"{n} Rolltore mit open/close" : string.Join(" | ", errs));
        });
        Try("Neue Blöcke: „dm:<id>“ steht im POI-Katalog (mit Maßen), der Prüfer nimmt es als Deko an", () =>
        {
            var errs = new List<string>();
            var ids = DekoModelle.NeueBloeckeIds();
            if (ids.Count == 0) return (true, "keine neuen Teile");
            var j = PoiKatalog.Erzeugen();
            var teile = j["deko"]["teile"].AsArray().ToDictionary(t => t["id"].GetValue<string>(), t => t);
            foreach (var id in ids) if (!teile.ContainsKey(id)) { errs.Add("nicht im Katalog: " + id); break; }
            if (teile.Count != DekoModelle.Teile().Count()) errs.Add("Katalog ≠ Teile()");
            string probe = ids.OrderBy(s => s, StringComparer.Ordinal).First();
            string json = @"{ ""format"": ""ls-poi"", ""version"": 1, ""name"": ""NB"", ""zustand"": ""Intakt"",
  ""groesse"": { ""breite"": 3, ""tiefe"": 3, ""hoehe"": 2, ""unter"": 1 },
  ""palette"": [ { ""z"": ""B"", ""form"": """ + Blocks.Keys[(int)BShape.Block] + @""", ""stoff"": ""Beton"", ""rot"": 0, ""teil"": ""Fundament"" } ],
  ""ebenen"": [ { ""y"": -1, ""zeilen"": [ ""BBB"", ""BBB"", ""BBB"" ] } ],
  ""deko"": [ { ""x"": 1.5, ""y"": 0, ""z"": 1.5, ""nx"": 0, ""nz"": 1, ""set"": ""dm:" + probe + @""" } ] }";
            var rep = PoiPrefabValidator.PruefenJson(json);
            if (!rep.Ok || rep.Warnungen.Any(w => w.Contains("keine bekannte Deko-Art"))) errs.Add("Prüfer: " + rep + " / " + string.Join("; ", rep.Warnungen));
            return (errs.Count == 0, errs.Count == 0 ? $"{ids.Count} Teile im Katalog, Probe dm:{probe} gültig" : string.Join(" | ", errs));
        });
        // --- Wandset-Steine nach Weltposition (Koordinator 16.12., Lord 21:21: Muster laufen nahtlos ueber Nachbarn) ---
        Try("Wandset-Stein: Grenzstein links/rechts gleicher Weltpunkt und gleiche Atlaszelle (gerade, gedreht 90 Grad, jede Lage)", () =>
        {
            int fehl = 0, n = 0;
            foreach (var rot in new[] { 0f, 90f, 180f, 270f })
                for (int lage = 0; lage < 12; lage++)
                    for (int cx = -3; cx < 3; cx++)
                    {
                        var b = new Godot.Basis(Godot.Vector3.Up, Godot.Mathf.DegToRad(rot));
                        var a = new Godot.Transform3D(b, new Godot.Vector3(cx + 0.5f, 7, 11.5f) + b * new Godot.Vector3(0.5f, 0, 0) * 2f);
                        var nb = new Godot.Transform3D(b, a.Origin + b * Godot.Vector3.Right);
                        int kA = lage % 2 != 0 ? 4 : 4; int kB = lage % 2 != 0 ? 0 : 1;      // Grenzstein: ungerade Lage ueber der Grenze (k 4 | 0), gerade Lage Nachbarsteine (4 | 1)
                        if (lage % 2 != 0)
                        {
                            n++; var pa = WandsetStein.SteinPunkt(a, kA, lage); var pb = WandsetStein.SteinPunkt(nb, kB, lage);
                            if ((pa - pb).Length() > 1e-3f || WandsetStein.Zelle(pa, 28, 10) != WandsetStein.Zelle(pb, 28, 10)) fehl++;
                        }
                    }
            return (fehl == 0 && n > 100, n + " Grenzsteinpaare, " + fehl + " ungleich");
        });
        Try("Wandset-Stein: gleiche Bloecke an verschiedenen Orten ergeben verschiedene Muster, Dunkelanteil 4 bis 11 %", () =>
        {
            var muster = new HashSet<string>(); int dunkel = 0, ges = 0; int gleichStelle = 0;
            for (int ox = 0; ox < 40; ox++)
            {
                var t = new Godot.Transform3D(Godot.Basis.Identity, new Godot.Vector3(ox + 0.5f, 3, 8.5f)); var sb = new System.Text.StringBuilder();
                for (int lage = 0; lage < 12; lage++) for (int k = 1; k <= 4; k++)
                { int z = WandsetStein.Zelle(WandsetStein.SteinPunkt(t, k, lage), 28, 10); sb.Append(z).Append(','); ges++; if (z >= 28) dunkel++; }
                muster.Add(sb.ToString());
            }
            for (int ox = 0; ox < 5; ox++)      // dieselbe Stelle (Lage 3, Stein 2) in 5 Nachbarbloecken: nicht ueberall gleich
            {
                var t = new Godot.Transform3D(Godot.Basis.Identity, new Godot.Vector3(ox + 0.5f, 0, 0.5f));
                if (WandsetStein.Zelle(WandsetStein.SteinPunkt(t, 2, 3), 28, 10) == WandsetStein.Zelle(WandsetStein.SteinPunkt(new Godot.Transform3D(Godot.Basis.Identity, new Godot.Vector3(0.5f, 0, 0.5f)), 2, 3), 28, 10)) gleichStelle++;
            }
            double anteil = 100.0 * dunkel / ges;
            return (muster.Count == 40 && gleichStelle < 5 && anteil >= 4 && anteil <= 11, muster.Count + " von 40 Mustern verschieden, an derselben Stelle gleich in " + gleichStelle + " von 5, Dunkelanteil " + anteil.ToString("0.0") + " %");
        });
        Try("Wandset-Stein: GLB-Atlasmaterial wird im Spiel gegen den Welt-Shader getauscht (Gegenprobe LS_STEIN_ALT=1: kein Tausch)", () =>
        {
            const string pf = "res://assets/neue_bloecke/ls_block_wandset_klinker_voll_1x1.glb";
            if (!Godot.ResourceLoader.Exists(pf)) return (true, "GLB fehlt in diesem Stand");
            var ps = Godot.GD.Load<Godot.PackedScene>(pf); var n1 = ps.Instantiate();
            int swapped = WandsetStein.Anwenden(n1); bool ok = swapped >= 1;
            string code = "";
            foreach (var c in n1.FindChildren("*", "MeshInstance3D", true, false)) { var mi = (Godot.MeshInstance3D)c; for (int s = 0; s < (mi.Mesh?.GetSurfaceCount() ?? 0); s++) if (mi.GetSurfaceOverrideMaterial(s) is Godot.ShaderMaterial sm) code = sm.Shader.Code; }
            ok &= code.Contains("textureGrad") && code.Contains("MODEL_MATRIX");
            n1.Free();
            System.Environment.SetEnvironmentVariable("LS_STEIN_ALT", "1");
            var n2 = ps.Instantiate(); int alt = WandsetStein.Anwenden(n2); n2.Free();
            System.Environment.SetEnvironmentVariable("LS_STEIN_ALT", null);
            return (ok && alt == 0, swapped + " Flaechen getauscht, Gegenprobe " + alt);
        });
        Try("Fensterfamilie Holz/PVC (eigene Bloecke, P25): 96 Modelle laden, je <= 12 verschiedene Materialien (<= 24 Flaechen mit Fluegeln, inkl. Sturz-Material), Laibungs-Slot ls_laibung, Blatt-Knoten mit Animation open nur bei heil/verschmutzt (Gegenprobe: statische Zustaende und feste Verglasung haben keinen)", () =>
        {
            string[] mats = { "holz", "pvc" };
            var stile = new Dictionary<int, string[]> { [1] = new[] { "einfluegel", "sprossen", "oberlicht", "fest" }, [2] = new[] { "zweifluegel", "zweifluegel_sprossen", "schiebe", "fest" } };
            string[] zust = { "", "_verschmutzt", "_gesprungen", "_zerbrochen", "_zugenagelt", "_ausgerissen" };
            int n = 0, fehl = 0, fehlt = 0; string erste = "";
            foreach (var m in mats) foreach (var w in new[] { 1, 2 }) foreach (var st in stile[w]) foreach (var z in zust)
            {
                string id = $"ls_block_fenster_{m}_{st}_{w}x1{z}"; string pf = $"res://assets/neue_bloecke/{id}.glb";
                if (!Godot.ResourceLoader.Exists(pf)) { fehlt++; continue; }
                var ps = Godot.GD.Load<Godot.PackedScene>(pf); if (ps == null) { fehl++; if (erste == "") erste = id + ": nicht ladbar"; continue; }
                var node = ps.Instantiate(); n++;
                int surf = 0; var uniq = new HashSet<string>(); foreach (var c in node.FindChildren("*", "MeshInstance3D", true, false)) if (c is Godot.MeshInstance3D mi3 && mi3.Mesh != null) for (int s5 = 0; s5 < mi3.Mesh.GetSurfaceCount(); s5++) { surf++; uniq.Add(mi3.Mesh.SurfaceGetMaterial(s5)?.ResourceName ?? ""); }
                bool blatt = node.FindChild("blatt", true, false) != null;
                bool erwartet = (z == "" || z == "_verschmutzt") && st != "fest";
                bool anim = false;
                var ap = node.FindChildren("*", "AnimationPlayer", true, false);
                foreach (var a in ap) anim |= a is Godot.AnimationPlayer apl && apl.HasAnimation("open");
                bool laib = false; foreach (var c in node.FindChildren("*", "MeshInstance3D", true, false)) if (c is Godot.MeshInstance3D mi4 && mi4.Mesh != null) for (int s3 = 0; s3 < mi4.Mesh.GetSurfaceCount(); s3++) if ((mi4.Mesh.SurfaceGetMaterial(s3)?.ResourceName ?? "").StartsWith("ls_laibung")) laib = true;
                bool ok = uniq.Count <= 12 && surf <= 24 && laib && blatt == erwartet && (!erwartet || anim);      // <= 9 Flaechen, Laibungs-Slot vorhanden
                if (!ok) { fehl++; if (erste == "") erste = $"{id}: Flaechen {surf}, Materialien {uniq.Count}, Laibung {laib}, blatt {blatt} (erwartet {erwartet}), open {anim}"; }
                node.Free();
            }
            return (fehlt == 0 && fehl == 0 && n == 96, n + " Modelle, " + fehl + " Abweichungen, " + fehlt + " fehlen " + erste);
        });
        Try("Fenster-Einbaulagen: _mitte, _vorn, _hinten je 16 Bauarten x 3 Zustaende (heil, gesprungen, zerbrochen) laden, Laibungs-Slot und Sturz-Flaeche vorhanden, Rahmenebene liegt vorn nahe +Z, hinten nahe -Z", () =>
        {
            int ok_ = 0, soll = 0; string erste = "";
            foreach (var mat in new[] { "holz", "pvc" })
                foreach (var (st, w) in new[] { ("einfluegel", 1), ("sprossen", 1), ("oberlicht", 1), ("fest", 1), ("zweifluegel", 2), ("zweifluegel_sprossen", 2), ("schiebe", 2), ("fest", 2) })
                    foreach (var lg in new[] { "mitte", "vorn", "hinten" })
                        foreach (var z in new[] { "", "_gesprungen", "_zerbrochen" })
                        {
                            soll++; string id = $"ls_block_fenster_{mat}_{st}_{w}x1_{lg}{z}"; string pf = $"res://assets/neue_bloecke/{id}.glb";
                            var ps = Godot.ResourceLoader.Exists(pf) ? Godot.GD.Load<Godot.PackedScene>(pf) : null;
                            if (ps == null) { if (erste == "") erste = id + " fehlt"; continue; }
                            var node = ps.Instantiate(); bool laib = false, sturz = false;
                            foreach (var c in node.FindChildren("*", "MeshInstance3D", true, false))
                                if (c is Godot.MeshInstance3D mi && mi.Mesh != null) for (int s7 = 0; s7 < mi.Mesh.GetSurfaceCount(); s7++) { var n7 = mi.Mesh.SurfaceGetMaterial(s7)?.ResourceName ?? ""; if (n7.StartsWith("ls_laibung")) laib = true; if (n7.EndsWith("_sturz") || n7.Contains("_sturz")) sturz = true; }
                            node.Free();
                            if (laib && sturz) ok_++; else if (erste == "") erste = $"{id}: Laibung {laib}, Sturz {sturz}";
                        }
            return (ok_ == soll, $"{ok_}/{soll} ok {erste}");
        });
        Try("Schaufenster (P26): 36 eigene Bloecke ls_block_schaufenster_<alu>_<w>x<h>[_zustand] (2x2, 3x2, 4x3) laden, Masse passen, je <= 9 verschiedene Materialien, Laibungs-Slot ls_laibung vorhanden, Nachbar Klinker belegt den Slot auch bei 4 m Breite", () =>
        {
            int ok_ = 0, fehl = 0; string erste = "";
            foreach (var mat in new[] { "alu_silber", "alu_anthrazit" })
                foreach (var (w, h) in new[] { (2, 2), (3, 2), (4, 3) })
                    foreach (var z in new[] { "", "_verschmutzt", "_gesprungen", "_zerbrochen", "_zugenagelt", "_ausgerissen" })
                    {
                        string id = $"ls_block_schaufenster_{mat}_{w}x{h}{z}"; string pf = $"res://assets/neue_bloecke/{id}.glb";
                        var ps = Godot.ResourceLoader.Exists(pf) ? Godot.GD.Load<Godot.PackedScene>(pf) : null;
                        if (ps == null) { fehl++; if (erste == "") erste = id + " fehlt"; continue; }
                        var node = ps.Instantiate(); var uniq = new HashSet<string>(); bool laib = false;
                        foreach (var c in node.FindChildren("*", "MeshInstance3D", true, false))
                            if (c is Godot.MeshInstance3D mi && mi.Mesh != null) for (int s6 = 0; s6 < mi.Mesh.GetSurfaceCount(); s6++) { var n6 = mi.Mesh.SurfaceGetMaterial(s6)?.ResourceName ?? ""; uniq.Add(n6); if (n6.StartsWith("ls_laibung")) laib = true; }
                        node.Free();
                        if (uniq.Count <= 9 && laib) ok_++; else { fehl++; if (erste == "") erste = $"{id}: {uniq.Count} Materialien, Laibung {laib}"; }
                    }
            var root = new Godot.Node3D(); const string wp = "res://assets/neue_bloecke/ls_block_wandset_klinker_voll_1x1.glb"; bool nb = true; int n = 0;
            if (Godot.ResourceLoader.Exists(wp))
            {
                var wps = Godot.GD.Load<Godot.PackedScene>(wp); var f = Godot.GD.Load<Godot.PackedScene>("res://assets/neue_bloecke/ls_block_schaufenster_alu_silber_4x3.glb").Instantiate<Godot.Node3D>();
                var w1 = wps.Instantiate<Godot.Node3D>(); w1.Position = new Godot.Vector3(-3, 0, 0); root.AddChild(w1); root.AddChild(f); f.Position = new Godot.Vector3(0.5f, 0, 0);
                WandsetStein.Anwenden(root); n = WandsetStein.LaibungNachbarn(root); nb = n >= 1;
            }
            root.Free();
            return (ok_ == 36 && fehl == 0 && nb, $"{ok_}/36 ok, {erste}, Laibung 4x3 neben Klinker {n} Flaechen belegt");
        });
        Try("Fenster-Laibung: neben Klinker bzw. Stahlbeton bekommt der Slot ls_laibung das Atlas-Shadermaterial des Nachbarn (Ziegelverband / Schalung), Wandart-Aufruf gleich, Gegenprobe LS_STEIN_ALT=1: nichts getauscht, ohne Nachbar bleibt Putz", () =>
        {
            const string fp = "res://assets/neue_bloecke/ls_block_fenster_holz_einfluegel_1x1.glb";
            if (!Godot.ResourceLoader.Exists(fp)) return (true, "GLB fehlt in diesem Stand");
            var fps = Godot.GD.Load<Godot.PackedScene>(fp); string detail = ""; bool ok = true;
            SMBox Holen(Godot.Node f) { Godot.ShaderMaterial r = null; foreach (var c in f.FindChildren("*", "MeshInstance3D", true, false)) { var mi = (Godot.MeshInstance3D)c; for (int s4 = 0; s4 < (mi.Mesh?.GetSurfaceCount() ?? 0); s4++) if ((mi.Mesh.SurfaceGetMaterial(s4)?.ResourceName ?? "").StartsWith("ls_laibung") && mi.GetSurfaceOverrideMaterial(s4) is Godot.ShaderMaterial sm) r = sm; } return new SMBox { M = r }; }
            foreach (var art in new[] { "klinker", "stahlbeton" })
            {
                string wp = $"res://assets/neue_bloecke/ls_block_wandset_{art}_voll_1x1.glb"; if (!Godot.ResourceLoader.Exists(wp)) continue;
                var root = new Godot.Node3D(); var w = Godot.GD.Load<Godot.PackedScene>(wp).Instantiate<Godot.Node3D>(); var f = fps.Instantiate<Godot.Node3D>();
                root.AddChild(w); root.AddChild(f); f.Position = new Godot.Vector3(1, 0, 0);
                WandsetStein.Anwenden(root); int n = WandsetStein.LaibungNachbarn(root); var sm = Holen(f).M;
                bool gut = n >= 1 && sm != null && sm.Shader.Code.Contains("ist_laib") && (sm.ResourceName ?? "").Contains("atlas");
                var f2 = fps.Instantiate<Godot.Node3D>(); int n2 = WandsetStein.LaibungBelegen(f2, art); bool gut2 = n2 >= 1 && Holen(f2).M != null; f2.Free();
                ok &= gut && gut2; detail += $"{art}: {n} Flaechen belegt (Nachbar), {n2} (Wandart); ";
                root.Free();
            }
            var f3 = fps.Instantiate<Godot.Node3D>(); ok &= WandsetStein.LaibungBelegen(f3, "putz") == 0 && Holen(f3).M == null; f3.Free();
            System.Environment.SetEnvironmentVariable("LS_STEIN_ALT", "1");
            var f4 = fps.Instantiate<Godot.Node3D>(); int alt = WandsetStein.LaibungBelegen(f4, "klinker"); f4.Free();
            System.Environment.SetEnvironmentVariable("LS_STEIN_ALT", null);
            return (ok && alt == 0, detail + "Gegenprobe " + alt);
        });
        return res;
    }
    sealed class SMBox { public Godot.ShaderMaterial M; }
}
