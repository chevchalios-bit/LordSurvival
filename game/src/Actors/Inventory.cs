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
        ["makarov_pm"] = new("makarov_pm", "Makarov PM", 0.75f, "Pistole 9×18 mm, 8 Schuss; Nachladen mit R"),
        ["munition_9x18"] = new("munition_9x18", "Patronen 9×18 mm", 0.01f, "Munition für die Makarov"),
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
        ["lehm"] = new("lehm", "Lehm", 1.0f, "Rohstoff aus dem Boden (Schaufel), zum Aufschütten (Z)"),
        ["erde"] = new("erde", "Erde", 0.8f, "Humus aus dem Boden (Schaufel), zum Aufschütten (Z)"),
        ["sand"] = new("sand", "Sand", 1.1f, "Rohstoff aus dem Boden (Schaufel), zum Aufschütten (Z)"),
        ["kies"] = new("kies", "Kies", 1.3f, "Rohstoff aus dem Boden (Schaufel), zum Aufschütten (Z)"),
        ["kohle"] = new("kohle", "Kohle", 1.0f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["eisenerz"] = new("eisenerz", "Eisenerz", 2.0f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["bleierz"] = new("bleierz", "Bleierz", 2.2f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["salpeter"] = new("salpeter", "Salpeter", 1.0f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["oelschiefer"] = new("oelschiefer", "Ölschiefer", 1.5f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["kupfererz"] = new("kupfererz", "Kupfererz", 2.0f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["zinnerz"] = new("zinnerz", "Zinnerz", 2.0f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["zinkerz"] = new("zinkerz", "Zinkerz", 2.0f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["bauxit"] = new("bauxit", "Bauxit", 1.5f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["golderz"] = new("golderz", "Golderz", 3.0f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["silbererz"] = new("silbererz", "Silbererz", 2.5f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["schwefel"] = new("schwefel", "Schwefel", 1.0f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["salz"] = new("salz", "Salz", 1.0f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["quarz"] = new("quarz", "Quarz", 1.0f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["kalkstein"] = new("kalkstein", "Kalkstein", 1.5f, "Erz/Rohstoff aus dem Untergrund (Spitzhacke oder Schaufel, je nach Schicht)"),
        ["zement"] = new("zement", "Zement", 2.0f, "Werkstoff für Beton"),
        ["betonmischung"] = new("betonmischung", "Betonmischung", 2.5f, "Werkstoff für Betonbauteile"),
        ["moertel"] = new("moertel", "Mörtel", 2.0f, "Werkstoff: Zementmörtel zum Vermauern von Ziegeln"),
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
        // Fahrrad (Master v19 Kap. 11h/11i, Lord 15.12.): Teile wie im Vorbild (Rahmen, Lenker, 2 Räder) plus Kette als Pflichtteil
        ["fahrrad"] = new("fahrrad", "Fahrrad", 17.0f, "aufstellen; E aufsteigen, E halten aufheben"),
        ["fahrradrahmen"] = new("fahrradrahmen", "Fahrradrahmen", 3.2f, "Fahrzeugteil (Passform Fahrrad)"),
        ["fahrradlenker"] = new("fahrradlenker", "Fahrradlenker", 1.0f, "Fahrzeugteil (Passform Fahrrad), mit Bremsen"),
        ["fahrradrad"] = new("fahrradrad", "Fahrradrad", 2.0f, "Fahrzeugteil (Passform Fahrrad), Rad mit Reifen"),
        ["fahrradkette"] = new("fahrradkette", "Fahrradkette", 0.4f, "Fahrzeugteil (Passform Fahrrad)"),
        // Motorrad (Master v19 Kap. 11h/11i, Lord 15.12.): Teile wie im Vorbild 7 Days (Rahmen, Lenker, 2 Räder, Motor, Batterie) plus Tank;
        // Gewicht als Gegenstand wie im Vorbild tragbar gehalten (echt ~120 kg), Benzin 1 Stück = 1 Liter
        ["quad"] = new("quad", "Quad", 60.0f, "aufstellen; E aufsteigen (tankt Benzin aus dem Gepäck), E halten aufheben"),
        ["quadrahmen"] = new("quadrahmen", "Quadrahmen", 20.0f, "Fahrzeugteil (Passform Quad), Rohrrahmen mit Gepäckträgern"),
        ["quadrad"] = new("quadrad", "Quadrad", 9.0f, "Fahrzeugteil (Passform Quad), Geländereifen 25 Zoll auf Felge"),
        ["motorrad"] = new("motorrad", "Motorrad", 40.0f, "aufstellen; E aufsteigen (tankt Benzin aus dem Gepäck), E halten aufheben"),
        ["motorradrahmen"] = new("motorradrahmen", "Motorradrahmen", 12.0f, "Fahrzeugteil (Passform Motorrad), mit Tank"),
        ["motorradlenker"] = new("motorradlenker", "Motorradlenker", 3.0f, "Fahrzeugteil (Passform Motorrad), mit Bremsen"),
        ["motorradrad"] = new("motorradrad", "Motorradrad", 8.0f, "Fahrzeugteil (Passform Motorrad), Rad mit Stollenreifen"),
        ["motorradmotor"] = new("motorradmotor", "Motorradmotor", 25.0f, "Fahrzeugteil (Passform Motorrad), Einzylinder mit Getriebe"),
        ["aufkleber_rabe"] = new("aufkleber_rabe", "Tankaufkleber Rabe", 0.05f, "Handgemalter Rabe vor blassem Mond, für den Motorradtank. Benutzen, während man auf das Motorrad schaut."),
        ["aufkleber_rabenmark"] = new("aufkleber_rabenmark", "Tankaufkleber Rabenmark Rider", 0.05f, "Club-Abzeichen „Rabenmark Rider“ mit Rabenschädel, 1987. Benutzen, während man auf das Motorrad schaut."),
        ["batterie"] = new("batterie", "Batterie", 4.0f, "Fahrzeugteil (Motorrad, später Pkw)"),
        ["benzin"] = new("benzin", "Benzin", 0.75f, "1 Liter; Motorrad tankt beim Aufsteigen"),
    };

    public readonly Dictionary<string, int> Items = new();
    public float Capacity = 32f;

    // B41-3: ohne LINQ (Sum mit Lambda legte je Aufruf einen Enumerator an; Encumbrance läuft beim Bewegen)
    public float Mass { get { float m = 0; foreach (var kv in Items) m += Defs[kv.Key].Mass * kv.Value; return m; } }

    /// <summary>0 bis 1: wie stark die Last die Bewegung bremst.</summary>
    public float Encumbrance => Math.Clamp((Mass - Capacity) / (Capacity * 0.5f), 0f, 1f);

    public int Count(string id) => Items.TryGetValue(id, out var n) ? n : 0;

    /// <summary>Haltbarkeit in Einsätzen bei Qualität 2 (Schläge, Grabungen).</summary>
    public static readonly Dictionary<string, int> Durability = new()
    {
        ["keule"] = 120, ["rohr"] = 200, ["machete"] = 300, ["schaufel"] = 250, ["spitzhacke"] = 250, ["vorschlaghammer"] = 300, ["axt"] = 260, ["makarov_pm"] = 350,
    };
    /// <summary>Blockkatalog (Board M2-27): Bauteile aller Formen je Material als Gegenstände.</summary>
    static Inventory()
    {
        WeaponParts.AddDefs(Defs);   // Waffenteile aus game/data/waffenteile.json (R-W2)
        var mats = new (string key, string name, float mass)[] { ("holz", "Holz", 4f), ("blech", "Blech", 6f), ("beton", "Beton", 9f), ("ziegel", "Ziegel", 7f), ("putz", "Putzmauerwerk", 7f), ("stahl", "Stahl", 12f), ("stahlbeton", "Stahlbeton", 10f) };   // Tapete/Vertäfelung/Stülpschalung/Schindel: nur Generator, kein Gegenstand im Spielerbestand (Ober-QS 9.12., bis der Game Designer Rezepte/Werte festlegt)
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
    public Durable Best(string id)
    {
        // ohne LINQ (0 B je Schwung/Treffer, Master v19 Kap. 10e/13d): höchste Qualität, dann höchster Zustand, bei Gleichstand das erste Stück (wie OrderByDescending, stabil)
        if (!Inst.TryGetValue(id, out var l) || l.Count == 0) return null;
        Durable b = l[0];
        for (int i = 1; i < l.Count; i++) { var x = l[i]; if (x.Q > b.Q || (x.Q == b.Q && x.Cond > b.Cond)) b = x; }
        return b;
    }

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
        "bunker_labor", "bunker_archiv", "bunker_geheim", "bunker_sicherung", "kueche", "schlafzimmer", "lager", "werkstatt",
        "apotheke", "baeckerei", "supermarkt", "autowerkstatt",
        "feuerwehr", "schule", "schule_labor", "krankenhaus", "krankenhaus_apotheke" };   // Großbauten (POI-Bauer 3)   // Gewerbe (POI-Bauer 2, ls-gen-3.1)

    /// <summary>Beute einer Kiste aus game/data/beute.json (R-L1–R-L3); Zustand des Gebäudes ändert Würfe und Gewichte.</summary>
    public static Dictionary<string, int> RollLoot(ulong seed, string table, LootState state = LootState.Normal, int lootStage = 1) => LootData.Roll(seed, table, state, lootStage);
}
