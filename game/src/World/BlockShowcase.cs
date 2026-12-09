using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Formen-Schau für die Spiel-Vorschau-Szene des Technical Artist (docs/VORSCHAU.md, --klasse LordSurvival.World.BlockShowcase).
/// Baut Formen aus dem Blockkatalog mit demselben Weg wie im Spiel (Structure, Abschnittsnetz, Art.BlockMaterial).
/// Steuerung über Umgebungsvariablen, weil die Szene der Klasse keine Schalter weiterreicht:
///   LS_FORMEN   Kategorie (z. B. „Rampen und Keile“), Gruppe oder Schlüsselliste mit Komma; Standard: Querschnitt aller Kategorien
///   LS_MAT      Baustoff (holz, ziegel, beton …), Standard ziegel
///   LS_STUFE    Zerstörungsstufe 0–4
///   LS_KOLLISION=1  Kollisionsteile als helle Kanten einblenden (Nachweis „Kollision nach Form“)
///   LS_ANZAHL   höchstens so viele Formen (Standard 24), LS_LAGE Lage (rot) für alle Formen
///   LS_WAND     „4x3“: Wand aus diesen Formen nebeneinander und übereinander (Fugen über Formgrenzen)
/// </summary>
public partial class BlockShowcase : Node3D
{
    public override void _Ready()
    {
        string sel = System.Environment.GetEnvironmentVariable("LS_FORMEN") ?? "";
        var mat = Enum.TryParse<BMat>(System.Environment.GetEnvironmentVariable("LS_MAT") ?? "ziegel", true, out var bm) ? bm : BMat.Ziegel;
        int stage = int.TryParse(System.Environment.GetEnvironmentVariable("LS_STUFE"), out var s) ? Math.Clamp(s, 0, 4) : 0;
        bool allStages = System.Environment.GetEnvironmentVariable("LS_STUFE") == "alle";   // Stufen 0–4 nebeneinander, je 7 m versetzt
        int max = int.TryParse(System.Environment.GetEnvironmentVariable("LS_ANZAHL"), out var a) ? a : 24;
        int rot = int.TryParse(System.Environment.GetEnvironmentVariable("LS_LAGE"), out var r) ? r : 0;
        bool col = System.Environment.GetEnvironmentVariable("LS_KOLLISION") == "1";
        string wall = System.Environment.GetEnvironmentVariable("LS_WAND");

        var ids = Select(sel).Take(max).ToList();
        GD.Print($"FORMENSCHAU: {ids.Count} Formen ({sel}), {mat}, Stufe {stage}");
        var st = new Structure(9, "Formenschau", 12);
        float hp = new[] { 1f, 0.7f, 0.45f, 0.2f, 0.06f }[stage];
        var placed = new List<(int id, Vector3 origin, int rot)>();
        var matOf = new Dictionary<int, BMat>();   // Baustoff je Eintrag in placed (sonst LS_MAT)
        var hausOf = new Dictionary<int, byte>();  // Haus-Kennung je Eintrag (LS_NACHBARN), sonst eine für alle
        bool haus = System.Environment.GetEnvironmentVariable("LS_HAUS") == "1";
        bool kamin = System.Environment.GetEnvironmentVariable("LS_KAMIN") == "1";
        if (haus) { House(placed, matOf); HouseDressing(); }
        else if (kamin) Kamin(placed);
        else if (System.Environment.GetEnvironmentVariable("LS_RINNE") == "1") Rinne(placed, matOf);
        else if (System.Environment.GetEnvironmentVariable("LS_NACHBARN") == "1") Nachbarn(placed, matOf, hausOf);
        else if (!string.IsNullOrEmpty(wall))
        {
            var wm = wall.Split('x'); int bw = int.Parse(wm[0]), bh = int.Parse(wm[1]);
            // LS_MISCH=1: zwischen je zwei Formen ein Vollwürfel (Fugen zwischen ungleichen Formen: Schräge an Würfel, Rund an Platte …)
            bool mix = System.Environment.GetEnvironmentVariable("LS_MISCH") == "1";
            int step = mix ? 2 : 1;
            for (int y = 0; y < bh; y++) for (int x = 0; x < bw; x++)
            {
                int id = ids.Count == 0 ? 0 : ids[(y * bw + x) % ids.Count];
                placed.Add((id, new Vector3(x * step - bw * step / 2f, y, 0), rot));
                if (mix && x < bw - 1) placed.Add((0, new Vector3(x * step + 1 - bw * step / 2f, y, 0), 0));
            }
        }
        else
        {
            int cols = (int)MathF.Ceiling(MathF.Sqrt(ids.Count * 1.6f));
            for (int i = 0; i < ids.Count; i++)
            {
                int cx = i % cols, cz = i / cols;
                placed.Add((ids[i], new Vector3((cx - cols / 2f) * 1.6f, 0, -cz * 1.6f), rot));
            }
        }
        byte tag0 = System.Environment.GetEnvironmentVariable("LS_OHNE_KENNUNG") == "1" ? (byte)0 : Structure.HausHash(Vector3.Zero);   // Vorschau = ein Haus: Lack/Tapete einheitlich (CUSTOM0.g)
        var hps = new[] { 1f, 0.7f, 0.45f, 0.2f, 0.06f };
        for (int sg = allStages ? 0 : stage; sg <= (allStages ? 4 : stage); sg++)
            for (int pi = 0; pi < placed.Count; pi++)
            {
                var (id, o, ro) = placed[pi];
                var oo = allStages ? o + new Vector3(sg * 7f, 0, 0) : o;
                st.HausTag = tag0 == 0 ? (byte)0 : hausOf.GetValueOrDefault(pi, tag0);
                int pid = st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (ushort)id, Rot4 = (byte)ro, Mat = Mat.Brick, Block = (sbyte)matOf.GetValueOrDefault(pi, mat), C = oo + new Vector3(0.5f, 0.5f, 0.5f), S = Vector3.One, FloorY = 0, MaxHp = 1000f });
                st.Pieces[pid].Hp = 1000f * hps[sg];
            }
        AddChild(st.Instantiate());
        // Maßstabsfigur (docs/MASSSTAB.md): Spielerkapsel 1,80 m hoch, Ø 0,64 m, neutralgrau, links neben den Formen
        if (System.Environment.GetEnvironmentVariable("LS_FIGUR") != "0")
        {
            float minX = placed.Count > 0 ? placed.Min(q => q.origin.X) : 0, maxZ = placed.Count > 0 ? placed.Max(q => q.origin.Z) : 0;
            for (int sg = 0; sg <= (allStages ? 4 : 0); sg++)
            {
                var fig = new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.32f, Height = 1.8f }, Name = "Massstabsfigur_1_80m" };
                fig.MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.55f, 0.55f), Roughness = 0.8f };
                fig.Position = haus ? new Vector3(-3.3f, 0.9f, -2.3f) : kamin ? new Vector3(-1.6f, 0.9f, 0.3f) : System.Environment.GetEnvironmentVariable("LS_RINNE") == "1" ? new Vector3(-2.6f, 0.9f, 0.5f) : new Vector3(minX - 0.6f + sg * 7f, 0.9f, maxZ + 0.5f);   // in der Ebene der Formen, sonst täuscht die Perspektive
                AddChild(fig);
                GD.Print($"FORMENSCHAU Maßstabsfigur 1,80 m bei {fig.Position.X:0.0} {fig.Position.Z:0.0}");
            }
        }
        if (col) AddChild(CollisionOverlay(placed));
        // Liste für den Bericht
        foreach (var (id, o, _) in placed.Take(64)) GD.Print($"FORMENSCHAU {id} {Blocks.Keys[id]} | {Blocks.Names[id]} | {Blocks.All[id].Cat} | {Blocks.Triangles(id)} Dreiecke | Kollision {Blocks.Shapes[id].Length} Teile | bei {o.X:0.0} {o.Z:0.0}");
    }

    /// <summary>LS_RINNE=1 (Lord 9.12. Dachrinnen): links volle Ziegelwand 4 hoch, rechts (x+6) dünne Wand q_r8_r8_m2 aus gestrichenem Holz.
    /// Überstand (Holz) mit Rinne in Reihe y 3 vor der Wand (z 0); Rinne, Rohr und Schellen sind Beiteile aus Blech.</summary>
    private static void Rinne(List<(int id, Vector3 origin, int rot)> placed, Dictionary<int, BMat> matOf)
    {
        int F(string k) { int i = Blocks.Find(k); if (i < 0) throw new Exception("Form fehlt: " + k); return i; }
        void P(string k, int x, int y, int z, BMat m) { matOf[placed.Count] = m; placed.Add((F(k), new Vector3(x, y, z), 0)); }
        foreach (int ox in new[] { 0, 6 })
        {
            bool thin = ox > 0;
            var wm = thin ? BMat.HolzGestrichen : BMat.Ziegel;
            for (int x = -1; x <= 2; x++)
                for (int y = 0; y < 4; y++)
                {
                    if (thin && x == 0 && y < 3) continue;   // Wandzellen mit Fallrohr
                    P(thin ? "q_r8_r8_m2" : "block", ox + x, y, 1, wm);
                }
            P("dpure_2", ox - 1, 3, 0, BMat.Holz); P("dpura_2", ox, 3, 0, BMat.Holz); P("dpur_2", ox + 1, 3, 0, BMat.Holz); P("dpur_2", ox + 2, 3, 0, BMat.Holz);
            if (!thin) { P("fr_s", ox, 2, 0, BMat.Blech); P("fr_g", ox, 1, 0, BMat.Blech); P("fr_a", ox, 0, 0, BMat.Blech); }
            else { P("fr_s2", ox, 2, 0, BMat.Blech); P("wfr_s", ox, 2, 1, wm); P("wfr_g", ox, 1, 1, wm); P("wfr_a", ox, 0, 1, wm); }
        }
    }

    /// <summary>LS_NACHBARN=1 (Ober-QS #79): zwei benachbarte Holzhäuser (Stülpschalung) je mit eigener Haus-Kennung; A 17 m lang (kreuzt sicher eine 16-m-Zellgrenze),
    /// B daneben. LS_OHNE_KENNUNG=1 zeigt den alten Stand (Lack je 16-m-Weltzelle).</summary>
    private static void Nachbarn(List<(int id, Vector3 origin, int rot)> placed, Dictionary<int, BMat> matOf, Dictionary<int, byte> hausOf)
    {
        int blk = Blocks.Find("block");
        void Haus(int x0, int x1, int z0, int z1, byte tag)
        {
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                    for (int y = 0; y < 4; y++)
                    {
                        bool rand = x == x0 || x == x1 || z == z0 || z == z1;
                        if (y < 3 && !rand) continue;
                        hausOf[placed.Count] = tag; matOf[placed.Count] = y == 3 ? BMat.Holz : BMat.HolzGestrichen;
                        placed.Add((blk, new Vector3(x, y, z), 0));
                    }
        }
        Haus(-9, 7, 0, 4, Structure.HausHash(new Vector3(2.5f, 0, 2.5f)));   // 17 m: kreuzt sicher eine 16-m-Zellgrenze
        Haus(10, 14, 0, 4, Structure.HausHash(new Vector3(12.5f, 0, 2.5f)));
    }

    /// <summary>LS_KAMIN=1 (Lord 9.12. „Feuer 1x1 Block“): freie Feuerzelle bei (0,0,0) zwischen Wangen und Rückwand,
    /// darüber „rauchfang“ und zwei „schornstein“. Öffnung nach −z (Lage 0 wie kaminoeffnung).</summary>
    private static void Kamin(List<(int id, Vector3 origin, int rot)> placed)
    {
        int F(string k) { int i = Blocks.Find(k); if (i < 0) throw new Exception("Form fehlt: " + k); return i; }
        void P(string k, int x, int y, int z) => placed.Add((F(k), new Vector3(x, y, z), 0));
        P("block", -1, 0, 0); P("block", 1, 0, 0); P("block", 0, 0, 1);   // Wangen und Rückwand der Feuerzelle
        P("rauchfang", 0, 1, 0);
        P("schornstein", 0, 2, 0); P("schornstein", 0, 3, 0);
    }

    /// <summary>Schaubild (Ober-QS 6.12.): kleines Haus 5 × 4 Felder nur aus Katalogformen – Ziegelwände, Tür aus 2 Zellen,
    /// Fenster, Satteldach 45° aus Dachplatten (Holz), Ziegelgiebel aus Schrägen, Kaminöffnung mit Bogen und Schornstein.</summary>
    private static void House(List<(int id, Vector3 origin, int rot)> placed, Dictionary<int, BMat> matOf)
    {
        int F(string k) { int i = Blocks.Find(k); if (i < 0) throw new Exception("Form fehlt: " + k); return i; }
        void P(string k, int x, int y, int z, int rot = 0, BMat? m = null) { if (m != null) matOf[placed.Count] = m.Value; placed.Add((F(k), new Vector3(x - 2.5f, y, z - 2f), rot)); }
        const int W = 5, D = 4, H = 4;   // Mauer 4 m (Erdgeschoss 3 m + Drempel 1 m), Dach beginnt bei 4 m
        // Ziegelmauer; Tür 0,875 × 2,0 m aus zwei Türöffnungen (außen bündig) mit Ziegelsturz; Sprossenfenster außen bündig, Brüstung 1,0 m
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                for (int z = 0; z < D; z++)
                {
                    bool edge = x == 0 || x == W - 1 || z == 0 || z == D - 1;
                    if (!edge) continue;
                    if (z == 0 && x == 2 && y <= 1) { P("to_7_8_r", x, y, z, 2); continue; }
                    if (z == 0 && (x == 1 || x == 3) && y == 1) { P("sf_k_r", x, y, z, 2, BMat.Holz); continue; }
                    if (x == 0 && z == 2 && y == 1) { P("sf_k_r", x, y, z, 1, BMat.Holz); continue; }
                    if (z == D - 1 && x == 3 && y == 0) { P("kaminoeffnung_bogen", x, y, z, 0); continue; }
                    if (z == D - 1 && x == 3 && y >= 1) { P("schornstein", x, y, z, 0); continue; }
                    P("block", x, y, z);
                }
        // Außensockel (Beton) rundum außer vor der Tür, Außenecken geschlossen
        for (int x = 0; x < W; x++) { if (x != 2) P("sockel_a", x, 0, -1, 0, BMat.Beton); P("sockel_a", x, 0, D, 2, BMat.Beton); }
        for (int z = 0; z < D; z++) { P("sockel_a", -1, 0, z, 3, BMat.Beton); P("sockel_a", W, 0, z, 1, BMat.Beton); }
        P("sockel_e", -1, 0, -1, 0, BMat.Beton); P("sockel_e", W, 0, -1, 1, BMat.Beton); P("sockel_e", W, 0, D, 2, BMat.Beton); P("sockel_e", -1, 0, D, 3, BMat.Beton);
        // Satteldach 45° aus Holz-Dachplatten, First über z = 2. Überstand 0,5 m: an der Traufe dpu (halbe Tiefe, Stirnbrett),
        // am Ortgang Platten halber Breite; Zwickel (dpz) unter jedem Zellübergang, damit die Untersicht glatt durchläuft.
        // Halbe Breite liegt bei x 0…0,5; zur Hauswand hin: Spalte −1 braucht x 0,5…1 (Spiegeln), rot 2 dreht x ebenfalls um.
        int Lg(int rot, bool high) => rot | ((high ^ rot == 2) ? 32 : 0);
        for (int x = -1; x <= W; x++)
        {
            bool over = x == -1 || x == W;
            string sfx = over ? "_h" : "";
            bool high = x == -1;
            int r0 = over ? Lg(0, high) : 0, r2 = over ? Lg(2, high) : 2;
            P("dpu_2" + sfx, x, H - 1, -1, r0, BMat.Holz); P("dpu_2" + sfx, x, H - 1, D, r2, BMat.Holz);
            bool gable = x == 0 || x == W - 1;
            if (!gable)
            {
                P("dp_0_8_2" + sfx, x, H, 0, r0, BMat.Holz); P("dp_0_8_2" + sfx, x, H + 1, 1, r0, BMat.Holz);
                P("dp_0_8_2" + sfx, x, H + 1, 2, r2, BMat.Holz);
                if (x != 3) P("dp_0_8_2" + sfx, x, H, 3, r2, BMat.Holz);
                // Zwickel: im Dachraum der Hausspalten unsichtbar, am Ortgang Teil der Untersicht
                P("dpz_2" + sfx, x, H, 1, r0, BMat.Holz); P("dpz_2" + sfx, x, H, 2, r2, BMat.Holz);
                if (over) { P("dpz_2" + sfx, x, H - 1, 0, r0, BMat.Holz); P("dpz_2" + sfx, x, H - 1, 3, r2, BMat.Holz); }
            }
        }
        // Holzgiebel über der Ziegelmauer: Schrägen bündig mit der Dachfläche, darunter Vollblöcke
        foreach (int x in new[] { 0, W - 1 })
        {
            P("schraege", x, H, 0, 0, BMat.Holz); P("block", x, H, 1, 0, BMat.Holz); P("block", x, H, 2, 0, BMat.Holz); P("schraege", x, H, 3, 2, BMat.Holz);
            P("schraege", x, H + 1, 1, 0, BMat.Holz); P("schraege", x, H + 1, 2, 2, BMat.Holz);
        }
        // Schornstein bis 7 m, Abdeckplatte (Beton)
        for (int y = H; y < H + 3; y++) P("schornstein", 3, y, 3);
        P("boden", 3, H + 3, 3, 0, BMat.Beton);
    }

    /// <summary>Spielobjekte, die keine Blockform sind (Türblatt wie in Häusern, Glasscheiben mit Art.Glass) – nur im Schaubild.</summary>
    private void HouseDressing()
    {
        void Box(Vector3 c, Vector3 size, Material m)
        { AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = m, Position = c }); }
                // Türblatt geschlossen in der außen bündigen Öffnung (lichte 0,875 × 2,0 m), 3 cm hinter der Außenflucht
        Box(new Vector3(0, 0.995f, -1.92f), new Vector3(0.86f, 1.97f, 0.05f), Art.Wood);
        // matte Scheibe (Art.Glass spiegelt im Schaubild die Laibung und liest sich wie ein Loch)
        var glass = new StandardMaterial3D { AlbedoColor = new Color(0.2f, 0.23f, 0.24f), Roughness = 0.12f, Metallic = 0.15f };
        // Scheiben in den Sprossenfenstern (Rahmen außen bündig, Rand-Variante)
        foreach (float x in new[] { -1f, 1f }) Box(new Vector3(x, 1.5f, -1.875f), new Vector3(0.74f, 0.74f, 0.01f), glass);
        Box(new Vector3(-2.375f, 1.5f, 0.5f), new Vector3(0.01f, 0.74f, 0.74f), glass);
    }

    private static IEnumerable<int> Select(string sel)
    {
        if (string.IsNullOrWhiteSpace(sel))
        {
            // Querschnitt: aus jeder Kategorie die ersten Gruppen
            foreach (var c in Blocks.Categories)
                foreach (var g in Blocks.All.Where(d => d.Cat == c).GroupBy(d => d.Group).Take(2))
                    yield return g.First().Id;
            yield break;
        }
        if (sel.Contains(',') || Blocks.Find(sel) >= 0)
        {
            foreach (var k in sel.Split(',')) { int i = Blocks.Find(k.Trim()); if (i >= 0) yield return i; }
            yield break;
        }
        foreach (var d in Blocks.All.Where(d => d.Cat == sel || d.Group == sel)) yield return d.Id;
    }

    /// <summary>Kanten aller Kollisionsteile (dieselben konvexen Teile wie die Kollision), unbeleuchtet und immer sichtbar.</summary>
    private static MeshInstance3D CollisionOverlay(List<(int id, Vector3 origin, int rot)> placed)
    {
        var im = new ImmediateMesh();
        im.SurfaceBegin(Mesh.PrimitiveType.Lines);
        foreach (var (id, o, ro) in placed)
            foreach (var p in Blocks.Shapes[id])
            {
                var w = Blocks.WorldPoints(p, o, ro);
                var done = new HashSet<(int, int)>();
                foreach (var f in p.F)
                    for (int k = 0; k < f.Length; k++)
                    {
                        int u = f[k], v = f[(k + 1) % f.Length];
                        if (!done.Add((Math.Min(u, v), Math.Max(u, v)))) continue;
                        im.SurfaceAddVertex(w[u]); im.SurfaceAddVertex(w[v]);
                    }
            }
        im.SurfaceEnd();
        var m = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.2f, 1f, 0.9f), NoDepthTest = true };
        return new MeshInstance3D { Mesh = im, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }
}
