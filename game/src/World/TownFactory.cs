using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LordSurvival.World;

/// <summary>Stadtbild ab ls-gen-3.1: Grundstückszäune als Katalogblöcke in die Orts-Structure (zerstörbar, Kollision nach Form).</summary>
public static class TownFactory
{
    public static int Fences(Structure st, WorldGen w, Settlement s)
    {
        int n = 0;
        var shapes = new Dictionary<string, BShape>();
        foreach (var f in w.FenceCells)
        {
            if (f.Town != s) continue;
            string id = WorldGen.FenceShapeId(f.Kind, f.Low);
            if (!shapes.TryGetValue(id, out var shape)) shapes[id] = shape = (BShape)Blocks.Find(id);
            if ((int)shape < 0) continue;
            var mat = WorldGen.FenceMat(f.Kind);
            // Fuß 4 cm im Boden: am Hang nie schwebend (Höhe nach allen Geländeänderungen)
            float x = f.X + 0.5f, z = f.Z + 0.5f;
            float y = MathF.Min(MathF.Min(w.Height(x - 0.45f, z - 0.45f), w.Height(x + 0.45f, z + 0.45f)), MathF.Min(w.Height(x - 0.45f, z + 0.45f), w.Height(x + 0.45f, z - 0.45f))) - 0.04f;
            st.Add(new Piece
            {
                Kind = PieceKind.Shaped, ShapeId = (ushort)shape, Rot4 = (byte)(f.AlongZ ? 1 : 0), Mat = BaseBuilder.PieceMat(mat), Block = (sbyte)mat,
                C = new Vector3(x, y + 0.5f, z), S = Vector3.One, FloorY = y, MaxHp = BaseBuilder.MaxHp(shape, mat), Need = 1,
            });
            n++;
        }
        // S-Anschluss (Bau/Welt R64): Zaunenden schließen. Endet ein Zaunzug, sitzt ein Pfosten genau an der Kante; trifft er übers Eck
        // auf einen quer laufenden Zaun, schließt ein Querfeld die halbe Zelle bis zur Ecke (Spalt 0).
        var cells = new HashSet<(int, int, bool)>();
        foreach (var f in w.FenceCells) if (f.Town == s) cells.Add((f.X, f.Z, f.AlongZ));
        foreach (var f in w.FenceCells)
        {
            if (f.Town != s) continue;
            var mat = WorldGen.FenceMat(f.Kind);
            int dx = f.AlongZ ? 0 : 1, dz = f.AlongZ ? 1 : 0;
            foreach (int sg in new[] { -1, 1 })
            {
                if (cells.Contains((f.X + dx * sg, f.Z + dz * sg, f.AlongZ))) continue;
                float cx = f.X + 0.5f, cz = f.Z + 0.5f;
                // Querzaun übers Eck: Nachbarzelle quer zur Laufrichtung mit anderer Ausrichtung
                bool corner = false;
                foreach (int pg in new[] { -1, 1 })
                {
                    int px = f.X + dz * pg, pz = f.Z + dx * pg;
                    if (!cells.Contains((px, pz, !f.AlongZ))) continue;
                    var panel = (BShape)Blocks.Find(WorldGen.FenceShapeId(f.Kind, f.Low));
                    if ((int)panel < 0) continue;
                    float qx = cx + dz * pg * 0.5f, qz = cz + dx * pg * 0.5f;
                    float qy = w.Height(qx, qz) - 0.04f;
                    st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (ushort)panel, Rot4 = (byte)(!f.AlongZ ? 1 : 0), Mat = BaseBuilder.PieceMat(mat), Block = (sbyte)mat,
                        C = new Vector3(qx, qy + 0.5f, qz), S = Vector3.One, FloorY = qy, MaxHp = BaseBuilder.MaxHp(panel, mat), Need = 1 });
                    corner = true; n++;
                }
                if (corner) continue;
                var post = (BShape)Blocks.Find(f.Low || f.Kind == FenceKind.Koppelzaun ? "lzp_4" : "lzp_8");
                if ((int)post < 0) continue;
                float ex = cx + dx * sg * 0.5f, ez = cz + dz * sg * 0.5f;
                float ey = w.Height(ex, ez) - 0.04f;
                st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (ushort)post, Rot4 = 0, Mat = BaseBuilder.PieceMat(mat), Block = (sbyte)mat,
                    C = new Vector3(ex, ey + 0.5f, ez), S = Vector3.One, FloorY = ey, MaxHp = BaseBuilder.MaxHp(post, mat), Need = 1 });
                n++;
            }
        }
        return n;
    }
}
