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
