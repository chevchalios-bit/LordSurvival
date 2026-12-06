using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Baut Dreiecksnetze in verwalteten Listen auf (ohne SurfaceTool). Kann in Hintergrund-Threads laufen;
/// erst <see cref="Commit"/> erzeugt die Ressource und gehört auf den Hauptthread.
/// </summary>
public sealed class MeshBuilder
{
    public readonly List<Vector3> V = new(), N = new();
    public readonly List<Color> C = new();
    /// <summary>Optional UV2 (x = 1: frische Bruchfläche für den Blockshader, Lord 6.12. 15:48). Gilt für die ersten U2.Count Punkte, Rest 0.</summary>
    public List<Vector2> U2;
    public int Count => V.Count;

    private static readonly Vector3[] Normals = { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward };

    public void Box(Vector3 c, Vector3 size, Color col, float yaw = 0f) => Box(c, size, col, yaw == 0f ? Basis.Identity : new Basis(Vector3.Up, yaw));

    public void Box(Vector3 c, Vector3 size, Color col, Basis basis)
    {
        var h = size * 0.5f;
        foreach (var n0 in Normals)
        {
            Vector3 a = MathF.Abs(n0.Y) > 0.5f ? Vector3.Right : Vector3.Up;
            Vector3 b = n0.Cross(a);
            a = b.Cross(n0);
            Vector3 center = n0 * h;
            Vector3 ea = a * h, eb = b * h;
            Vector3 p0 = center - ea - eb, p1 = center + ea - eb, p2 = center + ea + eb, p3 = center - ea + eb;
            var nn = basis * n0;
            p0 = c + basis * p0; p1 = c + basis * p1; p2 = c + basis * p2; p3 = c + basis * p3;
            Add(p0, nn, col); Add(p2, nn, col); Add(p1, nn, col);
            Add(p0, nn, col); Add(p3, nn, col); Add(p2, nn, col);
        }
    }

    /// <summary>Dreieck; doppelseitig für Dachflächen, die auch von innen sichtbar sind.</summary>
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, bool twoSided)
    {
        var n = (c - a).Cross(b - a).Normalized();
        Add(a, n, col); Add(b, n, col); Add(c, n, col);
        if (twoSided) { Add(a, -n, col); Add(c, -n, col); Add(b, -n, col); }
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, bool twoSided)
    {
        Tri(a, b, c, col, twoSided); Tri(a, c, d, col, twoSided);
    }

    private void Add(Vector3 p, Vector3 n, Color c) { V.Add(p); N.Add(n); C.Add(c); }

    /// <summary>Nur auf dem Hauptthread aufrufen.</summary>
    public ArrayMesh Commit(Material m)
    {
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = V.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = N.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = C.ToArray();
        if (U2 != null) { while (U2.Count < V.Count) U2.Add(Vector2.Zero); if (U2.Count > V.Count) U2.RemoveRange(V.Count, U2.Count - V.Count); arrays[(int)Mesh.ArrayType.TexUV2] = U2.ToArray(); }
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, m);
        return mesh;
    }
}
