using System;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Platzhalter-Kunst aus Code (Kapitel 04a): PBR-Materialien mit Rausch-Details und Normalen.
/// Wird vom Grafiker durch eigene Modelle und Texturen ersetzt; die Namen bleiben als Schnittstelle.
/// </summary>
public static class Art
{
    public static ShaderMaterial Terrain;
    /// <summary>Messschalter „Endgrafik maximal“ (LS_GRAFIK=max / --grafik-max), für Messlauf-Kopf und andere Rollen.</summary>
    public static bool GrafikMax => LordSurvival.Env.EnvController.GrafikMax;
    /// <summary>Wie GrafikMax, zusätzlich SDFGI (LS_GRAFIK=max+gi).</summary>
    public static bool GrafikMaxGi => LordSurvival.Env.EnvController.GrafikMaxGi;
    public static ShaderMaterial Plaster, Brick, Wood, Roof, Concrete, Facade;
    public static StandardMaterial3D Glass, Crate, Bark, Needles, Leaves, ZombieSkin;
    /// <summary>Alle Gebäudematerialien (für Nässe aus dem Wetter).</summary>
    public static readonly System.Collections.Generic.List<ShaderMaterial> Weathered = new();

    public static void Init()
    {
        var detail = Noise(0.012f, 5, false, 1);
        var detailN = Noise(0.03f, 4, true, 2);
        Terrain = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/terrain.gdshader") };
        Terrain.SetShaderParameter("detail", detail);
        Terrain.SetShaderParameter("detail_normal", detailN);
        GroundScans();
        // Asphalt (Leistungsprüfer #77): Risse/Flicken/Schlaglöcher/Korn als Karten, erzeugt mit tools/asphalt_zellen.py
        foreach (var k in new[] { "asph_a", "asph_b", "asph_korn" })
            Terrain.SetShaderParameter(k, GD.Load<Texture2D>($"res://assets/materials/strasse/{k}.png"));
        // Asphaltscans (Poly Haven CC0, tools/asphalt_scans.py), LS_AUS=asphaltscan schaltet zurück auf das Rauschkorn
        var sa = GD.Load<TextureLayered>("res://assets/materials/strasse/asph_scan_alb.png");
        var sn = GD.Load<TextureLayered>("res://assets/materials/strasse/asph_scan_nrm.png");
        if (sa != null && sn != null && !LordSurvival.Env.EnvController.Aus("asphaltscan"))
        {
            Terrain.SetShaderParameter("asph_scan_alb", sa); Terrain.SetShaderParameter("asph_scan_nrm", sn);
            Terrain.SetShaderParameter("asph_scan_aktiv", true);
            // Fernton (Leistungsprüfer #77 10.12.): Mittelwert der Lagen 0 (frisch) und 1 (ausgeblichen) einmal auf der CPU, fern ohne Abfrage
            for (int l = 0; l < 2; l++)
            {
                var im = sa.GetLayerData(l);
                if (im == null) continue;
                im = (Image)im.Duplicate(); if (im.IsCompressed()) im.Decompress();
                im.ClearMipmaps();
                while (im.GetWidth() > 1 || im.GetHeight() > 1) im.Resize(Math.Max(1, im.GetWidth() / 2), Math.Max(1, im.GetHeight() / 2), Image.Interpolation.Bilinear);   // Halbieren = 2×2-Mittel bis 1 px
                var c = im.GetPixel(0, 0).SrgbToLinear();
                Terrain.SetShaderParameter(l == 0 ? "asph_fern_0" : "asph_fern_1", new Vector3(c.R, c.G, c.B));
            }
        }
        // Messschalter je Zweig (Leistungsprüfer Tageslauf 11.12.): ohne LS_AUS bleibt alles an, Uniform-Verzweigung kostet nichts
        Terrain.SetShaderParameter("asph_korn_aktiv", !LordSurvival.Env.EnvController.Aus("asphaltkorn"));
        Terrain.SetShaderParameter("asph_risse_aktiv", !LordSurvival.Env.EnvController.Aus("asphaltrisse"));
        Terrain.SetShaderParameter("asph_loch_aktiv", !LordSurvival.Env.EnvController.Aus("asphaltloch"));
        if (!LordSurvival.Env.EnvController.Aus("rissgras"))
            GrassField.SetRissKarten(GD.Load<Texture2D>("res://assets/materials/strasse/asph_a.png")?.GetImage(),
            GD.Load<Texture2D>("res://assets/materials/strasse/asph_b.png")?.GetImage());   // Rissgras (Ober-QS #77 P1-3)

        var fine = Noise(0.05f, 4, false, 3);
        var fineN = Noise(0.06f, 3, true, 4);
        Plaster = Bld(0, new Color(0.56f, 0.53f, 0.47f), fine, fineN, 0.92f, 1f / 3f, 0.12f);
        Brick = Bld(1, new Color(0.46f, 0.25f, 0.18f), fine, fineN, 0.9f, 1f / 2f);
        Wood = Bld(2, new Color(0.33f, 0.24f, 0.16f), fine, fineN, 0.85f, 1f / 3f, 0.15f);
        Roof = Bld(3, new Color(0.34f, 0.16f, 0.11f), fine, fineN, 0.8f, 1f / 2f, 0.2f);
        Concrete = Bld(4, new Color(0.50f, 0.49f, 0.46f), fine, fineN, 0.95f, 1f / 4f, 0.15f);
        Facade = Bld(5, new Color(1, 1, 1), fine, Noise(0.06f, 3, true, 7), 0.9f, 1f / 6f, 0.1f);
        Facade.SetShaderParameter("facade", FacadeTexture());
        // freigelegtes Innenmaterial bei Zerstörung (shaders/schaden.gdshaderinc)
        Plaster.SetShaderParameter("schaden_innen", new Color(0.47f, 0.24f, 0.16f));
        Brick.SetShaderParameter("schaden_innen", new Color(0.36f, 0.17f, 0.11f));
        Wood.SetShaderParameter("schaden_innen", new Color(0.68f, 0.55f, 0.38f));
        Roof.SetShaderParameter("schaden_innen", new Color(0.30f, 0.22f, 0.15f));
        Concrete.SetShaderParameter("schaden_innen", new Color(0.47f, 0.45f, 0.41f));
        Facade.SetShaderParameter("schaden_innen", new Color(0.45f, 0.43f, 0.40f));
        Glass = new StandardMaterial3D { AlbedoColor = new Color(0.05f, 0.06f, 0.07f), Roughness = 0.08f, Metallic = 0.3f };
        Crate = Tri(new Color(0.36f, 0.28f, 0.18f), fine, fineN, 0.85f, 1f);
        Bark = new StandardMaterial3D { AlbedoColor = new Color(0.20f, 0.15f, 0.11f), Roughness = 0.95f, VertexColorUseAsAlbedo = true };
        Needles = new StandardMaterial3D { AlbedoColor = new Color(0.07f, 0.13f, 0.07f), Roughness = 0.9f, VertexColorUseAsAlbedo = true };
        Leaves = new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.17f, 0.07f), Roughness = 0.88f, VertexColorUseAsAlbedo = true };
        ZombieSkin = new StandardMaterial3D { Roughness = 0.85f, VertexColorUseAsAlbedo = true };
    }

    /// <summary>
    /// Biomkarten an das Geländematerial geben (Welt-Designer: WorldGen.BiomeMaps → a, b, Ursprung, Kantenlänge in m).
    /// Aufruf einmal nach dem Weltaufbau, z. B. in Main neben snow_line. Ohne Aufruf bleibt der Boden offene Wiese.
    /// </summary>
    /// <summary>
    /// Optik T3: Bodenscans (Poly Haven CC0, assets/materials/ground/boden_lagen.json) als zwei Texturstapel.
    /// Farbabgleich je Lage: Scanfarbe mal Ton, damit Wiese grün bleibt (QS-Freigabe Wiese) und Laub zum Referenzwald passt.
    /// Umgebungsvariable LS_SCANS=0 schaltet zurück auf den alten Rauschboden (Vergleich, Messung).
    /// </summary>
    private static void GroundScans()
    {
        if (OS.GetEnvironment("LS_SCANS") == "0" || LordSurvival.Env.EnvController.Aus("scans")) return;
        var alb = GD.Load<TextureLayered>("res://assets/materials/ground/boden_albedo.webp");
        var nrm = GD.Load<TextureLayered>("res://assets/materials/ground/boden_normal.webp");
        if (alb == null || nrm == null) { GD.PushWarning("Bodenscans fehlen, Gelände ohne Scans"); return; }
        Terrain.SetShaderParameter("boden_alb", alb);
        Terrain.SetShaderParameter("boden_nrm", nrm);
        Terrain.SetShaderParameter("lage_ton", GroundTone);
        Terrain.SetShaderParameter("scans_aktiv", true);
    }

    /// <summary>Farbabgleich je Bodenlage (0 Wiese, 1 Buchenlaub, 2 Waldboden, 3 Schlamm/Laub, 4 Graspfad, 5 Kies, 6 Erde, 7 Erde/Steine).</summary>
    public static Vector3[] GroundTone =
    {
        new(0.30f, 0.52f, 0.36f), new(0.37f, 0.44f, 0.80f), new(0.59f, 0.70f, 0.78f), new(0.55f, 0.60f, 0.62f),
        new(0.40f, 0.50f, 0.40f), new(0.80f, 0.80f, 0.80f), new(0.70f, 0.70f, 0.70f), new(0.42f, 0.40f, 0.40f),
    };

    /// <summary>
    /// Haar und Wimpern aus glb (dort nur Alpha-Schnitt, wirkt klumpig): Materialien haar_* und wimpern* auf Alpha mit
    /// Tiefen-Vorpass umstellen (Asset-Prüfung 6.12.). Aufruf nach dem Laden einer Figur, z. B. Händler: Art.FixHair(node).
    /// </summary>
    public static void FixHair(Node root)
    {
        foreach (var n in root.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            var mi = (MeshInstance3D)n;
            if (mi.Mesh == null) continue;
            for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
            {
                if (mi.GetActiveMaterial(i) is not BaseMaterial3D m) continue;
                string name = (m.ResourceName ?? "").ToLowerInvariant();
                if (!name.StartsWith("haar") && !name.StartsWith("wimpern") && !name.Contains("hair") && !name.Contains("lash")) continue;
                var c = (BaseMaterial3D)m.Duplicate();
                // Ohne MSAA/TAA (Spiel: FXAA) bleibt Alpha-Hash körnig (Bild-QS P1). Tiefen-Vorpass: weich, ohne Funkeln im Gegenlicht.
                c.Transparency = BaseMaterial3D.TransparencyEnum.AlphaDepthPrePass;
                c.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
                mi.SetSurfaceOverrideMaterial(i, c);
            }
        }
    }

    /// <param name="snowOffsetM">Wenn &gt; 0: Alpha von b ist der Versatz der Schneegrenze (0,5 = 0, 0 = −snowOffsetM, 1 = +snowOffsetM).</param>
    /// <param name="rockMap">R8 im 2-m-Raster (Welt-Designer R7, WorldGen.RockMap): 0 = kein Fels, 255 = Felswand.
    /// null lässt die Felsfärbung aus. UV = (xz + Half)/Size·(N−1)/N + 0,5/N, dieselbe Lage wie biome_a/b.</param>
    /// <param name="rockOrigin">Ursprung der Felskarte, eigenes 2-m-Raster (WorldGen.RockMapRect), NICHT das der Biomkarten.</param>
    /// <param name="rockSize">Kantenlänge der Felskarte in m (N · 2 m).</param>
    public static void SetBiomes(Image a, Image b, Vector2 origin, float size, float snowOffsetM = 0f,
        Image rockMap = null, Vector2 rockOrigin = default, float rockSize = 0f)
    {
        if (Terrain == null || a == null || b == null) return;
        bool fels = rockMap != null && rockSize > 0f;
        Terrain.SetShaderParameter("fels_karte", fels ? ImageTexture.CreateFromImage(rockMap) : null);
        Terrain.SetShaderParameter("fels_aktiv", fels);
        Terrain.SetShaderParameter("fels_ursprung", rockOrigin);
        Terrain.SetShaderParameter("fels_groesse", rockSize);
        Terrain.SetShaderParameter("biome_a", ImageTexture.CreateFromImage(a));
        Terrain.SetShaderParameter("biome_b", ImageTexture.CreateFromImage(b));
        Terrain.SetShaderParameter("biome_ursprung", origin);
        Terrain.SetShaderParameter("biome_groesse", size);
        Terrain.SetShaderParameter("biome_aktiv", true);
        Terrain.SetShaderParameter("schnee_versatz_m", snowOffsetM);
    }

    /// <summary>Gebäudematerial (shaders/building.gdshader): Muster aus Weltkoordinaten, Verwitterung, Nässe.</summary>
    /// <summary>
    /// Einhängepunkt für Blockbaukasten-Materialien (Master v18 04d). Gehört dem Technical Artist:
    /// hier je Baustoff das nahtlose Weltraum-Material liefern. Bis dahin die bisherigen Gebäudematerialien.
    /// </summary>
    /// <summary>
    /// Blockmaterial aus Megascans-Fotoscans (shaders/block.gdshader, Plan T2). Ordner assets/materials/blocks/&lt;name&gt;/
    /// mit albedo.jpg, normal_gl.jpg (OpenGL), orm.jpg (AO, Rauheit, Metall) und material.json (Quelle, Scanfläche).
    /// Fehlen die Texturen, gilt das alte Platzhaltermaterial.
    /// </summary>
    /// <summary>
    /// Efeu-Matte (Musterhaus 8.12.): Fläche in m vor einer Fassade, Blätter prozedural (shaders/efeu.gdshader), Alpha-Ausschnitt,
    /// zweiseitig, Wind. Mittelpunkt der Fläche = Ursprung, liegt in der XY-Ebene, Vorderseite +Z. Ohne Schattenwurf billig;
    /// mit Schatten (Standard an) wirft jedes Blatt seinen Umriss.
    /// </summary>
    public static MeshInstance3D Efeu(Vector2 groesseM, float dichte = 0.8f, bool schatten = true)
    {
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/efeu.gdshader") };
        mat.SetShaderParameter("groesse", groesseM);
        mat.SetShaderParameter("dichte", dichte);
        var mesh = new QuadMesh { Size = groesseM, Material = mat };
        return new MeshInstance3D { Mesh = mesh, Name = "Efeu", CastShadow = schatten ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = 120f };
    }

    // ---- Bewuchs für POI-Anker (Musterhaus 8.12., GEGEN_STERIL S6/S8/S12): Busch, Unkraut, Erdfleck. Fußpunkt = Ursprung. ----
    private static ShaderMaterial _laubBusch, _laubUnkraut;
    private static readonly ImageTexture[] _erdTex = new ImageTexture[4];

    /// <summary>Busch 0,6–1,5 m als Kreuzquads (3 senkrechte + 1 geneigte Fläche) mit prozeduralem Laub (shaders/laub.gdshader, modus 0).
    /// groesseM = (Breite, Höhe). Ein gemeinsames Material, Größe/Saat als Instanzparameter. Normalen kuppelförmig (weiches Licht).</summary>
    public static MeshInstance3D Busch(Vector2 groesseM, int seed)
    {
        _laubBusch ??= LaubMat(0);
        return Kreuzquads("Busch", groesseM, seed, 3, true, _laubBusch, 90f);
    }

    /// <summary>Hohes Unkraut 0,5–1,0 m (Gras, Brennnessel, trockene Halme) als Kreuzquads (laub.gdshader, modus 1).</summary>
    public static MeshInstance3D Unkraut(Vector2 groesseM, int seed)
    {
        _laubUnkraut ??= LaubMat(1);
        var m = Kreuzquads("Unkraut", groesseM, seed, 3, false, _laubUnkraut, 60f);
        m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;   // Halme: Schatten kaum sichtbar, spart den Schattenpass
        return m;
    }

    /// <summary>Erdfleck/ausgetretener Pfad als Decal (Projektion nach unten, nur flache Flächen). groesseM = (Länge x, Breite z).
    /// 4 Texturvarianten (256², einmal erzeugt), Saat wählt Variante und Drehung bleibt dem Aufrufer.</summary>
    public static Decal ErdFleck(Vector2 groesseM, int seed)
    {
        int v = ((seed % 4) + 4) % 4;
        _erdTex[v] ??= ErdTextur(v);
        return new Decal
        {
            Name = "ErdFleck", Size = new Vector3(groesseM.X, 0.8f, groesseM.Y), TextureAlbedo = _erdTex[v], AlbedoMix = 1f,
            UpperFade = 0.3f, LowerFade = 0.3f, NormalFade = 0.5f, Modulate = new Color(1, 1, 1, 0.92f),
            DistanceFadeEnabled = true, DistanceFadeBegin = 60f, DistanceFadeLength = 20f,
        };
    }

    private static ShaderMaterial LaubMat(int modus)
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/laub.gdshader") };
        m.SetShaderParameter("modus", modus);
        return m;
    }

    private static MeshInstance3D Kreuzquads(string name, Vector2 g, int seed, int n, bool kuppel, ShaderMaterial mat, float sicht)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var r = new Random(seed);
        float w = g.X, h = g.Y, a0 = (float)r.NextDouble() * MathF.PI;
        for (int q = 0; q < n; q++)
        {
            float a = a0 + q * MathF.PI / n;
            var ax = new Vector3(MathF.Cos(a), 0, MathF.Sin(a));
            var nq = new Vector3(-ax.Z, 0, ax.X);
            Vector3[] v = { -ax * w / 2, ax * w / 2, ax * w / 2 + Vector3.Up * h, -ax * w / 2 + Vector3.Up * h };
            Vector2[] uv = { new(0, 1), new(1, 1), new(1, 0), new(0, 0) };
            Vector3 N(Vector3 p) => kuppel ? (p - new Vector3(0, h * 0.25f, 0) + nq * 0.3f).Normalized() : (nq * 0.4f + Vector3.Up).Normalized();
            foreach (int i in new[] { 0, 1, 2, 0, 2, 3 }) { st.SetNormal(N(v[i])); st.SetUV(uv[i]); st.AddVertex(v[i]); }
        }
        st.GenerateTangents();
        var mesh = st.Commit();
        var mi = new MeshInstance3D { Mesh = mesh, Name = name, MaterialOverride = mat, VisibilityRangeEnd = sicht };
        mi.SetInstanceShaderParameter("groesse", g);
        mi.SetInstanceShaderParameter("saat", (float)(seed % 997) * 0.731f);
        return mi;
    }

    /// <summary>Erdtextur: Wertrauschen (Fleckform, Ton, Kiesel), Rand ausgefranst, Alpha weich. sRGB-Farben wie Lehmboden/Weg.</summary>
    private static ImageTexture ErdTextur(int v)
    {
        const int S = 256;
        var img = Image.CreateEmpty(S, S, true, Image.Format.Rgba8);
        var r = new Random(1000 + v);
        float o1 = (float)r.NextDouble() * 50f, o2 = (float)r.NextDouble() * 50f;
        float H(float x, float y) { float d = MathF.Sin(x * 127.1f + y * 311.7f) * 43758.5453f; return d - MathF.Floor(d); }
        float N(float x, float y)
        {
            float ix = MathF.Floor(x), iy = MathF.Floor(y), fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(H(ix, iy), H(ix + 1, iy), fx), Mathf.Lerp(H(ix, iy + 1), H(ix + 1, iy + 1), fx), fy);
        }
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = x / (float)S, w = y / (float)S;
                float dx = (u - 0.5f) * 2f, dy = (w - 0.5f) * 2f;
                float rr = MathF.Sqrt(dx * dx + dy * dy);
                float fb = N(u * 4f + o1, w * 4f + o2) * 0.55f + N(u * 11f + o2, w * 11f + o1) * 0.3f + N(u * 29f, w * 29f) * 0.15f;
                // Bild-QS: keine Kekse. Umriss mit Gebietsverzerrung und grobem Rauschen, weicher, fleckiger Rand (Grasbüschel stehen hinein)
                float wx = (N(u * 2.5f + o2, w * 2.5f) - 0.5f) * 0.7f, wy = (N(u * 2.5f, w * 2.5f + o1) - 0.5f) * 0.7f;
                float rr2 = MathF.Sqrt((dx + wx) * (dx + wx) + (dy + wy) * (dy + wy));
                float fl = N(u * 9f + o1, w * 9f + o2);
                float al = Mathf.Clamp((1.0f - rr2 + (fb - 0.5f) * 1.1f) / 0.4f, 0f, 1f) * Mathf.Clamp(0.65f + fl * 1.2f - rr2 * 0.35f, 0f, 1f);
                float ton = N(u * 7f + 3f, w * 7f + o1) * 0.6f + N(u * 40f, w * 40f) * 0.4f;
                var c = new Color(0.34f, 0.29f, 0.23f).Lerp(new Color(0.22f, 0.19f, 0.15f), ton);   // graubraun, nicht rot
                if (N(u * 90f + o1, w * 90f) > 0.82f) c = c.Lerp(new Color(0.50f, 0.47f, 0.42f), 0.7f);       // Kiesel
                if (N(u * 60f, w * 60f + o2) > 0.86f && rr > 0.5f) c = c.Lerp(new Color(0.20f, 0.24f, 0.10f), 0.6f);   // Grasreste am Rand
                c.A = al * 0.95f;
                img.SetPixel(x, y, c);
            }
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }

    public static Material BlockMaterial(BMat m)
    {
        int i = (int)m;
        if (i >= 0 && i < _blockMats.Length && _blockMats[i] != null) return _blockMats[i];
        var def = BlockDefs.Length > i && i >= 0 ? BlockDefs[i] : null;
        Material mat = def != null ? ScanMaterial(def) : null;
        mat ??= m switch
        {
            BMat.Holz => Wood, BMat.Ziegel => Brick, BMat.Putz => Plaster,
            BMat.Blech or BMat.Stahl => Structure.Steel,
            _ => Concrete,
        };
        if (i >= 0 && i < _blockMats.Length) _blockMats[i] = mat;
        return mat;
    }

    /// <summary>Scan je Blockmaterial: Ordner, Scanfläche in m (aus material.json), Muster (0 gewachsen, 1 gebaut), Farbe.</summary>
    public sealed record ScanDef(string Dir, float SizeM, int Pattern, bool MirrorU = true, bool MirrorV = false, int Shift = 0, float StepV = 0f,
        float Dirt = 0.35f, float Cell = 0.9f, float Tone = 0.07f, Color? Tint = null, float Metal = 0f, string Top = null, float TopSizeM = 2f, float Stains = 0.18f, float RemoveScanStains = 0f, Color? Inner = null, Vector2? Fiber = null, float Board = 0f, float InnerMetal = 0f, Vector2? Brick = null, float Rebar = 0f, float Joint = 0f, float Panels = 0f, float PanelTone = 0f, float Columns = 0f, float SizeV = 0f, float Wallpaper = 0f, float Gloss = 1f, float Clapboard = 0f, float Shingle = 0f);

    /// <summary>
    /// Reihenfolge wie BMat: Holz, Blech, Beton, Ziegel, Putz, Stahl, Stahlbeton, Tapete, Vertaefelung, HolzGestrichen, Schindel.
    /// Holz und Stahlbeton sind auf das 1-m-Blockraster gebaut (Asset-Thread): Kachel = Block, Fugen auf den Blockkanten.
    /// </summary>
    public static readonly ScanDef[] BlockDefs =
    {
        new("holz_natur", 2.0f, 1, MirrorU: false, Columns: 12f, Dirt: 0.25f, Tone: 0.06f, Inner: new Color(0.55f, 0.45f, 0.33f), Fiber: new Vector2(1.6f, 0.12f), Board: -1f / 6f),   // senkrechte Bretterschalung, verwittert (QS: lange Bretter, Naturholz); rot gestrichen: Ordner holz
        new("blech", 1.0f, 1, MirrorU: false, Shift: 1, Dirt: 0.3f, Tone: 0.05f, Tint: new Color(1.0f, 1.0f, 1.0f), Metal: 0.25f, Stains: 0.4f, RemoveScanStains: 0.85f, Inner: new Color(0.58f, 0.59f, 0.60f), InnerMetal: 0.9f),
        // Beton-Scan ist gelbbraun (Mittel R/G/B 103/92/74): Farbfaktor zieht ihn auf neutrales Betongrau (QS: R≈G≈B ±8 %)
        new("beton", 0.42f, 0, Cell: 1.6f, Tint: new Color(1.38f, 1.5f, 1.78f), Inner: new Color(0.40f, 0.40f, 0.39f)),   // Bruch grau statt beige (Bild v3)
        new("ziegel", 2.0f, 1, MirrorU: false, Tone: 0.05f, Inner: new Color(0.36f, 0.17f, 0.11f), Brick: new Vector2(Fracture.BrickLen, 1.583f / 19f), SizeV: 1.583f),   // NF 12 Reihen/m wie die Textur (Fracture.BrickRow 2/19 noch ungestaucht, Spiel-Thread), ohne Putz-Oberseite
        new("putz", 2.0f, 0, Cell: 0.8f, Inner: new Color(0.42f, 0.29f, 0.22f)),
        new("stahl", 1.0f, 1, MirrorU: false, Shift: 2, Dirt: 0.2f, Tone: 0.04f, Tint: new Color(2.4f, 2.4f, 2.4f), Metal: 0.5f, Inner: new Color(0.60f, 0.61f, 0.62f), InnerMetal: 0.95f),
        new("stahlbeton", 2.0f, 1, MirrorU: false, Dirt: 0.4f, Tone: 0.04f, Panels: 2f, PanelTone: 0.07f, Inner: new Color(0.36f, 0.36f, 0.35f), Rebar: 0.2f),
        // Innenwände (Musterhaus 8.12.): Tapete auf Putz (Muster im Shader, je Raum gewählt, verblasst, Flecken, abgelöste Bahnen),
        // Vertäfelung aus dem Naturholz-Scan mit schmalen senkrechten Brettern, dunkel lasiert und matt glänzend
        new("putz", 2.0f, 0, Cell: 0.8f, Dirt: 0f, Stains: 0.05f, Inner: new Color(0.42f, 0.29f, 0.22f), Wallpaper: 1f),
        new("holz_natur", 2.0f, 1, MirrorU: false, Columns: 12f, Dirt: 0f, Tone: 0.05f, Stains: 0.06f, Tint: new Color(0.95f, 0.70f, 0.48f), Gloss: 0.6f, Inner: new Color(0.55f, 0.45f, 0.33f), Fiber: new Vector2(1.6f, 0.12f), Board: -0.1f),
        // Außen (Musterhaus 8.12., 7-Days-Vorbild ref_02/ref_06): Stülpschalung gestrichen (Bretter, Lack, Fehlstellen im Shader),
        // Bitumenschindeln für Dachformen (Schindeln nur auf Flächen mit Neigung nach oben, Stirnseiten bleiben Naturholz)
        new("holz_natur", 2.0f, 1, MirrorU: false, Dirt: 0.2f, Tone: 0.04f, Stains: 0.08f, Inner: new Color(0.55f, 0.45f, 0.33f), Fiber: new Vector2(1.6f, 0.12f), Board: 0.18f, Clapboard: 1f),
        new("holz_natur", 2.0f, 1, MirrorU: false, Columns: 12f, Dirt: 0.1f, Tone: 0.04f, Stains: 0.05f, Inner: new Color(0.30f, 0.27f, 0.24f), Fiber: new Vector2(1.6f, 0.12f), Board: -1f / 6f, Shingle: 1f),
    };
    private static readonly Material[] _blockMats = new Material[Enum.GetValues<BMat>().Length];

    private static ShaderMaterial ScanMaterial(ScanDef d)
    {
        string p = "res://assets/materials/blocks/" + d.Dir + "/";
        if (!ResourceLoader.Exists(p + "albedo.jpg")) return null;
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/block.gdshader") };
        m.SetShaderParameter("albedo_tex", GD.Load<Texture2D>(p + "albedo.jpg"));
        m.SetShaderParameter("normal_tex", GD.Load<Texture2D>(p + "normal_gl.jpg"));
        m.SetShaderParameter("orm_tex", GD.Load<Texture2D>(p + "orm.jpg"));
        m.SetShaderParameter("uv_je_meter", new Vector2(1f / d.SizeM, 1f / (d.SizeV > 0f ? d.SizeV : d.SizeM)));
        m.SetShaderParameter("muster", d.Pattern);
        m.SetShaderParameter("spiegeln_u", d.MirrorU);
        m.SetShaderParameter("spiegeln_v", d.MirrorV);
        m.SetShaderParameter("zellgroesse", d.Cell);
        m.SetShaderParameter("ton_streuung", d.Tone);
        m.SetShaderParameter("schmutz", d.Dirt);
        m.SetShaderParameter("farbe", d.Tint ?? new Color(1, 1, 1));
        m.SetShaderParameter("metall", d.Metal);
        m.SetShaderParameter("versatz_achse", d.Shift);
        m.SetShaderParameter("raster_schritt_v", d.StepV);
        m.SetShaderParameter("flecken", d.Stains);
        m.SetShaderParameter("scan_flecken_weg", d.RemoveScanStains);
        if (d.Inner is Color inn) m.SetShaderParameter("schaden_innen", inn);
        if (d.Fiber is Vector2 fb) m.SetShaderParameter("schaden_faser", fb);
        if (d.Board != 0f) m.SetShaderParameter("schaden_brett", d.Board);
        m.SetShaderParameter("spalten_je_kachel", d.Columns);
        m.SetShaderParameter("tapete", d.Wallpaper);
        m.SetShaderParameter("glanz", d.Gloss);
        m.SetShaderParameter("stuelp", d.Clapboard);
        m.SetShaderParameter("schindel", d.Shingle);
        if (d.InnerMetal > 0f) m.SetShaderParameter("schaden_metall", d.InnerMetal);
        if (d.Brick is Vector2 br)
        {
            m.SetShaderParameter("schaden_stein", br);
            // Fugenkarte des Scans (Bild-QS R6): Ausbrüche folgen den echten, unregelmäßigen Steinen im Bild statt einem festen Raster.
            // Gilt nur ohne Spiegeln und Reihenversatz, sonst passt die Karte nicht mehr zur Albedo.
            if (ResourceLoader.Exists(p + "stein_id.png") && !d.MirrorU && !d.MirrorV && d.StepV <= 0f)
            {
                m.SetShaderParameter("schaden_stein_id", GD.Load<Texture2D>(p + "stein_id.png"));
                m.SetShaderParameter("schaden_stein_uv", new Vector2(1f / d.SizeM, 1f / (d.SizeV > 0f ? d.SizeV : d.SizeM)));
                m.SetShaderParameter("schaden_stein_reihen", MathF.Round((d.SizeV > 0f ? d.SizeV : d.SizeM) / br.Y));
            }
        }
        if (d.Rebar > 0f) m.SetShaderParameter("schaden_bewehrung", d.Rebar);
        m.SetShaderParameter("stoss_fuge", d.Joint);
        m.SetShaderParameter("platten_je_kachel", d.Panels);
        m.SetShaderParameter("platten_ton", d.PanelTone);
        if (d.Dir == "beton") m.SetShaderParameter("beton_schalung", 1f);   // QS P2 Beton innen: Schalung, Poren, Estrich
        if (d.Top != null)
        {
            string t = "res://assets/materials/blocks/" + d.Top + "/";
            m.SetShaderParameter("eigene_oberseite", true);
            m.SetShaderParameter("albedo_oben", GD.Load<Texture2D>(t + "albedo.jpg"));
            m.SetShaderParameter("normal_oben", GD.Load<Texture2D>(t + "normal_gl.jpg"));
            m.SetShaderParameter("orm_oben", GD.Load<Texture2D>(t + "orm.jpg"));
            m.SetShaderParameter("uv_oben_je_meter", new Vector2(1f / d.TopSizeM, 1f / d.TopSizeM));
        }
        Weathered.Add(m);
        return m;
    }

    private static ShaderMaterial Bld(int kind, Color c, Texture2D detail, Texture2D normal, float rough, float scale, float depth = 0.3f)
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/building.gdshader") };
        m.SetShaderParameter("kind", kind);
        m.SetShaderParameter("base_color", c);
        m.SetShaderParameter("detail", detail);
        m.SetShaderParameter("detail_normal", normal);
        m.SetShaderParameter("tex_scale", scale);
        m.SetShaderParameter("roughness", rough);
        m.SetShaderParameter("normal_depth", depth);
        Weathered.Add(m);
        return m;
    }

    private static StandardMaterial3D Tri(Color c, Texture2D albedo, Texture2D normal, float rough, float scale)
    {
        return new StandardMaterial3D
        {
            AlbedoColor = c, AlbedoTexture = albedo, NormalEnabled = true, NormalTexture = normal, NormalScale = 0.8f,
            Roughness = rough, Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = new Vector3(scale, scale, scale),
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
        };
    }

    private static ShaderMaterial _water;
    /// <summary>
    /// NOCH NICHT VERDRAHTET (Wasser-PR folgt). Gemeinsames Wassermaterial (Optik T7) für Teiche (WaterMesh), Seen und Flüsse (LandWater): Wellennormalen aus
    /// kachelbarem Rauschen, Wellenfeld der Simulation (Render.WaterSim.Bind), Regen/Wind setzt Main bzw. EnvController.
    /// </summary>
    public static ShaderMaterial Water
    {
        get
        {
            if (_water != null) return _water;
            _water = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water_t7.gdshader") };
            NoiseTexture2D N(float f, int seed)
            {
                var n = new FastNoiseLite { Frequency = f, FractalOctaves = 4, FractalGain = 0.45f, Seed = seed, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth };
                return new NoiseTexture2D { Width = 512, Height = 512, Seamless = true, Noise = n, AsNormalMap = true, BumpStrength = 3f, GenerateMipmaps = true };
            }
            _water.SetShaderParameter("normal_a", N(0.012f, 71));
            _water.SetShaderParameter("normal_b", N(0.03f, 113));
            Render.WaterSim.Instance?.Bind(_water);
            return _water;
        }
    }

    public static NoiseTexture2D Noise(float freq, int oct, bool normal, int seed, float fx = 1f, float fy = 1f)
    {
        var n = new FastNoiseLite { Frequency = freq, FractalOctaves = oct, Seed = seed, NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth };
        if (fx != 1f || fy != 1f) n.Frequency = freq; // Holzmaserung: über Größe gestreckt
        var t = new NoiseTexture2D { Width = 512, Height = 512, Seamless = true, Noise = n, AsNormalMap = normal, BumpStrength = 6f, GenerateMipmaps = true };
        if (!normal)
        {
            // dunkle Flecken bis helle Bereiche, nie ganz schwarz
            var g = new Gradient();
            g.SetColor(0, new Color(0.55f, 0.55f, 0.55f));
            g.SetColor(1, new Color(1.08f, 1.08f, 1.08f));
            t.ColorRamp = g;
        }
        if (fx != 1f || fy != 1f) { t.Width = (int)(512 * fx); t.Height = (int)(512 / fy); }
        return t;
    }

    /// <summary>Fassade: Beton mit Fensterraster (2 × 2 Fenster je Kachel = 3 m Achsmaß), teils zerbrochen.</summary>
    private static ImageTexture FacadeTexture()
    {
        const int S = 256;
        var img = Image.CreateEmpty(S, S, true, Image.Format.Rgb8);
        var rng = new Rng(77);
        var nz = new Noise2(5);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = x / (float)S, v = y / (float)S;
                float k = 0.42f + nz.Fbm(u * 8, v * 8, 4) * 0.18f + (float)rng.Next() * 0.05f;
                float streak = MathF.Max(0, nz.Get(u * 40, v * 2) - 0.3f);
                k -= streak * 0.12f;
                float cx = (u * 2) % 1f, cy = (v * 2) % 1f;
                var c = new Color(k, k * 0.98f, k * 0.95f);
                if (cx > 0.2f && cx < 0.8f && cy > 0.25f && cy < 0.72f)
                {
                    int wx = (int)(u * 2), wy = (int)(v * 2);
                    bool broken = (wx + wy * 3) % 3 == 0;
                    float g = broken ? 0.03f : 0.09f + nz.Get(u * 20, v * 20) * 0.03f;
                    c = new Color(g, g * 1.05f, g * 1.12f);
                }
                else if (cx > 0.17f && cx < 0.83f && cy > 0.22f && cy < 0.75f) c = c.Darkened(0.35f);
                img.SetPixel(x, y, c);
            }
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }

    // ------------------------------------------------------------------ Meshes

    public static Mesh PineMesh()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        AddCylinder(st, Vector3.Zero, 0.22f, 0.12f, 7f, 7, new Color(1, 1, 1));
        var trunk = st.Commit();
        var st2 = new SurfaceTool();
        st2.Begin(Mesh.PrimitiveType.Triangles);
        AddCylinder(st2, new Vector3(0, 2.2f, 0), 2.1f, 0.05f, 4.2f, 9, new Color(1, 1, 1));
        AddCylinder(st2, new Vector3(0, 4.1f, 0), 1.6f, 0.05f, 3.6f, 9, new Color(0.95f, 1, 0.95f));
        AddCylinder(st2, new Vector3(0, 5.8f, 0), 1.1f, 0.02f, 3.0f, 8, new Color(1, 1.05f, 1));
        st2.Commit(trunk);
        trunk.SurfaceSetMaterial(0, Bark);
        trunk.SurfaceSetMaterial(1, Needles);
        return trunk;
    }

    public static Mesh BroadMesh()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        AddCylinder(st, Vector3.Zero, 0.26f, 0.16f, 4.2f, 7, new Color(1, 1, 1));
        var m = st.Commit();
        var st2 = new SurfaceTool();
        st2.Begin(Mesh.PrimitiveType.Triangles);
        AddBlob(st2, new Vector3(0, 5.2f, 0), new Vector3(2.6f, 2.2f, 2.6f));
        AddBlob(st2, new Vector3(0.9f, 4.4f, 0.4f), new Vector3(1.6f, 1.4f, 1.6f));
        AddBlob(st2, new Vector3(-0.8f, 4.6f, -0.6f), new Vector3(1.7f, 1.5f, 1.5f));
        st2.GenerateNormals();
        st2.Commit(m);
        m.SurfaceSetMaterial(0, Bark);
        m.SurfaceSetMaterial(1, Leaves);
        return m;
    }

    /// <summary>Platzhalter-Zombie aus Grundkörpern (Beine, Rumpf, vorgestreckte Arme, Kopf), Füße bei y = 0, Blick +Z.</summary>
    public static Mesh ZombieMesh()
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var pants = new Color(0.55f, 0.55f, 0.58f);
        var shirt = new Color(1f, 1f, 1f);
        var skin = new Color(0.55f, 0.58f, 0.48f);
        AddBox(st, new Vector3(-0.11f, 0.43f, 0), new Vector3(0.17f, 0.86f, 0.2f), pants);
        AddBox(st, new Vector3(0.11f, 0.43f, 0.03f), new Vector3(0.17f, 0.86f, 0.2f), pants);
        AddBox(st, new Vector3(0, 1.18f, 0), new Vector3(0.46f, 0.66f, 0.26f), shirt);
        AddBox(st, new Vector3(-0.3f, 1.36f, 0.28f), new Vector3(0.13f, 0.13f, 0.58f), skin);
        AddBox(st, new Vector3(0.3f, 1.3f, 0.24f), new Vector3(0.13f, 0.13f, 0.54f), skin);
        AddBox(st, new Vector3(0, 1.68f, 0.03f), new Vector3(0.23f, 0.27f, 0.25f), skin);
        var m = st.Commit();
        m.SurfaceSetMaterial(0, ZombieSkin);
        return m;
    }

    public static void AddBox(SurfaceTool st, Vector3 c, Vector3 size, Color col)
    {
        var h = size * 0.5f;
        Vector3[] n = { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward };
        foreach (var nn in n)
        {
            // zwei Achsen orthogonal zur Normalen
            Vector3 a = MathF.Abs(nn.Y) > 0.5f ? Vector3.Right : Vector3.Up;
            Vector3 b = nn.Cross(a);
            a = b.Cross(nn);
            Vector3 center = c + nn * h;
            Vector3 ea = a * h, eb = b * h;
            Vector3 p0 = center - ea - eb, p1 = center + ea - eb, p2 = center + ea + eb, p3 = center - ea + eb;
            st.SetColor(col); st.SetNormal(nn);
            // Uhrzeigersinn von außen gesehen
            st.AddVertex(p0); st.AddVertex(p2); st.AddVertex(p1);
            st.AddVertex(p0); st.AddVertex(p3); st.AddVertex(p2);
        }
    }

    public static void AddCylinder(SurfaceTool st, Vector3 baseC, float rBottom, float rTop, float h, int sides, Color col)
    {
        for (int k = 0; k < sides; k++)
        {
            float a0 = k / (float)sides * MathF.Tau, a1 = (k + 1) / (float)sides * MathF.Tau;
            var d0 = new Vector3(MathF.Cos(a0), 0, MathF.Sin(a0)); var d1 = new Vector3(MathF.Cos(a1), 0, MathF.Sin(a1));
            var b0 = baseC + d0 * rBottom; var b1 = baseC + d1 * rBottom;
            var t0 = baseC + d0 * rTop + Vector3.Up * h; var t1 = baseC + d1 * rTop + Vector3.Up * h;
            float slope = (rBottom - rTop) / h;
            var n0 = (d0 + Vector3.Up * slope).Normalized(); var n1 = (d1 + Vector3.Up * slope).Normalized();
            st.SetColor(col);
            st.SetNormal(n0); st.AddVertex(b0); st.SetNormal(n1); st.AddVertex(b1); st.SetNormal(n0); st.AddVertex(t0);
            st.SetNormal(n1); st.AddVertex(b1); st.SetNormal(n1); st.AddVertex(t1); st.SetNormal(n0); st.AddVertex(t0);
        }
    }

    private static void AddBlob(SurfaceTool st, Vector3 c, Vector3 r)
    {
        var sm = new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 10, Rings = 6 };
        var arr = sm.GetMeshArrays();
        var v = (Vector3[])arr[(int)Mesh.ArrayType.Vertex];
        var idx = (int[])arr[(int)Mesh.ArrayType.Index];
        var noise = new Noise2((ulong)(c.X * 100 + 3));
        foreach (int i in idx)
        {
            var p = v[i];
            float bump = 1f + noise.Get(p.X * 2 + 5, p.Z * 2 + p.Y * 3) * 0.22f;
            st.SetColor(new Color(1, 1, 1));
            st.AddVertex(c + new Vector3(p.X * r.X, p.Y * r.Y, p.Z * r.Z) * bump);
        }
    }
}
