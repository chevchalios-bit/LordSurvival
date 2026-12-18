using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

public enum SettlementType { City, Town, Village, Hamlet, Farm, Hut, ForestHouse, RestStop }

public enum ZoneType { Wild, Village, Town, CityResidential, CityCore }

/// <summary>Gebäudearten. Reihenfolge = Zahlwert (Spielstand, Weltdaten): nur hinten anhängen, nie umsortieren.
/// Ab Supermarket die Arten der POI-Bau-Threads (ls-gen-3.1), verbindlich festgelegt vom POI-Designer 8.12. (Stadtplaner-Reihenfolge, dann Bauer 1).</summary>
public enum BuildingKind { House, Farmhouse, Barn, Shed, Church, Shop, Workshop, FireStation, CityBlock, Hut, RestStop, Warehouse, GasStation,
    Supermarket, Police, School, Hospital, Prison, MilitaryBase, BunkerTop, Stable, Shelter,
    Inn, BankBranch, ChurchYard, Clinic,
    Factory, LogisticsHub, ColdStore, Silo, FuelDepot, Depot, Sawmill, Chemical, Station, Amt, Court, PowerPlant, Substation, WaterWorks, Hotel, Cinema, Broadcast, Office, PostOffice, Kindergarten, RescueStation, ClubHouse, Mine, Quarry, Airfield, AmusementPark, Pool, Stadium, Campsite, BusStation, Market, Cemetery, TrainShed, HeatingPlant, WindFarm, SolarFarm, Dam, TelecomTower, Harbor }   // Landgasthof und Bankfiliale (Lord 15.12. „Alles ja“, Bau-Blätter gebaeude_planung/13 und 25), hinten angehängt (Spielstände); Bauer registrieren in Poi/Arten.cs; ChurchYard = St.-Jakobus-Kirche mit Stadtfriedhof (Kirchgasse 2), Clinic = Rabenmark-Klinikum (Lord 15.12.: zwei getrennte Kirchen/Krankenhäuser; Church = St. Jakob am Kirchplatz 1, Hospital = Kreiskrankenhaus)

public sealed class Building
{
    public BuildingKind Kind;
    public Vector2 Center;
    public Vector2 Size;      // X/Z Grundfläche
    public float Height;
    public float BaseY;
    public int DoorSide;      // 0=Nord(-Z) 1=Ost(+X) 2=Süd(+Z) 3=West(-X)
    public bool Enterable;    // Häuser mit Innenraum; Stadtblöcke sind massiv
    public bool Ruined;
    /// <summary>Zustand nach Master v18 01d (ab ls-gen-3.0): gut erhalten/fluchtartig verlassen, zerstört, völlig zerstört.</summary>
    public PoiState State;
    /// <summary>Grundstück inklusive Außenanlagen (Tankstelle: Vordach mit Zapfsäulen), sonst leer.</summary>
    public Rect2 Lot;
    /// <summary>ls-gen-3.0, gegliederter Baukörper (Lord 7.12.: keine Schuhkartons): Veranda vor der Tür (Zellen tief, 0 = keine)
    /// und Anbau mit Pultdach an einer Giebelseite (Seite wie DoorSide, −1 = keiner). Beide liegen im ursprünglichen Bauplatz.</summary>
    /// <summary>Zombie-Art passend zur POI-Art (Roadmap R28, nach dem Grundgerüst): z. B. „polizist“, „feuerwehr“, „arzt“, „patient“, „soldat“, „bauer“,
    /// „arbeiter“, „camper“; leer = Allerweltszombie. Setzt der Entwurf der Art (PlanKinds), Spawn baut die Gegner-KI.</summary>
    public string ZombieArt = "";
    public int Porch, AnnexSide = -1;
    /// <summary>Garage an einem Giebelende (Seite wie DoorSide, −1 = keine; Lord 7.12.: an manchen Häusern). Stadtplaner setzt sie ab ls-gen-3.1 je Grundstück.</summary>
    public int GarageSide = -1;
    /// <summary>Hof als Gruppe (ab ls-gen-3.1, Poi/Hof.cs): Hof-Lot aller Gebäude des Hofs und Seite der Zufahrt mit dem Hoftor
    /// (Seite wie DoorSide, −1 = kein Hof). Zaun, Tor und Stützmauern baut der Plan des Bauernhauses.</summary>
    public Rect2 Yard;
    /// <summary>Variante einer angemeldeten Art (ab ls-gen-3.1), einmal in PlanKinds festgelegt, damit Öffnungen und Entwurf dieselbe nutzen; −1 = keine.</summary>
    public int Style = -1;
    public int YardGate = -1;
    /// <summary>Garagenfläche (ls-gen-3.0, PoiBlocks.Garage): 6 m entlang der Seitenwand GarageSide ab der Hausfront (Türseite;
    /// liegt die Tür gegenüber, ab der Ecke mit kleinerer Koordinate), 4 m nach außen. Leer ohne Garage.</summary>
    public Rect2 GarageRect
    {
        get
        {
            if (GarageSide < 0) return new Rect2();
            var fp = Footprint;
            bool uX = GarageSide is 0 or 2;
            bool front = DoorSide != GarageSide && DoorSide != (GarageSide + 2) % 4;
            float lo = uX ? fp.Position.X : fp.Position.Y, hi = uX ? fp.End.X : fp.End.Y;
            float u0 = front && (DoorSide is 1 or 2) ? hi - 6 : lo;
            float b0 = GarageSide switch { 0 => fp.Position.Y - 4, 2 => fp.End.Y, 1 => fp.End.X, _ => fp.Position.X - 4 };
            return uX ? new Rect2(u0, b0, 6, 4) : new Rect2(b0, u0, 4, 6);
        }
    }
    /// <summary>Grundfläche samt Veranda (mit Stufe) und Anbau: für den Geländeabtrag.</summary>
    public Rect2 Plot
    {
        get
        {
            var fp = Footprint;
            Rect2 Ext(Rect2 r, int side, float n) => side switch
            {
                0 => new Rect2(r.Position - new Vector2(0, n), r.Size + new Vector2(0, n)),
                1 => new Rect2(r.Position, r.Size + new Vector2(n, 0)),
                2 => new Rect2(r.Position, r.Size + new Vector2(0, n)),
                3 => new Rect2(r.Position - new Vector2(n, 0), r.Size + new Vector2(n, 0)),
                _ => r,
            };
            if (Porch > 0) fp = Ext(fp, DoorSide, Porch);
            if (AnnexSide >= 0) fp = Ext(fp, AnnexSide, 3);
            if (GarageSide >= 0) fp = Ext(fp, GarageSide, 4);
            return fp;
        }
    }
    public District District;   // Bezirk im Ort (Ortsaufbau)
    public Rect2 Footprint => new(Center - Size * 0.5f, Size);
    // Öffnungen (Kapitel 10: Zombies betreten Häuser), vom Generator festgelegt
    public float DoorOffset;                  // Versatz der Tür entlang der Wand
    public readonly int[] Windows = new int[4];
    public readonly List<Opening> Openings = new();
    public int HouseId = -1;                  // Index in WorldGen.Houses (nur begehbare)
    // Obergeschoss (M2-20b): zweigeschossige Wohnhäuser mit Treppe
    public int Storeys = 1;
    public Stair Stair;
    public const float StoreyH = 3.1f;
    public float GroundY => BaseY + 0.1f;
    public float UpperY => BaseY + 0.1f + StoreyH;
    public readonly List<(Vector2 pos, string table)> UpperCrates = new();
    public const float Wall = 0.3f;
    public Rect2 Interior => new(Center - Size * 0.5f + new Vector2(Wall, Wall), Size - new Vector2(2 * Wall, 2 * Wall));

    // Innenwände (Kapitel 09: Innenräume): Trennwände quer zur langen Seite, je eine Durchgangsöffnung
    public bool CutX;                          // true: Trennwände sind Linien x = const
    public float[] Cuts = Array.Empty<float>();      // Lage der Trennwände (Welt-x bzw. -z)
    public float[] InnerDoor = Array.Empty<float>(); // Mitte der Durchgänge quer dazu (Welt-z bzw. -x)
    public const float InnerWall = 0.16f, InnerDoorW = 1.05f;
    public int RoomCount => Cuts.Length + 1;
    public RoomKind[] RoomKinds = Array.Empty<RoomKind>();
    public readonly List<Furniture> Furniture = new();
    public readonly List<(Vector2 pos, string table)> Crates = new();

    /// <summary>Raum an einer Stelle (0 .. RoomCount-1), entlang der langen Achse gezählt.</summary>
    public int RoomOf(Vector2 p)
    {
        float a = CutX ? p.X : p.Y; int k = 0;
        while (k < Cuts.Length && a > Cuts[k]) k++;
        return k;
    }

    /// <summary>Begehbare Fläche eines Raumes (ohne Wände).</summary>
    public Rect2 RoomRect(int k)
    {
        var ir = Interior;
        float lo = CutX ? ir.Position.X : ir.Position.Y, hi = CutX ? ir.End.X : ir.End.Y;
        float a = k == 0 ? lo : Cuts[k - 1] + InnerWall / 2, e = k == Cuts.Length ? hi : Cuts[k] - InnerWall / 2;
        return CutX ? new Rect2(a, ir.Position.Y, e - a, ir.Size.Y) : new Rect2(ir.Position.X, a, ir.Size.X, e - a);
    }
}

public enum RoomKind : byte { Wohnen, Kueche, Schlafen, Lager, Werkstatt, Laden, Halle, Gastraum }

/// <summary>Möbelstück an einer Wand: Grundfläche, Höhe, Art (für Darstellung und Deckung).</summary>
public readonly struct Furniture
{
    public readonly Rect2 Rect; public readonly float H; public readonly string Name;
    public Furniture(Rect2 r, float h, string name) { Rect = r; H = h; Name = name; }
}

/// <summary>Tür oder Fenster in einer Außenwand: Mitte an der Außenkante, Normale nach außen.</summary>
/// <summary>Treppe ins Obergeschoss: gerader Lauf an einer Stirnwand, unten Antritt, oben Austritt (beide frei zu halten).</summary>
public sealed class Stair
{
    public Rect2 Rect;          // Grundriss des Laufs
    public Vector2 Low, High;   // Mitte der unteren und oberen Laufkante
    public Vector2 Dir;         // Laufrichtung (aufwärts)
    public Vector2 Foot => Low - Dir * 0.6f;    // Antritt (Erdgeschoss)
    public Vector2 Exit => High + Dir * 0.6f;   // Austritt (Obergeschoss)
    public float Run => Low.DistanceTo(High);
}

public readonly struct Opening
{
    public readonly Vector2 Pos, Out;
    public readonly bool Door;
    public Opening(Vector2 pos, Vector2 o, bool door) { Pos = pos; Out = o; Door = door; }
    public Vector2 Outside => Pos + Out * 0.9f;
    public Vector2 Inside => Pos - Out * (Building.Wall + 0.75f);
}

public sealed class Settlement
{
    public int Id;
    public SettlementType Type;
    public string Name;
    public Vector2 Pos;
    public float Radius;
    public float CoreRadius;   // nur Stadt
    public float BaseHeight;
    public readonly List<Building> Buildings = new();
}

/// <summary>Straßenklassen (Kapitel 01a, Straßennetz): von der Autobahn bis zum zugewachsenen Pfad.</summary>
public enum RoadClass : byte { Autobahn, Rampe, Bundesstrasse, Umgehung, Landstrasse, Kreisstrasse, Ortsstrasse, Feldweg, Pfad }

public sealed class Road
{
    public readonly List<Vector2> Points = new();
    public readonly List<float> Heights = new();
    public float Width = 7f;
    public bool Overgrown;     // überwucherter Pfad
    public RoadClass Class = RoadClass.Landstrasse;
    public string Name = "";
    public bool Unpaved => Class is RoadClass.Feldweg or RoadClass.Pfad;
    /// <summary>Brückenabschnitte als Bogenlänge entlang der Straße (dort wird das Gelände nicht angepasst).</summary>
    public readonly List<(float s0, float s1)> Spans = new();
    public readonly HashSet<int> BridgePoints = new();
    /// <summary>Abschnitte für den Verschleiß (M2-25): erster Index in WorldGen.RoadSections und Anzahl.</summary>
    public int SecBase, SecCount;
}

/// <summary>Brücke der Autobahn über eine andere Straße (Kapitel 01a, Straßennetz).</summary>
public sealed class Bridge
{
    public Vector2 Center, Dir;          // Mitte und Richtung der Fahrbahnplatte (Autobahn)
    public float Length, Width, DeckY, UnderY;
    public Road Road;                    // Straße auf der Brücke (Autobahn)
    public float S0, S1;                 // Bogenlänge der Platte auf der Autobahn (die Platte folgt Kurven)
    public Road Under;                   // unterquerende Straße (erste)
    public Vector2 UnderDir;
    public float UnderHalfWidth, Sin = 1f;
    /// <summary>Fahrbahnachse der Platte (für die Zombie-Simulation, Laufzeit).</summary>
    public Vector2[] DeckPts;
    /// <summary>Alle unterquerenden Straßen (gemeinsame Brücke bei nahen Kreuzungen): Kreuzungspunkt, Richtung, halbe Breite, Sinus.</summary>
    public readonly List<(Road road, Vector2 p, Vector2 dir, float hw, float sin)> Unders = new();
}

public sealed class WorldConfig
{
    public string Seed = "LORD-16";
    public int Size = 3072;              // Kantenlänge in Metern
    public const string GeneratorVersion = "ls-gen-3.0";
    /// <summary>Generator dieser Welt. Ältere Stände behalten ihren Generator (Migration ohne Weltwechsel, Kapitel 01/13b).</summary>
    public string Generator = GeneratorVersion;
    public static readonly string[] Supported = { "ls-gen-1.9", "ls-gen-2.0", "ls-gen-2.5", "ls-gen-3.0", "ls-gen-3.1", "ls-gen-3.2", "ls-gen-3.3" };   // 3.1: weitere POI-Arten der Bau-Threads (PoiBlocks.Kinds); GeneratorVersion bleibt 3.0, bis sie fertig sind; 3.3: ebene Grundstücke und Straßenböschungen (Lord 10.12., Master S18); 3.2: weicher Weltrand ohne Wall (Landscape.SoftRim)
    /// <summary>Ist die Welt mindestens mit dieser Generatorversion erzeugt?</summary>
    public bool AtLeast(string v) => Array.IndexOf(Supported, Generator) >= Array.IndexOf(Supported, v);
}

/// <summary>
/// Reproduzierbare Weltgenerierung (Kapitel 01, 01a). Läuft ohne Szene und ist damit headless testbar.
/// Höhenfeld im 2-m-Raster, abgeflachte Siedlungen, Straßen, Gebäudegrundrisse und Zonen.
/// </summary>
public sealed partial class WorldGen
{
    public readonly List<Trader> Traders = new();
    public readonly List<VendingMachine> Vending = new();
    public const float Cell = 2f;
    public readonly WorldConfig Cfg;
    public readonly float Half;
    public readonly int N;               // Stützpunkte je Kante
    public readonly ulong SeedHash;

    private readonly float[] _h;          // Höhen
    private readonly byte[] _road;        // 0..255 Asphaltanteil
    private readonly byte[] _roadKind;    // Straßenart je Punkt für den Straßenshader (TA, COLOR.a = Wert/32): 0 keine, 1–9 RoadClass+1, 10 Gehweg, 11 Kopfsteinpflaster, 12 Platz/Parkplatz, ab 13 Einfahrten (bis 31; 10+ Stadtplaner); bei Überlappung gewinnt der höhere Wert
    private readonly byte[] _dirt;        // 0..255 Erd-/Hofanteil
    private readonly byte[] _ort;         // ls-gen-3.3: Ortsboden 0..255 (eigene Karte, Geländeshader UV2.y); älter: leer
    private readonly Noise2 _n1, _n2, _n3, _forest;

    public readonly List<Settlement> Settlements = new();
    public readonly List<Road> Roads = new();
    public readonly StringBuilder Log = new();
    public readonly StaticGrid Obstacles = new(16f);
    public readonly List<Building> Houses = new();
    private readonly Dictionary<int, int> _boxHouse = new();

    /// <summary>Begehbares Haus an dieser Stelle (Innenraum unter dem Dach), sonst -1.</summary>
    public int HouseAt(float x, float y, float z, float margin = -0.2f)
    {
        int box = Obstacles.Find(x, z, margin);
        if (box < 0 || !_boxHouse.TryGetValue(box, out int h)) return -1;
        var b = Houses[h];
        return y > b.BaseY - 1f && y < b.BaseY + b.Height ? h : -1;
    }

    /// <summary>Trennwände in größeren Häusern (nicht über Bunkerzugängen, nicht vor Fenstern oder Türen).</summary>
    private void PlanInteriors()
    {
        var withBunker = new HashSet<Building>();
        foreach (var bk in Bunkers)
            if (bk.Settlement >= 0 && bk.Building >= 0 && bk.Entrance != BunkerEntrance.Cellar) withBunker.Add(Settlements[bk.Settlement].Buildings[bk.Building]);
        foreach (var b in Houses)
        {
            var bunkerHere = Bunkers.FirstOrDefault(bk => bk.Settlement >= 0 && bk.Building >= 0 && Settlements[bk.Settlement].Buildings[bk.Building] == b);
            if (!withBunker.Contains(b) && !PoiBlocks.OwnOpenings(this, b.Kind) && b.Kind is BuildingKind.House or BuildingKind.Farmhouse or BuildingKind.Workshop or BuildingKind.FireStation or BuildingKind.RestStop)
            {
                PlanPartitions(b, new Rng(Rng.Mix(SeedHash, (ulong)b.HouseId + 0x1A7E)));
                if (PoiBlocks.Handles(this, b.Kind)) SnapPartitions(b);
                // Kellerluke darf nicht unter einer Trennwand oder im Durchgang liegen
                if (bunkerHere != null && b.Cuts.Length > 0)
                {
                    var hole = bunkerHere.ShaftRect.Grow(0.9f);
                    bool hit = false;
                    for (int k = 0; k < b.Cuts.Length; k++)
                    {
                        float a0 = b.CutX ? hole.Position.X : hole.Position.Y, a1 = b.CutX ? hole.End.X : hole.End.Y;
                        if (b.Cuts[k] > a0 && b.Cuts[k] < a1) hit = true;
                    }
                    if (hit) { b.Cuts = Array.Empty<float>(); b.InnerDoor = Array.Empty<float>(); }
                }
            }
            if (bunkerHere == null && !withBunker.Contains(b) && b.Kind is BuildingKind.House or BuildingKind.Farmhouse && b.Height >= 6f && !(PoiBlocks.Handles(this, b.Kind))) PlanStair(b, new Rng(Rng.Mix(SeedHash, (ulong)b.HouseId + 0x57A1)));
            Furnish(b, bunkerHere, new Rng(Rng.Mix(SeedHash, (ulong)b.HouseId + 0xF0E1)), PoiBlocks.Handles(this, b.Kind));
        }
    }

    /// <summary>
    /// Treppe an der Stirnwand des ersten oder letzten Raums (nicht an der Türseite), Lauf 4,4 m, Breite 1,0 m, Steigung 35°.
    /// Antritt 1,2 m von der Ecke; Fenster an dieser Wand entfallen.
    /// </summary>
    private static void PlanStair(Building b, Rng r)
    {
        const float run = 4.4f, width = 1.0f, corner = 1.2f;
        var ir = b.Interior;
        // Stirnseiten: bei CutX West (3) und Ost (1), sonst Nord (0) und Süd (2)
        int sA = b.CutX ? 3 : 0, sB = b.CutX ? 1 : 2;
        var sides = new List<int>();
        foreach (int sd in r.Chance(0.5) ? new[] { sA, sB } : new[] { sB, sA }) if (sd != b.DoorSide) sides.Add(sd);
        foreach (int side in sides)
        {
            float span = b.CutX ? ir.Size.Y : ir.Size.X;
            if (span < corner + run + 0.9f) continue;
            bool fromLow = r.Chance(0.5);
            // Lage quer zur Wand
            float w0 = side switch { 3 => ir.Position.X + 0.05f, 1 => ir.End.X - 0.05f - width, 0 => ir.Position.Y + 0.05f, _ => ir.End.Y - 0.05f - width };
            float a0 = fromLow ? (b.CutX ? ir.Position.Y : ir.Position.X) + corner : (b.CutX ? ir.End.Y : ir.End.X) - corner - run;
            Rect2 rect = b.CutX ? new Rect2(w0, a0, width, run) : new Rect2(a0, w0, run, width);
            var dir = b.CutX ? new Vector2(0, fromLow ? 1 : -1) : new Vector2(fromLow ? 1 : -1, 0);
            var c = rect.GetCenter();
            var st = new Stair { Rect = rect, Dir = dir, Low = c - dir * run / 2, High = c + dir * run / 2 };
            // Durchgänge in den Trennwänden nicht verstellen
            bool clash = false;
            for (int k = 0; k < b.Cuts.Length; k++)
            {
                var d = b.CutX ? new Vector2(b.Cuts[k], b.InnerDoor[k]) : new Vector2(b.InnerDoor[k], b.Cuts[k]);
                if (rect.Grow(1.0f).HasPoint(d)) clash = true;
                // Trennwand darf den Lauf nicht schneiden
                float lo = b.CutX ? rect.Position.X : rect.Position.Y, hi = b.CutX ? rect.End.X : rect.End.Y;
                if (b.Cuts[k] > lo - 0.9f && b.Cuts[k] < hi + 0.9f) clash = true;
            }
            if (clash) continue;
            var outward = side switch { 0 => new Vector2(0, -1), 2 => new Vector2(0, 1), 1 => new Vector2(1, 0), _ => new Vector2(-1, 0) };
            // Fenster oder Tür direkt an der Treppe (außer an der Treppenwand, deren Fenster entfallen): andere Seite versuchen
            if (b.Openings.Any(o => !(!o.Door && o.Out.Dot(outward) > 0.9f) && rect.Grow(0.6f).HasPoint(o.Inside))) continue;
            b.Stair = st; b.Storeys = 2;
            b.Windows[side] = 0;
            b.Openings.RemoveAll(o => !o.Door && o.Out.Dot(outward) > 0.9f);
            return;
        }
    }

    private static void PlanPartitions(Building b, Rng r)
    {
        {
            b.CutX = b.Size.X >= b.Size.Y;
            float len = b.CutX ? b.Size.X : b.Size.Y, wid = b.CutX ? b.Size.Y : b.Size.X;
            int rooms = len >= 13f ? 3 : len >= 8.5f ? 2 : 1;
            if (rooms == 1) return;
            float c0 = b.CutX ? b.Center.X : b.Center.Y, l0 = b.CutX ? b.Center.Y : b.Center.X;
            var cuts = new List<float>(); var doors = new List<float>();
            for (int k = 1; k < rooms; k++)
            {
                for (int t = 0; t < 12; t++)
                {
                    float f = (float)k / rooms + r.Range(-0.12f, 0.12f) / rooms * 2f;
                    float cut = c0 - len / 2 + len * f;
                    if (MathF.Abs(cut - c0) < 1.2f && rooms == 2) continue;          // Notizzettel liegen nahe der Mitte
                    if (cuts.Count > 0 && cut - cuts[^1] < 2.6f) continue;
                    bool clash = false;
                    foreach (var o in b.Openings)
                    {
                        float a = b.CutX ? o.Pos.X : o.Pos.Y;
                        bool onLongSide = b.CutX ? MathF.Abs(o.Out.Y) > 0.5f : MathF.Abs(o.Out.X) > 0.5f;
                        if (onLongSide && MathF.Abs(a - cut) < (o.Door ? 1.3f : 1.0f)) clash = true;
                    }
                    if (clash) continue;
                    cuts.Add(cut);
                    doors.Add(l0 + r.Range(-1, 1) * (wid / 2 - Building.Wall - Building.InnerDoorW / 2 - 0.4f));
                    break;
                }
            }
            b.Cuts = cuts.ToArray(); b.InnerDoor = doors.ToArray();
        }
    }

    /// <summary>Zimmerarten, Möbel an den Wänden und Behälter je Raum (frei bleiben Öffnungen, Durchgänge und Bunkerzugang).</summary>
    private static void Furnish(Building b, Bunker bk, Rng r, bool grid = false)
    {
        int n = b.RoomCount;
        b.RoomKinds = new RoomKind[n];
        for (int k = 0; k < n; k++)
            b.RoomKinds[k] = b.Kind switch
            {
                BuildingKind.House or BuildingKind.Farmhouse => n == 1 ? RoomKind.Wohnen : k == 0 ? (r.Chance(0.5) ? RoomKind.Kueche : RoomKind.Wohnen) : k == n - 1 ? RoomKind.Schlafen : RoomKind.Kueche,
                BuildingKind.Workshop => k == 0 ? RoomKind.Werkstatt : RoomKind.Lager,
                BuildingKind.FireStation => k == 0 ? RoomKind.Halle : RoomKind.Lager,
                BuildingKind.RestStop => k == 0 ? RoomKind.Gastraum : RoomKind.Kueche,
                BuildingKind.Shop or BuildingKind.GasStation => RoomKind.Laden,
                _ => RoomKind.Lager,
            };
        var keep = new List<Rect2>();
        // Blockhäuser (ls-gen-3.0): Fenster mit 1,0-m-Brüstung halten nur ihre Laibung frei, Türen wie bisher 2,2 m
        foreach (var o in b.Openings)
            keep.Add(grid && !o.Door ? new Rect2(o.Inside - new Vector2(0.6f, 0.6f), new Vector2(1.2f, 1.2f)) : new Rect2(o.Inside - new Vector2(1.1f, 1.1f), new Vector2(2.2f, 2.2f)));
        for (int k = 0; k < b.Cuts.Length; k++)
        {
            var d = b.CutX ? new Vector2(b.Cuts[k], b.InnerDoor[k]) : new Vector2(b.InnerDoor[k], b.Cuts[k]);
            keep.Add(new Rect2(d - new Vector2(1.3f, 1.3f), new Vector2(2.6f, 2.6f)));
        }
        if (bk != null) keep.Add(bk.ShaftRect.Grow(1.6f));
        if (b.Stair != null)
        {
            keep.Add(b.Stair.Rect.Grow(0.3f));
            keep.Add(new Rect2(b.Stair.Foot - new Vector2(0.9f, 0.9f), new Vector2(1.8f, 1.8f)));
        }
        bool Free(Rect2 q) { foreach (var x in keep) if (x.Intersects(q)) return false; return true; }
        if (b.Stair != null)
        {
            // Obergeschoss: je Raum ein Behälter (Schlafzimmer, Abstellkammer), nicht über dem Treppenloch oder am Austritt
            var upKeep = new List<Rect2> { b.Stair.Rect.Grow(0.4f), new Rect2(b.Stair.Exit - new Vector2(1f, 1f), new Vector2(2f, 2f)) };
            for (int k = 0; k < b.Cuts.Length; k++)
            {
                var d = b.CutX ? new Vector2(b.Cuts[k], b.InnerDoor[k]) : new Vector2(b.InnerDoor[k], b.Cuts[k]);
                upKeep.Add(new Rect2(d - new Vector2(1.3f, 1.3f), new Vector2(2.6f, 2.6f)));
            }
            for (int k = 0; k < n; k++)
            {
                var room = b.RoomRect(k);
                for (int t = 0; t < 16; t++)
                {
                    float sx = r.Chance(0.5) ? 1 : -1, sz = r.Chance(0.5) ? 1 : -1;
                    var c = room.GetCenter() + new Vector2(sx * MathF.Max(0, room.Size.X / 2 - 0.6f), sz * MathF.Max(0, room.Size.Y / 2 - 0.45f)) * (t < 8 ? 1f : r.Range(0.2f, 1f));
                    var q = new Rect2(c - new Vector2(0.55f, 0.4f), new Vector2(1.1f, 0.8f));
                    bool free = room.Encloses(q); foreach (var x in upKeep) if (x.Intersects(q)) free = false;
                    if (!free) continue;
                    upKeep.Add(q.Grow(0.2f)); b.UpperCrates.Add((c, k == n - 1 ? "schlafzimmer" : "haus"));
                    break;
                }
            }
        }

        for (int k = 0; k < n; k++)
        {
            var room = b.RoomRect(k);
            // Behälter in einer Ecke des Raumes
            string table = b.RoomKinds[k] switch
            {
                RoomKind.Kueche or RoomKind.Gastraum => "kueche", RoomKind.Schlafen => "schlafzimmer", RoomKind.Werkstatt => "werkstatt",
                RoomKind.Laden => "laden", RoomKind.Lager => b.Kind is BuildingKind.Barn or BuildingKind.Shed or BuildingKind.Hut ? "scheune" : "lager", _ => "haus",
            };
            for (int t = 0; t < 24; t++)
            {
                // erst Ecken, dann Wandmitten, zuletzt freie Stellen im Raum
                float sx = r.Chance(0.5) ? 1 : -1, sz = r.Chance(0.5) ? 1 : -1;
                float fx = t < 8 ? 1f : t < 16 ? (r.Chance(0.5) ? 1f : 0f) : r.Range(0f, 1f);
                float fz = t < 8 ? 1f : t < 16 ? (fx == 0f ? 1f : 0f) : r.Range(0f, 1f);
                var c = room.GetCenter() + new Vector2(sx * fx * MathF.Max(0, room.Size.X / 2 - 0.6f), sz * fz * MathF.Max(0, room.Size.Y / 2 - 0.45f));
                var q = new Rect2(c - new Vector2(0.55f, 0.4f), new Vector2(1.1f, 0.8f));
                if (!room.Encloses(q) || !Free(q)) continue;
                keep.Add(q.Grow(0.2f)); b.Crates.Add((c, table));
                break;
            }
            if (b.Kind == BuildingKind.Church) continue;
            // Möbel an den Wänden
            (string name, float l, float d, float h)[] cat = b.RoomKinds[k] switch
            {
                RoomKind.Kueche => new[] { ("Küchenzeile", 2.4f, 0.6f, 0.9f), ("Tisch", 1.4f, 0.8f, 0.75f), ("Schrank", 1.0f, 0.5f, 1.9f) },
                RoomKind.Wohnen => new[] { ("Sofa", 2.0f, 0.9f, 0.8f), ("Schrank", 1.2f, 0.5f, 1.9f), ("Tisch", 1.2f, 0.7f, 0.75f) },
                RoomKind.Schlafen => new[] { ("Bett", 2.0f, 1.4f, 0.55f), ("Schrank", 1.4f, 0.6f, 2.0f), ("Kommode", 1.0f, 0.5f, 0.9f) },
                RoomKind.Werkstatt => new[] { ("Werkbank", 2.0f, 0.8f, 0.9f), ("Regal", 2.0f, 0.5f, 1.8f) },
                RoomKind.Laden => new[] { ("Regal", 2.4f, 0.5f, 1.8f), ("Regal", 2.4f, 0.5f, 1.8f), ("Theke", 2.0f, 0.7f, 1.0f) },
                RoomKind.Halle => new[] { ("Spinde", 2.4f, 0.5f, 1.9f), ("Werkbank", 2.0f, 0.8f, 0.9f) },
                RoomKind.Gastraum => new[] { ("Theke", 2.4f, 0.7f, 1.0f), ("Tisch", 1.2f, 0.8f, 0.75f) },
                _ => new[] { ("Regal", 2.0f, 0.5f, 1.8f), ("Regal", 1.6f, 0.5f, 1.8f) },
            };
            // Blockhäuser: Ladentheke zuerst (sonst belegen die Regale den Platz)
            if (grid && b.RoomKinds[k] == RoomKind.Laden) cat = cat.OrderBy(x => x.name == "Theke" ? 0 : 1).ToArray();
            foreach (var (name, l, d, h) in cat)
            {
                bool placed = false;
                for (int t = 0; t < (grid ? 30 : 10); t++)
                {
                    int side = r.Int(0, 4);
                    bool alongX = side is 0 or 2;
                    float wl = alongX ? room.Size.X : room.Size.Y;
                    if (l > wl - 0.6f) continue;
                    float pos = r.Range(-(wl - l) / 2 + 0.1f, (wl - l) / 2 - 0.1f);
                    var cc = room.GetCenter();
                    Vector2 c = side switch
                    {
                        0 => new Vector2(cc.X + pos, room.Position.Y + d / 2 + 0.05f),
                        2 => new Vector2(cc.X + pos, room.End.Y - d / 2 - 0.05f),
                        1 => new Vector2(room.End.X - d / 2 - 0.05f, cc.Y + pos),
                        _ => new Vector2(room.Position.X + d / 2 + 0.05f, cc.Y + pos),
                    };
                    var size = alongX ? new Vector2(l, d) : new Vector2(d, l);
                    var q = new Rect2(c - size / 2, size);
                    if (!Free(q.Grow(0.25f))) continue;
                    keep.Add(q.Grow(0.25f)); b.Furniture.Add(new Furniture(q, h, name)); placed = true;
                    break;
                }
                // Blockhäuser: was an keiner Wand Platz findet und frei stehen kann (Tisch, Theke, Sofa, Werkbank, Ladenregal), steht im Raum; Gang 0,7 m zur Wand, 0,6 m zwischen Möbeln
                if (placed || !grid || !(name is "Tisch" or "Theke" or "Sofa" or "Werkbank" || name == "Regal" && b.RoomKinds[k] == RoomKind.Laden)) continue;
                for (int t = 0; t < 30; t++)
                {
                    bool alongX = r.Chance(0.5);
                    var size = alongX ? new Vector2(l, d) : new Vector2(d, l);
                    float mx = room.Size.X / 2 - size.X / 2 - 0.7f, mz = room.Size.Y / 2 - size.Y / 2 - 0.7f;
                    if (mx < 0 || mz < 0) continue;
                    var c = room.GetCenter() + new Vector2(r.Range(-mx, mx), r.Range(-mz, mz));
                    var q = new Rect2(c - size / 2, size);
                    if (!Free(q.Grow(0.3f))) continue;
                    keep.Add(q.Grow(0.3f)); b.Furniture.Add(new Furniture(q, h, name));
                    break;
                }
            }
        }
    }

    /// <summary>Tür und Fenster eines Hauses festlegen (gleich je Seed, eigener Zufallsstrom).</summary>
    private static void PlanOpenings(Building b, Rng r)
    {
        b.DoorOffset = r.Range(-0.2f, 0.2f);
        var c = b.Center; float sx = b.Size.X, sz = b.Size.Y;
        for (int side = 0; side < 4; side++)
        {
            bool alongX = side == 0 || side == 2;
            float len = alongX ? sx : sz;
            var o = side switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
            var axis = alongX ? new Vector2(1, 0) : new Vector2(0, 1);
            var mid = c + o * ((alongX ? sz : sx) / 2);
            if (side == b.DoorSide)
            {
                b.DoorOffset *= len;
                if (b.Enterable) b.Openings.Add(new Opening(mid + axis * b.DoorOffset, o, true));
                continue;
            }
            int windows = Math.Max(1, (int)(len / 4.2f));
            if (b.Kind is BuildingKind.Barn or BuildingKind.Shed or BuildingKind.Hut) windows = r.Chance(0.5) ? 1 : 0;
            b.Windows[side] = windows;
            if (!b.Enterable) continue;
            float pitch = windows > 0 ? len / windows : 0;
            for (int k = 0; k < windows; k++) b.Openings.Add(new Opening(mid + axis * (-len / 2 + k * pitch + pitch / 2), o, false));
        }
    }
    public readonly List<Bunker> Bunkers = new();
    public readonly List<QuestDef> Quests = new();
    public readonly List<QuestBoard> Boards = new();
    private readonly byte[] _hole;        // 1 = Geländezelle offen (Schacht, gegraben)
    /// <summary>Gegrabene Höhen je Stützpunkt (Index → Höhe), für den Spielstand.</summary>
    public readonly Dictionary<int, float> Edits = new();
    public readonly HashSet<int> DugHoles = new();
    private readonly Dictionary<int, float> _original = new();

    public WorldGen(WorldConfig cfg)
    {
        Cfg = cfg;
        Half = cfg.Size * 0.5f;
        N = (int)(cfg.Size / Cell) + 1;
        // ls-gen-2.0 ergänzt nur Gewässer: Grundwelt (Gelände, Orte, Straßen, Anlagen) bleibt die von ls-gen-1.9, damit ein Seed seine Welt behält
        SeedHash = Rng.Hash(cfg.Seed + "|" + (cfg.AtLeast("ls-gen-1.9") ? "ls-gen-1.9" : cfg.Generator) + "|" + cfg.Size);
        _n1 = new Noise2(SeedHash ^ 0x11);
        _n2 = new Noise2(SeedHash ^ 0x22);
        _n3 = new Noise2(SeedHash ^ 0x33);
        _forest = new Noise2(SeedHash ^ 0x44);
        _h = new float[N * N];
        _road = new byte[N * N];
        _roadKind = new byte[N * N];
        _dirt = new byte[N * N];
        _ort = new byte[N * N];
        _hole = new byte[N * N];

        Log.AppendLine($"Generator {cfg.Generator} · Seed \"{cfg.Seed}\" · Größe {cfg.Size} m · Hash {SeedHash:X16}");
        InitLandscape();                 // Großlandschaft ab ls-gen-2.5 (Weltplan W1)
        BuildRawHeights();
        CarveRivers();
        var rng = new Rng(SeedHash ^ 0xABCDEF);
        PlaceSettlements(rng);
        StampSettlements();
        BuildRoads(rng);
        PlanStreets(rng);
        BuildBridges();
        StampRoads();
        foreach (var s in Settlements) BuildBuildings(s, rng);
        if (BlockHouses) PlanBlockPois();   // ls-gen-3.0: Gebäude im 1-m-Raster, Tankstellen, Zustände (Master v18 01d/04d)
        if (BlockHouses && Cfg.AtLeast("ls-gen-3.3") && !MessAus.Contains("harmonize")) HarmonizeSites();
        foreach (var s in Settlements)
            for (int bi = 0; bi < s.Buildings.Count; bi++)
            {
                var b = s.Buildings[bi];
                int box = Obstacles.Add(b.Footprint, b.BaseY - 2f, b.BaseY + b.Height + 0.4f);
                if (b.Kind == BuildingKind.CityBlock) continue;
                if (PoiBlocks.OwnOpenings(this, b.Kind)) PoiBlocks.KindOpenings[b.Kind](b, new Rng(Rng.Mix(SeedHash, (ulong)(s.Id * 1000 + bi) + 0x0DD0)));
                else if (PoiBlocks.Handles(this, b.Kind)) PlanOpeningsGrid(b, new Rng(Rng.Mix(SeedHash, (ulong)(s.Id * 1000 + bi) + 0x0DD0)));
                else PlanOpenings(b, new Rng(Rng.Mix(SeedHash, (ulong)(s.Id * 1000 + bi) + 0x0DD0)));
                if (!b.Enterable) continue;
                b.HouseId = Houses.Count; Houses.Add(b);
                _boxHouse[box] = b.HouseId;
            }
        BunkerGen.Generate(this, new Rng(SeedHash ^ 0xB0B0B0));
        if (cfg.AtLeast("ls-gen-2.0")) PlacePonds(new Rng(SeedHash ^ 0x7E1C4));   // Gewässer ab ls-gen-2.0
        PlanInteriors();
        QuestGen.Generate(this, new Rng(SeedHash ^ 0x0A0F7A));
        Trade.Place(this, new Rng(SeedHash ^ 0x7AADE));
        QuestGen.GenerateTraderQuests(this, new Rng(SeedHash ^ 0x7AAD0A));
        World.Vending.Place(this, new Rng(SeedHash ^ 0x7E4D));
        Log.AppendLine("Händler: " + string.Join(", ", Traders.Select(t => $"{t.Name} ({t.Place}, Stufe {t.Tier}, Preis ×{t.PriceFactor:0.00})")));
        PlaceRoadProps(new Rng(SeedHash ^ 0x51611E));
        WriteSettlementReport();
        WriteBunkerReport();
        PadBuildings();
        if (Cfg.AtLeast("ls-gen-3.3")) StampOrtsWege();
        // Gelände um Block-Häuser ist jetzt eingeebnet/angeschüttet: Händler auf die neue Höhe setzen (Code-QS #18: Handelsposten schwebte)
        if (BlockHouses) foreach (var t in Traders) t.Pos = new Vector3(t.Pos.X, Height(t.Pos.X, t.Pos.Z), t.Pos.Z);
        Log.AppendLine($"Aufträge (Kapitel 09): {Boards.Count} Aushänge, {Quests.Count} Aufträge · " + string.Join(", ", Quests.GroupBy(q => q.Type).Select(g => $"{g.Key} {g.Count()}")));
    }

    private void WriteBunkerReport()
    {
        Log.AppendLine("Bunkerbericht (Kapitel 01b/01c):");
        for (int t = 0; t <= 5; t++)
        {
            var l = Bunkers.FindAll(b => b.Tier == t && b.Level == 0);
            string ents = string.Join(", ", l.GroupBy(b => b.Entrance).Select(g => $"{g.Key} {g.Count()}"));
            var parts = Bunkers.FindAll(b => b.Tier == t);
            Log.AppendLine($"  Stufe {t}: {l.Count} Anlagen, {parts.Count} Teile, {parts.Sum(b => b.Rooms.Count)} Räume, Geheimräume {parts.Count(b => b.SecretRoom >= 0)} · Zugänge: {ents}");
        }
    }

    // ---------------------------------------------------------------- Löcher und Graben

    public bool IsHole(int i, int j) => i >= 0 && j >= 0 && i < N && j < N && _hole[j * N + i] != 0;

    /// <summary>Öffnet alle Geländezellen, die das Rechteck berühren.</summary>
    public void MarkHoles(Rect2 r)
    {
        int i0 = (int)MathF.Floor((r.Position.X + Half) / Cell), i1 = (int)MathF.Floor((r.End.X + Half) / Cell);
        int j0 = (int)MathF.Floor((r.Position.Y + Half) / Cell), j1 = (int)MathF.Floor((r.End.Y + Half) / Cell);
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
                if (i >= 0 && j >= 0 && i < N && j < N) _hole[j * N + i] = 1;
    }

    public void SetDugHole(int cell) { if (cell >= 0 && cell < _hole.Length) { _hole[cell] = 1; DugHoles.Add(cell); } }

    public (int i, int j) VertexOf(float x, float z) => ((int)MathF.Round((x + Half) / Cell), (int)MathF.Round((z + Half) / Cell));

    public void SetHeightAtIndex(int i, int j, float h)
    {
        if (i < 0 || j < 0 || i >= N || j >= N) return;
        int k = j * N + i;
        if (!_original.ContainsKey(k)) _original[k] = _h[k];
        _h[k] = h; Edits[k] = h;
    }

    // ---------------------------------------------------------------- Block-Limit (Lord 6.12. 16:31, angelehnt an 7DtD)
    // Regel vom Welt-Designer: Grundgestein = tiefster Geländepunkt − 160 m (Lord 16:53), höchstens 16 m unter dem tiefsten Bunkerboden;
    // Baugrenze = größerer Wert aus Grundgestein + 256 und höchstem Gipfel + 48 m (Tal und Gipfel liegen bis ~550 m auseinander).

    public const int WorldBlocks = 256;
    private float? _bedrock, _buildMax;
    private void BlockLimits()
    {
        float lo = float.MaxValue, hi = float.MinValue;
        for (int k = 0; k < _h.Length; k++) { float h = _original.TryGetValue(k, out var o) ? o : _h[k]; lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); }
        float b = lo - 160f;
        foreach (var bk in Bunkers) b = MathF.Min(b, bk.FloorY - 16f);
        _bedrock = MathF.Floor(b);
        _buildMax = MathF.Ceiling(MathF.Max(_bedrock.Value + WorldBlocks, hi + 48f));
    }
    /// <summary>Unterste Grenze: darunter kein Graben und Bauen (Grundgestein, unzerstörbar).</summary>
    public float BedrockY { get { if (_bedrock == null) BlockLimits(); return _bedrock.Value; } }
    /// <summary>Oberste Baugrenze (Oberkante des höchsten Blocks).</summary>
    public float BuildMaxY { get { if (_buildMax == null) BlockLimits(); return _buildMax.Value; } }

    public enum DigResult { Dug, TooDeep, Building, OpenedBunker }

    /// <summary>
    /// Graben am nächsten Stützpunkt (Kapitel 04: freies Graben). Höchstens 6 m unter Ursprung.
    /// Trifft die Grube eine Bunkerdecke, öffnet sich das Gelände darüber.
    /// </summary>
    /// <summary>Wie tief an einem Gitterpunkt gegraben wurde (m).</summary>
    public float DugDepth(int vi, int vj)
    {
        int k = Math.Clamp(vj, 0, N - 1) * N + Math.Clamp(vi, 0, N - 1);
        return _original.TryGetValue(k, out var o) ? MathF.Max(0, o - _h[k]) : 0f;
    }

    public DigResult Dig(float x, float z, float amount, out int vi, out int vj)
    {
        (vi, vj) = VertexOf(x, z);
        float vx = -Half + vi * Cell, vz = -Half + vj * Cell;
        if (Obstacles.Inside(vx, vz, 1.0f)) return DigResult.Building;
        int k = Math.Clamp(vj, 0, N - 1) * N + Math.Clamp(vi, 0, N - 1);
        float orig = _original.TryGetValue(k, out var o) ? o : _h[k];
        float nh = _h[k] - amount;
        if (nh < BedrockY + 1f) return DigResult.TooDeep;   // Grundgestein
        foreach (var b in Bunkers)
        {
            foreach (var r in b.Rooms)
            {
                var wr = b.WorldRect(r);
                if (!wr.Grow(0.5f).HasPoint(new Vector2(vx, vz))) continue;
                if (nh < b.CeilTop + 0.3f)
                {
                    SetHeightAtIndex(vi, vj, b.CeilTop + 0.3f);
                    // nur Zellen öffnen, die ganz über der Decke liegen
                    var inner = wr.Grow(-0.3f);
                    int opened = 0;
                    for (int dj = -1; dj <= 0; dj++)
                        for (int di = -1; di <= 0; di++)
                        {
                            int ci = vi + di, cj = vj + dj;
                            if (ci < 0 || cj < 0 || ci >= N - 1 || cj >= N - 1) continue;
                            var cell = new Rect2(-Half + ci * Cell, -Half + cj * Cell, Cell, Cell);
                            if (!inner.Encloses(cell)) continue;
                            SetDugHole(cj * N + ci); opened++;
                        }
                    return opened > 0 ? DigResult.OpenedBunker : DigResult.TooDeep;
                }
            }
        }
        if (nh < orig - 6f) return DigResult.TooDeep;
        SetHeightAtIndex(vi, vj, nh);
        return DigResult.Dug;
    }

    public Bunker BunkerAt(Vector3 p)
    {
        foreach (var b in Bunkers) if (b.Inside(p)) return b;
        return null;
    }

    // ---------------------------------------------------------------- Höhenfeld

    private float RawHeight(float x, float z)
    {
        if (Land != null) return LandHeight(x, z);
        float h = _n1.Fbm(x * 0.0011f + 13.1f, z * 0.0011f - 7.7f, 5) * 85f;
        h += _n2.Fbm(x * 0.0045f, z * 0.0045f, 4) * 14f;
        float ridge = 1f - MathF.Abs(_n3.Get(x * 0.0016f, z * 0.0016f));
        h += ridge * ridge * 22f;
        float edge = MathF.Max(MathF.Abs(x), MathF.Abs(z)) / Half;
        if (edge > 0.86f) h += (edge - 0.86f) * (edge - 0.86f) * 6500f; // Gebirgsrand als Weltgrenze
        return h + 40f;
    }

    private void BuildRawHeights()
    {
        Parallel.For(0, N, j =>
        {
            float z = -Half + j * Cell;
            for (int i = 0; i < N; i++) _h[j * N + i] = RawHeight(-Half + i * Cell, z);
        });
    }

    /// <summary>Örtlicher Rahmen beim Entwurf eines gedrehten Gebäudes (PlanDrehung, POI-Bauer 1, ab ls-gen-3.1): bildet Entwurfskoordinaten
    /// auf die Welt ab, damit Fundament, Stufen und Veranda das Gelände am echten Ort abfragen. Nur während des Entwurfs gesetzt, je Thread.</summary>
    [ThreadStatic] internal static Func<Vector2, Vector2> Ortsrahmen;

    public float Height(float x, float z)
    {
        if (Ortsrahmen != null) { var ov = Ortsrahmen(new Vector2(x, z)); x = ov.X; z = ov.Y; }
        float fx = Math.Clamp((x + Half) / Cell, 0, N - 1.001f);
        float fz = Math.Clamp((z + Half) / Cell, 0, N - 1.001f);
        int i = (int)fx, j = (int)fz;
        float u = fx - i, v = fz - j;
        int k = j * N + i;
        // gleiche Dreiecksteilung wie das Gelände-Mesh
        if (u + v <= 1f)
            return _h[k] + (_h[k + 1] - _h[k]) * u + (_h[k + N] - _h[k]) * v;
        return _h[k + N + 1] + (_h[k + N] - _h[k + N + 1]) * (1 - u) + (_h[k + 1] - _h[k + N + 1]) * (1 - v);
    }

    public float HeightAtIndex(int i, int j) => _h[Math.Clamp(j, 0, N - 1) * N + Math.Clamp(i, 0, N - 1)];
    /// <summary>Straßenart am Rasterpunkt (0 keine, 1–9 RoadClass+1, 10 Gehweg, 11 Kopfsteinpflaster, 12 Platz/Parkplatz). Reine Daten, ändert kein Gelände.</summary>
    public byte RoadKindAtIndex(int i, int j) => _roadKind[Math.Clamp(j, 0, N - 1) * N + Math.Clamp(i, 0, N - 1)];
    public const byte KindGehweg = 10, KindPflaster = 11, KindPlatz = 12;
    /// <summary>Straßenart setzen (Stadtplaner: Gehweg/Pflaster/Platz); der höhere Wert gewinnt.</summary>
    public void MarkRoadKind(int k, byte kind) { if (kind > _roadKind[k]) _roadKind[k] = kind; }
    public float RoadMaskAtIndex(int i, int j) => _road[Math.Clamp(j, 0, N - 1) * N + Math.Clamp(i, 0, N - 1)] / 255f;
    /// <summary>Ortsboden 0..1 (ls-gen-3.3, Master S18/Ortsboden-Umbau): Ort fleckig 0,2–0,5, Wege/Höfe bis 1, Rand ~20 m verrauscht auslaufend.</summary>
    public float OrtsbodenAtIndex(int i, int j) => _ort[Math.Clamp(j, 0, N - 1) * N + Math.Clamp(i, 0, N - 1)] / 255f;
    public float Ortsboden(float x, float z) => OrtsbodenAtIndex((int)MathF.Round((x + Half) / Cell), (int)MathF.Round((z + Half) / Cell));
    public bool HasOrtsboden => Cfg.AtLeast("ls-gen-3.3");
    /// <summary>Nur für Messläufe (--ls-aus=uv2,harmonize,gras): schaltet Teile von 3.3 ab, um Leistungsbefunde zu zerlegen. Standard leer.</summary>
    public static string MessAus = "";
    public float DirtMaskAtIndex(int i, int j) => _dirt[Math.Clamp(j, 0, N - 1) * N + Math.Clamp(i, 0, N - 1)] / 255f;

    public float RoadMask(float x, float z)
    {
        if (Ortsrahmen != null) { var ov = Ortsrahmen(new Vector2(x, z)); x = ov.X; z = ov.Y; }
        int i = (int)MathF.Round((x + Half) / Cell), j = (int)MathF.Round((z + Half) / Cell);
        return RoadMaskAtIndex(i, j);
    }

    public float DirtMask(float x, float z)
    {
        if (Ortsrahmen != null) { var ov = Ortsrahmen(new Vector2(x, z)); x = ov.X; z = ov.Y; }
        int i = (int)MathF.Round((x + Half) / Cell), j = (int)MathF.Round((z + Half) / Cell);
        return DirtMaskAtIndex(i, j);
    }

    public float Slope(float x, float z)
    {
        float dx = Height(x + 2, z) - Height(x - 2, z);
        float dz = Height(x, z + 2) - Height(x, z - 2);
        return MathF.Sqrt(dx * dx + dz * dz) / 4f;
    }

    /// <summary>Waldanteil 0..1: zusammenhängende Wälder mit freien Feldern und Tälern dazwischen.</summary>
    // Buchenwald, Aue/Moor, Bergwald, Brandgebiet, Tagebau/Dünen, Hochgebirge, Ödland
    private static readonly float[] ForestMul = { 1.0f, 0.5f, 1.0f, 0.3f, 0.0f, 0.0f, 0.15f };
    private static readonly float[] ForestAdd = { 0.0f, 0.0f, 0.45f, 0.0f, 0.0f, 0.0f, 0.0f };

    public float Forest(float x, float z)
    {
        float f = _forest.Fbm(x * 0.0022f, z * 0.0022f, 4);
        float b = Math.Clamp((f + 0.05f) * 2.6f, 0f, 1f);
        if (Biomes == null) return b;
        // ls-gen-2.5 (W2): Bewuchs je Biom, weich gemischt über die Biomgewichte
        float mul = 0, add = 0;
        for (int k = 0; k < BiomeMap.Count; k++)
        {
            float wk = Biomes.Weight(x, z, (Biome)k);
            mul += wk * ForestMul[k]; add += wk * ForestAdd[k];
        }
        return Math.Clamp(b * mul + add, 0f, 1f);
    }

    /// <summary>Fingerabdruck des Höhenfelds für den Seed-Vergleich (Kapitel 01, Probe).</summary>
    /// <summary>Gelände unter begehbaren Gebäuden auf Bodenhöhe abtragen, am Hang mit Böschung (Lord-Fund 6.12. 18:08: Erde im Raum).
    /// Die Grundwelt bleibt gleich: HeightHash rechnet mit dem Stand vor dem Abtrag.</summary>
    private readonly Dictionary<int, float> _padOrig = new();
    private void PadBuildings()
    {
        const float slope = 4f, below = 0.08f;
        foreach (var b in Houses)
        {
            var fp = b.Plot;   // samt Veranda und Anbau (ls-gen-3.0)
            float floor = b.BaseY - below;
            bool blocky = PoiBlocks.Handles(this, b.Kind);
            // Tankstelle: ganzer Vorplatz bündig mit dem Beton (Bau/Welt-QS R4: Vorplatzkante stand als Platte über dem Gras)
            bool yard = blocky && b.Kind == BuildingKind.GasStation && b.Lot.Size != Vector2.Zero;
            if (blocky && Cfg.AtLeast("ls-gen-3.3"))
            {
                // ls-gen-3.3 (Lord 10.12., Master S18): Grundstück samt Zaunfläche eben, Gelände läuft weich und unregelmäßig aus
                PadPlot(b, yard);
                continue;
            }
            if (yard) fp = b.Lot.Merge(fp);
            float mg = blocky ? 8f : slope;   // Aufschüttung braucht mehr Rand für die Böschung
            int i0 = Math.Max(0, (int)MathF.Floor((fp.Position.X - mg + Half) / Cell)), i1 = Math.Min(N - 1, (int)MathF.Ceiling((fp.End.X + mg + Half) / Cell));
            int j0 = Math.Max(0, (int)MathF.Floor((fp.Position.Y - mg + Half) / Cell)), j1 = Math.Min(N - 1, (int)MathF.Ceiling((fp.End.Y + mg + Half) / Cell));
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float x = -Half + i * Cell, z = -Half + j * Cell;
                    float dx = MathF.Max(0, MathF.Max(fp.Position.X - x, x - fp.End.X)), dz = MathF.Max(0, MathF.Max(fp.Position.Y - z, z - fp.End.Y));
                    float d = MathF.Sqrt(dx * dx + dz * dz);
                    // Innen und bis eine Zelle außerhalb ganz auf Bodenhöhe, danach Böschung bis zum alten Gelände
                    float lim = d <= Cell ? floor : floor + (d - Cell) / slope * 3f;
                    int k = j * N + i;
                    if (blocky)
                    {
                        // ls-gen-3.0 (Lord 8.12.: keine „Grundplatten“, wie 7 Days): Gelände läuft bis an den Sockel heran.
                        // Abtrag und Aufschüttung auf 0,3 m unter Fußboden, außen Böschung 1:2 zurück zum alten Gelände
                        float pad = yard ? b.BaseY : b.BaseY - 0.3f, run = MathF.Max(0, d - Cell) * 0.5f;
                        float cut = pad + run, fill = pad - run;
                        float nh = _h[k] > cut ? cut : _h[k] < fill ? MathF.Min(fill, _h[k] + 1.5f) : _h[k];   // Aufschüttung höchstens 1,5 m (Hang: höherer Sockel wie im Vorbild; Straßen/Brücken unberührt)
                        if (nh == _h[k]) continue;
                        if (!_padOrig.ContainsKey(k)) _padOrig[k] = _h[k];
                        _h[k] = nh;
                        continue;
                    }
                    if (_h[k] <= lim) continue;
                    if (!_padOrig.ContainsKey(k)) _padOrig[k] = _h[k];
                    _h[k] = lim;
                }
            // Zufahrt vor dem Garagentor bündig mit dem Garagenboden (Ober-QS R4c: Betonkante höchstens Bordsteinhöhe 0,20 m)
            if (blocky && b.GarageSide >= 0 && b.GarageRect.Size != Vector2.Zero) PadApron(b);
        }
        if (Cfg.AtLeast("ls-gen-3.3")) { SmoothBankCells(_bankCells, 2); _bankCells.Clear(); }
        // Nachtrag R (Lord 8.12. 20:26): vor jeder Tür Gelände anschütten, damit die Treppe auf dem Boden ankommt.
        // Eigener Durchgang NACH allen Abträgen: sonst senkt der Abtrag eines später geebneten Nachbarhauses die Anschüttung wieder ab
        // (4 Häuser an Steilkanten mit Treppen über dem Boden). Fremde Grundrisse bleiben unberührt.
        if (Cfg.AtLeast("ls-gen-3.1"))   // 3.0 bleibt bit-gleich (Code-QS 9.12.)
            foreach (var b in Houses)
                if (PoiBlocks.Handles(this, b.Kind))
                    foreach (var o in b.Openings.Where(o => o.Door)) PadDoor(b, o);
    }

    /// <summary>ls-gen-3.3: ebene Fläche eines Gebäudes samt Grundstück (Lot/Hof/Zaunfläche, sonst Bauplatz + 5 m).</summary>
    public Rect2 LevelRect(Building b)
    {
        var r = b.Plot;
        if (b.Lot.Size != Vector2.Zero) r = r.Merge(b.Lot);
        if (b.Yard.Size != Vector2.Zero) r = r.Merge(b.Yard);
        if (b.Lot.Size == Vector2.Zero && b.Yard.Size == Vector2.Zero) r = r.Grow(5f);
        return r;
    }

    public float LevelHeight(Building b) => b.Kind == BuildingKind.GasStation && b.Lot.Size != Vector2.Zero ? b.BaseY : b.BaseY - 0.2f;   // Garagenzufahrt höchstens Bordsteinhöhe 0,2 m (Ober-QS R4c), kein eigener Aufsatz mehr

    private readonly HashSet<int> _bankCells = new();

    private void PadPlot(Building b, bool yard)
    {
        var rect = LevelRect(b); float pad = LevelHeight(b);
        const float flatMargin = 2f, reach = 48f;
        var near = rect.Grow(reach + 4f);
        var others = Houses.Where(h => h != b && PoiBlocks.Handles(this, h.Kind) && LevelRect(h).Grow(Cell).Intersects(near)).Select(h => LevelRect(h).Grow(Cell)).ToList();
        int i0 = Math.Max(0, (int)MathF.Floor((rect.Position.X - reach - flatMargin + Half) / Cell)), i1 = Math.Min(N - 1, (int)MathF.Ceiling((rect.End.X + reach + flatMargin + Half) / Cell));
        int j0 = Math.Max(0, (int)MathF.Floor((rect.Position.Y - reach - flatMargin + Half) / Cell)), j1 = Math.Min(N - 1, (int)MathF.Ceiling((rect.End.Y + reach + flatMargin + Half) / Cell));
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                float x = -Half + i * Cell, z = -Half + j * Cell;
                int k = j * N + i;
                if (_road[k] > 0 || _roadKind[k] > 0) continue;                                  // Fahrbahnen bleiben
                if (others.Any(r => r.HasPoint(new Vector2(x, z)))) continue;                       // nie in fremde ebene Flächen
                float dx = MathF.Max(0, MathF.Max(rect.Position.X - x, x - rect.End.X)), dz = MathF.Max(0, MathF.Max(rect.Position.Y - z, z - rect.End.Y));
                float d = MathF.Sqrt(dx * dx + dz * dz);
                float h0 = _padOrig.TryGetValue(k, out var po) ? po : _h[k], nh;
                if (MathF.Max(dx, dz) <= flatMargin) { nh = pad; _bankCells.Remove(k); }   // Rechteck (Eckzellen mit)
                else
                {
                    float e = d - flatMargin, n = 1f + 0.25f * _n2.Fbm(x * 0.02f, z * 0.02f, 2);
                    nh = Math.Clamp(h0, pad - e * 0.5f * n, pad + e * 0.4f * n);                 // Anschüttung 1:2, Abtrag 1:2,5, je mit Rauschen
                    if (nh != h0) _bankCells.Add(k);
                }
                if (nh == _h[k]) continue;
                if (!_padOrig.ContainsKey(k)) _padOrig[k] = _h[k];
                _h[k] = nh;
            }
    }

    /// <summary>Böschungszellen leicht glätten (Fuß und Kante ohne Knick), Ebenen und Fahrbahnen bleiben unberührt.</summary>
    private void SmoothBankCells(HashSet<int> cells, int passes)
    {
        var list = cells.ToList();
        for (int pass = 0; pass < passes; pass++)
        {
            var nv = new float[list.Count];
            for (int q = 0; q < list.Count; q++)
            {
                int k = list[q], i = k % N, j = k / N;
                if (i < 1 || j < 1 || i >= N - 1 || j >= N - 1) { nv[q] = _h[k]; continue; }
                nv[q] = _h[k] * 0.5f + (_h[k - 1] + _h[k + 1] + _h[k - N] + _h[k + N]) * 0.125f;
            }
            for (int q = 0; q < list.Count; q++) _h[list[q]] = nv[q];
        }
    }


    /// <summary>ls-gen-3.3: Ortsboden volle Stärke auf Höfen/Grundstücksflächen (weicher Rand 2 m) und Zufahrten/Wegen im Ort; Grundstücke mit eigenem Boden bleiben 0.</summary>
    private void StampOrtsWege()
    {
        foreach (var b in Houses)
        {
            if (!PoiBlocks.Handles(this, b.Kind)) continue;
            foreach (var r in new[] { b.Yard, b.Lot })
            {
                if (r.Size == Vector2.Zero) continue;
                const float rand = 2f;
                int i0 = Math.Max(0, (int)((r.Position.X - rand + Half) / Cell)), i1 = Math.Min(N - 1, (int)((r.End.X + rand + Half) / Cell) + 1);
                int j0 = Math.Max(0, (int)((r.Position.Y - rand + Half) / Cell)), j1 = Math.Min(N - 1, (int)((r.End.Y + rand + Half) / Cell) + 1);
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        float x = -Half + i * Cell, z = -Half + j * Cell; int k = j * N + i;
                        if (_ort[k] == 0) continue;   // nur im Ortsgebiet
                        float dx = MathF.Max(MathF.Max(r.Position.X - x, x - r.End.X), 0f), dz = MathF.Max(MathF.Max(r.Position.Y - z, z - r.End.Y), 0f);
                        float d = MathF.Sqrt(dx * dx + dz * dz);
                        if (d >= rand) continue;
                        _ort[k] = (byte)Math.Max((int)_ort[k], (int)(255f * (1f - Smooth(d / rand))));
                    }
            }
        }
        // Zufahrten (RoadKind 13–31) und Wege im Ortsgebiet
        for (int k = 0; k < _ort.Length; k++)
            if (_ort[k] > 0 && _roadKind[k] >= 13) _ort[k] = 255;
    }


    /// <summary>ls-gen-3.3 (Master S18, Bau/Welt-QS R79): Grundstücke, die sich berühren oder bis 6 m nähern, müssen auf EINER Ebene stehen.
    /// Stehen Nachbarn auf verschiedenen Höhen (Steilhang, bis 97 m in 19 m), bleibt die größte Gruppe gleicher Höhe, die übrigen Häuser entfallen
    /// (statt zwei Ebenen mit Steilwand dazwischen). Nur Block-Häuser, nur ab 3.3.</summary>
    private void HarmonizeSites()
    {
        var all = new List<(Settlement s, Building b)>();
        foreach (var s in Settlements) foreach (var b in s.Buildings) if (PoiBlocks.Handles(this, b.Kind)) all.Add((s, b));
        int n = all.Count; var par = new int[n]; for (int i = 0; i < n; i++) par[i] = i;
        int Find(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
        var rects = all.Select(t => LevelRect(t.b).Grow(6f)).ToArray();
        for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) if (rects[i].Intersects(rects[j])) par[Find(i)] = Find(j);
        var drop = new HashSet<Building>();
        foreach (var grp in Enumerable.Range(0, n).GroupBy(Find))
        {
            var idx = grp.ToList(); if (idx.Count < 2) continue;
            var lv = idx.Select(i => LevelHeight(all[i].b)).ToList();
            if (lv.Max() - lv.Min() <= 0.5f) continue;
            float keep = idx.GroupBy(i => MathF.Round(LevelHeight(all[i].b))).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key;
            foreach (var i in idx) if (MathF.Abs(LevelHeight(all[i].b) - keep) > 0.5f) drop.Add(all[i].b);
        }
        if (drop.Count == 0) return;
        foreach (var s in Settlements) s.Buildings.RemoveAll(b => drop.Contains(b));
        Log.AppendLine($"ls-gen-3.3 Grundstücke auf einer Ebene: {drop.Count} Häuser an Steilhängen mit abweichender Höhe entfallen");
    }

    private void PadDoor(Building b, Opening o)
    {
        var plot = b.Plot;
        // Fläche 2 m breit, 3 m tief vor der Tür, außerhalb von Veranda/Anbau
        var c = o.Pos + o.Out * 0.5f;
        while (plot.Grow(-0.01f).HasPoint(c)) c += o.Out;
        var e = c + o.Out * 3f;
        var perp = new Vector2(-o.Out.Y, o.Out.X);
        var a0 = c - perp; var a1 = e + perp;
        var ap = new Rect2(MathF.Min(a0.X, a1.X), MathF.Min(a0.Y, a1.Y), MathF.Abs(a1.X - a0.X), MathF.Abs(a1.Y - a0.Y));
        float pad = b.BaseY - 0.5f;
        const float mg = 10f;
        var near = ap.Grow(mg + 2f);
        var others = Houses.Where(h => h != b && h.Plot.Intersects(near)).Select(h => h.Plot.Grow(Cell)).ToList();
        int i0 = Math.Max(0, (int)MathF.Floor((ap.Position.X - mg + Half) / Cell)), i1 = Math.Min(N - 1, (int)MathF.Ceiling((ap.End.X + mg + Half) / Cell));
        int j0 = Math.Max(0, (int)MathF.Floor((ap.Position.Y - mg + Half) / Cell)), j1 = Math.Min(N - 1, (int)MathF.Ceiling((ap.End.Y + mg + Half) / Cell));
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                float x = -Half + i * Cell, z = -Half + j * Cell;
                if (plot.HasPoint(new Vector2(x, z))) continue;
                if (others.Any(r => r.HasPoint(new Vector2(x, z)))) continue;   // nie in fremde Häuser schütten
                float dx = MathF.Max(0, MathF.Max(ap.Position.X - x, x - ap.End.X)), dz = MathF.Max(0, MathF.Max(ap.Position.Y - z, z - ap.End.Y));
                float d = MathF.Sqrt(dx * dx + dz * dz);
                float run = d * 0.5f;
                int k = j * N + i;
                if (_h[k] >= pad - run) continue;                   // nur anschütten
                float nh = pad - run;   // Steilkante: Anschüttung so hoch wie nötig (Böschung 1:2 bis 10 m), Lord: „am Hang Gelände anpassen“
                if (!_padOrig.ContainsKey(k)) _padOrig[k] = _h[k];
                _h[k] = nh;
            }
    }

    private void PadApron(Building b)
    {
        var g = b.GarageRect;
        var n = b.DoorSide switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
        const float deep = 2.5f;
        var ap = n.X != 0
            ? new Rect2(n.X > 0 ? g.End.X : g.Position.X - deep, g.Position.Y, deep, g.Size.Y)
            : new Rect2(g.Position.X, n.Y > 0 ? g.End.Y : g.Position.Y - deep, g.Size.X, deep);
        ap = ap.Merge(g);
        float pad = b.BaseY;   // nie über BaseY (TerrainInHousesTest: kein Gelände im Gebäude)
        const float mg = 8f;
        int i0 = Math.Max(0, (int)MathF.Floor((ap.Position.X - mg + Half) / Cell)), i1 = Math.Min(N - 1, (int)MathF.Ceiling((ap.End.X + mg + Half) / Cell));
        int j0 = Math.Max(0, (int)MathF.Floor((ap.Position.Y - mg + Half) / Cell)), j1 = Math.Min(N - 1, (int)MathF.Ceiling((ap.End.Y + mg + Half) / Cell));
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                float x = -Half + i * Cell, z = -Half + j * Cell;
                float dx = MathF.Max(0, MathF.Max(ap.Position.X - x, x - ap.End.X)), dz = MathF.Max(0, MathF.Max(ap.Position.Y - z, z - ap.End.Y));
                float d = MathF.Sqrt(dx * dx + dz * dz);
                float run = MathF.Max(0, d - Cell) * 0.5f;
                int k = j * N + i;
                // nur anschütten (Abtrag hat der Hausdurchgang schon gemacht), höchstens 1,5 m
                if (_h[k] >= pad - run) continue;
                float nh = MathF.Min(pad - run, _h[k] + 1.5f);
                if (!_padOrig.ContainsKey(k)) _padOrig[k] = _h[k];
                _h[k] = nh;
            }
    }

    /// <summary>Hash über das fertige Gelände (nach dem Abtrag unter Häusern; Code-QS 0.41).</summary>
    public ulong FinalHeightHash()
    {
        ulong h = 1469598103934665603UL;
        for (int k = 0; k < _h.Length; k += 7) { h ^= (ulong)BitConverter.SingleToInt32Bits(_h[k]); h *= 1099511628211UL; }
        foreach (var k in _padOrig.Keys.OrderBy(x => x)) { h ^= (ulong)BitConverter.SingleToInt32Bits(_h[k]); h *= 1099511628211UL; }
        return h;
    }
    /// <summary>Abgetragene Höhe unter einem Haus an dieser Zelle, sonst null (Laden alter Stände: Code-QS 0.41).</summary>
    public float? PadAt(int k) => _padOrig.ContainsKey(k) ? _h[k] : null;

    public ulong HeightHash()
    {
        ulong h = 1469598103934665603UL;
        for (int k = 0; k < _h.Length; k += 7)
        {
            h ^= (ulong)BitConverter.SingleToInt32Bits(_padOrig.TryGetValue(k, out var po) ? po : _h[k]);
            h *= 1099511628211UL;
        }
        return h;
    }

    // ---------------------------------------------------------------- Siedlungen

    private static readonly string[] Pre = { "Kalten", "Linden", "Stein", "Hohen", "Birken", "Eichen", "Mühl", "Roden", "Wald", "Tann", "Aschen", "Grün", "Wolfs", "Hirsch", "Brand", "Erlen", "Fichten", "Moos", "Halden", "Rabens", "Krähen", "Sand", "Heide", "Fels" };
    private static readonly string[] Suf = { "bach", "au", "rode", "feld", "hausen", "dorf", "berg", "tal", "heim", "brunn", "furt", "grund", "winkel", "stedt" };
    private readonly HashSet<string> _names = new();

    private string MakeName(Rng r)
    {
        for (int t = 0; t < 50; t++)
        {
            string n = Pre[r.Int(0, Pre.Length)] + Suf[r.Int(0, Suf.Length)];
            if (_names.Add(n)) return n;
        }
        return "Ort " + _names.Count;
    }

    private bool Free(Vector2 p, float r, float gap)
    {
        if (MathF.Abs(p.X) > Half - 220 - r || MathF.Abs(p.Y) > Half - 220 - r) return false;
        foreach (var s in Settlements)
            if (s.Pos.DistanceTo(p) < s.Radius + r + gap) return false;
        return true;
    }

    private int TryPlace(Rng r, SettlementType type, int count, float rMin, float rMax, float gap, float spread)
    {
        int placed = 0, fails = 0;
        while (placed < count && fails < 600)
        {
            float rad = r.Range(rMin, rMax);
            var p = new Vector2(r.Range(-spread, spread), r.Range(-spread, spread));
            if (!Free(p, rad, gap)) { fails++; continue; }
            // steiles Gelände meiden
            float sl = MathF.Abs(RawHeight(p.X + rad, p.Y) - RawHeight(p.X - rad, p.Y)) + MathF.Abs(RawHeight(p.X, p.Y + rad) - RawHeight(p.X, p.Y - rad));
            if (sl > rad * 0.9f) { fails++; continue; }
            if (Land != null && !LandSiteDry(p, rad)) { fails++; continue; }
            var s = new Settlement { Id = Settlements.Count, Type = type, Pos = p, Radius = rad, Name = MakeName(r) };
            s.BaseHeight = RawHeight(p.X, p.Y);
            Settlements.Add(s);
            placed++;
        }
        if (placed < count)
            Log.AppendLine($"Hinweis: {type} nur {placed} von {count} platziert. Grund: nach 600 Versuchen kein freier, ausreichend flacher Platz mit Mindestabstand {gap} m.");
        return placed;
    }

    private void PlaceSettlements(Rng r)
    {
        float scale = Cfg.Size / 3072f;
        float area = scale * scale;
        // Stadt (Ruinenstadt) im inneren Bereich
        TryPlace(r, SettlementType.City, Cfg.Size >= 2048 ? 1 : 0, 360 * scale, 400 * scale, 300, Half * 0.45f);
        foreach (var s in Settlements) if (s.Type == SettlementType.City) { s.CoreRadius = s.Radius * 0.36f; s.Name = "Ruinenstadt " + s.Name; }
        TryPlace(r, SettlementType.Town, (int)MathF.Round(2 * area), 150, 190, 260, Half - 300);
        TryPlace(r, SettlementType.Village, (int)MathF.Round(r.Range(4, 7) * area), 70, 115, 200, Half - 260);
        TryPlace(r, SettlementType.Hamlet, (int)MathF.Round(r.Range(6, 10) * area), 35, 50, 160, Half - 240);
        TryPlace(r, SettlementType.Farm, (int)MathF.Round(r.Range(8, 13) * area), 26, 34, 140, Half - 230);
        TryPlace(r, SettlementType.Hut, (int)MathF.Round(r.Range(3, 6) * area), 12, 14, 160, Half - 230);
        TryPlace(r, SettlementType.ForestHouse, (int)MathF.Round(r.Range(3, 6) * area), 14, 16, 160, Half - 230);
        TryPlace(r, SettlementType.RestStop, (int)MathF.Round(r.Range(1, 3) * area), 22, 26, 200, Half - 260);
        foreach (var s in Settlements)
        {
            string prefix = s.Type switch
            {
                SettlementType.Town => "", SettlementType.Village => "", SettlementType.Hamlet => "Weiler ",
                SettlementType.Farm => "Hof ", SettlementType.Hut => "Jagdhütte ", SettlementType.ForestHouse => "Waldhaus ",
                SettlementType.RestStop => "Raststätte ", _ => ""
            };
            if (s.Type != SettlementType.City) s.Name = prefix + s.Name;
        }
    }

    private static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    private void StampSettlements()
    {
        foreach (var s in Settlements)
        {
            float blend = s.Type == SettlementType.City ? 120f : MathF.Max(30f, s.Radius * 0.6f);
            float outer = s.Radius + blend;
            int i0 = Math.Max(0, (int)((s.Pos.X - outer + Half) / Cell)), i1 = Math.Min(N - 1, (int)((s.Pos.X + outer + Half) / Cell) + 1);
            int j0 = Math.Max(0, (int)((s.Pos.Y - outer + Half) / Cell)), j1 = Math.Min(N - 1, (int)((s.Pos.Y + outer + Half) / Cell) + 1);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float x = -Half + i * Cell, z = -Half + j * Cell;
                    float d = new Vector2(x, z).DistanceTo(s.Pos);
                    if (d > outer) continue;
                    float t = d < s.Radius ? 1f : 1f - Smooth((d - s.Radius) / blend);
                    int k = j * N + i;
                    _h[k] = _h[k] + (s.BaseHeight - _h[k]) * t;
                    float dm = s.Type == SettlementType.City ? 0.55f : 0.7f;
                    if (Cfg.AtLeast("ls-gen-3.3"))
                    {
                        // Ortsboden eigene Karte: Ortsgebiet fleckig 0,2–0,5, Rand ~20 m mit Rauschen weich auf 0 (kein harter Erdrand)
                        float nz = Math.Clamp(_n2.Fbm(x * 0.05f, z * 0.05f, 3), -1f, 1f), nr = _n2.Fbm(x * 0.03f + 40f, z * 0.03f - 17f, 2);
                        float dd = d + nr * 8f, fall = 1f - Smooth((dd - s.Radius) / 20f);
                        float v = (0.35f + 0.15f * nz) * fall * (1f - 0.3f * (d / s.Radius));
                        if (d < s.Radius + 20f && v > 0) _ort[k] = (byte)Math.Max((int)_ort[k], (int)(255 * Math.Clamp(v, 0f, 1f)));
                    }
                    else if (d < s.Radius) _dirt[k] = (byte)Math.Max(_dirt[k], (int)(255 * dm * (1f - d / s.Radius * 0.5f)));
                }
        }
    }

    /// <summary>Grundstück mit eigenem Boden (Ober-QS/Bau-Welt R75, Liste V): Ortsboden-Erdmaske innerhalb von r auf 0, außen weicher Rand
    /// über rand Meter zurück auf die Siedlungsmaske. Nur Geländetextur (wie RoadMask), kein eigenes Netz. Erster Fall des Ortsboden-Umbaus
    /// (Welt-Designer); bisher nur vom Musterhaus (ls-gen-3.1) gerufen, ls-gen-3.0 unverändert.</summary>
    public void GrundstueckStempel(Rect2 r, float rand)
    {
        int i0 = Math.Max(0, (int)((r.Position.X - rand + Half) / Cell)), i1 = Math.Min(N - 1, (int)((r.End.X + rand + Half) / Cell) + 1);
        int j0 = Math.Max(0, (int)((r.Position.Y - rand + Half) / Cell)), j1 = Math.Min(N - 1, (int)((r.End.Y + rand + Half) / Cell) + 1);
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                float x = -Half + i * Cell, z = -Half + j * Cell;
                float dx = MathF.Max(MathF.Max(r.Position.X - x, x - r.End.X), 0f), dz = MathF.Max(MathF.Max(r.Position.Y - z, z - r.End.Y), 0f);
                float d = MathF.Sqrt(dx * dx + dz * dz);
                if (d >= rand) continue;
                int k = j * N + i;
                if (HasOrtsboden) _ort[k] = (byte)Math.Min((int)_ort[k], (int)(255f * Smooth(d / rand)));
                _dirt[k] = (byte)Math.Min((int)_dirt[k], (int)(255f * Smooth(d / rand)));   // idempotent (Bau/Welt R75b): Obergrenze statt Multiplikation
            }
    }

    private readonly Dictionary<int, float> _vorEbnen = new();

    /// <summary>Ebenes Grundstück (Lord 10.12.: Grundstücke eben, weicher Übergang ins Gelände wie 7 Days): Höhenpunkte in r (+1 Zelle) auf h,
    /// außen über rand Meter weich zurück aufs ursprüngliche Gelände. Idempotent (rechnet immer vom Gelände vor dem ersten Ebnen),
    /// zählt nicht als Spieler-Grabung (Edits). Vor jeder Geländeabfrage des Hauses rufen. Bisher nur Musterhaus (ls-gen-3.1).</summary>
    public void GrundstueckEbnen(Rect2 r, float h, float rand)
    {
        int i0 = Math.Max(0, (int)((r.Position.X - rand - Cell + Half) / Cell)), i1 = Math.Min(N - 1, (int)((r.End.X + rand + Cell + Half) / Cell) + 1);
        int j0 = Math.Max(0, (int)((r.Position.Y - rand - Cell + Half) / Cell)), j1 = Math.Min(N - 1, (int)((r.End.Y + rand + Cell + Half) / Cell) + 1);
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                float x = -Half + i * Cell, z = -Half + j * Cell;
                float dx = MathF.Max(MathF.Max(r.Position.X - Cell - x, x - r.End.X - Cell), 0f), dz = MathF.Max(MathF.Max(r.Position.Y - Cell - z, z - r.End.Y - Cell), 0f);
                float d = MathF.Sqrt(dx * dx + dz * dz);
                if (d >= rand) continue;
                int k = j * N + i;
                if (!_vorEbnen.TryGetValue(k, out var h0)) _vorEbnen[k] = h0 = _h[k];
                _h[k] = h + (h0 - h) * Smooth(d / rand);
            }
    }

    // ---------------------------------------------------------------- Straßen

    public float DistanceToRoad(Vector2 p, out Road nearest)
    {
        nearest = null; float best = float.MaxValue;
        foreach (var road in Roads)
            for (int s = 0; s < road.Points.Count - 1; s++)
            {
                var a = road.Points[s]; var ab = road.Points[s + 1] - a;
                float l2 = ab.LengthSquared();
                float t = l2 > 0 ? Math.Clamp((p - a).Dot(ab) / l2, 0, 1) : 0;
                float d = p.DistanceTo(a + ab * t);
                if (d < best) { best = d; nearest = road; }
            }
        return best;
    }

    // ---------------------------------------------------------------- Gebäude

    private bool Overlaps(Settlement s, Rect2 r, float gap)
    {
        var g = r.Grow(gap);
        foreach (var b in s.Buildings) if (b.Footprint.Intersects(g)) return true;
        return false;
    }

    private bool OnRoad(Rect2 r)
    {
        var c = r.GetCenter();
        float dist = DistanceToRoad(c, out var road);
        float halfDiag = r.Size.Length() * 0.5f;
        return road != null && !road.Overgrown && dist < halfDiag + road.Width * 0.5f + 1.5f;
    }

    private Building MakeBuilding(Settlement s, BuildingKind kind, Vector2 c, Vector2 size, float height, Rng r, bool enterable = true)
    {
        var b = new Building
        {
            Kind = kind, Center = c, Size = size, Height = height, Enterable = enterable,
            DoorSide = r.Int(0, 4),
        };
        // Tür zur nächsten Straße bzw. zum Ortsmittelpunkt ausrichten
        var toward = (s.Pos - c);
        if (toward.LengthSquared() > 1)
            b.DoorSide = MathF.Abs(toward.X) > MathF.Abs(toward.Y) ? (toward.X > 0 ? 1 : 3) : (toward.Y > 0 ? 2 : 0);
        b.BaseY = Height(c.X, c.Y);
        return b;
    }

    private int ScatterHouses(Settlement s, Rng r, int count, float ringMin, float ringMax, BuildingKind[] kinds)
    {
        int made = 0, fails = 0;
        while (made < count && fails < count * 40)
        {
            float ang = r.Range(0, MathF.Tau), dist = r.Range(ringMin, ringMax);
            var c = s.Pos + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist;
            var kind = kinds[r.Int(0, kinds.Length)];
            Vector2 size = kind switch
            {
                BuildingKind.Church => new Vector2(9, 18),
                BuildingKind.Barn => new Vector2(r.Range(12, 16), r.Range(9, 12)),
                BuildingKind.Shed => new Vector2(r.Range(4, 6), r.Range(3.5f, 5)),
                BuildingKind.Workshop or BuildingKind.FireStation => new Vector2(r.Range(11, 15), r.Range(9, 12)),
                BuildingKind.Hut => new Vector2(5.5f, 4.5f),
                BuildingKind.GasStation => new Vector2(14, 14),
                _ => new Vector2(r.Range(7.5f, 11.5f), r.Range(7.5f, 11f)),
            };
            if (r.Chance(0.5)) size = new Vector2(size.Y, size.X);
            var rect = new Rect2(c - size * 0.5f, size);
            if (Overlaps(s, rect, 5f) || OnRoad(rect)) { fails++; continue; }
            float h = kind switch
            {
                BuildingKind.Church => 9f, BuildingKind.Barn => 6.5f, BuildingKind.Shed => 2.8f, BuildingKind.Hut => 2.8f,
                _ => r.Chance(0.4) ? 6.2f : 3.3f,
            };
            s.Buildings.Add(MakeBuilding(s, kind, c, size, h, r));
            made++;
        }
        return made;
    }

    private void BuildBuildings(Settlement s, Rng r)
    {
        switch (s.Type)
        {
            case SettlementType.Village:
            {
                int n = Math.Clamp((int)(s.Radius / 115f * r.Range(16, 30)), 7, 30);
                VillageLayout(s, r, n, false);
                break;
            }
            case SettlementType.Hamlet:
                VillageLayout(s, r, r.Int(2, 6), true);
                break;
            case SettlementType.Farm:
                ScatterHouses(s, r, 1, 0, 6, new[] { BuildingKind.Farmhouse });
                ScatterHouses(s, r, 1, 10, s.Radius * 0.8f, new[] { BuildingKind.Barn });
                ScatterHouses(s, r, r.Int(1, 3), 8, s.Radius * 0.9f, new[] { BuildingKind.Shed });
                if (Cfg.AtLeast("ls-gen-3.1")) LayoutFarm(s);   // Hof als Gruppe im Hof-Lot (Poi/Hof.cs); gemeinsamer Zufallsstrom wie bisher verbraucht
                break;
            case SettlementType.Hut:
                ScatterHouses(s, r, 1, 0, 3, new[] { BuildingKind.Hut });
                break;
            case SettlementType.ForestHouse:
                ScatterHouses(s, r, 1, 0, 3, new[] { BuildingKind.House });
                ScatterHouses(s, r, 1, 6, 11, new[] { BuildingKind.Shed });
                break;
            case SettlementType.RestStop:
                ScatterHouses(s, r, 1, 0, 6, new[] { BuildingKind.RestStop });
                break;
            case SettlementType.Town:
                TownLayout(s, r, false);
                break;
            case SettlementType.City:
                TownLayout(s, r, true);
                break;
        }
    }

    // ---------------------------------------------------------------- Zonen

    public ZoneType ZoneAt(float x, float z)
    {
        var p = new Vector2(x, z);
        ZoneType best = ZoneType.Wild;
        foreach (var s in Settlements)
        {
            float d = p.DistanceTo(s.Pos);
            if (d > s.Radius) continue;
            ZoneType zt = s.Type switch
            {
                SettlementType.City => d < s.CoreRadius ? ZoneType.CityCore : ZoneType.CityResidential,
                SettlementType.Town => ZoneType.Town,
                SettlementType.Village or SettlementType.Hamlet => ZoneType.Village,
                _ => ZoneType.Wild,
            };
            if (zt > best) best = zt;
        }
        return best;
    }

    public Settlement SettlementAt(float x, float z, float extra = 0)
    {
        var p = new Vector2(x, z);
        Settlement best = null; float bd = float.MaxValue;
        foreach (var s in Settlements)
        {
            float d = p.DistanceTo(s.Pos);
            if (d < s.Radius + extra && d < bd) { bd = d; best = s; }
        }
        return best;
    }

    private void WriteSettlementReport()
    {
        Log.AppendLine("Siedlungsbericht (Kapitel 01a):");
        foreach (SettlementType t in Enum.GetValues(typeof(SettlementType)))
        {
            var list = Settlements.FindAll(s => s.Type == t);
            if (list.Count == 0) { Log.AppendLine($"  {t}: 0"); continue; }
            int b = 0; foreach (var s in list) b += s.Buildings.Count;
            float minGap = float.MaxValue;
            foreach (var s in list) foreach (var o in Settlements)
                if (o != s) minGap = MathF.Min(minGap, s.Pos.DistanceTo(o.Pos) - s.Radius - o.Radius);
            Log.AppendLine($"  {t}: {list.Count} Orte, {b} Gebäude, kleinster Abstand zum nächsten Ort {minGap:0} m");
        }
    }
}

/// <summary>Raster für statische Hindernisse (Gebäudegrundrisse), damit Zombies ohne Physik-Engine ausweichen.</summary>
public sealed class StaticGrid
{
    public struct Box { public float X0, Z0, X1, Z1, Y0, Y1; public bool On; }
    private readonly float _cell;
    private readonly Dictionary<long, List<int>> _cells = new();
    public readonly List<Box> Boxes = new();

    public StaticGrid(float cell) { _cell = cell; }

    private long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

    /// <summary>Zählt jede Schaltung hoch (Flussfeld der Horde rechnet bei Änderung neu, Kap. 10).</summary>
    public int Version;
    public void SetOn(int id, bool on) { var b = Boxes[id]; if (b.On != on) Version++; b.On = on; Boxes[id] = b; }

    /// <summary>Box an neue Stelle legen, gleiche Kennung (Türblatt, M2-27h): aus alten Zellen austragen, in neue eintragen.</summary>
    public void Move(int id, Rect2 r, float y0, float y1)
    {
        var b = Boxes[id];
        Cells(b.X0, b.Z0, b.X1, b.Z1, (k) => { if (_cells.TryGetValue(k, out var l)) l.Remove(id); });
        Boxes[id] = new Box { X0 = r.Position.X, Z0 = r.Position.Y, X1 = r.End.X, Z1 = r.End.Y, Y0 = y0, Y1 = y1, On = b.On };
        Cells(r.Position.X, r.Position.Y, r.End.X, r.End.Y, (k) => { if (!_cells.TryGetValue(k, out var l)) _cells[k] = l = new List<int>(); l.Add(id); });
    }

    private void Cells(float ax, float az, float bx, float bz, Action<long> f)
    {
        int x0 = (int)MathF.Floor(ax / _cell), x1 = (int)MathF.Floor(bx / _cell);
        int z0 = (int)MathF.Floor(az / _cell), z1 = (int)MathF.Floor(bz / _cell);
        for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) f(Key(x, z));
    }

    /// <summary>Summe aller Einträge in den Zellenlisten (Test: Türen wachsen beim Öffnen nicht).</summary>
    public int CellEntries { get { int n = 0; foreach (var l in _cells.Values) n += l.Count; return n; } }

    public int Add(Rect2 r, float y0, float y1)
    {
        int id = Boxes.Count;
        Boxes.Add(new Box { X0 = r.Position.X, Z0 = r.Position.Y, X1 = r.End.X, Z1 = r.End.Y, Y0 = y0, Y1 = y1, On = true });
        int x0 = (int)MathF.Floor(r.Position.X / _cell), x1 = (int)MathF.Floor(r.End.X / _cell);
        int z0 = (int)MathF.Floor(r.Position.Y / _cell), z1 = (int)MathF.Floor(r.End.Y / _cell);
        for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                if (!_cells.TryGetValue(Key(x, z), out var l)) _cells[Key(x, z)] = l = new List<int>();
                l.Add(id);
            }
        return id;
    }

    /// <summary>Schiebt einen Kreis (Radius r) aus allen Boxen heraus. Gibt true zurück, wenn verschoben wurde.</summary>
    public bool PushOut(ref float x, ref float z, float r) => PushOut(ref x, ref z, r, float.NaN, out _);

    /// <summary>Wie PushOut, aber nur Boxen in Körperhöhe (y = Füße; NaN = alle) und mit der zuletzt berührten Box.</summary>
    public bool PushOut(ref float x, ref float z, float r, float y, out int hit, int depth = 0)
    {
        hit = -1;
        // nur die Zellen, die der Kreis samt Spielraum berührt (Zelle 16 m: meist 1 statt 9 Nachschläge, LP-14).
        // Jede Box steht in allen Zellen, die sie überdeckt; der Spielraum deckt mehrere Schübe je Aufruf ab.
        float mg = r + PushMargin;
        int x0 = (int)MathF.Floor((x - mg) / _cell), x1 = (int)MathF.Floor((x + mg) / _cell);
        int z0 = (int)MathF.Floor((z - mg) / _cell), z1 = (int)MathF.Floor((z + mg) / _cell);
        float sx = x, sz = z;
        bool moved = false;
        for (int gx = x0; gx <= x1; gx++)
            for (int gz = z0; gz <= z1; gz++)
            {
                if (!_cells.TryGetValue(Key(gx, gz), out var l)) continue;
                foreach (int id in l)
                {
                    var b = Boxes[id];
                    if (!b.On) continue;
                    if (!float.IsNaN(y) && (y + 1.6f < b.Y0 || y > b.Y1 - 0.3f)) continue;   // darüber oder darunter
                    float px = Math.Clamp(x, b.X0, b.X1), pz = Math.Clamp(z, b.Z0, b.Z1);
                    float dx = x - px, dz = z - pz, d2 = dx * dx + dz * dz;
                    if (d2 >= r * r) continue;
                    if (d2 > 1e-6f)
                    {
                        float d = MathF.Sqrt(d2);
                        x += dx / d * (r - d); z += dz / d * (r - d);
                    }
                    else
                    {
                        float l0 = x - b.X0, l1 = b.X1 - x, l2 = z - b.Z0, l3 = b.Z1 - z;
                        float m = MathF.Min(MathF.Min(l0, l1), MathF.Min(l2, l3));
                        if (m == l0) x = b.X0 - r; else if (m == l1) x = b.X1 + r; else if (m == l2) z = b.Z0 - r; else z = b.Z1 + r;
                    }
                    moved = true; hit = id;
                }
            }
        // weit aus einer Box gesprungen (Kreismitte lag innen): am neuen Ort noch einmal prüfen
        if (moved && (MathF.Abs(x - sx) > PushMargin || MathF.Abs(z - sz) > PushMargin) && depth == 0)
        {
            PushOut(ref x, ref z, r, y, out int h2, 1);
            if (h2 >= 0) hit = h2;
        }
        return moved;
    }

    /// <summary>Spielraum um den Kreis für die Zellwahl in PushOut (m). Test: großer Wert = alle Zellen im Umkreis als Vergleich.</summary>
    public float PushMargin = 1f;

    /// <summary>Erste Box an dieser Stelle (Index), sonst -1.</summary>
    public int Find(float x, float z, float margin = 0)
    {
        int cx = (int)MathF.Floor(x / _cell), cz = (int)MathF.Floor(z / _cell);
        if (!_cells.TryGetValue(Key(cx, cz), out var l)) return -1;
        foreach (int id in l)
        {
            var b = Boxes[id];
            if (b.On && x > b.X0 - margin && x < b.X1 + margin && z > b.Z0 - margin && z < b.Z1 + margin) return id;
        }
        return -1;
    }

    public bool Inside(float x, float z, float margin = 0)
    {
        int cx = (int)MathF.Floor(x / _cell), cz = (int)MathF.Floor(z / _cell);
        if (!_cells.TryGetValue(Key(cx, cz), out var l)) return false;
        foreach (int id in l)
        {
            var b = Boxes[id];
            if (b.On && x > b.X0 - margin && x < b.X1 + margin && z > b.Z0 - margin && z < b.Z1 + margin) return true;
        }
        return false;
    }
}
