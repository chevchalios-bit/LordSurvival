using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Kreisverkehr im Ort (ab ls-gen-3.1): Mitte, Fahrbahnradius, Mittelinsel (Gras).</summary>
public sealed class Roundabout { public Settlement Town; public Vector2 Center; public float Radius, Island; }

/// <summary>Grünflächen im Ort: Park, Friedhof, Spielplatz (nicht befestigt).</summary>
public enum GreenKind : byte { Park, Friedhof, Spielplatz }

public sealed class TownGreen { public Settlement Town; public Rect2 Rect; public GreenKind Kind; }

/// <summary>
/// Natürliches Ortsbild (Lord 7.12. 06:16): Straßen schmiegen sich ans Gelände (Kurven nach Höhenlinien), Kreisverkehr an der
/// Hauptkreuzung, Seitenstraßen mit T-Einmündungen, Schleifen und Wendehämmern, Parks, Friedhof und Spielplätze. Gebäude bleiben
/// im 1-m-Blockraster achsparallel und drehen sich in 90°-Schritten zur Straße.
/// </summary>
public sealed partial class WorldGen
{
    public readonly List<Roundabout> Roundabouts = new();
    public readonly List<TownGreen> Greens = new();
    /// <summary>Ortsstraßen je Ort als Linienzug (für Grundstücke entlang der Straße), inklusive Ortsdurchfahrten.</summary>
    private readonly Dictionary<Settlement, List<Road>> _townStreets = new();
    private readonly Dictionary<Settlement, Func<Vector2, bool>> _inside = new();
    private readonly List<(Settlement s, Vector2 p)> _turnArounds = new();

    private Func<Vector2, bool> Outline(Settlement s, Rng r, float lim)
    {
        float p1 = r.Range(0, MathF.Tau), p2 = r.Range(0, MathF.Tau), p3 = r.Range(0, MathF.Tau);
        float a1 = r.Range(0.05f, 0.12f), a2 = r.Range(0.04f, 0.09f), a3 = r.Range(0.02f, 0.05f);
        return p =>
        {
            var d = p - s.Pos; float th = MathF.Atan2(d.Y, d.X);
            return d.Length() <= lim * MathF.Min(1f, 0.86f + a1 * MathF.Sin(2 * th + p1) + a2 * MathF.Sin(3 * th + p2) + a3 * MathF.Sin(5 * th + p3));
        };
    }

    private bool Wet(Vector2 p) => HasWater && WaterDepth(p.X, p.Y) > 0.05f;

    /// <summary>Straßennetz einer Kleinstadt oder Stadt: Ortsdurchfahrten bis zur Mitte, Kreisverkehr, Seitenstraßen nach Gelände.</summary>
    private void PlanTownOrganic31(Settlement s, Rng shared)
    {
        _industryDir[s] = MainApproach(s, shared);
        var r = new Rng(Rng.Mix(SeedHash, (ulong)s.Id + 0x0F6A_31));
        bool city = s.Type == SettlementType.City;
        float lim = s.Radius - 6f;
        var inside = Outline(s, r, lim);
        _inside[s] = inside;
        var streets = new List<Road>();
        _townStreets[s] = streets;
        // Ortsdurchfahrten: überörtliche Straßen, die in der Ortsmitte enden
        var approaches = Roads.Where(rd => rd.Class is not (RoadClass.Ortsstrasse or RoadClass.Autobahn or RoadClass.Rampe or RoadClass.Umgehung)
            && (rd.Points[0].DistanceTo(s.Pos) < s.Radius * 0.5f || rd.Points[^1].DistanceTo(s.Pos) < s.Radius * 0.5f)).ToList();
        bool round = city || approaches.Count >= 3 && r.Chance(0.8) || approaches.Count == 2 && r.Chance(0.3);
        if (approaches.Count == 0)
        {
            // Ort ohne Zufahrt im Kern: Hauptstraße quer durch den Ort entlang der Höhenlinien
            var d0 = _industryDir[s];
            foreach (var d in new[] { d0, -d0 })
            {
                var path = Trace(s, s.Pos, d, lim * 0.95f, streets, inside, r, 0.25f, 0);
                if (path.Count > 2) streets.Add(AddStreetPath(s, path, city ? 9f : 8f, "Hauptstraße"));
            }
        }
        if (round)
        {
            float ringR = city ? 17f : 14f;
            foreach (var rd in approaches)
            {
                bool atStart = rd.Points[0].DistanceTo(s.Pos) < s.Radius * 0.5f;
                if (atStart) { rd.Points.Reverse(); rd.Heights.Reverse(); }
                int cut = rd.Points.FindIndex(q => q.DistanceTo(s.Pos) < ringR + 2f);
                if (cut > 0)
                {
                    var dir = (rd.Points[cut - 1] - s.Pos).Normalized();
                    var q = s.Pos + dir * ringR;
                    rd.Points.RemoveRange(cut, rd.Points.Count - cut); rd.Heights.RemoveRange(cut, rd.Heights.Count - cut);
                    rd.Points.Add(q); rd.Heights.Add(Height(q.X, q.Y));
                }
                if (atStart) { rd.Points.Reverse(); rd.Heights.Reverse(); }
                streets.Add(rd);
            }
            foreach (var rd in approaches) GradeIntoTown(rd, s);
            var ring = new List<Vector2>();
            for (int k = 0; k <= 28; k++) { float a = k / 28f * MathF.Tau; ring.Add(s.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * ringR); }
            streets.Add(AddStreetPath(s, ring, 7f, "Kreisverkehr"));
            Roundabouts.Add(new Roundabout { Town = s, Center = s.Pos, Radius = ringR, Island = ringR - 5f });
        }
        else { streets.AddRange(approaches); foreach (var rd in approaches) GradeIntoTown(rd, s); }
        // Seitenstraßen in Generationen: von bestehenden Straßen abzweigen, dem Gelände folgen
        float spacing = city ? 76f : 70f;   // zwei Grundstückstiefen plus Straße
        for (int gen = 0; gen < (city ? 4 : 3); gen++)
        {
            var seeds = new List<(Vector2 p, Vector2 n)>();
            foreach (var st in streets.ToList())
            {
                float len = 0;
                for (int k = 0; k < st.Points.Count - 1; k++)
                {
                    var a = st.Points[k]; var b = st.Points[k + 1];
                    float l = a.DistanceTo(b);
                    for (float t = 0; t < l; t += 4f)
                    {
                        len += 4f;
                        if (len < spacing * 0.8f) continue;
                        var p = a.Lerp(b, t / MathF.Max(l, 1e-3f));
                        if (!inside(p) || p.DistanceTo(s.Pos) < (round ? 30f : 18f)) continue;
                        var tan = (b - a).Normalized(); var n = new Vector2(-tan.Y, tan.X);
                        seeds.Add((p + n * (st.Width / 2), n)); seeds.Add((p - n * (st.Width / 2), -n));
                        len = r.Range(-spacing * 0.35f, 0);
                    }
                }
            }
            seeds = seeds.OrderBy(_ => r.Range(0, 1)).ToList();
            foreach (var (p, n) in seeds)
            {
                // genug Abstand: Probe auf halber Blocktiefe darf keiner anderen Straße nahe sein
                var probe = p + n * spacing * 0.55f;
                if (!inside(probe) || Wet(probe) || StreetDist(streets, probe) < spacing * 0.45f) continue;
                float ang = r.Range(-0.3f, 0.3f);
                var d = n.Rotated(ang);
                var path = Trace(s, p, d, r.Range(spacing * 1.2f, spacing * 3.2f), streets, inside, r, 0.6f, spacing);
                if (path.Count < 5) continue;
                var st = AddStreetPath(s, path, city ? 7f : 6f, "Ortsstraße");
                streets.Add(st);
                // offenes Ende im Wohngebiet: Wendehammer
                var end = path[^1];
                if (StreetDist(streets.Where(x => x != st).ToList(), end) > 8f && path.Count > 6 && r.Chance(0.5)) _turnArounds.Add((s, end));
            }
        }
    }

    private static float StreetDist(List<Road> streets, Vector2 p)
    {
        float best = float.MaxValue;
        foreach (var st in streets)
            for (int k = 0; k < st.Points.Count - 1; k++)
            {
                var a = st.Points[k]; var ab = st.Points[k + 1] - a; float l2 = ab.LengthSquared();
                float t = l2 > 0 ? Math.Clamp((p - a).Dot(ab) / l2, 0, 1) : 0;
                best = MathF.Min(best, p.DistanceTo(a + ab * t) - st.Width / 2);
            }
        return best;
    }

    /// <summary>Straße Schritt für Schritt: bevorzugt flache Richtungen (Höhenlinie), leichte Schwünge, endet am Ortsrand,
    /// am Wasser, an zu steilem Gelände oder mündet in eine nahe Straße (T-Einmündung).</summary>
    private List<Vector2> Trace(Settlement s, Vector2 start, Vector2 dir, float maxLen, List<Road> streets, Func<Vector2, bool> inside, Rng r, float wander, float spacing)
    {
        const float step = 8f;
        var pts = new List<Vector2> { start };
        var cur = start; var d = dir.Normalized();
        float bend = r.Range(-0.1f, 0.1f);
        for (float len = 0; len < maxLen; len += step)
        {
            Vector2 best = default; float bestScore = float.MaxValue;
            foreach (float da in new[] { -0.32f, -0.16f, 0f, 0.16f, 0.32f })
            {
                var nd = d.Rotated(da + bend);
                var q = cur + nd * step;
                float slope = MathF.Abs(Height(q.X, q.Y) - Height(cur.X, cur.Y)) / step;
                float score = slope * 6f + MathF.Abs(da) * (1.2f - wander) + (Wet(q) ? 99 : 0);
                if (score < bestScore) { bestScore = score; best = nd; }
            }
            var next = cur + best * step;
            float sl = MathF.Abs(Height(next.X, next.Y) - Height(cur.X, cur.Y)) / step;
            if (!inside(next) || Wet(next) || sl > 0.11f) break;
            // nahe Straße (nicht die eigene Abzweigung): einmünden
            if (len > step * 2)
            {
                float sd = StreetDist(streets, next);
                if (sd < 5f) { pts.Add(NearestOn(streets, next)); return pts; }
                if (spacing > 0 && sd < spacing * 0.32f) break;   // zu dicht an einer Parallelstraße
            }
            pts.Add(next); cur = next; d = best;
            bend = Math.Clamp(bend + r.Range(-0.04f, 0.04f), -0.12f, 0.12f);
        }
        return pts;
    }

    private static Vector2 NearestOn(List<Road> streets, Vector2 p)
    {
        Vector2 best = p; float bd = float.MaxValue;
        foreach (var st in streets)
            for (int k = 0; k < st.Points.Count - 1; k++)
            {
                var a = st.Points[k]; var ab = st.Points[k + 1] - a; float l2 = ab.LengthSquared();
                float t = l2 > 0 ? Math.Clamp((p - a).Dot(ab) / l2, 0, 1) : 0;
                var q = a + ab * t;
                if (q.DistanceTo(p) < bd) { bd = q.DistanceTo(p); best = q; }
            }
        return best;
    }

    /// <summary>Wie TrimApproaches (bis 3.0): Ortsende auf Geländehöhe, Steigung rückwärts auf das Klassenmaß begrenzen.</summary>
    private void GradeIntoTown(Road rd, Settlement s)
    {
        bool atStart = rd.Points[0].DistanceTo(s.Pos) < rd.Points[^1].DistanceTo(s.Pos);
        if (atStart) { rd.Points.Reverse(); rd.Heights.Reverse(); }
        float g = MaxGrade(rd.Class) * 0.97f;
        rd.Heights[^1] = Height(rd.Points[^1].X, rd.Points[^1].Y);
        for (int k = rd.Points.Count - 2; k >= 0; k--)
        {
            float d = rd.Points[k].DistanceTo(rd.Points[k + 1]) * g;
            rd.Heights[k] = Math.Clamp(rd.Heights[k], rd.Heights[k + 1] - d, rd.Heights[k + 1] + d);
        }
        if (atStart) { rd.Points.Reverse(); rd.Heights.Reverse(); }
    }

    private Road AddStreetPath(Settlement s, List<Vector2> pts, float width, string kind)
    {
        var road = new Road { Class = RoadClass.Ortsstrasse, Width = width, Name = kind + " " + s.Name };
        // auf ~10 m glätten (Chaikin), Endpunkte bleiben
        var p = pts;
        for (int it = 0; it < 2 && p.Count > 2; it++)
        {
            var q = new List<Vector2> { p[0] };
            for (int k = 0; k < p.Count - 1; k++) { q.Add(p[k].Lerp(p[k + 1], 0.25f)); q.Add(p[k].Lerp(p[k + 1], 0.75f)); }
            q.Add(p[^1]);
            if (kind == "Kreisverkehr") q = p;   // Kreis bleibt Kreis
            p = q;
        }
        road.Points.AddRange(p);
        foreach (var v in road.Points) road.Heights.Add(Height(v.X, v.Y));
        for (int k = 1; k < road.Heights.Count - 1; k++) road.Heights[k] = (road.Heights[k - 1] + road.Heights[k] * 2 + road.Heights[k + 1]) / 4f;
        Roads.Add(road);
        return road;
    }

    // ------------------------------------------------------------------ Belegung entlang der Straßen

    private District DistrictAt(Settlement s, Vector2 p, bool city)
    {
        float rel = p.DistanceTo(s.Pos) / (s.Radius - 6f);
        var ind = _industryDir.TryGetValue(s, out var dI) ? dI : new Vector2(1, 0);
        var dir = (p - s.Pos).Normalized();
        return rel < (city ? 0.34f : 0.27f) ? District.Zentrum
            : dir.Dot(ind) > 0.6f && rel > 0.5f ? District.Industrie
            : rel < 0.55f && dir.Dot(ind) > 0.25f ? District.Gewerbe
            : District.Wohnen;
    }

    /// <summary>Achsparalleles Grundstück an einer Straßenstelle: Front zur Straße (Seite gerundet), Breite entlang, Tiefe nach hinten.</summary>
    private static (Rect2 lot, int side) LotAt(Vector2 p, Vector2 n, float halfW, float w, float d, float back = 0)
    {
        // n zeigt von der Straße weg; Front des Grundstücks liegt zur Straße hin (Gegenseite von n)
        var ax = MathF.Abs(n.X) > MathF.Abs(n.Y) ? new Vector2(MathF.Sign(n.X), 0) : new Vector2(0, MathF.Sign(n.Y));
        var front = p + ax * (halfW + 2f + back);
        var across = new Vector2(MathF.Abs(ax.Y), MathF.Abs(ax.X));
        var c = front + ax * (d / 2) ;
        var size = across * w + new Vector2(MathF.Abs(ax.X), MathF.Abs(ax.Y)) * d;
        int side = ax.X < -0.5f ? 1 : ax.X > 0.5f ? 3 : ax.Y < -0.5f ? 2 : 0;   // Tür zeigt zur Straße (−ax)
        // ins 1-m-Raster (Ecken x,5): Nachbargrundstücke teilen sich dann exakt die Grenze
        var pos = c - size / 2;
        pos = new Vector2(MathF.Round(pos.X - 0.5f) + 0.5f, MathF.Round(pos.Y - 0.5f) + 0.5f);
        size = new Vector2(MathF.Round(size.X), MathF.Round(size.Y));
        return (new Rect2(pos, size), side);
    }

    public static readonly int[] LotFail = new int[8];
    private bool LotUsable(Settlement s, Rect2 lot)
    {
        if (lot.GetCenter().DistanceTo(s.Pos) > s.Radius - 3f) { LotFail[0]++; return false; }
        if (!LotFree(s, lot)) { LotFail[1]++; return false; }
        if (Overlaps(s, lot, 0.5f)) { LotFail[2]++; return false; }
        if (Greens.Any(g => g.Town == s && g.Rect.Intersects(lot))) { LotFail[3]++; return false; }
        if (Roundabouts.Any(rb => rb.Town == s && lot.Grow(rb.Radius + 4f).HasPoint(rb.Center))) { LotFail[4]++; return false; }
        float h0 = float.MaxValue, h1 = float.MinValue;
        foreach (var q in new[] { lot.Position, lot.End, new Vector2(lot.Position.X, lot.End.Y), new Vector2(lot.End.X, lot.Position.Y), lot.GetCenter() })
        {
            if (Wet(q)) { LotFail[5]++; return false; }
            float h = Height(q.X, q.Y); h0 = MathF.Min(h0, h); h1 = MathF.Max(h1, h);
        }
        if (h1 - h0 >= 3.5f) { LotFail[6]++; return false; }
        LotFail[7]++; return true;
    }

    private void TownLayoutOrganic31(Settlement s, Rng r, bool city)
    {
        var streets = _townStreets[s];
        // 1) Markt neben der Mitte (am Kreisverkehr bzw. an der Hauptkreuzung), Kirche daneben
        float msz = city ? 40f : 30f;
        Rect2 market = default;
        for (float rad = 14f; rad < 70f && market.Size == Vector2.Zero; rad += 6f)
            for (int k = 0; k < 12; k++)
            {
                float a = k / 12f * MathF.Tau + r.Range(0, 0.3f);
                var c = s.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (rad + msz / 2);
                var q = new Rect2(c - new Vector2(msz, msz * 0.8f) / 2, new Vector2(msz, msz * 0.8f));
                if (RectOnRoad(q, 1.5f) || Wet(c) || Roundabouts.Any(rb => rb.Town == s && q.Grow(rb.Radius + 3f).HasPoint(rb.Center))) continue;
                if (StreetDist(streets, c) > msz * 0.5f + 8f) continue;   // Markt liegt an einer Straße
                market = q; break;
            }
        for (float rad = 14f; rad < 90f && market.Size == Vector2.Zero; rad += 6f)
            for (int k = 0; k < 16; k++)
            {
                float a = k / 16f * MathF.Tau;
                var c = s.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (rad + msz / 2);
                var q = new Rect2(c - new Vector2(msz, msz * 0.8f) * 0.4f, new Vector2(msz, msz * 0.8f) * 0.8f);
                if (RectOnRoad(q, 1f) || Wet(c) || Roundabouts.Any(rb => rb.Town == s && q.Grow(rb.Radius + 3f).HasPoint(rb.Center))) continue;
                market = q; break;
            }
        if (market.Size != Vector2.Zero) Squares.Add(new TownSquare { Town = s, Rect = market, Kind = SquareKind.Marktplatz });
        // 2) Grünflächen: Park(s) zwischen Zentrum und Wohngebiet, Spielplätze im Wohngebiet (vor den Grundstücken reservieren)
        int parks = city ? 3 : 1 + (r.Chance(0.6) ? 1 : 0);
        PlaceGreens(s, r, streets, GreenKind.Park, parks, city ? new Vector2(48, 36) : new Vector2(36, 28), 0.3f, 0.75f);
        PlaceGreens(s, r, streets, GreenKind.Spielplatz, city ? 3 : 1, new Vector2(16, 14), 0.45f, 0.9f);
        // 3) Kirche am Markt, Supermarkt mit Parkplatz an einer Hauptstraße
        bool church = r.Chance(city ? 0.75 : 0.9), market2 = r.Chance(city ? 0.95 : 0.8);
        foreach (var (p, n, st) in StreetSpots(s, streets, r, 6f).OrderBy(x => x.p.DistanceTo(market.Size != Vector2.Zero ? market.GetCenter() : s.Pos)))
        {
            if (!church) break;
            var (lot, side) = LotAt(p, n, st.Width / 2, r.Range(19f, 22f), r.Range(29f, 33f));
            if (!LotUsable(s, lot)) continue;
            bool alongX = side is 0 or 2;
            float lw = alongX ? lot.Size.X : lot.Size.Y, w = lw - 8f, d = (alongX ? lot.Size.Y : lot.Size.X) - 6f;
            var b = PlaceRect(s, BuildingKind.Church, InLot(lot, side, 2f, 4f, w, d), 9f, r, District.Zentrum, true, side);
            if (b == null) continue;
            var pc = AddParcel(s, b, lot, LotUse.Kirche); pc.Front = null; pc.Back = FenceKind.Maschendraht;
            church = false;
            // Friedhof hinter oder neben der Kirche
            PlaceGreens(s, r, streets, GreenKind.Friedhof, 1, new Vector2(30, 24), 0f, 0.9f, lot.GetCenter());
        }
        foreach (var (p, n, st) in StreetSpots(s, streets, r, 6f).Where(x => x.st.Name.StartsWith("Haupt") || x.st.Class != RoadClass.Ortsstrasse).OrderBy(x => MathF.Abs(x.p.DistanceTo(s.Pos) - s.Radius * 0.35f)))
        {
            if (!market2) break;
            float w = r.Range(26f, 34f), d = r.Range(20f, 24f), park = r.Range(16f, 20f);
            var (lot, side) = LotAt(p, n, st.Width / 2, w + 4f, d + park + 2f);
            if (!LotUsable(s, lot)) continue;
            var b = PlaceRect(s, BuildingKind.Shop, InLot(lot, side, park + 1f, 2f, w, d), 6.2f, r, District.Zentrum, true, side);
            if (b == null) continue;
            var pc = AddParcel(s, b, lot, LotUse.Supermarkt); pc.Front = null; pc.Back = FenceKind.Maschendraht;
            Squares.Add(new TownSquare { Town = s, Rect = InLot(lot, side, 0f, 0f, w + 4f, park), Kind = SquareKind.Parkplatz });
            market2 = false;
        }
        // 4) Grundstücke entlang aller Straßen, beidseitig, Art nach Bezirk
        foreach (var st in streets)
            foreach (int sgn in new[] { 1, -1 })
            {
                float carry = r.Range(4f, 10f);
                for (int k = 0; k < st.Points.Count - 1; k++)
                {
                    var a = st.Points[k]; var b = st.Points[k + 1];
                    float l = a.DistanceTo(b);
                    for (float t = carry; t < l; )
                    {
                        var p = a.Lerp(b, t / MathF.Max(l, 1e-3f));
                        var tan = (b - a).Normalized(); var n = new Vector2(-tan.Y, tan.X) * sgn;
                        var dist = DistrictAt(s, p, city);
                        float w = dist switch { District.Zentrum => r.Range(11f, 15f), District.Gewerbe => r.Range(22f, 28f), District.Industrie => r.Range(34f, 46f), _ => city ? r.Range(14f, 17f) : r.Range(15f, 20f) };
                        float d = dist switch { District.Zentrum => r.Range(16f, 22f), District.Gewerbe => r.Range(26f, 32f), District.Industrie => r.Range(30f, 38f), _ => r.Range(24f, 30f) };
                        // schräge Straße: Grundstück so weit zurücksetzen, bis die Fahrbahn frei ist (größerer Vorgarten)
                        Rect2 lot = default; int side = 0; bool ok = false;
                        for (float back = 0; back <= 8f && !ok; back += 2f)
                        {
                            (lot, side) = LotAt(p, n, st.Width / 2, w, d, back);
                            if (RectOnRoad(lot, 0.3f)) continue;
                            ok = LotUsable(s, lot);
                            if (!ok) break;
                        }
                        if (ok)
                        {
                            switch (dist)
                            {
                                case District.Zentrum: if (city) CityLot(s, r, lot, side); else ShopLot(s, r, lot, side); break;
                                case District.Gewerbe: WorkshopLot(s, r, lot, side); break;
                                case District.Industrie: IndustryYard(s, r, lot, side); break;
                                default: HomeLot(s, r, lot, side, city ? 0.35 : 0.45, false); break;
                            }
                            t += w * 0.9f;
                        }
                        else t += 3f;
                    }
                    carry = 0;
                }
            }
        // Wendehämmer als kleine befestigte Plätze
        foreach (var (ts, p) in _turnArounds.Where(x => x.s == s))
        {
            var q = new Rect2(p - new Vector2(9, 9), new Vector2(18, 18));
            if (!Overlaps(s, q, 0.5f) && !Parcels.Any(pc => pc.Town == s && pc.Rect.Intersects(q))) Squares.Add(new TownSquare { Town = s, Rect = q, Kind = SquareKind.Wendehammer });
        }
    }

    private IEnumerable<(Vector2 p, Vector2 n, Road st)> StreetSpots(Settlement s, List<Road> streets, Rng r, float step)
    {
        var list = new List<(Vector2, Vector2, Road)>();
        foreach (var st in streets)
            for (int k = 0; k < st.Points.Count - 1; k++)
            {
                var a = st.Points[k]; var b = st.Points[k + 1]; float l = a.DistanceTo(b);
                var tan = (b - a).Normalized(); var n = new Vector2(-tan.Y, tan.X);
                for (float t = 0; t < l; t += step) { var p = a.Lerp(b, t / MathF.Max(l, 1e-3f)); if (_inside[s](p)) { list.Add((p, n, st)); list.Add((p, -n, st)); } }
            }
        return list;
    }

    private void PlaceGreens(Settlement s, Rng r, List<Road> streets, GreenKind kind, int count, Vector2 size, float relMin, float relMax, Vector2? near = null)
    {
        var spots = StreetSpots(s, streets, r, 10f).Where(x => { float rel = x.p.DistanceTo(s.Pos) / s.Radius; return rel >= relMin && rel <= relMax; });
        spots = near is Vector2 nr ? spots.OrderBy(x => x.p.DistanceTo(nr)) : spots.OrderBy(_ => r.Range(0, 1));
        int made = 0;
        foreach (var (p, n, st) in spots)
        {
            if (made >= count || near != null && p.DistanceTo(near.Value) > 60f) break;
            var sz = r.Chance(0.5) ? size : new Vector2(size.Y, size.X);
            var (lot, side) = LotAt(p, n, st.Width / 2, sz.X, sz.Y);
            if (!LotUsable(s, lot)) continue;
            if (Greens.Any(g => g.Town == s && g.Kind == kind && g.Rect.GetCenter().DistanceTo(lot.GetCenter()) < 120f)) continue;
            Greens.Add(new TownGreen { Town = s, Rect = lot, Kind = kind });
            made++;
        }
    }

    private void CityLot(Settlement s, Rng r, Rect2 lot, int side)
    {
        var b = PlaceRect(s, BuildingKind.CityBlock, lot.Grow(-0.8f), MathF.Round((14f + 24f * r.Range(0.4f, 1f)) / 3.1f) * 3.1f, r, District.Zentrum, false, side);
        if (b == null) return;
        b.Ruined = r.Chance(0.55);
        var p = AddParcel(s, b, lot, LotUse.Laden); p.Front = null; p.Back = FenceKind.Bretterzaun;
    }

    private void IndustryYard(Settlement s, Rng r, Rect2 lot, int side)
    {
        bool alongX = side is 0 or 2;
        float len = alongX ? lot.Size.X : lot.Size.Y, across = alongX ? lot.Size.Y : lot.Size.X;
        float w = MathF.Min(len - 6f, r.Range(18f, 30f)), d = MathF.Min(across - 14f, r.Range(14f, 20f));
        if (w < 10f || d < 10f) return;
        var kind = r.Chance(0.7) ? BuildingKind.Warehouse : BuildingKind.Workshop;
        var b = PlaceRect(s, kind, InLot(lot, side, across - d - 2f, (len - w) / 2, w, d), kind == BuildingKind.Warehouse ? r.Range(6.5f, 8f) : 4.6f, r, District.Industrie, true, side);
        if (b == null) return;
        var p = AddParcel(s, b, lot, LotUse.Industrie); p.Front = r.Chance(0.5) ? FenceKind.Bauzaun : FenceKind.Maschendraht; p.FrontLow = false; p.Back = FenceKind.Maschendraht;
        Squares.Add(new TownSquare { Town = s, Rect = InLot(lot, side, 1f, 2f, len - 4f, MathF.Max(6f, across - d - 5f)), Kind = SquareKind.Werkhof });
    }

    /// <summary>Dorf: Seitenstraßen als geschwungene Wege nach Gelände statt gerader Stichstraßen.</summary>
    private void VillageLane31(Settlement s, Vector2 dir, Rng shared)
    {
        var r = new Rng(Rng.Mix(SeedHash, (ulong)s.Id * 7 + (ulong)(dir.X * 3 + dir.Y * 5 + 10) + 0x1A4E));
        var inside = (Func<Vector2, bool>)(p => p.DistanceTo(s.Pos) < s.Radius * 0.92f);
        var near = Roads.Where(rd => rd.Points.Any(q => q.DistanceTo(s.Pos) < s.Radius)).ToList();
        var path = Trace(s, s.Pos + dir * 6f, dir, s.Radius * 0.85f, near, inside, r, 0.7f, 0);
        float len = 0; for (int k = 1; k < path.Count; k++) len += path[k].DistanceTo(path[k - 1]);
        if (path.Count > 3 && len > s.Radius * 0.5f) AddStreetPath(s, path, 5f, "Dorfstraße");
        else AddStreet(s, s.Pos + dir * 6f, s.Pos + dir * s.Radius * 0.85f, 5f);   // Gelände lässt keinen Bogen zu: gerade wie bisher
    }
}
