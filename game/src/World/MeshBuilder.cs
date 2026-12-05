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
    public int Count => V.Count;

    private static readonly Vector3[] Normals = { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward };

    public void Box(Vector3 c, Vector3 size, Color col)
    {
        var h = size * 0.5f;
        foreach (var nn in Normals)
        {
            Vector3 a = MathF.Abs(nn.Y) > 0.5f ? Vector3.Right : Vector3.Up;
            Vector3 b = nn.Cross(a);
            a = b.Cross(nn);
            Vector3 center = c + nn * h;
            Vector3 ea = a * h, eb = b * h;
            Vector3 p0 = center - ea - eb, p1 = center + ea - eb, p2 = center + ea + eb, p3 = center - ea + eb;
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
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, m);
        return mesh;
    }
}
