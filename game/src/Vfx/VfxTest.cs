using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;

namespace LordSurvival.Vfx;

/// <summary>
/// Prüfungen der VFX-Stufe V1 ohne Grafik (Plan VFX, Leistungsbudget). Einbindung im TestRunner:
/// foreach (var (n, ok, d) in Vfx.VfxTest.Run()) Check(n, ok, d);
/// </summary>
public static class VfxTest
{
    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        void Try(string name, Func<(bool, string)> f)
        {
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + e.Message.Replace("|", "/"))); }
        }
        Try("VFX Gore-Kanal packen", PackTest);
        Try("VFX Trefferzonen und Abtrennen", ZoneTest);
        Try("VFX Ringpuffer-Obergrenzen", RingTest);
        Try("VFX Pools unter Dauerfeuer", PoolTest);
        Try("VFX Einstellungen vfx.json", SettingsTest);
        Try("VFX Gore V3 Abtrennen und Platzhalter", SeverV3Test);
        Try("VFX Blut trocknet (matte Glanzkarten)", DryTest);
        Try("VFX Wandbruch je Material und Energie", WandBruchTest);
        return res;
    }

    private static (bool, string) PackTest()
    {
        int bad = 0;
        for (int m = 0; m <= VfxGore.MaxMask; m += 7)
            for (int b = 0; b <= 99; b += 3)
            {
                float v = VfxGore.Pack(m, b / 100f);
                var (m2, b2) = VfxGore.Unpack(v);
                if (m2 != m || MathF.Abs(b2 - b / 100f) > 0.006f) bad++;
            }
        var top = VfxGore.Unpack(VfxGore.Pack(VfxGore.MaxMask, 0.99f));
        bool ok = bad == 0 && top.mask == VfxGore.MaxMask && MathF.Abs(top.blood - 0.99f) < 0.006f && VfxGore.Pack(99999, 5f) <= VfxGore.MaxMask + 0.99f + 1e-3f;
        return (ok, $"{VfxGore.RegionCount} Bereiche, Maske bis {VfxGore.MaxMask}, Blut in Hundertsteln; Abweichungen {bad}");
    }

    private static (bool, string) ZoneTest()
    {
        bool zones = VfxGore.ZoneFromHit(1.7f, 0) == HitZone.Head && VfxGore.ZoneFromHit(1.55f, 0) == HitZone.Jaw && VfxGore.ZoneFromHit(1.3f, 0) == HitZone.Chest
            && VfxGore.ZoneFromHit(1.0f, 0) == HitZone.Belly && VfxGore.ZoneFromHit(1.3f, 0.3f) == HitZone.ArmR && VfxGore.ZoneFromHit(1.3f, -0.3f) == HitZone.ArmL
            && VfxGore.ZoneFromHit(0.5f, 0.1f) == HitZone.LegR && VfxGore.ZoneFromHit(0.5f, -0.1f) == HitZone.LegL;
        bool goreOff = VfxGore.SeverRegion(HitZone.ArmL, WoundType.Blade, 200, 0, 0, 0, 1) == -1;
        bool blade = VfxGore.SeverRegion(HitZone.ArmL, WoundType.Blade, 60, 0.1f, 0.2f, 0.1f, 2) == VfxGore.UpperArmL;
        bool child = VfxGore.WithChildren(VfxGore.ThighR) == ((1 << VfxGore.ThighR) | (1 << VfxGore.ShinR)) && VfxGore.MustCrawl(1 << VfxGore.ShinL) && !VfxGore.MustCrawl(1 << VfxGore.Belly);
        // stumpfe Schläge reißen den Bauch seltener auf als Schrot
        int blunt = 0, shot = 0; var r = new Core.Rng(5);
        for (int k = 0; k < 2000; k++)
        {
            float roll = (float)r.Next();
            if (VfxGore.SeverRegion(HitZone.Belly, WoundType.Blunt, 40, 0.3f, 0, roll, 2) >= 0) blunt++;
            if (VfxGore.SeverRegion(HitZone.Belly, WoundType.Buckshot, 40, 0.3f, 0, roll, 2) >= 0) shot++;
        }
        bool ok = zones && goreOff && blade && child && shot > blunt * 2;
        return (ok, $"Zonen {(zones ? "ok" : "falsch")}, Gore reduziert trennt nichts ab {goreOff}, Klinge trennt Arm {blade}, Bauch aufgerissen: stumpf {blunt}/2000, Schrot {shot}/2000");
    }

    private static (bool, string) RingTest()
    {
        var ring = new SlotRing(96);
        double now = 0; int maxActive = 0;
        for (int k = 0; k < 10000; k++)
        {
            ring.Take(now, 1.8);
            if (k % 10 == 0) maxActive = Math.Max(maxActive, ring.ActiveCount(now));
            now += 0.004;   // 250 Effekte je Sekunde
        }
        now += 2;
        bool ok = maxActive <= 96 && ring.ActiveCount(now) == 0 && ring.Taken == 10000 && ring.Evicted > 0;
        return (ok, $"10.000 Effekte bei 250/s: höchstens {maxActive} gleichzeitig (Grenze 96), verdrängt {ring.Evicted}, nach Ablauf {ring.ActiveCount(now)} aktiv");
    }

    private static (bool, string) PoolTest()
    {
        var cfg = new VfxSettings();
        var vfx = new VfxSystem(null, cfg);
        vfx.Build();
        int nodes = CountNodes(vfx);
        var r = new Core.Rng(9);
        long before = GC.GetAllocatedBytesForCurrentThread();
        var sw = Stopwatch.StartNew();
        for (int k = 0; k < 5000; k++)
        {
            var p = new Vector3(r.Range(-20, 20), r.Range(0, 3), r.Range(-20, 20));
            var s = (Surface)(k % 12);
            vfx.Impact(p, Vector3.Up, Vector3.Forward, s, r.Range(0, 1));
            if (k % 3 == 0) vfx.PlaceSplat(p, Vector3.Up, Vector3.Right, 0.6f);
            if (k % 20 == 0) vfx.PlacePool(p, Vector3.Up, 1.4f);
            vfx.Advance(0.004);
        }
        double usPer = sw.Elapsed.TotalMilliseconds * 1000.0 / 5000;
        long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
        int nodesAfter = CountNodes(vfx);
        bool ok = nodesAfter == nodes && vfx.ActiveBursts <= cfg.MaxBursts && vfx.ActiveDecals <= cfg.MaxDecals && vfx.ActivePools <= cfg.MaxPools;
        string d = $"5.000 Treffer: Knoten {nodes} → {nodesAfter} (gleich), aktiv {vfx.ActiveBursts}/{cfg.MaxBursts} Ausstöße, {vfx.ActiveDecals}/{cfg.MaxDecals} Decals, {vfx.ActivePools}/{cfg.MaxPools} Lachen, {usPer:0.0} µs je Treffer ohne Grafik, {alloc / 5000} B je Treffer";
        vfx.Free();
        return (ok, d);
    }

    private static int CountNodes(Node n) { int c = 1; foreach (var ch in n.GetChildren()) c += CountNodes(ch); return c; }

    private static (bool, string) SettingsTest()
    {
        var s = VfxSettings.FromJson("{ \"MaxBursts\": 100000, \"Gore\": 7, \"Quality\": -3, // Kommentar\n }", out var err);
        var back = VfxSettings.FromJson(new VfxSettings().ToJson(), out var err2);
        var bad = VfxSettings.FromJson("kein json", out var err3);
        bool ok = err == null && s.MaxBursts == 256 && s.Gore == 2 && s.Quality == 0 && err2 == null && back.MaxDecals == 256 && err3 != null && bad.MaxBursts == 96;
        return (ok, $"Werte werden begrenzt (MaxBursts {s.MaxBursts}, Gore {s.Gore}), Kommentare erlaubt, kaputte Datei → Startwerte");
    }

    /// <summary>Master v18 10f (Z.41): Klinge mit voller Wucht trennt ab, Gore 1 nie; Oberarm nimmt Unterarm mit; Platzhalter aus.</summary>
    private static (bool, string) SeverV3Test()
    {
        int blade = VfxGore.SeverRegion(HitZone.ArmL, WoundType.Blade, 200f, 0f, 0f, 0.01f, 2);
        int reduced = VfxGore.SeverRegion(HitZone.ArmL, WoundType.Blade, 200f, 0f, 0f, 0.01f, 1);
        int weak = VfxGore.SeverRegion(HitZone.Head, WoundType.Blunt, 5f, 1f, 0f, 0.5f, 2);
        int lower = VfxGore.SeverRegion(HitZone.LegR, WoundType.Explosion, 200f, 0f, 1f, 0.01f, 2);
        int arm = VfxGore.WithChildren(VfxGore.UpperArmL);
        var cfg = new VfxSettings(); cfg.Clamp();
        bool ok = blade == VfxGore.UpperArmL && reduced == -1 && weak == -1 && lower == VfxGore.ShinR
                  && arm == ((1 << VfxGore.UpperArmL) | (1 << VfxGore.LowerArmL)) && !cfg.PlaceholderParts && cfg.MaxGoreParts == 48
                  && VfxGore.MustCrawl(1 << VfxGore.ShinR) && !VfxGore.MustCrawl(1 << VfxGore.Head);
        return (ok, $"Klinge→{blade}, Gore1→{reduced}, schwach→{weak}, Explosion unten→{lower}, Platzhalter {(cfg.PlaceholderParts ? "an" : "aus")}, Teile {cfg.MaxGoreParts}");
    }

    /// <summary>Jede nasse Glanzkarte hat eine matte Fassung gleicher Form (Antrocknen).</summary>
    private static (bool, string) DryTest()
    {
        VfxTextures.Init();
        int n = VfxTextures.DryOrm.Count;
        bool all = VfxTextures.DryOrm.ContainsKey(VfxTextures.BloodPoolOrm) && VfxTextures.DryOrm.ContainsKey(VfxTextures.BloodSplatOrm[0])
                   && VfxTextures.DryOrm.ContainsKey(VfxTextures.BloodRunOrm[0]) && VfxTextures.DryOrm.ContainsKey(VfxTextures.BloodDripOrm[0]);
        return (all && n >= 17, $"{n} matte Karten");
    }

    private static (bool, string) WandBruchTest()
    {
        var klein = VfxWandBruchSpec.Vorn(Surface.Brick, false, 1f, World.EinschlagArt.Schlag);
        var gross = VfxWandBruchSpec.Vorn(Surface.Brick, false, 70f, World.EinschlagArt.Explosion);
        bool skala = gross.Size > klein.Size * 1.5f && gross.Speed > klein.Speed && VfxWandBruchSpec.Skala(1f) < VfxWandBruchSpec.Skala(40f);
        bool farben = klein.PuffColor.R > klein.PuffColor.B + 0.1f   // Ziegelstaub rötlich
            && Math.Abs(VfxWandBruchSpec.Vorn(Surface.Concrete, false, 3f, World.EinschlagArt.Schlag).PuffColor.R - VfxWandBruchSpec.Vorn(Surface.Concrete, false, 3f, World.EinschlagArt.Schlag).PuffColor.B) < 0.08f;
        bool stahl = VfxWandBruchSpec.Vorn(Surface.Concrete, true, 3f, World.EinschlagArt.Schlag).Sparks > 0f && VfxWandBruchSpec.Vorn(Surface.Metal, false, 3f, World.EinschlagArt.Schlag).Sparks >= 0.9f;
        var vfx = new VfxSystem(null, new VfxSettings()); vfx.Build();
        int nodes = CountNodes(vfx);
        var r = new Core.Rng(3);
        for (int k = 0; k < 200; k++) vfx.WandBruch(new Vector3(0, 1, 0), Vector3.Back, Vector3.Forward, (Surface)(k % 9), k % 7 == 0, k % 11 == 0 ? 70f : 1f, (World.EinschlagArt)(k % 3), k % 5 == 0, 0.1f);   // Aufwärmen (JIT, Klasseninitialisierung)
        vfx.Advance(4.0);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int k = 0; k < 2000; k++)
        {
            vfx.WandBruch(new Vector3(r.Range(-5, 5), 1, r.Range(-5, 5)), Vector3.Back, Vector3.Forward, (Surface)(k % 9), k % 7 == 0, k % 11 == 0 ? 70f : 1f, (World.EinschlagArt)(k % 3), k % 5 == 0, 0.1f);
            vfx.Advance(0.004);
        }
        long alloc = GC.GetAllocatedBytesForCurrentThread() - before;
        bool pool = CountNodes(vfx) == nodes && vfx.ActiveBursts <= new VfxSettings().MaxBursts && vfx.WandBruchCulled > 0 && alloc / 2000 == 0;
        int culled = vfx.WandBruchCulled;
        vfx.Free();
        return (skala && farben && stahl && pool, $"Größe klein→groß {klein.Size:0.00}→{gross.Size:0.00}, Ziegel rötlich, Beton grau, Stahlbeton/Blech Funken, 2.000 Brüche ohne neue Knoten, gedrosselt {culled}, {alloc / 2000} B je Bruch");
    }
}
