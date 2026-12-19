using System.Collections.Generic;
using System.Linq;
using LordSurvival.Actors;

namespace LordSurvival.UI.Kit;

/// <summary>Darstellungsdaten je Gegenstand: Symbol, Gruppe, Stapelgröße. Reine Oberfläche, die Spielregeln stehen in Inventory/Craft.</summary>
public static class UiItems
{
    private static readonly Dictionary<string, string> IconOf = new()
    {
        ["konserve"] = "dose", ["wasser"] = "flasche", ["brunnenwasser"] = "flasche", ["teichwasser"] = "flasche", ["leere_flasche"] = "flasche_leer",
        ["verband"] = "verband", ["schiene"] = "schiene", ["stoff"] = "stoff", ["schrott"] = "schrott", ["holz"] = "holz", ["rohr"] = "nagel",
        ["vorschlaghammer"] = "hammer", ["spitzhacke"] = "spitzhacke", ["axt"] = "axt", ["schaufel"] = "schaufel", ["sicherung"] = "sicherung",
        ["schatzkarte"] = "karte", ["antibiotika"] = "pille", ["forschungsakte"] = "akte", ["laborbesteck"] = "kolben", ["auftragsgut"] = "paket",
        ["makarov_pm"] = "pistole", ["munition_9x18"] = "huelse", ["marken"] = "muenze", ["keule"] = "keule", ["machete"] = "messer", ["naegel"] = "nagel", ["brett"] = "brett", ["blech"] = "blech",
        ["holzkohle"] = "kohle", ["eintopf"] = "eintopf", ["lagerfeuer"] = "feuer", ["werkbank"] = "werkbank", ["schmiede"] = "amboss",
        ["chemiestation"] = "kolben", ["betonmischer"] = "mischer", ["schlafsack"] = "schlafsack", ["kochtopf"] = "topf", ["stein"] = "stein",
        ["geschossspitze"] = "geschoss", ["patronenhuelse"] = "huelse", ["schiesspulver"] = "pulver", ["bleischrott"] = "schrott", ["messingschrott"] = "schrott",
        ["salpeter"] = "kristall", ["schwefel"] = "kristall", ["teil_pistole_rahmen"] = "pistole", ["teil_pistole_schlitten"] = "pistole", ["teil_pistole_lauf"] = "lauf",
        ["teil_pistole_magazin"] = "magazin", ["teil_federsatz"] = "feder", ["ballistiktisch"] = "werkbank",
        ["batterie"] = "batterie", ["benzin"] = "kanister", ["fahrrad"] = "fahrzeug", ["motorrad"] = "fahrzeug", ["quad"] = "fahrzeug",
        ["fahrradrahmen"] = "fahrzeug", ["motorradrahmen"] = "fahrzeug", ["quadrahmen"] = "fahrzeug", ["fahrradlenker"] = "fahrzeug", ["motorradlenker"] = "fahrzeug",
        ["fahrradrad"] = "rad", ["motorradrad"] = "rad", ["quadrad"] = "rad", ["fahrradkette"] = "seil", ["motorradmotor"] = "mischer",
        ["kamin"] = "feuer", ["aufkleber_rabe"] = "stern", ["aufkleber_rabenmark"] = "stern",
        ["lehm"] = "stein", ["zement"] = "sack", ["betonmischung"] = "sack", ["moertel"] = "sack", ["ziegel"] = "ziegel",
    };

    public static string Icon(string id) => id == null ? null : id.StartsWith("bau_") ? "block" : IconOf.TryGetValue(id, out var ic) ? ic : StromIcon(id);

    /// <summary>Strom, Fallen, Geschütze (Master v19 Kap. 11, 10g): eigene Symbole aus dem vorhandenen Satz, bis Modellbilder der Block-Bauer da sind.</summary>
    static string StromIcon(string id) =>
        id.StartsWith("batterie_") ? "batterie" : id.StartsWith("generator_") ? "mischer" : id.StartsWith("geschuetz_") ? "pistole" : id.StartsWith("munition_") ? "huelse"
        : id.StartsWith("solar_") ? "blech" : id.StartsWith("wind_") ? "rad" : id == "flammenfalle" ? "feuer" : id == "mine_druck" ? "schrott"
        : id.StartsWith("elektrozaun_") || id.StartsWith("klingenfalle_") || id.StartsWith("stachelfalle_") || id == "pfeilfalle" ? "nagel" : "paket";

    /// <summary>Gruppe für Filter und Infotafel („Arznei“, „Werkzeug“ …).</summary>
    public static string Group(string id)
    {
        if (id == null) return "";
        if (id.StartsWith("bau_")) return "Bauteil";
        if (Craft.Kits.ContainsKey(id)) return "Station";
        if (Inventory.IsDurable(id)) return id is "keule" or "machete" or "rohr" or "makarov_pm" ? "Waffe" : "Werkzeug";   // Schusswaffen sind Waffen (Lord 11.12.)
        return id switch
        {
            "verband" or "schiene" or "antibiotika" => "Arznei",
            "konserve" or "eintopf" or "wasser" or "brunnenwasser" or "teichwasser" => "Nahrung",
            "holz" or "stoff" or "schrott" or "stein" or "lehm" or "brett" or "blech" or "naegel" or "zement" or "betonmischung" or "moertel" or "ziegel" or "holzkohle" or "laborbesteck" => "Rohstoff",
            "kochtopf" => "Zubehör",
            "fahrrad" or "fahrradrahmen" or "fahrradlenker" or "fahrradrad" or "fahrradkette"
                or "motorrad" or "motorradrahmen" or "motorradlenker" or "motorradrad" or "motorradmotor" or "batterie" or "benzin" or "aufkleber_rabe" or "aufkleber_rabenmark" or "quad" or "quadrahmen" or "quadrad" => "Fahrzeug",
            _ => "Sonstiges",
        };
    }

    /// <summary>Filter im Inventar (UL: Waffen, Werkzeug, Arznei, Nahrung, Rohstoffe, Bauteile).</summary>
    public static readonly string[] Filters = { "Alle", "Waffe", "Werkzeug", "Arznei", "Nahrung", "Rohstoff", "Bauteil" };

    /// <summary>Stapelgröße für die Fächeransicht. Haltbare Stücke liegen einzeln.</summary>
    public static int Stack(string id)
    {
        if (Inventory.IsDurable(id)) return 1;
        if (id is "naegel" or "marken") return 500;
        if (id.StartsWith("bau_")) return 25;
        var m = Inventory.Defs.TryGetValue(id, out var d) ? d.Mass : 1f;
        return m >= 4f ? 5 : m >= 1f ? 50 : 100;
    }

    /// <summary>Symbol je Rezeptkategorie.</summary>
    public static string CategoryIcon(string cat) => cat switch
    {
        "Arznei" => "verband", "Waffen" => "axt", "Werkzeug" => "hammer", "Stationen" => "feuer", "Bauteile" => "block", "Werkstoffe" => "brett",
        "Versorgung" => "topf", "Brennstoffe" => "kohle", "Wiederverwertung" => "schrott", "Zubehör" => "topf", "Elektrik" => "sicherung", _ => "alle",
    };

    /// <summary>Taste eines Gürtelplatzes: 1–9, dann 0 (Lord 6.12.: zehn Plätze).</summary>
    public static string BeltKey(int k) => k == 9 ? "0" : (k + 1).ToString();

    public static string Name(string id) => Inventory.Defs.TryGetValue(id, out var d) ? d.Name : id;

    /// <summary>Rezept, das diesen Gegenstand herstellt (für „Hergestellt an“).</summary>
    public static Recipe MadeBy(string id) => Craft.All.FirstOrDefault(r => r.Out.id == id);
}
