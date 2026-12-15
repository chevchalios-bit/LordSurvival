using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.Gewerbe;

namespace LordSurvival.World;

/// <summary>Tankstelle v9 (Lord 12.12.): Werkstattbox mit CC0-Modellen von 3DAssets.dev („Car Repair Garage and MOT Workshop“),
/// Rolltor gerade vor der Hebebühne (t29u), echte Innentüren mit Zarge (t30u), Aufräumen roter Reste.</summary>
internal static partial class Tankstelle
{
    /// <summary>Nur Vorschau: LS_POI_TANKFORM=0|1|2 erzwingt die Bauform (Werkstattbox-Bild).</summary>
    private static int? FormOverride => int.TryParse(System.Environment.GetEnvironmentVariable("LS_POI_TANKFORM"), out int f) && f is >= 0 and <= 2 ? f : null;

    /// <summary>Werkstatt-Deckenleuchte (3DAssets.dev „Twin tube ceiling light bar“) bündig an der Decke, Licht als kleines verdecktes Lampe-Prop.</summary>
    private static void WsLeuchte(Bau g, Vector3 at, Vector2 dir)
    {
        g.P.Deko.Add((at, dir, "fab:ws_licht:1:top"));
        g.P.Props.Add((at - new Vector3(0, 0.04f, 0), new Vector3(0.04f, 0.03f, 0.04f), "Lampe", Mat.Glass));
    }

    /// <summary>Werkstattbox (Bauform 2): Rolltor-Modell vor der Toröffnung, Zwei-Säulen-Hebebühne mittig auf der Torachse (Fahrtrichtung =
    /// Tiefe, Säulen links/rechts der Einfahrt), Reifenmontier- und Wuchtmaschine an der Außenwand vorn, Altöl-Auffangwagen, hinten Werkbank
    /// mit Schraubstock, Werkzeugschrank, Kompressor, Altölfass, Teileregal an der Außenwand, Werkzeugwagen, zwei Deckenleuchten.</summary>
    private static void WerkstattBox(Bau g, Info info)
    {
        var b = g.B; var p = g.P; int F = b.DoorSide; bool keep = !g.Ruine;
        int lo = Lo(g, F), hi = Hi(g, F), D = Depth(g, F), cut = info.Cut; bool low = info.BoxLow;
        int sW = low ? cut - lo - 1 : hi - cut - 1;
        if (sW < 3 || D < 7) return;
        (int x, int z) Sd(int s, int kk) => Inward(g, F, low ? cut - 1 - s : cut + 1 + s, kk);
        (int x, int z) Df((int x, int z) a, (int x, int z) c) => (a.x - c.x, a.z - c.z);
        var Dk = Df(Sd(0, 2), Sd(0, 1)); var Ds = Df(Sd(1, 1), Sd(0, 1));   // Ds: vom Schnitt zur Außenwand
        Vector2 V2((int x, int z) d) => new Vector2(d.x, d.z);
        Vector3 Ct((int x, int z) c, float y) => new(c.x + 0.5f, y, c.z + 0.5f);
        Vector3 D3((int x, int z) d) => new(d.x, 0, d.z);
        void Use(int s, int kk) => g.Used.Add(Sd(s, kk));
        // Torachse: Mitte der Torzellen (Op.Tor) in Zellen des Seitenraums
        var gate = g.Spec.Where(kv => kv.Key.side == F && kv.Value == Op.Tor).Select(kv => kv.Key.u).OrderBy(u => u).ToList();
        if (gate.Count == 0) return;
        int gu = gate[gate.Count / 2];
        int sg = low ? cut - 1 - gu : gu - cut - 1;   // Seitenraum-Index der Torachse
        var o = OutV(F);
        // Rolltor (3,2-m-Öffnung des Modells auf 3 m Öffnung skaliert) außen vor der Wand, geöffnet
        var gc = WallCell(g, F, gu);
        var gp = new Vector3(gc.x + 0.5f, g.Yg, gc.z + 0.5f) + new Vector3(o.X, 0, o.Y) * 0.615f;   // v14: Kolben-R18-Rolltor (Tiefe ±0,10 m) außen vor der 1-m-Wand, Führungen neben der 3-m-Öffnung, Rollkasten über dem Sturz   // v13: bündig an der Außenfläche der 1-m-Vollblockwand
        if (keep) p.Deko.Add((gp, o, "fab:kolben_r18_rolltor:1:orig"));
        // Hebebühne (v11, Lord 12.12.): echte Zwei-Säulen-Hebebühne „Two-Post Car Lift“ (tevy, CC0) – Säulen links/rechts der Torachse,
        // Einfahrt geradeaus durch das Rolltor (Modell +Z = Fahrtrichtung zum Tor), Fuß auf dem Boden, 3,61 m hoch (lichte Höhe 4 m).
        // Die Modellhülle ist wegen des Steuerkastens an der linken Säule 0,1 m aus der Säulenmitte versetzt: Säulenmitte genau auf die Torachse.
        int kL = Math.Min(4, D - 4);
        var lc = Sd(sg, kL);
        float th = MathF.Atan2(o.X, o.Y);
        if (keep) p.Deko.Add((Ct(lc, g.Yg) + new Vector3(MathF.Cos(th), 0, -MathF.Sin(th)) * 0.1f, o, "fab:ws_hebebuehne"));
        for (int s = 0; s < sW; s++) for (int kk = kL - 1; kk <= kL + 1; kk++) Use(s, kk);
        for (int kk = 1; kk < kL - 1; kk++) for (int s = Math.Max(0, sg - 1); s <= Math.Min(sW - 1, sg + 1); s++) Use(s, kk);   // Einfahrt frei
        if (!keep) return;
        int so = sW - 1, kb = D - 1;
        var inward = -V2(Ds); var front = -V2(Dk);
        // vorn an der Außenwand: Reifenmontiermaschine, Wuchtmaschine (nicht in der Einfahrt)
        if (so > sg + 1)
        {
            p.Deko.Add((Ct(Sd(so, 1), g.Yg) + D3(Ds) * 0.1f, inward, "fab:ws_reifen")); Use(so, 1);
            if (kL - 1 > 2) { p.Deko.Add((Ct(Sd(so, 2), g.Yg) + D3(Ds) * 0.1f, inward, "fab:ws_wuchten")); Use(so, 2); }
        }
        if (sg - 1 > 0 || sg > 1) { p.Deko.Add((Ct(Sd(0, 1), g.Yg), V2(Dk), "fab:ws_oelwagen")); Use(0, 1); }
        // hinten an der Rückwand: Altölfass, Werkbank mit Schraubstock, Werkzeugschrank, Kompressor
        if (kb > kL + 1)
        {
            p.Deko.Add((Ct(Sd(0, kb), g.Yg) + D3(Dk) * 0.1f, front, "fab:ws_oelfass")); Use(0, kb);
            var w0 = Sd(1, kb); var w1 = Sd(Math.Min(2, so), kb);
            p.Deko.Add(((Ct(w0, g.Yg) + Ct(w1, g.Yg)) / 2 + D3(Dk) * 0.12f, front, "fab:ws_werkbank")); Use(1, kb); Use(Math.Min(2, so), kb);
            if (so >= 4) { p.Deko.Add((Ct(Sd(3, kb), g.Yg) + D3(Dk) * 0.15f, front, "fab:ws_wagen")); Use(3, kb); }
            p.Deko.Add((Ct(Sd(so, kb), g.Yg) + D3(Dk) * 0.05f, front, "fab:ws_kompressor")); Use(so, kb);
            // Teileregal an der Außenwand zwischen Bühne und Rückwand
            for (int kk = kL + 2; kk < kb; kk++) { p.Deko.Add((Ct(Sd(so, kk), g.Yg) + D3(Ds) * 0.23f, inward, "fab:ws_regal:1")); Use(so, kk); }
            // Werkzeugwagen frei neben der Bühne
            int kt = Math.Min(kb - 1, kL + 2);
            if (Free(g, Sd(Math.Min(2, so), kt).x, Sd(Math.Min(2, so), kt).z)) { p.Deko.Add((Ct(Sd(Math.Min(2, so), kt), g.Yg), V2(Ds), "fab:ws_trolley")); Use(Math.Min(2, so), kt); }
        }
        // Kiste (Beute „autowerkstatt“) an der Schnittwand hinten, nicht vor der Innentür
        for (int kk = kb - 1; kk > kL + 1; kk--) { var c = Sd(0, kk); if (Free(g, c.x, c.z)) { Crate(g, c.x, c.z, "autowerkstatt"); break; } }
        // zwei Werkstatt-Deckenleuchten über der Bühne (bündig), längs der Fahrtrichtung
        WsLeuchte(g, Ct(Sd(sg, Math.Max(1, kL - 2)), g.Top), V2(Dk));
        WsLeuchte(g, Ct(Sd(sg, Math.Min(kb, kL + 2)), g.Top), V2(Dk));
    }

    /// <summary>v14: Kolben-Tür (geprüfte R18/R19-Assets aus _dot_werkstatt_20261212): Zarge und Türanschlag, Ursprung unten mittig auf der Wandachse.</summary>
    private static void KolbenTuer(Bau g, Vector2 c, Vector2 n)
    {
        var at = new Vector3(c.X, g.Yg, c.Y);
        g.P.Deko.Add((at, n, "fab:kolben_fab_tuerrahmen_r18:1:orig"));
        g.P.Deko.Add((at, n, "fab:kolben_r19_tueranschlag:1:orig"));
    }

    /// <summary>Türzarge (Rahmen) aus drei Leisten in einer 1 × 2-Öffnung; out = Wandnormale.</summary>
    private static void Zarge(Bau g, Vector2 c, Vector2 out_, Mat m)
    {
        bool ax = MathF.Abs(out_.Y) > 0.5f;   // Wand längs x
        var along = ax ? new Vector3(1, 0, 0) : new Vector3(0, 0, 1);
        var post = ax ? new Vector3(0.06f, 2.0f, 0.3f) : new Vector3(0.3f, 2.0f, 0.06f);
        var mid = new Vector3(c.X, g.Yg + 1.0f, c.Y);
        g.P.Props.Add((mid + along * 0.47f, post, "Tuerzarge", m));
        g.P.Props.Add((mid - along * 0.47f, post, "Tuerzarge", m));
        g.P.Props.Add((new Vector3(c.X, g.Yg + 1.975f, c.Y), ax ? new Vector3(1.0f, 0.05f, 0.3f) : new Vector3(0.3f, 0.05f, 1.0f), "Tuerzarge", m));
    }

    /// <summary>v9 (t30u): Innentüren (Schnittwand Verkauf/Seitenraum, Trennwand WC/Lager) bekommen Türblatt und Zarge, Außentüren eine Zarge.</summary>
    private static void V9Tueren(Bau g, Info info)
    {
        var b = g.B; var p = g.P;
        p.GlassDoor = true;   // v10: Haupteingang als gerahmte Glastür (PoiBlocks.GlasTuer)
        // v14 (Lord t50u): Haupteingang bleibt Glastür mit Stahlzarge; alle weiteren Türen mit Kolben-R18-Zarge, -Türblatt und R19-Anschlag
        bool erste = true;
        foreach (var op in b.Openings.Where(op => op.Door)) { if (erste) { Zarge(g, op.Pos, op.Out, Mat.Steel); erste = false; } else KolbenTuer(g, op.Pos, op.Out); }
        for (int k = 0; k < b.Cuts.Length && k < b.InnerDoor.Length; k++)
        {
            int cut = (int)MathF.Floor(b.Cuts[k]), door = (int)MathF.Floor(b.InnerDoor[k]);
            var c = b.CutX ? new Vector2(cut + 0.5f, door + 0.5f) : new Vector2(door + 0.5f, cut + 0.5f);
            var n = b.CutX ? new Vector2(1, 0) : new Vector2(0, 1);
            if (p.Cells.ContainsKey(((int)MathF.Floor(c.X), g.Yg, (int)MathF.Floor(c.Y)))) continue;
            KolbenTuer(g, c, n);
            if (!g.Ruine && (g.Intakt || g.R.Chance(0.5))) p.Leaves.Add((c, n, g.Yg, false));
        }
        foreach (var (c, n) in _splitDoors) { Zarge(g, c, n, Mat.Wood); if (!g.Ruine) p.Leaves.Add((c, n, g.Yg, true)); }
        _splitDoors.Clear();
    }
    [ThreadStatic] private static List<(Vector2 c, Vector2 n)> _sd;
    private static List<(Vector2 c, Vector2 n)> _splitDoors => _sd ??= new();

    /// <summary>v11: das umgestürzte Regal liegt nie in Türnähe (kein "Klotz" im Durchgang): mind. 2,6 m zu jedem Türblatt.</summary>
    internal static bool RegalOk(PoiBlocks.Plan p, int x, int z)
    {
        foreach (var l in p.Leaves) if ((l.pos - new Vector2(x + 1f, z + 0.5f)).Length() < 2.6f) return false;
        return true;
    }

    // v13 (Lord 12.12. t45u): Flicken WandSchluss/Blockflaeche/Innenhaut/BodenAbschluss entfernt – die Tankstelle steht jetzt aus vollen 1×1×1-Blöcken.

    /// <summary>v10 (Lord 12.12.): PoiBlocks.ApplyState setzt nach V9Aufraeumen noch Tasche/Kleidung/Koffer/Tüte aus Teppichstoff in den Laden
    /// (dunkelroter Klotz neben der ersten Gondel). Nach dem Zustand wieder raus – im Grundriss, Props und Kleinkram.</summary>
    internal static void NachZustand(PoiBlocks.Plan p, Building b)
    {
        var fp = b.Footprint.Grow(0.3f);
        bool Weg((Vector3 c, Vector3 s, string name, Mat m) q) => q.m == Mat.Carpet && q.name is "Tasche" or "Kleidung" or "Koffer" or "Tüte" && fp.HasPoint(new Vector2(q.c.X, q.c.Z));
        p.Props.RemoveAll(q => Weg(q));
        p.Litter.RemoveAll(q => Weg(q));
        V16OhneKloetze(p, b);   // v16 (Lord 17:21): alle Klotz-Requisiten raus / gegen echte Modelle
    }

    /// <summary>v9 Aufräumen (Lord 12.12.): keine roten Klötzchen (Tüten/Kleidung/Müllsäcke aus Teppichstoff) auf dem Asphalt und im Shop;
    /// Fluchtspuren im Shop als flache Zettel; Ruine: heruntergefallene Leuchtstoffwanne (S17), falls sonst keine Lampe bleibt.</summary>
    private static void V9Aufraeumen(Bau g)
    {
        var p = g.P; var b = g.B; var fp = b.Footprint.Grow(0.3f); var lot = b.Lot.Size == Vector2.Zero ? fp : b.Lot.Grow(1f);
        bool InF(Vector3 c) => fp.HasPoint(new Vector2(c.X, c.Z));
        bool InL(Vector3 c) => lot.HasPoint(new Vector2(c.X, c.Z));
        p.Litter.RemoveAll(q => q.m == Mat.Carpet && q.name is "Tüte" or "Kleidung" or "Muell" or "Muellsack" && InL(q.c));
        p.Litter.RemoveAll(q => q.m == Mat.Carpet && InF(q.c) && q.s.Y > 0.03f);
        for (int i = 0; i < p.Props.Count; i++)
        {
            var q = p.Props[i];
            if (q.m != Mat.Carpet || !InF(q.c) || q.s.Y <= 0.03f) continue;
            p.Props[i] = (new Vector3(q.c.X, g.Yg + 0.004f, q.c.Z), new Vector3(0.21f, 0.004f, 0.3f), q.name is "Kleidung" or "Tasche" or "Koffer" ? q.name : "Papier", Mat.Plaster);
        }
        // v9: rote Reste raus – Laub (Dachfarbe) weg, Müllsäcke/Koffer draußen nicht mehr in Teppichrot, roter Hocker hinter der Theke weg
        p.Litter.RemoveAll(q => q.name == "Laub" && InL(q.c)); p.Props.RemoveAll(q => q.name == "Laub" && InL(q.c));
        for (int i = 0; i < p.Props.Count; i++) { var q = p.Props[i]; if (q.m == Mat.Carpet && InL(q.c) && !InF(q.c)) p.Props[i] = (q.c, q.s, q.name, Mat.Steel); }
        // v10: Müllbehälter aus Stahlkasten (wirkten weiß) durch das dunkle, rostige Fab-Modell ersetzen (Zapfinseln, Ladenwand)
        for (int i = p.Props.Count - 1; i >= 0; i--)
        {
            var q = p.Props[i];
            if (q.name != "Muelltonne" || !InL(q.c)) continue;
            p.Deko.Add((new Vector3(q.c.X, q.c.Y - q.s.Y / 2, q.c.Z), new Vector2(0, 1), "fab:tonne:h0.9")); p.Props.RemoveAt(i);
        }
        p.Deko.RemoveAll(d => d.set == "m:hocker" && InF(d.pos));
        p.Deko.RemoveAll(d => d.set is "fab:korb" or "fab:korb_alt" && InF(d.pos));   // v9: rote Handkörbe am Boden (wirkten als dunkelroter Klotz) weg
        for (int i = 0; i < p.Props.Count; i++) { var q = p.Props[i]; if (q.name == "Fußmatte") p.Props[i] = (q.c, q.s, q.name, Mat.Steel); }
        for (int i = 0; i < p.Litter.Count; i++) { var q = p.Litter[i]; if (q.name == "Fußmatte") p.Litter[i] = (q.c, q.s, q.name, Mat.Steel); }
        if (!p.Props.Concat(p.Litter).Any(t => t.name.StartsWith("Lampe")))
        {
            var m = b.Footprint.GetCenter();
            p.Litter.Add((new Vector3(m.X + 0.3f, g.Yg + 0.035f, m.Y - 0.4f), new Vector3(1.2f, 0.07f, 0.3f), "Lampe am Boden", Mat.Plaster));
        }
    }
}
