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
        return res;
    }
}
