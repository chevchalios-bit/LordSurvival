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
        Try("Stufe 5: Abschnitt nah = je Form volle Birke bis BirkeNahM + 1 Impostor ab BirkeNahM, Unterholz + Waldboden (Farn/Totast ohne Schatten) nur nah, fern = nur Impostor, Impostor mit Schatten (LS_AUS=impostorschatten ohne)", Halter);
        Try("Stufe 5 R3: TerrainManager.Init wärmt Birken + Impostor vor, erster Abschnitt lädt nichts von der Platte (Gegenprobe kalt > 0)", Vorwaermen);
        Try("Stufe 5 R3: Abschnitt-Laubbäume = Birken, mit LS_AUS=birken alte Laubbäume (MakeLaub-Verdrahtung)", Verdrahtung);
        Try("Stufe 5b Spielweg: echter Abschnitt (BaumOrte LORD-16 → TerrainManager.MakeLaub) setzt Farne/Totäste, Gegenprobe LS_AUS=waldboden = 0", WaldbodenSpielweg);
        Try("Stufe 5 R3: Überblendung voll ↔ Impostor um BirkeNahM (Fade Self, Rand > 0)", Ueberblendung);
        Try("Stufe 5b: Fichten laden (Rinde ohne Alpha-Pfad + Laub, ≤ 33.000 Dreiecke, Höhe 20–27 m), Impostor-Zeile je Fichte hinter den Birken", Fichten);
        Try("Stufe 5b R3: Pipeline-Probe wie im Spiel: je Baumform MultiMesh mit Farbe + Schatten, ohne und mit Überblendung (Self), Impostor ebenso", ProbeWieSpiel);
        Try("Stufe 5b R4: Impostor mit 3 Höhenringen (Atlashöhe = Formen × 3 × 192), Schalter LS_AUS=impostorringe = nur waagerecht", ImpostorRinge);
        Try("Stufe 5b R3: Fichten-VRAM: Laub-Albedo ≤ 2048, übrige Fichtentexturen ≤ 1024 (Leistungsprüfer 17.12. +178 MB)", FichtenTexturen);
        Try("Stufe 5b R16: Waldabschnitt im Hauptfaden bauen (60 Bäume nah) unter 1,5 ms je Abschnitt, Fichte und Birke", HalterZeit);
        Try("Waldboden R5: Streu-Teppich im Gelände (Nadeln/Zweige/Zapfen, Moos, 10 Lagen) aktiv, Gelände trägt Walddichte in UV.x", Waldstreu);
        Try("Waldboden R3: Scan-Totholz/Stümpfe/Moosfelsen (Fab) nah mit Schatten, Fichten- und Birkenauswahl; LS_AUS=bodenscans = ohne", BodenScans);
        Try("Stufe 5b R11: Strauchschicht Robinie + Weide (Fab) nur im Birkenwald, nah, ohne Schatten; LS_AUS=straeucher = ohne", Straeucher);
        Try("Stufe 5b R10: Jungfichten + Setzlinge (Fab) im Nadelwald-Unterholz, nur nah, ohne Schatten; LS_AUS=jungfichten = ohne", Jungfichten);
        Try("Stufe 5b R9: Fichten wechseln bei NadelNahM 110 m zum Impostor (Liste P 18.12.), LS_AUS=nadelnah = 140 m wie Birken", NadelNah);
        Try("Stufe 5b R7: Fichtenkrone von unten: Durchlicht 0,35, flache Karten ausblenden, Kartenrückseite dunkler, dürre Äste dunkel; Birke unverändert", KroneUnten);
        Try("Stufe 5b: Abschnitt-Nadelbäume = Scan-Fichten ohne Jungbirken, mit LS_AUS=nadel alte Fichten (MakeNadel-Verdrahtung)", NadelVerdrahtung);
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

    private static (bool, string) Fichten()
    {
        var fehler = new List<string>(); var info = new List<string>();
        foreach (var n in TreeModels.NadelNamen)
        {
            var m = TreeModels.Birke(n);
            if (m == null) { fehler.Add(n + " fehlt"); continue; }
            int tri = 0;
            for (int s = 0; s < m.GetSurfaceCount(); s++) tri += ((int[])m.SurfaceGetArrays(s)[(int)Mesh.ArrayType.Index]).Length / 3;
            float h = m.GetAabb().End.Y;
            // Rinde mit eigenem Shader ohne ALPHA (sonst teils durchsichtiger Stamm), Laub mit Alpha-Kante
            bool mats = m.GetSurfaceCount() == 2 && m.SurfaceGetMaterial(0) is ShaderMaterial r && r.Shader.ResourcePath.EndsWith("baum_rinde.gdshader")
                        && !System.Text.RegularExpressions.Regex.IsMatch(r.Shader.Code, @"\bALPHA\w*\s*=")
                        && m.SurfaceGetMaterial(1) is ShaderMaterial l && (bool)l.GetShaderParameter("is_laub");
            int z = TreeModels.ImpostorZeile(n);
            if (tri > 33000 || h < 20f || h > 27f || !mats || z < TreeModels.BirkenNamen.Length) fehler.Add($"{n}: {tri} Dreiecke, {h:0.0} m, Material {mats}, Zeile {z}");
            info.Add($"{n} {tri}/{h:0.0} m/Z{z}");
        }
        return (fehler.Count == 0, fehler.Count == 0 ? string.Join(", ", info) : string.Join("; ", fehler));
    }

    private static (bool, string) NadelVerdrahtung()
    {
        var tm = Tm();
        var fichten = TreeModels.NadelNamen.Select(TreeModels.Birke).ToHashSet();
        var jung = TreeModels.JungbirkenNamen.Select(TreeModels.Birke).ToHashSet();
        var a = tm.MakeNadel(Liste(30), 0, new Vector3(32, 0, 32));
        var mmA = a.GetChildren().OfType<MultiMeshInstance3D>().ToList();
        int mitFichte = mmA.Count(m => fichten.Contains(m.Multimesh.Mesh)), mitJung = mmA.Count(m => jung.Contains(m.Multimesh.Mesh));
        bool imp = mmA.Any(m => m.Name == "Impostor");
        LordSurvival.Env.EnvController.SetzeAusFuerTest("nadel", true);
        Node3D b;
        try { b = tm.MakeNadel(Liste(30), 0, new Vector3(32, 0, 32)); }
        finally { LordSurvival.Env.EnvController.SetzeAusFuerTest("nadel", false); }
        var mmB = b.GetChildren().OfType<MultiMeshInstance3D>().ToList();
        int altFichte = mmB.Count(m => fichten.Contains(m.Multimesh.Mesh));
        a.QueueFree(); b.QueueFree();
        return (mitFichte > 0 && mitJung == 0 && imp && altFichte == 0 && mmB.Count > 0,
            $"an: {mitFichte} Fichten-Instanzen, {mitJung} Jungbirken, Impostor {imp}; LS_AUS=nadel: {mmB.Count} alte, {altFichte} Fichten");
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

    private static (bool, string) ProbeWieSpiel()
    {
        var probe = TreeModels.PipelineProbe(Vector3.Zero);
        var fehler = new List<string>();
        var mms = probe.GetChildren().OfType<MultiMeshInstance3D>().ToList();
        foreach (var name in TreeModels.BirkenNamen.Concat(TreeModels.JungbirkenNamen).Concat(TerrainManager.NadelAktiv ? TreeModels.NadelNamen : Array.Empty<string>()))
        {
            var mesh = TreeModels.Birke(name);
            var je = mms.Where(m => m.Multimesh.Mesh == mesh).ToList();
            bool ohne = je.Any(m => m.VisibilityRangeFadeMode == GeometryInstance3D.VisibilityRangeFadeModeEnum.Disabled && m.CastShadow == GeometryInstance3D.ShadowCastingSetting.On && m.Multimesh.UseColors);
            int blend = je.Count(m => m.VisibilityRangeFadeMode == GeometryInstance3D.VisibilityRangeFadeModeEnum.Self && m.VisibilityRangeEndMargin > 0 && m.Multimesh.UseColors);
            if (!ohne || blend < 2) fehler.Add($"{name}: ohne Blende {ohne}, mit Blende {blend}");
        }
        var imp = mms.Where(m => m.Multimesh.Mesh == TreeModels.ImpostorMesh()).ToList();
        if (imp.Count(m => m.VisibilityRangeFadeMode == GeometryInstance3D.VisibilityRangeFadeModeEnum.Self && m.VisibilityRangeBeginMargin > 0) < 2) fehler.Add("Impostor ohne Blendprobe");
        bool fichteDrin = mms.Any(m => TreeModels.NadelNamen.Any(n => TreeModels.Birke(n) == m.Multimesh.Mesh));
        probe.Free();
        return (fehler.Count == 0, fehler.Count == 0 ? $"{mms.Count} Probe-MultiMeshes, Fichten {(fichteDrin ? "dabei" : "aus")}" : string.Join("; ", fehler));
    }

    private static (bool, string) ImpostorRinge()
    {
        var mat = (ShaderMaterial)TreeModels.ImpostorMesh().SurfaceGetMaterial(0);
        float ringe = mat.GetShaderParameter("ringe").AsSingle(), zeilen = mat.GetShaderParameter("zeilen").AsSingle();
        var tex = GD.Load<Texture2D>("res://assets/baeume/birke/impostor_albedo.webp");
        bool hoehe = tex.GetHeight() == (int)(zeilen * ringe) * 192;
        bool aus = mat.GetShaderParameter("nur_waagerecht").AsBool();
        bool code = mat.Shader.Code.Contains("nur_waagerecht") && mat.Shader.Code.Contains("ring_grad");
        bool ok = ringe == 3f && hoehe && code && aus == LordSurvival.Env.EnvController.Aus("impostorringe");
        return (ok, $"Ringe {ringe}, Formen {zeilen}, Atlas {tex.GetWidth()}×{tex.GetHeight()}, Rahmen {mat.GetShaderParameter("rahmen")}, nur waagerecht {aus}");
    }

    private static (bool, string) Jungfichten()
    {
        var fehler = new List<string>(); var info = new List<string>();
        foreach (var n in TreeModels.JungfichtenNamen)
        {
            var m = TreeModels.Birke(n);
            if (m == null || m.GetSurfaceCount() != 2) { fehler.Add(n + " fehlt/Flächen"); continue; }
            float h = m.GetAabb().End.Y; int tri = 0;
            for (int s = 0; s < 2; s++) tri += ((int[])m.SurfaceGetArrays(s)[(int)Mesh.ArrayType.Index]).Length / 3;
            bool laub = m.SurfaceGetMaterial(1) is ShaderMaterial l && (bool)l.GetShaderParameter("is_laub");
            if (h < 1f || h > 9f || tri > 12000 || !laub) fehler.Add($"{n}: {h:0.0} m, {tri} Dreiecke, Laub {laub}");
            info.Add($"{n} {h:0.0} m/{tri}");
        }
        var jf = TreeModels.JungfichtenNamen.Select(TreeModels.Birke).ToHashSet();
        int Zahl(Node3D h) => h.GetChildren().OfType<MultiMeshInstance3D>().Where(x => jf.Contains(x.Multimesh.Mesh))
            .Sum(x => x.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off && x.VisibilityRangeEnd > 0 ? x.Multimesh.InstanceCount : -1000);
        var a = TreeModels.NadelHalter(Liste(30), 0, new Vector3(32, 0, 32), 110f);
        var f = TreeModels.NadelHalter(Liste(30), 1, new Vector3(32, 0, 32), 110f);
        LordSurvival.Env.EnvController.SetzeAusFuerTest("jungfichten", true);
        Node3D b;
        try { b = TreeModels.NadelHalter(Liste(30), 0, new Vector3(32, 0, 32), 110f); }
        finally { LordSurvival.Env.EnvController.SetzeAusFuerTest("jungfichten", false); }
        int za = Zahl(a), zf = Zahl(f), zb = Zahl(b);
        a.Free(); f.Free(); b.Free();
        if (za <= 0 || zf != 0 || zb != 0) fehler.Add($"Unterholz nah {za}, fern {zf}, LS_AUS {zb}");
        info.Add($"30 Fichten → {za} Jungfichten nah, fern {zf}, LS_AUS {zb}");
        return (fehler.Count == 0, fehler.Count == 0 ? string.Join(", ", info) : string.Join("; ", fehler));
    }

    private static (bool, string) HalterZeit()
    {
        var l = Liste(60);
        TreeModels.NadelHalter(l, 0, new Vector3(32, 0, 32), 110f).Free(); TreeModels.BirkenHalter(l, 0, new Vector3(32, 0, 32), 140f).Free();   // warm
        double Mess(Func<Node3D> bau)
        {
            var best = double.MaxValue;
            for (int i = 0; i < 5; i++)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew(); var h = bau(); sw.Stop(); h.Free();
                best = Math.Min(best, sw.Elapsed.TotalMilliseconds);
            }
            return best;
        }
        double n0 = Mess(() => TreeModels.NadelHalter(l, 0, new Vector3(32, 0, 32), 110f)), n1 = Mess(() => TreeModels.NadelHalter(l, 1, new Vector3(32, 0, 32), 110f));
        double b0 = Mess(() => TreeModels.BirkenHalter(l, 0, new Vector3(32, 0, 32), 140f)), b1 = Mess(() => TreeModels.BirkenHalter(l, 1, new Vector3(32, 0, 32), 140f));
        bool ok = n0 < 1.5 && b0 < 1.5 && n1 < 1.5 && b1 < 1.5;
        return (ok, $"Fichte nah {n0:0.00} / fern {n1:0.00} ms, Birke nah {b0:0.00} / fern {b1:0.00} ms (bestes von 5, Cloud-CPU, headless: nur CPU-Seite)");
    }

    private static (bool, string) Waldstreu()
    {
        if (Art.Terrain == null) Art.Init();
        var tex = Art.Terrain.GetShaderParameter("streu_alb").As<TextureLayered>();
        bool an = (bool)Art.Terrain.GetShaderParameter("streu_aktiv");
        int lagen = tex?.GetLayers() ?? 0;
        // Walddichte wie im Spiel: WorldGen.Forest an einem Waldort > 0,5 und auf freier Wiese kleiner
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" }); float wmax = 0, wmin = 1;
        for (int i = 0; i < 400; i++) { float f = w.Forest(-1500 + i * 7.3f, 300 - i * 5.1f); wmax = MathF.Max(wmax, f); wmin = MathF.Min(wmin, f); }
        int grund = Art.Terrain.GetShaderParameter("boden_alb").As<TextureLayered>()?.GetLayers() ?? 0;   // + 3 Waldgrund-Lagen (Lord 18.12. 11:19)
        bool ok = Art.StreuAktiv == an && an && lagen == 10 && grund == 11 && Art.GroundTone.Length == 11 && wmax > 0.55f && wmin < 0.15f;
        return (ok, $"aktiv {an}, Lagen {lagen}, Bodenlagen {grund}, Walddichte {wmin:0.00}–{wmax:0.00}");
    }

    private static (bool, string) BodenScans()
    {
        var fehler = new List<string>(); var info = new List<string>();
        foreach (var n in TreeModels.BodenScanNamen)
        {
            var m = TreeModels.BodenScan(n);
            if (m == null) { fehler.Add(n + " fehlt"); continue; }
            int tri = ((int[])m.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Index]).Length / 3;
            bool bodenSh = m.SurfaceGetMaterial(0) is ShaderMaterial sm && sm.Shader?.ResourcePath == "res://shaders/boden_scan.gdshader";
            if (tri > 9500 || !bodenSh) fehler.Add($"{n}: {tri} Dreiecke/Material");
        }
        int Zahl(Node3D h) => h.GetChildren().OfType<MultiMeshInstance3D>().Where(x => x.Name.ToString().StartsWith("BodenScan"))
            .Sum(x => x.CastShadow == GeometryInstance3D.ShadowCastingSetting.On && x.VisibilityRangeEnd > 0 ? x.Multimesh.InstanceCount : -1000);
        var n0 = TreeModels.NadelHalter(Liste(60), 0, new Vector3(32, 0, 32), 110f);
        var b0 = TreeModels.BirkenHalter(Liste(60), 0, new Vector3(32, 0, 32), 140f);
        var f1 = TreeModels.NadelHalter(Liste(60), 1, new Vector3(32, 0, 32), 110f);
        LordSurvival.Env.EnvController.SetzeAusFuerTest("bodenscans", true);
        Node3D a;
        try { a = TreeModels.BirkenHalter(Liste(60), 0, new Vector3(32, 0, 32), 140f); }
        finally { LordSurvival.Env.EnvController.SetzeAusFuerTest("bodenscans", false); }
        // Bodenanschluss (Lord 18.12. „wie aus einem Guss“): Fichtenwald nimmt Bodenlage 8 (Nadelboden), Birkenwald Lage 10 (Moosboden)
        int Lage(Node3D h) => h.GetChildren().OfType<MultiMeshInstance3D>().Where(x => x.Name.ToString().StartsWith("BodenScan"))
            .Select(x => x.MaterialOverride is ShaderMaterial s ? (int)s.GetShaderParameter("boden_lage") : -1).DefaultIfEmpty(-1).Min();
        int ln = Lage(n0), lb = Lage(b0);
        if (ln != 8 || lb != 10) fehler.Add($"Bodenlage Fichte {ln}, Birke {lb}");
        int zn = Zahl(n0), zb = Zahl(b0), zf = Zahl(f1), za = Zahl(a);
        n0.Free(); b0.Free(); f1.Free(); a.Free();
        if (zn <= 0 || zb <= 0 || zf != 0 || za != 0) fehler.Add($"Fichte {zn}, Birke {zb}, fern {zf}, LS_AUS {za}");
        info.Add($"{TreeModels.BodenScanNamen.Count()} Scans mit Bodenanschluss (Lage Fichte {ln}/Birke {lb}), je 60 Bäume: Fichtenwald {zn}, Birkenwald {zb}, fern {zf}, LS_AUS {za}");
        return (fehler.Count == 0, fehler.Count == 0 ? string.Join(", ", info) : string.Join("; ", fehler));
    }

    private static (bool, string) Straeucher()
    {
        var fehler = new List<string>(); var info = new List<string>();
        foreach (var n in TreeModels.StrauchNamen.Concat(TreeModels.WeidenNamen))
        {
            var m = TreeModels.Birke(n);
            if (m == null || m.GetSurfaceCount() != 1) { fehler.Add(n + " fehlt/Flächen"); continue; }
            float h = m.GetAabb().End.Y; int tri = ((int[])m.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Index]).Length / 3;
            bool laub = m.SurfaceGetMaterial(0) is ShaderMaterial l && (bool)l.GetShaderParameter("is_laub");
            if (h < 0.3f || h > 2f || tri > 20000 || !laub) fehler.Add($"{n}: {h:0.0} m, {tri} Dreiecke, Laub {laub}");
            info.Add($"{n} {h:0.0} m/{tri}");
        }
        var st = TreeModels.StrauchNamen.Concat(TreeModels.WeidenNamen).Select(TreeModels.Birke).ToHashSet();
        int Zahl(Node3D h) => h.GetChildren().OfType<MultiMeshInstance3D>().Where(x => st.Contains(x.Multimesh.Mesh))
            .Sum(x => x.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off && x.VisibilityRangeEnd > 0 ? x.Multimesh.InstanceCount : -1000);
        var a = TreeModels.BirkenHalter(Liste(30), 0, new Vector3(32, 0, 32), 140f);
        var f = TreeModels.BirkenHalter(Liste(30), 1, new Vector3(32, 0, 32), 140f);
        var nd = TreeModels.NadelHalter(Liste(30), 0, new Vector3(32, 0, 32), 110f);
        LordSurvival.Env.EnvController.SetzeAusFuerTest("straeucher", true);
        Node3D b;
        try { b = TreeModels.BirkenHalter(Liste(30), 0, new Vector3(32, 0, 32), 140f); }
        finally { LordSurvival.Env.EnvController.SetzeAusFuerTest("straeucher", false); }
        int za = Zahl(a), zf = Zahl(f), zn = Zahl(nd), zb = Zahl(b);
        a.Free(); f.Free(); nd.Free(); b.Free();
        if (za <= 0 || zf != 0 || zn != 0 || zb != 0) fehler.Add($"Sträucher nah {za}, fern {zf}, Fichtenwald {zn}, LS_AUS {zb}");
        info.Add($"30 Birken → {za} Sträucher nah, fern {zf}, Fichtenwald {zn}, LS_AUS {zb}");
        return (fehler.Count == 0, fehler.Count == 0 ? string.Join(", ", info) : string.Join("; ", fehler));
    }

    private static (bool, string) NadelNah()
    {
        float an = TerrainManager.NadelNahM;
        bool vorher = LordSurvival.Env.EnvController.Aus("nadelnah");
        LordSurvival.Env.EnvController.SetzeAusFuerTest("nadelnah", true);
        float aus = TerrainManager.NadelNahM;
        LordSurvival.Env.EnvController.SetzeAusFuerTest("nadelnah", vorher);
        bool ok = Mathf.IsEqualApprox(an, 110f) && Mathf.IsEqualApprox(aus, TerrainManager.BirkeNahM);
        return (ok, $"an {an} m, LS_AUS=nadelnah {aus} m, Birken {TerrainManager.BirkeNahM} m");
    }

    private static (bool, string) KroneUnten()
    {
        var fehler = new List<string>(); var info = new List<string>();
        foreach (var n in TreeModels.NadelNamen)
        {
            var m = TreeModels.Birke(n);
            if (m == null || m.GetSurfaceCount() < 2) { fehler.Add(n + " fehlt"); continue; }
            var l = (ShaderMaterial)m.SurfaceGetMaterial(1); var r = (ShaderMaterial)m.SurfaceGetMaterial(0);
            float dl = (float)l.GetShaderParameter("durchlicht"), ka = (float)l.GetShaderParameter("kante_aus"), fa = (float)r.GetShaderParameter("farbe_anteil");
            var lc = (Color[])m.SurfaceGetArrays(1)[(int)Mesh.ArrayType.Color];
            var rc = (Color[])m.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Color];
            float lmin = 1f; foreach (var c in lc) lmin = Mathf.Min(lmin, c.R);
            int tot = 0; foreach (var c in rc) if (Mathf.Abs(c.R - 0.38f) < 0.01f) tot++;
            if (Mathf.Abs(dl - TreeModels.DurchlichtFichte) > 1e-4f || ka < 0.1f || fa < 0.8f || lmin > 0.6f || tot == 0)
                fehler.Add($"{n}: Durchlicht {dl}, Kante {ka}, Farbanteil {fa}, Laub-Eckfarbe min {lmin:0.00}, dürre Ecken {tot}");
            info.Add($"{n} min {lmin:0.00}/dürr {tot}");
        }
        var b = TreeModels.Birke(TreeModels.BirkenNamen[0]);
        if (b != null && b.SurfaceGetMaterial(1) is ShaderMaterial bl)
        {
            var v = bl.GetShaderParameter("durchlicht");
            if (v.VariantType != Variant.Type.Nil && Mathf.Abs((float)v - 1f) > 1e-4f) fehler.Add("Birke Durchlicht " + v);
        }
        return (fehler.Count == 0, fehler.Count == 0 ? string.Join(", ", info) : string.Join("; ", fehler));
    }

    private static (bool, string) FichtenTexturen()
    {
        var fehler = new List<string>(); var info = new List<string>();
        foreach (var f in new[] { "laub_albedo", "laub_normal", "laub_smra", "rinde_albedo", "rinde_normal", "rinde_smra" })
        {
            var t = GD.Load<Texture2D>("res://assets/baeume/nadel/fichte_" + f + ".webp");
            if (t == null) { fehler.Add(f + " fehlt"); continue; }
            int max = f.EndsWith("albedo") ? 2048 : 1024;
            info.Add($"{f} {t.GetWidth()}");
            if (t.GetWidth() > max || t.GetHeight() > max) fehler.Add($"{f} {t.GetWidth()}×{t.GetHeight()} > {max}");
        }
        return (fehler.Count == 0, fehler.Count == 0 ? string.Join(", ", info) : string.Join("; ", fehler));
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
            var voll = mmN.Where(m => m.VisibilityRangeEnd > 0 && !m.Name.ToString().StartsWith("Unterholz") && !m.Name.ToString().StartsWith("Strauch") && !m.Name.ToString().StartsWith("BodenScan") && !m.Name.ToString().StartsWith("Bodendecker") && !m.Name.ToString().StartsWith("Kleinzeug") && !m.Name.ToString().StartsWith("Zapfen") && !Boden(m)).ToList();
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
                && imp[0].CastShadow == TreeModels.ImpostorSchatten && mmF.Count == 1 && mmF[0].VisibilityRangeBegin == 0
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
