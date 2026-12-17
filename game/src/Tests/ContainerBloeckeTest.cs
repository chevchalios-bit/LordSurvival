using System;
using System.Collections.Generic;
using System.Linq;

namespace LordSurvival.Tests;

/// <summary>
/// Block-Bauer 3 (Master v19 S21/S23, Lord 16.12.: alle Behälter sind Container zum Lagern und für Beute; bewegliche Fächer, Türen,
/// Schubladen nach der Knotenregel der Türen). Prüft die Einträge mit "container"/"animiert" in zugaenge_bb3.json und neue_bloecke.json:
/// Slots 1–64 mit Beutegruppe (Behälter und alles mit Tür/Klappe/Schublade braucht "container"; eine Werkbank mit nur "station" ist ohne Fach erlaubt, z. B. werkbank_rostig ohne
/// Schublade); animierte GLB haben einen AnimationPlayer mit Clips open/close, alle genannten Knoten tuer_n/schublade_n
/// existieren, Ruhelage = zu (Clip open bewegt mindestens einen Knoten weg von der Ruhelage, close bringt ihn zurück).
/// Einbindung im TestRunner: ContainerBloeckeTest.Run().
/// </summary>
public static class ContainerBloeckeTest
{
    const string Zugaenge = "res://assets/neue_bloecke/zugaenge_bb3.json";
    const string Index = "res://assets/neue_bloecke/neue_bloecke.json";

    static IEnumerable<(string id, System.Text.Json.JsonElement e)> Eintraege(List<System.Text.Json.JsonDocument> docs)
    {
        var seen = new HashSet<string>();
        foreach (var pfad in new[] { Zugaenge, Index })
        {
            if (!Godot.FileAccess.FileExists(pfad)) continue;
            var doc = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString(pfad)); docs.Add(doc);
            foreach (var kv in doc.RootElement.GetProperty("teile").EnumerateObject())
                if (seen.Add(kv.Name)) yield return (kv.Name, kv.Value);
        }
    }

    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var only = System.Environment.GetEnvironmentVariable("LS_TEST");
        if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains("ContainerBloeckeTest")) return res;
        void Try(string name, Func<(bool, string)> f)
        {
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/"))); }
        }
        Try("Container-Blöcke: Slots 1–64 mit Beutegruppe, Werkbank/Theke/Kühlmöbel/Regale als Container angemeldet", () =>
        {
            var docs = new List<System.Text.Json.JsonDocument>(); var errs = new List<string>(); int n = 0;
            try
            {
                foreach (var (id, e) in Eintraege(docs))
                {
                    // Behälterwort oder bewegliches Fach -> "container" Pflicht (Lord: Behälter = Container); nur Station reicht allein ohne Tür/Klappe/Schublade.
                    bool behaelter = new[] { "kassentheke_gerade", "kuehlschrank", "eistruhe", "ladenregal", "werkzeugwagen", "werkzeugkasten", "schrank", "kiste", "truhe", "herd", "spind", "tresor" }.Any(id.Contains)
                        || (e.TryGetProperty("animiert", out var an) && an.TryGetProperty("knoten", out var kn) && kn.EnumerateArray().Any(k => { var s = k.GetString() ?? ""; return s.StartsWith("tuer_") || s.StartsWith("klappe_") || s.StartsWith("schublade_"); }))
                        || (id.Contains("werkbank") && !e.TryGetProperty("station", out _));
                    if (!e.TryGetProperty("container", out var c)) { if (behaelter && e.TryGetProperty("quelle", out var q) && (q.GetString() ?? "").Contains("Block-Bauer 3") && !id.Contains("klappe")) errs.Add("kein Container: " + id); continue; }
                    n++;
                    int slots = c.GetProperty("slots").GetInt32();
                    if (slots < 1 || slots > 64) errs.Add($"{id}: {slots} Slots");
                    if (!c.TryGetProperty("beute", out var b) || string.IsNullOrEmpty(b.GetString())) errs.Add(id + ": Beutegruppe fehlt");
                }
            }
            finally { foreach (var d in docs) d.Dispose(); }
            if (n == 0) return (true, "keine Container-Einträge in diesem Stand");
            return (errs.Count == 0, errs.Count == 0 ? $"{n} Container geprüft" : string.Join(" | ", errs.Take(5)));
        });
        Try("Container-Blöcke: Clips open/close, Knoten tuer_n/schublade_n vorhanden, Ruhelage = zu", () =>
        {
            var docs = new List<System.Text.Json.JsonDocument>(); var errs = new List<string>(); int n = 0, fehlt = 0;
            try
            {
                foreach (var (id, e) in Eintraege(docs))
                {
                    if (!e.TryGetProperty("animiert", out var a)) continue;
                    var pfad = e.GetProperty("pfad").GetString();
                    if (!Godot.ResourceLoader.Exists(pfad)) { fehlt++; continue; }
                    using var ps = Godot.ResourceLoader.Load<Godot.PackedScene>(pfad); var szene = ps.Instantiate<Godot.Node3D>();   // Szene gleich wieder freigeben (RAM)
                    if (n % 20 == 19) { System.GC.Collect(); System.GC.WaitForPendingFinalizers(); }
                    try
                    {
                        n++;
                        var ap = szene.FindChildren("*", "AnimationPlayer", true, false).OfType<Godot.AnimationPlayer>().FirstOrDefault();
                        if (ap == null || !ap.HasAnimation("open") || !ap.HasAnimation("close")) { errs.Add(id + ": Clips open/close fehlen"); continue; }
                        var knoten = a.GetProperty("knoten").EnumerateArray().Select(k => k.GetString()).ToList();
                        var nodes = new List<Godot.Node3D>();
                        foreach (var k in knoten)
                        {
                            var nd = szene.FindChild(k, true, false) as Godot.Node3D;
                            if (nd == null) errs.Add($"{id}: Knoten {k} fehlt"); else nodes.Add(nd);
                        }
                        if (nodes.Count == 0) continue;
                        var ruhe = nodes.Select(x => x.Transform).ToList();
                        var open = ap.GetAnimation("open"); var close = ap.GetAnimation("close");
                        // Clip ohne Szenenbaum auswerten: Spuren direkt abtasten (Ende von open, Ende von close)
                        float Weg(Godot.Animation anim, double t)
                        {
                            float max = 0;
                            for (int i = 0; i < anim.GetTrackCount(); i++)
                            {
                                var typ = anim.TrackGetType(i);
                                if (typ == Godot.Animation.TrackType.Position3D)
                                {
                                    var p = anim.PositionTrackInterpolate(i, t); var nm = anim.TrackGetPath(i).ToString().Split('/').Last();
                                    var nd = nodes.FirstOrDefault(x => x.Name == nm); if (nd != null) max = Math.Max(max, p.DistanceTo(ruhe[nodes.IndexOf(nd)].Origin));
                                }
                                else if (typ == Godot.Animation.TrackType.Rotation3D)
                                {
                                    var q = anim.RotationTrackInterpolate(i, t); var nm = anim.TrackGetPath(i).ToString().Split('/').Last();
                                    var nd = nodes.FirstOrDefault(x => x.Name == nm); if (nd != null) max = Math.Max(max, q.AngleTo(ruhe[nodes.IndexOf(nd)].Basis.GetRotationQuaternion()));
                                }
                            }
                            return max;
                        }
                        float auf = Weg(open, open.Length), zuAnfang = Weg(open, 0), zuEnde = Weg(close, close.Length);
                        if (auf < 0.05f) errs.Add($"{id}: open bewegt nichts ({auf:0.000})");
                        if (zuAnfang > 0.005f || zuEnde > 0.005f) errs.Add($"{id}: Ruhelage nicht zu ({zuAnfang:0.000}/{zuEnde:0.000})");
                    }
                    finally { szene.Free(); }
                }
            }
            finally { foreach (var d in docs) d.Dispose(); }
            if (n == 0) return (true, $"keine animierten Container-GLB in diesem Stand (fehlen: {fehlt})");
            return (errs.Count == 0, errs.Count == 0 ? $"{n} animierte Container geprüft, GLB fehlt: {fehlt}" : string.Join(" | ", errs.Take(5)));
        });
        return res;
    }
}
