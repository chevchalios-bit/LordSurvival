using System;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.Gewerbe;

namespace LordSurvival.World;

/// <summary>Tankstelle v15 (Lord 12.12. t52u „mehr Details innen und außen“): nur fertige, texturierte Modelle (fab_ts, moebel_muster, deko),
/// alles an den Vollblockwänden (Fläche auf der Zellgrenze), nie vor Fenster/Türen (§12), Hebebühne und Tordurchfahrt bleiben frei.</summary>
internal static partial class Tankstelle
{
    private static void V15Details(Bau g, Info info)
    {
        if (g.Ruine) return;
        var b = g.B; var p = g.P; int F = b.DoorSide; bool low = info.BoxLow;
        int lo = Lo(g, F), hi = Hi(g, F), D = Depth(g, F), cut = info.Cut;
        int vLo = low ? cut + 1 : lo + 1, vHi = low ? hi - 1 : cut - 1;
        (int x, int z) V(int t, int kk) => Inward(g, F, low ? vLo + t : vHi - t, kk);
        int sW = low ? cut - lo - 1 : hi - cut - 1;
        (int x, int z) Sd(int s, int kk) => Inward(g, F, low ? cut - 1 - s : cut + 1 + s, kk);
        (int x, int z) Df((int x, int z) a, (int x, int z) c) => (a.x - c.x, a.z - c.z);
        (int x, int z) Ng((int x, int z) d) => (-d.x, -d.z);
        (int x, int z) Plus((int x, int z) a, (int x, int z) d) => (a.x + d.x, a.z + d.z);
        var Dt = Df(V(1, 1), V(0, 1)); var Dk = Df(V(0, 2), V(0, 1)); var Ds = Df(Sd(1, 1), Sd(0, 1));
        Vector3 Ct((int x, int z) c, float y) => new(c.x + 0.5f, y, c.z + 0.5f);
        Vector3 D3((int x, int z) d) => new(d.x, 0, d.z);
        Vector2 V2((int x, int z) d) => new(d.x, d.z);
        bool Fr((int x, int z) c) => Free(g, c.x, c.z) && !g.Keep.Contains(c);
        // Wandzelle durchgehend geschlossen (kein Fenster, keine Tür) über rows Zeilen
        bool Glatt((int x, int z) c, int rows)
        {
            for (int k = 0; k < rows; k++)
                if (!p.Cells.TryGetValue((c.x, g.Yg + k, c.z), out var w) || w.Part is not (PoiBlocks.Part.Wand or PoiBlocks.Part.Ecke or PoiBlocks.Part.Innenwand or PoiBlocks.Part.Fensterbank) || w.Shape != BShape.Block) return false;
            return true;
        }
        void FabWand((int x, int z) c, (int x, int z) back, string set, float depth, float y = 0f, float quer = 0f)
            => p.Deko.Add((Ct(c, g.Yg + y) + D3(back) * (0.5f - depth / 2 - 0.02f) + new Vector3(back.z, 0, -back.x) * quer, -V2(back), set));
        void Plakat((int x, int z) c, (int x, int z) back, float y) => p.Deko.Add((Ct(c, g.Yg + y) + D3(back) * 0.48f, -V2(back), "fab:plakat"));

        // ---- Verkaufsraum: Wand hinter der Theke (Schnittwand) mit Kühlschrank, Getränke-/Wandregal und Plakaten über 2 m
        {
            var back = Ng(Dt); int n = 0;
            for (int k = 3; k < D; k++)
            {
                var c = V(0, k); var wc = Plus(c, back);
                if (!Glatt(wc, 3)) continue;
                if (!Fr(c)) continue;
                bool ok = (n % 3) switch
                {
                    0 => ModelAtWall(g, "kuehlschrank_alt", c.x, c.z, back, 0.7f, true),
                    1 => ModelAtWall(g, "regal_2", c.x, c.z, back, 0.4f, true),
                    _ => false,
                };
                if (!ok && n % 3 == 2) { FabWand(c, back, "fab:regal_drinks:h1.8", 0.55f); g.Used.Add(c); ok = true; }
                if (ok) n++;
            }
        }

        if (info.Form == 2)
        {
            // ---- Werkstatt: bisher kahle Schnittwand – Regal, Ölfässer, Reifen, Kanister, Gasflasche, Plakate; Abstand ≥ 2 Zellen zur Bühne
            int kL = Math.Min(4, D - 4); var back = Ng(Ds);
            string[] satz = { "fab:ws_regal:h2.0", "fab:ws_oelfass", "fab:reifenstapel:h1.0", "fab:kanister", "dm:fass_stahl_alt", "fab:gasflasche" };
            float[] tiefe = { 0.5f, 0.6f, 0.75f, 0.35f, 0.6f, 0.3f };
            int i = 0;
            for (int k = 1; k < D; k++)
            {
                if (Math.Abs(k - kL) <= 2) continue;
                var c = Sd(0, k); var wc = Plus(c, back);
                if (!Glatt(wc, 3)) continue;
                if (!Fr(c)) continue;
                int j = i % satz.Length;
                FabWand(c, back, satz[j], tiefe[j]);
                if (satz[j] == "fab:kanister") FabWand(c, back, "fab:kanister", 0.35f, 0f, 0.3f);
                g.Used.Add(c); i++;
            }
        }
        else if (sW >= 2)
        {
            int wk = D - 4;
            // ---- Kunden-WC: Putzeimer und Besen in der Ecke an der Trennwand, Fußmatte hinter der Tür, Hinweisplakat an der Außenwand
            if (wk >= 2)
            {
                var c = Sd(0, wk + 1);
                if (Fr(c) && wk + 1 != D - 2)
                {
                    FabWand(c, Ng(Dk), "fab:eimer:h0.32", 0.32f, 0f, -0.2f);
                    FabWand(c, Ng(Dk), "fab:besen:h1.25", 0.12f, 0f, 0.25f);
                    g.Used.Add(c);
                }
            }
            // ---- Lager: an der Außenwand Fässer, Kanister und Kisten (die Schnittwandseite bleibt Gang zur Außentür)
            string[] lager = { "dm:fass_stahl_alt", "fab:kanister", "dm:lattenkiste_zu", "dm:fass_gruengrau", "dm:karton" };
            float[] lt = { 0.6f, 0.35f, 0.6f, 0.6f, 0.45f };
            int li = 0;
            for (int k = 3; k < Math.Max(3, wk); k++)
            {
                var c = Sd(sW - 1, k); var wc = Plus(c, Ds);
                if (!Fr(c) || !Glatt(wc, 1)) continue;
                int j = li % lager.Length;
                FabWand(c, Ds, lager[j], lt[j]);
                g.Used.Add(c); li++;
            }
        }

        // ---- Außen: Lüftungskanal auf dem Flachdach (neue Blöcke welle1: ls_block_lueftung_*), nicht über der Front
        if (info.Form != 1 && hi - lo >= 8)
        {
            int kk = Math.Max(2, D / 2);
            var dir = AlongX(F) ? new Vector2(0, 1) : new Vector2(1, 0);
            int u0 = lo + 2, u1 = Math.Min(hi - 2, lo + 6);
            for (int u = u0; u <= u1; u++)
            {
                var c = Inward(g, F, u, kk);
                string set = u == u0 || u == u1 ? "fab:ls_block_lueftung_ende" : "fab:ls_block_lueftung_gerade";
                var d = u == u1 ? -dir : dir;
                if (low == false && (u == u0 || u == u1)) d = u == u0 ? -dir : dir;
                p.Deko.Add((Ct(c, g.Top + 0.25f), d, set));
            }
        }

        // ---- Außen Werkstatt-Front: Reifenstapel und Ölfass 2 Zellen neben dem Tor an geschlossener Wand (Tor bleibt frei)
        if (info.Form == 2)
        {
            var gate = g.Spec.Where(kv => kv.Key.side == F && kv.Value == Op.Tor).Select(kv => kv.Key.u).OrderBy(u => u).ToList();
            if (gate.Count > 0)
            {
                var o = OutV(F); var ob = ((int)o.X, (int)o.Y);
                foreach (int u in new[] { gate[0] - 2, gate[^1] + 2 })
                {
                    if (u <= lo || u >= hi) continue;
                    var wc = WallCell(g, F, u);
                    if (!Glatt(wc, 3) || g.Spec.ContainsKey((F, u - 1)) && g.Spec[(F, u - 1)] != Op.Wand && g.Spec[(F, u - 1)] != Op.Tor) continue;
                    var at = Ct(wc, 0) + new Vector3(o.X, 0, o.Y) * 0.95f; at.Y = MathF.Max(g.W.Height(at.X, at.Z), g.Yg - 0.12f);
                    p.Deko.Add((at, o, "dm:reifenstapel_3"));
                    break;
                }
            }
        }
    }
}
