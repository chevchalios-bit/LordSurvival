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
        // Tankstelle (POI-Designer 9.12.): greift erst, wenn PoiBlocks.Design GasStation an die Arten gibt (Version legt der POI-Designer fest)
        Kinds[BuildingKind.GasStation] = (w, b, p, r) => { Tankstelle.Design(w, b, p, r); Gewerbe.Finish(w, b, p, r); };
        PlanKinds[BuildingKind.GasStation] = Tankstelle.Plan;
        KindOpenings[BuildingKind.GasStation] = Tankstelle.Openings;
        Variants[BuildingKind.GasStation] = b => $"Tankstelle {Tankstelle.FormName(Tankstelle.FormOf(b))}";
        Variants[BuildingKind.Shop] = b => $"{Laden.ArtOf(b)} {Laden.FormName(Laden.FormOf(b))}";

        // POI-Bauer 1 (ländlich, P2): Bauernhaus, Scheune, Stall, Schuppen, Unterstand; Hof als Gruppe in Poi/Hof.cs
        Kinds[BuildingKind.Farmhouse] = Streugut.With(Bauernhaus.Design); PlanKinds[BuildingKind.Farmhouse] = Bauernhaus.Plan; KindOpenings[BuildingKind.Farmhouse] = Bauernhaus.Openings;
        Kinds[BuildingKind.Barn] = Streugut.With(Scheune.Design); PlanKinds[BuildingKind.Barn] = Scheune.Plan; KindOpenings[BuildingKind.Barn] = Scheune.Openings;
        Kinds[BuildingKind.Stable] = Streugut.With(Stall.Design); PlanKinds[BuildingKind.Stable] = Stall.Plan; KindOpenings[BuildingKind.Stable] = Stall.Openings;
        Kinds[BuildingKind.Shed] = Streugut.With(Schuppen.Design); PlanKinds[BuildingKind.Shed] = Schuppen.Plan; KindOpenings[BuildingKind.Shed] = Schuppen.Openings;
        Kinds[BuildingKind.Shelter] = Streugut.With(Unterstand.Design); PlanKinds[BuildingKind.Shelter] = Unterstand.Plan; KindOpenings[BuildingKind.Shelter] = Unterstand.Openings;
        Variants[BuildingKind.Farmhouse] = b => new[] { "Musterhaus gestrichen", "Musterhaus Holz verwittert", "Musterhaus Ziegel-EG" }[LandBau.Variant(b, 3)];
        Variants[BuildingKind.Barn] = b => new[] { "Durchfahrt", "Holz Remise offen", "Ziegelsockel Remise zu" }[LandBau.Variant(b, 3)];
        Variants[BuildingKind.Stable] = b => new[] { "Ziegel", "Putz Futterkammer", "Holz Remise" }[LandBau.Variant(b, 3)];
        Variants[BuildingKind.Shed] = b => new[] { "Holz Brennholz", "Ziegel Doppeltuer", "Holz Vordach" }[LandBau.Variant(b, 3)];
        Variants[BuildingKind.Shelter] = b => new[] { "Holzlager", "Wagenremise", "Geraetehalle" }[LandBau.Variant(b, 3)];
    }
}
