using System;
using System.Collections.Generic;
using System.Linq;
using LordSurvival.Core;

namespace LordSurvival.Actors;

public sealed record ItemDef(string Id, string Name, float Mass, string Use);

/// <summary>Inventar mit Masse je Stapel und Tragfähigkeit (Kapitel 06, UL-Profil: Masse statt Plätze).</summary>
public sealed class Inventory
{
    public static readonly Dictionary<string, ItemDef> Defs = new()
    {
        ["konserve"] = new("konserve", "Konserve", 0.45f, "Hunger +35"),
        ["wasser"] = new("wasser", "Wasserflasche", 0.6f, "Durst +40"),
        ["brunnenwasser"] = new("brunnenwasser", "Brunnenwasser", 0.6f, "Durst +30, Ruhrgefahr"),
        ["verband"] = new("verband", "Verband", 0.1f, "stoppt Blutung, +8 Gesundheit"),
        ["schiene"] = new("schiene", "Schiene", 0.4f, "behandelt Bruch und Verstauchung"),
        ["stoff"] = new("stoff", "Stoff", 0.2f, "Werkstoff"),
        ["schrott"] = new("schrott", "Schrott", 1.5f, "Werkstoff"),
        ["holz"] = new("holz", "Holz", 1.0f, "Werkstoff"),
        ["rohr"] = new("rohr", "Stahlrohr", 1.6f, "Nahkampfwaffe"),
        ["vorschlaghammer"] = new("vorschlaghammer", "Vorschlaghammer", 4.5f, "Werkzeug: Wände, Türen und Decken einschlagen"),
        ["spitzhacke"] = new("spitzhacke", "Spitzhacke", 3.2f, "Werkzeug: Graben, Mauerwerk"),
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
    };

    public readonly Dictionary<string, int> Items = new();
    public float Capacity = 32f;

    public float Mass => Items.Sum(kv => Defs[kv.Key].Mass * kv.Value);

    /// <summary>0 bis 1: wie stark die Last die Bewegung bremst.</summary>
    public float Encumbrance => Math.Clamp((Mass - Capacity) / (Capacity * 0.5f), 0f, 1f);

    public int Count(string id) => Items.TryGetValue(id, out var n) ? n : 0;

    public void Add(string id, int n)
    {
        if (n <= 0) return;
        Items[id] = Count(id) + n;
    }

    public bool Take(string id, int n = 1)
    {
        if (Count(id) < n) return false;
        Items[id] -= n;
        if (Items[id] == 0) Items.Remove(id);
        return true;
    }

    public static readonly string[] LootTables = { "haus", "scheune", "laden", "bunker_vorrat", "bunker_technik", "bunker_kranken", "bunker_lager", "keller",
        "bunker_labor", "bunker_archiv", "bunker_geheim", "bunker_sicherung", "kueche", "schlafzimmer", "lager", "werkstatt" };

    public static Dictionary<string, int> RollLoot(ulong seed, string table)
    {
        var r = new Rng(seed);
        var res = new Dictionary<string, int>();
        (string id, float w, int min, int max)[] entries = table switch
        {
            "haus" => new[] { ("schatzkarte", 2f, 1, 1), ("marken", 8f, 2, 8), ("konserve", 25f, 1, 2), ("wasser", 22f, 1, 2), ("verband", 10f, 1, 2), ("stoff", 20f, 1, 3), ("schrott", 15f, 1, 2), ("holz", 10f, 1, 3), ("schiene", 3f, 1, 1) },
            "scheune" => new[] { ("holz", 35f, 2, 5), ("schrott", 25f, 1, 3), ("stoff", 15f, 1, 2), ("konserve", 10f, 1, 1), ("wasser", 8f, 1, 1), ("schaufel", 5f, 1, 1), ("spitzhacke", 3f, 1, 1), ("stein", 12f, 1, 4) },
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
            "kueche" => new[] { ("kochtopf", 6f, 1, 1), ("konserve", 40f, 1, 3), ("wasser", 30f, 1, 3), ("stoff", 10f, 1, 1), ("schrott", 8f, 1, 1) },
            "schlafzimmer" => new[] { ("schatzkarte", 3f, 1, 1), ("marken", 10f, 2, 10), ("stoff", 35f, 1, 3), ("verband", 20f, 1, 2), ("schiene", 6f, 1, 1), ("antibiotika", 4f, 1, 1), ("wasser", 10f, 1, 1) },
            "lager" => new[] { ("stein", 10f, 1, 3), ("holz", 25f, 1, 4), ("schrott", 25f, 1, 3), ("stoff", 15f, 1, 2), ("konserve", 12f, 1, 2), ("wasser", 10f, 1, 2), ("schaufel", 3f, 1, 1) },
            "werkstatt" => new[] { ("schrott", 40f, 1, 3), ("stoff", 30f, 1, 2), ("konserve", 15f, 1, 1), ("wasser", 15f, 1, 1), ("spitzhacke", 5f, 1, 1), ("vorschlaghammer", 5f, 1, 1), ("schaufel", 6f, 1, 1) },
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
