using LordSurvival.Core;
using System;
using System.Collections.Generic;

namespace LordSurvival.Actors;

public enum EffectType { Bleeding, Sprain, Fracture, Exhaustion, Dysentery, WellFed, Infection }

public sealed class Effect
{
    public EffectType Type;
    public float Remaining;      // Sekunden Echtzeit, <0 = bis Behandlung
    public int Stacks = 1;
    public string Source = "";
    public float Level;          // Infektion: Fortschritt 0..100
}

/// <summary>Versorgung und Zustände der Spielfigur (Kapitel 02). Aktuelle und maximale Werte getrennt.</summary>
public sealed class Survival
{
    public float Health = 100, HealthMax = 100;
    public float Stamina = 100, StaminaMaxBase = 100;
    public float Food = 85, Water = 85;           // 0..100
    public readonly List<Effect> Effects = new();
    private float _staminaDelay;
    /// <summary>Kerntemperatur und Körpernässe (Climate, Master v19 Kap. 02). Ohne Schalter „temperatur“ bleibt alles auf Normal.</summary>
    public float BodyTemp = Climate.Normal, BodyWet;
    /// <summary>Zuschläge aus Aktivitäts-Skills (ActionSkills): Athletik, Schmerzresistenz, Kälte-/Hitzeresistenz in °C.</summary>
    public float StaminaMaxMul = 1f, SprintDrainMul = 1f, DamageResist, ColdResist, HeatResist;
    public int ColdStage => Climate.ColdStage(BodyTemp);
    public int HeatStage => Climate.HeatStage(BodyTemp);

    public float StaminaMax
    {
        get
        {
            float m = StaminaMaxBase * StaminaMaxMul;
            if (Food < 20) m -= 25;
            if (Water < 20) m -= 25;
            if (Has(EffectType.Exhaustion)) m -= 15;
            if (InfectionLevel > 50) m -= 20;
            m -= (ColdStage >= 2 ? (ColdStage - 1) * 15f : 0f) + (HeatStage >= 2 ? (HeatStage - 1) * 15f : 0f);
            return MathF.Max(25, m);
        }
    }

    public bool Dead => Health <= 0;

    /// <summary>Nährwert beim Verzehr (Hunger, Durst) – eine Quelle für Benutzen und Balance-Test (R-V3).</summary>
    public static readonly Dictionary<string, (float food, float water)> Nutrition = new()
    {
        ["konserve"] = (35, 0), ["wasser"] = (0, 40), ["eintopf"] = (60, 15), ["brunnenwasser"] = (0, 30), ["teichwasser"] = (0, 25),
    };
    /// <summary>„Satt“ nach warmer Mahlzeit (Kapitel 02: zeitlich verteilte Nahrungseffekte, R-V4): 10 min Echtzeit, Heilung ×1,5.</summary>
    public const float WellFedSeconds = 600f, WellFedRegen = 1.5f;

    // LP-5: Schleifen statt Lambdas mit eingefangenem Typ (je Aufruf eine Belegung)
    private Effect Get(EffectType t) { for (int i = 0; i < Effects.Count; i++) if (Effects[i].Type == t) return Effects[i]; return null; }
    public bool Has(EffectType t) => Get(t) != null;
    public float InfectionLevel => Get(EffectType.Infection)?.Level ?? 0f;
    /// <summary>Infektion schreitet fort: 0 → 100 in etwa 30 Minuten Echtzeit; ab 100 kostet sie Gesundheit.</summary>
    public const float InfectionRate = 100f / 1800f;

    /// <summary>Biss: Infektion beginnen oder verschlimmern (+8).</summary>
    public void Infect(string source)
    {
        var e = Get(EffectType.Infection);
        if (e == null) Effects.Add(new Effect { Type = EffectType.Infection, Remaining = -1, Source = source, Level = 1f });
        else { e.Level = MathF.Min(100f, e.Level + 8f); e.Source = source; }
    }

    /// <summary>Antibiotika: senkt die Infektion um 60; unter 0 ist sie ausgeheilt. Gibt false zurück, wenn keine besteht.</summary>
    public bool TreatInfection(float amount = 60f)
    {
        var e = Get(EffectType.Infection);
        if (e == null) return false;
        e.Level -= amount;
        if (e.Level <= 0) Effects.Remove(e);
        return true;
    }

    public void Add(EffectType t, float seconds, string source, int maxStacks = 3)
    {
        var e = Get(t);
        if (e == null) Effects.Add(new Effect { Type = t, Remaining = seconds, Source = source });
        else
        {
            e.Stacks = Math.Min(maxStacks, e.Stacks + 1);
            e.Remaining = e.Remaining < 0 || seconds < 0 ? -1 : MathF.Max(e.Remaining, seconds);
            e.Source = source;
        }
    }

    public void Remove(EffectType t) { for (int i = Effects.Count - 1; i >= 0; i--) if (Effects[i].Type == t) Effects.RemoveAt(i); }

    public bool UseStamina(float amount)
    {
        if (Stamina < amount) return false;
        Stamina -= amount; _staminaDelay = 0.9f;
        return true;
    }

    /// <summary>Schutzzeit nach dem Wiedereinstieg in Sekunden (Code-QS 0.42 P1, Betatest: im Blutmond sofort wieder tot). Kein Schaden, solange &gt; 0.</summary>
    public float Protect;
    public const float RespawnProtect = 8f;

    /// <summary>Werte beim Wiedereinstieg (Kapitel 02 Tod): 60 HP und Ausdauer, Essen/Wasser mindestens 40, Zustände leer, Schutzzeit.</summary>
    public void ApplyRespawn()
    {
        Health = MathF.Min(HealthMax, GameRules.RespawnHealth); Stamina = 60; Food = MathF.Max(Food, 40); Water = MathF.Max(Water, 40);
        Effects.Clear();
        Protect = RespawnProtect;
    }

    public void Damage(float amount) { if (Protect > 0f) return; Health = MathF.Max(0, Health - amount * GameRules.DamageTaken * (1f - DamageResist)); }

    /// <summary>Temperaturschritt (Climate). Wirkt nur mit Schalter: Stufe 1 bremst die Ausdauererholung, 2 und 3 senken das Ausdauermaximum,
    /// Kälte 3 und Hitze 3 kosten Gesundheit (Annahmen, Werte siehe QS). Kälte erhöht Hunger, Hitze Durst.</summary>
    public void TickClimate(float dt, double gameMinutes, in ClimateInput c, float strength)
    {
        if (strength <= 0f) { BodyTemp = Climate.Normal; BodyWet = 0f; return; }
        BodyWet = Climate.WetStep(BodyWet, c.Weather, c.Indoors, c.NearFire, (float)gameMinutes);
        float felt = Climate.Felt(c, BodyWet);
        if (felt < 10f) felt = MathF.Min(10f, felt + ColdResist); else if (felt > 30f) felt = MathF.Max(30f, felt - HeatResist);
        float target = Climate.Normal + (Climate.Target(felt) - Climate.Normal) * strength;
        float rate = 0.12f * (float)gameMinutes;                       // °C je Spielminute (Annahme)
        BodyTemp += Math.Clamp(target - BodyTemp, -rate, rate);
        if (ColdStage >= 3 || HeatStage >= 3) Damage(0.2f * dt);
        if (ColdStage > 0) Food = MathF.Max(0, Food - 0.02f * ColdStage * (float)gameMinutes);
        if (HeatStage > 0) Water = MathF.Max(0, Water - 0.03f * HeatStage * (float)gameMinutes);
    }

    /// <param name="sprinting">Sprinten verbraucht Ausdauer und Wasser</param>
    /// <param name="gameMinutes">vergangene Spielminuten in diesem Schritt</param>
    public void Tick(float dt, bool sprinting, double gameMinutes)
    {
        if (Protect > 0f) Protect = MathF.Max(0f, Protect - dt);
        // Hunger und Durst laufen über die Weltuhr: voll -> leer in ca. 2 bzw. 1,5 Spieltagen
        float foodRate = 100f / (2.0f * 1440f) * GameRules.HungerRate, waterRate = 100f / (1.5f * 1440f) * GameRules.ThirstRate;   // R-E1
        if (GameRules.Metabolism == 1) { foodRate = 30f / 3600f * GameRules.HungerRate; waterRate = 36f / 3600f * GameRules.ThirstRate; gameMinutes = dt; }   // je echter Sekunde
        if (Has(EffectType.Dysentery)) waterRate *= 3f;
        if (sprinting) waterRate *= 1.6f;
        Food = MathF.Max(0, Food - foodRate * (float)gameMinutes);
        Water = MathF.Max(0, Water - waterRate * (float)gameMinutes);

        if (sprinting) { Stamina -= 13f * SprintDrainMul * dt; _staminaDelay = 0.8f; }
        else if (_staminaDelay > 0) _staminaDelay -= dt;
        else Stamina += (Has(EffectType.Exhaustion) ? 9f : 17f) * (ColdStage == 1 || HeatStage == 1 ? 0.85f : ColdStage + HeatStage >= 2 ? 0.65f : 1f) * dt;
        Stamina = Math.Clamp(Stamina, 0, StaminaMax);
        if (Stamina <= 0.5f && sprinting) Add(EffectType.Exhaustion, 45f, "Überanstrengung", 1);

        if (Food <= 0) Damage(0.25f * dt);
        if (Water <= 0) Damage(0.45f * dt);

        for (int k = Effects.Count - 1; k >= 0; k--)
        {
            var e = Effects[k];
            switch (e.Type)
            {
                case EffectType.Bleeding: Damage(0.6f * e.Stacks * dt); break;
                case EffectType.Dysentery: Damage(0.05f * dt); break;
                case EffectType.Infection:
                    e.Level = MathF.Min(100f, e.Level + InfectionRate * GameRules.InfectionRate * dt);
                    if (e.Level >= 100f) Damage(0.3f * dt);
                    break;
            }
            if (e.Remaining > 0)
            {
                e.Remaining -= dt;
                if (e.Remaining <= 0) Effects.RemoveAt(k);
            }
        }

        bool fed = Food > 50 && Water > 50 && !Has(EffectType.Bleeding) && InfectionLevel < 50;
        if (fed && Health < HealthMax) Health = MathF.Min(HealthMax, Health + 0.18f * (Has(EffectType.WellFed) ? WellFedRegen : 1f) * dt);
    }

    public static string Name(EffectType t) => t switch
    {
        EffectType.Bleeding => "Blutung",
        EffectType.Sprain => "Verstauchung",
        EffectType.Fracture => "Bruch",
        EffectType.Exhaustion => "Erschöpfung",
        EffectType.Dysentery => "Ruhr",
        EffectType.WellFed => "Satt",
        EffectType.Infection => "Infektion",
        _ => t.ToString(),
    };

    public static string Treatment(EffectType t) => t switch
    {
        EffectType.Bleeding => "Verband",
        EffectType.Sprain => "Ruhe oder Schiene",
        EffectType.Fracture => "Schiene",
        EffectType.Exhaustion => "Pause, essen, trinken",
        EffectType.Dysentery => "abgekochtes Wasser, Zeit",
        EffectType.Infection => "Antibiotika (Chemiestation)",
        _ => "",
    };
}
