using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Bäume (Kapitel 04a, M6): Fichte mit unregelmäßigen, hängenden Astetagen und Laubbaum mit Stammgabelung,
/// Hauptästen und einer Krone aus Laubbüscheln. Zwei Flächen je Baum (Rinde, Laub); das Laub bewegt sich im Wind
/// (shaders/foliage.gdshader). Die alten Grundkörper bleiben als ferne Stufe.
/// </summary>
public static class TreeModels
{
    private static ShaderMaterial _foliage, _bark;

    private static ShaderMaterial Foliage()
    {
        if (_foliage != null) return _foliage;
        _foliage = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/foliage.gdshader") };
        return _foliage;
    }

    private static ShaderMaterial BarkMat()
    {
        if (_bark != null) return _bark;
        _bark = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/foliage.gdshader") };
        _bark.SetShaderParameter("is_bark", true);
        return _bark;
    }

    private static void Tri(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
    {
        st.SetColor(ca); st.AddVertex(a);
        st.SetColor(cb); st.AddVertex(b);
        st.SetColor(cc); st.AddVertex(c);
    }

    /// <summary>Kegelstumpf zwischen zwei Punkten (Stamm, Ast), Ende offen.</summary>
    private static void Limb(SurfaceTool st, Vector3 a, Vector3 b, float ra, float rb, int sides, Color col)
    {
        var axis = (b - a).Normalized();
        var side = axis.Cross(MathF.Abs(axis.Y) > 0.9f ? Vector3.Right : Vector3.Up).Normalized();
        var fwd = axis.Cross(side);
        for (int k = 0; k < sides; k++)
        {
            float a0 = k * MathF.Tau / sides, a1 = (k + 1) * MathF.Tau / sides;
            var d0 = side * MathF.Cos(a0) + fwd * MathF.Sin(a0); var d1 = side * MathF.Cos(a1) + fwd * MathF.Sin(a1);
            var p0 = a + d0 * ra; var p1 = a + d1 * ra; var q0 = b + d0 * rb; var q1 = b + d1 * rb;
            var dark = col.Darkened(0.15f);
            Tri(st, p0, q1, p1, col, dark, col);
            Tri(st, p0, q0, q1, col, dark, dark);
        }
    }

    /// <summary>Fichte, rund 12–13 m bei Maßstab 1: Stamm, 11 Astetagen mit 7–9 hängenden Zweigfächern, Spitze.</summary>
    public static ArrayMesh Pine(int seed)
    {
        var r = new Rng((ulong)seed * 7919 + 3);
        var bark = new SurfaceTool(); bark.Begin(Mesh.PrimitiveType.Triangles);
        var leaf = new SurfaceTool(); leaf.Begin(Mesh.PrimitiveType.Triangles);
        var barkCol = new Color(0.30f, 0.23f, 0.18f);
        Limb(bark, new Vector3(0, -0.3f, 0), new Vector3(0, 4f, 0), 0.24f, 0.17f, 8, barkCol);
        Limb(bark, new Vector3(0, 4f, 0), new Vector3(0, 12.6f, 0), 0.17f, 0.03f, 6, barkCol);
        const int layers = 11;
        for (int l = 0; l < layers; l++)
        {
            float t = l / (float)(layers - 1);
            float h = 2.4f + t * 9.6f + r.Range(-0.2f, 0.2f);
            float rad = (1f - t) * 2.6f + 0.35f + r.Range(-0.15f, 0.15f);
            int fans = 9 - (int)(t * 3);
            float rot = r.Range(0, MathF.Tau);
            for (int f = 0; f < fans; f++)
            {
                float ang = rot + f * MathF.Tau / fans + r.Range(-0.2f, 0.2f);
                var dir = new Vector3(MathF.Cos(ang), 0, MathF.Sin(ang));
                var perp = new Vector3(-dir.Z, 0, dir.X);
                float len = rad * r.Range(0.8f, 1.1f), droop = 0.35f + len * 0.22f, wid = MathF.Min(0.9f, len * 0.42f);
                var root = new Vector3(0, h, 0) + dir * 0.1f;
                var tip = root + dir * len - Vector3.Up * droop;
                var mid = root + dir * (len * 0.55f) - Vector3.Up * (droop * 0.35f);
                var l0 = mid + perp * wid - Vector3.Up * 0.12f; var r0 = mid - perp * wid - Vector3.Up * 0.12f;
                var ridge = mid + Vector3.Up * 0.18f;
                var under = mid - Vector3.Up * 0.32f;
                // innen dunkel, Spitzen hell und frischer
                float v = r.Range(0.85f, 1.12f);
                var cIn = new Color(0.035f, 0.065f, 0.04f) * v; var cMid = new Color(0.06f, 0.11f, 0.06f) * v; var cTip = new Color(0.10f, 0.16f, 0.07f) * v;
                cIn.A = 0f; cMid.A = 0.5f; cTip.A = 1f;   // Alpha = Abstand vom Stamm (für den Wind)
                Tri(leaf, root, l0, ridge, cIn, cMid, cMid); Tri(leaf, ridge, l0, tip, cMid, cMid, cTip);
                Tri(leaf, root, ridge, r0, cIn, cMid, cMid); Tri(leaf, ridge, tip, r0, cMid, cTip, cMid);
                Tri(leaf, root, under, l0, cIn, cIn, cMid); Tri(leaf, l0, under, tip, cMid, cIn, cTip);
                Tri(leaf, root, r0, under, cIn, cMid, cIn); Tri(leaf, under, r0, tip, cIn, cMid, cTip);
            }
        }
        // Spitze
        var top = new Vector3(0, 13.2f, 0);
        for (int k = 0; k < 6; k++)
        {
            float a0 = k * MathF.Tau / 6, a1 = (k + 1) * MathF.Tau / 6;
            var p0 = new Vector3(MathF.Cos(a0) * 0.45f, 11.6f, MathF.Sin(a0) * 0.45f); var p1 = new Vector3(MathF.Cos(a1) * 0.45f, 11.6f, MathF.Sin(a1) * 0.45f);
            var c0 = new Color(0.08f, 0.14f, 0.07f, 0.6f);
            Tri(leaf, p0, top, p1, c0, c0, c0);
        }
        return Finish(bark, leaf);
    }

    /// <summary>Laubbaum, rund 11 m: Stamm gabelt sich bei 2,5–3,5 m in 3–4 Hauptäste, Krone aus 11–14 Laubbüscheln.</summary>
    public static ArrayMesh Broad(int seed)
    {
        var r = new Rng((ulong)seed * 104729 + 11);
        var bark = new SurfaceTool(); bark.Begin(Mesh.PrimitiveType.Triangles);
        var leaf = new SurfaceTool(); leaf.Begin(Mesh.PrimitiveType.Triangles);
        var barkCol = new Color(0.28f, 0.25f, 0.21f);
        float fork = r.Range(2.5f, 3.5f);
        Limb(bark, new Vector3(0, -0.3f, 0), new Vector3(0.05f, fork, 0), 0.3f, 0.22f, 8, barkCol);
        int mains = 3 + r.Int(0, 2);
        var ends = new List<Vector3>();
        float rot = r.Range(0, MathF.Tau);
        for (int m = 0; m < mains; m++)
        {
            float ang = rot + m * MathF.Tau / mains + r.Range(-0.3f, 0.3f);
            var dir = new Vector3(MathF.Cos(ang), 0, MathF.Sin(ang));
            var a = new Vector3(0.05f, fork, 0);
            var b = a + dir * r.Range(1.4f, 2.2f) + Vector3.Up * r.Range(2.2f, 3.2f);
            var c = b + dir * r.Range(0.6f, 1.3f) + Vector3.Up * r.Range(1.6f, 2.6f);
            Limb(bark, a, b, 0.17f, 0.11f, 6, barkCol);
            Limb(bark, b, c, 0.11f, 0.05f, 5, barkCol);
            // Seitenast
            var sd = new Vector3(-dir.Z, 0, dir.X) * (r.Chance(0.5) ? 1 : -1);
            var s1 = b + sd * r.Range(1.0f, 1.6f) + Vector3.Up * r.Range(0.6f, 1.4f) + dir * 0.4f;
            Limb(bark, b, s1, 0.07f, 0.03f, 4, barkCol);
            ends.Add(c); ends.Add(s1); ends.Add((b + c) / 2 + dir * 0.6f);
        }
        // Krone: Büschel an den Astenden und auf der Hülle, unten flacher
        var center = new Vector3(0, fork + 4.2f, 0);
        int extra = 4 + r.Int(0, 3);
        for (int k = 0; k < extra; k++)
        {
            float ang = r.Range(0, MathF.Tau), el = r.Range(-0.2f, 1.1f);
            ends.Add(center + new Vector3(MathF.Cos(ang) * MathF.Cos(el) * 3.2f, MathF.Sin(el) * 2.4f, MathF.Sin(ang) * MathF.Cos(el) * 3.2f));
        }
        var noise = new Noise2((ulong)seed + 5);
        foreach (var e in ends)
        {
            float sz = r.Range(1.3f, 2.0f);
            float v = r.Range(0.85f, 1.15f);
            Clump(leaf, e, new Vector3(sz, sz * 0.8f, sz), noise, v, MathF.Min(1f, e.DistanceTo(new Vector3(0, e.Y, 0)) / 4f));
        }
        return Finish(bark, leaf);
    }

    /// <summary>Laubbüschel: verbeulte Kugel (7 × 5), unten dunkler, oben sonnig; Alpha = Abstand vom Stamm.</summary>
    private static void Clump(SurfaceTool st, Vector3 c, Vector3 rad, Noise2 noise, float v, float reach)
    {
        const int seg = 7, rings = 5;
        var pts = new Vector3[rings + 1, seg];
        var cols = new Color[rings + 1, seg];
        for (int i = 0; i <= rings; i++)
        {
            float phi = MathF.PI * i / rings;
            for (int k = 0; k < seg; k++)
            {
                float th = MathF.Tau * k / seg + i * 0.4f;
                var d = new Vector3(MathF.Sin(phi) * MathF.Cos(th), MathF.Cos(phi), MathF.Sin(phi) * MathF.Sin(th));
                float bump = 0.8f + 0.45f * noise.Get(c.X * 3 + d.X * 2.3f, c.Z * 3 + d.Z * 2.3f + d.Y * 1.7f);
                pts[i, k] = c + new Vector3(d.X * rad.X, d.Y * rad.Y, d.Z * rad.Z) * bump;
                float sun = 0.55f + 0.45f * (d.Y * 0.5f + 0.5f);
                var col = new Color(0.085f, 0.12f, 0.04f) * (sun * v * (0.85f + 0.3f * bump - 0.15f));
                col.A = reach;
                cols[i, k] = col;
            }
        }
        for (int i = 0; i < rings; i++)
            for (int k = 0; k < seg; k++)
            {
                int k1 = (k + 1) % seg;
                Tri(st, pts[i, k], pts[i + 1, k], pts[i, k1], cols[i, k], cols[i + 1, k], cols[i, k1]);
                Tri(st, pts[i, k1], pts[i + 1, k], pts[i + 1, k1], cols[i, k1], cols[i + 1, k], cols[i + 1, k1]);
            }
    }

    private static ArrayMesh Finish(SurfaceTool bark, SurfaceTool leaf)
    {
        bark.GenerateNormals();
        leaf.GenerateNormals();
        var m = bark.Commit();
        leaf.Commit(m);
        m.SurfaceSetMaterial(0, BarkMat());
        m.SurfaceSetMaterial(1, Foliage());
        return m;
    }

    // ---------------- Stufe 5 Endgrafik: Scan-Birken (FC_BirchTreeSample, Fab-Standard, nur privat; tools/baeume/birken_umwandeln.py) ----------------

    /// <summary>Große Birken (Waldbild); Höhe im Modell 15–31 m, im Spiel × 0,7 × Instanzmaß.</summary>
    public static readonly string[] BirkenNamen = { "birke_01", "birke_02", "birke_03", "birke_04", "birke_05", "birke_06", "birke_07", "birke_08" };
    /// <summary>Jungbirken (Unterholz, Waldrand, Ruinenbewuchs).</summary>
    public static readonly string[] JungbirkenNamen = { "birke_jung_01", "birke_jung_02", "birke_jung_03" };
    private const string BirkenPfad = "res://assets/baeume/birke/";
    /// <summary>Waldboden-Streugut aus Poly Haven (CC0): Farne (fern_02) und trockene Äste (dry_branches_medium_01),
    /// umgewandelt mit tools/baeume/waldboden_umwandeln.py nach assets/baeume/boden/.</summary>
    public static readonly string[] FarnNamen = { "farn_01", "farn_02", "farn_03", "farn_04" };
    public static readonly string[] TotastNamen = { "aeste_01", "aeste_02", "aeste_03" };
    private const string BodenPfad = "res://assets/baeume/boden/";
    /// <summary>Spielnachweis (Prüfliste W): Summe der im Spiel gesetzten Farne seit Start (Logzeile im Bildmodus).</summary>
    public static int FarneGesetzt;
    private static readonly Dictionary<string, Mesh> _boden = new();

    /// <summary>Waldboden-Scans (Quixel Megascans über Fab, Fab Standard License, nur privat): Totholz, Stümpfe, Moosfelsen,
    /// vereinfacht mit tools/baeume/waldboden_scans_blender.py; Material setzt <see cref="BodenScanMat"/>. LS_AUS=bodenscans = ohne.</summary>
    public static readonly string[] BodenScanNadel = { "stumpf_fichte_01", "stumpf_fichte_02", "stamm_01", "stamm_02", "stamm_tot_01", "aeste_fichte_01", "fels_01", "fels_moos_01" };
    public static readonly string[] BodenScanLaub = { "stamm_birke_01", "stumpf_moos_01", "stumpf_moos_02", "stamm_01", "fels_moos_01", "fels_moos_02" };
    public static bool BodenScansAktiv => !LordSurvival.Env.EnvController.Aus("bodenscans");
    public static IEnumerable<string> BodenScanNamen => BodenScanNadel.Concat(BodenScanLaub).Distinct();
    /// <summary>Spielnachweis: im Spiel gesetzte Boden-Scans seit Start.</summary>
    public static int BodenScansGesetzt;

    /// <summary>Tonangleich je Scan (Cloud-Bild R3: Moosfelsen fast schwarz, Fichtenast-Haufen zu orange).</summary>
    private static readonly Dictionary<string, Color> BodenScanTon = new()
    {
        ["fels_moos_01"] = new Color(1.35f, 1.55f, 1.3f), ["fels_moos_02"] = new Color(1.35f, 1.55f, 1.3f),
        ["aeste_fichte_01"] = new Color(0.78f, 0.92f, 1.15f),
        ["zapfen"] = new Color(0.82f, 0.72f, 0.62f),
    };

    private static readonly Dictionary<string, Material> _bodenMat = new();
    /// <summary>Scan-Material mit Bodenanschluss (shaders/boden_scan.gdshader): Fuß geht in den Geländeboden über,
    /// Oberseiten tragen Streu (Nadelwald Lage 2 Waldboden, Laubwald Lage 1 Buchenlaub, Ton wie Art.GroundTone).</summary>
    private static Material BodenScanMat(string name, bool nadel = true)
    {
        string key = name + (nadel ? "|n" : "|l");
        if (_bodenMat.TryGetValue(key, out var vorh)) return vorh;
        var sm = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/boden_scan.gdshader") };
        name = name.Replace("_klein", "");   // Kleinzeug: vereinfachtes Netz, gleiche Texturen wie das große Stück
        if (name.StartsWith("zapfen_")) name = "zapfen";   // alle 6 Zapfen teilen einen Atlas
        sm.SetShaderParameter("albedo_tex", GD.Load<Texture2D>(BodenPfad + name + "_albedo.webp"));
        sm.SetShaderParameter("normal_tex", GD.Load<Texture2D>(BodenPfad + name + "_normal.webp"));
        sm.SetShaderParameter("orm_tex", GD.Load<Texture2D>(BodenPfad + name + "_orm.webp"));
        var t = BodenScanTon.TryGetValue(name, out var ton) ? ton : Colors.White;
        sm.SetShaderParameter("ton", new Vector3(t.R, t.G, t.B));
        int lage = nadel ? 8 : 10;   // Waldgrund-Lagen (Nadelboden / Moosboden), Lord 18.12. 11:19
        var boden = GD.Load<TextureLayered>("res://assets/materials/ground/boden_albedo.webp");
        if (boden != null) sm.SetShaderParameter("boden_alb", boden);
        else sm.SetShaderParameter("streu", 0f);
        sm.SetShaderParameter("boden_lage", lage);
        sm.SetShaderParameter("boden_ton", Art.GroundTone[lage]);
        if (name == "zapfen") { sm.SetShaderParameter("streu", 0f); sm.SetShaderParameter("angleich", 0.3f); sm.SetShaderParameter("fuss_m", 0.008f); }   // Cloud zp1/zp2: Fußzone (Standard ≫ 5 cm Zapfen) färbte den ganzen Zapfen dunkel wie Boden
        return _bodenMat[key] = sm;
    }

    /// <summary>Je Baum mit 16 % ein Scan-Stück 2–9 m vom Stamm (Stämme liegen, Stümpfe stehen), leicht gekippt und 4 cm eingesunken;
    /// mit Schatten bis 0,45 × nahM (große Stücke schweben sonst).</summary>
    /// <summary>Orte aller zuletzt gestreuten Boden-Scan-Stücke (auch bei LS_AUS=bodenscans berechnet, dann ohne Netz) – für das Bild waldboden_nah,
    /// damit Gegenproben dieselbe Stelle zeigen. Höchstens 4000 Einträge.</summary>
    public static readonly List<Vector3> BodenScanOrte = new();
    private static List<Vector3> BodenScansStreuen(Node3D holder, List<(Transform3D t, Color c)>[] groups, Vector3 center, float nahM, string[] namen, bool nadel, bool setzen = true)
    {
        var orte = new List<Vector3>();
        var r = new Rng((ulong)(Math.Abs(center.X * 11f + center.Z * 23f)) + 777);
        var listen = new List<Transform3D>[namen.Length];
        for (int i = 0; i < listen.Length; i++) listen[i] = new();
        foreach (var gr in groups)
            foreach (var (t, _) in gr)
            {
                if (!r.Chance(0.16)) continue;
                float a = r.Range(0, MathF.Tau), d = r.Range(2f, 9f), sk = r.Range(0.85f, 1.2f);
                var b = new Basis(Vector3.Up, r.Range(0, MathF.Tau)) * new Basis(Vector3.Right, r.Range(-0.05f, 0.05f));
                listen[(int)r.Range(0f, namen.Length - 0.001f)].Add(new Transform3D(b.Scaled(new Vector3(sk, sk, sk)), t.Origin + new Vector3(MathF.Cos(a) * d, -0.09f, MathF.Sin(a) * d)));
            }
        lock (BodenScanOrte)
        {
            foreach (var l in listen) foreach (var tr in l) BodenScanOrte.Add(tr.Origin);
            if (BodenScanOrte.Count > 4000) BodenScanOrte.RemoveRange(0, BodenScanOrte.Count - 4000);
        }
        if (!setzen) { foreach (var l in listen) foreach (var tr in l) orte.Add(tr.Origin); return orte; }
        for (int i = 0; i < namen.Length; i++)
        {
            var m = BodenScan(namen[i]);
            if (m == null) { if (listen[i].Count > 0) GD.PushError($"WALD Boden: {BodenPfad}{namen[i]}.glb fehlt"); continue; }
            if (listen[i].Count == 0) continue;
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = m, InstanceCount = listen[i].Count };
            for (int k = 0; k < listen[i].Count; k++) mm.SetInstanceTransform(k, listen[i][k]);
            holder.AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = BodenScanMat(namen[i], nadel), CastShadow = GeometryInstance3D.ShadowCastingSetting.On, VisibilityRangeEnd = nahM * 0.32f, VisibilityRangeEndMargin = 4f, VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self, Name = "BodenScan_" + i });
            BodenScansGesetzt += listen[i].Count;
            foreach (var tr in listen[i]) orte.Add(tr.Origin);
        }
        return orte;
    }

    /// <summary>Netz eines Waldboden-Scans mit Material, null wenn es fehlt.</summary>
    public static Mesh BodenScan(string name)
    {
        bool neu = !_boden.ContainsKey(name);
        var m = Bodenstueck(name);
        if (neu && m != null) for (int f = 0; f < m.GetSurfaceCount(); f++) m.SurfaceSetMaterial(f, BodenScanMat(name));
        return m;
    }

    /// <summary>Netz eines Waldboden-Stücks (Material aus dem glb), null wenn es fehlt.</summary>
    public static Mesh Bodenstueck(string name)
    {
        if (_boden.TryGetValue(name, out var m)) return m;
        KaltLadungen++;
        string pfad = BodenPfad + name + ".glb";
        var scene = ResourceLoader.Exists(pfad) ? GD.Load<PackedScene>(pfad) : null;
        if (scene != null) { var root = scene.Instantiate(); m = FindMesh(root); root.Free(); }
        _boden[name] = m;
        return m;
    }

    /// <summary>Je Baum 0–4 Farne (0,8–3,2 m vom Stamm, Maß 1,3–2,3) und mit 35 % ein Totast; feste Saat je Abschnitt.</summary>
    private static void WaldbodenStreuen(Node3D holder, List<(Transform3D t, Color c)>[] groups, Vector3 center, float nahM, bool nadel)
    {
        var scanOrte = BodenScansStreuen(holder, groups, center, nahM, nadel ? BodenScanNadel : BodenScanLaub, nadel, BodenScansAktiv);   // ohne Scans gleiche Orte (Bodendecker/Bild gleich)
        var r = new Rng((ulong)(Math.Abs(center.X * 17f + center.Z * 5f)) + 4242);
        var farn = new List<Transform3D>[FarnNamen.Length]; var ast = new List<Transform3D>[TotastNamen.Length];
        for (int i = 0; i < farn.Length; i++) farn[i] = new();
        for (int i = 0; i < ast.Length; i++) ast[i] = new();
        foreach (var gr in groups)
            foreach (var (t, _) in gr)
            {
                int anz = r.Chance(0.25) ? 0 : 1 + (int)(r.Range(0f, 3.99f));
                for (int q = 0; q < anz; q++)
                {
                    float a = r.Range(0, MathF.Tau), d = r.Range(0.8f, 3.2f), sk = r.Range(1.3f, 2.3f);
                    var o = t.Origin + new Vector3(MathF.Cos(a) * d, -0.08f, MathF.Sin(a) * d);
                    farn[(int)r.Range(0f, FarnNamen.Length - 0.001f)].Add(new Transform3D(new Basis(Vector3.Up, r.Range(0, MathF.Tau)).Scaled(new Vector3(sk, sk * r.Range(0.85f, 1.15f), sk)), o));
                }
                if (r.Chance(0.35))
                {
                    float a = r.Range(0, MathF.Tau), d = r.Range(0.6f, 2.8f), sk = r.Range(0.8f, 1.3f);
                    var o = t.Origin + new Vector3(MathF.Cos(a) * d, -0.03f, MathF.Sin(a) * d);
                    ast[(int)r.Range(0f, TotastNamen.Length - 0.001f)].Add(new Transform3D(new Basis(Vector3.Up, r.Range(0, MathF.Tau)).Scaled(new Vector3(sk, sk, sk)), o));
                }
            }
        // Lord 18.12. „aufgesetzt“: jedes Scan-Stück wächst ein (2–4 Farne + Totast dicht am Fuß)
        foreach (var o0 in scanOrte)
        {
            int anz = 2 + (int)r.Range(0f, 2.99f);
            for (int q = 0; q < anz; q++)
            {
                float a = r.Range(0, MathF.Tau), d = r.Range(0.5f, 1.6f), sk = r.Range(1.0f, 1.8f);
                farn[(int)r.Range(0f, FarnNamen.Length - 0.001f)].Add(new Transform3D(new Basis(Vector3.Up, r.Range(0, MathF.Tau)).Scaled(new Vector3(sk, sk, sk)), o0 + new Vector3(MathF.Cos(a) * d, 0.01f, MathF.Sin(a) * d)));
            }
            if (r.Chance(0.6))
            {
                float a = r.Range(0, MathF.Tau), d = r.Range(0.3f, 1.2f);
                ast[(int)r.Range(0f, TotastNamen.Length - 0.001f)].Add(new Transform3D(new Basis(Vector3.Up, r.Range(0, MathF.Tau)), o0 + new Vector3(MathF.Cos(a) * d, 0.06f, MathF.Sin(a) * d)));
            }
        }
        // Kleinzeug (Lord 18.12. 11:19 „maximal 5, natürlicher“): Steine und Moossteine als echte 3D-Teile, 2–5 je Baum
        // 0,5–8 m vom Stamm, klein skaliert und halb eingesunken, Bodenanschluss-Material wie die Scans, nur nah ohne Schatten.
        if (BodenScansAktiv)
        {
            var kl = new List<Transform3D>[KleinNamen.Length];
            for (int i = 0; i < kl.Length; i++) kl[i] = new();
            foreach (var gr in groups) foreach (var (t, _) in gr)
            {
                int anz = 2 + (int)r.Range(0f, 3.99f);
                for (int q = 0; q < anz; q++)
                {
                    int art = (int)r.Range(0f, KleinNamen.Length - 0.001f);
                    var (smin, smax, sink) = KleinMass[art];
                    float a = r.Range(0, MathF.Tau), d = 0.5f + MathF.Sqrt(r.Range(0f, 1f)) * 7.5f, sk = r.Range(smin, smax);
                    var b = new Basis(Vector3.Up, r.Range(0, MathF.Tau)) * new Basis(Vector3.Right, r.Range(-0.25f, 0.25f)) * new Basis(Vector3.Forward, r.Range(-0.25f, 0.25f));
                    kl[art].Add(new Transform3D(b.Scaled(new Vector3(sk, sk * r.Range(0.7f, 1.2f), sk)), t.Origin + new Vector3(MathF.Cos(a) * d, 0.15f - sink * sk, MathF.Sin(a) * d)));
                }
            }
            for (int i = 0; i < KleinNamen.Length; i++)
            {
                var km = BodenScan(KleinNamen[i]);
                if (km == null || kl[i].Count == 0) continue;
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = km, InstanceCount = kl[i].Count };
                for (int k = 0; k < kl[i].Count; k++) mm.SetInstanceTransform(k, kl[i][k]);
                holder.AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = BodenScanMat(KleinNamen[i], nadel), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    VisibilityRangeEnd = nahM * 0.16f, VisibilityRangeEndMargin = 3f, VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self, Name = "Kleinzeug_" + i });
                KleinzeugGesetzt += kl[i].Count;
            }
        }
        // Zapfen (Lord 18.12. 12:29 „6,7“): unter Fichten Nester aus 6–20 Zapfen 0,3–4 m vom Stamm, liegend, zufällig gedreht,
        // nur ganz nah ohne Schatten. Laubwald ohne Zapfen.
        if (BodenScansAktiv && nadel)
        {
            var zl = new List<Transform3D>[ZapfenNamen.Length];
            for (int i = 0; i < zl.Length; i++) zl[i] = new();
            foreach (var gr in groups) foreach (var (t, _) in gr)
            {
                int anz = 6 + (int)r.Range(0f, 14.99f);
                float na = r.Range(0, MathF.Tau), nd = r.Range(0.6f, 2.5f);   // Nestmitte; Rest streut weiter
                for (int q = 0; q < anz; q++)
                {
                    Vector3 o;
                    if (q % 3 != 2) { float a = r.Range(0, MathF.Tau), d = r.Range(0f, 0.7f); o = new Vector3(MathF.Cos(na) * nd + MathF.Cos(a) * d, 0, MathF.Sin(na) * nd + MathF.Sin(a) * d); }
                    else { float a = r.Range(0, MathF.Tau), d = r.Range(0.3f, 4f); o = new Vector3(MathF.Cos(a) * d, 0, MathF.Sin(a) * d); }
                    float sk = r.Range(1.5f, 2.2f);
                    var b = new Basis(Vector3.Up, r.Range(0, MathF.Tau)) * new Basis(Vector3.Forward, r.Range(-0.15f, 0.15f));
                    zl[(int)r.Range(0f, ZapfenNamen.Length - 0.001f)].Add(new Transform3D(b.Scaled(new Vector3(sk, sk, sk)), t.Origin + o + new Vector3(0, 0.005f, 0)));
                }
            }
            for (int i = 0; i < ZapfenNamen.Length; i++)
            {
                var zm = BodenScan(ZapfenNamen[i]);
                if (zm == null || zl[i].Count == 0) continue;
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = zm, InstanceCount = zl[i].Count };
                for (int k = 0; k < zl[i].Count; k++) mm.SetInstanceTransform(k, zl[i][k]);
                holder.AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = BodenScanMat(ZapfenNamen[i], nadel), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    VisibilityRangeEnd = nahM * 0.09f, VisibilityRangeEndMargin = 2f, VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self, Name = "Zapfen_" + i });
                ZapfenGesetzt += zl[i].Count;
            }
        }
        // Bodendecker-Polster (Sauerklee, Bärentraube): je Polster EINE Art wie in echt, 5–14 Pflanzen gemischt aus allen
        // Varianten dieser Art, am Fuß der Scan-Stücke und zufällig unter Bäumen (Referenz 04). Lord 18.12.: nichts darf sich wiederholen.
        var klee = new List<Transform3D>[BodendeckerNamen.Length];
        for (int i = 0; i < klee.Length; i++) klee[i] = new();
        if (BodendeckerAktiv)
        {
            // Bodenhöhe: Scan-Stücke sitzen 9 cm, Bäume 15 cm unter dem Gelände (Polster sind nur 2–25 cm hoch)
            var mitten = scanOrte.Select(o => o + new Vector3(0, 0.08f, 0)).ToList();
            foreach (var gr in groups) foreach (var (t, _) in gr) if (r.Chance(0.3)) mitten.Add(t.Origin + new Vector3(r.Range(-3f, 3f), 0.14f, r.Range(-3f, 3f)));
            foreach (var m0 in mitten)
            {
                float w = r.Range(0f, 1f);
                int art = w < 0.6f ? 0 : 1;   // 60 % Sauerklee, 40 % Bärentraube
                var (von, bis) = BodendeckerArt[art];
                int anz = 5 + (int)r.Range(0f, 9.99f);
                float rad = r.Range(0.9f, 1.8f);
                for (int q = 0; q < anz; q++)
                {
                    float a = r.Range(0, MathF.Tau), d = MathF.Sqrt(r.Range(0f, 1f)) * rad, sk = r.Range(0.8f, 1.5f);
                    klee[von + (int)r.Range(0f, bis - von - 0.001f)].Add(new Transform3D(new Basis(Vector3.Up, r.Range(0, MathF.Tau)).Scaled(new Vector3(sk, sk * r.Range(0.85f, 1.2f), sk)), m0 + new Vector3(MathF.Cos(a) * d, 0.0f, MathF.Sin(a) * d)));
                }
            }
            for (int i = 0; i < klee.Length; i++)
            {
                var km = Birke(BodendeckerNamen[i]);
                if (km == null || klee[i].Count == 0) continue;
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = km, InstanceCount = klee[i].Count };
                var rc = new Rng((ulong)(i * 7919 + klee[i].Count) + (ulong)Math.Abs(center.X * 3f + center.Z));
                for (int k = 0; k < klee[i].Count; k++)
                {   // je Pflanze eigener Ton (heller/dunkler, gelblicher/bläulicher)
                    float hell = rc.Range(0.78f, 1.12f), gelb = rc.Range(-0.08f, 0.1f);
                    mm.SetInstanceTransform(k, klee[i][k]); mm.SetInstanceColor(k, new Color(hell * (1f + gelb), hell, hell * (1f - gelb * 1.5f)));
                }
                holder.AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = nahM * 0.2f, Name = "Bodendecker_" + BodendeckerNamen[i] });
                SauerkleeGesetzt += klee[i].Count;
            }
        }
        void Setzen(string[] namen, List<Transform3D>[] listen, float weite, string art)
        {
            for (int i = 0; i < namen.Length; i++)
            {
                var m = Bodenstueck(namen[i]);
                if (m == null || listen[i].Count == 0) continue;
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = m, InstanceCount = listen[i].Count };
                for (int k = 0; k < listen[i].Count; k++) mm.SetInstanceTransform(k, listen[i][k]);
                holder.AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = weite, Name = art + "_" + i });
            }
        }
        Setzen(FarnNamen, farn, nahM * 0.4f, "Farn");
        for (int i = 0; i < farn.Length; i++) if (Bodenstueck(FarnNamen[i]) != null) FarneGesetzt += farn[i].Count;
        Setzen(TotastNamen, ast, nahM * 0.25f, "Totast");
    }

    /// <summary>Stufe 5b: Fichten (Picea abies) aus Megascans-Zweigscans „Norway Spruce“ (Fab, Standardlizenz) mit Astkarten,
    /// gebaut von tools/baeume/fichte_scan.py (Formen mittel/schmal/breit, Modell 21–26 m, im Spiel × 0,7).
    /// Alle teilen fichte_laub_* (Zweigatlas) und fichte_rinde_* (Poly Haven knotted_pine_bark, CC0).</summary>
    public static readonly string[] NadelNamen = { "fichte_01", "fichte_02", "fichte_03" };
    private const string NadelPfad = "res://assets/baeume/nadel/";
    /// <summary>Jungwuchs im Nadelwald (Naturverjüngung): junge Fichten 4–8 m und Setzlinge 1,3–1,5 m aus dem Fab-Paket
    /// „Fir trees pack“ (Fab Standard License, nur privat), umgewandelt mit tools/baeume/jungfichten_*.py. LS_AUS=jungfichten = ohne.</summary>
    public static readonly string[] JungfichtenNamen = { "jungfichte_01", "jungfichte_02", "jungfichte_03", "jungfichte_04", "jungfichte_s1", "jungfichte_s2", "jungfichte_s3" };
    public static bool JungfichtenAktiv => TerrainManager.NadelAktiv && !LordSurvival.Env.EnvController.Aus("jungfichten");
    /// <summary>Strauchschicht im Laubwald: junge Robinien (Megascans „Black Locust“ über Fab, Fab Standard License, nur privat),
    /// 0,5–1,5 m im Modell, umgewandelt mit tools/baeume/straeucher_*.py. Eine Fläche (Laub und Zweige im selben Atlas). LS_AUS=straeucher = ohne.</summary>
    public static readonly string[] StrauchNamen = { "strauch_01", "strauch_02", "strauch_03", "strauch_04", "strauch_05" };
    private const string StrauchPfad = "res://assets/baeume/strauch/";
    /// <summary>Robinien-Atlas ist dunkler als die Birken-Blätter (Median 39/55/5 gegen 56/86/17) → aufhellen, damit Strauch und Birke zusammenpassen.</summary>
    public static readonly Vector3 StrauchTon = new(1.35f, 1.45f, 1.7f);
    /// <summary>Silberweide ist von Natur aus graugrün (Median 60/72/48) → nur leicht ins Grüne ziehen.</summary>
    public static readonly Vector3 WeidenTon = new(1.0f, 1.08f, 0.92f);
    public static bool StraeucherAktiv => !LordSurvival.Env.EnvController.Aus("straeucher");
    /// <summary>Weidengebüsch im Birkenwald (Megascans „Silver Downy Willow“ über Fab, Fab Standard License, nur privat), 0,9–2,7 m,
    /// gleicher Weg wie die Robinien (tools/baeume/straeucher_*.py), gleicher Schalter LS_AUS=straeucher.</summary>
    public static readonly string[] WeidenNamen = { "weide_01", "weide_02", "weide_03", "weide_04" };
    /// <summary>Waldboden R8 (Lord 18.12. „wie aus einem Guss“): Sauerklee-Polster (Megascans „Wood Sorrel“ über Fab, nur privat), 7–9 cm,
    /// in Gruppen am Fuß der Scan-Stücke und unter Bäumen, nur nah (≤ 0,2 × nahM) ohne Schatten. LS_AUS=bodendecker = ohne.</summary>
    public static readonly string[] SauerkleeNamen = { "sauerklee_01", "sauerklee_02", "sauerklee_03", "sauerklee_04", "sauerklee_05", "sauerklee_06" };
    /// <summary>Scan-Farbe des Sauerklees ist sehr dunkel (sRGB 25/38/5, Foto ~70/110/40) → linear angehoben.</summary>
    public static readonly Vector3 SauerkleeTon = new(4.0f, 4.6f, 5.5f);
    /// <summary>Waldboden R9 (Lord 18.12. „sehr viele Variationen im Unterholz“): Bärentraube (Megascans „Alpine Bearberry“, 14–17 cm,
    /// grün/rot, Scan sRGB 33/26/15 → angehoben) über Fab, nur privat. Megascans „Ground Cover“ verworfen (Kamera-Karten: von oben dunkle Stifte).</summary>
    public static readonly string[] BaerentraubeNamen = { "baerentraube_02", "baerentraube_03", "baerentraube_04", "baerentraube_05", "baerentraube_06" };
    public static readonly Vector3 BaerentraubeTon = new(3.6f, 3.8f, 4.2f);
    /// <summary>Alle Bodendecker; BodendeckerArt = Index-Bereich je Art (Sauerklee, Bärentraube).</summary>
    public static readonly string[] BodendeckerNamen = SauerkleeNamen.Concat(BaerentraubeNamen).ToArray();
    public static readonly (int von, int bis)[] BodendeckerArt = { (0, 6), (6, 11) };
    public static bool BodendeckerAktiv => !LordSurvival.Env.EnvController.Aus("bodendecker");
    public static int SauerkleeGesetzt;
    /// <summary>Kleinzeug am Waldboden (vereinfachte Scans, gleiche Texturen): Steine, Moossteine, Reisig. Maß min/max und Einsinken (× Höhe des Netzes in m).</summary>
    public static readonly string[] KleinNamen = { "fels_01_klein", "fels_moos_01_klein" };   // Reisig vereinfacht = Klumpen (Cloud k2) → verworfen
    public static readonly (float min, float max, float sink)[] KleinMass = { (0.12f, 0.32f, 0.25f), (0.08f, 0.2f, 0.22f) };
    public static int KleinzeugGesetzt;
    /// <summary>Fichtenzapfen (Megascans „Small Pine Cones“ über Fab, je 160 Dreiecke, ein Atlas zapfen_*), tools/baeume/zapfen_blender.py.</summary>
    public static readonly string[] ZapfenNamen = { "zapfen_01", "zapfen_02", "zapfen_03", "zapfen_04", "zapfen_05", "zapfen_06" };
    public static int ZapfenGesetzt;
    public static bool IstStrauch(string name) => Array.IndexOf(StrauchNamen, name) >= 0 || Array.IndexOf(WeidenNamen, name) >= 0 || Array.IndexOf(BodendeckerNamen, name) >= 0;
    public static bool IstNadel(string name) => Array.IndexOf(NadelNamen, name) >= 0 || Array.IndexOf(JungfichtenNamen, name) >= 0;
    private static readonly Dictionary<string, ShaderMaterial> _nadelMat = new();
    private static readonly Dictionary<string, Mesh> _birken = new();
    private static ShaderMaterial _laub;
    private static readonly ShaderMaterial[] _rinde = new ShaderMaterial[3];

    /// <summary>Rindenatlas je Modell laut Fab-Materialliste (manifest.json): 01 und 03 nutzen Rinde 1, sonst Rinde 2.</summary>
    public static int RindeVon(string name) => name is "birke_01" or "birke_03" ? 1 : 2;

    private static ShaderMaterial ScanMat(bool laub, int rinde)
    {
        var sh = GD.Load<Shader>(laub ? "res://shaders/baum_scan.gdshader" : "res://shaders/baum_rinde.gdshader");   // Rinde ohne Alpha-Pfad
        var m = new ShaderMaterial { Shader = sh };
        string k = laub ? "laub" : "rinde" + rinde;
        m.SetShaderParameter("is_laub", laub);
        m.SetShaderParameter("albedo_tex", GD.Load<Texture2D>(BirkenPfad + k + "_albedo.webp"));
        m.SetShaderParameter("normal_tex", GD.Load<Texture2D>(BirkenPfad + k + "_normal.webp"));
        m.SetShaderParameter("smra_tex", GD.Load<Texture2D>(BirkenPfad + k + "_smra.webp"));
        if (laub) m.SetShaderParameter("normal_staerke", 0.5f);
        return m;
    }

    /// <summary>Material eines Scan-Nadelbaums: Texturen &lt;art&gt;_laub_* / &lt;art&gt;_rinde_* (fichte_01 → fichte_*).</summary>
    /// <summary>Fichtenkrone von unten (R7): Nadeln dick → wenig Durchlicht; flach angesehene Karten ausblenden. LS_AUS=kronenunten = R6.</summary>
    public const float DurchlichtFichte = 0.35f, KanteAusFichte = 0.22f;
    private static ShaderMaterial NadelMat(string name, bool laub, string pfad = NadelPfad)
    {
        int us = name.LastIndexOf('_');
        string k = (us > 0 ? name[..us] : name) + (laub ? "_laub" : "_rinde");
        if (_nadelMat.TryGetValue(k, out var m)) return m;
        m = new ShaderMaterial { Shader = GD.Load<Shader>(laub ? "res://shaders/baum_scan.gdshader" : "res://shaders/baum_rinde.gdshader") };   // Rinde ohne Alpha-Pfad
        m.SetShaderParameter("is_laub", laub);
        m.SetShaderParameter("albedo_tex", GD.Load<Texture2D>(pfad + k + "_albedo.webp"));
        m.SetShaderParameter("normal_tex", GD.Load<Texture2D>(pfad + k + "_normal.webp"));
        m.SetShaderParameter("smra_tex", GD.Load<Texture2D>(pfad + k + "_smra.webp"));
        bool strauch = pfad == StrauchPfad;   // Laubstrauch: volles Durchlicht wie die Birken
        bool jung = strauch || k.StartsWith("jungfichte");   // Fab-Atlas ist schon kräftig grün und feiner → nicht nachtönen, mehr Deckung, keine Kantenausblendung
        if (laub) { m.SetShaderParameter("normal_staerke", 0.6f); m.SetShaderParameter("alpha_schwelle", jung ? 0.3f : 0.4f); m.SetShaderParameter("laub_ton", strauch ? (k.StartsWith("weide") ? WeidenTon : k.StartsWith("sauerklee") ? SauerkleeTon : k.StartsWith("baerentraube") ? BaerentraubeTon : StrauchTon) : jung ? Vector3.One : new Vector3(1.02f, 1.1f, 1.04f)); m.SetShaderParameter("mip_deckung", jung ? 0.2f : 0.1f);
            if (!strauch && !LordSurvival.Env.EnvController.Aus("kronenunten")) { m.SetShaderParameter("durchlicht", DurchlichtFichte); if (!jung) m.SetShaderParameter("kante_aus", KanteAusFichte); } }   // Scan-Farbe der Zweige ist schon fichtengrün
        else { m.SetShaderParameter("normal_staerke", 1.3f); if (!LordSurvival.Env.EnvController.Aus("kronenunten")) m.SetShaderParameter("farbe_anteil", 0.9f); }   // Schuppenrinde: tiefe Risse im Streiflicht (Bild-QS 17.12.)
        _nadelMat[k] = m;
        return m;
    }

    /// <summary>Netz einer Scan-Birke oder eines Scan-Nadelbaums mit Rinde (Fläche 0) und Laub (Fläche 1); null, wenn das Modell fehlt.</summary>
    public static Mesh Birke(string name)
    {
        if (_birken.TryGetValue(name, out var cached)) return cached;
        KaltLadungen++;
        Mesh mesh = null;
        bool nadel = IstNadel(name), strauch = IstStrauch(name);
        string pfad = (nadel ? NadelPfad : strauch ? StrauchPfad : BirkenPfad) + name + ".glb";
        var scene = ResourceLoader.Exists(pfad) ? GD.Load<PackedScene>(pfad) : null;
        if (scene != null)
        {
            var root = scene.Instantiate();
            mesh = FindMesh(root);
            root.Free();
        }
        if (mesh != null && strauch)
            for (int f = 0; f < mesh.GetSurfaceCount(); f++) mesh.SurfaceSetMaterial(f, NadelMat(name, true, StrauchPfad));
        else if (mesh != null && nadel)
        {
            mesh.SurfaceSetMaterial(0, NadelMat(name, false));
            if (mesh.GetSurfaceCount() > 1) mesh.SurfaceSetMaterial(1, NadelMat(name, true));
        }
        else if (mesh != null)
        {
            int r = RindeVon(name);
            _rinde[r] ??= ScanMat(false, r);
            _laub ??= ScanMat(true, 0);
            mesh.SurfaceSetMaterial(0, _rinde[r]);
            if (mesh.GetSurfaceCount() > 1) mesh.SurfaceSetMaterial(1, _laub);
        }
        _birken[name] = mesh;
        return mesh;
    }

    private static Mesh FindMesh(Node n)
    {
        if (n is MeshInstance3D mi && mi.Mesh != null) return mi.Mesh;
        foreach (var c in n.GetChildren()) { var m = FindMesh(c); if (m != null) return m; }
        return null;
    }

    // ---------------- Impostor (Fernstufe der Scan-Bäume: Birken Zeile 0–7, Nadelbäume dahinter) ----------------
    /// <summary>Größte Zeilenzahl im Atlas (baum_impostor.gdshader masse[16]).</summary>
    public const int ImpostorZeilenMax = 16;
    private static ArrayMesh _impostorMesh;
    private static readonly Dictionary<string, int> _impostorZeile = new();

    /// <summary>Zeile der Baumform im Impostor-Atlas (impostor.json), −1 wenn nicht gebacken.</summary>
    public static int ImpostorZeile(string name) { ImpostorMesh(); return _impostorZeile.TryGetValue(name, out var z) ? z : -1; }

    /// <summary>Ein Rechteck (x −0,5..0,5, y 0..1), das der Shader zur Kamera dreht und je Zeile auf Baummaß bringt.</summary>
    public static ArrayMesh ImpostorMesh()
    {
        if (_impostorMesh != null) return _impostorMesh;
        KaltLadungen++;
        var masse = new Vector2[ImpostorZeilenMax];
        int zeilen = 1; float ringe = 1f, ringGrad = 25f, rahmen = 1f;
        float maxH = 1f, maxW = 1f;
        using (var f = FileAccess.Open(BirkenPfad + "impostor.json", FileAccess.ModeFlags.Read))
        {
            var d = Json.ParseString(f?.GetAsText() ?? "{}").AsGodotDictionary();
            if (d.TryGetValue("ringe", out var rg)) ringe = (float)rg;
            if (d.TryGetValue("rahmen", out var rh)) rahmen = (float)rh;
            if (d.TryGetValue("ring_grad", out var gr) && gr.AsGodotArray().Count > 1) ringGrad = (float)gr.AsGodotArray()[1];
            if (d.TryGetValue("baeume", out var b))
                foreach (var (k, v) in b.AsGodotDictionary())
                {
                    var e = v.AsGodotDictionary();
                    int z = (int)e["zeile"]; float w = (float)e["breite_m"], h = (float)e["hoehe_m"];
                    _impostorZeile[k.AsString()] = z;
                    if (z < ImpostorZeilenMax) masse[z] = new Vector2(w, h);
                    zeilen = Math.Max(zeilen, z + 1);
                    maxH = MathF.Max(maxH, h); maxW = MathF.Max(maxW, w);
                }
        }
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        st.SetNormal(Vector3.Back);
        foreach (var p in new[] { new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 0, 0), new Vector3(0.5f, 1, 0), new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 1, 0), new Vector3(-0.5f, 1, 0) })
            st.AddVertex(p);
        _impostorMesh = st.Commit();
        // Der Shader verschiebt die Ecken: Begrenzungsquader auf das größte Baummaß setzen, sonst falsches Wegschneiden
        float ext = MathF.Max(maxW, maxH) * rahmen;   // gekipptes Rechteck um die halbe Höhe: Würfel um die Baummitte
        _impostorMesh.CustomAabb = new Aabb(new Vector3(-ext * 0.5f, maxH * 0.5f - ext * 0.5f, -ext * 0.5f), new Vector3(ext, ext, ext));
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/baum_impostor.gdshader") };
        mat.SetShaderParameter("albedo_atlas", GD.Load<Texture2D>(BirkenPfad + "impostor_albedo.webp"));
        mat.SetShaderParameter("normal_atlas", GD.Load<Texture2D>(BirkenPfad + "impostor_normal.webp"));
        mat.SetShaderParameter("masse", masse);
        mat.SetShaderParameter("zeilen", (float)zeilen);
        mat.SetShaderParameter("ringe", ringe);
        mat.SetShaderParameter("ring_grad", ringGrad);
        mat.SetShaderParameter("rahmen", rahmen);
        mat.SetShaderParameter("nur_waagerecht", LordSurvival.Env.EnvController.Aus("impostorringe"));
        _impostorMesh.SurfaceSetMaterial(0, mat);
        return _impostorMesh;
    }

    /// <summary>
    /// Scan-Birken eines Abschnitts (Kapitel 04a, Stufe 5): Halter in der Abschnittsmitte, damit die Sichtweiten je Abschnitt
    /// gelten. Nahe Abschnitte: je Baumform eine volle Mehrfachinstanz (bis nahM, mit Schatten) plus eine Impostor-Instanz
    /// für alle Bäume ab nahM (ohne Schatten). Ferne Abschnitte: nur Impostor.
    /// </summary>
    public static Node3D BirkenHalter(List<Transform3D> list, int lod, Vector3 center, float nahM)
        => ScanHalter(list, lod, center, nahM, BirkenNamen, JungbirkenNamen);

    /// <summary>Stufe 5b: Scan-Nadelbäume eines Abschnitts (Fichte/Kiefer), wie Birken nah voll + fern Impostor, ohne Jungbirken.</summary>
    public static Node3D NadelHalter(List<Transform3D> list, int lod, Vector3 center, float nahM)
        => ScanHalter(list, lod, center, nahM, NadelNamen, JungfichtenAktiv ? JungfichtenNamen : null);

    private static Node3D ScanHalter(List<Transform3D> list, int lod, Vector3 center, float nahM, string[] names, string[] jung)
    {
        bool unterholz = jung == JungbirkenNamen;   // Farbstreuung: Laubbaum-Farben nur bei Birken
        var holder = new Node3D { Position = center };
        var r = new Rng((ulong)list.Count * 31 + 7);
        var groups = new List<(Transform3D t, Color c)>[names.Length];
        for (int g = 0; g < names.Length; g++) groups[g] = new();
        for (int k = 0; k < list.Count; k++)
        {
            // Farbstreuung je Baum (Bild-QS S15): Helligkeit ±15 %, Laub von sattgrün bis gelbgrün (Rot +0–18 %), Blau −0–15 %
            float v = r.Range(0.85f, 1.15f), gelb = r.Range(0f, 1f);
            var col = unterholz ? new Color(v * (0.94f + 0.24f * gelb * gelb), v, v * r.Range(0.85f, 1f))
                                : new Color(v * r.Range(0.8f, 1.0f) * (0.95f + 0.1f * gelb), v * r.Range(0.92f, 1.04f), v * r.Range(0.9f, 1.12f));   // Nadeln: je Baum olivgrün bis blaugrün, kein Gelb
            int g = (int)(Math.Abs(list[k].Origin.X * 7.3f + list[k].Origin.Z * 3.1f) % names.Length);
            var t = list[k];
            t = new Transform3D(t.Basis.Scaled(new Vector3(0.7f, 0.7f, 0.7f)), t.Origin - center);
            groups[g].Add((t, col));
        }
        if (lod == 0)
            for (int g = 0; g < names.Length; g++)
            {
                if (groups[g].Count == 0) continue;
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = Birke(names[g]), InstanceCount = groups[g].Count };
                for (int k = 0; k < groups[g].Count; k++) { mm.SetInstanceTransform(k, groups[g][k].t); mm.SetInstanceColor(k, groups[g][k].c); }
                holder.AddChild(new MultiMeshInstance3D
                {
                    Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.On, VisibilityRangeEnd = nahM,
                    VisibilityRangeEndMargin = UeberblendM, VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self,
                });
            }
        // Unterholz: Jungbirken um die Bäume (je Baum 0–2, 2–6 m entfernt), nur nah, ohne Schatten, bis nahM/2
        if (jung != null && lod == 0 && list.Count > 0)
        {
            bool fi = jung == JungfichtenNamen;
            var jg = new List<Transform3D>[jung.Length];
            for (int g = 0; g < jung.Length; g++) jg[g] = new();
            var rj = new Rng((ulong)(Math.Abs(center.X * 13f + center.Z * 7f)) + 99);
            for (int g = 0; g < names.Length; g++)
                foreach (var (t, _) in groups[g])
                {
                    int anz = rj.Chance(0.35) ? 2 : rj.Chance(0.5) ? 1 : 0;
                    if (fi) anz += rj.Chance(0.5) ? 1 : 0;   // Fichten-Naturverjüngung dichter, vor allem Setzlinge
                    for (int q = 0; q < anz; q++)
                    {
                        float a = rj.Range(0, MathF.Tau), d = rj.Range(2f, fi ? 8f : 6f), sk = rj.Range(0.7f, 1.25f);
                        var o = t.Origin + new Vector3(MathF.Cos(a) * d, fi ? 0f : 0.1f, MathF.Sin(a) * d);
                        int v = fi ? (rj.Chance(0.45) ? 4 + (int)rj.Range(0f, 2.99f) : (int)rj.Range(0f, 3.99f))   // 45 % Setzlinge, sonst junge Fichten 4–8 m
                                   : rj.Chance(0.5) ? 2 : rj.Chance(0.5) ? 1 : 0;   // jung_03 (7 m) am häufigsten
                        jg[v].Add(new Transform3D(new Basis(Vector3.Up, rj.Range(0, MathF.Tau)).Scaled(new Vector3(sk, sk, sk)), o));
                    }
                }
            for (int g = 0; g < jung.Length; g++)
            {
                var m = Birke(jung[g]);
                if (m == null || jg[g].Count == 0) continue;
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = m, InstanceCount = jg[g].Count };
                for (int k = 0; k < jg[g].Count; k++) { mm.SetInstanceTransform(k, jg[g][k]); mm.SetInstanceColor(k, Colors.White); }
                holder.AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = nahM * 0.5f, Name = "Unterholz_" + g });
            }
        }
        // Waldboden (Stufe 5b): Farne und Totäste um jeden Baum, nur nah, ohne Schatten (LS_AUS=waldboden)
        if (lod == 0 && list.Count > 0 && !LordSurvival.Env.EnvController.Aus("waldboden"))
            WaldbodenStreuen(holder, groups, center, nahM, names == NadelNamen);
        // Strauchschicht nur im Laubwald (Robinien wachsen nicht im Fichtenschatten): Horste 2–6 m neben der Birke,
        // Maß 1,1–2,1 (0,6–3,1 m hoch), ohne Schatten, bis 0,4 × nahM.
        if (names == BirkenNamen && StraeucherAktiv && lod == 0 && list.Count > 0)
        {
            var arten = StrauchNamen.Concat(WeidenNamen).ToArray();   // Horst je Art: Robinie (Wurzelbrut) oder Weidengebüsch
            var sg = new List<(Transform3D t, Color c)>[arten.Length];
            for (int g = 0; g < sg.Length; g++) sg[g] = new();
            var rs = new Rng((ulong)(Math.Abs(center.X * 17f + center.Z * 5f)) + 313);
            for (int g = 0; g < names.Length; g++)
                foreach (var (t, _) in groups[g])
                {
                    // Robinien treiben in Horsten aus (Wurzelbrut): je Birke mit 60 % ein Horst aus 3–6 Sträuchern dicht beieinander
                    if (!rs.Chance(0.6)) continue;
                    float ha = rs.Range(0, MathF.Tau), hd = rs.Range(2f, 6f);
                    var horst = t.Origin + new Vector3(MathF.Cos(ha) * hd, 0f, MathF.Sin(ha) * hd);
                    bool weide = rs.Chance(0.45);
                    int anz = weide ? 2 + (int)rs.Range(0f, 2.99f) : 3 + (int)rs.Range(0f, 3.99f);
                    for (int q = 0; q < anz; q++)
                    {
                        float a = rs.Range(0, MathF.Tau), d = rs.Range(0f, 1.8f), sk = rs.Range(1.1f, 2.1f), hv = rs.Range(0.85f, 1.1f);
                        int v = weide ? StrauchNamen.Length + (int)rs.Range(0f, WeidenNamen.Length - 0.01f) : (int)rs.Range(0f, StrauchNamen.Length - 0.01f);
                        sg[v].Add((new Transform3D(new Basis(Vector3.Up, rs.Range(0, MathF.Tau)).Scaled(new Vector3(sk, sk, sk)),
                            horst + new Vector3(MathF.Cos(a) * d, 0f, MathF.Sin(a) * d)), new Color(hv * rs.Range(0.95f, 1.08f), hv, hv * rs.Range(0.9f, 1f))));
                    }
                }
            for (int g = 0; g < sg.Length; g++)
            {
                var m = Birke(arten[g]);
                if (m == null || sg[g].Count == 0) continue;
                var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = m, InstanceCount = sg[g].Count };
                for (int k = 0; k < sg[g].Count; k++) { mm.SetInstanceTransform(k, sg[g][k].t); mm.SetInstanceColor(k, sg[g][k].c); }
                holder.AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = nahM * 0.4f, Name = "Strauch_" + g });
            }
        }
        int n = list.Count;
        if (n > 0)
        {
            var mi = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = ImpostorMesh(), InstanceCount = n };
            int i = 0;
            for (int g = 0; g < names.Length; g++)
                foreach (var (t, c) in groups[g])
                {
                    mi.SetInstanceTransform(i, t); mi.SetInstanceColor(i, c);
                    mi.SetInstanceCustomData(i, new Color(Math.Max(0, ImpostorZeile(names[g])), 0, 0, 0));
                    i++;
                }
            holder.AddChild(new MultiMeshInstance3D
            {
                Multimesh = mi, CastShadow = ImpostorSchatten, VisibilityRangeBegin = lod == 0 ? nahM : 0f,
                VisibilityRangeBeginMargin = lod == 0 ? UeberblendM : 0f, VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self,
                Name = "Impostor",
            });
        }
        return holder;
    }

    // ---------------- Vorwärmen (Code-QS R1 P1-1, Regel R) ----------------
    /// <summary>Zähler für Ladevorgänge von der Platte (Birke, Impostor); nach Vorwaermen darf ein Abschnitt ihn nicht erhöhen.</summary>
    public static int KaltLadungen { get; private set; }
    /// <summary>Breite der Überblendung voll ↔ Impostor um BirkeNahM (Code-/Bild-QS R1: kein hartes Poppen).</summary>
    public const float UeberblendM = 12f;
    /// <summary>Dauer des letzten Vorwärmens in ms (Log im Ladebild).</summary>
    public static double VorwaermMs { get; private set; }

    /// <summary>Alle Birken, Jungbirken, Texturen und den Impostor laden (Ladebild, TerrainManager.Init).</summary>
    public static void Vorwaermen()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        foreach (var n in BirkenNamen) Birke(n);
        foreach (var n in JungbirkenNamen) Birke(n);
        int bodenDa = 0;   // Waldboden (Stufe 5b) ebenfalls im Ladebild; fehlende Netze laut melden (PC 15.12.: still ohne Farne)
        foreach (var n in FarnNamen.Concat(TotastNamen)) { if (Bodenstueck(n) != null) bodenDa++; else GD.PushError($"WALD Boden: {BodenPfad}{n}.glb fehlt (Import/Export?)"); }
        GD.Print($"WALD Boden: {bodenDa}/{FarnNamen.Length + TotastNamen.Length} Netze geladen");
        if (BodenScansAktiv) { int sc = BodenScanNamen.Count(n => BodenScan(n) != null); int kz = KleinNamen.Count(n => BodenScan(n) != null); int zz = ZapfenNamen.Count(n => BodenScan(n) != null); GD.Print($"WALD Boden-Scans: {sc}/{BodenScanNamen.Count()} geladen, Kleinzeug {kz}/{KleinNamen.Length}, Zapfen {zz}/{ZapfenNamen.Length}"); }
        if (TerrainManager.NadelAktiv) foreach (var n in NadelNamen) Birke(n);   // LS_AUS=nadel: Fichtentexturen gar nicht laden (VRAM-Gegenprobe)
        if (JungfichtenAktiv) foreach (var n in JungfichtenNamen) Birke(n);
        if (StraeucherAktiv) foreach (var n in StrauchNamen.Concat(WeidenNamen)) Birke(n);
        if (BodendeckerAktiv && LordSurvival.Env.EnvController.Aus("waldboden") == false) foreach (var n in BodendeckerNamen) Birke(n);
        ImpostorMesh();
        VorwaermMs = sw.Elapsed.TotalMilliseconds;
    }

    /// <summary>Nur für Tests: Zwischenspeicher leeren (Gegenprobe kalt).</summary>
    internal static void CacheLeerenFuerTest()
    {
        _birken.Clear(); _impostorMesh = null; _impostorZeile.Clear(); _laub = null; _boden.Clear(); _nadelMat.Clear();
        for (int i = 0; i < _rinde.Length; i++) _rinde[i] = null;
    }

    /// <summary>
    /// Je Baumform Exemplare vor der Kamera, damit Godot die Pipelines im Ladebild anlegt (Main.PreloadAround, gleiche 3 Bilder wie
    /// das Effekt-Vorwärmen). Wie im Spiel als MultiMesh mit Farbe, Schatten und Überblendung: je Form ein Exemplar ohne Blende und
    /// zwei mitten im Blendband (Ende 2 m und 4 m, Rand 2 m, die Probe steht 3 m vor der Kamera), Impostor genauso (Leistungsprüfer
    /// 17.12.: 18–21 ms Shader-Ruckler beim ersten Sehen der Fichten, weil die Probe vorher nur MeshInstance3D ohne Blende war).
    /// Rückgabe: Knoten zum Entfernen.
    /// </summary>
    public static Node3D PipelineProbe(Vector3 at)
    {
        var n = new Node3D { Name = "BaumProbe", Position = at };
        if (Birke(BirkenNamen[0]) == null) return n;
        var klein = new Transform3D(Basis.Identity.Scaled(new Vector3(0.02f, 0.02f, 0.02f)), Vector3.Zero);
        MultiMesh Mm(Mesh mesh, bool custom)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = custom, Mesh = mesh, InstanceCount = 1 };
            mm.SetInstanceTransform(0, klein); mm.SetInstanceColor(0, Colors.White);
            if (custom) mm.SetInstanceCustomData(0, new Color(0, 0, 0, 0));
            return mm;
        }
        foreach (var name in BirkenNamen.Concat(JungbirkenNamen).Concat(TerrainManager.NadelAktiv ? NadelNamen : Array.Empty<string>()).Concat(JungfichtenAktiv ? JungfichtenNamen : Array.Empty<string>())
                                          .Concat(StraeucherAktiv ? StrauchNamen.Concat(WeidenNamen) : Array.Empty<string>()).Concat(BodendeckerAktiv ? BodendeckerNamen : Array.Empty<string>()))
        {
            var mesh = Birke(name);
            if (mesh == null) continue;
            n.AddChild(new MultiMeshInstance3D { Multimesh = Mm(mesh, false), CastShadow = GeometryInstance3D.ShadowCastingSetting.On });
            foreach (float ende in ProbeBlendEnden)
                n.AddChild(new MultiMeshInstance3D { Multimesh = Mm(mesh, false), CastShadow = GeometryInstance3D.ShadowCastingSetting.On, VisibilityRangeEnd = ende,
                    VisibilityRangeEndMargin = 2f, VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self });
        }
        if (BodenScansAktiv)   // Waldboden-Scans (ORM-Material mit Normalkarte, Schatten) wie im Spiel einmal zeichnen
            foreach (var name in BodenScanNamen)
            {
                var mesh = BodenScan(name);
                if (mesh != null) n.AddChild(new MultiMeshInstance3D { Multimesh = Mm(mesh, false), CastShadow = GeometryInstance3D.ShadowCastingSetting.On });
            }
        if (BodenScansAktiv)   // Kleinzeug: ohne Schatten, mit Ausblendung wie im Spiel
            foreach (var name in KleinNamen.Concat(ZapfenNamen))
            {
                var mesh = BodenScan(name);
                if (mesh != null) n.AddChild(new MultiMeshInstance3D { Multimesh = Mm(mesh, false), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = ProbeBlendEnden[0],
                    VisibilityRangeEndMargin = 2f, VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self });
            }
        n.AddChild(new MultiMeshInstance3D { Multimesh = Mm(ImpostorMesh(), true), CastShadow = ImpostorSchatten });
        foreach (float ende in ProbeBlendEnden)
            n.AddChild(new MultiMeshInstance3D { Multimesh = Mm(ImpostorMesh(), true), CastShadow = ImpostorSchatten, VisibilityRangeBegin = ende,
                VisibilityRangeBeginMargin = 2f, VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Self });
        return n;
    }

    /// <summary>Impostoren werfen Schatten (Schattenweite 220 m > Wechsel bei 140 m: sonst verschwindet der Baumschatten beim Wechsel,
    /// Bildfolge 17.12.). Im Schattenpass zeigt das Rechteck zur Sonne und wählt den Ring nach Sonnenhöhe. LS_AUS=impostorschatten = ohne.</summary>
    public static GeometryInstance3D.ShadowCastingSetting ImpostorSchatten => LordSurvival.Env.EnvController.Aus("impostorschatten")
        ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On;

    /// <summary>Blendgrenzen der Probe (3 m vor der Kamera liegt bei Rand 2 m in beiden Fällen im Blendband).</summary>
    public static readonly float[] ProbeBlendEnden = { 2f, 4f };
}
