using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LordSurvival.Actors;

public enum StationKind { Hand, Lagerfeuer, Werkbank }

/// <summary>Rezept (Kapitel 08): Zutaten, Station, Arbeitszeit in Spielminuten, Ergebnis, nötiges Wissen.</summary>
public sealed record Recipe(string Id, string Name, StationKind Station, (string id, int n)[] In, (string id, int n) Out, float Minutes, string Knowledge = null, string Category = "Allgemein");

/// <summary>Auftrag in der Warteschlange einer Station.</summary>
public sealed class CraftJob
{
    public string Recipe;
    public int Count;            // noch herzustellen (inklusive laufendem Stück)
    public float Done;           // Fortschritt des laufenden Stücks in Spielminuten
}

/// <summary>Aufgestellte Station oder die Hände des Spielers (gespeichert).</summary>
public sealed class StationState
{
    public StationKind Kind;
    public float X, Y, Z, Yaw;
    public List<CraftJob> Queue = new();
    public Dictionary<string, int> Output = new();
    public bool Removed;
    public const int OutputSlots = 6;
}

/// <summary>
/// Herstellung (Kapitel 08, eigene Rezepte): Handarbeit, Lagerfeuer, Werkbank. Zutaten werden beim Einreihen gebucht,
/// beim Abbrechen genau einmal zurückgegeben; fertige Stücke landen in der Ausgabe (Station) oder direkt im Gepäck (Hand).
/// Volle Ausgabe hält die Station an, ohne etwas zu verlieren. Wissen (Kapitel 07) schaltet einzelne Rezepte frei.
/// </summary>
public static class Craft
{
    public static readonly Recipe[] All =
    {
        // Handarbeit
        new("verband", "Verband", StationKind.Hand, new[] { ("stoff", 2) }, ("verband", 1), 6, null, "Arznei"),
        new("schiene", "Schiene", StationKind.Hand, new[] { ("holz", 1), ("stoff", 1) }, ("schiene", 1), 10, null, "Arznei"),
        new("keule", "Holzkeule", StationKind.Hand, new[] { ("holz", 2) }, ("keule", 1), 15, null, "Waffen"),
        new("lagerfeuer", "Lagerfeuer (aufstellbar)", StationKind.Hand, new[] { ("holz", 4), ("schrott", 1) }, ("lagerfeuer", 1), 20, null, "Stationen"),
        new("werkbank", "Werkbank (aufstellbar)", StationKind.Hand, new[] { ("holz", 8), ("schrott", 4), ("rohr", 1) }, ("werkbank", 1), 60, null, "Stationen"),
        new("naegel", "Nägel (10)", StationKind.Hand, new[] { ("schrott", 1) }, ("naegel", 10), 8, null, "Baustoffe"),
        // Lagerfeuer (Holz ist zugleich Brennstoff)
        new("abkochen", "Wasser abkochen", StationKind.Lagerfeuer, new[] { ("brunnenwasser", 1), ("holz", 1) }, ("wasser", 1), 20, null, "Versorgung"),
        new("eintopf", "Eintopf", StationKind.Lagerfeuer, new[] { ("konserve", 2), ("wasser", 1), ("holz", 1) }, ("eintopf", 1), 30, null, "Versorgung"),
        new("holzkohle", "Holzkohle", StationKind.Lagerfeuer, new[] { ("holz", 3) }, ("holzkohle", 2), 45, null, "Baustoffe"),
        // Werkbank
        new("brett", "Bretter (4)", StationKind.Werkbank, new[] { ("holz", 2) }, ("brett", 4), 10, null, "Baustoffe"),
        new("blech", "Blechplatte", StationKind.Werkbank, new[] { ("schrott", 3), ("holzkohle", 1) }, ("blech", 1), 25, null, "Baustoffe"),
        new("rohr", "Stahlrohr", StationKind.Werkbank, new[] { ("schrott", 3) }, ("rohr", 1), 20, null, "Waffen"),
        new("machete", "Machete", StationKind.Werkbank, new[] { ("blech", 1), ("holz", 1), ("stoff", 1) }, ("machete", 1), 40, null, "Waffen"),
        new("schaufel", "Schaufel", StationKind.Werkbank, new[] { ("holz", 2), ("schrott", 2) }, ("schaufel", 1), 30, null, "Werkzeug"),
        new("spitzhacke", "Spitzhacke", StationKind.Werkbank, new[] { ("holz", 2), ("schrott", 4), ("holzkohle", 1) }, ("spitzhacke", 1), 45, null, "Werkzeug"),
        new("vorschlaghammer", "Vorschlaghammer", StationKind.Werkbank, new[] { ("holz", 2), ("schrott", 6), ("holzkohle", 2) }, ("vorschlaghammer", 1), 60, "schmieden", "Werkzeug"),
        new("antibiotika", "Antibiotika", StationKind.Werkbank, new[] { ("laborbesteck", 1), ("wasser", 1), ("stoff", 1) }, ("antibiotika", 1), 90, "arznei", "Arznei"),
        new("sicherung", "Sicherung", StationKind.Werkbank, new[] { ("schrott", 1), ("blech", 1) }, ("sicherung", 1), 30, "elektrik", "Werkzeug"),
    };

    /// <summary>Wissen (Kapitel 07): Name und Quelle. Gelernt durch Lesen von Forschungsunterlagen (verbraucht) oder Übung.</summary>
    public static readonly Dictionary<string, (string name, string source)> Knowledge = new()
    {
        ["schmieden"] = ("Schmieden", "nach 5 hergestellten Werkzeugen oder Waffen an der Werkbank"),
        ["arznei"] = ("Arznei herstellen", "Forschungsunterlagen lesen"),
        ["elektrik"] = ("Elektrik", "Forschungsunterlagen lesen"),
    };

    public static Recipe Get(string id) => All.First(r => r.Id == id);
    public static string StationName(StationKind k) => k switch { StationKind.Hand => "Handarbeit", StationKind.Lagerfeuer => "Lagerfeuer", _ => "Werkbank" };

    /// <summary>Fehlende Voraussetzungen als Text, null wenn herstellbar.</summary>
    public static string Missing(Recipe r, Inventory inv, HashSet<string> known, int count = 1)
    {
        var parts = new List<string>();
        if (r.Knowledge != null && !known.Contains(r.Knowledge)) parts.Add($"Wissen „{Knowledge[r.Knowledge].name}“ ({Knowledge[r.Knowledge].source})");
        foreach (var (id, n) in r.In)
        {
            int have = inv.Count(id);
            if (have < n * count) parts.Add($"{n * count - have} × {Inventory.Defs[id].Name}");
        }
        return parts.Count == 0 ? null : "fehlt: " + string.Join(", ", parts);
    }

    /// <summary>Einreihen: Zutaten sofort aus dem Gepäck buchen.</summary>
    public static string Enqueue(StationState st, Recipe r, Inventory inv, HashSet<string> known, int count = 1)
    {
        if (r.Station != st.Kind) return "falsche Station";
        var miss = Missing(r, inv, known, count);
        if (miss != null) return miss;
        if (st.Queue.Count >= 5) return "Warteschlange voll (5)";
        foreach (var (id, n) in r.In) inv.Take(id, n * count);
        var last = st.Queue.LastOrDefault();
        if (last != null && last.Recipe == r.Id) last.Count += count;
        else st.Queue.Add(new CraftJob { Recipe = r.Id, Count = count });
        return null;
    }

    /// <summary>Abbrechen: alle noch nicht fertigen Stücke eines Auftrags zurückgeben (genau einmal).</summary>
    public static void Cancel(StationState st, int index, Inventory inv)
    {
        if (index < 0 || index >= st.Queue.Count) return;
        var job = st.Queue[index];
        var r = Get(job.Recipe);
        foreach (var (id, n) in r.In) inv.Add(id, n * job.Count);
        st.Queue.RemoveAt(index);
    }

    /// <summary>Fortschritt in Spielminuten. Hand: Ergebnis direkt ins Gepäck. Gibt fertige Stücke zurück.</summary>
    public static List<(string id, int n)> Tick(StationState st, float minutes, Inventory handInv = null)
    {
        var done = new List<(string, int)>();
        int guard = 0;
        while (minutes > 0 && st.Queue.Count > 0 && guard++ < 100)
        {
            var job = st.Queue[0];
            var r = Get(job.Recipe);
            if (st.Kind != StationKind.Hand && !st.Output.ContainsKey(r.Out.id) && st.Output.Count >= StationState.OutputSlots) break;   // Ausgabe voll
            float need = r.Minutes - job.Done;
            if (minutes < need) { job.Done += minutes; break; }
            minutes -= need;
            job.Done = 0; job.Count--;
            if (st.Kind == StationKind.Hand && handInv != null) handInv.Add(r.Out.id, r.Out.n);
            else st.Output[r.Out.id] = st.Output.GetValueOrDefault(r.Out.id) + r.Out.n;
            done.Add(r.Out);
            if (job.Count <= 0) st.Queue.RemoveAt(0);
        }
        return done;
    }

    /// <summary>Ausgabe ins Gepäck nehmen.</summary>
    public static int Collect(StationState st, Inventory inv)
    {
        int n = 0;
        foreach (var (id, k) in st.Output) { inv.Add(id, k); n += k; }
        st.Output.Clear();
        return n;
    }

    public static float Damage(Inventory inv) => inv.Count("machete") > 0 ? 42f : inv.Count("rohr") > 0 ? 34f : inv.Count("keule") > 0 ? 22f : 14f;
}
