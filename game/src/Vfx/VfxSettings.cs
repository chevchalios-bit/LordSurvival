using System;
using System.IO;
using System.Text.Json;

namespace LordSurvival.Vfx;

/// <summary>
/// Obergrenzen und Schalter des Effektsystems (Plan VFX, Leistungsbudget; Master v17 10d Z. 587).
/// Einstellbar über user://balance/vfx.json, Tests laufen immer mit den Startwerten.
/// </summary>
public sealed class VfxSettings
{
    /// <summary>Gleichzeitig laufende Partikel-Ausstöße (Treffer, Abbau, Bruch).</summary>
    public int MaxBursts = 96;
    /// <summary>Decals in der Welt (Blut, Schmutz, später Einschüsse) als Ringpuffer.</summary>
    public int MaxDecals = 256;
    /// <summary>Blutlachen unter Toten.</summary>
    public int MaxPools = 64;
    /// <summary>Strahlen je Treffer, um Wand und Boden für Blutspritzer zu finden.</summary>
    public int RaysPerHit = 6;
    /// <summary>Strahlen insgesamt je Physikschritt (schützt die CPU bei Massenkämpfen).</summary>
    public int RaysPerStep = 32;
    /// <summary>Partikel weiter weg als diese Entfernung (m) werden nicht gezündet.</summary>
    public float BurstDistance = 70f;
    /// <summary>Decals verblassen ab dieser Entfernung (m).</summary>
    public float DecalFadeBegin = 35f;
    /// <summary>Sekunden, die ein Blutspritzer liegen bleibt, bevor er für neue frei wird (0 = nur Ringpuffer).</summary>
    public float DecalLife = 600f;
    /// <summary>0 = aus, 1 = reduziert (kein Abtrennen, wenig Blut), 2 = voll.</summary>
    public int Gore = 2;
    /// <summary>0 niedrig, 1 mittel, 2 hoch, 3 ultra: skaliert Teilchenmengen.</summary>
    public int Quality = 2;
    /// <summary>Boden-Kollision der Teilchen (eine Höhenfeld-Kollision, die der Kamera folgt).</summary>
    public bool ParticleCollision = true;
    /// <summary>Abgetrennte Körperteile und Brocken als Physikkörper (Ringpuffer, v18 10f: 48).</summary>
    public int MaxGoreParts = 48;
    /// <summary>Sekunden, die ein Teil liegen bleibt.</summary>
    public float GorePartLife = 90f;
    /// <summary>Platzhalterformen für Teile ohne eigenes Modell zeigen (QS: aus, bis die AAB-Teile über PartMesh da sind).</summary>
    public bool PlaceholderParts = false;

    /// <summary>Wasser aus beschädigten Hydranten (Marker wasser_austritt / wasser_tropfen). Schalter zum Abschalten und Testen.</summary>
    public bool WaterLeaks = true;
    /// <summary>Entfernung (m), bis zu der Hydranten-Wasser läuft.</summary>
    public float WaterDistance = 40f;
    /// <summary>Gleichzeitige kräftige Strahlen und leichte Tropfstellen (Pool).</summary>
    public int WaterMaxStrong = 4, WaterMaxLight = 8;

    public float AmountScale => Quality switch { 0 => 0.35f, 1 => 0.6f, 3 => 1f, _ => 0.85f };
    public float BloodScale => Gore switch { 0 => 0f, 1 => 0.4f, _ => 1f };

    private static readonly JsonSerializerOptions Opt = new() { IncludeFields = true, WriteIndented = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public string ToJson() => JsonSerializer.Serialize(this, Opt);

    /// <summary>Liest Werte; ungültige Einträge werden begrenzt statt abgelehnt. Gibt Fehlertext oder null zurück.</summary>
    public static VfxSettings FromJson(string json, out string error)
    {
        error = null;
        try
        {
            var s = JsonSerializer.Deserialize<VfxSettings>(json, Opt) ?? new VfxSettings();
            s.Clamp();
            return s;
        }
        catch (Exception e) { error = e.Message; return new VfxSettings(); }
    }

    public void Clamp()
    {
        MaxBursts = Math.Clamp(MaxBursts, 8, 256);
        MaxDecals = Math.Clamp(MaxDecals, 16, 1024);
        MaxPools = Math.Clamp(MaxPools, 0, 256);
        RaysPerHit = Math.Clamp(RaysPerHit, 0, 8);
        RaysPerStep = Math.Clamp(RaysPerStep, 0, 128);
        BurstDistance = Math.Clamp(BurstDistance, 10f, 300f);
        DecalFadeBegin = Math.Clamp(DecalFadeBegin, 5f, 200f);
        DecalLife = Math.Clamp(DecalLife, 0f, 7200f);
        Gore = Math.Clamp(Gore, 0, 2);
        Quality = Math.Clamp(Quality, 0, 3);
        MaxGoreParts = Math.Clamp(MaxGoreParts, 0, 128);
        GorePartLife = Math.Clamp(GorePartLife, 5f, 600f);
        WaterDistance = Math.Clamp(WaterDistance, 10f, 120f);
        WaterMaxStrong = Math.Clamp(WaterMaxStrong, 0, 12);
        WaterMaxLight = Math.Clamp(WaterMaxLight, 0, 24);
    }

    /// <summary>user://balance/vfx.json lesen oder mit Startwerten anlegen.</summary>
    public static VfxSettings LoadOrCreate(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            string f = Path.Combine(dir, "vfx.json");
            if (!File.Exists(f)) { var d = new VfxSettings(); File.WriteAllText(f, d.ToJson()); return d; }
            var s = FromJson(File.ReadAllText(f), out var err);
            if (err != null) Godot.GD.PushWarning($"vfx.json nicht übernommen ({err}), Startwerte gelten.");
            return s;
        }
        catch (Exception e) { Godot.GD.PushWarning("vfx.json: " + e.Message); return new VfxSettings(); }
    }
}
