using System;
using System.Collections.Generic;
using System.Linq;
using LordSurvival.Core;

namespace LordSurvival.Actors;

public sealed record ItemDef(string Id, string Name, float Mass, string Use);

/// <summary>Einzelstück eines haltbaren Gegenstands (Werkzeug, Waffe): Qualität 1–6 und Zustand 0–1 (Kapitel 06/08).</summary>
public sealed class Durable
{
    public int Q = 2;
    public float Cond = 1f;
}

/// <summary>Inventar mit Masse je Stapel und Tragfähigkeit (Kapitel 06, UL-Profil: Masse statt Plätze).</summary>
public sealed class Inventory
{
    public static readonly Dictionary<string, ItemDef> Defs = new()
    {
        ["konserve"] = new("konserve", "Konserve", 0.45f, "Hunger +35"),
        ["wasser"] = new("wasser", "Wasserflasche", 0.6f, "Durst +40"),
        ["brunnenwasser"] = new("brunnenwasser", "Brunnenwasser", 0.6f, "Durst +30, Ruhrgefahr"),
        ["teichwasser"] = new("teichwasser", "Teichwasser", 0.6f, "Durst +25, hohe Ruhrgefahr, abkochen"),
        ["leere_flasche"] = new("leere_flasche", "Leere Flasche", 0.15f, "an Teich oder Weiher füllen"),
        ["verband"] = new("verband", "Verband", 0.1f, "stoppt Blutung, +8 Gesundheit"),
        ["schiene"] = new("schiene", "Schiene", 0.4f, "behandelt Bruch und Verstauchung"),
        ["stoff"] = new("stoff", "Stoff", 0.2f, "Werkstoff"),
        ["schrott"] = new("schrott", "Schrott", 1.5f, "Werkstoff"),
        ["holz"] = new("holz", "Holz", 1.0f, "Werkstoff"),
        ["rohr"] = new("rohr", "Stahlrohr", 1.6f, "Nahkampfwaffe"),
        ["vorschlaghammer"] = new("vorschlaghammer", "Vorschlaghammer", 4.5f, "Werkzeug: Wände, Türen und Decken einschlagen"),
        ["spitzhacke"] = new("spitzhacke", "Spitzhacke", 3.2f, "Werkzeug: Graben, Mauerwerk"),
        ["axt"] = new("axt", "Axt", 2.2f, "Werkzeug: Bäume fällen, Holz abbauen"),
        ["schaufel"] = new("schaufel", "Schaufel", 2.2f, "Werkzeug: Graben"),
        ["sicherung"] = new("sicherung", "Sicherung", 0.1f, "Ersatzteil für Stromverteiler"),
        ["schatzkarte"] = new("schatzkarte", "Schatzkarte", 0.01f, "zeigt ein Versteck"),
        ["antibiotika"] = new("antibiotika", "Antibiotika", 0.05f, "gegen Infektion"),
        ["forschungsakte"] = new("forschungsakte", "Forschungsunterlagen", 0.3f, "seltene Aufzeichnungen aus einer Forschungsanlage"),
        ["laborbesteck"] = new("laborbesteck", "Laborbesteck", 0.6f, "Werkstoff, Arznei herstellen (später)"),
        ["auftragsgut"] = new("auftragsgut", "Auftragsgut", 2.5f, "gehört jemandem am Aushang"),
        ["marken"] = new("marken", "Tauschmarken", 0.004f, "Währung der Handelsposten"),
        ["keule"] = new("keule", "Holzkeule", 1.4f, "Nahkampfwaffe, schwach"),
        ["machete"] = new("machete", "Machete", 0.9f, "Nahkampfwaffe, stark"),
        ["naegel"] = new("naegel", "Nägel", 0.01f, "Baustoff"),
        ["brett"] = new("brett", "Brett", 0.6f, "Baustoff"),
        ["blech"] = new("blech", "Blechplatte", 2.0f, "Baustoff, Werkstoff"),
        ["holzkohle"] = new("holzkohle", "Holzkohle", 0.3f, "Brennstoff für Schmiedearbeiten"),
        ["eintopf"] = new("eintopf", "Eintopf", 0.8f, "Hunger +60, Durst +15"),
        ["lagerfeuer"] = new("lagerfeuer", "Lagerfeuer (Bausatz)", 4.0f, "im Rucksack aufstellen"),
        ["werkbank"] = new("werkbank", "Werkbank (Bausatz)", 14.0f, "im Rucksack aufstellen"),
        ["schmiede"] = new("schmiede", "Schmiede (Bausatz)", 22.0f, "im Rucksack aufstellen"),
        ["chemiestation"] = new("chemiestation", "Chemiestation (Bausatz)", 12.0f, "im Rucksack aufstellen"),
        ["betonmischer"] = new("betonmischer", "Betonmischer (Bausatz)", 20.0f, "im Rucksack aufstellen"),
        ["kamin"] = new("kamin", "Kamin (Bausatz)", 24.0f, "im Rucksack aufstellen, rastet in eine Kaminöffnung ein"),
        ["schlafsack"] = new("schlafsack", "Schlafsack", 1.8f, "auslegen: Bettplatz für den Wiedereinstieg"),
        ["lagerkiste"] = new("lagerkiste", "Lagerkiste (Bausatz)", 6.0f, "aufstellen: 30 Plätze zum Einlagern"),
        ["kochtopf"] = new("kochtopf", "Kochtopf", 1.2f, "Zubehör für das Lagerfeuer"),
        ["stein"] = new("stein", "Stein", 1.2f, "Rohstoff aus dem Boden (Spitzhacke)"),
        ["lehm"] = new("lehm", "Lehm", 1.0f, "Rohstoff aus dem Boden (Schaufel)"),
        ["zement"] = new("zement", "Zement", 2.0f, "Werkstoff für Beton"),
        ["betonmischung"] = new("betonmischung", "Betonmischung", 2.5f, "Werkstoff für Betonbauteile"),
        ["bau_holz_block"] = new("bau_holz_block", "Holzblock", 4.0f, "Bauteil, setzen mit B"),
        ["bau_holz_boden"] = new("bau_holz_boden", "Holzboden", 1.6f, "Bauteil, setzen mit B"),
        ["bau_holz_wand"] = new("bau_holz_wand", "Holzwand", 1.6f, "Bauteil, setzen mit B"),
        ["bau_blech_block"] = new("bau_blech_block", "Blechblock", 6.0f, "Bauteil, setzen mit B"),
        ["bau_blech_boden"] = new("bau_blech_boden", "Blechboden", 3.0f, "Bauteil, setzen mit B"),
        ["bau_blech_wand"] = new("bau_blech_wand", "Blechwand", 3.0f, "Bauteil, setzen mit B"),
        ["bau_beton_block"] = new("bau_beton_block", "Betonblock", 9.0f, "Bauteil, setzen mit B"),
        ["bau_beton_boden"] = new("bau_beton_boden", "Betonboden", 4.0f, "Bauteil, setzen mit B"),
        ["bau_beton_wand"] = new("bau_beton_wand", "Betonwand", 4.0f, "Bauteil, setzen mit B"),
        ["ziegel"] = new("ziegel", "Ziegel", 0.8f, "Werkstoff: gebrannter Lehm, für Ziegelbauteile"),
    };

    public readonly Dictionary<string, int> Items = new();
    public float Capacity = 32f;

    public float Mass => Items.Sum(kv => Defs[kv.Key].Mass * kv.Value);

    /// <summary>0 bis 1: wie stark die Last die Bewegung bremst.</summary>
    public float Encumbrance => Math.Clamp((Mass - Capacity) / (Capacity * 0.5f), 0f, 1f);

    public int Count(string id) => Items.TryGetValue(id, out var n) ? n : 0;

    /// <summary>Haltbarkeit in Einsätzen bei Qualität 2 (Schläge, Grabungen).</summary>
    public static readonly Dictionary<string, int> Durability = new()
    {
        ["keule"] = 120, ["rohr"] = 200, ["machete"] = 300, ["schaufel"] = 250, ["spitzhacke"] = 250, ["vorschlaghammer"] = 300, ["axt"] = 260,
    };
    /// <summary>Blockkatalog (Board M2-27): Bauteile aller Formen je Material als Gegenstände.</summary>
    static Inventory()
    {
        var mats = new (string key, string name, float mass)[] { ("holz", "Holz", 4f), ("blech", "Blech", 6f), ("beton", "Beton", 9f), ("ziegel", "Ziegel", 7f), ("putz", "Putzmauerwerk", 7f), ("stahl", "Stahl", 12f), ("stahlbeton", "Stahlbeton", 10f) };
        foreach (var (key, name, mass) in mats)
            for (int sh = 0; sh < LordSurvival.World.Blocks.LegacyCount; sh++)
            {
                string id = $"bau_{key}_{LordSurvival.World.Blocks.Keys[sh]}";
                if (Defs.ContainsKey(id)) continue;
                string shapeName = LordSurvival.World.Blocks.Names[sh];
                Defs[id] = new ItemDef(id, $"{shapeName} ({name})", MathF.Round(mass * LordSurvival.World.Blocks.Share[sh] * 10f) / 10f, "Bauteil, setzen mit B");
            }
        // Formbausatz (M2-27b): ein Satz = ¼ Würfel, Form beim Setzen im Formenmenü wählen
        foreach (var (key, name, mass) in mats)
        {
            string id = $"bau_{key}_satz";
            if (!Defs.ContainsKey(id)) Defs[id] = new ItemDef(id, $"Formbausatz {name}", MathF.Round(mass * 0.25f * 10f) / 10f, $"Baustoff für alle {LordSurvival.World.Blocks.Count} Blockformen; Form beim Bauen wählen (V oder mittlere Maustaste)");
        }
    }

    public static bool IsDurable(string id) => Durability.ContainsKey(id);
    public static string QualityName(int q) => q switch { 1 => "notdürftig", 2 => "einfach", 3 => "ordentlich", 4 => "gut", 5 => "hervorragend", _ => "meisterhaft" };
    /// <summary>Wirkung nach Qualität: Q1 0,93 … Q6 1,30.</summary>
    public static float QualityFactor(int q) => 0.85f + 0.075f * q;

    /// <summary>Einzelstücke je haltbarem Gegenstand; Anzahl stimmt immer mit Items überein.</summary>
    public readonly Dictionary<string, List<Durable>> Inst = new();

    /// <param name="q">Qualität neuer Werkzeuge/Waffen (0 = einfach)</param>
    public void Add(string id, int n, int q = 0)
    {
        if (n <= 0) return;
        Items[id] = Count(id) + n;
        if (IsDurable(id))
        {
            if (!Inst.TryGetValue(id, out var l)) Inst[id] = l = new();
            for (int k = 0; k < n; k++) l.Add(new Durable { Q = q > 0 ? Math.Clamp(q, 1, 6) : 2 });
        }
    }

    /// <summary>Nimmt Stücke weg; bei Werkzeugen zuerst die abgenutztesten.</summary>
    public bool Take(string id, int n = 1)
    {
        if (Count(id) < n) return false;
        Items[id] -= n;
        if (Items[id] == 0) Items.Remove(id);
        if (Inst.TryGetValue(id, out var l))
        {
            l.Sort((a, b) => a.Cond.CompareTo(b.Cond));
            l.RemoveRange(0, Math.Min(n, l.Count));
            if (l.Count == 0) Inst.Remove(id);
        }
        return true;
    }

    /// <summary>Das Stück, das benutzt wird: beste Qualität, dann bester Zustand.</summary>
    public Durable Best(string id) => Inst.TryGetValue(id, out var l) && l.Count > 0 ? l.OrderByDescending(x => x.Q).ThenByDescending(x => x.Cond).First() : null;

    /// <summary>Wirkfaktor des benutzten Stücks: Qualität, stark abgenutzt (unter 25 %) nur noch drei Viertel.</summary>
    public float Effect(string id) => Best(id) is { } b ? QualityFactor(b.Q) * (b.Cond < 0.25f ? 0.75f : 1f) : 1f;

    /// <summary>Verschleiß eines Einsatzes. Gibt true zurück, wenn das Stück dabei zerbricht (es verschwindet).</summary>
    public bool Wear(string id, float uses = 1f)
    {
        var b = Best(id);
        if (b == null) return false;
        b.Cond -= uses / (Durability[id] * (0.7f + 0.15f * b.Q));
        if (b.Cond > 0f) return false;
        Inst[id].Remove(b);
        if (Inst[id].Count == 0) Inst.Remove(id);
        Items[id] -= 1;
        if (Items[id] == 0) Items.Remove(id);
        return true;
    }

    /// <summary>Gespeicherte Einzelstücke übernehmen (nur wenn die Anzahl passt).</summary>
    public void LoadDurables(Dictionary<string, List<float[]>> d)
    {
        if (d == null) return;
        foreach (var (id, list) in d)
            if (Inst.TryGetValue(id, out var l) && l.Count == list.Count)
                for (int k = 0; k < l.Count; k++) { l[k].Q = (int)list[k][0]; l[k].Cond = list[k][1]; }
    }
    /// <summary>Ganzen Bestand übernehmen und Einzelstücke (Qualität, Zustand) erhalten, z. B. beim Aufnehmen des Rucksacks.</summary>
    public void AddAll(Dictionary<string, int> items, Dictionary<string, List<float[]>> dur)
    {
        foreach (var (id, n) in items)
        {
            if (dur != null && dur.TryGetValue(id, out var list) && list.Count == n && IsDurable(id))
            {
                Items[id] = Count(id) + n;
                if (!Inst.TryGetValue(id, out var l)) Inst[id] = l = new();
                foreach (var x in list) l.Add(new Durable { Q = (int)x[0], Cond = x[1] });
            }
            else Add(id, n);
        }
    }

    public Dictionary<string, List<float[]>> ExportDurables() => Inst.ToDictionary(kv => kv.Key, kv => kv.Value.Select(x => new[] { (float)x.Q, x.Cond }).ToList());

    public static readonly string[] LootTables = { "haus", "scheune", "laden", "bunker_vorrat", "bunker_technik", "bunker_kranken", "bunker_lager", "keller",
        "bunker_labor", "bunker_archiv", "bunker_geheim", "bunker_sicherung", "kueche", "schlafzimmer", "lager", "werkstatt" };

    public static Dictionary<string, int> RollLoot(ulong seed, string table)
    {
        var r = new Rng(seed);
        var res = new Dictionary<string, int>();
        (string id, float w, int min, int max)[] entries = table switch
        {
            "haus" => new[] { ("leere_flasche", 10f, 1, 2), ("schatzkarte", 2f, 1, 1), ("marken", 8f, 2, 8), ("konserve", 25f, 1, 2), ("wasser", 22f, 1, 2), ("verband", 10f, 1, 2), ("stoff", 20f, 1, 3), ("schrott", 15f, 1, 2), ("holz", 10f, 1, 3), ("schiene", 3f, 1, 1) },
            "scheune" => new[] { ("axt", 6f, 1, 1), ("holz", 35f, 2, 5), ("schrott", 25f, 1, 3), ("stoff", 15f, 1, 2), ("konserve", 10f, 1, 1), ("wasser", 8f, 1, 1), ("schaufel", 5f, 1, 1), ("spitzhacke", 3f, 1, 1), ("stein", 12f, 1, 4) },
            "laden" => new[] { ("marken", 15f, 4, 15), ("konserve", 40f, 1, 4), ("wasser", 35f, 1, 3), ("verband", 10f, 1, 2) },
            "bunker_vorrat" => new[] { ("konserve", 40f, 2, 5), ("wasser", 40f, 2, 4), ("verband", 10f, 1, 3), ("schaufel", 4f, 1, 1) },
            "bunker_technik" => new[] { ("schrott", 30f, 1, 4), ("sicherung", 8f, 1, 1), ("vorschlaghammer", 6f, 1, 1), ("spitzhacke", 6f, 1, 1), ("stoff", 10f, 1, 2) },
            "bunker_kranken" => new[] { ("verband", 35f, 2, 5), ("schiene", 20f, 1, 2), ("antibiotika", 25f, 1, 3), ("wasser", 10f, 1, 2) },
            "bunker_lager" => new[] { ("schatzkarte", 5f, 1, 1), ("marken", 10f, 5, 20), ("konserve", 25f, 1, 3), ("wasser", 20f, 1, 3), ("stoff", 15f, 1, 3), ("schrott", 15f, 1, 3), ("spitzhacke", 4f, 1, 1), ("vorschlaghammer", 4f, 1, 1) },
            "keller" => new[] { ("schatzkarte", 4f, 1, 1), ("konserve", 35f, 1, 4), ("brunnenwasser", 20f, 1, 3), ("holz", 20f, 1, 3), ("schrott", 15f, 1, 2), ("schaufel", 5f, 1, 1), ("stoff", 10f, 1, 2) },
            "bunker_labor" => new[] { ("antibiotika", 25f, 1, 3), ("verband", 20f, 1, 4), ("laborbesteck", 20f, 1, 2), ("forschungsakte", 8f, 1, 1), ("schrott", 15f, 1, 2) },
            "bunker_archiv" => new[] { ("forschungsakte", 25f, 1, 2), ("stoff", 20f, 1, 3), ("sicherung", 10f, 1, 1), ("schrott", 10f, 1, 2) },
            "bunker_geheim" => new[] { ("schatzkarte", 12f, 1, 1), ("marken", 20f, 20, 60), ("forschungsakte", 45f, 1, 3), ("antibiotika", 30f, 2, 4), ("vorschlaghammer", 10f, 1, 1), ("laborbesteck", 20f, 1, 2), ("konserve", 20f, 2, 5) },
            "bunker_sicherung" => new[] { ("schrott", 30f, 1, 2), ("stoff", 20f, 1, 2) },
            "kueche" => new[] { ("leere_flasche", 15f, 1, 3), ("kochtopf", 6f, 1, 1), ("konserve", 40f, 1, 3), ("wasser", 30f, 1, 3), ("stoff", 10f, 1, 1), ("schrott", 8f, 1, 1) },
            "schlafzimmer" => new[] { ("schatzkarte", 3f, 1, 1), ("marken", 10f, 2, 10), ("stoff", 35f, 1, 3), ("verband", 20f, 1, 2), ("schiene", 6f, 1, 1), ("antibiotika", 4f, 1, 1), ("wasser", 10f, 1, 1) },
            "lager" => new[] { ("stein", 10f, 1, 3), ("holz", 25f, 1, 4), ("schrott", 25f, 1, 3), ("stoff", 15f, 1, 2), ("konserve", 12f, 1, 2), ("wasser", 10f, 1, 2), ("schaufel", 3f, 1, 1) },
            "werkstatt" => new[] { ("axt", 5f, 1, 1), ("schrott", 40f, 1, 3), ("stoff", 30f, 1, 2), ("konserve", 15f, 1, 1), ("wasser", 15f, 1, 1), ("spitzhacke", 5f, 1, 1), ("vorschlaghammer", 5f, 1, 1), ("schaufel", 6f, 1, 1) },
            _ => new[] { ("schrott", 40f, 1, 3), ("stoff", 30f, 1, 2), ("konserve", 15f, 1, 1), ("wasser", 15f, 1, 1) },
        };
        if (table == "bunker_sicherung") res["sicherung"] = 1;   // Pflichtfund vor der Stromsperre (01b)
        int rolls = r.Int(1, 4);
        float total = entries.Sum(e => e.w) + 20f; // 20 = nichts
        for (int k = 0; k < rolls; k++)
        {
            float x = r.Range(0, total), acc = 0;
            foreach (var e in entries)
            {
                acc += e.w;
                if (x < acc) { res[e.id] = (res.TryGetValue(e.id, out var c) ? c : 0) + r.Int(e.min, e.max + 1); break; }
            }
        }
        return res;
    }
}
