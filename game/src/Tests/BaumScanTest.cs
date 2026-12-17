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
        Try("Stufe 5: Rinde mit eigenem Shader ohne ALPHA-Ausgabe (Stamm sonst teils durchsichtig), Laub mit Alpha-Kante", RindeOhneAlpha);
        Try("Stufe 5: Rinde 1 (Birke 01/03) auf Helligkeit/Farbe von Rinde 2 angeglichen (Median linear ±12 %), Rinde 2 unverändert", RindeAngleich);
        Try("Stufe 5: Impostor-Atlas kennt jede große Birke, Maße > 0", Impostor);
        Try("Stufe 5: Abschnitt nah = je Form volle Birke bis BirkeNahM + 1 Impostor ab BirkeNahM, Unterholz nur nah, fern = nur Impostor", Halter);
        Try("Stufe 5 R3: TerrainManager.Init wärmt Birken + Impostor vor, erster Abschnitt lädt nichts von der Platte (Gegenprobe kalt > 0)", Vorwaermen);
        Try("Stufe 5 R3: Abschnitt-Laubbäume = Birken, mit LS_AUS=birken alte Laubbäume (MakeLaub-Verdrahtung)", Verdrahtung);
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

    private static (bool, string) RindeOhneAlpha()
    {
        var fehler = new List<string>();
        var alpha = new System.Text.RegularExpressions.Regex(@"\bALPHA\w*\s*=");
        foreach (var n in TreeModels.BirkenNamen.Concat(TreeModels.JungbirkenNamen))
        {
            var m = TreeModels.Birke(n);
            if (m == null) { fehler.Add(n + " fehlt"); continue; }
            if (m.SurfaceGetMaterial(0) is not ShaderMaterial r || alpha.IsMatch(r.Shader.Code)) fehler.Add($"{n}: Rinde {(m.SurfaceGetMaterial(0) as ShaderMaterial)?.Shader.ResourcePath}");
            if (m.SurfaceGetMaterial(1) is not ShaderMaterial l || !alpha.IsMatch(l.Shader.Code)) fehler.Add($"{n}: Laub ohne Alpha-Kante");
        }
        var r0 = (ShaderMaterial)TreeModels.Birke(TreeModels.BirkenNamen[0])?.SurfaceGetMaterial(0);
        return (fehler.Count == 0, fehler.Count == 0 ? $"Rinde {r0?.Shader.ResourcePath}, Laub baum_scan" : string.Join("; ", fehler));
    }

    private static Vector3 Median(string pfad, float saett, float hell)
    {
        var img = GD.Load<Texture2D>(pfad).GetImage();
        if (img.IsCompressed()) img.Decompress();
        var r = new List<float>(); var g = new List<float>(); var b = new List<float>();
        for (int y = 0; y < img.GetHeight(); y += 16)
            for (int x = 0; x < img.GetWidth(); x += 16)
            {
                var c = img.GetPixel(x, y).SrgbToLinear();
                float l = 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;
                r.Add((l + (c.R - l) * saett) * hell); g.Add((l + (c.G - l) * saett) * hell); b.Add((l + (c.B - l) * saett) * hell);
            }
        r.Sort(); g.Sort(); b.Sort();
        return new Vector3(r[r.Count / 2], g[g.Count / 2], b[b.Count / 2]);
    }

    private static (bool, string) RindeAngleich()
    {
        var m1 = (ShaderMaterial)TreeModels.Birke("birke_01")?.SurfaceGetMaterial(0);
        var m2 = (ShaderMaterial)TreeModels.Birke("birke_02")?.SurfaceGetMaterial(0);
        if (m1 == null || m2 == null) return (false, "Birke fehlt");
        float s1 = m1.GetShaderParameter("rinde_saett").AsSingle(), h1 = m1.GetShaderParameter("rinde_hell").AsSingle();
        float s2 = m2.GetShaderParameter("rinde_saett").VariantType == Variant.Type.Nil ? 1f : m2.GetShaderParameter("rinde_saett").AsSingle();
        var a = Median("res://assets/baeume/birke/rinde1_albedo.webp", s1, h1);
        var roh = Median("res://assets/baeume/birke/rinde1_albedo.webp", 1f, 1f);
        var z = Median("res://assets/baeume/birke/rinde2_albedo.webp", 1f, 1f);
        bool ok = s2 == 1f && s1 < 1f && Mathf.Abs(a.X / z.X - 1) < 0.12f && Mathf.Abs(a.Y / z.Y - 1) < 0.12f && Mathf.Abs(a.Z / z.Z - 1) < 0.12f;
        return (ok, $"Rinde 1 roh {roh:F3} → Spiel {a:F3}, Rinde 2 {z:F3} (Sättigung {s1}, Helligkeit {h1})");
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
            var voll = mmN.Where(m => m.VisibilityRangeEnd > 0 && !m.Name.ToString().StartsWith("Unterholz")).ToList();
            int unter = mmN.Where(m => m.Name.ToString().StartsWith("Unterholz")).Sum(m => m.Multimesh.InstanceCount);
            var imp = mmN.Where(m => m.VisibilityRangeBegin > 0).ToList();
            int summe = voll.Sum(m => m.Multimesh.InstanceCount);
            var mmF = fern.GetChildren().OfType<MultiMeshInstance3D>().ToList();
            bool ok = voll.Count >= 1 && voll.Count <= TreeModels.BirkenNamen.Length && summe == 40 && imp.Count == 1 && imp[0].Multimesh.InstanceCount == 40
                && imp[0].CastShadow == GeometryInstance3D.ShadowCastingSetting.Off && mmF.Count == 1 && mmF[0].VisibilityRangeBegin == 0
                && Math.Abs(nah.Position.X - 32) < 0.01f && unter >= 10 && unter <= 80
                && fern.GetChildren().OfType<MultiMeshInstance3D>().All(m => !m.Name.ToString().StartsWith("Unterholz"));
            return (ok, $"nah {voll.Count} Formen/{summe} Bäume + {unter} Jungbirken + {imp.Count} Impostor, fern {mmF.Count}");
        }
        finally { nah.Free(); fern.Free(); }
    }
}
