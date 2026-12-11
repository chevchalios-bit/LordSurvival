using System.Linq;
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
    /// <summary>Ego-Haltclips der Animations-Regie (Schusswaffen, 1:1): glb, json mit Waffenversatz je Bild, Clipnamen.</summary>
    public string HalteDatei, HalteJson, HalteClip, SchussClip;
    /// <summary>Viewmodel-Versatz der Arme samt Waffe während des Clips (Kameraraum, m).</summary>
    public Vector3 VmVersatz;
    /// <summary>Nicken der ganzen Schwungbahn um das Auge (Grad, + = höher): Ausholen weiter aus dem Bild, Durchziehen im Bild.</summary>
    public float VmNicken;
    /// <summary>Optional: Lage der Schwungbahn über die Phase, Stützpunkte (Phase, Nicken°, Gieren°), dazwischen weich gemischt. Ersetzt vm_nicken.</summary>
    public Vector3[] VmKurve;
    /// <summary>Drehung der Schlaghand um die Unterarmachse im Schwungclip (Grad), damit die Finger in der Ich-Sicht den Griff sichtbar umschließen.</summary>
    public float ClipUnterarm;
    /// <summary>Optional: Kippen der Schlaghand am Handgelenk um eine Achse im Kameraraum [x, y, z, Grad], nach clip_unterarm.
    /// Zusammen mit clip_unterarm liegt so der Handrücken zum Auge und der Stiel bleibt in Schlagrichtung.</summary>
    public float[] ClipKipp;
    /// <summary>Waffe im Schwungclip um die Stielachse (Y des Markers Hand_R) gedreht (Grad), z. B. Axtschneide in Schlagrichtung.</summary>
    public float ClipStielDreh;
    /// <summary>Bild-QS 8.12. 17:00: Ruhe aus dem ersten Bild des Schwungclips (Handrücken zur Kamera) statt aus der IK-Haltelage.</summary>
    public bool RuheClip;
    /// <summary>9.12.: eigener Ruheclip (Schleife, z. B. ego_7d_keule_ruhe) statt erstem Bild des Schwungclips.</summary>
    public string RuheClipName;
    /// <summary>9.12.: Ego-Clips für Ziehen/Wegstecken (Regie 7DtD), null = alte gerechnete Ein-/Ausblendung.</summary>
    public string ZiehenClip, WegsteckenClip;
    /// <summary>9.12.: Fingerpose aus dem Clip (Regie: geschlossene Faust im glb) statt aus griffe.json.</summary>
    public bool FingerClip;
    /// <summary>Halbmaße eines ovalen Griffs im Markerraum (X, Z) in m, z. B. Machete [0.017, 0.012]; null = rund 17 mm.</summary>
    public Vector2? GriffQuer;
    /// <summary>Optional: Stielmitte im Raum des Handknochens (Regie, ohne Durchdringung von Hand und Stiel), ersetzt die Mitte der Griffpose.</summary>
    public Vector3? GriffMitte;
    /// <summary>Beidhändige Clips: Griffstelle der rechten Hand längs des Stiels ab Marker Hand_R (m, Richtung Kopf).</summary>
    public float ClipGriffR;
    /// <summary>Lord 10.12. 15:01: 7DtD-Ego 1:1 (ROT, nur privat). Arme, Finger und Waffenanker kommen unverändert aus dem 7DtD-Clip, keine IK, keine Drehung, keine Bahnrechnung.</summary>
    public Ego7Def Ego7;
    // ---- Schusswaffen (klasse "pistole"/"gewehr") ----
    public bool Fern => Klasse is "pistole" or "gewehr";
    public int Magazin; public string Munition; public float Kadenz, AbfallAb, Streuung = 1.5f, SerienFaktor = 2f, Nachladen = 2f;
    public Vector2 Kick = new(0.7f, 0.9f);
    /// <summary>Mod-Slots wie in 7 Days (Master v19 S19.1/S19.4): Typ je Platz. Ein Anbauteil wirkt erst, wenn es in einem passenden Slot steckt. Wirksam ist bisher "visier".</summary>
    public string[] ModSlots = Array.Empty<string>();
    /// <summary>Griffrahmen im Waffenraum (Y Griffachse, Z Handfläche → Griff), wenn die Modellmarker anders liegen.</summary>
    public (Vector3, Vector3)? RahmenR, RahmenL;   // Rückstoß senkrecht in Grad (min, max)
    /// <summary>Haltelage im Kamera-Raum (Griffpunkt rechte Hand).</summary>
    public Vector3 HaltPos = new(0.2f, -0.25f, -0.36f), HaltRot;
}

/// <summary>7DtD-Ego-Clips einer Waffe (Namen im glb), Versatz der Waffe längs des Stiels am Anker Waffe7R (m).</summary>
public sealed class Ego7Def
{
    public string Ruhe, Schlag, Schwer, Ziehen, Weg;
    public float Versatz;
    /// <summary>Stiel genau auf der Y-Achse des 7DtD-Waffenknochens RightWeapon7 (Platzhalter in 7DtD-Item-Lage, 180° um Y).</summary>
    public bool Achse;
    /// <summary>Rechte Finger im Schlag auf der Ruhepose des 7DtD-Ruheclips halten (Arm und Bahn 1:1), z. B. Machete.</summary>
    public bool FingerFest;
    /// <summary>Griffsitz im Schlag-Fenster nachstellen (Machete, Lord 10.12. 17:35).</summary>
    public bool GriffSitz;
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
            d.Magazin = (int)Num(e, "magazin", 0); d.Munition = Str(e, "munition", null); d.Kadenz = Num(e, "kadenz", 0); d.AbfallAb = Num(e, "abfall_ab", d.Reichweite);
            d.Streuung = Num(e, "streuung", d.Streuung); d.SerienFaktor = Num(e, "serie_faktor", d.SerienFaktor); d.Nachladen = Num(e, "nachladen", d.Nachladen);
            if (e.TryGetProperty("griff_rahmen", out var gr2))
            {
                if (gr2.TryGetProperty("r", out var rr)) d.RahmenR = (Vec(rr, "stiel", Vector3.Up), Vec(rr, "flaeche", Vector3.Left));
                if (gr2.TryGetProperty("l", out var ll)) d.RahmenL = (Vec(ll, "stiel", Vector3.Up), Vec(ll, "flaeche", Vector3.Right));
            }
            if (e.TryGetProperty("halte_clip", out var hc) && hc.ValueKind == JsonValueKind.Object)
            {
                d.HalteDatei = hc.GetProperty("datei").GetString(); d.HalteJson = hc.GetProperty("json").GetString();
                d.HalteClip = hc.GetProperty("halten").GetString(); d.SchussClip = hc.TryGetProperty("schuss", out var hs) ? hs.GetString() : null;
            }
            d.ModSlots = e.TryGetProperty("mod_slots", out var ms) ? ms.EnumerateArray().Select(x => x.GetString()).ToArray() : d.Fern ? new[] { "visier", "mundung", "unterlauf" } : Array.Empty<string>();
            if (e.TryGetProperty("kick", out var kk) && kk.GetArrayLength() == 2) d.Kick = new Vector2(kk[0].GetSingle(), kk[1].GetSingle());
            if (e.TryGetProperty("schwung_clip", out var sc) && sc.ValueKind == JsonValueKind.String)
            {
                d.SchwungClip = sc.GetString(); d.VmVersatz = Vec(e, "vm_versatz", Vector3.Zero); d.VmNicken = Num(e, "vm_nicken", 0f); d.ClipUnterarm = Num(e, "clip_unterarm", 0f); d.ClipStielDreh = Num(e, "clip_stiel_dreh", 0f); d.RuheClip = e.TryGetProperty("ruhe_clip", out var rcj) && (rcj.ValueKind == JsonValueKind.True || rcj.ValueKind == JsonValueKind.String); d.RuheClipName = rcj.ValueKind == JsonValueKind.String ? rcj.GetString() : null; d.FingerClip = e.TryGetProperty("finger_clip", out var fcj) && fcj.ValueKind == JsonValueKind.True; d.ZiehenClip = e.TryGetProperty("ziehen_clip", out var zcj) ? zcj.GetString() : null; d.WegsteckenClip = e.TryGetProperty("wegstecken_clip", out var wcj) ? wcj.GetString() : null; if (e.TryGetProperty("griff_quer", out var gqj) && gqj.ValueKind == JsonValueKind.Array) d.GriffQuer = new Vector2(gqj[0].GetSingle(), gqj[1].GetSingle()); if (e.TryGetProperty("griff_mitte", out var gmj) && gmj.ValueKind == JsonValueKind.Array) d.GriffMitte = new Vector3(gmj[0].GetSingle(), gmj[1].GetSingle(), gmj[2].GetSingle());
                if (e.TryGetProperty("clip_kipp", out var ck) && ck.ValueKind == JsonValueKind.Array && ck.GetArrayLength() == 4)
                    d.ClipKipp = ck.EnumerateArray().Select(x => x.GetSingle()).ToArray();
                if (e.TryGetProperty("vm_kurve", out var vk) && vk.ValueKind == JsonValueKind.Array)
                    d.VmKurve = vk.EnumerateArray().Select(k => new Vector3(k[0].GetSingle(), k[1].GetSingle(), k[2].GetSingle())).ToArray(); d.ClipGriffR = Num(e, "clip_griff_r", 0f);
                // Dauer und Trefferzeit kommen 1:1 aus dem Clip
                if (ClipTiming(d.SchwungClip) is (float du, float tr)) { d.Dauer = du; d.Treffer = tr / du; }
            }
            if (e.TryGetProperty("ego7", out var e7) && e7.ValueKind == JsonValueKind.Object)
            {
                d.Ego7 = new Ego7Def { Ruhe = Str(e7, "ruhe", null), Schlag = Str(e7, "schlag", null), Schwer = Str(e7, "schwer", null), Ziehen = Str(e7, "ziehen", null), Weg = Str(e7, "weg", null), Versatz = Num(e7, "versatz", 0f), Achse = e7.TryGetProperty("achse", out var a7) && a7.ValueKind == JsonValueKind.True, FingerFest = e7.TryGetProperty("finger_fest", out var ff7) && ff7.ValueKind == JsonValueKind.True, GriffSitz = e7.TryGetProperty("griff_sitz", out var gs7) && gs7.ValueKind == JsonValueKind.True };
                d.Dauer = Num(e7, "dauer", d.Dauer); d.Treffer = Num(e7, "treffer", d.Treffer);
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
    /// <summary>Alle Ego-Nahkampf-Clipdateien der Regie (gleiches bahn-Format); 9.12.: 7DtD-Clips (ROT, nur privat) dazu.</summary>
    public static readonly string[] SwingClipJsons = { SwingClipJson, "res://assets/animation/ego/ego_nahkampf_7d_einhand.json", "res://assets/animation/ego/ego_nahkampf_7d_beid.json" };
    /// <summary>JSON-Text der Datei, die den Clip enthält (oder null).</summary>
    internal static string ClipJsonFor(string clip)
    {
        foreach (var f in SwingClipJsons)
        {
            if (!FileAccess.FileExists(f)) continue;
            var txt = FileAccess.GetFileAsString(f);
            using var doc = JsonDocument.Parse(txt);
            if (doc.RootElement.GetProperty("clips").TryGetProperty(clip, out _)) return txt;
        }
        return null;
    }
    private static (float, float)? ClipTiming(string clip)
    {
        var txt = ClipJsonFor(clip); if (txt == null) return null;
        using var doc = JsonDocument.Parse(txt);
        var c = doc.RootElement.GetProperty("clips").GetProperty(clip);
        if (!c.TryGetProperty("treffer_s", out var ts) || ts.ValueKind != JsonValueKind.Number) return null;
        return (c.GetProperty("dauer_s").GetSingle(), ts.GetSingle());
    }

    private static string Str(JsonElement e, string k, string def) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : def;
    private static float Num(JsonElement e, string k, float def) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : def;
    private static Vector3 Vec(JsonElement e, string k, Vector3 def)
    {
        if (!e.TryGetProperty(k, out var v) || v.ValueKind != JsonValueKind.Array || v.GetArrayLength() < 3) return def;
        return new Vector3(v[0].GetSingle(), v[1].GetSingle(), v[2].GetSingle());
    }
}
