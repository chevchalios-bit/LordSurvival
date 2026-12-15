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
    /// <summary>Pflichtteile (11i): ohne sie fährt das Fahrzeug nicht.</summary>
    public string[] Pflichtteile = Array.Empty<string>();

    /// <summary>Fahrrad nach Vorbild 7 Days to Die (Tempo 6 / Sprint 8,5, 10 Plätze, ohne Benzin) und realen Maßen (28-Zoll-Rad, Radstand 1,10 m).</summary>
    public static readonly VehicleDef Fahrrad = new()
    {
        Id = "fahrrad", Name = "Fahrrad", Klasse = VehicleClass.Fahrrad, Passform = "fahrrad",
        Modell = "res://assets/fahrzeuge/fahrrad/fahrrad.glb",
        MasseKg = 17f, Radstand = 1.10f, Radradius = 0.35f, Schwerpunkt = 0.95f,
        Tempo = 6.0f, TempoSprint = 8.5f, TempoRueck = 1.2f,
        Beschleunigung = 3.2f, Bremsen = 6.5f, Rollen = 0.35f,
        LenkMax = 32f, LenkRate = 140f, NeigungMax = 28f,
        Kurbel = 0.45f,
        SitzZ = 0.12f, SitzY = 0.0f, Auge = 1.64f,   // Oberkörper nach vorn geneigt: Augen über dem Tretlager, Hände erreichen den Lenker
        SprintAusdauer = 4f,
        Laerm = 4f, LaermSprint = 9f,
        Stauraum = 10, Haltbarkeit = 700f, Treibstoff = false,
        Pflichtteile = new[] { "rahmen", "kette", "reifen", "bremsen", "lenker" },   // Master v19 Kap. 11i
    };

    public static readonly Dictionary<string, VehicleDef> All = new() { [Fahrrad.Id] = Fahrrad };
}
