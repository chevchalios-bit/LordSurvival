using System;
using System.Collections.Generic;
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
        return n;
    }
}
