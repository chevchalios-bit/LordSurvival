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
        int noRoad = 0; float maxZuf = 0, maxWeg = 0; (string ort, float zuf, float weg)? vorschau = null;
        int n = 0, bad = 0, fire = 0, felder = 0, rinneOk = 0; float auslaufMax = 0, zkMin = 99, wandSpalt = 0; int geraete = 0; var rinneFehler = new List<string>();
        int wandGeplant = 0, wandWeg = 0; var wandFehler = new List<string>();
        var oeffnung = new List<string>(); float ebenMax = 0;
        BShape S(string k) => (BShape)Blocks.Find(k); float fuss = 0, eck = 0; int enden = 0; var fails = new List<string>();
        var keepPlinth = PoiBlocks.PreviewPlinth; PoiBlocks.PreviewPlinth = null;
        try
        {
            foreach (var seed in new[] { "LORD-16", "E5", "F6" })
            {
                var w = new WorldGen(new WorldConfig { Seed = seed, Generator = "ls-gen-3.1" });
                var picks = w.Settlements.SelectMany(s => s.Buildings.Select((b, i) => (s, b, i)))
                    .Where(x => x.b.Kind == BuildingKind.House && x.b.State == PoiState.Intakt && PoiVorschau.RoadSide(w, x.b).side == 2)
                    .Where(x => !w.Bunkers.Any(bk => bk.Settlement == w.Settlements.IndexOf(x.s) && bk.Building == x.i)).Take(3).ToList();
                foreach (var (s, b, i) in picks)
                {
                    n++;
                    Musterhaus.Prepare(b);
                    var p = PoiBlocks.Design(w, b, null, new Rng(Rng.Mix(w.SeedHash, (ulong)(s.Id * 1000 + i) + 0xB10C)));
                    var z = MusterhausAussen.ZaunCheck(p, (x, zz) => w.Height(x, zz));
                    // Statik (Bauer 1/Ober-QS 10.12. P1): jede geplante Innenwand steht nach Settle noch (Spannweite des Baustoffs reicht)
                    foreach (var c in Musterhaus.GeplanteInnenwand) { wandGeplant++; if (!p.Cells.ContainsKey(c)) { wandWeg++; if (wandFehler.Count < 4) wandFehler.Add($"{seed}#{i} x{c.x - p.X0}/y{c.y - p.Yg}/z{c.z - p.Z0}"); } }
                    // §12 (Lord 10.12.): Kamin/Anbauten verdecken keine Fenster/Türen
                    foreach (var f in Musterhaus.OeffnungenFrei(p)) if (oeffnung.Count < 6) oeffnung.Add($"{seed}#{i} {f}");
                    // Ebenes Grundstück (Lord 10.12.): Zaunfläche örtlich x −4…12, z −9…19 auf einer Höhe
                    { float lo = 1e9f, hi = -1e9f; for (float gx = -4; gx <= Musterhaus.W + 4; gx += 0.5f) for (float gz = -9; gz <= Musterhaus.D + 9; gz += 0.5f) { float h = w.Height(p.X0 + gx, p.Z0 + gz); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); } ebenMax = MathF.Max(ebenMax, hi - lo); }
                    felder += z.felder; fuss = MathF.Max(fuss, z.fuss); eck = MathF.Max(eck, z.eck); enden += z.enden;
                    // Brennzelle: Schornsteinzelle hinter der Giebelwand auf Fußbodenhöhe, Zelle und Öffnung frei, kein Teil darin
                    var fc = (p.X0 + 4, p.Yg, p.Z0 + 1); var oc = (p.X0 + 4, p.Yg, p.Z0 + 2);   // Feuerstelle innen (10.12.)
                    var box = new Aabb(new Vector3(fc.Item1 + 0.01f, p.Yg + 0.01f, fc.Item3 + 0.01f), new Vector3(0.98f, 0.98f, 0.98f));
                    bool free = !p.Cells.ContainsKey(fc) && !p.Cells.ContainsKey(oc) && p.Cells.ContainsKey((fc.Item1, p.Yg - 1, fc.Item3))
                        && !p.Props.Any(pr => new Aabb(pr.c - pr.s / 2, pr.s).Intersects(box));
                    if (free) fire++;
                    // Haustechnik an der Wand (Ober-QS 9.12.): Rückseite ohne Spalt an der Außenwand, Zählerkasten Unterkante ≥ 1,5 m über Gelände (M-44)
                    foreach (var (pos, dir, set) in p.Deko.Where(d => d.Item3 is "m:klima_wand" or "m:klima_wand_rost" or "m:sat_schuessel" or "m:zaehlerkasten"))
                    {
                        geraete++;
                        float half = set switch { "m:sat_schuessel" => 0.413f, "m:zaehlerkasten" => 0.115f, _ => 0.187f };
                        float face = dir.X < 0 ? p.X0 + 0.375f : dir.X > 0 ? p.X1 + 0.625f : p.Z0 + 0.375f;
                        float back = (dir.X != 0 ? pos.X : pos.Z) - (dir.X != 0 ? dir.X : dir.Y) * half;
                        wandSpalt = MathF.Max(wandSpalt, MathF.Abs(back - face));
                        if (set == "m:zaehlerkasten") zkMin = MathF.Min(zkMin, pos.Y - w.Height(pos.X + dir.X * 0.3f, pos.Z + dir.Y * 0.3f));
                    }
                    // Dachrinnen (§7, PR #76): an jeder Traufe Rinnenende an beiden Enden, je Ende Ablauf + Fallrohr bis unten, kein dpu_2 ohne Rinne
                    {
                        int ye = p.Yg + Musterhaus.Geschoss + PoiBlocks.StoreyCells - 1;
                        int C(string k, int y) => p.Cells.Count(kv => kv.Key.y == y && kv.Value.Shape == S(k));
                        int ende = C("dpure_2", ye), ablauf = C("dpura_2", ye), alt = C("dpu_2", ye), knie = C("fr_s2", ye - 1), unten = C("wfr_a", p.Yg);
                        int rohr = p.Cells.Count(kv => kv.Value.Shape == S("wfr_g"));
                        if (ende == 4 && ablauf == 4 && alt == 0 && knie == 4 && unten == 4 && rohr == 4 * (ye - 2 - p.Yg)) rinneOk++;
                        else rinneFehler.Add($"{seed}#{i}: Ende {ende}, Ablauf {ablauf}, ohne Rinne {alt}, Knie {knie}, Rohr {rohr}, Auslauf {unten}");
                        foreach (var kv in p.Cells.Where(kv => kv.Value.Shape == S("wfr_a")))
                        {
                            var o = Blocks.Rotate(new Vector3(0.15f, 0.05f, 0.15f), kv.Value.Rot) + new Vector3(kv.Key.x, kv.Key.y, kv.Key.z);
                            auslaufMax = MathF.Max(auslaufMax, o.Y - w.Height(o.X, o.Z));
                        }
                    }
                    if (Musterhaus.ZufahrtLaenge < 0 || Musterhaus.WegLaenge < 0) noRoad++; else { maxZuf = MathF.Max(maxZuf, Musterhaus.ZufahrtLaenge); maxWeg = MathF.Max(maxWeg, Musterhaus.WegLaenge); }
                    bool ok = z.enden == 0 && z.fuss <= 0.02f && z.eck <= 0.02f && z.ecken == 4 && free;
                    if (!ok) { bad++; fails.Add($"{seed}/{s.Name}#{i}: Ecken {z.ecken}, Enden {z.enden}, Fuß {z.fuss:0.00}, Eck {z.eck:0.00}, Brennzelle frei {free}"); }
                }
            }
            // S-Straße vorerst nur am Vorschau-Bauplatz (Lord 9.12. 09:01 Karte „Ja, nur Vorschau-Bauplatz“, 09:17 „Ja pass den Test an“):
            // derselbe Bauplatz wie PoiVorschau. Seit der Welt ls-gen-2.6 (main 9.12.) hat LORD-16 keinen passenden Platz mehr, die Vorschau nimmt
            // H8 Weiler Birkenhausen (erstes intaktes Haus mit Straße an der Türseite, Rand 1–12 m vor dem Zaun).
            // Alle Bauplätze sind Auflage vor dem Welteinbau (Drehung nach LotAccess) und stehen als Hinweis im Bericht.
            {
                var w = new WorldGen(new WorldConfig { Seed = "H8", Generator = "ls-gen-3.1" });
                var pv = w.Settlements.SelectMany(s => s.Buildings.Select((b, i) => (s, b, i)))
                    .Where(x => x.s.Name.Contains("Birkenhausen") && x.b.Kind == BuildingKind.House && x.b.State == PoiState.Intakt && PoiVorschau.RoadSide(w, x.b) is (2, >= 1f and < 12f))
                    .Where(x => !w.Bunkers.Any(bk => bk.Settlement == w.Settlements.IndexOf(x.s) && bk.Building == x.i)).FirstOrDefault();
                if (pv.b != null)
                {
                    Musterhaus.Prepare(pv.b);
                    PoiBlocks.Design(w, pv.b, null, new Rng(Rng.Mix(w.SeedHash, (ulong)(pv.s.Id * 1000 + pv.i) + 0xB10C)));
                    vorschau = (pv.s.Name, Musterhaus.ZufahrtLaenge, Musterhaus.WegLaenge);
                }
            }
        }
        finally { PoiBlocks.PreviewPlinth = keepPlinth; Musterhaus.Target = null; }
        res.Add(("Musterhaus Zaun: Ecken geschlossen, keine offenen Enden, Fuß ≤ 2 cm (echtes Gelände)", n >= 3 && bad == 0 && enden == 0 && fuss <= 0.02f && eck <= 0.02f,
            $"{n} Bauplätze in 3 Seeds, {felder} Felder, Fußspalt max {fuss * 100:0} cm, Eckspalt max {eck * 100:0} cm, offene Enden {enden}{(fails.Count > 0 ? "; " + string.Join("; ", fails.Take(3)) : "")}"));
        res.Add(("Musterhaus §12: Kamin/Anbauten verdecken keine Fenster/Türen (Zelle davor + Ladenzone frei)", n >= 3 && oeffnung.Count == 0,
            oeffnung.Count == 0 ? $"{n} Häuser frei" : string.Join("; ", oeffnung)));
        res.Add(("Musterhaus: Grundstück eben (Lord 10.12., Höhenunterschied ≤ 2 cm)", n >= 3 && ebenMax <= 0.02f, $"max {ebenMax * 100:0.0} cm"));
        res.Add(("Musterhaus Statik: alle Innenwände überstehen Settle (keine Lücke durch Spannweite)", n >= 3 && wandGeplant > 0 && wandWeg == 0,
            $"{wandGeplant} Innenwandzellen in {n} Häusern, weggefallen {wandWeg}{(wandFehler.Count > 0 ? ": " + string.Join(", ", wandFehler) : "")}"));
        res.Add(("Musterhaus Dachrinnen geschlossen (Rinnenenden, 4 Fallrohre bis unten, S-Anschluss)", n >= 3 && rinneOk == n,
            $"{rinneOk} von {n} Häusern vollständig, Auslauf max {auslaufMax * 100:0} cm über Gelände{(rinneFehler.Count > 0 ? "; " + string.Join("; ", rinneFehler.Take(3)) : "")}"));
        res.Add(("Musterhaus Haustechnik an der Wand (Spalt ≤ 1 cm, Zählerkasten Unterkante ≥ 1,5 m)", n >= 3 && geraete >= n && wandSpalt <= 0.01f && zkMin >= 1.5f,
            $"{geraete} Geräte in {n} Häusern, Wandspalt max {wandSpalt * 100:0.0} cm, Zählerkasten Unterkante min {zkMin:0.00} m über Gelände"));
        res.Add(("Musterhaus Brennzelle 1 × 1 × 1 m frei (S-Feuerstelle)", n >= 3 && fire == n, $"{fire} von {n} frei"));
        res.Add(("Musterhaus: Haustürseite zur Straße, Einfahrt (volle Breite) und Haustürweg bis auf die Straße (S-Straße, Vorschau-Bauplatz)",
            vorschau is { zuf: >= 0, weg: >= 0 },
            vorschau is { } v ? $"Vorschau-Bauplatz H8/{v.ort}: Einfahrt vor dem Zaun {v.zuf:0.0} m, Haustürweg vor dem Tor {v.weg:0.0} m. Hinweis (Auflage Welteinbau mit LotAccess, Stadtplaner ae1fe3fd): {n - noRoad} von {n} Bauplätzen mit Anschluss" : "Vorschau-Bauplatz H8 Birkenhausen nicht gefunden"));
        // Ober-QS A1 P1: Deko-Kollision nach Form. Fass = Achteck aus zwei Kreuzquadern (Ecke des Hüllquadrats frei, Mitte und Seitenmitten belegt),
        // Kleinkram < 30 cm ohne Kollision, sonst Modellmaß gedreht
        {
            var fass = DekoKollision.Boxen("Fass", new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.9f, 0.6f), 0, 1).ToList();
            bool In(Vector2 v) => fass.Any(b => b.r.HasPoint(v));
            bool rund = fass.Count == 2 && In(Vector2.Zero) && In(new Vector2(0.29f, 0)) && In(new Vector2(0, -0.29f)) && !In(new Vector2(0.28f, 0.28f))
                && fass.All(b => MathF.Abs(b.y0) < 0.01f);
            bool klein = !DekoKollision.Boxen("Dose", new Vector3(0, 0.06f, 0), new Vector3(0.07f, 0.12f, 0.07f), 0, 1).Any();
            var brett = DekoKollision.Boxen("Bank", new Vector3(0, 0.25f, 0), new Vector3(1.6f, 0.5f, 0.45f), MathF.PI / 2, 1).ToList();
            bool dreh = brett.Count == 1 && MathF.Abs(brett[0].r.Size.X - 0.45f) < 0.02f && MathF.Abs(brett[0].r.Size.Y - 1.6f) < 0.02f;
            res.Add(("Deko-Kollision nach Form (Lord 6.12., Ober-QS Musterhaus außen A1)", rund && klein && dreh, $"Fass Achteck {rund}, Kleinkram ohne Kollision {klein}, gedrehtes Teil {dreh}"));
        }
        // Messschalter LS_POI_OHNE_MOEBEL (Leistungsprüfer): 0 = unverändert, 1 ohne Deko-Möbel, 2 zusätzlich ohne Requisiten-Modelle
        {
            var errs = new List<string>();
            var w = new WorldGen(new WorldConfig { Seed = "H8", Generator = "ls-gen-3.1" });
            var pv = w.Settlements.SelectMany(s => s.Buildings.Select((b, i) => (s, b, i))).Where(x => x.s.Name.Contains("Birkenhausen") && x.b.Kind == BuildingKind.House && x.b.State == PoiState.Intakt && PoiVorschau.RoadSide(w, x.b) is (2, >= 1f and < 12f)
                && !w.Bunkers.Any(bk => bk.Settlement == w.Settlements.IndexOf(x.s) && bk.Building == x.i)).FirstOrDefault();   // Musterhaus-Bauplatz (hat die Möbel)
            if (pv.b == null) errs.Add("kein Haus");
            else
            {
                Musterhaus.Prepare(pv.b);
                int Meshes(int stufe)
                {
                    int vorher = PoiBlocks.OhneMoebel; PoiBlocks.OhneMoebel = stufe;
                    try
                    {
                        var st = new Structure(0, "messprobe", 1);
                        PoiBlocks.Build(st, pv.b, pv.s, new List<BuildingFactory.ContainerInfo>(), w, new InteractWorld(), null, new Rng(Rng.Mix(w.SeedHash, (ulong)(pv.s.Id * 1000 + pv.i) + 0xB10C)));
                        int n = 0; void Z(Node k) { if (k is MeshInstance3D) n++; foreach (var c in k.GetChildren()) Z(c); } Z(st.Root); return n;
                    }
                    finally { PoiBlocks.OhneMoebel = vorher; }
                }
                int m0 = Meshes(0), m1 = Meshes(1), m2 = Meshes(2), m0b = Meshes(0);
                if (m0 != m0b) errs.Add($"Stufe 0 nicht stabil {m0}/{m0b}");
                if (!(m1 < m0)) errs.Add($"Stufe 1 entfernt nichts ({m0} → {m1})");
                if (!(m2 <= m1)) errs.Add($"Stufe 2 nicht ≤ Stufe 1 ({m1} → {m2})");
                res.Add(("Messschalter LS_POI_OHNE_MOEBEL: Stufen 0/1/2 entfernen Modelle, 0 stabil", errs.Count == 0, errs.Count == 0 ? $"Meshes {m0} → {m1} → {m2}" : string.Join("; ", errs)));
            }
            if (pv.b == null) res.Add(("Messschalter LS_POI_OHNE_MOEBEL", false, "kein Haus"));
        }
        // glb:<name>[:grad[:zustand]] (ls-poi-Format, Lord 15.12.): Lesen, Zustand, Kippung
        {
            var errs = new List<string>();
            foreach (var (s, ok) in new[] { ("glb:kommode_1", true), ("glb:kommode_1:90", true), ("glb:kommode_1:-45.5:zerstoert", true), ("glb:kommode_1::fehlt", true), ("glb:", false), ("glb:a b", false),
                ("glb:x:abc", false), ("glb:x:400", false), ("glb:x:0:kaputt", false), ("glb:x:0:intakt:zuviel", false) })
                if (PoiGlb.TryParse(s, out _, out _) != ok) errs.Add($"{s}: Lesen {(ok ? "abgelehnt" : "angenommen")}");
            if (PoiGlb.TryParse("glb:kommode_1:90:zerstoert", out var e1, out _) && (e1.Name != "kommode_1" || e1.Grad != 90 || e1.Zustand != "zerstoert")) errs.Add("Felder falsch gelesen");
            if (PoiGlb.Wirksam("auto", PoiState.Intakt) != "intakt" || PoiGlb.Wirksam("auto", PoiState.Zerstoert) != "beschaedigt" || PoiGlb.Wirksam("auto", PoiState.Ruine) != "zerstoert") errs.Add("Zustand auto falsch");
            var k0 = PoiGlb.Kippung("intakt", Vector3.Zero); var k1 = PoiGlb.Kippung("beschaedigt", new Vector3(1, 0, 1)); var k2 = PoiGlb.Kippung("zerstoert", new Vector3(1, 0, 1));
            if (k0 != (0, 0, 0) || MathF.Abs(k2.kippX) <= MathF.Abs(k1.kippX) || k2.runter <= k1.runter || k1.runter <= 0) errs.Add($"Kippung: {k0} {k1} {k2}");
            {   // Build-Zweig: Modell wirklich unter st.Root (Name, Lage, Kippung), "fehlt" = nichts
                var w = new WorldGen(new WorldConfig { Seed = "H8", Generator = "ls-gen-3.1" });
                var pv = w.Settlements.SelectMany(s => s.Buildings.Select((b, i) => (s, b, i))).Where(x => x.b.Kind == BuildingKind.House && x.b.State == PoiState.Intakt
                    && !w.Bunkers.Any(bk => bk.Settlement == w.Settlements.IndexOf(x.s) && bk.Building == x.i)).FirstOrDefault();
                if (pv.b == null) errs.Add("kein Haus für Build-Probe");
                else
                {
                    var pos = new Vector3(1.25f, 0.5f, 2.5f);
                    int Zaehle(string set, out Node3D k)
                    {
                        var st = new Structure(0, "glbprobe", 1);
                        PoiBlocks.TestDeko = new() { (pos, new Vector2(0, 1), set) };
                        try { PoiBlocks.Build(st, pv.b, pv.s, new List<BuildingFactory.ContainerInfo>(), w, new InteractWorld(), null, new Rng(Rng.Mix(w.SeedHash, (ulong)(pv.s.Id * 1000 + pv.i) + 0xB10C))); }
                        finally { PoiBlocks.TestDeko = null; }
                        var f = st.Root.GetChildren().OfType<Node3D>().Where(c => c.Name.ToString().StartsWith("kommode_1")).ToList();
                        k = f.FirstOrDefault(); return f.Count;
                    }
                    int n1 = Zaehle("glb:kommode_1:90", out var m1);
                    if (n1 != 1) errs.Add($"Build setzt {n1}× kommode_1 statt 1");
                    else if (m1.Position.DistanceTo(pos) > 0.001f || MathF.Abs(m1.Rotation.X) > 0.001f || MathF.Abs(Mathf.RadToDeg(m1.Rotation.Y) - 90f) > 0.1f) errs.Add($"Lage/Drehung falsch {m1.Position} {m1.RotationDegrees}");
                    int n2 = Zaehle("glb:kommode_1:0:zerstoert", out var m2);
                    if (n2 != 1 || MathF.Abs(m2.Rotation.X) < 0.05f || m2.Position.Y >= pos.Y) errs.Add("zerstoert: Kippung/Absenkung fehlt");
                    { bool vis = false; void Suche(Node n) { if (n is GeometryInstance3D g && g.VisibilityRangeEnd > 0) vis = true; foreach (var c in n.GetChildren()) Suche(c); } Suche(m1); if (!vis) errs.Add("keine Sichtweite (VisibilityRange) am Modell"); }
                    if (Zaehle("glb:kommode_1:0:fehlt", out _) != 0) errs.Add("fehlt setzt trotzdem");
                }
            }
            res.Add(("glb:<name>[:grad[:zustand]] – Lesen, Zustand, Kippung", errs.Count == 0, errs.Count == 0 ? "10 Schreibweisen, auto/intakt/beschaedigt/zerstoert, Kippung wächst" : string.Join("; ", errs)));
        }
        // Enum-Werte festgeschrieben (Spielstände speichern Zahlen; Code-QS P2 15.12.): neue Arten nur hinten anhängen
        {
            var soll = new (BuildingKind k, int v)[] { (BuildingKind.House, 0), (BuildingKind.Farmhouse, 1), (BuildingKind.Church, 4), (BuildingKind.Hospital, 16), (BuildingKind.Stable, 20), (BuildingKind.Shelter, 21), (BuildingKind.Inn, 22), (BuildingKind.BankBranch, 23), (BuildingKind.ChurchYard, 24), (BuildingKind.Clinic, 25), (BuildingKind.Factory, 26), (BuildingKind.LogisticsHub, 27), (BuildingKind.ColdStore, 28), (BuildingKind.Silo, 29), (BuildingKind.FuelDepot, 30), (BuildingKind.Depot, 31), (BuildingKind.Sawmill, 32), (BuildingKind.Chemical, 33), (BuildingKind.Station, 34), (BuildingKind.Amt, 35), (BuildingKind.Court, 36), (BuildingKind.PowerPlant, 37), (BuildingKind.Substation, 38), (BuildingKind.WaterWorks, 39), (BuildingKind.Hotel, 40), (BuildingKind.Cinema, 41), (BuildingKind.Broadcast, 42), (BuildingKind.Office, 43), (BuildingKind.PostOffice, 44), (BuildingKind.Kindergarten, 45), (BuildingKind.RescueStation, 46), (BuildingKind.ClubHouse, 47), (BuildingKind.Mine, 48), (BuildingKind.Quarry, 49), (BuildingKind.Airfield, 50), (BuildingKind.AmusementPark, 51), (BuildingKind.Pool, 52), (BuildingKind.Stadium, 53), (BuildingKind.Campsite, 54), (BuildingKind.BusStation, 55), (BuildingKind.Market, 56), (BuildingKind.Cemetery, 57), (BuildingKind.TrainShed, 58), (BuildingKind.HeatingPlant, 59), (BuildingKind.WindFarm, 60), (BuildingKind.SolarFarm, 61), (BuildingKind.Dam, 62), (BuildingKind.TelecomTower, 63), (BuildingKind.Harbor, 64) };
            var falsch = soll.Where(t => (int)t.k != t.v).Select(t => $"{t.k}={(int)t.k} statt {t.v}").ToList();
            res.Add(("BuildingKind-Werte festgeschrieben (neue Arten nur hinten angehängt)", falsch.Count == 0, falsch.Count == 0 ? "House 0 … Shelter 21, Inn 22, BankBranch 23, ChurchYard 24, Clinic 25, Factory 26 … Harbor 64" : string.Join(", ", falsch)));
        }
        res.Add(PfadLaenge());
        return res;
    }

    /// <summary>Ober-QS 10.12. P1 (kommode_1): jeder Pfad unter res://assets/ höchstens 150 Zeichen, auch die beim Import entpackten glb-Texturen
    /// (&lt;ordner&gt;/&lt;glb&gt;_&lt;bildname&gt;.png + „-&lt;hash&gt;.ctex“ in .godot/imported). Sonst reißt die .ctex die 255-Zeichen-Grenze bzw. MAX_PATH unter Windows.</summary>
    static (string, bool, string) PfadLaenge()
    {
        const int Max = 150;
        string root = ProjectSettings.GlobalizePath("res://"), assets = System.IO.Path.Combine(root, "assets");
        int n = 0, laengster = 0; string lang = ""; var zuLang = new List<string>();
        void Pruefe(string rel) { n++; if (rel.Length > laengster) { laengster = rel.Length; lang = rel; } if (rel.Length > Max && zuLang.Count < 5) zuLang.Add($"{rel.Length}: {rel[..Math.Min(80, rel.Length)]}…"); }
        foreach (var file in System.IO.Directory.EnumerateFiles(assets, "*", System.IO.SearchOption.AllDirectories))
        {
            string rel = "res://" + System.IO.Path.GetRelativePath(root, file).Replace('\\', '/');
            if (rel.EndsWith(".import") || rel.EndsWith(".uid")) continue;
            Pruefe(rel);
            if (!rel.EndsWith(".glb")) continue;
            // entpackte Texturen: Godot schreibt &lt;glb ohne Endung&gt;_&lt;Bildname&gt;.png neben die glb (gltf/embedded_image_handling = 1)
            using var fs = System.IO.File.OpenRead(file); var head = new byte[20]; if (fs.Read(head, 0, 20) < 20) continue;
            int jl = BitConverter.ToInt32(head, 12); var js = new byte[jl]; fs.ReadExactly(js, 0, jl);
            using var doc = System.Text.Json.JsonDocument.Parse(js);
            if (!doc.RootElement.TryGetProperty("images", out var ims)) continue;
            string stem = rel[..^4];
            foreach (var im in ims.EnumerateArray())
                if (im.TryGetProperty("name", out var nm) && nm.GetString() is { Length: > 0 } name) Pruefe($"{stem}_{name}.png");
        }
        n = Math.Max(n, 1);
        return ($"Assets: Pfade ≤ {Max} Zeichen (auch entpackte glb-Texturen)", zuLang.Count == 0,
            $"{n} Pfade, längster {laengster} ({lang[..Math.Min(90, lang.Length)]}){(zuLang.Count > 0 ? "; zu lang: " + string.Join("; ", zuLang) : "")}");
    }
}
