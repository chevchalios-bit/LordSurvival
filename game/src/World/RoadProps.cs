using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Straßenausstattung (Kapitel 01a): Leitplanken, Mittelwand, Trümmersperren an den Autobahnenden, Orts- und Ausfahrtschilder.</summary>
public enum PropKind : byte { Leitplanke, Mittelwand, Betonsperre, Wrack, Ortsschild, Ausfahrtschild, Wegweiser, Strommast }

public sealed class RoadProp
{
    public PropKind Kind;
    public Vector2 Pos;        // Mitte am Boden
    public float Y;            // Bodenhöhe
    public Vector2 Dir;        // Längsrichtung (Schilder: Blickrichtung der Tafel, zum ankommenden Verkehr)
    public float Len;
    public float Pitch;        // Längsneigung (Steigung der Fahrbahn)
    public string Text = "";
}

public sealed class AutobahnExit
{
    public Road Road;
    public int Index;
    public Vector2 Pos;
    public Vector2 Side;
    public string Town;
}

public sealed partial class WorldGen
{
    public readonly List<RoadProp> RoadProps = new();
    /// <summary>Ab ls-gen-3.1 (Lord Z01/Z19): Freileitungen zwischen Strommasten und zu den Häusern, je Draht Anfang und Ende.</summary>
    public readonly List<(Vector3 a, Vector3 b, float sag)> PowerWires = new();
    public const float RailPiece = 6.25f;

    private void PlaceRoadProps(Rng r)
    {
        foreach (var ab in Roads.Where(x => x.Class == RoadClass.Autobahn)) PlaceAutobahnProps(ab, r);
        PlaceTownSigns();
        PlaceWayfinding();
        Log.AppendLine("Straßenausstattung: " + string.Join(", ", RoadProps.GroupBy(p => p.Kind).Select(g => $"{g.Key} {g.Count()}")));
    }

    private static float RoadY(Road road, int i, float u) => road.Heights[i] + (road.Heights[i + 1] - road.Heights[i]) * u;

    private void PlaceAutobahnProps(Road ab, Rng r)
    {
        float hw = WidthOf(RoadClass.Autobahn) / 2;
        var exits = Exits.Where(e => e.Road == ab).ToList();
        var ramps = Roads.Where(x => x.Class == RoadClass.Rampe).ToList();
        int n = ab.Points.Count;
        for (int i = 0; i < n - 1; i++)
        {
            var a = ab.Points[i]; var b = ab.Points[i + 1];
            float l = a.DistanceTo(b);
            if (l < 0.5f) continue;
            var dir = (b - a) / l;
            var side = new Vector2(-dir.Y, dir.X);
            int parts = Math.Max(1, (int)MathF.Round(l / RailPiece));
            float pitch = MathF.Atan((ab.Heights[i + 1] - ab.Heights[i]) / l);
            bool nearEnd = i < 2 || i >= n - 3;
            for (int q = 0; q < parts; q++)
            {
                float u = (q + 0.5f) / parts;
                var m = a.Lerp(b, u);
                float y = RoadY(ab, i, u);
                float len = l / parts + 0.05f;
                RoadProps.Add(new RoadProp { Kind = PropKind.Mittelwand, Pos = m, Y = y, Dir = dir, Len = len, Pitch = pitch });
                if (nearEnd) continue;
                foreach (float sg in new[] { -1f, 1f })
                {
                    var off = side * sg;
                    // Lücke an den Anschlussstellen: dort münden Ein- und Ausfahrt
                    if (exits.Any(e => Math.Abs(e.Index - i) <= 6 && e.Side.Dot(off) > 0)) continue;
                    var railPos = m + off * (hw - 0.45f);
                    if (ramps.Any(rp => DistToPolyline(railPos, rp) < rp.Width / 2 + 0.8f)) continue;   // nie quer über eine Rampe
                    RoadProps.Add(new RoadProp { Kind = PropKind.Leitplanke, Pos = railPos, Y = y, Dir = dir, Len = len, Pitch = pitch });
                }
            }
        }
        // Trümmersperren an beiden Enden: Betonblöcke quer, dahinter liegengebliebene Wracks
        foreach (bool start in new[] { true, false })
        {
            int i0 = start ? 0 : n - 2;
            var p0 = start ? ab.Points[0] : ab.Points[^1];
            var inward = (start ? ab.Points[1] - ab.Points[0] : ab.Points[^2] - ab.Points[^1]).Normalized();
            var side = new Vector2(-inward.Y, inward.X);
            float y = start ? ab.Heights[0] : ab.Heights[^1];
            var line = p0 + inward * 10f;
            for (float t = -hw + 1.5f; t <= hw - 1.4f; t += 3.1f)
                RoadProps.Add(new RoadProp { Kind = PropKind.Betonsperre, Pos = line + side * t, Y = y, Dir = side, Len = 3f });
            int wrecks = 4 + r.Int(0, 4);
            for (int k = 0; k < wrecks; k++)
            {
                float ang = r.Range(0, MathF.Tau);
                var pos = p0 + inward * r.Range(1f, 8f) + side * r.Range(-hw + 2f, hw - 2f);
                RoadProps.Add(new RoadProp { Kind = PropKind.Wrack, Pos = pos, Y = y, Dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang)), Len = 4.4f });
            }
        }
        // Ausfahrtschilder je Fahrtrichtung, rund 250 m vor der Anschlussstelle, am Rand der Anschlussseite
        foreach (var e in exits)
            foreach (int dk in new[] { -10, 10 })
            {
                int k = Math.Clamp(e.Index + dk, 2, n - 3);
                var tan = (ab.Points[k + 1] - ab.Points[k - 1]).Normalized();
                var face = dk < 0 ? -tan : tan;   // Tafel schaut dem ankommenden Verkehr entgegen
                var perp = new Vector2(-tan.Y, tan.X);
                if (perp.Dot(e.Side) < 0) perp = -perp;   // örtliche Senkrechte auf der Anschlussseite
                var pos = ab.Points[k] + perp * (hw + 2.4f);
                float dr = DistanceToRoad(pos, out var other);
                if (other != null && other != ab && dr < other.Width / 2 + 0.6f)
                {
                    // Platz neben einer anderen Straße (Zubringer, Brückenrampe): etwas weiter vorn aufstellen
                    int k2 = Math.Clamp(k + (dk < 0 ? -2 : 2), 2, n - 3);
                    var tan2 = (ab.Points[k2 + 1] - ab.Points[k2 - 1]).Normalized();
                    var perp2 = new Vector2(-tan2.Y, tan2.X);
                    if (perp2.Dot(e.Side) < 0) perp2 = -perp2;
                    pos = ab.Points[k2] + perp2 * (hw + 2.4f);
                }
                RoadProps.Add(new RoadProp { Kind = PropKind.Ausfahrtschild, Pos = pos, Y = Height(pos.X, pos.Y), Dir = face, Len = 4.2f, Text = "Ausfahrt\n" + e.Town });
            }
    }

    private void PlaceTownSigns()
    {
        foreach (var s in Settlements.Where(x => x.Type is SettlementType.City or SettlementType.Town or SettlementType.Village or SettlementType.Hamlet))
        {
            float rad = s.Radius + (s.Type == SettlementType.City ? 25f : 12f);
            var placed = new List<Vector2>();
            foreach (var road in Roads)
            {
                if (road.Unpaved || road.Class is RoadClass.Autobahn or RoadClass.Rampe or RoadClass.Ortsstrasse) continue;
                for (int i = 0; i < road.Points.Count - 1; i++)
                {
                    float d0 = road.Points[i].DistanceTo(s.Pos), d1 = road.Points[i + 1].DistanceTo(s.Pos);
                    if ((d0 >= rad) == (d1 >= rad)) continue;
                    float u = (d0 - rad) / (d0 - d1);
                    var p = road.Points[i].Lerp(road.Points[i + 1], u);
                    var dir = (road.Points[i + 1] - road.Points[i]).Normalized();
                    var inward = d1 < d0 ? dir : -dir;           // Fahrtrichtung in den Ort
                    if (road.BridgePoints.Contains(i) || road.BridgePoints.Contains(i + 1)) continue;
                    // rechter Fahrbahnrand (Rechtsverkehr); wenn dort kein Platz ist: etwas weiter draußen oder links
                    foreach (var (back, sg) in new[] { (0f, 1f), (8f, 1f), (16f, 1f), (0f, -1f), (8f, -1f), (24f, 1f), (16f, -1f) })
                    {
                        var right = new Vector2(-inward.Y, inward.X) * sg;
                        var pos = p - inward * back + right * (road.Width / 2 + 1.2f);
                        if (placed.Any(q => q.DistanceTo(pos) < 30f)) break;
                        float dr = DistanceToRoad(pos, out var near);
                        if (near != null && dr < near.Width / 2 + 0.5f) continue;
                        if (Obstacles.Find(pos.X, pos.Y, 0.6f) >= 0) continue;
                        placed.Add(pos);
                        RoadProps.Add(new RoadProp { Kind = PropKind.Ortsschild, Pos = pos, Y = Height(pos.X, pos.Y), Dir = -inward, Len = 1.6f, Text = s.Name });
                        break;
                    }
                }
            }
        }
    }
}
