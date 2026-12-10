using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Bauernhaus aus Blöcken (POI-Bauer 1, ls-gen-3.1, BuildingKind.Farmhouse) nach dem Musterhaus (Lord 10.12. „Musterhaus geht klar“,
/// POI-Designer: Musterhaus ist Maßstab, eigene Datei, Musterhaus bleibt bit-gleich). Der Hauskörper ist Musterhaus.Koerper:
/// zweigeschossiges Holzhaus 8 × 10 m, Geschoss 4 Blöcke (S13), U-Treppe 2 + 2, EG Küche/Flur/Wohnzimmer mit Herdkamin (freie
/// Brennzelle 1 × 1 × 1), OG Flur, Bad, Eltern- und Kinderzimmer (§ 8), Möbel im 7-Days-Raster (§ 9), Verkleidung je Raum, Veranda über
/// die ganze Front. Gebaut im örtlichen Rahmen (Haustür +z) und mit PlanDrehung an die Haustürseite gedreht; das Grundstück des Musterhauses
/// entfällt, Zaun und Tor kommen vom Hof (Hof.Fence). Varianten (Fassade): 0 gestrichene Stülpschalung, 1 unbehandelte verwitterte Bretter,
/// 2 Ziegel-Erdgeschoss mit gestrichenem Holz oben. S-Vielfalt: Deko-Teile tauschen je Haus gegen gleich große Varianten.
/// Zustände: gut erhalten fluchtartig verlassen, zerstört/völlig zerstört über ApplyState; Teile ohne Halt entfallen.
/// </summary>
internal static class Bauernhaus
{
    const int W = Musterhaus.W, D = Musterhaus.D;

    static (BMat eg, BMat og, BMat dach) Stoffe(int v) => v switch
    {
        1 => (BMat.Holz, BMat.Holz, BMat.Schindel),
        2 => (BMat.Ziegel, BMat.HolzGestrichen, BMat.Schindel),
        _ => (BMat.HolzGestrichen, BMat.HolzGestrichen, BMat.Schindel),
    };

    /// <summary>Bauplatz: Grundriss 8 × 10 (Tiefe zur Haustür), Veranda 2 m davor, Schornstein und Gartenstufen 2 m dahinter.</summary>
    internal static void Plan(WorldGen w, Settlement s, Building b, Rng r)
    {
        b.Style = LandBau.Variant(b, 3);
        bool doorZ = b.DoorSide is 0 or 2;
        b.Size = doorZ ? new Vector2(W, D) : new Vector2(D, W);
        b.Porch = 2; b.AnnexSide = -1; b.GarageSide = -1;
        b.Storeys = 2; b.Enterable = true;
        b.Height = Musterhaus.Geschoss + StoreyCells + W / 2 + 2;
    }

    /// <summary>Plan-Rahmen wie PoiBlocks.Design aus dem Bauplatz.</summary>
    static PoiBlocks.Plan Rahmen(Building b)
    {
        var fp = b.Footprint;
        var p = new PoiBlocks.Plan { State = b.State };
        p.X0 = (int)MathF.Round(fp.Position.X - 0.5f); p.Z0 = (int)MathF.Round(fp.Position.Y - 0.5f);
        p.X1 = p.X0 + (int)MathF.Round(b.Size.X); p.Z1 = p.Z0 + (int)MathF.Round(b.Size.Y);
        p.Yg = (int)MathF.Round(b.GroundY);
        return p;
    }

    /// <summary>Öffnungen des Musterhauses (Haustür vorn rechts, Gartentür hinten, 5 Fenster im EG), örtlich gesetzt und in die Welt gedreht.</summary>
    static List<Opening> Oeffnungen(PoiBlocks.Plan p, PlanDrehung.Rahmen f)
    {
        Vector2 C(int lx, int lz) => new(p.X0 + lx + 0.5f, p.Z0 + lz + 0.5f);
        var l = new List<Opening> { new(C(6, D), new Vector2(0, 1), true), new(C(7, 0), new Vector2(0, -1), true) };   // Gartentür x 7 wie Musterhaus (§12 Kamin)
        foreach (var (lx, lz, o) in Musterhaus.GroundWindows) l.Add(new Opening(C(lx, lz), o, false));
        return l.Select(o => new Opening(f.Welt(o.Pos), f.Richtung(o.Out), o.Door)).ToList();
    }

    internal static void Openings(Building b, Rng r)
    {
        b.Openings.Clear(); b.Cuts = Array.Empty<float>(); b.InnerDoor = Array.Empty<float>(); b.RoomKinds = Array.Empty<RoomKind>();
        if (!b.Enterable) return;
        var p = Rahmen(b);
        b.Openings.AddRange(Oeffnungen(p, PlanDrehung.Fuer(p, W, D, b.DoorSide)));
    }

    internal static void Design(WorldGen w, Building b, PoiBlocks.Plan p, Rng r)
    {
        int v = LandBau.Variant(b, 3);
        var f = PlanDrehung.Fuer(p, W, D, b.DoorSide);
        // Örtliches Gebäude: Haustür +z, Öffnungen örtlich (Musterhaus.Koerper liest Haustür, Veranda und Stufen daraus)
        var lb = new Building
        {
            Kind = b.Kind, Size = new Vector2(W, D), DoorSide = 2, Porch = 2, State = b.State, HouseId = b.HouseId, Enterable = true,
            Storeys = 2, BaseY = b.BaseY, Center = new Vector2(p.X0 + 0.5f + W / 2f, p.Z0 + 0.5f + D / 2f), Style = b.Style,
        };
        {
            Vector2 C(int lx, int lz) => new(p.X0 + lx + 0.5f, p.Z0 + lz + 0.5f);
            lb.Openings.Add(new Opening(C(6, D), new Vector2(0, 1), true));
            lb.Openings.Add(new Opening(C(7, 0), new Vector2(0, -1), true));
            foreach (var (lx, lz, o) in Musterhaus.GroundWindows) lb.Openings.Add(new Opening(C(lx, lz), o, false));
        }
        var lp = new PoiBlocks.Plan { State = p.State, X0 = p.X0, Z0 = p.Z0, X1 = p.X0 + W, Z1 = p.Z0 + D, Yg = p.Yg };
        if (p.HasShaft) { lp.HasShaft = true; lp.ShaftCells = f.Ort(p.ShaftCells); lp.HoleRect = f.Ort(p.HoleRect); lp.ShaftSlabBottom = p.ShaftSlabBottom; }
        var (eg, og, dach) = Stoffe(v);
        var alt = WorldGen.Ortsrahmen;
        WorldGen.Ortsrahmen = f.Q == 0 ? null : x => f.Welt(x);
        try { Musterhaus.Koerper(w, lb, lp, r, eg, og, dach); }
        finally { WorldGen.Ortsrahmen = alt; }
        // Statik-Probe: Innenwand-Zellen im OG, die auf der Holzdecke zu weit vom Auflager stehen (Tapete trägt nur 2), als Holzständerwand
        // (Spannweite 3) ausführen; die Verkleidung je Raum deckt beide Seiten, sichtbar bleibt nur die Laibung unter der Zarge
        {
            var q = new PoiBlocks.Plan { State = lp.State };
            foreach (var kv in lp.Cells) q.Cells[kv.Key] = kv.Value;
            foreach (var g in lp.Ground) q.Ground.Add(g);
            Settle(q);
            foreach (var (c, part) in q.DroppedCells)
                if (part == Part.Innenwand && lp.Cells.TryGetValue(c, out var cl)) { cl.Mat = BMat.Holz; lp.Cells[c] = cl; }
        }
        Vielfalt(lp, new Rng(Rng.Mix((ulong)b.HouseId + 61, 0xB1E1F)));
        PlanDrehung.Uebernehmen(lp, p, f);
        // Bewuchs (S8) wie am Musterhaus: Efeu an der linken Seitenwand und am hinteren Giebel neben der Gartentür, nicht unter dem Verandadach
        if (p.State != PoiState.Ruine)
            foreach (var (lx, lz, nx, nz) in new[] { (0.4f, 2.2f, -1f, 0f), (6.5f, 0.4f, 0f, -1f) })
            {
                var at = f.Welt(new Vector2(p.X0 + lx, p.Z0 + lz)); var n = f.Richtung(new Vector2(nx, nz));
                float gy = PreviewPlinth is float pp ? p.Yg - pp : w.Height(at.X + n.X * 0.7f, at.Y + n.Y * 0.7f);
                p.Deko.Add((new Vector3(at.X, gy, at.Y), n, "efeu_wand"));
            }
        // Haustür und Öffnungen der Welt (falls KindOpenings nicht lief, z. B. Vorschau)
        if (b.Openings.Count == 0) b.Openings.AddRange(Oeffnungen(p, f));

        if (p.State == PoiState.Intakt) Fluchtspuren(b, p, f, new Rng(Rng.Mix((ulong)b.HouseId + 7, 0xF1C7)));
        else
        {
            ApplyState(b, p, r);
            OhneHalt(p);
        }
        if (b.YardGate >= 0) Hof.Fence(w, b, p);
    }

    /// <summary>Fluchtartig verlassen (Grundregel Lord 6.12.): Koffer und Tasche im Flur an der Haustür, Kleidung und Papiere verstreut,
    /// Laufweg Haustür → Treppe bleibt frei (Flur x 4,6–5,6 und Antritt x 7/z 9 frei). Örtlich gesetzt, dann gedreht.</summary>
    static void Fluchtspuren(Building b, PoiBlocks.Plan p, PlanDrehung.Rahmen f, Rng r)
    {
        float fl = p.Yg;
        Vector3 L(float lx, float y, float lz) => f.Welt(new Vector3(p.X0 + lx, y, p.Z0 + lz));   // örtliche Koordinaten wie Musterhaus (X0/Z0 bleiben)
        // Koffer im Flur vor der Küchenwand (x 4,625), zwischen Küchentür (z 6) und Haustür
        foreach (var (c, sz, m) in LuggageParts(new Vector3(0, fl, 0), true, r.Chance(0.5)))
            p.Props.Add((L(4.95f + c.X, c.Y, 8.6f + c.Z), f.Groesse(sz), "Koffer", m));
        // Tasche offen am Boden neben der Gartentür (Wohnzimmer), Kleidung und Papiere
        foreach (var (c, sz, m) in LuggageParts(new Vector3(0, fl, 0), false, true))
            p.Props.Add((L(6.6f + c.X, c.Y, 1.4f + c.Z), f.Groesse(sz), "Tasche", m));
        for (int i = 0; i < 3; i++)
            p.Props.Add((L(r.Range(1.2f, 3.4f), fl + 0.01f, r.Range(6.2f, 9.4f)), f.Groesse(new Vector3(r.Range(0.3f, 0.5f), 0.02f, r.Range(0.25f, 0.4f))), "Kleidung", Mat.Carpet));
        for (int i = 0; i < 4; i++)
            p.Props.Add((L(r.Range(5.0f, 5.5f), fl + 0.005f, r.Range(6.0f, 9.6f)), f.Groesse(new Vector3(0.21f, 0.01f, 0.3f)), "Papier", Mat.Plaster));
    }

    /// <summary>Nach ApplyState: Statik-Probe (Settle auf einer Kopie); Requisiten, Deko, Türblätter, Kisten und Schläfer, deren Tragzelle
    /// entfällt, kommen weg (nichts schwebt). Tragzelle = Zelle unter dem Fußpunkt.</summary>
    static void OhneHalt(PoiBlocks.Plan p)
    {
        var q = new PoiBlocks.Plan { State = p.State };
        foreach (var kv in p.Cells) q.Cells[kv.Key] = kv.Value;
        foreach (var g in p.Ground) q.Ground.Add(g);
        Settle(q);
        bool Haelt(Vector3 foot)
        {
            int y = (int)MathF.Floor(foot.Y - 0.05f);
            if (y < p.Yg - 1) return true;
            return q.Cells.ContainsKey(((int)MathF.Floor(foot.X), y, (int)MathF.Floor(foot.Z)));
        }
        p.Props.RemoveAll(t => !Haelt(t.c - new Vector3(0, t.s.Y / 2, 0)));
        p.Litter.RemoveAll(t => !Haelt(t.c - new Vector3(0, t.s.Y / 2, 0)));
        p.Deko.RemoveAll(t => !Haelt(t.pos));
        p.Leaves.RemoveAll(t => !Haelt(new Vector3(t.pos.X, t.y, t.pos.Y)));
        p.ExtraCrates.RemoveAll(t => !Haelt(t.pos));
        p.Sleepers.RemoveAll(t => !Haelt(t.pos));
    }

    static readonly Regex VarEnde = new(@"_v\d+$");
    static readonly (string a, string b)[] Modelltausch = { ("stuhl_holz_alt", "stuhl_holz_weiss") };

    /// <summary>S-Vielfalt (Lord 9.12. 06:00): jedes Deko-Teil „dm:&lt;name&gt;_vNN“ wird je Haus gegen eine Variante gleichen Namens und
    /// gleicher Größe (±5 % je Achse) getauscht; Möbelmodelle gleicher Rasterzelle ebenso. Lage und Blickrichtung bleiben.</summary>
    static void Vielfalt(PoiBlocks.Plan p, Rng r)
    {
        var teile = DekoModelle.Teile().ToList();
        if (teile.Count == 0) return;
        var mass = teile.ToDictionary(t => t.id, t => t.size);
        bool Gleich(Vector3 a, Vector3 c) => MathF.Abs(a.X - c.X) <= 0.05f * MathF.Max(a.X, 0.05f) && MathF.Abs(a.Y - c.Y) <= 0.05f * MathF.Max(a.Y, 0.05f) && MathF.Abs(a.Z - c.Z) <= 0.05f * MathF.Max(a.Z, 0.05f);
        for (int i = 0; i < p.Deko.Count; i++)
        {
            var (pos, dir, set) = p.Deko[i];
            if (set.StartsWith("dm:"))
            {
                string id = set[3..];
                if (!VarEnde.IsMatch(id) || !mass.TryGetValue(id, out var sz)) continue;
                string stamm = VarEnde.Replace(id, "");
                var wahl = teile.Where(t => VarEnde.IsMatch(t.id) && VarEnde.Replace(t.id, "") == stamm && Gleich(t.size, sz)).Select(t => t.id).OrderBy(x => x).ToList();
                if (wahl.Count > 1) p.Deko[i] = (pos, dir, "dm:" + wahl[r.Int(0, wahl.Count)]);
            }
            else if (set.StartsWith("m:"))
                foreach (var (a, c) in Modelltausch)
                {
                    string file = set[2..].Split(':')[0];
                    if (file != a && file != c) continue;
                    string neu = r.Chance(0.5) ? a : c;
                    if (ResourceLoader.Exists($"res://assets/moebel_muster/{neu}.glb")) p.Deko[i] = (pos, dir, "m:" + neu + set[(2 + file.Length)..]);
                }
        }
    }
}
