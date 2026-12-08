using System.Linq;
using Godot;

namespace LordSurvival.World;

/// <summary>Liste P je Entfernungsstufe (Leistungsprüfer 8.12.): Draw Calls und Dreiecke je Stufe aus VisibilityRangeEnd der Netze, dazu die Schattenwerfer.
/// Nah &lt; 40 m, mittel 40–150 m, fern &gt; 150 m; ohne Maßstabsfigur.</summary>
public static class ListePStufen
{
    public static readonly (float d, string n)[] Stufen = { (20f, "nah"), (60f, "mittel"), (200f, "fern") };

    public static (int[] dc, long[] tr, int[] sdc, long[] str) Zaehlen(Node root)
    {
        var dc = new int[3]; var tr = new long[3]; var sdc = new int[3]; var str = new long[3];
        bool detail = System.Environment.GetEnvironmentVariable("LS_LP_DETAIL") == "1";
        void Walk(Node n)
        {
            if (n.Name.ToString().StartsWith("Massstab")) return;
            if (n is GeometryInstance3D gi && gi.Visible)
            {
                Mesh mesh = gi is MeshInstance3D mi ? mi.Mesh : gi is MultiMeshInstance3D mm ? mm.Multimesh?.Mesh : null;
                int count = gi is MultiMeshInstance3D m2 ? m2.Multimesh.InstanceCount : 1;
                if (mesh != null && count > 0)
                {
                    if (detail) GD.Print($"LP {n.GetParent()?.Name}/{n.Name} {mesh.GetSurfaceCount()} Fl ×{count} {mesh.GetFaces().Length / 3} Dr Ende {gi.VisibilityRangeEnd} Schatten {gi.CastShadow}");
                    long t = (long)mesh.GetFaces().Length / 3 * count;
                    for (int i = 0; i < 3; i++)
                    {
                        if (gi.VisibilityRangeEnd > 0 && Stufen[i].d > gi.VisibilityRangeEnd) continue;
                        if (gi.VisibilityRangeBegin > 0 && Stufen[i].d < gi.VisibilityRangeBegin) continue;
                        dc[i] += mesh.GetSurfaceCount(); tr[i] += t;
                        if (gi.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off) { sdc[i] += mesh.GetSurfaceCount(); str[i] += t; }
                    }
                }
            }
            foreach (var c in n.GetChildren()) Walk(c);
        }
        Walk(root);
        return (dc, tr, sdc, str);
    }

    public static string Text(Node root)
    {
        var (dc, tr, sdc, str) = Zaehlen(root);
        return string.Join("; ", Enumerable.Range(0, 3).Select(i => $"{Stufen[i].n} {dc[i]} Draw Calls / {tr[i]} Dreiecke (Schatten {sdc[i]} / {str[i]})"));
    }
}
