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
        bool haus = System.Environment.GetEnvironmentVariable("LS_HAUS") == "1";
        if (haus) { House(placed, matOf); HouseDressing(); }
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
        var hps = new[] { 1f, 0.7f, 0.45f, 0.2f, 0.06f };
        for (int sg = allStages ? 0 : stage; sg <= (allStages ? 4 : stage); sg++)
            for (int pi = 0; pi < placed.Count; pi++)
            {
                var (id, o, ro) = placed[pi];
                var oo = allStages ? o + new Vector3(sg * 7f, 0, 0) : o;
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
                fig.Position = haus ? new Vector3(-3.4f, 0.9f, -3.4f) : new Vector3(minX - 0.6f + sg * 7f, 0.9f, maxZ + 0.5f);   // in der Ebene der Formen, sonst täuscht die Perspektive
                AddChild(fig);
                GD.Print($"FORMENSCHAU Maßstabsfigur 1,80 m bei {fig.Position.X:0.0} {fig.Position.Z:0.0}");
            }
        }
        if (col) AddChild(CollisionOverlay(placed));
        // Liste für den Bericht
        foreach (var (id, o, _) in placed.Take(64)) GD.Print($"FORMENSCHAU {id} {Blocks.Keys[id]} | {Blocks.Names[id]} | {Blocks.All[id].Cat} | {Blocks.Triangles(id)} Dreiecke | Kollision {Blocks.Shapes[id].Length} Teile | bei {o.X:0.0} {o.Z:0.0}");
    }

    /// <summary>Schaubild (Ober-QS 6.12.): kleines Haus 5 × 4 Felder nur aus Katalogformen – Ziegelwände, Tür aus 2 Zellen,
    /// Fenster, Satteldach 45° aus Dachplatten (Holz), Ziegelgiebel aus Schrägen, Kaminöffnung mit Bogen und Schornstein.</summary>
    private static void House(List<(int id, Vector3 origin, int rot)> placed, Dictionary<int, BMat> matOf)
    {
        int F(string k) { int i = Blocks.Find(k); if (i < 0) throw new Exception("Form fehlt: " + k); return i; }
        void P(string k, int x, int y, int z, int rot = 0, BMat? m = null) { if (m != null) matOf[placed.Count] = m.Value; placed.Add((F(k), new Vector3(x - 2.5f, y, z - 2f), rot)); }
        const int W = 5, D = 4;
        // Erdgeschoss 3 m, Ziegel; Tür (2 Zellen, Holz) vorn Mitte; Sprossenfenster (Holz, außen bündig) vorn 2× und an der linken Seite
        for (int y = 0; y < 3; y++)
            for (int x = 0; x < W; x++)
                for (int z = 0; z < D; z++)
                {
                    bool edge = x == 0 || x == W - 1 || z == 0 || z == D - 1;
                    if (!edge) continue;
                    if (z == 0 && x == 2 && y == 0) { P("tuer", x, y, z, 0, BMat.Holz); continue; }
                    if (z == 0 && x == 2 && y == 1) { P("tuer_sturz", x, y, z, 0, BMat.Holz); continue; }
                    if (z == 0 && (x == 1 || x == 3) && y == 1) { P("sf_k_r", x, y, z, 2, BMat.Holz); continue; }
                    if (x == 0 && z == 2 && y == 1) { P("sf_k_r", x, y, z, 1, BMat.Holz); continue; }
                    if (z == D - 1 && x == 3 && y == 0) { P("kaminoeffnung_bogen", x, y, z, 0); continue; }
                    if (z == D - 1 && x == 3 && y >= 1) { P("schornstein", x, y, z, 0); continue; }
                    P("block", x, y, z);
                }
        // Außensockel (Beton) rundum außer vor der Tür
        for (int x = 0; x < W; x++) { if (x != 2) P("sockel_a", x, 0, -1, 0, BMat.Beton); P("sockel_a", x, 0, D, 2, BMat.Beton); }
        for (int z = 0; z < D; z++) { P("sockel_a", -1, 0, z, 3, BMat.Beton); P("sockel_a", W, 0, z, 1, BMat.Beton); }
        // Satteldach 45° aus Holz-Dachplatten, First über z = 2; Überstand 1 Zelle an Traufe (z = -1, z = D) und Ortgang (x = -1, x = W)
        for (int x = -1; x <= W; x++)
        {
            P("dp_0_8_2", x, 2, -1, 0, BMat.Holz); P("dp_0_8_2", x, 2, D, 2, BMat.Holz);
            if (x == 0 || x == W - 1) continue;
            P("dp_0_8_2", x, 3, 0, 0, BMat.Holz); P("dp_0_8_2", x, 4, 1, 0, BMat.Holz);
            P("dp_0_8_2", x, 4, 2, 2, BMat.Holz);
            if (x != 3) P("dp_0_8_2", x, 3, 3, 2, BMat.Holz);
        }
        // Giebeldreieck in Holz (Holzgiebel über Ziegelmauer): Schrägen bündig mit der Dachfläche, darunter Vollblöcke
        foreach (int x in new[] { 0, W - 1 })
        {
            P("schraege", x, 3, 0, 0, BMat.Holz); P("block", x, 3, 1, 0, BMat.Holz); P("block", x, 3, 2, 0, BMat.Holz); P("schraege", x, 3, 3, 2, BMat.Holz);
            P("schraege", x, 4, 1, 0, BMat.Holz); P("schraege", x, 4, 2, 2, BMat.Holz);
        }
        // Schornstein bis 6 m, Abdeckplatte (Beton)
        for (int y = 3; y < 6; y++) P("schornstein", 3, y, 3);
        P("boden", 3, 6, 3, 0, BMat.Beton);
    }

    /// <summary>Spielobjekte, die keine Blockform sind (Türblatt wie in Häusern, Glasscheiben mit Art.Glass) – nur im Schaubild.</summary>
    private void HouseDressing()
    {
        void Box(Vector3 c, Vector3 size, Material m)
        { AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = m, Position = c }); }
        // Türblatt, angelehnt geöffnet (Zelle x = 2 → Weltmitte x = 0, Wandmitte z = -1,5; lichte Breite 0,80, Höhe 1,875)
        var leaf = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.78f, 1.86f, 0.05f) }, MaterialOverride = Art.Wood };
        var hinge = new Node3D { Position = new Vector3(-0.4f, 0.94f, -1.5f), RotationDegrees = new Vector3(0, 25, 0) };
        leaf.Position = new Vector3(0.39f, 0, 0);
        hinge.AddChild(leaf); AddChild(hinge);
        // matte Scheibe (Art.Glass spiegelt im Schaubild die Laibung und liest sich wie ein Loch)
        var glass = new StandardMaterial3D { AlbedoColor = new Color(0.13f, 0.15f, 0.17f), Roughness = 0.3f, Metallic = 0f };
        // Scheiben in den Sprossenfenstern (Rahmen außen bündig, Rand-Variante)
        foreach (float x in new[] { -1.5f, 1.5f }) Box(new Vector3(x, 1.5f, -1.875f), new Vector3(0.76f, 0.76f, 0.01f), glass);
        Box(new Vector3(-2.375f, 1.5f, 0.5f), new Vector3(0.01f, 0.76f, 0.76f), glass);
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
