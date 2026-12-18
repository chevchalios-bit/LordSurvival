using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LordSurvival.Actors;

public enum StationKind { Hand, Lagerfeuer, Werkbank, Schmiede, Chemie, Betonmischer, Schlafplatz, Lagerkiste, Ballistik, Kamin }   // Ballistik: Ballistiktisch für Waffen und Munition (UL, R-W3); immer hinten anhängen (Spielstand)

/// <summary>Rezept (Kapitel 08): Zutaten, Station, Arbeitszeit in Spielminuten, Ergebnis, nötiges Wissen.</summary>
public sealed record Recipe(string Id, string Name, StationKind Station, (string id, int n)[] In, (string id, int n) Out, float Minutes, string Knowledge = null, string Category = "Allgemein", string Tool = null);

/// <summary>Auftrag in der Warteschlange einer Station.</summary>
public sealed class CraftJob
{
    public string Recipe;
    public int Count;            // noch herzustellen (inklusive laufendem Stück)
    public float Done;           // Fortschritt des laufenden Stücks in Spielminuten
    public Dictionary<string, int> Paid;   // bezahlte Zutaten je Stück (ab Format 3); Erstattung nach dem, was wirklich bezahlt wurde
}

/// <summary>Aufgestellte Station oder die Hände des Spielers (gespeichert).</summary>
public sealed class StationState
{
    public StationKind Kind;
    public float X, Y, Z, Yaw;
    public List<CraftJob> Queue = new();
    public Dictionary<string, int> Output = new();
    public Dictionary<string, int> Stock = new();   // Schmiede: Materialbestand (Schrott, Holzkohle); Lagerfeuer: Brennstoff und Zubehör
    public float Burn;                              // Lagerfeuer: Restbrennzeit des eingelegten Stücks (Spielminuten)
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
    /// <summary>Beta 0.43.1 (Ober-QS 18.12.): nur das Quad; Fahrrad, Geländewagen und Motorrad erst in 0.43.2 (Ich-Sicht unter Note 9). Rezepte bleiben in <see cref="All"/>
    /// (Tests, Spielstände), werden aber nicht angeboten; Fundrad am Start entfällt. Umgebung LS_ALLE_FAHRZEUGE=1 zeigt alles (Proben/Tests).</summary>
    public static readonly HashSet<string> NichtInDieserVersion = System.Environment.GetEnvironmentVariable("LS_ALLE_FAHRZEUGE") == "1" ? new() :
        new() { "fahrrad", "fahrradrahmen", "fahrradlenker", "fahrradrad", "fahrradkette", "gelaendewagen", "fahrgestell_4x4", "autozubehoer", "autorad", "automotor",
            "motorrad", "motorradrahmen", "motorradlenker", "motorradrad", "motorradmotor", "aufkleber_rabe", "aufkleber_rabenmark" };   // Ober-QS 18.12. 06:00: Motorrad ebenfalls 0.43.2
    /// <summary>Wird das Rezept in Werkbank/Schmiede/Handfenster angeboten?</summary>
    public static bool Sichtbar(Recipe r) => !NichtInDieserVersion.Contains(r.Id);
    /// <summary>Rezepte, die eine Station anbietet (null = Handfenster, alles außer Schlafplatz). Einziger Weg für UI und Test (Code-QS 18.12.).</summary>
    public static IEnumerable<Recipe> Angebot(StationKind? station) =>
        All.Where(r => Sichtbar(r) && (station is StationKind k ? r.Station == k : r.Station != StationKind.Schlafplatz));
    /// <summary>Fundrad am Startort einer neuen Welt nur, wenn das Fahrrad in dieser Version angeboten wird.</summary>
    public static bool FundradAktiv => !NichtInDieserVersion.Contains("fahrrad");

    public static readonly Recipe[] All = BaseRecipes().Concat(BlockRecipes()).Concat(WeaponParts.Recipes).ToArray();   // Waffenteile/Montage aus Daten (R-W2)

    /// <summary>Blockkatalog (Board M2-27): weitere Formen je Material, Kosten nach Materialanteil der Form.</summary>
    private static IEnumerable<Recipe> BlockRecipes()
    {
        yield return new("ziegel_brennen", "Ziegel brennen", StationKind.Schmiede, new[] { ("lehm", 3), ("holzkohle", 1) }, ("ziegel", 3), 45, null, "Werkstoffe");   // große Hitze: Schmiede statt Lagerfeuer (Ober-QS 7.12.)
        var mats = new (string key, string name, StationKind st, (string id, int n)[] block, float minutes)[]
        {
            ("holz", "Holz", StationKind.Werkbank, new[] { ("brett", 4), ("naegel", 4) }, 12),
            ("blech", "Blech", StationKind.Schmiede, new[] { ("blech", 2), ("brett", 2), ("naegel", 4) }, 20),
            ("beton", "Beton", StationKind.Betonmischer, new[] { ("betonmischung", 2), ("naegel", 4) }, 40),
            ("ziegel", "Ziegel", StationKind.Werkbank, new[] { ("ziegel", 6), ("moertel", 1) }, 30),   // Ziegelkette: brennen am Feuer, Mörtel am Betonmischer, vermauern an der Werkbank
            ("putz", "Putzmauerwerk", StationKind.Betonmischer, new[] { ("ziegel", 6), ("lehm", 2), ("stein", 1) }, 35),
            ("stahl", "Stahl", StationKind.Schmiede, new[] { ("schrott", 6), ("blech", 2), ("holzkohle", 2) }, 45),
            ("stahlbeton", "Stahlbeton", StationKind.Betonmischer, new[] { ("betonmischung", 2), ("schrott", 3), ("naegel", 2) }, 55),
            // Tapete, Vertäfelung, Stülpschalung gestrichen, Bitumenschindeln (Musterhaus 8.12.): vorerst NUR für den Generator, kein Rezept für den Spieler.
            // Rezepte legt der Game Designer nach Undead Legacy fest (Ober-QS 9.12. 01:31, Lord-Grundregel 8.12. 09:45); bis dahin gefiltert (BaseBuilder.PlayerMats).
        };
        foreach (var m in mats)
            for (int sh = 0; sh < LordSurvival.World.Blocks.LegacyCount; sh++)
            {
                if (m.key is "holz" or "blech" or "beton" && sh <= 2) continue;   // Block, Boden, Wand aus Holz/Blech/Beton stehen oben
                float share = LordSurvival.World.Blocks.Share[sh];
                var input = m.block.Select(x => (x.id, Math.Max(1, (int)MathF.Ceiling(x.n * share)))).ToArray();
                string id = $"bau_{m.key}_{LordSurvival.World.Blocks.Keys[sh]}";
                yield return new(id, Inventory.Defs[id].Name, m.st, input, (id, 1), MathF.Round(m.minutes * MathF.Max(0.4f, share)), null, "Bauteile");
            }
        // Formbausätze: gleicher Einsatz wie ein Block, ergibt 4 Sätze (je ¼ Würfel)
        foreach (var m in mats)
        {
            string id = $"bau_{m.key}_satz";
            yield return new(id, $"Formbausatz {m.name} (4 Stück)", m.st, m.block, (id, 4), m.minutes, null, "Bauteile");
        }
    }

    private static Recipe[] BaseRecipes() => new Recipe[]
    {
        // Handarbeit (im Rucksack)
        new("verband", "Verband", StationKind.Hand, new[] { ("stoff", 2) }, ("verband", 1), 5, null, "Arznei"),   // UL medicalBandage: 2 Stoff, 5 s
        new("schiene", "Schiene", StationKind.Hand, new[] { ("holz", 1), ("stoff", 1) }, ("schiene", 1), 10, null, "Arznei"),
        new("keule", "Holzkeule", StationKind.Hand, new[] { ("holz", 2) }, ("keule", 1), 15, null, "Waffen"),
        new("schlafsack", "Schlafsack", StationKind.Hand, new[] { ("stoff", 6) }, ("schlafsack", 1), 15, null, "Stationen"),
        new("lagerfeuer", "Lagerfeuer (Bausatz)", StationKind.Hand, new[] { ("holz", 4), ("stein", 3) }, ("lagerfeuer", 1), 20, null, "Stationen"),
        new("lagerkiste", "Lagerkiste (Bausatz)", StationKind.Hand, new[] { ("holz", 8) }, ("lagerkiste", 1), 30, null, "Stationen"),   // Board V9
        new("werkbank", "Werkbank (Bausatz)", StationKind.Hand, new[] { ("holz", 10), ("schrott", 6) }, ("werkbank", 1), 60, null, "Stationen"),
        // Lagerfeuer (Holz ist zugleich Brennstoff)
        new("abkochen_teich", "Teichwasser abkochen", StationKind.Lagerfeuer, new[] { ("teichwasser", 1) }, ("wasser", 1), 25, null, "Versorgung", "kochtopf"),
        new("abkochen", "Wasser abkochen", StationKind.Lagerfeuer, new[] { ("brunnenwasser", 1) }, ("wasser", 1), 20, null, "Versorgung", "kochtopf"),
        new("eintopf", "Eintopf (2)", StationKind.Lagerfeuer, new[] { ("konserve", 2), ("wasser", 1) }, ("eintopf", 2), 30, null, "Versorgung", "kochtopf"),   // Kochen lohnt sich: +36 % Nährwert (R-V3)
        new("holzkohle", "Holzkohle", StationKind.Lagerfeuer, new[] { ("holz", 3) }, ("holzkohle", 2), 45, null, "Brennstoffe"),
        // „braten“ (Konserve erhitzen) entfernt: UL hat kein Rezept zum Erwärmen von Dosen (recipes.xml), Konserven werden direkt gegessen (8.12., R-C1)
        // Werkbank: Holzbearbeitung, Holzbauteile, Stationen, Wiederverwertung
        new("brett", "Bretter (4)", StationKind.Werkbank, new[] { ("holz", 2) }, ("brett", 4), 10, null, "Werkstoffe"),
        new("bau_holz_block", "Holzblock", StationKind.Werkbank, new[] { ("brett", 4), ("naegel", 4) }, ("bau_holz_block", 1), 12, null, "Bauteile"),
        new("bau_holz_boden", "Holzboden", StationKind.Werkbank, new[] { ("brett", 2), ("naegel", 2) }, ("bau_holz_boden", 1), 8, null, "Bauteile"),
        new("bau_holz_wand", "Holzwand", StationKind.Werkbank, new[] { ("brett", 2), ("naegel", 2) }, ("bau_holz_wand", 1), 8, null, "Bauteile"),
        new("schmiede", "Schmiede (Bausatz)", StationKind.Werkbank, new[] { ("stein", 8), ("schrott", 4), ("brett", 2) }, ("schmiede", 1), 60, null, "Stationen"),
        new("kamin", "Kamin (Bausatz)", StationKind.Werkbank, new[] { ("stein", 10), ("ziegel", 8), ("blech", 1), ("brett", 2) }, ("kamin", 1), 90, null, "Stationen"),
        new("chemiestation", "Chemiestation (Bausatz)", StationKind.Werkbank, new[] { ("brett", 4), ("blech", 2), ("laborbesteck", 1) }, ("chemiestation", 1), 60, null, "Stationen"),
        // Fahrrad (Master v19 Kap. 11h/11i; Vorbild 7 Days: 2 Räder, Rahmen, Lenker, Kleinteile, 30 s an der Werkbank)
        new("fahrrad", "Fahrrad", StationKind.Werkbank, new[] { ("fahrradrahmen", 1), ("fahrradlenker", 1), ("fahrradrad", 2), ("fahrradkette", 1), ("schrott", 2) }, ("fahrrad", 1), 30, null, "Fahrzeuge"),
        new("betonmischer", "Betonmischer (Bausatz)", StationKind.Werkbank, new[] { ("blech", 4), ("rohr", 2), ("brett", 2) }, ("betonmischer", 1), 90, null, "Stationen"),
        new("zerlegen_rohr", "Zerlegen: Stahlrohr", StationKind.Werkbank, new[] { ("rohr", 1) }, ("schrott", 2), 6, null, "Wiederverwertung"),
        new("zerlegen_machete", "Zerlegen: Machete", StationKind.Werkbank, new[] { ("machete", 1) }, ("blech", 1), 6, null, "Wiederverwertung"),
        new("zerlegen_hammer", "Zerlegen: Vorschlaghammer", StationKind.Werkbank, new[] { ("vorschlaghammer", 1) }, ("schrott", 4), 10, null, "Wiederverwertung"),
        new("zerlegen_keule", "Zerlegen: Holzkeule", StationKind.Werkbank, new[] { ("keule", 1) }, ("holz", 1), 3, null, "Wiederverwertung"),
        // Schmiede: Schrott und Holzkohle aus dem internen Bestand, alles andere aus dem Rucksack
        new("fahrradrahmen", "Fahrradrahmen", StationKind.Schmiede, new[] { ("rohr", 3), ("schrott", 2), ("holzkohle", 1) }, ("fahrradrahmen", 1), 45, null, "Fahrzeuge"),
        new("fahrradlenker", "Fahrradlenker", StationKind.Schmiede, new[] { ("rohr", 1), ("schrott", 1), ("stoff", 1) }, ("fahrradlenker", 1), 20, null, "Fahrzeuge"),
        new("fahrradrad", "Fahrradrad", StationKind.Schmiede, new[] { ("blech", 1), ("schrott", 2), ("stoff", 1) }, ("fahrradrad", 1), 25, null, "Fahrzeuge"),
        new("fahrradkette", "Fahrradkette", StationKind.Schmiede, new[] { ("schrott", 2), ("holzkohle", 1) }, ("fahrradkette", 1), 20, null, "Fahrzeuge"),
        // Motorrad (Master v19 Kap. 11h/11i; Vorbild 7 Days: Rahmen, Lenker, 2 Räder, Motor, Batterie an der Werkbank)
        new("motorrad", "Motorrad", StationKind.Werkbank, new[] { ("motorradrahmen", 1), ("motorradlenker", 1), ("motorradrad", 2), ("motorradmotor", 1), ("batterie", 1), ("schrott", 5) }, ("motorrad", 1), 60, null, "Fahrzeuge"),
        // Geländewagen (Lord 15.12. erstes Auto; Vorbild 7 Days 4×4: Fahrgestell, Zubehör, 4 Räder, Motor, Batterie an der Werkbank)
        new("gelaendewagen", "Geländewagen", StationKind.Werkbank, new[] { ("fahrgestell_4x4", 1), ("autozubehoer", 1), ("autorad", 4), ("automotor", 1), ("batterie", 1) }, ("gelaendewagen", 1), 180, null, "Fahrzeuge"),
        new("fahrgestell_4x4", "Fahrgestell 4×4", StationKind.Schmiede, new[] { ("rohr", 14), ("blech", 12), ("schrott", 20), ("holzkohle", 6) }, ("fahrgestell_4x4", 1), 240, null, "Fahrzeuge"),
        new("autozubehoer", "Autozubehör", StationKind.Werkbank, new[] { ("blech", 4), ("stoff", 6), ("schrott", 8), ("sicherung", 2) }, ("autozubehoer", 1), 90, null, "Fahrzeuge"),
        new("autorad", "Autorad", StationKind.Schmiede, new[] { ("blech", 3), ("schrott", 6), ("stoff", 4) }, ("autorad", 1), 50, null, "Fahrzeuge"),
        new("automotor", "Automotor", StationKind.Werkbank, new[] { ("schrott", 30), ("rohr", 4), ("blech", 8), ("sicherung", 2) }, ("automotor", 1), 200, null, "Fahrzeuge"),
        // Quad (Lord 15.12., erstes Vierrad): Motor, Lenker und Batterie wie beim Motorrad, eigener Rahmen und vier Räder
        new("quad", "Quad", StationKind.Werkbank, new[] { ("quadrahmen", 1), ("motorradlenker", 1), ("quadrad", 4), ("motorradmotor", 1), ("batterie", 1), ("schrott", 8) }, ("quad", 1), 90, null, "Fahrzeuge"),
        new("quadrahmen", "Quadrahmen", StationKind.Schmiede, new[] { ("rohr", 9), ("blech", 5), ("schrott", 8), ("holzkohle", 3) }, ("quadrahmen", 1), 120, null, "Fahrzeuge"),
        new("quadrad", "Quadrad", StationKind.Schmiede, new[] { ("blech", 2), ("schrott", 5), ("stoff", 3) }, ("quadrad", 1), 45, null, "Fahrzeuge"),
        new("motorradrahmen", "Motorradrahmen", StationKind.Schmiede, new[] { ("rohr", 6), ("blech", 3), ("schrott", 6), ("holzkohle", 2) }, ("motorradrahmen", 1), 90, null, "Fahrzeuge"),
        new("motorradlenker", "Motorradlenker", StationKind.Schmiede, new[] { ("rohr", 2), ("schrott", 2), ("stoff", 1) }, ("motorradlenker", 1), 30, null, "Fahrzeuge"),
        new("motorradrad", "Motorradrad", StationKind.Schmiede, new[] { ("blech", 2), ("schrott", 4), ("stoff", 2) }, ("motorradrad", 1), 40, null, "Fahrzeuge"),
        new("motorradmotor", "Motorradmotor", StationKind.Werkbank, new[] { ("schrott", 15), ("rohr", 2), ("blech", 4), ("sicherung", 1) }, ("motorradmotor", 1), 120, null, "Fahrzeuge"),
        new("batterie", "Batterie", StationKind.Werkbank, new[] { ("blech", 1), ("schrott", 3), ("sicherung", 1) }, ("batterie", 1), 30, null, "Fahrzeuge"),
        // Tank-Aufkleber (Lord 15.12.): Stoff als Träger, Holzkohle als schwarze Farbe; Rabenmark-Abzeichen mit Messing-Schrott für die Goldfarbe
        new("aufkleber_rabe", "Tankaufkleber Rabe", StationKind.Werkbank, new[] { ("stoff", 1), ("holzkohle", 1) }, ("aufkleber_rabe", 1), 10, null, "Fahrzeuge"),
        new("aufkleber_rabenmark", "Tankaufkleber Rabenmark Rider", StationKind.Werkbank, new[] { ("stoff", 1), ("holzkohle", 1), ("schrott", 1) }, ("aufkleber_rabenmark", 1), 15, null, "Fahrzeuge"),
        // Benzin: Übergang bis Ölschiefer/Erdöl als Rohstoff kommt (Chemiestation, kleine Menge)
        new("benzin", "Benzin", StationKind.Chemie, new[] { ("holzkohle", 3), ("wasser", 1) }, ("benzin", 2), 30, null, "Fahrzeuge"),
        new("kochtopf", "Kochtopf", StationKind.Schmiede, new[] { ("blech", 1), ("schrott", 1) }, ("kochtopf", 1), 20, null, "Zubehör"),
        new("naegel", "Nägel (10)", StationKind.Schmiede, new[] { ("schrott", 1) }, ("naegel", 10), 8, null, "Werkstoffe"),
        new("blech", "Blechplatte", StationKind.Schmiede, new[] { ("schrott", 3), ("holzkohle", 1) }, ("blech", 1), 25, null, "Werkstoffe"),
        new("rohr", "Stahlrohr", StationKind.Schmiede, new[] { ("schrott", 3), ("holzkohle", 1) }, ("rohr", 1), 20, null, "Werkstoffe"),
        new("machete", "Machete", StationKind.Schmiede, new[] { ("blech", 1), ("holz", 1), ("stoff", 1) }, ("machete", 1), 40, null, "Waffen"),
        new("schaufel", "Schaufel", StationKind.Schmiede, new[] { ("holz", 2), ("schrott", 2), ("holzkohle", 1) }, ("schaufel", 1), 30, null, "Werkzeug"),
        new("spitzhacke", "Spitzhacke", StationKind.Schmiede, new[] { ("holz", 2), ("schrott", 4), ("holzkohle", 1) }, ("spitzhacke", 1), 45, null, "Werkzeug"),
        new("axt", "Axt", StationKind.Schmiede, new[] { ("holz", 2), ("schrott", 3), ("holzkohle", 1) }, ("axt", 1), 40, null, "Werkzeug"),
        new("vorschlaghammer", "Vorschlaghammer", StationKind.Schmiede, new[] { ("holz", 2), ("schrott", 6), ("holzkohle", 2) }, ("vorschlaghammer", 1), 60, "schmieden", "Werkzeug"),
        new("bau_blech_block", "Blechblock", StationKind.Schmiede, new[] { ("blech", 2), ("brett", 2), ("naegel", 4) }, ("bau_blech_block", 1), 20, null, "Bauteile"),
        new("bau_blech_boden", "Blechboden", StationKind.Schmiede, new[] { ("blech", 1), ("brett", 1), ("naegel", 2) }, ("bau_blech_boden", 1), 14, null, "Bauteile"),
        new("bau_blech_wand", "Blechwand", StationKind.Schmiede, new[] { ("blech", 1), ("brett", 1), ("naegel", 2) }, ("bau_blech_wand", 1), 14, null, "Bauteile"),
        // Chemiestation
        new("zement", "Zement", StationKind.Chemie, new[] { ("stein", 2), ("lehm", 1), ("holzkohle", 1) }, ("zement", 1), 40, null, "Werkstoffe"),
        new("antibiotika", "Antibiotika", StationKind.Chemie, new[] { ("laborbesteck", 1), ("wasser", 1), ("stoff", 1) }, ("antibiotika", 1), 90, "arznei", "Arznei"),
        new("sicherung", "Sicherung", StationKind.Chemie, new[] { ("schrott", 1), ("blech", 1) }, ("sicherung", 1), 30, "elektrik", "Elektrik"),
        // Betonmischer
        new("betonmischung", "Betonmischung (2)", StationKind.Betonmischer, new[] { ("zement", 1), ("stein", 2), ("wasser", 1) }, ("betonmischung", 2), 30, null, "Werkstoffe"),
        new("moertel", "Mörtel (3)", StationKind.Betonmischer, new[] { ("zement", 1), ("stein", 1), ("wasser", 1) }, ("moertel", 3), 20, null, "Werkstoffe"),
        new("bau_beton_block", "Betonblock", StationKind.Betonmischer, new[] { ("betonmischung", 2), ("rohr", 1) }, ("bau_beton_block", 1), 40, null, "Bauteile"),
        new("bau_beton_boden", "Betonboden", StationKind.Betonmischer, new[] { ("betonmischung", 1), ("naegel", 4) }, ("bau_beton_boden", 1), 30, null, "Bauteile"),
        new("bau_beton_wand", "Betonwand", StationKind.Betonmischer, new[] { ("betonmischung", 1), ("naegel", 4) }, ("bau_beton_wand", 1), 30, null, "Bauteile"),
    };

    /// <summary>Bausätze für Stationen.</summary>
    public static readonly Dictionary<string, StationKind> Kits = new()
    {
        ["lagerfeuer"] = StationKind.Lagerfeuer, ["werkbank"] = StationKind.Werkbank, ["schmiede"] = StationKind.Schmiede,
        ["chemiestation"] = StationKind.Chemie, ["betonmischer"] = StationKind.Betonmischer, ["schlafsack"] = StationKind.Schlafplatz,
        ["lagerkiste"] = StationKind.Lagerkiste, ["ballistiktisch"] = StationKind.Ballistik,
        ["kamin"] = StationKind.Kamin,
    };
    /// <summary>Grundfläche in Bau-Feldern (Breite × Tiefe, ungedreht). Werkbank 2 × 1 wie im Vorbild (Maßstab M-27, docs/MASSSTAB.md, B41-7).</summary>
    public static (int w, int d) Footprint(StationKind k) => k switch
    {
        StationKind.Werkbank or StationKind.Schmiede or StationKind.Chemie or StationKind.Ballistik or StationKind.Betonmischer => (2, 1),
        StationKind.Schlafplatz => (1, 2),
        _ => (1, 1),
    };

    /// <summary>Feldraster der Station: Drehung auf 90° gerastert, Mitte so verschoben, dass die Grundfläche genau auf Feldern liegt.
    /// x0/z0 = erstes Feld, nx/nz = Anzahl, cy = Feldhöhe; cx/cz/yaw = gerastete Lage.</summary>
    public static void StationGrid(StationKind k, float x, float y, float z, float yaw, out int x0, out int cy, out int z0, out int nx, out int nz, out float cx, out float cz, out float snapYaw)
    {
        int q = (int)MathF.Round(yaw / (MathF.PI / 2f));
        snapYaw = q * (MathF.PI / 2f);
        var (w, d) = Footprint(k);
        bool swap = (q & 1) != 0;
        nx = swap ? d : w; nz = swap ? w : d;
        x0 = (int)MathF.Round(x - nx / 2f); z0 = (int)MathF.Round(z - nz / 2f);
        cx = x0 + nx / 2f; cz = z0 + nz / 2f;
        cy = (int)MathF.Floor(y + 0.01f);
    }

    /// <summary>Belegt die Station dieses Feld? (ohne Listen, für die Bauprüfung)</summary>
    public static bool StationCovers(StationState st, (int x, int y, int z) c)
    {
        if (st.Removed) return false;
        StationGrid(st.Kind, st.X, st.Y, st.Z, st.Yaw, out int x0, out int cy, out int z0, out int nx, out int nz, out _, out _, out _);
        return c.y == cy && c.x >= x0 && c.x < x0 + nx && c.z >= z0 && c.z < z0 + nz;
    }

    /// <summary>Passt die Station hierher? Alle Felder der Grundfläche frei von Blöcken und anderen Stationen.</summary>
    public static bool StationFits(StationKind k, float x, float y, float z, float yaw, List<StationState> others, Func<(int x, int y, int z), bool> blocked,
        out float cx, out float cz, out float snapYaw)
    {
        StationGrid(k, x, y, z, yaw, out int x0, out int cy, out int z0, out int nx, out int nz, out cx, out cz, out snapYaw);
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                var c = (x0 + i, cy, z0 + j);
                if (blocked != null && blocked(c)) return false;
                foreach (var o in others) if (StationCovers(o, c)) return false;
            }
        return true;
    }

    public static string KitOf(StationKind k) => Kits.First(x => x.Value == k).Key;

    /// <summary>Was die Schmiede in ihren Bestand aufnimmt (Kapitel 08: Schmiede mit internem Materialbestand).</summary>
    public static readonly string[] ForgeStock = { "schrott", "holzkohle" };
    /// <summary>Lagerfeuer: Brennstoffe mit Brennzeit (Spielminuten) und Zubehör (Kapitel 05 Versorgung).</summary>
    public static readonly Dictionary<string, float> Fuel = new() { ["holz"] = 30f, ["holzkohle"] = 75f };
    public static readonly string[] FireTools = { "kochtopf" };
    /// <summary>Feuerstationen mit Brennstoff (Lagerfeuer, Kamin; Board M2-29).</summary>
    public static bool IsFire(StationKind k) => k is StationKind.Lagerfeuer or StationKind.Kamin;
    /// <summary>Rezeptliste einer Station: der Kamin kocht und brennt dasselbe wie das Lagerfeuer.</summary>
    public static StationKind RecipeKind(StationKind k) => k == StationKind.Kamin ? StationKind.Lagerfeuer : k;
    public static string[] Accepts(StationKind k) => RecipeKind(k) switch
    {
        StationKind.Schmiede => ForgeStock, StationKind.Lagerfeuer => Fuel.Keys.Concat(FireTools).ToArray(), _ => Array.Empty<string>(),
    };
    private static bool FromStock(StationState st, string id) => st.Kind == StationKind.Schmiede && ForgeStock.Contains(id);
    public static float FuelMinutes(StationState st) => st.Burn + Fuel.Sum(f => st.Stock.GetValueOrDefault(f.Key) * f.Value);

    /// <summary>Wissen (Kapitel 07): Name und Quelle. Gelernt durch Lesen von Forschungsunterlagen (verbraucht) oder Übung.</summary>
    public static readonly Dictionary<string, (string name, string source)> Knowledge = new Dictionary<string, (string, string)>(WeaponParts.Knowledge)
    {
        ["schmieden"] = ("Schmieden", "nach 5 hergestellten Werkzeugen oder Waffen an der Werkbank"),
        ["arznei"] = ("Arznei herstellen", "Forschungsunterlagen lesen"),
        ["elektrik"] = ("Elektrik", "Forschungsunterlagen lesen"),
    };

    public static Recipe Get(string id) => All.First(r => r.Id == id);
    public static Recipe Find(string id) => All.FirstOrDefault(r => r.Id == id);
    public static string StationName(StationKind k) => k switch { StationKind.Hand => "Handarbeit", StationKind.Lagerfeuer => "Lagerfeuer", StationKind.Werkbank => "Werkbank", StationKind.Schmiede => "Schmiede", StationKind.Chemie => "Chemiestation", StationKind.Schlafplatz => "Schlafplatz", StationKind.Lagerkiste => "Lagerkiste", StationKind.Ballistik => "Ballistiktisch", StationKind.Kamin => "Kamin", _ => "Betonmischer" };

    /// <summary>
    /// Größte herstellbare Anzahl bis <paramref name="limit"/> (0 = keins). Missing(n) ist in n monoton, daher Verdoppeln und
    /// Halbieren: höchstens ~14 Prüfungen statt bis zu 99 (Rucksackfenster, Leistungsprüfer 8.12.).
    /// </summary>
    public static int MaxCount(Recipe r, Inventory inv, HashSet<string> known, StationState st, int limit = 99)
    {
        if (Missing(r, inv, known, 1, st) != null) return 0;
        int lo = 1, hi = 2;
        while (hi <= limit && Missing(r, inv, known, hi, st) == null) { lo = hi; hi *= 2; }
        hi = Math.Min(hi, limit + 1);
        while (hi - lo > 1) { int m = (lo + hi) / 2; if (Missing(r, inv, known, m, st) == null) lo = m; else hi = m; }
        return Math.Min(lo, limit);
    }

    /// <summary>Fehlende Voraussetzungen als Text, null wenn herstellbar.</summary>
    public static string Missing(Recipe r, Inventory inv, HashSet<string> known, int count = 1, StationState st = null)
    {
        var parts = new List<string>();
        if (r.Tool != null && (st == null || st.Stock.GetValueOrDefault(r.Tool) <= 0)) parts.Add($"Zubehör {Inventory.Defs[r.Tool].Name} in der Station");
        if (r.Knowledge != null && !known.Contains(r.Knowledge)) parts.Add($"Wissen „{Knowledge[r.Knowledge].name}“ ({Knowledge[r.Knowledge].source})");
        foreach (var (id, n) in r.In)
        {
            bool stock = st != null && FromStock(st, id);
            int have = stock ? st.Stock.GetValueOrDefault(id) : inv.Count(id);
            if (have < n * count) parts.Add($"{n * count - have} × {Inventory.Defs[id].Name}" + (stock ? " im Schmiedebestand" : ""));
        }
        return parts.Count == 0 ? null : "fehlt: " + string.Join(", ", parts);
    }

    /// <summary>Einreihen: Zutaten sofort aus dem Gepäck buchen.</summary>
    public static string Enqueue(StationState st, Recipe r, Inventory inv, HashSet<string> known, int count = 1)
    {
        if (r.Station != RecipeKind(st.Kind)) return "falsche Station";
        var miss = Missing(r, inv, known, count, st);
        if (miss != null) return miss;
        if (st.Queue.Count >= 5) return "Warteschlange voll (5)";
        foreach (var (id, n) in r.In)
        {
            if (FromStock(st, id)) { st.Stock[id] -= n * count; if (st.Stock[id] <= 0) st.Stock.Remove(id); }
            else inv.Take(id, n * count);
        }
        var last = st.Queue.LastOrDefault();
        if (last != null && last.Recipe == r.Id) last.Count += count;
        else st.Queue.Add(new CraftJob { Recipe = r.Id, Count = count, Paid = r.In.ToDictionary(x => x.id, x => x.n) });
        return null;
    }

    /// <summary>Abbrechen: alle noch nicht fertigen Stücke eines Auftrags zurückgeben (genau einmal).</summary>
    public static void Cancel(StationState st, int index, Inventory inv)
    {
        if (index < 0 || index >= st.Queue.Count) return;
        var job = st.Queue[index];
        foreach (var (id, n) in job.Paid?.Select(kv => (kv.Key, kv.Value)) ?? Find(job.Recipe)?.In ?? Array.Empty<(string, int)>())
        {
            if (FromStock(st, id)) st.Stock[id] = st.Stock.GetValueOrDefault(id) + n * job.Count;
            else inv.Add(id, n * job.Count);
        }
        st.Queue.RemoveAt(index);
    }

    /// <summary>Aufträge mit Rezepten, die es nicht mehr gibt (z. B. „braten“, R-C1), entfernen: bezahlte Zutaten in die Ausgabe bzw. ins Gepäck.
    /// Beim Laden und vor jedem Fortschritt, damit Fenster und HUD nur bekannte Rezepte sehen. Gibt die Zahl entfernter Aufträge zurück.</summary>
    public static int PurgeRemoved(StationState st, Inventory handInv = null)
    {
        int n0 = st.Queue.Count;
        for (int k = st.Queue.Count - 1; k >= 0; k--)
        {
            var job = st.Queue[k];
            if (Find(job.Recipe) != null) continue;
            foreach (var (id, n) in job.Paid ?? new Dictionary<string, int>())
                if (st.Kind == StationKind.Hand && handInv != null) handInv.Add(id, n * job.Count);
                else st.Output[id] = st.Output.GetValueOrDefault(id) + n * job.Count;
            st.Queue.RemoveAt(k);
        }
        return n0 - st.Queue.Count;
    }

    /// <summary>Fortschritt in Spielminuten. Hand: Ergebnis direkt ins Gepäck. Gibt fertige Stücke zurück.</summary>
    public static List<(string id, int n)> Tick(StationState st, float minutes, Inventory handInv = null)
    {
        var done = new List<(string, int)>();
        int guard = 0;
        while (minutes > 0 && st.Queue.Count > 0 && guard++ < 100)
        {
            if (PurgeRemoved(st, handInv) > 0 && st.Queue.Count == 0) break;
            var job = st.Queue[0];
            var r = Get(job.Recipe);
            if (st.Kind != StationKind.Hand && !st.Output.ContainsKey(r.Out.id) && st.Output.Count >= StationState.OutputSlots) break;   // Ausgabe voll
            if (r.Tool != null && st.Stock.GetValueOrDefault(r.Tool) <= 0) break;                                                      // Zubehör entnommen
            float avail = minutes;
            if (IsFire(st.Kind))
            {
                if (st.Burn <= 0 && !Refuel(st)) break;                                                                                  // kein Brennstoff
                avail = MathF.Min(minutes, st.Burn);
            }
            float need = r.Minutes - job.Done;
            if (avail < need)
            {
                job.Done += avail; minutes -= avail;
                if (IsFire(st.Kind)) st.Burn -= avail;
                continue;
            }
            minutes -= need;
            if (IsFire(st.Kind)) st.Burn -= need;
            job.Done = 0; job.Count--;
            if (st.Kind == StationKind.Hand && handInv != null) handInv.Add(r.Out.id, r.Out.n, QualityOf(st.Kind));
            else st.Output[r.Out.id] = st.Output.GetValueOrDefault(r.Out.id) + r.Out.n;
            done.Add(r.Out);
            if (job.Count <= 0) st.Queue.RemoveAt(0);
        }
        return done;
    }

    /// <summary>Nächstes Stück Brennstoff anzünden (Holz zuerst, dann Holzkohle).</summary>
    private static bool Refuel(StationState st)
    {
        foreach (var (id, mins) in Fuel)
            if (st.Stock.GetValueOrDefault(id) > 0)
            {
                st.Stock[id]--; if (st.Stock[id] <= 0) st.Stock.Remove(id);
                st.Burn += mins;
                return true;
            }
        return false;
    }

    /// <summary>Ausgabe ins Gepäck nehmen.</summary>
    public static int Collect(StationState st, Inventory inv)
    {
        int n = 0;
        foreach (var (id, k) in st.Output) { inv.Add(id, k, QualityOf(st.Kind)); n += k; }
        st.Output.Clear();
        return n;
    }

    /// <summary>Stationsbestand füllen: Schmiede-Material, Lagerfeuer-Brennstoff (alles) oder Werkzeug (eins).</summary>
    public static int Deposit(StationState st, Inventory inv, string id, int max = int.MaxValue)
    {
        if (!Accepts(st.Kind).Contains(id)) return 0;
        int n = FireTools.Contains(id) ? Math.Min(1, inv.Count(id)) : Math.Min(max, inv.Count(id));
        if (FireTools.Contains(id) && st.Stock.GetValueOrDefault(id) > 0) return 0;
        if (n <= 0) return 0;
        inv.Take(id, n);
        st.Stock[id] = st.Stock.GetValueOrDefault(id) + n;
        return n;
    }

    public static int Withdraw(StationState st, Inventory inv)
    {
        int n = 0;
        foreach (var (id, k) in st.Stock) { inv.Add(id, k); n += k; }
        st.Stock.Clear();
        return n;
    }

    /// <summary>Qualität hergestellter Werkzeuge und Waffen je Station: Hand notdürftig, Werkbank einfach, Schmiede ordentlich.</summary>
    public static int QualityOf(StationKind k) => k switch { StationKind.Hand => 1, StationKind.Schmiede => 3, _ => 2 };

    /// <summary>Beste mitgeführte Nahkampfwaffe oder null (Faust).</summary>
    public static string WeaponOf(Inventory inv) => inv.Count("machete") > 0 ? "machete" : inv.Count("rohr") > 0 ? "rohr" : inv.Count("keule") > 0 ? "keule" : null;
    /// <summary>Waffen und Werkzeuge für die Hand aus data/waffen.json, schwächste zuerst (Gürtel v18 12a, Waffen-Rolle W1).</summary>
    public static string[] Weapons => _weapons ??= System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(
        System.Linq.Enumerable.OrderBy(System.Linq.Enumerable.Where(LordSurvival.Weapons.WeaponDefs.All.Values, d => d.Id != "faust" && Inventory.Defs.ContainsKey(d.Id)), d => d.Schaden), d => d.Id));
    private static string[] _weapons;
    /// <summary>Waffen, die man in die Hand nimmt: alle Einträge aus data/waffen.json außer den Fäusten (Waffen-Rolle W1, Gürtel v18 12a).</summary>
    public static bool IsWeapon(string id) => id != null && id != "faust" && LordSurvival.Weapons.WeaponDefs.Has(id);
    /// <summary>Waffe in der Hand: gewählte Waffe (aktiver Gürtelplatz oder „Ausrüsten“), sonst wie bisher die beste mitgeführte.</summary>
    public static string WeaponOf(Inventory inv, string held) => IsWeapon(held) && inv.Count(held) > 0 ? held : WeaponOf(inv);
    /// <summary>Grundschaden aus data/waffen.json (Waffen-Rolle W1).</summary>
    public static float BaseDamage(string w) => LordSurvival.Weapons.WeaponDefs.Get(w ?? "faust").Schaden;
    public static float Damage(Inventory inv) { var w = WeaponOf(inv); return BaseDamage(w) * (w == null ? 1f : inv.Effect(w)); }
    public static float Damage(Inventory inv, string held) { var w = WeaponOf(inv, held); return BaseDamage(w) * (w == null ? 1f : inv.Effect(w)); }

    /// <summary>Wartung an der Werkbank (UL-Werkstatt): Zustand wieder voll. Kosten: Holz für die Keule, sonst Schrott.</summary>
    public static (string id, int n) MaintainCost(string id) => id == "keule" ? ("holz", 1) : ("schrott", id == "vorschlaghammer" ? 3 : 2);
}
