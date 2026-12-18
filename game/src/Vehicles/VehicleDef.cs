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
    /// <summary>Zusatzteile, die das Modell nicht hat (Fußrasten, Lampen), im selben Modellraum.</summary>
    public string[] Anbau = System.Array.Empty<string>();
    // Zubehör wie das 7-Days-Fahrrad (Lord 17.12. „Ja unbedingt“; vehicles.xml hornSound, hopForce, headlight, storage – ROT nur Zahlen)
    /// <summary>Klingel/Hupe: Klangschlüssel und Lärmradius für Zombies (m). Lärm geschätzt (sounds.xml nicht gelesen).</summary>
    public string Signal = ""; public float SignalLaerm;
    /// <summary>Springen: 7 Days hopForce (Kraft, Pause s). Absprungtempo = Kraft × <see cref="SprungTempoJeKraft"/>.</summary>
    public float SprungKraft, SprungPause;
    public const float SprungTempoJeKraft = 1f;   // Annahme: hopForce.x = Tempoänderung nach oben (m/s) – Fahrrad 4 m/s ≈ 0,8 m, ein Block wie im Vorbild
    /// <summary>Licht: Scheinwerfer/Rücklicht im Modellraum (null = keins), lenkt mit dem Lenker; Reichweite/Kegel aus dem 7-Days-Prefab (Spot 35 m, 52°).</summary>
    public Godot.Vector3? LichtVorn, LichtHinten; public bool LichtLenkt; public float LichtReichweite = 35f, LichtKegel = 52f;
    /// <summary>Zwei Scheinwerfer/Rücklichter: halber Abstand quer (m, 0 = eins in der Mitte). Linsen: Teil des Meshnamens, das beim Licht leuchtet.</summary>
    public float LichtAbstand, LichtHintenAbstand; public string LinseVorn = "", LinseHinten = "";
    /// <summary>Gepäck: Traglast in kg (Undead-Legacy-Prinzip Masse statt Plätze; Wert GESCHÄTZT bis UL-Config gelesen). Plätze = Stauraum.</summary>
    public float Zuladung;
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
    /// <summary>Tiefster Blick nach unten beim Fahren (Grad): Halsansatz der Figur bleibt außer Sicht.</summary>
    public float BlickUnten = 75f;
    /// <summary>Blick beim Aufsteigen (Grad nach unten): Lenker und Hände im Bild (PC-Lauf 17.12.: bei 12° war auf dem Zweirad nichts davon zu sehen).</summary>
    public float BlickAufsteigen = 12f;
    /// <summary>Handknochen-Lage am Lenker aus 7 Days (vehicles.xml IKHand*Rotation am Lenker-Transform, nach Godot umgerechnet:
    /// Fahrzeugrahmen bei Lenkung 0, X/Y/Z-Spalten). null = Hand rollt frei um den Griff (Lenkrad).</summary>
    public Godot.Basis? Hand7L, Hand7R;
    /// <summary>Fahrerkörper (Zweirad): Sitzpunkt (Sitzfläche) im Modellraum; Rast = rechte Fußraste (links gespiegelt), null = Pedale.</summary>
    public Godot.Vector3? Sattel, Rast;
    /// <summary>Auto: Ballenpunkte auf Kupplung/Bremse (links) und Gas (rechts) im Modellrahmen, statt gespiegelter Raste (Fahrersitz sitzt seitlich).</summary>
    public Godot.Vector3? PedalL, PedalR;
    /// <summary>Griffmarker verschieben (Modellrahmen, m): Faustmitte auf die Rohrmitte des Griffs.</summary>
    public Godot.Vector3 GriffVersatz;
    /// <summary>Griffmarker zur Lenkermitte (m): Faust ganz auf dem Gummi statt über das Lenkerende hinaus.</summary>
    public float GriffEinwaerts;
    /// <summary>Echte Richtung des rechten Griffgummis (Modellrahmen, nach außen; links gespiegelt). null = Marker-X (quer). Am Modell gemessen (Hauptachse der Griffpunkte).</summary>
    public Godot.Vector3? GriffRichtung;
    /// <summary>Anteil, um den die Faust auf die Griffachse gedreht wird (1 = ganz); negativ = RiderArms.AchsAnteil.</summary>
    public float GriffAchsAnteil = -1f;
    /// <summary>Lenkrad: Hände um diesen Winkel am Kranz nach oben (Grad, um die Lenksäule).</summary>
    public float LenkradHandHoeher;
    /// <summary>Abstand Schultermitte → Griffmitte, auf den sich der Oberkörper des Fahrerkörpers neigt (m).</summary>
    public float Reichweite = 0.56f;
    /// <summary>Fahrerkörper: Hüftmitte über dem Sitzpunkt (m). Fahrrad tiefer, sonst reicht das Bein nicht ans untere Pedal.</summary>
    public float Becken = 0.09f;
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
        Anbau = new[] { "res://assets/fahrzeuge/fahrrad/fahrrad_lampen.glb" },   // Lampen (lampen_bau.py), das Fab-Fahrrad hat keine
        Signal = "fahrrad_klingel", SignalLaerm = 15f, SprungKraft = 4f, SprungPause = 0.05f,
        LichtVorn = new(0f, 0.86f, -0.41f), LichtHinten = new(0f, 0.60f, 0.90f), Zuladung = 25f,
        MasseKg = 17f, Radstand = 1.135f, Radradius = 0.355f, Schwerpunkt = 0.95f,
        Tempo = 6.0f, TempoSprint = 8.5f, TempoRueck = 1.2f,
        Beschleunigung = 3.2f, Bremsen = 6.5f, Rollen = 0.35f,
        LenkMax = 28f, LenkRate = 130f, NeigungMax = 28f,   // Lenkwinkel und -tempo aus 7 Days vehicles.xml (steerAngleMax 28, steerRate 130; ROT nur Zahlen); Neigung bleibt Fahrphysik (7 Days tiltAngleMax 20 ist nur Optik)
        Kurbel = 0.45f,
        // Fahrerkörper (Lord 17.12.): Auge und Schultern aus der sitzenden Spielerfigur gemessen (Fahrerbild, Reichweite 0,58 m → Oberkörper 43° vor)
        SitzZ = 0.12f, SitzY = 0.0f, Auge = 1.76f, AugeVor = 0.10f, BlickUnten = 50f, BlickAufsteigen = 40f, GriffVersatz = new(0f, 0.005f, -0.01f), GriffEinwaerts = 0f, GriffRichtung = new(0.816f, -0.076f, 0.573f), GriffAchsAnteil = 1f,   // Griffe 35° nach hinten gebogen (Modell gemessen 17.12.), Hand im selben Winkel wie der Griff (Lord 20:48); 1 cm vor, ganz außen: Finger vor dem Gummi statt hindurch (Lord 20:56)
          // 0,5 cm über Marker: Finger schließen um den Gummi (Nahbild 17.12. 20:40)
        Oberkoerper = new(0f, -0.083f, 0.244f), Reichweite = 0.58f,   // Auge 10 cm vor dem Kopf der Figur (Lenker 25 cm vor dem Auge sichtbar), Blick höchstens 50° nach unten: Halsansatz bleibt außer Sicht (Fahrerbild 17.12.)
        Sattel = new(0f, 1.06f, 0.36f), Becken = 0.06f,   // Becken 6 cm: unteres Pedal mit leicht gestreckter Fußspitze erreichbar (Fahrerbild 17.12.)   // am Modell gemessen: Sattel-Oberkante 1,05–1,07 m bei z 0,2–0,5
        Hand7L = new(new(-0.034f, 0.075f, 0.997f), new(0.005f, 0.997f, -0.075f), new(-0.999f, 0.003f, -0.034f)),   // 7 Days vehicleBicycle
        Hand7R = new(new(-0.073f, -0.115f, -0.991f), new(0.018f, -0.993f, 0.114f), new(-0.997f, -0.01f, 0.074f)),   // Oberkörper nach vorn geneigt: Augen über dem Tretlager, Hände erreichen den Lenker
        SprintAusdauer = 4f,
        Laerm = 4f, LaermSprint = 9f,
        Stauraum = 10, Haltbarkeit = 700f, Treibstoff = false,
        Pflichtteile = new[] { "rahmen", "kette", "reifen", "bremsen", "lenker" },   // Master v19 Kap. 11i
        StaenderKlapp = -63.8f,   // aus fahrrad_fab_bau.py
        Steuerung = "W treten, S bremsen, Maus/A/D lenken, Umschalt schneller, Leertaste springen (im Stand Handbremse), X Klingel, F Licht, Tab Gepäck, E absteigen.",
    };

    /// <summary>Enduro-Motorrad (Lord 15.12. „am Motorrad weiter“; Master v19 Kap. 11h „schnell und wendig, wenig Stauraum, verlangt Balance“).
    /// Vorbild 7 Days to Die (Motorrad: Tempo 9 / Turbo 14 m/s, Benzin, kleiner Stauraum), Maße einer realen Enduro
    /// (Radstand 1,48 m, Rad Ø 0,71 m, ~120 kg, Tank 12 L, ~3,5 L/100 km). Kein Treten: Kraft = Benzin im Tank.</summary>
    public static readonly VehicleDef Motorrad = new()
    {
        Id = "motorrad", Name = "Motorrad", Klasse = VehicleClass.Motorrad, Passform = "motorrad",
        Modell = "res://assets/fahrzeuge/motorrad/motorrad.glb",
        Anbau = new[] { "res://assets/fahrzeuge/motorrad/fussrasten.glb", "res://assets/fahrzeuge/motorrad/motorrad_ruecklicht.glb" },   // Fab-Modell hat keine Fahrer-Rasten/kein Rücklicht (fussrasten_bau.py, lampen_bau.py)
        Signal = "motorrad_hupe", SignalLaerm = 50f, SprungKraft = 1f, SprungPause = 0.8f,
        LichtVorn = new(0f, 1.05f, -0.54f), LichtHinten = new(0f, 0.965f, 0.615f), LichtLenkt = true, Zuladung = 40f,
        MasseKg = 120f, Radstand = 1.48f, Radradius = 0.354f, Schwerpunkt = 0.62f,
        Tempo = 9.0f, TempoSprint = 14.0f, TempoRueck = 1.0f,
        Beschleunigung = 5.5f, Bremsen = 8.0f, Rollen = 0.6f,
        LenkMax = 30f, LenkRate = 130f, NeigungMax = 42f,   // wie 7 Days (handlebars 30°, steerRate 130)
        Kurbel = 0f,
        // Fahrerkörper (Lord 17.12.): Auge/Schultern aus der sitzenden Spielerfigur (Fahrerbild, Reichweite 0,47 m → Oberkörper 12° vor), Auge 8 cm vor dem Kopf
        SitzZ = 0.16f, SitzY = 0.0f, Auge = 1.824f, AugeVor = 0.16f, BlickAufsteigen = 30f, Oberkoerper = new(0f, -0.124f, 0.170f), Reichweite = 0.47f,
        GriffVersatz = new(0f, 0.025f, 0.02f), GriffEinwaerts = 0.04f, GriffAchsAnteil = 0.75f,   // Faust zu ¾ auf die Griffachse (ganz: Volleinschlag 66° > 65°)
          // Griffmarker lag 2,5 cm unter der Gummimitte, Faust ragte übers Lenkerende (Nahbild 17.12.); Hand 2 cm zurück, 1 cm weiter innen (Lord 17.12. 20:23)
        Sattel = new(0f, 0.99f, 0.22f), Rast = new(0.21f, 0.40f, 0.08f),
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
        Steuerung = "W Gas, S bremsen, Maus/A/D lenken, Umschalt Vollgas, Leertaste springen (im Stand Handbremse), X Hupe, F Licht, Tab Gepäck, E absteigen.",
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
        SitzZ = 0.22f, SitzY = 0f, Auge = 1.50f, AugeVor = 0.08f, BlickAufsteigen = 26f,
        Hand7L = new(new(0.087f, 0f, 0.996f), new(0f, 1f, 0f), new(-0.996f, 0f, 0.087f)),   // 7 Days vehicleMinibike (flacher Lenker wie am Quad)
        GriffVersatz = new(0f, 0.02f, 0.01f), GriffEinwaerts = 0.035f,   // 3,5 cm nach innen: Hand mitten auf dem Gummi (Lord 17.12. 21:26 „zu weit außen“); Faust 2 cm höher, 1 cm zurück: Finger über dem Bremshebel statt hindurch (Lord 17.12. 21:12)
        Hand7R = new(new(-0.046f, 0.305f, -0.951f), new(-0.02f, -0.952f, -0.304f), new(-0.999f, 0.005f, 0.05f)),
        SprintAusdauer = 0f, Laerm = 30f, LaermSprint = 45f,
        Stauraum = 12, Haltbarkeit = 2000f, Treibstoff = true, TankLiter = 15f, Verbrauch = 6f,
        // Zubehör (Lord 17.12. 21:16 „Licht am Quad und Auto? Hupe? Und auch Traglast“): Lampen am Modell gemessen (Mesh Lights), Traglast/Lärm GESCHÄTZT
        Signal = "motorrad_hupe", SignalLaerm = 50f, Zuladung = 100f,   // Arbeits-ATV: Gepäckträger vorn/hinten ~100 kg
        LichtVorn = new(0f, 0.70f, -1.01f), LichtAbstand = 0.218f, LichtHinten = new(0f, 0.827f, 1.047f), LichtHintenAbstand = 0.383f,
        Pflichtteile = new[] { "rahmen", "motor", "batterie", "reifen", "bremsen", "lenker", "tank" },
        Steuerung = "W Gas, S bremsen/rückwärts, Maus/A/D lenken, Umschalt Vollgas, Leertaste Handbremse, X Hupe, F Licht, Tab Gepäck, E absteigen.",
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
        SitzX = -0.386f, SitzZ = 0.12f, SitzY = 0f, Auge = 1.42f, AugeVor = 0f, BlickAufsteigen = 28f, BlickUnten = 50f, HandMitdrehen = 40f,   // AugeVor 0 statt −0,12 (PC 0431c: Halsansatz/Haare unten im Bild beim Blick nach unten); Auge der Fahrerfigur (Sitz eingesunken, Lehne 26° zurück, Kopf unter dem Dachhimmel; Fahrerbild 17.12.), 3 cm vor ihrem Auge
        Oberkoerper = new(0f, 0f, 0f),   // aufrecht an der Lehne, Ellbogen leicht gebeugt
        LenkradHandHoeher = 15f,   // Hände 15° höher am Kranz: Finger nicht mehr im Mittelteil/den Speichen (Lord 17.12. 21:14, Fahrerbild: 20° → Handgelenk 31°)
        // Fahrerkörper im Auto (Lord 17.12. „Innenraum und Hände am Lenkrad im Spiel sehen“): Sitzfläche, Füße auf den Pedalen (Fahrerbild geschätzt)
        Sattel = new(-0.386f, 0.58f, 0.10f), Becken = 0.09f, Reichweite = 0.53f, PedalL = new(-0.49f, 0.50f, -0.62f), PedalR = new(-0.25f, 0.50f, -0.62f),
        SprintAusdauer = 0f, Laerm = 35f, LaermSprint = 55f,
        Stauraum = 40, Haltbarkeit = 4000f, Treibstoff = true, TankLiter = 42f, Verbrauch = 10f,
        // Zubehör (Lord 17.12. 21:16): Scheinwerfer/Rücklichter am Modell gemessen (headlight_lens, taillight), Zuladung wie die reale Klasse (~400 kg), Hupenlärm GESCHÄTZT
        Signal = "auto_hupe", SignalLaerm = 70f, Zuladung = 400f,
        LichtVorn = new(0f, 0.674f, -1.61f), LichtAbstand = 0.56f, LichtHinten = new(0f, 0.685f, 1.80f), LichtHintenAbstand = 0.431f, LinseVorn = "headlight_lens", LinseHinten = "taillight",
        Pflichtteile = new[] { "rahmen", "motor", "batterie", "reifen", "bremsen", "lenker", "tank" },
        Steuerung = "W Gas, S bremsen/rückwärts, Maus/A/D lenken, Umschalt Vollgas, Leertaste Handbremse, X Hupe, F Licht, Tab Gepäck, E aussteigen.",
    };

    public static readonly Dictionary<string, VehicleDef> All = new() { [Fahrrad.Id] = Fahrrad, [Motorrad.Id] = Motorrad, [Quad.Id] = Quad, [Gelaendewagen.Id] = Gelaendewagen };
}
