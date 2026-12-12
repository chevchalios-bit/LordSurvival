using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace LordSurvival.Actors;

/// <summary>
/// Tragende Ausrüstung (Master v19 S19.3): Rucksack, Weste und Taschen schalten Rasterreihen frei und erhöhen die Tragkraft.
/// Angelegte Teile liegen nicht im Gepäck. Anlegen nimmt das Teil aus dem Gepäck, Ablegen legt es zurück (nur wenn unten im Raster nichts liegt).
/// </summary>
public sealed class Gear
{
    public sealed record Piece(string Id, string Name, string Slot, int Rows, float Kg, float Mass, int Value);

    public static readonly Dictionary<string, Piece> Pieces = new();
    public static readonly Dictionary<string, string> SlotNames = new();
    /// <summary>Grundreihen ohne Ausrüstung („Anfangs nur Taschen“, Mod-Vorbild).</summary>
    public const int BaseRows = 5;
    /// <summary>Wird vom Fenster gesetzt: Zahl der belegten Rasterreihen. Ablegen scheitert, wenn danach weniger Reihen blieben als belegt sind.</summary>
    public static Func<int> RowsInUse = () => 0;

    static Gear()
    {
        var asm = typeof(Gear).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("ausruestung.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        using var doc = JsonDocument.Parse(s);
        foreach (var p in doc.RootElement.GetProperty("plaetze").EnumerateObject()) SlotNames[p.Name] = p.Value.GetString();
        foreach (var p in doc.RootElement.GetProperty("teile").EnumerateObject())
        {
            var e = p.Value;
            Pieces[p.Name] = new Piece(p.Name, e.GetProperty("name").GetString(), e.GetProperty("platz").GetString(), e.GetProperty("reihen").GetInt32(), (float)e.GetProperty("kg").GetDouble(), (float)e.GetProperty("masse").GetDouble(), e.GetProperty("wert").GetInt32());
        }
    }

    /// <summary>Grundwerte für den Handel (Regel R-H1).</summary>
    public static void AddValues(Dictionary<string, int> values) { foreach (var p in Pieces.Values) values.TryAdd(p.Id, p.Value); }

    private readonly Inventory _inv;
    private readonly Dictionary<string, string> _worn = new();
    public Gear(Inventory inv) { _inv = inv; Apply(); }

    public static bool IsGear(string id) => id != null && Pieces.ContainsKey(id);
    public string Worn(string slot) => _worn.TryGetValue(slot, out var id) ? id : null;
    public int Rows => BaseRows + _worn.Values.Sum(id => Pieces[id].Rows);

    private void Apply()
    {
        _inv.ExtraRows = _worn.Values.Sum(id => Pieces[id].Rows);
        _inv.Bonus = _worn.Values.Sum(id => Pieces[id].Kg);
    }

    /// <summary>Teil anlegen; ein altes Teil im selben Platz geht zurück ins Gepäck. null = Erfolg, sonst der Grund.</summary>
    public string Wear(string id)
    {
        if (!Pieces.TryGetValue(id, out var p)) return "Kein Ausrüstungsteil.";
        if (_inv.Count(id) <= 0) return "Nicht im Gepäck.";
        if (_worn.TryGetValue(p.Slot, out var old))
        {
            int rowsAfter = Rows - Pieces[old].Rows + p.Rows;
            if (RowsInUse() > rowsAfter) return "Erst unten im Raster Platz machen.";
            _inv.Add(old, 1);
        }
        _inv.Take(id, 1);
        _worn[p.Slot] = id;
        Apply();
        return null;
    }

    /// <summary>Teil ablegen, zurück ins Gepäck.</summary>
    public string TakeOff(string slot)
    {
        if (Worn(slot) is not { } id) return "Nichts angelegt.";
        if (RowsInUse() > Rows - Pieces[id].Rows) return "Erst unten im Raster Platz machen.";
        _worn.Remove(slot);
        _inv.Add(id, 1);
        Apply();
        return null;
    }

    public Dictionary<string, string> Export() => new(_worn);
    public void Import(Dictionary<string, string> d)
    {
        _worn.Clear();
        if (d != null) foreach (var (slot, id) in d) if (Pieces.TryGetValue(id, out var p) && p.Slot == slot) _worn[slot] = id;
        Apply();
    }
}
