using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Bezirke eines Ortes (Kapitel 01a, Ortsaufbau).</summary>
public enum District : byte { Keiner, Zentrum, Wohnen, Gewerbe, Industrie, Hof }

/// <summary>
/// Ortsaufbau (Kapitel 01a): Orte bekommen echte Ortsstraßen und klare Bezirke statt verstreuter Gebäude.
/// Kleinstadt und Stadt: Straßenraster mit Zentrum (Geschäfte), Wohngebieten (Häuser mit Garten) und einem
/// Gewerbe-/Industriegebiet auf der Seite der wichtigsten Zufahrt. Dorf und Weiler: Häuser entlang der
/// Durchgangsstraße und kurzer Seitenstraßen, Kirche und Laden im Ortskern, Höfe am Rand.
/// </summary>
public sealed partial class WorldGen
{
    private readonly Dictionary<Settlement, Vector2> _industryDir = new();

    /// <summary>Richtung der wichtigsten überörtlichen Zufahrt (Zubringer, Bundesstraße, sonst irgendeine Straße).</summary>
    private Vector2 MainApproach(Settlement s, Rng r)
    {
        Vector2 best = Vector2.Zero; int bestRank = int.MaxValue;
        foreach (var road in Roads)
        {
            if (road.Class is RoadClass.Feldweg or RoadClass.Pfad or RoadClass.Ortsstrasse) continue;
            Vector2? p = null;
            if (road.Points[0].DistanceTo(s.Pos) < s.Radius * 0.5f) p = road.Points.FirstOrDefault(q => q.DistanceTo(s.Pos) > s.Radius);
            else if (road.Points[^1].DistanceTo(s.Pos) < s.Radius * 0.5f) p = Enumerable.Reverse(road.Points).FirstOrDefault(q => q.DistanceTo(s.Pos) > s.Radius);
            if (p == null || p == Vector2.Zero) continue;
            int rank = road.Name.Contains("Zubringer") ? 0 : (int)road.Class + 1;
            if (rank < bestRank) { bestRank = rank; best = (p.Value - s.Pos).Normalized(); }
        }
        if (best == Vector2.Zero) { float a = r.Range(0, MathF.Tau); best = new Vector2(MathF.Cos(a), MathF.Sin(a)); }
        return best;
    }

    /// <summary>Ortsstraßen anlegen (vor dem Einprägen ins Gelände).</summary>
    private void PlanStreets(Rng r)
    {
        foreach (var s in Settlements)
        {
            if (TownPlan31 && s.Type is SettlementType.Town or SettlementType.City) { PlanTownOrganic31(s, r); continue; }   // Stadtbild ab ls-gen-3.1
            switch (s.Type)
            {
                case SettlementType.Town or SettlementType.City:
                {
                    _industryDir[s] = MainApproach(s, r);
                    float pitch = s.Type == SettlementType.City ? 60f : 46f;
                    float lim = s.Radius - 6f;
                    int n = (int)(lim / pitch);
                    var ends = new List<Vector2>();
                    for (int k = -n; k <= n; k++)
                    {
                        float o = k * pitch;
                        float half = MathF.Sqrt(MathF.Max(0, lim * lim - o * o));
                        if (half < pitch * 0.6f) continue;
                        AddStreet(s, s.Pos + new Vector2(-half, o), s.Pos + new Vector2(half, o), s.Type == SettlementType.City && k == 0 ? 10f : 7f);
                        AddStreet(s, s.Pos + new Vector2(o, -half), s.Pos + new Vector2(o, half), s.Type == SettlementType.City && k == 0 ? 10f : 7f);
                        ends.Add(s.Pos + new Vector2(-half, o)); ends.Add(s.Pos + new Vector2(half, o));
                        ends.Add(s.Pos + new Vector2(o, -half)); ends.Add(s.Pos + new Vector2(o, half));
                    }
                    TrimApproaches(s, lim, ends);
                    break;
                }
                case SettlementType.Village:
                {
                    // ein bis zwei Seitenstraßen vom Ortskern in Richtungen ohne Durchgangsstraße
                    int lanes = s.Radius > 90 ? 3 : 2;
                    var used = new List<Vector2>();
                    foreach (var road in Roads)
                        foreach (var q in road.Points)
                            if (q.DistanceTo(s.Pos) > s.Radius * 0.4f && q.DistanceTo(s.Pos) < s.Radius) { used.Add((q - s.Pos).Normalized()); break; }
                    var dirs = new[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) }
                        .OrderBy(d => used.Count == 0 ? r.Range(0, 1) : used.Max(u => u.Dot(d))).ToList();
                    for (int k = 0; k < lanes && k < dirs.Count; k++)
                    {
                        var d = dirs[k];
                        if (used.Count > 0 && used.Max(u => u.Dot(d)) > 0.8f) continue;
                        if (TownPlan31) VillageLane31(s, d, r);   // Stadtbild: geschwungen nach Gelände
                        else AddStreet(s, s.Pos + d * 6f, s.Pos + d * s.Radius * 0.85f, 5f);
                    }
                    break;
                }
            }
        }
    }

    /// <summary>Überörtliche Straßen enden am Rand des Straßenrasters und münden in die nächste Ortsstraße, statt quer durch die Blöcke zur Ortsmitte zu laufen.</summary>
    private void TrimApproaches(Settlement s, float lim, List<Vector2> ends)
    {
        if (ends.Count == 0) return;
        foreach (var road in Roads)
        {
            if (road.Class is RoadClass.Ortsstrasse or RoadClass.Autobahn or RoadClass.Rampe or RoadClass.Umgehung) continue;
            bool atStart = road.Points[0].DistanceTo(s.Pos) < s.Radius * 0.5f, atEnd = road.Points[^1].DistanceTo(s.Pos) < s.Radius * 0.5f;
            if (!atStart && !atEnd) continue;
            if (atStart) { road.Points.Reverse(); road.Heights.Reverse(); }
            // ersten Punkt innerhalb des Rasters finden und dort abschneiden
            int cut = road.Points.FindIndex(q => q.DistanceTo(s.Pos) < lim + 4f);
            if (cut <= 0) { if (atStart) { road.Points.Reverse(); road.Heights.Reverse(); } continue; }
            var edge = road.Points[cut - 1];
            road.Points.RemoveRange(cut, road.Points.Count - cut);
            road.Heights.RemoveRange(cut, road.Heights.Count - cut);
            var target = ends.OrderBy(e => e.DistanceTo(edge)).First();
            int n = Math.Max(1, (int)(edge.DistanceTo(target) / 15f));
            float h0 = road.Heights[^1], h1 = Height(target.X, target.Y);
            for (int k = 1; k <= n; k++) { road.Points.Add(edge.Lerp(target, k / (float)n)); road.Heights.Add(h0 + (h1 - h0) * k / n); }
            // Höhe an der Einmündung = Ortsstraße; Steigung rückwärts auf das Klassenmaß begrenzen
            float g = MaxGrade(road.Class) * 0.97f;
            road.Heights[^1] = h1;
            for (int k = road.Points.Count - 2; k >= 0; k--)
            {
                float d = road.Points[k].DistanceTo(road.Points[k + 1]) * g;
                road.Heights[k] = Math.Clamp(road.Heights[k], road.Heights[k + 1] - d, road.Heights[k + 1] + d);
            }
            if (atStart) { road.Points.Reverse(); road.Heights.Reverse(); }
        }
    }

    private void AddStreet(Settlement s, Vector2 a, Vector2 b, float width)
    {
        var road = new Road { Class = RoadClass.Ortsstrasse, Width = width, Name = "Ortsstraße " + s.Name };
        int n = Math.Max(2, (int)(a.DistanceTo(b) / 20f));
        for (int k = 0; k <= n; k++) road.Points.Add(a.Lerp(b, k / (float)n));
        foreach (var p in road.Points) road.Heights.Add(Height(p.X, p.Y));
        // Ortsstraßen folgen dem (abgeflachten) Ortsgelände, nur leicht geglättet
        for (int k = 1; k < road.Heights.Count - 1; k++) road.Heights[k] = (road.Heights[k - 1] + road.Heights[k] * 2 + road.Heights[k + 1]) / 4f;
        if (TownPlan31)   // ab 3.1 bleibt das Ortsgelände uneben: Steigung wie bei den geschwungenen Ortsstraßen begrenzen
        {
            float g = MaxGrade(RoadClass.Ortsstrasse) * 0.95f;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int k = 1; k < road.Points.Count; k++) { float l = road.Points[k].DistanceTo(road.Points[k - 1]) * g; road.Heights[k] = Math.Clamp(road.Heights[k], road.Heights[k - 1] - l, road.Heights[k - 1] + l); }
                for (int k = road.Points.Count - 2; k >= 0; k--) { float l = road.Points[k].DistanceTo(road.Points[k + 1]) * g; road.Heights[k] = Math.Clamp(road.Heights[k], road.Heights[k + 1] - l, road.Heights[k + 1] + l); }
            }
        }
        Roads.Add(road);
    }

    // ---------------------------------------------------------------- Kleinstadt und Stadt

    private void TownLayout(Settlement s, Rng r, bool city)
    {
        if (TownPlan31) { TownLayoutOrganic31(s, r, city); return; }   // Stadtbild ab ls-gen-3.1 (TownPlan.cs)
        float pitch = city ? 60f : 46f, street = city ? 10f : 7f;
        float block = pitch - street - 2f;
        var ind = _industryDir.TryGetValue(s, out var dI) ? dI : new Vector2(1, 0);
        int n = (int)(s.Radius / pitch) + 1;
        for (int gx = -n; gx < n; gx++)
            for (int gz = -n; gz < n; gz++)
            {
                var bc = s.Pos + new Vector2((gx + 0.5f) * pitch, (gz + 0.5f) * pitch);
                float d = bc.DistanceTo(s.Pos);
                if (d > s.Radius - block * 0.55f) continue;
                float rel = d / s.Radius;
                var dir = (bc - s.Pos).Normalized();
                District dist = rel < (city ? 0.36f : 0.3f) ? District.Zentrum
                    : dir.Dot(ind) > 0.55f && rel > 0.45f ? District.Industrie
                    : rel < 0.55f && dir.Dot(ind) > 0.2f ? District.Gewerbe
                    : District.Wohnen;
                if (r.Chance(city ? 0.05 : 0.1)) continue;   // Plätze, Parks, Brachen
                var blockRect = new Rect2(bc - new Vector2(block, block) * 0.5f, new Vector2(block, block));
                switch (dist)
                {
                    case District.Zentrum:
                        if (city) CityBlocks(s, r, blockRect, rel, 2, 4, 14f, 42f);
                        else ShopRow(s, r, blockRect);
                        break;
                    case District.Gewerbe:
                        if (city) CityBlocks(s, r, blockRect, rel, 2, 3, 8f, 18f);
                        else { ShopRow(s, r, blockRect); }
                        break;
                    case District.Industrie:
                        Industry(s, r, blockRect);
                        break;
                    default:
                        Residential(s, r, blockRect, city);
                        break;
                }
            }
    }

    private Building Place(Settlement s, BuildingKind kind, Vector2 c, Vector2 size, float h, Rng r, District d, bool enterable = true, Vector2? face = null)
    {
        var rect = new Rect2(c - size * 0.5f, size);
        if (Overlaps(s, rect, 2.5f) || RectOnRoad(rect, 1.0f)) return null;
        var b = MakeBuilding(s, kind, c, size, h, r, enterable);
        b.District = d;
        if (face is Vector2 f)
        {
            var t = f - c;
            b.DoorSide = MathF.Abs(t.X) > MathF.Abs(t.Y) ? (t.X > 0 ? 1 : 3) : (t.Y > 0 ? 2 : 0);
        }
        s.Buildings.Add(b);
        return b;
    }

    /// <summary>Genaue Prüfung: schneidet eine Fahrbahn (mit Rand) das Rechteck? Unbefestigte Wege zählen nicht.</summary>
    private bool RectOnRoad(Rect2 rect, float margin)
    {
        foreach (var road in Roads)
        {
            if (road.Unpaved) continue;
            float pad = road.Width / 2 + margin;
            var g = rect.Grow(pad);
            for (int k = 0; k < road.Points.Count - 1; k++)
            {
                var a = road.Points[k]; var b = road.Points[k + 1];
                if (MathF.Max(a.X, b.X) < g.Position.X || MathF.Min(a.X, b.X) > g.End.X || MathF.Max(a.Y, b.Y) < g.Position.Y || MathF.Min(a.Y, b.Y) > g.End.Y) continue;
                int n = Math.Max(1, (int)(a.DistanceTo(b) / 1.0f));
                for (int t = 0; t <= n; t++) if (g.HasPoint(a.Lerp(b, t / (float)n))) return true;
            }
        }
        return false;
    }

    /// <summary>Nächster Punkt auf der nächsten Ortsstraße (für die Türausrichtung).</summary>
    private Vector2 StreetFront(Vector2 c)
    {
        DistanceToRoad(c, out var road);
        if (road == null) return c;
        Vector2 best = c; float bd = float.MaxValue;
        for (int k = 0; k < road.Points.Count - 1; k++)
        {
            var a = road.Points[k]; var ab = road.Points[k + 1] - a; float l2 = MathF.Max(ab.LengthSquared(), 1e-4f);
            float t = Math.Clamp((c - a).Dot(ab) / l2, 0, 1);
            var q = a + ab * t;
            if (q.DistanceTo(c) < bd) { bd = q.DistanceTo(c); best = q; }
        }
        return best;
    }

    private void CityBlocks(Settlement s, Rng r, Rect2 blk, float rel, int lotsMin, int lotsMax, float hMin, float hMax)
    {
        int lots = r.Int(lotsMin, lotsMax + 1);
        bool alongX = r.Chance(0.5);
        float lotW = (alongX ? blk.Size.X : blk.Size.Y) / lots;
        for (int l = 0; l < lots; l++)
        {
            float w = lotW - r.Range(1f, 3f), dd = (alongX ? blk.Size.Y : blk.Size.X) - r.Range(2f, 8f);
            var c = alongX ? new Vector2(blk.Position.X + lotW * (l + 0.5f), blk.GetCenter().Y) : new Vector2(blk.GetCenter().X, blk.Position.Y + lotW * (l + 0.5f));
            var size = alongX ? new Vector2(w, dd) : new Vector2(dd, w);
            float cf = 1f - Math.Clamp(rel, 0, 1);
            float h = hMin + (hMax - hMin) * (0.25f + 0.75f * cf) * r.Range(0.55f, 1.1f);
            var b = Place(s, BuildingKind.CityBlock, c, size, MathF.Round(h / 3.1f) * 3.1f, r, rel < 0.4f ? District.Zentrum : District.Gewerbe, false);
            if (b != null) b.Ruined = r.Chance(0.55);
        }
    }

    /// <summary>Geschäftszeile: Läden mit Front zur Straße, an zwei gegenüberliegenden Blockseiten.</summary>
    private void ShopRow(Settlement s, Rng r, Rect2 blk)
    {
        bool alongX = r.Chance(0.5);
        foreach (int side in new[] { -1, 1 })
        {
            int lots = r.Int(2, 4);
            float len = alongX ? blk.Size.X : blk.Size.Y, lotW = len / lots;
            for (int l = 0; l < lots; l++)
            {
                float w = lotW - r.Range(0.8f, 2f), dd = r.Range(9f, 12f);
                float along = (alongX ? blk.Position.X : blk.Position.Y) + lotW * (l + 0.5f);
                float across = (alongX ? blk.GetCenter().Y : blk.GetCenter().X) + side * ((alongX ? blk.Size.Y : blk.Size.X) / 2 - dd / 2 - 0.5f);
                var c = alongX ? new Vector2(along, across) : new Vector2(across, along);
                var size = alongX ? new Vector2(w, dd) : new Vector2(dd, w);
                float h = r.Chance(0.5) ? 6.2f : 9.3f;
                var face = alongX ? new Vector2(c.X, c.Y + side * 30f) : new Vector2(c.X + side * 30f, c.Y);
                var kind = r.Chance(0.75) ? BuildingKind.Shop : BuildingKind.Workshop;
                Place(s, kind, c, size, h, r, District.Zentrum, kind == BuildingKind.Workshop || h < 8f, face);
            }
        }
    }

    /// <summary>Wohngebiet: Einfamilienhäuser mit Garten, Front zur Straße, Abstand zum Nachbarn.</summary>
    private void Residential(Settlement s, Rng r, Rect2 blk, bool city)
    {
        bool alongX = r.Chance(0.5);
        foreach (int side in new[] { -1, 1 })
        {
            int lots = (int)((alongX ? blk.Size.X : blk.Size.Y) / r.Range(13f, 17f));
            float len = alongX ? blk.Size.X : blk.Size.Y, lotW = len / Math.Max(1, lots);
            for (int l = 0; l < lots; l++)
            {
                if (r.Chance(0.12)) continue;   // unbebautes Grundstück
                float w = MathF.Min(lotW - 4f, r.Range(8f, 12.5f)), dd = r.Range(8f, 11f);
                if (w < 6.5f) continue;
                float setback = r.Range(3f, 5.5f);
                float along = (alongX ? blk.Position.X : blk.Position.Y) + lotW * (l + 0.5f);
                float across = (alongX ? blk.GetCenter().Y : blk.GetCenter().X) + side * ((alongX ? blk.Size.Y : blk.Size.X) / 2 - setback - dd / 2);
                var c = alongX ? new Vector2(along, across) : new Vector2(across, along);
                var size = alongX ? new Vector2(w, dd) : new Vector2(dd, w);
                var face = alongX ? new Vector2(c.X, c.Y + side * 30f) : new Vector2(c.X + side * 30f, c.Y);
                Place(s, BuildingKind.House, c, size, r.Chance(0.45) ? 6.2f : 3.3f, r, District.Wohnen, true, face);
                // Gartenschuppen hinter dem Haus
                if (r.Chance(0.3))
                {
                    var back = alongX ? new Vector2(c.X + r.Range(-1.5f, 1.5f), c.Y - side * (dd / 2 + 4f)) : new Vector2(c.X - side * (dd / 2 + 4f), c.Y + r.Range(-1.5f, 1.5f));
                    Place(s, BuildingKind.Shed, back, new Vector2(r.Range(3.5f, 4.5f), r.Range(3f, 4f)), 2.6f, r, District.Wohnen, false, c);
                }
            }
        }
    }

    /// <summary>Gewerbe-/Industriegebiet: Lagerhallen und Werkstätten, große Grundstücke.</summary>
    private void Industry(Settlement s, Rng r, Rect2 blk)
    {
        int halls = r.Chance(0.6) ? 1 : 2;
        bool alongX = r.Chance(0.5);
        float len = alongX ? blk.Size.X : blk.Size.Y, lotW = len / halls;
        for (int l = 0; l < halls; l++)
        {
            float w = MathF.Min(lotW - 4f, r.Range(16f, 26f)), dd = r.Range(12f, MathF.Min(18f, (alongX ? blk.Size.Y : blk.Size.X) - 6f));
            float along = (alongX ? blk.Position.X : blk.Position.Y) + lotW * (l + 0.5f);
            var c = alongX ? new Vector2(along, blk.GetCenter().Y) : new Vector2(blk.GetCenter().X, along);
            var size = alongX ? new Vector2(w, dd) : new Vector2(dd, w);
            var kind = r.Chance(0.7) ? BuildingKind.Warehouse : BuildingKind.Workshop;
            Place(s, kind, c, size, kind == BuildingKind.Warehouse ? r.Range(6.5f, 8f) : 4.6f, r, District.Industrie, true, StreetFront(c));
        }
    }

    // ---------------------------------------------------------------- Dorf und Weiler

    /// <summary>Häuser entlang der Straßen im Ort, Ortskern mit Kirche und Laden, Höfe am Rand.</summary>
    private void VillageLayout(Settlement s, Rng r, int target, bool hamlet)
    {
        var streets = Roads.Where(rd => rd.Class is not (RoadClass.Autobahn or RoadClass.Rampe or RoadClass.Pfad) && rd.Points.Any(q => q.DistanceTo(s.Pos) < s.Radius)).ToList();
        int made = 0;
        // Ortskern
        if (!hamlet)
        {
            foreach (var (kind, ch) in new[] { (BuildingKind.Church, 0.7), (BuildingKind.Shop, 0.6), (BuildingKind.FireStation, 0.35) })
            {
                if (!r.Chance(ch)) continue;
                for (int t = 0; t < 30; t++)
                {
                    var (p, side, tan) = StreetSpot(s, streets, r, 0, s.Radius * 0.45f);
                    if (p == null) break;
                    var size = kind switch { BuildingKind.Church => new Vector2(9, 18), BuildingKind.FireStation => new Vector2(r.Range(11, 14), r.Range(9, 11)), _ => new Vector2(r.Range(9, 12), r.Range(8, 10)) };
                    if (MathF.Abs(tan.X) < MathF.Abs(tan.Y)) size = new Vector2(size.Y, size.X);
                    float off = (MathF.Abs(side.X) > 0.5f ? size.X : size.Y) / 2 + 6f;
                    var c = p.Value + side * off;
                    if (Place(s, kind, c, size, kind == BuildingKind.Church ? 9f : 4.6f, r, District.Zentrum, true, p.Value) != null) { made++; break; }
                }
            }
        }
        // Wohnhäuser entlang der Straßen (Straßendorf), außen Bauernhöfe mit Scheune
        int fails = 0;
        while (made < target && fails < target * 25)
        {
            var (p, side, tan) = StreetSpot(s, streets, r, hamlet ? 4 : 10, s.Radius * 0.95f);
            if (p == null) break;
            float rel = p.Value.DistanceTo(s.Pos) / s.Radius;
            bool farm = rel > 0.55f && r.Chance(hamlet ? 0.45 : 0.3);
            var size = farm ? new Vector2(r.Range(9, 12.5f), r.Range(8.5f, 11)) : new Vector2(r.Range(8f, 12f), r.Range(7.5f, 10.5f));
            float off = (MathF.Abs(side.X) > 0.5f ? size.X : size.Y) / 2 + r.Range(4f, 7f);
            var c = p.Value + side * off;
            var b = Place(s, farm ? BuildingKind.Farmhouse : BuildingKind.House, c, size, r.Chance(0.4) ? 6.2f : 3.3f, r, farm ? District.Hof : (rel < 0.35f ? District.Zentrum : District.Wohnen), true, p.Value);
            if (b == null) { fails++; continue; }
            made++;
            if (farm && made < target)
            {
                // Scheune hinter dem Bauernhaus
                var bs = new Vector2(r.Range(12, 15), r.Range(9, 11));
                if (MathF.Abs(side.X) > 0.5f) bs = new Vector2(bs.Y, bs.X);
                var bcen = c + side * ((MathF.Abs(side.X) > 0.5f ? size.X + bs.X : size.Y + bs.Y) / 2 + 5f);
                if (Place(s, BuildingKind.Barn, bcen, bs, 6.5f, r, District.Hof, true, c) != null) made++;
            }
            else if (!hamlet && made < target && r.Chance(0.2))
            {
                var sh = c + side * ((MathF.Abs(side.X) > 0.5f ? size.X : size.Y) / 2 + 3.5f) + tan * r.Range(-2f, 2f);
                if (Place(s, BuildingKind.Shed, sh, new Vector2(r.Range(3.5f, 5f), r.Range(3f, 4f)), 2.6f, r, District.Wohnen, false, c) != null) made++;
            }
        }
        // falls die Straßen nicht reichen: Rest locker am Ortsrand (wie Streusiedlung)
        // höchstens ein Fünftel abseits, damit das Dorf ein Straßendorf bleibt (Kapitel 01a)
        int rest = hamlet ? target - made : Math.Min(target - made, made / 4);
        if (rest > 0) ScatterHouses(s, r, rest, hamlet ? 6 : 10, s.Radius * 0.9f, new[] { BuildingKind.House, BuildingKind.Farmhouse });
    }

    /// <summary>Zufälliger Punkt auf einer Straße im Ort (Abstand zum Kern zwischen min und max), mit Seitenrichtung (achsparallel).</summary>
    private (Vector2? p, Vector2 side, Vector2 tan) StreetSpot(Settlement s, List<Road> streets, Rng r, float min, float max)
    {
        if (streets.Count == 0) return (null, default, default);
        for (int t = 0; t < 20; t++)
        {
            var road = streets[r.Int(0, streets.Count)];
            int k = r.Int(0, road.Points.Count - 1);
            var p = road.Points[k].Lerp(road.Points[k + 1], r.Range(0, 1));
            float d = p.DistanceTo(s.Pos);
            if (d < min || d > max) continue;
            var tan = (road.Points[k + 1] - road.Points[k]).Normalized();
            var perp = new Vector2(-tan.Y, tan.X) * (r.Chance(0.5) ? 1 : -1);
            // Gebäude sind achsparallel: Seitenrichtung auf die nächste Achse runden
            var side = MathF.Abs(perp.X) > MathF.Abs(perp.Y) ? new Vector2(MathF.Sign(perp.X), 0) : new Vector2(0, MathF.Sign(perp.Y));
            var axTan = new Vector2(MathF.Abs(side.Y), MathF.Abs(side.X));
            return (p + side * (road.Width / 2), side, axTan);
        }
        return (null, default, default);
    }
}
