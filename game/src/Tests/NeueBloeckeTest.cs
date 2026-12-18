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
    static int _geladen;
    /// <summary>Wie PlaceId, hält aber immer nur ein Modell: das vorige wird gelöscht, alle 40 der Szenen-Cache geleert.</summary>
    static Godot.Node3D Einzeln(Godot.Node3D host, string id, float yaw)
    {
        foreach (var k in host.GetChildren()) k.Free();
        if (++_geladen % 40 == 0) DekoModelle.CacheLeeren();
        return DekoModelle.PlaceId(host, id, Godot.Vector3.Zero, yaw);
    }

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
                // Flache Aufputz-Anbauteile (Steckdose, Lichtschalter; Fab "Outlets") messen real 1 bis 3 cm Tiefe: für sie
                // gilt für die kleinste Kante 0,005 m statt 0,02 m (die 2-cm-Grenze gilt für Vollblöcke); die beiden anderen Kanten bleiben >= 0,02 m.
                bool flachAnbau = kv.Name.StartsWith("ls_block_steckdose_") || kv.Name.StartsWith("ls_block_lichtschalter");
                float minKante = flachAnbau ? 0.005f : 0.02f;
                bool masseOk = m.Length == 3 && m.All(v => v <= 12f)
                    && (flachAnbau ? m.Count(v => v < 0.02f) <= 1 && m.All(v => v >= minKante) : m.All(v => v >= minKante));
                if (!masseOk) errs.Add("Maße " + kv.Name);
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
                var nur = (System.Environment.GetEnvironmentVariable("LS_BLOECKE") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);   // gezielt prüfen: Namensteile, spart RAM (alle Modelle = 4,7 GB)
                foreach (var id in DekoModelle.NeueBloeckeIds().Where(i => nur.Length == 0 || nur.Any(i.Contains)).Where(DekoModelle.IstVorhanden).OrderBy(x => x, StringComparer.Ordinal))
                {
                    var node = Einzeln(host, id, 0f); n++;
                    if (node == null) { errs.Add("null " + id); continue; }
                    var gis = node.FindChildren("*", "MeshInstance3D", true, false).Cast<Godot.MeshInstance3D>().ToList();
                    if (gis.Count == 0) { errs.Add("kein Netz " + id); continue; }
                    if (node.FindChildren("*", "StaticBody3D", true, false).Count == 0) errs.Add("keine Kollision " + id);
                    foreach (var mi in gis) if (mi.GetChildren().Any(k => k is Godot.StaticBody3D) && gis.Any(o => o != mi && o.GetParent() == mi.GetParent() && !o.GetChildren().Any(k => k is Godot.StaticBody3D)) && mi.Visible) { errs.Add("sichtbares Kollisionsnetz " + id + "/" + mi.Name); break; }
                    Godot.Aabb box = default; bool first = true;
                    foreach (var mi in gis) { var a = ZuWurzel(mi, node) * mi.GetAabb(); box = first ? a : box.Merge(a); first = false; }
                    var size = DekoModelle.Teile().First(t => t.id == id).size;
                    float tief = id.Contains("_luke_") || id.Contains("_schachtdeckel_") || id.EndsWith("_zerstoert", StringComparison.Ordinal) ? -0.07f : -0.05f;   // Bodeneinbauten (Rahmen) und Schutt dürfen 7 cm in den Boden
                    if (box.Position.Y < tief) errs.Add($"{id}: Ursprung y {box.Position.Y:0.00}");
                    if (Math.Abs(box.Size.X - size.X) > 0.15f || Math.Abs(box.Size.Y - size.Y) > 0.15f || Math.Abs(box.Size.Z - size.Z) > 0.15f) errs.Add($"{id}: Maß {box.Size} statt {size}");
                }
            }
            finally { host.Free(); }
            return (errs.Count == 0, errs.Count == 0 ? $"{n} Modelle geprüft" : string.Join(" | ", errs.Take(6)) + $" ({errs.Count} Befunde)");
        });
        Try("Neue Blöcke: Lage _vorn/_mitte bleibt beim Platzieren erhalten (Verschiebung in der GLB-Wurzel, mit Drehung)", () =>
        {
            var host = new Godot.Node3D(); var errs = new List<string>(); int n = 0;
            try
            {
                foreach (var vorn in DekoModelle.NeueBloeckeIds().Where(i => i.StartsWith("ls_block_schild_", StringComparison.Ordinal) && i.EndsWith("_vorn", StringComparison.Ordinal)).OrderBy(x => x, StringComparer.Ordinal).Take(6))
                {
                    var mitte = vorn[..^5] + "_mitte";
                    if (!DekoModelle.IstVorhanden(vorn) || !DekoModelle.IstVorhanden(mitte)) continue;
                    float Z(string id, float yaw)
                    {
                        var node = Einzeln(host, id, yaw); float sum = 0; int c = 0;
                        foreach (var mi in node.FindChildren("*", "MeshInstance3D", true, false).Cast<Godot.MeshInstance3D>().Where(m => m.Visible)) { var a = ZuWurzel(mi, node) * mi.GetAabb(); var mid = a.Position + a.Size / 2f; sum += yaw == 0f ? mid.Z : mid.X; c++; }
                        return sum / Math.Max(1, c);
                    }
                    n++;
                    foreach (var yaw in new[] { 0f, MathF.PI / 2f })
                        if (Z(vorn, yaw) - Z(mitte, yaw) < 0.2f) errs.Add($"{vorn} (yaw {yaw:0.0}): {Z(vorn, yaw):0.00} statt vor {Z(mitte, yaw):0.00}");
                }
            }
            finally { host.Free(); }
            return (n > 0 && errs.Count == 0, errs.Count == 0 ? $"{n} Paare geprüft" : string.Join(" | ", errs.Take(4)));
        });
        Try("Fensterglas: Scheiben eines Fensterblocks bekommen den Glas-Shader, Rahmen nicht", () =>
        {
            var host = new Godot.Node3D(); int glas = 0, fremd = 0;
            try
            {
                var node = DekoModelle.PlaceId(host, "ls_block_fenster_holz_zweifluegel_2x1_mitte", Godot.Vector3.Zero, 0f);
                if (node == null) return (false, "Block fehlt");
                foreach (var mi in node.FindChildren("*", "MeshInstance3D", true, false).Cast<Godot.MeshInstance3D>())
                    for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                    {
                        bool shader = mi.GetSurfaceOverrideMaterial(i) is Godot.ShaderMaterial m && m.Shader.ResourcePath.EndsWith("fensterglas.gdshader");
                        if (shader) { glas++; if (!(mi.Mesh.SurfaceGetMaterial(i).ResourceName ?? "").StartsWith("ls_fensterglas")) fremd++; }
                    }
            }
            finally { host.Free(); }
            return (glas >= 2 && fremd == 0, $"{glas} Scheibenflächen mit Glas-Shader, {fremd} falsche");
        });
        Try("Fensterglas: Schmutzmaske liegt einmal über der Scheibe (uv_feld aus den Meter-UVs des Modells)", () =>
        {
            var host = new Godot.Node3D(); int n = 0; var errs = new List<string>();
            try
            {
                var node = DekoModelle.PlaceId(host, "ls_block_fenster_pvc_einfluegel_1x1", Godot.Vector3.Zero, 0f);
                if (node == null) return (false, "Block fehlt");
                foreach (var mi in node.FindChildren("*", "MeshInstance3D", true, false).Cast<Godot.MeshInstance3D>())
                    for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                    {
                        if (mi.GetSurfaceOverrideMaterial(i) is not Godot.ShaderMaterial m || !m.Shader.ResourcePath.EndsWith("fensterglas.gdshader")) continue;
                        n++;
                        var f = m.GetShaderParameter("uv_feld").AsVector4();
                        // Scheibe 0,802 x 0,757 m bei planaren UVs (u um 0, v negativ)
                        if (Math.Abs(f.X + 0.401f) > 0.01f || Math.Abs(f.Y + 0.901f) > 0.01f || Math.Abs(f.Z - 0.802f) > 0.01f || Math.Abs(f.W - 0.757f) > 0.01f) errs.Add(f.ToString());
                    }
            }
            finally { host.Free(); }
            return (n > 0 && errs.Count == 0, errs.Count == 0 ? $"{n} Scheibenflächen, uv_feld passt" : string.Join(" | ", errs));
        });
        Try("Dünne Wandsets: Material ls_wandduenn_* bekommt den Welt-Shader (Holz/Wellblech, Zustand)", () =>
        {
            var errs = new List<string>();
            foreach (var (name, holz, zustand) in new[] { ("ls_wandduenn_holz_heil_t1.seite_pz", true, 0), ("ls_wandduenn_wellblech_zerstoert_t1.seite_nz", false, 3) })
            {
                // je Material eigene Textur: der Zwischenspeicher in WandsetStein.Duenn geht nach Albedo-RID (Lauf 18.12.)
                var tex = Godot.ImageTexture.CreateFromImage(Godot.Image.CreateEmpty(4, 4, false, Godot.Image.Format.Rgb8));
                var mesh = new Godot.BoxMesh { Material = new Godot.StandardMaterial3D { ResourceName = name, AlbedoTexture = tex } };
                var root = new Godot.Node3D(); var mi = new Godot.MeshInstance3D { Mesh = mesh }; root.AddChild(mi);
                WandsetStein.Anwenden(root);
                if (mi.GetSurfaceOverrideMaterial(0) is not Godot.ShaderMaterial m || !m.Shader.ResourcePath.EndsWith("wandduenn.gdshader")) errs.Add(name + " ohne Shader");
                else if (m.GetShaderParameter("holz").AsBool() != holz || m.GetShaderParameter("zustand").AsInt32() != zustand) errs.Add(name + " falsche Werte");
                root.Free();
            }
            return (errs.Count == 0, errs.Count == 0 ? "2 Materialien getauscht" : string.Join(" | ", errs));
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
                    var node = Einzeln(host, kv.Name, 0f);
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
                    var node = Einzeln(host, kv.Name, 0f);
                    if (node == null || node.FindChild("ls_crank_mount", true, false) == null) errs.Add("kein ls_crank_mount " + kv.Name);
                }
                foreach (var id in new[] { "ls_block_tor_handkurbel_klein_1x1", "ls_block_tor_handkurbel_klein_verbogen_1x1", "ls_block_tor_handkurbel_gross_1x1", "ls_block_tor_handkurbel_gross_verbogen_1x1" })
                {
                    if (!DekoModelle.IstVorhanden(id)) { errs.Add("fehlt " + id); continue; }
                    var node = Einzeln(host, id, 0f); nm++;
                    foreach (var nn in new[] { "ls_crank_pivot", "ls_crank_grip", "ls_crank_hold" }) if (node.FindChild(nn, true, false) == null) errs.Add($"{id}: {nn} fehlt");
                    var ap = node.FindChildren("*", "AnimationPlayer", true, false).Cast<Godot.AnimationPlayer>().FirstOrDefault();
                    string key = ap?.GetAnimationList().FirstOrDefault(a => a.ToString().EndsWith("crank_turn")) ?? "";
                    if (key == "") errs.Add(id + ": Clip crank_turn fehlt"); else if (Math.Abs(ap.GetAnimation(key).Length - 1.0f) > 0.05f) errs.Add(id + ": Clip nicht 1 s");
                }
            }
            finally { host.Free(); }
            return (errs.Count == 0 && n >= 10 && nm == 4, errs.Count == 0 ? $"{n} Tore mit Handkurbel, {nm} Kurbelmodelle" : string.Join(" | ", errs.Take(6)));
        });
        Try("Neue Blöcke: Flügeltore/Gaskäfig/Türen – Clip „open“/„close“ hat einen Kanal für JEDEN Flügel blatt, blatt2 … und jeder Flügel trägt seine Kollision (UNGETESTET, A1 BB2)", () =>
        {
            var errs = new List<string>(); int n = 0, fluegel2 = 0;
            var host = new Godot.Node3D();
            try
            {
                foreach (var (id, _) in DekoModelle.Teile().OrderBy(t => t.id, StringComparer.Ordinal))
                {
                    if (!System.Text.RegularExpressions.Regex.IsMatch(id, "tor|gaskaefig|zaun|tuer|luke|schachtdeckel")) continue;
                    var node = Einzeln(host, id, 0f);
                    var ap = node?.FindChildren("*", "AnimationPlayer", true, false).OfType<Godot.AnimationPlayer>().FirstOrDefault();
                    if (ap == null || !ap.HasAnimation("open")) continue;
                    n++;
                    // Flügelknoten: blatt, blatt2 … (Block-Bauer) sowie Fluegel, Fluegel2 … und tuer_1, tuer_2 … (Container-Konvention BB3); eng gehalten, kein Freibrief für andere Namen
                    var fluegelName = new System.Text.RegularExpressions.Regex("^(blatt[0-9]*|Fluegel[0-9]*|tuer_[0-9]+)$");
                    var alle = node.FindChildren("*", "Node3D", true, false).OfType<Godot.Node3D>().Where(x => fluegelName.IsMatch(x.Name.ToString())).ToList();
                    var fl = alle.Where(x => x.GetChildCount() > 0 && x is not Godot.MeshInstance3D).ToList();
                    if (fl.Count == 0) fl = alle;
                    if (fl.Count == 0) { errs.Add(id + ": kein Knoten blatt*/Fluegel*/tuer_<n>"); continue; }
                    if (fl.Count > 1) fluegel2++;
                    foreach (var clip in new[] { "open", "close" })
                    {
                        if (!ap.HasAnimation(clip)) { errs.Add($"{id}: Clip {clip} fehlt"); continue; }
                        var an = ap.GetAnimation(clip);
                        var spuren = new HashSet<string>();
                        for (int i = 0; i < an.GetTrackCount(); i++) spuren.Add(an.TrackGetPath(i).ToString().Split(':')[0].Split('/').Last());
                        foreach (var f in fl.Select(x => x.Name.ToString()).Distinct()) if (!spuren.Contains(f)) errs.Add($"{id}: Clip {clip} ohne Kanal für {f}");
                    }
                    foreach (var f in fl) if (f.FindChildren("*", "StaticBody3D", true, false).Count == 0 && !(f.GetParent() is Godot.Node3D pp && pp.GetChildren().OfType<Godot.StaticBody3D>().Any()))
                        errs.Add($"{id}: Flügel {f.Name} ohne Kollision");
                }
            }
            finally { host.Free(); }
            return (errs.Count == 0, errs.Count == 0 ? $"{n} animierte Tore/Türen, davon {fluegel2} mit zweitem Flügel: alle Flügel mit Kanal und Kollision" : string.Join(" | ", errs.Take(6)));
        });
        Try("Maschendraht: Fern-Schleier-Shader nur bei extras alpha_ferne oder Alpha-Material mit „draht“/„geflecht“; deckendes „draht“-Material und Laub bleiben (UNGETESTET, Paket 3b)", () =>
        {
            var a = new Godot.StandardMaterial3D { ResourceName = "ls_maschendraht_zink", Transparency = Godot.BaseMaterial3D.TransparencyEnum.AlphaScissor };      // Scissor mit Alpha + Name
            var b = new Godot.StandardMaterial3D { ResourceName = "laub", Transparency = Godot.BaseMaterial3D.TransparencyEnum.AlphaScissor };                      // Laub: bleibt Scissor
            var c = new Godot.StandardMaterial3D { ResourceName = "x", Transparency = Godot.BaseMaterial3D.TransparencyEnum.AlphaScissor };                          // Scissor + extras alpha_ferne
            c.SetMeta("extras", new Godot.Collections.Dictionary { ["alpha_ferne"] = "alpha_to_coverage" });
            var d = new Godot.StandardMaterial3D { ResourceName = "ls_zhm_draht", Transparency = Godot.BaseMaterial3D.TransparencyEnum.Disabled };                   // deckender Hof-Metallzaun: Gegenfall
            var root = new Godot.Node3D();
            var meshes = new List<Godot.Mesh>();
            foreach (var mat in new[] { a, b, c, d }) { var mi = new Godot.MeshInstance3D { Mesh = new Godot.BoxMesh() }; mi.Mesh.SurfaceSetMaterial(0, mat); root.AddChild(mi); meshes.Add(mi.Mesh); }
            DekoModelle.DrahtAlphaFerne(root);
            var S = Godot.BaseMaterial3D.TransparencyEnum.AlphaScissor; var X = Godot.BaseMaterial3D.TransparencyEnum.Disabled;
            bool ok = meshes[0].SurfaceGetMaterial(0) is Godot.ShaderMaterial sa && sa.Shader != null && sa.Shader.ResourcePath.EndsWith("draht_ferne.gdshader")
                && meshes[2].SurfaceGetMaterial(0) is Godot.ShaderMaterial
                && meshes[1].SurfaceGetMaterial(0) is Godot.StandardMaterial3D sb && sb.Transparency == S
                && meshes[3].SurfaceGetMaterial(0) is Godot.StandardMaterial3D sd && sd.Transparency == X;
            root.Free();
            return (ok, ok ? "Scissor+Name und extras auf Fern-Schleier-Shader, Laub Scissor, deckendes ls_zhm_draht unverändert" : "Zuordnung der Drahtmaterialien falsch");
        });
        Try("Variantenmuster: Wahl deterministisch, bei 4 Varianten über 32×32 Zellen jede ≥ 15 %, ohne „varianten“ bleibt der Hauptpfad (UNGETESTET, Master v19 Kap. 13d)", () =>
        {
            var zaehl = new int[4]; bool stabil = true;
            foreach (var (ox, oz) in new[] { (0, 0), (100, -50), (-320, 777) })
            {
                var z4 = new int[4];
                for (int i = 0; i < 32; i++) for (int k = 0; k < 32; k++)
                {
                    var zelle = new Godot.Vector3(ox + i + 0.5f, 0f, oz + k + 0.5f);
                    int w = WandsetStein.VariantenIndex(zelle, 4);
                    if (w < 0 || w > 3 || w != WandsetStein.VariantenIndex(zelle, 4)) stabil = false; else z4[w]++;
                }
                for (int v = 0; v < 4; v++) zaehl[v] += z4[v];
                for (int v = 0; v < 4; v++) if (z4[v] < 0.15 * 1024) return (false, $"Variante {v} nur {z4[v]} von 1024 bei Gitter ({ox},{oz})");
            }
            bool eins = WandsetStein.VariantenIndex(new Godot.Vector3(3f, 0f, 4f), 1) == 0;
            bool hauptpfad = DekoModelle.PfadFuer("__ohne_varianten__", "res://x.glb", Godot.Vector3.Zero) == "res://x.glb";
            return (stabil && eins && hauptpfad, stabil && eins && hauptpfad ? $"alle 4 Varianten je ≥ 15 % ({string.Join("/", zaehl)} von 3072), Wahl stabil, Eintrag ohne Feld = Hauptpfad" : $"stabil {stabil}, n=1 {eins}, Hauptpfad {hauptpfad}");
        });
        Try("Variantenmuster: alle Pfade im Index „varianten“ existieren (nur geprüft, wenn die GLB schon im Projekt liegen; vor dem Generatorlauf kein Fehler)", () =>
        {
            var fehlt = new List<string>(); int ids = 0, da = 0, summe = 0;
            foreach (var id in DekoModelle.NeueBloeckeIds())
            {
                var v = DekoModelle.VariantenPfade(id); if (v.Count == 0) continue;
                ids++; var vorhanden = v.Count(p => Godot.ResourceLoader.Exists(p)); summe += v.Count; da += vorhanden;
                if (vorhanden != 0 && vorhanden != v.Count) fehlt.Add($"{id}: {v.Count - vorhanden} von {v.Count} fehlen");   // teilweise = Fehler; keine = noch nicht erzeugt
            }
            return (fehlt.Count == 0, fehlt.Count == 0 ? $"{ids} IDs mit Varianten, {da} von {summe} GLB im Projekt (0 = noch nicht erzeugt)" : string.Join(" | ", fehlt.Take(6)));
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
                    var node = Einzeln(host, id, 0f); n++;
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
        // Fenster/Schaufenster/Sturz im 1-m-Raster (Lord 16.12.): der Block ist die Oeffnung.
        static (Godot.Vector3 Lo, Godot.Vector3 Hi, int Flaechen, int Materialien, bool Laibung) Vermiss(Godot.Node root)
        {
            var lo = new Godot.Vector3(9e9f, 9e9f, 9e9f); var hi = -lo; int surf = 0; bool laib = false; var uniq = new HashSet<string>();
            foreach (var c in root.FindChildren("*", "MeshInstance3D", true, false))
            {
                var mi = (Godot.MeshInstance3D)c; if (mi.Mesh == null) continue;
                var t = mi.Transform; for (var par = mi.GetParent(); par is Godot.Node3D n3 && par != root; par = par.GetParent()) t = n3.Transform * t;
                var box = t * mi.Mesh.GetAabb(); lo = lo.Min(box.Position); hi = hi.Max(box.End);
                for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++) { surf++; var name = mi.Mesh.SurfaceGetMaterial(s)?.ResourceName ?? ""; uniq.Add(name); if (name.StartsWith("ls_laibung")) laib = true; }
            }
            return (lo, hi, surf, uniq.Count, laib);
        }
        static bool ImRaster((Godot.Vector3 Lo, Godot.Vector3 Hi, int Flaechen, int Materialien, bool Laibung) v, int w, int h) =>
            Godot.Mathf.Abs(v.Lo.X + w / 2f) < 0.002f && Godot.Mathf.Abs(v.Hi.X - w / 2f) < 0.002f && v.Lo.Y > -0.002f && Godot.Mathf.Abs(v.Hi.Y - h) < 0.002f
            && v.Lo.Z > -0.531f && v.Hi.Z < 0.551f;
        Try("Fenster Holz/PVC im 1-m-Raster (P25): 1x1 und 2x1 in 6 Zustaenden, alle Groessen (1x1 bis 4x3) je Einbaulage; Block genau w x h Zellen (Sohlbank aussen hoechstens 5 cm vor), Innenfutter-Slot vorhanden (ausser hinten buendig), Blatt mit Animation open nur bei heil und nicht fest", () =>
        {
            var stile = new[] { (1, 1, new[] { "einfluegel", "sprossen", "oberlicht", "fest" }), (2, 1, new[] { "zweifluegel", "zweifluegel_sprossen", "schiebe", "fest" }),
                                (1, 2, new[] { "einfluegel", "sprossen", "oberlicht", "fest" }), (2, 2, new[] { "zweifluegel", "zweifluegel_sprossen", "fest" }),
                                (3, 1, new[] { "band", "band_sprossen" }), (1, 3, new[] { "band", "band_sprossen" }), (3, 2, new[] { "band", "band_sprossen" }), (3, 3, new[] { "band", "band_sprossen" }), (4, 3, new[] { "band", "band_sprossen" }) };
            int n = 0, soll = 0; string erste = "";
            foreach (var mat in new[] { "holz", "pvc" }) foreach (var (w, h, namen) in stile) foreach (var st in namen)
                foreach (var lg in new[] { "", "_mitte", "_vorn", "_hinten" }) foreach (var z in new[] { "", "_verschmutzt", "_gesprungen", "_zerbrochen", "_zugenagelt", "_ausgerissen" })
                {
                    if (lg == "" && (h > 1 || w > 2)) continue;
                    if (lg != "" && z != "" && z != "_gesprungen" && z != "_zerbrochen") continue;
                    soll++; string id = $"ls_block_fenster_{mat}_{st}_{w}x{h}{lg}{z}"; string pf = $"res://assets/neue_bloecke/{id}.glb";
                    var ps = Godot.ResourceLoader.Exists(pf) ? Godot.GD.Load<Godot.PackedScene>(pf) : null;
                    if (ps == null) { if (erste == "") erste = id + " fehlt"; continue; }
                    var node = ps.Instantiate(); var v = Vermiss(node);
                    bool erwartet = (z == "" || z == "_verschmutzt") && st != "fest" && !st.StartsWith("band"), blatt = node.FindChild("blatt", true, false) != null;
                    bool ok = (lg == "_hinten" || v.Laibung) && v.Flaechen <= 24 && v.Materialien <= 14 && blatt == erwartet;
                    if (z == "" || z == "_gesprungen") ok &= ImRaster(v, w, h);      // lose Scherben/Bretter duerfen ueberstehen
                    if (ok) n++; else if (erste == "") erste = $"{id}: {v.Lo}..{v.Hi}, Flaechen {v.Flaechen}, Laibung {v.Laibung}, blatt {blatt}";
                    node.Free();
                }
            return (n == soll && soll == 546, $"{n}/{soll} {erste}");
        });
        Try("Schaufenster im 1-m-Raster (P26): 2x2, 3x2, 3x3, 4x3, 5x3 genau w x h Zellen, je <= 11 Materialien, Innenfutter-Slot; Einbaulagen vorn nahe +Z, hinten nahe -Z", () =>
        {
            int n = 0, soll = 0; string erste = "";
            foreach (var mat in new[] { "alu_silber", "alu_anthrazit" }) foreach (var (w, h) in new[] { (2, 2), (3, 2), (3, 3), (4, 3), (5, 3) }) foreach (var lg in new[] { "_mitte", "_vorn", "_hinten" })
            {
                soll++; string id = $"ls_block_schaufenster_{mat}_{w}x{h}{lg}"; string pf = $"res://assets/neue_bloecke/{id}.glb";
                var ps = Godot.ResourceLoader.Exists(pf) ? Godot.GD.Load<Godot.PackedScene>(pf) : null;
                if (ps == null) { if (erste == "") erste = id + " fehlt"; continue; }
                var node = ps.Instantiate(); var v = Vermiss(node); node.Free();
                if ((lg == "_hinten" || v.Laibung) && v.Materialien <= 11 && ImRaster(v, w, h)) n++; else if (erste == "") erste = $"{id}: {v.Lo}..{v.Hi}, {v.Materialien} Materialien";
            }
            return (n == soll, $"{n}/{soll} {erste}");
        });
        Try("Sturzblock 1 bis 5 breit: genau w x 1 x 1 m, Slot ls_laibung, neben Klinker belegt ihn der Lader", () =>
        {
            int n = 0; string erste = "";
            for (int w = 1; w <= 5; w++)
            {
                string pf = $"res://assets/neue_bloecke/ls_block_sturz_{w}x1.glb"; var ps = Godot.ResourceLoader.Exists(pf) ? Godot.GD.Load<Godot.PackedScene>(pf) : null;
                if (ps == null) { if (erste == "") erste = pf + " fehlt"; continue; }
                var node = ps.Instantiate(); var v = Vermiss(node);
                if (v.Laibung && ImRaster(v, w, 1) && WandsetStein.LaibungBelegen(node, "klinker") >= 1) n++; else if (erste == "") erste = $"{pf}: {v.Lo}..{v.Hi}";
                node.Free();
            }
            return (n == 5, $"{n}/5 {erste}");
        });
        Try("Sturz-Laibung: neben Klinker bzw. Stahlbeton bekommt der Slot ls_laibung das Atlas-Shadermaterial des Nachbarn (Ziegelverband / Schalung), Wandart-Aufruf gleich, Gegenprobe LS_STEIN_ALT=1: nichts getauscht, ohne Nachbar bleibt Putz", () =>
        {
            const string fp = "res://assets/neue_bloecke/ls_block_sturz_1x1.glb";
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
                if (art == "klinker")     // Schmutzfahnen auf Klinker nur mit Marker ls_fahnen (p46, Master v19 04d)
                {
                    var mr = new Godot.Node3D(); var mw = Godot.GD.Load<Godot.PackedScene>(wp).Instantiate<Godot.Node3D>(); var mf = fps.Instantiate<Godot.Node3D>();
                    mf.AddChild(new Godot.Node3D { Name = "ls_fahnen" }); mr.AddChild(mw); mr.AddChild(mf); mf.Position = new Godot.Vector3(1, 0, 0);
                    WandsetStein.Anwenden(mr); WandsetStein.LaibungNachbarn(mr);
                    bool ohne = !f.HasNode("Fahne0"), mit = mf.HasNode("Fahne0") && mf.HasNode("Fahne1");
                    ok &= ohne && mit; detail += $"Klinker-Fahnen ohne Marker keine: {ohne}, mit Marker: {mit}; ";
                    mr.Free();
                }
                root.Free();
            }
            var f3 = fps.Instantiate<Godot.Node3D>(); ok &= WandsetStein.LaibungBelegen(f3, "putz") == 0 && Holen(f3).M == null; f3.Free();
            System.Environment.SetEnvironmentVariable("LS_STEIN_ALT", "1");
            var f4 = fps.Instantiate<Godot.Node3D>(); int alt = WandsetStein.LaibungBelegen(f4, "klinker"); f4.Free();
            System.Environment.SetEnvironmentVariable("LS_STEIN_ALT", null);
            return (ok && alt == 0, detail + "Gegenprobe " + alt);
        });
        Try("Klinker-Rueckseite: Atlasmaterial hat den Innenputz-Scan (Gegenprobe LS_PUTZ_ALT=1: ohne)", () =>
        {
            const string wp = "res://assets/neue_bloecke/ls_block_wandset_klinker_voll_1x1.glb";
            if (!Godot.ResourceLoader.Exists(wp) || !Godot.ResourceLoader.Exists("res://assets/materials/innenputz/innenputz_cc0_diff.jpg")) return (true, "Dateien fehlen in diesem Stand");
            var w = Godot.GD.Load<Godot.PackedScene>(wp).Instantiate<Godot.Node3D>(); WandsetStein.Anwenden(w);
            int mit = 0, atlas = 0;
            foreach (var c in w.FindChildren("*", "MeshInstance3D", true, false))
            {
                var mi = (Godot.MeshInstance3D)c;
                for (int s = 0; s < (mi.Mesh?.GetSurfaceCount() ?? 0); s++)
                    if (mi.GetSurfaceOverrideMaterial(s) is Godot.ShaderMaterial sm && (sm.ResourceName ?? "").StartsWith("ls_wandset_atlas")) { atlas++; if (sm.GetShaderParameter("ip_scan").AsBool()) mit++; }
            }
            w.Free();
            bool alt = System.Environment.GetEnvironmentVariable("LS_PUTZ_ALT") == "1";
            return (atlas > 0 && mit == (alt ? 0 : atlas), $"{mit}/{atlas} Atlasflaechen mit Innenputz-Scan");
        });
        Try("Beton-Merkmale: beide Welt-Shader übersetzen mit beton_merkmale (Gegenprobe: Shader mit Fehler liefert keine Uniforms)", () =>
        {
            int Zahl(Godot.Shader sh) => sh.GetShaderUniformList().Count;
            var sicht = Godot.GD.Load<Godot.Shader>("res://assets/materials/beton_sicht.gdshader");
            var stein = Godot.GD.Load<Godot.Shader>("res://assets/materials/wandset_stein.gdshader");
            var kaputt = new Godot.Shader { Code = "shader_type spatial;\n#include \"res://assets/materials/beton_merkmale.gdshaderinc\"\nuniform float a;\nvoid fragment() { ALBEDO = vec3(bm_gibt_es_nicht(a)); }" };
            int n1 = Zahl(sicht), n2 = Zahl(stein), n0 = Zahl(kaputt);
            bool ein = sicht.Code.Contains("beton_merkmale") && stein.Code.Contains("beton_merkmale") && sicht.Code.Contains("bm_sockel") && stein.Code.Contains("bm_sockel");
            return (n1 > 0 && n2 > 0 && n0 == 0 && ein, $"Uniforms Sichtbeton {n1}, Wandset-Stein {n2}, Gegenprobe {n0}");
        });
        Try("Beton-Sockel: platzierter Block bekommt die Geländehöhe an seinem Standort, nicht am Ursprung", () =>
        {
            var alt = WandsetStein.BodenHoehe; var host = new Godot.Node3D { Position = new Godot.Vector3(10, 0, 0) };
            try
            {
                WandsetStein.BodenHoehe = (x, z) => x * 0.5f + z;
                var node = DekoModelle.PlaceId(host, "ls_block_wandset_beton_voll_1x1", new Godot.Vector3(4, 0, 3), 0f);
                if (node == null) return (false, "Block fehlt");
                var werte = node.FindChildren("*", "MeshInstance3D", true, false).Cast<Godot.MeshInstance3D>()
                    .Where(mi => Enumerable.Range(0, mi.Mesh?.GetSurfaceCount() ?? 0).Any(i => mi.GetSurfaceOverrideMaterial(i) is Godot.ShaderMaterial))
                    .Select(mi => mi.GetInstanceShaderParameter("sockel_y").AsSingle()).ToList();
                return (werte.Count > 0 && werte.All(w => Math.Abs(w - 10f) < 0.01f), $"{werte.Count} Netze, sockel_y {string.Join("/", werte.Distinct())} (erwartet 10)");
            }
            finally { WandsetStein.BodenHoehe = alt; host.Free(); }
        });
        return res;
    }
    sealed class SMBox { public Godot.ShaderMaterial M; }
}
