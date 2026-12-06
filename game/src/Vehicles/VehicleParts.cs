using System;
using System.Collections.Generic;
using System.Linq;

namespace LordSurvival.Vehicles;

/// <summary>Fahrzeugklassen nach Master 11h.</summary>
public enum VClass : byte { Fahrrad, Motorrad, Kleinwagen, Limousine, Kombi, Pickup, Gelaende, Lkw }

/// <summary>Passform: ein Teil passt nur in Fahrzeuge derselben Passform (11h).</summary>
public enum Fit : byte { Fahrrad, Motorrad, PkwKlein, PkwGross, Nutz }

/// <summary>Teilearten: Pflichtteile, Fahrradteile und Kleinteile (11i), Karosserie (11j).</summary>
public enum PartKind : byte
{
    // Pflichtteile motorisierter Fahrzeuge
    Motor, Batterie, Getriebe, Zuendschloss, Reifen, Bremse, Lenkung, Tank, Kuehler,
    // Fahrrad
    Rahmen, Kette, Lenker,
    // Kleinteile
    Zuendkerzen, Zuendspule, Anlasser, Lichtmaschine, Keilriemen, Kraftstoffpumpe, Kraftstofffilter, Oelfilter, Luftfilter,
    Sicherungen, Relais, Kabelbaum, Bremsbelaege, Kupplung, Auspuff,
    // Karosserie
    Motorhaube, Tuer, Scheibe, Stossstange,
}

/// <summary>Ein Fahrzeugteil: Art, Passform, Qualität 1–6, Haltbarkeit 0–100 (11h/11j).</summary>
public sealed class VPart
{
    public PartKind Kind;
    public Fit Fit;
    public int Q = 2;
    public float Cond = 100f;
    public bool Works => Cond > 0f;
    public VPart Clone() => new() { Kind = Kind, Fit = Fit, Q = Q, Cond = Cond };
}

/// <summary>Kennwerte einer Klasse (11a/11h): Masse, Radstand, Antrieb, Sitze, Stauraum, Zuladung, Verbrauch, Gelände.</summary>
public sealed record ClassDef(VClass Class, string Name, Fit Fit, float Mass, float Wheelbase, bool Awd, int Seats, float StorageKg, float PayloadKg,
    float FuelPer100Km, float TankLiters, string Fuel, float Offroad, float PowerKw, float TopSpeedKmh, int Wheels);

/// <summary>Gemeinsamer Teilebaukasten für alle Klassen. Eigene Daten, Prinzip nach 11c/11h/11i.</summary>
public static class Parts
{
    public static readonly ClassDef[] Classes =
    {
        new(VClass.Fahrrad,    "Fahrrad",       Fit.Fahrrad,     14f,  1.05f, false, 1,  8f,   110f,  0f,  0f,  null,     0.35f, 0f,   32f,  2),
        new(VClass.Motorrad,   "Motorrad",      Fit.Motorrad,    190f, 1.45f, false, 2,  20f,  180f,  4.5f, 16f, "benzin", 0.45f, 45f,  170f, 2),
        new(VClass.Kleinwagen, "Kleinwagen",    Fit.PkwKlein,    950f, 2.40f, false, 4,  180f, 400f,  5.5f, 40f, "benzin", 0.20f, 55f,  155f, 4),
        new(VClass.Limousine,  "Limousine",     Fit.PkwGross,    1450f,2.85f, false, 5,  300f, 500f,  7.5f, 60f, "benzin", 0.20f, 110f, 205f, 4),
        new(VClass.Kombi,      "Kombi",         Fit.PkwGross,    1520f,2.80f, false, 5,  520f, 600f,  7.0f, 60f, "diesel", 0.25f, 95f,  190f, 4),
        new(VClass.Pickup,     "Pickup",        Fit.Nutz,        2050f,3.10f, false, 3,  700f, 1000f, 10.5f,80f, "diesel", 0.55f, 120f, 170f, 4),
        new(VClass.Gelaende,   "Geländewagen",  Fit.Nutz,        2250f,2.75f, true,  5,  450f, 750f,  12f,  85f, "diesel", 0.85f, 140f, 165f, 4),
        new(VClass.Lkw,        "Lkw",           Fit.Nutz,        7500f,4.20f, false, 2,  4000f,6000f, 28f,  200f,"diesel", 0.60f, 180f, 100f, 6),
    };
    public static ClassDef Def(VClass c) => Classes[(int)c];

    public static readonly PartKind[] MotorRequired = { PartKind.Motor, PartKind.Batterie, PartKind.Getriebe, PartKind.Zuendschloss, PartKind.Reifen, PartKind.Bremse, PartKind.Lenkung, PartKind.Tank, PartKind.Kuehler };
    public static readonly PartKind[] BikeRequired = { PartKind.Rahmen, PartKind.Kette, PartKind.Reifen, PartKind.Bremse, PartKind.Lenker };
    public static readonly PartKind[] Small =
    {
        PartKind.Zuendkerzen, PartKind.Zuendspule, PartKind.Anlasser, PartKind.Lichtmaschine, PartKind.Keilriemen, PartKind.Kraftstoffpumpe, PartKind.Kraftstofffilter,
        PartKind.Oelfilter, PartKind.Luftfilter, PartKind.Sicherungen, PartKind.Relais, PartKind.Kabelbaum, PartKind.Bremsbelaege, PartKind.Kupplung, PartKind.Auspuff,
    };
    public static bool IsRequired(VClass c, PartKind k) => (c == VClass.Fahrrad ? BikeRequired : MotorRequired).Contains(k);
    public static bool IsBody(PartKind k) => k is PartKind.Motorhaube or PartKind.Tuer or PartKind.Scheibe or PartKind.Stossstange;
    /// <summary>Motor und Getriebe brauchen Hebezeug (11i).</summary>
    public static bool NeedsHoist(PartKind k) => k is PartKind.Motor or PartKind.Getriebe;

    /// <summary>Einbauplätze je Klasse: Name des Platzes und Teileart. Reifen je Rad, Türen je Seite.</summary>
    public static List<(string slot, PartKind kind)> Slots(VClass c)
    {
        var d = Def(c);
        var l = new List<(string, PartKind)>();
        if (c == VClass.Fahrrad)
        {
            l.Add(("Rahmen", PartKind.Rahmen)); l.Add(("Kette", PartKind.Kette)); l.Add(("Lenker", PartKind.Lenker)); l.Add(("Bremse", PartKind.Bremse));
            l.Add(("Reifen vorn", PartKind.Reifen)); l.Add(("Reifen hinten", PartKind.Reifen));
            return l;
        }
        foreach (var k in MotorRequired) if (k != PartKind.Reifen) l.Add((PartName(k), k));
        string[] wheels = d.Wheels == 2 ? new[] { "Reifen vorn", "Reifen hinten" }
            : d.Wheels == 4 ? new[] { "Reifen vorn links", "Reifen vorn rechts", "Reifen hinten links", "Reifen hinten rechts" }
            : new[] { "Reifen vorn links", "Reifen vorn rechts", "Reifen Mitte links", "Reifen Mitte rechts", "Reifen hinten links", "Reifen hinten rechts" };
        foreach (var w in wheels) l.Add((w, PartKind.Reifen));
        foreach (var k in Small)
        {
            if (c == VClass.Motorrad && k is PartKind.Kraftstofffilter or PartKind.Relais) continue;   // einfacher aufgebaut
            l.Add((PartName(k), k));
        }
        if (c != VClass.Motorrad)
        {
            l.Add(("Motorhaube", PartKind.Motorhaube)); l.Add(("Frontscheibe", PartKind.Scheibe)); l.Add(("Stoßstange vorn", PartKind.Stossstange));
            int doors = c is VClass.Lkw or VClass.Pickup ? 2 : 4;
            string[] dn = doors == 2 ? new[] { "Tür links", "Tür rechts" } : new[] { "Tür vorn links", "Tür vorn rechts", "Tür hinten links", "Tür hinten rechts" };
            foreach (var t in dn) l.Add((t, PartKind.Tuer));
        }
        return l;
    }

    public static string PartName(PartKind k) => k switch
    {
        PartKind.Motor => "Motor", PartKind.Batterie => "Batterie", PartKind.Getriebe => "Getriebe", PartKind.Zuendschloss => "Zündschloss",
        PartKind.Reifen => "Reifen", PartKind.Bremse => "Bremsanlage", PartKind.Lenkung => "Lenkung", PartKind.Tank => "Tank", PartKind.Kuehler => "Kühler",
        PartKind.Rahmen => "Rahmen", PartKind.Kette => "Kette", PartKind.Lenker => "Lenker",
        PartKind.Zuendkerzen => "Zündkerzen", PartKind.Zuendspule => "Zündspule", PartKind.Anlasser => "Anlasser", PartKind.Lichtmaschine => "Lichtmaschine",
        PartKind.Keilriemen => "Keilriemen", PartKind.Kraftstoffpumpe => "Kraftstoffpumpe", PartKind.Kraftstofffilter => "Kraftstofffilter",
        PartKind.Oelfilter => "Ölfilter", PartKind.Luftfilter => "Luftfilter", PartKind.Sicherungen => "Sicherungen", PartKind.Relais => "Relais",
        PartKind.Kabelbaum => "Kabelbaum", PartKind.Bremsbelaege => "Bremsbeläge", PartKind.Kupplung => "Kupplung", PartKind.Auspuff => "Auspuff",
        PartKind.Motorhaube => "Motorhaube", PartKind.Tuer => "Tür", PartKind.Scheibe => "Scheibe", PartKind.Stossstange => "Stoßstange",
        _ => k.ToString(),
    };
    public static string FitName(Fit f) => f switch { Fit.Fahrrad => "Fahrrad", Fit.Motorrad => "Motorrad", Fit.PkwKlein => "Pkw klein", Fit.PkwGross => "Pkw groß", _ => "Nutzfahrzeug" };

    /// <summary>Gewicht eines Teils in kg nach Art und Passform.</summary>
    public static float Mass(PartKind k, Fit f)
    {
        float scale = f switch { Fit.Fahrrad => 0.08f, Fit.Motorrad => 0.3f, Fit.PkwKlein => 0.8f, Fit.PkwGross => 1f, _ => 1.6f };
        float m = k switch
        {
            PartKind.Motor => 140f, PartKind.Getriebe => 45f, PartKind.Batterie => 16f, PartKind.Reifen => 11f, PartKind.Tank => 12f, PartKind.Kuehler => 7f,
            PartKind.Lenkung => 9f, PartKind.Bremse => 8f, PartKind.Zuendschloss => 0.6f, PartKind.Rahmen => 120f, PartKind.Kette => 6f, PartKind.Lenker => 15f,
            PartKind.Anlasser => 4f, PartKind.Lichtmaschine => 5f, PartKind.Kupplung => 6f, PartKind.Auspuff => 12f, PartKind.Kabelbaum => 3f,
            PartKind.Motorhaube => 16f, PartKind.Tuer => 22f, PartKind.Scheibe => 14f, PartKind.Stossstange => 9f,
            _ => 0.6f,
        };
        return MathF.Max(0.05f, m * scale);
    }

    /// <summary>Gegenstandskennung im Rucksack: teil_[art]_[passform]. Einzelstücke tragen Qualität und Zustand.</summary>
    public static string ItemId(PartKind k, Fit f) => $"teil_{k.ToString().ToLowerInvariant()}_{f.ToString().ToLowerInvariant()}";
    public static bool TryParseItem(string id, out PartKind k, out Fit f)
    {
        k = default; f = default;
        if (!id.StartsWith("teil_")) return false;
        var p = id.Split('_');
        return p.Length == 3 && Enum.TryParse(p[1], true, out k) && Enum.TryParse(p[2], true, out f);
    }

    /// <summary>Alle Teile, die es je Passform gibt (für Gegenstandsliste und Prüfungen).</summary>
    public static IEnumerable<(PartKind k, Fit f)> AllItems()
    {
        foreach (var f in Enum.GetValues<Fit>())
        {
            var cls = Classes.First(c => c.Fit == f).Class;
            foreach (var k in Slots(cls).Select(x => x.kind).Distinct()) yield return (k, f);
        }
    }
}
