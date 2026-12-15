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
        Try("Stufe 6: Außenflächen kosten im Hausbau wenig (Regel R, großer Bau mit/ohne Haus-Kennung)", Leistung);
        Try("Stufe 6: Abtropfkante unter Fensteröffnung und Dach in CUSTOM0.a (Läufer setzen dort an)", Kante);
        return res;
    }

    /// <summary>Code-QS 15.12. P1-2: großer Bau (Hülle 24 × 24, 4 Geschosse à 4 Blöcke, Decken, Innenwände) mit Haus-Kennung einmal ohne
    /// und einmal mit Außenanalyse; Analyse (Feld + 60.000 Punkte markieren) ≤ 8 ms in der Cloud; Instantiate und Netzbau mit/ohne werden mitgeschrieben (Cloud-Rauschen ±5 ms), Endwert misst der PC-Tageslauf.</summary>
    private static (bool, string) Leistung()
    {
        Structure Bau(byte tag)
        {
            var st = new Structure(0, "gross", 1);
            st.HausTag = tag;
            ushort block = (ushort)Blocks.Find("block");
            for (int x = 0; x < 24; x++) for (int z = 0; z < 24; z++) for (int y = 0; y < 16; y++)
            {
                bool rand = x == 0 || z == 0 || x == 23 || z == 23, decke = y % 4 == 3, innen = (x == 12 || z == 12) && y % 4 != 3;
                bool fenster = rand && y % 4 == 1 && (x + z) % 3 == 1;
                if (!(rand || decke || innen) || fenster) continue;
                st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = block, Mat = Mat.Wood, Block = (sbyte)BMat.Ziegel, C = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f), S = Vector3.One });
            }
            return st;
        }
        double Mess(Structure st)
        {
            double best = double.MaxValue;
            for (int k = 0; k < 7; k++) { GC.Collect(); var sw = Stopwatch.StartNew(); Structure.BuildArrays(st.Pieces, null); best = Math.Min(best, sw.Elapsed.TotalMilliseconds); }
            return best;
        }
        var mit = Bau(Structure.HausHash(new Vector3(3f, 0, 3f)));
        double a, b; long al0, al1, al2;
        try
        {
            // Vergleich wie vor Stufe 6: gleiche Haus-Kennung, nur ohne Außenanalyse (LS_AUS=verwitterung-Pfad)
            AussenFlaechen.AusFuerTest = true; Mess(mit); a = Mess(mit);
            al0 = GC.GetAllocatedBytesForCurrentThread(); Structure.BuildArrays(mit.Pieces, null); long alA = GC.GetAllocatedBytesForCurrentThread() - al0;
            AussenFlaechen.AusFuerTest = false; Mess(mit); b = Mess(mit);
            al1 = GC.GetAllocatedBytesForCurrentThread(); Structure.BuildArrays(mit.Pieces, null); al2 = GC.GetAllocatedBytesForCurrentThread();
            al2 -= al1; al1 = alA;
        }
        finally { AussenFlaechen.AusFuerTest = false; }
        double mehr = b - a;
        // Hauptfaden: Instantiate baut das Netz parallel zur Kollision (Task), gemessen wird die Zeit im Hauptfaden
        double Inst(bool aus)
        {
            double best = double.MaxValue;
            AussenFlaechen.AusFuerTest = aus;
            try
            {
                for (int k = 0; k < 5; k++)
                {
                    var st = Bau(Structure.HausHash(new Vector3(3f, 0, 3f)));
                    GC.Collect();
                    var sw = Stopwatch.StartNew(); var root = st.Instantiate(); double t = sw.Elapsed.TotalMilliseconds;
                    best = Math.Min(best, t); root.Free();
                }
            }
            finally { AussenFlaechen.AusFuerTest = false; }
            return best;
        }
        Inst(true); Inst(false);
        double ia = Inst(true), ib = Inst(false);
        var swA = Stopwatch.StartNew(); var af = new AussenFlaechen(mit.Pieces); double tA = swA.Elapsed.TotalMilliseconds;
        var mb0 = new MeshBuilder(); for (int i = 0; i < 20000; i++) mb0.Tri(new Vector3(0.5f, i % 16, 0), new Vector3(0.5f, i % 16 + 1, 0), new Vector3(0.5f, i % 16, 1), Colors.White, false);
        double tM = double.MaxValue; for (int w = 0; w < 6; w++) { mb0.C0 = null; var swM = Stopwatch.StartNew(); af.Markiere(mb0, 0, 7); tM = Math.Min(tM, swM.Elapsed.TotalMilliseconds); }
        double imehr = ib - ia;
        // Prüfgröße: reine Analysekosten (Feld + Markieren) – Instantiate/Netzbau schwanken in der Cloud um ±5 ms (GC, Fremdlast)
        bool ok = tA + tM <= 8.0;
        return (ok, $"Hauptfaden Instantiate ohne Außenanalyse {ia:0.0} ms, mit {ib:0.0} ms (+{imehr:0.0}); reiner Netzbau {mit.Pieces.Count} Teile: ohne Außenanalyse {a:0.0} ms, mit {b:0.0} ms (+{mehr:0.0}; Feld {tA:0.0} ms, 60.000 Punkte markieren {tM:0.0} ms); Allokation {al1 / 1024} KB → {al2 / 1024} KB");
    }

    /// <summary>Häuschen mit Fensteröffnung in der Westwand (x = 0, y = 1, z = 2): Fläche darunter hat die Kante 1 m über dem Boden,
    /// eine Wandfläche ohne Öffnung die Dachoberkante (3 m).</summary>
    private static (bool, string) Kante()
    {
        var st = new Structure(0, "kante", 1);
        st.HausTag = Structure.HausHash(new Vector3(3f, 0, 3f));
        ushort block = (ushort)Blocks.Find("block");
        for (int x = 0; x < 5; x++) for (int z = 0; z < 5; z++) for (int y = -1; y < 3; y++)
        {
            bool rand = x == 0 || z == 0 || x == 4 || z == 4;
            if (y >= 0 && y < 2 && !rand) continue;
            if (x == 0 && z == 2 && y == 1) continue;   // Fenster
            st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = block, Mat = Mat.Wood, Block = (sbyte)BMat.HolzGestrichen, C = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f), S = Vector3.One });
        }
        var arr = Structure.BuildArrays(st.Pieces, null);
        float unterFenster = -1, ohne = -1;
        foreach (var mb in arr.Values)
        {
            if (mb.C0 == null) continue;
            for (int i = 0; i + 2 < mb.Count && i * 4 + 11 < mb.C0.Count; i += 3)
            {
                var m = (mb.V[i] + mb.V[i + 1] + mb.V[i + 2]) / 3f;
                if (mb.N[i].X > -0.9f || m.X > 0.01f || m.Y < 0f || m.Y > 1f) continue;   // Westwand außen, unterste Reihe
                for (int j = 0; j < 3; j++)
                {
                    if (MathF.Abs(mb.V[i + j].Y) > 0.01f) continue;   // Punkt am Wandfuß
                    float ka = mb.C0[(i + j) * 4 + 3] / 10f;
                    if (m.Z > 2f && m.Z < 3f) unterFenster = ka;
                    if (m.Z > 3f && m.Z < 4f) ohne = ka;
                }
            }
        }
        bool ok = MathF.Abs(unterFenster - 1f) < 0.05f && MathF.Abs(ohne - 3f) < 0.05f;
        return (ok, $"Abstand zur Kante am Wandfuß: unter dem Fenster {unterFenster:0.0} m (soll 1,0), ohne Öffnung {ohne:0.0} m (soll 3,0 = Dachoberkante)");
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
