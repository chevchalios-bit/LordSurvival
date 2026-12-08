using System;
using System.Collections.Generic;

namespace LordSurvival.World;

/// <summary>
/// Anmeldung weiterer POI-Arten aus Blöcken (lordsurvival/poi/BAUANLEITUNG.md). Je Art eine Datei Poi/&lt;Art&gt;.cs mit
/// <c>internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)</c>, hier eine Zeile <c>Kinds[BuildingKind.X] = Art.Design;</c>.
/// Neue Arten gehören zu ls-gen-3.1 (Version vergibt der POI-Designer); ls-gen-3.0 bleibt unverändert.
/// </summary>
public static partial class PoiBlocks
{
    /// <summary>Variante einer angemeldeten Art für Vorschau und Prüfung (z. B. „Baeckerei Satteldach“), leer bei Grundarten.</summary>
    public static readonly Dictionary<BuildingKind, Func<Building, string>> Variants = new();
    public static string VariantOf(Building b) => Variants.TryGetValue(b.Kind, out var f) ? f(b) : "";

    static partial void RegisterKinds()
    {
        // POI-Bauer 2 (Gewerbe, POI-Plan P3)
        Kinds[BuildingKind.Shop] = (w, b, p, r) => { Laden.Design(w, b, p, r); Gewerbe.Finish(w, b, p, r); };
        PlanKinds[BuildingKind.Shop] = Laden.Plan;
        KindOpenings[BuildingKind.Shop] = Laden.Openings;
        Kinds[BuildingKind.Workshop] = (w, b, p, r) => { Werkstatt.Design(w, b, p, r); Gewerbe.Finish(w, b, p, r); };
        PlanKinds[BuildingKind.Workshop] = Werkstatt.Plan;
        KindOpenings[BuildingKind.Workshop] = Werkstatt.Openings;
        Kinds[BuildingKind.RestStop] = (w, b, p, r) => { Raststaette.Design(w, b, p, r); Gewerbe.Finish(w, b, p, r); };
        PlanKinds[BuildingKind.RestStop] = Raststaette.Plan;
        KindOpenings[BuildingKind.RestStop] = Raststaette.Openings;
        Kinds[BuildingKind.Supermarket] = (w, b, p, r) => { Supermarkt.Design(w, b, p, r); Gewerbe.Finish(w, b, p, r); };
        PlanKinds[BuildingKind.Supermarket] = Supermarkt.Plan;
        KindOpenings[BuildingKind.Supermarket] = Supermarkt.Openings;
        Variants[BuildingKind.Supermarket] = b => $"Supermarkt {Supermarkt.FormName(Supermarkt.FormOf(b))}";
        Variants[BuildingKind.RestStop] = b => $"Raststätte {Raststaette.FormName(Raststaette.FormOf(b))}";
        Variants[BuildingKind.Workshop] = b => $"Werkstatt {Werkstatt.FormName(Werkstatt.FormOf(b))}";
        Variants[BuildingKind.Shop] = b => $"{Laden.ArtOf(b)} {Laden.FormName(Laden.FormOf(b))}";
    }
}
