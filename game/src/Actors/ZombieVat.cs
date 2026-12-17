using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace LordSurvival.Actors;

/// <summary>
/// Zombiemodelle mit Vertex-Animations-Textur (Test-Zombies aus MakeHuman/MPFB, CC0; Lizenzliste docs/LIZENZEN.md).
/// Je Variante zwei Detailstufen (nah ≈14.200, fern ≈3.800 Dreiecke), 9 Clips. Gebündelt: ein MultiMesh je Variante und Stufe (Kapitel 10e).
/// Daten in res://assets/zombies (erzeugt mit tools/zombies/import_zombies.gd).
/// </summary>
public sealed class ZombieVatSet
{
    public const string Dir = "res://assets/zombies";
    public sealed class Clip { public string Name; public int Row, Frames; public bool Loop; public float Speed; }
    public sealed class Lod { public Mesh Mesh; public ShaderMaterial Mat; public int Vertices, Width, Bands = 1, Rows, Tris; public Clip[] Clips; }
    public sealed class Variant { public string Name; public Lod[] Lods = new Lod[3]; /* 0 voll, 1 fern, 2 Zwischenstufe LOD0b (fehlt sie: = Lods[0]) */ public Dictionary<string, int> ClipIndex = new(); public float WalkSpeed, ShuffleSpeed, RunSpeed; public float FallTime; public float Height = 1.75f, Norm = 1f; public readonly List<(int pose, float fall)> Poses = new(); }
    public readonly List<Variant> Variants = new();
    /// <summary>Plätze im Shader-Feld clips[] (zombie_vat.gdshader).</summary>
    public const int MaxClips = 32;
    public float Fps;
    public const float MinHeight = 1.40f;   // gebeugte Ruhehaltung (aufrecht etwa 1,58 m)

    public static bool Available => ResourceLoader.Exists(Dir + "/zombies.json") || FileAccess.FileExists(Dir + "/zombies.json");

    /// <summary>Lädt alle Varianten. withGpu=false: nur Daten (Tests ohne Fenster).</summary>
    public static ZombieVatSet Load(bool withGpu = true)
    {
        if (!FileAccess.FileExists(Dir + "/zombies.json")) return null;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(Dir + "/zombies.json"));
        var set = new ZombieVatSet { Fps = doc.RootElement.GetProperty("fps").GetSingle() };
        var shader = withGpu ? GD.Load<Shader>("res://shaders/zombie_vat.gdshader") : null;
        // Platzhalter-Aussehen je Art (ZombieAussehen): gleiche Felder für alle Materialien
        var felder = withGpu ? ZombieAussehen.ShaderFelder() : default;
        static Vector4[] V4(float[] f) { var r = new Vector4[f.Length / 4]; for (int k = 0; k < r.Length; k++) r[k] = new Vector4(f[k * 4], f[k * 4 + 1], f[k * 4 + 2], f[k * 4 + 3]); return r; }
        var fOben = withGpu ? V4(felder.oben) : null; var fUnten = withGpu ? V4(felder.unten) : null; var fKopf = withGpu ? V4(felder.kopf) : null;
        var fHaut = withGpu ? V4(felder.haut) : null; var fFlag = withGpu ? V4(felder.flag) : null;
        foreach (var ve in doc.RootElement.GetProperty("variants").EnumerateArray())
        {
            var v = new Variant { Name = ve.GetProperty("name").GetString() };
            // Erwachsenengröße sicherstellen: zu kleine Modelle (gebeugt unter 1,40 m) hochskalieren
            if (ve.TryGetProperty("height", out var he)) { v.Height = he.GetSingle(); v.Norm = MathF.Max(1f, MinHeight / MathF.Max(0.5f, v.Height)); }
            Texture2D alb = null, nor = null, rou = null, teile = null;
            if (withGpu)
            {
                alb = ImageTexture.CreateFromImage(GD.Load<Image>($"{Dir}/{v.Name}_albedo.res"));
                nor = ImageTexture.CreateFromImage(GD.Load<Image>($"{Dir}/{v.Name}_normal.res"));
                rou = ImageTexture.CreateFromImage(GD.Load<Image>($"{Dir}/{v.Name}_rough.res"));
                if (ResourceLoader.Exists($"{Dir}/{v.Name}_teile.png")) teile = GD.Load<Texture2D>($"{Dir}/{v.Name}_teile.png");
            }
            for (int l = 0; l < 3; l++)
            {
                // Zwischenstufe LOD0b (Lord 8.12., Asset-Thread): optional, Schlüssel "lod0b", Dateien <name>_lod0b_*.res
                string lk = l == 2 ? "lod0b" : "lod" + l;
                if (!ve.TryGetProperty(lk, out var le)) { if (l == 2) { v.Lods[2] = v.Lods[0]; continue; } le = ve.GetProperty(lk); }
                var lod = new Lod
                {
                    Vertices = le.GetProperty("vertices").GetInt32(), Width = le.TryGetProperty("width", out var we) ? we.GetInt32() : le.GetProperty("vertices").GetInt32(), Bands = le.TryGetProperty("bands", out var be) ? be.GetInt32() : 1, Rows = le.GetProperty("rows").GetInt32(), Tris = le.GetProperty("tris").GetInt32(),
                    Mesh = GD.Load<Mesh>($"{Dir}/{v.Name}_{lk}.res"),
                };
                var clips = new List<Clip>();
                foreach (var ce in le.GetProperty("clips").EnumerateArray())
                    clips.Add(new Clip { Name = ce.GetProperty("name").GetString(), Row = ce.GetProperty("row").GetInt32(), Frames = ce.GetProperty("frames").GetInt32(), Loop = ce.GetProperty("loop").GetBoolean(), Speed = ce.GetProperty("speed").GetSingle() });
                lod.Clips = clips.ToArray();
                if (withGpu)
                {
                    var m = new ShaderMaterial { Shader = shader };
                    m.SetShaderParameter("vat_pos", ImageTexture.CreateFromImage(GD.Load<Image>($"{Dir}/{v.Name}_{lk}_vpos.res")));
                    m.SetShaderParameter("vat_nrm", ImageTexture.CreateFromImage(GD.Load<Image>($"{Dir}/{v.Name}_{lk}_vnrm.res")));
                    m.SetShaderParameter("vat_vertices", lod.Width);
                    m.SetShaderParameter("vat_bands", lod.Bands);
                    m.SetShaderParameter("vat_fps", set.Fps);
                    var arr = new Godot.Collections.Array();
                    if (lod.Clips.Length > MaxClips) GD.PushWarning($"VAT {v.Name}: {lod.Clips.Length} Clips, Shader fasst {MaxClips}");
                    for (int k = 0; k < MaxClips; k++) arr.Add(k < lod.Clips.Length ? new Vector4(lod.Clips[k].Row, lod.Clips[k].Frames, lod.Clips[k].Loop ? 1 : 0, 0) : Vector4.Zero);
                    m.SetShaderParameter("clips", arr);
                    m.SetShaderParameter("albedo_tex", alb);
                    m.SetShaderParameter("normal_tex", nor);
                    m.SetShaderParameter("rough_tex", rou);
                    if (teile != null)
                    {
                        m.SetShaderParameter("teile_tex", teile);
                        m.SetShaderParameter("aussehen_an", true);
                        m.SetShaderParameter("art_oben", fOben); m.SetShaderParameter("art_unten", fUnten); m.SetShaderParameter("art_kopf", fKopf);
                        m.SetShaderParameter("art_haut", fHaut); m.SetShaderParameter("art_flag", fFlag);
                    }
                    lod.Mat = m;
                }
                v.Lods[l] = lod;
            }
            for (int k = 0; k < v.Lods[1].Clips.Length; k++) v.ClipIndex[v.Lods[1].Clips[k].Name] = k;
            if (withGpu) KoerperMasse(v);
            float Sp(string n, float dflt) => v.ClipIndex.TryGetValue(n, out int k) && v.Lods[1].Clips[k].Speed > 0.2f ? v.Lods[1].Clips[k].Speed : dflt;
            v.WalkSpeed = Sp("gehen", 1.2f); v.ShuffleSpeed = Sp("schlurfen", 0.9f); v.RunSpeed = Sp("rennen", 3.5f);
            v.FallTime = v.ClipIndex.TryGetValue("umfallen", out int fi) ? v.Lods[1].Clips[fi].Frames / set.Fps : 1.3f;
            // Liegeposen 1–4 (Rücken, Bauch, Seite, gekrümmt): je Leiche zufällig, sonst die alte Endpose
            for (int p = 1; p <= 4; p++)
                if (v.ClipIndex.TryGetValue($"umfallen_{p}", out int uf) && v.ClipIndex.ContainsKey($"liegen_{p}"))
                    v.Poses.Add((p, v.Lods[1].Clips[uf].Frames / set.Fps));
            set.Variants.Add(v);
        }
        return set.Variants.Count > 0 ? set : null;
    }

    /// <summary>Maße der Ruhehaltung fürs Platzhalter-Aussehen (Höhe, Gesichtsvorderkante, Brustvorderkante), an alle Materialien des Körpers.</summary>
    private static void KoerperMasse(Variant v)
    {
        var a = v.Lods[0].Mesh.SurfaceGetArrays(0);
        var p = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        float h = 0.1f; foreach (var q in p) h = MathF.Max(h, q.Y);
        float gz = -1f, bz = -1f;
        foreach (var q in p)
        {
            if (q.Y > 0.86f * h) gz = MathF.Max(gz, q.Z);
            if (q.Y > 0.64f * h && q.Y < 0.78f * h && MathF.Abs(q.X) < 0.1f) bz = MathF.Max(bz, q.Z);
        }
        foreach (var l in v.Lods)
        {
            l.Mat.SetShaderParameter("koerper_h", h);
            l.Mat.SetShaderParameter("gesicht_z", gz);
            l.Mat.SetShaderParameter("brust_z", bz);
        }
    }

    public int ClipOf(Variant v, string name) => v.ClipIndex.TryGetValue(name, out int k) ? k : 0;
}

/// <summary>Wahl von Clip und Clip-Zeit je Figur aus dem Simulationszustand (Gehen, Schlurfen, Rennen, Angriff, Schlaf, Umfallen/Liegen).</summary>
public static class ZombieAnim
{
    public const float AttackLen = 1.0f;

    /// <summary>Clipname für einen lebenden Zombie. speed in m/s (Simulation), shuffler: Figur hinkt.</summary>
    public static string Pick(bool chase, bool sleep, float speed, float attackCd, bool shuffler)
    {
        if (sleep) return "liegen";
        if (attackCd > 1.25f - AttackLen && attackCd > 0.05f) return "angriff";
        if (speed < 0.12f) return "idle";
        if (chase && speed > 1.9f) return "rennen";
        return shuffler ? "schlurfen" : "gehen";
    }

    // feste Clipnamen: keine Zeichenketten je Bild (Leistungsprüfer: 0 Belegung im Takt)
    private static readonly string[] PoseFall = { "umfallen", "umfallen_1", "umfallen_2", "umfallen_3", "umfallen_4" };
    private static readonly string[] PoseLie = { "liegen", "liegen_1", "liegen_2", "liegen_3", "liegen_4" };
    public static string PF(int p) => p >= 1 && p <= 4 ? PoseFall[p] : "umfallen_" + p;
    public static string PL(int p) => p >= 1 && p <= 4 ? PoseLie[p] : "liegen_" + p;

    /// <summary>
    /// Clip und Clip-Zeit der Trefferreaktion (Master v18 10f). name kommt als Clip aus Pick und wird bei einer Reaktion ersetzt;
    /// rt = Clip-Zeit (s) oder −1, wenn der normale Ablauf die Zeit führt. Rückgabe: Blickrichtung für die Darstellung.
    /// Eigene Clips umfallen_lebend/liegen_lebend/aufstehen (+_vorn) nur, wenn der VAT-Satz sie hat; sonst die Liegeposen 1–4
    /// wie bei Leichen auf main (umfallen_k vor- und rückwärts), sonst umfallen/liegen. Ein Name, den der Satz nicht kennt,
    /// wird nie gewählt (kein Rückfall auf Platz 0 = Ruhepose).
    /// </summary>
    public static float React(ZombieVatSet set, ZombieVatSet.Variant vd, ZombieSim sim, int i, ref string name, out float rt)
    {
        var rk = sim.React[i];
        float heading = sim.Heading[i];
        rt = -1f;
        string fallN = "umfallen", lieN = "liegen"; float fallT = vd.FallTime;
        if (rk is ReactKind.Down or ReactKind.GetUp && vd.Poses.Count > 0)
        {
            var (pose, pt) = vd.Poses[(int)(((uint)i * 2654435761u >> 7) % (uint)vd.Poses.Count)];
            fallN = PF(pose); lieN = PL(pose); fallT = pt;
        }
        bool hasFall = vd.ClipIndex.ContainsKey(fallN) && vd.ClipIndex.ContainsKey(lieN);
        if (rk == ReactKind.Down)
        {
            bool fwd = sim.FallFwd[i] != 0 && vd.ClipIndex.ContainsKey("umfallen_lebend_vorn");
            string ownFall = fwd ? "umfallen_lebend_vorn" : "umfallen_lebend", ownLie = fwd ? "liegen_lebend_vorn" : "liegen_lebend";
            bool own = vd.ClipIndex.TryGetValue(ownFall, out int fk);
            if (!own && !hasFall) return heading;                  // Satz ohne Fall-Clips: normaler Ablauf
            heading = sim.FallHeading[i];
            float ft = own ? vd.Lods[1].Clips[fk].Frames / set.Fps : fallT;
            string lie = own && vd.ClipIndex.ContainsKey(ownLie) ? ownLie : lieN;
            if (sim.ReactT[i] < ft) { name = own ? ownFall : fallN; rt = sim.ReactT[i]; }
            else { name = (sim.Maimed[i] & ZombieSim.MaimCrawl) != 0 && vd.ClipIndex.ContainsKey("kriechen") ? "kriechen" : vd.ClipIndex.ContainsKey(lie) ? lie : lieN; rt = (sim.ReactT[i] - ft) * 0.5f; }
        }
        else if (rk == ReactKind.GetUp)
        {
            float u = Math.Clamp(sim.ReactT[i] / ZombieSim.GetUpTime, 0f, 1f);
            string asx = sim.FallFwd[i] != 0 && vd.ClipIndex.ContainsKey("aufstehen_vorn") ? "aufstehen_vorn" : "aufstehen";
            if (vd.ClipIndex.TryGetValue(asx, out int ak)) { heading = sim.FallHeading[i]; name = asx; rt = u * (vd.Lods[1].Clips[ak].Frames / set.Fps - 0.01f); }
            else if (hasFall) { heading = sim.FallHeading[i]; name = fallN; rt = fallT * (1f - u); }
        }
        else if (rk is ReactKind.Flinch or ReactKind.Stagger && vd.ClipIndex.TryGetValue("treffer", out int tk) && sim.ReactT[i] < vd.Lods[1].Clips[tk].Frames / set.Fps) { name = "treffer"; rt = sim.ReactT[i]; }   // Zurückzucken/Stolpern: Treffer-Clip plus Neigung je Richtung
        else if ((sim.Maimed[i] & ZombieSim.MaimCrawl) != 0 && name != "angriff" && vd.ClipIndex.ContainsKey("kriechen")) name = "kriechen";
        return heading;
    }

    /// <summary>Wiedergabetempo: Fortbewegungs-Clips laufen mit der echten Geschwindigkeit (kein Rutschen der Füße), Rest mit 1.</summary>
    public static float Rate(ZombieVatSet.Variant v, string clip, float speed, float scale)
    {
        float natural = clip switch { "gehen" => v.WalkSpeed, "schlurfen" => v.ShuffleSpeed, "rennen" => v.RunSpeed, _ => 0f };
        if (natural <= 0f) return 1f;
        return Math.Clamp(speed / (natural * MathF.Max(0.5f, scale)), 0.3f, 2.5f);
    }
}
