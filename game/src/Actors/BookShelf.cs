using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LordSurvival.Actors;

/// <summary>
/// Buchserien nach Undead Legacy (progression.xml, 19 Serien mit je 7 Bänden und einem Abschluss): Lesen schaltet die Wirkung dauerhaft frei,
/// der Abschluss wirkt erst, wenn alle 7 Bände gelesen sind. Daten: game/data/buchserien.json. Bände als Gegenstände und Beute folgen.
/// </summary>
public sealed class BookShelf
{
    public sealed class Effect
    {
        [JsonPropertyName("wirkung")] public string Name { get; set; } = "";
        [JsonPropertyName("art")] public string Op { get; set; } = "";
        [JsonPropertyName("wert")] public float Value { get; set; }
        [JsonPropertyName("tags")] public string Tags { get; set; } = "";
    }
    public sealed class Book
    {
        [JsonPropertyName("id")] public string Id { get; set; } = "";
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("effekte")] public List<Effect> Effects { get; set; } = new();
        [JsonPropertyName("komplett")] public bool Complete { get; set; }
    }
    public sealed class Series
    {
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("buecher")] public List<Book> Books { get; set; } = new();
        public int Parts => Books.Count(b => !b.Complete);
    }
    public sealed class Doc { [JsonPropertyName("serien")] public Dictionary<string, Series> Series { get; set; } = new(); }

    private static Doc _doc;
    public static Doc D => _doc ??= Load();
    private static Doc Load()
    {
        var asm = typeof(BookShelf).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("buchserien.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        return JsonSerializer.Deserialize<Doc>(s);
    }

    /// <summary>Gegenstände der Bände (nicht der Abschluss: er wird nach dem siebten Band automatisch freigeschaltet).</summary>
    public static void AddDefs(Dictionary<string, ItemDef> defs)
    {
        foreach (var s in D.Series.Values) foreach (var b in s.Books)
            if (!b.Complete) defs.TryAdd(b.Id, new ItemDef(b.Id, b.Name, 0.3f, "Buch: benutzen zum Lesen, die Wirkung gilt danach dauerhaft"));
    }
    public static void AddValues(Dictionary<string, int> values)
    {
        foreach (var s in D.Series.Values) foreach (var b in s.Books) if (!b.Complete) values.TryAdd(b.Id, 60);
    }

    public readonly HashSet<string> Read = new();
    public bool Dirty = true;

    public static (string series, Book book)? Find(string id)
    {
        foreach (var (k, s) in D.Series) foreach (var b in s.Books) if (b.Id == id) return (k, b);
        return null;
    }

    /// <summary>Gelesene Bände einer Serie ohne den Abschluss.</summary>
    public int Have(string series) => D.Series.TryGetValue(series, out var s) ? s.Books.Count(b => !b.Complete && Read.Contains(b.Id)) : 0;
    public bool SeriesDone(string series) => D.Series.TryGetValue(series, out var s) && Have(series) >= s.Parts;

    /// <summary>Buch lesen. Gibt false zurück, wenn unbekannt oder schon gelesen; der Abschluss ist erst nach allen Bänden lesbar.</summary>
    public bool ReadBook(string id)
    {
        var f = Find(id); if (f == null || Read.Contains(id)) return false;
        if (f.Value.book.Complete && !SeriesDone(f.Value.series)) return false;
        Read.Add(id); Dirty = true;
        if (!f.Value.book.Complete && SeriesDone(f.Value.series)) Read.Add(D.Series[f.Value.series].Books.First(b => b.Complete).Id);   // siebter Band schaltet den Abschluss frei
        return true;
    }

    /// <summary>Summe einer Wirkung aus allen gelesenen Bänden (z. B. "NoiseMultiplier"), ohne Tag-Filter.</summary>
    public float Sum(string effect, string tag = "")
    {
        float sum = 0f;
        foreach (var s in D.Series.Values) foreach (var b in s.Books)
            if (Read.Contains(b.Id)) foreach (var e in b.Effects) if (e.Name == effect && (tag == "" ? e.Tags == "" : e.Tags.Split(',').Contains(tag))) sum += e.Value;
        return sum;
    }
}
