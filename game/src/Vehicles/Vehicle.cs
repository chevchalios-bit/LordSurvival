using System;
using System.Collections.Generic;
using System.Linq;
using LordSurvival.Core;

namespace LordSurvival.Vehicles;

public enum FindState : byte { Wrack, Unvollstaendig, Fahrbereit }

/// <summary>
/// Fahrzeug aus dem gemeinsamen Teilebaukasten (Master 11c, 11h–11j): Plätze mit Teilen, Flüssigkeiten, Zündung,
/// Startlogik, Diagnose und Wirkung der Kleinteile. Reine Daten und Regeln ohne Szene; gespeichert wie es ist.
/// </summary>
public sealed class Vehicle
{
    public int Id;
    public VClass Class;
    public float X, Y, Z, Yaw;
    public FindState Found;
    public Dictionary<string, VPart> Parts = new();     // Platz → Teil (fehlt = kein Eintrag)
    public float Fuel;            // Liter
    public string FuelType;       // benzin/diesel; null beim Fahrrad
    public float Oil = 1f;        // Ölstand 0–1
    public float Coolant = 1f;    // Kühlmittel 0–1
    public float Charge = 1f;     // Batterieladung 0–1
    public float EngineTemp = 20f;// °C
    public bool KeyInside;        // Schlüssel liegt im Fahrzeug (Handschuhfach)
    public bool HasKey;           // Spieler besitzt den Schlüssel
    public bool Hotwired;         // kurzgeschlossen
    public bool Running;
    public float Odometer;        // km

    public ClassDef Def => Parts_.Def(Class);
    private static class Parts_ { public static ClassDef Def(VClass c) => Vehicles.Parts.Def(c); }
    public bool Motorized => Class != VClass.Fahrrad;

    public VPart At(string slot) => Parts.TryGetValue(slot, out var p) ? p : null;
    public IEnumerable<VPart> OfKind(PartKind k) => Vehicles.Parts.Slots(Class).Where(s => s.kind == k).Select(s => At(s.slot)).Where(p => p != null);
    /// <summary>Zustand 0–1 einer Teileart (bei mehreren der schlechteste), 0 = fehlt oder kaputt.</summary>
    public float C(PartKind k)
    {
        var slots = Vehicles.Parts.Slots(Class).Where(s => s.kind == k).ToList();
        if (slots.Count == 0) return 1f;
        float m = 1f;
        foreach (var s in slots) { var p = At(s.slot); m = MathF.Min(m, p == null ? 0f : p.Cond / 100f); }
        return m;
    }

    // ------------------------------------------------------------------ Ein- und Ausbau (11h/11i)

    /// <summary>Passt das Teil in diesen Platz? Gibt die Begründung zurück, wenn nicht.</summary>
    public string CanInstall(string slot, VPart p)
    {
        var s = Vehicles.Parts.Slots(Class).FirstOrDefault(x => x.slot == slot);
        if (s.slot == null) return "diesen Platz gibt es hier nicht";
        if (p.Kind != s.kind) return $"{Vehicles.Parts.PartName(p.Kind)} gehört nicht an den Platz {slot}";
        if (p.Fit != Def.Fit) return $"Passform {Vehicles.Parts.FitName(p.Fit)} passt nicht in ein Fahrzeug der Passform {Vehicles.Parts.FitName(Def.Fit)}";
        if (At(slot) != null) return $"{slot} ist schon belegt";
        if (Running) return "erst den Motor abstellen";
        return null;
    }

    public string Install(string slot, VPart p)
    {
        var e = CanInstall(slot, p);
        if (e != null) return e;
        Parts[slot] = p;
        return null;
    }

    /// <summary>Ausbau. Kann das Teil beschädigen (11i): Grundchance 15 %, mit gutem Werkzeug weniger.</summary>
    public VPart Remove(string slot, float toolQuality, Rng r, out string error)
    {
        error = null;
        var p = At(slot);
        if (p == null) { error = "dort ist nichts verbaut"; return null; }
        if (Running) { error = "erst den Motor abstellen"; return null; }
        Parts.Remove(slot);
        if (r != null && r.Chance(MathF.Max(0.03f, 0.15f - 0.02f * toolQuality))) p.Cond = MathF.Max(1f, p.Cond - r.Range(10f, 30f));
        if (p.Kind == PartKind.Tank) Fuel = 0;           // der Inhalt bleibt nicht im ausgebauten Tank
        if (p.Kind == PartKind.Batterie) Charge = 0;
        return p;
    }

    // ------------------------------------------------------------------ Start (11i Wirkung, Zündung)

    /// <summary>Fehlende oder kaputte Pflichtteile, verständlich benannt.</summary>
    public List<string> MissingRequired()
    {
        var l = new List<string>();
        foreach (var (slot, kind) in Vehicles.Parts.Slots(Class))
        {
            if (!Vehicles.Parts.IsRequired(Class, kind)) continue;
            var p = At(slot);
            if (p == null) l.Add($"{slot} fehlt");
            else if (!p.Works) l.Add($"{slot} ist kaputt");
        }
        return l;
    }

    public bool IgnitionReady => !Motorized || HasKey || Hotwired;

    /// <summary>Startversuch. Gibt null bei Erfolg zurück, sonst was passiert (für die Meldung). r = null: ohne Zufall (Prüfung).</summary>
    public string TryStart(Rng r)
    {
        if (!Motorized) return MissingRequired() is { Count: > 0 } m ? $"Es fehlt: {string.Join(", ", m)}" : null;
        if (Running) return null;
        var miss = MissingRequired();
        if (miss.Count > 0) return $"So fährt es nicht: {string.Join(", ", miss)}.";
        if (!IgnitionReady) return "Kein Schlüssel. Suchen oder kurzschließen.";
        // Strom: Batterie, Sicherungen, Relais, Kabelbaum
        bool power = Charge > 0.15f && C(PartKind.Batterie) > 0 && C(PartKind.Sicherungen) > 0 && C(PartKind.Relais) > 0 && C(PartKind.Kabelbaum) > 0;
        if (!power) return Charge <= 0.15f ? "Nichts rührt sich. Die Batterie ist leer." : "Nichts rührt sich. Irgendwo fehlt Strom (Sicherungen, Relais, Kabelbaum).";
        if (C(PartKind.Anlasser) <= 0) return "Es klickt, aber der Anlasser dreht nicht.";
        Charge = MathF.Max(0f, Charge - 0.04f);
        if (Fuel <= 0.05f || C(PartKind.Kraftstoffpumpe) <= 0) return "Der Motor dreht, springt aber nicht an: kein Kraftstoff.";
        if (C(PartKind.Zuendspule) <= 0 || C(PartKind.Zuendkerzen) <= 0) return "Der Motor dreht, zündet aber nicht.";
        // Zuverlässigkeit aus dem Zustand der Kleinteile
        float p = StartChance();
        if (r != null && !r.Chance(p)) return "Der Motor stottert und geht wieder aus. Noch einmal versuchen.";
        Running = true;
        return null;
    }

    public float StartChance()
    {
        float f = 1f;
        foreach (var k in new[] { PartKind.Zuendkerzen, PartKind.Zuendspule, PartKind.Anlasser, PartKind.Kraftstoffpumpe, PartKind.Batterie })
            f *= 0.55f + 0.45f * MathF.Min(1f, C(k) / 0.5f);
        f *= 0.6f + 0.4f * MathF.Min(1f, Charge / 0.5f);
        return Math.Clamp(f, 0.05f, 1f);
    }

    /// <summary>Kurzschließen (11i): braucht Werkzeug, kostet Zeit, macht Lärm; Fehlversuche können Sicherungen oder Kabelbaum beschädigen.</summary>
    public string Hotwire(bool hasTool, float skill, Rng r)
    {
        if (!Motorized) return "ein Fahrrad braucht keine Zündung";
        if (HasKey || Hotwired) return "schon startbereit";
        if (!hasTool) return "zum Kurzschließen brauchst du einen Werkzeugkasten";
        if (C(PartKind.Zuendschloss) <= 0) return "das Zündschloss fehlt";
        float chance = Math.Clamp(0.3f + 0.12f * skill, 0.1f, 0.9f);
        if (r.Chance(chance)) { Hotwired = true; return null; }
        if (r.Chance(0.25f))
        {
            var victim = r.Chance(0.5f) ? "Sicherungen" : "Kabelbaum";
            var p = At(victim);
            if (p != null) p.Cond = MathF.Max(0f, p.Cond - r.Range(15f, 40f));
            return $"Funken! Fehlversuch, {victim} beschädigt.";
        }
        return "Fehlversuch. Es knistert nur.";
    }

    // ------------------------------------------------------------------ Wirkung der Teile (11i/11j)

    /// <summary>Leistung 0–1: Motor, Filter, Zündkerzen, Öl, Temperatur, Kupplung.</summary>
    public float PowerFactor()
    {
        if (!Motorized) return C(PartKind.Kette) > 0 ? 0.7f + 0.3f * C(PartKind.Kette) : 0f;
        float f = 0.25f + 0.75f * C(PartKind.Motor);
        f *= 0.75f + 0.25f * C(PartKind.Luftfilter);
        f *= 0.7f + 0.3f * C(PartKind.Kraftstofffilter);
        f *= 0.8f + 0.2f * C(PartKind.Zuendkerzen);
        if (Oil < 0.2f) f *= 0.85f;
        if (EngineTemp > 110f) f *= MathF.Max(0.3f, 1f - (EngineTemp - 110f) / 40f);
        return Math.Clamp(f, 0f, 1f);
    }

    /// <summary>Anteil der Kraft, der durch eine verschlissene Kupplung verloren geht.</summary>
    public float ClutchSlip() => Motorized ? MathF.Max(0f, 0.6f - C(PartKind.Kupplung)) * 0.5f : 0f;
    /// <summary>Bremswirkung 0–1: Bremsanlage und Beläge.</summary>
    public float BrakeFactor() => (0.3f + 0.7f * C(PartKind.Bremse)) * (Motorized ? 0.45f + 0.55f * C(PartKind.Bremsbelaege) : 1f);
    /// <summary>Lautstärke: ein defekter Auspuff lockt Zombies an.</summary>
    public float NoiseRadius() => !Motorized ? 6f : !Running ? 0f : (Class == VClass.Lkw ? 70f : 45f) * (C(PartKind.Auspuff) < 0.3f ? 1.8f : 1f);
    /// <summary>Seitenzug −1…1: ungleiche Reifen und Lenkschaden ziehen zur Seite.</summary>
    public float SidePull()
    {
        var slots = Vehicles.Parts.Slots(Class).Where(s => s.kind == PartKind.Reifen).Select(s => s.slot).ToList();
        float l = 0, rr = 0;
        foreach (var s in slots)
        {
            float c = At(s)?.Cond / 100f ?? 0f;
            if (s.Contains("links")) l += 1 - c; else if (s.Contains("rechts")) rr += 1 - c;
        }
        float steer = (1 - C(PartKind.Lenkung)) * 0.3f;
        return Math.Clamp((l - rr) * 0.25f + steer, -1f, 1f);
    }

    // ------------------------------------------------------------------ Betrieb (11i Flüssigkeiten)

    /// <summary>Ein Fahrschritt: Verbrauch, Laden, Öl- und Kühlmittelverlust, Temperatur, Verschleiß. km = gefahrene Strecke, load = Gas 0–1.</summary>
    public void Tick(float dtSeconds, float km, float load)
    {
        Odometer += km;
        if (!Motorized || !Running) { EngineTemp = MathF.Max(20f, EngineTemp - dtSeconds * 0.3f); return; }
        // Treibstoff: Verbrauch je 100 km plus Leerlauf; Tankleck
        Fuel -= Def.FuelPer100Km * km / 100f * (0.6f + 0.6f * load) + dtSeconds * 0.0002f * Def.FuelPer100Km;
        if (C(PartKind.Tank) < 0.3f) Fuel -= dtSeconds * 0.01f * (1f - C(PartKind.Tank));
        if (Fuel <= 0) { Fuel = 0; Running = false; }
        // Laden über Lichtmaschine und Keilriemen
        bool charging = C(PartKind.Lichtmaschine) > 0 && C(PartKind.Keilriemen) > 0;
        Charge = Math.Clamp(Charge + (charging ? 0.002f : -0.0015f) * dtSeconds, 0f, 1f);
        // Öl: Verbrauch, schlechter Ölfilter beschleunigt Verschleiß; zu wenig Öl frisst den Motor
        Oil = MathF.Max(0f, Oil - km * 0.0004f);
        float wear = km * 0.02f * (1.5f - C(PartKind.Oelfilter) * 0.5f);
        if (Oil < 0.2f) wear += dtSeconds * (0.2f - Oil) * 2.5f;
        Damage("Motor", wear);
        // Kühlung: Leck bei kaputtem Kühler, Temperatur nach Last und Kühlmittel
        if (C(PartKind.Kuehler) < 0.3f) Coolant = MathF.Max(0f, Coolant - dtSeconds * 0.004f * (1f - C(PartKind.Kuehler)));
        float target = 88f + 45f * load * (1f - Coolant) + (Coolant < 0.25f ? 40f : 0f);
        EngineTemp += (target - EngineTemp) * MathF.Min(1f, dtSeconds * 0.05f);
        if (EngineTemp > 125f) Damage("Motor", dtSeconds * 0.3f);
        if (C(PartKind.Motor) <= 0) Running = false;
        // Verschleiß der Bremsbeläge und Kupplung über die Strecke
        Damage("Bremsbeläge", km * 0.05f);
        Damage("Kupplung", km * 0.01f);
    }

    public bool Overheating => EngineTemp > 110f;

    /// <summary>Haltbarkeit eines Teils senken (0–100).</summary>
    public void Damage(string slot, float amount)
    {
        var p = At(slot);
        if (p == null || amount <= 0) return;
        p.Cond = MathF.Max(0f, p.Cond - amount / (0.7f + 0.15f * p.Q));
    }

    // ------------------------------------------------------------------ Trefferzonen (11j)

    public enum Zone : byte { Front, Heck, Links, Rechts, Dach, Unterboden }

    /// <summary>Teile, die eine Zone trifft.</summary>
    public static string[] ZoneSlots(Zone z) => z switch
    {
        Zone.Front => new[] { "Stoßstange vorn", "Kühler", "Motorhaube", "Motor", "Frontscheibe", "Lichtmaschine", "Keilriemen" },
        Zone.Heck => new[] { "Tank", "Auspuff", "Reifen hinten links", "Reifen hinten rechts", "Reifen hinten" },
        Zone.Links => new[] { "Tür vorn links", "Tür hinten links", "Tür links", "Reifen vorn links", "Reifen hinten links", "Lenkung" },
        Zone.Rechts => new[] { "Tür vorn rechts", "Tür hinten rechts", "Tür rechts", "Reifen vorn rechts", "Reifen hinten rechts", "Lenkung" },
        Zone.Dach => new[] { "Frontscheibe", "Motorhaube" },
        _ => new[] { "Auspuff", "Tank", "Getriebe", "Ölfilter", "Kraftstoffpumpe" },
    };

    /// <summary>Aufprall: Energie aus Geschwindigkeit (km/h) verteilt auf die Teile der Zone. Unterboden: Ölwanne verliert Öl.</summary>
    public void Impact(Zone z, float kmh, Rng r)
    {
        float e = MathF.Max(0f, kmh - 8f);
        float dmg = e * e * 0.035f;
        if (dmg <= 0) return;
        var slots = ZoneSlots(z).Where(s => At(s) != null).ToList();
        for (int k = 0; k < slots.Count; k++)
        {
            float share = k == 0 ? 1f : 0.35f + (float)(r?.Next() ?? 0.5) * 0.4f;   // die äußerste Schicht trifft es voll
            Damage(slots[k], dmg * share);
        }
        if (z == Zone.Unterboden && e > 6f) Oil = MathF.Max(0f, Oil - dmg * 0.004f);
        if (z == Zone.Front && C(PartKind.Kuehler) < 0.3f) Coolant = MathF.Max(0f, Coolant - 0.05f);
    }

    // ------------------------------------------------------------------ Diagnose (11i)

    /// <summary>Fahrzeugmenü nach dem Öffnen der Haube: jedes Teil mit Zustand und Wirkung.</summary>
    public List<(string slot, string state, string effect)> Diagnose()
    {
        var l = new List<(string, string, string)>();
        foreach (var (slot, kind) in Vehicles.Parts.Slots(Class))
        {
            var p = At(slot);
            string st = p == null ? "fehlt" : $"{p.Cond:0}/100, Q{p.Q}";
            string eff = p == null || !p.Works
                ? (Vehicles.Parts.IsRequired(Class, kind) ? "Pflichtteil: ohne fährt es nicht" : Effect(kind, 0f))
                : p.Cond < 50f ? Effect(kind, p.Cond / 100f) : "in Ordnung";
            l.Add((slot, st, eff));
        }
        if (Motorized)
        {
            l.Add(("Treibstoff", $"{Fuel:0.0}/{Def.TankLiters:0} l {FuelType}", Fuel <= 0.05f ? "leer: springt nicht an" : "–"));
            l.Add(("Öl", $"{Oil * 100:0} %", Oil < 0.2f ? "zu wenig: Motor verschleißt schnell" : "–"));
            l.Add(("Kühlmittel", $"{Coolant * 100:0} %", Coolant < 0.25f ? "zu wenig: Überhitzung" : "–"));
            l.Add(("Batterieladung", $"{Charge * 100:0} %", Charge <= 0.15f ? "leer: kein Start" : "–"));
            l.Add(("Zündung", HasKey ? "Schlüssel" : Hotwired ? "kurzgeschlossen" : "kein Schlüssel", IgnitionReady ? "–" : "Schlüssel suchen oder kurzschließen"));
        }
        return l;
    }

    private static string Effect(PartKind k, float c) => k switch
    {
        PartKind.Zuendkerzen => c <= 0 ? "zündet nicht" : "Aussetzer, schlechterer Start",
        PartKind.Zuendspule => c <= 0 ? "zündet nicht" : "schlechterer Start",
        PartKind.Anlasser => c <= 0 ? "dreht nicht" : "schlechterer Start",
        PartKind.Lichtmaschine or PartKind.Keilriemen => "Batterie lädt nicht",
        PartKind.Kraftstoffpumpe => c <= 0 ? "kein Kraftstoff am Motor" : "schlechterer Start",
        PartKind.Kraftstofffilter or PartKind.Luftfilter => "weniger Leistung",
        PartKind.Oelfilter => "mehr Motorverschleiß",
        PartKind.Sicherungen or PartKind.Relais or PartKind.Kabelbaum => c <= 0 ? "kein Strom" : "Startprobleme, Licht fällt aus",
        PartKind.Bremsbelaege => "längerer Bremsweg",
        PartKind.Kupplung => "Kupplung rutscht",
        PartKind.Auspuff => "lauter, lockt Zombies an",
        PartKind.Reifen => c <= 0 ? "platt" : "zieht zur Seite, kann platzen",
        PartKind.Lenkung => "verzieht die Spur",
        PartKind.Bremse => "längerer Bremsweg",
        PartKind.Motor => "weniger Leistung",
        PartKind.Kuehler => "Leck, Überhitzung",
        PartKind.Tank => "Leck, Kraftstoffverlust",
        PartKind.Scheibe => "Sprünge, schlechte Sicht",
        _ => "beschädigt",
    };
}
