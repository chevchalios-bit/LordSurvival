using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LordSurvival.UI.Loading;

/// <summary>
/// Daten der Ladebildschirme (Lord 18.12.): game/data/ladebildschirm.json (eingebettet), Tipps, Lore, Ladeschritte, Kartenmotiv.
/// Neue Einträge kommen nur in die Datei. Reine Daten, ohne Godot-Knoten (testbar).
/// </summary>
public sealed class LadeDaten
{
    public sealed class Tipp
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("kategorie")] public string Kategorie { get; set; }
        [JsonPropertyName("text")] public string Text { get; set; }
    }
    public sealed class LoreText
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("text")] public string Text { get; set; }
        [JsonPropertyName("quelle")] public string Quelle { get; set; }
    }
    public sealed class Ort
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("x")] public float X { get; set; }
        [JsonPropertyName("y")] public float Y { get; set; }
        [JsonPropertyName("gross")] public bool Gross { get; set; }
    }
    public sealed class Strasse
    {
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("x")] public float X { get; set; }
        [JsonPropertyName("y")] public float Y { get; set; }
        [JsonPropertyName("grad")] public float Grad { get; set; }
    }
    public sealed class Karte
    {
        [JsonPropertyName("bild")] public string Bild { get; set; }
        [JsonPropertyName("route")] public List<float[]> Route { get; set; } = new();
        [JsonPropertyName("orte")] public List<Ort> Orte { get; set; } = new();
        [JsonPropertyName("strassen")] public List<Strasse> Strassen { get; set; } = new();
    }
    public sealed class Motiv
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("titel")] public string Titel { get; set; }
        [JsonPropertyName("bild")] public string Bild { get; set; }
    }

    [JsonPropertyName("tipp_sekunden")] public float TippSekunden { get; set; } = 8f;
    [JsonPropertyName("stempel")] public string Stempel { get; set; } = "";
    [JsonPropertyName("schritte")] public List<string> Schritte { get; set; } = new();
    [JsonPropertyName("tipps")] public List<Tipp> Tipps { get; set; } = new();
    [JsonPropertyName("lore")] public List<LoreText> Lore { get; set; } = new();
    [JsonPropertyName("motive")] public List<Motiv> Motive { get; set; } = new();
    [JsonPropertyName("karte")] public Karte KarteDaten { get; set; } = new();

    private static LadeDaten _current;
    public static LadeDaten Current => _current ??= Laden();

    public static LadeDaten Laden()
    {
        var asm = typeof(LadeDaten).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("ladebildschirm.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        return Parse(s);
    }

    public static LadeDaten Parse(System.IO.Stream s) =>
        JsonSerializer.Deserialize<LadeDaten>(s, new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });

    public IEnumerable<string> Kategorien => Tipps.Select(t => t.Kategorie).Distinct();

    /// <summary>Nächsten Index ohne Wiederholung in Folge; mit festem Zufall nachvollziehbar (Mehrkern-Regel: eigener Generator, kein gemeinsamer Zustand).</summary>
    public static int Naechster(int anzahl, int letzter, Random rng)
    {
        if (anzahl <= 1) return 0;
        int i = rng.Next(anzahl - 1);
        return i >= letzter && letzter >= 0 ? i + 1 : i;
    }

    /// <summary>Ladeschritt-Text zu einem Fortschritt 0..1.</summary>
    public string SchrittText(float fortschritt)
    {
        if (Schritte.Count == 0) return "";
        int i = (int)Math.Clamp(fortschritt * Schritte.Count, 0, Schritte.Count - 1);
        return Schritte[i];
    }
}
