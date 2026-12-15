using System;
using LordSurvival.Vehicles;

namespace LordSurvival.Audio;

/// <summary>Ereignis, das das Klangmodell einmalig auslöst (vom Fahrzeug-Klangknoten abgespielt).</summary>
public enum FahrzeugEreignis : byte { Keins, Anlassen, AnlassenLeer, Aus, Stottern, Schalten }

/// <summary>Eingaben für einen Klangtakt, aus dem Fahrzeug gelesen (kein Godot-Typ, damit ohne Szene testbar).</summary>
public struct FahrzeugKlangEingabe
{
    public float Speed;          // m/s längs, vorzeichenbehaftet
    public float Gas;            // −1 bremsen … 1 Gas
    public bool Handbremse, Pedaling, Fahrer, Boden;
    public bool Fahrbereit;      // Zustand > 0 und alle Pflichtteile
    public float Benzin;         // Liter (nur Fahrzeuge mit Motor)
    public float Weich;          // Untergrund 0 Asphalt … 1 Erde/Schlamm
    public float Naesse;         // 0–1 (Schlamm entsteht aus weich × nass)
}

/// <summary>
/// Klangmodell für Fahrzeuge (Master v19 Kap. 11a „Cockpit und Außenansicht mit nachvollziehbaren Motor-, Reifen- und Federungsgeräuschen
/// verbinden“, Kap. 11 „Geräusch“, Kap. 11a „Antrieb: Übersetzung, Motorbremse“). Reine Rechnung ohne Szene: aus Tempo, Gas und Zustand
/// werden Gänge, Drehzahl, Schleifenpegel und Einzelereignisse. Alle Felder sind vorab angelegt, kein Takt belegt Speicher.
/// <list type="bullet">
/// <item>Motorrad: Drehzahl aus Gang und Tempo (5 Gänge), Kupplungsschlupf beim Anfahren, Drehzahllücke beim Schalten,
/// Anlassen (bei leerem Tank nur Orgeln), Stottern wenn der Tank leer läuft, Aus beim Absteigen. Fünf Drehzahlschleifen werden gleichleistungs
/// überblendet, die Tonhöhe folgt der echten Drehzahl.</item>
/// <item>Fahrrad: Kette nur beim Treten, Freilauf-Klicken beim Rollen, Bremsquietschen beim Bremsen.</item>
/// <item>Beide: Reifenrauschen nach Untergrund (Asphalt, Kies, Erde, Schlamm).</item>
/// </list>
/// </summary>
public sealed class VehicleSoundModel
{
    /// <summary>Drehzahlstufen der Motorschleifen (Dateien motorrad_motor_&lt;rpm&gt;_loop).</summary>
    public static readonly int[] Stufen = { 1400, 2600, 4200, 6200, 8500 };
    public const float Leerlauf = 1400f, Hoechstdrehzahl = 8500f, Hochschalten = 6800f, Runterschalten = 2400f;
    /// <summary>Höchsttempo je Gang (m/s) bei Schaltdrehzahl, Motorrad (Master 11a: Übersetzung).</summary>
    static readonly float[] GangTempo = { 3.2f, 5.6f, 8.0f, 11.0f, 15.0f };
    public const float AnlassDauer = 1.9f, AnlassLeerDauer = 1.7f, SchaltSperre = 0.32f;

    public enum Zustand : byte { Aus, Anlassen, AnlassenLeer, Laeuft }

    readonly VehicleDef _def;
    readonly bool _motor;
    /// <summary>Gangtempi sind für das Motorrad (Sprint 14 m/s) gemessen; andere Motorfahrzeuge (Quad 18 m/s) strecken sie nach ihrem Sprinttempo.</summary>
    readonly float _skala;
    public Zustand Phase { get; private set; } = Zustand.Aus;
    public int Gang { get; private set; } = 1;
    public float Rpm { get; private set; }
    float _phaseT, _schaltT, _fahrer, _ein;
    bool _warLeer;

    /// <summary>Pegel 0–1 je Motorstufe (gleichleistungs überblendet) und Tonhöhe der Schleifen.</summary>
    public readonly float[] MotorGain = new float[5];
    public float MotorPitch = 1f;
    /// <summary>Gesamtpegel des Motors 0–1 nach Gas/Last (Leerlauf leise, Vollgas laut).</summary>
    public float MotorLaut;
    /// <summary>Reifen: Pegel je Untergrund (asphalt, kies, erde, schlamm) und gemeinsame Tonhöhe.</summary>
    public readonly float[] RollGain = new float[4];
    public float RollPitch = 1f;
    public float KetteGain, FreilaufGain, BremseGain, FahrradPitch = 1f, BremsePitch = 1f;
    public FahrzeugEreignis Ereignis;

    public VehicleSoundModel(VehicleDef def) { _def = def; _motor = def.Treibstoff; _skala = def.TempoSprint > 1f ? def.TempoSprint / 14f : 1f; }

    /// <summary>Gang aus Tempo und Drehzahlfenster; Schaltung ist nach SchaltSperre wieder möglich.</summary>
    public static int GangFuer(float speed, int aktuell)
    {
        float v = MathF.Abs(speed);
        int g = aktuell;
        if (v > GangTempo[g - 1] * 0.97f && g < 5) g++;
        else if (g > 1 && v < GangTempo[g - 1] * Runterschalten / Hochschalten) g--;
        return g;
    }

    /// <summary>Drehzahl, die Gang und Tempo ergeben (Kupplung geschlossen).</summary>
    public static float RpmFuer(float speed, int gang) => MathF.Max(Leerlauf, MathF.Abs(speed) / GangTempo[gang - 1] * Hochschalten);

    public static void StufenGewichte(float rpm, float[] g)
    {
        Array.Clear(g);
        if (rpm <= Stufen[0]) { g[0] = 1f; return; }
        if (rpm >= Stufen[^1]) { g[^1] = 1f; return; }
        for (int i = 0; i < Stufen.Length - 1; i++)
        {
            if (rpm > Stufen[i + 1]) continue;
            float t = (rpm - Stufen[i]) / (Stufen[i + 1] - Stufen[i]);
            g[i] = MathF.Cos(t * MathF.PI / 2f); g[i + 1] = MathF.Sin(t * MathF.PI / 2f);   // gleichleistungs: g0² + g1² = 1
            return;
        }
    }

    public void Update(in FahrzeugKlangEingabe e, float dt)
    {
        Ereignis = FahrzeugEreignis.Keins;
        float v = MathF.Abs(e.Speed);
        if (_motor) UpdateMotor(e, dt, v);
        UpdateFahrrad(e, v);
        UpdateRollen(e, v);
    }

    void UpdateMotor(in FahrzeugKlangEingabe e, float dt, float v)
    {
        // Aufsteigen → Anlassen; Absteigen → Aus (Master 11i: Motor, Batterie, Tank; Zündung/Schlüssel folgt mit dem Fahrzeugmenü)
        if (e.Fahrer && _fahrer <= 0f)
        {
            if (Phase == Zustand.Aus)
            {
                bool tankt = e.Benzin > 0f && e.Fahrbereit;
                Phase = tankt ? Zustand.Anlassen : Zustand.AnlassenLeer; _phaseT = 0f;
                Ereignis = tankt ? FahrzeugEreignis.Anlassen : FahrzeugEreignis.AnlassenLeer;
            }
        }
        _fahrer = e.Fahrer ? 1f : 0f;
        if (!e.Fahrer && Phase == Zustand.Laeuft) { Phase = Zustand.Aus; Ereignis = FahrzeugEreignis.Aus; Rpm = 0f; }
        else if (!e.Fahrer && Phase != Zustand.Aus) { Phase = Zustand.Aus; Rpm = 0f; }

        _phaseT += dt;
        if (Phase == Zustand.Anlassen && _phaseT >= AnlassDauer) { Phase = Zustand.Laeuft; Rpm = Leerlauf; _ein = 0f; }
        else if (Phase == Zustand.AnlassenLeer && _phaseT >= AnlassLeerDauer) Phase = Zustand.Aus;   // springt nicht an, bleibt aus

        if (Phase == Zustand.Laeuft)
        {
            if (e.Benzin <= 0f)
            {
                Phase = Zustand.Aus; Ereignis = FahrzeugEreignis.Stottern; Rpm = 0f; _warLeer = true;
            }
        }
        if (Phase != Zustand.Laeuft)
        {
            Array.Clear(MotorGain); MotorLaut = 0f; return;
        }

        // Gang und Drehzahl
        _schaltT = MathF.Max(0f, _schaltT - dt);
        float vs = e.Speed / _skala;
        int neu = GangFuer(vs, Gang);
        if (neu != Gang && _schaltT <= 0f && v > 0.5f) { Gang = neu; _schaltT = SchaltSperre; Ereignis = FahrzeugEreignis.Schalten; }
        float gas = MathF.Max(0f, e.Gas);
        float ziel;
        if (v < 1.0f * _skala) ziel = Leerlauf + gas * 3600f;                       // Kupplung schleift beim Anfahren, Gas hebt die Drehzahl
        else ziel = RpmFuer(vs, Gang) + (gas > 0.05f ? 0f : 0f);
        if (_schaltT > SchaltSperre * 0.4f) ziel = MathF.Max(Leerlauf, ziel * 0.72f);   // Drehzahllücke beim Kuppeln
        ziel = MathF.Min(ziel, Hoechstdrehzahl);
        // erste Ordnung: steigt träge, fällt etwas langsamer als sie steigt (Schwungmasse)
        float tau = ziel > Rpm ? 0.14f : 0.22f;
        Rpm += (ziel - Rpm) * MathF.Min(1f, dt / tau);
        StufenGewichte(Rpm, MotorGain);
        // Pitch: Schleife der nächsten Stufe wird zur echten Drehzahl gestimmt (±12 % ohne hörbares Quietschen)
        int near = 0; float best = float.MaxValue;
        for (int i = 0; i < Stufen.Length; i++) { float d = MathF.Abs(Rpm - Stufen[i]); if (d < best) { best = d; near = i; } }
        MotorPitch = Math.Clamp(Rpm / Stufen[near], 0.85f, 1.25f);
        _ein = MathF.Min(1f, _ein + dt / 0.5f);
        MotorLaut = _ein * Math.Clamp(0.35f + 0.65f * Math.Clamp((Rpm - Leerlauf) / (Hoechstdrehzahl - Leerlauf), 0f, 1f) + gas * 0.15f, 0f, 1f);
    }

    void UpdateFahrrad(in FahrzeugKlangEingabe e, float v)
    {
        bool fahrrad = !_motor;
        float tempo = Math.Clamp(v / 5f, 0f, 1.8f);
        FahrradPitch = Math.Clamp(0.5f + 0.5f * tempo, 0.5f, 1.5f);
        bool bremst = e.Fahrer && (e.Gas < -0.05f || e.Handbremse) && v > 1.2f && e.Boden;
        BremseGain = bremst ? Math.Clamp((v - 1.0f) / 5f, 0f, 1f) * (e.Handbremse ? 1f : MathF.Min(1f, -e.Gas)) : 0f;
        BremsePitch = Math.Clamp(0.85f + 0.2f * MathF.Min(1f, v / 8f), 0.8f, 1.1f);
        if (!fahrrad) { KetteGain = 0f; FreilaufGain = 0f; return; }
        KetteGain = e.Fahrer && e.Pedaling && v > 0.3f ? Math.Clamp(v / 3f, 0.15f, 1f) : 0f;
        // Freilauf klickt beim Rollen ohne Treten (Master 11a: Bremsen/Rollen), nicht im Stand
        FreilaufGain = e.Fahrer && !e.Pedaling && v > 0.8f && e.Boden && !bremst ? Math.Clamp(v / 4f, 0.2f, 1f) : 0f;
    }

    void UpdateRollen(in FahrzeugKlangEingabe e, float v)
    {
        if (!e.Boden || v < 0.2f) { Array.Clear(RollGain); RollPitch = 1f; return; }
        float s = Math.Clamp(e.Weich, 0f, 1f);
        float asphalt = Math.Clamp(1f - 2f * s, 0f, 1f);
        float kies = Math.Clamp(1f - MathF.Abs(2f * s - 1f), 0f, 1f);
        float weich = Math.Clamp(2f * s - 1f, 0f, 1f);
        float schlamm = weich * Math.Clamp(e.Naesse * 1.3f, 0f, 1f);
        float erde = weich - schlamm;
        float laut = MathF.Pow(Math.Clamp(v / 9f, 0f, 1f), 0.9f) * (_motor ? 0.8f : 0.6f);
        RollGain[0] = asphalt * laut; RollGain[1] = kies * laut; RollGain[2] = erde * laut; RollGain[3] = schlamm * laut;
        RollPitch = Math.Clamp(0.7f + 0.5f * MathF.Min(1f, v / 9f), 0.7f, 1.2f);
    }

    /// <summary>Für Tests und Mess-Läufe: Zustand zurücksetzen.</summary>
    public void Reset() { Phase = Zustand.Aus; Gang = 1; Rpm = 0f; _phaseT = _schaltT = _fahrer = _ein = 0f; Array.Clear(MotorGain); Array.Clear(RollGain); Ereignis = FahrzeugEreignis.Keins; _warLeer = false; }
    public bool WarLeer => _warLeer;
}
