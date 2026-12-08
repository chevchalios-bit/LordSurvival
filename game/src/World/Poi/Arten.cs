namespace LordSurvival.World;

/// <summary>
/// Anmeldung weiterer POI-Arten aus Blöcken (lordsurvival/poi/BAUANLEITUNG.md). Je Art eine Datei Poi/&lt;Art&gt;.cs mit
/// <c>internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)</c>, hier eine Zeile <c>Kinds[BuildingKind.X] = Art.Design;</c>.
/// Neue Arten gehören zu ls-gen-3.1 (Version vergibt der POI-Designer); ls-gen-3.0 bleibt unverändert.
/// </summary>
public static partial class PoiBlocks
{
    static partial void RegisterKinds()
    {
        // POI-Bauer 1 (ländlich, P2): Bauernhaus, Scheune, Stall, Schuppen, Unterstand; Hof als Gruppe in Poi/Hof.cs
        Kinds[BuildingKind.Farmhouse] = Bauernhaus.Design; PlanKinds[BuildingKind.Farmhouse] = Bauernhaus.Plan;
        Kinds[BuildingKind.Barn] = Scheune.Design; PlanKinds[BuildingKind.Barn] = Scheune.Plan; KindOpenings[BuildingKind.Barn] = Scheune.Openings;
        Kinds[BuildingKind.Stable] = Stall.Design; PlanKinds[BuildingKind.Stable] = Stall.Plan; KindOpenings[BuildingKind.Stable] = Stall.Openings;
        Kinds[BuildingKind.Shed] = Schuppen.Design; PlanKinds[BuildingKind.Shed] = Schuppen.Plan; KindOpenings[BuildingKind.Shed] = Schuppen.Openings;
        Kinds[BuildingKind.Shelter] = Unterstand.Design; PlanKinds[BuildingKind.Shelter] = Unterstand.Plan; KindOpenings[BuildingKind.Shelter] = Unterstand.Openings;
    }
}
