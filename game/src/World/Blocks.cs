using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Blockkatalog (Board M2-27, Master v17 04 „geformte Baublöcke“): Formen im 1-m-Raster mit Drehung in 90°-Schritten.
/// Jede Form besteht aus Teilen (Kästen oder Keile); daraus entstehen Netz und Kollision nach Form (nicht Würfel).
/// Lokale Zelle: x, y, z in [0, 1]; gedreht wird um die Zellmitte.
/// </summary>
public static class Blocks
{
    public readonly struct Part
    {
        public readonly bool Wedge;          // Keil: Grundfläche min..max, steigt nach +z bis max.y
        public readonly bool Back;           // Keil steigt nach -z (für First)
        public readonly Vector3 Min, Max;
        public Part(Vector3 min, Vector3 max, bool wedge = false, bool back = false) { Min = min; Max = max; Wedge = wedge; Back = back; }
    }

    private static Part B(float x0, float y0, float z0, float x1, float y1, float z1) => new(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));

    /// <summary>Teile je Form (Reihenfolge wie BShape).</summary>
    public static readonly Part[][] Shapes =
    {
        new[] { B(0, 0, 0, 1, 1, 1) },                                                   // Block
        new[] { B(0, 0, 0, 1, 0.2f, 1) },                                                // Platte (Boden/Decke)
        new[] { B(0, 0, 0.4f, 1, 1, 0.6f) },                                             // Wand
        new[] { B(0, 0, 0, 1, 0.5f, 1) },                                                // Halbblock
        new[] { B(0, 0, 0, 1, 1 / 3f, 1), B(0, 1 / 3f, 1 / 3f, 1, 2 / 3f, 1), B(0, 2 / 3f, 2 / 3f, 1, 1, 1) },   // Treppe, steigt nach +z
        new[] { new Part(new Vector3(0, 0, 0), new Vector3(1, 1, 1), true) },            // Schräge (Dach 45°), steigt nach +z
        new[] { B(0, 0, 0.4f, 1, 0.3f, 0.6f), B(0, 0.85f, 0.4f, 1, 1, 0.6f), B(0, 0.3f, 0.4f, 0.15f, 0.85f, 0.6f), B(0.85f, 0.3f, 0.4f, 1, 0.85f, 0.6f) },   // Fensterrahmen
        new[] { B(0, 0.75f, 0.375f, 1, 1, 0.625f) },                                     // Balken (oben, längs x)
        new[] { B(0.35f, 0, 0.35f, 0.65f, 1, 0.65f) },                                   // Säule
        new[] { B(0, 0.85f, 0.45f, 1, 0.95f, 0.55f), B(0.45f, 0, 0.45f, 0.55f, 0.85f, 0.55f) },   // Geländer
        new[] { B(0, 0, 0.4f, 0.12f, 1, 0.6f), B(0.88f, 0, 0.4f, 1, 1, 0.6f), B(0.12f, 0.88f, 0.4f, 0.88f, 1, 0.6f) },   // Türrahmen (Durchgang 0,76 × 0,88 je Feld; zwei Felder hoch stapeln)
        new[] { new Part(new Vector3(0, 0, 0), new Vector3(1, 0.5f, 0.5f), true), new Part(new Vector3(0, 0, 0.5f), new Vector3(1, 0.5f, 1), true, true) },   // Dachfirst
        // Kaminöffnung (Board M2-29, World/Fireplace.cs): Herdplatte, Rückwand, Wangen, Sturz; vorne (−z) offen, oben hinter dem Sturz offen für den Rauch
        new[] { B(0, 0, 0, 1, 0.1f, 1), B(0, 0.1f, 0.8f, 1, 1, 1), B(0, 0.1f, 0, 0.18f, 1, 0.8f), B(0.82f, 0.1f, 0, 1, 1, 0.8f), B(0.18f, 0.75f, 0, 0.82f, 1, 0.25f) },
        // Schornstein: hohler Schacht 1 × 1 m, Wangen 0,15 m
        new[] { B(0, 0, 0, 1, 1, 0.15f), B(0, 0, 0.85f, 1, 1, 1), B(0, 0, 0.15f, 0.15f, 1, 0.85f), B(0.85f, 0, 0.15f, 1, 1, 0.85f) },
    };

    /// <summary>Anteil des Materials gegenüber einem vollen Block (Kosten, Masse, Ausbeute).</summary>
    public static readonly float[] Share = { 1f, 0.5f, 0.5f, 0.5f, 0.75f, 0.5f, 0.6f, 0.25f, 0.25f, 0.25f, 0.45f, 0.5f, 0.6f, 0.55f };
    public static readonly string[] Keys = { "block", "boden", "wand", "halb", "treppe", "schraege", "fenster", "balken", "saeule", "gelaender", "tuer", "first", "kaminoeffnung", "schornstein" };
    public static readonly string[] Names = { "Block", "Boden/Decke", "Wand", "Halbblock", "Treppe", "Schräge", "Fensterrahmen", "Balken", "Säule", "Geländer", "Türrahmen", "Dachfirst", "Kaminöffnung", "Schornstein" };

    /// <summary>Punkt der lokalen Zelle drehen (rot × 90° um die Hochachse, um die Zellmitte).</summary>
    public static Vector3 Rotate(Vector3 p, int rot)
    {
        float x = p.X - 0.5f, z = p.Z - 0.5f;
        for (int k = 0; k < (rot & 3); k++) (x, z) = (-z, x);
        return new Vector3(x + 0.5f, p.Y, z + 0.5f);
    }

    /// <summary>Welt-Ecken eines Kastenteils nach Drehung (bleibt achsparallel).</summary>
    public static (Vector3 min, Vector3 max) BoxWorld(Part p, Vector3 origin, int rot)
    {
        var a = Rotate(p.Min, rot); var b = Rotate(p.Max, rot);
        return (origin + new Vector3(MathF.Min(a.X, b.X), p.Min.Y, MathF.Min(a.Z, b.Z)), origin + new Vector3(MathF.Max(a.X, b.X), p.Max.Y, MathF.Max(a.Z, b.Z)));
    }

    /// <summary>Keil-Punkte in Weltkoordinaten (6 Ecken).</summary>
    public static Vector3[] WedgeWorld(Part p, Vector3 origin, int rot)
    {
        var mn = p.Min; var mx = p.Max;
        var pts = new[]
        {
            new Vector3(mn.X, mn.Y, mn.Z), new Vector3(mx.X, mn.Y, mn.Z), new Vector3(mn.X, mn.Y, mx.Z), new Vector3(mx.X, mn.Y, mx.Z),
            new Vector3(mn.X, mx.Y, mx.Z), new Vector3(mx.X, mx.Y, mx.Z),
        };
        if (p.Back) for (int k = 0; k < pts.Length; k++) pts[k].Z = mn.Z + mx.Z - pts[k].Z;
        for (int k = 0; k < pts.Length; k++) pts[k] = origin + Rotate(pts[k], rot);
        return pts;
    }

    /// <summary>Hülle aller Teile (für Hindernisse der Zombie-Wege).</summary>
    public static (Vector3 min, Vector3 max) Bounds(int shape, Vector3 origin, int rot)
    {
        var mn = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue); var mx = -mn;
        foreach (var p in Shapes[shape])
        {
            var (a, b) = BoxWorld(p, origin, rot);
            mn = mn.Min(a); mx = mx.Max(b);
        }
        return (mn, mx);
    }

    /// <summary>Netz einer Form in den Baukasten schreiben.</summary>
    public static void Mesh(MeshBuilder mb, int shape, Vector3 origin, int rot, Color col)
    {
        foreach (var p in Shapes[shape])
        {
            if (!p.Wedge)
            {
                var (a, b) = BoxWorld(p, origin, rot);
                mb.Box((a + b) / 2, b - a, col, Basis.Identity);
                continue;
            }
            var w = WedgeWorld(p, origin, rot);
            // Schräge, Boden, Rückwand, zwei Seitendreiecke
            mb.Quad(w[0], w[4], w[5], w[1], col, true);
            mb.Quad(w[0], w[1], w[3], w[2], col, true);
            mb.Quad(w[2], w[3], w[5], w[4], col, true);
            mb.Tri(w[0], w[2], w[4], col, true);
            mb.Tri(w[1], w[5], w[3], col, true);
        }
    }

    /// <summary>Kollisionsformen nach Form (Kästen und Keile), je Teil eine.</summary>
    public static List<(Shape3D shape, Transform3D xf)> Collision(int shape, Vector3 origin, int rot)
    {
        var o = new List<(Shape3D, Transform3D)>();
        foreach (var p in Shapes[shape])
        {
            if (!p.Wedge)
            {
                var (a, b) = BoxWorld(p, origin, rot);
                o.Add((new BoxShape3D { Size = b - a }, new Transform3D(Basis.Identity, (a + b) / 2)));
            }
            else o.Add((new ConvexPolygonShape3D { Points = WedgeWorld(p, origin, rot) }, Transform3D.Identity));
        }
        return o;
    }

    /// <summary>Volumen der Form in m³ (für Ausbeute).</summary>
    public static float Volume(int shape)
    {
        float v = 0;
        foreach (var p in Shapes[shape]) { var s = p.Max - p.Min; v += s.X * s.Y * s.Z * (p.Wedge ? 0.5f : 1f); }
        return v;
    }
}
