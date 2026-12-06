using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Ein Ziel auf einem Wegweiser: Richtung aus Sicht des ankommenden Fahrers, Name, Entfernung.</summary>
public sealed class SignRow
{
    public char Turn;          // 'S' geradeaus, 'L' links, 'R' rechts
    public string Name;
    public float Km;
    public bool Autobahn;      // blaue Zeile
}

/// <summary>
/// Wegweiser an Kreuzungen und Einmündungen außerhalb der Orte (Kapitel 01a, Straßenausstattung).
/// Kreuzungen werden geometrisch erkannt (Straßenäste auf einem Kreis um den Punkt), die Ziele je Ast über
/// eine Wegsuche im befestigten Netz: nächster Ort, nächste Kleinstadt/Stadt, Autobahn. Je ankommendem Ast
/// steht ein Tabellenwegweiser rechts vor der Kreuzung, dem Verkehr zugewandt.
/// </summary>
public sealed partial class WorldGen
{
    public readonly List<(Vector2 p, int arms)> Junctions = new();
    public readonly Dictionary<RoadProp, List<SignRow>> SignRows = new();

    private const float JunctionR = 30f;

    private sealed class NetNode { public Vector2 P; public int Road; public int Town = -1; public bool Ramp; public readonly List<(int n, float d)> Links = new(); }

    private static bool Overland(RoadClass c) => c is RoadClass.Bundesstrasse or RoadClass.Umgehung or RoadClass.Landstrasse or RoadClass.Kreisstrasse;
    private static bool Named(SettlementType t) => t is SettlementType.City or SettlementType.Town or SettlementType.Village or SettlementType.Hamlet;

    private void PlaceWayfinding()
    {
        Junctions.Clear();
        // 1) befestigtes Netz ohne Autobahn als Knoten alle ~10 m
        var nodes = new List<NetNode>();
        var cells = new Dictionary<long, List<int>>();
        long Key(Vector2 p) => ((long)MathF.Floor(p.X / 8f) << 32) ^ (uint)(int)MathF.Floor(p.Y / 8f);
        var roads = Roads.Where(x => !x.Unpaved && x.Class != RoadClass.Autobahn).ToList();
        var named = Settlements.Where(s => Named(s.Type)).ToList();
        for (int ri = 0; ri < roads.Count; ri++)
        {
            var rd = roads[ri]; int prev = -1;
            for (int k = 0; k < rd.Points.Count - 1; k++)
            {
                var a = rd.Points[k]; var b = rd.Points[k + 1];
                int parts = Math.Max(1, (int)MathF.Ceiling(a.DistanceTo(b) / 10f));
                for (int q = 0; q < parts + (k == rd.Points.Count - 2 ? 1 : 0); q++)
                {
                    var p = a.Lerp(b, q / (float)parts);
                    var nd = new NetNode { P = p, Road = ri, Ramp = rd.Class == RoadClass.Rampe };
                    for (int t = 0; t < named.Count; t++) if (named[t].Pos.DistanceTo(p) < named[t].Radius) { nd.Town = t; break; }
                    int id = nodes.Count; nodes.Add(nd);
                    if (prev >= 0) { float d = nodes[prev].P.DistanceTo(p); nodes[prev].Links.Add((id, d)); nd.Links.Add((prev, d)); }
                    prev = id;
                    var key = Key(p);
                    if (!cells.TryGetValue(key, out var l)) cells[key] = l = new List<int>();
                    l.Add(id);
                }
            }
        }
        IEnumerable<int> Near(Vector2 p, float rad)
        {
            int r0 = (int)MathF.Ceiling(rad / 8f);
            int cx = (int)MathF.Floor(p.X / 8f), cz = (int)MathF.Floor(p.Y / 8f);
            for (int x = cx - r0; x <= cx + r0; x++)
                for (int z = cz - r0; z <= cz + r0; z++)
                    if (cells.TryGetValue(((long)x << 32) ^ (uint)z, out var l))
                        foreach (int i in l) if (nodes[i].P.DistanceTo(p) <= rad) yield return i;
        }
        // Querverbindungen zwischen Straßen (Einmündungen, mitbenutzte Trassen)
        for (int i = 0; i < nodes.Count; i++)
            foreach (int j in Near(nodes[i].P, 6f))
                if (nodes[j].Road != nodes[i].Road && j > i)
                {
                    float d = nodes[i].P.DistanceTo(nodes[j].P);
                    nodes[i].Links.Add((j, d)); nodes[j].Links.Add((i, d));
                }

        // 2) Kreuzungskandidaten: Knoten überörtlicher Straßen, an denen eine andere Straße anliegt
        var cand = new List<(Vector2 p, List<(Vector2 dir, Road road)> arms)>();
        for (int i = 0; i < nodes.Count; i++)
        {
            var nd = nodes[i];
            if (!Overland(roads[nd.Road].Class)) continue;
            if (!Near(nd.P, 5f).Any(j => nodes[j].Road != nd.Road)) continue;
            if (named.Any(s => s.Pos.DistanceTo(nd.P) < s.Radius + (s.Type == SettlementType.City ? 90f : 60f))) continue;
            if (Settlements.Any(s => s.Type == SettlementType.RestStop && s.Pos.DistanceTo(nd.P) < s.Radius + 15f)) continue;
            if (Roads.Any(a => a.Class == RoadClass.Autobahn && DistToPolyline(nd.P, a) < a.Width / 2 + 18f)) continue;
            var arms = ArmsAt(nd.P, roads);
            if (arms.Count >= 3) cand.Add((nd.P, arms));
        }
        // nahe Kandidaten zusammenfassen: der mit den meisten Ästen, dann der mittlere
        var used = new bool[cand.Count];
        var signs = new List<Vector2>();
        int made = 0;
        for (int i = 0; i < cand.Count; i++)
        {
            if (used[i]) continue;
            var grp = new List<int>();
            var stack = new Stack<int>(); stack.Push(i); used[i] = true;
            while (stack.Count > 0)
            {
                int c = stack.Pop(); grp.Add(c);
                for (int j = 0; j < cand.Count; j++)
                    if (!used[j] && cand[j].p.DistanceTo(cand[c].p) < 25f) { used[j] = true; stack.Push(j); }
            }
            int maxArms = grp.Max(g => cand[g].arms.Count);
            var best = grp.Where(g => cand[g].arms.Count == maxArms).ToList();
            var centroid = best.Aggregate(Vector2.Zero, (s, g) => s + cand[g].p) / best.Count;
            int pick = best.OrderBy(g => cand[g].p.DistanceTo(centroid)).First();
            var (jp, jarms) = cand[pick];
            if (Junctions.Any(j => j.p.DistanceTo(jp) < 60f)) continue;
            Junctions.Add((jp, jarms.Count));

            // 3) Ziele je Ast
            var dest = new List<(int arm, string name, float dist, bool ab, int rank)>();
            for (int a = 0; a < jarms.Count; a++)
            {
                var start = jp + jarms[a].dir * JunctionR;
                int sn = Near(start, 12f).Where(n => nodes[n].P.DistanceTo(jp) >= JunctionR - 4f)
                    .OrderBy(n => nodes[n].P.DistanceTo(start)).DefaultIfEmpty(-1).First();
                if (sn < 0) continue;
                foreach (var (name, dist, ab, rank) in DestinationsFrom(nodes, named, sn, jp))
                    dest.Add((a, name, dist + JunctionR, ab, rank));
            }
            // jedes Ziel nur in der kürzesten Richtung, je Ast höchstens zwei Ziele
            var keep = dest.GroupBy(d => d.name).Select(g => g.OrderBy(d => d.dist).First())
                .GroupBy(d => d.arm).SelectMany(g => g.OrderBy(d => d.rank).ThenBy(d => d.dist).Take(2)).ToList();
            if (keep.Count == 0) { Junctions.RemoveAt(Junctions.Count - 1); Log.AppendLine($"  Kreuzung {jp.X:0},{jp.Y:0} ohne erreichbare Ziele"); continue; }
            int before = made;

            // 4) je ankommendem Ast ein Tabellenwegweiser rechts vor der Kreuzung
            for (int a = 0; a < jarms.Count; a++)
            {
                var outDir = jarms[a].dir;
                var head = -outDir;                                  // Fahrtrichtung zur Kreuzung
                var right = new Vector2(-head.Y, head.X);
                var rows = new List<SignRow>();
                foreach (var d in keep.Where(d => d.arm != a))
                {
                    var o = jarms[d.arm].dir;
                    float ang = MathF.Atan2(head.X * o.Y - head.Y * o.X, head.Dot(o));
                    char turn = MathF.Abs(ang) < 0.6f ? 'S' : o.Dot(right) > 0 ? 'R' : 'L';
                    rows.Add(new SignRow { Turn = turn, Name = d.name, Km = d.dist / 1000f, Autobahn = d.ab });
                }
                if (rows.Count == 0) continue;
                rows = rows.OrderBy(r => r.Turn switch { 'S' => 0, 'L' => 1, _ => 2 }).ThenBy(r => r.Autobahn).ThenBy(r => r.Km).Take(5).ToList();
                float w = WidthOf(jarms[a].road.Class);
                foreach (var (back, sideSg) in new[] { (18f, 1f), (24f, 1f), (30f, 1f), (14f, 1f), (36f, 1f), (44f, 1f), (18f, -1f), (26f, -1f), (34f, -1f) })
                {
                    var along = jp + outDir * back;
                    // Fahrbahnmitte des Astes in diesem Abstand suchen
                    float bestD = float.MaxValue; Vector2 axis = along;
                    var rd = jarms[a].road;
                    for (int k = 0; k < rd.Points.Count - 1; k++)
                    {
                        var p0 = rd.Points[k]; var ab2 = rd.Points[k + 1] - p0;
                        float t = Math.Clamp((along - p0).Dot(ab2) / MathF.Max(ab2.LengthSquared(), 1e-4f), 0, 1);
                        var q = p0 + ab2 * t; float dq = q.DistanceTo(along);
                        if (dq < bestD) { bestD = dq; axis = q; }
                    }
                    var pos = axis + right * sideSg * (w / 2 + 1.6f);
                    float dr = DistanceToRoad(pos, out var near);
                    if (near != null && dr < near.Width / 2 + 0.8f) continue;
                    if (Obstacles.Find(pos.X, pos.Y, 0.8f) >= 0) continue;
                    if (signs.Any(s => s.DistanceTo(pos) < 6f)) continue;
                    if (RoadProps.Any(p => p.Kind == PropKind.Ortsschild && p.Pos.DistanceTo(pos) < 5f)) continue;
                    signs.Add(pos);
                    var prop = new RoadProp
                    {
                        Kind = PropKind.Wegweiser, Pos = pos, Y = Height(pos.X, pos.Y), Dir = outDir, Len = 2.6f,
                        Text = string.Join("\n", rows.Select(RowText)),
                    };
                    RoadProps.Add(prop);
                    SignRows[prop] = rows;
                    Log.AppendLine($"  Wegweiser bei {jp.X:0},{jp.Y:0} ({jarms.Count} Äste, aus {jarms[a].road.Name}): " + string.Join("; ", rows.Select(r => $"{r.Turn} {r.Name} {KmText(r.Km)}")));
                    made++;
                    break;
                }
            }
            if (made == before) { Junctions.RemoveAt(Junctions.Count - 1); Log.AppendLine($"  Kreuzung {jp.X:0},{jp.Y:0}: kein Platz für Wegweiser"); }
        }
        Log.AppendLine($"Wegweiser: {Junctions.Count} Kreuzungen außerorts, {made} Tafeln");
    }

    public static string RowText(SignRow r) => $"{r.Turn}|{SignName(r.Name)}|{KmText(r.Km)}";
    /// <summary>Auf Wegweisern steht nur der Ortsname, ohne Zusatz wie „Weiler“ oder „Ruinenstadt“.</summary>
    public static string SignName(string n) => n.StartsWith("Weiler ") ? n[7..] : n.StartsWith("Ruinenstadt ") ? n[12..] : n;
    public static string KmText(float km) => (km = MathF.Max(km, 0.1f)) < 0.95f ? $"{km:0.0} km".Replace('.', ',') : $"{MathF.Round(km):0} km";

    /// <summary>Äste einer Kreuzung: Straßenmitten, die einen Kreis um p schneiden, nach Richtung zusammengefasst.</summary>
    private List<(Vector2 dir, Road road)> ArmsAt(Vector2 p, List<Road> roads)
    {
        var hits = new List<(float ang, Vector2 dir, Road road)>();
        foreach (var rd in roads)
        {
            if (rd.Class == RoadClass.Ortsstrasse) continue;
            for (int k = 0; k < rd.Points.Count - 1; k++)
            {
                var a = rd.Points[k]; var b = rd.Points[k + 1];
                float da = a.DistanceTo(p) - JunctionR, db = b.DistanceTo(p) - JunctionR;
                if ((da < 0) == (db < 0)) continue;
                var x = a.Lerp(b, da / (da - db));
                var dir = (x - p).Normalized();
                hits.Add((MathF.Atan2(dir.Y, dir.X), dir, rd));
            }
        }
        var arms = new List<(Vector2 dir, Road road)>();
        foreach (var h in hits.OrderByDescending(h => WidthOf(h.road.Class)))
            if (!arms.Any(a => a.dir.Dot(h.dir) > MathF.Cos(0.45f))) arms.Add((h.dir, h.road));
        return arms;
    }

    /// <summary>Wegsuche von einem Ast aus (ohne durch die Kreuzung zurück): nächster Ort, nächste Kleinstadt/Stadt, Autobahn.</summary>
    private static List<(string name, float dist, bool ab, int rank)> DestinationsFrom(List<NetNode> nodes, List<Settlement> named, int start, Vector2 junction)
    {
        var res = new List<(string, float, bool, int)>();
        var dist = new Dictionary<int, float> { [start] = 0 };
        var pq = new PriorityQueue<int, float>();
        pq.Enqueue(start, 0);
        bool gotNear = false, gotBig = false, gotAb = false;
        var done = new HashSet<int>();
        while (pq.Count > 0)
        {
            int c = pq.Dequeue();
            if (!done.Add(c)) continue;
            float dc = dist[c];
            if (dc > 7000f) break;
            var nd = nodes[c];
            if (nd.Town >= 0)
            {
                var s = named[nd.Town];
                bool big = s.Type is SettlementType.City or SettlementType.Town;
                float toCentre = dc + nd.P.DistanceTo(s.Pos) * 0.9f;   // Wegweiser zählen bis zur Ortsmitte
                if (!gotNear) { gotNear = true; res.Add((s.Name, toCentre, false, 0)); if (big) gotBig = true; }
                else if (big && !gotBig && !res.Any(r => r.Item1 == s.Name)) { gotBig = true; res.Add((s.Name, toCentre, false, 1)); }
            }
            if (nd.Ramp && !gotAb && dc < 5000f) { gotAb = true; res.Add(("Autobahn", dc, true, 2)); }
            if (gotNear && gotBig && gotAb) break;
            if (nd.Ramp) continue;
            foreach (var (n, d) in nd.Links)
            {
                if (nodes[n].P.DistanceTo(junction) < JunctionR - 4f) continue;
                float nd2 = dc + d;
                if (dist.TryGetValue(n, out float old) && old <= nd2) continue;
                dist[n] = nd2; pq.Enqueue(n, nd2);
            }
        }
        return res;
    }
}
