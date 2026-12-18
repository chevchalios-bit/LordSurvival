using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>
/// Dynamischer Wandbruch (Lord 15.12. 21:54–22:00, Master v19 04d, Nachtrag C): Determinismus, Fugen der echten Ziegeltextur,
/// kumulative Schläge, Durchbruch und Strahl durch das Loch (Kollision nach Lochform), Loch über Blockgrenzen, Schutt-Seite
/// (Schlag von innen ohne Durchbruch: nichts nach außen), Rechenzeit im Hintergrund, Spielstand (Einschläge wiederholen = gleiches Netz).
/// Einbindung: foreach (var (n, ok, d) in WandBruchTest.Run()) Check(n, ok, d);
/// </summary>
public static class WandBruchTest
{
    private static readonly BMat[] Mats = { BMat.Ziegel, BMat.Beton, BMat.Stahlbeton, BMat.Holz, BMat.Blech };

    /// <summary>Wand aus Vollblöcken: b × h Zellen, eine Zelle dick, Fläche bei z = 0 (vorn = −z), x ab x0.</summary>
    public static Structure Wand(BMat m, int b, int h, int dicke = 1, float x0 = -2f)
    {
        var st = new Structure(77, "Wandbruch", 5);
        int cube = Blocks.Find("cube"); if (cube < 0) cube = 0;
        for (int z = 0; z < dicke; z++)
            for (int y = 0; y < h; y++)
                for (int x = 0; x < b; x++)
                    st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (ushort)cube, Rot4 = 0, Mat = BaseBuilder.PieceMat(m), Block = (sbyte)m, C = new Vector3(x0 + x + 0.5f, y + 0.5f, z + 0.5f), S = Vector3.One, FloorY = 0, MaxHp = 1000f, Hp = 1000f });
        return st;
    }

    /// <summary>Einfacher Ring aus Würfeln (b × t Grundriss, h hoch), Mitte bei (0, 0, 0).</summary>
    public static Structure Haus(BMat m, int b, int t, int h)
    {
        var st = new Structure(78, "Verfall", 6);
        int cube = Blocks.Find("cube"); if (cube < 0) cube = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < b; x++)
                for (int z = 0; z < t; z++)
                {
                    if (x != 0 && x != b - 1 && z != 0 && z != t - 1) continue;
                    st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (ushort)cube, Rot4 = 0, Mat = BaseBuilder.PieceMat(m), Block = (sbyte)m, C = new Vector3(x - b * 0.5f + 0.5f, y + 0.5f, z - t * 0.5f + 0.5f), S = Vector3.One, FloorY = 0, MaxHp = 1000f, Hp = 1000f });
                }
        return st;
    }

    private static float Strahl(Structure st, Vector3 o, Vector3 d, float max)
    {
        float best = max;
        foreach (var p in st.Pieces)
        {
            if (!p.Alive) continue;
            if (p.BruchKollision != null)
            {
                var t = p.BruchKollision;
                for (int i = 0; i + 2 < t.Length; i += 3) { float h = Tri(o, d, t[i], t[i + 1], t[i + 2]); if (h >= 0 && h < best) best = h; }
            }
            else
            {
                var (mn, mx) = Structure.Bounds(p);
                float h = BoxHit(o, d, mn, mx); if (h >= 0 && h < best) best = h;
            }
        }
        return best;
    }
    private static float Tri(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c)
    {
        var e1 = b - a; var e2 = c - a; var pv = d.Cross(e2); float det = e1.Dot(pv);
        if (MathF.Abs(det) < 1e-9f) return -1; float inv = 1 / det; var tv = o - a; float u = tv.Dot(pv) * inv; if (u < 0 || u > 1) return -1;
        var qv = tv.Cross(e1); float v = d.Dot(qv) * inv; if (v < 0 || u + v > 1) return -1; float t = e2.Dot(qv) * inv; return t > 0 ? t : -1;
    }
    private static float BoxHit(Vector3 o, Vector3 d, Vector3 mn, Vector3 mx)
    {
        float t0 = 0, t1 = float.MaxValue;
        for (int a = 0; a < 3; a++)
        {
            float inv = MathF.Abs(d[a]) < 1e-9f ? float.MaxValue : 1f / d[a];
            float ta = (mn[a] - o[a]) * inv, tb = (mx[a] - o[a]) * inv;
            if (MathF.Abs(d[a]) < 1e-9f) { if (o[a] < mn[a] || o[a] > mx[a]) return -1; continue; }
            if (ta > tb) (ta, tb) = (tb, ta);
            t0 = MathF.Max(t0, ta); t1 = MathF.Min(t1, tb); if (t0 > t1) return -1;
        }
        return t0;
    }

    private static ulong NetzHash(Structure st)
    {
        var res = Structure.BuildArrays(st.Pieces, null);
        ulong h = 1469598103934665603UL;
        foreach (var key in res.Keys.OrderBy(k => k.g).ThenBy(k => k.m))
            foreach (var v in res[key].V) { h ^= (ulong)(int)MathF.Round(v.X * 1e4f) * 31 + (ulong)(int)MathF.Round(v.Y * 1e4f) * 131 + (ulong)(int)MathF.Round(v.Z * 1e4f) * 1031; h *= 1099511628211UL; }
        return h;
    }

    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var only = System.Environment.GetEnvironmentVariable("LS_TEST");
        if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains("WandBruchTest")) return res;
        var nur = System.Environment.GetEnvironmentVariable("LS_WB_NUR");   // Einzeltest beim Fehlersuchen: Teil des Namens
        void Try(string name, Func<(bool, string)> f)
        {
            if (!string.IsNullOrEmpty(nur) && !name.Contains(nur)) return;
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/") + " " + e.StackTrace?.Split('\n').FirstOrDefault()?.Trim().Replace("|", "/"))); }
        }
        WandBruch.Steine.LadenAusSpiel();
        var vorn = new Vector3(0, 0, 1);   // Flugrichtung +z: getroffen wird die Fläche z = 0

        Try("Wandbruch: gleicher Seed → gleiches Netz (Bauplan/Spielstand), Wiederholen aus Einschlagliste", () =>
        {
            var a = Wand(BMat.Ziegel, 4, 3); var b = Wand(BMat.Ziegel, 4, 3);
            foreach (var st in new[] { a, b })
            {
                st.EinschlagSofort(Einschlag.Dynamit(new Vector3(0.1f, 1.4f, 0), vorn, 11));
                st.EinschlagSofort(Einschlag.Zombie(new Vector3(-1.2f, 0.6f, 0), vorn, 12));
            }
            ulong ha = NetzHash(a), hb = NetzHash(b);
            // Spielstand: neue Wand, Einschläge aus der gespeicherten Liste (Speichern/Laden) wiederholen
            var c = Wand(BMat.Ziegel, 4, 3);
            foreach (var e in a.Einschlaege.Select(x => Einschlag.Laden(x.Speichern())).ToList()) c.EinschlagSofort(e, wiederholen: true);
            ulong hc = NetzHash(c);
            var d = Wand(BMat.Ziegel, 4, 3); d.EinschlagSofort(Einschlag.Dynamit(new Vector3(0.1f, 1.4f, 0), vorn, 99));
            ulong hd = NetzHash(d);
            return (ha == hb && ha == hc && hd != ha, $"Netz {ha:X16} / {hb:X16} / geladen {hc:X16}; anderer Seed {hd:X16}");
        });

        Try("Wandbruch Ziegel: herausgefallene Steine enden auf Fugen der Wandtextur (stein_id.png)", () =>
        {
            var e = Einschlag.Dynamit(new Vector3(0.3f, 1.3f, 0), vorn, 5);
            var st = Wand(BMat.Ziegel, 4, 3);
            var r = Structure.Berechne(e, Array.Empty<Einschlag>(), st.Pieces);
            var l = r.Zuweisung.First().loch;
            var steine = new List<(float s, float e)>();
            int kaesten = 0, aufFuge = 0, vorderlage = 0;
            float rh = WandBruch.Steine.ReiheH;
            foreach (var k in l.Krater)
            {
                if (!k.IsBox) continue;
                kaesten++;
                float zmin = k.C.Z - k.H.Z;
                if (zmin > 0.01f) continue;   // nur vorderste Lage (Ansichtsfläche)
                vorderlage++;
                int j = (int)MathF.Floor((k.C.Y) / rh);
                float s = k.C.X - k.H.X + 0.003f, en = k.C.X + k.H.X - 0.003f;
                WandBruch.Steine.InReihe(j, s - 0.5f, en + 0.5f, 0f, steine);
                bool sOk = steine.Any(q => MathF.Abs(q.s - s) < 0.004f), eOk = steine.Any(q => MathF.Abs(q.e - en) < 0.004f);
                if (sOk && eOk) aufFuge++;
            }
            return (WandBruch.Steine.AusKarte && vorderlage > 5 && aufFuge == vorderlage,
                $"Fugenkarte geladen: {WandBruch.Steine.AusKarte}, Kästen {kaesten}, Ansichtslage {vorderlage}, beide Enden auf Fuge {aufFuge}; Krater gesamt {l.KraterAnzahl}");
        });

        Try("Wandbruch: Zombieschläge wirken kumulativ (1 → 10 → 30 Schläge, Loch wächst)", () =>
        {
            var st = Wand(BMat.Ziegel, 3, 3, 1, -1.5f);
            var vol = new List<float>();
            float sum = 0; int n = 0;
            foreach (int ziel in new[] { 1, 10, 30 })
            {
                while (n < ziel) { var r = st.EinschlagSofort(Einschlag.Zombie(new Vector3(0.05f, 1.1f, 0), vorn, 100 + n)); sum += r.SchuttVolumen; n++; }
                vol.Add(sum);
            }
            return (vol[0] > 0 && vol[1] > vol[0] * 1.5f && vol[2] > vol[1], $"herausgenommen nach 1/10/30 Schlägen: {string.Join(" / ", vol.Select(v => (v * 1000).ToString("0.0") + " l"))}");
        });

        Try("Wandbruch: härter = mehr Sprengstoff: Dynamit bricht 1 m Holz/Ziegel/Blech durch, Beton/Stahlbeton halten (Widerstand aus MatHp), zweites Dynamit bricht Beton; Strahl geht durch das Loch", () =>
        {
            var info = new List<string>(); bool ok = true;
            foreach (var m in Mats)
            {
                var st = Wand(m, 4, 3);
                var r = st.EinschlagSofort(Einschlag.Dynamit(new Vector3(0f, 1.5f, 0), vorn, 21));
                Structure.BuildArrays(st.Pieces, null);
                float hit = Strahl(st, new Vector3(0f, 1.5f, -1f), vorn, 5f);
                bool durch = hit >= 4.99f;
                bool soll = m != BMat.Stahlbeton && m != BMat.Beton;
                if (r.Durch != soll || durch != soll) ok = false;
                info.Add($"{m}: Durchbruch {(r.Durch ? "ja" : "nein")}, Strahl {(durch ? "frei" : $"trifft bei {hit - 1f:0.00} m")}, Teile {r.Zuweisung.Count}, weg {r.Weg.Count}");
            }
            var b2 = Wand(BMat.Beton, 4, 3);
            b2.EinschlagSofort(Einschlag.Dynamit(new Vector3(0f, 1.5f, 0), vorn, 21));
            var r2 = b2.EinschlagSofort(Einschlag.Dynamit(new Vector3(0.05f, 1.45f, 0), vorn, 22));
            Structure.BuildArrays(b2.Pieces, null);
            bool frei2 = Strahl(b2, new Vector3(0f, 1.5f, -1f), vorn, 5f) >= 4.99f;
            if (!r2.Durch || !frei2) ok = false;
            var s2 = Wand(BMat.Stahlbeton, 4, 3);
            s2.EinschlagSofort(Einschlag.Dynamit(new Vector3(0f, 1.5f, 0), vorn, 21));
            var rs2 = s2.EinschlagSofort(Einschlag.Dynamit(new Vector3(0.05f, 1.45f, 0), vorn, 22));
            if (rs2.Durch) ok = false;   // Stahlbeton härter als Beton (Lord 22:19): 2× Dynamit reicht nicht
            float wB = WandBruch.WerteFuer(Fracture.Break.Beton).Widerstand, wS = WandBruch.WerteFuer(Fracture.Break.Stahlbeton).Widerstand;
            if (!(wS > wB)) ok = false;
            info.Add($"Stahlbeton 2× Dynamit: Durchbruch {(rs2.Durch ? "ja" : "nein")}; Widerstand Beton {wB:0.00} / Stahlbeton {wS:0.00}");
            info.Add($"Beton 2× Dynamit: Durchbruch {(r2.Durch ? "ja" : "nein")} (wirksam {r2.Wirksam:0}), Strahl {(frei2 ? "frei" : "zu")}");
            return (ok, string.Join("; ", info));
        });

        Try("Wandbruch: Loch läuft über Blockgrenzen (Treffer auf Fuge zweier Blöcke, beide offen, Strahl frei)", () =>
        {
            var st = Wand(BMat.Ziegel, 4, 3);
            var r = st.EinschlagSofort(Einschlag.Rakete(new Vector3(0f, 1.0f, 0), vorn, 31));   // genau auf der Ecke von 4 Blöcken
            Structure.BuildArrays(st.Pieces, null);
            int frei = 0; var pts = new[] { new Vector3(-0.15f, 0.85f, -1), new Vector3(0.15f, 0.85f, -1), new Vector3(-0.15f, 1.15f, -1), new Vector3(0.15f, 1.15f, -1) };
            foreach (var o in pts) if (Strahl(st, o, vorn, 5f) >= 4.99f) frei++;
            return (r.Zuweisung.Count >= 4 && frei == 4, $"Teile mit Loch {r.Zuweisung.Count}, freie Strahlen in den 4 Nachbarblöcken {frei}/4, Rechenzeit {r.Millisekunden:0} ms");
        });

        Try("Wandbruch: Schlag von innen ohne Durchbruch → Schutt nur innen; Dynamit mit Durchbruch → auch außen", () =>
        {
            // innen = +z-Seite: Schlag in Richtung −z trifft die Fläche z = 1
            var st = Wand(BMat.Ziegel, 3, 3, 1, -1.5f);
            var rs = new List<BruchErgebnis>();
            for (int i = 0; i < 6; i++) rs.Add(st.EinschlagSofort(Einschlag.Vorschlaghammer(new Vector3(0.1f, 1.2f, 1f), -vorn, 40 + i)));
            int innen = rs.Sum(r => r.Schutt.Count(s => s.Pos.Z > 1f)), aussen = rs.Sum(r => r.Schutt.Count(s => s.Pos.Z < 0f));
            bool durchInnen = rs.Any(r => r.Durch);
            var st2 = Wand(BMat.Ziegel, 4, 3);
            var rd = st2.EinschlagSofort(Einschlag.Dynamit(new Vector3(0f, 1.5f, 0), vorn, 50));
            int v = rd.Schutt.Count(s => s.Pos.Z < 0f), h = rd.Schutt.Count(s => s.Pos.Z > 1f);
            return (!durchInnen && innen > 0 && aussen == 0 && rd.Durch && h > 0 && v > 0 && rd.Schutt.Count <= Structure.SchuttMax,
                $"Hammer innen: Durchbruch {durchInnen}, Schutt innen {innen}, außen {aussen}; Dynamit: vorn {v}, hinten {h} (Obergrenze {Structure.SchuttMax}), {rd.SchuttVolumen * 1000:0} l");
        });

        Try("Wandbruch: Rechenzeit je Einschlag im Hintergrund (Rakete ≤ 250 ms, Zombieschlag ≤ 20 ms; Netz je Block ≤ 120 ms)", () =>
        {
            var st = Wand(BMat.Ziegel, 4, 3);
            var sw = Stopwatch.StartNew();
            var r = Structure.Berechne(Einschlag.Rakete(new Vector3(0f, 1.5f, 0), vorn, 61), Array.Empty<Einschlag>(), st.Pieces);
            double tR = sw.Elapsed.TotalMilliseconds;
            sw.Restart();
            var z = Structure.Berechne(Einschlag.Zombie(new Vector3(0f, 1.5f, 0), vorn, 62), Array.Empty<Einschlag>(), st.Pieces);
            double tZ = sw.Elapsed.TotalMilliseconds;
            st.EinschlagSofort(Einschlag.Rakete(new Vector3(0f, 1.5f, 0), vorn, 61));
            int bl = st.Pieces.Count(p => p.Loecher != null);
            // Netz dreimal bauen, schnellster Lauf zählt (Cloud-Rechner schwankt ±15 %, Code-QS: Zeiten als Bestwert/Median)
            sw.Restart();
            var arr = Structure.BuildArrays(st.Pieces, null);
            double tN = sw.Elapsed.TotalMilliseconds;
            for (int lauf = 0; lauf < 2; lauf++)   // Bestwert aus 3 Läufen (Cloud 16.12.: derselbe Stand 109–140 ms/Block)
            {
                foreach (var p in st.Pieces) p.LochCache = null;   // ohne Zwischenspeicher messen
                sw.Restart();
                Structure.BuildArrays(st.Pieces, null);
                tN = Math.Min(tN, sw.Elapsed.TotalMilliseconds);
            }
            int tris = arr.Where(kv => kv.Key.m < 1_000_000).Sum(kv => kv.Value.Count) / 3;
            double jeBlock = tN / Math.Max(1, bl);
            return (tR <= 250 && tZ <= 20 && jeBlock <= 120, $"Rakete {tR:0} ms ({r.Zuweisung.Count} Teile), Zombieschlag {tZ:0.0} ms, Netz {tN:0} ms für {bl} Blöcke mit Loch ({jeBlock:0} ms/Block), {tris} Dreiecke gesamt");
        });

        Try("Wandbruch: Lochnetz-Zwischenspeicher – zweiter Treffer woanders rechnet alte Lochblöcke nicht neu, Netz bitgleich zum Neubau", () =>
        {
            // prüft den Speicher allein: ohne Mehrkern-Vorrechnen (das füllt den Speicher neuer Lochblöcke vorab, dann zählten sie mit)
            bool par = Structure.LochParallel; Structure.LochParallel = false;
            try {
            var st = Wand(BMat.Ziegel, 10, 3);
            st.EinschlagSofort(Einschlag.Rakete(new Vector3(0f, 1.5f, 0), vorn, 71));
            Structure.BuildArrays(st.Pieces, null);
            int alt = st.Pieces.Count(p => p.Loecher != null && p.Alive);
            st.EinschlagSofort(Einschlag.Zombie(new Vector3(6.5f, 1.2f, 0), vorn, 72));
            int gesamt = st.Pieces.Count(p => p.Loecher != null);
            int t0 = Structure.LochCacheTreffer;
            var sw = Stopwatch.StartNew();
            var mit = Structure.BuildArrays(st.Pieces, null);
            double tMit = sw.Elapsed.TotalMilliseconds;
            int treffer = Structure.LochCacheTreffer - t0;
            ulong hMit = NetzHash(st);   // zweiter Lauf: alles aus dem Speicher
            foreach (var p in st.Pieces) p.LochCache = null;
            sw.Restart();
            Structure.BuildArrays(st.Pieces, null);
            double tOhne = sw.Elapsed.TotalMilliseconds;
            foreach (var p in st.Pieces) p.LochCache = null;
            ulong hOhne = NetzHash(st);
            // Nachbar fällt weg → Speicher dieses Lochblocks ungültig (Bruchflächen an der freien Seite)
            Structure.BuildArrays(st.Pieces, null);
            Piece lp = null, nb = null;
            foreach (var p in st.Pieces.Where(p => p.Loecher != null && p.Alive))
            {
                nb = st.Pieces.FirstOrDefault(q => q != p && q.Alive && q.Loecher == null && MathF.Abs(q.C.X - p.C.X) > 0.9f && MathF.Abs(q.C.X - p.C.X) < 1.1f && MathF.Abs(q.C.Y - p.C.Y) < 0.1f && MathF.Abs(q.C.Z - p.C.Z) < 0.1f);
                if (nb != null) { lp = p; break; }
            }
            if (lp == null) return (false, "kein Lochblock mit heilem Nachbarn gefunden");
            var vorher = lp.LochCache;
            nb.Hp = 0; nb.Alive = false;
            Structure.BuildArrays(st.Pieces, null);
            bool neu = !ReferenceEquals(vorher, lp.LochCache);
            return (treffer == alt && hMit == hOhne && tMit < tOhne * 0.6 && neu,
                $"Lochblöcke nach Rakete {alt}, nach Zombieschlag {gesamt}; aus dem Speicher {treffer}; Netz {tMit:0} ms statt {tOhne:0} ms ohne Speicher; Netz gleich {hMit == hOhne}; Nachbar weg → neu gerechnet {neu}");
            } finally { Structure.LochParallel = par; }
        });

        Try("Wandbruch: dünne Platten (Holz/Blech 4 cm) – heile Ränder bündig an der Blockgrenze, keine Fuge zwischen den Reihen", () =>
        {
            var info = new List<string>(); bool ok = true;
            foreach (var m in new[] { BMat.Holz, BMat.Blech })
            {
                var st = new Structure(79, "Fuge", 5);
                for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++)
                    st.Add(new Piece { Kind = PieceKind.Box, Mat = BaseBuilder.PieceMat(m), Block = (sbyte)m, C = new Vector3(-2 + x + 0.5f, y + 0.5f, 0.02f), S = new Vector3(1f, 1f, 0.04f), FloorY = 0, MaxHp = 1000f, Hp = 1000f });
                st.EinschlagSofort(Einschlag.Dynamit(new Vector3(0.1f, 1.45f, 0), vorn, 21));
                var sw = System.Diagnostics.Stopwatch.StartNew();
                Structure.BuildArrays(st.Pieces, null);
                double ms = sw.Elapsed.TotalMilliseconds;
                // je Lochblock und Seite: Abstand des äußersten Netzpunkts zur Blockgrenze. ≈ 0 = bündig, groß = Loch reicht bis dort; dazwischen = Fuge
                int bloecke = 0, fugen = 0; float schlimmst = 0;
                foreach (var p in st.Pieces.Where(p => p.Alive && p.LochCache != null))
                {
                    bloecke++;
                    float ymin = 9, ymax = -9, xmin = 9, xmax = -9;
                    foreach (var v in p.LochCache.V)
                    {
                        if (MathF.Abs(v.X - p.C.X) < 0.4f) { ymin = MathF.Min(ymin, v.Y); ymax = MathF.Max(ymax, v.Y); }
                        if (MathF.Abs(v.Y - p.C.Y) < 0.4f) { xmin = MathF.Min(xmin, v.X); xmax = MathF.Max(xmax, v.X); }
                    }
                    foreach (float g in new[] { ymin - p.C.Y + 0.5f, p.C.Y + 0.5f - ymax, xmin - p.C.X + 0.5f, p.C.X + 0.5f - xmax })
                        if (g > 0.004f && g < 0.05f) { fugen++; schlimmst = MathF.Max(schlimmst, g); }
                }
                if (bloecke == 0 || fugen > 0 || ms / bloecke > 120) ok = false;
                info.Add($"{m}: {bloecke} Lochblöcke, Seiten mit Fuge 0,4–5 cm: {fugen} (größte {schlimmst * 100:0.0} cm), Netz {ms / Math.Max(1, bloecke):0} ms/Block");
            }
            return (ok, string.Join("; ", info) + " (vorher Holz: alle Ränder 1,4–3,0 cm eingezogen)");
        });

        Try("Wandbruch Mehrkern A+B: Netze im Hintergrund vorbereitet, nur geänderte hochgeladen, Upload Netz für Netz über mehrere Bilder, Gruppe als Ganzes getauscht, Hauptfaden < 64 KB je Bild", () =>
        {
            // drei Wände in drei 96-m-Gruppen eines Baus, je eine Rakete
            var st = new Structure(80, "Mehrkern", 5);
            int cube = Blocks.Find("cube"); if (cube < 0) cube = 0;
            foreach (float x0 in new[] { 2f, 102f, 202f })
                for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++)
                    st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (ushort)cube, Mat = BaseBuilder.PieceMat(BMat.Ziegel), Block = (sbyte)BMat.Ziegel, C = new Vector3(x0 + x + 0.5f, y + 0.5f, 0.5f), S = Vector3.One, FloorY = 0, MaxHp = 1000f, Hp = 1000f });
            // ein vierter, unberührter Block in Gruppe 0 mit anderem Baustoff: sein Netz darf nicht neu hochgeladen werden
            st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (ushort)cube, Mat = BaseBuilder.PieceMat(BMat.Beton), Block = (sbyte)BMat.Beton, C = new Vector3(10.5f, 0.5f, 0.5f), S = Vector3.One, FloorY = 0, MaxHp = 1000f, Hp = 1000f });
            var root = st.Instantiate();
            int n0 = Structure.UploadNetze, s0 = Structure.UploadGespart;
            foreach (float x0 in new[] { 2f, 102f, 202f }) st.Einschlag(Einschlag.Rakete(new Vector3(x0 + 2f, 1.5f, 0), vorn, 41));
            int polls = 0, mitUpload = 0; double maxMs = 0, summe = 0; long maxB = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (st.Busy && sw.Elapsed.TotalSeconds < 120)
            {
                long a = GC.GetAllocatedBytesForCurrentThread(); var t = System.Diagnostics.Stopwatch.GetTimestamp();
                bool up = st.Poll();
                double ms = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds; long b = GC.GetAllocatedBytesForCurrentThread() - a;
                polls++; if (up) { mitUpload++; maxMs = Math.Max(maxMs, ms); maxB = Math.Max(maxB, b); summe += ms; }
                else System.Threading.Thread.Sleep(2);
            }
            int hoch = Structure.UploadNetze - n0, gespart = Structure.UploadGespart - s0;
            // ohne Änderung neu aufbauen: nichts darf hochgeladen werden
            int n1 = Structure.UploadNetze; st.RequestRebuild();
            while (st.Busy && sw.Elapsed.TotalSeconds < 180) { if (!st.Poll()) System.Threading.Thread.Sleep(2); }
            int leer = Structure.UploadNetze - n1;
            int loecher = st.Pieces.Count(p => p.Loecher != null);
            root.Free();
            bool ok = !st.Busy && loecher >= 6 && mitUpload >= 3 && gespart >= 1 && leer == 0 && maxB < 64 * 1024;   // Zeit je Bild nur gemeldet (Cloud/Debug, PC-Messung beim Leistungsprüfer)
            return (ok, $"Lochblöcke {loecher}; Poll mit Upload {mitUpload} (Gruppen verteilt), Netze hochgeladen {hoch}, gleich geblieben {gespart}; Neuaufbau ohne Änderung lädt {leer} Netze; " +
                        $"Hauptfaden je Bild max {maxMs:0.0} ms / {maxB / 1024} KB, gesamt {summe:0.0} ms (Cloud, Debug)");
        });

        Try("Wandbruch Mehrkern C: Lochnetze parallel vorgerechnet – bit-gleich zum Einzelkern-Weg, schneller", () =>
        {
            ulong Summe(Dictionary<(int g, int m), MeshBuilder> r)
            {
                ulong h = 1469598103934665603UL;
                foreach (var k in r.Keys.OrderBy(k => k.g).ThenBy(k => k.m)) { var b = r[k]; if (b.Count == 0) continue; b.Vorbereiten(); h = (h ^ b.Pruefsumme ^ (ulong)(k.g * 1000003 + k.m)) * 1099511628211UL; }
                return h;
            }
            var info = new List<string>(); bool ok = true;
            foreach (var m in new[] { BMat.Ziegel, BMat.Beton, BMat.Holz })
            {
                Structure Bau()
                {
                    var st = Haus(m, 12, 8, 4);
                    var rng = new Random(9);
                    for (int k = 0; k < 4; k++) st.EinschlagSofort(Einschlag.Rakete(new Vector3(-5f + rng.Next(10), 1.5f + rng.Next(2), -4f), vorn, 700 + k));
                    return st;
                }
                var a = Bau(); var b = Bau();
                Structure.LochParallel = false;
                var sw = System.Diagnostics.Stopwatch.StartNew(); var ra = Structure.BuildArrays(a.Pieces.ToArray(), null); double ta = sw.Elapsed.TotalMilliseconds;
                Structure.LochParallel = true;
                sw.Restart(); var rb = Structure.BuildArrays(b.Pieces.ToArray(), null); double tb = sw.Elapsed.TotalMilliseconds;
                ulong ha = Summe(ra), hb = Summe(rb);
                int lb = b.Pieces.Count(p => p.Loecher != null);
                if (ha != hb || lb < 4) ok = false;
                info.Add($"{m}: {lb} Lochblöcke, einkernig {ta:0} ms, parallel {tb:0} ms (×{ta / Math.Max(1, tb):0.0}), Netz {ha:X16} / {hb:X16}");
            }
            return (ok, string.Join("; ", info) + $"; {System.Environment.ProcessorCount} Kerne (Cloud), Fäden ≤ Kerne − 1");
        });

        Try("Wandbruch: Netz-Wiederverwendung – unveränderte Schlüssel nicht neu gebaut, Prüfsummen gleich dem vollen Neubau, ≤ 80 MB Belegung je Rakete", () =>
        {
            var info = new List<string>(); bool ok = true;
            // zwei gleiche Häuser, gleiche Raketen: eins baut mit Wiederverwendung, eins voll (jedes mit eigenem Lochnetz-Speicher)
            var gcAlt = System.Runtime.GCSettings.LatencyMode; System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;   // wie im Spiel (Main.cs)
            var st = Haus(BMat.Ziegel, 30, 20, 8); var st2 = Haus(BMat.Ziegel, 30, 20, 8);
            var vorher = new Dictionary<(int g, int m), (ulong sig, ulong pruef, int zahl)>();
            Structure.BuildArrays(st.Pieces.ToArray(), null, vorher);
            Structure.BuildArrays(st2.Pieces.ToArray(), null);
            long sumMit = 0, sumOhne = 0, maxMit = 0; int wieder = 0, gesamt = 0;
            for (int k = 0; k < 4; k++)
            {
                st.EinschlagSofort(Einschlag.Rakete(new Vector3(-10f + 6 * k, 3.5f, -10f), vorn, 50 + k));
                st2.EinschlagSofort(Einschlag.Rakete(new Vector3(-10f + 6 * k, 3.5f, -10f), vorn, 50 + k));
                long g0 = GC.GetTotalAllocatedBytes(true); var p0 = GC.GetTotalPauseDuration(); int c0 = GC.CollectionCount(0), c1 = GC.CollectionCount(1), c2 = GC.CollectionCount(2);
                var mit = Structure.BuildArrays(st.Pieces.ToArray(), null, vorher);
                foreach (var (kb, bb) in mit) { bb.Vorbereiten(); if (kb.m != -1) bb.Abgeben(); }
                long g1 = GC.GetTotalAllocatedBytes(true);
                info.Add($"GC-Pause {(GC.GetTotalPauseDuration() - p0).TotalMilliseconds:0.0} ms, Läufe {GC.CollectionCount(0) - c0}/{GC.CollectionCount(1) - c1}/{GC.CollectionCount(2) - c2}");
                var voll = Structure.BuildArrays(st2.Pieces.ToArray(), null);
                foreach (var bb in voll.Values) bb.Vorbereiten();
                long g2 = GC.GetTotalAllocatedBytes(true);
                sumMit += g1 - g0; sumOhne += g2 - g1; maxMit = Math.Max(maxMit, g1 - g0);
                int w = mit.Values.Count(bb => bb.NurSumme), falsch = 0;
                foreach (var (key, bb) in voll)
                {
                    if (bb.Count == 0) continue;
                    if (!mit.TryGetValue(key, out var m2) || m2.Pruefsumme != bb.Pruefsumme || m2.Count != bb.Count) falsch++;
                }
                if (mit.Count(kv => kv.Value.Count > 0) != voll.Count(kv => kv.Value.Count > 0)) falsch++;
                wieder += w; gesamt += mit.Count;
                if (falsch > 0) ok = false;
                var neuGebaut = string.Join(" ", mit.Where(kv => !kv.Value.NurSumme && kv.Value.Count > 0).Select(kv => $"{kv.Key.m}:{kv.Value.Count / 3}"));
                info.Add($"Rakete {k}: Vorrat-Treffer {MeshBuilder.VorratTreffer}, {w}/{mit.Count} Netze wiederverwendet, abweichend {falsch}, {(g1 - g0) / 1048576.0:0} MB statt {(g2 - g1) / 1048576.0:0} MB (neu gebaut Schlüssel:Dreiecke {neuGebaut})");
            }
            System.Runtime.GCSettings.LatencyMode = gcAlt;
            // Grenze 80 MB je Rakete samt Vorbereiten (vorher 156–279 MB, Leistungsprüfer 18.12.: GC-Pausen)
            if (wieder == 0 || sumMit >= sumOhne || maxMit > 80L << 20) ok = false;
            return (ok, string.Join("; ", info));
        });

        Try("Wandbruch: Lochkollision auf eigenen kleinen Körpern (großer Körper unverändert), Treffer findet das Teil, Abriss räumt auf", () =>
        {
            var info = new List<string>(); bool ok = true;
            if (Structure.Mats == null) Structure.InitMaterials();
            foreach (var m in new[] { BMat.Ziegel, BMat.Holz })
            {
                Structure st;
                if (m == BMat.Holz)
                {
                    st = new Structure(79, "Dünnwand", 5);
                    for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++)
                        st.Add(new Piece { Kind = PieceKind.Box, Mat = BaseBuilder.PieceMat(m), Block = (sbyte)m, C = new Vector3(-2 + x + 0.5f, y + 0.5f, 0.02f), S = new Vector3(1f, 1f, 0.04f), FloorY = 0, MaxHp = 1000f, Hp = 1000f });
                }
                else st = Wand(m, 8, 4);   // breit genug, dass heile Blöcke im Abschnitt bleiben
                var root = st.Instantiate();
                int ownerVor = st.PieceShapeCount;
                st.EinschlagSofort(Einschlag.Rakete(new Vector3(0f, 1.5f, -0.01f), vorn, 81));
                st.RebuildNow();
                var loch = st.Pieces.Where(p => p.Alive && p.LochKoerper != null).ToList();
                int ownerNach = st.PieceShapeCount;
                int treffer = 0;
                foreach (var p in loch)
                {
                    var hit = new Godot.Collections.Dictionary { ["collider"] = p.LochKoerper, ["shape"] = 0 };
                    if (st.PieceFromHit(hit) == p.Id && st.Gehoert(p.LochKoerper)) treffer++;
                }
                bool ohneForm = loch.All(p => p.ShapeOwner == Piece.NoShape);
                // Abschnitte (geformte Blöcke) liegen auf eigenen Körpern, Treffer über face_index
                int chunkTreffer = -1, abschnitte = 0;
                foreach (var abschnitt in root.GetChildren().OfType<StaticBody3D>().Where(k => k.HasMeta("chunk")))
                { abschnitte++; chunkTreffer = Math.Max(chunkTreffer, st.PieceFromHit(new Godot.Collections.Dictionary { ["collider"] = abschnitt, ["shape"] = 0, ["face_index"] = 0 })); }
                int ohneLoch = st.Pieces.Count(p => p.Alive && p.Loecher == null);
                bool fremd = !st.Gehoert(new StaticBody3D());
                var erstes = loch.FirstOrDefault();
                bool weg = false;
                if (erstes != null) { st.Kill(erstes.Id); weg = erstes.LochKoerper == null; }
                bool g = loch.Count > 0 && treffer == loch.Count && ohneForm && fremd && weg && (m == BMat.Holz ? ownerNach == ohneLoch : ownerNach == ownerVor && chunkTreffer >= 0);
                if (!g) ok = false;
                info.Add($"{m}: Abschnitt-Körper {abschnitte}, ohne Loch {ohneLoch}; {loch.Count} Lochkörper, Treffer {treffer}, Formen am großen Körper {ownerVor} → {ownerNach}, Abschnitt-Treffer Teil {chunkTreffer}, Abriss räumt auf {weg}");
                root.Free();
            }
            return (ok, string.Join("; ", info));
        });

        Try("Wandbruch Runde 5: Vorrat nimmt verworfene Baukästen samt UV2/CUSTOM0 zurück, Haufen ohne Änderung nicht neu vernetzt, neue Haufen und Lochkollisionen über mehrere Bilder", () =>
        {
            var info = new List<string>(); bool ok = true;
            if (Structure.Mats == null) Structure.InitMaterials();
            // (a) Baukasten mit UV2 und CUSTOM0 abgeben → der nächste gleich große füllt alle Kanäle ohne neue Listen
            void Fuellen(MeshBuilder mb, int n)
            {
                var u2 = mb.U2Holen(); var c0 = mb.C0Holen();
                for (int i = 0; i < n; i++) { mb.V.Add(new Vector3(i, 0, 0)); mb.N.Add(Vector3.Up); mb.C.Add(Colors.White); u2.Add(Vector2.One); c0.Add(1); c0.Add(2); c0.Add(3); c0.Add(4); }
            }
            var a = MeshBuilder.AusVorrat(6000); Fuellen(a, 6000); a.Vorbereiten(); a.Abgeben();
            int t0 = MeshBuilder.VorratTreffer;
            long m0 = GC.GetAllocatedBytesForCurrentThread();
            var b = MeshBuilder.AusVorrat(5000); Fuellen(b, 5000);
            long belegt = GC.GetAllocatedBytesForCurrentThread() - m0;
            bool treffer = MeshBuilder.VorratTreffer > t0;
            info.Add($"Abgeben → nächster Baukasten aus Vorrat {treffer}, Belegung beim Füllen {belegt / 1024} KB (ohne Vorrat ~{5000L * 52 / 1024} KB)");
            if (!treffer || belegt > 16 * 1024) ok = false;
            // (b) verworfen (Platzhalter statt Netz): Listen gehen trotzdem zurück
            b.Verwerfen();
            int t1 = MeshBuilder.VorratTreffer;
            var c = MeshBuilder.AusVorrat(5000);
            bool zurueck = MeshBuilder.VorratTreffer > t1 && c.V.Capacity >= 5000 && c.Count == 0;
            info.Add($"verworfen zurück im Vorrat {zurueck}");
            if (!zurueck) ok = false;
            c.Verwerfen();
            // (c) Schutthaufen: unveränderte behalten Netz und Knoten, gewachsene/neue werden vernetzt
            var ws = new WandSchutt();
            var st = Wand(BMat.Ziegel, 4, 3);
            var aus = new Vector3(0, 0, 1);
            var h1 = new SchuttHaufen(new Vector3(0, 0, 0), aus, 0.2f, 0.4f, Fracture.Break.Ziegel, 3, 5, true);
            var h2 = new SchuttHaufen(new Vector3(0.1f, 0, 0), aus, 0.1f, 0.4f, Fracture.Break.Ziegel, 3, 6, true);
            st.Haufen.Add(h1);
            ws.HaufenZeigen(st); ws.HaufenAbarbeiten(0); int n1 = ws.HaufenNeuGebaut, k1 = ws.GetChildCount();
            ws.HaufenZeigen(st); ws.HaufenAbarbeiten(0); int n2 = ws.HaufenNeuGebaut;
            st.Haufen[0] = h1.Mit(h2); ws.HaufenZeigen(st); ws.HaufenAbarbeiten(0); int n3 = ws.HaufenNeuGebaut;
            st.Haufen.Add(new SchuttHaufen(new Vector3(3f, 0, 0), aus, 0.2f, 0.4f, Fracture.Break.Ziegel, 3, 7, true)); ws.HaufenZeigen(st); ws.HaufenAbarbeiten(0); int n4 = ws.HaufenNeuGebaut;
            info.Add($"Haufen vernetzt: erst {n1}, gleich {n2 - n1}, gewachsen {n3 - n2}, zweiter dazu {n4 - n3}; identisch {h1.Identisch(h1)}, nach Wachsen {h1.Identisch(h1.Mit(h2))}");
            if (n1 != 1 || k1 != 1 || n2 != n1 || n3 != n2 + 1 || n4 != n3 + 1 || !h1.Identisch(h1) || h1.Identisch(h1.Mit(h2))) ok = false;
            ws.Free();
            // (d) Haufen mit Budget: einer je Bild, Rest bleibt offen
            var ws2 = new WandSchutt(); var st3 = Wand(BMat.Ziegel, 4, 3);
            for (int i = 0; i < 3; i++) st3.Haufen.Add(new SchuttHaufen(new Vector3(2f * i, 0, 0), aus, 0.2f, 0.4f, Fracture.Break.Ziegel, 3, 20 + i, true));
            ws2.HaufenZeigen(st3);
            bool offen1 = ws2.HaufenAbarbeiten(1e-6); int b1 = ws2.HaufenNeuGebaut;
            while (ws2.HaufenAbarbeiten(1e-6)) { }
            info.Add($"Haufen mit Budget: erstes Bild {b1} von 3, Rest offen {offen1}, am Ende {ws2.HaufenNeuGebaut}");
            if (b1 != 1 || !offen1 || ws2.HaufenNeuGebaut != 3) ok = false;
            ws2.Free();
            // (e) Lochkollisionen über mehrere Bilder: Neuaufbau über Poll mit winzigem Budget, am Ende hat jedes Lochteil seinen Körper
            double budgetAlt = Structure.KollisionBudgetMs; Structure.KollisionBudgetMs = 1e-6;
            var st4 = Wand(BMat.Ziegel, 8, 4); var root4 = st4.Instantiate();
            st4.EinschlagSofort(Einschlag.Rakete(new Vector3(0f, 1.5f, -0.01f), vorn, 82));
            st4.RequestRebuild();
            var uhr = System.Diagnostics.Stopwatch.StartNew();
            while (st4.Busy && uhr.Elapsed.TotalSeconds < 60) { st4.Poll(); System.Threading.Thread.Sleep(1); }
            Structure.KollisionBudgetMs = budgetAlt;
            int lochTeile = st4.Pieces.Count(p => p.Alive && p.Loecher != null && p.BruchKollision != null && p.BruchKollision.Length >= 3);
            int mitKoerper = st4.Pieces.Count(p => p.Alive && p.Loecher != null && p.LochKoerper != null);
            info.Add($"Lochkollision verteilt: {lochTeile} Lochteile, mit Körper {mitKoerper}, Kollisionsschritte {st4.KollisionSchritte}, fertig {!st4.Busy}");
            if (st4.Busy || lochTeile < 2 || mitKoerper != lochTeile || st4.KollisionSchritte < lochTeile / 2) ok = false;   // einige Teile hatten schon ihre Form (gleicher Zwischenspeicher)
            root4.Free();
            return (ok, string.Join("; ", info));
        });

        Try("Messhilfe LS_MESS_ALLOC: Belegung nach Typ (Stichproben der Laufzeit, auch große Felder)", () =>
        {
            LordSurvival.Core.BelegungNachTyp.Start();
            var halte = new List<float[]>();
            for (int i = 0; i < 40; i++) halte.Add(new float[100_000]);   // 40 × 400 KB im LOH
            System.Threading.Thread.Sleep(200);   // Ereignisse kommen verzögert
            string b = LordSurvival.Core.BelegungNachTyp.I.Bericht(40);
            bool ok = b.Contains("LOH System.Single[]") && halte.Count == 40;
            return (ok, b.Split('\n').FirstOrDefault(l => l.Contains("LOH System.Single[]"))?.Trim() ?? "kein Eintrag");
        });

        Try("Wandbruch: Lochblock-LOD – fernes Netz je 8-m-Zelle, deutlich weniger Dreiecke, Form ≤ 2 cm vom nahen, Kollision aus dem Fern-Netz", () =>
        {
            var info = new List<string>(); bool ok = true;
            foreach (var m in Mats)
            {
                var st = Wand(m, 4, 3);
                st.EinschlagSofort(Einschlag.Rakete(new Vector3(0f, 1.5f, 0), vorn, 81));
                var arr = Structure.BuildArrays(st.Pieces, null);
                var nah = arr.Where(kv => kv.Key.m >= 100_000 && kv.Key.m < 1_000_000).SelectMany(kv => kv.Value.V).ToList();
                var fern = arr.Where(kv => kv.Key.m >= 1_000_000).SelectMany(kv => kv.Value.V).ToList();
                int tn = nah.Count / 3, tf = fern.Count / 3;
                // Stichprobe: Mittelpunkte ferner Dreiecke liegen nah am nahen Netz
                float maxD = 0; var rng = new Random(5);
                for (int k = 0; k < 200 && tf > 0; k++)
                {
                    int i = rng.Next(tf) * 3; var q = (fern[i] + fern[i + 1] + fern[i + 2]) / 3f;
                    float d = float.MaxValue;
                    for (int j = 0; j + 2 < nah.Count; j += 3) { var mn = nah[j].Min(nah[j + 1]).Min(nah[j + 2]) - Vector3.One * 0.05f; var mx = nah[j].Max(nah[j + 1]).Max(nah[j + 2]) + Vector3.One * 0.05f; if (q.X < mn.X || q.Y < mn.Y || q.Z < mn.Z || q.X > mx.X || q.Y > mx.Y || q.Z > mx.Z) continue; float dd = Fracture.TriDist(q, nah[j], nah[j + 1], nah[j + 2]); if (dd >= 0) d = MathF.Min(d, dd); }
                    maxD = MathF.Max(maxD, d);
                }
                float anteil = tn > 0 ? (float)tf / tn : 1f;
                int tk = st.Pieces.Where(p => p.Alive && p.BruchKollision != null).Sum(p => p.BruchKollision.Length) / 3;   // Kollision aus dem Fern-Netz
                if (tn == 0 || tf == 0 || anteil > 0.75f || maxD > 0.02f || tk == 0 || tk > tf) ok = false;
                info.Add($"{m}: nah {tn}, fern {tf} ({anteil * 100:0} %), Kollision {tk}, Abstand max {maxD * 100:0.0} cm");
            }
            return (ok, string.Join("; ", info) + $"; Umschalten ab {Structure.LochLod} m (Zellmitte)");
        });

        Try("Wandbruch: Verfallsstufen – Stufe 1 Schlagspuren außen, Stufe 2 Löcher + Haufen, gleicher Seed gleiches Bild, Spielstand-Wiederholung gleich", () =>
        {
            var info = new List<string>(); bool ok = true;
            foreach (var m in new[] { BMat.Ziegel, BMat.Beton })
            {
                var a = Haus(m, 10, 8, 3);
                int n1 = a.Verfallen(1, 5);
                int innen = a.Einschlaege.Count(e => new Vector3(e.Punkt.X, 0, e.Punkt.Z).Dot(new Vector3(-e.Richtung.X, 0, -e.Richtung.Z)) <= 0);
                int loch1 = a.Pieces.Count(p => p.Loecher != null), durch1 = 0;
                var b = Haus(m, 10, 8, 3); int n2 = b.Verfallen(2, 5);
                int loch2 = b.Pieces.Count(p => p.Loecher != null), weg2 = b.Pieces.Count(p => !p.Alive);
                var c = Haus(m, 10, 8, 3); c.Verfallen(2, 5);
                ulong hb = NetzHash(b), hc = NetzHash(c);
                var d = Haus(m, 10, 8, 3); d.Verfallen(2, 6);
                ulong hd = NetzHash(d);
                // Spielstand: Liste sichern, zurücksetzen, wiederholen → gleiches Netz
                var liste = b.Einschlaege.ToList();
                b.WandBruchZuruecksetzen();
                bool leer = b.Einschlaege.Count == 0 && b.Haufen.Count == 0 && b.Pieces.All(p => p.Loecher == null);
                foreach (var e in liste) b.EinschlagSofort(e, wiederholen: true);
                ulong hr = NetzHash(b);
                if (n1 == 0 || loch1 == 0 || innen > 0 || n2 <= n1 || loch2 <= loch1 || hb != hc || hb == hd || !leer || hr != hb || c.Haufen.Count == 0) ok = false;
                info.Add($"{m}: Stufe 1 {n1} Einschläge, {loch1} Teile mit Spuren, von innen {innen}; Stufe 2 {n2} Einschläge, {loch2} Teile, {weg2} weg, Haufen {c.Haufen.Count}; gleicher Seed {(hb == hc ? "gleich" : "VERSCHIEDEN")}, anderer Seed {(hb == hd ? "GLEICH" : "verschieden")}; Zurücksetzen leer {leer}, Wiederholung gleich {hr == hb}");
            }
            return (ok, string.Join("; ", info));
        });

        Try("Wandbruch: Durchschuss je Material (Gewehr durch Holz 25 cm ja, Ziegel 25 cm nein, Blech 2 mm ja)", () =>
        {
            float holz = WandBruch.Durchschlag(Fracture.Break.Holz, 0.25f, 4f), ziegel = WandBruch.Durchschlag(Fracture.Break.Ziegel, 0.25f, 4f), blech = WandBruch.Durchschlag(Fracture.Break.Metall, 0.002f, 4f);
            return (holz > 0 && ziegel == 0 && blech > 0, $"Restenergie Holz {holz:0.00}, Ziegel {ziegel:0.00}, Blech {blech:0.00}");
        });

        Try("Wandbruch: Haufen-Ausläufer frei liegend (ganzer Kegel), Wandhaufen angelehnt; Spielstand behält die Kennung", () =>
        {
            var aus = new Vector3(0, 0, -1);
            var wand = new SchuttHaufen(Vector3.Zero, aus, 0.2f, 0.4f, Fracture.Break.Ziegel, 3, 5, true);
            var frei = new SchuttHaufen(Vector3.Zero, aus, 0.2f, 0.25f, Fracture.Break.Ziegel, 3, 5, false, frei: true);
            float hinterWand = wand.HoeheBei(-aus * wand.Weite * 0.5f), hinterFrei = frei.HoeheBei(-aus * frei.Weite * 0.5f);
            var geladen = SchuttHaufen.Laden(frei.Speichern());
            var alt = SchuttHaufen.Laden(wand.Speichern()[..12]);   // Spielstand ohne 13. Wert
            // Volumen numerisch: Höhe über dem Raster (ohne Höcker grob), ±35 %
            float vol = 0, h = 0.02f;
            for (float x = -2f; x < 2f; x += h) for (float z = -2f; z < 2f; z += h) { float y = frei.HoeheBei(new Vector3(x, 0, z)); if (y > 0) vol += y * h * h; }
            bool ok = hinterWand < 0 && hinterFrei > 0 && geladen.Frei && !alt.Frei && !wand.Gleich(frei) && MathF.Abs(vol / 0.2f - 1f) < 0.35f;
            return (ok, $"hinter der Wandlinie: Wandhaufen {hinterWand:0.00}, frei {hinterFrei:0.00} m; geladen frei {geladen.Frei}, alter Stand frei {alt.Frei}; Volumen frei {vol:0.000} m³ (soll 0,2)");
        });

        Try("Wandbruch: ebene heile Flächen formtreu ausdünnen (Fläche gleich, nichts umgeklappt, Bruchring bleibt)", () =>
        {
            // geschlossene Würfelhülle aus 8×8 Feldern je Seite, ein Punkt mitten auf der Vorderseite als Bruchpunkt markiert
            var verts = new List<Vector3>(); var idx = new Dictionary<Vector3, int>(); var tris = new List<(int a, int b, int c)>();
            int V(Vector3 p) { p = p.Snapped(Vector3.One * 1e-4f); if (!idx.TryGetValue(p, out int i)) { i = verts.Count; verts.Add(p); idx[p] = i; } return i; }
            const int N = 8;
            for (int ax = 0; ax < 3; ax++) for (int sg = 0; sg < 2; sg++)
            {
                Vector3 n = Vector3.Zero; n[ax] = sg == 0 ? -1 : 1;
                Vector3 u = Vector3.Zero, w = Vector3.Zero; u[(ax + 1) % 3] = 1; w[(ax + 2) % 3] = 1;
                Vector3 P(int i, int j) => n * 0.5f + u * (i / (float)N - 0.5f) + w * (j / (float)N - 0.5f);
                for (int i = 0; i < N; i++) for (int j = 0; j < N; j++)
                {
                    int a = V(P(i, j)), b = V(P(i + 1, j)), c = V(P(i + 1, j + 1)), d = V(P(i, j + 1));
                    void T(int x, int y, int z) { var nn = (verts[z] - verts[x]).Cross(verts[y] - verts[x]); if (nn.Dot(n) < 0) (y, z) = (z, y); tris.Add((x, y, z)); }
                    T(a, b, c); T(a, c, d);
                }
            }
            float Flaeche() { float f = 0; foreach (var (a, b, c) in tris) f += (verts[c] - verts[a]).Cross(verts[b] - verts[a]).Length() * 0.5f; return f; }
            var brk = new bool[verts.Count];
            int mitte = V(new Vector3(0, 0, -0.5f)); brk[mitte] = true;
            int vorher = tris.Count; float f0 = Flaeche();
            Fracture.EbenAusduennen(verts, tris, brk);
            float f1 = Flaeche();
            bool aussen = true, mitteDa = false;
            foreach (var (a, b, c) in tris)
            {
                var nn = (verts[c] - verts[a]).Cross(verts[b] - verts[a]);
                var m = (verts[a] + verts[b] + verts[c]) / 3f;
                if (nn.Dot(m) <= 0) aussen = false;   // Normale zeigt nach außen (Würfel um 0)
                if (a == mitte || b == mitte || c == mitte) mitteDa = true;
            }
            return (tris.Count < vorher / 3 && MathF.Abs(f1 - f0) < 1e-3f && aussen && mitteDa, $"Dreiecke {vorher} → {tris.Count}, Fläche {f0:0.0000} → {f1:0.0000} m², alle nach außen {aussen}, Bruchpunkt erhalten {mitteDa}");
        });
        return res;
    }
}
