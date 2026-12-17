using System;
using System.Text.Json.Serialization;

namespace LordSurvival.Vehicles;

/// <summary>Einbauplätze eines Kraftfahrzeugs (Master v19 Kap. 11i: Pflichtteile, Kleinteile; 11c: Bremsen und einzelne Räder als wartbare
/// Komponenten). Reihenfolge = Speicherformat: neue Teile nur hinten anhängen (vor <see cref="Anzahl"/>).</summary>
public enum TeilArt : byte
{
    Motor, Getriebe, Kupplung, Kuehler, Zuendspule, Anlasser, Lichtmaschine, Keilriemen, Batterie,
    Sicherungen, Kabelbaum, Zuendschloss, Tank, Benzinpumpe, Kraftstofffilter, Luftfilter, Oelfilter, Auspuff, Lenkung,
    BremsscheibeV, BremsscheibeH, BelaegeV, BelaegeH,
    ReifenVL, ReifenVR, ReifenHL, ReifenHR,
    FederVL, FederVR, FederHL, FederHR,
    Haube, Kofferraumklappe, StossV, StossH, TuerVL, TuerVR, TuerHL, TuerHR,
    Frontscheibe, Heckscheibe, ScheibeVL, ScheibeVR, ScheibeHL, ScheibeHR,
    ScheinwerferL, ScheinwerferR, Ruecklichter, Hupe, Radio,
    Anzahl,
}

/// <summary>Trefferzonen nach Master v19 Kap. 11j („Front, Heck, Seiten, Dach und Unterboden getrennt auswerten“).</summary>
public enum TrefferZone : byte { Front, Heck, Links, Rechts, Dach, Unterboden }

/// <summary>Ergebnis eines Startversuchs (Kap. 11i „Beim Start greifen Batterie, Sicherungen, Relais, Anlasser, Zündspule, Zündkerzen und
/// Kraftstoffpumpe ineinander“).</summary>
public enum StartErgebnis : byte { Laeuft, KeinStrom, AnlasserDefekt, KeineZuendung, KeinBenzin, PumpeDefekt, MotorDefekt, FehltTeil, Fehlzuendung, KeinSchluessel }

/// <summary>
/// Teilesystem eines Kraftfahrzeugs nach Master v19 Kap. 11i/11j („Das Prinzip ist an Project Zomboid angelehnt, Umsetzung und Daten sind eigen“):
/// jedes Teil hat einen Zustand 0–100 (−1 = fehlt) und eine Qualität (0 alt, 1 normal, 2 neu). Dazu Zündkerzen einzeln, Batterieladung,
/// Öl- und Kühlmittelstand, Motortemperatur und Reifenluft je Rad. Reine Rechnung ohne Szene (testbar), keine Speicherbelegung im Takt.
/// Die Wirkung aufs Fahren holt sich <see cref="Vehicle"/> über die Faktoren (Leistung, Bremse je Achse, Haftung/Federung je Rad,
/// Ziehen zur Seite, Lärm, Verbrauch). Werte sind eigene Annahmen nach echter Technik; Zomboid-Zahlen nur als Größenordnung (funde/zomboid_fahrzeuge.md).
/// </summary>
public sealed class FahrzeugTeile
{
    public const int N = (int)TeilArt.Anzahl;
    /// <summary>Zustand je Teil 0–100, −1 = nicht eingebaut.</summary>
    public sbyte[] Z = new sbyte[N];
    /// <summary>Qualität je Teil: 0 alt, 1 normal, 2 neu (wirkt auf Verschleiß).</summary>
    public byte[] Q = new byte[N];
    /// <summary>Zündkerzen einzeln (Zustand, −1 = fehlt); Anzahl = Zylinder.</summary>
    public sbyte[] Kerzen = Array.Empty<sbyte>();
    /// <summary>Batterieladung 0–1, Öl- und Kühlmittelstand 0–1, Motortemperatur °C.</summary>
    public float Ladung = 1f, Oel = 1f, Kuehlmittel = 1f, Temp = 20f;
    /// <summary>Reifenluft je Rad (VL, VR, HL, HR) 0–1.</summary>
    public float[] Luft = { 1f, 1f, 1f, 1f };
    public bool Laeuft;
    /// <summary>Ölwanne beschädigt (Unterboden): Öl läuft aus.</summary>
    public bool OelLeck;
    /// <summary>Verzogene Spur nach Lenkschaden: −1 zieht links, +1 rechts.</summary>
    public sbyte ZiehSeite = 1;
    /// <summary>Verschleiß-Rest je Teil (Bruchteile eines Zustandspunkts), damit Speichern/Laden exakt fortsetzt.</summary>
    public float[] Abn = new float[N];
    public uint Rng = 0x9E3779B9u;

    private bool[] _plan = new bool[N];
    private VehicleDef _d;
    private float _stossT, _stoss;
    [JsonIgnore] public VehicleDef Def => _d;

    /// <summary>Kurzer Lärmstoß (Anlasser, Fehlzündung, Hupe), Radius in m, klingt in <paramref name="dauer"/> s ab.</summary>
    public void Laermstoss(float radius, float dauer) { if (radius >= _stoss * (_stossT > 0f ? 1f : 0f)) { _stoss = radius; _stossT = dauer; } }

    /// <summary>Neues, heiles Fahrzeug nach Bauplan.</summary>
    public static FahrzeugTeile Neu(VehicleDef d)
    {
        var t = new FahrzeugTeile();
        t.Binde(d);
        for (int i = 0; i < N; i++) { t.Z[i] = t._plan[i] ? (sbyte)100 : (sbyte)-1; t.Q[i] = 1; }
        t.Kerzen = new sbyte[Math.Max(1, d.Zylinder)];
        for (int i = 0; i < t.Kerzen.Length; i++) t.Kerzen[i] = 100;
        return t;
    }

    /// <summary>Nach dem Laden: Bauplan der Fahrzeugart anhängen und Felder auf gültige Länge bringen (alte/fremde Stände).</summary>
    public void Binde(VehicleDef d)
    {
        _d = d;
        _plan = new bool[N];
        foreach (var a in d.Bauplan) _plan[(int)a] = true;
        if (Z == null || Z.Length != N) { var z = new sbyte[N]; for (int i = 0; i < N; i++) z[i] = Z != null && i < Z.Length ? Z[i] : (_plan[i] ? (sbyte)100 : (sbyte)-1); Z = z; }
        if (Q == null || Q.Length != N) { var q = new byte[N]; for (int i = 0; i < N; i++) q[i] = Q != null && i < Q.Length ? Q[i] : (byte)1; Q = q; }
        if (Abn == null || Abn.Length != N) Abn = new float[N];
        if (Luft == null || Luft.Length != 4) Luft = new[] { 1f, 1f, 1f, 1f };
        Kerzen ??= Array.Empty<sbyte>();
        if (Kerzen.Length != Math.Max(1, d.Zylinder)) { var k = new sbyte[Math.Max(1, d.Zylinder)]; for (int i = 0; i < k.Length; i++) k[i] = i < Kerzen.Length ? Kerzen[i] : (sbyte)100; Kerzen = k; }
        for (int i = 0; i < N; i++) if (!_plan[i]) Z[i] = -1;
    }

    public bool ImPlan(TeilArt a) => _plan[(int)a];
    public bool Da(TeilArt a) => Z[(int)a] >= 0;
    /// <summary>Zustand 0–1 (fehlt = 0).</summary>
    public float F(TeilArt a) => Z[(int)a] <= 0 ? 0f : Z[(int)a] * 0.01f;
    /// <summary>Wie <see cref="F"/>, aber ein Teil, das die Fahrzeugart nicht hat, zählt als heil (z. B. Kofferraumklappe am Buggy).</summary>
    private float Fo(TeilArt a) => _plan[(int)a] ? F(a) : 1f;

    public void Setze(TeilArt a, int zustand) { if (_plan[(int)a]) Z[(int)a] = (sbyte)Math.Clamp(zustand, -1, 100); }
    public void Ausbauen(TeilArt a) => Setze(a, -1);

    // ------------------------------------------------------------------ Zufall (ohne Belegung, reproduzierbar)

    private float Zufall() { uint x = Rng; x ^= x << 13; x ^= x >> 17; x ^= x << 5; Rng = x == 0 ? 0x9E3779B9u : x; return (Rng >> 8) * (1f / 16777216f); }

    /// <summary>Fundzustand (Kap. 11h: „Häufig fehlen Batterie, Treibstoff, Reifen oder Schlüssel. Der Zustand entsteht reproduzierbar aus Seed
    /// und Fundort“). Gibt den Tankfüllanteil zurück.</summary>
    public float Fundzustand(int seed)
    {
        Rng = (uint)seed * 2654435761u ^ 0xA5A5A5A5u; if (Rng == 0) Rng = 1;
        for (int i = 0; i < N; i++)
        {
            if (!_plan[i]) continue;
            float r = Zufall();
            Z[i] = (sbyte)(15 + (int)(r * r * 0f + Zufall() * 85f));   // gleichverteilt 15–100
            Q[i] = (byte)(Zufall() < 0.6f ? 0 : 1);
        }
        for (int i = 0; i < Kerzen.Length; i++) Kerzen[i] = (sbyte)(20 + (int)(Zufall() * 80f));
        if (Zufall() < 0.45f) Z[(int)TeilArt.Batterie] = -1;
        for (int i = 0; i < 4; i++) { if (Zufall() < 0.15f) Z[(int)TeilArt.ReifenVL + i] = -1; Luft[i] = 0.55f + Zufall() * 0.45f; }
        if (Zufall() < 0.2f) Kerzen[(int)(Zufall() * Kerzen.Length) % Kerzen.Length] = 0;
        Ladung = Zufall() * 0.8f;
        Oel = 0.3f + Zufall() * 0.7f; Kuehlmittel = 0.3f + Zufall() * 0.7f; Temp = 15f;
        ZiehSeite = (sbyte)(Zufall() < 0.5f ? -1 : 1);
        float tank = Zufall();
        return tank < 0.5f ? 0f : (tank - 0.5f) * 1.2f;
    }

    // ------------------------------------------------------------------ Wirkung aufs Fahren

    /// <summary>Mittlerer Kerzenzustand 0–1 und Anteil zündender Kerzen (Zustand &gt; 0).</summary>
    public (float mittel, float zuenden) KerzenWerte()
    {
        if (Kerzen.Length == 0) return (1f, 1f);
        float s = 0f; int ok = 0;
        for (int i = 0; i < Kerzen.Length; i++) if (Kerzen[i] > 0) { s += Kerzen[i] * 0.01f; ok++; }
        return (ok == 0 ? 0f : s / ok, ok / (float)Kerzen.Length);
    }

    /// <summary>Motorleistung als Anteil 0–1 der Nennleistung: Motorzustand (ab 60 % voll, darunter bis 40 %), Zündkerzen (fehlende Zylinder
    /// fallen aus, abgenutzte zünden schwach), Luft- und Kraftstofffilter (Kap. 11i „Verstopfte Filter senken die Leistung“), Überhitzung.</summary>
    public float Leistung()
    {
        if (!Laeuft) return 0f;
        float m = F(TeilArt.Motor);
        float motor = 0.4f + 0.6f * MathF.Min(1f, m / 0.6f);
        var (kerze, zuenden) = KerzenWerte();
        float k = zuenden * (0.75f + 0.25f * kerze);
        float filter = (0.8f + 0.2f * Fo(TeilArt.Luftfilter)) * (0.75f + 0.25f * Fo(TeilArt.Kraftstofffilter));
        float hitze = Temp > 112f ? MathF.Max(0.5f, 1f - (Temp - 112f) * 0.03f) : 1f;
        return motor * k * filter * hitze;
    }

    /// <summary>Anteil der Motorkraft, der an den Rädern ankommt: Getriebe (0 = keine Kraft) und Kupplung (verschlissen rutscht, Kap. 11i).</summary>
    public float Kraftfluss()
    {
        float g = F(TeilArt.Getriebe);
        if (g <= 0f) return 0f;
        float kupp = Fo(TeilArt.Kupplung);
        float rutscht = kupp >= 0.35f ? 1f : 0.35f + kupp * 1.85f;
        return (0.7f + 0.3f * MathF.Min(1f, g / 0.5f)) * rutscht;
    }

    /// <summary>Bremswirkung einer Achse 0–1 (Kap. 11i „Abgenutzte Bremsbeläge verlängern den Bremsweg“): ohne Belag schleift Metall auf Metall,
    /// ohne Scheibe keine Bremse.</summary>
    public float Bremse(bool vorn)
    {
        var s = vorn ? TeilArt.BremsscheibeV : TeilArt.BremsscheibeH; var b = vorn ? TeilArt.BelaegeV : TeilArt.BelaegeH;
        if (!_plan[(int)s]) return 1f;
        if (!Da(s)) return 0f;
        float belag = F(b);
        float wirk = belag > 0f ? 0.45f + 0.55f * MathF.Min(1f, belag / 0.3f) : 0.2f;
        return wirk * (0.7f + 0.3f * F(s));
    }

    /// <summary>Haftung eines Rades (0 VL, 1 VR, 2 HL, 3 HR) als Faktor: platt oder ohne Reifen (auf der Felge) deutlich weniger.</summary>
    public float Reifen(int rad)
    {
        var a = TeilArt.ReifenVL + rad;
        if (!_plan[(int)a]) return 1f;
        if (!Da(a)) return 0.35f;
        float luft = Luft[rad];
        float l = luft < 0.15f ? 0.55f : 0.7f + 0.3f * MathF.Min(1f, luft / 0.75f);
        return l * (0.85f + 0.15f * F(a));
    }

    /// <summary>Zusätzlicher Rollwiderstand (Anteil der Radlast) bei plattem Reifen oder Felge.</summary>
    public float Walken(int rad)
    {
        var a = TeilArt.ReifenVL + rad;
        if (!_plan[(int)a]) return 0f;
        if (!Da(a)) return 0.12f;
        return Luft[rad] < 0.15f ? 0.06f : Luft[rad] < 0.5f ? 0.02f : 0f;
    }

    /// <summary>Dämpfer-Faktor eines Rades: kaputte Federung schaukelt (Kap. 11i), ohne Federbein fast keine Dämpfung.</summary>
    public float Federung(int rad)
    {
        var a = TeilArt.FederVL + rad;
        if (!_plan[(int)a]) return 1f;
        return Da(a) ? 0.3f + 0.7f * F(a) : 0.15f;
    }

    /// <summary>Lenkrate als Faktor: ein Lenkschaden macht das Lenken träge.</summary>
    public float LenkRate() => 0.55f + 0.45f * Fo(TeilArt.Lenkung);

    /// <summary>Ziehen zur Seite (rad am Vorderrad, + = links): ungleiche Reifen links/rechts, verzogene Spur nach Lenkschaden (Kap. 11j „Ein beschädigter
    /// Reifen zieht zur Seite … Ein Lenkschaden verzieht die Spur“), beim Bremsen ungleiche Bremsen.</summary>
    public float Ziehen(float bremse)
    {
        float links = Reifen(0) + Reifen(2), rechts = Reifen(1) + Reifen(3);
        float z = (rechts - links) * 0.045f;   // weniger Haftung links → zieht nach links
        z += (1f - Fo(TeilArt.Lenkung)) * 0.035f * ZiehSeite;
        return z;
    }

    /// <summary>Lärmradius in m (Kap. 11i „Ein defekter Auspuff macht das Fahrzeug lauter und lockt Zombies an“). Läuft der Motor nicht: nur Lärmstöße.</summary>
    public float Laerm(float gas, bool vollgas)
    {
        float n = 0f;
        if (Laeuft && _d != null)
        {
            float basis = vollgas ? _d.LaermSprint : _d.Laerm;
            float last = 0.55f + 0.45f * Math.Clamp(MathF.Abs(gas), 0f, 1f);
            float auspuff = !_plan[(int)TeilArt.Auspuff] ? 1f : !Da(TeilArt.Auspuff) ? 2f : 1f + (1f - F(TeilArt.Auspuff)) * 0.8f;
            float motor = 1f + (1f - F(TeilArt.Motor)) * 0.3f + (1f - KerzenWerte().zuenden) * 0.4f;   // unrund, klopft
            n = basis * last * auspuff * motor;
        }
        return _stossT > 0f ? MathF.Max(n, _stoss) : n;
    }

    /// <summary>Verbrauchsfaktor: verschmutzte Filter, alte Kerzen und ein müder Motor schlucken mehr.</summary>
    public float Verbrauch()
    {
        var (kerze, zuenden) = KerzenWerte();
        return 1f + (1f - Fo(TeilArt.Luftfilter)) * 0.2f + (1f - kerze) * 0.25f + (1f - zuenden) * 0.3f + (1f - F(TeilArt.Motor)) * 0.3f;
    }

    // ------------------------------------------------------------------ Start und Fahrbereitschaft

    /// <summary>Was das Fahren (nicht den Motorstart) verhindert, oder null: Getriebe, Lenkung, ein Reifen fehlt, Bremse fehlt.</summary>
    public TeilArt? FahrHindernis()
    {
        foreach (var a in Fahrpflicht) if (_plan[(int)a] && !Da(a)) return a;
        if (_plan[(int)TeilArt.Getriebe] && F(TeilArt.Getriebe) <= 0f) return TeilArt.Getriebe;
        return null;
    }
    private static readonly TeilArt[] Fahrpflicht = { TeilArt.Getriebe, TeilArt.Lenkung, TeilArt.ReifenVL, TeilArt.ReifenVR, TeilArt.ReifenHL, TeilArt.ReifenHR, TeilArt.BremsscheibeV, TeilArt.BremsscheibeH };
    private static readonly TeilArt[] Startpflicht = { TeilArt.Motor, TeilArt.Batterie, TeilArt.Anlasser, TeilArt.Zuendspule, TeilArt.Tank, TeilArt.Benzinpumpe, TeilArt.Kuehler, TeilArt.Zuendschloss, TeilArt.Sicherungen, TeilArt.Kabelbaum };

    /// <summary>Strom für Anlasser, Licht, Radio: Batterie da, geladen, Sicherungen und Kabelbaum heil.</summary>
    public bool Strom => (!_plan[(int)TeilArt.Batterie] || (Da(TeilArt.Batterie) && F(TeilArt.Batterie) > 0f && Ladung > 0.02f)) && Fo(TeilArt.Sicherungen) > 0f && Fo(TeilArt.Kabelbaum) > 0f;

    /// <summary>Startversuch (Kap. 11i). <paramref name="benzin"/> = Liter im Tank, <paramref name="zuendung"/> = Schlüssel steckt oder kurzgeschlossen.
    /// Jeder Versuch kostet Ladung und macht Lärm (Anlasser); Fehlzündungen hängen am Zustand von Kerzen, Spule, Batterie und Motor.</summary>
    public StartErgebnis Starten(float benzin, bool zuendung)
    {
        if (Laeuft) return StartErgebnis.Laeuft;
        if (!zuendung) return StartErgebnis.KeinSchluessel;
        foreach (var a in Startpflicht) if (_plan[(int)a] && !Da(a)) return StartErgebnis.FehltTeil;
        if (!Strom) return StartErgebnis.KeinStrom;
        if (F(TeilArt.Anlasser) <= 0f) return StartErgebnis.AnlasserDefekt;
        Ladung = MathF.Max(0f, Ladung - 0.015f * (1.5f - Fo(TeilArt.Batterie) * 0.5f));
        Laermstoss(_d != null ? _d.Laerm * 0.6f : 15f, 1.2f);
        if (F(TeilArt.Motor) <= 0f || Oel <= 0f && F(TeilArt.Motor) < 0.05f) return StartErgebnis.MotorDefekt;
        if (benzin <= 0f) return StartErgebnis.KeinBenzin;
        if (F(TeilArt.Benzinpumpe) <= 0f) return StartErgebnis.PumpeDefekt;
        var (kerze, zuenden) = KerzenWerte();
        if (zuenden <= 0f || F(TeilArt.Zuendspule) <= 0f) return StartErgebnis.KeineZuendung;
        float chance = MathF.Pow(kerze, 0.6f) * MathF.Sqrt(zuenden) * (0.55f + 0.45f * F(TeilArt.Zuendspule)) * (0.6f + 0.4f * F(TeilArt.Anlasser))
                     * MathF.Min(1f, Ladung / 0.25f + 0.2f) * (0.65f + 0.35f * F(TeilArt.Motor)) * (Temp < 0f ? 0.7f : 1f);
        chance = Math.Clamp(chance * 1.15f, 0.05f, 0.98f);
        if (Zufall() > chance) { Laermstoss(_d != null ? _d.LaermSprint * 0.8f : 30f, 0.8f); return StartErgebnis.Fehlzuendung; }   // Knall/Stottern
        Laeuft = true;
        return StartErgebnis.Laeuft;
    }

    public void Abstellen() => Laeuft = false;

    public static string Text(StartErgebnis e) => e switch
    {
        StartErgebnis.Laeuft => "Motor läuft.",
        StartErgebnis.KeinStrom => "Nichts passiert: kein Strom (Batterie leer oder fehlt, Sicherung oder Kabel kaputt).",
        StartErgebnis.AnlasserDefekt => "Es klickt nur: der Anlasser ist defekt.",
        StartErgebnis.KeineZuendung => "Der Motor dreht, zündet aber nicht (Zündkerzen oder Zündspule).",
        StartErgebnis.KeinBenzin => "Der Motor dreht, springt aber nicht an: kein Benzin im Tank.",
        StartErgebnis.PumpeDefekt => "Der Motor dreht, springt aber nicht an: die Benzinpumpe fördert nicht.",
        StartErgebnis.MotorDefekt => "Der Motor ist fest oder zerstört.",
        StartErgebnis.FehltTeil => "Es fehlt ein Teil zum Starten.",
        StartErgebnis.Fehlzuendung => "Der Motor stottert und geht aus. Noch einmal versuchen.",
        StartErgebnis.KeinSchluessel => "Kein Schlüssel.",
        _ => "",
    };

    /// <summary>Erstes fehlendes Startteil (für die Meldung „es fehlt …“), sonst null.</summary>
    public TeilArt? FehlendesStartteil()
    {
        foreach (var a in Startpflicht) if (_plan[(int)a] && !Da(a)) return a;
        return null;
    }

    // ------------------------------------------------------------------ Takt: Verschleiß, Flüssigkeiten, Temperatur, Batterie

    /// <summary>Ein Takt (Kap. 11i Flüssigkeiten, 11j Verschleiß). Gibt die Liter zurück, die durch ein Tankleck verloren gehen.
    /// <paramref name="tempo"/> m/s, <paramref name="gas"/> 0–1, <paramref name="bremse"/> 0–1, <paramref name="gelaende"/> 0 Straße … 1 Gelände,
    /// <paramref name="verbraucherW"/> Stromverbrauch (Licht, Radio) in Anteil Ladung je Stunde.</summary>
    public float Takt(float dt, float tempo, float gas, float bremse, float gelaende, float verbraucherW = 0f)
    {
        if (_stossT > 0f) _stossT -= dt;
        float v = MathF.Abs(tempo);
        // Batterie: Lichtmaschine mit Keilriemen lädt bei laufendem Motor, Verbraucher entladen (Kap. 11i „Lichtmaschine und Keilriemen laden die Batterie“)
        if (Da(TeilArt.Batterie) || !_plan[(int)TeilArt.Batterie])
        {
            float laden = Laeuft ? 0.0006f * Fo(TeilArt.Lichtmaschine) * (Fo(TeilArt.Keilriemen) > 0f ? 1f : 0f) : 0f;   // ~0 → voll in ~30 min Fahrt
            float kapazitaet = 0.35f + 0.65f * Fo(TeilArt.Batterie);
            Ladung = Math.Clamp(Ladung + (laden - verbraucherW / 3600f) * dt / kapazitaet, 0f, 1f);
        }
        // Temperatur: Ziel 90 °C im Lauf; schwacher Kühler oder wenig Kühlmittel → Überhitzung (Kap. 11i „Zu wenig Kühlmittel führt zu Überhitzung,
        // Dampf und Leistungsverlust“); ohne Haube kühlt der Fahrtwind etwas mit
        float kuehl = Fo(TeilArt.Kuehler) * MathF.Min(1f, Kuehlmittel / 0.4f) * (Fo(TeilArt.Keilriemen) > 0f ? 1f : 0.4f);
        float ziel = Laeuft ? 88f + 10f * gas + (1f - kuehl) * 70f - MathF.Min(v, 20f) * 0.3f * kuehl : 20f;
        Temp += (ziel - Temp) * MathF.Min(1f, dt * (Laeuft ? 0.02f : 0.004f));
        // Lecks: Kühler unter 50 %, Ölwanne
        if (_plan[(int)TeilArt.Kuehler] && F(TeilArt.Kuehler) < 0.5f) Kuehlmittel = MathF.Max(0f, Kuehlmittel - (0.5f - F(TeilArt.Kuehler)) * 0.004f * dt);
        if (OelLeck) Oel = MathF.Max(0f, Oel - 0.003f * dt);
        float leck = 0f;
        if (_plan[(int)TeilArt.Tank] && Da(TeilArt.Tank) && F(TeilArt.Tank) < 0.7f) leck = (0.7f - F(TeilArt.Tank)) * 0.004f * dt;   // L/s
        // Reifen verlieren Luft, wenn sie schwach sind; sehr schwache Reifen platzen bei Tempo
        for (int i = 0; i < 4; i++)
        {
            var a = TeilArt.ReifenVL + i;
            if (!_plan[(int)a] || !Da(a)) continue;
            float z = F(a);
            if (z < 0.3f) Luft[i] = MathF.Max(0f, Luft[i] - (0.3f - z) * 0.002f * dt);
            if (z < 0.15f && v > 8f && Zufall() < (0.15f - z) * 0.02f * dt) { Luft[i] = 0f; Setze(a, 0); Laermstoss(40f, 0.5f); }
        }
        if (!Laeuft) return leck;
        // Motor: Öl wird verbraucht; wenig Öl → Verschleiß bis zum Festfressen; Hitze schadet (Kap. 11i)
        Oel = MathF.Max(0f, Oel - 0.0000025f * (1f + gas) * dt);
        float motorAbn = 0.00004f * (1f + gas) * (1.6f - Fo(TeilArt.Oelfilter) * 0.6f);
        if (Oel < 0.15f) motorAbn += (0.15f - Oel) * 2f;
        if (Temp > 115f) motorAbn += (Temp - 115f) * 0.02f;
        Abnutzen(TeilArt.Motor, motorAbn * dt);
        if (F(TeilArt.Motor) <= 0f || Oel <= 0f && F(TeilArt.Motor) < 0.3f) { Laeuft = false; Laermstoss(_d != null ? _d.LaermSprint : 40f, 1f); return leck; }
        // Verschleiß der Kleinteile im Lauf (je Stunde grob: Filter/Kerzen ~1 %, Kupplung beim Anfahren)
        Abnutzen(TeilArt.Luftfilter, (0.0003f + gelaende * 0.001f) * dt);
        Abnutzen(TeilArt.Kraftstofffilter, 0.0002f * dt);
        Abnutzen(TeilArt.Oelfilter, 0.0002f * dt);
        Abnutzen(TeilArt.Keilriemen, 0.0001f * dt);
        for (int i = 0; i < Kerzen.Length; i++)
            if (Kerzen[i] > 0) { int idx = (int)TeilArt.Zuendspule; Abn[idx] += 0f; KerzeAbnutzen(i, 0.00025f * (1f + gas) * dt); }
        if (v > 1f)
        {
            float km = v * dt / 1000f;
            // Reifen und Federung: ~0,2 % je km auf der Straße, im Gelände ×6 (Werte nach Größenordnung des Vorbilds, eigene Zahlen)
            float rq = 0.15f + 0.9f * gelaende;
            for (int i = 0; i < 4; i++) { Abnutzen(TeilArt.ReifenVL + i, km * rq * Faktor(TeilArt.ReifenVL + i)); Abnutzen(TeilArt.FederVL + i, km * rq * 0.6f * Faktor(TeilArt.FederVL + i)); }
            Abnutzen(TeilArt.Auspuff, km * (0.05f + gelaende * 0.4f));
            Abnutzen(TeilArt.Lenkung, km * 0.02f * (1f + gelaende));
            if (bremse > 0.05f)
            {
                float b = bremse * v * dt * 0.004f;   // Beläge: Vollbremsung aus 100 km/h ≈ 0,3 %
                Abnutzen(TeilArt.BelaegeV, b * 1.2f); Abnutzen(TeilArt.BelaegeH, b * 0.8f);
                if (F(TeilArt.BelaegeV) <= 0f) Abnutzen(TeilArt.BremsscheibeV, b * 4f);   // Metall auf Metall frisst die Scheibe
                if (F(TeilArt.BelaegeH) <= 0f) Abnutzen(TeilArt.BremsscheibeH, b * 4f);
            }
        }
        else if (gas > 0.2f) Abnutzen(TeilArt.Kupplung, 0.002f * gas * dt);   // Anfahren
        return leck;
    }

    /// <summary>Verschleißfaktor nach Qualität (alt 1,4, normal 1, neu 0,7).</summary>
    private float Faktor(TeilArt a) => Q[(int)a] switch { 0 => 1.4f, 2 => 0.7f, _ => 1f };

    /// <summary>Zustand um <paramref name="punkte"/> senken (Bruchteile sammeln sich, kein Zufall).</summary>
    public void Abnutzen(TeilArt a, float punkte)
    {
        int i = (int)a;
        if (!_plan[i] || Z[i] <= 0 || punkte <= 0f) return;
        Abn[i] += punkte * (a == TeilArt.Motor || a >= TeilArt.ReifenVL && a <= TeilArt.FederHR ? 1f : Faktor(a));
        if (Abn[i] < 1f) return;
        int ganz = (int)Abn[i]; Abn[i] -= ganz;
        Z[i] = (sbyte)Math.Max(0, Z[i] - ganz);
    }

    private float _kerzeAbn;
    private void KerzeAbnutzen(int i, float punkte)
    {
        _kerzeAbn += punkte;
        if (_kerzeAbn < 1f) return;
        _kerzeAbn -= 1f;
        Kerzen[i] = (sbyte)Math.Max(0, Kerzen[i] - 1);
    }

    // ------------------------------------------------------------------ Schaden nach Trefferzone

    private static readonly TeilArt[] ZFront = { TeilArt.StossV, TeilArt.Kuehler, TeilArt.ScheinwerferL, TeilArt.ScheinwerferR, TeilArt.Haube, TeilArt.Motor, TeilArt.Lichtmaschine, TeilArt.Keilriemen, TeilArt.Frontscheibe, TeilArt.Batterie };
    private static readonly float[] GFront = { 1.4f, 1.1f, 1.2f, 1.2f, 1.0f, 0.45f, 0.5f, 0.4f, 0.35f, 0.3f };
    private static readonly TeilArt[] ZHeck = { TeilArt.StossH, TeilArt.Kofferraumklappe, TeilArt.Ruecklichter, TeilArt.Heckscheibe, TeilArt.Tank, TeilArt.Auspuff };
    private static readonly float[] GHeck = { 1.4f, 1.1f, 1.2f, 0.7f, 0.4f, 0.5f };
    private static readonly TeilArt[] ZLinks = { TeilArt.TuerVL, TeilArt.TuerHL, TeilArt.ScheibeVL, TeilArt.ScheibeHL, TeilArt.ReifenVL, TeilArt.ReifenHL, TeilArt.FederVL, TeilArt.FederHL, TeilArt.Lenkung };
    private static readonly float[] GSeite = { 1.3f, 1.3f, 1.0f, 1.0f, 0.35f, 0.35f, 0.4f, 0.4f, 0.25f };
    private static readonly TeilArt[] ZRechts = { TeilArt.TuerVR, TeilArt.TuerHR, TeilArt.ScheibeVR, TeilArt.ScheibeHR, TeilArt.ReifenVR, TeilArt.ReifenHR, TeilArt.FederVR, TeilArt.FederHR, TeilArt.Lenkung };
    private static readonly TeilArt[] ZDach = { TeilArt.Frontscheibe, TeilArt.Heckscheibe, TeilArt.ScheibeVL, TeilArt.ScheibeVR, TeilArt.Haube };
    private static readonly float[] GDach = { 0.9f, 0.7f, 0.5f, 0.5f, 0.6f };
    private static readonly TeilArt[] ZUnten = { TeilArt.Auspuff, TeilArt.Tank, TeilArt.FederVL, TeilArt.FederVR, TeilArt.FederHL, TeilArt.FederHR, TeilArt.Lenkung, TeilArt.Getriebe };
    private static readonly float[] GUnten = { 1.2f, 0.7f, 0.5f, 0.5f, 0.5f, 0.5f, 0.6f, 0.3f };

    /// <summary>Schaden an einer Trefferzone (Kap. 11j „Ein Frontaufprall trifft Stoßstange, Kühler, Motor und Scheinwerfer. Kontakt am Unterboden trifft
    /// Ölwanne, Auspuff und Tank“). <paramref name="staerke"/> = Zustandspunkte am meistgetroffenen Teil (vor Gewichtung).</summary>
    public void Treffer(TrefferZone zone, float staerke)
    {
        if (staerke <= 0f) return;
        var (teile, gew) = zone switch
        {
            TrefferZone.Front => (ZFront, GFront), TrefferZone.Heck => (ZHeck, GHeck), TrefferZone.Links => (ZLinks, GSeite),
            TrefferZone.Rechts => (ZRechts, GSeite), TrefferZone.Dach => (ZDach, GDach), _ => (ZUnten, GUnten),
        };
        for (int i = 0; i < teile.Length; i++)
        {
            var a = teile[i];
            if (!_plan[(int)a] || !Da(a)) continue;
            // Stoßfänger, Haube und Türen schützen die Teile dahinter: je heiler die Knautschzone, desto weniger dringt durch
            float schutz = zone == TrefferZone.Front && i >= 5 ? 0.5f + 0.5f * (1f - Fo(TeilArt.StossV)) : zone == TrefferZone.Heck && i >= 3 ? 0.5f + 0.5f * (1f - Fo(TeilArt.StossH)) : 1f;
            float s = staerke * gew[i] * schutz * (0.8f + 0.4f * Zufall());
            Z[(int)a] = (sbyte)Math.Max(0, Z[(int)a] - (int)MathF.Round(s));
        }
        if (zone == TrefferZone.Unterboden && staerke > 25f && Zufall() < 0.5f) OelLeck = true;
        if (zone is TrefferZone.Links or TrefferZone.Rechts or TrefferZone.Unterboden && staerke > 15f) ZiehSeite = (sbyte)(zone == TrefferZone.Rechts ? 1 : -1);
        if (zone == TrefferZone.Front && F(TeilArt.Motor) <= 0f) Laeuft = false;
    }

    /// <summary>Zone aus der Stoßrichtung im Fahrzeugraum (x rechts, y oben, z hinten = Godot-Konvention, Fahrtrichtung −z).</summary>
    public static TrefferZone Zone(float x, float y, float z)
    {
        float ax = MathF.Abs(x), ay = MathF.Abs(y), az = MathF.Abs(z);
        if (ay > ax && ay > az) return y > 0f ? TrefferZone.Unterboden : TrefferZone.Dach;   // Stoß nach oben = von unten getroffen
        if (az >= ax) return z > 0f ? TrefferZone.Front : TrefferZone.Heck;                   // Stoß nach hinten = vorn aufgeprallt
        return x > 0f ? TrefferZone.Links : TrefferZone.Rechts;                                // Stoß nach rechts = links getroffen
    }

    // ------------------------------------------------------------------ Anzeige

    public static string Name(TeilArt a) => a switch
    {
        TeilArt.Motor => "Motor", TeilArt.Getriebe => "Getriebe", TeilArt.Kupplung => "Kupplung", TeilArt.Kuehler => "Kühler", TeilArt.Zuendspule => "Zündspule",
        TeilArt.Anlasser => "Anlasser", TeilArt.Lichtmaschine => "Lichtmaschine", TeilArt.Keilriemen => "Keilriemen", TeilArt.Batterie => "Batterie",
        TeilArt.Sicherungen => "Sicherungen", TeilArt.Kabelbaum => "Kabelbaum", TeilArt.Zuendschloss => "Zündschloss", TeilArt.Tank => "Tank",
        TeilArt.Benzinpumpe => "Benzinpumpe", TeilArt.Kraftstofffilter => "Kraftstofffilter", TeilArt.Luftfilter => "Luftfilter", TeilArt.Oelfilter => "Ölfilter",
        TeilArt.Auspuff => "Auspuff", TeilArt.Lenkung => "Lenkung", TeilArt.BremsscheibeV => "Bremsscheiben vorn", TeilArt.BremsscheibeH => "Bremsscheiben hinten",
        TeilArt.BelaegeV => "Bremsbeläge vorn", TeilArt.BelaegeH => "Bremsbeläge hinten", TeilArt.ReifenVL => "Reifen vorn links", TeilArt.ReifenVR => "Reifen vorn rechts",
        TeilArt.ReifenHL => "Reifen hinten links", TeilArt.ReifenHR => "Reifen hinten rechts", TeilArt.FederVL => "Federbein vorn links", TeilArt.FederVR => "Federbein vorn rechts",
        TeilArt.FederHL => "Federbein hinten links", TeilArt.FederHR => "Federbein hinten rechts", TeilArt.Haube => "Motorhaube", TeilArt.Kofferraumklappe => "Kofferraumklappe",
        TeilArt.StossV => "Stoßfänger vorn", TeilArt.StossH => "Stoßfänger hinten", TeilArt.TuerVL => "Tür vorn links", TeilArt.TuerVR => "Tür vorn rechts",
        TeilArt.TuerHL => "Tür hinten links", TeilArt.TuerHR => "Tür hinten rechts", TeilArt.Frontscheibe => "Frontscheibe", TeilArt.Heckscheibe => "Heckscheibe",
        TeilArt.ScheibeVL => "Seitenscheibe vorn links", TeilArt.ScheibeVR => "Seitenscheibe vorn rechts", TeilArt.ScheibeHL => "Seitenscheibe hinten links",
        TeilArt.ScheibeHR => "Seitenscheibe hinten rechts", TeilArt.ScheinwerferL => "Scheinwerfer links", TeilArt.ScheinwerferR => "Scheinwerfer rechts",
        TeilArt.Ruecklichter => "Rücklichter", TeilArt.Hupe => "Hupe", TeilArt.Radio => "Radio", _ => a.ToString(),
    };

    /// <summary>Kopie für Speichern (eigene Felder, keine geteilten Felder mit dem laufenden Fahrzeug).</summary>
    public FahrzeugTeile Kopie()
    {
        var k = (FahrzeugTeile)MemberwiseClone();
        k.Z = (sbyte[])Z.Clone(); k.Q = (byte[])Q.Clone(); k.Kerzen = (sbyte[])Kerzen.Clone(); k.Luft = (float[])Luft.Clone(); k.Abn = (float[])Abn.Clone();
        k._plan = (bool[])_plan.Clone();
        return k;
    }
}
