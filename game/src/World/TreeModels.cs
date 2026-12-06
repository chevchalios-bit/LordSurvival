using System;
using System.Collections.Generic;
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
}
