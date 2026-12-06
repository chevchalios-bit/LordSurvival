using System;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Baut die Straßenausstattung (Kapitel 01a) als ein Bauwerk: Leitplanken, Mittelwand, Sperren, Wracks, Schilder mit Beschriftung.</summary>
public static class RoadPropFactory
{
    private static float YawOf(Vector2 along) => MathF.Atan2(-along.Y, along.X);

    public static Structure Build(WorldGen w, int structId)
    {
        var st = new Structure(structId, "Strassenausstattung", Rng.Mix(w.SeedHash, 0x51611E)) { VisibilityEnd = 650f };
        foreach (var p in w.RoadProps)
        {
            var c = new Vector3(p.Pos.X, p.Y, p.Pos.Y);
            var perp = new Vector2(-p.Dir.Y, p.Dir.X);
            float yaw = YawOf(p.Dir);
            switch (p.Kind)
            {
                case PropKind.Leitplanke:
                    st.BoxYaw(Mat.Steel, c + Vector3.Up * 0.72f, new Vector3(p.Len, 0.34f, 0.12f), yaw, p.Y, true, p.Pitch);
                    st.BoxYaw(Mat.Steel, c + Vector3.Up * 0.3f - new Vector3(p.Dir.X, 0, p.Dir.Y) * (p.Len / 2 - 0.1f), new Vector3(0.12f, 0.9f, 0.12f), yaw, p.Y - 0.3f, false);
                    break;
                case PropKind.Mittelwand:
                    st.BoxYaw(Mat.Concrete, c + Vector3.Up * 0.38f, new Vector3(p.Len, 0.95f, 0.55f), yaw, p.Y - 0.1f, true, p.Pitch);
                    break;
                case PropKind.Betonsperre:
                    st.BoxYaw(Mat.Concrete, c + Vector3.Up * 0.42f, new Vector3(p.Len, 1.0f, 0.65f), yaw, p.Y - 0.1f);
                    break;
                case PropKind.Wrack:
                    st.BoxYaw(Mat.Steel, c + Vector3.Up * 0.85f, new Vector3(4.4f, 1.0f, 1.8f), yaw, p.Y);
                    st.BoxYaw(Mat.Steel, c + Vector3.Up * 1.65f - new Vector3(p.Dir.X, 0, p.Dir.Y) * 0.3f, new Vector3(2.2f, 0.6f, 1.6f), yaw, p.Y);
                    break;
                case PropKind.Ortsschild:
                    st.BoxYaw(Mat.Steel, c + Vector3.Up * 1.25f, new Vector3(0.09f, 2.7f, 0.09f), yaw, p.Y - 0.1f);
                    st.BoxYaw(Mat.Steel, c + Vector3.Up * 2.2f, new Vector3(p.Len, 0.8f, 0.05f), YawOf(perp), p.Y, false);
                    break;
                case PropKind.Ausfahrtschild:
                    foreach (float sg in new[] { -1f, 1f })
                    {
                        var pc = c + new Vector3(perp.X, 0, perp.Y) * sg * (p.Len / 2 - 0.4f);
                        st.BoxYaw(Mat.Steel, pc + Vector3.Up * 2.6f, new Vector3(0.16f, 5.6f, 0.16f), yaw, p.Y - 0.2f);
                    }
                    st.BoxYaw(Mat.Steel, c + Vector3.Up * 4.6f, new Vector3(p.Len, 2.2f, 0.08f), YawOf(perp), p.Y, false);
                    break;
            }
        }
        return st;
    }

    /// <summary>Farbige Tafelflächen und Beschriftung (nur Darstellung, ohne Kollision).</summary>
    public static void AddSignFaces(WorldGen w, Node3D root)
    {
        var yellow = new StandardMaterial3D { AlbedoColor = new Color(0.93f, 0.74f, 0.08f), Roughness = 0.7f };
        var blue = new StandardMaterial3D { AlbedoColor = new Color(0.10f, 0.27f, 0.58f), Roughness = 0.7f };
        foreach (var p in w.RoadProps)
        {
            if (p.Kind is not (PropKind.Ortsschild or PropKind.Ausfahrtschild)) continue;
            bool town = p.Kind == PropKind.Ortsschild;
            float bw = p.Len - 0.08f, bh = town ? 0.72f : 2.1f, cy = p.Y + (town ? 2.2f : 4.6f);
            var n3 = new Vector3(p.Dir.X, 0, p.Dir.Y);
            float rotY = MathF.Atan2(p.Dir.X, p.Dir.Y);   // +Z der Fläche zeigt zum ankommenden Verkehr
            var centre = new Vector3(p.Pos.X, cy, p.Pos.Y) + n3 * (town ? 0.035f : 0.05f);
            var face = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(bw, bh, 0.01f), Material = town ? yellow : blue },
                Position = centre, Rotation = new Vector3(0, rotY, 0), VisibilityRangeEnd = 400f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            root.AddChild(face);
            string longest = 0 < p.Text.Length ? p.Text : " ";
            int chars = 1; foreach (var line in longest.Split('\n')) chars = Math.Max(chars, line.Length);
            const int fs = 64;
            float px = MathF.Min(town ? 0.0055f : 0.009f, bw * 0.86f / (chars * fs * 0.58f));
            root.AddChild(new Label3D
            {
                Text = p.Text, FontSize = fs, PixelSize = px, OutlineSize = 0,
                Modulate = town ? new Color(0.05f, 0.05f, 0.05f) : new Color(0.97f, 0.97f, 0.97f),
                Position = centre + n3 * 0.012f, Rotation = new Vector3(0, rotY, 0),
                DoubleSided = false, Shaded = true, VisibilityRangeEnd = 220f,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            });
        }
    }
}
