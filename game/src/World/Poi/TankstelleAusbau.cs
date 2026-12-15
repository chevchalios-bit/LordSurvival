using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.Gewerbe;

namespace LordSurvival.World;

/// <summary>
/// Tankstelle, Ausbau nach Lords Abnahme 12.12. („Anzeigetafel mit Preisen, POI braucht einen Namen, außen mehr Details aus der Fab-Bibliothek,
/// Innenbereich mit Kunden-WC, Kassenbereich und Einkaufsmöglichkeiten, Asphalt unter allem und Zufahrten zur Straße“):
/// Name aus einem Namenspool (Building.Name, Vordachblende, Kassenhaus-Schild, Stelenkopf), Preise je Seed (lesbare Schrift, Label3D),
/// Asphaltdecke als geländefolgendes Netz (kein Block → FreeSlabEdges unberührt) über Grundstück und zwei Zufahrten bis an die Straße,
/// Gehweg mit Bordstein vor dem Kassenhaus, Fab-Modelle außen (Klimagerät, Zählerkasten, Sat-Schüssel, Efeu) und innen (Supermarkt-Sample).
/// </summary>
internal static partial class Tankstelle
{
    /// <summary>v11 (Lord 12.12., Widget-Entscheidung): drei Lore-Marken der Rabenmark (_billboards/LORE_FIRMEN_MARKEN.md) rotieren mit der
    /// Bauform: Kiosk Flachdach = Zapfhaus (Regionalkette mit Shop), Dorftankstelle Satteldach = Landtank 24h (freie Dorftankstelle),
    /// Kiosk mit Werkstattbox = Benzinhof (Tankstelle mit Werkstatt/Waschstraße). Dach/Vordach, Kassenhaus-Schild und Preistafel.</summary>
    internal static readonly string[] Names = { "ZAPFHAUS", "LANDTANK 24H", "BENZINHOF" };
    public static string NameOf(Building b) => Names[FormOf(b) % Names.Length];

    /// <summary>Preise in Cent (realistisch, je Seed verschieden): Super E10, Super Plus, Diesel; Landtank 24h wie auf seinem Plakat (bb_26):
    /// Diesel 1,64, Super E10 1,71, Propan 0,89.</summary>
    public static (string sorte, int cent)[] PricesOf(Building b)
    {
        if (NameOf(b) == "LANDTANK 24H") return new[] { ("DIESEL", 164), ("SUPER E10", 171), ("PROPAN", 89) };
        var r = Seeded(b, 0x7A71);
        int diesel = r.Int(164, 187), e10 = diesel + r.Int(3, 14), plus = e10 + r.Int(12, 20);
        return new[] { ("DIESEL", diesel), ("SUPER PLUS", plus), ("SUPER E10", e10) };
    }
    public static string Euro(int cent) => $"{cent / 100},{cent % 100:00}";

    /// <summary>Zufahrten: zwei Einfahrten/Ausfahrten (je 4,5 m breit) von der Vorplatzkante bis in die Straße (RoadMask), sonst 3 m.</summary>
    public static List<Rect2> Aprons(WorldGen w, Building b)
    {
        var res = new List<Rect2>();
        var L = b.Lot; if (L.Size == Vector2.Zero) return res;
        int F = b.DoorSide; bool ax = AlongX(F);
        float uMin = ax ? L.Position.X : L.Position.Y, uMax = ax ? L.End.X : L.End.Y;
        float edge = F switch { 0 => L.Position.Y, 2 => L.End.Y, 1 => L.End.X, _ => L.Position.X };
        float sg = F is 0 or 3 ? -1f : 1f;
        const float wd = 4.5f;
        int ps = ParkSide(w, b);
        var starts = new List<(float u0, float w2)> { (uMin + 1.2f, wd), (uMax - 1.2f - wd, wd) };
        if (ps != 0) starts.Add(ps > 0 ? (uMax + 0.2f, LaneW - 0.4f) : (uMin - LaneW + 0.2f, LaneW - 0.4f));
        foreach (var (u0, wd2) in starts)
        {
            float uc = u0 + wd2 / 2, len = 3f;
            for (float t = 0.5f; t <= 14f; t += 0.5f)
            {
                var q = ax ? new Vector2(uc, edge + sg * t) : new Vector2(edge + sg * t, uc);
                if (w != null && w.RoadMask(q.X, q.Y) > 0.3f) { len = t + 1.0f; break; }
            }
            float v0 = sg > 0 ? edge - 0.2f : edge - len, v1 = sg > 0 ? edge + len : edge + 0.2f;
            res.Add(ax ? new Rect2(u0, v0, wd2, v1 - v0) : new Rect2(v0, u0, v1 - v0, wd2));
        }
        // Lord 12.12. v6: vorne keine Graszunge zwischen den Zufahrten, durchgehende Asphaltkante bis zur Straße
        if (res.Count >= 2) res.Add(res[0].Merge(res[1]));
        return res;
    }

    private static readonly ConditionalWeakTable<WorldGen, List<Rect2>> _paved = new();
    /// <summary>Asphaltiert (Grundstück + Zufahrten einer Tankstelle): dort wächst kein Gras (GrassField.Density, PoiVorschau).</summary>
    public static bool Paved(WorldGen w, float x, float z)
    {
        if (w == null) return false;
        var l = _paved.GetValue(w, ww => ww.Houses.Where(h => h.Kind == BuildingKind.GasStation && h.Lot.Size != Vector2.Zero)
            .SelectMany(h => Aprons(ww, h).Append(Yard(ww, h))).ToList());
        var pt = new Vector2(x, z);
        foreach (var r in l) if (r.HasPoint(pt)) return true;
        return false;
    }

    private static string Inv(FormattableString s) => FormattableString.Invariant(s);
    /// <summary>Lesbare Schrift als Deko-Anker (PoiBlocks: "text:"), Lesefläche nach dir.</summary>
    private static void Text(Bau g, Vector3 at, Vector2 dir, string txt, Color c, float glyph, bool hell, int font = 96)
        => g.P.Deko.Add((at, dir, Inv($"text:{c.R:0.###}:{c.G:0.###}:{c.B:0.###}:{glyph / font:0.######}:{font}:{(hell ? 1 : 0)}|") + txt.Replace("\n", "\\n")));

    /// <summary>Schriftgröße (Versalhöhe-Näherung = Fontgröße·Pixel), damit txt in die Breite passt.</summary>
    private static float Fit(string txt, float width, float max)
        => MathF.Min(max, width / (txt.Split('\n').Max(s => s.Length) * 0.62f));

    /// <summary>Asphalt über das Grundstück (ohne Kassenhaus), zwei Zufahrten, Gehweg mit Bordstein vor dem Kassenhaus, Risse bei Verfall.</summary>
    private static void Pave(Bau g)
    {
        var b = g.B; var p = g.P; if (b.Lot.Size == Vector2.Zero) return;
        string R(Rect2 r, string art = "") => Inv($"asphalt:{r.Position.X:0.###}:{r.Position.Y:0.###}:{r.End.X:0.###}:{r.End.Y:0.###}") + (art == "" ? "" : ":" + art);
        var fp = new Rect2(g.X0, g.Z0, g.X1 - g.X0 + 1, g.Z1 - g.Z0 + 1);
        var yd = Yard(g.W, b);
        p.Deko.Add((new Vector3(yd.GetCenter().X, g.Yg, yd.GetCenter().Y), Vector2.Up, R(yd)));
        foreach (var a in Aprons(g.W, b)) p.Deko.Add((new Vector3(a.GetCenter().X, g.Yg, a.GetCenter().Y), Vector2.Up, R(a)));
        // Gehweg 1,5 m vor der Front (Außenkante Wand = Zellmitte ± 0,125), Bordstein an der Vorderkante
        int F = b.DoorSide; bool ax = AlongX(F);
        float face = F switch { 0 => g.Z0 + 0f, 2 => g.Z1 + 1f, 1 => g.X1 + 1f, _ => g.X0 + 0f };   // v13: Außenfläche der Vollblock-Wand
        float sg = F is 0 or 3 ? -1f : 1f, a0 = (ax ? g.X0 : g.Z0) - 0.5f, a1 = (ax ? g.X1 : g.Z1) + 1.5f;
        float v0 = MathF.Min(face, face + sg * 1.5f), v1 = MathF.Max(face, face + sg * 1.5f);
        var gw = ax ? new Rect2(a0, v0, a1 - a0, v1 - v0) : new Rect2(v0, a0, v1 - v0, a1 - a0);
        p.Deko.Add((new Vector3(gw.GetCenter().X, g.Yg, gw.GetCenter().Y), Vector2.Up, R(gw, "gehweg")));
        float kv = face + sg * 1.5f, ku = (a0 + a1) / 2;
        var kc = ax ? new Vector2(ku, kv) : new Vector2(kv, ku);
        p.Litter.Add((new Vector3(kc.X, g.W.Height(kc.X, kc.Y) + 0.06f, kc.Y), ax ? new Vector3(a1 - a0, 0.12f, 0.14f) : new Vector3(0.14f, 0.12f, a1 - a0), "Bordstein", Mat.Concrete));
        if (!g.Intakt)
        {
            var lr = Seeded(b, 0xA5F8);
            int n = g.Ruine ? 26 : 12;
            for (int i = 0; i < n; i++)
            {
                float x = lr.Range(b.Lot.Position.X + 0.5f, b.Lot.End.X - 0.5f), z = lr.Range(b.Lot.Position.Y + 0.5f, b.Lot.End.Y - 0.5f);
                if (fp.Grow(0.5f).HasPoint(new Vector2(x, z))) continue;
                float y = g.W.Height(x, z) + 0.035f;
                p.Litter.Add((new Vector3(x, y, z), lr.Chance(0.5) ? new Vector3(lr.Range(0.8f, 2.2f), 0.004f, 0.03f) : new Vector3(0.03f, 0.004f, lr.Range(0.8f, 2.2f)), "Riss", Mat.Carpet));
                if (lr.Chance(0.4)) p.Deko.Add((new Vector3(x, y, z), Vector2.Up, "gras_riss"));
            }
        }
    }

    /// <summary>Name auf dem Kassenhaus-Schild (ersetzt das unlesbare Buchstabenband aus Gewerbe.Sign).</summary>
    private static void KioskName(Bau g, Info info, float yc)
    {
        if (g.Ruine) return;
        var b = g.B; int F = b.DoorSide; var o = OutV(F);
        var c0 = WallCell(g, F, Lo(g, F) + 1); var c1 = WallCell(g, F, Hi(g, F) - 1);
        var mid = (new Vector2(c0.x + 0.5f, c0.z + 0.5f) + new Vector2(c1.x + 0.5f, c1.z + 0.5f)) / 2 + o * (g.Voll ? 0.545f : 0.17f);
        if (yc >= g.Top && !g.Voll) mid += o * 0.4f;
        float len = (Hi(g, F) - Lo(g, F) - 1) - 0.2f;
        g.P.Props.RemoveAll(t => t.name == "Schild" && MathF.Min(t.s.X, t.s.Z) < 0.035f && t.s.Y > 0.2f && t.s.Y < 0.31f && MathF.Abs(t.c.Y - yc) < 0.1f);
        string name = NameOf(b);
        var at = mid + o * 0.05f;
        Text(g, new Vector3(at.X, yc - 0.02f, at.Y), o, name, new Color(0.96f, 0.95f, 0.9f), Fit(name, len * 0.9f, 0.34f), false);
    }

    /// <summary>Außen: Fab-Modelle (Musterhaus-Satz aus der Fab-Bibliothek: Klimagerät, Zählerkasten, Sat-Schüssel) und Efeu an einer Ecke.</summary>
    private static void FabAussen(Bau g, Info info)
    {
        var b = g.B; int F = b.DoorSide, B = (F + 2) % 4; bool ax = AlongX(F);
        var rr = Seeded(b, 0x7A72);
        var bo = OutV(B);
        float back = B switch { 0 => g.Z0 + 0f, 2 => g.Z1 + 1f, 1 => g.X1 + 1f, _ => g.X0 + 0f };   // v13: Außenfläche der Vollblock-Wand
        float u0 = (ax ? g.X0 : g.Z0) + 1.4f, u1 = (ax ? g.X1 : g.Z1) - 0.4f;
        Vector3 At(float u, float off, float y) { var q = ax ? new Vector2(u, back + (B == 2 ? off : -off)) : new Vector2(back + (B == 1 ? off : -off), u); return new Vector3(q.X, y, q.Y); }
        float Gy(Vector3 v) => MathF.Max(g.W.Height(v.X, v.Z), g.Yg - 0.12f);
        var backDoorU = b.Openings.Where(o => o.Door && o.Out.Dot(bo) > 0.7f).Select(o => ax ? o.Pos.X : o.Pos.Y).DefaultIfEmpty(-999).First();
        float ku = MathF.Abs(u0 - backDoorU) > 2f ? u0 : u1;
        float mu = MathF.Abs(u1 - backDoorU) > 2f && ku != u1 ? u1 : (u0 + u1) / 2;
        if (!g.Ruine || rr.Chance(0.5)) { var k = At(ku, 0.35f, 0); k.Y = Gy(k); g.P.Deko.Add((k, bo, g.Intakt ? "m:klima_wand" : "m:klima_wand_rost")); }
        _ = mu;
        // Efeu an der Ecke Rückseite/Seite (Deko-Anker der Welt), verfallen mehr
        int sd = (F + 1) % 4;
        var e = At(u1 + 0.4f, 0.0f, 0); e.Y = Gy(e);
        g.P.Deko.Add((e, OutV(sd), "efeu_wand"));
        if (!g.Intakt) { var e2 = At(u0 - 0.9f, 0.0f, 0); e2.Y = Gy(e2); g.P.Deko.Add((e2, OutV((F + 3) % 4), "efeu_wand")); }
    }

    private static int DepthOf(Bau g, int x, int z) => g.B.DoorSide switch { 0 => z - g.Z0, 2 => g.Z1 - z, 1 => g.X1 - x, _ => x - g.X0 };
    private static int UOf(Bau g, int x, int z) => AlongX(g.B.DoorSide) ? x : z;

    /// <summary>Innen wie Pass-N-Gas (7 Days): Kassentheke (Kasse, Kartenterminal, Trenner, Kaffeemaschine, Preisaufsteller) gleich neben dem Eingang,
    /// dahinter Personalbereich mit Hocker und Zigarettenregal, Gondel mit Waren (Gang davor und dahinter), Wandregale, geschlossene Kühlwand an der Rückwand,
    /// Körbe am Eingang, Kunden-WC als abgetrennter Eckraum (WC, Waschtisch, Spiegel, Mülleimer, Türschild). Kein Teppich, keine Kiste im Gang.</summary>
    private static void InteriorPlus(Bau g, Info info)
    {
        var b = g.B; var p = g.P; int F = b.DoorSide; bool low = info.BoxLow, keep = !g.Ruine;
        int lo = Lo(g, F), hi = Hi(g, F), D = Depth(g, F), cut = info.Cut;
        int vLo = low ? cut + 1 : lo + 1, vHi = low ? hi - 1 : cut - 1, Wv = vHi - vLo + 1;
        (int x, int z) V(int t, int kk) => Inward(g, F, low ? vLo + t : vHi - t, kk);
        int sW = low ? cut - lo - 1 : hi - cut - 1;
        (int x, int z) Sd(int s, int kk) => Inward(g, F, low ? cut - 1 - s : cut + 1 + s, kk);
        (int x, int z) Df((int x, int z) a, (int x, int z) c) => (a.x - c.x, a.z - c.z);
        var Dt = Df(V(1, 1), V(0, 1)); var Dk = Df(V(0, 2), V(0, 1));
        (int x, int z) Ng((int x, int z) d) => (-d.x, -d.z);
        Vector2 V2((int x, int z) d) => new Vector2(d.x, d.z);
        Vector3 Ct((int x, int z) c, float y) => new(c.x + 0.5f, y, c.z + 0.5f);
        bool Fr((int x, int z) c) => Free(g, c.x, c.z);
        bool Wall((int x, int z) c) => p.Cells.TryGetValue((c.x, g.Yg, c.z), out var k) && k.Part is PoiBlocks.Part.Wand or PoiBlocks.Part.Ecke or PoiBlocks.Part.Innenwand or PoiBlocks.Part.Fensterbank or PoiBlocks.Part.Fenster;
        int tBack = Math.Clamp((vLo + vHi) / 2, Lo(g, (F + 2) % 4) + 1, Hi(g, (F + 2) % 4) - 1);
        tBack = low ? tBack - vLo : vHi - tBack;
        int shelf = Blocks.Find("rb_3");

        // ---- Kassenbereich (nur wenn der Raum breit genug ist): Theke quer zur Front neben dem Eingang, Personal dahinter
        bool counter = false;
        int ct = Wv >= 5 ? 3 : 2;
        if (Wv >= 4 && D >= 4)
        {
            var cs = new[] { V(ct, 1), V(ct, 2), V(ct, Math.Min(3, D - 2)) }.Distinct().ToArray();
            if (cs.All(Fr) && Keeps(g))
            {
                foreach (var c0 in cs) Fixture(g, c0.x, c0.z, "tresen", BMat.Holz, Dt);
                counter = true;
                Register(g, cs[Math.Min(1, cs.Length - 1)].x, cs[Math.Min(1, cs.Length - 1)].z, !g.Intakt || g.R.Chance(0.3));
                if (keep)
                {
                    var dc = -V2(Dt);
                    p.Deko.Add((Ct(cs[0], g.Yg + 1.0f) + new Vector3(Dt.x, 0, Dt.z) * 0.12f, dc, "fab:terminal"));
                    p.Deko.Add((Ct(cs[0], g.Yg + 1.0f) - new Vector3(Dt.x, 0, Dt.z) * 0.3f + new Vector3(Dk.x, 0, Dk.z) * 0.25f, dc, "fab:preisschild"));
                    p.Deko.Add((Ct(cs[^1], g.Yg + 1.0f) - new Vector3(Dt.x, 0, Dt.z) * 0.32f, dc, "fab:trenner"));
                    p.Deko.Add((Ct(cs[Math.Min(1, cs.Length - 1)], g.Yg + 1.0f), V2(Dt), "fab:kasse:w0.42"));
                    p.Deko.Add((Ct(cs[0], g.Yg + 1.0f) + new Vector3(Dk.x, 0, Dk.z) * 0.3f, -V2(Dt), "fab:muesli:0.8"));
                }
                if (Wv >= 6)
                {
                    var st = V(4, 2);
                    if (Fr(st)) { Model(g, "hocker", Ct(st, g.Yg), -V2(Dt), g.Intakt ? 0 : 90, 0); g.Used.Add(st); }
                    var cr = V(4, 1);
                    if (Fr(cr)) Crate(g, cr.x, cr.z, "laden");   // Lieferkiste hinter der Theke, nicht im Gang
                }
            }
        }
        // ---- Wandregal (Fab "Supermarket Chips Shelf", bestückt) an der Seitenwand, je 2 freie Zellen ein Element
        {
            var run = new List<(int x, int z)>();
            void Flush()
            {
                for (int i = 0; i + 1 < run.Count; i += 2)
                {
                    var m = new Vector3((run[i].x + run[i + 1].x) / 2f + 0.5f, g.Yg, (run[i].z + run[i + 1].z) / 2f + 0.5f) + new Vector3(Dt.x, 0, Dt.z) * 0.27f;
                    p.Deko.Add((m, -V2(Dt), "fab:regal_chips:w1.95")); g.Used.Add(run[i]); g.Used.Add(run[i + 1]);
                }
                run.Clear();
            }
            for (int kk = 1; kk <= D - 2; kk++)
            {
                var sh = V(Wv - 1, kk);
                if (keep && Fr(sh) && Wall((sh.x + Dt.x, sh.z + Dt.z))) run.Add(sh); else Flush();
            }
            Flush();
        }
        // ---- Gondel (Regalreihe parallel zur Front, beidseitig bestückt) mit Gang davor und dahinter
        // v7 (Kassenhaus 14–16 × 12 m): mehrere Gondelreihen wie im Supermarkt, je Insel 2 Zellen, Gänge (1 Zelle) dazwischen, vor der Kühlwand frei
        if (counter && Wv >= 5)
        {
            var rows = D >= 9 ? new[] { 4, 7 } : new[] { 3 };
            int ri = 0;
            foreach (int kk in rows)
            {
                if (kk > D - 3) continue;
                for (int t = 1; t + 1 <= Wv - 3; t += 3)
                {
                    var g1 = V(t, kk); var g2 = V(t + 1, kk);
                    if (!keep || !Fr(g1) || !Fr(g2)) continue;
                    // Gondel: bestücktes Fab-Regal und schlanke Gondel Rücken an Rücken, Gang davor und dahinter
                    var m = new Vector3((g1.x + g2.x) / 2f + 0.5f, g.Yg, (g1.z + g2.z) / 2f + 0.5f);
                    bool a = (ri++ % 2) == 0;
                    p.Deko.Add((m + new Vector3(Dk.x, 0, Dk.z) * 0.22f, V2(Dk), "fab:regal_chips:w1.95"));
                    p.Deko.Add((m - new Vector3(Dk.x, 0, Dk.z) * 0.22f, -V2(Dk), "fab:regal_chips:w1.95"));   // v7: Rücken an Rücken bestückte Regale (dezimierte sf_gondel verworfen: Waren gingen verloren)
                    g.Used.Add(g1); g.Used.Add(g2);
                }
            }
        }
        // ---- Kühlwand an der Rückwand, Zeitschriftenständer an der Seitenwand
        {
            // Getränkewand an der Rückwand (Fab "Supermarket Drinks Shelf"): freie Zellen zu Läufen, je Lauf ein Element über die volle Breite
            var run = new List<(int x, int z)>();
            void FlushK()
            {
                if (run.Count >= 2 && keep)
                {
                    var a0 = run[0]; var a1 = run[^1];
                    var m = new Vector3((a0.x + a1.x) / 2f + 0.5f, g.Yg, (a0.z + a1.z) / 2f + 0.5f) + new Vector3(Dk.x, 0, Dk.z) * 0.24f;
                    p.Deko.Add((m, -V2(Dk), Inv($"fab:regal_drinks:w{run.Count - 0.08f:0.00}"))); foreach (var c in run) g.Used.Add(c);
                }
                else foreach (var c in run) if (!ModelAtWall(g, "kuehlschrank_alt", c.x, c.z, Dk, 0.74f, true)) ModelAtWall(g, "kuehlschrank_alt", c.x, c.z, Dk, 0.74f);
                run.Clear();
            }
            for (int t = 0; t < Wv; t++)
            {
                var c1 = V(t, D - 1);
                if (t != tBack && Fr(c1) && Keeps(g)) run.Add(c1); else FlushK();
            }
            FlushK();
        }
        // ---- Kleine Shops (Lord 12.12. v6: Fab-Regale müssen sichtbar sein): je zwei freie Wandzellen nebeneinander ein bestücktes Fab-Regal,
        // abwechselnd Getränke/Snacks, nie vor Fenstern, höchstens 3 Elemente
        if (keep)
        {
            int placed = p.Deko.Count(d2 => d2.set.StartsWith("fab:regal_"));
            var dirs = new[] { Dt, Ng(Dt), Dk };
            for (int t = 0; t < Wv && placed < 3; t++)
                for (int kk = 1; kk < D && placed < 3; kk++)
                    foreach (var dd in dirs)
                    {
                        var c0 = V(t, kk); var pr = (x: dd.z, z: -dd.x); var c1 = (x: c0.x + pr.x, z: c0.z + pr.z);
                        bool inV1 = Enumerable.Range(0, Wv).Any(t2 => Enumerable.Range(1, D - 1).Any(k2 => V(t2, k2) == c1));
                        bool WallOk((int x, int z) c) => Wall((c.x + dd.x, c.z + dd.z)) && !(p.Cells.TryGetValue((c.x + dd.x, g.Yg + 1, c.z + dd.z), out var up) && up.Part == PoiBlocks.Part.Fenster);
                        if (!inV1 || !Fr(c0) || !Fr(c1) || !WallOk(c0) || !WallOk(c1)) continue;
                        var m = new Vector3((c0.x + c1.x) / 2f + 0.5f, g.Yg, (c0.z + c1.z) / 2f + 0.5f) + new Vector3(dd.x, 0, dd.z) * 0.27f;
                        p.Deko.Add((m, -V2(dd), placed % 2 == 0 ? "fab:regal_drinks:w1.9" : "fab:regal_chips:w1.95"));
                        g.Used.Add(c0); g.Used.Add(c1); placed++; break;
                    }
        }
        // ---- Leuchtstoffröhren (Fab "Fluorescent Ceiling Lamp") unter der Decke im Raster
        if (keep)
        {
            // v9 (Lord 12.12. „Menge an Lampen leicht übertrieben“): 2 × 2 bzw. 3 × 2 gleichmäßig verteilt statt Raster je 2 Zellen
            int nT = Wv >= 8 ? 3 : 2, nK = 2;
            for (int i = 0; i < nT; i++)
                for (int j = 0; j < nK; j++)
                    DeckenLeuchte(g, Ct(V((int)(Wv * (i + 0.5f) / nT), 1 + (int)((D - 1) * (j + 0.5f) / nK)), g.Top), V2(Dt), 1.2f);
        }   // v8: bündig an der Decke (Lord 12.12. „die Lampen schweben“)
        if (counter && keep) { var zs = V(Wv - 1, D - 2); if (Fr(zs) && Wall((zs.x + Dt.x, zs.z + Dt.z))) { Prop(g, Ct(zs, g.Yg + 0.6f) + new Vector3(Dt.x, 0, Dt.z) * 0.3f, new Vector3(0.45f, 1.2f, 0.3f), "Zeitschriftenständer", Mat.Steel); g.Used.Add(zs); } }
        // ---- Eingang: Körbe, Plakat
        var kb = V(0, 1);
        if (Fr(kb) && keep)
        {
            if (g.Intakt) { p.Deko.Add((Ct(kb, g.Yg), V2(Dk), "fab:korb")); p.Deko.Add((Ct(kb, g.Yg + 0.12f), V2(Dk), "fab:korb")); }
            else p.Deko.Add((Ct(kb, g.Yg) + new Vector3(0.2f, 0, 0.1f), V2(Dt), "fab:korb_alt"));
            g.Used.Add(kb);
        }
        { var pc = V(0, 3); if (keep && Fr(pc)) p.Deko.Add((Ct(pc, g.Yg + 1.45f) - new Vector3(Dt.x, 0, Dt.z) * g.Rand(0.84f), V2(Dt), "fab:plakat")); }
        // ---- Fab-Waren oben auf den Regalen im Verkaufsraum
        if (keep)
        {
            var goods = new[] { "muesli", "reis", "kaffee", "zucker", "marmelade", "gurken", "joghurt" };
            var rr = Seeded(b, 0x7A73);
            foreach (var kv in p.Cells.Where(q => q.Key.y == g.Yg + 1 && q.Value.Part == PoiBlocks.Part.Insel && (int)q.Value.Shape == shelf).OrderBy(q => q.Key.x).ThenBy(q => q.Key.z).ToList())
            {
                var c2 = (x: kv.Key.x, z: kv.Key.z);
                bool inV = Enumerable.Range(0, Wv).Any(t => Enumerable.Range(1, D - 1).Any(kk => V(t, kk) == c2));
                if (!inV) continue;
                var fv = p.Cells.TryGetValue((c2.x, g.Yg + 1, c2.z), out var cc) ? Vector2.Zero : Vector2.Zero; _ = fv;
                for (int i = -1; i <= 1; i++)
                {
                    if (!rr.Chance(g.Intakt ? 0.8 : 0.45)) continue;
                    var sd = new Vector2(Dk.x, Dk.z); var side = new Vector2(-sd.Y, sd.X);
                    p.Deko.Add((new Vector3(c2.x + 0.5f, g.Yg + 2.0f, c2.z + 0.5f) + new Vector3(side.X, 0, side.Y) * (i * 0.3f), -V2(Dk), "fab:" + goods[rr.Int(0, goods.Length)]));
                }
            }
        }
        // ---- Kunden-WC (v8, Lord 12.12.: Seitenraum geteilt): Innenwand mit Tür quer durch den Seitenraum, hinten kompaktes Kunden-WC
        // (3 Zellen tief, Zugang vom Verkaufsraum), vorne Lager; WC an der Rückwand, Waschbecken + Spiegel an der Trennwand, bündige Deckenleuchte
        if (info.Form != 2 && sW >= 1)
        {
            int wk = D - 4;
            bool split = wk >= 2 && sW >= 2;
            var outer = Ng(Dt);
            if (split)
            {
                int rot = AlongX(F) ? 0 : 1;
                for (int s = 0; s < sW; s++)
                {
                    var c = Sd(s, wk);
                    if (p.Cells.TryGetValue((c.x, g.Yg, c.z), out var ex) && ex.Part is not PoiBlocks.Part.Innenwand) continue;
                    for (int y = g.Yg; y < g.Top; y++)
                    {
                        if (!p.Cells.ContainsKey((c.x, y, c.z))) PoiBlocks.Put(p, c.x, y, c.z, BShape.Block, g.Inner, 0, PoiBlocks.Part.Innenwand);   // v13: Vollblock
                    }
                    g.Used.Add(c);
                }
                // v14 (Lord t50u): WC/Lager-Trennwand geschlossen (Vollblöcke), das Kunden-WC hat genau 1 Tür (zum Verkaufsraum); das Lager hat eine eigene Außentür (Layout)
            }
            bool ok = false;
            var wcC = Sd(sW - 1, D - 1);
            if (Fr(wcC)) ok = ModelAtWall(g, "wc", wcC.x, wcC.z, Dk, 0.71f);
            if (!ok && Fr(wcC)) ok = ModelAtWall(g, "wc", wcC.x, wcC.z, outer, 0.71f);
            // Waschbecken mit Spiegel: an der Trennwand (WC-Seite), sonst an der Außenwand (nie vor ein Fenster)
            var ws = split ? Sd(sW - 1, wk + 1) : Sd(sW - 1, Math.Max(1, D - 3));
            foreach (var bk in split ? new[] { Ng(Dk), outer } : new[] { outer })
            {
                if (!Fr(ws)) break;
                if (p.Cells.TryGetValue((ws.x + bk.x, g.Yg + 1, ws.z + bk.z), out var up) && up.Part == PoiBlocks.Part.Fenster) continue;
                if (!ModelAtWall(g, "waschbecken", ws.x, ws.z, bk, 0.55f)) continue;
                if (keep) Model(g, "spiegel_blind", Ct(ws, g.Yg + 1.15f) + new Vector3(bk.x, 0, bk.z) * g.Rand(0.865f), -V2(bk));
                break;
            }
            var bin = Sd(0, D - 1);
            if (keep && sW >= 2 && Fr(bin)) { p.Deko.Add((Ct(bin, g.Yg) + new Vector3(Dk.x, 0, Dk.z) * 0.22f, -V2(Dk), "fab:tonne:h0.5")); g.Used.Add(bin); }   // v14: texturierte Metalltonne statt Kasten
            if (keep)
            {
                int sm = (sW - 1) / 2;
                DeckenLeuchte(g, Ct(Sd(sm, split ? D - 2 : D / 2), g.Top), V2(Dt), 0.9f);
                if (split && wk >= 3) DeckenLeuchte(g, Ct(Sd(sm, Math.Max(1, wk / 2)), g.Top), V2(Dt), 0.9f);
                var dcell = V(0, D - 2);
                Text(g, Ct(dcell, g.Yg + 1.75f) - new Vector3(Dt.x, 0, Dt.z) * g.Rand(0.85f), V2(Dt), "KUNDEN-WC", new Color(0.12f, 0.2f, 0.45f), 0.1f, false);
            }
            // Lager vorne: Wandregale an der Außenwand, eine Kiste (nicht vor der Tür)
            if (split && keep)
            {
                int n = 0;
                for (int kk = 1; kk < wk && n < 3; kk++)
                {
                    var c = Sd(sW - 1, kk);
                    if (!Fr(c) || p.Cells.TryGetValue((c.x + outer.x, g.Yg + 1, c.z + outer.z), out var up) && up.Part == PoiBlocks.Part.Fenster) continue;
                    // v9: Teileregal (3DAssets.dev, bestückt) statt Holzkommode aus Blöcken
                    p.Deko.Add((Ct(c, g.Yg) + new Vector3(outer.x, 0, outer.z) * 0.18f, -V2(outer), "fab:ws_regal:w0.98")); g.Used.Add(c); n++;
                }
                for (int kk = 1; kk < wk - 1; kk++) { var c = Sd(0, kk); if (Fr(c)) { Crate(g, c.x, c.z, "lager"); break; } }
            }
        }
        // ---- Absicherung für nicht völlig zerstörte Stationen: Kasse, Kühlschrank, Kiste (in der Ecke hinter dem Verkauf, nie im Gang), ein Regal
        if (!g.Ruine)
        {
            if (p.ExtraCrates.Count == 0)
                foreach (var cc2 in new[] { V(Wv - 1, D - 2), V(Wv - 1, 1), V(Wv - 1, D - 3), V(0, D - 2) })
                    if (Fr(cc2)) { Crate(g, cc2.x, cc2.z, "laden"); break; }
            for (int t = Wv - 1; t >= 0 && p.ExtraCrates.Count == 0; t--)
                for (int kk = D - 2; kk >= 1 && p.ExtraCrates.Count == 0; kk--)
                { var c3 = V(t, kk); if (t != 1 && Fr(c3) && AtWall(g, c3.x, c3.z)) Crate(g, c3.x, c3.z, "laden"); }
            if (!p.Cells.Values.Any(q => (int)q.Shape == shelf) && !p.Deko.Any(d => d.set.StartsWith("fab:regal_")))
                for (int kk = 1; kk <= D - 2; kk++)
                { var sh = V(Wv - 1, kk); if (Fr(sh) && Fixture(g, sh.x, sh.z, "rb_3", BMat.Holz, Dt, 2)) { p.Deko.Add((Ct(sh, g.Yg + 2.0f), -V2(Dt), "fab:reis")); break; } }
            if (!p.Props.Any(q => q.name == "Kasse"))
            {
                int tid = Blocks.Find("tresen");
                var tk = p.Cells.Where(kv => kv.Key.y == g.Yg && (int)kv.Value.Shape == tid).Select(kv => (x: kv.Key.x, z: kv.Key.z)).OrderBy(q => q.x).ThenBy(q => q.z).Cast<(int x, int z)?>().FirstOrDefault();
                if (tk is (int, int) tc0) Register(g, tc0.Item1, tc0.Item2, false);
                else
                    for (int x = g.X0 + 1; x < g.X1 && !p.Props.Any(q => q.name == "Kasse"); x++)
                        for (int z = g.Z0 + 1; z < g.Z1; z++)
                            if (Fixture(g, x, z, "tresen", BMat.Holz, Out(F))) { Register(g, x, z, false); break; }
            }
            for (int pass = 0; pass < 2 && !p.Deko.Any(d => d.set.StartsWith("m:kuehlschrank") || d.set.StartsWith("fab:regal_drinks")); pass++)
                for (int x = g.X0 + 1; x < g.X1; x++)
                    for (int z = g.Z0 + 1; z < g.Z1; z++)
                        if (Free(g, x, z) && Enumerable.Range(0, Wv).Any(t => Enumerable.Range(1, D - 1).Any(kk => V(t, kk) == (x, z))))
                            foreach (var dd in new[] { Dk, Dt, Ng(Dt), Ng(Dk) }) if (ModelAtWall(g, "kuehlschrank_alt", x, z, dd, 0.74f, pass == 0)) break;
        }
    }

    /// <summary>Fab-Registrierkasse über der ersten Kassen-Stelle (die Kassen-Props bleiben als Kern für Loot/Prüfung darin verborgen).</summary>
    private static void FabKasse(Bau g)
    {
        if (g.Ruine) return;
        var k = g.P.Props.Where(q => q.name == "Kasse").OrderBy(q => q.c.Y).Cast<(Vector3 c, Vector3 s, string name, Mat m)?>().FirstOrDefault();
        if (k is not { } kv) return;
        var cell = new Vector3(MathF.Floor(kv.c.X) + 0.5f, kv.c.Y - kv.s.Y / 2, MathF.Floor(kv.c.Z) + 0.5f);
        g.P.Props.RemoveAll(q => q.name == "Kasse" && q.c.DistanceTo(kv.c) < 0.6f && q.c.Y > kv.c.Y + 0.01f);   // Anzeige-Klotz weg, Sockel bleibt verdeckt
        g.P.Deko.Add((cell, OutV(g.B.DoorSide), "fab:kasse:w0.5"));
    }

    /// <summary>Außen v6 (Lord 12.12.: echte Assets statt Klötze): Fab-Getränkeautomat und Metall-Mülltonne neben der Ladentür,
    /// je Zapfinsel eine Tonne am Inselende (Pass-N-Gas-Vorbild: Automat an der Fassade, Abfall an den Säulen).</summary>
    private static void FabAussenV6(Bau g, Info info, Court court)
    {
        if (g.Ruine) return;
        var b = g.B; int F = b.DoorSide; bool ax = AlongX(F); var fo = OutV(F);
        float face = F switch { 0 => g.Z0 + 0f, 2 => g.Z1 + 1f, 1 => g.X1 + 1f, _ => g.X0 + 0f };   // v13: Außenfläche der Vollblock-Wand
        Vector3 At(float u, float off) { float s = F is 2 or 1 ? off : -off; var q = ax ? new Vector2(u, face + s) : new Vector2(face + s, u); var v = new Vector3(q.X, 0, q.Y); v.Y = MathF.Max(g.W.Height(v.X, v.Z), g.Yg - 0.12f); return v; }
        int d = info.Door + 3 <= Hi(g, F) - 1 ? 1 : -1;
        float ua = info.Door + 0.5f + d * 2.2f;
        // v14 (Lord t50u): kein Getränkeautomat mehr vor der Fensterfront
        g.P.Deko.Add((At(ua + d * 0.95f, 0.4f), fo, "fab:tonne:h0.9"));
        if (court == null) return;
        foreach (var (ix, iz) in court.Islands)
        {
            var c = court.AlongX ? new Vector3(ix + 0.5f, 0, iz + 2.3f) : new Vector3(ix + 2.3f, 0, iz + 0.5f);
            c.Y = MathF.Max(g.W.Height(c.X, c.Z), g.Yg - 0.12f);
            g.P.Deko.Add((c, court.AlongX ? new Vector2(1, 0) : new Vector2(0, 1), "fab:tonne:h0.9"));
        }
    }
}
