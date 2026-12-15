using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Müll und Streugut in und um die ländlichen Gebäude (Lord 8.12. 14:38, welt/W3_ueberwuchert/VORGABE.md):
/// Fässer, Blechtafeln, Brettstapel, Eimer, Kanister, Säcke draußen an den Wänden, Papier, Stroh, Bretter, Dosen innen.
/// Nur flache oder kleine Props, nie vor Türen und Toren, nie auf Bauteilen des Plans oder Nachbargebäuden.
/// Dichte: bis WorldGen.DecayMap() (G = Litter) auf dem Branch ist, aus dem Zustand; danach Karte × Zustand.
/// </summary>
internal static class Streugut
{
    public static PoiBlocks.KindDesign With(PoiBlocks.KindDesign design) => (w, b, p, r) =>
    {
        design(w, b, p, r);
        // gemeinsame Bausteine gegen „steril“ (Poi/Umfeld.cs, POI-Designer): S6 vernagelte Fenster, S3 Weg (Bauernhaus außerhalb eines Hofs), S8 Bewuchs-Anker;
        // S1 Umfeldring liefert Add unten (ländliche Teile), S2 Zaun ist der Hofzaun (Hof.Fence)
        var u = new Umfeld.Ctx(w, b, p);
        Umfeld.Boarded(u);
        if (b.Kind == BuildingKind.Farmhouse && b.YardGate < 0 && b.Yard.Size == Vector2.Zero) Umfeld.Path(u);
        if (b.Kind != BuildingKind.Farmhouse) Umfeld.Anchors(u);   // Bauernhaus: Bewuchs wie Musterhaus (eigene Efeu-Stellen), kein Efeu unter dem Verandadach
        Add(w, b, p);
        Sleepers(b, p);
    };

    /// <summary>Schläfer (Roadmap R28): Zombie-Art „bauer“, 1–3 Plätze auf freiem Boden innen, nie vor Öffnungen. Spawn baut die Gegner-KI.</summary>
    public static void Sleepers(Building b, Plan p)
    {
        if (string.IsNullOrEmpty(b.ZombieArt)) b.ZombieArt = "bauer";
        var r = new Rng(Rng.Mix((ulong)(long)MathF.Round(b.Center.X * 4) * 0x9E37 + (ulong)(long)MathF.Round(b.Center.Y * 4), 0x51EE9));
        int n = p.State == PoiState.Ruine ? 1 : b.Size.X * b.Size.Y >= 80 ? 3 : 2;
        var free = new List<(int x, int z)>();
        foreach (float gap in new[] { 2f, 1.2f, 0f })   // kleine Häuser: notfalls näher an der Tür
        {
            for (int x = p.X0 + 1; x < p.X1; x++)
                for (int z = p.Z0 + 1; z < p.Z1; z++)
                    if (!p.Cells.ContainsKey((x, p.Yg, z)) && (p.Cells.ContainsKey((x, p.Yg - 1, z)) || (p.HasShaft && !p.HoleRect.Grow(0.5f).HasPoint(new Vector2(x + 0.5f, z + 0.5f))))
                        && !b.Openings.Any(o => o.Door && o.Pos.DistanceTo(new Vector2(x + 0.5f, z + 0.5f)) < gap)) free.Add((x, z));
            if (free.Count > 0) break;
        }
        for (int i = 0; i < n && free.Count > 0; i++)
        {
            int k = r.Int(0, free.Count);
            var (x, z) = free[k];
            free.RemoveAll(c => Math.Abs(c.x - x) + Math.Abs(c.z - z) < 3);
            p.Sleepers.Add((new Vector3(x + 0.5f, p.Yg, z + 0.5f), ""));
        }
    }

    /// <summary>Dichte 0..1 (Anteil belegter Kandidatenplätze × 4).</summary>
    public static float Density(WorldGen w, Building b, Plan p)
    {
        float baseD = p.State switch { PoiState.Intakt => 0.35f, PoiState.Zerstoert => 0.6f, _ => 0.85f };
        // TODO DecayMap: baseD *= 0.5f + G(b.Center) sobald WorldGen.DecayMap() vorhanden ist (Welt-Designer)
        return baseD;
    }

    public static void Add(WorldGen w, Building b, Plan p)
    {
        var r = new Rng(Rng.Mix((ulong)(long)MathF.Round(b.Center.X * 4) * 0x2545F + (ulong)(long)MathF.Round(b.Center.Y * 4), 0x5A3C7 + (ulong)p.State));
        float d = Density(w, b, p);
        // Öffnungen: aus der Planung und leere Randzellen auf Bodenhöhe (Tore)
        var open = new List<Vector2>();
        foreach (var o in b.Openings) open.Add(o.Pos);
        for (int x = p.X0; x <= p.X1; x++) foreach (int z in new[] { p.Z0, p.Z1 }) if (!p.Cells.ContainsKey((x, p.Yg, z))) open.Add(new Vector2(x + 0.5f, z + 0.5f));
        for (int z = p.Z0; z <= p.Z1; z++) foreach (int x in new[] { p.X0, p.X1 }) if (!p.Cells.ContainsKey((x, p.Yg, z))) open.Add(new Vector2(x + 0.5f, z + 0.5f));
        bool NearOpening(Vector2 c, float rad) => open.Any(o => o.DistanceTo(c) < rad);
        var others = w.Settlements.Where(s => s.Pos.DistanceTo(b.Center) < 400f).SelectMany(s => s.Buildings).Where(o => o != b && o.Footprint.Grow(3f).Intersects(b.Footprint.Grow(3f))).Select(o => o.Footprint.Grow(0.6f)).ToList();
        var yard = b.YardGate >= 0 ? b.Yard.Grow(-1.2f) : new Rect2();

        bool Free(Vector2 c, Vector2 half)
        {
            for (int x = (int)MathF.Floor(c.X - half.X); x <= (int)MathF.Floor(c.X + half.X); x++)
                for (int z = (int)MathF.Floor(c.Y - half.Y); z <= (int)MathF.Floor(c.Y + half.Y); z++)
                    for (int y = p.Yg - 1; y <= p.Yg + 1; y++)
                        if (p.Cells.ContainsKey((x, y, z))) return false;
            var q = new Rect2(c - half, half * 2);
            foreach (var o in others) if (o.Size.X > 0 && o.Intersects(q)) return false;
            if (yard.Size.X > 0 && !yard.Encloses(q)) return false;
            foreach (var (pc, sz, _, _) in p.Props.Concat(p.Litter)) if (new Rect2(new Vector2(pc.X - sz.X / 2, pc.Z - sz.Z / 2), new Vector2(sz.X, sz.Z)).Grow(0.1f).Intersects(q)) return false;
            return true;
        }
        float Ground(Vector2 c, Vector2 half)
        {
            if (PreviewPlinth is float pp) return p.Yg - pp;
            float s = 0; int n = 0;
            foreach (var (dx, dz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) { s += w.Height(c.X + dx * half.X, c.Y + dz * half.Y); n++; }
            return s / n - 0.02f;   // leicht eingesunken
        }
        // Fässer und Säcke mit Kollision (Props), Kleinkram ohne (Plan.Litter)
        void Put(Vector2 c, float y, Vector3 sz, string name, Mat m) => (name is "Fass" or "Sack" ? p.Props : p.Litter).Add((new Vector3(c.X, y + sz.Y / 2, c.Y), sz, name, m));

        // draußen: Plätze an den Wänden, 0,6–2,2 m vor der Wand
        var outside = new List<(Vector2 c, (int x, int z) n)>();
        for (int x = p.X0; x <= p.X1; x++) { outside.Add((new Vector2(x + 0.5f, p.Z0 - 0.9f), (0, -1))); outside.Add((new Vector2(x + 0.5f, p.Z1 + 1.9f), (0, 1))); }
        for (int z = p.Z0; z <= p.Z1; z++) { outside.Add((new Vector2(p.X0 - 0.9f, z + 0.5f), (-1, 0))); outside.Add((new Vector2(p.X1 + 1.9f, z + 0.5f), (1, 0))); }
        // Liste S1 (GEGEN_STERIL.md): Umfeldring belegt, Intakt ≥ 8, Zerstört ≥ 12, Ruine ≥ 15 Teile
        int minOut = p.State switch { PoiState.Intakt => 8, PoiState.Zerstoert => 12, _ => 15 };
        int nOut = Math.Max(minOut, (int)MathF.Round(outside.Count * d * 0.22f));
        for (int i = 0, tries = 0; i < nOut && tries < nOut * 12; tries++)
        {
            var (c0, nrm) = outside[r.Int(0, outside.Count)];
            var c = c0 + new Vector2(nrm.x, nrm.z) * r.Range(-0.3f, tries > nOut * 4 ? 3.2f : 1.4f) + new Vector2(nrm.z, nrm.x) * r.Range(-0.4f, 0.4f);
            if (NearOpening(c, 2.6f)) continue;
            bool alongX = nrm.z != 0;
            int kind = r.Int(0, 11);
            Vector2 half = kind switch
            {
                0 => new Vector2(0.3f, 0.3f),                                           // Fass stehend
                1 => alongX ? new Vector2(0.45f, 0.3f) : new Vector2(0.3f, 0.45f),      // Fass liegend
                2 => alongX ? new Vector2(1.0f, 0.45f) : new Vector2(0.45f, 1.0f),      // Blechtafel
                3 => alongX ? new Vector2(1.0f, 0.3f) : new Vector2(0.3f, 1.0f),        // Brettstapel
                4 => new Vector2(0.2f, 0.2f),                                           // Eimer
                5 => new Vector2(0.2f, 0.12f),                                          // Kanister
                7 => new Vector2(0.35f, 0.35f),                                         // Reifen
                8 => alongX ? new Vector2(0.62f, 0.42f) : new Vector2(0.42f, 0.62f),    // Palette
                9 => alongX ? new Vector2(1.1f, 0.25f) : new Vector2(0.25f, 1.1f),      // Holzstapel
                10 => new Vector2(0.6f, 0.6f),                                          // Schuttkegel
                _ => new Vector2(0.4f, 0.3f),                                           // Säcke
            };
            if (!Free(c, half)) continue;
            float y = Ground(c, half);
            Vector3 S(float a, float h, float b2) => alongX ? new Vector3(a, h, b2) : new Vector3(b2, h, a);
            switch (kind)
            {
                case 0: Put(c, y, new Vector3(0.58f, 0.88f, 0.58f), "Fass", Mat.Steel); break;
                case 1: Put(c, y, S(0.88f, 0.58f, 0.58f), "Fass", Mat.Steel); break;
                case 2: Put(c, y, S(2.0f, 0.03f, 0.9f), "Blech", Mat.Steel); break;
                case 3:
                    int nb = r.Int(3, 7);
                    for (int k = 0; k < nb; k++) Put(c + (alongX ? new Vector2(r.Range(-0.1f, 0.1f), (k % 3 - 1) * 0.2f) : new Vector2((k % 3 - 1) * 0.2f, r.Range(-0.1f, 0.1f))), y + k / 3 * 0.03f, S(r.Range(1.6f, 2.0f), 0.03f, 0.18f), "Brett", Mat.Wood);
                    break;
                case 4: Put(c, y, new Vector3(0.3f, 0.3f, 0.3f), "Eimer", Mat.Steel); break;
                case 5: Put(c, y, S(0.35f, 0.45f, 0.17f), "Kanister", Mat.Steel); break;
                case 7:
                    int nr = r.Int(1, 4);
                    for (int k = 0; k < nr; k++) Put(c + new Vector2(r.Range(-0.04f, 0.04f), r.Range(-0.04f, 0.04f)), y + k * 0.2f, new Vector3(0.66f, 0.2f, 0.66f), "Reifen", Mat.Roof);
                    break;
                case 8: Put(c, y, S(1.2f, 0.14f, 0.8f), "Palette", Mat.Wood); break;
                case 9: LandBau.Firewood(p, new Vector3(c.X, y, c.Y), alongX, 2.0f, r.Range(0.6f, 1.1f)); break;
                case 10:
                    // Schuttkegel aus Ziegelbrocken
                    for (int k = 0; k < 7; k++)
                    {
                        float a = k * 0.9f, rr = k == 0 ? 0 : 0.35f;
                        Put(c + new Vector2(MathF.Cos(a), MathF.Sin(a)) * rr, y + (k == 0 ? 0.12f : 0), new Vector3(r.Range(0.2f, 0.35f), r.Range(0.1f, 0.2f), r.Range(0.15f, 0.3f)), "Schutt", Mat.Brick);
                    }
                    break;
                default:
                    Put(c, y, S(0.8f, 0.22f, 0.5f), "Sack", Mat.Carpet);
                    if (r.Chance(0.5)) Put(c + new Vector2(0.05f, 0.05f), y + 0.22f, S(0.75f, 0.2f, 0.45f), "Sack", Mat.Carpet);
                    break;
            }
            i++;
        }

        // innen: flaches Streugut auf freien Bodenzellen (Papier, Stroh, Bretter, Dosen), nie vor Öffnungen
        var floor = new List<(int x, int z)>();
        for (int x = p.X0 + 1; x < p.X1; x++)
            for (int z = p.Z0 + 1; z < p.Z1; z++)
                if (!p.Cells.ContainsKey((x, p.Yg, z)) && p.Cells.ContainsKey((x, p.Yg - 1, z)) && !p.Cells.ContainsKey((x, p.Yg + 1, z))) floor.Add((x, z));   // nie in die Brennzelle (Zelle mit Sturz darüber, Feuerstelle innen)
        int nIn = (int)MathF.Round(floor.Count * d * 0.12f);
        bool farm = b.Kind is BuildingKind.Barn or BuildingKind.Stable or BuildingKind.Shelter;
        for (int i = 0, tries = 0; i < nIn && tries < nIn * 6 && floor.Count > 0; tries++)
        {
            var (fx, fz) = floor[r.Int(0, floor.Count)];
            var c = new Vector2(fx + r.Range(0.25f, 0.75f), fz + r.Range(0.25f, 0.75f));
            if (NearOpening(c, 1.6f)) continue;
            var half = new Vector2(0.3f, 0.3f);
            bool along = r.Chance(0.5);
            if (p.Props.Concat(p.Litter).Any(pr => MathF.Abs(pr.c.X - c.X) < pr.s.X / 2 + 0.3f && MathF.Abs(pr.c.Z - c.Y) < pr.s.Z / 2 + 0.3f)) continue;
            switch (r.Int(0, farm ? 5 : 4))
            {
                case 0: Put(c, p.Yg, new Vector3(r.Range(0.2f, 0.32f), 0.004f, r.Range(0.25f, 0.4f)), "Papier", Mat.Plaster); break;
                case 1: Put(c, p.Yg, along ? new Vector3(1.4f, 0.03f, 0.18f) : new Vector3(0.18f, 0.03f, 1.4f), "Brett", Mat.Wood); break;
                case 2: Put(c, p.Yg, new Vector3(0.08f, 0.12f, 0.08f), "Dose", Mat.Steel); break;
                case 3: Put(c, p.Yg, along ? new Vector3(0.75f, 0.2f, 0.45f) : new Vector3(0.45f, 0.2f, 0.75f), "Sack", Mat.Carpet); break;
                default: Put(c, p.Yg, new Vector3(r.Range(0.6f, 1.2f), 0.04f, r.Range(0.6f, 1.2f)), "Stroh", Mat.Wood); break;
            }
            i++;
        }
    }
}
