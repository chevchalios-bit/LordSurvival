using System;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Unterstand (offene Pfostenhalle für Holz, Wagen und Geräte) aus Blöcken (POI-Bauer 1, ls-gen-3.1, neue Art BuildingKind.Shelter).
/// Vorn offen mit Holzpfosten alle 3 m, Rückwand aus Brettern, Satteldach ohne Decke. Varianten: 0 = Holzlager (Seiten offen, Brennholz
/// an der Rückwand), 1 = Wagenremise (eine Seite zu, Leiterwagen, Strohballen), 2 = Gerätehalle (beide Seiten zu, Wagen, Werkzeug, Kiste).
/// </summary>
internal static class Unterstand
{
    internal static void Plan(WorldGen w, Settlement s, Building b, Rng r) { b.Height = StoreyCells + 3; b.Style = LandBau.Variant(b, 3); }

    /// <summary>Keine Tür (offen); Räume keine.</summary>
    internal static void Openings(Building b, Rng r) { b.Openings.Clear(); b.Cuts = Array.Empty<float>(); b.InnerDoor = Array.Empty<float>(); }

    internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
    {
        int v = LandBau.Variant(b, 3);
        var f = new LandBau.Frame(p, b.DoorSide);
        var m = LandBau.Wood;
        Foundation(w, p, p.X0, p.Z0, p.X1, p.Z1, m.found, BMat.Holz);   // Bohlen: Beton wirkte als helle Grundplatte
        bool leftClosed = v >= 1, rightClosed = v == 2;
        for (int y = p.Yg; y < p.Yg + StoreyCells; y++)
        {
            // Rückwand mit Ecken
            for (int u = 0; u <= f.Wu; u++)
            {
                var c = f.At(u, f.Wv);
                bool corner = u == 0 || u == f.Wu;
                if (corner) Put(p, c.x, y, c.z, WallCorner, m.wall, c.x == p.X0 ? (c.z == p.Z0 ? 0 : 3) : (c.z == p.Z0 ? 1 : 2), Part.Ecke);
                else Put(p, c.x, y, c.z, WallMid, m.wall, f.WallRot(true), Part.Wand);
            }
            // Seitenwände (geschlossen) bzw. Pfosten an der offenen Seite
            foreach (var (u, closed) in new[] { (0, leftClosed), (f.Wu, rightClosed) })
                for (int vv = 1; vv < f.Wv; vv++)
                {
                    var c = f.At(u, vv);
                    if (closed) Put(p, c.x, y, c.z, WallMid, m.wall, f.WallRot(false), Part.Wand);
                    else if (vv % 3 == 0 && f.Wv - vv >= 2) Put(p, c.x, y, c.z, BShape.Saeule, BMat.Holz, 0, Part.Stuetze);
                }
            // offene Front: Pfosten an den Ecken und alle 3 m
            for (int u = 0; u <= f.Wu; u++)
                if (u == 0 || u == f.Wu || (u % 3 == 0 && f.Wu - u >= 2)) { var c = f.At(u, 0); Put(p, c.x, y, c.z, BShape.Saeule, BMat.Holz, 0, Part.Stuetze); }
        }
        int top = p.Yg + StoreyCells;
        GableRoof(p, top, m, false);
        // offene Seiten ohne Plattenrand (Nachtrag H, Bau/Welt R54 P1): Randzellen ohne Wand verlieren den Unterbau,
        // unter den Pfosten bleibt ein schlanker Ziegelpfeiler; die Bohlen liegen nur innerhalb der Pfostenflucht
        for (int x = p.X0; x <= p.X1; x++)
            for (int z = p.Z0; z <= p.Z1; z++)
            {
                if (x != p.X0 && x != p.X1 && z != p.Z0 && z != p.Z1) continue;
                p.Cells.TryGetValue((x, p.Yg, z), out var above);
                bool hasAbove = p.Cells.ContainsKey((x, p.Yg, z));
                if (hasAbove && above.Part is Part.Wand or Part.Ecke) continue;
                foreach (var k in p.Cells.Keys.Where(k => k.x == x && k.z == z && k.y < p.Yg && p.Cells[k].Part == Part.Fundament).ToList())
                {
                    if (hasAbove && above.Part == Part.Stuetze) p.Cells[k] = new Cell(BShape.Saeule, BMat.Ziegel, 0, Part.Fundament);
                    else p.Cells.Remove(k);
                }
            }
        foreach (var k in p.Cells.Where(kv => kv.Key.y == top && kv.Value.Part == Part.Decke).Select(kv => kv.Key).ToList()) p.Cells.Remove(k);
        p.Extra.RemoveAll(e => e.cell.Part == Part.Decke);

        if (p.State == PoiState.Ruine) return;
        var rr = new Rng(Rng.Mix((ulong)b.HouseId + 19, 0x0FFE));
        var back = f.At(f.Wu / 2, f.Wv - 1);
        var inV = new Vector3(-f.Out.x, 0, -f.Out.z);
        var mid = new Vector3(back.x + 0.5f, p.Yg, back.z + 0.5f) + inV * 0.25f;
        switch (v)
        {
            case 0:
                LandBau.Firewood(p, mid, f.WallRot(true) == 0, f.Wu - 1.5f, 1.4f);
                LandBau.Firewood(p, mid - inV * 0.5f, f.WallRot(true) == 0, f.Wu - 2.5f, 1.0f);
                break;
            case 1:
            {
                var cc = f.At(f.Wu / 2, f.Wv / 2);
                LandBau.Cart(p, new Vector3(cc.x + 0.5f, p.Yg, cc.z + 0.5f), f.WallRot(true) == 0, p.State != PoiState.Intakt);
                var bc = f.At(f.Wu - 1, f.Wv - 1);
                LandBau.Bales(p, new Vector3(bc.x + 0.5f, p.Yg, bc.z + 0.5f), f.WallRot(false) == 0, rr.Int(2, 4), 3);
                break;
            }
            default:
            {
                var cc = f.At(f.Wu / 2 + 1, f.Wv / 2);
                LandBau.Cart(p, new Vector3(cc.x + 0.5f, p.Yg, cc.z + 0.5f), f.WallRot(true) == 0, p.State != PoiState.Intakt);
                var tc = f.At(1, f.Wv - 1);
                LandBau.Tools(p, new Vector3(tc.x + 0.5f, p.Yg, tc.z + 0.5f) + inV * 0.2f, f.U);
                var kc = f.At(f.Wu - 1, f.Wv - 1);
                p.ExtraCrates.Add((new Vector3(kc.x + 0.5f, p.Yg, kc.z + 0.5f), "werkstatt"));
                break;
            }
        }
    }
}
