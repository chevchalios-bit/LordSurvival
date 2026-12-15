using System;
using System.Collections.Generic;

namespace LordSurvival.Vehicles;

/// <summary>Fahrzeugklassen nach Master v19 Kap. 11h („Fahrrad: leise, ohne Treibstoff, wenig Stauraum. Motorrad: schnell und wendig …“).</summary>
public enum VehicleClass : byte { Fahrrad, Motorrad, Kleinwagen, Limousine, Kombi, Pickup, Gelaendewagen, Lkw }

/// <summary>
/// Fahrwerte und Teile einer Fahrzeugart (Master v19 Kap. 11a: „Jedes Fahrzeug erhält eigene Masse, Schwerpunktlage, Radstand,
/// Antrieb, Lenkeinschlag und Bremsleistung.“). Gemeinsam für alle Klassen, damit Motorrad und später Pkw denselben Code nutzen.
/// Längen in Metern, Geschwindigkeiten in m/s, Winkel in Grad.
/// </summary>
public sealed record VehicleDef
{
    public string Id = "";
    public string Name = "";
    public VehicleClass Klasse;
    /// <summary>Passform der Teile (11h): ein Teil passt nur in Fahrzeuge seiner Passform.</summary>
    public string Passform = "";
    public string Modell = "";
    public float MasseKg;
    public float Radstand;
    public float Radradius;
    /// <summary>Höhe des Schwerpunkts über dem Boden (für Neigung in Kurven, 11a).</summary>
    public float Schwerpunkt;
    public float Tempo, TempoSprint, TempoRueck;
    public float Beschleunigung, Bremsen, Rollen;
    public float LenkMax, LenkRate;
    public float NeigungMax;
    /// <summary>Kurbelumdrehungen je Radumdrehung (Übersetzung; 0 = keine Kurbel).</summary>
    public float Kurbel;
    /// <summary>Sitz: Fußpunkt der Figur relativ zum Fahrzeugursprung (x seitlich, y hoch, z vorn = −Z) und Augenhöhe darüber.</summary>
    public float SitzZ, SitzY, Auge;
    /// <summary>Ausdauer je Sekunde beim Sprinttreten (zusätzlich zum Sprintverbrauch von Survival).</summary>
    public float SprintAusdauer;
    public float Laerm, LaermSprint;
    public int Stauraum;
    public float Haltbarkeit;
    public bool Treibstoff;
    /// <summary>Tankinhalt in Litern und Verbrauch in L/100 km bei Reisefahrt (Sprint/Vollgas ×1,6). Nur mit Treibstoff.</summary>
    public float TankLiter, Verbrauch;
    /// <summary>Kollisionsquader: Breite und Höhe (m), Unterkante 0,30 m über dem Boden (Stufen); Länge aus Radstand und Rädern.</summary>
    public float BoxBreite = 0.32f, BoxHoehe = 0.85f;
    /// <summary>Ständer: Klappwinkel beim Fahren (Grad um die Querachse, Ruhelage im Modell = ausgeklappt).</summary>
    public float StaenderKlapp = -100f;
    /// <summary>Hinweis beim Aufsteigen (Steuerung).</summary>
    public string Steuerung = "";
    /// <summary>Tank-Aufkleber (Lord 15.12.): Gegenstand → Basisfarbe mit Motiv. Ersetzt die Textur <see cref="AufkleberZiel"/> am Modell.</summary>
    public System.Collections.Generic.Dictionary<string, string> Aufkleber = new();
    /// <summary>Name der Basisfarb-Textur des Tanks (Teil des Ressourcenpfads), die ein Aufkleber ersetzt.</summary>
    public string AufkleberZiel = "";
    /// <summary>Pflichtteile (11i): ohne sie fährt das Fahrzeug nicht.</summary>
    public string[] Pflichtteile = Array.Empty<string>();

    /// <summary>Fahrrad nach Vorbild 7 Days to Die (Tempo 6 / Sprint 8,5, 10 Plätze, ohne Benzin) und realen Maßen (28-Zoll-Rad, Radstand 1,135 m).
    /// Modell: Fab „Vintage Roadster Bicycle“ (EmberAssets, gratis), umgebaut mit tools/fahrzeuge/fahrrad_fab_bau.py.</summary>
    public static readonly VehicleDef Fahrrad = new()
    {
        Id = "fahrrad", Name = "Fahrrad", Klasse = VehicleClass.Fahrrad, Passform = "fahrrad",
        Modell = "res://assets/fahrzeuge/fahrrad/fahrrad.glb",
        MasseKg = 17f, Radstand = 1.135f, Radradius = 0.355f, Schwerpunkt = 0.95f,
        Tempo = 6.0f, TempoSprint = 8.5f, TempoRueck = 1.2f,
        Beschleunigung = 3.2f, Bremsen = 6.5f, Rollen = 0.35f,
        LenkMax = 32f, LenkRate = 140f, NeigungMax = 28f,
        Kurbel = 0.45f,
        SitzZ = 0.12f, SitzY = 0.0f, Auge = 1.64f,   // Oberkörper nach vorn geneigt: Augen über dem Tretlager, Hände erreichen den Lenker
        SprintAusdauer = 4f,
        Laerm = 4f, LaermSprint = 9f,
        Stauraum = 10, Haltbarkeit = 700f, Treibstoff = false,
        Pflichtteile = new[] { "rahmen", "kette", "reifen", "bremsen", "lenker" },   // Master v19 Kap. 11i
        StaenderKlapp = -63.8f,   // aus fahrrad_fab_bau.py
        Steuerung = "W treten, S bremsen, Maus/A/D lenken, Umschalt schneller, Leertaste Handbremse, E absteigen.",
    };

    /// <summary>Enduro-Motorrad (Lord 15.12. „am Motorrad weiter“; Master v19 Kap. 11h „schnell und wendig, wenig Stauraum, verlangt Balance“).
    /// Vorbild 7 Days to Die (Motorrad: Tempo 9 / Turbo 14 m/s, Benzin, kleiner Stauraum), Maße einer realen Enduro
    /// (Radstand 1,48 m, Rad Ø 0,71 m, ~120 kg, Tank 12 L, ~3,5 L/100 km). Kein Treten: Kraft = Benzin im Tank.</summary>
    public static readonly VehicleDef Motorrad = new()
    {
        Id = "motorrad", Name = "Motorrad", Klasse = VehicleClass.Motorrad, Passform = "motorrad",
        Modell = "res://assets/fahrzeuge/motorrad/motorrad.glb",
        MasseKg = 120f, Radstand = 1.48f, Radradius = 0.354f, Schwerpunkt = 0.62f,
        Tempo = 9.0f, TempoSprint = 14.0f, TempoRueck = 1.0f,
        Beschleunigung = 5.5f, Bremsen = 8.0f, Rollen = 0.6f,
        LenkMax = 30f, LenkRate = 120f, NeigungMax = 42f,
        Kurbel = 0f,
        SitzZ = 0.16f, SitzY = 0.0f, Auge = 1.62f,   // Sattel hinter der Mitte, aufrechte Enduro-Haltung
        SprintAusdauer = 0f,
        Laerm = 25f, LaermSprint = 40f,   // Motor: Zombies hören es weit (7 Days: Fahrzeuge locken an)
        Stauraum = 6, Haltbarkeit = 1500f, Treibstoff = true,
        TankLiter = 12f, Verbrauch = 3.5f,
        BoxBreite = 0.50f, BoxHoehe = 0.95f,
        // Master v19 Kap. 11i (Motor, Batterie, Reifen, Bremsen, Lenkung, Tank); luftgekühlt ohne Kühler, Getriebe im Motorblock;
        // Zündung mit Schlüssel/Kurzschluss und Kleinteile folgen mit dem Fahrzeugmenü
        Pflichtteile = new[] { "rahmen", "motor", "batterie", "reifen", "bremsen", "lenker", "tank" },
        Aufkleber = new() { ["aufkleber_rabe"] = "res://assets/fahrzeuge/motorrad/aufkleber/tank_rabe.jpg", ["aufkleber_rabenmark"] = "res://assets/fahrzeuge/motorrad/aufkleber/tank_rabenmark.jpg" },
        AufkleberZiel = "motorrad_m01_basecolor",
        Steuerung = "W Gas, S bremsen, Maus/A/D lenken, Umschalt Vollgas, Leertaste Handbremse, E absteigen.",
    };

    public static readonly Dictionary<string, VehicleDef> All = new() { [Fahrrad.Id] = Fahrrad, [Motorrad.Id] = Motorrad };
}
