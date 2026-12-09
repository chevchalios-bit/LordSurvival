using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Musterhaus R1f (Lord 9.12.): Nachtrag S-Anschluss (Zaun an allen Ecken geschlossen, keine offenen Enden, Fuß auf dem Gelände auch am Hang),
/// S-Feuerstelle (Brennzelle 1 × 1 × 1 m ohne Block und ohne Teil) und S-Straße (Haustür/Einfahrt zur nächsten Straße) über mehrere Seeds und Bauplätze
/// mit echtem Gelände.</summary>
public static class MusterhausTest
{
    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var dbg = new List<string>();
        int noRoad = 0; float maxZuf = 0, maxWeg = 0;
        int n = 0, bad = 0, fire = 0, felder = 0; float fuss = 0, eck = 0; int enden = 0; var fails = new List<string>();
        var keepPlinth = PoiBlocks.PreviewPlinth; PoiBlocks.PreviewPlinth = null;
        try
        {
            foreach (var seed in new[] { "LORD-16", "E5", "F6" })
            {
                var w = new WorldGen(new WorldConfig { Seed = seed, Generator = "ls-gen-3.1" });
                var picks = w.Settlements.SelectMany(s => s.Buildings.Select((b, i) => (s, b, i)))
                    .Where(x => x.b.Kind == BuildingKind.House && x.b.State == PoiState.Intakt && PoiVorschau.RoadSide(w, x.b).side == 2)
                    .Where(x => !w.Bunkers.Any(bk => bk.Settlement == w.Settlements.IndexOf(x.s) && bk.Building == x.i)).Take(3).ToList();
                dbg.Add($"{seed}: Straßen {w.Roads.Count}, Häuser {w.Settlements.Sum(s => s.Buildings.Count(b => b.Kind == BuildingKind.House))}, Seiten {string.Join(",", w.Settlements.SelectMany(s => s.Buildings).Where(b => b.Kind == BuildingKind.House).Take(8).Select(b => PoiVorschau.RoadSide(w, b)))}");
                foreach (var (s, b, i) in picks)
                {
                    n++;
                    Musterhaus.Prepare(b);
                    var p = PoiBlocks.Design(w, b, null, new Rng(Rng.Mix(w.SeedHash, (ulong)(s.Id * 1000 + i) + 0xB10C)));
                    var z = Musterhaus.ZaunCheck(p, (x, zz) => w.Height(x, zz));
                    felder += z.felder; fuss = MathF.Max(fuss, z.fuss); eck = MathF.Max(eck, z.eck); enden += z.enden;
                    // Brennzelle: Schornsteinzelle hinter der Giebelwand auf Fußbodenhöhe, Zelle und Öffnung frei, kein Teil darin
                    var fc = (p.X0 + 4, p.Yg, p.Z0 - 1); var oc = (p.X0 + 4, p.Yg, p.Z0);
                    var box = new Aabb(new Vector3(fc.Item1 + 0.01f, p.Yg + 0.01f, fc.Item3 + 0.01f), new Vector3(0.98f, 0.98f, 0.98f));
                    bool free = !p.Cells.ContainsKey(fc) && !p.Cells.ContainsKey(oc) && p.Cells.ContainsKey((fc.Item1, p.Yg - 1, fc.Item3))
                        && !p.Props.Any(pr => new Aabb(pr.c - pr.s / 2, pr.s).Intersects(box));
                    if (free) fire++;
                    if (Musterhaus.ZufahrtLaenge < 0 || Musterhaus.WegLaenge < 0) noRoad++; else { maxZuf = MathF.Max(maxZuf, Musterhaus.ZufahrtLaenge); maxWeg = MathF.Max(maxWeg, Musterhaus.WegLaenge); }
                    bool ok = z.enden == 0 && z.fuss <= 0.02f && z.eck <= 0.02f && z.ecken == 4 && free;
                    if (!ok) { bad++; fails.Add($"{seed}/{s.Name}#{i}: Ecken {z.ecken}, Enden {z.enden}, Fuß {z.fuss:0.00}, Eck {z.eck:0.00}, Brennzelle frei {free}"); }
                }
            }
        }
        finally { PoiBlocks.PreviewPlinth = keepPlinth; Musterhaus.Target = null; }
        res.Add(("Musterhaus Zaun: Ecken geschlossen, keine offenen Enden, Fuß ≤ 2 cm (echtes Gelände)", n >= 3 && bad == 0 && enden == 0 && fuss <= 0.02f && eck <= 0.02f,
            $"{n} Bauplätze in 3 Seeds, {felder} Felder, Fußspalt max {fuss * 100:0} cm, Eckspalt max {eck * 100:0} cm, offene Enden {enden}{(fails.Count > 0 ? "; " + string.Join("; ", fails.Take(3)) : "")}"));
        res.Add(("Musterhaus Brennzelle 1 × 1 × 1 m frei (S-Feuerstelle)", n >= 3 && fire == n, $"{fire} von {n} frei"));
        res.Add(("Musterhaus: Haustürseite zur Straße, Einfahrt (volle Breite) und Haustürweg bis auf die Straße (S-Straße)", n >= 3 && noRoad == 0, $"{n} Bauplätze mit nächster Straße an der Türseite, Einfahrt vor dem Zaun max {maxZuf:0.0} m, Haustürweg vor dem Tor max {maxWeg:0.0} m, ohne Anschluss {noRoad}; Einbau in die Welt erst mit LotAccess (Stadtplaner ae1fe3fd)"));
        return res;
    }
}
