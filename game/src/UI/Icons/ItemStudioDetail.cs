using System;
using System.Collections.Generic;
using System.IO;
using Godot;

namespace LordSurvival.UI.Icons;

/// <summary>
/// Genauere Gegenstandsmodelle fürs Bildstudio (Lord 6.12.: „deutlich realistischer“): Etiketten rundum,
/// Griffe mit Längsmaserung, Stämme mit Rinde und Hirnholz, Steine aus Fotoscan-Felsen, Prägung auf Marken.
/// Eigene Texturen in assets/ui/studio (Generator in Projektdateien lordsurvival/ui/studio/tex.py).
/// </summary>
public partial class ItemStudio
{
    private string _rocks = "/mnt/project-files/lordsurvival/assets/felsen", _rockTex = "/tmp/felsen_tex";
    private readonly Dictionary<string, Texture2D> _stex = new();

    private Texture2D STex(string name)
    {
        if (_stex.TryGetValue(name, out var t)) return t;
        string p = ProjectSettings.GlobalizePath($"res://assets/ui/studio/{name}.png");
        t = Tex(p);
        _stex[name] = t;
        return t;
    }

    /// <summary>Material mit eigener Studio-Textur und echten UVs (nicht dreiseitig projiziert).</summary>
    private Material Img(string tex, string normal = null, float rough = 0.7f, float metal = 0f, Color? tint = null, float normalScale = 1f)
    {
        string key = $"img|{tex}|{normal}|{rough}|{metal}|{tint}";
        if (_mats.TryGetValue(key, out var m0)) return m0;
        var m = new StandardMaterial3D { AlbedoTexture = STex(tex), AlbedoColor = tint ?? Colors.White, Roughness = rough, Metallic = metal, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
        if (normal != null && STex(normal) is { } n) { m.NormalEnabled = true; m.NormalTexture = n; m.NormalScale = normalScale; }
        _mats[key] = m;
        return m;
    }

    /// <summary>Fotoscan mit echten UVs (Griffe, Bretter): Maserung folgt der Länge.</summary>
    private Material ScanUv(string name, Color? tint = null, float metal = 0f, float rough = -1f) => Scan(name, 1f, tint, metal, rough, true, false);

    /// <summary>Rohr/Mantelfläche mit UVs: u rundum (0..uRep), v längs (0..vRep); swap tauscht u und v (Maserung längs).</summary>
    private MeshInstance3D Tube(float r, float h, Material m, Vector3 pos, Vector3 rot = default, int seg = 40, float uRep = 1, float vRep = 1, bool swap = false, float rTop = -1, Node3D p = null)
    {
        if (rTop < 0) rTop = r;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < seg; i++)
        {
            float a0 = i / (float)seg * Mathf.Tau, a1 = (i + 1) / (float)seg * Mathf.Tau;
            Vector3 P(float a, float y, float rr) => new(Mathf.Sin(a) * rr, y, Mathf.Cos(a) * rr);
            Vector3 N(float a) => new Vector3(Mathf.Sin(a), (r - rTop) / h, Mathf.Cos(a)).Normalized();
            Vector2 U(float a, float v) { var uv = new Vector2(a / Mathf.Tau * uRep, v * vRep); return swap ? new Vector2(uv.Y, uv.X) : uv; }
            var q = new (Vector3 p, Vector3 n, Vector2 uv)[]
            {
                (P(a0, -h / 2, r), N(a0), U(a0, 1)), (P(a1, -h / 2, r), N(a1), U(a1, 1)),
                (P(a1, h / 2, rTop), N(a1), U(a1, 0)), (P(a0, h / 2, rTop), N(a0), U(a0, 0)),
            };
            foreach (var k in new[] { 0, 2, 1, 0, 3, 2 }) { st.SetNormal(q[k].n); st.SetUV(q[k].uv); st.AddVertex(q[k].p); }
        }
        st.GenerateTangents();
        return Add(st.Commit(), m, pos, rot, p);
    }

    /// <summary>Kreisscheibe (Deckel, Hirnholz, Münze) mit ebenen UVs, Normale nach +y.</summary>
    private MeshInstance3D Disc(float r, Material m, Vector3 pos, Vector3 rot = default, int seg = 40, Node3D p = null)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < seg; i++)
        {
            float a0 = i / (float)seg * Mathf.Tau, a1 = (i + 1) / (float)seg * Mathf.Tau;
            foreach (var (x, z) in new[] { (0f, 0f), (Mathf.Sin(a1), Mathf.Cos(a1)), (Mathf.Sin(a0), Mathf.Cos(a0)) })
            { st.SetNormal(Vector3.Up); st.SetUV(new Vector2(0.5f - x * 0.5f, 0.5f - z * 0.5f)); st.AddVertex(new Vector3(x * r, 0, z * r)); }
        }
        st.GenerateTangents();
        return Add(st.Commit(), m, pos, rot, p);
    }

    /// <summary>Aufkleber/Bild als flaches Rechteck (Normale +z), leicht vor der Fläche.</summary>
    private MeshInstance3D Decal(float w, float h, Material m, Vector3 pos, Vector3 rot = default, Node3D p = null) =>
        Add(new QuadMesh { Size = new Vector2(w, h) }, m, pos, rot, p);

    /// <summary>Fotoscan-Fels aus lordsurvival/assets/felsen, auf Größe gebracht.</summary>
    private Node3D Felsen(string file, float size, Vector3 pos, Vector3 rot, Color? tint = null)
    {
        string path = Path.Combine(_rocks, file + ".glb");
        if (!File.Exists(path)) { var l = Lump(size * 0.5f, Scan("beton_concrete_damaged_ogiqr0", 4f), pos, file.Length); return l; }
        var doc = new GltfDocument(); var state = new GltfState { HandleBinaryImage = 0 };   // eingebettete Bilder verwerfen, kommen als PNG
        if (doc.AppendFromFile(path, state) != Error.Ok) return null;
        var n = doc.GenerateScene(state) as Node3D;
        if (n == null) return null;
        var g = new Node3D { Position = pos, RotationDegrees = rot };
        _root.AddChild(g);
        g.AddChild(n);
        var inv = g.GlobalTransform.AffineInverse();
        var box = new Aabb(); bool first = true;
        foreach (var mi in Meshes(n)) { var b = (inv * mi.GlobalTransform) * mi.GetAabb(); box = first ? b : box.Merge(b); first = false; }
        float k = size / Mathf.Max(0.001f, box.Size[(int)box.Size.MaxAxisIndex()]);
        g.Scale = Vector3.One * k;
        n.Position -= box.GetCenter();
        // Felsform aus dem Scan, Oberfläche als Fotoscan dreiseitig (die eingebetteten Bilder lädt Godot zur Laufzeit nicht zuverlässig)
        // Oberfläche: die im glb eingebetteten Scan-Bilder (Albedo, Normal) direkt als Material, Form und UVs vom Scan
        // Bilder vorher mit felsen_tex.py nach --felsentex entpackt (Projektdateien lordsurvival/ui/studio/)
        Texture2D Find(string kind) => Tex(Path.Combine(_rockTex, $"{file}_{kind}.png"));
        Material rock;
        var alb = Find("albedo");
        if (alb != null)
        {
            var sm = new StandardMaterial3D { AlbedoTexture = alb, AlbedoColor = tint ?? Colors.White, Roughness = 0.85f };
            if (Find("normal") is { } nt) { sm.NormalEnabled = true; sm.NormalTexture = nt; sm.NormalScale = 1.3f; }
            rock = sm;
        }
        else rock = Scan("beton_concrete_damaged_ogiqr0", 1.5f, tint ?? new Color(0.78f, 0.76f, 0.72f), 0f, 0.85f);
        
        foreach (var mi in Meshes(n)) mi.MaterialOverride = rock;
        return g;
    }

    private Material Grip => Img("griff", "griff_n", 0.55f);
    private Material Rubber => Img("gummi", null, 0.85f);
    private Material Bark => Img("rinde", "rinde_n", 0.9f, 0f, null, 1.0f);
    private Material EndGrain => Img("hirnholz", "hirnholz_n", 0.8f);
    private Material Cloth(string hex) => Img("gewebe", "gewebe_n", 0.95f, 0f, new Color(hex), 1.2f);
    private Material BrushedSteel => Scan("metall_metal_sheet_tlbmdexn", 3f, new Color(2.6f, 2.65f, 2.75f), 1f, 0.28f, false);
    private Material Blade => Scan("beton_smooth_concrete_pjtbc0", 6f, new Color(0.62f, 0.72f, 0.88f), 0.85f, 0.4f, false);   // geschmiedeter Stahl, glatt (QS 6.12.: kein Riffelblech/Folie)

    /// <summary>Holzstiel mit Längsmaserung, leicht konisch, mit abgerundetem Ende.</summary>
    private void Handle(float r, float len, Vector3 pos, Node3D g, float rTop = -1, Material m = null)
    {
        Tube(r, len, m ?? Grip, pos, default, 24, 1, m == null ? 1 : 2, m != null, rTop < 0 ? r * 0.92f : rTop, g);   // Fasern längs: Bild-x rundum, Bild-y längs (QS 6.12.: nicht quer)
        Ball(r, m ?? Grip, pos - new Vector3(0, len / 2, 0), Vector3.One, g);
    }

    private void ApplyDetail()
    {
        var args = OS.GetCmdlineUserArgs();
        for (int i = 0; i < args.Length - 1; i++) { if (args[i] == "--felsen") _rocks = args[i + 1]; if (args[i] == "--felsentex") _rockTex = args[i + 1]; }
        foreach (var (k, v) in Better) Models[k] = v;
    }

    private static readonly Dictionary<string, Action<ItemStudio>> Better = new()
    {
        // Schusswaffe: das echte Waffenmodell, in Seitenansicht gedreht (Lord 11.12.: kein weißer Platzhalter)
        ["makarov_pm"] = s =>
        {
            var gm = GD.Load<PackedScene>("res://assets/waffen/makarov_pm/makarov_pm.glb")?.Instantiate<Node3D>();
            if (gm != null) { (gm.FindChild("Magazin_Lang", true, false) as Node3D)?.Hide(); gm.RotationDegrees = new Vector3(0, -90, 40); s._root.AddChild(gm); }   // Seitenansicht, schräg liegend wie die anderen Waffenbilder   // langes Zusatzmagazin ausblenden
        },
        ["konserve"] = s =>
        {
            var steel = Paint("c7ccd2", 0.28f, 1f);
            s.Tube(0.0425f, 0.1f, s.Img("etikett_konserve", null, 0.55f), new Vector3(0, 0.058f, 0), new Vector3(0, -60, 0), 48);
            for (int i = 0; i < 2; i++)
            {
                float y = i == 0 ? 0.004f : 0.112f;
                s.Tube(0.044f, 0.008f, steel, new Vector3(0, y, 0), default, 48);
                s.Disc(0.044f, steel, new Vector3(0, y + 0.004f, 0));
            }
            for (int k = 0; k < 4; k++) s.Disc(0.041f - k * 0.008f, Paint(k % 2 == 0 ? "c7ccd2" : "aeb4ba", 0.3f, 1f), new Vector3(0, 0.1165f + k * 0.0004f, 0));
            s.Box(new Vector3(0.03f, 0.0015f, 0.012f), steel, new Vector3(0.012f, 0.118f, 0), new Vector3(0, 30, 0));
        },
        ["wasser"] = s => s.Bottle2("8ccbf0", 0.88f, "2d6fb0", "etikett_wasser", false),
        ["brunnenwasser"] = s => s.Bottle2("bdae7a", 0.8f, "6b6f73", "etikett_brunnen", true),
        ["teichwasser"] = s => s.Bottle2("7d8f45", 0.82f, "6b6f73", "etikett_teich", true),
        ["leere_flasche"] = s => s.Bottle2(null, 0f, "6b6f73", null, false),
        ["antibiotika"] = s =>
        {
            s.Tube(0.03f, 0.075f, Clear("c8661c", 0.9f), new Vector3(0, 0.04f, 0), default, 40);
            s.Disc(0.03f, Clear("c8661c", 0.9f), new Vector3(0, 0.0025f, 0), new Vector3(180, 0, 0));
            s.Tube(0.0302f, 0.05f, s.Img("etikett_antibiotika", null, 0.6f), new Vector3(0, 0.04f, 0), new Vector3(0, -70, 0), 40);
            s.Tube(0.033f, 0.022f, Paint("f2f0ea", 0.45f), new Vector3(0, 0.088f, 0), default, 40);
            s.Disc(0.033f, Paint("f2f0ea", 0.45f), new Vector3(0, 0.099f, 0));
            for (int i = 0; i < 24; i++) s.Box(new Vector3(0.002f, 0.02f, 0.002f), Paint("e4e1d8", 0.5f), new Vector3(Mathf.Sin(i / 24f * Mathf.Tau) * 0.0335f, 0.088f, Mathf.Cos(i / 24f * Mathf.Tau) * 0.0335f), new Vector3(0, i * 15, 0));
            // zwei Kapseln davor
            foreach (var (x, z, r) in new[] { (0.05f, 0.03f, 20f), (0.06f, -0.01f, -35f) })
            {
                var g = s.Group(new Vector3(x, 0.008f, z), new Vector3(0, r, 90));
                s.Tube(0.0075f, 0.012f, Paint("d23a2a", 0.3f), new Vector3(0, -0.006f, 0), default, 20, 1, 1, false, -1, g);
                s.Tube(0.0075f, 0.012f, Paint("f2efe6", 0.3f), new Vector3(0, 0.006f, 0), default, 20, 1, 1, false, -1, g);
                s.Ball(0.0075f, Paint("d23a2a", 0.3f), new Vector3(0, -0.012f, 0), Vector3.One, g);
                s.Ball(0.0075f, Paint("f2efe6", 0.3f), new Vector3(0, 0.012f, 0), Vector3.One, g);
            }
        },
        ["verband"] = s =>
        {
            var mull = s.Img("mull", null, 0.95f);
            s.Tube(0.036f, 0.065f, mull, new Vector3(0, 0.036f, 0), new Vector3(90, 0, 0), 40, 4, 1);
            s.Disc(0.036f, s.Img("mull", null, 0.95f, 0f, new Color("d9d4c8")), new Vector3(0, 0.036f, 0.0326f), new Vector3(90, 0, 0));
            s.Disc(0.012f, Paint("bfb7a6", 0.9f), new Vector3(0, 0.036f, 0.0328f), new Vector3(90, 0, 0));
            s.Box(new Vector3(0.09f, 0.0025f, 0.064f), mull, new Vector3(0.07f, 0.0013f, 0), new Vector3(0, 0, -2));
            s.Box(new Vector3(0.012f, 0.003f, 0.064f), Paint("b8432e", 0.8f), new Vector3(0.11f, 0.0018f, 0));
            s.Box(new Vector3(0.03f, 0.004f, 0.012f), Paint("c9a46a", 0.5f, 0.6f), new Vector3(0.095f, 0.003f, 0.02f), new Vector3(0, 20, 0));
        },
        ["schiene"] = s =>
        {
            var w = s.Scan("holz_wood_planks_throbglfw", 6f, new Color("e8c9a0"));
            s.Box(new Vector3(0.045f, 0.012f, 0.32f), w, new Vector3(-0.028f, 0.006f, 0));
            s.Box(new Vector3(0.045f, 0.012f, 0.32f), w, new Vector3(0.028f, 0.006f, 0.012f));
            foreach (var z in new[] { -0.1f, 0.0f, 0.1f })
                s.Tube(0.03f, 0.03f, s.Img("mull", null, 0.95f), new Vector3(0, 0.006f, z), new Vector3(0, 90, 90), 24, 3, 1).Scale = new Vector3(0.45f, 1, 2.3f);
        },
        ["stoff"] = s =>
        {
            string[] c = { "5d6b4b", "8a5a46", "4c5d78" };
            for (int i = 0; i < 3; i++)
            {
                var m = s.Cloth(c[i]);
                var y = 0.02f + i * 0.04f;
                s.Box(new Vector3(0.22f - i * 0.012f, 0.032f, 0.16f - i * 0.008f), m, new Vector3(i * 0.006f, y, -i * 0.005f), new Vector3(0, i * 7 - 5, 0));
                s.Tube(0.016f, 0.16f - i * 0.008f, m, new Vector3(0.11f - i * 0.006f + i * 0.006f, y, -i * 0.005f), new Vector3(90, i * 7 - 5, 0), 20, 2, 3);
            }
        },
        ["holz"] = s =>
        {
            (float x, float y, float r)[] at = { (-0.058f, 0.052f, 0.052f), (0.058f, 0.05f, 0.05f), (0f, 0.142f, 0.048f) };
            int i = 0;
            foreach (var (x, y, r) in at)
            {
                var g = s.Group(new Vector3(x, y, 0), new Vector3(90, 0, i++ * 40));
                s.Tube(r, 0.4f, s.Bark, Vector3.Zero, default, 18, 2, 2, false, -1, g);
                s.Disc(r * 0.96f, s.EndGrain, new Vector3(0, 0.2f, 0), default, 18, g);
                s.Disc(r * 0.96f, s.EndGrain, new Vector3(0, -0.2f, 0), new Vector3(180, 0, 0), 18, g);
            }
        },
        ["rohr"] = s =>
        {
            var g = s.Tool();
            var rust = s.Scan("metall_rusty_metal_sheet_tkdicbgew", 1f, new Color(1.5f, 1.5f, 1.5f), 0.3f, -1, true, false);
            s.Tube(0.016f, 0.7f, rust, Vector3.Zero, default, 24, 1, 4, false, -1, g);
            s.Tube(0.0125f, 0.7f, Paint("2a1c14", 0.9f), Vector3.Zero, default, 16, 1, 1, false, -1, g);
            s.Disc(0.016f, rust, new Vector3(0, 0.35f, 0), default, 24, g);
            s.Disc(0.0125f, Paint("1a120c", 1f), new Vector3(0, 0.3502f, 0), default, 24, g);
            s.Tube(0.0185f, 0.2f, s.Rubber, new Vector3(0, -0.24f, 0), default, 24, 2, 4, false, -1, g);
            for (int k = 0; k < 6; k++) s.Tube(0.019f, 0.006f, Paint("3a3a3a", 0.8f), new Vector3(0, -0.32f + k * 0.03f, 0), default, 24, 1, 1, false, -1, g);
        },
        ["vorschlaghammer"] = s =>
        {
            var g = s.Tool();
            g.RotationDegrees = new Vector3(0, 40, -45);   // leicht gedreht, damit Tiefe und Schlagfläche sichtbar sind (QS 6.12.)
            s.Handle(0.018f, 0.78f, new Vector3(0, -0.04f, 0), g, 0.021f);
            // ein Block, Kanten leicht gefast (Achteck), Schlagflächen etwas kleiner (QS 6.12.: keine versetzten Kästen)
            var kopf = new Node3D { Position = new Vector3(0, 0.37f, 0), RotationDegrees = new Vector3(0, 0, 90) };
            g.AddChild(kopf);
            float r = 0.04f / Mathf.Cos(Mathf.Pi / 8);   // 8 × 8 × 20 cm im Bildmaßstab (echt etwa 6 × 6 × 17)
            s.Tube(r, 0.2f, s.Blade, Vector3.Zero, new Vector3(0, 22.5f, 0), 8, 1, 1, false, -1, kopf);
            foreach (var y in new[] { -0.1f, 0.1f })
                s.Disc(r, s.Blade, new Vector3(0, y, 0), new Vector3(y > 0 ? 0 : 180, 22.5f, 0), 8, kopf);
            s.Tube(0.022f, 0.06f, Paint("1d1d1d", 0.6f), new Vector3(0, 0.31f, 0), default, 16, 1, 1, false, -1, g);
            s.Tube(0.021f, 0.18f, s.Rubber, new Vector3(0, -0.36f, 0), default, 20, 1, 3, false, -1, g);
        },
        ["axt"] = s =>
        {
            var g = s.Tool();
            s.Handle(0.017f, 0.62f, new Vector3(0, -0.03f, 0), g, 0.02f);
            // massiver Keil: Öhr 36 mm dick, verjüngt zur Schneide; vorne geschliffene, helle Fase (QS 6.12.)
            var kopf = s.Blade;
            var body = P(-0.038f, -0.032f, 0.04f, -0.03f, 0.09f, -0.048f, 0.122f, -0.062f, 0.122f, 0.052f, 0.09f, 0.04f, 0.04f, 0.03f, -0.038f, 0.032f, -0.05f, 0.016f, -0.05f, -0.016f);
            s.Wedge(body, 0.036f, 0.008f, 0.03f, 0.122f, kopf, new Vector3(0, 0.25f, 0), g);
            var fase = P(0.121f, -0.062f, 0.132f, -0.066f, 0.142f, -0.05f, 0.147f, -0.005f, 0.142f, 0.04f, 0.132f, 0.056f, 0.121f, 0.052f);
            s.Wedge(fase, 0.0082f, 0.0012f, 0.121f, 0.147f, Paint("d8dde2", 0.16f, 1f), new Vector3(0, 0.25f, 0), g);
            s.Box(new Vector3(0.03f, 0.01f, 0.03f), Paint("3a2a1c", 0.7f), new Vector3(0, 0.285f, 0), default, g);
        },
        ["spitzhacke"] = s =>
        {
            var g = s.Tool(true);
            s.Handle(0.018f, 0.76f, new Vector3(0, -0.04f, 0), g, 0.022f);
            s.Extrude(P(-0.32f, 0.0f, -0.12f, 0.055f, -0.03f, 0.065f, 0.03f, 0.065f, 0.12f, 0.055f, 0.32f, 0.0f, 0.12f, 0.025f, 0.03f, 0.03f, -0.03f, 0.03f, -0.12f, 0.025f), 0.038f, s.Blade, new Vector3(0, 0.33f, 0), default, 1, g);
            s.Box(new Vector3(0.05f, 0.075f, 0.046f), s.Blade, new Vector3(0, 0.345f, 0), default, g);
        },
        ["schaufel"] = s =>
        {
            var g = s.Tool();
            s.Handle(0.017f, 0.66f, new Vector3(0, 0.12f, 0), g);
            s.Tube(0.012f, 0.12f, s.Grip, new Vector3(0, 0.49f, 0), new Vector3(0, 0, 90), 16, 1, 1, false, -1, g);
            foreach (var x in new[] { -0.055f, 0.055f }) s.Box(new Vector3(0.012f, 0.06f, 0.012f), s.Grip, new Vector3(x * 0.8f, 0.46f, 0), new Vector3(0, 0, x > 0 ? -25 : 25), g);
            var blade = s.Scan("metall_rusty_painted_metal_sheet_tj2xahsbw", 6f, new Color(1.1f, 1.1f, 1.1f), 0.5f);
            s.Extrude(P(-0.115f, 0f, 0.115f, 0f, 0.11f, -0.2f, 0.06f, -0.27f, 0f, -0.3f, -0.06f, -0.27f, -0.11f, -0.2f), 0.01f, blade, new Vector3(0, -0.24f, 0), new Vector3(-14, 0, 0), 1, g);
            s.Tube(0.026f, 0.08f, s.BrushedSteel, new Vector3(0, -0.22f, 0), default, 20, 1, 1, false, 0.019f, g);
        },
        ["keule"] = s =>
        {
            var g = s.Tool();
            s.Handle(0.022f, 0.66f, Vector3.Zero, g, 0.05f, s.ScanUv("holz_wooden_planks_ucojdhhcw", new Color("b89060")));
            s.Ball(0.05f, s.EndGrain, new Vector3(0, 0.33f, 0), new Vector3(1, 0.35f, 1), g);
            s.Tube(0.024f, 0.16f, s.Cloth("3c3026"), new Vector3(0, -0.22f, 0), default, 20, 2, 4, false, -1, g);
            for (int k = 0; k < 3; k++) s.Box(new Vector3(0.012f, 0.03f, 0.012f), Paint("8a8f94", 0.3f, 1f), new Vector3(Mathf.Sin(k * 2.1f) * 0.045f, 0.24f + k * 0.03f, Mathf.Cos(k * 2.1f) * 0.045f), new Vector3(k * 30, 0, 90), g);
        },
        ["machete"] = s =>
        {
            var g = s.Tool(true);
            s.Extrude(P(-0.02f, 0f, 0.024f, 0f, 0.034f, 0.3f, 0.03f, 0.39f, 0.0f, 0.45f, -0.03f, 0.4f, -0.028f, 0.3f), 0.005f, s.Blade, new Vector3(0, 0.02f, 0), default, 1, g);
            s.Extrude(P(0.024f, 0f, 0.034f, 0.3f, 0.03f, 0.39f, 0.0f, 0.45f, 0.005f, 0.39f, 0.016f, 0.3f, 0.012f, 0f), 0.006f, Paint("e2e6ea", 0.15f, 1f), new Vector3(0, 0.02f, 0), default, 1, g);
            s.Box(new Vector3(0.034f, 0.14f, 0.026f), s.Img("gummi", null, 0.7f, 0f, new Color("4a3020")), new Vector3(0, -0.06f, 0), default, g);
            for (int k = 0; k < 2; k++) s.Tube(0.004f, 0.028f, Paint("c9a46a", 0.3f, 1f), new Vector3(0, -0.03f - k * 0.06f, 0), new Vector3(90, 0, 0), 12, 1, 1, false, -1, g);
            s.Box(new Vector3(0.056f, 0.01f, 0.03f), Paint("333333", 0.4f, 0.9f), new Vector3(0, 0.012f, 0), default, g);
        },
        ["schatzkarte"] = s =>
        {
            var map = s.Img("karte", null, 0.9f);
            s.Decal(0.32f, 0.24f, map, new Vector3(0.02f, 0.002f, 0), new Vector3(-90, 0, 0));
            s.Tube(0.018f, 0.24f, s.Img("karte", null, 0.9f, 0f, new Color("e8d6aa")), new Vector3(-0.15f, 0.018f, 0), new Vector3(90, 0, 0), 24, 1, 1);
            s.Tube(0.006f, 0.25f, Paint("5a3a24", 0.8f), new Vector3(-0.15f, 0.018f, 0), new Vector3(90, 0, 0), 12);
        },
        ["forschungsakte"] = s =>
        {
            s.Box(new Vector3(0.23f, 0.003f, 0.31f), Paint("b89a5e", 0.85f), new Vector3(0, 0.0015f, 0));
            for (int k = 0; k < 4; k++) s.Box(new Vector3(0.215f, 0.003f, 0.295f), Paint(k % 2 == 0 ? "efece4" : "e6e2d6", 0.9f), new Vector3(0.004f + k * 0.002f, 0.0045f + k * 0.003f, 0.004f), new Vector3(0, 1 + k, 0));
            s.Decal(0.23f, 0.31f, s.Img("akte_deckel", null, 0.85f), new Vector3(0, 0.018f, 0), new Vector3(-90, -3, 0));
            s.Box(new Vector3(0.012f, 0.004f, 0.06f), Paint("8a8f94", 0.3f, 1f), new Vector3(-0.1f, 0.02f, -0.08f));
        },
        ["auftragsgut"] = s =>
        {
            s.Box(new Vector3(0.36f, 0.26f, 0.28f), s.Card, new Vector3(0, 0.13f, 0));
            s.Box(new Vector3(0.362f, 0.004f, 0.07f), Clear("c9b98f", 0.85f), new Vector3(0, 0.262f, 0));
            s.Box(new Vector3(0.07f, 0.262f, 0.282f), Clear("c9b98f", 0.85f), new Vector3(0, 0.13f, 0));
            s.Decal(0.13f, 0.085f, s.Img("etikett_karton", null, 0.8f), new Vector3(0.09f, 0.265f, 0.07f), new Vector3(-90, 0, 0));
            s.Decal(0.12f, 0.08f, s.Img("etikett_karton", null, 0.8f), new Vector3(0.1f, 0.15f, 0.1415f));
        },
        ["marken"] = s =>
        {
            var face = s.Img("marke", "marke_n", 0.35f, 1f, null, 1.4f);
            var rim = Paint("a8823a", 0.35f, 1f);
            for (int i = 0; i < 7; i++)
            {
                var p = new Vector3(i * 0.0018f, 0.003f + i * 0.0062f, -i * 0.001f);
                s.Tube(0.03f, 0.006f, rim, p, default, 40);
                s.Disc(0.03f, face, p + new Vector3(0, 0.003f, 0), new Vector3(0, i * 37, 0));
            }
            s.Tube(0.03f, 0.006f, rim, new Vector3(0.068f, 0.012f, 0.02f), new Vector3(0, 0, 12), 40);
            s.Disc(0.03f, face, new Vector3(0.068f, 0.012f, 0.02f) + new Vector3(Mathf.Sin(Mathf.DegToRad(-12)) * 0.003f, 0.003f * Mathf.Cos(Mathf.DegToRad(12)), 0), new Vector3(0, 0, 12));
            s.Tube(0.03f, 0.006f, rim, new Vector3(-0.055f, 0.003f, 0.045f), default, 40);
            s.Disc(0.03f, face, new Vector3(-0.055f, 0.0061f, 0.045f), new Vector3(0, 70, 0));
        },
        ["zement"] = s =>
        {
            var paper = s.Scan("sonstiges_raw_cardboard_scskrwf0", 4f, new Color("d9cfb6"), 0f, 0.95f);
            s.Box(new Vector3(0.3f, 0.12f, 0.45f), paper, new Vector3(0, 0.06f, 0));
            s.Lump(0.15f, paper, new Vector3(0, 0.1f, 0), 5, 0.05f, new Vector3(0.98f, 0.28f, 1.45f));
            s.Decal(0.26f, 0.16f, s.Img("etikett_zement", null, 0.85f), new Vector3(0, 0.145f, 0), new Vector3(-90, 90, 0));
            s.Box(new Vector3(0.3f, 0.03f, 0.07f), paper, new Vector3(0, 0.07f, 0.24f), new Vector3(-30, 0, 0));
        },
        ["stein"] = s =>
        {
            s.Felsen("fels_granit", 0.2f, new Vector3(0, 0.05f, 0), new Vector3(0, 20, 0));
            s.Felsen("fels_granit", 0.12f, new Vector3(0.13f, 0.03f, 0.07f), new Vector3(30, 140, 10));
        },
        ["lagerfeuer"] = s =>
        {
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.Tau;
                s.Felsen("fels_granit", 0.14f, new Vector3(Mathf.Cos(a) * 0.3f, 0.04f, Mathf.Sin(a) * 0.3f), new Vector3(i * 40, i * 77, i * 13));
            }
            for (int i = 0; i < 4; i++)
            {
                var g = s.Group(new Vector3(0, 0.12f, 0), new Vector3(0, i * 90 + 20, 55));
                s.Tube(0.03f, 0.44f, s.Bark, Vector3.Zero, default, 14, 1, 2, false, -1, g);
                s.Disc(0.029f, s.EndGrain, new Vector3(0, 0.22f, 0), default, 14, g);
            }
            s.Disc(0.2f, s.Scan("metall_forged_metal_tgtldcqaw", 5f, new Color("1e1b19"), 0f, 0.95f), new Vector3(0, 0.004f, 0));
            for (int i = 0; i < 6; i++) s.Lump(0.025f, Paint("2a2420", 0.95f), new Vector3(Mathf.Cos(i) * 0.1f, 0.01f, Mathf.Sin(i * 1.7f) * 0.1f), i + 40, 0.3f);
        },
        ["holzkohle"] = s =>
        {
            s.Felsen("fels_granit", 0.13f, new Vector3(0, 0.035f, 0), new Vector3(0, 30, 0), new Color(0.16f, 0.15f, 0.15f));
            s.Felsen("fels_granit", 0.1f, new Vector3(0.08f, 0.03f, 0.05f), new Vector3(60, 120, 0), new Color(0.13f, 0.12f, 0.12f));
            s.Felsen("fels_granit", 0.09f, new Vector3(-0.07f, 0.025f, 0.06f), new Vector3(10, 250, 40), new Color(0.15f, 0.14f, 0.13f));
        },
        ["kochtopf"] = s =>
        {
            var st = Paint("c2c7cd", 0.22f, 1f);
            s.Tube(0.12f, 0.14f, st, new Vector3(0, 0.075f, 0), default, 48);
            s.Disc(0.12f, Paint("9aa0a6", 0.3f, 1f), new Vector3(0, 0.005f, 0), new Vector3(180, 0, 0), 48);
            s.Tube(0.123f, 0.01f, st, new Vector3(0, 0.146f, 0), default, 48);
            s.Disc(0.123f, Paint("b5bbc1", 0.25f, 1f), new Vector3(0, 0.152f, 0), default, 48);
            s.Ball(0.12f, Paint("b5bbc1", 0.25f, 1f), new Vector3(0, 0.15f, 0), new Vector3(1, 0.12f, 1));
            s.Tube(0.012f, 0.02f, Paint("1e1e1e", 0.6f), new Vector3(0, 0.175f, 0), default, 20);
            s.Ball(0.016f, Paint("1e1e1e", 0.6f), new Vector3(0, 0.188f, 0), new Vector3(1, 0.5f, 1));
            foreach (var x in new[] { 0.135f, -0.135f })
            {
                s.Box(new Vector3(0.05f, 0.014f, 0.034f), Paint("1e1e1e", 0.6f), new Vector3(x, 0.125f, 0));
                s.Box(new Vector3(0.012f, 0.024f, 0.02f), st, new Vector3(x * 0.9f, 0.118f, 0));
            }
        },
        ["schlafsack"] = s =>
        {
            var c = s.Cloth("4f5f3e");
            s.Tube(0.13f, 0.42f, c, new Vector3(0, 0.13f, 0), new Vector3(90, 0, 0), 40, 6, 8);
            s.Disc(0.13f, s.Img("gewebe", "gewebe_n", 0.95f, 0f, new Color("3e4c30")), new Vector3(0, 0.13f, 0.21f), new Vector3(90, 0, 0), 40);
            for (int k = 0; k < 4; k++) s.Tube(0.13f - k * 0.028f, 0.004f, Paint(k % 2 == 0 ? "2f3a25" : "6a7a50", 0.9f), new Vector3(0, 0.13f, 0.212f + k * 0.0002f), new Vector3(90, 0, 0), 40);
            s.Disc(0.02f, s.Cloth("6a5a3a"), new Vector3(0, 0.13f, 0.213f), new Vector3(90, 0, 0), 20);
            foreach (var z in new[] { -0.12f, 0.12f })
            {
                s.Tube(0.134f, 0.03f, s.Img("gummi", null, 0.7f, 0f, new Color("4a3a2a")), new Vector3(0, 0.13f, z), new Vector3(90, 0, 0), 40);
                s.Box(new Vector3(0.04f, 0.03f, 0.008f), Paint("9aa0a6", 0.3f, 1f), new Vector3(0.0f, 0.265f, z));
            }
        },
        ["betonmischung"] = s =>
        {
            var pl = Paint("2f3237", 0.55f);
            s.Tube(0.14f, 0.24f, pl, new Vector3(0, 0.12f, 0), default, 48, 1, 1, false, 0.16f);
            s.Disc(0.14f, pl, new Vector3(0, 0.0f, 0), new Vector3(180, 0, 0), 48);
            s.Tube(0.163f, 0.016f, pl, new Vector3(0, 0.24f, 0), default, 48);
            s.Disc(0.155f, s.Scan("beton_raw_concrete_rlmuvjp0", 6f, new Color(0.8f, 0.8f, 0.78f), 0f, 0.9f), new Vector3(0, 0.215f, 0), default, 48);
            for (int k = 0; k < 3; k++) s.Lump(0.03f, s.Scan("beton_raw_concrete_rlmuvjp0", 6f, new Color(0.75f, 0.75f, 0.72f)), new Vector3(-0.05f + k * 0.04f, 0.225f, 0.02f - k * 0.02f), 60 + k, 0.3f, new Vector3(1, 0.4f, 1));
            s.Lump(0.02f, s.Scan("beton_raw_concrete_rlmuvjp0", 6f), new Vector3(0.12f, 0.03f, 0.1f), 70, 0.3f);
        },
        ["eintopf"] = s =>
        {
            var en = Paint("2b4a63", 0.25f);
            s.Tube(0.055f, 0.06f, en, new Vector3(0, 0.03f, 0), default, 48, 1, 1, false, 0.088f);
            s.Tube(0.09f, 0.008f, Paint("e8e4da", 0.3f), new Vector3(0, 0.062f, 0), default, 48);
            s.Disc(0.084f, s.Scan("schlamm_brown_mud_02", 14f, new Color(0.85f, 0.55f, 0.35f), 0f, 0.35f), new Vector3(0, 0.058f, 0), default, 48);
            for (int i = 0; i < 9; i++) s.Lump(0.011f, Paint(i % 3 == 0 ? "d08a3a" : i % 3 == 1 ? "7a8a3a" : "b06a4a", 0.4f), new Vector3(Mathf.Cos(i * 1.9f) * (0.02f + i * 0.005f), 0.06f, Mathf.Sin(i * 1.9f) * (0.02f + i * 0.005f)), i, 0.25f);
            s.Box(new Vector3(0.016f, 0.006f, 0.16f), Paint("b5bbc1", 0.25f, 1f), new Vector3(0.05f, 0.075f, 0.03f), new Vector3(20, 30, 0));
        },
        ["lehm"] = s =>
        {
            s.Felsen("fels_granit", 0.18f, new Vector3(0, 0.05f, 0), new Vector3(0, 40, 0), new Color(0.78f, 0.52f, 0.34f));
            s.Felsen("fels_granit", 0.1f, new Vector3(0.12f, 0.03f, 0.06f), new Vector3(70, 10, 30), new Color(0.72f, 0.48f, 0.3f));
        },
        ["schrott"] = s =>
        {
            var r1 = s.Scan("metall_rusty_metal_sheet_tkdicbgew", 4f, new Color(1.2f, 1.1f, 1.05f), 0.3f);
            var r2 = s.Scan("metall_rusty_painted_metal_sheet_vbzkeis", 4f, null, 0.3f);
            var r3 = s.Scan("metall_rusty_green_metal_sheet_tj3rdiobw", 4f, null, 0.3f);
            s.Extrude(P(-0.12f, -0.07f, 0.1f, -0.08f, 0.13f, 0.02f, 0.05f, 0.08f, -0.1f, 0.06f), 0.008f, r1, new Vector3(0, 0.02f, 0), new Vector3(-80, 10, 0));
            s.Tube(0.022f, 0.24f, r2, new Vector3(-0.02f, 0.05f, 0.03f), new Vector3(75, 40, 0), 20, 1, 3);
            s.Extrude(P(-0.06f, -0.04f, 0.07f, -0.05f, 0.06f, 0.05f, -0.05f, 0.04f), 0.006f, r3, new Vector3(0.06f, 0.06f, -0.04f), new Vector3(-50, -30, 20));
            s.Box(new Vector3(0.12f, 0.05f, 0.05f), r1, new Vector3(0.07f, 0.035f, 0.06f), new Vector3(0, -30, 8));
            for (int k = 0; k < 3; k++) s.Tube(0.012f, 0.008f, Paint("6a5040", 0.6f, 0.6f), new Vector3(-0.09f + k * 0.03f, 0.008f, 0.08f), new Vector3(0, 0, 0), 6);
        },
        ["werkbank"] = s =>
        {
            var top = s.Scan("holz_wooden_planks_tiynbcjbw", 1.2f, new Color("e2c9a6"));
            var leg = s.Scan("holz_wood_planks_throbglfw", 3f, new Color("e8d2b0"));
            s.Box(new Vector3(1.2f, 0.06f, 0.6f), top, new Vector3(0, 0.85f, 0));
            foreach (var x in new[] { -0.55f, 0.55f }) foreach (var z in new[] { -0.25f, 0.25f })
                s.Box(new Vector3(0.08f, 0.82f, 0.08f), leg, new Vector3(x, 0.41f, z));
            s.Box(new Vector3(1.1f, 0.03f, 0.5f), leg, new Vector3(0, 0.22f, 0));
            foreach (var z in new[] { -0.25f, 0.25f }) s.Box(new Vector3(1.1f, 0.08f, 0.04f), leg, new Vector3(0, 0.75f, z));
            // Schraubstock
            var v = Paint("2f5d86", 0.35f, 0.5f);
            s.Box(new Vector3(0.16f, 0.09f, 0.12f), v, new Vector3(0.42f, 0.925f, 0.2f));
            s.Box(new Vector3(0.16f, 0.06f, 0.02f), Paint("8a9096", 0.3f, 1f), new Vector3(0.42f, 0.95f, 0.27f));
            s.Tube(0.008f, 0.16f, Paint("8a9096", 0.3f, 1f), new Vector3(0.42f, 0.93f, 0.33f), new Vector3(90, 0, 0), 12);
            // Werkzeug auf der Platte
            var g = s.Group(new Vector3(-0.15f, 0.9f, 0.05f), new Vector3(90, 0, 60));
            s.Handle(0.014f, 0.3f, Vector3.Zero, g);
            s.Box(new Vector3(0.11f, 0.03f, 0.03f), Paint("3a3d40", 0.4f, 1f), new Vector3(0, 0.16f, 0), default, g);
            s.Box(new Vector3(0.28f, 0.14f, 0.18f), Paint("a5352a", 0.45f, 0.4f), new Vector3(-0.38f, 0.95f, -0.12f));
            s.Box(new Vector3(0.28f, 0.012f, 0.182f), Paint("2a2a2a", 0.5f, 0.6f), new Vector3(-0.38f, 0.99f, -0.12f));
            s.Box(new Vector3(0.9f, 0.55f, 0.025f), s.Scan("holz_wooden_planks_ucojdhhcw", 1.5f, new Color("d8c2a0")), new Vector3(0, 1.17f, -0.29f));
            for (int k = 0; k < 4; k++) s.Box(new Vector3(0.02f, 0.18f, 0.02f), Paint(k % 2 == 0 ? "c23a2a" : "3a3d40", 0.4f, 0.5f), new Vector3(-0.3f + k * 0.18f, 1.18f, -0.26f), new Vector3(0, 0, k * 8 - 12));
        },
        ["schmiede"] = s =>
        {
            s.Tube(0.22f, 0.5f, s.Bark, new Vector3(0, -0.25f, 0), default, 32, 5, 1f);
            s.Disc(0.21f, s.EndGrain, new Vector3(0, 0.0f, 0), default, 24);
            var m = s.Blade;
            s.Box(new Vector3(0.2f, 0.06f, 0.18f), m, new Vector3(0, 0.03f, 0));
            s.Box(new Vector3(0.12f, 0.16f, 0.12f), m, new Vector3(0, 0.14f, 0));
            s.Box(new Vector3(0.42f, 0.1f, 0.16f), m, new Vector3(0.03f, 0.27f, 0));
            s.Extrude(P(0.24f, 0.05f, 0.44f, 0.035f, 0.5f, 0.02f, 0.24f, -0.05f), 0.11f, m, new Vector3(0, 0.27f, 0));
            s.Box(new Vector3(0.38f, 0.01f, 0.14f), Paint("c9cdd2", 0.2f, 1f), new Vector3(0.02f, 0.322f, 0));
            var g = s.Group(new Vector3(-0.05f, 0.34f, 0.04f), new Vector3(90, 0, 70));
            s.Handle(0.012f, 0.28f, Vector3.Zero, g);
            s.Box(new Vector3(0.09f, 0.035f, 0.035f), Paint("2f3235", 0.4f, 1f), new Vector3(0, 0.15f, 0), default, g);
        },
        ["betonmischer"] = s =>
        {
            var or = Paint("d27a2a", 0.4f, 0.3f);
            var g = s.Group(new Vector3(0, 0.62f, 0), new Vector3(0, 0, 35));
            s.Tube(0.33f, 0.36f, or, Vector3.Zero, default, 40, 1, 1, false, 0.2f, g);
            s.Tube(0.33f, 0.24f, or, new Vector3(0, -0.3f, 0), default, 40, 1, 1, false, 0.33f, g);
            s.Tube(0.25f, 0.1f, or, new Vector3(0, -0.47f, 0), default, 40, 1, 1, false, 0.33f, g);
            s.Tube(0.2f, 0.02f, Paint("3a3d40", 0.5f, 0.6f), new Vector3(0, 0.18f, 0), default, 40, 1, 1, false, -1, g);
            s.Disc(0.19f, s.Scan("beton_raw_concrete_rlmuvjp0", 4f, new Color(0.6f, 0.6f, 0.58f)), new Vector3(0, 0.17f, 0), default, 40, g);
            s.Tube(0.334f, 0.03f, Paint("3a3d40", 0.5f, 0.6f), new Vector3(0, -0.2f, 0), default, 40, 1, 1, false, -1, g);
            var st = Paint("4a4f55", 0.45f, 0.8f);
            s.Box(new Vector3(0.9f, 0.05f, 0.05f), st, new Vector3(0, 0.18f, 0));
            s.Box(new Vector3(0.05f, 0.5f, 0.05f), st, new Vector3(-0.32f, 0.35f, 0), new Vector3(0, 0, -15));
            s.Box(new Vector3(0.05f, 0.45f, 0.05f), st, new Vector3(0.05f, 0.32f, 0.0f), new Vector3(0, 0, 20));
            foreach (var z in new[] { -0.2f, 0.2f })
            {
                s.Tube(0.13f, 0.07f, s.Rubber, new Vector3(0.35f, 0.13f, z), new Vector3(90, 0, 0), 32);
                s.Disc(0.07f, Paint("9aa0a6", 0.3f, 1f), new Vector3(0.35f, 0.13f, z + Mathf.Sign(z) * 0.036f), new Vector3(Mathf.Sign(z) * 90, 0, 0), 24);
            }
            s.Box(new Vector3(0.18f, 0.16f, 0.14f), Paint("2f5d86", 0.4f, 0.4f), new Vector3(-0.3f, 0.3f, 0.12f));
        },
        ["sicherung"] = s =>
        {
            s.Tube(0.012f, 0.05f, s.Img("etikett_sicherung", null, 0.4f), new Vector3(0, 0.0125f, 0), new Vector3(0, 0, 90), 32);
            foreach (var x in new[] { 0.028f, -0.028f })
            {
                s.Tube(0.0125f, 0.008f, Paint("b8955a", 0.3f, 1f), new Vector3(x, 0.0125f, 0), new Vector3(0, 0, 90), 32);
                s.Disc(0.0125f, Paint("b8955a", 0.3f, 1f), new Vector3(x + Mathf.Sign(x) * 0.004f, 0.0125f, 0), new Vector3(0, 0, -90 * Mathf.Sign(x)));
            }
            s.Disc(0.004f, Paint("c23a2a", 0.4f), new Vector3(0.0322f, 0.0125f, 0), new Vector3(0, 0, -90));
        },
        ["brett"] = s =>
        {
            var w = s.Img("brett", "brett_n", 0.75f);
            s.UBox(new Vector3(0.6f, 0.022f, 0.12f), w, new Vector3(0, 0.011f, 0), new Vector3(0, 28, 0), s.EndGrain);
            s.UBox(new Vector3(0.6f, 0.022f, 0.12f), w, new Vector3(0.015f, 0.033f, 0.035f), new Vector3(0, 22, 0), s.EndGrain, null, -1, 1);
            s.UBox(new Vector3(0.6f, 0.022f, 0.1f), w, new Vector3(0.0f, 0.055f, 0.0f), new Vector3(0, 34, 1), s.EndGrain, null, 1, -1);
        },
        ["naegel"] = s =>
        {
            var m = s.Scan("metall_metal_sheet_tlbmdexn", 8f, new Color(2.1f, 2.15f, 2.25f), 1f, 0.35f, false);
            var rnd = new RandomNumberGenerator { Seed = 5 };
            for (int i = 0; i < 13; i++)
            {
                float layer = i < 8 ? 0 : 1;
                var g = s.Group(new Vector3(rnd.RandfRange(-0.04f, 0.04f), 0.0025f + layer * 0.0045f, rnd.RandfRange(-0.035f, 0.035f)),
                    new Vector3(90 + rnd.RandfRange(-3, 3), rnd.RandfRange(0, 180), 0));
                s.Tube(0.0022f, 0.085f, m, Vector3.Zero, default, 10, 1, 1, false, -1, g);
                s.Cyl(0.0003f, 0.012f, m, new Vector3(0, -0.0485f, 0), default, 0.0022f, 10, g);
                s.Cyl(0.0058f, 0.0016f, m, new Vector3(0, 0.0433f, 0), default, -1, 18, g);
            }
        },
        ["blech"] = s =>
        {
            var zink = Paint("8f969b", 0.5f, 0.85f);
            var rost = s.Scan("metall_rusty_painted_metal_sheet_vbzkeis", 3f, new Color(1.7f, 1.7f, 1.7f), 0.3f, -1f, false);
            s.Wave(0.5f, 0.32f, 0.013f, 0.07f, rost, new Vector3(0, 0.014f, 0), new Vector3(0, 14, 0));
            s.Wave(0.5f, 0.32f, 0.013f, 0.07f, zink, new Vector3(0.03f, 0.042f, 0.03f), new Vector3(0, 32, 2), 0.012f);
        },
        ["ziegel"] = s =>
        {
            var m = s.Img("ziegelstein", "ziegelstein_n", 0.9f, 0f, new Color(0.78f, 0.74f, 0.72f), 1.4f);
            var sz = new Vector3(0.24f, 0.071f, 0.115f);
            s.UBox(sz, m, new Vector3(0, 0.0355f, -0.062f), new Vector3(0, 2, 0), null, null, 1, 0.5f);
            s.UBox(sz, m, new Vector3(0.006f, 0.0355f, 0.062f), new Vector3(0, -2, 0), null, null, -1, 0.5f);
            s.UBox(sz, m, new Vector3(0.0f, 0.1075f, 0.0f), new Vector3(0, 80, 0), null, null, 1, -0.5f);
        },
        ["laborbesteck"] = s =>
        {
            s.Erlen(new Vector3(0, 0, 0), 1.1f, "3f9a6a", 0.4f);
            s.Beaker(new Vector3(0.1f, 0, 0.07f), 1f, "c98a2a", 0.55f);
            // Reagenzglasständer aus Holz mit drei Gläsern
            var wd = s.Img("brett", "brett_n", 0.75f);
            var at = new Vector3(-0.09f, 0, -0.07f);
            s.UBox(new Vector3(0.16f, 0.012f, 0.05f), wd, at + new Vector3(0, 0.006f, 0), default, s.EndGrain);
            s.UBox(new Vector3(0.16f, 0.012f, 0.05f), wd, at + new Vector3(0, 0.09f, 0), default, s.EndGrain);
            foreach (var x in new[] { -0.074f, 0.074f }) s.UBox(new Vector3(0.012f, 0.09f, 0.05f), wd, at + new Vector3(x, 0.045f, 0));
            string[] lq = { "c23a3a", "3a6ac2", "d9c23a" };
            for (int i = 0; i < 3; i++) s.TestTube(at + new Vector3(-0.045f + i * 0.045f, 0.02f, 0), 1f, lq[i], i == 1 ? "2a2a2a" : "b5462e");
            // Pipette liegend
            var g = s.Group(new Vector3(0.0f, 0.006f, 0.13f), new Vector3(90, 0, 70));
            s.Tube(0.004f, 0.16f, s.Glass, Vector3.Zero, default, 12, 1, 1, false, -1, g);
            s.Cyl(0.0005f, 0.02f, s.Glass, new Vector3(0, -0.09f, 0), default, 0.004f, 12, g);
            s.Ball(0.009f, Paint("c23a3a", 0.7f), new Vector3(0, 0.088f, 0), new Vector3(1, 1.5f, 1), g);
        },
        ["chemiestation"] = s =>
        {
            var steel = s.BrushedSteel;
            var body = Paint("cfd3d5", 0.5f, 0.15f);
            // Unterschrank mit zwei Türen und Griffen
            s.Box(new Vector3(1.0f, 0.78f, 0.55f), body, new Vector3(0, 0.43f, 0));
            s.Box(new Vector3(1.02f, 0.04f, 0.57f), Paint("1f2427", 0.35f), new Vector3(0, 0.02f, 0));
            foreach (var x in new[] { -0.25f, 0.25f })
            {
                s.Box(new Vector3(0.46f, 0.68f, 0.012f), Paint("d6dadc", 0.45f, 0.3f), new Vector3(x, 0.43f, 0.28f));
                s.Box(new Vector3(0.012f, 0.16f, 0.02f), steel, new Vector3(x - Mathf.Sign(x) * 0.19f, 0.58f, 0.295f));
            }
            s.Decal(0.12f, 0.12f, s.Img("etikett_gefahr", null, 0.5f), new Vector3(-0.25f, 0.52f, 0.2875f));
            // Arbeitsplatte (dunkles Epoxid) mit Rückwand und Regal
            s.Box(new Vector3(1.06f, 0.04f, 0.6f), Paint("2a2e31", 0.3f), new Vector3(0, 0.84f, 0));
            s.Box(new Vector3(1.06f, 0.5f, 0.03f), body, new Vector3(0, 1.11f, -0.285f));
            s.Box(new Vector3(1.0f, 0.02f, 0.14f), steel, new Vector3(0, 1.2f, -0.2f));
            for (int i = 0; i < 6; i++)
            {
                var bx = new Vector3(-0.42f + i * 0.17f, 1.21f, -0.2f);
                s.Tube(0.03f, 0.09f, Clear(i % 2 == 0 ? "6a3a12" : "d8e4ea", i % 2 == 0 ? 0.85f : 0.4f), bx + new Vector3(0, 0.045f, 0), default, 20);
                s.Tube(0.017f, 0.02f, Paint(i % 3 == 0 ? "2a2a2a" : "c23a2a", 0.5f), bx + new Vector3(0, 0.1f, 0), default, 16);
                s.Tube(0.0305f, 0.035f, Paint("efece4", 0.6f), bx + new Vector3(0, 0.045f, 0), default, 20);
            }
            // Stativ mit Rundkolben über Brenner
            var top = new Vector3(0.18f, 0.86f, 0.05f);
            s.Box(new Vector3(0.16f, 0.012f, 0.1f), Paint("2f3235", 0.5f, 0.6f), top + new Vector3(0.05f, 0.006f, -0.06f));
            s.Tube(0.006f, 0.42f, steel, top + new Vector3(0.1f, 0.21f, -0.08f), default, 12);
            s.Box(new Vector3(0.12f, 0.012f, 0.012f), steel, top + new Vector3(0.05f, 0.26f, -0.08f));
            s.Ball(0.06f, s.Glass, top + new Vector3(0, 0.2f, 0), Vector3.One);
            s.Ball(0.055f, Clear("4fa86a", 0.8f), top + new Vector3(0, 0.18f, 0), new Vector3(1, 0.6f, 1));
            s.Tube(0.012f, 0.08f, s.Glass, top + new Vector3(0, 0.29f, 0), default, 16);
            s.Tube(0.006f, 0.3f, s.Glass, top + new Vector3(-0.13f, 0.27f, 0), new Vector3(0, 0, 70), 12);
            s.Tube(0.022f, 0.06f, Paint("2f5d86", 0.4f, 0.5f), top + new Vector3(0, 0.03f, 0), default, 20);
            s.Tube(0.01f, 0.04f, Clear("6fb6ff", 0.55f), top + new Vector3(0, 0.08f, 0), default, 12, 1, 1, false, 0.002f);
            // Kolben und Becher auf der Platte
            s.Erlen(new Vector3(-0.18f, 0.86f, 0.08f), 2.0f, "c23a3a", 0.35f);
            s.Beaker(new Vector3(-0.38f, 0.86f, 0.12f), 1.8f, "d9c23a", 0.5f);
            // Kanister daneben am Boden
            var kb = Paint("2f5d86", 0.5f);
            s.Box(new Vector3(0.22f, 0.32f, 0.14f), kb, new Vector3(0.68f, 0.16f, 0.12f));
            s.Box(new Vector3(0.14f, 0.03f, 0.03f), kb, new Vector3(0.66f, 0.345f, 0.12f));
            s.Tube(0.022f, 0.03f, Paint("d9c23a", 0.5f), new Vector3(0.75f, 0.335f, 0.12f), default, 16);
            s.Decal(0.2f, 0.05f, s.Img("etikett_kanister", null, 0.6f), new Vector3(0.68f, 0.2f, 0.1905f));
            s.Decal(0.07f, 0.07f, s.Img("etikett_gefahr", null, 0.5f), new Vector3(0.68f, 0.11f, 0.1905f));
        },
        ["lagerkiste"] = s =>
        {
            // Holzkiste aus Brettern mit Stahlecken, Deckel mit Scharnieren und Überfalle (für PR #13)
            // QS 6.12.: Deckelfugen laufen oben durch; Bretter mit verschiedenem Maserungsausschnitt (kein Stempel), Nagelköpfe an den Ecken
            var w = s.Img("kistenbrett", "kistenbrett_n", 0.8f, 0f, new Color(0.72f, 0.64f, 0.55f), 1.5f);
            var dunkel = Paint("1c1712", 0.9f);
            var nagel = Paint("5a5c5e", 0.45f, 0.9f);
            float L = 0.8f, D = 0.5f, H = 0.46f, b = 0.115f;
            float[] u = { 0.62f, -0.85f, 0.74f, -0.58f, 0.9f, -0.7f, 0.66f, -0.8f };
            s.Box(new Vector3(L - 0.03f, H - 0.02f, D - 0.03f), dunkel, new Vector3(0, H / 2, 0));   // dunkles Inneres hinter den Fugen
            for (int i = 0; i < 4; i++)
            {
                float y = 0.01f + b / 2 + i * (b + 0.008f);
                s.UBox(new Vector3(L, b, 0.022f), w, new Vector3(0, y, D / 2 - 0.011f), default, s.EndGrain, null, u[i], 1);
                s.UBox(new Vector3(L, b, 0.022f), w, new Vector3(0, y, -D / 2 + 0.011f), default, s.EndGrain, null, u[i + 4], 1);
                s.UBox(new Vector3(D - 0.044f, b, 0.022f), w, new Vector3(L / 2 - 0.011f, y, 0), new Vector3(0, 90, 0), s.EndGrain, null, u[7 - i], 1);
                s.UBox(new Vector3(D - 0.044f, b, 0.022f), w, new Vector3(-L / 2 + 0.011f, y, 0), new Vector3(0, 90, 0), s.EndGrain, null, u[3 - i], 1);
                foreach (var x in new[] { -1f, 1f })
                    foreach (var dy in new[] { -0.025f, 0.025f })
                        s.Cyl(0.006f, 0.003f, nagel, new Vector3(x * (L / 2 - 0.065f), y + dy, D / 2 + 0.0015f), new Vector3(90, 0, 0), -1, 10);
            }
            // Deckel: vier Bretter mit sichtbaren Fugen, darunter dunkle Leiste
            float lw = (D + 0.02f) / 4;
            s.Box(new Vector3(L, 0.012f, D), dunkel, new Vector3(0, H + 0.004f, 0));
            for (int i = 0; i < 4; i++)
                s.UBox(new Vector3(L + 0.02f, 0.024f, lw - 0.012f), w, new Vector3(0, H + 0.022f, -D / 2 - 0.01f + (i + 0.5f) * lw), default, s.EndGrain, null, u[(i * 3) % 8], 1);
            var st = s.Blade;
            foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -1f, 1f })
            {
                s.Box(new Vector3(0.05f, H, 0.004f), st, new Vector3(x * (L / 2 - 0.025f), H / 2 + 0.005f, z * (D / 2 + 0.002f)));
                s.Box(new Vector3(0.004f, H, 0.05f), st, new Vector3(x * (L / 2 + 0.002f), H / 2 + 0.005f, z * (D / 2 - 0.025f)));
            }
            s.Box(new Vector3(0.05f, 0.08f, 0.012f), st, new Vector3(0, H - 0.03f, D / 2 + 0.006f));
            s.Tube(0.012f, 0.012f, Paint("b8955a", 0.35f, 1f), new Vector3(0, H - 0.07f, D / 2 + 0.016f), new Vector3(90, 0, 0), 16);
            foreach (var x in new[] { -0.25f, 0.25f }) s.Box(new Vector3(0.12f, 0.012f, 0.03f), Paint("2a2a2a", 0.5f, 0.7f), new Vector3(x, H + 0.04f, -D / 2 + 0.01f));
        },
    };

    // ---------- Runde 3 (Lord 6.12. 15:12): Brett, Nägel, Blech, Ziegel, Laborbesteck, Chemiestation ----------

    /// <summary>Viereck mit UVs; Reihenfolge wird so gedreht, dass die Vorderseite zu n zeigt (Godot: Vorderseite im Uhrzeigersinn).</summary>
    private static void Quad(SurfaceTool st, Vector3[] c, Vector2[] uv, Vector3 n)
    {
        int[] o = (c[1] - c[0]).Cross(c[2] - c[0]).Dot(n) > 0 ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 };
        foreach (var k in o) { st.SetNormal(n); st.SetUV(uv[k]); st.AddVertex(c[k]); }
    }

    private static Vector2[] QuadUv(float a, float b) => new[] { new Vector2(0, 0), new Vector2(a, 0), new Vector2(a, b), new Vector2(0, b) };

    /// <summary>Quader mit echten UVs: u längs x (Länge), v quer; Stirnseiten (±x) optional eigenes Material.</summary>
    private MeshInstance3D UBox(Vector3 size, Material m, Vector3 pos, Vector3 rot = default, Material ends = null, Node3D p = null, float uRep = 1, float vRep = 1)
    {
        var h = size / 2;
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var sy in new[] { 1f, -1f })
            Quad(st, new[] { new Vector3(-h.X, sy * h.Y, -h.Z), new Vector3(h.X, sy * h.Y, -h.Z), new Vector3(h.X, sy * h.Y, h.Z), new Vector3(-h.X, sy * h.Y, h.Z) }, QuadUv(uRep, vRep), new Vector3(0, sy, 0));
        foreach (var sz in new[] { 1f, -1f })
            Quad(st, new[] { new Vector3(-h.X, h.Y, sz * h.Z), new Vector3(h.X, h.Y, sz * h.Z), new Vector3(h.X, -h.Y, sz * h.Z), new Vector3(-h.X, -h.Y, sz * h.Z) }, QuadUv(uRep, vRep * size.Y / size.Z), new Vector3(0, 0, sz));
        var endC = new[] { 1f, -1f };
        if (ends == null)
            foreach (var sx in endC)
                Quad(st, new[] { new Vector3(sx * h.X, h.Y, -h.Z), new Vector3(sx * h.X, h.Y, h.Z), new Vector3(sx * h.X, -h.Y, h.Z), new Vector3(sx * h.X, -h.Y, -h.Z) }, QuadUv(uRep * size.Z / size.X, vRep * size.Y / size.Z), new Vector3(sx, 0, 0));
        st.GenerateTangents();
        var mi = Add(st.Commit(), m, pos, rot, p);
        if (ends != null)
        {
            var st2 = new SurfaceTool(); st2.Begin(Mesh.PrimitiveType.Triangles);
            float k = Mathf.Max(size.Y, size.Z);
            foreach (var sx in endC)
                Quad(st2, new[] { new Vector3(sx * h.X, h.Y, -h.Z), new Vector3(sx * h.X, h.Y, h.Z), new Vector3(sx * h.X, -h.Y, h.Z), new Vector3(sx * h.X, -h.Y, -h.Z) },
                    new[] { new Vector2(0.5f - h.Z / k, 0.5f - h.Y / k), new Vector2(0.5f + h.Z / k, 0.5f - h.Y / k), new Vector2(0.5f + h.Z / k, 0.5f + h.Y / k), new Vector2(0.5f - h.Z / k, 0.5f + h.Y / k) }, new Vector3(sx, 0, 0));
            st2.GenerateTangents();
            mi.AddChild(new MeshInstance3D { Mesh = st2.Commit(), MaterialOverride = ends });
        }
        return mi;
    }

    /// <summary>Wellblechtafel (Sinuswellen quer zu x), beidseitig, optional leicht durchgebogen.</summary>
    private MeshInstance3D Wave(float len, float wid, float amp, float period, Material m, Vector3 pos, Vector3 rot = default, float bend = 0f)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        int nx = 12, nz = Mathf.CeilToInt(wid / period * 16);
        const float t = 0.0015f;
        Vector3 P(int i, int j, float off)
        {
            float x = -len / 2 + len * i / nx, z = -wid / 2 + wid * j / nz;
            return new Vector3(x, amp * Mathf.Sin(z / period * Mathf.Tau) + bend * 4 * (x / len) * (x / len) + off, z);
        }
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
                foreach (var (off, up) in new[] { (0f, 1f), (-t, -1f) })
                {
                    var c = new[] { P(i, j, off), P(i + 1, j, off), P(i + 1, j + 1, off), P(i, j + 1, off) };
                    var n = (c[1] - c[0]).Cross(c[3] - c[0]).Normalized();
                    if (n.Y * up < 0) n = -n;
                    var uv = new[] { new Vector2(i / (float)nx, j / (float)nz), new Vector2((i + 1) / (float)nx, j / (float)nz), new Vector2((i + 1) / (float)nx, (j + 1) / (float)nz), new Vector2(i / (float)nx, (j + 1) / (float)nz) };
                    Quad(st, c, uv, n);
                }
        st.GenerateNormals();
        st.GenerateTangents();
        return Add(st.Commit(), m, pos, rot);
    }


    /// <summary>Keil aus einem Umriss (Axtkopf): Dicke in z verjüngt sich linear von d0 (bei x0) auf d1 (bei x1).</summary>
    private MeshInstance3D Wedge(Vector2[] outline, float d0, float d1, float x0, float x1, Material m, Vector3 pos, Node3D p = null)
    {
        float Half(Vector2 v) => Mathf.Lerp(d0, d1, Mathf.Clamp((v.X - x0) / (x1 - x0), 0, 1)) / 2;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var tri = Geometry2D.TriangulatePolygon(outline);
        Vector3 V(Vector2 v, float s) => new(v.X, v.Y, s * Half(v));
        for (int i = 0; i < tri.Length; i += 3)
        {
            Vector2 a = outline[tri[i]], b = outline[tri[i + 1]], c = outline[tri[i + 2]];
            if ((b - a).Cross(c - a) < 0) (b, c) = (c, b);
            st.AddVertex(V(a, 1)); st.AddVertex(V(c, 1)); st.AddVertex(V(b, 1));
            st.AddVertex(V(a, -1)); st.AddVertex(V(b, -1)); st.AddVertex(V(c, -1));
        }
        float area = 0; for (int i = 0; i < outline.Length; i++) area += outline[i].Cross(outline[(i + 1) % outline.Length]);
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
            if (area < 0) (a, b) = (b, a);
            st.AddVertex(V(a, -1)); st.AddVertex(V(b, 1)); st.AddVertex(V(b, -1));
            st.AddVertex(V(a, -1)); st.AddVertex(V(a, 1)); st.AddVertex(V(b, 1));
        }
        st.GenerateNormals();
        return Add(st.Commit(), m, pos, default, p);
    }

    private Material Glass => Clear("e4eef2", 0.22f);

    /// <summary>Durchsichtiges Bild (Messskala) auf Glas.</summary>
    private Material ImgAlpha(string tex)
    {
        string key = "imga|" + tex;
        if (_mats.TryGetValue(key, out var m0)) return m0;
        var m = new StandardMaterial3D { AlbedoTexture = STex(tex), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.3f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        _mats[key] = m;
        return m;
    }

    /// <summary>Erlenmeyerkolben mit Flüssigkeit.</summary>
    private void Erlen(Vector3 at, float k, string liquid, float fill = 0.35f)
    {
        float r = 0.05f * k, h = 0.11f * k, rn = 0.014f * k;
        Tube(r, h, Glass, at + new Vector3(0, h / 2, 0), default, 40, 1, 1, false, rn);
        Disc(r, Glass, at + new Vector3(0, 0.001f, 0), new Vector3(180, 0, 0));
        Tube(rn, 0.04f * k, Glass, at + new Vector3(0, h + 0.02f * k, 0), default, 24);
        Tube(rn * 1.25f, 0.006f * k, Glass, at + new Vector3(0, h + 0.04f * k, 0), default, 24);
        if (liquid == null) return;
        float lh = h * fill, lr = r - (r - rn) * fill;
        var lq = Clear(liquid, 0.78f);
        Tube(r * 0.95f, lh, lq, at + new Vector3(0, lh / 2 + 0.002f, 0), default, 40, 1, 1, false, lr * 0.95f);
        Disc(lr * 0.95f, lq, at + new Vector3(0, lh + 0.002f, 0));
    }

    /// <summary>Becherglas mit Messskala zur Kamera.</summary>
    private void Beaker(Vector3 at, float k, string liquid, float fill)
    {
        float r = 0.035f * k, h = 0.085f * k;
        Tube(r, h, Glass, at + new Vector3(0, h / 2, 0), default, 40);
        Disc(r, Glass, at + new Vector3(0, 0.001f, 0), new Vector3(180, 0, 0));
        Tube(r * 1.04f, 0.003f * k, Glass, at + new Vector3(0, h, 0), default, 40);
        var lq = Clear(liquid, 0.75f);
        Tube(r * 0.95f, h * fill, lq, at + new Vector3(0, h * fill / 2 + 0.002f, 0), default, 40);
        Disc(r * 0.95f, lq, at + new Vector3(0, h * fill + 0.002f, 0));
        var d = new Vector3(Mathf.Sin(Mathf.DegToRad(37)), 0, Mathf.Cos(Mathf.DegToRad(37)));
        Decal(r * 0.75f, h * 0.8f, ImgAlpha("skala"), at + new Vector3(0, h * 0.45f, 0) + d * (r * 1.01f), new Vector3(0, 37, 0));
    }

    /// <summary>Reagenzglas mit Stopfen, senkrecht.</summary>
    private void TestTube(Vector3 at, float k, string liquid, string stopper)
    {
        float r = 0.009f * k, h = 0.12f * k;
        Tube(r, h, Glass, at + new Vector3(0, h / 2, 0), default, 20);
        Ball(r, Glass, at, Vector3.One);
        var lq = Clear(liquid, 0.85f);
        Tube(r * 0.9f, h * 0.45f, lq, at + new Vector3(0, h * 0.225f, 0), default, 20);
        Ball(r * 0.9f, lq, at, Vector3.One);
        Tube(r * 1.1f, 0.018f * k, Paint(stopper, 0.8f), at + new Vector3(0, h + 0.004f * k, 0), default, 20, 1, 1, false, r * 1.25f);
        Disc(r * 1.25f, Paint(stopper, 0.8f), at + new Vector3(0, h + 0.013f * k, 0));
    }

    private void Bottle2(string water, float fill, string cap, string label, bool tape)
    {
        var glass = Clear("d4e4ea", 0.32f);
        Tube(0.035f, 0.19f, glass, new Vector3(0, 0.1f, 0), default, 48);
        Disc(0.035f, glass, new Vector3(0, 0.005f, 0), new Vector3(180, 0, 0));
        Tube(0.035f, 0.055f, glass, new Vector3(0, 0.2225f, 0), default, 48, 1, 1, false, 0.0145f);
        Tube(0.0145f, 0.012f, glass, new Vector3(0, 0.256f, 0), default, 32);
        Tube(0.016f, 0.02f, Paint(cap, 0.35f), new Vector3(0, 0.27f, 0), default, 32);
        Disc(0.016f, Paint(cap, 0.35f), new Vector3(0, 0.28f, 0));
        for (int i = 0; i < 4; i++) Tube(0.0352f, 0.003f, Clear("d4e4ea", 0.5f), new Vector3(0, 0.03f + i * 0.04f, 0), default, 48);
        if (water != null)
        {
            float h = 0.185f * fill;
            Tube(0.0335f, h, Clear(water, 0.6f), new Vector3(0, 0.006f + h / 2, 0), default, 48);
            Disc(0.0335f, Clear(water, 0.7f), new Vector3(0, 0.006f + h, 0));
        }
        if (label != null)
        {
            if (tape) Tube(0.0356f, 0.045f, Img(label, null, 0.6f), new Vector3(0, 0.12f, 0), new Vector3(0, -40, 0), 48, 2, 1);
            else Tube(0.0356f, 0.07f, Img(label, null, 0.5f), new Vector3(0, 0.12f, 0), new Vector3(0, -50, 0), 48);
        }
    }
}
