using System;
using System.Collections.Generic;

namespace LordSurvival.Vehicles;

/// <summary>Fahrzeugklassen nach Master v19 Kap. 11h („Fahrrad: leise, ohne Treibstoff, wenig Stauraum. Motorrad: schnell und wendig …“).</summary>
public enum VehicleClass : byte { Fahrrad, Motorrad, Kleinwagen, Limousine, Kombi, Pickup, Gelaendewagen, Lkw, Quad }   // neue Klassen hinten anhängen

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
    /// <summary>Augen vor dem Sitzpunkt (m, waagerecht in Fahrtrichtung): Oberkörper nach vorn gebeugt, Kopf über dem Tank/Lenker.</summary>
    public float AugeVor;
    /// <summary>Handknochen-Lage am Lenker aus 7 Days (vehicles.xml IKHand*Rotation am Lenker-Transform, nach Godot umgerechnet:
    /// Fahrzeugrahmen bei Lenkung 0, X/Y/Z-Spalten). null = Hand rollt frei um den Griff (Lenkrad).</summary>
    public Godot.Basis? Hand7L, Hand7R;
    /// <summary>Sitz seitlich (m, negativ = links; Pkw: Fahrer links).</summary>
    public float SitzX;
    /// <summary>Lenker/Lenkrad dreht sich um Radeinschlag × Faktor (Quad 1,4; Pkw-Lenkrad mehr, aber begrenzt, damit die Hände am Kranz bleiben).</summary>
    public float LenkradFaktor = 1.4f;
    /// <summary>Verschiebung der Ego-Arm-Wurzel zum Auge (m, Kamera-Raum). Schultern liegen hinter/unter dem Auge, sonst sieht man das offene Ende der Sichtmodell-Arme (PC-Bild 15.12. 16:43). Standard: Schultergelenke ±17 cm, 20 cm unter, 2 cm hinter dem Auge; Auto 0 (17 cm unter, 3 cm vor).</summary>
    public Godot.Vector3 Oberkoerper = new(0f, -0.03f, 0.05f);
    /// <summary>Lenkrad: bis zu diesem Winkel (Grad) drehen die Hände mit, darüber gleitet der Kranz durch die Hände (Schiebe-Ziehe-Lenken).</summary>
    public float HandMitdrehen = 90f;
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
    /// <summary>Räder: 2 = Einspurmodell (<see cref="TwoWheelSim"/>), 4 = Rad-Physik mit Starrkörper (<see cref="VierradPhysik"/>).</summary>
    public int Raeder = 2;
    /// <summary>Vierrad: Spurweite (m), Federweg je Richtung (m, Ruhelage = Mitte), Dämpfungsmaß ζ, Reifenhaftung trocken,
    /// Motorleistung (kW) und größte Zugkraft (N), Allrad, Luftwiderstand c_w·A (m²), Stabilisator (Anteil der Federrate).</summary>
    public float Spur, Federweg = 0.1f, Daempfung = 0.35f, Haftung = 1.0f, LeistungKW, Zugkraft, CwA = 0.8f, Stabi = 0.5f;
    public bool Allrad;
    /// <summary>Vierrad: Reifenbreite (m) für Spurbreite und Flächendruck; Bodenfreiheit (m) – tiefere Spuren lassen das Fahrzeug aufsitzen.</summary>
    public float ReifenBreite = 0.2f, Bodenfreiheit = 0.22f;
    /// <summary>Vierrad: Fahrgestell-Quader (Breite, Höhe, Länge, Unterkante über dem Boden).</summary>
    public float KastenLaenge, KastenUnten = 0.32f;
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
        SitzZ = 0.12f, SitzY = 0.0f, Auge = 1.60f, AugeVor = -0.10f,
        Hand7L = new(new(-0.034f, 0.075f, 0.997f), new(0.005f, 0.997f, -0.075f), new(-0.999f, 0.003f, -0.034f)),   // 7 Days vehicleBicycle
        Hand7R = new(new(-0.073f, -0.115f, -0.991f), new(0.018f, -0.993f, 0.114f), new(-0.997f, -0.01f, 0.074f)),   // Oberkörper nach vorn geneigt: Augen über dem Tretlager, Hände erreichen den Lenker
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
        SitzZ = 0.16f, SitzY = 0.0f, Auge = 1.64f, AugeVor = 0.06f,
        Hand7L = new(new(0.13f, -0.262f, 0.956f), new(-0.216f, 0.934f, 0.285f), new(-0.968f, -0.244f, 0.064f)),   // 7 Days vehicleMotorcycle
        Hand7R = new(new(0.226f, 0.384f, -0.895f), new(-0.163f, -0.891f, -0.423f), new(-0.96f, 0.241f, -0.139f)),   // Sattel hinter der Mitte, aufrechte Enduro-Haltung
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

    /// <summary>Quad (Lord 15.12., Plan Fahrzeugphysik Schritt 3: erstes Vierrad). Reale Werte eines 300er-Arbeits-ATV: ~280 kg, Radstand 1,45 m,
    /// Spur 0,75 m (Radmitten), 25-Zoll-Reifen, ~15 kW, Hinterradantrieb, 15 L Tank, ~6 L/100 km. Master v19 Kap. 11h: zwischen Motorrad
    /// (wendig, wenig Stauraum) und Pkw: geländegängig, mehr Stauraum (Gepäckträger), kippt nicht wie ein Zweirad, aber bei Tempo in Kurven.</summary>
    public static readonly VehicleDef Quad = new()
    {
        Id = "quad", Name = "Quad", Klasse = VehicleClass.Quad, Passform = "quad",
        Modell = "res://assets/fahrzeuge/quad/quad.glb",
        Raeder = 4, MasseKg = 280f, Radstand = 1.445f, Spur = 0.75f, Radradius = 0.296f, Schwerpunkt = 0.45f,   // Motor und Getriebe sitzen tief
        Tempo = 12f, TempoSprint = 18f, TempoRueck = 3f,
        Beschleunigung = 4f, Bremsen = 7.5f, Rollen = 0.4f,
        LenkMax = 32f, LenkRate = 110f, NeigungMax = 0f, LenkradFaktor = 1f,   // Lenker direkt auf der Lenksäule
        ReifenBreite = 0.25f, Bodenfreiheit = 0.25f, Federweg = 0.10f, Daempfung = 0.38f, Haftung = 1.05f, LeistungKW = 15f, Zugkraft = 3600f, CwA = 0.9f, Stabi = 0.6f, Allrad = false,
        BoxBreite = 1.0f, BoxHoehe = 0.75f, KastenLaenge = 2.05f, KastenUnten = 0.34f,
        SitzZ = 0.22f, SitzY = 0f, Auge = 1.50f, AugeVor = 0.08f,
        Hand7L = new(new(0.087f, 0f, 0.996f), new(0f, 1f, 0f), new(-0.996f, 0f, 0.087f)),   // 7 Days vehicleMinibike (flacher Lenker wie am Quad)
        Hand7R = new(new(-0.046f, 0.305f, -0.951f), new(-0.02f, -0.952f, -0.304f), new(-0.999f, 0.005f, 0.05f)),
        SprintAusdauer = 0f, Laerm = 30f, LaermSprint = 45f,
        Stauraum = 12, Haltbarkeit = 2000f, Treibstoff = true, TankLiter = 15f, Verbrauch = 6f,
        Pflichtteile = new[] { "rahmen", "motor", "batterie", "reifen", "bremsen", "lenker", "tank" },
        Steuerung = "W Gas, S bremsen/rückwärts, Maus/A/D lenken, Umschalt Vollgas, Leertaste Handbremse, E absteigen.",
    };

    /// <summary>Geländewagen (Lord 15.12. „erstes Auto“, Plan Fahrzeugphysik Schritt 4). Modell nach einem kleinen sowjetischen Allradler
    /// (Sketchfab CC BY 4.0, Marke entfernt). Reale Werte der Klasse: ~1150 kg, Radstand 2,15 m, Spur 1,37 m, 16-Zoll-Räder, 59 kW,
    /// permanenter Allrad mit Untersetzung (hohe Zugkraft), Tank 42 L, ~10 L/100 km. Master v19 Kap. 11h: Geländewagen = geländegängig,
    /// mittlerer Stauraum, durstig. Vorbild 7 Days (4×4: schnell, viel Stauraum, Benzin).</summary>
    public static readonly VehicleDef Gelaendewagen = new()
    {
        Id = "gelaendewagen", Name = "Geländewagen", Klasse = VehicleClass.Gelaendewagen, Passform = "gelaendewagen",
        Modell = "res://assets/fahrzeuge/gelaendewagen/gelaendewagen.glb",
        Raeder = 4, MasseKg = 1150f, Radstand = 2.152f, Spur = 1.374f, Radradius = 0.351f, Schwerpunkt = 0.62f,
        Tempo = 15f, TempoSprint = 25f, TempoRueck = 4f,
        Beschleunigung = 3f, Bremsen = 8f, Rollen = 0.5f,
        LenkMax = 35f, LenkRate = 90f, NeigungMax = 0f, LenkradFaktor = 15f,   // Lenkübersetzung 15:1 wie im Vorbild: Volleinschlag = 1,5 Umdrehungen
        ReifenBreite = 0.185f, Bodenfreiheit = 0.22f, Federweg = 0.12f, Daempfung = 0.4f, Haftung = 1.0f, LeistungKW = 59f, Zugkraft = 9000f, CwA = 1.15f, Stabi = 0.6f, Allrad = true,
        BoxBreite = 1.66f, BoxHoehe = 1.15f, KastenLaenge = 3.55f, KastenUnten = 0.40f,
        SitzX = -0.386f, SitzZ = 0.12f, SitzY = 0f, Auge = 1.40f,   // Augen ~0,35 m hinter dem Lenkrad (Fahrersitz vorn wie im Niva)
        Oberkoerper = new(0f, 0f, 0f),   // aufrecht an der Lehne, Ellbogen leicht gebeugt
        SprintAusdauer = 0f, Laerm = 35f, LaermSprint = 55f,
        Stauraum = 40, Haltbarkeit = 4000f, Treibstoff = true, TankLiter = 42f, Verbrauch = 10f,
        Pflichtteile = new[] { "rahmen", "motor", "batterie", "reifen", "bremsen", "lenker", "tank" },
        Steuerung = "W Gas, S bremsen/rückwärts, Maus/A/D lenken, Umschalt Vollgas, Leertaste Handbremse, E aussteigen.",
    };

    /// <summary>Olds 442 (70er Muscle-Car). PRIVATER PLATZHALTER, Lizenz ROT (Workshop 3850723710, Modell KI5, Lizenz unbekannt): nur als Fundauto am Start,
    /// nicht herstellbar, nicht im Export für andere (export_presets exclude_filter), vor jeder Weitergabe ersetzen. Werte nach Maß/Größe des Modells (5,03 × 1,87 × 1,34 m).</summary>
    public static readonly VehicleDef Olds442 = new()
    {
        Id = "olds442", Name = "Olds 442 (privat, ROT)", Klasse = VehicleClass.Limousine, Passform = "olds442",
        Modell = "res://assets/fahrzeuge/olds442/olds442.glb",
        Raeder = 4, MasseKg = 1770f, Radstand = 2.90f, Spur = 1.511f, Radradius = 0.36f, Schwerpunkt = 0.55f,
        Tempo = 18f, TempoSprint = 32f, TempoRueck = 5f,
        Beschleunigung = 6f, Bremsen = 9f, Rollen = 0.5f,
        LenkMax = 33f, LenkRate = 100f, NeigungMax = 0f, LenkradFaktor = 15f,
        ReifenBreite = 0.24f, Bodenfreiheit = 0.14f, Federweg = 0.12f, Daempfung = 0.38f, Haftung = 1.0f, LeistungKW = 270f, Zugkraft = 9500f, CwA = 0.75f, Stabi = 0.6f, Allrad = false,
        BoxBreite = 1.80f, BoxHoehe = 0.95f, KastenLaenge = 4.9f, KastenUnten = 0.30f,
        SitzX = -0.435f, SitzZ = -0.18f, SitzY = 0f, Auge = 1.15f,
        Oberkoerper = new(0f, 0f, 0f),
        SprintAusdauer = 0f, Laerm = 45f, LaermSprint = 65f,
        Stauraum = 30, Haltbarkeit = 3500f, Treibstoff = true, TankLiter = 70f, Verbrauch = 20f,
        Pflichtteile = new[] { "rahmen", "motor", "batterie", "reifen", "bremsen", "lenker", "tank" },
        Steuerung = "W Gas, S bremsen/rückwärts, Maus/A/D lenken, Umschalt Vollgas, Leertaste Handbremse, E aussteigen.",
    };

    public static readonly Dictionary<string, VehicleDef> All = new() { [Fahrrad.Id] = Fahrrad, [Motorrad.Id] = Motorrad, [Quad.Id] = Quad, [Gelaendewagen.Id] = Gelaendewagen, [Olds442.Id] = Olds442 };
}
