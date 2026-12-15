using System;
using System.Linq;
using System.Text.Json;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Kommandozeile der POI-Werkzeuge (nach "--", wie --test): 
///   --poi-katalog [out.json]                         schreibt den Katalog (Standard ../docs/poi_katalog.json, siehe PoiKatalog)
///   --poi-export <Art> <seed> <out.lspoi.json>       exportiert das erste intakte Generator-POI dieser Art (z. B. House = Musterhaus) der Welt seed (ls-gen-3.1) als Prefab
///   --poi-pruefen &lt;datei&gt; [--bericht out.json] [--json]  prüft ein Prefab; Ausgabe kurz, Bericht als JSON-Datei oder mit --json auf der Konsole
/// Rückgabe: null = kein POI-Schalter, sonst der Exit-Code (0 gut, 1 Fehler im Prefab, 2 Aufruf/Dateifehler).
/// </summary>
public static class PoiCli
{
    public static int? Handle(string[] args)
    {
        int k = Array.IndexOf(args, "--poi-katalog");
        if (k >= 0) return Katalog(args, k);
        k = Array.IndexOf(args, "--poi-pruefen");
        if (k >= 0) return Pruefen(args, k);
        k = Array.IndexOf(args, "--poi-export");
        if (k >= 0) return Export(args, k);
        return null;
    }


    /// <summary>Exportiert das erste intakte Generator-POI der Art (House = Musterhaus) aus ls-gen-3.1 als ls-poi (Vorher-Fassung für Vergleiche).</summary>
    public static int Export(string[] args, int k)
    {
        string art = Next(args, k), seed = k + 2 < args.Length ? args[k + 2] : null, aus = k + 3 < args.Length ? args[k + 3] : null;
        if (art == null || seed == null || aus == null || seed.StartsWith("--") || aus.StartsWith("--")) { GD.PrintErr("poi-export: --poi-export <Art> <seed> <out.lspoi.json>"); return 2; }
        if (!Enum.TryParse<BuildingKind>(art, out var kind)) { GD.PrintErr("poi-export: Art unbekannt: " + art); return 2; }
        try
        {
            var st = new LordSurvival.Tools.PoiEditor.PoiEditorState();
            if (!st.ExportFromGamePoi(kind, seed)) { GD.PrintErr($"poi-export: kein intaktes {art} in Welt {seed}"); return 2; }
            var pf = st.ToPrefab();
            pf.SaveToFile(aus);
            var rep = PoiPrefabValidator.PruefenDatei(aus);
            GD.Print($"poi-export: {aus} — {(rep.Ok ? "OK" : "FEHLER")}, {rep.Fehler.Count} Fehler, {rep.Warnungen.Count} Warnungen");
            return rep.Ok ? 0 : 1;
        }
        catch (Exception e) { GD.PrintErr("poi-export: " + e.Message); return 2; }
    }

    static string Next(string[] args, int k) => k + 1 < args.Length && !args[k + 1].StartsWith("--") ? args[k + 1] : null;

    static int Katalog(string[] args, int k)
    {
        try
        {
            var j = PoiKatalog.Erzeugen();
            string pfad = PoiKatalog.Schreiben(Next(args, k), j);
            GD.Print($"poi-katalog: {pfad} — {j["formen"].AsArray().Count} Formen, {j["baustoffe"].AsArray().Count} Baustoffe, {j["teile"].AsArray().Count} Teile, " +
                     $"{j["beutetabellen"].AsArray().Count} Beutetabellen, {j["deko"]["poiNamen"].AsArray().Count} Deko-Namen, {j["deko"]["moebel"].AsArray().Count} Möbel, {j["plaene"].AsArray().Count} Pläne");
            return 0;
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            GD.PrintErr("poi-katalog: " + e.Message); return 2;
        }
    }

    static int Pruefen(string[] args, int k)
    {
        string datei = Next(args, k);
        if (datei == null) { GD.PrintErr("poi-pruefen: Datei fehlt (--poi-pruefen <datei.lspoi.json> [--bericht out.json] [--json])"); return 2; }
        int b = Array.IndexOf(args, "--bericht");
        string bericht = b >= 0 ? Next(args, b) : null;
        if (b >= 0 && bericht == null) { GD.PrintErr("poi-pruefen: --bericht braucht einen Dateinamen"); return 2; }
        if (!System.IO.File.Exists(datei)) { GD.PrintErr($"poi-pruefen: Datei nicht gefunden: {datei}"); return 2; }
        var rep = PoiPrefabValidator.PruefenDatei(datei);
        string json = rep.ToJson();
        if (bericht != null)
        {
            try { System.IO.File.WriteAllText(bericht, json, new System.Text.UTF8Encoding(false)); }
            catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException) { GD.PrintErr("poi-pruefen: Bericht nicht schreibbar: " + e.Message); return 2; }
        }
        GD.Print($"poi-pruefen: {datei}: {(rep.Ok ? "OK" : "FEHLER")} — {rep.Fehler.Count} Fehler, {rep.Warnungen.Count} Warnungen" +
                 (rep.Statistik.TryGetValue("zellen", out long z) ? $", {z} Zellen" : "") + (bericht != null ? $", Bericht {bericht}" : ""));
        foreach (var f in rep.Fehler.Take(20)) GD.Print("  Fehler: " + f);
        foreach (var w in rep.Warnungen.Take(20)) GD.Print("  Warnung: " + w);
        if (args.Contains("--json")) GD.Print(json);
        return rep.Ok ? 0 : 1;
    }
}
