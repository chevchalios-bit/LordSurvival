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

public readonly struct TownTree { public readonly Vector2 P; public readonly bool Pine; public readonly float Scale; public TownTree(Vector2 p, bool pine, float s) { P = p; Pine = pine; Scale = s; } }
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
    /// <summary>Bäume im Ort (ab 3.1): Parks mit Wegekreuz, Friedhofsrand, Kreisverkehrsinsel, Hausgärten. TerrainManager setzt sie je Chunk.</summary>
    public readonly List<TownTree> TownTrees = new();
    private Dictionary<long, List<int>> _townTreeChunks;
    public IEnumerable<(TownTree t, int idx)> TownTreesInChunk(int cx, int cz, float chunk)
    {
        if (_townTreeChunks == null)
        {
            _townTreeChunks = new();
            for (int k = 0; k < TownTrees.Count; k++)
            {
                long key = ((long)(int)MathF.Floor((TownTrees[k].P.X + Half) / chunk) << 32) | (uint)(int)MathF.Floor((TownTrees[k].P.Y + Half) / chunk);
                if (!_townTreeChunks.TryGetValue(key, out var l)) _townTreeChunks[key] = l = new List<int>();
                l.Add(k);
            }
        }
        if (_townTreeChunks.TryGetValue(((long)cx << 32) | (uint)cz, out var list)) foreach (int k in list) yield return (TownTrees[k], k);
    }

    private void PlantTownTrees31()
    {
        var r = new Rng(Rng.Mix(SeedHash, 0x7EE_31));
        var blocked = new List<Rect2>();
        foreach (var p in Parcels) { blocked.Add(p.Building.Plot.Grow(2.5f)); foreach (var o in p.Extra) blocked.Add(o.Plot.Grow(2f)); }
        foreach (var q in Squares) blocked.Add(q.Rect.Grow(1f));
        foreach (var st in Settlements) if (st.Type is not SettlementType.Farm) foreach (var b in st.Buildings) blocked.Add(b.Plot.Grow(2f));
        bool Free(Vector2 v, float clear) => !blocked.Any(b => b.HasPoint(v)) && DistanceToRoad(v, out var rd) > (rd?.Width ?? 0) * 0.5f + clear && !Wet(v);
        void Add(Vector2 v, bool pine, float sc) { TownTrees.Add(new TownTree(v, pine, sc)); blocked.Add(new Rect2(v - new Vector2(2.5f, 2.5f), new Vector2(5f, 5f))); }
        foreach (var g in Greens)
        {
            var c = g.Rect.GetCenter();
            if (g.Kind == GreenKind.Park)
            {
                // lockerer Baumbestand, Wegekreuz in der Mitte frei, einzelne Lichtungen
                for (float x = g.Rect.Position.X + 3f; x < g.Rect.End.X - 2f; x += 7f)
                    for (float z = g.Rect.Position.Y + 3f; z < g.Rect.End.Y - 2f; z += 7f)
                    {
                        var v = new Vector2(x + r.Range(-2f, 2f), z + r.Range(-2f, 2f));
                        if (MathF.Abs(v.X - c.X) < 2.5f || MathF.Abs(v.Y - c.Y) < 2.5f || r.Chance(0.35)) continue;
                        if (Free(v, 3f)) Add(v, r.Chance(0.2), r.Range(0.8f, 1.25f));
                    }
            }
            else if (g.Kind == GreenKind.Friedhof)
            {
                // Bäume entlang der Friedhofsmauer innen
                for (float a = 4f; a < g.Rect.Size.X - 3f; a += 9f)
                    foreach (float z in new[] { g.Rect.Position.Y + 2f, g.Rect.End.Y - 2f })
                    { var v = new Vector2(g.Rect.Position.X + a, z); if (Free(v, 3f)) Add(v, r.Chance(0.5), r.Range(0.85f, 1.15f)); }
            }
            else if (g.Kind == GreenKind.Spielplatz && r.Chance(0.7))
            {
                var v = g.Rect.Position + new Vector2(2f, 2f);
                if (Free(v, 3f)) Add(v, false, r.Range(0.9f, 1.2f));
            }
        }
        foreach (var rb in Roundabouts)
            if (rb.Island >= 6f) TownTrees.Add(new TownTree(rb.Center, false, r.Range(0.9f, 1.15f)));
        // Hausgärten: etwa jeder zweite Wohngarten hat einen Baum hinter dem Haus
        foreach (var p in Parcels.Where(p => p.Use is LotUse.Wohnen or LotUse.Hof))
        {
            if (!r.Chance(p.Use == LotUse.Hof ? 0.7 : 0.5)) continue;
            var inner = p.Rect.Grow(-1.6f);
            if (inner.Size.X < 2 || inner.Size.Y < 2) continue;
            for (int k = 0; k < 6; k++)
            {
                var v = inner.Position + new Vector2(r.Range(0, inner.Size.X), r.Range(0, inner.Size.Y));
                if (Free(v, 2.5f)) { Add(v, r.Chance(0.25), r.Range(0.7f, 1.05f)); break; }
            }
        }
    }

    /// <summary>Ortsstraßen je Ort als Linienzug (für Grundstücke entlang der Straße), inklusive Ortsdurchfahrten.</summary>
    private readonly Dictionary<Settlement, List<Road>> _townStreets = new();
    private readonly Dictionary<Settlement, Func<Vector2, bool>> _inside = new();
    private readonly List<(Settlement s, Vector2 p)> _turnArounds = new();

    /// <summary>Umrissfaktor je Richtung (0,7–1,1): ausgefranster Ortsrand statt Kreis. Dieselben Zufallswerte wie der Straßenplan.</summary>
    private Func<float, float> OutlineShape(Settlement s)
    {
        var r = new Rng(Rng.Mix(SeedHash, (ulong)s.Id + 0x0F6A_31));
        float p1 = r.Range(0, MathF.Tau), p2 = r.Range(0, MathF.Tau), p3 = r.Range(0, MathF.Tau);
        float a1 = r.Range(0.05f, 0.12f), a2 = r.Range(0.04f, 0.09f), a3 = r.Range(0.02f, 0.05f);
        return th => MathF.Min(1f, 0.86f + a1 * MathF.Sin(2 * th + p1) + a2 * MathF.Sin(3 * th + p2) + a3 * MathF.Sin(5 * th + p3));
    }

    /// <summary>Ab ls-gen-3.1 (Bau/Welt R51 P1 „Kreisring“): Wald endet nicht als Kreis um den Ort, sondern entlang des ausgefransten
    /// Umrisses mit gezacktem, lichter werdendem Saum. Vor 3.1 bleibt die alte Kreisgrenze (Radius + 10 m).</summary>
    public bool TreeCleared(float x, float z)
    {
        if (!TownPlan31) return SettlementAt(x, z, 10f) != null;
        var shapes = _treeShapes.Value;
        var p = new Vector2(x, z);
        for (int i = 0; i < Settlements.Count; i++)
        {
            var s = Settlements[i];
            var v = p - s.Pos; float d = v.Length();
            if (d > s.Radius + 40f)
            {
                // Bauten weit draußen (Tankstelle an der Umgehung, Hof am Rand): Grundstück trotzdem frei (Bild-QS S-Straße)
                if (d < s.Radius + 300f && s.Buildings.Any(b => b.Plot.Grow(3f).HasPoint(p) || b.Lot.Size.X > 0 && b.Lot.Grow(1f).HasPoint(p))) return true;
                continue;
            }
            float th = MathF.Atan2(v.Y, v.X);
            // gezackter Saum: Zufallswert je 6°-Sektor, linear zwischen den Sektoren (± 14 m)
            float sec = (th + MathF.PI) / MathF.Tau * 60f; int a = (int)sec; float fr = sec - a;
            float j0 = Hash01(s.Id, a % 60), j1 = Hash01(s.Id, (a + 1) % 60);
            // kräftige Ausbuchtungen (2–3 Lappen): Wald reicht stellenweise bis an die Grundstücke heran, anderswo weite Felder
            float p1 = Hash01(s.Id, 101) * MathF.Tau, p2 = Hash01(s.Id, 102) * MathF.Tau, p3 = Hash01(s.Id, 103) * MathF.Tau;
            float lobes = Math.Clamp(0.82f + 0.22f * MathF.Sin(2 * th + p1) + 0.14f * MathF.Sin(3 * th + p2) + 0.08f * MathF.Sin(7 * th + p3), 0.5f, 1.15f);
            float edge = s.Radius * MathF.Min(lobes, shapes[i](th) + 0.15f) + (j0 + (j1 - j0) * fr - 0.5f) * 36f;
            if (d < s.Radius * 0.4f || d < edge - 12f) return true;
            // Saum: Bäume dünnen zum Ort hin aus
            float keep = Math.Clamp((d - edge + 12f) / 26f, 0f, 1f);
            if (keep < 1f && Hash01(BitConverter.SingleToInt32Bits(x), BitConverter.SingleToInt32Bits(z)) > keep) return true;
            // nie in Gebäuden, Grundstücken oder auf dem Ortsboden (auch Höfe außerhalb des Umrisses)
            if (s.Buildings.Any(b => b.Plot.Grow(3f).HasPoint(p) || b.Lot.Size.X > 0 && b.Lot.Grow(1f).HasPoint(p))) return true;
            if (Parcels.Any(q => q.Town == s && q.Rect.HasPoint(p))) return true;
        }
        return false;
    }

    private Lazy<Func<float, float>[]> _treeShapes => _treeShapesF ??= new Lazy<Func<float, float>[]>(() => Settlements.Select(OutlineShape).ToArray(), true);
    private Lazy<Func<float, float>[]> _treeShapesF;

    private float Hash01(int a, int b) => (float)(Rng.Mix(SeedHash ^ 0x7EE_31, (ulong)(uint)a * 0x9E3779B1UL + (uint)b) % 100000UL) / 100000f;

    private Func<Vector2, bool> Outline(Settlement s, Rng r, float lim)
    {
        for (int k = 0; k < 6; k++) r.Range(0, 1);   // gleiche Ziehungen wie OutlineShape (Reihenfolge des Straßenplans bleibt)
        var f = OutlineShape(s);
        return p =>
        {
            var d = p - s.Pos;
            return d.Length() <= lim * f(MathF.Atan2(d.Y, d.X));
        };
    }

    /// <summary>Ab ls-gen-3.1: Ortsgelände nur im Kern ganz eben, nach außen bleibt bis 40 % des Reliefs (Ort schmiegt sich an);
    /// Erdboden nur innerhalb des ausgefransten Umrisses und weich auslaufend, kein Kreis mehr.</summary>
    private void StampSettlement31(Settlement s, float blend)
    {
        var shape = OutlineShape(s);
        float outer = s.Radius + blend;
        bool town = s.Type is SettlementType.Town or SettlementType.City;
        float keep = town ? 0.3f : 0.4f;
        int i0 = Math.Max(0, (int)((s.Pos.X - outer + Half) / Cell)), i1 = Math.Min(N - 1, (int)((s.Pos.X + outer + Half) / Cell) + 1);
        int j0 = Math.Max(0, (int)((s.Pos.Y - outer + Half) / Cell)), j1 = Math.Min(N - 1, (int)((s.Pos.Y + outer + Half) / Cell) + 1);
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                float x = -Half + i * Cell, z = -Half + j * Cell;
                var v = new Vector2(x, z) - s.Pos;
                float d = v.Length();
                if (d > outer) continue;
                float edge = s.Radius * shape(MathF.Atan2(v.Y, v.X));
                float tIn = 1f - keep * Smooth(Math.Clamp((d - edge * 0.4f) / (edge * 0.6f), 0f, 1f));
                float t = d < edge ? tIn : (1f - keep) * (1f - Smooth(Math.Clamp((d - edge) / (blend + s.Radius - edge), 0f, 1f)));
                int k = j * N + i;
                _h[k] = _h[k] + (s.BaseHeight - _h[k]) * t;
                float dm = (town ? 0.55f : 0.7f) * 0.75f;
                float fade = 1f - Smooth(Math.Clamp((d - edge * 0.75f) / (edge * 0.3f), 0f, 1f));
                if (fade > 0) _dirt[k] = (byte)Math.Max(_dirt[k], (int)(255 * dm * (1f - d / edge * 0.5f) * fade));
            }
    }

    private bool Wet(Vector2 p) => HasWater && WaterDepth(p.X, p.Y) > 0.05f;

    /// <summary>Straßennetz einer Kleinstadt oder Stadt: Ortsdurchfahrten bis zur Mitte, Kreisverkehr, Seitenstraßen nach Gelände.</summary>
    private void PlanTownOrganic31(Settlement s, Rng shared)
    {
        _industryDir[s] = MainApproach(s, shared);
        FlattenIndustrySector31(s, _industryDir[s]);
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
        // im Ort dem (eingeebneten) Ortsgelände folgen, außerhalb weich in die alte Gradiente übergehen
        for (int k = 0; k < rd.Points.Count; k++)
        {
            float d = rd.Points[k].DistanceTo(s.Pos);
            float t = 1f - Smooth(Math.Clamp((d - s.Radius) / 25f, 0f, 1f));
            if (t > 0) rd.Heights[k] += (Height(rd.Points[k].X, rd.Points[k].Y) - rd.Heights[k]) * t;
        }
        rd.Heights[^1] = Height(rd.Points[^1].X, rd.Points[^1].Y);
        for (int k = rd.Points.Count - 2; k >= 0; k--)
        {
            float d = rd.Points[k].DistanceTo(rd.Points[k + 1]) * g;
            rd.Heights[k] = Math.Clamp(rd.Heights[k], rd.Heights[k + 1] - d, rd.Heights[k + 1] + d);
        }
        if (atStart) { rd.Points.Reverse(); rd.Heights.Reverse(); }
    }

    /// <summary>Gewerbe und Industrie brauchen große ebene Höfe: in Richtung der Hauptzufahrt wird das Ortsgelände ganz eben.</summary>
    private void FlattenIndustrySector31(Settlement s, Vector2 dir)
    {
        float outer = s.Radius + 20f;
        int i0 = Math.Max(0, (int)((s.Pos.X - outer + Half) / Cell)), i1 = Math.Min(N - 1, (int)((s.Pos.X + outer + Half) / Cell) + 1);
        int j0 = Math.Max(0, (int)((s.Pos.Y - outer + Half) / Cell)), j1 = Math.Min(N - 1, (int)((s.Pos.Y + outer + Half) / Cell) + 1);
        for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                var v = new Vector2(-Half + i * Cell, -Half + j * Cell) - s.Pos;
                float d = v.Length();
                if (d > outer || d < 1f) continue;
                float a = Smooth(Math.Clamp((v.Normalized().Dot(dir) - 0.3f) / 0.3f, 0f, 1f));
                float rad = 1f - Smooth(Math.Clamp((d - s.Radius) / 20f, 0f, 1f));
                float t = a * rad;
                if (t <= 0) continue;
                int k = j * N + i;
                _h[k] += (s.BaseHeight - _h[k]) * t;
            }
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
        // Steigung auf das Maß der Ortsstraße begrenzen (vor- und rückwärts); das Gelände folgt beim Einprägen der Straße
        float g = MaxGrade(RoadClass.Ortsstrasse) * 0.95f;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int k = 1; k < road.Points.Count; k++) { float l = road.Points[k].DistanceTo(road.Points[k - 1]) * g; road.Heights[k] = Math.Clamp(road.Heights[k], road.Heights[k - 1] - l, road.Heights[k - 1] + l); }
            for (int k = road.Points.Count - 2; k >= 0; k--) { float l = road.Points[k].DistanceTo(road.Points[k + 1]) * g; road.Heights[k] = Math.Clamp(road.Heights[k], road.Heights[k + 1] - l, road.Heights[k + 1] + l); }
        }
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

    private bool LotUsable(Settlement s, Rect2 lot)
    {
        if (lot.GetCenter().DistanceTo(s.Pos) > s.Radius - 3f) return false;
        if (!LotFree(s, lot)) return false;
        if (Overlaps(s, lot, 0.5f)) return false;
        if (Greens.Any(g => g.Town == s && g.Rect.Intersects(lot))) return false;
        if (Roundabouts.Any(rb => rb.Town == s && lot.Grow(rb.Radius + 4f).HasPoint(rb.Center))) return false;
        float h0 = float.MaxValue, h1 = float.MinValue;
        foreach (var q in new[] { lot.Position, lot.End, new Vector2(lot.Position.X, lot.End.Y), new Vector2(lot.End.X, lot.Position.Y), lot.GetCenter() })
        {
            if (Wet(q)) return false;
            float h = Height(q.X, q.Y); h0 = MathF.Min(h0, h); h1 = MathF.Max(h1, h);
        }
        if (h1 - h0 >= 3.5f) return false;
        return true;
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
        // 3b) Supermarkt und öffentliche Großbauten (Welt 8.12.): Maße für die Bau-Threads, Lot mit Zufahrtsseite zur Straße
        _ = market2;
        int nMarkets = city ? (r.Chance(0.5) ? 2 : 1) : 1;
        for (int k = 0; k < nMarkets; k++) PlaceCivic(s, r, streets, Civics[BuildingKind.Supermarket]);
        PlaceCivic(s, r, streets, Civics[BuildingKind.FireStation]);
        PlaceCivic(s, r, streets, Civics[BuildingKind.Police]);
        int nSchools = city && r.Chance(0.5) ? 2 : 1;
        for (int k = 0; k < nSchools; k++) PlaceCivic(s, r, streets, Civics[BuildingKind.School]);
        if (city) PlaceCivic(s, r, streets, Civics[BuildingKind.Hospital]);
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
        // Kein Platz für Hallen (Hanglage): kleinere Höfe an der Hauptzufahrt nachsetzen
        if (!s.Buildings.Any(b => b.District == District.Industrie))
        {
            var ind = _industryDir[s]; int placed = 0;
            foreach (var (p, n, st) in StreetSpots(s, streets, r, 5f).Where(x => (x.p - s.Pos).Normalized().Dot(ind) > 0.45f && x.p.DistanceTo(s.Pos) > s.Radius * 0.35f)
                         .OrderByDescending(x => (x.p - s.Pos).Normalized().Dot(ind)))
            {
                if (placed >= 2) break;
                float lw = r.Range(26f, 32f), ld = r.Range(24f, 30f);
                Rect2 lot = default; int side = 0; bool ok = false;
                for (float back = 0; back <= 14f && !ok; back += 2f)
                {
                    (lot, side) = LotAt(p, n, st.Width / 2, lw, ld, back);
                    ok = !RectOnRoad(lot, 0.3f) && LotUsable(s, lot);
                }
                if (!ok) continue;
                int before = s.Buildings.Count;
                IndustryYard(s, r, lot, side);
                if (s.Buildings.Count > before) placed++;
            }
        }
        // Wendehämmer als kleine befestigte Plätze
        foreach (var (ts, p) in _turnArounds.Where(x => x.s == s))
        {
            var q = new Rect2(p - new Vector2(9, 9), new Vector2(18, 18));
            if (!Overlaps(s, q, 0.5f) && !Parcels.Any(pc => pc.Town == s && pc.Rect.Intersects(q))) Squares.Add(new TownSquare { Town = s, Rect = q, Kind = SquareKind.Wendehammer });
        }
    }

    /// <summary>Maße der Großbauten im Ort (B entlang der Straße × T, je in m), Vorfläche zur Straße und Hof hinten.</summary>
    public sealed record CivicSpec(BuildingKind Kind, float WMin, float WMax, float DMin, float DMax, float Front, float Back, float Height,
        SquareKind? FrontSq, SquareKind? BackSq, float Rel, bool Main, LotUse Use, District District, FenceKind? Fence);

    public static readonly Dictionary<BuildingKind, CivicSpec> Civics = new()
    {
        // Supermarkt: Halle 25–40 × 20–30, Parkplatz mit 2–4 Reihen vorn (je Reihe 5 m Stellplatz, Fahrgasse 6 m), Anlieferung hinten
        [BuildingKind.Supermarket] = new(BuildingKind.Supermarket, 25, 40, 20, 30, 17, 8, 6.2f, SquareKind.Parkplatz, SquareKind.Anlieferung, 0.4f, true, LotUse.Supermarkt, District.Zentrum, FenceKind.Maschendraht),
        // Feuerwache 16–20 × 14–18 mit 10 m Ausfahrt vorn
        [BuildingKind.FireStation] = new(BuildingKind.FireStation, 16, 20, 14, 18, 10, 3, 7.4f, SquareKind.Werkhof, null, 0.35f, true, LotUse.Oeffentlich, District.Zentrum, FenceKind.Maschendraht),
        // Polizei 20–28 × 15–22 (Großbauten-Thread 8.12.: Mittelflur, Zellen, Fahrzeughalle), Stellplätze vorn, Hof hinten
        [BuildingKind.Police] = new(BuildingKind.Police, 20, 28, 15, 22, 8, 6, 6.2f, SquareKind.Parkplatz, SquareKind.Werkhof, 0.3f, true, LotUse.Oeffentlich, District.Zentrum, FenceKind.Gitter),
        // Schule 25–40 × 15–20 mit Schulhof hinten (später Sportplatz)
        [BuildingKind.School] = new(BuildingKind.School, 25, 40, 15, 20, 4, 20, 6.2f, null, SquareKind.Schulhof, 0.55f, false, LotUse.Oeffentlich, District.Wohnen, FenceKind.Gitter),
        // Krankenhaus 30–45 × 20–30, drei Geschosse, Parkplatz vorn, Anlieferung hinten
        [BuildingKind.Hospital] = new(BuildingKind.Hospital, 30, 45, 20, 30, 14, 8, 9.3f, SquareKind.Parkplatz, SquareKind.Anlieferung, 0.5f, true, LotUse.Oeffentlich, District.Zentrum, FenceKind.Gitter),
    };

    /// <summary>Großbau an einer Straße: erst Hauptstraßen, dann alle; große Maße zuerst, bei Hanglage kleiner bis zum Mindestmaß.</summary>
    private Building PlaceCivic(Settlement s, Rng r, List<Road> streets, CivicSpec c)
    {
        float w0 = MathF.Round(r.Range(c.WMin, c.WMax)), d0 = MathF.Round(r.Range(c.DMin, c.DMax));
        float front = c.Kind == BuildingKind.Supermarket ? new[] { 17f, 22f, 28f }[r.Int(0, 3)] : c.Front;   // 2, 3 oder 4 Parkreihen
        foreach (bool mainOnly in c.Main ? new[] { true, false } : new[] { false })
            foreach (float shrink in new[] { 1f, 0.8f, 0f })
            {
                float w = MathF.Round(c.WMin + (w0 - c.WMin) * shrink), d = MathF.Round(c.DMin + (d0 - c.DMin) * shrink);
                float fr = shrink == 0f && c.Kind == BuildingKind.Supermarket ? 17f : front;
                var spots = StreetSpots(s, streets, r, 6f).Where(x => !mainOnly || x.st.Name.StartsWith("Haupt") || x.st.Class != RoadClass.Ortsstrasse)
                    .Where(x => !s.Buildings.Any(o => o.Kind == c.Kind && o.Center.DistanceTo(x.p) < s.Radius * 0.6f))
                    .OrderBy(x => MathF.Abs(x.p.DistanceTo(s.Pos) - s.Radius * c.Rel));
                foreach (var (p, n, st) in spots)
                {
                    Rect2 lot = default; int side = 0; bool ok = false;
                    for (float back = 0; back <= 10f && !ok; back += 2f)
                    {
                        (lot, side) = LotAt(p, n, st.Width / 2, w + 4f, fr + d + c.Back + 1f, back);
                        ok = !RectOnRoad(lot, 0.3f) && LotUsable(s, lot);
                    }
                    if (!ok) continue;
                    var b = PlaceRect(s, c.Kind, InLot(lot, side, fr, 2f, w, d), c.Height, r, c.District, true, side);
                    if (b == null) continue;
                    var pc = AddParcel(s, b, lot, c.Use); pc.Front = null; pc.Back = c.Fence ?? FenceKind.Maschendraht;
                    if (c.FrontSq is SquareKind fq) Squares.Add(new TownSquare { Town = s, Rect = InLot(lot, side, 0f, 0f, w + 4f, fr - 1f), Kind = fq });
                    if (c.BackSq is SquareKind bq) Squares.Add(new TownSquare { Town = s, Rect = InLot(lot, side, fr + d + 1.5f, 1f, w + 2f, c.Back - 2f), Kind = bq });
                    return b;
                }
            }
        return null;
    }

    /// <summary>Lord 9.12. (Prüfliste S-Straße): Haustür, Einfahrt und Parkplätze liegen an der Straßenseite. Ab 3.1 dreht diese Runde
    /// Häuser außerhalb der geplanten Ortsstraßen (Dorfränder, Weiler, Einzellagen), deren Tür keine Straße sieht, zur nächsten Straße.
    /// Scheunen und Schuppen bleiben zum Hof gerichtet.</summary>
    private List<(Vector2 a, Vector2 e, float hw)> _faceSegs;
    private float RayToRoad(Vector2 from, Vector2 dir, float max)
    {
            var segs = _faceSegs ??= Roads.Where(rd => !rd.Overgrown).SelectMany(rd => Enumerable.Range(0, Math.Max(0, rd.Points.Count - 1)).Select(k => (a: rd.Points[k], e: rd.Points[k + 1], hw: rd.Width / 2 + 0.5f))).ToList();
            var near = segs.Where(x => MathF.Min(x.a.DistanceTo(from), x.e.DistanceTo(from)) < max + x.a.DistanceTo(x.e)).ToList();
            for (float t = 0.5f; t < max; t += 0.5f)
            {
                var q = from + dir * t;
                foreach (var (a, e, hw) in near) { var ab = e - a; float u = Math.Clamp((q - a).Dot(ab) / MathF.Max(ab.LengthSquared(), 1e-4f), 0, 1); if ((a + ab * u).DistanceTo(q) < hw) return t; }
            }
            return float.MaxValue;
    }

    /// <summary>Garage nur, wenn vor dem Tor eine Straße liegt (S-Straße): Tor auf Höhe der Hausfront an der Garagenseite.</summary>
    private void DropBlindGarages31()
    {
        _faceSegs = null;
        foreach (var b in Settlements.SelectMany(t => t.Buildings).Where(x => x.GarageSide >= 0))
        {
            var fp = b.Plot; var o = SideOut(b.DoorSide); var g = SideOut(b.GarageSide);
            var front = fp.GetCenter() + o * ((b.DoorSide is 1 or 3 ? fp.Size.X : fp.Size.Y) / 2);
            var gate = front + g * ((b.GarageSide is 1 or 3 ? fp.Size.X : fp.Size.Y) / 2 + 2f);
            if (RayToRoad(gate, o, 50f) == float.MaxValue) b.GarageSide = -1;
        }
    }

    private void FaceRoads31(bool gasOnly = false)
    {
        _faceSegs = null;
        foreach (var s in Settlements.Where(x => gasOnly || x.Type is not (SettlementType.Town or SettlementType.City)))
            foreach (var b in s.Buildings.Where(x => x.Kind is not (BuildingKind.Barn or BuildingKind.Shed or BuildingKind.Stable or BuildingKind.Shelter) && (!gasOnly || x.Kind is BuildingKind.GasStation or BuildingKind.RestStop || s.Type is not (SettlementType.Town or SettlementType.City))).ToList())   // zweite Runde nach PlanBlockPois: auch Höfe/Hütten, deren Entwurf (Hof-Layout) die Tür noch versetzt hat   // Tankstellen und Gewerbe auch (Bau/Welt R64)
            {
                var fp = b.Plot;
                Vector2 SideMid(int sd) => sd switch { 0 => new Vector2(fp.GetCenter().X, fp.Position.Y), 1 => new Vector2(fp.End.X, fp.GetCenter().Y), 2 => new Vector2(fp.GetCenter().X, fp.End.Y), _ => new Vector2(fp.Position.X, fp.GetCenter().Y) };
                // Straße muss von der ganzen Wand aus zu sehen sein (die Tür sitzt irgendwo auf der Wand)
                bool Sees(int sd)
                {
                    var along = new Vector2(MathF.Abs(SideOut(sd).Y), MathF.Abs(SideOut(sd).X));
                    float half = MathF.Max(0, (sd is 0 or 2 ? fp.Size.X : fp.Size.Y) / 2 - 1.5f);
                    foreach (float o in new[] { 0f, -half, half }) if (RayToRoad(SideMid(sd) + along * o, SideOut(sd), 46f) == float.MaxValue) return false;   // 46 m ab Grundfläche (samt Veranda): von der Tür aus sicher < 50 m
                    return true;
                }
                // Tankstelle: Tür nur an einer Langseite, sonst passen Theke und Regal nicht (Code-QS R3, F6 9×6)
                bool ShortGas(int sd) => b.Kind == BuildingKind.GasStation && (sd is 0 or 2 ? b.Size.X : b.Size.Y) < (sd is 0 or 2 ? b.Size.Y : b.Size.X);
                if (Sees(b.DoorSide)) continue;
                int best = -1; float bd = float.MaxValue;
                for (int sd = 0; sd < 4; sd++) { if (!Sees(sd) || ShortGas(sd)) continue; float d = RayToRoad(SideMid(sd), SideOut(sd), 50f); if (d < bd) { bd = d; best = sd; } }
                if (best < 0)
                {
                    // keine Straße in Sicht (Weiler, Einzellage): Tür zur nächsten Straße drehen und eine Zufahrt anlegen;
                    // Welt 9.12.: über 150 m (Hütte, Waldhaus) schmaler Waldweg (2,5 m) statt Feldweg; Feldweg-Erdmaske, damit er sichtbar ist (Pfad-Maske 0,47 zu schwach)
                    RayToRoad(fp.GetCenter(), Vector2.Right, 0f); var segs = _faceSegs; var c = fp.GetCenter(); Vector2 np = c; float nd = float.MaxValue;
                    foreach (var (a, e, _) in segs) { var ab = e - a; float u = Math.Clamp((c - a).Dot(ab) / MathF.Max(ab.LengthSquared(), 1e-4f), 0, 1); var q = a + ab * u; float d = q.DistanceTo(c); if (d < nd) { nd = d; np = q; } }
                    // Welt 9.12.: liegt ein überwucherter Pfad näher, wird er vor dem Haus auf ~50 m wieder sichtbar (Waldweg, Erdmaske)
                    {
                        Road og = null; int oi = -1; float od = float.MaxValue;
                        foreach (var rd in Roads.Where(x => x.Overgrown))
                            for (int k = 0; k < rd.Points.Count; k++) { float d = rd.Points[k].DistanceTo(c); if (d < od) { od = d; og = rd; oi = k; } }
                        if (og != null && od < MathF.Min(nd, 60f))
                        {
                            var vis = new Road { Class = RoadClass.Feldweg, Width = 2.5f, Name = "Waldweg " + s.Name };
                            int k0 = oi, k1 = oi;
                            while (k0 > 0 && og.Points[k0 - 1].DistanceTo(c) < 55f) k0--;
                            while (k1 + 1 < og.Points.Count && og.Points[k1 + 1].DistanceTo(c) < 55f) k1++;
                            for (int k = k0; k <= k1; k++) { vis.Points.Add(og.Points[k]); vis.Heights.Add(og.Heights.Count > k ? og.Heights[k] : Height(og.Points[k].X, og.Points[k].Y)); }
                            if (vis.Points.Count >= 2)
                            {
                                Roads.Add(vis); StampRoad(vis, false); _faceSegs = null;
                                RayToRoad(c, Vector2.Right, 0f); segs = _faceSegs; nd = float.MaxValue;
                                foreach (var (a, e, _) in segs) { var ab = e - a; float u = Math.Clamp((c - a).Dot(ab) / MathF.Max(ab.LengthSquared(), 1e-4f), 0, 1); var q = a + ab * u; float d = q.DistanceTo(c); if (d < nd) { nd = d; np = q; } }
                                if (Sees(b.DoorSide)) continue;
                                best = -1; bd = float.MaxValue;
                                for (int sd = 0; sd < 4; sd++) { if (!Sees(sd)) continue; float d = RayToRoad(SideMid(sd), SideOut(sd), 50f); if (d < bd) { bd = d; best = sd; } }
                                if (best >= 0) { b.DoorSide = best; b.LotAccess = best; if (b.GarageSide == best || b.GarageSide == (best + 2) % 4) b.GarageSide = -1; continue; }
                            }
                        }
                    }
                    if (nd > 800f) { Log.AppendLine($"S-Straße: keine Straße unter 800 m für {b.Kind} bei {c}"); continue; }
                    var to = (np - c).Normalized();
                    bool Blocked(List<Vector2> pts)
                    {
                        for (int k = 0; k + 1 < pts.Count; k++)
                            for (float u = 0; u <= 1f; u += 0.02f) { var q = pts[k].Lerp(pts[k + 1], u); if (Settlements.Any(t => t.Buildings.Any(o => o != b && !(b.Lot.Size != Vector2.Zero && b.Lot.Intersects(o.Plot)) && o.Plot.Grow(1.0f).HasPoint(q))) || Wet(q)) return true; }   // Nebenbauten im eigenen Grundstück (Tankstellendach, Raststätte) sperren nicht
                        return false;
                    }
                    List<Vector2> route = null;
                    foreach (int sd in Enumerable.Range(0, 4).Where(sd => !ShortGas(sd)).OrderByDescending(sd => SideOut(sd).Dot(to)))
                    {
                        var start = SideMid(sd) + SideOut(sd) * 1.5f; var bend = start + SideOut(sd) * 6f;
                        foreach (var cand in new[] { new List<Vector2> { start, bend, np }, new List<Vector2> { start, np },
                                                     new List<Vector2> { start, bend, bend + (np - bend).Rotated(0.5f) * 0.5f, np }, new List<Vector2> { start, bend, bend + (np - bend).Rotated(-0.5f) * 0.5f, np },
                                                     new List<Vector2> { start, start + SideOut(sd) * 12f, bend + (np - bend).Rotated(1.0f) * 0.5f, np }, new List<Vector2> { start, start + SideOut(sd) * 12f, bend + (np - bend).Rotated(-1.0f) * 0.5f, np } })
                            if (!Blocked(cand)) { route = cand; best = sd; break; }
                        if (route != null) break;
                    }
                    if (route == null)
                        // Ausweg 1: Umweg über einen seitlich versetzten Zwischenpunkt (Nachbarhaus im Weiler steht im Weg)
                        foreach (int sd in Enumerable.Range(0, 4).OrderByDescending(sd => SideOut(sd).Dot(to)))
                        {
                            var start = SideMid(sd) + SideOut(sd) * 1.5f; var bend = start + SideOut(sd) * 4f;
                            var mid = (bend + np) / 2; var pp = (np - bend).Normalized().Orthogonal();
                            foreach (float off in new[] { 8f, -8f, 15f, -15f, 25f, -25f, 35f, -35f })
                            {
                                var cand = new List<Vector2> { start, bend, mid + pp * off, np };
                                if (!Blocked(cand)) { route = cand; best = sd; break; }
                            }
                            if (route != null) break;
                        }
                    if (route == null)
                        // Ausweg 2: gerade aus einer Wand bis zur Straße, die diese Wand sieht (auch wenn sie nicht die nächste ist)
                        foreach (int sd in Enumerable.Range(0, 4).OrderBy(sd => RayToRoad(SideMid(sd), SideOut(sd), 70f)))
                        {
                            var start = SideMid(sd) + SideOut(sd) * 1.5f; float t = RayToRoad(start, SideOut(sd), 70f);
                            if (t == float.MaxValue) continue;
                            var cand = new List<Vector2> { start, start + SideOut(sd) * (t + 1f) };
                            if (!Blocked(cand)) { route = cand; best = sd; break; }
                        }
                    if (route == null)
                    {
                        string why = "";
                        for (int sd = 0; sd < 4; sd++)
                        {
                            var st = SideMid(sd) + SideOut(sd) * 1.5f; float t = RayToRoad(st, SideOut(sd), 70f); if (t == float.MaxValue) continue;
                            for (float u = 0; u <= t + 1f; u += 0.5f) { var q = st + SideOut(sd) * u; var ob = Settlements.SelectMany(x => x.Buildings).FirstOrDefault(o => o != b && o.Plot.Grow(1f).HasPoint(q)); if (ob != null || Wet(q)) { why += $" Seite{sd}@{u:0}:{(ob != null ? ob.Kind.ToString() : "Wasser")}"; break; } }
                        }
                        Log.AppendLine($"S-Straße: keine Zufahrt für {b.Kind} bei {c} (nächste Straße {nd:0} m;{why})"); continue;
                    }
                    bool wood = nd > 150f;
                    var drive = new Road { Class = RoadClass.Feldweg, Width = wood ? 2.5f : 3.4f, Name = (wood ? "Waldweg " : "Hofzufahrt ") + s.Name };
                    // alle 2 m ein Punkt, Steigung vom Straßenanschluss aus auf das Maß der Wegklasse begrenzt
                    for (int k = 0; k + 1 < route.Count; k++)
                    {
                        int n = Math.Max(1, (int)(route[k].DistanceTo(route[k + 1]) / 2f));
                        for (int u = 0; u < n; u++) drive.Points.Add(route[k].Lerp(route[k + 1], u / (float)n));
                    }
                    drive.Points.Add(route[^1]);
                    foreach (var v in drive.Points) drive.Heights.Add(Height(v.X, v.Y));
                    float gmax = MaxGrade(drive.Class) * 0.9f;
                    for (int k = drive.Points.Count - 2; k >= 0; k--) { float l = drive.Points[k].DistanceTo(drive.Points[k + 1]) * gmax; drive.Heights[k] = Math.Clamp(drive.Heights[k], drive.Heights[k + 1] - l, drive.Heights[k + 1] + l); }
                    Roads.Add(drive);
                    StampRoad(drive, false);
                    _faceSegs = null;
                }
                b.DoorSide = best; b.LotAccess = best;
                if (b.GarageSide == best || b.GarageSide == (best + 2) % 4) b.GarageSide = -1;   // Garage nur an der Seitenwand, Tor nach vorn
            }
    }

    /// <summary>Lord 8.12. (Zielbilder Z01, Z19): Holzmasten mit durchhängenden Freileitungen entlang der Straßen in Orten und
    /// bis 120 m davor, je Straße auf einer Seite, alle 36–44 m; Hausanschlüsse von den Masten zu nahen Häusern.</summary>
    public const float PoleHeight = 7.8f;
    private void PlacePowerLines31(Rng r)
    {
        var houses = Settlements.SelectMany(t => t.Buildings).ToList();
        var used = new List<Vector2>();
        bool Clear(Vector3 a, Vector3 b, float sag, Building skip = null, float uMax = 0.95f)
        {
            for (float u = 0.05f; u <= uMax + 1e-4f; u += 0.05f)
            {
                var q = a.Lerp(b, u) - Vector3.Up * (4f * sag * u * (1f - u));
                if (houses.Any(h => h != skip && h.Footprint.Grow(0.3f).HasPoint(new Vector2(q.X, q.Z)) && q.Y < h.BaseY + h.Height + 1.5f)) return false;
                // Maßstab M-44: über der Fahrbahn ≥ 5,0 m, sonst ≥ 3,5 m über Gelände (am Hausanschluss das letzte Zehntel ausgenommen)
                float gap = q.Y - Height(q.X, q.Z);
                if (gap < (RoadMask(q.X, q.Z) > 0.3f ? 5.0f : 3.5f)) return false;
            }
            return true;
        }
        foreach (var rd in Roads.Where(x => x.Class is not (RoadClass.Autobahn or RoadClass.Rampe or RoadClass.Pfad or RoadClass.Umgehung) && !x.Name.StartsWith("Kreisverkehr")))
        {
            float sideSgn = r.Chance(0.5) ? 1f : -1f;
            float off = rd.Width / 2 + 1.6f;
            var run = new List<(Vector3 top, Vector2 dir)>();
            void Flush()
            {
                for (int k = 0; k + 1 < run.Count; k++)
                {
                    var (a, da) = run[k]; var (b, _) = run[k + 1];
                    if (new Vector2(a.X - b.X, a.Z - b.Z).Length() > 60f || !Clear(a, b, 0.7f)) continue;
                    var pa = new Vector3(-da.Y, 0, da.X);
                    foreach (float o in new[] { -0.7f, 0f, 0.7f })
                    {
                        var oa = pa * o;
                        float sg = 0.45f + 0.25f * MathF.Abs(o);
                        if (o != 0f && !Clear(a + oa, b + oa, sg)) continue;   // Außenleiter liegen 0,7 m daneben: eigene Prüfung (M-44)
                        PowerWires.Add((a + oa, b + oa, sg));
                    }
                }
                run.Clear();
            }
            float carry = r.Range(5f, 20f);
            for (int k = 0; k < rd.Points.Count - 1; k++)
            {
                var a = rd.Points[k]; var b = rd.Points[k + 1];
                float l = a.DistanceTo(b);
                if (l < 0.01f) continue;
                var dir = (b - a) / l; var n = new Vector2(-dir.Y, dir.X) * sideSgn;
                float t = carry;
                for (; t < l; t += r.Range(36f, 44f))
                {
                    var c = a.Lerp(b, t / l);
                    var near = Settlements.Where(x => x.Type is SettlementType.Village or SettlementType.Town or SettlementType.City or SettlementType.Hamlet)
                        .FirstOrDefault(x => x.Pos.DistanceTo(c) < x.Radius + 120f);
                    if (near == null) { Flush(); continue; }
                    Vector2? spot = null;
                    foreach (float shift in new[] { 0f, 4f, -4f, 8f, -8f })
                    {
                        var q = c + dir * shift + n * off;
                        if (RoadMask(q.X, q.Y) > 0.02f || Wet(q)) continue;
                        if (houses.Any(h => h.Plot.Grow(1.2f).HasPoint(q))) continue;
                        if (Squares.Any(sq => sq.Rect.Grow(0.5f).HasPoint(q))) continue;
                        if (RoadProps.Any(p0 => p0.Kind == PropKind.Wrack && p0.Pos.DistanceTo(q) < p0.Len / 2 + 2f)) continue;
                        if (used.Any(u => u.DistanceTo(q) < 12f)) continue;
                        spot = q; break;
                    }
                    if (spot is not Vector2 sp) { Flush(); continue; }
                    used.Add(sp);
                    float y = Height(sp.X, sp.Y);
                    // leichte Schieflage (verlassen, Z19), Querträger quer zur Straße
                    RoadProps.Add(new RoadProp { Kind = PropKind.Strommast, Pos = sp, Y = y, Dir = dir, Len = PoleHeight, Pitch = r.Range(-0.04f, 0.04f) });
                    run.Add((new Vector3(sp.X, y + PoleHeight - 0.25f, sp.Y), dir));
                    // Hausanschluss: nächstes Wohnhaus/Laden in 6–22 m
                    var hb = houses.Where(h => h.Kind is BuildingKind.House or BuildingKind.Farmhouse or BuildingKind.Shop or BuildingKind.Workshop)
                        .Select(h => (h, d: h.Footprint.GetCenter().DistanceTo(sp))).Where(x => x.d < 22f).OrderBy(x => x.d).FirstOrDefault();
                    if (hb.h != null && r.Chance(0.7))
                    {
                        var fp = hb.h.Footprint;
                        var hit = new Vector2(Math.Clamp(sp.X, fp.Position.X, fp.End.X), Math.Clamp(sp.Y, fp.Position.Y, fp.End.Y));
                        var wa = new Vector3(sp.X, y + PoleHeight - 1.1f, sp.Y); var wb = new Vector3(hit.X, hb.h.BaseY + 3.6f, hit.Y);
                        if (hit.DistanceTo(sp) > 4f && Clear(wa, wb, 0.35f, hb.h, 0.85f)) PowerWires.Add((new Vector3(sp.X, y + PoleHeight - 1.1f, sp.Y), new Vector3(hit.X, hb.h.BaseY + 3.6f, hit.Y), 0.35f));
                    }
                }
                carry = t - l;
            }
            Flush();
        }
    }

    /// <summary>Lord Z16 (Zielbilder 05/06): mehrere Wracks je 100 m Straße in Orten und an den Ausfallstraßen, am Rand, halb auf dem
    /// Gehweg, im Graben oder quer. Fahrzeugart nach Ortstyp in RoadProp.Text (Dorf: Traktor, Kleinbus, Limousine; Stadt mehr Bus, Lkw).
    /// Eine Fahrspur bleibt immer frei.</summary>
    private void PlaceTownWrecks31(Rng r)
    {
        string P(string[] a) => a[r.Int(0, a.Length)];
        string Pick(Settlement s) => s.Type switch
        {
            SettlementType.City => P(new[] { "Limousine", "Limousine", "Kombi", "Bus", "Lkw", "Lkw", "Kleinbus", "Lieferwagen" }),
            SettlementType.Town => P(new[] { "Limousine", "Limousine", "Kombi", "Kleinbus", "Lieferwagen", "Lkw", "Bus" }),
            _ => P(new[] { "Traktor", "Traktor", "Kleinbus", "Limousine", "Limousine", "Kombi", "Pritschenwagen" }),
        };
        var placed = new List<Vector2>();
        bool Free(Settlement s, Vector2 q) => !placed.Any(o => o.DistanceTo(q) < 7f) && !s.Buildings.Any(b => b.Plot.Grow(1.2f).HasPoint(q))
            && !Squares.Any(sq => sq.Rect.Grow(1f).HasPoint(q) && sq.Kind != SquareKind.Parkplatz) && !Wet(q)
            && !Roundabouts.Any(rb => rb.Center.DistanceTo(q) < rb.Radius + 6f);
        void Wreck(Settlement s, Road rd, int k, float t, bool outside)
        {
            var a = rd.Points[k]; var b = rd.Points[k + 1];
            var tan = (b - a).Normalized(); var n = new Vector2(-tan.Y, tan.X) * (r.Chance(0.5) ? 1 : -1);
            var c = a.Lerp(b, t);
            float roll = r.Range(0, 1);
            Vector2 pos, dir;
            if (outside && roll < 0.35f) { pos = c + n * (rd.Width / 2 + 2.2f); dir = tan.Rotated(r.Range(-0.6f, 0.6f)); }           // im Graben, schräg
            else if (roll < 0.15f) { pos = c + n * (rd.Width / 4); dir = n.Rotated(r.Range(-0.3f, 0.3f)); }                            // quer auf der eigenen Spur
            else { pos = c + n * (rd.Width / 2 - r.Range(0.4f, 1.0f)); dir = tan.Rotated(r.Range(-0.25f, 0.25f)); }                  // am Rand, halb auf dem Gehweg
            if (!Free(s, pos)) return;
            placed.Add(pos);
            string kind = Pick(s);
            float len = kind switch { "Bus" => 11.5f, "Lkw" => 8.5f, "Traktor" => 3.8f, "Kleinbus" => 5.0f, "Lieferwagen" => 5.2f, _ => 4.5f };
            RoadProps.Add(new RoadProp { Kind = PropKind.Wrack, Pos = pos, Y = Height(pos.X, pos.Y), Dir = r.Chance(0.5) ? dir : -dir, Len = len, Text = kind });
        }
        foreach (var s in Settlements.Where(x => x.Type is SettlementType.Village or SettlementType.Town or SettlementType.City))
        {
            float per100 = s.Type == SettlementType.City ? 2.2f : s.Type == SettlementType.Town ? 1.8f : 1.4f;
            foreach (var rd in Roads.Where(x => x.Class is not (RoadClass.Autobahn or RoadClass.Rampe or RoadClass.Pfad) && !x.Name.StartsWith("Kreisverkehr")))
            {
                float acc = r.Range(0f, 30f);
                for (int k = 0; k < rd.Points.Count - 1; k++)
                {
                    float l = rd.Points[k].DistanceTo(rd.Points[k + 1]);
                    var mid = rd.Points[k].Lerp(rd.Points[k + 1], 0.5f);
                    float d = mid.DistanceTo(s.Pos);
                    bool inTown = d < s.Radius - 4f, exit = !inTown && d < s.Radius + 160f && rd.Class != RoadClass.Ortsstrasse;
                    if (!inTown && !exit) { acc = 0; continue; }
                    float rate = inTown ? per100 : per100 * 0.6f;
                    acc += l * rate / 100f;
                    while (acc >= 1f) { acc -= 1f; Wreck(s, rd, k, r.Range(0.1f, 0.9f), exit); }
                }
            }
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
        // Die Dorfhäuser stehen entlang der Richtung dir (VillageLayout): Gasse leicht geschwungen (±3–5 m), damit sie an der Gasse bleiben
        var a0 = s.Pos + dir * 6f; var a1 = s.Pos + dir * s.Radius * 0.85f; var side = new Vector2(-dir.Y, dir.X);
        float amp = r.Range(3f, 5f) * (r.Chance(0.5) ? 1 : -1), ph = r.Range(0.6f, 1.4f);
        var path = new List<Vector2>();
        for (int k = 0; k <= 12; k++) { float t = k / 12f; path.Add(a0.Lerp(a1, t) + side * amp * MathF.Sin(MathF.PI * t * ph) * MathF.Min(1f, t * 3f)); }
        bool wet = path.Any(Wet);
        if (!wet) AddStreetPath(s, path, 5f, "Dorfstraße");
        else AddStreet(s, a0, a1, 5f);   // am Wasser gerade wie bisher
    }
}
