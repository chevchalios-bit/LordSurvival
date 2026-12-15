using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>
/// Endgrafik Stufe 6 (Master v19 04a gealterte Oberflächen, Gebäude-Prompt Q4): Außen-/Innenflächen für Wetterspuren.
/// Einzeln: LS_TEST=VerwitterungTest.
/// </summary>
public static class VerwitterungTest
{
    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var only = System.Environment.GetEnvironmentVariable("LS_TEST");
        void Try(string name, Func<(bool, string)> f)
        {
            if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains("VerwitterungTest")) return;
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/"))); }
        }
        Try("Stufe 6: Außenflächen erkannt (Außenwand außen, Innenwand und Decke innen, Dach außen) in CUSTOM0.r", Haus);
        return res;
    }

    /// <summary>Häuschen 5 × 5 Zellen, Bodenplatte, Wände 2 hoch aus Blöcken, Dach als Blocklage, innen 3 × 3 × 2 Luft.</summary>
    private static (bool, string) Haus()
    {
        var st = new Structure(0, "verwitterung", 1);
        st.HausTag = Structure.HausHash(new Vector3(3f, 0, 3f));
        ushort block = (ushort)Blocks.Find("block");
        for (int x = 0; x < 5; x++) for (int z = 0; z < 5; z++) for (int y = -1; y < 3; y++)
        {
            bool rand = x == 0 || z == 0 || x == 4 || z == 4;
            if (y >= 0 && y < 2 && !rand) continue;   // y = -1 Bodenplatte, y = 2 Dach
            st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = block, Mat = Mat.Wood, Block = (sbyte)BMat.HolzGestrichen, C = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f), S = Vector3.One });
        }
        var sw = Stopwatch.StartNew();
        var arr = Structure.BuildArrays(st.Pieces, null);
        double ms = sw.Elapsed.TotalMilliseconds;
        int aussenWand = 0, innenWand = 0, falschAussen = 0, falschInnen = 0, dach = 0, decke = 0;
        foreach (var mb in arr.Values)
        {
            if (mb.C0 == null) continue;
            for (int i = 0; i < mb.Count; i++)
            {
                if (i * 4 >= mb.C0.Count) break;
                bool aussen = mb.C0[i * 4] == 255;
                var p = mb.V[i]; var n = mb.N[i];
                // erwartet: Fläche liegt außen, wenn ihr Punkt auf der Hüllfläche 0/5 (Wände) oder y = 3 (Dach) nach außen zeigt
                bool wandAussen = (MathF.Abs(n.X) > 0.9f && (p.X < 0.01f || p.X > 4.99f)) || (MathF.Abs(n.Z) > 0.9f && (p.Z < 0.01f || p.Z > 4.99f));
                bool wandInnen = (MathF.Abs(n.X) > 0.9f && (MathF.Abs(p.X - 1f) < 0.01f || MathF.Abs(p.X - 4f) < 0.01f) && p.Y < 2f && p.Z > 1f && p.Z < 4f)
                              || (MathF.Abs(n.Z) > 0.9f && (MathF.Abs(p.Z - 1f) < 0.01f || MathF.Abs(p.Z - 4f) < 0.01f) && p.Y < 2f && p.X > 1f && p.X < 4f);
                bool istDach = n.Y > 0.9f && p.Y > 2.99f;
                bool istDecke = n.Y < -0.9f && MathF.Abs(p.Y - 2f) < 0.01f && p.X > 1f && p.X < 4f && p.Z > 1f && p.Z < 4f;
                if (wandAussen) { aussenWand++; if (!aussen) falschInnen++; }
                if (wandInnen) { innenWand++; if (aussen) falschAussen++; }
                if (istDach) { dach++; if (!aussen) falschInnen++; }
                if (istDecke) { decke++; if (aussen) falschAussen++; }
            }
        }
        bool ok = aussenWand > 0 && innenWand > 0 && dach > 0 && decke > 0 && falschAussen == 0 && falschInnen == 0;
        return (ok, $"Punkte Außenwand {aussenWand}, Innenwand {innenWand}, Dach {dach}, Decke {decke}; falsch außen {falschAussen}, falsch innen {falschInnen}; Netzbau {ms:0.0} ms");
    }
}
