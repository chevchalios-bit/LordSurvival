using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Straßennetz (Kapitel 01a): Rangordnung Autobahn → Bundesstraße → Landstraße → Kreisstraße → Feldweg/Pfad.
/// Alle Verbindungen werden geländeabhängig gesucht (A* auf 16-m-Raster: Steigung, Querneigung, fremde Orte, Weltrand),
/// vorhandene Straßen werden mitbenutzt, so entstehen Kreuzungen und Einmündungen statt paralleler Trassen.
/// Danach Glättung (Douglas-Peucker, Chaikin), gleichmäßige Stützpunkte und ein Höhenprofil mit Steigungsgrenze je Klasse.
/// </summary>
public sealed partial class WorldGen
{
    public readonly List<Bridge> Bridges = new();
    private const float RG = 16f;              // Rastergröße der Wegsuche
    private int _rm;                           // Knoten je Achse
    private float[] _rcBase;                   // Grundkosten je Knoten (Querneigung, Rand)
    private short[] _rcTown;                   // Ort am Knoten (+1), 0 = frei
    private byte[] _rcRoad;                    // 0 frei, 1 Straße, 2 Autobahn, 3 Umfeld der Autobahn
    private float[] _rcH;                      // Geländehöhe am Knoten
    private float[] _rcNear;                   // Abstand zum nächsten Ortsrand (negativ = im Ort)

    public static float WidthOf(RoadClass c) => c switch
    {
        RoadClass.Autobahn => 21f, RoadClass.Rampe => 5.5f, RoadClass.Bundesstrasse => 8.5f, RoadClass.Umgehung => 8f,
        RoadClass.Landstrasse => 6.5f, RoadClass.Kreisstrasse => 5.5f, RoadClass.Ortsstrasse => 7f, RoadClass.Feldweg => 3.4f, _ => 2.2f,
    };

    /// <summary>Höchste zulässige Längsneigung je Klasse (Prüfregel).</summary>
    public static float MaxGrade(RoadClass c) => c switch
    {
        RoadClass.Autobahn => 0.05f, RoadClass.Rampe => 0.07f, RoadClass.Bundesstrasse or RoadClass.Umgehung => 0.08f,
        RoadClass.Landstrasse => 0.10f, RoadClass.Kreisstrasse => 0.12f, RoadClass.Ortsstrasse => 0.14f, _ => 0.18f,
    };

    private void BuildRoads(Rng r)
    {
        PrepareRouter();
        var city = Settlements.FirstOrDefault(s => s.Type == SettlementType.City);
        var towns = Settlements.FindAll(s => s.Type == SettlementType.Town);
        int bNo = 3 + r.Int(0, 40), lNo = 100 + r.Int(0, 300), kNo = 1 + r.Int(0, 30);

        // 1) Autobahn quer durch das Tal, an Stadt und Orten vorbei
        Road autobahn = null;
        if (Cfg.Size >= 2500) autobahn = BuildAutobahn(r, city);

        // 2) Bundesstraßen: Spannbaum über Stadt und Kleinstädte
        var hubs = new List<Settlement>();
        if (city != null) hubs.Add(city);
        hubs.AddRange(towns);
        Connect(hubs, RoadClass.Bundesstrasse, r, ref bNo, "B ");

        // 3) Anschlussstellen: Rampen und Zubringer von der Autobahn zu Stadt und Kleinstädten
        if (autobahn != null) BuildExits(autobahn, hubs, r);

        // 4) Landstraßen: Dörfer an das Netz (nächster angebundener Ort), plus einige Querverbindungen
        var net = new List<Settlement>(hubs);
        if (net.Count == 0) { var first = Settlements.FirstOrDefault(s => s.Type == SettlementType.Village); if (first != null) net.Add(first); }
        AttachAll(net, Settlements.FindAll(s => s.Type == SettlementType.Village && !net.Contains(s)), RoadClass.Landstrasse, r, ref lNo, "L ");
        var villages = Settlements.FindAll(s => s.Type == SettlementType.Village);
        for (int k = 0; k < villages.Count / 3; k++)
        {
            var a = villages[r.Int(0, villages.Count)];
            var b = net.Where(y => y != a && y.Pos.DistanceTo(a.Pos) > 450 && y.Pos.DistanceTo(a.Pos) < 1400).OrderBy(y => y.Pos.DistanceTo(a.Pos)).Skip(1).FirstOrDefault();
            if (b != null) RouteRoad(a.Pos, b.Pos, RoadClass.Landstrasse, r, a, b, "L " + lNo++);
        }

        // 5) Kreisstraßen: Weiler und Raststätten
        AttachAll(net, Settlements.FindAll(s => s.Type is SettlementType.Hamlet or SettlementType.RestStop), RoadClass.Kreisstrasse, r, ref kNo, "K ");

        // 6) Umgehungsstraßen um Stadt und Kleinstädte mit mindestens zwei überörtlichen Zufahrten
        foreach (var s in hubs) BuildBypass(s, r);

        // 7) Feldwege zu Höfen, zugewachsene Pfade zu Jagdhütten und Waldhäusern
        foreach (var s in Settlements)
        {
            if (s.Type is not (SettlementType.Farm or SettlementType.Hut or SettlementType.ForestHouse)) continue;
            var (p, d) = NearestRoadPoint(s.Pos, true);
            if (d > 900) continue;
            var cls = s.Type == SettlementType.Farm || r.Chance(0.4) ? RoadClass.Feldweg : RoadClass.Pfad;
            RouteRoad(s.Pos, p, cls, r, s, null, "");
        }

        var km = Roads.GroupBy(x => x.Class).Select(g => $"{g.Key} {g.Count()} ({g.Sum(Length) / 1000f:0.0} km)");
        Log.AppendLine($"Straßennetz: {Roads.Count} Abschnitte · {string.Join(", ", km)}");
        _rcBase = null; _rcTown = null; _rcRoad = null; _rcH = null; _rcNear = null;
    }

    public static float Length(Road road)
    {
        float l = 0;
        for (int k = 1; k < road.Points.Count; k++) l += road.Points[k - 1].DistanceTo(road.Points[k]);
        return l;
    }

    private void Connect(List<Settlement> nodes, RoadClass cls, Rng r, ref int no, string prefix)
    {
        if (nodes.Count < 2) return;
        var inTree = new List<Settlement> { nodes[0] };
        var rest = nodes.Skip(1).ToList();
        while (rest.Count > 0)
        {
            float best = float.MaxValue; Settlement a = null, b = null;
            foreach (var x in inTree) foreach (var y in rest)
            {
                float d = x.Pos.DistanceTo(y.Pos);
                if (d < best) { best = d; a = x; b = y; }
            }
            RouteRoad(b.Pos, a.Pos, cls, r, b, a, prefix + no++);
            inTree.Add(b); rest.Remove(b);
        }
        // eine Querverbindung für Schleifen (nicht nur Baum)
        if (nodes.Count >= 3)
        {
            var a = nodes[r.Int(0, nodes.Count)];
            var b = nodes.Where(y => y != a).OrderByDescending(y => y.Pos.DistanceTo(a.Pos)).Last();
            var c = nodes.Where(y => y != a && y != b).OrderBy(y => y.Pos.DistanceTo(a.Pos)).FirstOrDefault();
            if (c != null && c.Pos.DistanceTo(a.Pos) < 2200) RouteRoad(a.Pos, c.Pos, cls, r, a, c, prefix + no++);
        }
    }

    private void AttachAll(List<Settlement> net, List<Settlement> add, RoadClass cls, Rng r, ref int no, string prefix)
    {
        // nächstliegende zuerst, damit spätere Orte an frühere anschließen können
        while (add.Count > 0)
        {
            Settlement pick = null, target = null; float bd = float.MaxValue;
            foreach (var s in add)
                foreach (var t in net)
                {
                    float d = s.Pos.DistanceTo(t.Pos);
                    if (d < bd) { bd = d; pick = s; target = t; }
                }
            if (pick == null) break;
            // an die nächste Straße anschließen, wenn sie deutlich näher ist als der nächste Ort
            var (rp, rd) = NearestRoadPoint(pick.Pos, false);
            if (rd < bd * 0.6f && rd > pick.Radius + 10) RouteRoad(pick.Pos, rp, cls, r, pick, null, prefix + no++);
            else RouteRoad(pick.Pos, target.Pos, cls, r, pick, target, prefix + no++);
            net.Add(pick); add.Remove(pick);
        }
    }

    private (Vector2 p, float d) NearestRoadPoint(Vector2 from, bool includeMinor)
    {
        Vector2 best = from; float bd = float.MaxValue;
        foreach (var road in Roads)
        {
            if (road.Class is RoadClass.Autobahn or RoadClass.Rampe) continue;   // keine Einmündung in die Autobahn
            if (!includeMinor && road.Unpaved) continue;
            foreach (var q in road.Points)
            {
                float d = q.DistanceTo(from);
                if (d < bd) { bd = d; best = q; }
            }
        }
        return (best, bd);
    }

    // ---------------------------------------------------------------- Autobahn

    /// <summary>Anschlussstellen der Autobahn (für Leitplankenlücken und Ausfahrtschilder).</summary>
    public readonly List<AutobahnExit> Exits = new();

    private Road BuildAutobahn(Rng r, Settlement city)
    {
        for (int attempt = 0; attempt < 16; attempt++)
        {
            float ang = r.Range(0, MathF.Tau);
            var dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
            var perp = new Vector2(-dir.Y, dir.X);
            float lim = Half - 230f;
            float off = r.Range(-0.35f, 0.35f) * Half;
            // Endpunkte auf dem Rand des Talbodens (Trümmersperren), gegenüberliegend
            Vector2 Edge(Vector2 d0, float o)
            {
                var p = d0 * lim + perp * o;
                return new Vector2(Math.Clamp(p.X, -lim, lim), Math.Clamp(p.Y, -lim, lim));
            }
            var a = Edge(-dir, off + r.Range(-200, 200));
            var b = Edge(dir, off + r.Range(-200, 200));
            if (SettlementAt(a.X, a.Y, 150) != null || SettlementAt(b.X, b.Y, 150) != null) continue;
            var road = RouteRoad(a, b, RoadClass.Autobahn, r, null, null, "A " + (2 + r.Int(0, 9)) * 10);
            if (road != null) return road;
        }
        return null;
    }

    private void BuildExits(Road ab, List<Settlement> hubs, Rng r)
    {
        var used = new List<int>();
        foreach (var s in hubs.OrderBy(h => h.Type == SettlementType.City ? 0 : 1))
        {
            int bk = -1; float bd = float.MaxValue;
            for (int k = 4; k < ab.Points.Count - 4; k++)
            {
                float d = ab.Points[k].DistanceTo(s.Pos);
                if (d < bd) { bd = d; bk = k; }
            }
            if (bk < 0 || bd > 1100 || used.Any(u => Math.Abs(u - bk) < 16)) continue;
            used.Add(bk);
            var c = ab.Points[bk];
            var tan = (ab.Points[bk + 1] - ab.Points[bk - 1]).Normalized();
            var side = new Vector2(-tan.Y, tan.X);
            if (side.Dot(s.Pos - c) < 0) side = -side;
            float hw = WidthOf(RoadClass.Autobahn) / 2;
            var join = c + side * (hw + 45f);
            // zwei Rampen (Ein- und Ausfahrt) treffen sich am Zubringer
            float? joinH = null;
            foreach (int dk in new[] { -4, 4 })
            {
                var start = ab.Points[bk + dk] + side * (hw - 2.5f);
                var ramp = new Road { Class = RoadClass.Rampe, Width = WidthOf(RoadClass.Rampe), Name = ab.Name + " Anschluss" };
                var mid = (start + join) / 2 + (ab.Points[bk + dk] - c).Normalized() * 8f;
                for (int t = 0; t <= 8; t++)
                {
                    float u = t / 8f;
                    ramp.Points.Add((1 - u) * (1 - u) * start + 2 * (1 - u) * u * mid + u * u * join);
                }
                float h0 = ab.Heights[bk + dk];
                float rl = 0; for (int t = 1; t <= 8; t++) rl += ramp.Points[t - 1].DistanceTo(ramp.Points[t]);
                float lim = rl * MaxGrade(RoadClass.Rampe) * 0.9f;
                float h1 = joinH ??= Math.Clamp(TerrainNode(join), h0 - lim, h0 + lim);
                h1 = Math.Clamp(h1, h0 - lim, h0 + lim);
                for (int t = 0; t <= 8; t++) ramp.Heights.Add(h0 + (h1 - h0) * t / 8f);
                Roads.Add(ramp);
                MarkRoad(ramp, 1);
            }
            RouteRoad(join, s.Pos, RoadClass.Bundesstrasse, r, null, s, ab.Name + " Zubringer");
            Exits.Add(new AutobahnExit { Road = ab, Index = bk, Side = side, Town = s.Name });
        }
    }

    // ---------------------------------------------------------------- Umgehungsstraße

    private void BuildBypass(Settlement s, Rng r)
    {
        float rb = s.Radius + (s.Type == SettlementType.City ? 110f : 60f);
        var angles = new List<float>();
        foreach (var road in Roads.ToList())
        {
            if (road.Class is not (RoadClass.Bundesstrasse or RoadClass.Landstrasse)) continue;
            // Straßen, die im Ortskern enden: Schnittpunkt mit dem Umgehungskreis
            bool startHere = road.Points[0].DistanceTo(s.Pos) < s.Radius * 0.5f, endHere = road.Points[^1].DistanceTo(s.Pos) < s.Radius * 0.5f;
            if (!startHere && !endHere) continue;
            var pts = startHere ? road.Points : Enumerable.Reverse(road.Points).ToList();
            var q = pts.FirstOrDefault(p => p.DistanceTo(s.Pos) >= rb);
            if (q == default) continue;
            angles.Add(MathF.Atan2(q.Y - s.Pos.Y, q.X - s.Pos.X));
        }
        if (angles.Count < 2) return;
        // größter Winkelabstand: diese beiden Zufahrten verbindet die Umgehung (kürzerer Bogen)
        float bestD = 0, a0 = 0, a1 = 0;
        for (int i = 0; i < angles.Count; i++)
            for (int j = i + 1; j < angles.Count; j++)
            {
                float d = MathF.Abs(Mathf.AngleDifference(angles[i], angles[j]));
                if (d > bestD) { bestD = d; a0 = angles[i]; a1 = angles[j]; }
            }
        if (bestD < MathF.PI * 0.5f) return;
        float delta = Mathf.AngleDifference(a0, a1);
        int n = Math.Max(4, (int)(MathF.Abs(delta) * rb / 25f));
        var road2 = new Road { Class = RoadClass.Umgehung, Width = WidthOf(RoadClass.Umgehung), Name = "Umgehung " + s.Name };
        for (int k = 0; k <= n; k++)
        {
            float a = a0 + delta * k / n;
            var p = s.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * rb;
            if (MathF.Abs(p.X) > Half - 200 || MathF.Abs(p.Y) > Half - 200) return;
            foreach (var o in Settlements) if (o != s && p.DistanceTo(o.Pos) < o.Radius + 25) return;
            road2.Points.Add(p);
        }
        // nicht neben der Autobahn herführen; kreuzen nur steil (sonst wäre die Brücke zu lang und die Dämme lägen auf der Autobahn)
        for (int k = 0; k < road2.Points.Count; k++)
        {
            float d = NearestAutobahn(road2.Points[k], out var adir);
            if (d > WidthOf(RoadClass.Autobahn) / 2 + 40f) continue;
            var t = (road2.Points[Math.Min(k + 1, road2.Points.Count - 1)] - road2.Points[Math.Max(k - 1, 0)]).Normalized();
            if (MathF.Abs(t.Cross(adir)) < 0.7f) return;
        }
        FinishProfile(road2);
        Roads.Add(road2);
        MarkRoad(road2, 1);
    }

    /// <summary>Abstand zur nächsten Autobahn und deren Richtung dort (float.MaxValue ohne Autobahn).</summary>
    private float NearestAutobahn(Vector2 p, out Vector2 dir)
    {
        float best = float.MaxValue; dir = Vector2.Right;
        foreach (var ab in Roads)
        {
            if (ab.Class != RoadClass.Autobahn) continue;
            for (int k = 0; k < ab.Points.Count - 1; k++)
            {
                var a = ab.Points[k]; var d = ab.Points[k + 1] - a; float l2 = MathF.Max(d.LengthSquared(), 1e-4f);
                float t = Math.Clamp((p - a).Dot(d) / l2, 0, 1);
                float dist = p.DistanceTo(a + d * t);
                if (dist < best) { best = dist; dir = d.Normalized(); }
            }
        }
        return best;
    }

    // ---------------------------------------------------------------- Wegsuche

    private void PrepareRouter()
    {
        _rm = (int)(Cfg.Size / RG) + 1;
        int n = _rm * _rm;
        _rcBase = new float[n]; _rcTown = new short[n]; _rcRoad = new byte[n]; _rcH = new float[n]; _rcNear = new float[n];
        Array.Fill(_rcNear, 1e6f);
        float edge = Half - 190f;
        for (int j = 0; j < _rm; j++)
            for (int i = 0; i < _rm; i++)
            {
                float x = -Half + i * RG, z = -Half + j * RG;
                int k = j * _rm + i;
                _rcH[k] = Height(x, z);
                float sl = Slope(x, z);
                float c = 1f + sl * sl * 6f;
                float out_ = MathF.Max(MathF.Abs(x), MathF.Abs(z)) - edge;
                if (out_ > 0) c += out_ * 0.6f;
                _rcBase[k] = c;
            }
        for (int si = 0; si < Settlements.Count; si++)
        {
            var s = Settlements[si];
            float rr = s.Radius + 160f;
            int i0 = Math.Max(0, (int)((s.Pos.X - rr + Half) / RG)), i1 = Math.Min(_rm - 1, (int)((s.Pos.X + rr + Half) / RG) + 1);
            int j0 = Math.Max(0, (int)((s.Pos.Y - rr + Half) / RG)), j1 = Math.Min(_rm - 1, (int)((s.Pos.Y + rr + Half) / RG) + 1);
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    float d = new Vector2(-Half + i * RG, -Half + j * RG).DistanceTo(s.Pos) - s.Radius;
                    int k = j * _rm + i;
                    _rcNear[k] = MathF.Min(_rcNear[k], d);
                    if (d < 12f) _rcTown[k] = (short)(si + 1);
                }
        }
    }

    private float TerrainNode(Vector2 p) => Height(p.X, p.Y);

    private Road RouteRoad(Vector2 from, Vector2 to, RoadClass cls, Rng r, Settlement sa, Settlement sb, string name)
    {
        var path = FindPath(from, to, cls, sa, sb);
        if (path == null || path.Count < 2) return null;
        // Endpunkte exakt
        path[0] = from; path[^1] = to;
        float tol = cls == RoadClass.Autobahn ? 45f : cls <= RoadClass.Umgehung ? 14f : 8f;
        path = Simplify(path, tol);
        float rmin = cls switch { RoadClass.Autobahn => 320f, RoadClass.Bundesstrasse => 110f, RoadClass.Landstrasse => 55f, _ => 0f };
        if (rmin > 0) path = EnforceRadius(path, rmin, cls == RoadClass.Autobahn ? 45f : 0f, sa, sb);
        int it = cls == RoadClass.Autobahn ? 4 : cls <= RoadClass.Landstrasse ? 3 : 2;
        for (int k = 0; k < it; k++) path = Chaikin(path);
        var road = new Road { Class = cls, Width = WidthOf(cls), Overgrown = cls == RoadClass.Pfad, Name = name };
        float step = cls == RoadClass.Autobahn ? 25f : 22f;
        road.Points.AddRange(Resample(path, step));
        FinishProfile(road);
        Roads.Add(road);
        MarkRoad(road, cls == RoadClass.Autobahn ? (byte)2 : (byte)1);
        return road;
    }

    private List<Vector2> FindPath(Vector2 from, Vector2 to, RoadClass cls, Settlement sa, Settlement sb)
    {
        int Idx(Vector2 p) => Math.Clamp((int)MathF.Round((p.Y + Half) / RG), 0, _rm - 1) * _rm + Math.Clamp((int)MathF.Round((p.X + Half) / RG), 0, _rm - 1);
        int start = Idx(from), goal = Idx(to);
        int ia = sa != null ? Settlements.IndexOf(sa) + 1 : -1, ib = sb != null ? Settlements.IndexOf(sb) + 1 : -1;
        int n = _rm * _rm;
        var g = new float[n];
        Array.Fill(g, float.MaxValue);
        var came = new int[n];
        var closed = new bool[n];
        var open = new PriorityQueue<int, float>();
        g[start] = 0; came[start] = -1;
        int gx = goal % _rm, gz = goal / _rm;
        float hW = cls == RoadClass.Autobahn ? 1f : 0.75f;
        float gradeW = cls switch { RoadClass.Autobahn => 900f, RoadClass.Bundesstrasse or RoadClass.Rampe or RoadClass.Umgehung => 380f, RoadClass.Landstrasse => 220f, RoadClass.Kreisstrasse => 150f, _ => 60f };
        float townPen = cls == RoadClass.Autobahn ? 60f : cls is RoadClass.Feldweg or RoadClass.Pfad ? 3f : 7f;
        float straight = cls switch { RoadClass.Autobahn => 6f, RoadClass.Bundesstrasse => 1.2f, _ => 0f };
        var lineD = to - from; float lineL2 = MathF.Max(lineD.LengthSquared(), 1f);
        open.Enqueue(start, 0);
        ReadOnlySpan<int> dx = stackalloc int[] { 1, -1, 0, 0, 1, 1, -1, -1, 2, 2, -2, -2, 1, 1, -1, -1 };
        ReadOnlySpan<int> dz = stackalloc int[] { 0, 0, 1, -1, 1, -1, 1, -1, 1, -1, 1, -1, 2, -2, 2, -2 };
        int expanded = 0;
        while (open.Count > 0)
        {
            int cur = open.Dequeue();
            if (closed[cur]) continue;
            closed[cur] = true;
            if (cur == goal) break;
            if (++expanded > n) break;
            int cx = cur % _rm, cz = cur / _rm;
            for (int d = 0; d < 16; d++)
            {
                int nx = cx + dx[d], nz = cz + dz[d];
                if (nx < 0 || nz < 0 || nx >= _rm || nz >= _rm) continue;
                int nb = nz * _rm + nx;
                if (closed[nb]) continue;
                float len = MathF.Sqrt(dx[d] * dx[d] + dz[d] * dz[d]) * RG;
                float grade = MathF.Abs(_rcH[nb] - _rcH[cur]) / len;
                float c = (_rcBase[nb] + gradeW * grade * grade) * len;
                int town = _rcTown[nb];
                if (town != 0 && town != ia && town != ib) c += townPen * len;
                if (straight > 0)
                {
                    // Trassierung: Autobahn und Bundesstraßen bleiben nahe an der Luftlinie (weite Bögen statt Schlangenlinien)
                    var np = new Vector2(-Half + nx * RG, -Half + nz * RG);
                    float t = Math.Clamp((np - from).Dot(lineD) / lineL2, 0, 1);
                    float lat = np.DistanceTo(from + lineD * t);
                    c += len * straight * (lat / 300f) * (lat / 300f);
                }
                if (cls == RoadClass.Autobahn && _rcNear[nb] < 70f) c += (_rcNear[nb] < 30f ? 400f : 60f) * len;   // Abstand zu allen Orten
                byte rd = _rcRoad[nb];
                if (rd == 2 && cls != RoadClass.Autobahn) c *= 8f;                       // Autobahn nur kreuzen, nie mitbenutzen
                else if (rd == 3 && cls != RoadClass.Autobahn) c *= 5f;                  // Umfeld: auf kurzem Weg (rechtwinklig) queren
                else if (rd == 1 && cls != RoadClass.Autobahn) c *= cls <= RoadClass.Bundesstrasse ? 0.55f : 0.4f;
                float ng = g[cur] + c;
                if (ng >= g[nb]) continue;
                g[nb] = ng; came[nb] = cur;
                float h = MathF.Sqrt((nx - gx) * (nx - gx) + (nz - gz) * (nz - gz)) * RG * hW * (cls == RoadClass.Autobahn ? 1f : 0.4f);
                open.Enqueue(nb, ng + h);
            }
        }
        if (g[goal] == float.MaxValue) return null;
        var path = new List<Vector2>();
        for (int k = goal; k >= 0; k = came[k]) path.Add(new Vector2(-Half + (k % _rm) * RG, -Half + (k / _rm) * RG));
        path.Reverse();
        if (path.Count == 1) path.Add(to);
        return path;
    }

    private void MarkRoad(Road road, byte v)
    {
        for (int k = 0; k < road.Points.Count - 1; k++)
        {
            var a = road.Points[k]; var b = road.Points[k + 1];
            int steps = Math.Max(1, (int)(a.DistanceTo(b) / (RG * 0.5f)));
            for (int t = 0; t <= steps; t++)
            {
                var p = a.Lerp(b, t / (float)steps);
                int i = (int)MathF.Round((p.X + Half) / RG), j = (int)MathF.Round((p.Y + Half) / RG);
                if (i < 0 || j < 0 || i >= _rm || j >= _rm) continue;
                int idx = j * _rm + i;
                _rcRoad[idx] = v == 2 ? (byte)2 : _rcRoad[idx] == 3 ? (byte)3 : Math.Max(_rcRoad[idx], v);
                if (v != 2) continue;
                // Umfeld der Autobahn (3): teuer zu durchqueren, so wird sie möglichst rechtwinklig gekreuzt und nicht begleitet
                for (int dj = -3; dj <= 3; dj++)
                    for (int di = -3; di <= 3; di++)
                    {
                        int ii = i + di, jj = j + dj;
                        if (ii < 0 || jj < 0 || ii >= _rm || jj >= _rm) continue;
                        var c = new Vector2(-Half + ii * RG, -Half + jj * RG);
                        int id2 = jj * _rm + ii;
                        if (_rcRoad[id2] != 2 && c.DistanceTo(p) <= 42f) _rcRoad[id2] = 3;
                    }
            }
        }
    }

    private static List<Vector2> Simplify(List<Vector2> p, float tol)
    {
        if (p.Count < 3) return p;
        var keep = new bool[p.Count];
        keep[0] = keep[^1] = true;
        void Rec(int a, int b)
        {
            if (b <= a + 1) return;
            float best = 0; int bi = -1;
            var ab = p[b] - p[a]; float l2 = MathF.Max(ab.LengthSquared(), 1e-4f);
            for (int k = a + 1; k < b; k++)
            {
                float t = Math.Clamp((p[k] - p[a]).Dot(ab) / l2, 0, 1);
                float d = p[k].DistanceTo(p[a] + ab * t);
                if (d > best) { best = d; bi = k; }
            }
            if (best > tol) { keep[bi] = true; Rec(a, bi); Rec(bi, b); }
        }
        Rec(0, p.Count - 1);
        var res = new List<Vector2>();
        for (int k = 0; k < p.Count; k++) if (keep[k]) res.Add(p[k]);
        return res;
    }

    /// <summary>
    /// Mindestradius je Klasse: Ecken, die zu eng aufeinander folgen, als dass die Glättung einen Bogen mit diesem Radius
    /// einpassen könnte, werden entfernt (Sehne statt Haarnadel), solange die Sehne keinen fremden Ort schneidet.
    /// </summary>
    private List<Vector2> EnforceRadius(List<Vector2> p, float rmin, float placeMargin, Settlement sa, Settlement sb)
    {
        var res = new List<Vector2>(p);
        var fixedPts = new HashSet<Vector2>();
        for (int guard = 0; guard < 400 && res.Count > 2; guard++)
        {
            int worst = -1; float worstRatio = 1f;
            for (int k = 1; k < res.Count - 1; k++)
            {
                if (fixedPts.Contains(res[k])) continue;
                var d0 = res[k] - res[k - 1]; var d1 = res[k + 1] - res[k];
                float th = MathF.Abs(d0.AngleTo(d1));
                if (th < 0.02f) continue;
                // Chaikin nähert eine quadratische Kurve zwischen den Kantenmitten an: Tangentenlänge = halbe kürzere Kante
                float lHalf = MathF.Min(d0.Length(), d1.Length()) * 0.5f;
                float need = rmin * MathF.Tan(MathF.Min(th, 3.0f) / 2);
                float ratio = lHalf / need;
                if (ratio < worstRatio) { worstRatio = ratio; worst = k; }
            }
            if (worst < 0) break;
            var a = res[worst - 1]; var b = res[worst + 1];
            bool ok = true;
            int steps = Math.Max(2, (int)(a.DistanceTo(b) / 16f));
            for (int t = 1; t < steps && ok; t++)
            {
                var q = a.Lerp(b, t / (float)steps);
                var st = SettlementAt(q.X, q.Y, placeMargin);
                if (st != null && st != sa && st != sb) ok = false;
                if (MathF.Abs(q.X) > Half - 60f || MathF.Abs(q.Y) > Half - 60f) ok = false;
            }
            if (ok) res.RemoveAt(worst);
            else fixedPts.Add(res[worst]);
        }
        return res;
    }

    private static List<Vector2> Chaikin(List<Vector2> p)
    {
        if (p.Count < 3) return p;
        var res = new List<Vector2> { p[0] };
        for (int k = 0; k < p.Count - 1; k++)
        {
            res.Add(p[k].Lerp(p[k + 1], 0.25f));
            res.Add(p[k].Lerp(p[k + 1], 0.75f));
        }
        res.Add(p[^1]);
        return res;
    }

    private static List<Vector2> Resample(List<Vector2> p, float step)
    {
        float total = 0;
        for (int k = 1; k < p.Count; k++) total += p[k - 1].DistanceTo(p[k]);
        int n = Math.Max(2, (int)MathF.Ceiling(total / step));
        float seg = total / n;
        var res = new List<Vector2> { p[0] };
        int i = 0; float acc = 0, want = seg;
        while (res.Count < n && i < p.Count - 1)
        {
            float l = p[i].DistanceTo(p[i + 1]);
            if (acc + l >= want)
            {
                res.Add(p[i].Lerp(p[i + 1], (want - acc) / MathF.Max(l, 1e-4f)));
                want += seg;
            }
            else { acc += l; i++; }
        }
        res.Add(p[^1]);
        return res;
    }

    /// <summary>Höhenprofil: Gelände glätten (Fenster je Klasse) und die Längsneigung auf das Klassenmaß begrenzen.</summary>
    private void FinishProfile(Road road)
    {
        int n = road.Points.Count;
        var raw = new float[n];
        for (int k = 0; k < n; k++) raw[k] = Height(road.Points[k].X, road.Points[k].Y);
        int win = road.Class switch { RoadClass.Autobahn => 8, RoadClass.Bundesstrasse or RoadClass.Umgehung => 5, RoadClass.Landstrasse => 4, RoadClass.Kreisstrasse => 3, _ => 2 };
        var h = new float[n];
        for (int k = 0; k < n; k++)
        {
            float sum = 0; int c = 0;
            for (int m = -win; m <= win; m++)
            {
                int q = k + m;
                if (q < 0 || q >= n) continue;
                sum += raw[q]; c++;
            }
            h[k] = k == 0 || k == n - 1 ? raw[k] : sum / c;
        }
        // Einmündungen: Ende auf einer vorhandenen Straße übernimmt deren Höhe (keine Stufe an Kreuzungen)
        bool fix0 = false, fix1 = false;
        if (RoadHeightAt(road.Points[0], out float e0)) { h[0] = e0; fix0 = true; }
        if (RoadHeightAt(road.Points[^1], out float e1)) { h[n - 1] = e1; fix1 = true; }
        // Steigungsgrenze vorwärts und rückwärts
        float g = MaxGrade(road.Class) * 0.97f;
        for (int pass = 0; pass < 3; pass++)
        {
            for (int k = 1; k < n; k++)
            {
                if (k == n - 1 && fix1) continue;
                float d = road.Points[k - 1].DistanceTo(road.Points[k]) * g;
                h[k] = Math.Clamp(h[k], h[k - 1] - d, h[k - 1] + d);
            }
            for (int k = n - 2; k >= 0; k--)
            {
                if (k == 0 && fix0) continue;
                float d = road.Points[k + 1].DistanceTo(road.Points[k]) * g;
                h[k] = Math.Clamp(h[k], h[k + 1] - d, h[k + 1] + d);
            }
        }
        road.Heights.Clear();
        road.Heights.AddRange(h);
    }

    /// <summary>Fahrbahnhöhe einer vorhandenen Straße an einer Stelle (auf der Fahrbahn), sonst false.</summary>
    private bool RoadHeightAt(Vector2 p, out float h)
    {
        h = 0; float bd = float.MaxValue; bool found = false;
        foreach (var r in Roads)
            for (int k = 0; k < r.Points.Count - 1; k++)
            {
                var a = r.Points[k]; var ab = r.Points[k + 1] - a; float l2 = MathF.Max(ab.LengthSquared(), 1e-4f);
                float t = Math.Clamp((p - a).Dot(ab) / l2, 0, 1);
                float d = p.DistanceTo(a + ab * t);
                if (d < r.Width / 2 + 2f && d < bd) { bd = d; h = r.Heights[k] + (r.Heights[k + 1] - r.Heights[k]) * t; found = true; }
            }
        return found;
    }

    // ---------------------------------------------------------------- Brücken

    private static bool SegX(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out float t, out float u)
    {
        var r = b - a; var s = d - c;
        float den = r.X * s.Y - r.Y * s.X;
        t = u = 0;
        if (MathF.Abs(den) < 1e-6f) return false;
        var q = c - a;
        t = (q.X * s.Y - q.Y * s.X) / den;
        u = (q.X * r.Y - q.Y * r.X) / den;
        return t >= 0 && t <= 1 && u >= 0 && u <= 1;
    }

    /// <summary>Wo eine befestigte Straße die Autobahn kreuzt, führt sie auf einer Brücke darüber (Lichte Höhe 5,5 m, Rampen nach Klassenmaß).</summary>
    private void BuildBridges()
    {
        var abs = Roads.Where(x => x.Class == RoadClass.Autobahn).ToList();
        if (abs.Count == 0) return;
        float halfSpan0 = WidthOf(RoadClass.Autobahn) / 2 + 28f + 3f;
        foreach (var road in Roads.ToList())
        {
            if (road.Class is RoadClass.Autobahn or RoadClass.Rampe || road.Unpaved) continue;
            var hits = new List<(float s, float hA, Vector2 p, Vector2 dir, float sin)>();
            float acc = 0;
            for (int k = 0; k < road.Points.Count - 1; k++)
            {
                var a = road.Points[k]; var b = road.Points[k + 1];
                float len = a.DistanceTo(b);
                foreach (var ab in abs)
                    for (int m = 0; m < ab.Points.Count - 1; m++)
                        if (SegX(a, b, ab.Points[m], ab.Points[m + 1], out float t, out float u))
                        {
                            var ad = (ab.Points[m + 1] - ab.Points[m]).Normalized();
                            float sin = MathF.Abs((b - a).Normalized().Cross(ad));
                            hits.Add((acc + t * len, ab.Heights[m] + (ab.Heights[m + 1] - ab.Heights[m]) * u, a.Lerp(b, t), (b - a).Normalized(), sin));
                        }
                acc += len;
            }
            foreach (var (sP, hA, p, dir, sin) in hits)
            {
                // schräge Kreuzung: Spannweite so lang, dass die Widerlager außerhalb des Autobahn-Einschnitts liegen
                // mehrere Straßen im selben Korridor: eine gemeinsame Brücke mit gleicher Fahrbahnhöhe und Spannweite
                var shared = Bridges.FirstOrDefault(x => x.Center.DistanceTo(p) < 30f);
                float halfSpan = shared != null ? shared.Length / 2 + shared.Center.DistanceTo(p) : halfSpan0 / MathF.Max(sin, 0.5f);
                float total = Length(road);
                if (sP < halfSpan + 4f || sP > total - halfSpan - 4f) continue;   // zu nah am Straßenende: keine Rampe möglich
                InsertAt(road, sP - halfSpan); InsertAt(road, sP); InsertAt(road, sP + halfSpan);

                // benachbarte Brücken (Dämme überlagern sich): gleiche Fahrbahnhöhe, solange die Durchfahrtshöhe reicht
                var neighbour = shared == null ? Bridges.Where(x => x.Center.DistanceTo(p) < 160f).OrderBy(x => x.Center.DistanceTo(p)).FirstOrDefault() : null;
                float deck = shared?.DeckY ?? (neighbour != null && neighbour.DeckY >= hA + 6.3f && neighbour.DeckY <= hA + 8f ? neighbour.DeckY : hA + 6.8f);
                float g = MaxGrade(road.Class) * 0.95f;
                float s = 0;
                for (int k = 0; k < road.Points.Count; k++)
                {
                    if (k > 0) s += road.Points[k - 1].DistanceTo(road.Points[k]);
                    float d = MathF.Abs(s - sP) - halfSpan;
                    if (d <= 0.01f) { road.Heights[k] = deck; continue; }
                    road.Heights[k] = Math.Clamp(road.Heights[k], deck - d * g, deck + d * g);
                }
                road.Spans.Add((sP - halfSpan, sP + halfSpan));
                if (shared == null) Bridges.Add(new Bridge { Center = p, Dir = dir, Length = 2 * halfSpan, Width = road.Width + 1.6f, DeckY = deck, UnderY = hA, Road = road });
                else shared.Width = MathF.Max(shared.Width, road.Width + 1.6f);
            }
            // Punkte auf Brücken merken
            if (road.Spans.Count > 0)
            {
                float s = 0;
                for (int k = 0; k < road.Points.Count; k++)
                {
                    if (k > 0) s += road.Points[k - 1].DistanceTo(road.Points[k]);
                    foreach (var (s0, s1) in road.Spans) if (s > s0 + 0.5f && s < s1 - 0.5f) road.BridgePoints.Add(k);
                }
            }
        }
        if (Bridges.Count > 0) Log.AppendLine($"Brücken über die Autobahn: {Bridges.Count}");
    }

    /// <summary>Stützpunkt an einer Bogenlänge einfügen (Höhe linear), falls dort noch keiner liegt.</summary>
    private static void InsertAt(Road road, float sAt)
    {
        float s = 0;
        for (int k = 0; k < road.Points.Count - 1; k++)
        {
            float len = road.Points[k].DistanceTo(road.Points[k + 1]);
            if (sAt <= s + len)
            {
                float t = (sAt - s) / MathF.Max(len, 1e-4f);
                if (t < 0.02f || t > 0.98f) return;
                road.Points.Insert(k + 1, road.Points[k].Lerp(road.Points[k + 1], t));
                road.Heights.Insert(k + 1, road.Heights[k] + (road.Heights[k + 1] - road.Heights[k]) * t);
                return;
            }
            s += len;
        }
    }

    // ---------------------------------------------------------------- Einprägen ins Gelände

    private void StampRoads()
    {
        BuildRoadSections();
        // breite Klassen zuletzt: sie bestimmen die Höhe an Kreuzungen
        foreach (var road in Roads.OrderByDescending(x => x.Class)) StampRoad(road, false);
        // Brückenrampen zum Schluss nochmals: kein anderer Weg (Rampen, Zubringer) darf den Damm vor der Platte absenken
        _approachSet = new HashSet<int>();
        foreach (var r in Roads.Where(x => x.Spans.Count > 0)) StampRoad(r, true);
        _approachSet = null;
        // Plattenenden zuletzt exakt auf Fahrbahnhöhe setzen: keine Stufe, egal welche Straße hier zuletzt geprägt hat
        foreach (var r in Roads.Where(x => x.Spans.Count > 0)) FlushDeckEnds(r);
    }

    private HashSet<int> _approachSet;   // im Rampen-Durchgang bereits gesetzte Punkte (höchster Damm gewinnt)

    private void FlushDeckEnds(Road road)
    {
        float hw = road.Width * 0.5f;
        var best = new Dictionary<int, (float d, float h)>();   // je Punkt zählt die nächste Stelle der Fahrbahn
        foreach (var (s0, s1) in road.Spans)
            foreach (var (from, to) in new[] { (s0 - 8f, s0 + 4f), (s1 - 4f, s1 + 8f) })
                for (float sAt = from; sAt <= to; sAt += 1f)
                {
                    float acc = 0;
                    for (int k = 0; k < road.Points.Count - 1; k++)
                    {
                        float l = road.Points[k].DistanceTo(road.Points[k + 1]);
                        if (acc + l < sAt) { acc += l; continue; }
                        float t = Math.Clamp((sAt - acc) / MathF.Max(l, 1e-4f), 0, 1);
                        var q = road.Points[k].Lerp(road.Points[k + 1], t);
                        float hq = road.Heights[k] + (road.Heights[k + 1] - road.Heights[k]) * t - 0.05f;
                        int ci = (int)MathF.Round((q.X + Half) / Cell), cj = (int)MathF.Round((q.Y + Half) / Cell);
                        int rr = (int)MathF.Ceiling((hw + 0.5f) / Cell);
                        for (int dj = -rr; dj <= rr; dj++)
                            for (int di = -rr; di <= rr; di++)
                            {
                                int i = ci + di, j = cj + dj;
                                if (i < 0 || j < 0 || i >= N || j >= N) continue;
                                var p = new Vector2(-Half + i * Cell, -Half + j * Cell);
                                float d = p.DistanceTo(q);
                                if (d > hw + 0.5f) continue;
                                int key = j * N + i;
                                if (!best.TryGetValue(key, out var e) || d < e.d) best[key] = (d, hq);
                            }
                        break;
                    }
                }
        foreach (var (key, (_, h)) in best) _h[key] = h;
    }

    private void StampRoad(Road road, bool approachesOnly)
    {
        float hw = road.Width * 0.5f;
        float blend = road.Class switch { RoadClass.Autobahn => 28f, RoadClass.Bundesstrasse or RoadClass.Umgehung => 16f, RoadClass.Pfad => 4f, RoadClass.Feldweg => 6f, RoadClass.Ortsstrasse => 5f, _ => 13f };
        float outer = hw + blend;
        // je Geländepunkt nur der nächste Abschnitt zählt (sonst heben Nachbarabschnitte in Kurven und Rampen das Gelände falsch an)
        var near = new Dictionary<int, (float d, float target, float sa)>();
        float arc = 0;
        for (int s = 0; s < road.Points.Count - 1; s++)
        {
            var a = road.Points[s]; var b = road.Points[s + 1];
            float segLen = a.DistanceTo(b), arc0 = arc;
            arc += segLen;
            float ha = road.Heights[s], hb = road.Heights[s + 1];
            if (approachesOnly && !road.Spans.Any(sp => arc > sp.s0 - 40f && arc0 < sp.s0 + 4f || arc > sp.s1 - 4f && arc0 < sp.s1 + 40f)) continue;
            float minX = MathF.Min(a.X, b.X) - outer, maxX = MathF.Max(a.X, b.X) + outer;
            float minZ = MathF.Min(a.Y, b.Y) - outer, maxZ = MathF.Max(a.Y, b.Y) + outer;
            int i0 = Math.Max(0, (int)((minX + Half) / Cell)), i1 = Math.Min(N - 1, (int)((maxX + Half) / Cell) + 1);
            int j0 = Math.Max(0, (int)((minZ + Half) / Cell)), j1 = Math.Min(N - 1, (int)((maxZ + Half) / Cell) + 1);
            var ab = b - a; float l2 = ab.LengthSquared();
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    var p = new Vector2(-Half + i * Cell, -Half + j * Cell);
                    float t = l2 > 0 ? Math.Clamp((p - a).Dot(ab) / l2, 0, 1) : 0;
                    float d = p.DistanceTo(a + ab * t);
                    if (d > outer) continue;
                    int k = j * N + i;
                    if (near.TryGetValue(k, out var e) && e.d <= d) continue;
                    near[k] = (d, ha + (hb - ha) * t, arc0 + t * segLen);
                }
        }
        foreach (var (k, (d, target, sa)) in near)
        {
            if (road.Spans.Count > 0)
            {
                if (approachesOnly && !road.Spans.Any(sp => (sa > sp.s0 - 40f && sa < sp.s0 + 4f) || (sa > sp.s1 - 4f && sa < sp.s1 + 40f))) continue;
                // Widerlagerbereich (4 m) noch aufschütten, damit die Platte bündig anschließt; darunter bleibt das Gelände
                bool under = false;
                foreach (var (s0, s1) in road.Spans) if (sa > s0 + 4f && sa < s1 - 4f) under = true;
                if (under) continue;
            }
            float w = d < hw + 1 ? 1f : 1f - Smooth((d - hw - 1) / (blend - 1));
            if (road.Class == RoadClass.Pfad) _h[k] = _h[k] + (target - _h[k]) * w * 0.5f;
            else if (approachesOnly && w >= 1f)
            {
                // gemeinsame Trassen: der höchste Damm bestimmt die Höhe, damit keine Stufe vor der Platte entsteht
                _h[k] = _approachSet.Add(k) ? target - 0.05f : MathF.Max(_h[k], target - 0.05f);
            }
            else if (approachesOnly && _approachSet.Contains(k)) { }
            else _h[k] = _h[k] + (target - 0.05f - _h[k]) * w;
            if (!approachesOnly && d < hw + 1.5f) _roadSec[k] = (ushort)(road.SecBase + Math.Min((int)(sa / RoadSection.Length), road.SecCount - 1) + 1);
            if (road.Class == RoadClass.Pfad)
            {
                if (d < hw) _dirt[k] = (byte)Math.Max((int)_dirt[k], 120);
            }
            else if (road.Class == RoadClass.Feldweg)
            {
                if (d < hw) _dirt[k] = (byte)Math.Max((int)_dirt[k], 215);
            }
            else if (road.Class == RoadClass.Autobahn && d < 1.4f)
            {
                _dirt[k] = (byte)Math.Max((int)_dirt[k], 160);   // Grünstreifen in der Mitte
            }
            else
            {
                if (d < hw + 1f) _road[k] = (byte)Math.Max((int)_road[k], (int)(255 * Math.Clamp((hw + 1f - d) / 2f, 0f, 1f)));   // weiche Kante statt 2-m-Treppe
                else if (d < hw + 2.5f) _dirt[k] = (byte)Math.Max(_dirt[k], (int)(200 * (1 - (d - hw) / 2.5f)));
            }
        }
    }
}
