using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace LordSurvival.Weapons;

/// <summary>Eine Waffe aus data/waffen.json (Waffen-Plan W1). Werte sind Startwerte für die Balance.</summary>
public sealed class WeaponDef
{
    public string Id = "", Name = "", Klasse = "faust", Wunde = "Blunt", Modell = "", Schwung = "quer";
    public int Haende;
    public string Griff;
    public Vector3? GriffStiel, GriffFlaeche;
    public float Drehung, DrehungL;   // zusätzliche Unterarmdrehung in Grad (positiv = Handfläche nach unten)   // Soll-Lage der rechten Hand im Kamera-Raum: Stielachse und Handflächennormale (Handfläche → Stiel)   // Griffpose aus data/griffe.json (null = gerechnete Fingerbeugung)
    public float Schaden = 14, Ausdauer = 6, Dauer = 0.5f, Reichweite = 2f, Wucht = 0.3f;
    /// <summary>Trefferzeitpunkt als Anteil der Schwungdauer.</summary>
    public float Treffer = 0.42f;
    /// <summary>Zeit vom Schlagbeginn bis zur Trefferprüfung (s).</summary>
    public float HitDelay => Dauer * Treffer;
    /// <summary>Ego-Schwungclip der Animations-Regie (1:1 abgespielt), null = Schwungtabelle.</summary>
    public string SchwungClip;
    /// <summary>Viewmodel-Versatz der Arme samt Waffe während des Clips (Kameraraum, m).</summary>
    public Vector3 VmVersatz;
    /// <summary>Beidhändige Clips: Griffstelle der rechten Hand längs des Stiels ab Marker Hand_R (m, Richtung Kopf).</summary>
    public float ClipGriffR;
    /// <summary>Haltelage im Kamera-Raum (Griffpunkt rechte Hand).</summary>
    public Vector3 HaltPos = new(0.2f, -0.25f, -0.36f), HaltRot;
}

/// <summary>Lädt und hält alle Waffenwerte. Der Code liest nur Werte, keine Waffe ist fest verdrahtet (Kap. 10).</summary>
public static class WeaponDefs
{
    public const string Path = "res://data/waffen.json";
    private static Dictionary<string, WeaponDef> _all;

    public static IReadOnlyDictionary<string, WeaponDef> All { get { if (_all == null) Load(); return _all; } }

    public static WeaponDef Get(string id) => id != null && All.TryGetValue(id, out var d) ? d : All["faust"];
    public static bool Has(string id) => id != null && All.ContainsKey(id);

    public static void Load(string json = null)
    {
        json ??= FileAccess.GetFileAsString(Path);
        var res = new Dictionary<string, WeaponDef>();
        using var doc = JsonDocument.Parse(json);
        foreach (var p in doc.RootElement.GetProperty("waffen").EnumerateObject())
        {
            var e = p.Value; var d = new WeaponDef { Id = p.Name };
            d.Name = Str(e, "name", p.Name); d.Klasse = Str(e, "klasse", d.Klasse); d.Wunde = Str(e, "wunde", d.Wunde);
            d.Modell = Str(e, "modell", ""); d.Schwung = Str(e, "schwung", d.Schwung);
            d.Haende = (int)Num(e, "haende", 1); d.Griff = e.TryGetProperty("griff", out var gr) ? gr.GetString() : null; d.Drehung = Num(e, "unterarm_drehung", 0); d.DrehungL = Num(e, "unterarm_drehung_l", 0);
            if (e.TryGetProperty("griff_lage", out var gl)) { d.GriffStiel = Vec(gl, "stiel", Vector3.Up); d.GriffFlaeche = Vec(gl, "flaeche", Vector3.Left); } d.Schaden = Num(e, "schaden", d.Schaden); d.Ausdauer = Num(e, "ausdauer", d.Ausdauer);
            d.Dauer = Num(e, "dauer", d.Dauer); d.Reichweite = Num(e, "reichweite", d.Reichweite); d.Wucht = Num(e, "wucht", d.Wucht);
            d.Treffer = Num(e, "treffer", d.Treffer);
            if (e.TryGetProperty("schwung_clip", out var sc) && sc.ValueKind == JsonValueKind.String)
            {
                d.SchwungClip = sc.GetString(); d.VmVersatz = Vec(e, "vm_versatz", Vector3.Zero); d.ClipGriffR = Num(e, "clip_griff_r", 0f);
                // Dauer und Trefferzeit kommen 1:1 aus dem Clip
                if (ClipTiming(d.SchwungClip) is (float du, float tr)) { d.Dauer = du; d.Treffer = tr / du; }
            }
            if (e.TryGetProperty("halt", out var h))
            {
                d.HaltPos = Vec(h, "pos", d.HaltPos);
                d.HaltRot = Vec(h, "rot", Vector3.Zero);
            }
            res[p.Name] = d;
        }
        if (!res.ContainsKey("faust")) res["faust"] = new WeaponDef { Id = "faust", Name = "Fäuste" };
        _all = res;
    }

    public const string SwingClipJson = "res://assets/animation/ego/ego_nahkampf_schwung.json";
    private static (float, float)? ClipTiming(string clip)
    {
        if (!FileAccess.FileExists(SwingClipJson)) return null;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(SwingClipJson));
        if (!doc.RootElement.GetProperty("clips").TryGetProperty(clip, out var c)) return null;
        return (c.GetProperty("dauer_s").GetSingle(), c.GetProperty("treffer_s").GetSingle());
    }

    private static string Str(JsonElement e, string k, string def) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : def;
    private static float Num(JsonElement e, string k, float def) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : def;
    private static Vector3 Vec(JsonElement e, string k, Vector3 def)
    {
        if (!e.TryGetProperty(k, out var v) || v.ValueKind != JsonValueKind.Array || v.GetArrayLength() < 3) return def;
        return new Vector3(v[0].GetSingle(), v[1].GetSingle(), v[2].GetSingle());
    }
}
