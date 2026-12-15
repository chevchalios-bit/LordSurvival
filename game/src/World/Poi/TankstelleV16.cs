using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.Gewerbe;

namespace LordSurvival.World;

/// <summary>Tankstelle v16 (Lord 12.12. t54u/t55u/17:21): Klinkersockel + Betongesims außen, neue Blöcke (welle1) sichtbar verbaut
/// (Rohrleitung, Lüftungskanal, Ablaufrinne, Kanaldeckel, Leitplanke, Stacheldraht), Werbetafel, Hofgruppen aus echten Modellen,
/// alle Klotz-Requisiten (Props aus Kästen) raus oder gegen echte Modelle getauscht.</summary>
internal static partial class Tankstelle
{
    static readonly HashSet<string> V16Behalten = new() { "Preisstele", "Vordachblende", "Poller", "Anfahrschutz", "Lampe", "Tuerzarge", "Mauer", "Gesims", "Kasse", "Brett vernagelt", "Bretter", "Bordstein", "gehweg", "Markierung", "Riss", "gras_riss", "Papier", "Ölfleck", "Zapfsäule" };
    static readonly HashSet<string> V16Weg = new() { "Eistruhe", "Eisschild", "Zeitungsständer", "Bank", "Holzstapel", "Kiste", "Koffer", "Kanister", "Kanisterstapel", "Fass", "Reifenstapel", "Reifen", "Muelltonne", "Muelltonne umgekippt", "Muellsack", "Eimer", "Abzieher", "Feuerlöscher", "Luftstation", "Pylone", "Palette", "Gaskäfig", "Schlauch", "Lüfter", "Lüfterhaube", "Lüftersockel", "Entlüftung", "Antenne", "Stuhl", "Tasche", "Kleidung", "Tüte", "Dose" };
    static readonly Dictionary<string, string> V16Tausch = new()
    {
        ["Holzstapel"] = "dm:brennholzstapel_1m", ["Kiste"] = "dm:lattenkiste_zu", ["Kanister"] = "fab:kanister", ["Kanisterstapel"] = "fab:kanister",
        ["Fass"] = "dm:fass_stahl_alt", ["Reifenstapel"] = "dm:reifenstapel_3", ["Reifen"] = "dm:reifen_liegend", ["Muelltonne"] = "dm:muelltonne_rost",
        ["Muelltonne umgekippt"] = "dm:muelltonne_rost", ["Muellsack"] = "dm:muellsack_prall", ["Eimer"] = "fab:eimer", ["Palette"] = "dm:europalette",
        ["Bank"] = "m:bank_holz", ["Eistruhe"] = "m:bank_holz", ["Dose"] = "dm:dose_platt",
    };

    /// <summary>v16 nach dem Zustand: jede Klotz-Requisite auf dem Grundstück raus; wo es ein echtes Modell gibt, steht es an derselben Stelle.</summary>
    internal static void V16OhneKloetze(PoiBlocks.Plan p, Building b)
    {
        var lot = b.Lot.Size == Vector2.Zero ? b.Footprint.Grow(6f) : b.Lot.Grow(1f);
        var mid = b.Footprint.GetCenter();
        bool bank = false;
        void Tausch((Vector3 c, Vector3 s, string name, Mat m) q, bool litter)
        {
            if (!V16Tausch.TryGetValue(q.name, out var set)) return;
            if (set == "m:bank_holz") { if (bank) return; bank = true; }
            var at = new Vector3(q.c.X, q.c.Y - q.s.Y / 2, q.c.Z);
            Vector2 d = q.s.X >= q.s.Z ? new Vector2(0, MathF.Sign(at.Z - mid.Y) == 0 ? 1 : MathF.Sign(at.Z - mid.Y)) : new Vector2(MathF.Sign(at.X - mid.X) == 0 ? 1 : MathF.Sign(at.X - mid.X), 0);
            if (p.Deko.Any(o => o.set == set && new Vector2(o.pos.X - at.X, o.pos.Z - at.Z).Length() < 0.6f)) return;
            p.Deko.Add((at, d, set));
        }
        bool Klotz((Vector3 c, Vector3 s, string name, Mat m) q) => lot.HasPoint(new Vector2(q.c.X, q.c.Z)) && q.s.Y > 0.05f && V16Weg.Contains(q.name);
        foreach (var q in p.Props.Where(Klotz).ToList()) Tausch(q, false);
        foreach (var q in p.Litter.Where(q => Klotz(q) && q.s.Y > 0.05f).ToList()) Tausch(q, true);
        p.Props.RemoveAll(Klotz);
        // v17 (Lord t57u): sichtbar eckige Modelle tauschen – Ölfass (856 Dreiecke) und Stahlfass (362) gegen runde 2340-Dreieck-Fässer, weißer Kühlschrank gegen Getränkekühlregal
        for (int i = 0; i < p.Deko.Count; i++)
        {
            var d = p.Deko[i];
            string neu = d.set.StartsWith("fab:ws_oelfass") ? "dm:fass_rotweiss" : d.set == "dm:fass_stahl_alt" ? "dm:fass_rotweiss" : d.set == "m:kuehlschrank_alt" ? "fab:regal_drinks:h1.8" : null;
            if (neu != null) p.Deko[i] = (d.pos, d.outDir, neu);
        }
        p.Litter.RemoveAll(q => Klotz(q) && q.s.Y > 0.05f);
    }

    private static void V16Details(Bau g, Info info)
    {
        var p = g.P; var b = g.B; int F = b.DoorSide;
        int H = (int)MathF.Round(b.Height);
        // ---- Fassade: Klinkersockel (unterste Reihe) und Betongesims (oberste Wandreihe) statt kahler Putzfläche
        if (g.Wall != BMat.Ziegel)
            foreach (var key in p.Cells.Keys.ToList())
            {
                var c = p.Cells[key];
                if (c.Part is not (PoiBlocks.Part.Wand or PoiBlocks.Part.Ecke or PoiBlocks.Part.Fensterbank)) continue;
                if (key.Item2 == g.Yg) { c.Mat = BMat.Ziegel; p.Cells[key] = c; }
                else if (key.Item2 >= g.Yg + H - 1 && c.Part != PoiBlocks.Part.Fensterbank) { c.Mat = BMat.Blech; p.Cells[key] = c; }
            }

        bool Glatt((int x, int z) c, int y0, int rows)
        {
            for (int k = 0; k < rows; k++)
                if (!p.Cells.TryGetValue((c.x, y0 + k, c.z), out var w) || w.Part is not (PoiBlocks.Part.Wand or PoiBlocks.Part.Ecke) || w.Shape != BShape.Block) return false;
            return true;
        }
        bool Near(Vector3 q, float r) => p.Deko.Any(d => !d.set.StartsWith("farbe") && new Vector2(d.pos.X - q.X, d.pos.Z - q.Z).Length() < r)
            || p.Props.Any(pr => new Vector2(pr.c.X - q.X, pr.c.Z - q.Z).Length() < r + MathF.Max(pr.s.X, pr.s.Z) / 2);
        float Boden(float x, float z) => MathF.Max(g.W.Height(x, z), g.Yg - 0.12f);
        Vector2 Lang(int side) => AlongX(side) ? new Vector2(0, 1) : new Vector2(-1, 0);   // Modell +X entlang +u
        Vector3 C((int x, int z) c) => new(c.x + 0.5f, 0, c.z + 0.5f);

        // Läufe geschlossener Wand je Seite (ohne Ecken, ohne Öffnungen über 3 Zeilen)
        var laeufe = new List<(int side, int u0, int u1)>();
        for (int side = 0; side < 4; side++)
        {
            if (side == F) continue;
            int lo = Lo(g, side), hi = Hi(g, side), s0 = -1;
            for (int u = lo + 1; u <= hi; u++)
            {
                bool ok = u < hi && Glatt(WallCell(g, side, u), g.Yg, 3);
                if (ok && s0 < 0) s0 = u;
                if (!ok && s0 >= 0) { laeufe.Add((side, s0, u - 1)); s0 = -1; }
            }
        }
        int hinten = laeufe.Count > 0 ? laeufe.OrderByDescending(l => l.u1 - l.u0).First().side : (F + 2) % 4;   // längste geschlossene Wand (Rück- oder Seitenwand)
        var rueck = laeufe.Where(l => l.side == hinten).OrderByDescending(l => l.u1 - l.u0).FirstOrDefault();
        bool hatRueck = laeufe.Any(l => l.side == hinten) && rueck.u1 - rueck.u0 >= 2;

        if (hatRueck)
        {
            var o = OutV(hinten); var o3 = new Vector3(o.X, 0, o.Y); var ld = Lang(hinten);
            // Rohrleitung (Flanschrohre, Endkappen) auf 2,35 m an der Rückwand
            for (int u = rueck.u0; u <= rueck.u1; u++)
            {
                var at = C(WallCell(g, hinten, u)) + o3 * 0.77f; at.Y = g.Yg + 1.85f;
                string set = u == rueck.u0 || u == rueck.u1 ? "fab:ls_block_rohr_kappe:1:orig" : "fab:ls_block_rohr_flansch:1:orig";
                _ = set;   // v17 (Lord t57u): Rohrleitung an der Seitenwand ergab keinen Sinn – entfernt
            }
            // Lüftungskanal unter dem Gesims (3 Teile mit Endstücken)
            if (H >= 4 && rueck.u1 - rueck.u0 >= 4)
            {
                int m0 = (rueck.u0 + rueck.u1) / 2 - 1;
                for (int i = 0; i < 3; i++)
                {
                    var at = C(WallCell(g, hinten, m0 + i)) + o3 * 0.92f; at.Y = g.Yg + H - 1.25f;
                    _ = at;   // v17: Lüftungskanal an der Seitenwand entfernt (Lord t57u)
                }
            }
            // Hofgruppe vor der Rückwand: Palette, Kisten, Fässer, Gasflaschen, Reifen, Säcke (nichts vor Öffnungen – nur Läufe geschlossener Wand)
            string[] hof = { "dm:europalette", "dm:lattenkiste_zu", "dm:fass_rotweiss", "dm:fass_gruengrau", "fab:gasflasche", "dm:reifen_angelehnt", "dm:muellsack_prall", "dm:karton" };
            int hi2 = 0;
            for (int u = rueck.u0; u <= rueck.u1; u++)
            {
                var at = C(WallCell(g, hinten, u)) + o3 * 1.05f;
                if (Near(at, 0.75f)) continue;
                at.Y = Boden(at.X, at.Z);
                var set = hof[hi2 % hof.Length];
                p.Deko.Add((at, set == "dm:reifen_angelehnt" ? -o : o, set));
                if (set == "fab:gasflasche") p.Deko.Add((at + new Vector3(ld.X == 0 ? 0.35f : 0, 0, ld.X == 0 ? 0 : 0.35f), o, set));
                hi2++;
            }
            // Stacheldrahtrollen und Leitplanke am hinteren Hofrand
            for (int i = 0; i < 2; i++)
            {
                int u = i == 0 ? rueck.u0 : rueck.u1;
                var at = C(WallCell(g, hinten, u)) + o3 * 3.6f;
                if (Near(at, 0.9f)) continue; at.Y = Boden(at.X, at.Z);
                _ = at;   // v17: Stacheldrahtrollen mitten auf dem Asphalt entfernt (Lord t57u)
            }
            {
                int um = (rueck.u0 + rueck.u1) / 2;
                var a1 = C(WallCell(g, hinten, um)) + o3 * 3.4f; var a2 = C(WallCell(g, hinten, um + 1)) + o3 * 3.4f;
                if (!Near(a1, 0.8f) && !Near(a2, 0.8f))
                {
                    a1.Y = Boden(a1.X, a1.Z); a2.Y = Boden(a2.X, a2.Z);
                }
            }
        }

        // ---- Werbetafel (Billboard-Motiv der Marke) auf dem längsten geschlossenen Seitenstück, über dem Klinkersockel
        var seite = laeufe.Where(l => l.side != hinten).OrderByDescending(l => l.u1 - l.u0).FirstOrDefault();
        if (laeufe.Any(l => l.side != hinten) && seite.u1 - seite.u0 >= 3)
        {
            string motiv = info.Form switch { 1 => "bb_26_landtank_24h", 0 => "bb_27_zapfhaus_rasthof", _ => "bb_01_kolben_co" };
            float um = (seite.u0 + seite.u1) / 2f + 0.5f;
            var o = OutV(seite.side);
            var c0 = WallCell(g, seite.side, (int)MathF.Floor(um));
            var at = C(c0) + new Vector3(o.X, 0, o.Y) * 0.515f; at.Y = g.Yg + 1.05f;
            if (((seite.u1 - seite.u0) % 2) == 1) { var l = Lang(seite.side); var l3 = AlongX(seite.side) ? new Vector3(0.5f, 0, 0) : new Vector3(0, 0, 0.5f); at += l3; }
            p.Deko.Add((at, o, "fab:" + motiv + ":w3.4"));
        }

        // ---- Werkstatt: Ablaufrinne vor dem Tor (bündig im Boden), Kanaldeckel davor
        if (info.Form == 2)
        {
            var gate = g.Spec.Where(kv => kv.Key.side == F && kv.Value == Op.Tor).Select(kv => kv.Key.u).OrderBy(u => u).ToList();
            if (gate.Count > 0)
            {
                var o = OutV(F); var o3 = new Vector3(o.X, 0, o.Y); var ld = Lang(F);
                for (int u = gate[0] - 1; u <= gate[^1] + 1; u++)
                {
                    var at = C(WallCell(g, F, u)) + o3 * 1.0f; at.Y = g.Yg - 1.07f;
                    p.Deko.Add((at, ld, "fab:ls_block_ablaufrinne_gerade:1:orig"));
                }
                var kd = C(WallCell(g, F, gate[gate.Count / 2])) + o3 * 4.0f; kd.Y = Boden(kd.X, kd.Z) - 0.985f;
                p.Deko.Add((kd, ld, "fab:ls_block_kanaldeckel_rahmen:1:orig"));
            }
        }
    }
    /// <summary>v16 innen: Fluchtspuren im Laden (flache echte Modelle, Laufwege bleiben frei), Werkstatt Außenwand/Rückwand bestückt, Lager dichter.</summary>
    private static void V16Innen(Bau g, Info info)
    {
        if (g.Ruine) return;
        var b = g.B; var p = g.P; int F = b.DoorSide; bool low = info.BoxLow;
        int lo = Lo(g, F), hi = Hi(g, F), D = Depth(g, F), cut = info.Cut;
        int vLo = low ? cut + 1 : lo + 1, vHi = low ? hi - 1 : cut - 1, Wv = vHi - vLo + 1;
        (int x, int z) V(int t, int kk) => Inward(g, F, low ? vLo + t : vHi - t, kk);
        int sW = low ? cut - lo - 1 : hi - cut - 1;
        (int x, int z) Sd(int s, int kk) => Inward(g, F, low ? cut - 1 - s : cut + 1 + s, kk);
        (int x, int z) Df((int x, int z) a, (int x, int z) c) => (a.x - c.x, a.z - c.z);
        var Ds = Df(Sd(1, 1), Sd(0, 1)); var Dk = Df(V(0, 2), V(0, 1));
        Vector3 Ct((int x, int z) c, float y) => new(c.x + 0.5f, y, c.z + 0.5f);
        Vector3 D3((int x, int z) d) => new(d.x, 0, d.z);
        Vector2 V2((int x, int z) d) => new(d.x, d.z);
        bool Fr((int x, int z) c) => Free(g, c.x, c.z) && !g.Keep.Contains(c);
        int bid = (int)(MathF.Abs(b.Footprint.Position.X) * 7 + MathF.Abs(b.Footprint.Position.Y) * 13); var rr = new Random(bid * 31 + 16);
        // Laden: Fluchtspuren – flache Modelle (Dose platt, Zeitung offen, Karton platt), höchstens 5, nur auf freien Zellen abseits der Tür
        string[] flach = { "dm:dose_platt", "dm:zeitung_offen", "dm:karton_platt", "dm:dose_eingedrueckt", "dm:zeitung_offen" };
        int nf = 0;
        for (int t = 0; t < Wv && nf < 5; t++)
            for (int kk = 3; kk < D - 1 && nf < 5; kk++)
            {
                if ((t * 7 + kk * 3 + bid) % 4 != 0) continue;
                var c = V(t, kk); if (!Fr(c)) continue;
                p.Deko.Add((Ct(c, g.Yg + 0.006f) + new Vector3((float)rr.NextDouble() * 0.5f - 0.25f, 0, (float)rr.NextDouble() * 0.5f - 0.25f), new Vector2((float)rr.NextDouble() - 0.5f, 0.5f).Normalized(), flach[nf % flach.Length]));
                nf++;
            }
        if (info.Form == 2)
        {
            // Werkstatt: Außenwand (s = sW-1) und Rückwand (k = D-1) – Regale, Kanister, Reifen, Fässer, Kisten; Bühne ±2 Zellen und Torachse frei
            int kL = Math.Min(4, D - 4);
            string[] satz = { "fab:ws_regal:h2.0", "fab:reifenstapel:h1.0", "dm:fass_rotweiss", "fab:kanister", "dm:lattenkiste_zu", "fab:ws_oelfass" };
            float[] tiefe = { 0.5f, 0.75f, 0.6f, 0.35f, 0.6f, 0.6f };
            int i = 0;
            void Setze((int x, int z) c, (int x, int z) back)
            {
                int j = i % satz.Length;
                p.Deko.Add((Ct(c, g.Yg) + D3(back) * (0.5f - tiefe[j] / 2 - 0.02f), -V2(back), satz[j]));
                if (satz[j] == "fab:kanister") p.Deko.Add((Ct(c, g.Yg) + D3(back) * 0.3f + new Vector3(back.z, 0, -back.x) * 0.3f, -V2(back), "fab:kanister"));
                g.Used.Add(c); i++;
            }
            for (int kk = 1; kk < D; kk++)
            {
                if (Math.Abs(kk - kL) <= 2) continue;
                var c = Sd(sW - 1, kk); if (Fr(c)) Setze(c, Ds);
            }
            for (int s = 0; s < sW; s++) { var c = Sd(s, D - 1); if (Fr(c)) Setze(c, Dk); }
        }
        else if (sW >= 2)
        {
            // Lager: hintere Wand (k = D-5, vor der WC-Trennwand) mit Kisten und Kartons, Gang an der Schnittwand bleibt frei
            int wk = D - 4;
            // v17 (Lord t57u): WC mit echten Keramikfliesen – Wände bis 2 m cremeweiß gefliest (darüber heller Putz), Boden dunkle Sechseckfliesen
            int Hh = (int)MathF.Round(b.Height);
            void Platte(Vector3 pos, (int x, int z) n, int dy, string stoff, string farbe)
            {
                var size = n.x != 0 ? new Vector3(0.008f, 1f, 1f) : new Vector3(1f, 1f, 0.008f);
                p.Deko.Add((new Vector3(pos.X, g.Yg + dy + 0.5f, pos.Z), new Vector2(0, 1), FormattableString.Invariant($"farbe:{farbe}:0.90:{size.X:0.000}:{size.Y:0.000}:{size.Z:0.000}:bmat_{stoff}_7")));
            }
            bool WandDa((int x, int z) c, int dy) => p.Cells.TryGetValue((c.x, g.Yg + dy, c.z), out var w) && w.Part != PoiBlocks.Part.Fenster && w.Shape == BShape.Block;
            void Fliesen((int x, int z) innen, (int x, int z) n)
            {
                var wcell = (innen.x + n.x, innen.z + n.z);
                for (int dy = 0; dy < Hh; dy++)
                {
                    if (!WandDa(wcell, dy)) continue;
                    var pos = Ct(innen, 0) + D3(n) * 0.486f;
                    if (dy < 2) Platte(pos, n, dy, "FlieseWand", "1.000:1.000:1.000");
                    else Platte(pos, n, dy, "Putz", "2.000:2.000:2.000");
                }
            }
            for (int kk = wk + 1; kk < D; kk++) { Fliesen(Sd(0, kk), (-Ds.x, -Ds.z)); Fliesen(Sd(sW - 1, kk), Ds); }
            for (int s = 0; s < sW; s++) { Fliesen(Sd(s, D - 1), Dk); Fliesen(Sd(s, wk + 1), (-Dk.x, -Dk.z)); }
            {
                var a = Ct(Sd(0, wk + 1), 0); var e = Ct(Sd(sW - 1, D - 1), 0);
                float x0 = MathF.Min(a.X, e.X) - 0.5f, x1 = MathF.Max(a.X, e.X) + 0.5f, z0 = MathF.Min(a.Z, e.Z) - 0.5f, z1 = MathF.Max(a.Z, e.Z) + 0.5f;
                p.Deko.Add((new Vector3((x0 + x1) / 2, g.Yg + 0.0095f, (z0 + z1) / 2), new Vector2(0, 1), FormattableString.Invariant($"farbe:1.000:1.000:1.000:0.70:{x1 - x0:0.000}:0.004:{z1 - z0:0.000}:bmat_FlieseBoden_7")));
            }
            for (int s = 1; s < sW; s++)
            {
                var c = Sd(s, wk - 1); if (!Fr(c)) continue;
                p.Deko.Add((Ct(c, g.Yg) + D3(Dk) * 0.18f, -V2(Dk), "dm:lattenkiste_zu"));
                p.Deko.Add((Ct(c, g.Yg) + D3(Dk) * 0.18f + new Vector3(0, 0.62f, 0), -V2(Dk), "dm:karton"));
                g.Used.Add(c);
            }
        }
    }
}
