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
        Kinds[BuildingKind.Police] = Grossbau.Police;   // POI-Bauer 3 (Großbauten)
        PlanKinds[BuildingKind.Police] = Grossbau.PolicePlan;
        KindOpenings[BuildingKind.Police] = Grossbau.PoliceOpenings;
        Variants[BuildingKind.Police] = b => Polizeiwache.FormName[Polizeiwache.Grundform(b).form];
        Kinds[BuildingKind.School] = Grossbau.School;
        PlanKinds[BuildingKind.School] = Grossbau.SchoolPlan;
        KindOpenings[BuildingKind.School] = Grossbau.SchoolOpenings;
        Variants[BuildingKind.School] = b => Schule.FormName[Schule.Grundform(b).form];
        Kinds[BuildingKind.BunkerTop] = Grossbau.BunkerTop;
        PlanKinds[BuildingKind.BunkerTop] = Grossbau.BunkerTopPlan;
        KindOpenings[BuildingKind.BunkerTop] = Grossbau.BunkerTopOpenings;
        Variants[BuildingKind.BunkerTop] = b => Bunkeroberbau.FormName[Bunkeroberbau.Grundform(b).form];
        Kinds[BuildingKind.MilitaryBase] = Grossbau.MilitaryBase;
        PlanKinds[BuildingKind.MilitaryBase] = Grossbau.MilitaryBasePlan;
        KindOpenings[BuildingKind.MilitaryBase] = Grossbau.MilitaryBaseOpenings;
        Variants[BuildingKind.MilitaryBase] = b => Militaer.FormName[Militaer.Grundform(b).form];
        Kinds[BuildingKind.Prison] = Grossbau.Prison;
        PlanKinds[BuildingKind.Prison] = Grossbau.PrisonPlan;
        KindOpenings[BuildingKind.Prison] = Grossbau.PrisonOpenings;
        Variants[BuildingKind.Prison] = b => Gefaengnis.FormName[Gefaengnis.Grundform(b).form];
        Kinds[BuildingKind.Hospital] = Grossbau.Hospital;
        PlanKinds[BuildingKind.Hospital] = Grossbau.HospitalPlan;
        KindOpenings[BuildingKind.Hospital] = Grossbau.HospitalOpenings;
        Variants[BuildingKind.Hospital] = b => Krankenhaus.FormName[Krankenhaus.Grundform(b).form];
        Kinds[BuildingKind.FireStation] = Grossbau.FireStation;
        PlanKinds[BuildingKind.FireStation] = Grossbau.FireStationPlan;
        KindOpenings[BuildingKind.FireStation] = Grossbau.FireStationOpenings;
        Variants[BuildingKind.FireStation] = b => Feuerwache.FormName[Feuerwache.Grundform(b).form];
    }
}
