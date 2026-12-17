using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.World;

/// <summary>
/// Lebender Katalog für Bots und den POI-Editor (docs/POI_PREFAB_FORMAT.md, Aufruf --poi-katalog [out.json]): alles, was ein ls-poi-Prefab benennen darf,
/// direkt aus dem Code und den Daten gelesen, damit nichts abgeschrieben veraltet: Grenzen, Formen (Blocks), Baustoffe, Teile, Beutetabellen, Deko-/Möbelmodelle
/// und der Index der Gebäudepläne in docs/poi_plaene (Titel, Werbetafeln bb_XX). Die Datei enthält bewusst keinen Zeitstempel (stabile Diffs).
/// </summary>
public static class PoiKatalog
{
    public const string FormatName = "ls-poi-katalog";
    public const int FormatVersion = 1;
    const string DekoIndex = "res://assets/deko/deko_musterhaus.json";
    const string MoebelDir = "res://assets/moebel_muster";

    /// <summary>Projektwurzel (Ordner über game/), in der docs/ liegt.</summary>
    public static string Projektwurzel() => Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), ".."));
    public static string Standardausgabe() => Path.Combine(Projektwurzel(), "docs", "poi_katalog.json");
    public static string PlanOrdner() => Path.Combine(Projektwurzel(), "docs", "poi_plaene");

    static JsonArray Strings(IEnumerable<string> l) { var a = new JsonArray(); foreach (var s in l) a.Add(s); return a; }

    /// <summary>Katalog als JSON-Baum (ohne Datei- oder Szenenzugriff außer Deko-Index, Möbelordner und Plänen; fehlt etwas, bleibt die Liste leer).</summary>
    public static JsonObject Erzeugen(string planOrdner = null)
    {
        var root = new JsonObject { ["format"] = FormatName, ["version"] = FormatVersion };
        root["grenzen"] = new JsonObject
        {
            ["MaxWidth"] = PoiPrefab.MaxWidth, ["MaxDepth"] = PoiPrefab.MaxDepth, ["MaxHeight"] = PoiPrefab.MaxHeight, ["MaxBelow"] = PoiPrefab.MaxBelow,
        };
        root["kategorien"] = Strings(Blocks.Categories);
        var cats = Blocks.Categories.ToList();
        var formen = new JsonArray();
        foreach (var d in Blocks.All)
            formen.Add(new JsonObject
            {
                ["schluessel"] = d.Key, ["name"] = d.Name, ["kategorie"] = d.Cat, ["kategorieIndex"] = cats.IndexOf(d.Cat), ["legacy"] = d.Legacy,
            });
        root["formen"] = formen;
        root["baustoffe"] = Strings(Enum.GetNames<BMat>());
        root["teile"] = Strings(Enum.GetNames<PoiBlocks.Part>());
        root["propStoffe"] = Strings(Enum.GetNames<Mat>());
        root["zustaende"] = Strings(Enum.GetNames<PoiState>());
        root["beutetabellen"] = Strings(LootData.D.Tables.Keys.OrderBy(k => k, StringComparer.Ordinal));
        root["deko"] = DekoKatalog();
        root["plaene"] = Plaene(planOrdner ?? PlanOrdner());
        return root;
    }

    static readonly JsonSerializerOptions JsonOpt = new() { WriteIndented = true, Encoder = PoiPrefab.JsonOptions.Encoder, TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver() };

    public static string ErzeugenJson(string planOrdner = null) => Erzeugen(planOrdner).ToJsonString(JsonOpt);

    /// <summary>Schreibt den Katalog (Ordner wird angelegt); gibt den vollständigen Pfad zurück.</summary>
    public static string Schreiben(string pfad = null, JsonObject katalog = null)
    {
        pfad = Path.GetFullPath(pfad ?? Standardausgabe());
        Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
        File.WriteAllText(pfad, (katalog ?? Erzeugen()).ToJsonString(JsonOpt), new System.Text.UTF8Encoding(false));
        return pfad;
    }

    /// <summary>Deko: Namen aus dem Deko-Satz (poi_namen, für Requisiten "props.name"), Einzelteile (dm:&lt;id&gt;, mit Maßen), Möbelmodelle (deko.set "m:&lt;datei&gt;") und die erlaubten Set-Vorsilben.</summary>
    static JsonObject DekoKatalog()
    {
        var namen = new List<string>();
        try
        {
            if (Godot.FileAccess.FileExists(DekoIndex))
            {
                using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DekoIndex));
                if (doc.RootElement.TryGetProperty("poi_namen", out var pn)) namen = pn.EnumerateObject().Select(p => p.Name).OrderBy(s => s, StringComparer.Ordinal).ToList();
            }
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException) { GD.PushWarning("PoiKatalog: Deko-Index nicht lesbar: " + e.Message); }
        var teile = new JsonArray();
        foreach (var (id, size) in DekoModelle.Teile().OrderBy(t => t.id, StringComparer.Ordinal))
            teile.Add(new JsonObject { ["id"] = id, ["breite"] = Math.Round(size.X, 3), ["hoehe"] = Math.Round(size.Y, 3), ["tiefe"] = Math.Round(size.Z, 3) });
        var moebel = new SortedSet<string>(StringComparer.Ordinal);
        using (var dir = DirAccess.Open(MoebelDir))
            if (dir != null)
                foreach (var f in dir.GetFiles())
                {
                    string n = f.EndsWith(".import") ? f[..^7] : f.EndsWith(".remap") ? f[..^6] : f;
                    if (n.EndsWith(".glb", StringComparison.OrdinalIgnoreCase)) moebel.Add(n[..^4]);
                }
        return new JsonObject
        {
            ["poiNamen"] = Strings(namen),
            ["teile"] = teile,
            ["moebel"] = Strings(moebel),
            ["glbBloecke"] = Strings(PoiGlb.Namen()),
            ["setArten"] = Strings(new[] { "m:<moebel>[:kippX:kippZ]", "dm:<teil-id>", "glb:<name>[:grad[:auto|intakt|beschaedigt|zerstoert|fehlt]]", "farbe:", "busch", "unkraut", "erde", "handlauf", "efeu_wand[:breite]", "baum_laub", "wrack_pkw", "moos_dach" }),
        };
    }

    /// <summary>Index von docs/poi_plaene/*.md ohne README: Datei, Titel (erste "# "-Zeile) und alle Werbetafel-Kennungen bb_XX im Text.</summary>
    public static JsonArray Plaene(string ordner)
    {
        var res = new JsonArray();
        if (!Directory.Exists(ordner)) return res;
        var bb = new Regex(@"\bbb_\d{2}\b", RegexOptions.Compiled);
        foreach (var file in Directory.GetFiles(ordner, "*.md").OrderBy(f => Path.GetFileName(f), StringComparer.Ordinal))
        {
            string name = Path.GetFileName(file);
            if (name.Equals("README.md", StringComparison.OrdinalIgnoreCase)) continue;
            string text = File.ReadAllText(file);
            string title = text.Split('\n').Select(l => l.TrimEnd('\r')).FirstOrDefault(l => l.StartsWith("# ")) is { } h ? h[2..].Trim() : null;
            res.Add(new JsonObject
            {
                ["datei"] = name, ["pfad"] = "docs/poi_plaene/" + name, ["titel"] = title,
                ["werbetafeln"] = Strings(bb.Matches(text).Select(m => m.Value).Distinct().OrderBy(s => s, StringComparer.Ordinal)),
            });
        }
        return res;
    }
}
