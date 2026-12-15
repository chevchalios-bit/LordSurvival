using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LordSurvival.Power;

/// <summary>
/// Strom, Fallen und Geschütztürme als Daten (Lord 15.12.: „Stromsystem wie Undead Legacy, für alles“; Master v19 Kap. 11 „Netz“,
/// 10g „Fallen und Geschütze“). Quelle: game/data/strom.json, eingebettet. Werte aus UL 2.7 (Feld "ul"), fehlende aus 7 Days (vd7),
/// Windkurve aus Lords Mod zz_UL_WindStrom. Design: docs/STROM_FALLEN_GESCHUETZE.md.
/// </summary>
public static class PowerData
{
    public sealed class Source
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("art")] public string Art { get; set; }
        [JsonPropertyName("leistung_w")] public float Watt { get; set; }
        [JsonPropertyName("tank_max")] public float TankMax { get; set; }
        [JsonPropertyName("verbrauch_je_s_voll")] public float FuelPerSecFull { get; set; }
        [JsonPropertyName("ul")] public string Ul { get; set; }
        [JsonPropertyName("station")] public string Station { get; set; }
    }
    public sealed class Battery
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("ausgang_w")] public float Watt { get; set; }
        [JsonPropertyName("kapazitaet_wmin")] public float CapacityWmin { get; set; }
        [JsonPropertyName("lade_rate")] public float ChargeRate { get; set; }
        [JsonPropertyName("entlade_rate")] public float DrainRate { get; set; }
        [JsonPropertyName("ul")] public string Ul { get; set; }
        [JsonPropertyName("station")] public string Station { get; set; }
    }
    public sealed class Consumer
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("art")] public string Art { get; set; }
        [JsonPropertyName("bedarf_w")] public float Watt { get; set; }
        [JsonPropertyName("reichweite_m")] public float Range { get; set; }
        [JsonPropertyName("kegel_grad")] public float ConeDeg { get; set; }
        [JsonPropertyName("ul")] public string Ul { get; set; }
    }
    public sealed class Trap
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("art")] public string Art { get; set; }
        [JsonPropertyName("bedarf_w")] public float Watt { get; set; }
        [JsonPropertyName("schaden")] public float Damage { get; set; }
        [JsonPropertyName("schaden_erhalten")] public float WearPerHit { get; set; }
        [JsonPropertyName("hp")] public float Hp { get; set; }
        [JsonPropertyName("radius_m")] public float Radius { get; set; }
        [JsonPropertyName("intervall_s")] public float Interval { get; set; } = 1f;
        [JsonPropertyName("schock_s")] public float ShockSec { get; set; }
        [JsonPropertyName("immun_s")] public float ImmuneSec { get; set; }
        [JsonPropertyName("aus_unter_hp")] public float OffBelowHp { get; set; }
        [JsonPropertyName("spannweite_m")] public float Span { get; set; }
        [JsonPropertyName("breite_m")] public float Width { get; set; }
        [JsonPropertyName("ausloese_m")] public float TriggerDist { get; set; }
        [JsonPropertyName("reichweite_m")] public float Range { get; set; }
        [JsonPropertyName("kegel_grad")] public float ConeDeg { get; set; }
        [JsonPropertyName("brand_s")] public float BurnSec { get; set; }
        [JsonPropertyName("block_schaden")] public float BlockDamage { get; set; }
        [JsonPropertyName("munition")] public List<string> Ammo { get; set; }
        [JsonPropertyName("slots")] public int Slots { get; set; }
        [JsonPropertyName("slot_max")] public int SlotMax { get; set; }
        [JsonPropertyName("schuss_je_einheit")] public int ShotsPerUnit { get; set; } = 1;
        [JsonPropertyName("ul")] public string Ul { get; set; }
        [JsonPropertyName("modell")] public string Model { get; set; }
    }
    public sealed class Turret
    {
        [JsonPropertyName("id")] public string Id { get; set; }
        [JsonPropertyName("name")] public string Name { get; set; }
        [JsonPropertyName("bedarf_w")] public float Watt { get; set; }
        [JsonPropertyName("reichweite_m")] public float Range { get; set; }
        [JsonPropertyName("gier_grad")] public float YawRange { get; set; }
        [JsonPropertyName("neigung_grad")] public float PitchRange { get; set; }
        [JsonPropertyName("drehung_grad_s")] public float TurnSpeed { get; set; }
        [JsonPropertyName("schaden_ziel")] public float EntityDamage { get; set; }
        [JsonPropertyName("schaden_block")] public float BlockDamage { get; set; }
        [JsonPropertyName("streuung_grad")] public float SpreadDeg { get; set; }
        [JsonPropertyName("schrot_je_schuss")] public int Pellets { get; set; } = 1;
        [JsonPropertyName("schuss_je_salve")] public int BurstRounds { get; set; }
        [JsonPropertyName("salve_abstand_s")] public float BurstRate { get; set; }
        [JsonPropertyName("abkuehlen_s")] public float Cooldown { get; set; }
        [JsonPropertyName("nachlauf_s")] public float Overshoot { get; set; }
        [JsonPropertyName("einschlafen_s")] public float FallAsleep { get; set; }
        [JsonPropertyName("aufwachen_s")] public float WakeUp { get; set; }
        [JsonPropertyName("kopf_bonus")] public float HeadBonus { get; set; } = 1f;
        [JsonPropertyName("munition")] public List<string> Ammo { get; set; }
        [JsonPropertyName("slots")] public int Slots { get; set; }
        [JsonPropertyName("slot_max")] public int SlotMax { get; set; }
        [JsonPropertyName("hp")] public float Hp { get; set; }
        [JsonPropertyName("station")] public string Station { get; set; }
        [JsonPropertyName("ul")] public string Ul { get; set; }
        [JsonPropertyName("modell")] public string Model { get; set; }
    }
    public sealed class WindDef
    {
        [JsonPropertyName("kurve")] public List<float[]> Curve { get; set; }
        [JsonPropertyName("sturm_aus")] public float StormOff { get; set; }
        [JsonPropertyName("sturm_wieder_an")] public float StormOn { get; set; }
        [JsonPropertyName("hoehe_bonus_ab_m")] public float HeightFrom { get; set; }
        [JsonPropertyName("hoehe_bonus_voll_m")] public float HeightFull { get; set; }
        [JsonPropertyName("hoehe_bonus_max")] public float HeightMax { get; set; }
    }
    public sealed class Wire { [JsonPropertyName("max_laenge_m")] public float MaxLength { get; set; } = 14f; }
    public sealed class Doors
    {
        [JsonPropertyName("bedarf_w")] public float Watt { get; set; }
        [JsonPropertyName("motor_s_je_meter")] public float MotorSecPerMeter { get; set; }
    }
    public sealed class Doc
    {
        [JsonPropertyName("version")] public int Version { get; set; }
        [JsonPropertyName("takt_hz")] public float TickHz { get; set; } = 10;
        [JsonPropertyName("leitung")] public Wire Wire { get; set; } = new();
        [JsonPropertyName("prioritaet")] public Dictionary<string, int> Priority { get; set; } = new();
        [JsonPropertyName("erzeuger")] public List<Source> Sources { get; set; } = new();
        [JsonPropertyName("batterien")] public List<Battery> Batteries { get; set; } = new();
        [JsonPropertyName("wind")] public WindDef Wind { get; set; }
        [JsonPropertyName("verbraucher")] public List<Consumer> Consumers { get; set; } = new();
        [JsonPropertyName("fallen")] public List<Trap> Traps { get; set; } = new();
        [JsonPropertyName("geschuetze")] public List<Turret> Turrets { get; set; } = new();
        [JsonPropertyName("tueren")] public Doors Doors { get; set; } = new();
        [JsonPropertyName("geschuetz_ziele_standard")] public Dictionary<string, bool> TurretTargetsDefault { get; set; } = new();
    }

    private static Doc _doc;
    public static Doc D => _doc ??= Load();

    private static Doc Load()
    {
        var asm = typeof(PowerData).Assembly;
        string name = asm.GetManifestResourceNames().First(n => n.EndsWith("strom.json", StringComparison.Ordinal));
        using var s = asm.GetManifestResourceStream(name);
        return JsonSerializer.Deserialize<Doc>(s);
    }

    public static Source SourceDef(string id) => D.Sources.First(x => x.Id == id);
    public static Battery BatteryDef(string id) => D.Batteries.First(x => x.Id == id);
    public static Consumer ConsumerDef(string id) => D.Consumers.First(x => x.Id == id);
    public static Trap TrapDef(string id) => D.Traps.First(x => x.Id == id);
    public static Turret TurretDef(string id) => D.Turrets.First(x => x.Id == id);
    /// <summary>Block-Haltbarkeit einer Falle oder eines Geschützes (für BaseBuilder-Teile).</summary>
    public static float DeviceHp(string id)
    {
        foreach (var t in D.Traps) if (t.Id == id) return t.Hp;
        foreach (var t in D.Turrets) if (t.Id == id) return t.Hp;
        return 0f;   // Erzeuger, Speicher, Verbraucher: Haltbarkeit des Baustoffs (BaseBuilder.MatHp)
    }

    /// <summary>Name eines Geräts aus strom.json (Falle, Geschütz, Erzeuger, Batterie, Verbraucher) oder null.</summary>
    public static string DeviceName(string id)
    {
        foreach (var t in D.Traps) if (t.Id == id) return t.Name;
        foreach (var t in D.Turrets) if (t.Id == id) return t.Name;
        foreach (var t in D.Sources) if (t.Id == id) return t.Name;
        foreach (var t in D.Batteries) if (t.Id == id) return t.Name;
        foreach (var t in D.Consumers) if (t.Id == id) return t.Name;
        return null;
    }

    /// <summary>Geräte und ihre Munition als Gegenstände anmelden (Aufstellen aus dem Rucksack). Gewichte vorläufig, bis die
    /// UL-Gegenstände/Rezepte kommen (eigener PR, docs/STROM_FALLEN_GESCHUETZE.md Abschnitt 11). Vorhandene Einträge bleiben.</summary>
    public static void RegisterItems(System.Collections.Generic.Dictionary<string, LordSurvival.Actors.ItemDef> defs)
    {
        void Add(string id, string name, float kg, string use) { if (!defs.ContainsKey(id)) defs[id] = new LordSurvival.Actors.ItemDef(id, name, kg, use); }
        foreach (var t in D.Turrets) { Add(t.Id, t.Name, 18f, "Geschützturm: im Rucksack aufstellen, Munition einlegen, Strom anschließen"); foreach (var m in t.Ammo) Add(m, AmmoName(m), 0.02f, "Munition"); }
        foreach (var t in D.Traps) { Add(t.Id, t.Name, 12f, "Falle: im Rucksack aufstellen" + (t.Art == "mine" ? "" : ", Strom anschließen")); if (t.Ammo != null) foreach (var m in t.Ammo) Add(m, AmmoName(m), 0.05f, "Munition/Brennstoff"); }
        foreach (var t in D.Sources) Add(t.Id, t.Name, t.Art == "generator" ? 40f : 15f, "Stromerzeuger: im Rucksack aufstellen");
        foreach (var t in D.Batteries) Add(t.Id, t.Name, 20f, "Stromspeicher: im Rucksack aufstellen");
    }
    private static string AmmoName(string id) => id switch
    {
        "benzin" => "Benzin", "munition_pfeil_eisen" => "Eisenbolzen (Pfeilfalle)", "munition_9x19" => "Patronen 9×19 mm", "munition_9x19_ap" => "Patronen 9×19 mm panzerbrechend",
        "munition_schrot" => "Schrotpatronen", "munition_schrot_flintenlaufgeschoss" => "Flintenlaufgeschosse", "munition_556" => "Patronen 5,56 mm", "munition_556_ap" => "Patronen 5,56 mm panzerbrechend",
        _ => id,
    };
    public static int PriorityOf(string art) => art != null && D.Priority.TryGetValue(art, out int p) ? p : 3;

    /// <summary>Anteil der Nennleistung eines Windrads (Lords Mod zz_UL_WindStrom): Kurve über Windstärke, Sturmabschaltung
    /// mit Rückschaltschwelle, Höhenbonus als Faktor. <paramref name="stormLatch"/> merkt den Sturmzustand je Windrad.</summary>
    public static float WindFactor(float wind, float heightM, ref bool stormLatch)
    {
        var w = D.Wind;
        if (stormLatch) { if (wind < w.StormOn) stormLatch = false; else return 0f; }
        else if (wind > w.StormOff) { stormLatch = true; return 0f; }
        var c = w.Curve;
        float f = 0f;
        if (wind >= c[c.Count - 1][0]) f = c[c.Count - 1][1];
        else
            for (int k = 0; k < c.Count - 1; k++)
                if (wind >= c[k][0] && wind < c[k + 1][0]) { float t = (wind - c[k][0]) / (c[k + 1][0] - c[k][0]); f = c[k][1] + t * (c[k + 1][1] - c[k][1]); break; }
        float hb = 1f + Math.Clamp((heightM - w.HeightFrom) / (w.HeightFull - w.HeightFrom), 0f, 1f) * w.HeightMax;
        return f * hb;
    }

    /// <summary>Solaranteil aus Tageslicht (WorldClock.Daylight 0..1) und Bewölkung 0..1 (Annahme: Wolken nehmen bis 70 %).</summary>
    public static float SolarFactor(float daylight, float cloud) => Math.Clamp(daylight, 0f, 1f) * (1f - 0.7f * Math.Clamp(cloud, 0f, 1f));
}
