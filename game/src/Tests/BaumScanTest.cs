using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.World;
using LordSurvival.Core;

namespace LordSurvival.Tests;

/// <summary>
/// Stufe 5 Endgrafik (Master v19 Kap. 04a Vegetation, 13d Leistung): Scan-Birken, Impostor-Fernstufe, Abschnittshalter.
/// Einzeln: LS_TEST=BaumScanTest.
/// </summary>
public static class BaumScanTest
{
    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var only = System.Environment.GetEnvironmentVariable("LS_TEST");
        void Try(string name, Func<(bool, string)> f)
        {
            if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains("BaumScanTest")) return;
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/"))); }
        }
        Try("Stufe 5: alle Birken laden mit Rinde + Laub, ≤ 12.000 Dreiecke, Höhe 12–32 m", Birken);
        Try("Stufe 5: Impostor-Atlas kennt jede große Birke, Maße > 0", Impostor);
        Try("Stufe 5: Abschnitt nah = je Form volle Birke bis BirkeNahM + 1 Impostor ab BirkeNahM, Unterholz + Waldboden (Farn/Totast ohne Schatten) nur nah, fern = nur Impostor", Halter);
        Try("Stufe 5 R3: TerrainManager.Init wärmt Birken + Impostor vor, erster Abschnitt lädt nichts von der Platte (Gegenprobe kalt > 0)", Vorwaermen);
        Try("Stufe 5 R3: Abschnitt-Laubbäume = Birken, mit LS_AUS=birken alte Laubbäume (MakeLaub-Verdrahtung)", Verdrahtung);
        Try("Stufe 5b Spielweg: echter Abschnitt (BaumOrte LORD-16 → TerrainManager.MakeLaub) setzt Farne/Totäste, Gegenprobe LS_AUS=waldboden = 0", WaldbodenSpielweg);
        Try("Stufe 5 R3: Überblendung voll ↔ Impostor um BirkeNahM (Fade Self, Rand > 0)", Ueberblendung);
        _tm?.Free(); _tm = null;
        return res;
    }

    private static TerrainManager _tm;
    private static TerrainManager Tm()
    {
        if (_tm != null) return _tm;
        _tm = new TerrainManager();
        _tm.Init(new WorldGen(new WorldConfig { Seed = "LORD-16" }), new StandardMaterial3D(), new BoxMesh(), new BoxMesh());
        return _tm;
    }

    private static List<Transform3D> Liste(int n)
    {
        var l = new List<Transform3D>(); var r = new LordSurvival.Core.Rng(9);
        for (int k = 0; k < n; k++) l.Add(new Transform3D(Basis.Identity, new Vector3(r.Range(0, 64), 0, r.Range(0, 64))));
        return l;
    }

    private static (bool, string) Vorwaermen()
    {
        // Gegenprobe: ohne Vorwärmen lädt der erste Abschnitt von der Platte
        TreeModels.CacheLeerenFuerTest();
        int g0 = TreeModels.KaltLadungen;
        var kalt = TreeModels.BirkenHalter(Liste(30), 0, new Vector3(32, 0, 32), 140f);
        int gegen = TreeModels.KaltLadungen - g0;
        kalt.Free();
        // Weg im Spiel: Init (Ladebild) wärmt vor, danach kostet ein Abschnitt keine Ladung mehr
        TreeModels.CacheLeerenFuerTest();
        _tm?.Free(); _tm = null;
        var tm = Tm();
        int k0 = TreeModels.KaltLadungen;
        var n = tm.MakeLaub(Liste(30), 0, new Vector3(32, 0, 32));
        int warm = TreeModels.KaltLadungen - k0;
        n.QueueFree();
        return (gegen > 0 && warm == 0, $"kalt {gegen} Ladungen im Abschnitt, nach Init {warm}; Vorwärmen {TreeModels.VorwaermMs:0} ms");
    }

    private static (bool, string) Verdrahtung()
    {
        var tm = Tm();
        var birken = TreeModels.BirkenNamen.Select(TreeModels.Birke).ToHashSet();
        var a = tm.MakeLaub(Liste(30), 0, new Vector3(32, 0, 32));
        int mitBirke = a.GetChildren().OfType<MultiMeshInstance3D>().Count(m => birken.Contains(m.Multimesh.Mesh));
        LordSurvival.Env.EnvController.SetzeAusFuerTest("birken", true);
        Node3D b;
        try { b = tm.MakeLaub(Liste(30), 0, new Vector3(32, 0, 32)); }
        finally { LordSurvival.Env.EnvController.SetzeAusFuerTest("birken", false); }
        var mmB = b.GetChildren().OfType<MultiMeshInstance3D>().ToList();
        int altBirke = mmB.Count(m => birken.Contains(m.Multimesh.Mesh));
        a.QueueFree(); b.QueueFree();
        return (mitBirke > 0 && altBirke == 0 && mmB.Count > 0, $"Birken an: {mitBirke} Birken-Instanzen; LS_AUS=birken: {mmB.Count} alte, {altBirke} Birken");
    }

    private static (bool, string) Ueberblendung()
    {
        var h = TreeModels.BirkenHalter(Liste(30), 0, new Vector3(32, 0, 32), 140f);
        try
        {
            var mm = h.GetChildren().OfType<MultiMeshInstance3D>().ToList();
            var voll = mm.Where(m => m.VisibilityRangeEnd == 140f).ToList();
            var imp = mm.First(m => m.Name == "Impostor");
            bool ok = voll.Count > 0 && voll.All(m => m.VisibilityRangeFadeMode == GeometryInstance3D.VisibilityRangeFadeModeEnum.Self && m.VisibilityRangeEndMargin > 0)
                && imp.VisibilityRangeFadeMode == GeometryInstance3D.VisibilityRangeFadeModeEnum.Self && imp.VisibilityRangeBeginMargin > 0;
            return (ok, $"Rand {TreeModels.UeberblendM} m, {voll.Count} volle Formen");
        }
        finally { h.Free(); }
    }

    private static (bool, string) Birken()
    {
        var fehler = new List<string>(); int maxT = 0;
        foreach (var n in TreeModels.BirkenNamen.Concat(TreeModels.JungbirkenNamen))
        {
            var m = TreeModels.Birke(n);
            if (m == null) { fehler.Add(n + " fehlt"); continue; }
            int tris = 0;
            for (int s = 0; s < m.GetSurfaceCount(); s++) tris += ((int[])m.SurfaceGetArrays(s)[(int)Mesh.ArrayType.Index]).Length / 3;
            maxT = Math.Max(maxT, tris);
            if (m.GetSurfaceCount() != 2) fehler.Add($"{n}: {m.GetSurfaceCount()} Flächen");
            if (tris > 12000) fehler.Add($"{n}: {tris} Dreiecke");
            if (m.SurfaceGetMaterial(0) is not ShaderMaterial || m.SurfaceGetMaterial(1) is not ShaderMaterial) fehler.Add($"{n}: Material fehlt");
            float h = m.GetAabb().End.Y;
            if (TreeModels.BirkenNamen.Contains(n) && (h < 12f || h > 32f)) fehler.Add($"{n}: Höhe {h:0.0}");
        }
        return (fehler.Count == 0, fehler.Count == 0 ? $"größte Form {maxT} Dreiecke" : string.Join("; ", fehler));
    }

    private static (bool, string) Impostor()
    {
        var mesh = TreeModels.ImpostorMesh();
        var fehlt = TreeModels.BirkenNamen.Where(n => TreeModels.ImpostorZeile(n) < 0).ToList();
        var aabb = mesh.CustomAabb;
        return (fehlt.Count == 0 && aabb.Size.Y > 10f && mesh.SurfaceGetMaterial(0) is ShaderMaterial,
            fehlt.Count == 0 ? $"Begrenzung {aabb.Size.X:0.0} × {aabb.Size.Y:0.0} m" : "fehlt: " + string.Join(",", fehlt));
    }

    private static (bool, string) Halter()
    {
        var liste = new List<Transform3D>();
        var r = new LordSurvival.Core.Rng(5);
        for (int k = 0; k < 40; k++) liste.Add(new Transform3D(Basis.Identity, new Vector3(r.Range(0, 64), 0, r.Range(0, 64))));
        var nah = TreeModels.BirkenHalter(liste, 0, new Vector3(32, 0, 32), 140f);
        var fern = TreeModels.BirkenHalter(liste, 1, new Vector3(32, 0, 32), 140f);
        try
        {
            var mmN = nah.GetChildren().OfType<MultiMeshInstance3D>().ToList();
            bool Boden(MultiMeshInstance3D m) { var nm = m.Name.ToString(); return nm.StartsWith("Farn") || nm.StartsWith("Totast"); }
            var voll = mmN.Where(m => m.VisibilityRangeEnd > 0 && !m.Name.ToString().StartsWith("Unterholz") && !Boden(m)).ToList();
            var boden = mmN.Where(Boden).ToList();
            int farne = boden.Where(m => m.Name.ToString().StartsWith("Farn")).Sum(m => m.Multimesh.InstanceCount);
            int aeste = boden.Where(m => m.Name.ToString().StartsWith("Totast")).Sum(m => m.Multimesh.InstanceCount);
            bool bodenOk = farne >= 40 && farne <= 160 && aeste >= 4 && aeste <= 30
                && boden.All(m => m.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off && m.VisibilityRangeEnd > 0 && m.VisibilityRangeEnd <= 140f * 0.4f + 0.01f);
            int unter = mmN.Where(m => m.Name.ToString().StartsWith("Unterholz")).Sum(m => m.Multimesh.InstanceCount);
            var imp = mmN.Where(m => m.VisibilityRangeBegin > 0).ToList();
            int summe = voll.Sum(m => m.Multimesh.InstanceCount);
            var mmF = fern.GetChildren().OfType<MultiMeshInstance3D>().ToList();
            bool ok = voll.Count >= 1 && voll.Count <= TreeModels.BirkenNamen.Length && summe == 40 && imp.Count == 1 && imp[0].Multimesh.InstanceCount == 40
                && imp[0].CastShadow == GeometryInstance3D.ShadowCastingSetting.Off && mmF.Count == 1 && mmF[0].VisibilityRangeBegin == 0
                && Math.Abs(nah.Position.X - 32) < 0.01f && unter >= 10 && unter <= 80
                && fern.GetChildren().OfType<MultiMeshInstance3D>().All(m => !m.Name.ToString().StartsWith("Unterholz") && !Boden(m)) && bodenOk;
            return (ok, $"nah {voll.Count} Formen/{summe} Bäume + {unter} Jungbirken + {farne} Farne/{aeste} Totäste + {imp.Count} Impostor, fern {mmF.Count}");
        }
        finally { nah.Free(); fern.Free(); }
    }

    private static (bool, string) WaldbodenSpielweg()
    {
        // Spielweg wie im Release: Baumstandorte eines dichten Waldabschnitts aus der Welt, dann der Abschnittsbau des TerrainManager
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        int cx = (int)MathF.Floor((-1128f + w.Half) / TerrainManager.ChunkSize), cz = (int)MathF.Floor((-562f + w.Half) / TerrainManager.ChunkSize);
        var orte = new List<(Transform3D tr, bool pine, int t)>();
        TerrainManager.BaumOrte(w, cx, cz, orte);
        var laub = orte.Where(o => !o.pine).Select(o => o.tr).ToList();
        var mitte = new Vector3(-w.Half + (cx + 0.5f) * TerrainManager.ChunkSize, 0, -w.Half + (cz + 0.5f) * TerrainManager.ChunkSize);
        var tm = Tm();
        int Zaehle(Node3D n, string art) => n.GetChildren().OfType<MultiMeshInstance3D>().Where(m => m.Name.ToString().StartsWith(art)).Sum(m => m.Multimesh.InstanceCount);
        int f0 = TreeModels.FarneGesetzt;
        var an = tm.MakeLaub(laub, 0, mitte);
        int farne = Zaehle(an, "Farn"), aeste = Zaehle(an, "Totast"), zaehler = TreeModels.FarneGesetzt - f0;
        LordSurvival.Env.EnvController.SetzeAusFuerTest("waldboden", true);
        Node3D aus;
        try { aus = tm.MakeLaub(laub, 0, mitte); }
        finally { LordSurvival.Env.EnvController.SetzeAusFuerTest("waldboden", false); }
        int farneAus = Zaehle(aus, "Farn") + Zaehle(aus, "Totast");
        an.QueueFree(); aus.QueueFree();
        bool ok = laub.Count >= 5 && farne >= laub.Count && aeste > 0 && zaehler == farne && farneAus == 0;
        return (ok, $"Abschnitt {cx},{cz}: {laub.Count} Laubbäume, {farne} Farne, {aeste} Totäste, Zähler {zaehler}; LS_AUS=waldboden: {farneAus}");
    }
}
