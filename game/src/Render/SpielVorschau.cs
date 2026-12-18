using System.Globalization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using LordSurvival.Core;
using LordSurvival.Env;
using LordSurvival.World;

namespace LordSurvival.Render;

/// <summary>
/// Einheitliche Vorschau für alle Rollen (Lord 6.12.: „Vorschaubilder immer so, wie es wirklich ingame aussehen würde“).
/// Nutzt dieselben Bausteine wie das Spiel: EnvController (Himmel-Shader, Sonne mit 4 Schattenstufen, Nebel, SSAO, Glow,
/// Tonemapping, Farbanpassung), Geländematerial und Gras aus dem Spiel, Bildqualität wie Stufe „Hoch“ (Main.ApplyQuality 0),
/// Spielerkamera (80° Sichtfeld, Augenhöhe 1,66 m), Forward+.
/// Feste Kameras: nah, mittel, fern (+ Tafel mit allen drei). Beschreibung: docs/VORSCHAU.md.
///
/// Start (Cloud, Forward+ über lavapipe):
///   VK_ICD_FILENAMES=/opt/lavapipe/lvp_icd.json xvfb-run -a -s "-screen 0 1600x900x24" godot --rendering-driver vulkan \
///     --path game res://assets/materials/spiel_vorschau.tscn -- --inhalt res://pfad/zum/modell.glb --name modell
/// </summary>
public partial class SpielVorschau : Node3D
{
    private static Mesh[] _fichtenNetze;   // --wald: Fichten wie im Spiel
    private readonly Dictionary<string, List<string>> _a = new();
    private EnvController _env;
    private WorldClock _clock;
    private Camera3D _cam;
    private Node3D _inhalt;
    private readonly List<(string name, Vector3 pos, Vector3 ziel)> _shots = new();
    private int _shot = -1, _wait = 40;
    private string _out, _name;
    private readonly List<Image> _bilder = new();

    private string A(string k, string d) => _a.TryGetValue(k, out var v) && v.Count > 0 ? v[^1] : d;
    private float F(string k, float d) => float.TryParse(A(k, ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f) ? f : d;

    /// <summary>Inhalt, der selbst eine Bildfolge aufnimmt (z. B. LeichenVorschau), hält das Beenden auf, solange dies true liefert.</summary>
    public static Func<bool> Halten;
    private bool _halt, _ende;

    public override void _Ready()
    {
        // Argumente nach "--": --schluessel wert (mehrfach erlaubt bei --inhalt)
        var args = OS.GetCmdlineUserArgs();
        for (int i = 0; i < args.Length; i++)
            if (args[i].StartsWith("--"))
            {
                var k = args[i][2..];
                if (!_a.ContainsKey(k)) _a[k] = new List<string>();
                if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) _a[k].Add(args[++i]); else _a[k].Add("1");
            }

        var res = A("aufloesung", "1600x900").Split('x');
        GetWindow().Size = new Vector2I(int.Parse(res[0]), int.Parse(res[1]));
        _name = A("name", "vorschau");
        _out = A("aus", Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "bilder", "vorschau", _name)));
        Directory.CreateDirectory(_out);

        Art.Init();
        Structure.InitMaterials();

        // Licht, Himmel, Nebel und Nachbearbeitung genau wie im Spiel
        _clock = new WorldClock { GameMinutes = F("zeit", 10.5f) * 60.0, Paused = true };
        _env = new EnvController();
        AddChild(_env);
        _env.Init(0x10D5, _clock.TotalHours, Art.Terrain);
        var wx = A("wetter", "klar") switch
        {
            "bewoelkt" => WeatherKind.Bewoelkt, "regen" => WeatherKind.Regen, "nebel" => WeatherKind.Nebel, "gewitter" => WeatherKind.Gewitter, _ => WeatherKind.Klar,
        };
        _env.Weather = wx; _env.Target = wx; _env.NextChangeHours = 1e9;
        // --schatten m: Schattenweite wie Grafikstufe (Spiel hoch 160 m, max 220 m), z. B. für Impostor-Schatten am Wechsel 140 m
        if (_a.TryGetValue("schatten", out var sw)) { _env.QualityShadowDistance = float.Parse(sw[^1], System.Globalization.CultureInfo.InvariantCulture); _env.Sun.DirectionalShadowMaxDistance = _env.QualityShadowDistance; }
        (_env.Cloud, _env.RainAmt, _env.FogAmt) = EnvController.Params(wx);
        _env.Wetness = wx == WeatherKind.Regen || wx == WeatherKind.Gewitter ? 1f : 0f;
        var vp = GetViewport();
        vp.Scaling3DScale = 1f; vp.Msaa3D = Viewport.Msaa.Disabled; vp.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa;
        RenderingServer.DirectionalShadowAtlasSetSize(4096, true);

        // Boden: Spielgelände (Wiese) mit Gras aus dem Spiel, oder Betonplatte / keiner
        // Biom des Bodens (--biom buchenwald|aue|bergwald|brand|tagebau|hochgebirge|oedland|wiese), wie WorldGen.BiomeMaps es liefert
        // --biom2 <name>: Biomgrenze bei x = 0 (links --biom, rechts --biom2), Übergang über ±BiomBreite m wie WorldGen
        if (_a.ContainsKey("biom") || _a.ContainsKey("biom2"))
        {
            const int n = 128;
            var ia = Image.CreateEmpty(n, n, false, Image.Format.Rgba8); var ib = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
            Color ca1 = BiomFarbe(A("biom", "wiese"), false), cb1 = BiomFarbe(A("biom", "wiese"), true);
            string b2 = A("biom2", A("biom", "wiese"));
            Color ca2 = BiomFarbe(b2, false), cb2 = BiomFarbe(b2, true);
            float breite = F("biom_breite", 12f);
            for (int ix = 0; ix < n; ix++)
            {
                float weltx = -200f + (ix + 0.5f) * 400f / n;
                float t = Mathf.SmoothStep(-breite, breite, weltx);
                var a = ca1.Lerp(ca2, t); var b = cb1.Lerp(cb2, t);
                for (int iz = 0; iz < n; iz++) { ia.SetPixel(ix, iz, a); ib.SetPixel(ix, iz, b); }
            }
            Art.SetBiomes(ia, ib, new Vector2(-200, -200), 400f);
        }
        string boden = A("boden", "gelaende");
        if (boden == "gelaende") { Boden(); Gras(); }
        else if (boden == "beton") AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(60, 1, 60) }, MaterialOverride = Art.BlockMaterial(BMat.Beton), Position = new Vector3(0, -0.5f, 0) });

        // Inhalt: Szenen/Modelle (--inhalt res://… mehrfach) oder eine Klasse, die ihren Inhalt selbst baut (--klasse Namensraum.Typ)
        _inhalt = new Node3D { Name = "Inhalt" };
        AddChild(_inhalt);
        if (_a.TryGetValue("inhalt", out var pfade))
            foreach (var p in pfade)
            {
                var ps = GD.Load<PackedScene>(p);
                if (ps == null) { GD.PrintErr($"VORSCHAU: {p} nicht ladbar"); continue; }
                var n = ps.Instantiate();
                _inhalt.AddChild(n);
            }
        if (_a.TryGetValue("klasse", out var klassen))
            foreach (var k in klassen)
            {
                var t = typeof(SpielVorschau).Assembly.GetType(k);
                if (t == null || !typeof(Node).IsAssignableFrom(t)) { GD.PrintErr($"VORSCHAU: Klasse {k} fehlt"); continue; }
                _inhalt.AddChild((Node)Activator.CreateInstance(t));
            }

        // Maßstabsfigur 1,80 m (--figur x,z): schlichte graue Figur mit Kopf, für Maßstabsvergleiche (QS Liste M)
        if (_a.TryGetValue("figur", out var fg))
            foreach (var f in fg)
            {
                var xz = f.Split(',').Select(q => float.Parse(q, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var mat = new StandardMaterial3D { AlbedoColor = new Color(0.35f, 0.36f, 0.38f), Roughness = 0.8f };
                var fig = new Node3D { Position = new Vector3(xz[0], 0, xz[1]) };
                fig.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.2f, Height = 1.56f }, Position = new Vector3(0, 0.78f, 0), MaterialOverride = mat });
                fig.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.12f, Height = 0.24f }, Position = new Vector3(0, 1.68f, 0), MaterialOverride = mat });
                _inhalt.AddChild(fig);
            }

        // Graukarte (--graukarte x,z, Ober-QS-Lichtregel 6.12.): neutraler 18-%-Grauwürfel 0,3 m auf einer 1,2 × 1,2 m
        // Grauplatte. Schattenverhältnis neutral = Platte im Würfelschatten / Platte in der Sonne (Prüfmaß ≥ 35 %),
        // daneben Würfel-Schattenseite / Sonnenseite. Unlit-frei: gleiches Licht wie alles andere.
        if (_a.TryGetValue("graukarte", out var gk))
            foreach (var f in gk)
            {
                var xz = f.Split(',').Select(q => float.Parse(q, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                var grau = new StandardMaterial3D { AlbedoColor = new Color(0.46f, 0.46f, 0.46f), Roughness = 1f, MetallicSpecular = 0.5f };   // sRGB 0,46 = 18 % linear
                var gn = new Node3D { Position = new Vector3(xz[0], 0, xz[1]) };
                gn.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.2f, 0.02f, 1.2f) }, Position = new Vector3(0, 0.01f, 0), MaterialOverride = grau });
                gn.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.3f, 0.3f, 0.3f) }, Position = new Vector3(0, 0.17f, 0), MaterialOverride = grau });
                _inhalt.AddChild(gn);
            }

        // Blockwand aus echten Spielblöcken (--bloecke ziegel [--wand 4x3] [--stufe 0..4]): gleiches Netz, gleicher Shader wie im Spiel
        // --efeu x,y,z: Efeu-Matte 2 × 3 m (Art.Efeu) vor einer Wand, Vorderseite +Z
        if (_a.TryGetValue("efeu", out var ef))
            foreach (var e in ef)
            {
                var c = e.Split(',');
                var ivy = Art.Efeu(new Vector2(2f, 3f));
                ivy.Position = new Vector3(float.Parse(c[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(c[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(c[2], System.Globalization.CultureInfo.InvariantCulture));
                AddChild(ivy);
            }
        // --busch / --unkraut x,z,breite,hoehe[,saat] und --erde x,z,laenge,breite[,saat]: Bewuchs-Bausteine (Art.Busch/Unkraut/ErdFleck) auf dem Boden
        foreach (var art in new[] { "busch", "unkraut", "erde" })
            if (_a.TryGetValue(art, out var bw2))
                foreach (var e in bw2)
                {
                    var c = Array.ConvertAll(e.Split(','), t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture));
                    int saat = c.Length > 4 ? (int)c[4] : 1;
                    Node3D n = art switch { "busch" => Art.Busch(new Vector2(c[2], c[3]), saat), "unkraut" => Art.Unkraut(new Vector2(c[2], c[3]), saat), _ => Art.ErdFleck(new Vector2(c[2], c[3]), saat) };
                    n.Position = new Vector3(c[0], 0f, c[1]);
                    AddChild(n);
                }
        // --baum name,x,z[,mass[,drehung°]]: Scan-Baum (TreeModels.Birke, Stufe 5) mit Spielmaß 0,7 × mass, wie im Wald
        if (_a.TryGetValue("baum", out var bm5))
            foreach (var e in bm5)
            {
                var c = e.Split(',');
                float P(int i, float d) => c.Length > i ? float.Parse(c[i], System.Globalization.CultureInfo.InvariantCulture) : d;
                bool scan = TreeModels.BodenScanNamen.Contains(c[0]) || TreeModels.KleinNamen.Contains(c[0]) || TreeModels.ZapfenNamen.Contains(c[0]);   // Waldboden-Scan in echter Größe
                bool klee = TreeModels.BodendeckerNamen.Contains(c[0]);   // Bodendecker: auf Geländehöhe (sonst 15 cm eingesunken wie Stämme)
                bool stueck = TreeModels.FarnNamen.Contains(c[0]) || TreeModels.TotastNamen.Contains(c[0]);   // Farn/Totast wie WaldbodenStreuen
                var mesh = scan ? TreeModels.BodenScan(c[0]) : stueck ? TreeModels.Bodenstueck(c[0]) : TreeModels.Birke(c[0]);
                scan |= stueck;
                if (mesh == null) { GD.PrintErr($"VORSCHAU: Baum {c[0]} fehlt"); continue; }
                float s5 = (scan ? 1f : 0.7f) * P(3, 1f);
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = 1 };
                mm.SetInstanceTransform(0, new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(P(4, 0f))).Scaled(new Vector3(s5, s5, s5)), new Vector3(P(1, 0f), klee ? -0.01f : TreeModels.ZapfenNamen.Contains(c[0]) ? 0.005f : TreeModels.KleinNamen.Contains(c[0]) ? -0.04f : scan ? -0.2f : -0.15f, P(2, 0f))));
                mm.SetInstanceColor(0, Colors.White);
                AddChild(new MultiMeshInstance3D { Multimesh = mm, Name = "Baum_" + c[0] });
            }
        // --wald x0,z0,x1,z1[,abstand[,nahM]]: Birkenwald wie im Spiel (TreeModels.BirkenHalter je 64-m-Feld, nah voll, fern Impostor)
        if (_a.TryGetValue("wald", out var wd))
            foreach (var e in wd)
            {
                var c = Array.ConvertAll(e.Split(','), t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture));
                float ab = c.Length > 4 ? c[4] : 7f, nahM = c.Length > 5 ? c[5] : TerrainManager.BirkeNahM, nadelNahM = c.Length > 5 ? c[5] : TerrainManager.NadelNahM;
                var rw = new Rng(4711);
                bool alt = LordSurvival.Env.EnvController.Aus("birken");   // Vorher-Bild: alte Laubbäume wie im Spiel
                var altNetze = alt ? new Mesh[] { TreeModels.Broad(1), TreeModels.Broad(2), TreeModels.Broad(3) } : null;
                for (float cx = c[0]; cx < c[2]; cx += 64f)
                    for (float cz = c[1]; cz < c[3]; cz += 64f)
                    {
                        // Zufallsstreuung wie PlaceTrees im Spiel (keine Reihen): Anzahl = Fläche / Abstand²
                        float bx = Math.Min(64f, c[2] - cx), bz = Math.Min(64f, c[3] - cz);
                        int anz = (int)(bx * bz / (ab * ab));
                        var liste = new List<Transform3D>();
                        for (int k = 0; k < anz; k++)
                        {
                            float s = rw.Range(0.75f, 1.35f);
                            var b = new Basis(Vector3.Up, rw.Range(0, MathF.Tau)).Scaled(new Vector3(s, s * rw.Range(0.9f, 1.15f), s));
                            liste.Add(new Transform3D(b, new Vector3(cx + rw.Range(0, bx), -0.15f, cz + rw.Range(0, bz))));
                        }
                        var mitte = new Vector3(cx + 32f, 0, cz + 32f);
                        // wie PlaceTrees unter 95 m Höhe: 45 % Fichten (eigene Modelle, Maß 0,7), Rest Laubbäume
                        var fichten = liste.Where((t, i) => (i * 7919 + 13) % 100 < 45).ToList();
                        liste = liste.Where((t, i) => (i * 7919 + 13) % 100 >= 45).ToList();
                        if (TerrainManager.NadelAktiv && fichten.Count > 0) AddChild(TreeModels.NadelHalter(fichten, 0, mitte, nadelNahM));   // Stufe 5b
                        _fichtenNetze ??= new Mesh[] { TreeModels.Pine(1), TreeModels.Pine(2), TreeModels.Pine(3) };
                        for (int g = 0; g < 3 && !TerrainManager.NadelAktiv; g++)
                        {
                            var teil = fichten.Where((t, i) => i % 3 == g).ToList();
                            if (teil.Count == 0) continue;
                            var mf = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = _fichtenNetze[g], InstanceCount = teil.Count };
                            for (int k = 0; k < teil.Count; k++) { mf.SetInstanceTransform(k, new Transform3D(teil[k].Basis.Scaled(new Vector3(0.7f, 0.7f, 0.7f)), teil[k].Origin)); mf.SetInstanceColor(k, Colors.White); }
                            AddChild(new MultiMeshInstance3D { Multimesh = mf });
                        }
                        if (!alt) { AddChild(TreeModels.BirkenHalter(liste, 0, mitte, nahM)); continue; }
                        for (int g = 0; g < 3; g++)
                        {
                            var teil = liste.Where((t, i) => i % 3 == g).ToList();
                            if (teil.Count == 0) continue;
                            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = altNetze[g], InstanceCount = teil.Count };
                            for (int k = 0; k < teil.Count; k++) { mm.SetInstanceTransform(k, new Transform3D(teil[k].Basis.Scaled(new Vector3(0.7f, 0.7f, 0.7f)), teil[k].Origin)); mm.SetInstanceColor(k, Colors.White); }
                            AddChild(new MultiMeshInstance3D { Multimesh = mm });
                        }
                    }
            }
        if (_a.TryGetValue("bloecke", out var bl))
            foreach (var mname in bl)
            {
                if (!Enum.TryParse<BMat>(mname, true, out var bm)) { GD.PrintErr($"VORSCHAU: Baustoff {mname} unbekannt"); continue; }
                var wm = A("wand", _a.ContainsKey("stufen") ? "5x2" : "4x3").Split('x');
                int bw = int.Parse(wm[0]), bh = int.Parse(wm[1]);
                float hp = new[] { 1f, 0.7f, 0.45f, 0.2f, 0.06f }[Math.Clamp((int)F("stufe", 0), 0, 4)];
                var st = new Structure(9, "Vorschau", 11);
                if (_a.ContainsKey("aussen")) st.HausTag = Structure.HausHash(new Vector3(0.5f, 0, 0.5f));   // Stufe 6: Wand als Hausfläche (Wetterspuren außen)
                for (int x = 0; x < bw; x++) for (int y = 0; y < bh; y++)
                {
                    int id = st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (byte)BShape.Block, Rot4 = 0, Mat = Mat.Wood, Block = (sbyte)bm, C = new Vector3(x - bw / 2f + 0.5f, y + 0.5f, 0.5f), S = Vector3.One, FloorY = 0, MaxHp = 1000f });
                    // --stufen: jede Spalte eine Schadensstufe 0..4 (Wand 5 breit), für QS-Bilder aller Stufen in einem Bild
                    st.Pieces[id].Hp = 1000f * (_a.ContainsKey("stufen") ? new[] { 1f, 0.7f, 0.45f, 0.2f, 0.06f }[Math.Min(x, 4)] : hp);
                }
                // --dach <bmat>: Pultdach aus Schrägen über der Wand (3 Reihen, 45°, Neigung zur Kamera +z, 1 m Überstand), für Dachmaterialien
                if (_a.TryGetValue("dach", out var dl) && Enum.TryParse<BMat>(dl[^1], true, out var dm))
                    for (int x = 0; x < bw; x++) for (int k = 0; k < 3; k++)
                        st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (byte)BShape.Schraege, Rot4 = 2, Mat = Mat.Wood, Block = (sbyte)dm, C = new Vector3(x - bw / 2f + 0.5f, bh + k + 0.5f, 1.5f - k), S = Vector3.One, FloorY = 0, MaxHp = 1000f });
                var wn = st.Instantiate();
                _inhalt.AddChild(wn);
                // Liste P (Leistung): Dreiecke und Flächen der Wand ausgeben, damit die Kosten je Stufe belegbar sind.
                long dr = 0; int fl = 0, mi2 = 0;
                void Zaehl(Node n)
                {
                    if (n is MeshInstance3D m && m.Mesh != null)
                    {
                        mi2++;
                        for (int s = 0; s < m.Mesh.GetSurfaceCount(); s++)
                        {
                            fl++;
                            var ar = m.Mesh.SurfaceGetArrays(s);
                            var idx = ar[(int)Mesh.ArrayType.Index];
                            dr += idx.VariantType != Variant.Type.Nil ? ((int[])idx).Length / 3
                                : ((Vector3[])ar[(int)Mesh.ArrayType.Vertex]).Length / 3;
                        }
                    }
                    foreach (var c in n.GetChildren()) Zaehl(c);
                }
                Zaehl(wn);
                GD.Print($"[Leistung] Wand {mname} {bw}x{bh} stufen={_a.ContainsKey("stufen")}: {dr} Dreiecke, {fl} Flächen, {mi2} Netzknoten");
            }

        // Innenraum aus Spielblöcken (--raum beton): 6 × 5 m, 3 m hoch, Tür und Fenster in der Südwand (+z), Kamera innen.
        // Gilt als „drinnen“ wie im Spiel (Belichtung, Umgebungslicht).
        if (_a.TryGetValue("raum", out var rl) && Enum.TryParse<BMat>(rl[^1], true, out var rm))
        {
            var st = new Structure(9, "Raum", 11);
            if (_a.ContainsKey("aussen")) st.HausTag = Structure.HausHash(new Vector3(0.5f, 0, 0.5f));   // Stufe 6: als Haus markieren → Außenflächen/Wetterspuren
            // --sockel <Baustoff>: unterste Wandreihe aus einem zweiten Baustoff (z. B. Vertäfelung unter Tapete)
            sbyte sockel = _a.TryGetValue("sockel", out var sk) && Enum.TryParse<BMat>(sk[^1], true, out var skm) ? (sbyte)skm : (sbyte)rm;
            float kel = F("keller", 0f);   // Stufe 6: --keller 1 = alles 1 Block tiefer (Sockel im Hang/Keller), Gelände bleibt bei 0
            void B(int x, int y, int z) => st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (byte)BShape.Block, Rot4 = 0, Mat = Mat.Wood, Block = y == 0 ? sockel : (sbyte)rm, C = new Vector3(x + 0.5f, y + 0.6f - kel, z + 0.5f), S = Vector3.One, FloorY = MathF.Min(0f, y + 0.1f - kel), MaxHp = 1000f });   // 10 cm über dem Gelände; FloorY wie PoiBlocks min(Zelle, Gelände)
            for (int x = -4; x <= 3; x++) for (int z = -3; z <= 3; z++)
            {
                B(x, -1, z); B(x, 3, z);                                   // Boden und Decke
                bool rand = x == -4 || x == 3 || z == -3 || z == 3;
                if (!rand) continue;
                for (int y = 0; y < 3; y++)
                {
                    if (z == 3 && x == 0 && y < 2) continue;             // Tür
                    if (z == 3 && (x == -2 || x == 2) && y == 1) continue; // Fenster
                    if (x == 3 && z == 0 && y == 1) continue;            // Fenster Ostwand
                    B(x, y, z);
                }
            }
            _inhalt.AddChild(st.Instantiate());
            if (!_a.ContainsKey("kamera"))
            {
                _a["kamera"] = new List<string> { "raum_tuer:-0.5,1.66,2.2:-0.5,1.2,-3", "raum_ecke:2.2,1.66,2.2:-3,1.0,-2", "raum_wand:-3,1.66,1.5:3,1.3,-2.5" };
                _a["nur-eigene"] = new List<string> { "1" };
            }
        }

        _cam = new Camera3D { Fov = F("fov", 80f), Near = 0.05f, Far = 4000f, Current = true };
        AddChild(_cam);
    }

    private void Boden()
    {
        // flaches Gelände: Vertexfarbe 0 = Wiese/Erde (COLOR.g = Straße, COLOR.r = Erdweg, COLOR.b = Verschleiß)
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        // --weg breite,verschleiss: Erdweg längs z bei x = 0 wie WorldGen (COLOR.r 0,84, 2-m-Raster), für Weg-Bilder (Stadtplaner/QS)
        var wg = A("weg", "").Split(',');
        float wegB = wg.Length >= 1 && wg[0] != "" ? float.Parse(wg[0], CultureInfo.InvariantCulture) : 0f;
        float wegV = wg.Length >= 2 ? float.Parse(wg[1], CultureInfo.InvariantCulture) : 0f;
        // --strasse breite,verschleiss: Asphalt längs z bei x = 0 (COLOR.g 1, COLOR.b Zustand), 2-m-Raster wie TerrainManager
        var sg = A("strasse", "").Split(',');
        float strB = sg.Length >= 1 && sg[0] != "" ? float.Parse(sg[0], CultureInfo.InvariantCulture) : 0f;
        float strV = sg.Length >= 2 ? float.Parse(sg[1], CultureInfo.InvariantCulture) : 0f;
        float waldD = F("walddichte", 0f);   // --walddichte 0..1: UV.x wie TerrainManager (WorldGen.Forest) → Waldstreu im Gelände
        int N = wegB > 0 || strB > 0 ? 128 : 64; float S = wegB > 0 || strB > 0 ? 2f : 4f, H = N * S / 2f;
        Color Farbe(Vector3 p) => strB > 0 && MathF.Abs(p.X) <= strB / 2f + 0.01f ? new Color(0, 1, strV, 1)
            : wegB > 0 && MathF.Abs(p.X) <= wegB / 2f + 0.01f ? new Color(0.84f, 0, wegV, 1) : new Color(0, 0, 0, 1);
        for (int z = 0; z < N; z++)
            for (int x = 0; x < N; x++)
            {
                Vector3 P(int i, int j) => new(i * S - H, 0, j * S - H);
                foreach (var (i, j) in new[] { (x, z), (x + 1, z), (x, z + 1), (x + 1, z), (x + 1, z + 1), (x, z + 1) })
                { var v = P(i, j); st.SetColor(Farbe(v)); st.SetUV(new Vector2(waldD, 0)); st.SetNormal(Vector3.Up); st.AddVertex(v); }
            }
        st.Index();
        AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = Art.Terrain });
        if (_a.ContainsKey("weg_test")) Art.Terrain.SetShaderParameter("weg_test", (int)F("weg_test", 0f));   // QS: Wegvariante erzwingen
    }

    /// <summary>Biomgewichte wie WorldGen.BiomeMaps: a = Buchenwald/Aue/Bergwald/Brand, b = Tagebau/Hochgebirge/Ödland; Wiese = 0.</summary>
    private static Color BiomFarbe(string biom, bool zweite)
    {
        int bi = Array.IndexOf(new[] { "buchenwald", "aue", "bergwald", "brand", "tagebau", "hochgebirge", "oedland" }, biom);
        var c = new Color(0, 0, 0, 0);
        if (!zweite && bi >= 0 && bi < 4) c[bi] = 1f; else if (zweite && bi >= 4) c[bi - 4] = 1f;
        return c;
    }

    private void Gras()
    {
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/grass.gdshader") };
        mat.SetShaderParameter("fade_start", 30f); mat.SetShaderParameter("fade_end", 42f);
        _env.GrassMat = mat;
        var rng = new Rng(0x6A55);
        var xf = new List<Transform3D>(); var cd = new List<Color>();
        float r = F("gras_frei", _a.ContainsKey("raum") ? 8f : 0f);   // Radius um den Ursprung ohne Gras (z. B. für Bodenobjekte)
        // Waldbiome wie im Spiel (GrassField.Density): unter dem Kronendach fällt der größte Teil des Grases weg
        // wie GrassField.Density: Dichte je Biom (Welt-PR #17) × Kronendach im Wald
        // Grenze für das Gras gleich verzahnt wie im Geländeshader (GrassField.BiomVersatz), sonst wächst es an einer Linealkante
        static float Verzahnung(float x, float z) => GrassField.BiomVersatz(x, z).X;
        static float Wald(string b)
        {
            int bi = Array.IndexOf(new[] { "buchenwald", "aue", "bergwald", "brand", "tagebau", "hochgebirge", "oedland" }, b);
            float biom = bi >= 0 ? GrassField.BiomeDensity[bi] : 1f;
            return 1f - biom * (1f - GrassField.ForestShade * (b is "buchenwald" or "bergwald" ? 1f : 0f));
        }
        float wald1 = Wald(A("biom", "wiese")), wald2 = Wald(A("biom2", A("biom", "wiese")));
        float breite = F("biom_breite", 12f);
        for (float z = -42; z < 42; z += 0.42f)
            for (float x = -42; x < 42; x += 0.42f)
            {
                float px = x + 0.21f + ((float)rng.Next() - 0.5f) * 0.92f, pz = z + 0.21f + ((float)rng.Next() - 0.5f) * 0.92f;   // wie GrassField: kein Raster
                if (px * px + pz * pz < r * r) continue;
                if (_a.ContainsKey("strasse") && MathF.Abs(px) < F("strasse", 0f) / 2f + 1f) continue;   // kein Gras auf der Fahrbahn
                if (_a.ContainsKey("weg"))
                {
                    // wie GrassField.Density: Erdmaske fällt im 2-m-Raster zur Seite linear ab; auf dem Weg dünn, am Rand abnehmend
                    float dm = 0.84f * Math.Clamp(1f - MathF.Abs(px) / 2f, 0f, 1f);
                    float gd = dm > 0.5f ? GrassField.WegGras : 1f - dm * 1.6f;
                    if ((float)rng.Next() > gd) continue;
                }
                float patch = 0.5f + 0.5f * MathF.Sin(px * 0.045f + MathF.Sin(pz * 0.031f) * 2.1f) * MathF.Cos(pz * 0.052f - px * 0.017f);
                if ((float)rng.Next() > (0.55f + 0.45f * patch) * GrassField.Horst(px, pz) * (1f - Mathf.Lerp(wald1, wald2, Mathf.SmoothStep(-breite, breite, px + Verzahnung(px, pz)))) * (1f - GrassField.WaldSchatten(px, pz) * F("walddichte", 0f))) continue;   // wie GrassField.Density: unter Walddach kaum Gras
                float sc = 0.7f + (float)rng.Next() * 0.6f, yaw = (float)rng.Next() * MathF.Tau, hue = (float)rng.Next(), dry = Math.Clamp(((float)rng.Next() - 0.75f) * 3f, 0, 1);
                var basis = new Basis(Vector3.Up, yaw).Scaled(new Vector3(sc, sc * (0.6f + 0.6f * patch), sc));
                // Binsen in der Aue wie im Spiel (GrassField.Binse), Aue-Gewicht aus der verzahnten Grenze
                float sb = Mathf.SmoothStep(-breite, breite, px + Verzahnung(px, pz));
                float aue = Mathf.Lerp(A("biom", "wiese") == "aue" ? 1f : 0f, A("biom2", A("biom", "wiese")) == "aue" ? 1f : 0f, sb);
                if (hue < GrassField.Binse(aue, px, pz)) { basis = GrassField.BinsenForm(yaw, sc); dry = 0f; }
                xf.Add(new Transform3D(basis, new Vector3(px, -0.03f, pz)));
                cd.Add(new Color(hue, dry, 0, 0));
            }
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = GrassField.BuildClump(), InstanceCount = xf.Count };
        for (int q = 0; q < xf.Count; q++) { mm.SetInstanceTransform(q, xf[q]); mm.SetInstanceCustomData(q, cd[q]); }
        AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// <summary>Feste Kameras aus der Hülle des Inhalts: nah (Objekt füllt das Bild), mittel und fern in Augenhöhe.</summary>
    private void Kameras()
    {
        Aabb? box = null;
        foreach (var vi in Alle<VisualInstance3D>(_inhalt))
        {
            var b = vi.GlobalTransform * vi.GetAabb();
            box = box is Aabb bb ? bb.Merge(b) : b;
        }
        var bx = box ?? new Aabb(new Vector3(-0.5f, 0, -0.5f), Vector3.One);
        var c = bx.GetCenter();
        float r = MathF.Max(bx.Size.Length() * 0.5f, 0.15f);
        // Standard: Kamera auf der Sonnenseite, 35° neben der Lichtrichtung (Streiflicht zeigt Relief). --blick <Grad> setzt die Richtung fest
        // (0 = Kamera auf −z, blickt nach +z; 90 = Kamera auf +x).
        var sd = _env.Sun.GlobalBasis.Z; sd.Y = 0;   // Richtung zur Sonne
        float yaw = _a.ContainsKey("blick") ? Mathf.DegToRad(F("blick", 0f)) : MathF.Atan2(sd.X, -sd.Z) + Mathf.DegToRad(35f);
        var dir = new Vector3(MathF.Sin(yaw), 0, -MathF.Cos(yaw));
        float halb = Mathf.DegToRad(_cam.Fov * 0.5f) * 0.75f;
        float nah = F("nah", MathF.Max(r / MathF.Tan(halb) * 1.15f, 0.6f));
        float mittel = F("mittel", MathF.Max(nah * 2.5f, 6f));
        float fern = F("fern", MathF.Max(nah * 6f, 25f));
        float auge = 1.66f;
        _shots.Add(("nah", c + dir * nah + new Vector3(0, MathF.Min(r * 0.35f, 0.6f), 0), c));
        _shots.Add(("mittel", new Vector3(c.X, auge, c.Z) + dir * mittel, c));
        _shots.Add(("fern", new Vector3(c.X, auge, c.Z) + dir * fern, c));
        // Pflicht „Durchsicht und Löcher“ (QS-Prüfliste A/B): Rückseite im Gegenlicht (Sonne hinter dem Objekt) und Seite,
        // jeweils leicht von unten, damit Himmel durch Löcher oder fehlende Rückflächen sofort auffällt. Abschalten: --ohne-gegenlicht
        if (!_a.ContainsKey("ohne-gegenlicht"))
        {
            var seite = new Vector3(dir.Z, 0, -dir.X);
            _shots.Add(("gegenlicht", c - dir * nah + new Vector3(0, -MathF.Min(r * 0.2f, 0.3f), 0), c + new Vector3(0, r * 0.15f, 0)));
            _shots.Add(("seite", c + seite * nah, c));
        }
        // eigene Kameras: --kamera name:px,py,pz:zx,zy,zz (mehrfach), z. B. Ich-Sicht. --nur-eigene lässt nah/mittel/fern weg
        if (_a.ContainsKey("nur-eigene")) _shots.Clear();
        if (_a.TryGetValue("kamera", out var kams))
            foreach (var k in kams)
            {
                var t = k.Split(':');
                Vector3 V(string q) { var f = q.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); return new Vector3(f[0], f[1], f[2]); }
                if (t.Length == 3) _shots.Add((t[0], V(t[1]), V(t[2])));
            }
        File.WriteAllText(Path.Combine(_out, _name + "_info.txt"),
            $"Vorschau {_name} (SpielVorschau, Spiel-Licht/Himmel/Post wie Main, Qualität Hoch, Forward+)\n" +
            $"Zeit {_clock.HourOfDay:0.0} Uhr, Wetter {A("wetter", "klar")}, Boden {A("boden", "gelaende")}, FOV {_cam.Fov}\n" +
            $"Hülle Mitte {c}, Größe {bx.Size}; Abstände nah {nah:0.0} m, mittel {mittel:0.0} m, fern {fern:0.0} m\n" +
            $"Inhalt: {string.Join(", ", _a.GetValueOrDefault("inhalt", new()).Concat(_a.GetValueOrDefault("klasse", new())))}\n");
    }

    private static IEnumerable<T> Alle<T>(Node n) where T : Node
    {
        foreach (var k in n.GetChildren())
        {
            if (k is T t) yield return t;
            foreach (var x in Alle<T>(k)) yield return x;
        }
    }

    public override void _Process(double delta)
    {
        var camPos = _cam.GlobalPosition;
        _env.Tick(0.5f, _clock, camPos, _a.ContainsKey("drinnen") || _a.ContainsKey("raum"));   // feste Zeit, Wetter sofort eingeschwungen
        if (_a.ContainsKey("pipeprobe")) { PipeProbe(); return; }
        if (_halt) { if (!_ende && !Halten()) { _ende = true; Tafel(); GD.Print($"VORSCHAU fertig: {_out}"); GetTree().Quit(); } return; }
        if (--_wait > 0) return;
        if (_shot >= 0)
        {
            var img = GetViewport().GetTexture().GetImage();
            img.SavePng(Path.Combine(_out, $"{_name}_{_shots[_shot].name}.png"));
            _bilder.Add(img);
        }
        else Kameras();
        _shot++;
        if (_shot >= _shots.Count && Halten != null && Halten()) { _halt = true; return; }   // Bildfolge eines Inhalts läuft noch
        if (_shot >= _shots.Count) { Tafel(); GD.Print($"VORSCHAU fertig: {_out}"); GetTree().Quit(); return; }
        var s = _shots[_shot];
        _cam.LookAtFromPosition(s.pos, s.ziel, Vector3.Up);
        _wait = 12;   // Schatten, Himmelsreflexion und Volumennebel einschwingen lassen
    }

    // --pipeprobe: Beleg Shader-Vorwärmen der Bäume (Leistungsprüfer 17.12., Regel R). Erst TreeModels.PipelineProbe 3 m vor der Kamera
    // (wie Main.PreloadAround), dann ein Wald wie im Spiel (Birken + Fichten, nah voll, Überblendband bei 10–22 m, dahinter Impostor).
    // Logzeile „PIPE Probe +a, Wald danach +b“: b muss 0 sein. Gegenprobe LS_AUS=baumprobe (keine Probe) → b > 0.
    private int _pp; private double _pp0, _pp1; private Node3D _ppProbe;
    private static double PipeSumme() => Performance.GetMonitor(Performance.Monitor.PipelineCompilationsMesh) + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsSurface)
        + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsDraw) + Performance.GetMonitor(Performance.Monitor.PipelineCompilationsSpecialization);
    private void PipeProbe()
    {
        _pp++;
        if (_pp == 3)
        {
            _cam.LookAtFromPosition(new Vector3(0, 2, -6), new Vector3(0, 3, 30), Vector3.Up);
            TreeModels.Vorwaermen();
            _pp0 = PipeSumme();
            if (!LordSurvival.Env.EnvController.Aus("baumprobe")) { _ppProbe = TreeModels.PipelineProbe(new Vector3(0, 2, -3)); AddChild(_ppProbe); }
        }
        else if (_pp == 10)
        {
            _pp1 = PipeSumme();
            _ppProbe?.QueueFree();
            var rw = new Rng(17); var fi = new List<Transform3D>(); var bi = new List<Transform3D>();
            for (float x = -20; x <= 20; x += 5)
                for (float z = 2; z <= 60; z += 5)
                    ((((int)x + (int)z) & 1) == 0 ? fi : bi).Add(new Transform3D(new Basis(Vector3.Up, rw.Range(0, MathF.Tau)), new Vector3(x + rw.Range(-1, 1), -0.15f, z)));
            var mitte = new Vector3(0, 0, 30);
            if (TerrainManager.NadelAktiv) AddChild(TreeModels.NadelHalter(fi, 0, mitte, 10f));
            AddChild(TreeModels.BirkenHalter(bi, 0, mitte, 10f));
        }
        else if (_pp == 20)
        {
            double p2 = PipeSumme();
            GD.Print($"PIPE Probe +{_pp1 - _pp0:0}, Wald danach +{p2 - _pp1:0} (Bäume {(LordSurvival.Env.EnvController.Aus("baumprobe") ? "ohne" : "mit")} Probe), Texturspeicher {Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / 1048576:0} MB, Puffer {Performance.GetMonitor(Performance.Monitor.RenderBufferMemUsed) / 1048576:0} MB, Fichten {(TerrainManager.NadelAktiv ? "an" : "aus")}");
            GetTree().Quit();
        }
    }

    private void Tafel()
    {
        if (_bilder.Count == 0) return;
        int w = _bilder[0].GetWidth() / 2, h = _bilder[0].GetHeight() / 2;
        var t = Image.CreateEmpty(w * _bilder.Count + 8 * (_bilder.Count - 1), h, false, Image.Format.Rgb8);
        t.Fill(Colors.Black);
        for (int i = 0; i < _bilder.Count; i++)
        {
            var b = (Image)_bilder[i].Duplicate();
            b.Convert(Image.Format.Rgb8);
            b.Resize(w, h, Image.Interpolation.Lanczos);
            t.BlitRect(b, new Rect2I(0, 0, w, h), new Vector2I(i * (w + 8), 0));
        }
        t.SavePng(Path.Combine(_out, $"{_name}_tafel.png"));
    }
}
