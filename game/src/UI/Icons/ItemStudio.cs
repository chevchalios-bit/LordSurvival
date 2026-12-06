using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using LordSurvival.World;

namespace LordSurvival.UI.Icons;

/// <summary>
/// Bildstudio für Gegenstandsbilder (Master v18 12a, UL-Vorbild: gerenderte Gegenstände statt Strichsymbole).
/// Baut jeden Gegenstand aus eigenen einfachen Modellen mit Fotoscan-Materialien, nimmt ihn in Dreiviertelansicht
/// auf und speichert ein PNG mit durchsichtigem Hintergrund nach assets/ui/items/&lt;id&gt;.png.
/// Aufruf (Forward+, in der Cloud über lavapipe: VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json … --rendering-driver vulkan):
/// godot --path game scenes/ui_itembilder.tscn -- --tex &lt;materialien_1k&gt; [--aus &lt;ordner&gt;] [--nur id,id] [--gross]. Doppelte Auflösung, verkleinert; Blöcke mit Höhenkarte.
/// </summary>
public partial class ItemStudio : Node
{
    private const int Size = 256;
    private bool _gross;
    /// <summary>--formen &lt;mat&gt;: je Blockform aus dem Katalog ein Vorschaubild (assets/ui/formen/&lt;Key&gt;.png, 128 px) fürs Formenmenü.</summary>
    private string _formen;
    private const int FormSize = 128;   // --gross: Nahaufnahme in doppelter Größe (512 px), nicht verkleinert
    private SubViewport _vp;
    private Camera3D _cam;
    private Node3D _root;
    private string _tex = "", _out = "";
    private readonly Dictionary<string, Material> _mats = new();

    public override async void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        var nur = new HashSet<string>();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--tex") _tex = args[i + 1];
            if (args[i] == "--aus") _out = args[i + 1];
            if (args[i] == "--gross") _gross = true;
            if (args[i] == "--formen") _formen = args[i + 1];
            if (args[i] == "--nur") foreach (var s in args[i + 1].Split(',')) nur.Add(s);
        }
        if (_out == "") _out = ProjectSettings.GlobalizePath(_formen != null ? "res://assets/ui/formen" : "res://assets/ui/items");
        Directory.CreateDirectory(_out);

        int px = _formen != null ? FormSize : Size;
        _vp = new SubViewport { Size = new Vector2I(px * 2, px * 2), TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa8X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, OwnWorld3D = true };
        AddChild(_vp);
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.ClearColor,
            Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color("6d7f99"), SkyHorizonColor = new Color("b9c2cc"), GroundBottomColor = new Color("57534d"), GroundHorizonColor = new Color("9a948a") } },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            AmbientLightEnergy = 0.45f,
            SsaoEnabled = true, SsaoRadius = 0.08f, SsaoIntensity = 2.5f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            TonemapExposure = 0.85f,
        };
        _vp.AddChild(new WorldEnvironment { Environment = env });
        _vp.AddChild(Light(new Vector3(-48, -40, 0), new Color("fff3e2"), 2.1f, true));   // Hauptlicht oben links
        _vp.AddChild(Light(new Vector3(-10, 130, 0), new Color("9fb4d0"), 0.3f, false));  // Fülllicht rechts
        _vp.AddChild(Light(new Vector3(25, 195, 0), new Color("dfe8ff"), 1.1f, false));    // Kante hinten
        _cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Near = 0.01f, Far = 50f };
        _vp.AddChild(_cam);

        ApplyDetail();
        var ids = new List<string>(Models.Keys);
        if (_formen != null) { ids.Clear(); foreach (var k in Blocks.Keys) ids.Add($"bau_{_formen}_{k}"); }
        foreach (var m in System.Linq.Enumerable.Append(System.Linq.Enumerable.Take(Blocks.Keys, Blocks.LegacyCount), "satz")) foreach (var mat in BlockMats.Keys) ids.Add($"bau_{mat}_{m}");
        int n = 0;
        foreach (var id in ids)
        {
            if (nur.Count > 0 && !nur.Contains(id)) continue;
            _root = new Node3D();
            _vp.AddChild(_root);
            if (id.StartsWith("bau_")) BuildBlock(id); else Models[id](this);
            if (_formen != null)   // fester Würfelrahmen: Größen bleiben vergleichbar (Platte wirkt dünn, nicht bildfüllend)
                Add(new BoxMesh { Size = Vector3.One }, new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0, 0, 0, 0), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }, Vector3.Zero).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            Frame(id);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var img = _vp.GetTexture().GetImage();
            if (!_gross && _formen == null) img.Resize(Size, Size, Image.Interpolation.Lanczos);   // doppelt aufgenommen, verkleinert: saubere Kanten wie im Vorbild
            if (_formen != null && !_gross) img.Resize(FormSize, FormSize, Image.Interpolation.Lanczos);
            img.SavePng(Path.Combine(_out, (_formen != null ? id[($"bau_{_formen}_").Length..] : id) + ".png"));
            _root.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            n++;
        }
        GD.Print($"Bildstudio: {n} Bilder nach {_out}");
        GetTree().Quit();
    }

    private static DirectionalLight3D Light(Vector3 rotDeg, Color c, float e, bool shadow) =>
        new() { RotationDegrees = rotDeg, LightColor = c, LightEnergy = e, ShadowEnabled = shadow, ShadowBlur = 1.5f };

    /// <summary>Kamera so setzen, dass der Gegenstand das Bild füllt (Dreiviertelansicht von vorn rechts oben, rechtwinklige Projektion).</summary>
    private void Frame(string id)
    {
        var dir = new Vector3(0.95f, 0.75f, 1.25f).Normalized();
        var basis = Basis.LookingAt(-dir, Vector3.Up);
        Vector3 right = basis.X, up = basis.Y;
        float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
        var center = Vector3.Zero; int n = 0;
        foreach (var mi in Meshes(_root))
        {
            var a = mi.GetAabb();
            for (int i = 0; i < 8; i++)
            {
                var p = mi.GlobalTransform * a.GetEndpoint(i);
                float px = p.Dot(right), py = p.Dot(up);
                x0 = Mathf.Min(x0, px); x1 = Mathf.Max(x1, px); y0 = Mathf.Min(y0, py); y1 = Mathf.Max(y1, py);
                center += p; n++;
            }
        }
        center /= Mathf.Max(1, n);
        float cx = (x0 + x1) / 2, cy = (y0 + y1) / 2;
        float depth = center.Dot(dir);
        var c = right * cx + up * cy + dir * depth;
        _cam.Size = Mathf.Max(x1 - x0, y1 - y0) * 1.06f;
        _cam.Transform = new Transform3D(basis, c + dir * 10f);
    }

    private static IEnumerable<MeshInstance3D> Meshes(Node n)
    {
        foreach (var ch in n.GetChildren())
        {
            if (ch is MeshInstance3D mi) yield return mi;
            foreach (var x in Meshes(ch)) yield return x;
        }
    }

    // ---------- Materialien ----------

    /// <summary>Fotoscan-Material aus materialien_1k (albedo/normal_gl/orm), dreiseitig projiziert.</summary>
    private Material Scan(string name, float scale, Color? tint = null, float metal = 0f, float rough = -1f, bool orm = true, bool tri = true, bool relief = false)
    {
        string key = $"{name}|{scale}|{tint}|{metal}|{rough}|{orm}|{tri}|{relief}";
        if (_mats.TryGetValue(key, out var m0)) return m0;
        var m = new OrmMaterial3D { Uv1Triplanar = tri, Uv1Scale = Vector3.One * scale, Uv1TriplanarSharpness = 4f };
        string dir = Path.Combine(_tex, name);
        var al = Tex(Path.Combine(dir, "albedo.jpg"));
        if (al != null) m.AlbedoTexture = al;
        m.AlbedoColor = tint ?? Colors.White;
        var nm = Tex(Path.Combine(dir, "normal_gl.jpg"));
        if (nm != null) { m.NormalEnabled = true; m.NormalTexture = nm; m.NormalScale = 1.8f; }
        var ormTex = orm ? Tex(Path.Combine(dir, "orm.jpg")) : null;
        // manche Scans haben eine sehr dunkle AO-Karte: dann ohne ORM (sonst wird die Fläche in Forward+ schwarz)
        if (ormTex != null && ormTex.GetImage() is { } oi)
        {
            float ao = 0; int n = 0;
            for (int y = 0; y < oi.GetHeight(); y += oi.GetHeight() / 16) for (int x = 0; x < oi.GetWidth(); x += oi.GetWidth() / 16) { ao += oi.GetPixel(x, y).R; n++; }
            if (ao / n < 0.35f) ormTex = null;
        }
        if (orm && ormTex != null) m.OrmTexture = ormTex;
        // Blöcke mit eigenen UVs: Höhenkarte als Relief (wie die Blockbilder im Vorbild)
        var hm = relief ? Tex(Path.Combine(dir, "hoehe.jpg")) : null;
        if (hm != null) { m.HeightmapEnabled = true; m.HeightmapTexture = hm; m.HeightmapScale = 7f; m.HeightmapDeepParallax = true; m.HeightmapMinLayers = 16; m.HeightmapMaxLayers = 48; }
        m.Metallic = metal;
        if (rough >= 0) m.Roughness = rough;
        _mats[key] = m;
        return m;
    }

    private static Texture2D Tex(string path)
    {
        if (!File.Exists(path)) return null;
        var img = Image.LoadFromFile(path);
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }

    private static Material Paint(string hex, float rough = 0.6f, float metal = 0f) =>
        new StandardMaterial3D { AlbedoColor = new Color(hex), Roughness = rough, Metallic = metal };

    private static Material Clear(string hex, float alpha)
    {
        var c = new Color(hex) { A = alpha };
        return new StandardMaterial3D { AlbedoColor = c, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.08f, Metallic = 0.1f, CullMode = BaseMaterial3D.CullModeEnum.Back };
    }

    // häufige Materialien
    private Material Wood => Scan("holz_wood_planks_throbglfw", 4f);
    private Material WoodRaw => Scan("holz_dirty_wooden_planks_slxoejhp", 5f, new Color("c9a27a"));
    private Material Steel => Paint("c3c8cd", 0.3f, 1f);
    private Material Rust => Scan("metall_rusty_metal_sheet_tj4neinbw", 3f, null, 0.4f);
    private Material Forged => Scan("metall_forged_metal_tgtldcqaw", 9f, new Color(1.1f, 1.12f, 1.15f), 0.9f, 0.5f, false);
    private Material Card => Scan("sonstiges_raw_cardboard_scskrwf0", 3f);
    private Material Paper => Scan("sonstiges_raw_cardboard_scskrwf0", 2f, new Color("f3e6c6"));
    private Material Rock => Scan("beton_concrete_damaged_ogiqr0", 4f, new Color("a8a49c"));
    private Material Mud => Scan("schlamm_brown_mud_rocks_01", 3f);
    private Material Concrete => Scan("beton_raw_concrete_rlmuvjp0", 3f);

    // ---------- Bausteine ----------

    private MeshInstance3D Add(Mesh mesh, Material m, Vector3 pos, Vector3 rotDeg = default, Node3D parent = null)
    {
        var mi = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = pos, RotationDegrees = rotDeg };
        (parent ?? _root).AddChild(mi);
        return mi;
    }

    private MeshInstance3D Box(Vector3 size, Material m, Vector3 pos, Vector3 rot = default, Node3D p = null) => Add(new BoxMesh { Size = size }, m, pos, rot, p);

    private MeshInstance3D Cyl(float r, float h, Material m, Vector3 pos, Vector3 rot = default, float rTop = -1, int seg = 32, Node3D p = null) =>
        Add(new CylinderMesh { BottomRadius = r, TopRadius = rTop < 0 ? r : rTop, Height = h, RadialSegments = seg, Rings = 1 }, m, pos, rot, p);

    private MeshInstance3D Ball(float r, Material m, Vector3 pos, Vector3 scale, Node3D p = null)
    {
        var mi = Add(new SphereMesh { Radius = r, Height = 2 * r, RadialSegments = 24, Rings = 12 }, m, pos, default, p);
        mi.Scale = scale;
        return mi;
    }

    /// <summary>Unregelmäßiger Klumpen (Stein, Kohle, Lehm): Kugel mit Rauschen verbeult.</summary>
    private MeshInstance3D Lump(float r, Material m, Vector3 pos, int seed, float amount = 0.28f, Vector3? scale = null, Node3D p = null)
    {
        var sm = new SphereMesh { Radius = r, Height = 2 * r, RadialSegments = 14, Rings = 8 };
        var a = sm.GetMeshArrays();
        var v = (Vector3[])a[(int)Mesh.ArrayType.Vertex];
        var noise = new FastNoiseLite { Seed = seed, Frequency = 2.2f / r * 0.1f, NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular };
        var noise2 = new FastNoiseLite { Seed = seed + 7, Frequency = 0.9f / r * 0.1f };
        for (int i = 0; i < v.Length; i++)
        {
            var p0 = v[i] * 10f;
            float k = 1f + amount * (noise.GetNoise3Dv(p0) * 0.6f + noise2.GetNoise3Dv(p0));
            v[i] *= k;
        }
        var st = new SurfaceTool();
        var mesh = new ArrayMesh();
        a[(int)Mesh.ArrayType.Vertex] = v;
        a[(int)Mesh.ArrayType.Normal] = default;
        a[(int)Mesh.ArrayType.Tangent] = default;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        st.CreateFrom(mesh, 0);
        st.GenerateNormals();
        st.GenerateTangents();
        var mi = Add(st.Commit(), m, pos, default, p);
        if (scale.HasValue) mi.Scale = scale.Value;
        return mi;
    }

    /// <summary>Flache Form aus einem Umriss (Klinge, Axtkopf, Pistole), in z ausgestreckt.</summary>
    private MeshInstance3D Extrude(Vector2[] outline, float depth, Material m, Vector3 pos, Vector3 rot = default, float bevelTo = 1f, Node3D p = null)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var tri = Geometry2D.TriangulatePolygon(outline);
        float z0 = -depth / 2, z1 = depth / 2;
        // Vorder- und Rückseite (Rückseite gegen den Uhrzeigersinn)
        for (int i = 0; i < tri.Length; i += 3)
        {
            Vector2 a = outline[tri[i]], b = outline[tri[i + 1]], c = outline[tri[i + 2]];
            if ((b - a).Cross(c - a) < 0) (b, c) = (c, b);
            st.AddVertex(new Vector3(a.X, a.Y, z1)); st.AddVertex(new Vector3(c.X, c.Y, z1)); st.AddVertex(new Vector3(b.X, b.Y, z1));
            st.AddVertex(new Vector3(a.X, a.Y, z0)); st.AddVertex(new Vector3(b.X, b.Y, z0)); st.AddVertex(new Vector3(c.X, c.Y, z0));
        }
        float area = 0; for (int i = 0; i < outline.Length; i++) area += outline[i].Cross(outline[(i + 1) % outline.Length]);
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
            if (area < 0) (a, b) = (b, a);
            var A0 = new Vector3(a.X, a.Y, z0); var A1 = new Vector3(a.X, a.Y, z1);
            var B0 = new Vector3(b.X, b.Y, z0); var B1 = new Vector3(b.X, b.Y, z1);
            st.AddVertex(A0); st.AddVertex(B1); st.AddVertex(B0);
            st.AddVertex(A0); st.AddVertex(A1); st.AddVertex(B1);
        }
        st.GenerateNormals();
        return Add(st.Commit(), m, pos, rot, p);
    }

    private Node3D Group(Vector3 pos, Vector3 rotDeg)
    {
        var g = new Node3D { Position = pos, RotationDegrees = rotDeg };
        _root.AddChild(g);
        return g;
    }

    /// <summary>Langes Werkzeug schräg wie im Vorbild; dicker und etwas kürzer, damit es das Fach füllt und lesbar bleibt.</summary>
    private Node3D Tool(bool flat = false)
    {
        var g = Group(Vector3.Zero, new Vector3(0, 0, -45));
        g.Scale = flat ? new Vector3(1.0f, 0.85f, 1.6f) : new Vector3(1.5f, 0.82f, 1.5f);
        return g;
    }

    private static Vector2[] P(params float[] xy)
    {
        var o = new Vector2[xy.Length / 2];
        for (int i = 0; i < o.Length; i++) o[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
        return o;
    }

    // ---------- Blöcke ----------

    private static readonly Dictionary<string, (string scan, float metal, string tint)> BlockMats = new()
    {
        ["holz"] = ("holz_flaked_wood_planks_tg2ldb2bw", 0f, "ffffff"),
        ["blech"] = ("metall_dirty_corrugated_metal_sheet_vcenefcew", 0.2f, "a9aba8"),
        ["beton"] = ("beton_raw_concrete_rlmuvjp0", 0f, "ffffff"),
        ["ziegel"] = ("ziegel_rough_brick_wall_vh2pddg", 0f, "ffffff"),
        ["putz"] = ("putz_cracked_wall_plaster_ti2ifacfw", 0f, "d6d0c4"),
        ["stahl"] = ("metall_metal_sheet_tlbmdexn", 0.15f, "c4c8ce"),
        ["stahlbeton"] = ("beton_precast_concrete_wall_vdqhbg0", 0f, "ffffff"),
    };

    private void BuildBlock(string id)
    {
        var parts = id.Split('_');
        string mat = parts[1], shape = string.Join("_", parts[2..]);
        int sh = Array.IndexOf(Blocks.Keys, shape);
        if (sh < 0) sh = shape == "boden" ? 1 : shape == "wand" ? 2 : 0;
        var (scan, metal, tint) = BlockMats.GetValueOrDefault(mat, BlockMats["holz"]);
        var mb = new MeshBuilder();
        Blocks.Mesh(mb, sh, new Vector3(-0.5f, -0.5f, -0.5f), 0, Colors.White);
        // UVs je Fläche nach Hauptachse (1 m = 0,75 Kachel wie im Spiel), damit Normal- und Höhenkarte als Relief wirken
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < mb.V.Count; i++)
        {
            var v = mb.V[i]; var n = mb.N[i]; var a = n.Abs();
            var uv = a.X >= a.Y && a.X >= a.Z ? new Vector2(v.Z * Mathf.Sign(n.X), -v.Y) : a.Y >= a.Z ? new Vector2(v.X, v.Z * Mathf.Sign(n.Y)) : new Vector2(-v.X * Mathf.Sign(n.Z), -v.Y);
            st.SetNormal(n); st.SetUV(uv * 0.75f); st.AddVertex(v);
        }
        st.GenerateTangents();
        var m = Scan(scan, 1f, new Color(tint) * (mat == "stahl" ? 3.4f : 1f), mat == "stahl" ? 0.8f : metal, mat == "stahl" ? 0.4f : -1f, mat != "stahl", false, true);
        Add(st.Commit(), m, Vector3.Zero, new Vector3(0, 180, 0));
    }

    // ---------- Gegenstände ----------

    private static readonly Dictionary<string, Action<ItemStudio>> Models = new()
    {
        ["konserve"] = s =>
        {
            s.Cyl(0.042f, 0.11f, s.Steel, new Vector3(0, 0.055f, 0));
            s.Cyl(0.0425f, 0.075f, Paint("b8432e", 0.7f), new Vector3(0, 0.055f, 0));
            s.Cyl(0.0428f, 0.022f, Paint("e9dcc0", 0.7f), new Vector3(0, 0.06f, 0));
            s.Cyl(0.04f, 0.004f, s.Forged, new Vector3(0, 0.111f, 0));
        },
        ["wasser"] = s => s.Bottle("7cc4ee", 0.8f, "2d6fb0", true, "2d6fb0"),
        ["brunnenwasser"] = s => s.Bottle("b9a874", 0.8f, "6b6f73", true, "8a7a52"),
        ["teichwasser"] = s => s.Bottle("7d8f45", 0.8f, "6b6f73", true, "5a6a3a"),
        ["leere_flasche"] = s => s.Bottle(null, 0f, "6b6f73", false),
        ["verband"] = s =>
        {
            var cloth = Paint("ece7dc", 0.95f);
            s.Cyl(0.035f, 0.06f, cloth, new Vector3(0, 0.035f, 0), new Vector3(90, 0, 0));
            s.Cyl(0.012f, 0.0605f, Paint("c9c2b2", 0.9f), new Vector3(0, 0.035f, 0), new Vector3(90, 0, 0));
            s.Box(new Vector3(0.06f, 0.003f, 0.058f), cloth, new Vector3(0.05f, 0.0015f, 0));
            s.Box(new Vector3(0.012f, 0.0035f, 0.058f), Paint("b8432e", 0.8f), new Vector3(0.07f, 0.002f, 0));
        },
        ["schiene"] = s =>
        {
            s.Box(new Vector3(0.04f, 0.012f, 0.3f), s.WoodRaw, new Vector3(-0.025f, 0.006f, 0));
            s.Box(new Vector3(0.04f, 0.012f, 0.3f), s.WoodRaw, new Vector3(0.025f, 0.006f, 0.01f));
            foreach (var z in new[] { -0.09f, 0.0f, 0.09f })
                s.Box(new Vector3(0.1f, 0.018f, 0.035f), Paint("e4ddcd", 0.95f), new Vector3(0, 0.009f, z));
        },
        ["stoff"] = s =>
        {
            string[] c = { "6c7a5a", "8a5a46", "51627a" };
            for (int i = 0; i < 3; i++)
                s.Box(new Vector3(0.22f - i * 0.01f, 0.03f, 0.16f - i * 0.006f), Paint(c[i], 0.95f), new Vector3(i * 0.006f, 0.015f + i * 0.031f, -i * 0.005f), new Vector3(0, i * 6 - 4, 0));
        },
        ["schrott"] = s =>
        {
            s.Box(new Vector3(0.24f, 0.012f, 0.14f), s.Rust, new Vector3(0, 0.03f, 0), new Vector3(8, 20, 12));
            s.Box(new Vector3(0.16f, 0.06f, 0.06f), s.Rust, new Vector3(0.05f, 0.04f, 0.05f), new Vector3(0, -30, 0));
            s.Cyl(0.02f, 0.22f, s.Scan("metall_rusty_painted_metal_sheet_vbzkeis", 3f), new Vector3(-0.03f, 0.06f, 0.02f), new Vector3(70, 40, 0));
            s.Box(new Vector3(0.1f, 0.01f, 0.1f), s.Scan("metall_rusty_green_metal_sheet_tj3rdiobw", 3f), new Vector3(-0.06f, 0.09f, -0.03f), new Vector3(30, 10, -20));
        },
        ["holz"] = s =>
        {
            var bark = s.Scan("holz_dirty_wooden_planks_slxoejhp", 6f, new Color("6b5440"));
            var cut = s.Scan("holz_wood_planks_throbglfw", 6f, new Color("e0b98a"));
            (float x, float y)[] at = { (-0.055f, 0.05f), (0.055f, 0.05f), (0, 0.135f) };
            foreach (var (x, y) in at)
            {
                s.Cyl(0.05f, 0.42f, bark, new Vector3(x, y, 0), new Vector3(90, 0, 0), -1, 10);
                s.Cyl(0.047f, 0.422f, cut, new Vector3(x, y, 0), new Vector3(90, 0, 0), -1, 10);
            }
        },
        ["rohr"] = s =>
        {
            var g = s.Tool();
            s.Cyl(0.016f, 0.7f, s.Scan("metall_rusty_metal_sheet_tkdicbgew", 6f, new Color(1.5f, 1.5f, 1.5f), 0.1f), new Vector3(0, 0, 0), default, -1, 20, g);
            s.Cyl(0.018f, 0.18f, Paint("2a2a2a", 0.9f), new Vector3(0, -0.24f, 0), default, -1, 20, g);
        },
        ["vorschlaghammer"] = s =>
        {
            var g = s.Tool();
            s.Cyl(0.017f, 0.8f, s.Wood, new Vector3(0, -0.05f, 0), default, 0.02f, 16, g);
            s.Box(new Vector3(0.22f, 0.075f, 0.075f), s.Forged, new Vector3(0, 0.37f, 0), default, g);
            s.Box(new Vector3(0.02f, 0.08f, 0.08f), Paint("3b3b3b", 0.4f, 0.9f), new Vector3(0.11f, 0.37f, 0), default, g);
        },
        ["spitzhacke"] = s =>
        {
            var g = s.Tool(true);
            s.Cyl(0.017f, 0.78f, s.Wood, new Vector3(0, -0.05f, 0), default, 0.021f, 16, g);
            s.Extrude(P(-0.3f, 0.0f, -0.12f, 0.06f, 0.12f, 0.06f, 0.3f, 0.0f, 0.12f, 0.025f, 0f, 0.015f, -0.12f, 0.025f), 0.04f, s.Forged, new Vector3(0, 0.33f, 0), default, 1, g);
        },
        ["axt"] = s =>
        {
            var g = s.Tool();
            s.Cyl(0.016f, 0.62f, s.Wood, new Vector3(0, -0.04f, 0), default, 0.02f, 16, g);
            s.Extrude(P(-0.04f, -0.03f, 0.04f, -0.03f, 0.06f, -0.06f, 0.15f, -0.09f, 0.16f, 0.06f, 0.07f, 0.045f, 0.04f, 0.03f, -0.04f, 0.03f), 0.03f, s.Forged, new Vector3(0, 0.25f, 0), default, 1, g);
            s.Box(new Vector3(0.006f, 0.15f, 0.031f), Paint("d8dde2", 0.2f, 0.95f), new Vector3(0.158f, 0.235f, 0), default, g);
        },
        ["schaufel"] = s =>
        {
            var g = s.Tool();
            s.Cyl(0.016f, 0.7f, s.Wood, new Vector3(0, 0.1f, 0), default, -1, 16, g);
            s.Box(new Vector3(0.12f, 0.02f, 0.02f), s.Wood, new Vector3(0, 0.46f, 0), default, g);
            s.Extrude(P(-0.11f, 0f, 0.11f, 0f, 0.1f, -0.2f, 0f, -0.28f, -0.1f, -0.2f), 0.012f, s.Rust, new Vector3(0, -0.25f, 0), new Vector3(-12, 0, 0), 1, g);
            s.Cyl(0.024f, 0.07f, s.Steel, new Vector3(0, -0.23f, 0), default, 0.017f, 16, g);
        },
        ["sicherung"] = s =>
        {
            s.Cyl(0.012f, 0.05f, Paint("e8e2d4", 0.3f), new Vector3(0, 0.025f, 0), new Vector3(0, 0, 90));
            s.Cyl(0.0125f, 0.01f, Paint("b08d4a", 0.3f, 0.9f), new Vector3(0.026f, 0.025f, 0), new Vector3(0, 0, 90));
            s.Cyl(0.0125f, 0.01f, Paint("b08d4a", 0.3f, 0.9f), new Vector3(-0.026f, 0.025f, 0), new Vector3(0, 0, 90));
            s.Box(new Vector3(0.018f, 0.001f, 0.008f), Paint("c23a2a"), new Vector3(0, 0.0375f, 0));
        },
        ["schatzkarte"] = s =>
        {
            s.Box(new Vector3(0.3f, 0.003f, 0.22f), s.Paper, new Vector3(0, 0.0015f, 0), new Vector3(0, 8, 0));
            s.Cyl(0.02f, 0.22f, s.Paper, new Vector3(-0.15f, 0.02f, 0), new Vector3(90, 8, 0));
            s.Box(new Vector3(0.05f, 0.004f, 0.008f), Paint("a2271c"), new Vector3(0.05f, 0.004f, 0.02f), new Vector3(0, 53, 0));
            s.Box(new Vector3(0.05f, 0.004f, 0.008f), Paint("a2271c"), new Vector3(0.05f, 0.004f, 0.02f), new Vector3(0, -37, 0));
            s.Box(new Vector3(0.16f, 0.0035f, 0.004f), Paint("5d4a32"), new Vector3(-0.02f, 0.004f, -0.04f), new Vector3(0, 20, 0));
        },
        ["antibiotika"] = s =>
        {
            s.Cyl(0.03f, 0.08f, Clear("d97a1e", 0.85f), new Vector3(0, 0.04f, 0));
            s.Cyl(0.0315f, 0.025f, Paint("f2f0ea", 0.4f), new Vector3(0, 0.092f, 0));
            s.Cyl(0.0305f, 0.035f, Paint("f2f0ea", 0.8f), new Vector3(0, 0.038f, 0));
            s.Box(new Vector3(0.025f, 0.012f, 0.002f), Paint("3a7a3a"), new Vector3(0, 0.04f, 0.031f));
        },
        ["forschungsakte"] = s =>
        {
            s.Box(new Vector3(0.23f, 0.004f, 0.31f), Paint("c8b07a", 0.85f), new Vector3(0, 0.002f, 0));
            s.Box(new Vector3(0.21f, 0.012f, 0.29f), Paint("eeeae0", 0.9f), new Vector3(0.004f, 0.009f, 0.004f), new Vector3(0, 2, 0));
            s.Box(new Vector3(0.23f, 0.004f, 0.31f), Paint("b89a5e", 0.85f), new Vector3(0, 0.017f, 0), new Vector3(0, -3, 0));
            s.Box(new Vector3(0.1f, 0.0045f, 0.04f), Paint("a2271c"), new Vector3(0.02f, 0.018f, -0.06f), new Vector3(0, -3, 0));
        },
        ["laborbesteck"] = s =>
        {
            s.Flask(Vector3.Zero, "6fb6c6");
            for (int i = 0; i < 3; i++)
            {
                var x = 0.09f + i * 0.03f;
                s.Cyl(0.011f, 0.13f, Clear("dfe8ec", 0.35f), new Vector3(x, 0.065f, -0.04f));
                s.Cyl(0.0095f, 0.05f, Paint(i == 1 ? "c94c3c" : "4e9a62", 0.3f), new Vector3(x, 0.026f, -0.04f));
            }
            s.Box(new Vector3(0.12f, 0.02f, 0.04f), Paint("6b5a48", 0.8f), new Vector3(0.12f, 0.01f, -0.04f));
        },
        ["auftragsgut"] = s =>
        {
            s.Box(new Vector3(0.36f, 0.26f, 0.28f), s.Card, new Vector3(0, 0.13f, 0));
            s.Box(new Vector3(0.362f, 0.262f, 0.06f), Paint("c9b98f", 0.5f), new Vector3(0, 0.13f, 0));
            s.Box(new Vector3(0.1f, 0.003f, 0.07f), Paint("f2efe6", 0.7f), new Vector3(0.09f, 0.262f, 0.08f));
        },
        ["marken"] = s =>
        {
            var brass = Paint("b8913e", 0.35f, 0.9f);
            for (int i = 0; i < 6; i++) s.Cyl(0.03f, 0.006f, brass, new Vector3(i * 0.002f, 0.003f + i * 0.0065f, 0), default, -1, 28);
            s.Cyl(0.03f, 0.006f, brass, new Vector3(0.06f, 0.008f, 0.02f), new Vector3(0, 0, 10), -1, 28);
            s.Cyl(0.012f, 0.0062f, Paint("8a6a2a", 0.5f, 0.9f), new Vector3(0.06f, 0.0085f, 0.02f), new Vector3(0, 0, 10), -1, 6);
        },
        ["keule"] = s =>
        {
            var g = s.Tool();
            s.Cyl(0.02f, 0.65f, s.Scan("holz_wooden_planks_ucojdhhcw", 5f, new Color("a8825a")), Vector3.Zero, default, 0.05f, 14, g);
            s.Cyl(0.023f, 0.14f, Paint("3c3026", 0.95f), new Vector3(0, -0.24f, 0), default, -1, 14, g);
        },
        ["machete"] = s =>
        {
            var g = s.Tool(true);
            s.Extrude(P(-0.022f, 0f, 0.022f, 0f, 0.03f, 0.36f, 0.0f, 0.44f, -0.035f, 0.38f), 0.005f, s.Steel, new Vector3(0, 0.02f, 0), default, 1, g);
            s.Box(new Vector3(0.036f, 0.13f, 0.024f), Paint("2b2622", 0.8f), new Vector3(0, -0.06f, 0), default, g);
            s.Box(new Vector3(0.05f, 0.012f, 0.026f), Paint("3b3b3b", 0.4f, 0.9f), new Vector3(0, 0.006f, 0), default, g);
        },
        ["naegel"] = s =>
        {
            var m = Paint("9aa0a6", 0.35f, 0.95f);
            for (int i = 0; i < 6; i++)
            {
                var g = s.Group(new Vector3((i % 3) * 0.025f - 0.025f, 0.006f + (i / 3) * 0.01f, (i / 3) * 0.02f - 0.01f), new Vector3(90, i * 17 - 40, 0));
                s.Cyl(0.0025f, 0.1f, m, Vector3.Zero, default, -1, 8, g);
                s.Cyl(0.007f, 0.003f, m, new Vector3(0, 0.05f, 0), default, -1, 12, g);
            }
        },
        ["brett"] = s =>
        {
            s.Box(new Vector3(0.6f, 0.024f, 0.12f), s.Scan("holz_wood_planks_throbglfw", 2.5f, new Color("e6c8a0")), new Vector3(0, 0.012f, 0), new Vector3(0, 30, 0));
            s.Box(new Vector3(0.6f, 0.024f, 0.12f), s.Scan("holz_wood_planks_throbglfw", 2.5f, new Color("e6c8a0")), new Vector3(0.02f, 0.036f, 0.03f), new Vector3(0, 26, 0));
        },
        ["blech"] = s => s.Box(new Vector3(0.45f, 0.012f, 0.3f), s.Scan("metall_dirty_corrugated_metal_sheet_vcenefcew", 2.5f, new Color("a9aba8"), 0.2f), new Vector3(0, 0.006f, 0), new Vector3(0, 20, 0)),
        ["holzkohle"] = s =>
        {
            var m = s.Scan("metall_forged_metal_tgtldcqaw", 5f, new Color("2a2624"), 0f, 0.9f);
            s.Lump(0.045f, m, new Vector3(0, 0.035f, 0), 1, 0.3f, new Vector3(1.4f, 0.8f, 1f));
            s.Lump(0.035f, m, new Vector3(0.06f, 0.028f, 0.03f), 2, 0.3f, new Vector3(1.2f, 0.8f, 1f));
            s.Lump(0.03f, m, new Vector3(-0.05f, 0.025f, 0.04f), 3, 0.3f, new Vector3(1.3f, 0.8f, 1f));
        },
        ["eintopf"] = s =>
        {
            s.Cyl(0.05f, 0.06f, Paint("2f4a5c", 0.35f), new Vector3(0, 0.03f, 0), default, 0.085f, 32);
            s.Cyl(0.087f, 0.006f, Paint("e9e6de", 0.4f), new Vector3(0, 0.061f, 0), default, -1, 32);
            s.Cyl(0.08f, 0.006f, Paint("6e3c1c", 0.45f), new Vector3(0, 0.059f, 0), default, -1, 32);
            for (int i = 0; i < 5; i++) s.Lump(0.012f, Paint(i % 2 == 0 ? "c98a3a" : "7a8a3a", 0.6f), new Vector3(Mathf.Cos(i * 1.3f) * 0.04f, 0.058f, Mathf.Sin(i * 1.3f) * 0.04f), i, 0.2f);
        },
        ["lagerfeuer"] = s =>
        {
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.Tau;
                s.Lump(0.06f, s.Rock, new Vector3(Mathf.Cos(a) * 0.3f, 0.04f, Mathf.Sin(a) * 0.3f), i + 3, 0.3f, new Vector3(1.2f, 0.8f, 1f));
            }
            var bark = s.Scan("holz_dirty_wooden_planks_slxoejhp", 6f, new Color("6b5440"));
            for (int i = 0; i < 4; i++)
                s.Cyl(0.03f, 0.42f, bark, new Vector3(0, 0.1f, 0), new Vector3(0, i * 45, 55), -1, 10);
            s.Cyl(0.18f, 0.02f, s.Scan("metall_forged_metal_tgtldcqaw", 5f, new Color("1e1b19"), 0f, 0.95f), new Vector3(0, 0.01f, 0));
        },
        ["werkbank"] = s =>
        {
            s.Box(new Vector3(1.2f, 0.06f, 0.6f), s.Scan("holz_wooden_planks_tiynbcjbw", 1.5f), new Vector3(0, 0.85f, 0));
            foreach (var x in new[] { -0.55f, 0.55f }) foreach (var z in new[] { -0.25f, 0.25f })
                s.Box(new Vector3(0.07f, 0.82f, 0.07f), s.WoodRaw, new Vector3(x, 0.41f, z));
            s.Box(new Vector3(1.1f, 0.03f, 0.5f), s.WoodRaw, new Vector3(0, 0.25f, 0));
            s.Box(new Vector3(0.16f, 0.1f, 0.12f), Paint("3d5f7a", 0.5f, 0.6f), new Vector3(0.45f, 0.93f, 0.22f));
            s.Box(new Vector3(0.3f, 0.12f, 0.16f), Paint("a5352a", 0.5f, 0.4f), new Vector3(-0.3f, 0.94f, -0.1f));
            s.Box(new Vector3(0.6f, 0.5f, 0.03f), s.Scan("holz_wooden_planks_ucojdhhcw", 2f), new Vector3(0, 1.15f, -0.28f));
        },
        ["schmiede"] = s =>
        {
            var m = s.Forged;
            s.Box(new Vector3(0.22f, 0.3f, 0.18f), m, new Vector3(0, 0.15f, 0));
            s.Box(new Vector3(0.34f, 0.06f, 0.26f), m, new Vector3(0, 0.03f, 0));
            s.Box(new Vector3(0.5f, 0.12f, 0.2f), m, new Vector3(0.03f, 0.36f, 0));
            s.Extrude(P(0.28f, 0.06f, 0.5f, 0.02f, 0.28f, -0.06f), 0.12f, m, new Vector3(0, 0.36f, 0), new Vector3(0, 0, 0));
            s.Box(new Vector3(0.6f, 0.5f, 0.4f), s.Rock, new Vector3(-0.1f, -0.25f, 0));
        },
        ["chemiestation"] = s =>
        {
            s.Box(new Vector3(1.0f, 0.05f, 0.55f), Paint("c9ccce", 0.3f, 0.7f), new Vector3(0, 0.85f, 0));
            s.Box(new Vector3(0.96f, 0.8f, 0.5f), Paint("6f7f86", 0.5f, 0.5f), new Vector3(0, 0.42f, 0));
            s.Flask(new Vector3(-0.25f, 0.875f, 0), "c9b03a", 2.2f);
            s.Flask(new Vector3(0.05f, 0.875f, 0.05f), "4fa86a", 1.8f);
            s.Cyl(0.05f, 0.25f, Clear("dfe8ec", 0.35f), new Vector3(0.3f, 1.0f, -0.05f));
            s.Cyl(0.045f, 0.1f, Paint("b54030", 0.3f), new Vector3(0.3f, 0.93f, -0.05f));
        },
        ["betonmischer"] = s =>
        {
            s.Cyl(0.32f, 0.5f, Paint("d27a2a", 0.45f, 0.3f), new Vector3(0, 0.62f, 0), new Vector3(0, 0, 35), 0.18f);
            s.Cyl(0.32f, 0.3f, Paint("d27a2a", 0.45f, 0.3f), new Vector3(0.12f, 0.45f, 0), new Vector3(0, 0, 35), 0.22f);
            s.Box(new Vector3(0.9f, 0.05f, 0.05f), s.Steel, new Vector3(0, 0.2f, 0));
            s.Box(new Vector3(0.05f, 0.4f, 0.05f), s.Steel, new Vector3(-0.35f, 0.2f, 0), new Vector3(0, 0, -10));
            s.Cyl(0.13f, 0.06f, Paint("222222", 0.9f), new Vector3(0.35f, 0.13f, 0.2f), new Vector3(90, 0, 0));
            s.Cyl(0.13f, 0.06f, Paint("222222", 0.9f), new Vector3(0.35f, 0.13f, -0.2f), new Vector3(90, 0, 0));
        },
        ["schlafsack"] = s =>
        {
            s.Cyl(0.13f, 0.42f, Paint("4a5a3a", 0.85f), new Vector3(0, 0.13f, 0), new Vector3(90, 0, 0), -1, 28);
            s.Cyl(0.06f, 0.423f, Paint("7a6a4a", 0.9f), new Vector3(0.0f, 0.13f, 0), new Vector3(90, 0, 0), -1, 20);
            foreach (var z in new[] { -0.12f, 0.12f }) s.Cyl(0.134f, 0.025f, Paint("2a2a28", 0.7f), new Vector3(0, 0.13f, z), new Vector3(90, 0, 0), -1, 28);
        },
        ["kochtopf"] = s =>
        {
            var m = Paint("aab0b6", 0.35f, 1f);
            s.Cyl(0.12f, 0.15f, m, new Vector3(0, 0.075f, 0), default, -1, 32);
            s.Cyl(0.125f, 0.012f, m, new Vector3(0, 0.152f, 0), default, -1, 32);
            s.Box(new Vector3(0.06f, 0.012f, 0.03f), Paint("202020", 0.8f), new Vector3(0.15f, 0.13f, 0));
            s.Box(new Vector3(0.06f, 0.012f, 0.03f), Paint("202020", 0.8f), new Vector3(-0.15f, 0.13f, 0));
        },
        ["stein"] = s =>
        {
            var m = s.Scan("beton_concrete_damaged_ogiqr0", 4f, new Color("b0aca4"));
            s.Lump(0.08f, m, new Vector3(0, 0.06f, 0), 11, 0.35f, new Vector3(1.3f, 0.85f, 1.1f));
            s.Lump(0.05f, m, new Vector3(0.11f, 0.04f, 0.05f), 12, 0.35f);
        },
        ["lehm"] = s =>
        {
            var m = s.Scan("schlamm_brown_mud_02", 3f, new Color("c08a5a"));
            s.Lump(0.08f, m, new Vector3(0, 0.05f, 0), 21, 0.2f, new Vector3(1.3f, 0.7f, 1.1f));
            s.Lump(0.045f, m, new Vector3(0.1f, 0.03f, 0.06f), 22, 0.2f, new Vector3(1.2f, 0.7f, 1f));
        },
        ["zement"] = s => s.Sack("7d7360", "3e4a58"),
        ["betonmischung"] = s =>
        {
            s.Cyl(0.14f, 0.24f, Paint("2c2f33", 0.6f), new Vector3(0, 0.12f, 0), default, 0.16f, 32);
            s.Cyl(0.15f, 0.01f, s.Concrete, new Vector3(0, 0.235f, 0), default, -1, 32);
            s.Cyl(0.004f, 0.32f, s.Steel, new Vector3(0, 0.3f, 0), new Vector3(90, 0, 0), -1, 8);
        },
        ["ziegel"] = s =>
        {
            var m = s.Scan("ziegel_rough_brick_wall_th5mdawaw", 9f, new Color("c98a6a"));
            s.Box(new Vector3(0.24f, 0.071f, 0.115f), m, new Vector3(0, 0.036f, 0));
            s.Box(new Vector3(0.24f, 0.071f, 0.115f), m, new Vector3(0.01f, 0.108f, 0.01f), new Vector3(0, 12, 0));
        },
    };

    // zusammengesetzte Formen

    private void Bottle(string water, float fill, string cap, bool label, string labelCol = "e8e2d2")
    {
        var glass = Clear("cfe0e8", 0.4f);
        Cyl(0.035f, 0.2f, glass, new Vector3(0, 0.1f, 0), default, -1, 32);
        Cyl(0.035f, 0.06f, glass, new Vector3(0, 0.23f, 0), default, 0.014f, 32);
        Cyl(0.015f, 0.025f, Paint(cap, 0.4f), new Vector3(0, 0.272f, 0), default, -1, 24);
        if (water != null) Cyl(0.032f, 0.19f * fill + 0.01f, Clear(water, 0.88f), new Vector3(0, (0.19f * fill + 0.01f) / 2 + 0.003f, 0), default, -1, 32);
        if (label)
        {
            Cyl(0.0355f, 0.05f, Paint(labelCol, 0.7f), new Vector3(0, 0.12f, 0), default, -1, 32);
            Cyl(0.0358f, 0.008f, Paint("f2f2ee", 0.6f), new Vector3(0, 0.12f, 0), default, -1, 32);
        }
    }

    private void Flask(Vector3 at, string liquid, float k = 1f)
    {
        var glass = Clear("dfe8ec", 0.3f);
        Ball(0.045f * k, glass, at + new Vector3(0, 0.045f * k, 0), Vector3.One);
        Cyl(0.012f * k, 0.07f * k, glass, at + new Vector3(0, 0.11f * k, 0));
        Ball(0.04f * k, Clear(liquid, 0.8f), at + new Vector3(0, 0.035f * k, 0), new Vector3(1, 0.7f, 1));
    }

    private void Sack(string paper, string print)
    {
        var m = Paint(paper, 0.95f);
        Box(new Vector3(0.3f, 0.12f, 0.45f), m, new Vector3(0, 0.06f, 0));
        Lump(0.15f, m, new Vector3(0, 0.1f, 0), 5, 0.05f, new Vector3(0.98f, 0.28f, 1.45f));
        Box(new Vector3(0.3f, 0.03f, 0.07f), m, new Vector3(0, 0.07f, 0.24f), new Vector3(-30, 0, 0));
        Box(new Vector3(0.18f, 0.004f, 0.2f), Paint(print, 0.8f), new Vector3(0, 0.143f, 0));
        Box(new Vector3(0.12f, 0.0045f, 0.04f), Paint("d9a441", 0.7f), new Vector3(0, 0.144f, -0.04f));
    }
}
