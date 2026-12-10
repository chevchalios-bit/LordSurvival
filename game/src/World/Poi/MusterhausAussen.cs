using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Musterhaus außen (Fassaden-/Außengestalter, Lord 9.12. 10:24): alles außerhalb der Hauswände. Grundstück mit Zaun, Tor, Briefkasten,
/// Einfahrt, Gartenweg, Tonnen, Garten, Schuppen, Bewuchs und Streugut; Ankerpunkte der Haustechnik (BAUANLEITUNG §7).
/// Ausgangspunkt ist Musterhaus.Grundstueck (R1h, 7aedcdf6). Wände, Dach, Fenster, Türen, Veranda-Blöcke und Kamin bleiben in Musterhaus.cs,
/// alles Innere beim Inneneinrichter.
///
/// Vielfalt je Haus (S-Vielfalt, Lord 9.12. 06:00): Zaunart, Einfahrtseite, Gartengeräte, Streugut, Bewuchsdichte und verwildertes Beet kommen
/// aus einem eigenen Zufallsstrom des Hauses (HouseId + Lage), damit Änderungen innen die Außenvariante nicht verschieben.
/// Vorschau: LS_MUSTER_AUSSEN=n erzwingt Variante n (für den 2-Seeds-Vergleich der QS).
/// </summary>
internal static class MusterhausAussen
{
    const int W = Musterhaus.W, D = Musterhaus.D;

    /// <summary>Zaunfelder „am Rand“, volle Höhe (h = 1 → K = 8): 6 Latten flach, 6 Latten spitz, 4 Latten flach. Ecke immer lze_8.</summary>
    static readonly (string name, double weight)[] ZaunPool = { ("lz_8_6_0_r", 3), ("lz_8_6_1_r", 2), ("lz_8_4_0_r", 1.5) };
    internal static IEnumerable<string> ZaunNamen => ZaunPool.Select(z => z.name);

    /// <summary>Gewählte Variante des zuletzt gebauten Hauses (für Bericht/Test).</summary>
    public static string LetzteVariante = "";

    /// <summary>Ankerpunkte der Haustechnik (§7) des zuletzt gebauten Hauses: Art, Fußpunkt (Welt), Außennormale. Modelle setzt erst, wer sie frei hat
    /// (Asset-Verteiler/Block-Designer); bis dahin wird nichts gezeichnet (keine Platzhalter).</summary>
    public static readonly List<(string art, Vector3 at, Vector2 normal)> Anker = new();

    public static void Aussen(WorldGen w, Plan p, Building b, int X0, int Z0, Rng r)
    {
        var u = new Umfeld.Ctx(w, b, p);
        Vector2 V(float x, float z) => new(X0 + x, Z0 + z);
        void Prop(float x, float z, Vector3 sz, string name, Mat m, float lift = 0) => u.Prop(V(x, z), sz, name, m, false, lift);
        void Lit(float x, float z, Vector3 sz, string name, Mat m, float lift = 0) => u.Prop(V(x, z), sz, name, m, true, lift);
        bool ohneErde = System.Environment.GetEnvironmentVariable("LS_AUSSEN_OHNE_ERDE") == "1";   // nur Fehlersuche Vorschau
        Rect2 rasen = default;   // örtlich: Grundstück + 0,5 m vor dem Zaun mit eigenem Boden (Rasen), dort gelten Erd-Decals immer
        void Bew(string art, float x, float z, float a, float h, float nx = 0f, float nz = 1f)
        {
            if (ohneErde && art == "erde") return;
            // Bild-QS A2 P1: wo das Gelände schon Erde/Weg ist (DirtMask/RoadMask der Welt), kein zusätzliches Erd-Decal (dessen Textur zeigte weiße Pixel)
            if (art == "erde" && !rasen.HasPoint(new Vector2(x, z)) && (w.DirtMask(X0 + x, Z0 + z) > 0.85f || w.RoadMask(X0 + x, Z0 + z) > 0.5f)) return;
            p.Deko.Add((new Vector3(X0 + x, u.Ground(X0 + x, Z0 + z), Z0 + z), new Vector2(nx, nz), FormattableString.Invariant($"{art}:{a:0.00}:{h:0.00}")));
        }

        // Spur aus kurzen, leicht verdrehten Erdstücken (≤ 1,3 m, Breite 0,45–0,65 m): Decal-Textur wird nicht gestreckt
        var rsp = new Rng(Rng.Mix(0x5B0E, (ulong)(X0 * 31 ^ Z0 * 17)));
        void Stuecke(Vector2 a, Vector2 e)
        {
            var d = e - a; float len = d.Length(); if (len < 0.1f) return; var dir = d / len; var q = new Vector2(-dir.Y, dir.X);
            for (float t = 0.5f; t < len; t += 0.9f)
            {
                var c = a + dir * t + q * rsp.Range(-0.06f, 0.06f); float ang = rsp.Range(-0.12f, 0.12f);
                var dd = new Vector2(dir.X * MathF.Cos(ang) - dir.Y * MathF.Sin(ang), dir.X * MathF.Sin(ang) + dir.Y * MathF.Cos(ang));
                Bew("erde", c.X, c.Y, rsp.Range(1.0f, 1.3f), rsp.Range(0.45f, 0.65f), dd.Y, -dd.X);
            }
        }

        // Fläche von a nach e in Kacheln ≤ 1,2 × Breite (lange Decals strecken die Erdtextur zu weißen Strichen, Bild-QS A1/A2)
        void Flaeche(Vector2 a, Vector2 e, float breite)
        {
            var d = e - a; float len = d.Length(); if (len < 0.05f) return; var dir = d / len;
            int n = Math.Max(1, (int)MathF.Ceiling(len / (breite * 1.2f))); float step = len / n;
            for (int i = 0; i < n; i++)
            {
                var c = a + dir * (step * (i + 0.5f)); float ang = rsp.Range(-0.08f, 0.08f);
                var dd = new Vector2(dir.X * MathF.Cos(ang) - dir.Y * MathF.Sin(ang), dir.X * MathF.Sin(ang) + dir.Y * MathF.Cos(ang));
                Bew("erde", c.X, c.Y, step + 0.35f, breite * rsp.Range(0.95f, 1.05f), dd.Y, -dd.X);
            }
        }

        // ---- Variante des Hauses
        ulong vs = Rng.Mix((ulong)b.HouseId * 0x9E37 + 0xA055E, (ulong)(X0 * 92821 ^ Z0 * 68917));
        if (int.TryParse(System.Environment.GetEnvironmentVariable("LS_MUSTER_AUSSEN"), out int fest)) vs = Rng.Mix(0xA055E, (ulong)fest);
        var rv = new Rng(vs);
        string zaunName = Pick(rv, ZaunPool);
        bool driveRight = rv.Chance(0.4);                 // Einfahrt links (60 %) oder rechts neben dem Haus
        float dichte = rv.Range(0.85f, 1.3f);             // Bewuchsdichte (1 = R1h)
        bool leine = rv.Chance(0.7), beet = rv.Chance(0.6), reifen = rv.Chance(0.6), fass = rv.Chance(0.8), palette = rv.Chance(0.75);
        int saecke = rv.Int(0, 3), kleinkram = rv.Int(3, 7), tritt = rv.Int(2, 5);
        LetzteVariante = $"Zaun {zaunName}, Einfahrt {(driveRight ? "rechts" : "links")}, Bewuchs ×{dichte:0.00}, Leine {leine}, Beet {beet}, Reifen {reifen}, Fass {fass}, Palette {palette}, Säcke {saecke}, Kleinkram {kleinkram}, Trittplatten {tritt}";

        // Hof: 3 m seitlich, 6 m vor der Veranda (Vorgarten), 8 m hinten (Garten)
        int fx0 = -4, fx1 = W + 3, fz0 = -9, fz1 = D + 2 + 6;
        int gate = 6;   // Gartentor vor der Haustür
        // Einfahrt: drei Zellen im Frontzaun, links (−3 … −1) oder rechts (W … W+2); Mitte dc
        int d0 = driveRight ? W : -3, d1 = d0 + 2;
        float dc = d0 + 1.5f;
        float side = driveRight ? 1f : -1f;                                  // Richtung der Einfahrtseite
        float Mx(float x) => driveRight ? W - x : x;                         // Spiegelung für die Einfahrtsgruppe (Tonnen, Säcke, Bretter)

        // ---- Zaun (Lord 9.12. Nachtrag S-Anschluss): an allen Ecken verbunden, auf dem Boden, auch am Hang
        int latten = Blocks.Find(zaunName), corner = Blocks.Find("lze_8");
        var zaunY = new Dictionary<(int, int), int>();
        bool Offen(int sd, int lx, int lz) => sd == 2 && (lx == gate || lx >= d0 && lx <= d1);
        for (int sd = 0; sd < 4; sd++)
        {
            var f = new LandBau.Frame(p.X0 + fx0, p.Z0 + fz0, p.X0 + fx1, p.Z0 + fz1, sd);
            var o = f.Out; var uu = f.U;
            int prevY = int.MinValue;
            for (int k = 0; k <= f.Wu; k++)
            {
                var c = f.At(k, 0);
                int lx = c.x - p.X0, lz = c.z - p.Z0;
                if (Offen(sd, lx, lz)) { prevY = int.MinValue; continue; }
                var strip = Musterhaus.ZaunStreifen(c.x, c.z, o);
                float hi = MathF.Max(MathF.Max(u.Ground(strip.Position.X, strip.Position.Y), u.Ground(strip.End.X, strip.Position.Y)), MathF.Max(u.Ground(strip.Position.X, strip.End.Y), u.Ground(strip.End.X, strip.End.Y)));
                int y = (int)MathF.Ceiling(hi - 0.05f);
                bool ecke = k == 0 || k == f.Wu;
                if (!ecke) Put(p, c.x, y, c.z, (BShape)latten, BMat.Holz, (sd + 2) & 3, Part.Gelaender);
                else if (!zaunY.ContainsKey((c.x, c.z)))
                {
                    int rr = (c.x == p.X0 + fx0) ? (c.z == p.Z0 + fz0 ? 2 : 1) : (c.z == p.Z0 + fz0 ? 3 : 0);
                    Put(p, c.x, y, c.z, (BShape)corner, BMat.Holz, rr, Part.Gelaender);
                }
                if (ecke && zaunY.TryGetValue((c.x, c.z), out int yc)) y = yc;
                zaunY[(c.x, c.z)] = y;
                p.Ground.Add((c.x, y, c.z));
                float lo = u.Low(strip);
                if (y - lo > 0.02f)
                {
                    // Bild-QS A1/A2 P1: schmales Sockelbrett aus verwittertem Holz unter der Lattenlinie (Struktur wie die Latten, kein glatter Kasten),
                    // 8 cm, endet in den 12–16-cm-Pfosten; Unterkante 5 cm im Gelände
                    // Bild-QS R1k P1: das durchgehende Sockelbrett wirkte wie eine zweite Reihe kurzer Bretter vor dem Zaun (Flicken). Jetzt laufen
                    // die Latten selbst bis ins Gelände: je Latte ein Stück gleicher Breite und Lage unter dem Zaunblock (wie eingegraben).
                    var sc = strip.GetCenter(); bool alongX = o.x == 0; float hgt = y - lo + 0.05f;
                    int nl = zaunName.Contains("_4_") ? 4 : 6;
                    for (int li = 0; li < nl; li++)
                    {
                        float t = (li + 0.5f) / nl - 0.5f, bw = 0.6f / nl;   // Lattenmitte entlang des Feldes, Lattenbreite (BlockFamilies.Zaeune)
                        var sz = alongX ? new Vector3(bw, hgt, 0.1f) : new Vector3(0.1f, hgt, bw);
                        p.Props.Add((new Vector3(sc.X + (alongX ? t : 0), lo - 0.05f + hgt / 2, sc.Y + (alongX ? 0 : t)), sz, "Zaunsockel", Mat.Wood));
                    }
                    // angeschüttete Erde und Unkraut am Fuß beidseits (wirkt eingewachsen)
                    if (rv.Chance(0.55)) Bew("unkraut", sc.X - X0 + (alongX ? rv.Range(-0.3f, 0.3f) : o.x * 0.25f), sc.Y - Z0 + (alongX ? o.z * 0.25f : rv.Range(-0.3f, 0.3f)), rv.Range(0.4f, 0.7f), rv.Range(0.35f, 0.6f));
                }
                if (prevY != int.MinValue && prevY != y)
                {
                    var b0 = new Vector2(c.x + 0.5f, c.z + 0.5f) - new Vector2(uu.x, uu.z) * 0.5f + new Vector2(o.x, o.z) * 0.45f;
                    float top = MathF.Max(prevY, y) + 1.05f, fb = u.Low(new Rect2(b0 - new Vector2(0.06f, 0.06f), new Vector2(0.12f, 0.12f)));
                    p.Props.Add((new Vector3(b0.X, (fb - 0.05f + top) / 2, b0.Y), new Vector3(0.12f, top - fb + 0.05f, 0.12f), "Zaunpfosten", Mat.Wood));
                }
                prevY = y;
            }
        }
        // ---- Eigener Boden (Bild-QS R1m P1: Zaunfuß stand auf nacktem Ortsboden der Siedlung): Grundstück bis 0,5 m vor dem Zaun als
        // Geländedecke im Geländematerial (Art.Terrain, gleiche Grasnarbe wie die Welt, Vertexfarbe r = 0 = keine Erde), außen 1 m Übergang
        // auf die Maske der Welt (keine harte Kante, S10). Erdwege/Einfahrt liegen als Decals darauf. Höhen je Rasterpunkt aus dem Gelände.
        {
            float gx0 = fx0 - 1.5f, gz0 = fz0 - 1.5f; int nx = fx1 - fx0 + 4, nz = fz1 - fz0 + 4;
            rasen = new Rect2(fx0 - 0.5f, fz0 - 0.5f, fx1 - fx0 + 2f, fz1 - fz0 + 2f);
            float by = u.Ground(X0 + gx0, Z0 + gz0);
            var hs = new System.Text.StringBuilder(); var ms = new System.Text.StringBuilder();
            for (int k = 0; k <= nz; k++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = gx0 + i, z = gz0 + k; bool rand = i == 0 || k == 0 || i == nx || k == nz;
                    int hc = (int)MathF.Round((u.Ground(X0 + x, Z0 + z) - by) * 100f);
                    int mr = rand ? (int)MathF.Round(w.DirtMask(X0 + x, Z0 + z) * 255f) : 0;
                    if (hs.Length > 0) { hs.Append(','); ms.Append(','); }
                    hs.Append(hc); ms.Append(mr);
                }
            p.Deko.Add((new Vector3(X0 + gx0, by, Z0 + gz0), new Vector2(0, 1), FormattableString.Invariant($"rasen:{nx}:{nz}:1:{hs}:{ms}")));
        }
        // Pfosten an jedem offenen Ende (Tor, Einfahrt)
        // Eckpfosten (Bild-QS A2: Sockel-/Lattenenden an den Ecken sauber fassen), 12 cm, Gelände bis Lattenoberkante + 5 cm
        foreach (var (ex, ez, ox, oz) in new[] { (fx0, fz0, -1, -1), (fx1, fz0, 1, -1), (fx0, fz1, -1, 1), (fx1, fz1, 1, 1) })
        {
            int yy = zaunY[(p.X0 + ex, p.Z0 + ez)];
            var b0 = new Vector2(p.X0 + ex + 0.5f + ox * 0.45f, p.Z0 + ez + 0.5f + oz * 0.45f);
            float fb = u.Low(new Rect2(b0 - new Vector2(0.06f, 0.06f), new Vector2(0.12f, 0.12f))), top = yy + 1.05f;
            p.Props.Add((new Vector3(b0.X, (fb - 0.05f + top) / 2, b0.Y), new Vector3(0.12f, top - fb + 0.05f, 0.12f), "Zaunpfosten", Mat.Wood));
        }
        // Bau/Welt P2 R1h/R1i: Einfahrtslücke mit kräftigen Torpfosten (16 cm, 1,35 m) schließen, Gartentor 12 cm
        foreach (int ex in new[] { gate, gate + 1, d0, d1 + 1 })
        {
            bool fahrt = ex == d0 || ex == d1 + 1; float t = fahrt ? 0.16f : 0.12f;
            var b0 = new Vector2(p.X0 + ex, p.Z0 + fz1 + 0.95f);
            int yy = zaunY.TryGetValue((p.X0 + ex, p.Z0 + fz1), out int y1) ? y1 : zaunY[(p.X0 + ex - 1, p.Z0 + fz1)];
            float fb = u.Low(new Rect2(b0 - new Vector2(t / 2, t / 2), new Vector2(t, t))), top = yy + (fahrt ? 1.35f : 1.1f);
            p.Props.Add((new Vector3(b0.X, (fb - 0.05f + top) / 2, b0.Y), new Vector3(t, top - fb + 0.05f, t), "Torpfosten", Mat.Wood));
        }
        // Einfahrtstor: ein Flügel steht offen, um 90° nach innen geschwenkt am Rand der Einfahrt (Angel am Pfosten auf der Hausseite)
        {
            float hx = driveRight ? d0 + 0.14f : d1 + 1 - 0.14f;
            Prop(hx, fz1 + 0.15f, new Vector3(0.06f, 1.1f, 1.5f), "Gartentor", Mat.Wood, 0.05f);
        }
        Prop(gate + 0.06f, fz1 + 0.5f + 0.5f, new Vector3(0.06f, 1.0f, 0.9f), "Gartentor", Mat.Wood);
        // Briefkasten links am Tor
        float bk = gate - 0.6f;   // links vom Tor bleibt in beiden Fällen frei (Einfahrt rechts beginnt erst bei x = W)
        Prop(bk, fz1 + 1.1f, new Vector3(0.09f, 1.1f, 0.09f), "Briefkastenpfosten", Mat.Wood);
        Prop(bk, fz1 + 1.1f, new Vector3(0.22f, 0.25f, 0.45f), "Briefkasten", Mat.Steel, 1.05f);

        // ---- Gartenweg (Erdweg als Geländetextur, Prüfliste V) und Einfahrt
        Flaeche(new Vector2(gate + 0.5f, D + 3.2f), new Vector2(gate + 0.5f, fz1 + 0.2f), 1.0f);
        Flaeche(new Vector2(dc, 1.0f), new Vector2(dc, fz1 + 0.4f), 2.8f);
        {
            Vector2 L(Vector2 v) => new(v.X - X0, v.Y - Z0);
            (Vector2 to, float len) Ziel(Vector2 from)
            {
                float best = 1e9f; Vector2 hit = from;
                foreach (var rd in w.Roads)
                    for (int i = 1; i < rd.Points.Count; i++)
                    {
                        var a0 = rd.Points[i - 1]; var dd = rd.Points[i] - a0;
                        float t = dd.LengthSquared() < 1e-4f ? 0 : Math.Clamp((from - a0).Dot(dd) / dd.LengthSquared(), 0, 1);
                        var c = a0 + dd * t; float dist = c.DistanceTo(from) - rd.Width / 2;
                        if (dist < best) { best = dist; hit = c + (from - c).Normalized() * (rd.Width / 2 - 0.4f); }
                    }
                return (hit, best);
            }
            Musterhaus.ZufahrtLaenge = -1; Musterhaus.WegLaenge = -1;
            var frei = new List<(Vector2 a, Vector2 e, float half)>();   // Einfahrt und Weg vor dem Zaun (örtlich): dort kein Bewuchs
            var g0 = new Vector2(dc, fz1 + 1.5f);
            var (zw, zd) = Ziel(V(g0.X, g0.Y));
            if (zd < 40f)
            {
                var ze = L(zw); var dir = (ze - g0).Normalized(); var quer = new Vector2(-dir.Y, dir.X);
                Musterhaus.ZufahrtLaenge = 1.5f + (ze - g0).Length();
                frei.Add((new Vector2(dc, fz1 + 0.5f), g0, 1.9f)); frei.Add((g0, ze, 1.9f));
                Bew("erde", dc, fz1 + 1.25f, 0.9f, 2.9f, 1f, 0f);
                Flaeche(g0 - dir * 0.6f, ze + dir * 0.6f, 2.9f);
                foreach (float o in new[] { -0.7f, 0.7f })   // Fahrspuren aus kurzen Stücken (Bild-QS A1: gestreckte Decals wirkten aufgemalt)
                {
                    var a = new Vector2(dc + o, fz1 + 1); var m = g0 + quer * o; var e = ze + quer * o;
                    Stuecke(a, m); Stuecke(m, e);
                }
            }
            var w0 = new Vector2(gate + 0.5f, fz1 + 1.5f);
            var (ww, wd) = Ziel(V(w0.X, w0.Y));
            if (wd < 40f)
            {
                var we = L(ww); var dir = (we - w0).Normalized();
                Musterhaus.WegLaenge = 1.5f + (we - w0).Length();
                frei.Add((new Vector2(gate + 0.5f, fz1 + 0.5f), w0, 0.85f)); frei.Add((w0, we, 0.85f));
                var mid = (w0 + we) / 2;
                Bew("erde", gate + 0.5f, fz1 + 1.25f, 0.6f, 1.0f, 1f, 0f);
                Flaeche(w0 - dir * 0.3f, we + dir * 0.3f, 1.0f);
            }

            // Ober-QS/Bau-Welt R1i P1: zwischen Zaun und Straße keine nackte Erde, Wildwuchs bis an Einfahrt und Weg (beide bleiben klar lesbar).
            // Raster 0,9 m mit Versatz bis 1 m vor den Fahrbahnrand, höchstens 16 m vor den Zaun; seitlich so breit wie das Grundstück + 1 m.
            static float SegAbst(Vector2 v, Vector2 a, Vector2 e) { var d = e - a; float t = d.LengthSquared() < 1e-4f ? 0 : Math.Clamp((v - a).Dot(d) / d.LengthSquared(), 0, 1); return (a + d * t).DistanceTo(v); }
            var rs = new Rng(Rng.Mix(0x5A11, vs));
            for (float z = fz1 + 1.3f; z < fz1 + 16f; z += 0.8f)
                for (float x = fx0 - 6f; x < fx1 + 8f; x += 0.8f)
                {
                    var q = new Vector2(x + rs.Range(-0.35f, 0.35f), z + rs.Range(-0.35f, 0.35f));
                    float rand = Ziel(V(q.X, q.Y)).len;
                    if (rand < 0.8f) continue;                                           // Fahrbahn + Bankett
                    if (frei.Any(f => SegAbst(q, f.a, f.e) < f.half)) continue;          // Einfahrt, Weg
                    if (rs.Chance(0.12 / dichte)) continue;                              // kleine Lücken
                    bool hoch = rand > 2.5f && rs.Chance(0.12);
                    if (hoch) Bew("busch", q.X, q.Y, rs.Range(0.9f, 1.5f), rs.Range(0.9f, 1.6f));
                    else Bew("unkraut", q.X, q.Y, rs.Range(0.55f, 1.0f), rand < 2f ? rs.Range(0.35f, 0.6f) : rs.Range(0.5f, 1.0f));
                }
        }

        // ---- Einfahrtseite: Tonnen an der Hauswand, Säcke, Palette und angelehnte Bretter an der anderen Seitenwand
        float wandX = driveRight ? W + 0.5f + 0.375f : -0.5f;   // Tonnen 0,6 m tief vor der Seitenwand (Außenseite 0,375 bzw. W + 0,625)
        Prop(wandX, 8.3f + rv.Range(-0.2f, 0.2f), new Vector3(0.6f, 1.0f, 0.6f), "Muelltonne", Mat.Steel);
        if (rv.Chance(0.7)) Prop(wandX, 7.4f, new Vector3(0.6f, 1.0f, 0.6f), "Muelltonne", Mat.Steel);
        for (int i = 0; i < saecke + 1; i++)
            Lit(wandX + side * (0.7f + rv.Range(0f, 0.4f)), 7.9f + rv.Range(-0.8f, 0.6f), new Vector3(0.5f, 0.45f, 0.45f), "Muellsack", Mat.Carpet);
        if (palette) Prop(Mx(8.9f), 4.5f, new Vector3(1.2f, 0.8f, 0.14f), "Palette", Mat.Wood);
        Prop(Mx(8.9f), 6.2f, new Vector3(0.8f, 1.9f, 0.08f), "Bretter", Mat.Wood);

        // ---- Garten hinten: Wäscheleine, Holzstapel, Schuppen, Fass, Reifen, Eimer, verwildertes Beet
        if (leine)
        {
            float lz = -6.0f + rv.Range(-0.5f, 0.5f);
            foreach (float x in new[] { 1.0f, 6.0f }) Prop(x, lz, new Vector3(0.08f, 2.1f, 0.08f), "Waeschepfahl", Mat.Steel);
            Lit(3.5f, lz, new Vector3(5.0f, 0.01f, 0.01f), "Waescheleine", Mat.Steel, 2.0f);
            foreach (var (x, wdt, h) in new[] { (2.2f, 0.6f, 0.7f), (3.3f, 0.5f, 0.9f), (4.6f, 0.7f, 0.6f) })
                if (rv.Chance(0.75)) Lit(x, lz, new Vector3(wdt, h, 0.02f), "Waesche", Mat.Carpet, 2.0f - h);
        }
        Prop(1.6f, -1.6f, new Vector3(2.0f, 1.0f, 0.5f), "Holzstapel", Mat.Wood);
        if (rv.Chance(0.6)) Prop(6.1f, -1.7f, new Vector3(2.0f, 1.0f, 0.5f), "Holzstapel", Mat.Wood);
        Prop(5.0f, -3.2f, new Vector3(0.5f, 0.45f, 0.5f), "Holzstapel", Mat.Wood);
        if (fass) Prop(9.6f, -7.6f, new Vector3(0.6f, 0.9f, 0.6f), "Fass", Mat.Steel);
        if (reifen) Prop(-2.6f, -7.4f, new Vector3(0.66f, 0.66f, 0.66f), "Reifenstapel", Mat.Steel);
        else Lit(-2.4f, -7.2f, new Vector3(0.66f, 0.2f, 0.66f), "Reifen", Mat.Steel);
        Lit(-1.6f, -5.0f, new Vector3(1.4f, 0.03f, 0.16f), "Brett", Mat.Wood);
        Lit(9.0f, -3.5f + rv.Range(-0.4f, 0.4f), new Vector3(0.3f, 0.34f, 0.3f), "Eimer", Mat.Steel);
        Musterhaus_Shed(w, p, p.X0 + W - 1, p.Z0 - 7, 3, 3);
        // Verwildertes Gemüsebeet (S12 „Hof verwildert“): Erdfläche mit Reihen aus Unkraut, links hinten
        var beetRect = new Rect2(-3.2f, -4.6f, 2.6f, 1.8f);
        if (beet)
        {
            Bew("erde", beetRect.GetCenter().X, beetRect.GetCenter().Y, beetRect.Size.Y, beetRect.Size.X, 0f, 1f);
            for (float x = beetRect.Position.X + 0.4f; x < beetRect.End.X; x += 0.6f)
                for (float z = beetRect.Position.Y + 0.3f; z < beetRect.End.Y; z += 0.5f)
                    if (rv.Chance(0.65)) Bew("unkraut", x + rv.Range(-0.1f, 0.1f), z, 0.45f + rv.Range(0f, 0.3f), 0.4f + rv.Range(0f, 0.5f));
        }

        // ---- Trittplatten vereinzelt als Streugut im Garten (nicht als Weg; Deko R65: Fuß auf dem Gelände ≤ 2 cm, am Hang an der tiefsten Ecke)
        for (int i = 0, tries = 0; i < tritt && tries < 30; tries++)
        {
            float x = rv.Range(fx0 + 1.5f, fx1 - 1.5f), z = rv.Range(fz0 + 1.5f, -1.5f);
            if (beet && beetRect.Grow(0.3f).HasPoint(new Vector2(x, z))) continue;
            if (x > W - 1.5f && x < W + 2.5f && z > -7.5f && z < -3.5f) continue;   // Schuppen
            Lit(x, z, new Vector3(0.45f, 0.05f, 0.45f), "Trittplatte", Mat.Concrete);
            i++;
        }

        // ---- Kleinkram im Vorgarten und an der Einfahrt (Papier, Dosen, Flaschen)
        string[] klein = { "Papier", "Dose", "Flasche", "Dose", "Papier", "Flasche" };
        for (int i = 0; i < kleinkram; i++)
        {
            float x = rv.Range(fx0 + 1f, fx1 - 1f), z = rv.Range(D + 3.2f, fz1 - 0.5f);
            string n = klein[rv.Int(0, klein.Length)];
            var sz = n switch { "Papier" => new Vector3(0.3f, 0.01f, 0.22f), "Dose" => new Vector3(0.07f, 0.12f, 0.07f), _ => new Vector3(0.08f, 0.26f, 0.08f) };
            Lit(x, z, sz, n, n == "Papier" ? Mat.Plaster : n == "Dose" ? Mat.Steel : Mat.Glass);
        }

        // ---- Veranda: Stuhl, Bank (stehen außen vor der Wand, auf den Dielen)
        foreach (var (c, sz, m) in PoiFurniture.Chair(new Vector3(X0 + 2.0f, p.Yg, Z0 + D + 1.3f), new Vector2(0.3f, 1f).Normalized() * 1f)) p.Props.Add((c, sz, "Stuhl", m));
        Prop(7.3f, D + 1.0f, new Vector3(1.6f, 0.5f, 0.45f), "Bank", Mat.Wood, p.Yg - u.Low(new Rect2(V(6.5f, D + 0.8f), new Vector2(1.6f, 0.45f))));

        // ---- Bewuchs (TA Art.Busch/Unkraut/ErdFleck, S6/S8)
        var rb = new Rng(Rng.Mix(0xB05C4, vs));
        void Reihe(float a0, float a1, Func<float, float, (float x, float z)> at, (float, float)[] frei)
        {
            for (float t = a0 + (float)rb.Next() * 0.6f; t < a1; t += (1.2f + (float)rb.Next() * 0.8f) / dichte)
            {
                if (frei.Any(f => t > f.Item1 && t < f.Item2)) continue;
                float a = 1.0f + (float)rb.Next() * 0.5f, h = 1.3f + (float)rb.Next() * 0.5f;
                var (x, z) = at(t, a / 2 + 0.1f);
                Bew("busch", x, z, a, h);
                float ua = 0.6f + (float)rb.Next() * 0.4f, uh = 0.6f + (float)rb.Next() * 0.4f;
                var (ux, uz) = at(t + 0.6f, ua / 2 + 0.1f);
                if (rb.Next() < 0.7) Bew("unkraut", ux, uz, ua, uh);
            }
        }
        var tonnenFrei = new[] { (6.6f, 9.0f) };
        Reihe(0.2f, D + 2f, (t, o) => (0.375f - o, t), driveRight ? Array.Empty<(float, float)>() : tonnenFrei);   // Westwand
        Reihe(0.2f, D + 2f, (t, o) => (W + 0.625f + o, t), driveRight ? tonnenFrei : Array.Empty<(float, float)>()); // Ostwand
        Reihe(0.2f, W, (t, o) => (t, 0.375f - o), new[] { (2.6f, 7.6f) });   // Rückwand (Schornstein, Hintertür)
        foreach (var (x, z, a, h) in new[] { (0.4f, D + 2.6f, 1.2f, 1.4f), (W - 0.5f, D + 2.6f, 1.4f, 1.5f), (-0.7f, -0.7f, 1.5f, 1.8f), (W + 1.4f, -0.4f, 1.4f, 1.7f) })
            Bew("busch", x, z, a, h);
        var rnd = new Rng(Rng.Mix(0x5EEDB0, vs));
        bool AmTor(float t) => t > gate - 0.6f && t < gate + 1.6f || t > d0 - 0.4f && t < d1 + 1.6f;
        for (float t = fx0 + 1.4f; t < fx1 - 0.4f; t += (1.1f + (float)rnd.Next() * 0.9f) / dichte)
        {
            Bew("unkraut", t, fz0 + 1.3f, 0.6f + (float)rnd.Next() * 0.4f, 0.5f + (float)rnd.Next() * 0.5f);
            if (!AmTor(t)) Bew("unkraut", t, fz1 + 0.7f, 0.6f + (float)rnd.Next() * 0.4f, 0.5f + (float)rnd.Next() * 0.4f);
        }
        for (float t = fz0 + 1.6f; t < fz1; t += (1.2f + (float)rnd.Next() * 1.0f) / dichte)
        {
            Bew("unkraut", fx0 + 1.3f, t, 0.6f + (float)rnd.Next() * 0.4f, 0.5f + (float)rnd.Next() * 0.5f, 1f, 0f);
            if (driveRight || !(t > 1.8f && t < 4.2f)) Bew("unkraut", fx1 + 0.7f, t, 0.6f + (float)rnd.Next() * 0.4f, 0.5f + (float)rnd.Next() * 0.5f, 1f, 0f);
        }
        foreach (var (x, z) in new[] { (-0.3f, -0.4f), (W + 1.1f, -0.3f), (W + 1.1f, D + 0.4f), (9.2f, -7.0f), (7.0f, -3.7f), (10.2f, -7.9f), (-2.2f, -6.6f), (gate - 0.2f, D + 2.9f), (gate + 1.2f, D + 2.9f) })
            Bew("unkraut", x, z, 0.7f, 0.8f);
        // Ausgetretene Erde: Fahrspuren der Einfahrt bis neben das Haus, Trampelpfad zum Schuppen, Flecken am Tor und vor der Verandatreppe
        Stuecke(new Vector2(dc - 0.7f, fz1 - 0.5f), new Vector2(dc - 0.7f, 2.0f));
        Stuecke(new Vector2(dc + 0.7f, fz1 - 0.5f), new Vector2(dc + 0.7f, 2.0f));
        Flaeche(new Vector2(6.2f, -1.0f), new Vector2(7.8f, -4.2f), 0.9f);
        Flaeche(new Vector2(gate + 0.5f, fz1 - 2.2f), new Vector2(gate + 0.5f, fz1 + 1.0f), 1.0f);
        Bew("erde", gate + 0.5f, D + 3.2f, 1.2f, 1.6f, 1f, 0f);
        // Wildwuchs-Horste im ganzen Hof (nicht auf Weg, Einfahrt, Haus, Schuppen, Beet)
        var rw = new Rng(Rng.Mix(0x0DD5EED, vs));
        bool Frei(float x, float z) => !(x > -0.9f && x < W + 0.9f && z > -0.9f && z < D + 2.9f)
            && !(x > d0 - 0.2f && x < d1 + 1.2f && z > 1.0f) && !(x > gate - 0.2f && x < gate + 1.2f && z > D + 2.5f)
            && !(x > W - 1.2f && x < W + 2.2f && z > -7.2f && z < -3.8f) && !(beet && beetRect.Grow(0.2f).HasPoint(new Vector2(x, z)));
        int horste = (int)(70 * dichte);
        // Bild-/Ober-QS A1 P1: Vorgarten (zwischen Veranda und Zaun) überwuchert statt nackter Erde: dichter Bodenbewuchs im 0,7-m-Raster
        for (float z = D + 3.0f; z < fz1 - 0.2f; z += 0.7f)
            for (float x = fx0 + 0.6f; x < fx1 + 0.4f; x += 0.7f)
            {
                float qx = x + rw.Range(-0.25f, 0.25f), qz = z + rw.Range(-0.25f, 0.25f);
                if (!Frei(qx, qz) || rw.Chance(0.1)) continue;
                Bew("unkraut", qx, qz, rw.Range(0.5f, 0.9f), rw.Range(0.3f, 0.8f));
            }
        for (int i = 0; i < horste; i++)
        {
            float x = fx0 + 1.2f + (float)rw.Next() * (fx1 - fx0 - 1.6f), z = fz0 + 1.2f + (float)rw.Next() * (fz1 - fz0 - 1.6f);
            if (!Frei(x, z)) continue;
            int n = 1 + (int)(rw.Next() * 3);
            for (int j = 0; j < n; j++)
                Bew("unkraut", x + ((float)rw.Next() - 0.5f) * 0.9f, z + ((float)rw.Next() - 0.5f) * 0.9f, 0.6f + (float)rw.Next() * 0.5f, 0.6f + (float)rw.Next() * 0.6f);
        }
        float otherX = driveRight ? fx0 + 1.4f : fx1 - 0.6f;   // hoher Strauch an der freien Seite (nicht in der Einfahrt)
        foreach (var (x, z, a, h) in new[] { (fx0 + 1.6f, fz0 + 1.6f, 2.2f, 2.2f), (fx1 - 0.6f, fz0 + 1.6f, 2.0f, 2.1f), (driveRight ? fx0 + 1.5f : fx1 - 0.7f, fz1 - 0.3f, 1.9f, 2.0f),
                                             (W + 2.4f, -5.0f, 1.8f, 2.0f), (fx0 + 1.4f, -3.0f, 1.9f, 2.0f), (otherX, 4.0f, 1.7f, 1.8f) })
            Bew("busch", x, z, a, h);
        foreach (var (x, a) in new[] { (1.3f, 2.6f), (5.4f, 2.2f) })
            p.Deko.Add((new Vector3(X0 + x, p.Yg, Z0 + D + 1.1f), new Vector2(0, 1), FormattableString.Invariant($"erde:{a:0.00}:0.90")));   // Schmutz/Laub auf den Verandadielen
        p.Deko.Add((new Vector3(X0 + 0.4f, u.Ground(X0 - 0.3f, Z0 + 2.2f), Z0 + 2.2f), new Vector2(-1, 0), "efeu_wand"));
        p.Deko.Add((new Vector3(X0 + 6.5f, u.Ground(X0 + 6.5f, Z0 - 0.3f), Z0 + 0.4f), new Vector2(0, -1), "efeu_wand"));
        if (rv.Chance(0.5)) p.Deko.Add((new Vector3(X0 + W + 0.6f, u.Ground(X0 + W + 0.9f, Z0 + 3.5f), Z0 + 3.5f), new Vector2(1, 0), "efeu_wand"));

        // ---- Vernagelte Erdgeschossfenster von außen (S: bewohnt-verlassen, ref_02; vom Inneneinrichter übernommen, 9.12.): 1–2 der Seiten-/Rückfenster
        {
            var wins = new List<(float x, float z, bool alongX)> { (0.35f, 7.5f, false), (0.35f, 2.5f, false), (W + 0.64f, 2.5f, false), (2.5f, 0.35f, true) };
            int nBrett = rv.Chance(0.25) ? 1 : 2;
            for (int i = 0; i < nBrett && wins.Count > 0; i++)
            {
                var (x, z, ax) = wins[rv.Int(0, wins.Count)]; wins.Remove((x, z, ax));
                var sz = ax ? new Vector3(1.1f, 1.0f, 0.03f) : new Vector3(0.03f, 1.0f, 1.1f);
                p.Litter.Add((new Vector3(X0 + x, p.Yg + 1.0f + sz.Y / 2, Z0 + z), sz, "Brett vernagelt", Mat.Wood));
            }
        }

        // ---- Dachrinnen und Fallrohre (§7, Katalogformen PR #76): an beiden Traufen, Fallrohr an jedem Rinnenende
        var auslaeufe = Rinnen(p);

        // ---- Haustechnik (§7). Freigegebene Modelle (Ober-QS 9.12.: klima_wand/_rost, sat_schuessel, zaehlerkasten) hängen mit der Rückseite
        // 0,5 cm vor der Außenwand (Wandfläche der dünnen Wand bei 0,375 m der Wandzelle); übrige Arten bleiben Anker (Daten), bis Modelle frei sind.
        Anker.Clear();
        Vector3 A(float x, float y, float z) => new(X0 + x, y, Z0 + z);
        float g(float x, float z) => u.Ground(X0 + x, Z0 + z);
        int ye = p.Yg + Musterhaus.Geschoss + StoreyCells - 1;   // Traufzeile (Dachüberstand mit Rinne)
        // Wandgerät setzen: seite 0 links (−x), 1 rechts (+x), 2 hinten (−z); entlang = örtliche z (Seiten) bzw. x (hinten); halbe Tiefe des Modells
        void Wandteil(string datei, int seite, float entlang, float y, float halbeTiefe)
        {
            var n = seite == 0 ? new Vector2(-1, 0) : seite == 1 ? new Vector2(1, 0) : new Vector2(0, -1);
            float face = seite == 0 ? 0.375f : seite == 1 ? W + 0.625f : 0.375f;
            float d = face + (seite == 1 ? 1 : -1) * (halbeTiefe + 0.005f);
            var at = seite == 2 ? A(entlang, y, d) : A(d, y, entlang);
            p.Deko.Add((at, n, "m:" + datei));
            Anker.Add((datei, at, n));
        }
        float WandFuss(int seite, float entlang)   // höchstes Gelände 0,05–0,6 m vor der Wand über die Breite (Hang: Unterkante gilt überall)
        {
            float face = seite == 0 ? 0.375f : seite == 1 ? W + 0.625f : 0.375f, o = seite == 1 ? 1 : -1, hi = float.MinValue;
            foreach (float d in new[] { 0.05f, 0.3f, 0.6f })
                foreach (float t in new[] { -0.25f, 0f, 0.25f })
                    hi = MathF.Max(hi, seite == 2 ? g(entlang + t, face + o * d) : g(face + o * d, entlang + t));
            return hi;
        }
        // Klimagerät: 0–2 je Wohnhaus, an Wandhalter zwischen den Fenstern (Fensterfaschen/Läden frei), nicht auf der Einfahrtseite (Tonnen, Zählerkasten)
        int klima = rv.Int(0, 3);
        int kSeite = driveRight ? 0 : 1;
        var klimaPlatz = new List<(int seite, float entlang)> { (kSeite, 5.0f), (2, 4.5f) };   // Seite zwischen Fenster z 2/7, hinten zwischen Fenster x 2 und Gartentür x 6
        for (int i = 0; i < klima; i++)
        {
            var (sd, e) = klimaPlatz[i];
            Wandteil(rv.Chance(0.5) ? "klima_wand_rost" : "klima_wand", sd, e, p.Yg + 0.3f, 0.187f);   // Gerät ~0,8–1,2 m über Fußboden, über dem Sockel
        }
        // Zählerkasten neben der Haustür an der Einfahrtseitenwand. Auflage M-44: Unterkante ≥ 1,5 m über Gelände (Wetterkopf ≥ 3,5 m)
        {
            int zs = driveRight ? 1 : 0; float e = 9.2f;
            Wandteil("zaehlerkasten", zs, e, MathF.Max(WandFuss(zs, e) + 1.5f, p.Yg + 0.05f), 0.115f);
        }
        Anker.Add(("gasflasche", A(7.6f, g(7.6f, -0.35f), -0.35f), new Vector2(0, -1)));
        Anker.Add(("wasserhahn", A(1.0f, p.Yg + 0.4f, 0.375f), new Vector2(0, -1)));
        Anker.Add(("aussenleuchte", A(5.3f, p.Yg + 2.1f, D + 0.625f), new Vector2(0, 1)));
        Anker.Add(("hausnummer", A(7.0f, p.Yg + 2.0f, D + 0.625f), new Vector2(0, 1)));
        // Regentonne unter einem Fallrohr (50 %), Satellitenschüssel (45 %) und Antenne (35 %) am Giebel/Dach
        if (rv.Chance(0.5) && auslaeufe.Count > 0)
        {
            var (ap, an) = auslaeufe[rv.Int(0, auslaeufe.Count)];
            var at = ap + new Vector3(an.X, 0, an.Y) * 0.3f;
            Anker.Add(("regentonne", new Vector3(at.X, u.Ground(at.X, at.Z), at.Z), an));
        }
        // Satellitenschüssel rechts am OG zwischen den Fenstern z 2/7, Oberkante 5 cm unter der Traufzeile (frei unter Überstand und Rinne)
        if (rv.Chance(0.45)) Wandteil("sat_schuessel", 1, 5.0f, ye - 0.95f, 0.413f);
        if (rv.Chance(0.35)) Anker.Add(("antenne", A(W / 2f, float.NaN, D / 2f), Vector2.Zero));   // Firsthöhe kommt vom Dach (POI-Designer)
        // Solarpanel etwa jedes 4. Haus auf der Süddachfläche, kleines Windrad nur auf Einzelhäusern im Außenbereich (Ortsrand)
        if (rv.Chance(0.25)) Anker.Add(("solarpanel", A(W / 2f, float.NaN, D / 2f), Vector2.Zero));
        if (rv.Chance(0.15)) Anker.Add(("windrad", A(-2.5f, g(-2.5f, -6.5f), -6.5f), Vector2.Zero));
    }

    /// <summary>Tauscht den Dachüberstand dpu_2 an den Traufen gegen Katalogformen mit Rinne (PR #76): Rinnenende dpure_2 an beiden Enden
    /// (Deckel außen, S-Anschluss), daneben Rinnenablauf dpura_2, dazwischen dpur_2. Unter jedem Ablauf das Fallrohr an der dünnen Außenwand:
    /// Knie fr_s2 vor der Wand, wfr_s/wfr_g/wfr_a in der Wandzelle (Wand behält ihren Baustoff, Rohr ist Beiteil aus Blech).
    /// Ein Fallrohr entfällt, wenn eine Wandzelle darunter keine glatte Wand ist (Fenster, Tür). Gibt die Ausläufe zurück (Fußpunkt Welt, Außennormale).</summary>
    internal static List<(Vector3 at, Vector2 normal)> Rinnen(Plan p)
    {
        var res = new List<(Vector3, Vector2)>();
        var dpu = EaveOver;
        int K(string k) { int i = Blocks.Find(k); if (i < 0) throw new Exception("Form fehlt: " + k); return i; }
        BShape dpur = (BShape)K("dpur_2"), dpure = (BShape)K("dpure_2"), dpura = (BShape)K("dpura_2");
        BShape frs2 = (BShape)K("fr_s2"), wfrs = (BShape)K("wfr_s"), wfrg = (BShape)K("wfr_g"), wfra = (BShape)K("wfr_a");
        int ye = p.Yg + Musterhaus.Geschoss + StoreyCells - 1;   // Traufe (S13: EG 4 Blöcke)
        foreach (var side in p.Cells.Where(kv => kv.Key.y == ye && kv.Value.Shape == dpu).GroupBy(kv => kv.Value.Rot))
        {
            int rot = side.Key;
            var run = Blocks.RotateDir(new Vector3(1, 0, 0), rot);    // Formachse x (Rinnenlauf) in Weltrichtung
            var outN = Blocks.RotateDir(new Vector3(0, 0, -1), rot);  // Außenseite (Rinne vor dem Stirnbrett)
            int rx = (int)MathF.Round(run.X), rz = (int)MathF.Round(run.Z), ox = (int)MathF.Round(outN.X), oz = (int)MathF.Round(outN.Z);
            var cells = side.Select(kv => kv.Key).OrderBy(k => k.x * rx + k.z * rz).ToList();
            if (cells.Count < 4) continue;
            var mats = cells.ToDictionary(k => k, k => p.Cells[k].Mat);
            foreach (var k in cells) p.Cells[k] = new Cell(dpur, mats[k], rot, Part.Dach);
            // Anfang (Formachse −x außen): Deckel bei x 0 ohne Spiegeln; Ende: gespiegelt (Deckel/Ablauf zur anderen Seite)
            foreach (var (end, next, r2) in new[] { (cells[0], cells[1], rot), (cells[^1], cells[^2], rot | 32) })
            {
                p.Cells[end] = new Cell(dpure, mats[end], r2, Part.Dach);
                p.Cells[next] = new Cell(dpura, mats[next], r2, Part.Dach);
                var wallCells = new List<(int x, int y, int z)>();
                for (int y = p.Yg; y < ye; y++) wallCells.Add((next.x - ox, y, next.z - oz));
                bool ok = wallCells.All(c => p.Cells.TryGetValue(c, out var wc) && wc.Shape == WallMid && wc.Part == Part.Wand)
                    && !p.Cells.ContainsKey((next.x, ye - 1, next.z));
                if (!ok) continue;
                p.Cells[(next.x, ye - 1, next.z)] = new Cell(frs2, BMat.Blech, r2, Part.Wand);
                foreach (var c in wallCells)
                {
                    var shape = c.y == ye - 1 ? wfrs : c.y == p.Yg ? wfra : wfrg;
                    p.Cells[c] = new Cell(shape, p.Cells[c].Mat, r2, Part.Wand);
                }
                // Auslauf: Rohrachse x 0,15 der Form, Auslauf 0,15 m vor der Außenseite der Wandzelle
                var loc = Blocks.Rotate(new Vector3(0.15f, 0.05f, 0.15f), r2);
                var bottom = wallCells.First(c => c.y == p.Yg);
                res.Add((new Vector3(bottom.x + loc.X, p.Yg + loc.Y, bottom.z + loc.Z), new Vector2(ox, oz)));
            }
        }
        return res;
    }

    static string Pick(Rng r, (string name, double weight)[] pool)
    {
        double sum = pool.Sum(x => x.weight), t = r.Next() * sum;
        foreach (var (n, wt) in pool) { if ((t -= wt) < 0) return n; }
        return pool[^1].name;
    }

    /// <summary>Gartenschuppen 3 × 3 Zellen aus Holz mit Pultdach und offener Tür (Kopie aus Musterhaus.Shed, dort privat).</summary>
    static void Musterhaus_Shed(WorldGen w, Plan p, int x0, int z0, int wx, int wz)
    {
        float h0 = PreviewPlinth is float pp ? p.Yg - pp : w.Height(x0 + 1.5f, z0 + 1.5f);
        int y0 = (int)MathF.Ceiling(h0 - 0.1f);
        int x1 = x0 + wx - 1, z1 = z0 + wz - 1;
        for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                Put(p, x, y0 - 1, z, BShape.Block, BMat.Holz, 0, Part.Fundament);
                p.Ground.Add((x, y0 - 1, z));
                bool ex = x == x0 || x == x1, ez = z == z0 || z == z1;
                for (int y = y0; y < y0 + 2; y++)
                {
                    if (!ex && !ez) continue;
                    if (x == x0 + 1 && z == z1 && y < y0 + 2) continue;
                    if (ex && ez) { Put(p, x, y, z, WallCorner, BMat.Holz, x == x0 ? (z == z0 ? 0 : 3) : (z == z0 ? 1 : 2), Part.Ecke); continue; }
                    Put(p, x, y, z, WallMid, BMat.Holz, ez ? 0 : 1, Part.Wand);
                }
                Put(p, x, y0 + 2, z, BShape.Platte, BMat.Blech, 0, Part.Dach);
            }
    }

    /// <summary>Wie Musterhaus.ZaunCheck, erkennt aber alle Zaunfelder aus ZaunPool (Varianten je Haus).</summary>
    public static (int felder, int ecken, float fuss, float eck, int enden) ZaunCheck(Plan p, Func<float, float, float> ground)
    {
        var latten = ZaunPool.Select(z => Blocks.Find(z.name)).ToHashSet();
        int corner = Blocks.Find("lze_8");
        float Low(Rect2 q) => MathF.Min(MathF.Min(ground(q.Position.X, q.Position.Y), ground(q.End.X, q.Position.Y)), MathF.Min(ground(q.Position.X, q.End.Y), ground(q.End.X, q.End.Y)));
        bool Fence((int x, int y, int z) c) => p.Cells.TryGetValue(c, out var cl) && (latten.Contains((int)cl.Shape) || (int)cl.Shape == corner);
        bool Post(float x, float z, float y0, float y1) => p.Props.Any(pr => (pr.name is "Zaunpfosten" or "Torpfosten") && MathF.Abs(pr.c.X - x) <= pr.s.X / 2 + 0.02f && MathF.Abs(pr.c.Z - z) <= pr.s.Z / 2 + 0.02f
            && pr.c.Y - pr.s.Y / 2 <= y0 + 0.02f && pr.c.Y + pr.s.Y / 2 >= y1 - 0.02f);
        int felder = 0, ecken = 0, enden = 0; float fuss = 0, eck = 0;
        static (int x, int z) N(int rot) { var d = Blocks.RotateDir(new Vector3(0, 0, 0.5f), rot); return ((int)MathF.Round(d.X * 2), (int)MathF.Round(d.Z * 2)); }
        foreach (var (k, cl) in p.Cells)
        {
            bool isC = (int)cl.Shape == corner;
            if (!latten.Contains((int)cl.Shape) && !isC) continue;
            var outs = new List<(int x, int z)> { N(cl.Rot) };
            if (isC) { var dx = Blocks.RotateDir(new Vector3(0.5f, 0, 0), cl.Rot); outs.Add(((int)MathF.Round(dx.X * 2), (int)MathF.Round(dx.Z * 2))); }
            if (isC) ecken++; else felder++;
            foreach (var o in outs)
            {
                var strip = Musterhaus.ZaunStreifen(k.x, k.z, o);
                float lo = Low(strip), gap = k.y - lo;
                var sc = strip.GetCenter();
                // Lattenstücke bis ins Gelände (R1l): ein Stück innerhalb des Feldstreifens reicht (Latten liegen nicht in der Feldmitte)
                bool sockel = p.Props.Any(pr => (pr.name is "Sockelbrett" or "Zaunsockel") && MathF.Abs(pr.c.X - sc.X) < strip.Size.X / 2 + 0.01f && MathF.Abs(pr.c.Z - sc.Y) < strip.Size.Y / 2 + 0.01f
                    && pr.c.Y - pr.s.Y / 2 <= lo + 0.02f && pr.c.Y + pr.s.Y / 2 >= k.y - 0.01f);
                if (!sockel) fuss = MathF.Max(fuss, gap);
                foreach (var d in new[] { (o.z, -o.x), (-o.z, o.x) })
                {
                    var nb = (k.x + d.Item1, k.y, k.z + d.Item2);
                    if (isC && outs.Any(q => q == (d.Item1, d.Item2))) continue;
                    var bx = new Vector2(k.x + 0.5f + d.Item1 * 0.5f + o.x * 0.45f, k.z + 0.5f + d.Item2 * 0.5f + o.z * 0.45f);
                    bool same = Fence(nb);
                    bool step = !same && (Fence((nb.Item1, k.y + 1, nb.Item3)) || Fence((nb.Item1, k.y - 1, nb.Item3)));
                    if (same) continue;
                    if (Post(bx.X, bx.Y, k.y, k.y + 1)) continue;
                    enden++; if (isC) eck = MathF.Max(eck, 1f);
                }
            }
        }
        return (felder, ecken, fuss, eck, enden);
    }
}
