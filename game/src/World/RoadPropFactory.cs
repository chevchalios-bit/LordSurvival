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
        // Freileitungen: Durchhang als Parabel aus 6 Stücken, 3 cm Draht, ohne Kollision
        foreach (var (a, b, sag) in w.PowerWires)
        {
            const int seg = 6;
            Vector3 P(float u) => a.Lerp(b, u) - Vector3.Up * (4f * sag * u * (1f - u));
            for (int k = 0; k < seg; k++)
            {
                var q0 = P(k / (float)seg); var q1 = P((k + 1) / (float)seg);
                var d = q1 - q0; var h = new Vector2(d.X, d.Z); float hl = h.Length();
                if (hl < 1e-3f) continue;
                float len = d.Length();
                st.BoxYaw(Mat.Steel, (q0 + q1) / 2, new Vector3(len + 0.02f, 0.03f, 0.03f), YawOf(h / hl), MathF.Min(q0.Y, q1.Y) - 0.1f, false, MathF.Atan2(d.Y, hl));
            }
        }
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
                case PropKind.Strommast:
                {
                    // Holzmast 0,26 m mit Querträger quer zur Straße und drei Isolatoren (Lord Z01/Z19)
                    float lean = p.Pitch;
                    st.BoxYaw(Mat.Wood, c + Vector3.Up * (p.Len / 2 - 0.4f), new Vector3(0.26f, p.Len + 0.8f, 0.26f), yaw, p.Y - 0.8f, true, lean);
                    float crossYaw = YawOf(perp);
                    var top = c + Vector3.Up * (p.Len - 0.15f) + new Vector3(p.Dir.X, 0, p.Dir.Y) * (lean * (p.Len - 0.15f));
                    st.BoxYaw(Mat.Wood, top, new Vector3(1.9f, 0.12f, 0.12f), crossYaw, p.Y, false);
                    foreach (float o in new[] { -0.7f, 0f, 0.7f })
                        st.BoxYaw(Mat.Concrete, top + new Vector3(perp.X, 0, perp.Y) * o + Vector3.Up * 0.12f, new Vector3(0.07f, 0.14f, 0.07f), 0f, p.Y, false);
                    break;
                }
                case PropKind.Wrack:
                    if (p.Text is "Bus" or "Lkw" or "Kleinbus" or "Lieferwagen" or "Traktor" or "Pritschenwagen")
                    {
                        // Platzhalter nach Fahrzeugart (Stadtbild 3.1), bis die Wrackmodelle (assets/fab_welt_w3) angebunden sind
                        float hh = p.Text switch { "Bus" => 3.0f, "Lkw" => 3.2f, "Traktor" => 2.6f, _ => 2.2f }, bw = p.Text is "Bus" or "Lkw" ? 2.5f : p.Text == "Traktor" ? 2.0f : 1.9f;
                        st.BoxYaw(Mat.Steel, c + Vector3.Up * (0.35f + (hh - 0.35f) / 2), new Vector3(p.Len, hh - 0.35f, bw), yaw, p.Y);
                    }
                    else
                    {
                        st.BoxYaw(Mat.Steel, c + Vector3.Up * 0.85f, new Vector3(p.Len, 1.0f, 1.8f), yaw, p.Y);
                        st.BoxYaw(Mat.Steel, c + Vector3.Up * 1.65f - new Vector3(p.Dir.X, 0, p.Dir.Y) * 0.3f, new Vector3(p.Len * 0.5f, 0.6f, 1.6f), yaw, p.Y);
                    }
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
                case PropKind.Wegweiser:
                {
                    int rows = Math.Max(1, p.Text.Split('\n').Length);
                    float top = WegTop(rows);
                    foreach (float sg in new[] { -1f, 1f })
                    {
                        var pc = c + new Vector3(perp.X, 0, perp.Y) * sg * (p.Len / 2 - 0.35f) - new Vector3(p.Dir.X, 0, p.Dir.Y) * 0.06f;
                        st.BoxYaw(Mat.Steel, pc + Vector3.Up * (top / 2), new Vector3(0.08f, top + 0.3f, 0.08f), yaw, p.Y - 0.15f);
                    }
                    float h = rows * WegRow;
                    st.BoxYaw(Mat.Steel, c + Vector3.Up * (top - h / 2), new Vector3(p.Len, h, 0.05f), YawOf(perp), p.Y, false);
                    break;
                }
            }
        }
        return st;
    }

    public const float WegRow = 0.42f;
    public static float WegTop(int rows) => 1.7f + rows * WegRow;

    /// <summary>Farbige Tafelflächen und Beschriftung (nur Darstellung, ohne Kollision).</summary>
    public static void AddSignFaces(WorldGen w, Node3D root)
    {
        var yellow = new StandardMaterial3D { AlbedoColor = new Color(0.93f, 0.74f, 0.08f), Roughness = 0.7f };
        var blue = new StandardMaterial3D { AlbedoColor = new Color(0.10f, 0.27f, 0.58f), Roughness = 0.7f };
        var dark = new StandardMaterial3D { AlbedoColor = new Color(0.04f, 0.04f, 0.04f), Roughness = 0.8f };
        var white = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.95f, 0.95f), Roughness = 0.8f };
        foreach (var p in w.RoadProps)
        {
            if (p.Kind == PropKind.Wegweiser) { AddWegweiser(p, root, yellow, blue, dark, white); continue; }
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

    /// <summary>Tabellenwegweiser: je Ziel eine Zeile (gelb, Autobahn blau) mit Pfeil, Name und Entfernung.</summary>
    private static void AddWegweiser(RoadProp p, Node3D root, Material yellow, Material blue, Material dark, Material white)
    {
        var lines = p.Text.Split('\n');
        float top = WegTop(lines.Length);
        float rotY = MathF.Atan2(p.Dir.X, p.Dir.Y);
        var n3 = new Vector3(p.Dir.X, 0, p.Dir.Y);
        int longest = 8;
        foreach (var l in lines) { var f0 = l.Split('|'); if (f0.Length >= 3) longest = Math.Max(longest, f0[1].Length + 3 + f0[2].Length); }
        for (int i = 0; i < lines.Length; i++)
        {
            var f = lines[i].Split('|');
            if (f.Length < 3) continue;
            char turn = f[0].Length > 0 ? f[0][0] : 'S';
            bool ab = f[1] == "Autobahn";
            float cy = p.Y + top - (i + 0.5f) * WegRow;
            var row = new Node3D { Position = new Vector3(p.Pos.X, cy, p.Pos.Y) + n3 * 0.035f, Rotation = new Vector3(0, rotY, 0) };
            root.AddChild(row);
            float bw = p.Len - 0.06f, bh = WegRow - 0.04f;
            row.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(bw, bh, 0.01f), Material = ab ? blue : yellow }, VisibilityRangeEnd = 300f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            var ink = ab ? white : dark;
            // Pfeil: links/geradeaus am linken Rand, rechts am rechten Rand
            float ax = turn == 'R' ? bw / 2 - 0.24f : -bw / 2 + 0.24f;
            var arrow = new Node3D { Position = new Vector3(ax, 0, 0.012f) };
            arrow.Rotation = new Vector3(0, 0, turn switch { 'L' => MathF.PI, 'R' => 0f, _ => MathF.PI / 2 });
            row.AddChild(arrow);
            void Bar(Vector3 pos, Vector3 size, float rz) => arrow.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = size, Material = ink }, Position = pos, Rotation = new Vector3(0, 0, rz),
                VisibilityRangeEnd = 220f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
            Bar(new Vector3(-0.02f, 0, 0), new Vector3(0.26f, 0.06f, 0.006f), 0);
            Bar(new Vector3(0.06f, 0.045f, 0), new Vector3(0.15f, 0.055f, 0.006f), -0.75f);
            Bar(new Vector3(0.06f, -0.045f, 0), new Vector3(0.15f, 0.055f, 0.006f), 0.75f);
            string text = $"{f[1]}   {f[2]}";
            const int fs = 64;
            float px = MathF.Min(0.0042f, (p.Len - 0.66f) / (longest * fs * 0.55f));   // eine Schriftgröße je Tafel
            row.AddChild(new Label3D
            {
                Text = text, FontSize = fs, PixelSize = px, OutlineSize = 0,
                Modulate = ab ? new Color(0.97f, 0.97f, 0.97f) : new Color(0.05f, 0.05f, 0.05f),
                Position = new Vector3(turn == 'R' ? -0.2f : 0.2f, 0, 0.012f),
                DoubleSided = false, Shaded = true, VisibilityRangeEnd = 160f,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            });
        }
    }
}
