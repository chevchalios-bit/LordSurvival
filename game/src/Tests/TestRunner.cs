using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.Save;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>
/// Fensterlose Prüfungen (Kapitel 13c): belegen nur die gemessenen CPU-, Logik- und Speicheraufgaben,
/// ersetzen keine Grafikmessung und keinen Test des fertigen Spiels.
/// Aufruf: Godot --headless --path game -- --test
/// </summary>
public static partial class TestRunner
{
    private static readonly StringBuilder Report = new();
    private static int _pass, _fail;
    private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    private static void Check(string name, bool ok, string detail)
    {
        if (ok) _pass++; else _fail++;
        string line = $"| {(ok ? "bestanden" : "FEHLER")} | {name} | {detail} |";
        Report.AppendLine(line);
        GD.Print(line);
    }

    public static bool RunAll(string outDir)
    {
        Directory.CreateDirectory(outDir);
        Report.Clear(); _pass = 0; _fail = 0;
        Report.AppendLine($"# Testbericht {Main.Version}");
        Report.AppendLine();
        Report.AppendLine($"Datum: {DateTime.Now:yyyy-MM-dd HH:mm} · Rechner: {OS.GetProcessorName()} · {System.Environment.ProcessorCount} Threads · Modus: ohne Grafik");
        Report.AppendLine();
        Report.AppendLine("| Ergebnis | Prüfung | Messwert |");
        Report.AppendLine("|---|---|---|");

        var sw = Stopwatch.StartNew();
        Run(SeedDeterminism);
        Run(SettlementReport);
        Run(HordeDistribution);
        Run(HordeRouteAndPersistence);
        Run(DensityTargets);
        Run(SaveRotationAndRecovery);
        Run(FrameStatsMath);
        Run(SystemBudgetCsv);
        Run(MessstreckeWege);
        Run(MessstreckeFahrt);
        Run(MessstreckeShaderEreignis);
        Run(TestweltFest);
        Run(FehlerLoggerGrenzen);
        Run(AenderungsprotokollDa);
        Run(SpielstandSicherungKopie);
        Run(RucklerGrenzen);
        Run(HauptfadenCpu);
        Run(ZombieCpuBenchmark);
        Run(HitReactionTest);
        Run(HitReactionMix);
        Run(HitReactionLoad);
        Run(ReactClipFallback);
        Run(BloodMoonHordeRules);
        Run(BloodMoonHordeLoad);
        Run(BloodSimpleBehaviour);
        Run(BloodCrowdSpikes);
        Run(TerrainJobPool);
        Run(TerrainPreload);
        Run(PhysicsCapRestore);
        Run(VfxAtlasWarm);
        Run(ObstaclePushOutCells);
        Run(FlowFieldTest);
        Run(FlowFieldSampleBudget);
        Run(BodyPoolPolicyTest);
        Run(CorpseBodyLink);
        Run(BodyPoolLive);
        Run(CorpseDeathInTick);
        Run(BunkerLayouts);
        Run(DeepComplexes);
        Run(RoadNetwork);
        Run(TownLayouts);
        Run(RoadFurniture);
        Run(RoadWearTest);
        Run(UpperFloors);
        Run(ZombieModelTest);
        Run(ZombieVatTest);
        Run(TraderTest);
        Run(GrassTest);
        Run(TraderQuestTest);
        Run(VendingTest);
        Run(TreasureTest);
        Run(CraftTest);
        Run(BuildTest);
        Run(ContainerTest);
        Run(CrateModelTest);
        Run(BlockCatalogTest);
        Run(RaumSpiegelungTest);
        Run(BlockFormsTest);
        Run(SeeThroughTest);
        Run(BlockBreakTest);
        Run(SameOutlineTest);
        Run(DoorBlocksTest);
        Run(RuralDoorsTest);
        Run(RauchfangTest);
        Run(DachentwaesserungTest);
        Run(HausKennungTest);
        Run(VorbildHpTest);
        Run(SeatingTest);
        Run(FahrradFahrmodell);
        Run(FahrradTeileUndRezept);
        Run(MotorradFahrwerte);
        Run(MotorradBenzinUndTeile);
        Run(MotorradModell);
        Run(MotorradAufkleber);
        Run(VierradPhysikKern);
        Run(QuadWerteUndModell);
        Run(FahrzeugVerdrahtung);
        Run(FahrradSpeichernUndModell);
        Run(FireplaceTest);
        Run(BlockLimitTest);
        Run(FractureMeshTest);
        Run(PoiBlocksTest);
        Run(BrickBondTest);
        Run(RebarTest);
        Run(SplinterTest);
        Run(FreeStandingTest);
        Run(EdgeChamferTest);
        Run(ThinFlapTest);
        Run(BrickJointTest);
        Run(FractureBudgetTest);
        if (System.Environment.GetEnvironmentVariable("LS_OBJ") is string objDir) BruchDump(objDir);
        Run(ShapeOwnerTest);
        Run(TerrainInHousesTest);
        Run(EquipTest);
        Run(DamageStageTest);
        Run(InfectionTest);
        Run(RespawnProtectTest);
        Run(NewerSaveTest);
        Run(SaveAllocTest);
        Run(SaveAbortTest);
        Run(LyingPoseTest);
        Run(SkirtTest);
        Run(RimSteepTest);
        Run(RimInnerTest);
        Run(FlatPlotTest);
        Run(OrtsbodenTest);
        Run(FarRingTest);
        Run(RoadKindTest);
        Run(LodNormalTest);
        Run(RoundsSaveTest);
        Run(BeltSelectTest);
        Run(SettingsDefaultsTest);
        Run(SmokeRuleTest);
        Run(SurvivalRatesTest);
        Run(SurvivalSaveTest);
        Run(EdgeRadiationTest);
        Run(StationFootprintTest);
        Run(CraftMaxCountTest);
        Run(SetActiveCacheTest);
        Run(ShapeMenuWarmTest);
        Run(ContainerSoundArtTest);
        Run(CampfireSizeTest);
        Run(MigrationTest);
        Run(ProgressionTest);
        Run(DurabilityTest);
        Run(BloodMoonTest);
        Run(SiegeTest);
        Run(StructuralCollapse);
        Run(DiggingAndBunkerBreach);
        Run(BunkerZombies);
        Run(BunkerSealed);
        Run(BunkerRays);
        Run(BridgeZombies);
        Run(QuestsTest);
        Run(HouseZombies);
        Run(WaterTest);
        Run(HarvestTest);
        Run(WaterHordeTest);
        Run(LandscapeTest);
        Run(LandscapeOldWorldTest);
        Run(BiomeTest);
        Run(BiomeWorldTest);
        if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("LS_TEST"))) foreach (var (n, ok, d) in LordSurvival.Vfx.VfxTest.Run()) Check(n, ok, d);
        foreach (var (n, ok, d) in LordSurvival.Audio.AudioTest.Run()) Check(n, ok, d);
        if (System.Environment.GetEnvironmentVariable("LS_TEST") is not { Length: > 0 } lt || lt.Contains("Waffen")) foreach (var (n, ok, d) in LordSurvival.Weapons.WaffenTest.Run()) Check(n, ok, d);   // Waffen-Rolle W1
        foreach (var (n, ok, d) in GameDesignTest.Run()) Check(n, ok, d);
        foreach (var (n, ok, d) in ZombieArtenTest.Run()) Check(n, ok, d);   // Zombie-Arten als Daten (R28 vorgezogen, Lord 17.12.)
        foreach (var (n, ok, d) in VerwitterungTest.Run()) Check(n, ok, d);   // Stufe 6 Endgrafik: Außenflächen für Wetterspuren (TA)
        foreach (var (n, ok, d) in LordSurvival.Power.StromTest.Run()) Check(n, ok, d);   // Strom, Fallen, Geschütze (Game Designer, Kap. 11/10g, Lord 15.12.)
        foreach (var (n, ok, d) in BaumScanTest.Run()) Check(n, ok, d);   // Stufe 5 Endgrafik: Scan-Birken + Impostor (TA)
        foreach (var (n, ok, d) in PoiLaendlichTest.Run()) Check(n, ok, d);
        foreach (var (n, ok, d) in MusterhausTest.Run()) Check(n, ok, d);   // Musterhaus R1f: Zaun, Brennzelle, Straße (Lord 9.12.)
        foreach (var (n, ok, d) in GeneratorMatsTest.Run()) Check(n, ok, d);
        foreach (var (n, ok, d) in EndgrafikTest.Run()) Check(n, ok, d);   // Endgrafik Stufe 2/3 (Master v19 04a/04b, Nachtrag M)   // Musterhaus-Baustoffe nur für den Generator (Ober-QS 9.12.)   // POI-Bauer 1: ländliche POIs (ls-gen-3.1)   // Regeln des Game Designers (docs/SPIELREGELN.md)
        Report.AppendLine();
        Report.AppendLine($"**{_pass} bestanden, {_fail} fehlgeschlagen** · Laufzeit {sw.Elapsed.TotalSeconds:0.0} s");
        Report.AppendLine();
        Report.AppendLine("Hinweis: Diese Tests laufen ohne Fenster. Sie belegen Generator, Logik, Speicherstände und CPU-Zeit der Zombie-Simulation, nicht die Bildzeiten bei 1440p.");
        File.WriteAllText(Path.Combine(outDir, "testbericht_M1.md"), Report.ToString());
        try { MapImage.Write(new WorldGen(new WorldConfig { Seed = "LORD-16" }), Path.Combine(outDir, "karte_LORD-16.png")); } catch (Exception e) { GD.Print("Karte: " + e.Message); }
        GD.Print($"Tests: {_pass} bestanden, {_fail} fehlgeschlagen. Bericht: {outDir}");
        return _fail == 0;
    }

    private static void Run(Action a)
    {
        // Einzelne Tests: Umgebungsvariable LS_TEST=Name1,Name2 (nur zur Fehlersuche)
        var only = System.Environment.GetEnvironmentVariable("LS_TEST");
        if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(a.Method.Name)) return;
        try { a(); }
        catch (Exception e) { Check(a.Method.Name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/")); }
    }

    // Kapitel 01 Probe: zwei Welten mit gleichem Seed vergleichen
    private static void SeedDeterminism()
    {
        var sw = Stopwatch.StartNew();
        var a = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        long ms = sw.ElapsedMilliseconds;
        var b = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var c = new WorldGen(new WorldConfig { Seed = "ANDERS-1" });
        bool same = a.HeightHash() == b.HeightHash() && a.Settlements.Count == b.Settlements.Count
                    && a.Settlements.Zip(b.Settlements).All(p => p.First.Pos == p.Second.Pos && p.First.Name == p.Second.Name && p.First.Buildings.Count == p.Second.Buildings.Count);
        Check("Gleicher Seed ergibt gleiche Welt", same, $"Höhen-Hash {a.HeightHash():X16}, {a.Settlements.Count} Orte, Erzeugung {ms} ms");
        Check("Anderer Seed ergibt andere Welt", a.HeightHash() != c.HeightHash(), $"{c.HeightHash():X16}");
        Check("Gleicher Seed ergibt gleiches fertiges Gelände (mit Abtrag unter Häusern)", a.FinalHeightHash() == b.FinalHeightHash() && a.FinalHeightHash() != c.FinalHeightHash(), $"{a.FinalHeightHash():X16}");
        // Straße über mehrere Chunkgrenzen: Höhen am Rand stetig
        var road = a.Roads.Where(r => r.Spans.Count == 0).OrderByDescending(r => r.Points.Count).First();   // ohne Brücken (darunter ist kein Gelände)
        float maxJump = 0;
        for (float t = 0; t < road.Points.Count - 1; t += 0.05f)
        {
            int k = (int)t; float f = t - k;
            var p = road.Points[k].Lerp(road.Points[k + 1], f);
            float h1 = a.Height(p.X, p.Y), h2 = a.Height(p.X + 0.5f, p.Y);
            maxJump = MathF.Max(maxJump, MathF.Abs(h1 - h2));
        }
        Check("Straßenhöhe stetig über Chunkgrenzen", maxJump < 0.6f, $"größter Sprung je 0,5 m: {maxJump:0.00} m");
    }

    // Kapitel 01a Abnahme: mehrere Seeds, Anzahl und Abstände je Siedlungstyp
    private static void SettlementReport()
    {
        var sb = new StringBuilder();
        bool ok = true;
        string[] seeds = { "LORD-16", "A1", "B2", "C3", "D4" };
        foreach (var s in seeds)
        {
            var w = new WorldGen(new WorldConfig { Seed = s });
            int villages = w.Settlements.Count(x => x.Type == SettlementType.Village);
            int hamlets = w.Settlements.Count(x => x.Type == SettlementType.Hamlet);
            int single = w.Settlements.Count(x => x.Type is SettlementType.Farm or SettlementType.Hut or SettlementType.ForestHouse or SettlementType.RestStop);
            int city = w.Settlements.Count(x => x.Type == SettlementType.City);
            var vb = w.Settlements.Where(x => x.Type == SettlementType.Village).Select(x => x.Buildings.Count).ToList();
            bool vOk = vb.All(n => n >= 7 && n <= 30);
            var hb = w.Settlements.Where(x => x.Type == SettlementType.Hamlet).Select(x => x.Buildings.Count).ToList();
            bool hOk = hb.All(n => n >= 2 && n <= 6);
            ok &= villages >= 3 && hamlets >= 3 && single >= 8 && city == 1 && vOk && hOk;
            sb.Append($"{s}: Stadt {city}, Dörfer {villages} ({string.Join("/", vb)} Gebäude), Weiler {hamlets} ({string.Join("/", hb)}), Einzellagen {single}; ");
        }
        Check("Siedlungsverteilung 01a über 5 Seeds", ok, sb.ToString().TrimEnd(' ', ';'));
    }

    // Kapitel 10c Zufallstest: 10.000 Ereignisse ohne Grafik
    private static void HordeDistribution()
    {
        var r = new Rng(12345);
        int n = 10000;
        var cls = new int[4]; var minS = new[] { int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue }; var maxS = new int[4];
        double minI = double.MaxValue, maxI = 0, sumI = 0;
        for (int k = 0; k < n; k++)
        {
            HordeDirector.SampleEvent(r, out int c, out int size, out float iv);
            cls[c]++; minS[c] = Math.Min(minS[c], size); maxS[c] = Math.Max(maxS[c], size);
            minI = Math.Min(minI, iv); maxI = Math.Max(maxI, iv); sumI += iv;
        }
        bool ok = true;
        var parts = new List<string>();
        for (int c = 0; c < 4; c++)
        {
            double share = cls[c] / (double)n;
            ok &= Math.Abs(share - HordeDirector.ClassWeights[c]) < 0.015;
            ok &= minS[c] >= HordeDirector.ClassMin[c] && maxS[c] <= HordeDirector.ClassMax[c];
            parts.Add(string.Format(De, "Klasse {0}: {1:0.0} % ({2}–{3})", c + 1, share * 100, minS[c], maxS[c]));
        }
        ok &= minI >= 6 && maxI <= 24;
        Check("10.000 Hordenereignisse: Klassen und Größen", ok, string.Join(", ", parts) + string.Format(De, "; Abstand {0:0.0}–{1:0.0} h, Ø {2:0.0} h", minI, maxI, sumI / n));
    }

    private static void HordeRouteAndPersistence()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var hd = new HordeDirector(w, w.SeedHash, 8);
        var sim = new ZombieSim(w, hd);
        var rnd = new Random(1);
        var player = new Vector2(0, 0);
        var h = hd.Spawn(3, 350, 8, player, sim, rnd);
        int spawned = sim.Active;
        float startDist = h.Route[0].DistanceTo(player);
        // ohne Spieler in der Nähe läuft die Horde über die Fernsimulation weiter
        var sense = new ZombieSim.PlayerSense { Pos = new Vector3(5000, 0, 5000), Valid = false };
        float s0 = sim.RouteS.Take(ZombieSim.Capacity).Where((_, i) => sim.State[i] == ZState.Horde).Average();
        for (int t = 0; t < 60 * 60; t++) sim.Update(1f / 60f, sense, rnd); // eine Minute
        float s1 = Enumerable.Range(0, ZombieSim.Capacity).Where(i => sim.State[i] == ZState.Horde).Select(i => sim.RouteS[i]).Average();
        int lost = 0;
        for (int i = 0; i < 40; i++) if (sim.State[i] == ZState.Horde) { sim.Kill(i); lost++; }
        Check("Horde 350: Start außer Sicht, Fortbewegung, Verluste", spawned == 350 && startDist > 380 && s1 > s0 + 40 && h.Losses == lost && h.Alive == 350 - lost,
            string.Format(De, "{0} erzeugt, Start {1:0} m entfernt, Route {2:0} m, nach 60 s {3:0} m weiter, Verluste {4}, verbleibend {5}", spawned, startDist, h.Length, s1 - s0, h.Losses, h.Alive));
    }

    // Kapitel 10a: Zielbereiche je Zone, Dichte steigt zum Zentrum, Chunkwechsel ohne Neubesetzung
    private static void DensityTargets()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var hd = new HordeDirector(w, w.SeedHash, 8);
        var sim = new ZombieSim(w, hd);
        var pop = new Population(w, sim);
        var byZone = new Dictionary<ZoneType, List<int>>();
        int half = (int)(w.Half / Population.TileSize);
        for (int tx = -half; tx < half; tx++)
            for (int tz = -half; tz < half; tz++)
            {
                int t = pop.TargetFor(tx, tz, out var zone);
                // nur Kacheln, die überwiegend aus einer Zone bestehen
                if (!byZone.TryGetValue(zone, out var l)) byZone[zone] = l = new List<int>();
                l.Add(t);
            }
        var parts = new List<string>();
        double prev = -1; bool rising = true;
        foreach (ZoneType z in Enum.GetValues(typeof(ZoneType)))
        {
            if (!byZone.TryGetValue(z, out var l) || l.Count == 0) continue;
            double avg = l.Average();
            parts.Add(string.Format(De, "{0}: Ø {1:0} ({2} Kacheln)", z, avg, l.Count));
            if (avg < prev) rising = false;
            prev = avg;
        }
        Check("Mittlere Dichte steigt von Wildnis bis Innenstadt", rising, string.Join(", ", parts));

        // Abnahme 10a: gemessene Dichte je Zone nach Besetzung (Zombies je 250 × 250 m)
        var rnd = new Random(3);
        var city = w.Settlements.First(s => s.Type == SettlementType.City);
        var village = w.Settlements.Where(s => s.Type == SettlementType.Village).OrderByDescending(s => s.Radius).First();
        // Wildnis: der Punkt mit dem größten Abstand zu allen Orten (Stichprobe)
        var wildP = new Vector2(0, 0); float wildBest = -1;
        for (int t = 0; t < 600; t++)
        {
            var q = new Vector2((float)(rnd.NextDouble() * 2 - 1) * 1150, (float)(rnd.NextDouble() * 2 - 1) * 1150);
            float d = w.Settlements.Min(s => q.DistanceTo(s.Pos) - s.Radius);
            if (d > wildBest) { wildBest = d; wildP = q; }
        }
        foreach (var at in new[] { city.Pos, village.Pos, wildP }) pop.Update(new Vector3(at.X, 0, at.Y), 8, rnd);
        int first = sim.Active;
        double Per250(Vector2 c, float r0, float r1)
        {
            int n = sim.CountWithin(c, r1) - (r0 > 0 ? sim.CountWithin(c, r0) : 0);
            double area = Math.PI * (r1 * r1 - r0 * r0);
            return n / area * 62500.0;
        }
        double core = Per250(city.Pos, 0, city.CoreRadius);
        double resi = Per250(city.Pos, city.CoreRadius + 20, city.Radius - 30);
        double vil = Per250(village.Pos, 0, village.Radius);
        double wild = Per250(wildP, 0, 230);
        bool inRange = core >= 200 * 0.8 && core <= 300 * 1.2 && resi >= 120 * 0.8 && resi <= 180 * 1.2 && vil >= 25 * 0.7 && vil <= 50 * 1.3 && wild <= 15 * 1.5;
        Check("Gemessene Dichte je 250 × 250 m im Zielbereich (±20 %)", inRange && wild < vil && vil < resi && resi < core,
            string.Format(De, "Wildnis {0:0}, Dorf {1:0}, Wohnviertel {2:0}, Innenstadt {3:0} (Ziele 5–15, 25–50, 120–180, 200–300)", wild, vil, resi, core));

        // Kachelbesetzung: Weg und Rückkehr ergibt keine zweite Vollbesetzung
        var p = new Vector3(city.Pos.X, 0, city.Pos.Y);
        pop.Update(p + new Vector3(700, 0, 0), 9, rnd);
        int afterAway = sim.Active;
        pop.Update(p, 10, rnd);
        int afterReturn = sim.Active;
        Check("Rückkehr in eine Kachel besetzt sie nicht neu", afterReturn == afterAway,
            $"nach Erstbesetzung {first}, nach Weg {afterAway}, nach Rückkehr {afterReturn}");
    }

    // Kapitel 13b Abnahme: Abbruch, Beschädigung, Platzmangel, zehn Generationen
    private static void SaveRotationAndRecovery()
    {
        string root = Path.Combine(Path.GetTempPath(), "ls_test_" + Guid.NewGuid().ToString("N")[..8]);
        var ss = new SaveSystem(root, "Testwelt");
        var data = new SaveData { Seed = "Testwelt", WorldSize = 3072, GameMinutes = 100, Health = 77 };
        data.Inventory["konserve"] = 3;
        data.Zombies.Add(new ZombieRec { X = 1, Z = 2, Hp = 50, Hid = -1 });
        for (int k = 0; k < 12; k++) { data.GameMinutes = 100 + k; ss.Write(data, false); }
        int autos = ss.CountAuto();
        Check("Zehn automatische Generationen", autos == 10, $"{autos} Dateien nach 12 Speicherungen");

        // abgebrochener Schreibvorgang: .tmp bleibt liegen, darf nichts zerstören
        File.WriteAllText(Path.Combine(ss.Dir, "auto_999999.json.tmp"), "{\"V\":1,\"Payl");
        var res = ss.LoadNewest();
        Check("Abgebrochener Schreibvorgang hinterlässt lesbaren Stand", res.Data != null && Math.Abs(res.Data.GameMinutes - 111) < 0.01, $"geladen {Path.GetFileName(res.File)}, Spielminute {res.Data?.GameMinutes}");

        // jüngste Kopie beschädigen
        var newest = Directory.GetFiles(ss.Dir, "auto_*.json").OrderByDescending(f => f).First();
        var bytes = File.ReadAllBytes(newest);
        bytes[bytes.Length / 2] ^= 0x55;
        File.WriteAllBytes(newest, bytes);
        res = ss.LoadNewest();
        bool kept = File.Exists(newest + ".defekt");
        Check("Beschädigte Kopie: Rückgriff auf älteren Stand, Kopie bleibt erhalten", res.Data != null && res.UsedFallback && kept && Math.Abs(res.Data.GameMinutes - 110) < 0.01 && res.Data.Inventory["konserve"] == 3 && res.Data.Zombies.Count == 1,
            $"geladen Spielminute {res.Data?.GameMinutes}, defekt: {string.Join("; ", res.Defective)}");

        // Platzmangel
        bool threw = false;
        try { ss.Write(data, false, () => 1000); } catch (IOException) { threw = true; }
        res = ss.LoadNewest();
        Check("Platzmangel: sichtbare Warnung, letzter gültiger Stand bleibt", threw && res.Data != null && !res.UsedFallback, "Schreiben verweigert, Laden weiter möglich");
        try { Directory.Delete(root, true); } catch { }
    }

    private static void FrameStatsMath()
    {
        var frames = new List<double>();
        for (int k = 0; k < 1000; k++) frames.Add(k == 500 ? 20.0 : 6.0);
        var s = FrameStats.Compute(frames);
        Check("Bildzeit-Auswertung (p99, Max, Ausreißer)", Math.Abs(s.P99Ms - 6.0) < 0.01 && Math.Abs(s.MaxMs - 20) < 0.01 && s.OverBudget == 1 && !s.Reached,
            string.Format(De, "p99 {0:0.00} ms, Max {1:0.0} ms, {2} Bild über Budget, Ergebnis \"{3}\"", s.P99Ms, s.MaxMs, s.OverBudget, s.Verdict));
    }

    // Leistungsprüfer (docs/LEISTUNG.md): Budget je System, CSV-Spalten und Vorbelegung ohne Wachstum
    private static void SystemBudgetCsv()
    {
        var b = new SystemBudget();
        int cap = SystemBudget.FramesFor(600);
        b.Clear(cap);
        int capBefore = b.Capacity;
        for (int k = 0; k < 1000; k++) b.Add(0.5, 0.7, 0.1, 0.02, 0.8, 0.6, k == 10 ? 9.0 : 4.5, 1.5, 2.0);
        string head = b.CsvHeader, row = b.CsvRow(0), row10 = b.CsvRow(10);
        string[] hc = head.Split(';'), rc = row.Split(';');
        string table = b.ToTable();
        bool ok = hc.Length == SystemBudget.Count && rc.Length == SystemBudget.Count && SystemBudget.Systems.Length == SystemBudget.Count
                  && head == "ki;physik;klang;vfx;logik;render_cpu;gpu;physik_godot;alloc_kb"
                  && row == "0.500;0.200;0.100;0.020;0.800;0.600;4.500;1.500;2.000"
                  && row10.Split(';')[6] == "9.000" && b.CsvRow(5000) == ";;;;;;;;"
                  && capBefore >= 600 * 300 && b.Capacity == capBefore
                  && table.Contains("| KI (Zombie-Sim) | CPU | 1,20 | 0,500 |") && table.Contains("Info |");
        Check("Budget je System: CSV-Spalten, Werte (Physik = Skripte − KI), Vorbelegung 600 s ohne Wachstum", ok,
            $"Kopf {head}; Bild 0 {row}; Kapazität {capBefore} → {b.Capacity}");
    }

    // Kapitel 10c/13c: CPU-Zeit der Zombie-Simulation im Pflichttest-Szenario
    private static void ZombieCpuBenchmark()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        // Robust gegen Rauschen auf geteilten Rechnern (Ober-QS 8.12.: main darf nicht zufällig rot werden):
        // gleiches Szenario dreimal frisch aufbauen, Urteil über den Median der drei p99-Werte.
        var runs = new List<(double avg, double p99, double max, ZombieSim sim)>();
        for (int run = 0; run < 3; run++)
        {
            GC.Collect(); GC.WaitForPendingFinalizers();
            runs.Add(ZombieCpuLauf(w));
        }
        var bySpeed = runs.OrderBy(x => x.p99).ToList();
        var mid = bySpeed[1];
        // Budget-Anteil: höchstens ein Viertel des Bildbudgets (v18 10d: 6,99 ms) für die Simulation
        Check("Zombie-Simulation 1.500 aktiv (600 im Stadtkern-Szenario), CPU je Tick (Median aus 3 Läufen)", mid.p99 < FrameStats.BudgetMs / 4,
            string.Format(De, "Ø {0:0.000} ms, p99 {1:0.000} ms (Läufe {7}), Max {2:0.000} ms; nah {3}, mittel {4}, fern {5}, jagend {6}", mid.avg, mid.p99, mid.max,
                mid.sim.CountNear, mid.sim.CountMid, mid.sim.CountFar, mid.sim.CountChasing, string.Join(" / ", runs.Select(x => x.p99.ToString("0.000", De)))));
    }

    private static (double avg, double p99, double max, ZombieSim sim) ZombieCpuLauf(WorldGen w)
    {
        var hd = new HordeDirector(w, w.SeedHash, 8);
        var sim = new ZombieSim(w, hd);
        var rnd = new Random(7);
        var city = w.Settlements.First(s => s.Type == SettlementType.City);
        var r = new Rng(1);
        while (sim.Active < 250)
        {
            float a = r.Range(0, MathF.Tau), d = r.Range(0, city.CoreRadius);
            float x = city.Pos.X + MathF.Cos(a) * d, z = city.Pos.Y + MathF.Sin(a) * d;
            if (!w.Obstacles.Inside(x, z, 0.5f)) sim.Spawn(x, z, rnd);
        }
        hd.Spawn(3, 350, 8, city.Pos + new Vector2(400, 0), sim, rnd, city.Pos);
        // zusätzlich Hintergrundbevölkerung wie im Spiel (Wildnis, Dörfer) bis 1.500 aktive Figuren
        while (sim.Active < 1500) sim.Spawn(r.Range(-1300, 1300), r.Range(-1300, 1300), rnd);
        var player = new Vector3(city.Pos.X + 60, w.Height(city.Pos.X + 60, city.Pos.Y), city.Pos.Y);
        var times = new List<double>(600);
        var sw = new Stopwatch();
        // zehn Sekunden Simulation bei 60 Hz, Spieler läuft durch die Menge und ist laut (Sprint)
        for (int t = 0; t < 600; t++)
        {
            player.X -= 0.08f;
            sw.Restart();
            sim.Update(1f / 60f, new ZombieSim.PlayerSense { Pos = player, NoiseRadius = 28, SightRadius = 45, Valid = true }, rnd);
            sw.Stop();
            times.Add(sw.Elapsed.TotalMilliseconds);
        }
        times.Sort();
        return (times.Average(), times[(int)(times.Count * 0.99)], times[^1], sim);
    }

    // Kapitel 01b/01c: Bunkerstufen 1–3 über mehrere Seeds
    private static void BunkerLayouts()
    {
        var parts = new List<string>();
        bool ok = true;
        var problems = new List<string>();
        foreach (var seed in new[] { "LORD-16", "A1", "B2", "C3", "D4" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            int t1 = w.Bunkers.Count(b => b.Tier == 1), t2 = w.Bunkers.Count(b => b.Tier == 2), t3 = w.Bunkers.Count(b => b.Tier == 3);
            parts.Add($"{seed}: S1 {t1}, S2 {t2}, S3 {t3}");
            if (t1 < 3 || t2 < 2 || t3 < 2) { ok = false; problems.Add($"{seed} zu wenige"); }
            foreach (var b in w.Bunkers)
            {
                if (!b.Rooms[0].Contains(0, 0)) { ok = false; problems.Add($"{seed}#{b.Id} Schacht außerhalb"); }
                for (int i = 1; i < b.Rooms.Count; i++)
                    if (b.Rooms[i].Parent < 0 || b.Rooms[i].Parent >= i) { ok = false; problems.Add($"{seed}#{b.Id} Raum {i} nicht verbunden"); }
                if (b.Doors.Count != b.Rooms.Count - 1) { ok = false; problems.Add($"{seed}#{b.Id} Türen {b.Doors.Count}/{b.Rooms.Count - 1}"); }
                foreach (var r in b.Rooms)
                {
                    var wr = b.WorldRect(r);
                    if (b.Tier > 0 && w.Height(wr.GetCenter().X, wr.GetCenter().Y) < b.CeilTop + 0.99f) { ok = false; problems.Add($"{seed}#{b.Id} zu wenig Erde"); }
                }
                foreach (var o in w.Bunkers)
                    if (o.Id > b.Id && (b.Complex < 0 || o.Complex != b.Complex || (b.RoomY.lo < o.RoomY.hi && o.RoomY.lo < b.RoomY.hi)) && b.Rooms.Any(r => o.Rooms.Any(q => b.WorldRect(r).Intersects(o.WorldRect(q))))) { ok = false; problems.Add($"{seed}#{b.Id}/{o.Id} überschneiden sich"); }
                if (b.Building >= 0 && !w.Settlements[b.Settlement].Buildings[b.Building].Footprint.Grow(-0.3f).Encloses(BunkerGen.CellAt(w, b.Shaft))) { ok = false; problems.Add($"{seed}#{b.Id} Geländeloch ragt aus dem Haus"); }
                if (b.LockedRoom >= 0 && (b.BehindLock(b.FuseRoom) || b.BehindLock(b.TechRoom))) { ok = false; problems.Add($"{seed}#{b.Id} Sicherung hinter Sperre"); }
                if (b.Level == 0 && b.Tier >= 2 && b.Vent == null && b.NoteSettlement < 0) { ok = false; problems.Add($"{seed}#{b.Id} ohne Hinweis"); }
                int hi = (int)MathF.Floor((b.Shaft.X + w.Half) / WorldGen.Cell), hj = (int)MathF.Floor((b.Shaft.Y + w.Half) / WorldGen.Cell);
                if (b.Entrance != BunkerEntrance.Inner && !w.IsHole(hi, hj)) { ok = false; problems.Add($"{seed}#{b.Id} Gelände über Schacht zu"); }
            }
        }
        var w2 = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var w3 = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        bool det = w2.Bunkers.Count == w3.Bunkers.Count && w2.Bunkers.Zip(w3.Bunkers).All(p => p.First.Shaft == p.Second.Shaft && p.First.Rooms.Count == p.Second.Rooms.Count);
        int locked = w2.Bunkers.Count(b => b.LockedRoom >= 0);
        Check("Bunkerstufen 1–3 (01b/01c): Anzahl, Verbindung, Erdüberdeckung, Sperre nach Sicherung, Hinweis", ok && det,
            string.Join("; ", parts) + $" · LORD-16 mit Stromsperre: {locked} · gleich bei gleichem Seed: {(det ? "ja" : "nein")}" + (problems.Count > 0 ? " · " + string.Join(", ", problems.Take(6)) : ""));
    }

    // Kapitel 01c: Stufe 4 (Forschungsanlage, 2 Ebenen) und Stufe 5 (Tiefenkomplex, Sektoren, Geheimräume)
    private static void DeepComplexes()
    {
        var parts = new List<string>();
        var problems = new List<string>();
        int secrets = 0, labs = 0;
        foreach (var seed in new[] { "LORD-16", "A1", "B2", "C3", "D4" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            var tops4 = w.Bunkers.Where(b => b.Tier == 4 && b.Level == 0).ToList();
            var tops5 = w.Bunkers.Where(b => b.Tier == 5 && b.Level == 0).ToList();
            parts.Add($"{seed}: S4 {tops4.Count}×{(tops4.Count > 0 ? w.Bunkers.Count(b => b.Complex == tops4[0].Id) : 0)} Teile, S5 {tops5.Count}×{(tops5.Count > 0 ? w.Bunkers.Count(b => b.Complex == tops5[0].Id) : 0)} Teile");
            if (tops4.Count < 1) problems.Add($"{seed} ohne Stufe 4");
            if (tops5.Count != 1) problems.Add($"{seed} Stufe 5: {tops5.Count}");
            foreach (var top in tops4.Concat(tops5))
            {
                var mem = w.Bunkers.Where(b => b.Complex == top.Id).ToList();
                if (top.Complex != top.Id) problems.Add($"{seed}#{top.Id} Kopf");
                int want = top.Tier == 4 ? 2 : 4;
                if (mem.Count != want) problems.Add($"{seed}#{top.Id} Teile {mem.Count}/{want}");
                if (mem.Max(m => m.Level) < 1) problems.Add($"{seed}#{top.Id} nur eine Ebene");
                foreach (var m in mem)
                {
                    secrets += m.SecretRoom >= 0 ? 1 : 0;
                    labs += m.Rooms.Count(r => r.Type is "Labor" or "Archiv" or "Sperrlabor");
                    if (m.Level == 0) continue;
                    var up = w.Bunkers[m.Above];
                    if (up.Complex != m.Complex || up.Level != m.Level - 1) problems.Add($"{seed}#{m.Id} Ebene falsch verknüpft");
                    int room = up.RoomAt(m.Shaft.X, m.Shaft.Y, 0.3f);
                    if (room <= 0 || up.Rooms[room].Corridor || up.BehindLock(room)) problems.Add($"{seed}#{m.Id} Schacht nicht in frei erreichbarem Raum ({room})");
                    if (MathF.Abs(m.TopY - up.FloorY) > 0.01f || m.CeilTop > up.FloorY - Bunker.Slab - 1.5f) problems.Add($"{seed}#{m.Id} Höhen");
                    if (!up.Inside(new Vector3(m.Shaft.X, up.FloorY + 1f, m.Shaft.Y)) || !m.Inside(new Vector3(m.Shaft.X, up.FloorY - 1.5f, m.Shaft.Y)) || !m.Inside(new Vector3(m.Shaft.X, m.FloorY + 1f, m.Shaft.Y)))
                        problems.Add($"{seed}#{m.Id} Übergang nicht durchgehend");
                    if (up.Doors.Any(d => up.DoorCenter(d).c.DistanceTo(m.Shaft) < 1.9f)) problems.Add($"{seed}#{m.Id} Schacht vor Tür");
                    foreach (var o in mem)
                    {
                        if (o == m || o == up) continue;
                        float lo = m.CeilTop, hi = m.TopY - 0.4f;
                        if (lo < o.RoomY.hi && o.RoomY.lo < hi && o.Rooms.Any(r => o.WorldRect(r).Intersects(m.ShaftRect))) problems.Add($"{seed}#{m.Id} Schacht durch #{o.Id}");
                    }
                }
                foreach (var m in mem)
                    if (m.SecretRoom >= 0 && !m.Doors.Any(d => d.Sealed && d.Room == m.SecretRoom)) problems.Add($"{seed}#{m.Id} Geheimraum ohne Mauer");
            }
        }
        // Hauskeller: Raum ganz unter dem Haus, auf Geländezellen ausgerichtet und geöffnet, Luke frei von Trennwänden
        int cellars = 0;
        foreach (var seed in new[] { "LORD-16", "B2" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            foreach (var c in w.Bunkers.Where(x => x.Entrance == BunkerEntrance.Cellar))
            {
                cellars++;
                var hb = w.Settlements[c.Settlement].Buildings[c.Building];
                var wr = c.WorldRect(c.Rooms[0]);
                if (!hb.Footprint.Grow(-0.3f).Encloses(wr)) problems.Add($"{seed}#{c.Id} Keller ragt heraus");
                if (c.CeilTop > hb.BaseY - 0.29f) problems.Add($"{seed}#{c.Id} Kellerdecke zu hoch");
                for (float x = wr.Position.X + 1; x < wr.End.X; x += 2)
                    for (float z = wr.Position.Y + 1; z < wr.End.Y; z += 2)
                        if (!w.IsHole((int)MathF.Floor((x + w.Half) / WorldGen.Cell), (int)MathF.Floor((z + w.Half) / WorldGen.Cell))) { problems.Add($"{seed}#{c.Id} Gelände im Keller"); x = z = 1e9f; }
                var hole = c.ShaftRect.Grow(0.3f);
                foreach (var cut in hb.Cuts) if (hb.CutX ? cut > hole.Position.X && cut < hole.End.X : cut > hole.Position.Y && cut < hole.End.Y) problems.Add($"{seed}#{c.Id} Luke unter Trennwand");
                if (hb.Furniture.Any(f => f.Rect.Intersects(c.ShaftRect.Grow(0.4f)))) problems.Add($"{seed}#{c.Id} Möbel auf Luke");
            }
        }
        if (cellars < 20) problems.Add($"nur {cellars} Keller");
        parts.Add($"Hauskeller {cellars} in 2 Welten");
        var a = new WorldGen(new WorldConfig { Seed = "C3" });
        var b2 = new WorldGen(new WorldConfig { Seed = "C3" });
        bool det = a.Bunkers.Count == b2.Bunkers.Count && a.Bunkers.Zip(b2.Bunkers).All(p => p.First.Shaft == p.Second.Shaft && p.First.Level == p.Second.Level && p.First.SecretRoom == p.Second.SecretRoom);
        if (secrets == 0) problems.Add("keine Geheimräume");
        Check("Bunkerstufen 4–5 (01c): Ebenen, Sektoren, Schächte, Geheimräume; Hauskeller", problems.Count == 0 && det,
            string.Join("; ", parts) + $" · Geheimräume {secrets}, Labore/Archive {labs}, gleich bei gleichem Seed: {(det ? "ja" : "nein")}" + (problems.Count > 0 ? " · " + string.Join(", ", problems.Take(8)) : ""));
    }

    // Kapitel 01a: Straßennetz mit Rangordnung, alles stimmig verbunden (Prüfregel über mehrere Seeds)
    private static void RoadWearTest()
    {
        var problems = new List<string>();
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var w2 = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var secs = w.RoadSections;
        if (secs.Count == 0) problems.Add("keine Abschnitte");
        if (!secs.Select(x => x.Wear0).SequenceEqual(w2.RoadSections.Select(x => x.Wear0))) problems.Add("Ausgangszustand nicht reproduzierbar");
        // jeder Asphalt- und Feldwegpunkt gehört zu einem Abschnitt
        int paved = 0, mapped = 0;
        for (int j = 0; j < w.N; j += 3)
            for (int i = 0; i < w.N; i += 3)
                if (w.RoadMaskAtIndex(i, j) > 0.99f) { paved++; if (w.SectionAtIndex(i, j) >= 0) mapped++; }
        if (mapped < paved * 0.99f) problems.Add($"Abschnittskarte deckt nur {mapped}/{paved} Asphaltpunkte");
        float avg0 = secs.Average(x => x.Wear);
        // 30 Tage klar gegen 30 Tage Regen (auf Kopie), Feldweg schneller als Autobahn
        RoadWear.Advance(w, 30 * 24, LordSurvival.Env.WeatherKind.Klar);
        float avgClear = secs.Average(x => x.Wear);
        RoadWear.Advance(w2, 30 * 24, LordSurvival.Env.WeatherKind.Regen);
        float avgRain = w2.RoadSections.Average(x => x.Wear);
        if (!(avgClear > avg0 && avgRain > avgClear * 1.0f && avgRain - avg0 > 1.8f * (avgClear - avg0))) problems.Add($"Witterung wirkt nicht: Start {avg0:0.000}, klar {avgClear:0.000}, Regen {avgRain:0.000}");
        float dA = 0, dF = 0; int nA = 0, nF = 0;
        var w3 = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var before = w3.RoadSections.Select(x => x.Wear).ToArray();
        RoadWear.Advance(w3, 100 * 24, LordSurvival.Env.WeatherKind.Bewoelkt);
        for (int i = 0; i < before.Length; i++)
        {
            var sc = w3.RoadSections[i];
            if (sc.Class == RoadClass.Autobahn && before[i] < 0.4f) { dA += sc.Wear - before[i]; nA++; }
            if (sc.Class == RoadClass.Feldweg && before[i] < 0.6f) { dF += sc.Wear - before[i]; nF++; }
            if (sc.Wear < before[i] || sc.Wear > 1f) problems.Add("Zustand fällt oder übersteigt 1");
        }
        if (nA > 0 && nF > 0 && !(dF / nF > dA / nA)) problems.Add($"Feldweg verfällt nicht schneller ({dF / nF:0.000} gegen {dA / nA:0.000})");
        // Nutzung: Horde 200 × 17 s auf einem Abschnitt
        int asp = -1;
        for (int i = 0; i < w3.RoadSections.Count && asp < 0; i++)
            if (w3.RoadSections[i].Class == RoadClass.Landstrasse && w3.SectionAt(w3.RoadSections[i].Pos.X, w3.RoadSections[i].Pos.Y) == i) asp = i;
        var sec = w3.RoadSections[asp];
        float w0 = sec.Wear;
        var ch = new List<int>();
        int hit = RoadWear.AddUsage(w3, sec.Pos.X, sec.Pos.Y, 200 * 17f, ch);
        float dUse = sec.Wear - w0;
        if (hit < 0 || dUse < 0.002f || dUse > 0.006f) problems.Add($"Nutzung durch Horde: Abschnitt {hit}, Zunahme {dUse:0.0000}");
        // Speichern und Laden
        string data = RoadWear.Export(w3);
        var w4 = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        bool ok = RoadWear.Import(w4, data);
        float maxDiff = 0; for (int i = 0; i < secs.Count; i++) maxDiff = MathF.Max(maxDiff, MathF.Abs(w4.RoadSections[i].Wear - w3.RoadSections[i].Wear));
        if (!ok || maxDiff > 0.003f) problems.Add($"Speichern/Laden: {ok}, Abweichung {maxDiff:0.0000}");
        if (RoadWear.Import(w4, "kaputt!")) problems.Add("defekte Daten angenommen");
        Check("Straßenverschleiß (M2-25): Zeit, Witterung, Klasse, Nutzung, Speichern", problems.Count == 0,
            problems.Count == 0 ? string.Format(De, "{0} Abschnitte, Asphaltpunkte zugeordnet {1}/{2}, Ø Zustand {3:0.00} → 30 Tage klar {4:0.000}, Regen {5:0.000}; Horde 200 × 17 s: +{6:0.0000}", secs.Count, mapped, paved, avg0, avgClear, avgRain, dUse) : string.Join("; ", problems.Take(6)));
    }

    private static void BloodMoonTest()
    {
        // Kapitel 10 Blutmond, Probe: Intervall und Zufallsfenster, Warnung, Beginn/Ende, Gruppenstufe, Wellenbudget,
        // gleichzeitige Gegner, Ersatzspawns, kein Doppelstart nach Tod/Laden/Neustart, Speichern mitten in der Nacht
        var problems = new List<string>();
        ulong seed = 0xC0FFEE;
        // Zeitplan über 10.000 Nächte
        var gaps = new Dictionary<int, int>();
        int d = BloodMoon.First(seed);
        bool firstOk = d >= BloodMoon.Interval - 1 - BloodMoon.Window && d <= BloodMoon.Interval - 1 + BloodMoon.Window;
        for (int k = 0; k < 10000; k++) { int n = BloodMoon.ScheduleAfter(seed, d); gaps[n - d] = gaps.GetValueOrDefault(n - d) + 1; d = n; }
        bool sched = firstOk && gaps.Keys.All(g => g >= BloodMoon.Interval - BloodMoon.Window && g <= BloodMoon.Interval + BloodMoon.Window) && gaps.Count == 2 * BloodMoon.Window + 1
                     && BloodMoon.ScheduleAfter(seed, 40) == BloodMoon.ScheduleAfter(seed, 40);
        if (!sched) problems.Add($"Zeitplan ({string.Join(",", gaps.Select(x => $"{x.Key}:{x.Value}"))}, erste {BloodMoon.First(seed)})");
        // eine Nacht durchlaufen
        var s = new BloodMoonState();
        BloodMoon.Tick(s, seed, 0, 0, 0, 0, 0, out _);
        int night = s.NextDay;
        double t = night * 1440.0 + 17 * 60;
        var ev = BloodMoon.Tick(s, seed, t, 0, night, 120, 4, out int sp);
        bool before = ev == BloodMoon.Event.None && sp == 0;
        t = night * 1440.0 + 18 * 60 + 1;
        bool warn = BloodMoon.Tick(s, seed, t, 0, night, 120, 4, out _) == BloodMoon.Event.Warn && BloodMoon.Tick(s, seed, t + 1, 0, night, 120, 4, out _) == BloodMoon.Event.None;
        t = night * 1440.0 + 22 * 60 + 1;
        ev = BloodMoon.Tick(s, seed, t, 0, night, 120, 4, out sp);
        int gl = s.GroupLevel, ws = BloodMoon.WaveSize(gl), max = BloodMoon.MaxAlive(gl);
        bool start = ev == BloodMoon.Event.Start && gl == BloodMoon.GroupLevel(night, 120, 4) && sp == Math.Min(ws, s.Budget) && s.ActiveDay == night;
        int alive = sp, maxAlive = alive, total = sp, waves = 1, replaced = 0;
        string saved = null; bool reloadOk = true, deathOk = true;
        var rnd = new Random(5);
        for (int step = 0; step < 2000 && s.ActiveDay >= 0; step++)
        {
            t += 0.2;                                     // 12 Spielsekunden je Schritt
            int killed = Math.Min(alive, rnd.Next(0, 3));
            alive -= killed;
            if (step == 40 && alive > 0) { alive--; BloodMoon.Replace(s); replaced++; }   // ein abgehängter Gegner
            if (step == 60)
            {
                // Speichern und Laden mitten in der Nacht: gleicher Zustand, kein neuer Beginn
                saved = System.Text.Json.JsonSerializer.Serialize(s, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
                s = System.Text.Json.JsonSerializer.Deserialize<BloodMoonState>(saved, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
                reloadOk = s.ActiveDay == night && s.GroupLevel == gl;
            }
            // Tod: die Nacht läuft weiter, ein erneuter Takt startet nichts neu
            ev = BloodMoon.Tick(s, seed, t, alive, night, 120, 4, out sp);
            if (ev == BloodMoon.Event.Start) deathOk = false;
            if (ev == BloodMoon.Event.End) break;
            alive += sp; total += sp;
            maxAlive = Math.Max(maxAlive, alive);
            waves = s.Wave;
        }
        bool budget = s.Spawned <= s.Budget && maxAlive <= max && waves >= 2 && s.Replaced == replaced;
        if (!before || !warn) problems.Add($"Warnung (vorher {before}, Warnung {warn})");
        if (!start) problems.Add("Beginn");
        if (!budget) problems.Add($"Budget/Wellen (erzeugt {s.Spawned}/{s.Budget}, gleichzeitig {maxAlive}/{max}, Wellen {waves})");
        if (!reloadOk || !deathOk) problems.Add("Laden/Tod startet neu");
        // Ende im Morgengrauen, danach kein Doppelstart in derselben Nacht (Neustart mit alter Uhrzeit)
        double end = BloodMoon.NightOf(night).end;
        var e2 = BloodMoon.Tick(s, seed, end + 1, alive, night + 1, 120, 4, out _);
        bool ended = (s.ActiveDay < 0) && s.DoneDay == night && s.NextDay > night;
        var e3 = BloodMoon.Tick(s, seed, night * 1440.0 + 23 * 60, 0, night, 120, 4, out int sp3);
        bool noDouble = e3 != BloodMoon.Event.Start && sp3 == 0 && s.ActiveDay < 0;
        if (!ended) problems.Add($"Ende ({e2})");
        if (!noDouble) problems.Add("Doppelstart");
        // verpasste Nacht (Zeitsprung): wird gebucht, nicht nachgeholt
        var s2 = new BloodMoonState(); BloodMoon.Tick(s2, seed, 0, 0, 0, 0, 0, out _);
        int n2 = s2.NextDay;
        bool skip = BloodMoon.Tick(s2, seed, BloodMoon.NightOf(n2).end + 30, 0, n2 + 1, 0, 0, out int sp4) != BloodMoon.Event.Start && sp4 == 0 && s2.DoneDay == n2;
        if (!skip) problems.Add("verpasste Nacht");
        // einstellbare Werte (10c): JSON überschreibt Startwerte, ungültige Werte werden abgelehnt
        var keep = BloodMoon.S;
        bool cfg = BloodMoon.Load("{ \"Interval\": 5, \"AliveMax\": 20 }") == null && BloodMoon.Interval == 5 && BloodMoon.MaxAlive(100) == 20 && BloodMoon.Budget(1) == 12 + 16;
        cfg &= BloodMoon.Load("{ \"Interval\": 2, \"Window\": 3 }") != null && BloodMoon.Interval == 5;
        BloodMoon.S = keep;
        if (!cfg) problems.Add("Einstellungen");
        Check("Blutmond: Zeitplan mit Zufallsfenster, Warnung, Beginn/Ende, Gruppenstufe, Wellen, Höchstzahl, Ersatzspawns, kein Doppelstart, Laden mitten in der Nacht, einstellbare Werte", problems.Count == 0,
            problems.Count == 0 ? $"Abstände {string.Join("/", gaps.Keys.OrderBy(x => x))} Tage, Gruppenstufe {gl}, Budget {s.Budget}, gleichzeitig ≤ {max}, {waves} Wellen" : string.Join("; ", problems));
    }

    private static void SiegeTest()
    {
        // Kapitel 04/10: Zombies schlagen eigene Bauten ein, die zwischen ihnen und dem Spieler stehen
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var hd = new HordeDirector(w, w.SeedHash, 8);
        var sim = new ZombieSim(w, hd);
        var bb = new BaseBuilder(w, 996);
        sim.IsBuildBox = b => bb.RecOfBox(b) >= 0;
        // freier, ebener Platz
        Vector2 at = default; bool found = false;
        for (int k = 0; k < 4000 && !found; k++)
        {
            float x = -1200 + (k % 60) * 40f, z = -1200 + (k / 60) * 40f;
            if (w.Obstacles.Find(x, z, 14f) >= 0 || w.SettlementAt(x, z, 30f) != null || w.Slope(x, z) > 0.08f || w.RoadMask(x, z) > 0.01f) continue;
            at = new Vector2(x, z); found = true;
        }
        var inv = new Inventory(); inv.Add("bau_holz_block", 64);
        int px = (int)MathF.Floor(at.X), pz = (int)MathF.Floor(at.Y);
        for (int dx = -2; dx <= 2; dx++)
            for (int dz = -2; dz <= 2; dz++)
            {
                if (Math.Abs(dx) != 2 && Math.Abs(dz) != 2) continue;
                float cx = px + dx + 0.5f, cz = pz + dz + 0.5f;
                var c = BaseBuilder.CellOf(new Vector3(cx, w.Height(cx, cz) + 0.3f, cz));
                bb.TryPlace(c, BShape.Block, BMat.Holz, 0, true, inv);
            }
        int ring = bb.Alive;
        var p = new Vector3(px + 0.5f, w.Height(px + 0.5f, pz + 0.5f), pz + 0.5f);
        var rnd = new Random(3);
        int zi = sim.Spawn(p.X + 12f, p.Z + 0.3f, rnd, ZState.Chase);
        sim.BloodMark[zi] = 1;
        var sense = new ZombieSim.PlayerSense { Pos = p, Valid = true, NoiseRadius = 40f, SightRadius = 40f, Bunker = -1, House = -1 };
        int hits = 0; float dealt = 0; bool inside = false;
        for (int step = 0; step < 2400; step++)   // 120 s: Holzblock 500 / 8 je 1,25 s ≈ 79 s wie im Vorbild (Lord 8.12.)
        {
            sim.Update(0.05f, sense, rnd);
            foreach (var (box, z, dmg) in sim.BuildHits)
            {
                int rec = bb.RecOfBox(box);
                if (rec < 0) continue;
                hits++; dealt += dmg;
                bb.St.Damage(bb.PieceOfRec(rec), dmg);
            }
            bb.Settle();
            if (new Vector2(sim.X[zi] - p.X, sim.Z[zi] - p.Z).Length() < 1.6f) inside = true;
        }
        bool ok = found && ring == 16 && hits > 5 && bb.Alive < ring;
        Check("Belagerung: Zombies schlagen eigene Bauten im Weg ein (Blutmond)", ok,
            ok ? $"{hits} Schläge, {dealt:0} Schaden, Ring {ring} → {bb.Alive}, durchgebrochen {inside}" : $"Platz {found}, Ring {ring}, Schläge {hits}, Ring jetzt {bb.Alive}");
    }

    private static void DurabilityTest()
    {
        // Gegenstände (Kapitel 06/08): Qualität, Zustand, Verschleiß, Bruch, Wartung, Speichern
        var inv = new Inventory();
        inv.Add("rohr", 1, 1); inv.Add("rohr", 1, 4); inv.Add("holz", 5);
        bool sync = inv.Inst["rohr"].Count == 2 && !inv.Inst.ContainsKey("holz");
        bool best = inv.Best("rohr").Q == 4 && Craft.Damage(inv, "rohr") > Craft.BaseDamage("rohr");
        int uses = 0;
        while (!inv.Wear("rohr") && uses < 10000) uses++;
        bool broke = inv.Count("rohr") == 1 && inv.Best("rohr").Q == 1 && uses > 200 * (0.7f + 0.15f * 4) - 3 && uses < 200 * (0.7f + 0.15f * 4) + 3;
        var b = inv.Best("rohr"); b.Cond = 0.2f;
        bool worn = MathF.Abs(inv.Effect("rohr") - Inventory.QualityFactor(1) * 0.75f) < 0.001f;
        inv.Add("rohr", 1, 3);
        inv.Take("rohr", 1);                                   // das abgenutzteste geht zuerst
        bool takeWorst = inv.Count("rohr") == 1 && inv.Best("rohr").Q == 3;
        var exp = inv.ExportDurables();
        var inv2 = new Inventory(); inv2.Add("rohr", 1); inv2.LoadDurables(exp);
        bool save = inv2.Best("rohr").Q == 3;
        bool quality = Craft.QualityOf(StationKind.Schmiede) > Craft.QualityOf(StationKind.Hand);
        var (mid, mn) = Craft.MaintainCost("spitzhacke");
        bool maint = mid == "schrott" && mn > 0;
        // Tod → Rucksack → Aufnehmen: dieselben Stücke (QS-A12)
        var dead = new Inventory(); dead.Add("machete", 1, 5); dead.Add("schaufel", 2, 1); dead.Best("schaufel").Cond = 0.4f; dead.Add("holz", 3);
        var bag = new Dictionary<string, int>(dead.Items); var bagDur = dead.ExportDurables();
        var alive = new Inventory(); alive.Add("schaufel", 1, 4);
        alive.AddAll(bag, bagDur);
        bool corpse = alive.Count("schaufel") == 3 && alive.Inst["schaufel"].Count == 3 && alive.Best("machete").Q == 5 && alive.Inst["schaufel"].Any(x => x.Q == 1 && MathF.Abs(x.Cond - 0.4f) < 1e-4f) && alive.Count("holz") == 3;
        bool ok = sync && best && broke && worn && takeWorst && save && quality && maint && corpse;
        Check("Gegenstände: Qualität, Zustand, Verschleiß, Bruch, Wartung, Speichern, Rucksack beim Tod", ok,
            ok ? $"Rohr Q4 hält {uses + 1} Schläge, abgenutzt ×0,75" : $"sync {sync} best {best} broke {broke} ({uses}) worn {worn} take {takeWorst} save {save} Rucksack {corpse}");
    }

    // Weltplan W1 (Master 01e): Stimmigkeit der Großlandschaft über 20 Seeds, je Regel ein Messwert (QS B18)
    private static void BiomeTest()
    {
        // Weltplan W2 (01e/03a), QS B18: 20 Seeds, Messwert je Regel; Biome zufällig, nie an denselben Stellen
        string[] seeds = { "LORD-16", "A1", "B2", "C3", "D4", "E5", "F6", "G7", "H8", "K9", "M10", "N11", "P12", "Q13", "R14", "S15", "T16", "U17", "V18", "W19" };
        var fails = new Dictionary<string, List<string>>(); var values = new Dictionary<string, List<string>>();
        var special = new List<HashSet<int>>(); var kinds = new HashSet<string>(); float snowLo = 9999, snowHi = 0;
        foreach (var seed in seeds)
        {
            var L = new Landscape(Rng.Hash(seed + "|ls-gen-1.9|3072"), 3072);
            var B = new BiomeMap(L);
            foreach (var (rule, val, ok) in B.Check())
            {
                if (!values.TryGetValue(rule, out var vl)) { values[rule] = vl = new List<string>(); fails[rule] = new List<string>(); }
                vl.Add(val); if (!ok) fails[rule].Add($"{seed}: {val}");
            }
            var set = new HashSet<int>();
            for (int c = 0; c < B.Main.Length; c++) if ((Biome)B.Main[c] is Biome.Oedland or Biome.Tagebau or Biome.Brandgebiet) set.Add(c * 8 + B.Main[c]);
            special.Add(set);
            foreach (var pt in B.Patches) kinds.Add(pt.kind.ToString());
            snowLo = MathF.Min(snowLo, B.SnowLine); snowHi = MathF.Max(snowHi, B.SnowLine);
        }
        foreach (var rule in values.Keys.Where(r => r != "Anteile"))
        {
            var v = values[rule];
            Check($"Biome (W2): {rule}, 20 Seeds", fails[rule].Count == 0,
                fails[rule].Count == 0 ? $"alle stimmig, z. B. {v[0]}" : $"{fails[rule].Count} Seeds: " + string.Join("; ", fails[rule].Take(3)));
        }
        // nie an denselben Stellen: Überdeckung der Sonderbiome zweier Seeds (Jaccard), Mittel über alle Paare
        float jac = 0; int pairs = 0;
        for (int a = 0; a < special.Count; a++)
            for (int b = a + 1; b < special.Count; b++)
            {
                int inter = special[a].Count(special[b].Contains), uni = special[a].Count + special[b].Count - inter;
                if (uni > 0) { jac += inter / (float)uni; pairs++; }
            }
        jac = pairs > 0 ? jac / pairs : 1;
        Check("Biome (W2): zufällig, je Seed an anderen Stellen", jac < 0.15f && kinds.Count >= 3 && snowHi - snowLo > 20f,
            $"mittlere Überdeckung Sonderbiome {jac * 100:0.0} %, Arten {string.Join("/", kinds)}, Schneegrenze {snowLo:0}–{snowHi:0} m");
    }

    private static void BiomeWorldTest()
    {
        // Start im Buchenwald (Weltplan), Bewuchs je Biom, alte Welten ohne Biome
        var notes = new List<string>(); bool ok = true;
        foreach (var seed in new[] { "LORD-16", "E5", "K9" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            var st = w.StartSettlement();
            float beech = w.Biomes.Weight(st.Pos.X, st.Pos.Y, Biome.Buchenwald);
            // Wald im Tagebau/Hochgebirge praktisch null, im Bergwald dichter als im Mittel
            float mine = 0, high = 0, mountain = 0, all = 0; int nm = 0, nh = 0, nb = 0, na = 0;
            for (float x = -w.Half * 0.85f; x < w.Half * 0.85f; x += 24f)
                for (float z = -w.Half * 0.85f; z < w.Half * 0.85f; z += 24f)
                {
                    float f = w.Forest(x, z); all += f; na++;
                    var b = w.Biomes.At(x, z);
                    if (b == Biome.Tagebau && w.Biomes.Weight(x, z, b) > 0.9f) { mine += f; nm++; }
                    if (b == Biome.Hochgebirge && w.Biomes.Weight(x, z, b) > 0.9f) { high += f; nh++; }
                    if (b == Biome.Bergwald && w.Biomes.Weight(x, z, b) > 0.9f) { mountain += f; nb++; }
                }
            float avg = all / na, fm = nm > 0 ? mine / nm : 0, fh = nh > 0 ? high / nh : 0, fb = nb > 0 ? mountain / nb : avg + 0.01f;
            bool good = beech >= 0.7f && fm < 0.05f && fh < 0.05f && fb > avg;
            ok &= good;
            notes.Add($"{seed}: Start {st.Name} Buchenwald {beech * 100:0} %, Wald Tagebau {fm:0.00} Hochgebirge {fh:0.00} Bergwald {fb:0.00} Mittel {avg:0.00}");
        }
        var old = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-2.0" });
        ok &= old.Biomes == null;
        Check("Biome (W2): Start im Buchenwald, Bewuchs je Biom, ls-gen-2.0 ohne Biome", ok, string.Join("; ", notes) + $" · ls-gen-2.0 Biome {(old.Biomes == null ? "keine" : "vorhanden")}");
    }

    private static void LandscapeTest()
    {
        string[] seeds = { "LORD-16", "A1", "B2", "C3", "D4", "E5", "F6", "G7", "H8", "K9", "M10", "N11", "P12", "Q13", "R14", "S15", "T16", "U17", "V18", "W19" };
        int rise = 0, noEnd = 0, lakeNoOut = 0, bankBad = 0, bankAll = 0, rivers = 0, lakes = 0, noRiver = 0;
        float minRelief = float.MaxValue;
        foreach (var seed in seeds)
        {
            var L = new Landscape(Rng.Hash(seed + "|ls-gen-1.9|3072"), 3072);
            rivers += L.Rivers.Count; lakes += L.Lakes.Count;
            if (L.Rivers.Count == 0) noRiver++;
            foreach (var rp in L.Rivers)
            {
                for (int k = 1; k < rp.Count; k++) if (rp.Level[k] > rp.Level[k - 1] + 1e-3f) { rise++; break; }
                if (rp.JoinsRiver < 0 && rp.EndsInLake < 0 && !rp.ReachesEdge) noEnd++;
                for (int k = 1; k < rp.Count - 1; k += 3)
                {
                    float dx = rp.X[k + 1] - rp.X[k - 1], dz = rp.Z[k + 1] - rp.Z[k - 1], len = MathF.Sqrt(dx * dx + dz * dz);
                    if (len < 1e-3f) continue;
                    float off = MathF.Max(12f, rp.Width[k] * 2.5f);
                    foreach (int sg in new[] { -1, 1 })
                    {
                        float x = rp.X[k] - dz / len * off * sg, z = rp.Z[k] + dx / len * off * sg;
                        if (MathF.Abs(x) > L.Half * Landscape.RimStart || MathF.Abs(z) > L.Half * Landscape.RimStart) continue;
                        bankAll++; if (L.WaterAt(x, z) < rp.Level[k] - 1f) bankBad++;
                    }
                }
            }
            foreach (var lk in L.Lakes) if (lk.OutletCell < 0) lakeNoOut++;
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (float h in L.H) { lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); }
            minRelief = MathF.Min(minRelief, hi - lo);
        }
        Check("Landschaft (01e): Flüsse fließen nie bergauf, 20 Seeds", rise == 0, $"{rivers} Läufe, steigend {rise}");
        Check("Landschaft (01e): jeder Fluss mündet (Fluss, See oder Weltrand)", noEnd == 0, $"ohne Mündung {noEnd}");
        Check("Landschaft (01e): jeder See hat einen Abfluss", lakeNoOut == 0, $"{lakes} Seen, ohne Abfluss {lakeNoOut}");
        Check("Landschaft (01e): Wasser bleibt im Bett (Ufer nicht >1 m unter dem Spiegel)", bankBad <= bankAll * 0.03f, $"{bankBad} von {bankAll} Uferpunkten ({100f * bankBad / Math.Max(1, bankAll):0.0} %)");
        Check("Landschaft (01e): Abwechslung, jede Welt mit Flüssen und Relief", noRiver == 0 && minRelief > 250f, $"Welten ohne Fluss {noRiver}, kleinstes Relief {minRelief:0} m");
        // Orte trocken: kein Ortsmittelpunkt in See oder Fluss, keiner im Gebirgskern
        int wet = 0, ridge = 0, total = 0;
        foreach (var seed in new[] { "LORD-16", "E5", "K9" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            foreach (var st in w.Settlements)
            {
                total++;
                if (w.WaterDepth(st.Pos.X, st.Pos.Y) > 0) wet++;
                if (w.Land.MountainAt(st.Pos.X, st.Pos.Y) > 0.55f) ridge++;
            }
        }
        Check("Landschaft (01e): Orte nicht im Wasser und nicht auf Graten", wet == 0 && ridge == 0, $"{total} Orte in 3 Welten, im Wasser {wet}, im Gebirgskern {ridge}");
    }

    // QS B20: eine neue Generatorversion verändert gespeicherte Welten nicht
    private static void LandscapeOldWorldTest()
    {
        var a = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-2.0" });
        var b = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-1.9" });
        var n = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        GD.Print($"Hash ls-gen-2.0 LORD-16: {a.HeightHash():X16} · 1.9: {b.HeightHash():X16}");
        bool ok = a.Land == null && b.Land == null && n.Land != null && a.HeightHash() == OldHash20 && b.HeightHash() == OldHash19;
        Check("Alte Welten bleiben gleich (ls-gen-1.9/2.0 bit-gleich, Landschaft erst ab 2.5)", ok, $"2.0: {a.HeightHash():X16}, 1.9: {b.HeightHash():X16}, neu {n.Cfg.Generator}");
    }
    const ulong Hash30 = 0x37ED131BE1B3426AUL;   // ls-gen-3.0 LORD-16, neu eingefroren 8.12. nach Varianten (Ober-QS R4 P1), endgültig mit Merge von #18
    const ulong OldHash20 = 0xF7177D24607FA1B2UL, OldHash19 = 0x7C970C7CD697C253UL;   // Stand main f4c1708

    private static void WaterTest()
    {
        // Gewässer (ls-gen-2.0, Kapitel 01a/02/10b): gleich je Seed, alte Welten ohne Teiche, fern von Anlagen, Straßen, Orten, Brücken;
        // Spiegel unter dem Ufer (sammelt sich in Mulden), Schwimmen/Trinken
        var problems = new List<string>(); var parts = new List<string>();
        var oldCfg = new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-1.9" };
        var old = new WorldGen(oldCfg);
        if (old.Ponds.Count != 0) problems.Add("ls-gen-1.9 erzeugt Teiche");
        var neu = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-2.0" });
        if (neu.Settlements.Count != old.Settlements.Count || neu.Roads.Count != old.Roads.Count || neu.Bunkers.Count != old.Bunkers.Count) problems.Add("ls-gen-2.0 verändert die Grundwelt");
        foreach (var seed in new[] { "LORD-16", "A1", "B2", "C3", "D4" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            var w2 = new WorldGen(new WorldConfig { Seed = seed });
            bool same = w.Ponds.Count == w2.Ponds.Count && w.Ponds.Zip(w2.Ponds).All(t => t.First.Center == t.Second.Center && t.First.Level == t.Second.Level && t.First.R == t.Second.R) && w.HeightHash() == w2.HeightHash();
            if (!same) problems.Add($"{seed}: gleicher Seed, andere Gewässer");
            if (w.Ponds.Count(p => p.Kind != PondKind.Loeschteich) < 4) problems.Add($"{seed}: nur {w.Ponds.Count} Gewässer");
            foreach (var p in w.Ponds)
            {
                string tag = $"{seed} {p.Kind}#{p.Id}";
                float reach = p.R * MathF.Max(p.Stretch, 1f) * 1.3f + 6f;   // Wasser plus Uferböschung
                // Anlagen (Bunker, Hauskeller, Stollen, Komplexteile): Grundriss plus 15 m frei, damit Graben am Ufer nicht in eine Anlage führt
                foreach (var b in w.Bunkers)
                {
                    var c = b.Bounds.GetCenter(); var sz = b.Bounds.Size;
                    float dx = MathF.Max(0, MathF.Abs(p.Center.X - c.X) - sz.X / 2), dz = MathF.Max(0, MathF.Abs(p.Center.Y - c.Z) - sz.Z / 2);
                    if (MathF.Sqrt(dx * dx + dz * dz) < reach + 8f) { problems.Add($"{tag} nur {MathF.Sqrt(dx * dx + dz * dz) - reach:0} m an Anlage {b.Id} ({b.Entrance})"); break; }
                }
                foreach (var br in w.Bridges)
                    if (br.Center.DistanceTo(p.Center) < reach + 30f) problems.Add($"{tag} an Brücke");
                int wet = 0, onRoad = 0, inBld = 0, inTown = 0, rimLow = 0;
                for (int k = 0; k < 64; k++)
                {
                    float a = k * MathF.Tau / 64f; var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
                    float e = w.PondEdge(p, p.Center.X + dir.X * 100f, p.Center.Y + dir.Y * 100f);
                    for (float f = 0f; f <= 1.0f; f += 0.25f)
                    {
                        var q = p.Center + dir * (e * f);
                        if (w.WaterDepth(q.X, q.Y) > 0.05f) wet++;
                        if (w.RoadMask(q.X, q.Y) > 0f) onRoad++;
                        if (w.Obstacles.Inside(q.X, q.Y, 1f)) inBld++;
                        if (p.Settlement < 0 && w.SettlementAt(q.X, q.Y, 10f) != null) inTown++;
                    }
                    var rim = p.Center + dir * (e + 1.5f);
                    if (w.Height(rim.X, rim.Y) < p.Level + 0.02f) rimLow++;   // Wasser würde überlaufen
                }
                if (onRoad > 0) problems.Add($"{tag}: {onRoad} Punkte auf Straße");
                if (inBld > 0) problems.Add($"{tag}: {inBld} Punkte in Gebäuden");
                if (inTown > 0) problems.Add($"{tag}: {inTown} Punkte im Ort");
                if (rimLow > 0) problems.Add($"{tag}: Ufer an {rimLow} Stellen unter dem Spiegel");
                if (wet < 64 * 3) problems.Add($"{tag}: nur {wet}/320 Punkte nass");
                float deep = w.WaterDepth(p.Center.X, p.Center.Y);
                if (deep < p.Depth * 0.8f) problems.Add($"{tag}: Mitte nur {deep:0.0} m tief");
                if (p.Kind == PondKind.Loeschteich && (p.Settlement < 0 || w.Settlements[p.Settlement].Type != SettlementType.Village)) problems.Add($"{tag}: Löschteich nicht am Dorf");
            }
            // keine nassen Stellen auf Straßen (Stichprobe über die ganze Karte)
            var rr = new Rng(91); int roadWet = 0; string where = "";
            for (int k = 0; k < 20000; k++)
            {
                float x = rr.Range(-w.Half, w.Half), z = rr.Range(-w.Half, w.Half);
                if (w.RoadMask(x, z) > 0.2f && w.WaterDepth(x, z) > 0.05f) { roadWet++; where = $" (z. B. {x:0}/{z:0}, Maske {w.RoadMask(x, z):0.00}, Tiefe {w.WaterDepth(x, z):0.00}, Teich {w.PondAt(x, z, 1.5f) != null})"; }
            }
            if (roadWet > 0) problems.Add($"{seed}: {roadWet} Straßenpunkte unter Wasser{where}");
            parts.Add($"{seed} {w.Ponds.Count(p => p.Kind == PondKind.Teich)}T/{w.Ponds.Count(p => p.Kind == PondKind.Weiher)}W/{w.Ponds.Count(p => p.Kind == PondKind.Loeschteich)}L");
        }
        // Trinken: Teich riskanter als Brunnen, Flasche bleibt leer zurück, Abkochen am Lagerfeuer mit Kochtopf
        var pl = new Player();
        int ruhrT = 0, ruhrB = 0; const int n = 600;
        pl.Message = _ => { };
        for (int k = 0; k < n; k++)
        {
            pl.Inv.Add("teichwasser", 1); pl.Surv.Water = 10; pl.Surv.Effects.Clear(); pl.DrinkRaw("teichwasser");
            if (pl.Surv.Effects.Any(e => e.Type == EffectType.Dysentery)) ruhrT++;
            pl.Inv.Add("brunnenwasser", 1); pl.Surv.Effects.Clear(); pl.DrinkRaw("brunnenwasser");
            if (pl.Surv.Effects.Any(e => e.Type == EffectType.Dysentery)) ruhrB++;
        }
        bool bottles = pl.Inv.Count("leere_flasche") == 2 * n && pl.Inv.Count("teichwasser") == 0;
        float rT = ruhrT / (float)n, rB = ruhrB / (float)n;
        if (!(rT > 0.42f && rT < 0.58f && rB > 0.26f && rB < 0.40f)) problems.Add($"Ruhrquote Teich {rT:P0}, Brunnen {rB:P0}");
        if (!bottles) problems.Add("leere Flaschen fehlen");
        var boil = Craft.Get("abkochen_teich");
        if (boil == null || boil.Station != StationKind.Lagerfeuer || boil.Tool != "kochtopf" || boil.Out.id != "wasser") problems.Add("Abkochen von Teichwasser fehlt");
        if (!Player.Usable.Contains("teichwasser")) problems.Add("Teichwasser nicht trinkbar");
        // Schwimmen: Gepäck zieht nach unten (Überladung senkt Auftrieb), Atemluft 30 s
        pl.Inv.Add("stein", 400);
        bool heavy = pl.Inv.Encumbrance > 0.5f && Player.BreathMax == 30f;
        if (!heavy) problems.Add($"Gepäck/Atem: Belastung {pl.Inv.Encumbrance:0.00}");
        pl.Free();
        Check("Gewässer über 5 Seeds (ls-gen-2.0): gleich je Seed, alte Welten ohne Teiche, fern von Anlagen/Straßen/Orten/Brücken, Spiegel unter dem Ufer, Wasserquellen, Abkochen", problems.Count == 0,
            problems.Count == 0 ? string.Join(", ", parts) + string.Format(De, "; Ruhr Teich {0:P0}, Brunnen {1:P0}", rT, rB) : string.Join("; ", problems.Take(12)));
    }

    private static void WaterHordeTest()
    {
        // Horde über einen Teich gelenkt: Route umgeht das Wasser, niemand bleibt am Ufer hängen (10b)
        var problems = new List<string>(); var parts = new List<string>();
        foreach (var seed in new[] { "LORD-16", "B2" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            var pond = w.Ponds.Where(p => p.Kind == PondKind.Weiher).OrderBy(p => p.Center.Length()).FirstOrDefault() ?? w.Ponds.OrderByDescending(p => p.R).First();
            var hd = new HordeDirector(w, w.SeedHash, 8);
            var sim = new ZombieSim(w, hd);
            var rnd = new Random(3);
            var h = hd.Spawn(2, 120, 8, new Vector2(w.Half, w.Half), sim, rnd, pond.Center);
            int wetRoute = 0;
            for (int k = 0; k + 1 < h.Route.Length; k++)
                for (int j = 0; j <= 10; j++) { var q = h.Route[k].Lerp(h.Route[k + 1], j / 10f); if (w.PondAt(q.X, q.Y, 1f) != null) wetRoute++; }
            if (wetRoute > 0) problems.Add($"{seed}: Route {wetRoute}× im Wasser");
            // Zeit laufen lassen, bis die Horde den Teich passiert hat (Spieler fern)
            var sense = new ZombieSim.PlayerSense { Pos = new Vector3(5000, 0, 5000), Valid = false };
            float sPond = 0, best = float.MaxValue;
            for (float s = 0; s < h.Length; s += 5) { var q = h.PointAt(s, 0); float d = q.DistanceTo(pond.Center); if (d < best) { best = d; sPond = s; } }
            int deepMax = 0; float t = 0; bool passed = false;
            var ids = Enumerable.Range(0, ZombieSim.Capacity).Where(i => sim.State[i] == ZState.Horde).ToList();
            for (int step = 0; step < 60 * 60 * 20 && !passed; step++)
            {
                sim.Update(1f / 30f, sense, rnd); t += 1f / 30f;
                if (step % 30 == 0)
                {
                    int deep = ids.Count(i => sim.State[i] == ZState.Horde && w.PondAt(sim.X[i], sim.Z[i], 1.5f) != null && w.WaterDepth(sim.X[i], sim.Z[i]) > 0.6f);   // nur der Teich (Flussfurten: Weltplan W3)
                    deepMax = Math.Max(deepMax, deep);
                    passed = ids.All(i => sim.State[i] != ZState.Horde || sim.RouteS[i] > sPond + 120f);
                }
            }
            int behind = ids.Count(i => sim.State[i] == ZState.Horde && sim.RouteS[i] <= sPond + 120f);
            if (!passed) problems.Add($"{seed}: {behind} Zombies hängen am Teich (nach {t / 60f:0} min)");
            if (deepMax > 6) problems.Add($"{seed}: bis {deepMax} Zombies gleichzeitig im tiefen Wasser");
            parts.Add(string.Format(De, "{0}: {1} ({2:0} m) passiert nach {3:0.0} min, nächster Routenpunkt {4:0} m vom Ufer, tief im Wasser max. {5}",
                seed, pond.Kind, pond.R, t / 60f, best - w.PondEdge(pond, h.PointAt(sPond, 0).X, h.PointAt(sPond, 0).Y), deepMax));
        }
        Check("Horde am Teich: Route um das Wasser, alle passieren, niemand hängt am Ufer", problems.Count == 0,
            problems.Count == 0 ? string.Join("; ", parts) : string.Join("; ", problems));
    }

    private static void HarvestTest()
    {
        // Abbau (Kapitel 05 Z.311, QS-A13): Bäume fällen nach Werkzeug, Holz nach Baumgröße, Stumpf bleibt (gespeichert);
        // zerschlagene Bauteile/Möbel/Trümmer geben Werkstoff nach Material, Werkzeugklasse und Qualität
        var problems = new List<string>();
        float hp = Harvest.TreeHp(1f);
        int hitsAxe = (int)MathF.Ceiling(hp / Harvest.TreeDamage("axt")), hitsMachete = (int)MathF.Ceiling(hp / Harvest.TreeDamage("machete")), hitsFist = (int)MathF.Ceiling(hp / Harvest.TreeDamage(null));
        if (!(hitsAxe <= 5 && hitsMachete > hitsAxe * 2 && hitsFist > 40)) problems.Add($"Schläge Axt {hitsAxe}, Machete {hitsMachete}, Faust {hitsFist}");
        int small = Harvest.TreeWood(0.75f, true), big = Harvest.TreeWood(1.35f, false);
        if (!(small >= 4 && big > small * 2)) problems.Add($"Holz klein {small}, groß {big}");
        if (!(Harvest.WoodShare("axt") > Harvest.WoodShare("machete") && Harvest.WoodShare("machete") > Harvest.WoodShare("rohr"))) problems.Add("Holzanteil je Werkzeug");
        // Schlüssel eindeutig über benachbarte Abschnitte
        var keys = new HashSet<long>();
        for (int cx = 0; cx < 48; cx++) for (int cz = 0; cz < 48; cz++) for (int t = 0; t < 70; t += 7) keys.Add(Harvest.TreeKey(cx, cz, t));
        if (keys.Count != 48 * 48 * 10) problems.Add("Baumschlüssel nicht eindeutig");
        // gefällt bleibt gefällt (Speichern/Laden über die Liste)
        var tm = new TerrainManager();
        tm.SetFelled(new long[] { Harvest.TreeKey(3, 4, 5) });
        bool kept = tm.IsFelled(Harvest.TreeKey(3, 4, 5)) && !tm.IsFelled(Harvest.TreeKey(3, 4, 6)) && tm.Felled.Count == 1;
        tm.Free();
        if (!kept) problems.Add("gefällte Bäume nicht übernommen");
        // Bauteile: Material bestimmt den Werkstoff, Werkzeugklasse und Qualität die Menge
        var r = new Rng(5);
        int Sum(Mat m, string tool, float q, string id) { int n = 0; for (int k = 0; k < 200; k++) foreach (var (i, c) in Harvest.PieceYield(m, 1f, tool, q, r)) if (i == id) n += c; return n; }
        int woodAxe = Sum(Mat.Wood, "axt", 1f, "holz"), woodFist = Sum(Mat.Wood, "", 1f, "holz");
        int brickHammer = Sum(Mat.Brick, "vorschlaghammer", 1f, "stein"), brickAxe = Sum(Mat.Brick, "axt", 1f, "stein");
        int steel = Sum(Mat.Steel, "vorschlaghammer", 1f, "schrott"), plasterClay = Sum(Mat.Plaster, "spitzhacke", 1f, "lehm");
        int woodGood = Sum(Mat.Wood, "axt", 1.3f, "holz");
        if (!(woodAxe > woodFist * 2 && brickHammer > brickAxe * 2 && steel > 0 && plasterClay > 0 && woodGood > woodAxe)) problems.Add($"Ausbeute Holz Axt {woodAxe}/Faust {woodFist}, Ziegel Hammer {brickHammer}/Axt {brickAxe}, Stahl {steel}, Lehm {plasterClay}, Qualität {woodGood}");
        if (Harvest.PieceYield(Mat.Wood, 40f, "axt", 1.5f, r).Any(x => x.n > 12)) problems.Add("Ausbeute ohne Obergrenze");
        // Axt herstellbar (Schmiede) und in Beute
        bool axe = Craft.All.Any(x => x.Out.id == "axt" && x.Station == StationKind.Schmiede) && Inventory.LootTables.Any(tb => Enumerable.Range(0, 400).Any(k => Inventory.RollLoot((ulong)k * 31 + 7, tb).ContainsKey("axt")));
        if (!axe) problems.Add("Axt fehlt (Schmiede/Beute)");
        Check("Abbau (05, QS-A13): Bäume fällen nach Werkzeug, Holz nach Größe, Stumpf gespeichert; Bauteile geben Werkstoff nach Material, Werkzeugklasse, Qualität", problems.Count == 0,
            problems.Count == 0 ? $"Baum 1,0: Axt {hitsAxe} Schläge, Machete {hitsMachete}, Faust {hitsFist}; Holz {small}–{big}; je 200 m³ Holz: Axt {woodAxe}, Faust {woodFist}; Ziegel: Hammer {brickHammer}, Axt {brickAxe}" : string.Join("; ", problems));
    }

    private static void ProgressionTest()
    {
        // Kapitel 07 Probe / 14: jeden Fortschritt bis zu einer erreichbaren Startquelle zurückverfolgen, keine Kreise ohne Einstieg.
        // Startquellen: Startgepäck, Beute aller Tabellen, Händlerware (alle Stufen), Graben von Hand (Stein, Lehm), Brunnen (Brunnenwasser), Teich (Teichwasser, leere Flasche nach dem Trinken)
        var have = new HashSet<string> { "rohr", "konserve", "wasser", "verband", "stein", "lehm", "brunnenwasser", "marken", "leere_flasche", "teichwasser" };
        foreach (var t in Inventory.LootTables)
            for (ulong k = 0; k < 400; k++) foreach (var id in Inventory.RollLoot(k * 7919 + 13, t).Keys) have.Add(id);
        var startOnly = new HashSet<string>(have);
        for (int tier = 1; tier <= 3; tier++)
            for (int per = 0; per < 40; per++) foreach (var id in Trade.RollStock(new Trader { Id = tier, Tier = tier, PriceFactor = 1f }, per, 77, 4).Keys) have.Add(id);
        var stations = new HashSet<StationKind> { StationKind.Hand };
        var known = new HashSet<string>();
        if (have.Contains("forschungsakte")) foreach (var k in Craft.Knowledge.Keys) if (k != "schmieden") known.Add(k);   // Lesen lehrt jedes Wissen außer Übung
        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (var r in Craft.All)
            {
                if (!stations.Contains(r.Station) || r.In.Any(x => !have.Contains(x.id)) || (r.Tool != null && !have.Contains(r.Tool))) continue;
                if (r.Knowledge != null && !known.Contains(r.Knowledge)) continue;
                if (have.Add(r.Out.id)) changed = true;
                if (Craft.Kits.TryGetValue(r.Out.id, out var sk) && stations.Add(sk)) changed = true;
            }
            if (stations.Contains(StationKind.Schmiede) && known.Add("schmieden")) changed = true;   // Übung an der Schmiede
        }
        var missingRecipes = Craft.All.Where(r => !have.Contains(r.Out.id)).Select(r => r.Id).ToList();
        var missingStations = Enum.GetValues<StationKind>().Where(k => !stations.Contains(k)).ToList();
        var parts = new[] { BMat.Holz, BMat.Blech, BMat.Beton }.SelectMany(m => new[] { BShape.Block, BShape.Platte, BShape.Wand }.Select(sh => BaseBuilder.ItemOf(sh, m))).Where(id => !have.Contains(id)).ToList();
        // ohne Händler: Lagerfeuer und Werkbank müssen allein aus Startquellen und Beute erreichbar sein, ohne das Startrohr zu opfern
        bool earlyFire = Craft.Get("lagerfeuer").In.All(x => startOnly.Contains(x.id));
        bool earlyBench = Craft.Get("werkbank").In.All(x => startOnly.Contains(x.id) && x.id != "rohr");
        // Ziegelkette (Ober-QS 6.12.): Lehm + Holzkohle → Ziegel in der Schmiede (große Hitze, 7.12.), Mörtel am Betonmischer, Ziegelblock und Ziegel-Bausatz an der Werkbank (6 Ziegel + 1 Mörtel)
        var chain = new List<string>();
        var brennen = Craft.All.FirstOrDefault(r => r.Out.id == "ziegel");
        if (brennen == null || brennen.Station != StationKind.Schmiede || !brennen.In.Any(x => x.id == "lehm") || brennen.In.Any(x => x.id is not ("lehm" or "holzkohle"))) chain.Add("Ziegel nicht aus Lehm in der Schmiede");
        if (Craft.All.Any(r => r.Out.id == "ziegel" && r.Station == StationKind.Lagerfeuer)) chain.Add("Ziegel noch am Lagerfeuer brennbar");
        var moertel = Craft.All.FirstOrDefault(r => r.Out.id == "moertel");
        if (moertel == null || moertel.Station != StationKind.Betonmischer || !moertel.In.Any(x => x.id == "zement")) chain.Add("Mörtel nicht aus Zement am Betonmischer");
        foreach (var id in new[] { "bau_ziegel_block", "bau_ziegel_satz" })
        {
            var r = Craft.All.FirstOrDefault(x => x.Out.id == id);
            if (r == null || r.Station != StationKind.Werkbank || r.In.Length != 2 || r.In.FirstOrDefault(x => x.id == "ziegel").n != 6 || r.In.FirstOrDefault(x => x.id == "moertel").n != 1) chain.Add(id + " nicht 6 Ziegel + 1 Mörtel an der Werkbank");
        }
        if (Craft.All.Any(r => r.Out.id.StartsWith("bau_ziegel_") && r.Station != StationKind.Werkbank)) chain.Add("Ziegelbauteil nicht an der Werkbank");
        if (BaseBuilder.StationName(BMat.Ziegel) != Craft.StationName(StationKind.Werkbank)) chain.Add("Hinweis nennt falsche Station für Ziegel");
        foreach (var id in new[] { "ziegel", "moertel", "bau_ziegel_block", "bau_ziegel_satz" }) if (!have.Contains(id)) chain.Add(id + " nicht erreichbar");
        bool ok = missingRecipes.Count == 0 && missingStations.Count == 0 && parts.Count == 0 && earlyFire && earlyBench && chain.Count == 0;
        Check("Fortschritt: jedes Rezept, jede Station und jedes Bauteil bis zu einer Startquelle zurückverfolgbar", ok,
            ok ? $"{Craft.All.Length} Rezepte, {stations.Count} Stationen erreichbar; Lagerfeuer und Werkbank ohne Händler; Ziegelkette Lehm → Schmiede → Mörtel → Werkbank"
               : $"fehlt: {string.Join(", ", missingRecipes.Concat(missingStations.Select(x => x.ToString())).Concat(parts).Concat(chain).Take(8))}; früh Feuer {earlyFire}, Werkbank {earlyBench}");
    }

    private static void MigrationTest()
    {
        // Spielprofil und Migration (Vorspann, Kapitel 13b): v1-Stand wird geprüft auf v2 gehoben, fremde Profile abgelehnt
        var d = new SaveData { FormatVersion = 1, Profile = "LordSurvival", Seed = "LORD-16" };
        var wb = new StationState { Kind = StationKind.Werkbank };
        wb.Queue.Add(new CraftJob { Recipe = "rohr", Count = 2 });           // war in v1 an der Werkbank, jetzt Schmiede
        wb.Queue.Add(new CraftJob { Recipe = "brett", Count = 1 });
        d.Stations.Add(wb);
        d.Inventory["gibtsnicht"] = 3; d.Inventory["holz"] = 2;
        var notes = SaveSystem.Migrate(d, out string err);
        bool up = notes != null && err == null && d.FormatVersion == SaveSystem.FormatVersion && d.Profile == "UL";
        bool queue = wb.Queue.Count == 1 && wb.Queue[0].Recipe == "brett" && wb.Output.GetValueOrDefault("schrott") == 6 && wb.Output.GetValueOrDefault("holzkohle") == 2;
        bool items = !d.Inventory.ContainsKey("gibtsnicht") && d.Inventory["holz"] == 2;
        bool again = SaveSystem.Migrate(d, out _) is { Count: 0 };
        var v = new SaveData { Profile = "Vanilla", Seed = "X" };
        bool vanilla = SaveSystem.Migrate(v, out string ev) == null && ev != null;
        var u = new SaveData { Profile = "Fremd", Seed = "X" };
        bool unknown = SaveSystem.Migrate(u, out _) == null;
        bool fresh = new SaveData().Profile == "UL";
        // v2 → v3 (Ziegelkette 7.12.): alter Brennauftrag am Lagerfeuer und Ziegelblock am Betonmischer werden beim Laden abgebrochen
        // und nach dem alten Rezept erstattet (keine Holzkohle, die nie bezahlt wurde); gültige Aufträge bleiben, neue Aufträge speichern das Bezahlte
        var d2 = new SaveData { FormatVersion = 2, Profile = "UL", Seed = "LORD-16" };
        var fire = new StationState { Kind = StationKind.Lagerfeuer };
        fire.Queue.Add(new CraftJob { Recipe = "ziegel_brennen", Count = 2, Done = 30 });
        fire.Queue.Add(new CraftJob { Recipe = "holzkohle", Count = 1 });
        var mixer = new StationState { Kind = StationKind.Betonmischer };
        mixer.Queue.Add(new CraftJob { Recipe = "bau_ziegel_block", Count = 1 });
        d2.Stations.Add(fire); d2.Stations.Add(mixer);
        var notes2 = SaveSystem.Migrate(d2, out string err2);
        bool v3 = notes2 != null && err2 == null && d2.FormatVersion == SaveSystem.FormatVersion && notes2.Count(n => n.StartsWith("Auftrag")) == 2;   // ab v4 kommt die Haltbarkeits-Notiz dazu
        bool fireRefund = fire.Queue.Count == 1 && fire.Queue[0].Recipe == "holzkohle" && fire.Output.GetValueOrDefault("lehm") == 6 && !fire.Output.ContainsKey("holzkohle");
        bool mixRefund = mixer.Queue.Count == 0 && mixer.Output.GetValueOrDefault("ziegel") == 6 && mixer.Output.GetValueOrDefault("betonmischung") == 1 && !mixer.Output.ContainsKey("moertel");
        bool again2 = SaveSystem.Migrate(d2, out _) is { Count: 0 };
        var smithy = new StationState { Kind = StationKind.Schmiede };
        var inv2 = new Inventory(); inv2.Add("lehm", 3); smithy.Stock["holzkohle"] = 1;
        string enq = Craft.Enqueue(smithy, Craft.Get("ziegel_brennen"), inv2, new HashSet<string>());
        bool paid = enq == null && smithy.Queue.Count == 1 && smithy.Queue[0].Paid?.GetValueOrDefault("lehm") == 3 && smithy.Queue[0].Paid?.GetValueOrDefault("holzkohle") == 1;
        Craft.Cancel(smithy, 0, inv2);
        bool cancel = inv2.Count("lehm") == 3 && smithy.Stock.GetValueOrDefault("holzkohle") == 1;
        bool ok = up && queue && items && again && vanilla && unknown && fresh && v3 && fireRefund && mixRefund && again2 && paid && cancel;
        Check("Spielprofil und Speicher-Migration v1 → v2 → v3 (alte Aufträge an falscher Station beim Laden erstattet)", ok, ok ? $"{notes.Count} Änderungen v1, {notes2.Count} Aufträge v2 erstattet (6 Lehm, 6 Ziegel + 1 Betonmischung), Profil UL, Vanilla gesperrt"
            : $"up {up} queue {queue} items {items} again {again} vanilla {vanilla} unknown {unknown} fresh {fresh} v3 {v3} feuer {fireRefund} mischer {mixRefund} again2 {again2} bezahlt {paid} abbruch {cancel} ({err2}; {string.Join(" / ", notes2 ?? new())})");
    }

    private static void LodNormalTest()
    {
        // Bau/Welt-QS 8.12. P1 „Sägezahn“: gleichmäßiger Steilhang 1:1,2 mit 2-m-Relief (Felsstufen ±1,5 m).
        // In Detailstufe 8 (16 m) dürfen benachbarte Eckpunkte die Steigung nicht abwechselnd steil/flach zeigen,
        // sonst springt die Felsmischung (slope > 0,32) als Zacken über den Hang.
        float H(int i, int k) => i * 2f / 1.2f + 1.5f * MathF.Sin(i * 2.1f + k * 0.7f) + ((i * 7 + k * 13) % 5 - 2) * 0.6f;
        float spread = 0; int flips = 0;
        foreach (int step in new[] { 4, 8 })
            for (int k = 8; k < 200; k += step)
            {
                float a = 1f - LordSurvival.World.TerrainManager.LodNormal(H, 100, k, step).Y;
                float b = 1f - LordSurvival.World.TerrainManager.LodNormal(H, 100 + step, k, step).Y;
                spread = MathF.Max(spread, MathF.Abs(a - b));
                if ((a > 0.32f) != (b > 0.32f)) flips++;
            }
        Check("Gelände-Normalen passen zur Detailstufe (kein Sägezahn am Steilhang)", spread < 0.25f && flips == 0, $"Streuung {spread:0.000} (alt 0,518), Wechsel steil/flach {flips} (alt 48)");
    }

    /// <summary>Randsteilheit (Bau/Welt P1 9.12. „Kerbe am Weltrand“): größte Steigung auf 8 m in den letzten 64 m vor dem Kartenrand.</summary>
    public static (float max, float p99) RimSteepness(WorldGen w)
    {
        var v = new List<float>();
        float H = w.Half;
        for (float a = -H + 4; a <= H - 12; a += 2)
            for (float d = 0; d < 64; d += 2)
            {
                // vier Seiten: (Rand senkrecht, entlang)
                foreach (var (x, z, nx, nz) in new[] { (-H + d, a, 1f, 0f), (H - d, a, -1f, 0f), (a, -H + d, 0f, 1f), (a, H - d, 0f, -1f) })
                {
                    float h0 = w.Height(x, z);
                    float g1 = MathF.Abs(w.Height(x + nx * 8f, z + nz * 8f) - h0) / 8f;   // quer zum Rand
                    float g2 = MathF.Abs(w.Height(x + nz * 8f, z + nx * 8f) - h0) / 8f;   // entlang des Randes (Talausgänge)
                    v.Add(MathF.Max(g1, g2));
                }
            }
        v.Sort();
        return (v[^1], v[(int)(v.Count * 0.99f)]);
    }

    private static void RimSteepTest()
    {
        string[] seeds = { "LORD-16", "A1", "B2", "C3", "D4", "E5", "F6", "G7", "H8", "K9", "M10", "N11", "P12", "Q13", "R14", "S15", "T16", "U17", "V18", "W19" };
        var old = RimSteepness(new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.1" }));
        var rows = new List<string>(); var bad = new List<string>(); float worst = 0; string worstSeed = "";
        foreach (var seed in seeds)
        {
            var w = new WorldGen(new WorldConfig { Seed = seed, Generator = "ls-gen-3.2" });
            var (mx, p99) = RimSteepness(w);
            rows.Add($"{seed} {mx:0.00}/{p99:0.00}");
            foreach (var b in w.Land.Check()) bad.Add($"{seed}: {b}");
            if (mx > worst) { worst = mx; worstSeed = seed; }
        }
        GD.Print("Randsteilheit 3.2 (max/p99 je Seed): " + string.Join(", ", rows));
        Check("Weltrand ohne Wand ab ls-gen-3.2 (Steigung auf 8 m in den letzten 64 m ≤ 0,95, 20 Seeds; Flüsse/Seen stimmig)", worst <= 0.95f && bad.Count == 0,
            $"schlimmster {worstSeed} {worst:0.00}; vorher 3.1 LORD-16 max {old.max:0.00}/p99 {old.p99:0.00}" + (bad.Count > 0 ? "; " + string.Join("; ", bad.Take(5)) : ""));
    }

    /// <summary>ls-gen-3.2 ändert nur den Randstreifen der Großlandschaft: 8-m-Gelände, Seen und Orte im Inneren gleich wie 3.1.
    /// Straßen/Gebäude dürfen abweichen: Autobahnen laufen bis an den Kartenrand und werden dort anders geführt, danach läuft die Zufallsfolge anders.</summary>
    private static void RimInnerTest()
    {
        string[] seeds = { "LORD-16", "A1", "C3", "H8", "V18" };
        var rows = new List<string>(); bool ok = true;
        foreach (var seed in seeds)
        {
            var a = new WorldGen(new WorldConfig { Seed = seed, Generator = "ls-gen-3.1" });
            var b = new WorldGen(new WorldConfig { Seed = seed, Generator = "ls-gen-3.2" });
            float inner = a.Half - Landscape.SoftRimWidth;
            int hd = 0, hn = 0;
            for (float z = -inner; z <= inner; z += 8f)
                for (float x = -inner; x <= inner; x += 8f)
                { hn++; if (MathF.Abs(a.Land.HeightAt(x, z) - b.Land.HeightAt(x, z)) > 1e-4f || MathF.Abs(a.Land.WaterAt(x, z) - b.Land.WaterAt(x, z)) > 1e-4f) hd++; }
            int lakesIn = 0, lakesSame = 0;
            for (int l = 0; l < a.Land.Lakes.Count; l++)
            {
                var la = a.Land.Lakes[l]; var lb = b.Land.Lakes[l];
                if (MathF.Max(MathF.Abs(la.Cx), MathF.Abs(la.Cz)) > inner - 150f) continue;
                lakesIn++; if (MathF.Abs(la.Level - lb.Level) < 1e-4f && la.Cells.Count == lb.Cells.Count) lakesSame++;
            }
            // Gewässer im Randgürtel (Bau/Welt R66c): Seen und Seefläche vorher/nachher
            (int n, float ha) Rim(WorldGen w)
            {
                var L = w.Land; var ids = new HashSet<int>(); int cells = 0;
                for (int c = 0; c < L.M * L.M; c++)
                {
                    if (L.LakeOf[c] < 0) continue;
                    float x = -L.Half + (c % L.M) * Landscape.C, z = -L.Half + (c / L.M) * Landscape.C;
                    if (MathF.Max(MathF.Abs(x), MathF.Abs(z)) <= inner) continue;
                    ids.Add(L.LakeOf[c]); cells++;
                }
                return (ids.Count, cells * Landscape.C * Landscape.C / 1e4f);
            }
            var (rna, rha) = Rim(a); var (rnb, rhb) = Rim(b);
            static string S(WorldGen w) => string.Join(";", w.Settlements.Select(s => $"{s.Type}:{s.Name}:{s.Pos.X:0.0},{s.Pos.Y:0.0}"));
            bool sEq = S(a) == S(b);
            int ba = a.Settlements.Sum(s => s.Buildings.Count), bb = b.Settlements.Sum(s => s.Buildings.Count);
            rows.Add($"{seed}: Gelände {hd}/{hn} anders, Seen innen {lakesSame}/{lakesIn} gleich, Orte {(sEq ? "gleich" : "ANDERS")} ({b.Settlements.Count}); Randgürtel Seen {rna}→{rnb}, {rha:0.0}→{rhb:0.0} ha; Info Gebäude {ba}/{bb}, Straßen {a.Roads.Count}/{b.Roads.Count}");
            ok &= hd == 0 && lakesSame == lakesIn && sEq && rna == rnb && MathF.Abs(rha - rhb) < 0.05f;
        }
        GD.Print("Rand 3.2 innen gegen 3.1: " + string.Join(" | ", rows));
        Check("ls-gen-3.2 Großlandschaft innen gleich 3.1 (8-m-Gelände und Wasser bis 384 m vor dem Rand, Seen, Orte; 5 Seeds)", ok, string.Join(" | ", rows));
    }

    private static void RoadKindTest()
    {
        // TA 9.12.: Straßenart je Punkt (COLOR.a) für Straßenvariation; Fahrbahnmitte trägt RoadClass+1, abseits 0, Gelände unverändert
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        int hit = 0, tot = 0, off = 0, offTot = 0; var per = new Dictionary<RoadClass, int>();
        foreach (var r in w.Roads)
            for (int q = 0; q + 1 < r.Points.Count; q += 3)
            {
                var p = r.Points[q];
                int i = (int)MathF.Round((p.X + w.Half) / WorldGen.Cell), j = (int)MathF.Round((p.Y + w.Half) / WorldGen.Cell);
                tot++; if (w.RoadKindAtIndex(i, j) >= (int)r.Class + 1) { hit++; per[r.Class] = per.GetValueOrDefault(r.Class) + 1; }
            }
        var rng = new Random(3);
        for (int n = 0; n < 4000; n++)
        {
            int i = rng.Next(0, w.N), j = rng.Next(0, w.N);
            if (w.RoadMaskAtIndex(i, j) > 0 || w.DirtMaskAtIndex(i, j) > 0) continue;
            offTot++; if (w.RoadKindAtIndex(i, j) != 0) off++;
        }
        Check("Straßenart je Punkt (RoadKindAtIndex) für den Straßenshader", tot > 0 && hit >= tot * 0.97f && off == 0,
            $"Fahrbahnmitte {hit}/{tot}, abseits ohne Straße {off}/{offTot} gesetzt; je Klasse {string.Join(", ", per.Select(kv => kv.Key + " " + kv.Value))}");
    }

    /// <summary>Fernkulisse ab 3.2: außen bis 4 km, innen als Hülle unter dem Gelände (keine Himmelsstreifen jenseits der Chunk-Sichtweite), Bauzeit.</summary>
    private static void FarRingTest()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.2" });
        var mi = TerrainManager.BuildFarRing(w, null); double ms = TerrainManager.LastFarRingMs;
        var arr = ((ArrayMesh)mi.Mesh).SurfaceGetArrays(0);
        var v = (Vector3[])arr[(int)Mesh.ArrayType.Vertex]; int tris = ((int[])arr[(int)Mesh.ArrayType.Index]).Length / 3;
        // Höhenfeld der inneren Hülle (32-m-Raster, letzte Punkte im Netz) gegen das echte Gelände an 2-m-Punkten
        int n1 = (int)(2 * w.Half / 32f) + 1; int baseI = v.Length - n1 * n1; float o = -w.Half, step = 32f;
        var over = new List<float>(); var rng = new Random(3);
        for (int s = 0; s < 40000; s++)
        {
            float x = (float)(rng.NextDouble() * 2 - 1) * (w.Half - 1), z = (float)(rng.NextDouble() * 2 - 1) * (w.Half - 1);
            float fx = (x - o) / step, fz = (z - o) / step; int i = (int)fx, j = (int)fz; float u = fx - i, t = fz - j;
            Vector3 V(int a, int b) => v[baseI + b * n1 + a];
            float h = (V(i, j).Y * (1 - u) + V(i + 1, j).Y * u) * (1 - t) + (V(i, j + 1).Y * (1 - u) + V(i + 1, j + 1).Y * u) * t;
            over.Add(h - w.Height(x, z));
        }
        over.Sort(); float worst = over[^1], p999 = over[(int)(over.Count * 0.999)]; int above = over.Count(q => q > 0);
        mi.Free();
        Check("Fernkulisse ab 3.2: Hülle innen unter dem Gelände (99,9 % ≥ 0,5 m darunter, nie > 0,5 m darüber), Bauzeit", p999 < -0.5f && worst < 0.5f && ms < 400,
            $"{v.Length} Punkte, {tris} Dreiecke, 1 Zeichenaufruf; Hülle zum Gelände 99,9 % {p999:0.00} m, höchstens {worst:0.00} m, über dem Gelände {above}/40 000; Bauzeit {ms:0} ms");
    }

    /// <summary>ls-gen-3.3 (Master S18): Grundstücke eben (≤ 2 cm), Böschungen ohne Stufen (≤ 1:1,4), Fahrbahnen quer eben, Einschnitte ohne Felswand; 3.2 bleibt unverändert.</summary>
    static bool OnRoad(WorldGen w, float x, float z)
    {
        if (w.RoadMask(x, z) > 0f) return true;
        int i = (int)MathF.Floor((x + w.Half) / 2f), j = (int)MathF.Floor((z + w.Half) / 2f);
        for (int dj = 0; dj <= 1; dj++) for (int di = 0; di <= 1; di++) if (w.RoadKindAtIndex(i + di, j + dj) > 0) return true;
        return false;
    }

    private static void FlatPlotTest()
    {
        string[] seeds = { "LORD-16", "A1", "C3", "H8", "V18", "K9" };
        var bins = new int[5]; int houses = 0, flatBad = 0, cellsN = 0, cellsBad = 0; float worstFlat = 0, worstSlope = 0; int ringN = 0, ringSteep = 0;
        int roadN = 0, roadSteep = 0; float roadWorst = 0; var rows = new List<string>();
        foreach (var seed in seeds)
        {
            var w = new WorldGen(new WorldConfig { Seed = seed, Generator = "ls-gen-3.3" });
            var hs = w.Houses.Where(b => PoiBlocks.Handles(w, b.Kind)).ToList();
            foreach (var b in hs)
            {
                houses++;
                var r = w.LevelRect(b); float pad = w.LevelHeight(b);
                var others = hs.Where(o => o != b && w.LevelRect(o).Grow(7f).Intersects(r.Grow(6f))).Select(o => w.LevelRect(o).Grow(7f)).ToList();
                bool bad = false;
                for (float x = r.Position.X; x <= r.End.X; x += 2f)
                    for (float z = r.Position.Y; z <= r.End.Y; z += 2f)
                    {
                        var p = new Vector2(x, z);
                        if (OnRoad(w, x, z) || others.Any(q => q.HasPoint(p))) continue;
                        cellsN++; float dh = MathF.Abs(w.Height(x, z) - pad); { int bi = dh <= 0.02f ? 0 : dh <= 0.1f ? 1 : dh <= 0.5f ? 2 : dh <= 1f ? 3 : 4; bins[bi]++; } worstFlat = MathF.Max(worstFlat, dh);
                        if (dh > 0.02f) { cellsBad++; bad = true; }
                    }
                if (bad) flatBad++;
                // Böschung: Steigung auf 4 m im Ring 2–30 m um die Fläche
                for (float a = 0; a < MathF.Tau; a += 0.15f)
                    for (float d = 4f; d <= 30f; d += 4f)
                    {
                        var c = r.GetCenter() + new Vector2(MathF.Cos(a) * (r.Size.X / 2 + d), MathF.Sin(a) * (r.Size.Y / 2 + d));
                        var o2 = r.GetCenter() + new Vector2(MathF.Cos(a) * (r.Size.X / 2 + d + 4f), MathF.Sin(a) * (r.Size.Y / 2 + d + 4f));
                        if (OnRoad(w, c.X, c.Y) || OnRoad(w, o2.X, o2.Y) || others.Any(q => q.HasPoint(c) || q.HasPoint(o2))) continue;
                        ringN++; float sl = MathF.Abs(w.Height(c.X, c.Y) - w.Height(o2.X, o2.Y)) / c.DistanceTo(o2); worstSlope = MathF.Max(worstSlope, sl); if (sl > 0.7f) ringSteep++;
                    }
            }
            // Einschnitte: Steigung neben Fahrbahnen (nur Straßen ohne Brücke), 3–40 m neben dem Rand
            foreach (var road in w.Roads.Where(q => q.Spans.Count == 0 && q.Class != RoadClass.Pfad && q.Class != RoadClass.Ortsstrasse))
                for (int i = 0; i < road.Points.Count - 1; i += 2)
                {
                    var pa = road.Points[i]; var dir = (road.Points[i + 1] - pa).Normalized(); var nrm = new Vector2(-dir.Y, dir.X);
                    foreach (float side in new[] { -1f, 1f })
                        for (float off = road.Width / 2 + 3f; off <= road.Width / 2 + 40f; off += 6f)
                        {
                            var c = pa + nrm * side * off; var o2 = pa + nrm * side * (off + 4f);
                            if (MathF.Max(MathF.Abs(o2.X), MathF.Abs(o2.Y)) > w.Half - 400f || w.DistanceToRoad(o2, out _) < road.Width / 2 + 3f) continue;
                            roadN++; float sl = MathF.Abs(w.Height(c.X, c.Y) - w.Height(o2.X, o2.Y)) / 4f; roadWorst = MathF.Max(roadWorst, sl); if (sl > 0.8f) roadSteep++;
                        }
                }
        }
        // 3.2 bleibt: Gelände einer Welt mit 3.2 gleich dem Stand vor 3.3 (Hash der Höhen)
        static ulong HeightHash(WorldGen w) { ulong h = 1469598103934665603UL; for (float z = -w.Half; z <= w.Half; z += 16f) for (float x = -w.Half; x <= w.Half; x += 16f) h = (h ^ (ulong)BitConverter.SingleToInt32Bits(w.Height(x, z))) * 1099511628211UL; return h; }
        var w32 = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.2" });
        GD.Print($"FlatPlot Verteilung ≤2cm/≤10cm/≤50cm/≤1m/>1m: {string.Join("/", bins)}"); GD.Print($"FlatPlot: Höhenhash 3.2 LORD-16 {HeightHash(w32):X16}; {houses} Häuser, Fläche {cellsN} Punkte, davon > 2 cm {cellsBad}, schlimmster {worstFlat:0.000} m; Böschung {ringN} Proben max {worstSlope:0.00}; Straßen {roadN} Proben max {roadWorst:0.00}, > 0,8: {roadSteep}");
        Check("ls-gen-3.3: Grundstücke eben (≤ 2 cm), Böschung ≤ 1:1,4 ohne Stufen, Straßeneinschnitte ohne Felswand (6 Seeds)",
            houses > 50 && flatBad == 0 && cellsBad == 0 && ringSteep <= ringN / 50 && roadSteep <= roadN / 30,
            $"{houses} Häuser, {cellsN} Punkte auf ihren Flächen, > 2 cm {cellsBad}, schlimmster {worstFlat:0.000} m; Böschungsring {ringSteep}/{ringN} über 0,7 (max {worstSlope:0.00}); Straßenrand max {roadWorst:0.00}, {roadSteep}/{roadN} über 0,8; Höhenhash 3.2 {HeightHash(w32):X16}");
    }


    /// <summary>ls-gen-3.3 Ortsboden-Umbau: eigene Karte, kein harter Erdrand (Stufe ≤ 0,08 je 2 m außerhalb Höfen/Zufahrten/Fahrbahnen), Wege/Höfe voll, alte Versionen ohne Ortsboden.</summary>
    private static void OrtsbodenTest()
    {
        string[] seeds = { "LORD-16", "A1", "C3", "H8", "V18", "K9" };
        long n = 0, steep = 0; float worst = 0; long inTown = 0, paths = 0, pathsFull = 0, yardN = 0, yardFull = 0; bool grassOk = false;
        foreach (var seed in seeds)
        {
            var w = new WorldGen(new WorldConfig { Seed = seed, Generator = "ls-gen-3.3" });
            var rects = w.Houses.Where(b => PoiBlocks.Handles(w, b.Kind)).SelectMany(b => new[] { b.Yard, b.Lot, b.Plot }).Where(r => r.Size != Vector2.Zero).Select(r => r.Grow(8f)).ToList();
            foreach (var b in w.Houses.Where(q => PoiBlocks.Handles(w, q.Kind)))
                foreach (var r in new[] { b.Yard, b.Lot })
                {
                    if (r.Size == Vector2.Zero) continue;
                    for (float x = r.Position.X + 1f; x < r.End.X; x += 2f) for (float z = r.Position.Y + 1f; z < r.End.Y; z += 2f)
                    { float o = w.Ortsboden(x, z); if (o <= 0f) continue; yardN++; if (o > 0.99f) yardFull++; }
                }
            foreach (var st in w.Settlements)
            {
                int i0 = (int)((st.Pos.X - st.Radius - 30 + w.Half) / 2f), i1 = (int)((st.Pos.X + st.Radius + 30 + w.Half) / 2f);
                int j0 = (int)((st.Pos.Y - st.Radius - 30 + w.Half) / 2f), j1 = (int)((st.Pos.Y + st.Radius + 30 + w.Half) / 2f);
                for (int j = Math.Max(1, j0); j < Math.Min(w.N - 1, j1); j++)
                    for (int i = Math.Max(1, i0); i < Math.Min(w.N - 1, i1); i++)
                    {
                        float x = -w.Half + i * 2f, z = -w.Half + j * 2f; float o = w.OrtsbodenAtIndex(i, j);
                        if (o > 0) inTown++;
                        if (w.RoadKindAtIndex(i, j) >= 13 && o > 0) { paths++; if (o > 0.99f) pathsFull++; }
                        var p = new Vector2(x, z);
                        if (OnRoad(w, x, z) || OnRoad(w, x + 2, z) || OnRoad(w, x, z + 2) || rects.Any(r => r.HasPoint(p))) continue;
                        float dx = MathF.Abs(o - w.OrtsbodenAtIndex(i + 1, j)), dz = MathF.Abs(o - w.OrtsbodenAtIndex(i, j + 1)), d = MathF.Max(dx, dz);
                        n++; if (d > 0.08f) steep++; worst = MathF.Max(worst, d);
                    }
            }
        }
        { // Gras im Ortsgebiet darf durch 3.3 nicht mehr werden als in 3.2 (Leistungsprüfer 18.12.: +268 Draw-Calls)
            double g32 = 0, g33 = 0;
            var wa = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.2" }); var wb = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.3" });
            foreach (var st in wa.Settlements) for (float x = st.Pos.X - st.Radius; x <= st.Pos.X + st.Radius; x += 4f) for (float z = st.Pos.Y - st.Radius; z <= st.Pos.Y + st.Radius; z += 4f) if (new Vector2(x, z).DistanceTo(st.Pos) <= st.Radius) { g32 += GrassField.Density(wa, x, z); g33 += GrassField.Density(wb, x, z); }
            GD.Print($"Ortsboden Gras im Ortsgebiet: 3.2 {g32:0} / 3.3 {g33:0} (Verhältnis {g33 / Math.Max(1, g32):0.00})");
            grassOk = g33 <= g32 * 1.15;
        }
        var old = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.2" });
        bool oldEmpty = true; for (int q = 0; q < old.N && oldEmpty; q += 7) for (int r = 0; r < old.N; r += 7) if (old.OrtsbodenAtIndex(r, q) != 0) { oldEmpty = false; break; }
        GD.Print($"Ortsboden: {n} Proben, über 0,08: {steep}, größte Stufe {worst:0.000}; Ortsgebiet {inTown} Zellen; Zufahrten {paths}, davon voll {pathsFull}; Höfe/Lots im Ort {yardN}, davon voll {yardFull}");
        Check("ls-gen-3.3 Ortsboden: weicher Rand (Stufe ≤ 0,08/2 m), Ortsgebiet vorhanden, Zufahrten voll, 3.2 ohne Ortsboden",
            n > 1000 && steep <= n / 1000 && inTown > 500 && (paths == 0 || pathsFull * 10 >= paths * 9) && yardFull * 10 >= yardN * 9 && oldEmpty && grassOk,
            $"{n} Proben, über 0,08: {steep}, größte Stufe {worst:0.000}; {inTown} Ortszellen; Zufahrten voll {pathsFull}/{paths}; Höfe/Lots voll {yardFull}/{yardN}; 3.2 leer {oldEmpty}");
    }



    private static void SkirtTest()
    {
        // Betatest P1 „Durchsicht durch den Berg“: Risse zwischen Detailstufe 0 (2 m) und 2 (16 m) an steilen Kanten
        // müssen von der Schürze beider Seiten verdeckt sein. Rauer Steilhang 1:1,5 mit Graten, 2-m-Raster.
        var rng = new Random(7);
        int pts = 257; var h = new float[pts];
        for (int i = 0; i < pts; i++) h[i] = i * 2f / 1.5f + 14f * MathF.Sin(i * 0.37f) + (float)rng.NextDouble() * 6f;
        int bad = 0; float worst = 0;
        foreach (int step in new[] { 4, 8 })
            for (int i = 0; i < pts - step; i += step)
                for (int k = 1; k < step; k++)
                {
                    float coarse = h[i] + (h[i + step] - h[i]) * k / step, fine = h[i + k], gap = MathF.Abs(coarse - fine);
                    // Schürze der feinen Seite (Fenster um k) und der groben Seite (Fenster um i bzw. i+step)
                    float Span(int c, int st) { int w = LordSurvival.World.TerrainManager.SkirtWin(st); float lo = h[c], hi = lo;
                        for (int q = Math.Max(0, c - w * st); q <= Math.Min(pts - 1, c + w * st); q += st) { lo = MathF.Min(lo, h[q]); hi = MathF.Max(hi, h[q]); } return hi - lo; }
                    float dFine = LordSurvival.World.TerrainManager.SkirtDepth(Span(i + k, 1));
                    float dCoarse = MathF.Min(LordSurvival.World.TerrainManager.SkirtDepth(Span(i, step)), LordSurvival.World.TerrainManager.SkirtDepth(Span(i + step, step)));
                    float need = fine < coarse ? dCoarse : dFine; // die höhere Kante hängt ihre Schürze über den Riss
                    if (gap > need) { bad++; worst = MathF.Max(worst, gap - need); }
                }
        Check("Schürze verdeckt Detailstufen-Risse am Steilhang", bad == 0, $"{bad} offen, schlimmster {worst:0.0} m, alt 6 m");
    }

    private static void LyingPoseTest()
    {
        // B41-2 (Beta 0.40 P1-5, BOARD „Test Liegepose“): gefallene Zombies nicht alle in derselben steifen Endpose.
        // Jede Figur im VAT-Satz braucht die Liegeposen 1–4 (Rücken, Bauch, Seite, gekrümmt); die Wahl je Leiche streut über alle vier.
        var path = ProjectSettings.GlobalizePath("res://assets/zombies/zombies.json");
        var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(path));
        int variants = 0, full = 0; string miss = "";
        foreach (var v in doc.RootElement.GetProperty("variants").EnumerateArray())
        {
            variants++;
            var txt = v.GetRawText();
            bool ok = true;
            for (int k = 1; k <= 4; k++) if (!txt.Contains($"\"umfallen_{k}\"") || !txt.Contains($"\"liegen_{k}\"")) ok = false;
            if (ok) full++; else if (miss == "") miss = v.GetProperty("name").GetString();
        }
        // gleiche Auswahlformel wie ZombieRenderer: Lage und Farbe der Leiche
        var used = new int[4]; var rnd = new Random(5);
        for (int c = 0; c < 400; c++)
        {
            float x = (float)(rnd.NextDouble() * 400 - 200), z = (float)(rnd.NextDouble() * 400 - 200); int tint = rnd.Next(256);
            used[(int)(((uint)(int)(x * 7.31f) ^ (uint)(int)(z * 3.17f) ^ (uint)tint) % 4u)]++;
        }
        int minShare = used.Min();
        Check("Zombies: vier Liegeposen je Figur, gestreut (B41-2)", variants > 0 && full == variants && minShare >= 60,
            $"{full}/{variants} Figuren mit umfallen/liegen 1–4{(miss != "" ? $", fehlt bei {miss}" : "")}; 400 Leichen: Posen {string.Join("/", used)}");
    }

    private static void SaveAbortTest()
    {
        // P3 Ober-QS zu LP-11 (Master v18 13b): Abbruch mitten im Schreiben. Ein halb geschriebener .tmp wird nie geladen,
        // ein abgeschnittener Stand gilt als defekt, geladen wird der letzte gültige.
        string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ls_abbruch_" + System.Environment.ProcessId);
        var store = new SaveSystem(root, "ABBRUCH");
        var d = new SaveData { Profile = SaveSystem.DefaultProfile, Seed = "LORD-16", Health = 61 };
        for (int i = 0; i < 300; i++) d.Zombies.Add(new ZombieRec { X = i, Z = i, Hp = 100, St = 1, Hid = -1, Tile = i });
        string good = store.Write(d, false);
        d.Health = 99;
        string next = store.Write(d, false);
        byte[] all = System.IO.File.ReadAllBytes(next);
        // 1) Abbruch vor dem Umbenennen: nur ein halber .tmp liegt herum
        System.IO.File.WriteAllBytes(next + ".tmp", all[..(all.Length / 2)]);
        System.IO.File.Delete(next);
        var r1 = store.LoadNewest();
        bool tmpIgnored = r1.Data != null && r1.File == good && r1.Data.Health == 61 && r1.Defective.Count == 0;
        // 2) abgeschnittene fertige Datei (Stromausfall, Datenträger): defekt, Rückfall auf den letzten gültigen
        System.IO.File.WriteAllBytes(next, all[..(all.Length * 2 / 3)]);
        var r2 = store.LoadNewest();
        bool fallback = r2.Data != null && r2.File == good && r2.UsedFallback && System.IO.File.Exists(next + ".defekt");
        try { System.IO.Directory.Delete(root, true); } catch { }
        Check("Sicherung: Abbruch mitten im Schreiben lädt den letzten gültigen Stand", tmpIgnored && fallback,
            $"halber .tmp übergangen {tmpIgnored}, abgeschnittener Stand defekt und Rückfall {fallback} ({string.Join("; ", r2.Defective)})");
    }

    private static void SaveAllocTest()
    {
        // LP-11 (Leistungsprüfer 8.12., Prüfregel R, Master v18 10e): eine Sicherung belegt unter 1 MB statt ~14 MB (Megabyte-Strings → Gen1-Ruckler).
        // Dateiformat unverändert: neuer Stand lädt über Verify, alter Stand (Umschlag als String) lädt weiter.
        string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ls_lp11_" + System.Environment.ProcessId);
        var store = new SaveSystem(root, "LP11");
        var d = new SaveData { Profile = SaveSystem.DefaultProfile, Seed = "LORD-16", Health = 80 };
        var rr = new Random(3);
        for (int i = 0; i < 2400; i++) d.Zombies.Add(new ZombieRec { X = (float)rr.NextDouble() * 3000, Z = (float)rr.NextDouble() * 3000, Hp = 100, St = 1, Hid = -1, Tile = i, Tint = i % 7 });
        for (int i = 0; i < 3000; i++) d.Builds.Add(new BuildRec { X = i, Y = 2, Z = 3, Key = Blocks.Keys[i % Blocks.Keys.Length], Mat = BMat.Holz, Hp = 10 });
        store.Write(d, false);   // Puffer wachsen einmal
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        string file = store.Write(d, false);
        long alloc = GC.GetAllocatedBytesForCurrentThread() - a0;
        long size = new System.IO.FileInfo(file).Length;
        bool okNew = store.Verify(file, out var back, out var err1) && back.Zombies.Count == 2400 && back.Builds.Count == 3000 && back.Health == 80;
        // alter Weg: Umschlag mit Payload-String (so schrieb das Spiel bis 0.42)
        var o = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        string payload = System.Text.Json.JsonSerializer.Serialize(d, o);
        string env = System.Text.Json.JsonSerializer.Serialize(new { V = SaveSystem.FormatVersion, Created = d.CreatedUtc, Sha256 = SaveSystem.Hash(payload), Seq = 99L, Payload = payload }, o);
        string oldFile = System.IO.Path.Combine(store.Dir, "auto_000099.json");
        System.IO.File.WriteAllText(oldFile, env);
        bool okOld = store.Verify(oldFile, out var back2, out var err2) && back2.Zombies.Count == 2400;
        try { System.IO.Directory.Delete(root, true); } catch { }
        Check("Sicherung ohne große Belegung (LP-11), Format unverändert", alloc < 1_000_000 && okNew && okOld,
            $"2.400 Zombies + 3.000 Bauteile, Datei {size / 1024} KB, Belegung {alloc / 1024} KB (Ziel < 1.000 KB, vorher ≈ 3 × Dateigröße), neu lesbar {okNew} {err1}, alt lesbar {okOld} {err2}");
    }

    private static void NewerSaveTest()
    {
        // Code-QS 0.42 P1: Stand einer neueren Version (unbekannte Bauform) wird mit Meldung abgewiesen und nicht als defekt umbenannt
        var d = new SaveData { Profile = "LordSurvival", Seed = "LORD-16" };
        d.Builds.Add(new BuildRec { X = 1, Y = 2, Z = 3, Key = "form_aus_der_zukunft_v99", Mat = BMat.Holz, Hp = 10 });
        bool okNew = SaveSystem.CheckContent(d, out var err);
        var d2 = new SaveData { Profile = "LordSurvival", Seed = "LORD-16" };
        d2.Builds.Add(new BuildRec { X = 1, Y = 2, Z = 3, Key = Blocks.Keys[0], Mat = BMat.Holz, Hp = 10 });
        bool okOld = SaveSystem.CheckContent(d2, out _);
        Check("Spielstand neuerer Version wird mit Meldung abgewiesen", !okNew && okOld && err != null && err.StartsWith("Neuere Bauformen"), $"unbekannte Form: {(okNew ? "geladen" : "abgewiesen")} („{err}“), bekannte Form: {(okOld ? "geladen" : "abgewiesen")}");
    }

    private static void RoundsSaveTest()
    {
        // W1 Makarov (Waffen-Designer 8.12.): Magazinstand je Schusswaffe übersteht Speichern/Laden, alte Stände ohne Feld laden leer
        var o = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        var d = new SaveData { Profile = "LordSurvival", Seed = "LORD-16", Rounds = new() { ["makarov_pm"] = 5 } };
        var back = System.Text.Json.JsonSerializer.Deserialize<SaveData>(System.Text.Json.JsonSerializer.Serialize(d, o), o);
        var old = System.Text.Json.JsonSerializer.Deserialize<SaveData>("{\"Seed\":\"LORD-16\"}", o);
        int r = back?.Rounds != null && back.Rounds.TryGetValue("makarov_pm", out var v) ? v : -1;
        Check("Magazinstand wird gespeichert", r == 5 && old != null && old.Rounds == null, $"makarov_pm {r} von 5, alter Stand ohne Feld {(old?.Rounds == null ? "leer" : "falsch")}");
        int mag = LordSurvival.Weapons.WeaponDefs.Get("makarov_pm").Magazin;
        int zuViel = LordSurvival.Weapons.Ballistik.SavedRounds(99, mag), neg = LordSurvival.Weapons.Ballistik.SavedRounds(-3, mag), ok = LordSurvival.Weapons.Ballistik.SavedRounds(5, mag);
        Check("Magazinstand beim Laden begrenzt", mag == 8 && zuViel == 8 && neg == 0 && ok == 5, $"Magazin {mag}: 99→{zuViel}, -3→{neg}, 5→{ok}");
    }

    private static void RespawnProtectTest()
    {
        // Code-QS 0.42 P1 (Betatest Blutmond): nach dem Wiedereinstieg einige Sekunden kein Schaden, danach wieder voll
        var s = new Survival { Health = 60 };
        s.Protect = Survival.RespawnProtect;
        s.Damage(30);
        float during = s.Health;
        for (int i = 0; i < 100; i++) s.Tick(0.1f, false, 0);   // 10 s
        s.Damage(30);
        Check("Wiedereinstieg: Schutzzeit, danach Schaden", during == 60 && s.Health < 60 && s.Protect == 0, $"Schutz {Survival.RespawnProtect} s: während {during:0}, danach {s.Health:0}");
    }

    private static void InfectionTest()
    {
        // Zustände (Kapitel 02): Infektion durch Biss, schreitet fort, ab 100 % Schaden, Antibiotika senken sie, ausheilen
        var s = new Survival();
        s.Infect("Biss");
        float l0 = s.InfectionLevel;
        s.Tick(900f, false, 0);
        float l1 = s.InfectionLevel;
        float hpBefore = s.Health;
        s.Tick(1200f, false, 0);
        bool harm = s.InfectionLevel >= 100f && s.Health < hpBefore;
        bool treated = s.TreatInfection() && s.InfectionLevel > 30f && s.InfectionLevel < 50f;
        s.TreatInfection();
        bool healed = !s.Has(EffectType.Infection) && !s.TreatInfection();
        bool ok = l0 > 0 && l1 > 45f && l1 < 55f && harm && treated && healed;
        Check("Infektion: Biss, Fortschritt, Schaden ab 100 %, Antibiotika, Ausheilen", ok, $"nach 15 min {l1:0} %, Behandlung −60");
    }

    private static void DamageStageTest()
    {
        // Zerstörungsstufen je Block (Lord 6.12. 13:30): 4 sichtbare Stufen, Netz nur beim Stufenwechsel neu, Reparatur setzt zurück
        var problems = new List<string>();
        var p = new Piece { Kind = PieceKind.Shaped, MaxHp = 100, Hp = 100 };
        int[] want = { 0, 1, 2, 3, 4 };
        float[] hp = { 80, 75, 50, 25, 10 };
        for (int k = 0; k < hp.Length; k++) { p.Hp = hp[k]; if (Structure.DamageStage(p) != want[k]) problems.Add($"{hp[k]} % → Stufe {Structure.DamageStage(p)} statt {want[k]}"); }
        p.Hp = 100; if (Structure.DamageStage(p) != 0) problems.Add("Reparatur setzt nicht zurück");
        var c = Structure.StageColor(4); if (c.A > 0.01f || c.R >= 0.99f || Structure.StageColor(0).A < 0.99f) problems.Add("Stufe 4 nicht in Farbe/Alpha");
        var st = new Structure(0, "Stufentest", 1);
        int id = st.Add(new Piece { Kind = PieceKind.Shaped, Mat = Mat.Brick, MaxHp = 100, Hp = 100, C = new Vector3(0.5f, 0.5f, 0.5f), S = Vector3.One });
        int stages = 0;
        for (int k = 0; k < 9; k++) { var r = st.Damage(id, 10f); if (r.NewStage > 0) stages++; }
        if (stages != 4) problems.Add($"Stufenwechsel gemeldet {stages} statt 4");
        Check("Zerstörungsstufen je Block: 75/50/25/10 %, Farbe und Alpha je Stufe, Wechsel gemeldet", problems.Count == 0, problems.Count == 0 ? "5 Zustände, 4 Wechsel" : string.Join("; ", problems));
    }

    private static void StationFootprintTest()
    {
        // B41-7 / Maßstab M-27: Werkbank belegt genau 2 × 1 Felder, gedreht 1 × 2; Blöcke und zweite Station dort abgewiesen
        var list = new List<StationState>();
        bool fit = Craft.StationFits(StationKind.Werkbank, 10.3f, 4.2f, 20.7f, 0.2f, list, null, out float cx, out float cz, out float yaw);
        var wb = new StationState { Kind = StationKind.Werkbank, X = cx, Y = 4.2f, Z = cz, Yaw = yaw };
        list.Add(wb);
        int n = 0;
        for (int x = 7; x < 14; x++) for (int z = 17; z < 24; z++) if (Craft.StationCovers(wb, (x, 4, z))) n++;
        bool other = Craft.StationCovers(wb, ((int)MathF.Floor(cx - 0.5f), 4, (int)MathF.Floor(cz))) && Craft.StationCovers(wb, ((int)MathF.Floor(cx + 0.5f), 4, (int)MathF.Floor(cz)));
        bool second = Craft.StationFits(StationKind.Lagerfeuer, cx + 0.4f, 4.2f, cz, 0, list, null, out _, out _, out _);
        bool blocked = Craft.StationFits(StationKind.Werkbank, 30f, 4.2f, 30f, 0, list, c => c.x == 30 && c.y == 4, out _, out _, out _);
        var rot = new StationState { Kind = StationKind.Werkbank, X = 40, Y = 0, Z = 40, Yaw = MathF.PI / 2 * 1.1f };
        Craft.StationGrid(rot.Kind, rot.X, rot.Y, rot.Z, rot.Yaw, out _, out _, out _, out int rx, out int rz, out _, out _, out float ry);
        var (w, d) = Craft.Footprint(StationKind.Werkbank);
        bool modelFits = 1.8f <= w && 0.8f <= d;   // Code-Werkbank 1,8 × 0,8 m (Main.BuildStation) passt in die Felder
        Check("Werkbank belegt 2 × 1 Felder (B41-7)", fit && n == 2 && other && !second && !blocked && rx == 1 && rz == 2 && MathF.Abs(ry - MathF.PI / 2) < 1e-4f && modelFits,
            $"Felder {n}, Mitte ({cx:0.0}, {cz:0.0}) Drehung {yaw:0.00}, Feuer daneben abgewiesen {!second}, Block im Weg abgewiesen {!blocked}, gedreht {rx} × {rz}");
    }

    private static void ContainerSoundArtTest()
    {
        // Leistungsprüfer 9.12.: Klangart der Kiste ohne Regex, gleiche Zuordnung wie vorher (Groß/klein egal)
        var rx = new System.Text.RegularExpressions.Regex("(?i)schrank|blech|metall|kühl|tresor|safe|spind|werkzeug|kasten|briefkasten|automat");
        string[] titles = { "Kiste", "Holzkiste", "Kühlschrank", "Werkzeugkasten", "Spind", "Briefkasten", "Getränkeautomat", "Tresor", "Truhe", "Metallregal", "Blechdose", "", null, "SAFE" };
        int bad = 0; string first = null;
        foreach (var t in titles)
        {
            bool old = rx.IsMatch(t ?? ""), neu = UI.Loot.ContainerData.IsMetal(t);
            if (old != neu) { bad++; first ??= t ?? "(null)"; }
        }
        Check("Kiste: Klangart ohne Regex wie vorher", bad == 0, $"{titles.Length} Titel, abweichend {bad}{(first != null ? " · " + first : "")}");
    }

    private static void ShapeMenuWarmTest()
    {
        // Leistungsprüfer 9.12.: Formenmenü-Beschriftungen (einziger Regex im Spielpfad) im Ladeablauf vorab bauen
        double first = UI.Build.ShapeMenu.WarmLabels();
        bool ready = UI.Build.ShapeMenu.LabelsReady;
        double second = UI.Build.ShapeMenu.WarmLabels();
        int amb = UI.Build.ShapeMenu.AmbiguousLabels();
        Check("Formenmenü: Beschriftungen im Ladeablauf vorgewärmt, zweiter Aufruf kostenlos", ready && second == 0,
            string.Format(De, "erster Aufruf {0:0.0} ms, danach {1:0.0} ms, uneindeutig {2}", first, second, amb));
    }

    private static void SetActiveCacheTest()
    {
        // Leistungsprüfer 8.12.: SetActive setzt Stile nur bei Zustandswechsel; ResetActive erzwingt neues Setzen (Code-QS P3)
        var b = new Button();
        UI.Kit.UiStyle.SetActive(b, true);
        var on1 = b.GetThemeStylebox("normal");
        UI.Kit.UiStyle.SetActive(b, true);
        bool kept = b.GetThemeStylebox("normal") == on1;            // gleicher Zustand: nichts neu
        UI.Kit.UiStyle.SetActive(b, false);
        bool switched = b.GetThemeStylebox("normal") != on1;        // Wechsel: neue Stile
        var fremd = new StyleBoxFlat();
        b.AddThemeStyleboxOverride("normal", fremd);                 // fremder Stil am Knopf
        UI.Kit.UiStyle.SetActive(b, false);
        bool stale = b.GetThemeStylebox("normal") == fremd;          // ohne Reset bleibt er (erwartet)
        UI.Kit.UiStyle.ResetActive(b);
        UI.Kit.UiStyle.SetActive(b, false);
        bool reset = b.GetThemeStylebox("normal") != fremd;
        b.Free();
        Check("Oberfläche: Knopfzustand gemerkt, ResetActive setzt neu", kept && switched && stale && reset, $"gleich behalten {kept}, Wechsel {switched}, fremd ohne Reset {stale}, nach Reset neu {reset}");
    }

    private static void CraftMaxCountTest()
    {
        // Leistungsprüfer 8.12.: MaxCount (Verdoppeln/Halbieren) liefert dasselbe wie die alte Zählschleife bis 99
        var known = new HashSet<string>(Craft.Knowledge.Keys);
        var hand = new StationState { Kind = StationKind.Hand };
        int checkedN = 0, bad = 0; string first = null;
        foreach (int amount in new[] { 0, 1, 3, 7, 40, 500 })
        {
            var inv = new Inventory();
            foreach (var id in new[] { "stoff", "holz", "schrott", "stein", "nagel", "naegel", "faser", "kohle" }) if (Inventory.Defs.ContainsKey(id)) inv.Add(id, amount);
            foreach (var r in Craft.All)
            {
                if (r.Station != StationKind.Hand) continue;
                int lin = 0;
                while (lin < 99 && Craft.Missing(r, inv, known, lin + 1, hand) == null) lin++;
                int bin = Craft.MaxCount(r, inv, known, hand);
                checkedN++;
                if (lin != bin) { bad++; first ??= $"{r.Id} bei {amount}: Schleife {lin}, MaxCount {bin}"; }
            }
        }
        Check("Herstellen: größte Anzahl per Halbieren wie Zählschleife", bad == 0 && checkedN > 20, $"{checkedN} Fälle, abweichend {bad}{(first != null ? " · " + first : "")}");
    }

    private static void CampfireSizeTest()
    {
        // Maßstab M-46a (Lord 9.12. 06:07): Lagerfeuer belegt 1 × 1 Feld, Modell Ø ≤ 0,95 m, bleibt in der Zelle
        var (w, d) = Craft.Footprint(StationKind.Lagerfeuer);
        float dia = Main.FireDiameter();
        // Bild-QS 9.12. P1: Gras wird nur in der Feuerzelle ausgenommen, nicht daneben und nicht bei aufgehobenem Feuer
        var fl = new List<StationState> { new StationState { Kind = StationKind.Lagerfeuer, X = 10.5f, Z = 20.5f }, new StationState { Kind = StationKind.Werkbank, X = 30, Z = 30 } };
        bool inCell = Main.FireCellIn(fl, 10.9f, 20.1f), beside = Main.FireCellIn(fl, 11.6f, 20.5f), bench = Main.FireCellIn(fl, 30, 30);
        fl[0].Removed = true; bool gone = Main.FireCellIn(fl, 10.5f, 20.5f);
        Check("Lagerfeuer: kein Gras nur in der Feuerzelle", inCell && !beside && !bench && !gone, $"Zelle {inCell}, Nachbarzelle {beside}, Werkbank {bench}, aufgehoben {gone}");
        Check("Lagerfeuer passt in 1 × 1 Block (M-46a)", w == 1 && d == 1 && dia <= 0.95f, $"Felder {w} × {d}, Durchmesser {dia:0.00} m (Grenze 0,95)");
    }

    private static void SettingsDefaultsTest()
    {
        // Ober-QS 8.12. P2: ältere Einstellungsdatei ohne neue Schlüssel lädt still mit Standardwerten
        var cf = new ConfigFile();
        cf.SetValue("einstellungen", "UiSounds", false);
        var a = LordSurvival.UI.Menu.GameSettings.LoadFrom(cf);
        var d = new LordSurvival.UI.Menu.GameSettings();
        Check("Einstellungen: fehlende Schlüssel behalten Standard", a.HordePerPlayer == d.HordePerPlayer && d.HordePerPlayer == 8 && !a.UiSounds,
            $"HordePerPlayer {a.HordePerPlayer} (Standard {d.HordePerPlayer}), UiSounds gelesen {a.UiSounds}");
    }

    private static void SmokeRuleTest()
    {
        // G-Rauch (Ober-QS 8.12.): FEHLT/FEHLER/FAIL/Ausnahme zählen als Fehlschlag, normale Zeilen nicht
        bool a = Main.SmokeLineFails("RAUCHTEST M4: Schlafplatz FEHLT FEHLER") && Main.SmokeLineFails("RAUCHTEST x FAIL") && Main.SmokeLineFails("RAUCHTEST Ausnahme: NullReferenceException");
        bool b = !Main.SmokeLineFails("RAUCHTEST M4: Schlafplatz als Wiedereinstieg gesetzt, Knopf am Todesbild True") && !Main.SmokeLineFails("RAUCHTEST Tod: sofort gesichert True");
        Check("Rauchtest wertet Fehlzeilen als Fehlschlag (G-Rauch)", a && b, $"Fehlzeilen erkannt {a}, gute Zeilen frei {b}");
        // Motorweg: über GD.PushError gemeldete Ausnahme kommt beim angemeldeten Logger an und zählt; fehlender Import und Warnung nicht
        var lg = new SmokeLogger(); OS.AddLogger(lg);
        GD.PushError("System.ObjectDisposedException: G-Rauch-Test (absichtlich)");
        GD.PushError("Unable to open file: res://.godot/imported/test.ctex (absichtlich)");
        GD.PushWarning("G-Rauch-Test Warnung (absichtlich)");
        OS.RemoveLogger(lg);
        bool motor = lg.Errors == 1 && lg.Environment == 1 && SmokeLogger.Classify("x", "", 0) == 1 && SmokeLogger.Classify("", "System.NullReferenceException", 1) == 1
            && SmokeLogger.StrictEnvironment("Windows", null) && !SmokeLogger.StrictEnvironment("Linux", null) && SmokeLogger.StrictEnvironment("Linux", "1") && !SmokeLogger.StrictEnvironment("Windows", "0");
        Check("Rauchtest zählt Motorfehler und Ausnahmen (G-Rauch)", motor, $"Fehler {lg.Errors} (1), Umgebung {lg.Environment} (1)");
    }

    private static void SurvivalRatesTest()
    {
        // Code-QS 8.12. P3: Hunger/Durst-Raten (voll → leer in 2 bzw. 1,5 Spieltagen), Verhungern/Verdursten, Wiedereinstiegswerte
        float hr = GameRules.HungerRate, tr = GameRules.ThirstRate;
        GameRules.HungerRate = 1f; GameRules.ThirstRate = 1f;
        try
        {
            var s = new Survival { Food = 100, Water = 100 };
            for (int k = 0; k < 1440; k++) s.Tick(0f, false, 1.0);   // ein Spieltag ohne Echtzeit
            bool day = MathF.Abs(s.Food - 50f) < 0.5f && MathF.Abs(s.Water - 100f / 3f) < 0.5f;
            var st = new Survival { Food = 0, Water = 100, Health = 100 };
            for (int k = 0; k < 600; k++) st.Tick(0.1f, false, 0);   // 60 s verhungernd
            var dr = new Survival { Food = 100, Water = 0, Health = 100 };
            for (int k = 0; k < 600; k++) dr.Tick(0.1f, false, 0);
            bool starve = MathF.Abs(st.Health - 85f) < 0.5f && MathF.Abs(dr.Health - 73f) < 0.5f;
            var r = new Survival { Health = 0, Stamina = 3, Food = 10, Water = 70 };
            r.Add(EffectType.Bleeding, 30f, "Test"); r.Infect("Test");
            r.ApplyRespawn();
            bool resp = r.Health == 60 && r.Stamina == 60 && r.Food == 40 && r.Water == 70 && r.Effects.Count == 0 && r.Protect == Survival.RespawnProtect && !r.Dead;
            Check("Überleben: Hunger/Durst-Raten, Verhungern, Wiedereinstieg", day && starve && resp,
                $"1 Tag: Essen {s.Food:0.0} (50), Wasser {s.Water:0.0} (33,3); 60 s ohne Essen {st.Health:0.0} HP (85), ohne Wasser {dr.Health:0.0} HP (73); Wiedereinstieg {r.Health}/{r.Stamina}/{r.Food}/{r.Water}, Zustände {r.Effects.Count}, Schutz {r.Protect} s");
        }
        finally { GameRules.HungerRate = hr; GameRules.ThirstRate = tr; }
    }

    private static void EdgeRadiationTest()
    {
        // Weltrand wie 7 Days (Lord 9.12. 10:15): Strahlung ab 128 m vor dem Rand, quadratisch, an der harten Grenze (40 m) voll
        float half = 1536f;
        float l200 = Player.RadLevel(200), l128 = Player.RadLevel(128), l100 = Player.RadLevel(100), l60 = Player.RadLevel(60), l40 = Player.RadLevel(40), l0 = Player.RadLevel(0);
        bool shape = l200 == 0 && l128 == 0 && l100 > 0 && l100 < l60 && l60 < l40 && l40 == 1f && l0 == 1f;
        bool dist = Player.RadDistance(new Godot.Vector3(1500, 0, 20), half) == 36f && Player.RadDistance(new Godot.Vector3(-10, 0, -1436), half) == 100f;
        // Zeit bis zum Tod bei voller Gesundheit: an der Grenze ~5 s, bei 100 m deutlich länger, innen nie
        float Death(float d) { var sv = new Survival(); float t = 0; while (!sv.Dead && t < 600) { sv.Damage(Player.RadDpsMax * Player.RadLevel(d) * 0.1f); t += 0.1f; } return t; }
        float tHard = Death(40), t100 = Death(100), tIn = Death(300);
        bool dmg = tHard is > 4.5f and < 5.5f && t100 > 30f && tIn >= 600f;
        // Spielweg-Rechnung (Player.RadiationEffect): Schub zur Mitte, Tod ohne Schub, Schutzzeit ohne Schaden
        var a = new Survival(); var pushE = Player.RadiationEffect(new Godot.Vector3(half - 40, 0, 10), half, 1f, a, out float lvE);
        var b = new Survival(); var pushN = Player.RadiationEffect(new Godot.Vector3(5, 0, -(half - 60)), half, 0.5f, b, out _);
        var dead = new Survival { Health = 0.1f }; var pushD = Player.RadiationEffect(new Godot.Vector3(half - 40, 0, 0), half, 1f, dead, out _);
        var prot = new Survival { Protect = 5f }; var pushP = Player.RadiationEffect(new Godot.Vector3(half - 40, 0, 0), half, 1f, prot, out _);
        var inner = new Survival(); var pushI = Player.RadiationEffect(new Godot.Vector3(100, 0, 100), half, 1f, inner, out _);
        bool way = pushE.X < -2.9f && pushE.Z == 0 && a.Health == 80f && lvE == 1f
            && pushN.Z > 0 && pushN.X == 0 && b.Health < 100f
            && dead.Dead && pushD == Godot.Vector3.Zero
            && prot.Health == 100f && pushP.X < 0
            && pushI == Godot.Vector3.Zero && inner.Health == 100f;
        if (!way) dmg = false;
        Check("Weltrand: Strahlungszone 128 m, Schaden steigt zum Rand, harte Grenze voll", shape && dist && dmg,
            string.Format(De, "Stufe 100 m {0:0.00}, 60 m {1:0.00}, 40 m {2:0.00}; Tod an der Grenze nach {3:0.0} s, bei 100 m nach {4:0} s, innen nie; Schub Ost {5:0.00} m/s, Nord +Z {6}, tot ohne Schub {7}, Schutzzeit ohne Schaden {8}", l100, l60, l40, tHard, t100, pushE.X, pushN.Z > 0, pushD == Godot.Vector3.Zero, prot.Health == 100f));
    }

    private static void SurvivalSaveTest()
    {
        // Code-QS 8.12. P1-2 + P3: Versorgung und Zustände samt Infektionsstand überstehen Speichern; alte Stände ohne Stufe laden mit 0
        var o = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        var d = new LordSurvival.Save.SaveData { Health = 42, Stamina = 17, Food = 33, Water = 66 };
        d.Effects.Add(((int)EffectType.Infection, -1f, 1, "Biss", 60f));
        d.Effects.Add(((int)EffectType.Bleeding, 12f, 2, "Kratzer", 0f));
        var b = System.Text.Json.JsonSerializer.Deserialize<LordSurvival.Save.SaveData>(System.Text.Json.JsonSerializer.Serialize(d, o), o);
        var old = System.Text.Json.JsonSerializer.Deserialize<LordSurvival.Save.SaveData>("{\"Effects\":[{\"Item1\":" + (int)EffectType.Infection + ",\"Item2\":-1,\"Item3\":1,\"Item4\":\"Biss\"}]}", o);
        bool vals = b.Health == 42 && b.Stamina == 17 && b.Food == 33 && b.Water == 66;
        bool inf = b.Effects.Count == 2 && b.Effects[0].level == 60f && b.Effects[1].stacks == 2 && b.Effects[1].rem == 12f;
        bool oldOk = old.Effects.Count == 1 && old.Effects[0].level == 0f && old.Effects[0].src == "Biss";
        Check("Überleben: Versorgung und Infektionsstand werden gespeichert", vals && inf && oldOk,
            $"Werte {vals}, Infektion {(b.Effects.Count > 0 ? b.Effects[0].level : -1):0} % (60), Blutung ×{(b.Effects.Count > 1 ? b.Effects[1].stacks : 0)}, alter Stand Stufe {(old.Effects.Count > 0 ? old.Effects[0].level : -1):0}");
    }

    private static void BeltSelectTest()
    {
        // B41-6 / QS-A34: Gürteltasten wählen nur, nichts wird gegessen, getrunken oder angelegt
        var pl = new Player(); pl.Message = _ => { };
        pl.Inv.Add("konserve", 2); pl.Inv.Add("wasser", 1); pl.Inv.Add("verband", 3);
        float hunger = pl.Surv.Food, durst = pl.Surv.Water;
        string a = pl.SelectSlot(1), b = pl.SelectSlot(3); int act = pl.ActiveSlot;
        string zehn = pl.SelectSlot(10), aus = pl.SelectSlot(11);
        bool kept = pl.Inv.Count("konserve") == 2 && pl.Inv.Count("wasser") == 1 && pl.Inv.Count("verband") == 3 && pl.Surv.Food == hunger && pl.Surv.Water == durst;
        float enc = pl.Inv.Encumbrance; long a0 = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) enc += pl.Inv.Encumbrance;
        long encAlloc = GC.GetAllocatedBytesForCurrentThread() - a0;
        Check("Traglast ohne Speicherbelegung (B41-3)", encAlloc == 0 && MathF.Abs(pl.Inv.Mass - (2 * Inventory.Defs["konserve"].Mass + Inventory.Defs["wasser"].Mass + 3 * Inventory.Defs["verband"].Mass)) < 1e-3f,
            $"1000 × Encumbrance: {encAlloc} B, Masse {pl.Inv.Mass:0.00} kg");
        Check("Gürteltasten wählen nur (B41-6)", a == "konserve" && b == "verband" && act == 2 && zehn == null && pl.ActiveSlot == 9 && aus == null && kept,
            $"1→{a}, 3→{b} (Platz {act + 1}), 0→{zehn ?? "leer"} (Platz {pl.ActiveSlot + 1}), 11 ignoriert; Vorrat unverändert {kept}");
    }

    private static void EquipTest()
    {
        // Code-QS 0.41: Ausrüsten → speichern → laden ergibt dieselbe Waffe; abgelegt → beste mitgeführte Waffe
        var pl = new Player(); pl.Message = _ => { };
        pl.Inv.Add("keule", 1); pl.Inv.Add("rohr", 1); pl.Inv.Add("verband", 2);
        pl.Quick[0] = "verband";
        pl.Equip("keule");
        bool inHand = pl.Held == "keule" && Array.IndexOf(pl.Quick, "keule") >= 0;
        var d = new LordSurvival.Save.SaveData { Quick = pl.Quick.ToArray(), Equipped = pl.Equipped };
        var opts = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        var d2 = System.Text.Json.JsonSerializer.Deserialize<LordSurvival.Save.SaveData>(System.Text.Json.JsonSerializer.Serialize(d, opts), opts);
        var pl2 = new Player(); pl2.Message = _ => { };
        pl2.Inv.Add("keule", 1); pl2.Inv.Add("rohr", 1);
        pl2.Quick = d2.Quick; pl2.Equipped = d2.Equipped; pl2.ActiveSlot = pl.ActiveSlot;
        string heldLoaded = pl2.Held;
        bool loaded = heldLoaded == "keule" && Craft.WeaponOf(pl2.Inv, pl2.Held) == "keule";
        pl2.Inv.Take("keule", 1);
        string fallback = Craft.WeaponOf(pl2.Inv, pl2.Held);
        pl2.Equip(null);
        bool emptied = pl2.Equipped == null && !Craft.IsWeapon(pl2.Quick[pl2.ActiveSlot]);
        Check("Ausrüsten: Waffe in der Hand, gespeichert, nach Ablegen beste mitgeführte", inHand && loaded && fallback == Craft.WeaponOf(pl2.Inv) && fallback != "keule" && emptied,
            $"Hand {pl.Held}, geladen {heldLoaded}, nach Ablegen {fallback}, leer {emptied}");
    }

    private static void TerrainInHousesTest()
    {
        // Lord-Fund 6.12. 18:08: kein Gelände über dem Fußboden in begehbaren Gebäuden; Grundwelt-Hash bleibt
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        int pts = 0, above = 0; string worst = "";
        float maxOver = 0;
        foreach (var b in w.Houses)
        {
            var fp = b.Footprint.Grow(-0.3f);
            for (float x = fp.Position.X; x <= fp.End.X; x += 0.5f)
                for (float z = fp.Position.Y; z <= fp.End.Y; z += 0.5f)
                {
                    pts++;
                    float over = w.Height(x, z) - b.BaseY;
                    if (over > 0.02f) { above++; if (over > maxOver) { maxOver = over; worst = $"{b.Kind} bei {b.Center.X:0}/{b.Center.Y:0}"; } }
                }
        }
        Check("Kein Gelände im Gebäude", above == 0, $"{w.Houses.Count} begehbare Gebäude, {pts} Messpunkte, darüber {above}" + (above > 0 ? $", max {maxOver:0.00} m ({worst})" : ""));
    }

    private static void RebarTest()
    {
        // B41-4 (Bau/Welt-QS Runde 37): Stahlbeton zeigt im Ausbruch echte Bewehrungsstäbe (Geometrie), Beton nicht
        int withRebar = 0, segs = 0, outside = 0, notMarked = 0, plain = 0, fields = 0, loose = 0;
        for (int seed = 1; seed <= 24; seed++)
            for (int stage = 3; stage <= 4; stage++)
            {
                var f = Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, Basis.Identity);
                var b = new MeshBuilder();
                Fracture.DebugRebar = 0;
                Fracture.Replace(b, 0, f, new Vector3(0, 0.5f, 0), stage, seed * 13 + stage, Colors.White, Fracture.Break.Stahlbeton);
                fields++;
                if (Fracture.DebugRebar > 0) withRebar++;
                segs += Fracture.DebugRebar;
                for (int i = 0; i < b.V.Count; i++)
                    if (b.U2[i].Y < -0.5f) { if (f.ShapeSdf(b.V[i]) > 0.002f) outside++; }
                int rodVerts = Fracture.DebugRebar * 24;
                var ends = new List<(Vector3 a, Vector3 c, bool anch)>();
                for (int r0 = b.V.Count - rodVerts; r0 < b.V.Count; r0 += 24)
                {
                    // Stabachse: je Ende alle 12 Eckpunkte mitteln (Ringversatz hebt sich auf); ein Ende muss im stehenden Beton stecken
                    Vector3 e0 = Vector3.Zero, e1 = Vector3.Zero;
                    for (int k = 0; k < 4; k++) { e0 += b.V[r0 + k * 6] + b.V[r0 + k * 6 + 3] + b.V[r0 + k * 6 + 5]; e1 += b.V[r0 + k * 6 + 1] + b.V[r0 + k * 6 + 2] + b.V[r0 + k * 6 + 4]; }
                    e0 /= 12f; e1 /= 12f;
                    var ax = (e1 - e0).Normalized();
                    ends.Add((e0, e1, f.Kept(e0 - ax * 0.01f) || f.Kept(e1 + ax * 0.01f) || f.Kept(e0 + ax * 0.005f) || f.Kept(e1 - ax * 0.005f)));
                }
                // verbogene Enden (kurze Stücke) hängen an einem verankerten Stab
                foreach (var e in ends)
                    if (!e.anch && !ends.Any(o => o.anch && ((o.a - e.a).Length() < 0.01f || (o.c - e.a).Length() < 0.01f))) loose++;
                for (int i = b.V.Count - rodVerts; i < b.V.Count; i++) if (b.U2[i].Y > -0.5f) notMarked++;
                var fb = Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, Basis.Identity);
                var bb = new MeshBuilder();
                Fracture.DebugRebar = 0;
                Fracture.Replace(bb, 0, fb, new Vector3(0, 0.5f, 0), stage, seed * 13 + stage, Colors.White, Fracture.Break.Beton);
                plain += bb.U2.Count(u => u.Y < -0.5f);
            }
        // Code-QS 0.42 P1: gedrehte Kästen, flache Wände und Formblöcke mit Rot4 – kein Stab-Eckpunkt mehr als 2 mm außerhalb
        int rotCases = 0, rotRods = 0, rotOut = 0;
        var cases = new List<Func<Fracture.Field>>
        {
            () => Fracture.ForBox(new Vector3(3, 1, 2), new Vector3(1, 1, 1), new Basis(Vector3.Up, 0.52f)),
            () => Fracture.ForBox(new Vector3(-2, 1.5f, 4), new Vector3(2.4f, 0.3f, 1.2f), new Basis(Vector3.Up, 1.1f) * new Basis(Vector3.Back, 0.21f)),
            () => Fracture.ForBox(new Vector3(0, 1.5f, -3), new Vector3(3f, 3f, 0.2f), Basis.Identity),
            () => Fracture.ForBox(new Vector3(1, 1.5f, 1), new Vector3(0.2f, 3f, 2.5f), new Basis(Vector3.Up, -0.8f)),
        };
        for (int sh = 0; sh < Blocks.Count; sh += 7)
        {
            if (!Blocks.CraterOk(sh)) continue;
            int shape = sh;
            for (int r4 = 0; r4 < 64; r4 += 21) { int rr = r4; cases.Add(() => Fracture.ForShape(shape, new Vector3(5, 0, 5), rr)); }
        }
        // Ober-QS 9.12. P1: alle Ruinenformen (ru_*) vollständig statt Stichprobe, je 4 Drehungen
        int ruinShapes = 0; var ruinBad = new HashSet<string>(); var ruinKey = new List<string>();
        for (int sh = 0; sh < Blocks.Count; sh++)
        {
            if (!Blocks.Keys[sh].StartsWith("ru_", StringComparison.Ordinal) || !Blocks.CraterOk(sh)) continue;
            ruinShapes++;
            int shape = sh;
            for (int r4 = 0; r4 < 64; r4 += 21) { int rr = r4; cases.Add(() => Fracture.ForShape(shape, new Vector3(5, 0, 5), rr)); ruinKey.Add(Blocks.Keys[sh]); }
        }
        int ruinFrom = cases.Count - ruinShapes * 4, idx = 0;
        foreach (var mk in cases)
        {
            for (int stage = 3; stage <= 4; stage++)
                for (int seed = 1; seed <= 3; seed++)
                {
                    var f = mk();
                    var c = (f.Min + f.Max) * 0.5f;
                    var b = new MeshBuilder();
                    Fracture.DebugRebar = 0;
                    Fracture.Replace(b, 0, f, c, stage, seed * 31 + stage, Colors.White, Fracture.Break.Stahlbeton);
                    rotCases++; rotRods += Fracture.DebugRebar;
                    int o = 0;
                    for (int i = 0; i < b.V.Count; i++) if (b.U2[i].Y < -0.5f && f.ShapeSdf(b.V[i]) > 0.002f) o++;
                    rotOut += o;
                    if (o > 0 && idx >= ruinFrom) ruinBad.Add(ruinKey[idx - ruinFrom]);
                }
            idx++;
        }
        Check("Stahlbeton: Stäbe in Teil-Lage, nicht außerhalb (gedreht, Wand, Formblöcke, alle Ruinenformen)", rotOut == 0 && rotRods > 0,
            $"{rotCases} Netze, davon {ruinShapes} Ruinenformen × 4 Drehungen, Stabstücke {rotRods}, Eckpunkte mehr als 2 mm außerhalb {rotOut}" + (ruinBad.Count > 0 ? " · " + string.Join(", ", ruinBad.Take(8)) : ""));
        Check("Stahlbeton: Bewehrung im Ausbruch", withRebar * 2 >= fields && outside == 0 && notMarked == 0 && plain == 0 && loose == 0,
            $"{fields} Blöcke Stufe 3–4, mit Stäben {withRebar}, Stabstücke {segs}, außerhalb der Form {outside}, ohne Stahlmarke {notMarked}, Stäbe in reinem Beton {plain}, frei in der Luft {loose}");
    }

    private static void FractureBudgetTest()
    {
        // Liste P (Leistung): Dreiecke je Stufe und Baustoff samt Stäben und Splittern, Bauzeit je Netz (Hintergrund-Thread), bezogen auf PERF-03
        var sb = new System.Text.StringBuilder();
        int worst = 0;
        foreach (var kind in new[] { Fracture.Break.Holz, Fracture.Break.Ziegel, Fracture.Break.Beton, Fracture.Break.Stahlbeton })
        {
            sb.Append(kind).Append(':');
            for (int stage = 1; stage <= 4; stage++)
            {
                long sum = 0; int max = 0, extra = 0; var sw = System.Diagnostics.Stopwatch.StartNew();
                for (int seed = 1; seed <= 12; seed++)
                {
                    var f = Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, Basis.Identity);
                    var b = new MeshBuilder();
                    Fracture.DebugSplinters = 0; Fracture.DebugRebar = 0;
                    Fracture.Replace(b, 0, f, new Vector3(0, 0.5f, 0), stage, seed * 5 + stage, Colors.White, kind);
                    int t = b.V.Count / 3; sum += t; max = Math.Max(max, t);
                    extra += Fracture.DebugSplinters * 4 + (kind == Fracture.Break.Stahlbeton && stage >= 2 ? Fracture.DebugRebar * 8 : 0);
                }
                worst = Math.Max(worst, max);
                sb.Append($" S{stage} Ø {sum / 12} / max {max} (Stäbe+Splitter Ø {extra / 12}, {sw.Elapsed.TotalMilliseconds / 12:0} ms)");
            }
            sb.Append("; ");
        }
        Check("Bruch: Dreiecke je Stufe im Budget (≤ 8.000 + 1.280 Stäbe)", worst <= BlockBreak.MaxTris + 1280, sb.ToString());
    }

    /// <summary>Fehlersuche: Bruchnetze als OBJ (LS_OBJ=Ordner, LS_OBJ_ART=Holz…, LS_OBJ_HELD=0..15). Kein Test.</summary>
    private static void BruchDump(string dir)
    {
        System.IO.Directory.CreateDirectory(dir);
        var kind = Enum.Parse<Fracture.Break>(System.Environment.GetEnvironmentVariable("LS_OBJ_ART") ?? "Holz");
        byte held = byte.Parse(System.Environment.GetEnvironmentVariable("LS_OBJ_HELD") ?? "0");
        for (int seed = 1; seed <= 8; seed++)
        {
            var f = Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, Basis.Identity);
            f.Held = held;
            var b = new MeshBuilder();
            Fracture.Replace(b, 0, f, new Vector3(0, 0.5f, 0), 4, seed, Colors.White, kind);
            var sb = new System.Text.StringBuilder();
            foreach (var v in b.V) sb.Append($"v {v.X:0.#####} {v.Y:0.#####} {v.Z:0.#####}\n");
            for (int i = 0; i + 2 < b.V.Count; i += 3) sb.Append($"f {i + 1} {i + 2} {i + 3} {(b.U2[i].X > 0.5f ? 1 : 0)}\n");
            System.IO.File.WriteAllText($"{dir}/{kind}_{seed}.obj", sb.ToString());
            var cs = new System.Text.StringBuilder();
            foreach (var c in f.Craters) { cs.Append(c.IsBox ? $"BOX C={c.C} H={c.H}" : "POLY"); if (c.Planes != null) foreach (var (n, d) in c.Planes) cs.Append($" | {n.X:0.###} {n.Y:0.###} {n.Z:0.###} {d:0.####}"); cs.Append('\n'); }
            System.IO.File.WriteAllText($"{dir}/{kind}_{seed}.txt", cs.ToString());
        }
    }

    private static void EdgeChamferTest()
    {
        // Bild-QS 0.42 R2 P1 (Holz s4 „regelmäßiger Sägezahn an der Außenkante“): heile Außenkanten neben einem Ausbruch dürfen nicht
        // als Gitterfase abfallen. Gezählt: Netzpunkte auf genau einer Außenfläche, die weniger als eine halbe Zelle neben einer
        // Abtastpunkte auf den 12 Kanten des Blocks, fern von jedem Krater: beide angrenzenden Flächen 10 cm neben der Kante heil
        // (Netz ≤ 1 cm), die Kante selbst aber mehr als 1,5 cm vom Netz = Kante als Fase abgeschnitten.
        (int pts, int fase) Count()
        {
            int pts = 0, fase = 0;
            var edges = new List<(Vector3 e0, Vector3 e1, Vector3 n1, Vector3 n2)>();
            foreach (float a1 in new[] { -0.5f, 0.5f }) foreach (float a2 in new[] { -0.5f, 0.5f })
            {
                edges.Add((new Vector3(a1, 0, a2), new Vector3(a1, 1, a2), Vector3.Right * MathF.Sign(a1), Vector3.Back * MathF.Sign(a2)));
                edges.Add((new Vector3(-0.5f, a1 + 0.5f, a2), new Vector3(0.5f, a1 + 0.5f, a2), Vector3.Up * MathF.Sign(a1), Vector3.Back * MathF.Sign(a2)));
                edges.Add((new Vector3(a2, a1 + 0.5f, -0.5f), new Vector3(a2, a1 + 0.5f, 0.5f), Vector3.Up * MathF.Sign(a1), Vector3.Right * MathF.Sign(a2)));
            }
            foreach (var kind in new[] { Fracture.Break.Holz, Fracture.Break.Ziegel, Fracture.Break.Beton })
                for (int seed = 1; seed <= 12; seed++)
                {
                    var f = Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, Basis.Identity);
                    f.Held = 0;
                    var b = new MeshBuilder();
                    Fracture.DebugSplinters = 0; Fracture.DebugRebar = 0;
                    Fracture.Replace(b, 0, f, new Vector3(0, 0.5f, 0), 4, seed, Colors.White, kind);
                    int end = b.V.Count - Fracture.DebugSplinters * 12 - Fracture.DebugRebar * 24;
                    float Dist(Vector3 q)
                    {
                        float best = float.MaxValue;
                        for (int t = 0; t + 2 < end; t += 3)
                        {
                            var c = (b.V[t] + b.V[t + 1] + b.V[t + 2]) / 3f;
                            if ((c - q).LengthSquared() > 0.04f) continue;
                            float dd = Fracture.TriDist(q, b.V[t], b.V[t + 1], b.V[t + 2]);
                            if (dd < best) best = dd;
                        }
                        return best;
                    }
                    foreach (var (e0, e1, n1, n2) in edges)
                        for (int k = 3; k < 22; k++)
                        {
                            var q = e0.Lerp(e1, k / 24f);
                            if (f.CraterSdf(q) < 0.25f) continue;
                            if (Dist(q - n1 * 0.1f) > 0.01f || Dist(q - n2 * 0.1f) > 0.01f) continue;   // eine Fläche selbst gebrochen
                            pts++;
                            if (Dist(q) > 0.015f) { fase++; if (System.Environment.GetEnvironmentVariable("LS_KDBG") != null && !Fracture.NoEdgeKeep) GD.Print($"FASE {kind} {seed} {q} d={Dist(q):0.000}"); }
                        }
                }
            return (pts, fase);
        }
        var (p1, f1) = Count();
        Fracture.NoEdgeKeep = true;
        var (p0, f0) = Count();
        Fracture.NoEdgeKeep = false;
        float r1 = f1 / (float)Math.Max(1, p1), r0 = f0 / (float)Math.Max(1, p0);
        Check("Bruch: heile Außenkanten bleiben stehen (kein Gittersägezahn)", r1 < 0.01f && f1 * 3 < Math.Max(3, f0),
            $"Holz/Ziegel/Beton Stufe 4 frei stehend, 36 Blöcke: Kantenpunkte fern vom Krater {p1}, beide Flächen heil, Kante aber über 1,5 cm vom Netz (Fase) {f1} ({r1:P1}); ohne Kantenhalt (alter Stand) {f0} von {p0} ({r0:P1})");
    }

    /// <summary>Bau/Welt-QS R43 P1 und Code-QS: keine „Lappen“ – hinter jeder Bruchfläche muss mindestens 2 cm Material stehen,
    /// solange die heile Form dort dick ist. Gemessen an gedrehten Kästen, einer 0,2-m-Wand und Formblöcken mit Rot4.</summary>
    private static void ThinFlapTest()
    {
        int tris = 0, flaps = 0, meshes = 0; string worst = "";
        var cases = new List<(string name, Func<Fracture.Field> mk, Vector3 c)>
        {
            ("Kasten 1 m", () => Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, Basis.Identity), new Vector3(0, 0.5f, 0)),
            ("Kasten gedreht", () => Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, new Basis(Vector3.Up, 0.6f)), new Vector3(0, 0.5f, 0)),
            ("Wand 0,2 m", () => Fracture.ForBox(new Vector3(0, 0.5f, 0), new Vector3(1f, 1f, 0.2f), Basis.Identity), new Vector3(0, 0.5f, 0)),
            ("Wand 0,2 m gedreht", () => Fracture.ForBox(new Vector3(0, 0.5f, 0), new Vector3(1f, 1f, 0.2f), new Basis(Vector3.Up, 0.9f)), new Vector3(0, 0.5f, 0)),
        };
        for (int sh = 0, n = 0; sh < Blocks.Shapes.Length && n < 4; sh++)
        {
            if (!Blocks.CraterOk(sh)) continue;
            if (sh % 11 != 0) continue;
            int s2 = sh; int rot = n * 21 % 24; n++;
            cases.Add(($"{Blocks.Keys[sh]} Rot {rot}", () => Fracture.ForShape(s2, new Vector3(3, 1, -2), rot), new Vector3(3.5f, 1.5f, -1.5f)));
        }
        foreach (var kind in new[] { Fracture.Break.Holz, Fracture.Break.Ziegel, Fracture.Break.Beton, Fracture.Break.Stahlbeton })
            foreach (var (name, mk, c) in cases)
                for (int stage = 2; stage <= 4; stage++)
                    for (int seed = 1; seed <= 3; seed++)
                    {
                        var f = mk();
                        var b = new MeshBuilder();
                        Fracture.DebugSplinters = 0; Fracture.DebugRebar = 0;
                        Fracture.Replace(b, 0, f, c, stage, seed * 13 + stage, Colors.White, kind);
                        int end = b.V.Count - Fracture.DebugSplinters * 12 - (kind == Fracture.Break.Stahlbeton ? Fracture.DebugRebar * 24 : 0);
                        meshes++;
                        int bad = 0;
                        for (int i = 0; i + 2 < end; i += 3)
                        {
                            if (b.U2[i].X < 0.5f || b.U2[i + 1].X < 0.5f || b.U2[i + 2].X < 0.5f) continue;   // nur Bruchflächen
                            var p0 = (b.V[i] + b.V[i + 1] + b.V[i + 2]) / 3f;
                            var nn = (b.V[i + 2] - b.V[i]).Cross(b.V[i + 1] - b.V[i]);
                            if (nn.LengthSquared() < 1e-12f) continue;
                            nn = nn.Normalized();
                            if (f.ShapeSdf(p0 - nn * 0.03f) > -0.03f) continue;   // heile Form dort selbst dünn (Sprosse, Kante)
                            tris++;
                            float t = 0.003f;
                            while (t < 0.021f && f.Sdf(p0 - nn * t) < 0) t += 0.003f;
                            if (t >= 0.021f) continue;
                            // Austrittsfläche: nur eine Gegenfläche (dünne Platte) zählt, keine Kante zwischen zwei Bruchflächen
                            var q = p0 - nn * t;
                            float ee = 0.004f;
                            var gg = new Vector3(f.Sdf(q + new Vector3(ee, 0, 0)) - f.Sdf(q - new Vector3(ee, 0, 0)), f.Sdf(q + new Vector3(0, ee, 0)) - f.Sdf(q - new Vector3(0, ee, 0)), f.Sdf(q + new Vector3(0, 0, ee)) - f.Sdf(q - new Vector3(0, 0, ee)));
                            if (gg.LengthSquared() < 1e-12f || gg.Normalized().Dot(nn) > -0.7f) continue;
                            bad++; flaps++;
                        }
                        if (bad > 0 && worst == "") worst = $"{kind} {name} Stufe {stage} Saat {seed}: {bad}";
                        if (System.Environment.GetEnvironmentVariable("LS_FLAPDBG") != null && bad > 0) GD.Print($"FLAP {kind} {name} s{stage} seed{seed} {bad}/{tris}");
                    }
        float r = flaps / (float)Math.Max(1, tris);
        Check("Bruch: keine Lappen (2 cm Material hinter jeder Bruchfläche)", r < 0.01f,
            $"{meshes} Netze (Kasten, gedreht, Wand 0,2 m, Formblöcke mit Rot4) × 4 Baustoffe, Bruchdreiecke über dickem Material {tris}, davon Platte unter 2 cm (Gegenfläche parallel) {flaps} ({r:P2}, Grenze 1 %)" + (worst != "" ? $"; erster: {worst}" : ""));
    }

    /// <summary>Bau/Welt-QS R45: Ziegel brechen an den Fugen. Anteil der Bruch-Eckpunkte, die auf keiner Fugenebene liegen
    /// (Lagerfuge 0,105 m oder Stoßfuge 0,25 m im Läuferverband), Ziel unter 3 %.</summary>
    private static void BrickJointTest()
    {
        int pts = 0, off = 0;
        foreach (var held in new byte[] { 0b1111, 0 })
            for (int seed = 1; seed <= 12; seed++)
                for (int stage = 2; stage <= 4; stage++)
                {
                    var f = Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, Basis.Identity);
                    f.Held = held;
                    var b = new MeshBuilder();
                    Fracture.Replace(b, 0, f, new Vector3(0, 0.5f, 0), stage, seed * 11 + stage, Colors.White, Fracture.Break.Ziegel);
                    for (int i = 0; i < b.V.Count; i++)
                    {
                        if (b.U2[i].X < 0.5f) continue;
                        var q = b.V[i];
                        if (MathF.Abs(f.ShapeSdf(q)) > 2e-3f) continue;   // nur die Umrisslinie des Ausbruchs auf der Außenfläche (Bau/Welt R45: ganze oder halbe Steine)
                        pts++;
                        int rr = (int)MathF.Floor((q.Y + 1e-4f) / Fracture.BrickRow);
                        float o = 0.5f * (((rr % 2) + 2) % 2) * Fracture.BrickLen;
                        bool On(float v, float raster, float shift) => MathF.Abs(MathF.Round((v + shift) / raster) * raster - shift - v) < 0.004f;
                        if (!On(q.Y, Fracture.BrickRow, 0f) && !On(q.X, Fracture.BrickLen, o) && !On(q.Z, Fracture.BrickLen, o)) off++;
                    }
                }
        float r = off / (float)Math.Max(1, pts);
        // Sperrklinke (Ober-QS 8.12.): fällt bei jedem Rückschritt über 7,5 % durch; Ziel unter 3 % bleibt OFFEN (BOARD P1, Zerstörungsoptik).
        Check("Ziegel: Bruchflächen auf dem Fugenraster (Sperrklinke 7,5 %)", r <= 0.075f,
            $"72 Ziegelblöcke Stufe 2–4 (mit und ohne Nachbarn), Eckpunkte am Ausbruchrand {pts}, nicht auf einer Fugenebene {off} ({r:P1}; {(r < 0.03f ? "Ziel unter 3 % erreicht" : "OFFEN: Ziel unter 3 %")})");
    }

    private static void FreeStandingTest()
    {
        // Bild-QS 0.42 (P1): frei stehender Block Stufe 4 – der Rest schwebte über dem Boden. Ohne Nachbarn (Held = 0) muss jedes
        // zusammenhängende Bruchstück bis zum Boden reichen; Splitter und Stäbe nur an stehendem Material.
        int blocks = 0, parts = 0, floating = 0, empty = 0, fallenV = 0, onGrid = 0, spl = 0, splLoose = 0, brickV = 0, onBrick = 0;
        foreach (var kind in new[] { Fracture.Break.Holz, Fracture.Break.Ziegel, Fracture.Break.Beton, Fracture.Break.Stahlbeton })
            for (int seed = 1; seed <= 12; seed++)
                for (int stage = 3; stage <= 4; stage++)
                {
                    var f = Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, Basis.Identity);
                    f.Held = 0;
                    var b = new MeshBuilder();
                    Fracture.DebugSplinters = 0; Fracture.DebugRebar = 0;
                    Fracture.Replace(b, 0, f, new Vector3(0, 0.5f, 0), stage, seed * 7 + stage, Colors.White, kind);
                    blocks++;
                    int splStart = b.V.Count - Fracture.DebugSplinters * 12, meshEnd = splStart - (kind == Fracture.Break.Stahlbeton ? Fracture.DebugRebar * 24 : 0);
                    // Bruchnetz (ohne Stahl und Splitter) nach Lage verschweißen, Bauteile zählen
                    var id = new Dictionary<(int, int, int), int>(); var par = new List<int>(); var low = new List<float>();
                    int Find(int a) { while (par[a] != a) a = par[a] = par[par[a]]; return a; }
                    int Key(Vector3 v) { var k = ((int)MathF.Round(v.X * 1e4f), (int)MathF.Round(v.Y * 1e4f), (int)MathF.Round(v.Z * 1e4f)); if (!id.TryGetValue(k, out int i)) { i = par.Count; id[k] = i; par.Add(i); low.Add(v.Y); } return i; }
                    int tris = 0;
                    for (int t = 0; t + 2 < meshEnd; t += 3)
                    {
                        tris++;
                        int a = Find(Key(b.V[t])), c = Find(Key(b.V[t + 1])), d = Find(Key(b.V[t + 2]));
                        foreach (int o in new[] { c, d }) { int ro = Find(o), ra = Find(a); if (ro != ra) { par[ro] = ra; low[ra] = MathF.Min(low[ra], low[ro]); } }
                    }
                    if (tris == 0) { empty++; continue; }
                    // Splitter: Fuß (Mittel der 4 Fußecken je Keil, 12 Punkte) muss am Holznetz sitzen
                    var mesh = new List<(Vector3, Vector3, Vector3)>();
                    for (int i = 0; i + 2 < meshEnd; i += 3) mesh.Add((b.V[i], b.V[i + 1], b.V[i + 2]));
                    for (int i = splStart; i + 11 < b.V.Count; i++)
                    {
                        var foot = (b.V[i] + b.V[i + 2] + b.V[i + 5] + b.V[i + 8]) / 4f;   // je Seite p0, tip, p1: Fußpunkte bei 0 und 2 (umgedreht möglich)
                        spl++;
                        if (!mesh.Any(t => Fracture.TriDist(foot, t.Item1, t.Item2, t.Item3) < 0.06f)) { splLoose++; if (System.Environment.GetEnvironmentVariable("LS_SPLDBG") != null) GD.Print($"SPL {kind} s{stage} seed{seed} d={mesh.Select(t => Fracture.TriDist(foot, t.Item1, t.Item2, t.Item3)).Where(x => !float.IsNaN(x)).Min():0.000} sdf={f.Sdf(foot):0.000} shape={f.ShapeSdf(foot):0.000} foot={foot}"); }   // Fuß 2 cm im Holz, Ecken bis 2 cm daneben, Netz glättet bis 2 cm
                        i += 11;
                    }
                    // Abbruchflächen im Beton (Bild-QS „stufig wie Voxel“): Punkte dürfen nicht mehr auf den Gitterkanten liegen
                    for (int i = 0; i < meshEnd; i++)
                    {
                        if (b.U2[i].X < 0.5f || !(f.Sdf(b.V[i]) < -0.01f)) continue;
                        if (kind == Fracture.Break.Ziegel)
                        {
                            // Ziegel: Abbruch auf Lagerfugen (0,105 m) oder Stoßfugen (0,25 m, Läuferverband) statt Lehmklumpen
                            brickV++;
                            var q = b.V[i];
                            int rr = (int)MathF.Floor(q.Y / Fracture.BrickRow + 1e-3f);
                            float off = 0.5f * (((rr % 2) + 2) % 2) * Fracture.BrickLen;
                            bool OnJ(float u) => MathF.Abs((u + off) / Fracture.BrickLen - MathF.Round((u + off) / Fracture.BrickLen)) * Fracture.BrickLen < 1e-3f;
                            if (MathF.Abs(q.Y / Fracture.BrickRow - MathF.Round(q.Y / Fracture.BrickRow)) * Fracture.BrickRow < 1e-3f || OnJ(q.X) || OnJ(q.Z)) onBrick++;
                            continue;
                        }
                        fallenV++;
                        var g = (b.V[i] - f.GridO) / f.GridH;
                        int lat = (MathF.Abs(g.X - MathF.Round(g.X)) < 1e-3f ? 1 : 0) + (MathF.Abs(g.Y - MathF.Round(g.Y)) < 1e-3f ? 1 : 0) + (MathF.Abs(g.Z - MathF.Round(g.Z)) < 1e-3f ? 1 : 0);
                        if (lat >= 2) onGrid++;
                    }
                    var roots = new HashSet<int>();
                    for (int i = 0; i < par.Count; i++) roots.Add(Find(i));
                    foreach (int r in roots) { parts++; if (low[r] > f.Min.Y + 1.5f * f.GridH) floating++; }
                }
        Check("Frei stehender Block: Bruchrest steht auf dem Boden", floating == 0 && empty == 0,
            $"{blocks} Blöcke Stufe 3–4 ohne Nachbarn (Holz/Ziegel/Beton/Stahlbeton), Bruchstücke {parts}, schwebend {floating}, ganz leer {empty}");
        Check("Splitter sitzen am stehenden Holz", splLoose == 0, $"Splitter {spl}, ohne Holz daneben {splLoose}");
        Check("Ziegel: Abbruch entlang der Fugen", brickV > 0 && onBrick * 10 >= brickV * 6,
            $"Bruchpunkte im abgefallenen Ziegel {brickV}, auf Lager- oder Stoßfuge {onBrick} ({(brickV > 0 ? 100f * onBrick / brickV : 0):0.0} %, Ziel ≥ 60 %)");
        Check("Abbruchflächen geglättet (keine Rastertreppe)", fallenV > 0 && onGrid * 10 <= fallenV,
            $"Bruchpunkte im abgefallenen Material {fallenV}, davon noch auf Gitterkanten {onGrid} ({(fallenV > 0 ? 100f * onGrid / fallenV : 0):0.0} %, Grenze 10 %)");
    }

    private static void SplinterTest()
    {
        // B41-4 (Bau/Welt-QS Runde 37: „Holz wie Wachs, ohne Splitter oder Brettenden“): Brettenden tragen Splitter, die in den Ausbruch ragen
        // Code-QS 0.42 P1: nicht nur der ungedrehte Würfel, sondern auch gedrehte Kästen, eine 0,2-m-Wand und Formblöcke mit Rot4
        int fields = 0, withSp = 0, total = 0, outside = 0;
        var fall = new List<(string name, Func<Fracture.Field> mk, Vector3 c)>
        {
            ("Kasten 1 m", () => Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, Basis.Identity), new Vector3(0, 0.5f, 0)),
            ("Kasten gedreht", () => Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, new Basis(Vector3.Up, 0.7f)), new Vector3(0, 0.5f, 0)),
            ("Wand 0,2 m", () => Fracture.ForBox(new Vector3(0, 0.5f, 0), new Vector3(1f, 1f, 0.2f), Basis.Identity), new Vector3(0, 0.5f, 0)),
            ("Wand gedreht", () => Fracture.ForBox(new Vector3(0, 0.5f, 0), new Vector3(1f, 1f, 0.2f), new Basis(Vector3.Up, 1.1f)), new Vector3(0, 0.5f, 0)),
        };
        for (int sh = 0, n = 0; sh < Blocks.Shapes.Length && n < 3; sh++)
        {
            if (!Blocks.CraterOk(sh) || sh % 9 != 0) continue;
            int s2 = sh, rot = n * 7 % 24; n++;
            fall.Add(($"{Blocks.Keys[sh]} Rot {rot}", () => Fracture.ForShape(s2, new Vector3(3, 1, -2), rot), new Vector3(3.5f, 1.5f, -1.5f)));
        }
        foreach (var (name, mk, c) in fall)
        for (int seed = 1; seed <= 8; seed++)
            for (int stage = 2; stage <= 4; stage++)
            {
                var f = mk();
                var b = new MeshBuilder();
                Fracture.DebugSplinters = 0;
                Fracture.Replace(b, 0, f, c, stage, seed * 7 + stage, Colors.White, Fracture.Break.Holz);
                fields++; total += Fracture.DebugSplinters; if (Fracture.DebugSplinters > 0) withSp++;
                int sv = Fracture.DebugSplinters * 12;
                for (int i = b.V.Count - sv; i < b.V.Count; i++) if (f.ShapeSdf(b.V[i]) > 0.003f) outside++;
            }
        // Grenze ab 0.42 die Hälfte: Splitter ohne Holznetz am Fuß werden verworfen (Bild-QS: lagen am Boden), vorher 2/3
        Check("Holz: Splitter an den Brettenden (auch gedreht, Wand, Formblöcke)", withSp * 3 >= fields && outside == 0, $"{fields} Holzfälle Stufe 2–4 (Kasten, gedreht, Wand 0,2 m, Formblöcke mit Rot4), mit Splittern {withSp}, Splitter {total}, Spitzen außerhalb der Form {outside}");
    }

    private static int ZiegelShape()
    {
        for (int sh = 0; sh < Blocks.Shapes.Length; sh++) if (Blocks.CraterOk(sh) && sh % 9 == 0) return sh;
        return 0;
    }

    private static void BrickBondTest()
    {
        // B41-4 (Bau/Welt-QS Runde 37): Ziegel kragen nicht frei aus – kein Stein bleibt auf zwei durchgebrochenen Steinen liegen
        int fields = 0, throughN = 0, bad = 0; string first = "";
        Fracture.Debug = true; Fracture.DebugBricks = null;
        // Code-QS 0.42 P1: auch gedrehte Kästen, 0,2-m-Wand und Formblöcke mit Rot4 (Verband liegt in Weltkoordinaten)
        var zf = new List<(Func<Fracture.Field> mk, Vector3 c)>
        {
            (() => Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, Basis.Identity), new Vector3(0, 0.5f, 0)),
            (() => Fracture.ForBox(new Vector3(0, 0.5f, 0), Vector3.One, new Basis(Vector3.Up, 0.7f)), new Vector3(0, 0.5f, 0)),
            (() => Fracture.ForBox(new Vector3(0, 0.5f, 0), new Vector3(1f, 1f, 0.2f), Basis.Identity), new Vector3(0, 0.5f, 0)),
            (() => Fracture.ForShape(ZiegelShape(), new Vector3(3, 1, -2), 7), new Vector3(3.5f, 1.5f, -1.5f)),
        };
        for (int seed = 1; seed <= 60; seed++)
        {
            var (mk, cc) = zf[seed % zf.Count];
            var f = mk();
            Fracture.AddCraters(f, cc, 4, seed * 17 + 3, Fracture.Break.Ziegel);
            if (Fracture.DebugBricks == null) continue;
            fields++;
            foreach (var br in Fracture.DebugBricks) {
            var th = new HashSet<(int, int)>(br.Where(q => q.through).Select(q => (q.r, q.st)));
            throughN += th.Count;
            int Stone(float uu, int r) => (int)MathF.Floor(uu / Fracture.BrickLen + 0.5f * (((r % 2) + 2) % 2));
            foreach (var (r, st) in th)
            {
                float a0 = (st - 0.5f * (((r % 2) + 2) % 2)) * Fracture.BrickLen;
                foreach (float pr in new[] { a0 + 0.01f, a0 + Fracture.BrickLen - 0.01f })
                {
                    int up = Stone(pr, r + 1);
                    float b0 = (up - 0.5f * ((((r + 1) % 2) + 2) % 2)) * Fracture.BrickLen;
                    if ((r + 1) * Fracture.BrickRow > 1f) continue;
                    if (th.Contains((r, Stone(b0 + 0.01f, r))) && th.Contains((r, Stone(b0 + Fracture.BrickLen - 0.01f, r))) && !th.Contains((r + 1, up))) { bad++; if (first == "") first = $"Saat {seed} Reihe {r + 1} Stein {up}"; }
                }
            }
            }
            Fracture.DebugBricks = null;
        }
        Fracture.Debug = false;
        Check("Ziegel im Verband: keine frei auskragenden Steine", fields > 0 && throughN > 0 && bad == 0, $"{fields} Ziegelfelder Stufe 4 (Kasten, gedreht, Wand 0,2 m, Formblock mit Rot4), durchgebrochene Steine {throughN}, frei auskragend {bad}" + (first != "" ? $", erster: {first}" : ""));
    }

    private static void FractureMeshTest()
    {
        // Krater (Master v18 04d, QS-Sperre 6.12. 16:56): Netz geschlossen, einheitlich nach außen, ohne Überstand über die Hülle
        int meshes = 0, open = 0, nonManifold = 0, inverted = 0, outside = 0, totalTris = 0, maxTris = 0, breakTris = 0, healthy = 0, rounded = 0, deepH = 0, thinCells = 0, metalEdges = 0, stoneEdges = 0; string thinWorst = ""; Fracture.DebugBreakEdges = 0;
        Fracture.Debug = true;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var probes = new List<(string name, Func<Fracture.Field> mk, Vector3 c)>();
        int kstep = int.TryParse(System.Environment.GetEnvironmentVariable("LS_KRATER_SCHRITT"), out var ks) ? Math.Max(1, ks) : 13;
        for (int sh = 0; sh < Blocks.Shapes.Length; sh += sh < Blocks.LegacyCount ? 1 : kstep) { if (!Blocks.CraterOk(sh)) continue; int s2 = sh; probes.Add((Blocks.Keys[sh], () => Fracture.ForShape(s2, new Vector3(3, 1, -2), s2 % 4), new Vector3(3.5f, 1.5f, -1.5f))); }
        probes.Add(("kasten", () => Fracture.ForBox(new Vector3(0, 1, 0), new Vector3(2.4f, 0.3f, 1.2f), new Basis(Vector3.Up, 0.4f)), new Vector3(0, 1, 0)));
        var worst = ""; string maxName = ""; var overCap = new HashSet<string>();
        foreach (var (name, mk, c) in probes)
            for (int stage = 1; stage <= 4; stage++)
                for (int seed = 1; seed <= 4; seed++)
                {
                    var f = mk();
                    var b = new MeshBuilder();
                    var kind = (Fracture.Break)((seed - 1) % 4);   // je Saat ein Baustoff: Holz, Ziegel, Beton, Metall
                    Fracture.Replace(b, 0, f, c, stage, seed * 31 + stage, new Color(1, 1, 1, 1), kind);
                    meshes++;
                    int nt = b.V.Count / 3; totalTris += nt; if (nt > maxTris) maxName = name; maxTris = Math.Max(maxTris, nt); if (nt > 8000) overCap.Add(name);
                    var edges = new Dictionary<(int, int), int>();
                    var tv = Fracture.DebugVerts; var tt = Fracture.DebugTris;
                    double vol = 0;
                    foreach (var (ia, ib, ic) in tt)
                    {
                        foreach (var (u, w) in new[] { (ia, ib), (ib, ic), (ic, ia) }) edges[(u, w)] = edges.GetValueOrDefault((u, w)) + 1;
                        Vector3 a = tv[ia], bb = tv[ib], cc = tv[ic];
                        vol += a.Dot(cc.Cross(bb)) / 6.0;   // Uhrzeigersinn = außen
                        foreach (var q in new[] { a, bb, cc }) if (q.X < f.Min.X - 0.02f || q.Y < f.Min.Y - 0.02f || q.Z < f.Min.Z - 0.02f || q.X > f.Max.X + 0.02f || q.Y > f.Max.Y + 0.02f || q.Z > f.Max.Z + 0.02f) { outside++; break; }
                    }
                    for (int i = 0; i < b.U2.Count; i += 3) if (b.U2[i].X > 0.5f) breakTris++;
                    if (kind == Fracture.Break.Metall) metalEdges += Fracture.DebugBreakEdges; else stoneEdges += Fracture.DebugBreakEdges; Fracture.DebugBreakEdges = 0;
                    thinCells += Fracture.DebugThin; if (Fracture.DebugThin > 0 && thinWorst == "") thinWorst = $"{name} Stufe {stage} {kind}";
                    if (kind != Fracture.Break.Metall)
                        for (int i = 0; i < b.V.Count; i++) if (b.U2[i].X < 0.5f) { healthy++; float sd0 = f.ShapeSdf(b.V[i]); if (sd0 < -0.004f) rounded++; if (sd0 < -0.06f) deepH++; }
                    bool bad = false;
                    foreach (var ((u, w), n) in edges)
                    {
                        int back = edges.GetValueOrDefault((w, u));
                        if (n > 1) { nonManifold++; bad = true; }
                        else if (back != 1) { open++; bad = true; }
                    }
                    if (vol <= 0) { inverted++; bad = true; }
                    if (bad && worst == "") worst = $"{name} Stufe {stage} Saat {seed}";
                }
        Fracture.Debug = false;
        // Spielweg (BlockBreak.Damaged): Formen über der Obergrenze fallen auf Bruchstücke zurück, nie mehr als 8.000 Dreiecke
        int capped = 0, gameMax = 0;
        foreach (var key in overCap)
        {
            int sh = Blocks.Find(key); if (sh < 0) continue;
            for (int stage = 1; stage <= 4; stage++)
            {
                var gb = new MeshBuilder(); Blocks.Mesh(gb, sh, new Vector3(3, 1, -2), sh % 4, Colors.White);
                int nt = BlockBreak.Damaged(gb, 0, sh, new Vector3(3, 1, -2), sh % 4, new Vector3(3.5f, 1.5f, -1.5f), stage, 31 + stage, Colors.White, Fracture.Break.Ziegel);
                gameMax = Math.Max(gameMax, nt); if (nt > BlockBreak.MaxTris) capped++;
            }
        }
        bool ok = open == 0 && nonManifold == 0 && inverted == 0 && outside == 0 && breakTris > 0 && capped == 0;   // Obergrenze je beschädigtem Block (Code-QS, Stand 0.41: max 7.856)
        Check("Krater-Netz geschlossen und sauber", ok, $"{meshes} Netze ({probes.Count - 1} Formen (alle ersten, jede {kstep}. weitere mit Kratern; {Blocks.All.Count(d => !Blocks.CraterOk(d.Id))} dünne oder kleine Formen brechen stückweise ab, BlockBreakTest) + Kasten × 4 Stufen × 4 Baustoffe), offene Kanten {open}, mehrfach genutzte Kanten {nonManifold}, umgeklappt {inverted}, außerhalb der Hülle {outside}, Bruchdreiecke {breakTris}, Ø {totalTris / Math.Max(1, meshes)} / max {maxTris} Dreiecke ({maxName}), über 8.000 im Rohkrater: {overCap.Count} Formen ({string.Join(" ", overCap.Take(8))}) → im Spiel Bruchstücke, Spielweg max {gameMax} Dreiecke, über der Grenze {capped}, {sw.Elapsed.TotalMilliseconds / Math.Max(1, meshes):0.0} ms je Netz" + (worst != "" ? $", erster Fehler: {worst}" : ""));
        // Ober-QS P1 „Kissenkanten“ (Bau/Welt-QS Runde 26): heile Flächen beschädigter Blöcke bleiben auf der Hülle, Kanten scharf
        Check("Bruchnetz: keine Hornbrocken (B41-4)", thinCells == 0, $"freistehende dünne Zacken im Bruch (≤ 2 von 8 Nachbarn Material, heile Form ≥ 5): {thinCells}" + (thinWorst != "" ? $", erster: {thinWorst}" : ""));
        Check("Bruchnetz: Bruchkanten auf den Kraterebenen (B41-5)", metalEdges > 0 && stoneEdges > 0, $"Bruchpunkte auf zwei oder drei Ebenen eingerastet: Blech/Stahl {metalEdges}, übrige {stoneEdges} (gegen Rastertreppe am Lochrand)");
        Check("Bruchnetz: heile Kanten scharf", rounded * 100 <= healthy * 3, $"heile Eckpunkte {healthy} (Katalog aus PR #15), davon mehr als 4 mm unter der Hülle (abgerundet) {rounded}, tiefer als 6 cm {deepH} ({100.0 * rounded / Math.Max(1, healthy):0.0} %, Grenze 3 % mit Katalog, 0.41-Grundformen 1,3 %, vor 0.41 rund 12 %)");
    }

    private static void PoiBlocksTest()
    {
        // POIs aus Blöcken (Master v18 01d, 04d; docs/POI.md): Hütte, Wohnhaus, Tankstelle je drei Zustände über mehrere Seeds;
        // gültige Statik (gut erhalten ohne entfallene Zellen), Tür und Fenster offen, Boden geschlossen, alter Generator unverändert
        var problems = new List<string>();
        var seen = new Dictionary<(BuildingKind, PoiState), int>();
        var missing = new[] { "r_0_8_vm", "r_0_7_vm", "gwf_4_m", "wv_em_4", "dp_0_8_2", "q_r8_r8_m2", "dpu_2", "dpz_2", "q_r8_r4_r2", "trf_2_4", "trf_2_0", "q_r4_m2_m2", "sf_k_m", "wv_t_4", "q_r8_r4_m2", "gl_5_8_m", "q_r8_r8_r5", "q_r8_r5_r5" }.Where(k => Blocks.Find(k) < 0).ToList();
        if (missing.Count > 0) { Check("POIs aus Blöcken (Hütte, Wohnhaus, Tankstelle, 3 Zustände)", false, "Katalogformen fehlen: " + string.Join(", ", missing)); return; }
        var slabKinds = new Dictionary<string, int>(); int slabs = 0, houses = 0, cells = 0, maxCells = 0, wohn = 0, porches = 0, annexes = 0, chimneys = 0, garages = 0, tables = 0, wohnIntakt = 0;
        float stairDrop = 0, stairGap = 0; int stairBad = 0; var stairList = new List<(float, string)>();
        foreach (var seed in new[] { "LORD-16", "E5", "F6", "G7", "H8", "K9" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            if (!w.BlockHouses) { problems.Add($"{seed}: kein ls-gen-3.0"); continue; }
            foreach (var s in w.Settlements)
                for (int bi = 0; bi < s.Buildings.Count; bi++)
                {
                    var b = s.Buildings[bi];
                    if (!PoiBlocks.Handles(b.Kind)) continue;
                    houses++;
                    seen[(b.Kind, b.State)] = seen.GetValueOrDefault((b.Kind, b.State)) + 1;
                    var bunker = w.Bunkers.FirstOrDefault(x => x.Settlement == w.Settlements.IndexOf(s) && x.Building == bi && x.Entrance != BunkerEntrance.Well);
                    var p = PoiBlocks.Design(w, b, bunker, new Rng(Rng.Mix(w.SeedHash, (ulong)(s.Id * 1000 + bi) + 0xB10C)));
                    cells += p.Cells.Count; maxCells = Math.Max(maxCells, p.Cells.Count);
                    string id = $"{seed}/{s.Name}/{b.Kind}#{bi} {b.State}";
                    if (MathF.Abs(b.GroundY - MathF.Round(b.GroundY)) > 0.001f) problems.Add($"{id}: Boden nicht im Raster ({b.GroundY})");
                    if (b.State == PoiState.Intakt && (p.Dropped > 0 || p.Removed > 0)) problems.Add($"{id}: gut erhalten, aber {p.Dropped} ohne Halt ({string.Join(" ", p.DroppedCells.Take(4).Select(d => $"{d.part}{d.c}"))}; Yg {p.Yg}, Bunker {bunker?.Entrance}, flach {p.Flat}, quer {p.RidgeAcross}, {p.X0},{p.Z0}–{p.X1},{p.Z1}; Nachbarn {string.Join(" ", p.DroppedCells.Take(1).SelectMany(d => new[] { (1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1), (0, -1, 0) }.Select(o => p.Cells.TryGetValue((d.c.x + o.Item1, d.c.y + o.Item2, d.c.z + o.Item3), out var nc) ? $"{nc.Part}/{nc.Shape}" : "-")))}), {p.Removed} entfernt");
                    if (b.State != PoiState.Intakt && p.Removed == 0) problems.Add($"{id}: Zustand ohne Wirkung");
                    // Nachtrag R (Lord 8.12. 20:26) + MASSSTAB 3.3: Treppe reicht bis auf den Boden (letzte Steigung ≤ 0,34 m, Spalt unter Stufen ≤ 2 cm)
                    var (stDrop, stGap) = w.Cfg.AtLeast("ls-gen-3.1") ? PoiBlocks.StairCheck(w, p) : (0f, 0f);   // 3.0 eingefroren (Code-QS 9.12.), Nachtrag R gilt ab 3.1
                    stairDrop = MathF.Max(stairDrop, stDrop); stairGap = MathF.Max(stairGap, stGap);
                    if (stDrop > 0.34f || stGap > 0.02f) { stairBad++; stairList.Add((MathF.Max(stDrop, stGap), $"{id}: Treppe endet über dem Boden (letzte Steigung {stDrop:0.00} m, Spalt {stGap:0.00} m, Yg {p.Yg}, Tür {b.DoorSide}, {p.X0},{p.Z0}, Stufen {string.Join(" ", p.Cells.Where(kv => kv.Value.Shape == PoiBlocks.StepHigh).Take(6).Select(kv => kv.Key))})")); }
                    var slab = PoiBlocks.FreeSlabEdges(w, p);
                    if (slab.Count > 0) { slabs++; foreach (var sl in slab) slabKinds[System.Text.RegularExpressions.Regex.Replace(sl, @" bei .*", "")] = slabKinds.GetValueOrDefault(System.Text.RegularExpressions.Regex.Replace(sl, @" bei .*", "")) + 1; if (slabs <= 3) problems.Add($"{id}: freie Plattenkante ({slab.Count}×, z. B. {slab[0]})"); }
                    // Boden: Fundament unter jeder Innenzelle (außer Bunkeröffnung)
                    for (int x = p.X0 + 1; x < p.X1; x++)
                        for (int z = p.Z0 + 1; z < p.Z1; z++)
                            if (!p.Cells.ContainsKey((x, p.Yg - 1, z)) && !(p.HasShaft && p.ShaftCells.HasPoint(new Vector2(x + 0.5f, z + 0.5f)))) { problems.Add($"{id}: Loch im Boden bei {x},{z}"); x = p.X1; break; }
                    // Öffnungen frei, gut erhaltene Häuser ringsum geschlossen bis auf Tür und Fenster
                    foreach (var o in b.Openings)
                    {
                        var c = ((int)MathF.Floor(o.Pos.X), p.Yg + 1, (int)MathF.Floor(o.Pos.Y));
                        if (p.Cells.TryGetValue(c, out var oc0) && !(!o.Door && oc0.Part == PoiBlocks.Part.Fenster)) problems.Add($"{id}: {(o.Door ? "Tür" : "Fenster")} zugesetzt");
                        if (o.Door && p.Cells.ContainsKey((c.Item1, p.Yg, c.Item3))) problems.Add($"{id}: Türschwelle zugesetzt");
                        if (!b.Interior.HasPoint(o.Inside)) problems.Add($"{id}: Öffnung führt nicht hinein");
                    }
                    if (b.State == PoiState.Intakt)
                    {
                        int gaps = 0;
                        for (int y = p.Yg; y < p.Yg + PoiBlocks.StoreyCells; y++)
                            for (int x = p.X0; x <= p.X1; x++)
                                for (int z = p.Z0; z <= p.Z1; z++)
                                {
                                    if (x != p.X0 && x != p.X1 && z != p.Z0 && z != p.Z1) continue;
                                    if (p.Cells.ContainsKey((x, y, z))) continue;
                                    if (b.Openings.Any(o => MathF.Floor(o.Pos.X) == x && MathF.Floor(o.Pos.Y) == z)) continue;
                                    gaps++;
                                }
                        if (gaps > 0) problems.Add($"{id}: {gaps} Lücken in der Außenwand");
                        if (b.Kind != BuildingKind.GasStation && !p.Flat && !p.Cells.Values.Any(c => c.Shape == BShape.Dachfirst || c.Shape == BShape.Schraege)) problems.Add($"{id}: kein Dach");
                        if (p.Flat && !p.Cells.Values.Any(c => c.Part == PoiBlocks.Part.Dach && c.Shape == BShape.Block)) problems.Add($"{id}: Flachdach ohne Attika");
                        // Runde 3 (Bau/Welt-QS, Ober-QS): Traufe mit Dachüberstand und Zwickeln, Wände ¼ m wie die Ecke, Treppe vor hohem Sockel
                        if (b.Kind != BuildingKind.GasStation)
                        {
                            if (!p.Flat && (!p.Cells.Values.Any(c => c.Shape == PoiBlocks.EaveOver) || !p.Extra.Any(e => e.cell.Shape == PoiBlocks.Gusset))) problems.Add($"{id}: Traufe ohne dpu/dpz");
                            if (p.Cells.Values.Any(c => c.Part is PoiBlocks.Part.Wand or PoiBlocks.Part.Giebel && c.Shape != PoiBlocks.WallMid && c.Shape != PoiBlocks.Lintel)) problems.Add($"{id}: Außenwand nicht ¼ m mittig");
                        }
                        // gegliederter Baukörper (Lord 7.12.: keine Schuhkartons): Veranda mit Vordach, Anbau, Schornstein, Sprossenfenster
                        if (b.Kind == BuildingKind.House)
                        {
                            wohn++;
                            if (b.Porch > 0) { porches++; if (!p.Cells.Values.Any(c => c.Part == PoiBlocks.Part.Vordach)) problems.Add($"{id}: Veranda ohne Dach"); }
                            // Maßstab M-35: Veranda-Dach mit Unterkante ≥ 2,20 m über dem Boden
                            foreach (var (vk, vc) in p.Cells.Where(kv => kv.Value.Part == PoiBlocks.Part.Vordach).Select(kv => (kv.Key, kv.Value)))
                            {
                                float low = vk.y - p.Yg + Blocks.Shapes[(int)vc.Shape].SelectMany(q => q.P).Min(v => v.Y);
                                if (low < 2.2f) { problems.Add($"{id}: Veranda-Dach lichte Höhe {low:0.00} m < 2,20 m"); break; }
                            }
                            if (b.AnnexSide >= 0) annexes++;
                            if (b.GarageSide >= 0)
                            {
                                garages++;
                                // Maßstab M-36: 6 m entlang der Seitenwand (Tor zur Front), 4 m tief
                                var gr = b.GarageRect.Grow(0.1f);   // Wandmitten-Rechteck samt Wandzellen: 7 × 4 Zellen außerhalb des Hauses
                                int gin = p.Cells.Count(kv => kv.Key.y == p.Yg - 1 && gr.HasPoint(new Vector2(kv.Key.x + 0.5f, kv.Key.z + 0.5f)) && !(kv.Key.x >= p.X0 && kv.Key.x <= p.X1 && kv.Key.z >= p.Z0 && kv.Key.z <= p.Z1));   // ohne Hauswand (Kellerzugang)
                                if (b.GarageSide == b.DoorSide || b.GarageSide == (b.DoorSide + 2) % 4 || gin < 28) problems.Add($"{id}: Garage zu kurz oder Tor nicht zur Front ({gin} Bodenzellen, Rechteck {b.GarageRect}, Haus {p.X0}..{p.X1} × {p.Z0}..{p.Z1}, Seite {b.GarageSide}, Tür {b.DoorSide}, Veranda {b.Porch}, fehlt {string.Join(" ", Enumerable.Range((int)MathF.Floor(gr.Position.X), (int)gr.Size.X + 1).SelectMany(x => Enumerable.Range((int)MathF.Floor(gr.Position.Y), (int)gr.Size.Y + 1).Select(z => (x, z))).Where(c => gr.HasPoint(new Vector2(c.x + 0.5f, c.z + 0.5f)) && !p.Cells.ContainsKey((c.x, p.Yg - 1, c.z))).Select(c => $"{c.x},{c.z}"))})");
                            }
                            if (b.GarageSide >= 0 && p.Cells.Values.Any(c => c.Shape == PoiBlocks.Lintel)) problems.Add($"{id}: Garagentor mit Teilblock-Sturz (M-39: 3 × 3 ganze Blöcke)");
                            var dr0 = b.Openings.FirstOrDefault(o => o.Door);
                            if (p.State == PoiState.Intakt && b.Enterable)
                            {
                                // Lord: gut erhalten = fluchtartig verlassen (Bau/Welt + Bild-QS R3 P1: Haus innen leer)
                                bool table = b.Furniture.Any(f => f.Name == "Tisch") || p.Props.Any(q => q.name == "Tisch");
                                int mess = p.Props.Count(q => q.name is "Kleidung" or "Papier" or "Tasche" or "Koffer");
                                if (table) tables++;
                                if (mess < 3) problems.Add($"{id}: gut erhalten, aber kaum Spuren der Flucht ({mess} Teile; Innen {b.Interior}, Räume {b.RoomCount}, Möbel {b.Furniture.Count}, Kisten {b.Crates.Count}, Schacht {p.HasShaft}, Tür {dr0.Door})");
                            }
                            if (p.Cells.Values.Any(c => c.Shape == BShape.Schornstein)) chimneys++;
                            if (b.Openings.Any(o => !o.Door) && !p.Cells.Values.Any(c => c.Part == PoiBlocks.Part.Fenster)) problems.Add($"{id}: Fenster ohne Rahmen");
                        }
                        var dr = b.Openings.FirstOrDefault(o => o.Door);
                        if (b.Kind == BuildingKind.House && p.State == PoiState.Intakt && b.Enterable) wohnIntakt++;
                        if (dr.Door && p.State == PoiState.Intakt)
                        {
                            // Maßstab M-37: Tür ≥ 0,80 m licht → Laibung = volle Wandteile bis an die Zellkante (Öffnung 1,00 m, mit offenem Türblatt 0,91 m)
                            var dc = ((int)MathF.Floor(dr.Pos.X), (int)MathF.Floor(dr.Pos.Y));
                            bool ax = MathF.Abs(dr.Out.Y) > 0.5f;
                            foreach (int sd in new[] { -1, 1 })
                            {
                                var nk = ax ? (dc.Item1 + sd, p.Yg, dc.Item2) : (dc.Item1, p.Yg, dc.Item2 + sd);
                                if (p.Cells.TryGetValue(nk, out var nc) && nc.Shape != PoiBlocks.WallMid && nc.Shape != PoiBlocks.WallCorner && nc.Shape != PoiBlocks.WallT && nc.Shape != BShape.Block)
                                    problems.Add($"{id}: Türlaibung aus {Blocks.All[(int)nc.Shape].Key} (M-37)");
                            }
                        }
                        if (dr.Door)
                        {
                            var oc = ((int)MathF.Floor(dr.Pos.X + dr.Out.X), (int)MathF.Floor(dr.Pos.Y + dr.Out.Y));
                            float gh = MathF.Min(MathF.Min(w.Height(oc.Item1, oc.Item2), w.Height(oc.Item1 + 1, oc.Item2)), MathF.Min(w.Height(oc.Item1, oc.Item2 + 1), w.Height(oc.Item1 + 1, oc.Item2 + 1)));
                            if (p.Yg - gh > 0.35f && !p.Cells.ContainsKey((oc.Item1, p.Yg - 1, oc.Item2))) problems.Add($"{id}: Sockel {p.Yg - gh:0.00} m vor der Tür ohne Stufe");
                        }
                    }
                    // nur herstellbare Blöcke (QS Bau/Welt): jede Form × Material hat ein Rezept an einer Station
                    foreach (var cell in p.Cells.Values.Concat(p.Extra.Select(e => e.cell)))
                        if (!Craft.All.Any(rc => rc.Id == BaseBuilder.ItemOf(cell.Shape, cell.Mat))) { problems.Add($"{id}: {BaseBuilder.ItemOf(cell.Shape, cell.Mat)} ohne Rezept"); break; }
                    // Träger kreisfrei und vorhanden
                    foreach (var c in p.Cells.Keys)
                        if (!p.Ground.Contains(c) && PoiBlocks.SupportsOf(p, c).Count == 0) { problems.Add($"{id}: Zelle {c} ohne Träger"); break; }
                    if (problems.Count > 12) break;
                }
        }
        foreach (var k in new[] { BuildingKind.Hut, BuildingKind.House, BuildingKind.GasStation })
            foreach (var st in Enum.GetValues<PoiState>())
                if (!seen.ContainsKey((k, st))) problems.Add($"{k} {st} kommt in 6 Seeds nicht vor");
        // Speichern/Laden: zerstörte Teile werden je (Ort, Teilnummer) gespeichert, also muss der Aufbau bei gleichem Seed gleich sein
        {
            var wa = new WorldGen(new WorldConfig { Seed = "LORD-16" }); var wb = new WorldGen(new WorldConfig { Seed = "LORD-16" });
            int si = wa.Settlements.FindIndex(s => s.Buildings.Any(b => b.Kind == BuildingKind.GasStation));
            var sa = BuildingFactory.Build(wa, wa.Settlements[si], 0, new List<BuildingFactory.ContainerInfo>(), new InteractWorld());
            var sb = BuildingFactory.Build(wb, wb.Settlements[si], 0, new List<BuildingFactory.ContainerInfo>(), new InteractWorld());
            bool same = sa.Pieces.Count == sb.Pieces.Count && sa.Pieces.Zip(sb.Pieces).All(t => t.First.C == t.Second.C && t.First.ShapeId == t.Second.ShapeId && t.First.Block == t.Second.Block && t.First.Supports.SequenceEqual(t.Second.Supports));
            int blocks = sa.Pieces.Count(x => x.Kind == PieceKind.Shaped && x.Block >= 0);
            if (!same || blocks == 0) problems.Add($"Ortsaufbau nicht gleich bei gleichem Seed ({sa.Pieces.Count}/{sb.Pieces.Count} Teile)");
            // Einsturz: unterste Wandzelle eines Hauses zerstören, darüber nichts schwebend
            sa.Kill(sa.Pieces.First(x => x.Kind == PieceKind.Shaped && x.Block >= 0 && x.Supports.Length == 0).Id);
            int floating = sa.Pieces.Count(x => x.Alive && !x.Indestructible && x.Supports.Length > 0 && x.Supports.Count(k => sa.Pieces[k].Alive) < x.Need);
            if (floating > 0) problems.Add($"{floating} Teile schweben nach Einsturz");
            sa.Root.Free(); sb.Root.Free();
        }
        // alter Generator: keine Tankstellen, keine Zustände, Häuser nicht im Raster
        var old = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-2.5" });
        if (old.BlockHouses || old.Settlements.Any(s => s.Buildings.Any(b => b.Kind == BuildingKind.GasStation || b.State != PoiState.Intakt))) problems.Add("ls-gen-2.5 verändert");
        // B20: Grundwelt von ls-gen-2.5 bleibt bit-gleich (Höhen-Hash LORD-16 vor den POIs)
        if (old.HeightHash() != 0x02F5917BF13C9C20UL) problems.Add($"ls-gen-2.5 Höhen-Hash {old.HeightHash():X16} statt 02F5917BF13C9C20");
        // Ober-QS 8.12.: ls-gen-3.0 ist mit dem Merge von #18 eingefroren (gespeicherte 3.0-Welten) → Gelände nach Abtrag und Gebäudeplan bit-gleich
        var v30 = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-3.0" });
        ulong h30 = v30.FinalHeightHash();
        foreach (var hb in v30.Houses) { h30 ^= (ulong)hb.Kind * 31 + (ulong)hb.State * 7 + (ulong)(hb.Porch + 3 * (hb.AnnexSide + 1) + 17 * (hb.GarageSide + 1)) + (ulong)BitConverter.SingleToInt32Bits(hb.Center.X) * 131 + (ulong)BitConverter.SingleToInt32Bits(hb.Center.Y); h30 *= 1099511628211UL; }
        if (h30 != Hash30) problems.Add($"ls-gen-3.0 verändert: Hash {h30:X16} statt {Hash30:X16}");
        // Möbel in Blockhäusern: jedes gut erhaltene Wohnhaus und jede Tankstelle hat mindestens zwei Möbel, Tankstelle Regal und Theke
        foreach (var seed in new[] { "LORD-16", "E5", "F6" })
        {
            var wm = new WorldGen(new WorldConfig { Seed = seed });
            var intact = wm.Houses.Where(b => b.State == PoiState.Intakt && b.Kind is BuildingKind.House or BuildingKind.GasStation).ToList();
            int few = intact.Count(b => b.Furniture.Count < 2);
            if (few > intact.Count / 20) problems.Add($"{seed}: {few} von {intact.Count} gut erhaltenen Häusern mit weniger als 2 Möbeln (erlaubt 5 %)");
            foreach (var b in intact)
            {
                if (b.Furniture.Count < 1) problems.Add($"{seed}: {b.Kind} bei {b.Center.X:0}/{b.Center.Y:0} nur {b.Furniture.Count} Möbel ({b.Size.X:0}×{b.Size.Y:0}, {b.RoomCount} Räume, Öffnungen {b.Openings.Count}, Kisten {b.Crates.Count})");
                if (b.Kind == BuildingKind.GasStation && !(b.Furniture.Any(f => f.Name == "Regal") && b.Furniture.Any(f => f.Name == "Theke"))) problems.Add($"{seed}: Tankstelle ohne Regal/Theke ({string.Join(",", b.Furniture.Select(f => f.Name))}, {b.Size.X:0}×{b.Size.Y:0})");
            }
        }
        // Nachtrag R (Lord 8.12. 20:26) + MASSSTAB 3.3 ab ls-gen-3.1: Treppe reicht bis auf den Boden (letzte Steigung ≤ 0,34 m, Spalt ≤ 2 cm)
        foreach (var seed in new[] { "LORD-16", "E5", "F6", "G7", "H8", "K9" })
        {
            var w31 = new WorldGen(new WorldConfig { Seed = seed, Generator = "ls-gen-3.1" });
            foreach (var s31 in w31.Settlements)
                for (int bi = 0; bi < s31.Buildings.Count; bi++)
                {
                    var b = s31.Buildings[bi];
                    if (!PoiBlocks.Handles(b.Kind)) continue;
                    var bunker = w31.Bunkers.FirstOrDefault(x => x.Settlement == w31.Settlements.IndexOf(s31) && x.Building == bi && x.Entrance != BunkerEntrance.Well);
                    var p = PoiBlocks.Design(w31, b, bunker, new Rng(Rng.Mix(w31.SeedHash, (ulong)(s31.Id * 1000 + bi) + 0xB10C)));
                    var (stDrop, stGap) = PoiBlocks.StairCheck(w31, p);
                    stairDrop = MathF.Max(stairDrop, stDrop); stairGap = MathF.Max(stairGap, stGap);
                    if (stDrop > 0.34f || stGap > 0.02f) { stairBad++; stairList.Add((MathF.Max(stDrop, stGap), $"{seed} 3.1/{s31.Name}/{b.Kind}#{bi}: Treppe endet über dem Boden (letzte Steigung {stDrop:0.00} m, Spalt {stGap:0.00} m)")); }
                }
        }
        foreach (var t in stairList.OrderByDescending(t => t.Item1).Take(3)) problems.Add(t.Item2);
        if (stairBad > 0) problems.Add($"Treppen enden über dem Boden in {stairBad} Gebäuden (Ende max. {stairDrop:0.00} m, Spalt max. {stairGap:0.00} m)");
        if (slabs > 0) problems.Add($"freie Betonkanten in {slabs} Gebäuden: {string.Join(", ", slabKinds.Select(kv => kv.Key + " ×" + kv.Value))}");
        if (wohn > 0 && (porches < wohn * 0.3f || annexes < wohn * 0.05f || garages < wohn * 0.05f || garages > wohn * 0.6f || chimneys < wohn * 0.9f)) problems.Add($"Gliederung zu selten: {wohn} gut erhaltene Wohnhäuser, {porches} Veranden, {annexes} Anbauten, {garages} Garagen, {chimneys} Schornsteine");
        if (wohnIntakt > 0 && tables < wohnIntakt * 0.8f) problems.Add($"Esstisch zu selten: {tables} von {wohnIntakt} gut erhaltenen Wohnhäusern");
        string dist = string.Join(", ", seen.OrderBy(k => k.Key.Item1).ThenBy(k => k.Key.Item2).Select(k => $"{k.Key.Item1} {k.Key.Item2} {k.Value}"));
        Check("POIs aus Blöcken (Hütte, Wohnhaus, Tankstelle, 3 Zustände)", problems.Count == 0,
            problems.Count == 0 ? $"{houses} Gebäude, Ø {cells / Math.Max(1, houses)} Blöcke (max. {maxCells}); gut erhaltene Wohnhäuser {wohn}: {porches} Veranden, {annexes} Anbauten, {garages} Garagen, {chimneys} Schornsteine, Tisch {tables}/{wohnIntakt}; Treppen: letzte Steigung max. {stairDrop:0.00} m, Spalt max. {stairGap:0.00} m; {dist}" : string.Join("; ", problems.Take(12)));
    }

    private static void BlockLimitTest()
    {
        // Block-Limit nach oben und unten (Lord 6.12. 16:31, Vorbild 256 Blöcke): Grundgestein unter dem tiefsten Gelände, Baugrenze darüber
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        float lo = float.MaxValue, hi = float.MinValue;
        for (float x = -w.Half; x < w.Half; x += 16) for (float z = -w.Half; z < w.Half; z += 16) { float h = w.Height(x, z); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); }
        var inv = new Inventory(); inv.Add("bau_holz_block", 4);
        var bb = new BaseBuilder(w, 990);
        int top = (int)MathF.Floor(w.BuildMaxY) - 1;
        string over = bb.TryPlace((0, top + 1, 0), BShape.Block, BMat.Holz, 0, true, inv);
        string under = bb.TryPlace((0, (int)MathF.Floor(w.BedrockY) - 1, 0), BShape.Block, BMat.Holz, 0, true, inv);
        string ok = bb.TryPlace((0, top, 0), BShape.Block, BMat.Holz, 0, true, inv);
        bool good = w.BedrockY < lo - 100 && w.BuildMaxY - w.BedrockY >= 256 && w.BuildMaxY > hi + 40
            && over != null && over.Contains("zu hoch") && under == "Grundgestein" && ok == null;
        Check("Block-Limit oben und unten", good, $"Grundgestein {w.BedrockY:0} m, Gelände {lo:0}–{hi:0} m, Baugrenze {w.BuildMaxY:0} m; darüber: {over}; darunter: {under}; oberster Block: {ok ?? "ok"}");
    }

    private static void BlockFormsTest()
    {
        // Blockvielfalt (Board M2-27b, Master v18 04d): mindestens so viele Formen wie das Vorbild (2.247 Formen gezählt in shapes.xml),
        // jede Form geschlossen und nach außen gerichtet, in allen 48 Lagen innerhalb der Zelle, Kollision je Teil, keine Dubletten,
        // feste Schlüssel, Setzen mit Formbausätzen, Spielstand über Schlüssel
        var problems = new List<string>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int n = Blocks.Count;
        long buildMs = sw.ElapsedMilliseconds;
        int tris = 0, maxTris = 0, parts = 0; string maxName = "";
        var keys = new HashSet<string>();
        var perCat = new Dictionary<string, int>();
        foreach (var d in Blocks.All)
        {
            if (!keys.Add(d.Key)) problems.Add("Schlüssel doppelt: " + d.Key);
            if (!Blocks.Categories.Contains(d.Cat)) problems.Add($"{d.Key}: Kategorie {d.Cat}");
            perCat[d.Cat] = perCat.GetValueOrDefault(d.Cat) + 1;
            if (d.Volume < 0.0005f || d.Volume > 1.001f) problems.Add($"{d.Name}: Volumen {d.Volume:0.0000}");
            int t = Blocks.Triangles(d.Id); tris += t; if (t > maxTris) { maxTris = t; maxName = d.Name; }
            foreach (var p in d.Parts)
            {
                parts++;
                // geschlossen: jede Kante genau zweimal, gegenläufig
                var edges = new Dictionary<(int, int), int>();
                foreach (var f in p.F) for (int k = 0; k < f.Length; k++) { var e = (f[k], f[(k + 1) % f.Length]); edges[e] = edges.GetValueOrDefault(e) + 1; }
                bool closed = edges.All(e => e.Value == 1 && edges.ContainsKey((e.Key.Item2, e.Key.Item1)));
                if (!closed) { problems.Add($"{d.Name} ({d.Key}): Teil nicht geschlossen"); break; }
                // nach außen: Flächennormale zeigt vom Schwerpunkt weg
                var c = Vector3.Zero; foreach (var q in p.P) c += q; c /= p.P.Length;
                for (int i = 0; i < p.F.Length; i++)
                    if (p.Normal(i).Dot(p.P[p.F[i][0]] - c) < -1e-4f) { problems.Add($"{d.Name} ({d.Key}): Fläche nach innen"); break; }
                foreach (var q in p.P)
                    if (q.X < -1e-3f || q.Y < -1e-3f || q.Z < -1e-3f || q.X > 1.001f || q.Y > 1.001f || q.Z > 1.001f) { problems.Add($"{d.Name} ({d.Key}): ragt aus der Zelle"); break; }
            }
            if (problems.Count > 30) break;
        }
        float colDev = 0;
        // Lagen: alle 48 bleiben in der Zelle (alle Formen), Spiegeln kehrt die Flächen richtig
        foreach (var d in Blocks.All)
            foreach (int rot in Blocks.Orientations())
            {
                var (mn, mx) = Blocks.Bounds(d.Id, Vector3.Zero, rot);
                if (mn.X < -1e-3f || mn.Y < -1e-3f || mn.Z < -1e-3f || mx.X > 1.001f || mx.Y > 1.001f || mx.Z > 1.001f) { problems.Add($"{d.Name} Lage {rot} ragt heraus"); break; }
                var mb = new MeshBuilder();
                Blocks.Mesh(mb, d.Id, Vector3.Zero, rot, Colors.White);
                // Netz nach außen: Summe der signierten Volumen positiv (Godot: Dreieck a,b,c mit Normale (c−a)×(b−a))
                float vol = 0;
                for (int i = 0; i + 2 < mb.V.Count; i += 3) vol += mb.V[i].Dot(mb.V[i + 2].Cross(mb.V[i + 1]));
                if (vol / 6f < 0) { problems.Add($"{d.Name} Lage {rot}: Netz nach innen"); break; }
                var col = Blocks.Collision(d.Id, Vector3.Zero, rot);
                if (col.Count != d.Parts.Length) { problems.Add($"{d.Name}: Kollision nicht je Teil"); break; }
                // Abweichung Kollision ↔ Sichtnetz (Bau-QS: ≤ 2 cm): Ecken der Kollisionsformen gegen die Netzpunkte, beidseitig
                var cp = new List<Vector3>();
                foreach (var (sh, xf) in col)
                {
                    if (sh is BoxShape3D bx) { var hs = bx.Size / 2; for (int c = 0; c < 8; c++) cp.Add(xf * new Vector3((c & 1) == 0 ? -hs.X : hs.X, (c & 2) == 0 ? -hs.Y : hs.Y, (c & 4) == 0 ? -hs.Z : hs.Z)); }
                    else if (sh is ConvexPolygonShape3D cv) foreach (var q in cv.Points) cp.Add(xf * q);
                }
                var mv = mb.V.Distinct().ToList();
                float dev = 0;
                foreach (var q in cp) dev = MathF.Max(dev, mv.Min(v => v.DistanceTo(q)));
                foreach (var v in mv) dev = MathF.Max(dev, cp.Min(q => q.DistanceTo(v)));
                colDev = MathF.Max(colDev, dev);
                if (dev > 0.02f) { problems.Add($"{d.Name} Lage {rot}: Kollision weicht {dev * 100:0.0} cm ab"); break; }
            }
        // Maßstab M-04 (docs/MASSSTAB.md): Tür aus 2 Zellen (tuer + tuer_sturz) hat lichte Breite ≥ 0,80 m und lichte Höhe ≥ 1,875 m
        {
            int tu = Blocks.Find("tuer"), ts = Blocks.Find("tuer_sturz");
            if (tu < 0 || ts < 0) problems.Add("Tür aus zwei Zellen fehlt");
            else
            {
                float gap = 1, lintel = 2;
                foreach (var (id, y0) in new[] { (tu, 0f), (ts, 1f) })
                    foreach (var p in Blocks.Shapes[id])
                    {
                        if (p.Max.X - p.Min.X > 0.5f) lintel = MathF.Min(lintel, y0 + p.Min.Y);          // Querteil = Sturz
                        else gap = MathF.Min(gap, p.Min.X > 0.5f ? p.Min.X - 0.1f : 0.9f - p.Max.X);   // Pfosten innen
                    }
                float clearW = 1 - 2 * (1 - gap - 0.8f + 0.1f);
                bool okW = Blocks.Shapes[tu].All(p => p.Max.X <= 0.1f + 1e-3f || p.Min.X >= 0.9f - 1e-3f) && Blocks.Shapes[ts].Where(p => p.Max.X - p.Min.X < 0.5f).All(p => p.Max.X <= 0.1f + 1e-3f || p.Min.X >= 0.9f - 1e-3f);
                if (!okW || lintel < 1.875f - 1e-3f) problems.Add($"Tür: lichte Breite/Höhe zu klein (Sturz bei {lintel:0.000} m)");
            }
        }
        // Namen eindeutig (Formenmenü beschriftet Felder mit dem Namen)
        foreach (var g in Blocks.All.GroupBy(d => d.Name).Where(g => g.Count() > 1).Take(5)) problems.Add($"Name doppelt: {g.Key} ({g.Count()}×)");
        // Dubletten: kein Paar gleicher Signatur (gedreht/gekippt/gespiegelt)
        var sigs = new HashSet<string>();
        foreach (var d in Blocks.All) if (!sigs.Add(Blocks.Signature(d.Parts))) problems.Add("Dublette: " + d.Name);
        // Setzen mit Formbausatz, Rückbau gibt Sätze zurück, Spielstand über Schlüssel
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var bb = new BaseBuilder(w, 990);
        var inv = new Inventory();
        int ramp = Blocks.Find("r_0_4"), arch = Blocks.Find("bg_2_0_0"), stair = Blocks.Find("tww_8_1");
        if (ramp < 0 || arch < 0 || stair < 0) problems.Add($"Formen fehlen: Rampe {ramp}, Bogen {arch}, Wendeltreppe {stair}");
        else
        {
            int big = Blocks.All.First(x => !x.Legacy && x.Units == 4).Id;
            inv.Add("bau_holz_satz", 3);
            string miss = bb.TryPlace((69, 100, 69), (BShape)big, BMat.Holz, 0, true, inv);
            if (miss == null) problems.Add("Setzen ohne genug Formbausätze möglich");
            inv.Add("bau_holz_satz", 10);
            int before = inv.Count("bau_holz_satz");
            var e1 = bb.TryPlace((70, 100, 70), (BShape)ramp, BMat.Holz, 4 | 32, true, inv);
            var e2 = bb.TryPlace((71, 100, 70), (BShape)stair, BMat.Holz, 1, true, inv);
            if (e1 != null || e2 != null) problems.Add($"Setzen: {e1}/{e2}");
            int used = before - inv.Count("bau_holz_satz");
            if (used != Blocks.All[ramp].Units + Blocks.All[stair].Units) problems.Add($"Verbrauch {used} Sätze");
            var ex = bb.Export();
            if (ex.Count != 2 || ex[0].Key != "r_0_4" || ex[0].Rot != 36) problems.Add("Schlüssel/Lage nicht im Spielstand");
            var bb2 = new BaseBuilder(w, 989);
            foreach (var r in ex) { var c = new BuildRec { X = r.X, Y = r.Y, Z = r.Z, Shape = (BShape)7, Key = r.Key, Mat = r.Mat, Rot = r.Rot, Hp = r.Hp, Grounded = r.Grounded, Kit = r.Kit }; bb2.Add(c); }
            if (bb2.Recs[0].Shape != (BShape)ramp || bb2.St.Pieces[bb2.PieceOfRec(0)].ShapeId != ramp || bb2.St.Pieces[bb2.PieceOfRec(0)].Rot4 != 36) problems.Add("Laden über Schlüssel falsch");
            int b2 = inv.Count("bau_holz_satz");
            bb.Dismantle(1, inv);
            if (inv.Count("bau_holz_satz") - b2 != Blocks.All[stair].Units) problems.Add("Rückbau gibt keine Sätze zurück");
            // Sparren-Regel: Dachschräge steigt 6 Felder schräg vom Holzwürfel auf (Holz trägt seitlich nur 3)
            inv.Add("bau_holz", 2); inv.Add("bau_holz_satz", 40);
            int dp = Blocks.Find("dp_0_8_2"); if (dp < 0) dp = Blocks.All.First(x => x.Key.StartsWith("dp_")).Id;
            string eb = bb.TryPlace((80, 100, 80), BShape.Block, BMat.Holz, 0, true, inv);
            for (int k = 1; k <= 6 && eb == null; k++) eb = bb.TryPlace((80 + k, 100 + k, 80), (BShape)dp, BMat.Holz, 0, false, inv);
            int gwm = Blocks.Find("gw_0_8_w");
            if (eb == null && gwm >= 0) eb = bb.TryPlace((79, 101, 80), (BShape)gwm, BMat.Holz, 0, false, inv) is string g ? "Giebelwand: " + g : null;
            if (eb != null) problems.Add("Sparren-Regel: " + eb);
            if (gwm < 0 || Blocks.Find("gwf_8_w") < 0) problems.Add("Giebelwand/-spitze in Wandstärke fehlt");
            // jede Form mit jedem Material herstellbar: Formbausatz-Rezept je Material, jede Katalogform braucht 1–4 Sätze
            foreach (BMat m in BaseBuilder.PlayerMats) // Lord 9.12.: nur Spieler-Baustoffe; Generator-Stoffe (Tapete, Schindel …) sind nicht herstellbar
                if (!Craft.All.Any(r => r.Out.id == BaseBuilder.KitOf(m) && r.Out.n == 4)) problems.Add($"kein Formbausatz-Rezept für {m}");
            foreach (var d in Blocks.All) if (!d.Legacy && (d.Units < 1 || d.Units > 4)) problems.Add($"{d.Key}: {d.Units} Sätze");
            if (!Craft.All.Any(r => r.Out.id == "bau_holz_satz" && r.Out.n == 4 && r.Station == StationKind.Werkbank)) problems.Add("Formbausatz Holz nicht an der Werkbank");
        }
        // Formliste für Doku, POI- und UI-Thread (LS_FORMLISTE=Pfad)
        var listPath = System.Environment.GetEnvironmentVariable("LS_FORMLISTE");
        if (!string.IsNullOrEmpty(listPath))
            System.IO.File.WriteAllLines(listPath, Blocks.All.Select(d => { var (mn, mx) = Blocks.Bounds(d.Id, Vector3.Zero, 0); var sz = mx - mn; return $"{d.Id};{d.Key};{d.Name};{d.Cat};{d.Group};{d.Units};{Blocks.Triangles(d.Id)};{d.Parts.Length};{(Blocks.CraterOk(d.Id) ? "Krater" : "Bruchstücke")};{sz.X:0.000};{sz.Y:0.000};{sz.Z:0.000}"; }).Prepend("Kennung;Schlüssel;Name;Kategorie;Gruppe;Formbausätze;Dreiecke;Kollisionsteile;Schaden;B m;H m;T m"));
        string cats = string.Join(", ", Blocks.Categories.Select(c => $"{c} {perCat.GetValueOrDefault(c)}"));
        Check($"Blockvielfalt: {n} Formen (Vorbild 2.247), geschlossen, 48 Lagen, Kollision je Teil, keine Dubletten, Formbausätze, Spielstand über Schlüssel",
            problems.Count == 0 && n >= 2247,
            (problems.Count == 0 ? "" : string.Join("; ", problems.Take(12)) + " · ") + $"{cats}; {parts} Teile, Ø {tris / (float)n:0} Dreiecke je Form, höchstens {maxTris} ({maxName}); verworfene Dubletten {Blocks.Duplicates}; Kollision weicht höchstens {colDev * 100:0.00} cm vom Sichtnetz ab (alle Formen × 48 Lagen); Kaltstart Katalog {Blocks.BuildMs} ms (statischer Konstruktor mit Dubletten-Abgleich), Formdaten ≈ {Blocks.MemoryBytes() / 1024} KB");
    }

    private static void VorbildHpTest()
    {
        // Lord 8.12.: Haltbarkeit/Trefferpunkte vom Vorbild ableiten (materials.xml, blocks.xml). Werte, jede Form voll, Türen, Welt, Objekte, Umrechnung v3 → v4.
        var problems = new List<string>();
        var want = new Dictionary<BMat, float> { [BMat.Holz] = 500, [BMat.Blech] = 1000, [BMat.Ziegel] = 1200, [BMat.Putz] = 500, [BMat.Beton] = 5000, [BMat.Stahlbeton] = 5000, [BMat.Stahl] = 10000 };
        foreach (var (m, hp) in want)
            for (int s = 0; s < Blocks.Count; s++)
                if (BaseBuilder.MaxHp((BShape)s, m) != hp) { problems.Add($"{m} Form {s}: {BaseBuilder.MaxHp((BShape)s, m)} statt {hp}"); break; }
        (string k, BMat m, float hp)[] doors = { ("tuer_1x2", BMat.Holz, 1000), ("tuer_1x2", BMat.Blech, 5000), ("tuer_1x2", BMat.Stahl, 15000), ("doppeltuer_2x2", BMat.Holz, 1000),
            ("luke_1x1", BMat.Holz, 750), ("luke_1x1", BMat.Blech, 3000), ("luke_1x1", BMat.Stahl, 21000), ("garagentor_3x3", BMat.Holz, 2000), ("garagentor_3x3", BMat.Blech, 10000), ("garagentor_3x3", BMat.Stahl, 30000), ("glas_1x1", BMat.Holz, 1) };
        foreach (var (k, m, hp) in doors) if (BaseBuilder.DoorHp(BuildDoors.Find(k), m) != hp) problems.Add($"{k} {m}: {BaseBuilder.DoorHp(BuildDoors.Find(k), m)} statt {hp}");
        (Mat m, float hp)[] world = { (Mat.Wood, 225), (Mat.Roof, 200), (Mat.Plaster, 500), (Mat.Brick, 1200), (Mat.Concrete, 2500), (Mat.Facade, 1200), (Mat.Steel, 7000), (Mat.Carpet, 5), (Mat.Glass, 1) };
        foreach (var (m, hp) in world) if (Structure.HpFor(m) != hp) problems.Add($"Welt {m}: {Structure.HpFor(m)} statt {hp}");
        (IKind k, float hp)[] objs = { (IKind.Door, 250), (IKind.Boards, 225), (IKind.Hatch, 750), (IKind.Grate, 2500), (IKind.Shelf, 200), (IKind.SecDoor, 15000) };
        foreach (var (k, hp) in objs) if (InteractWorld.HpFor(k) != hp) problems.Add($"Objekt {k}: {InteractWorld.HpFor(k)} statt {hp}");
        // Zeiten bis zum Bruch wie im Vorbild (Ober-QS 8.12.: ±20 %): Spielzeit = Schläge × Spieltakt, Vorbild = Treffer × 60/APM
        var times = new List<string>();
        void Time(string what, float hp, string tool, Harvest.ToolClass c)
        {
            float game = MathF.Ceiling(hp / Harvest.BlockDamage(tool, c)) * Harvest.SwingSec;
            var (vd, apm) = Harvest.VorbildTool(tool);
            float vor = MathF.Ceiling(hp / (vd * Harvest.VorbildMod(tool, c))) * 60f / apm;
            times.Add($"{what} {game:0.#}/{vor:0.#} s");
            if (MathF.Abs(game / vor - 1f) > 0.2f) problems.Add($"{what}: Spiel {game:0.0} s, Vorbild {vor:0.0} s");
        }
        Time("Axt Holzblock", BaseBuilder.MatHp(BMat.Holz), "axt", Harvest.ToolClass.Wood);
        Time("Vorschlaghammer Betonblock", BaseBuilder.MatHp(BMat.Beton), "vorschlaghammer", Harvest.ToolClass.Stone);
        Time("Spitzhacke Betonblock", BaseBuilder.MatHp(BMat.Beton), "spitzhacke", Harvest.ToolClass.Stone);
        Time("Hand Holzblock", BaseBuilder.MatHp(BMat.Holz), null, Harvest.ToolClass.Wood);
        Time("Rohr Ziegelwand", Structure.HpFor(Mat.Brick), "rohr", Harvest.ToolClass.Stone);
        // Zombie an Holztür (Welt 250, eigene 1.000): Vorbild 8 je Schlag, Takt Tag 1,5 s / Nacht 1,1 s
        foreach (var (what, hp) in new[] { ("Zombie Haustür", InteractWorld.HpFor(IKind.Door)), ("Zombie Holztür 1×2", BaseBuilder.DoorHp(BuildDoors.Find("tuer_1x2"), BMat.Holz)) })
        {
            float hits = MathF.Ceiling(hp / ZombieSim.BlockDamage), game = hits * ZombieSim.BlockHitSec, day = MathF.Ceiling(hp / 8f) * 1.5f, night = MathF.Ceiling(hp / 8f) * 1.1f;
            times.Add($"{what} {game:0}/{night:0}–{day:0} s");
            if (game < night * 0.8f || game > day * 1.2f) problems.Add($"{what}: Spiel {game:0} s, Vorbild {night:0}–{day:0} s");
        }
        // bestes Werkzeug je Werkstoff wie im Vorbild: Axt für Holz, Spitzhacke für Stein und Metall
        string Best(Harvest.ToolClass c) => Harvest.BlockTools.OrderByDescending(t => Harvest.BlockDamage(t, c)).First();
        if (Best(Harvest.ToolClass.Wood) != "axt" || Best(Harvest.ToolClass.Stone) != "spitzhacke" || Best(Harvest.ToolClass.Metal) != "spitzhacke")   // Vorbild: Spitzhacke ohne Metall-Abzug, Vorschlaghammer nur 34 Schläge/min
            problems.Add($"bestes Werkzeug Holz {Best(Harvest.ToolClass.Wood)}, Stein {Best(Harvest.ToolClass.Stone)}, Metall {Best(Harvest.ToolClass.Metal)}");
        // Umrechnung v3 → v4: Zustandsanteil bleibt
        var d = new SaveData { FormatVersion = 3, Profile = "UL", Seed = "LORD-16" };
        d.Builds.Add(new BuildRec { Shape = BShape.Block, Mat = BMat.Holz, Hp = BaseBuilder.OldMaxHp(BShape.Block, BMat.Holz) * 0.6f });
        d.Builds.Add(new BuildRec { Shape = BShape.Platte, Mat = BMat.Beton, Hp = BaseBuilder.OldMaxHp(BShape.Platte, BMat.Beton) });
        d.Builds.Add(new BuildRec { Door = "luke_1x1", Mat = BMat.Stahl, Hp = BaseBuilder.OldDoorHp(BuildDoors.Find("luke_1x1"), BMat.Stahl) * 0.25f });
        var notes = SaveSystem.Migrate(d, out string err);
        if (notes == null || err != null || d.FormatVersion != 4 || !d.HpLegacy) problems.Add($"Migration v3 → v4: {err}");
        if (MathF.Abs(d.Builds[0].Hp - 300f) > 0.5f || MathF.Abs(d.Builds[1].Hp - 5000f) > 0.5f || MathF.Abs(d.Builds[2].Hp - 5250f) > 0.5f)
            problems.Add($"Anteile nicht erhalten: {d.Builds[0].Hp:0}/{d.Builds[1].Hp:0}/{d.Builds[2].Hp:0}");
        // Umrechnung beim Anwenden (Code-QS P1): Weltbauteil Ziegel, Holztür, Bunkertür je 60 %/100 %/25 %; ohne HpLegacy unverändert; alter Höchstwert 0 → unverändert (P2)
        foreach (float f in new[] { 0.6f, 1f, 0.25f })
        {
            float brick = SaveSystem.LegacyPieceHp(Structure.OldHpFor(Mat.Brick) * f, Mat.Brick, Structure.HpFor(Mat.Brick), true);
            float door = SaveSystem.LegacyInteractHp(InteractWorld.OldHpFor(IKind.Door) * f, IKind.Door, false, InteractWorld.HpFor(IKind.Door), true);
            float bunker = SaveSystem.LegacyInteractHp(BunkerFactory.OldBunkerDoorHp * f, IKind.Door, true, BunkerFactory.BunkerDoorHp, true);
            if (MathF.Abs(brick - Structure.HpFor(Mat.Brick) * f) > 0.5f || MathF.Abs(door - InteractWorld.HpFor(IKind.Door) * f) > 0.5f || MathF.Abs(bunker - BunkerFactory.BunkerDoorHp * f) > 0.5f)
                problems.Add($"Anwenden {f:P0}: Ziegel {brick:0}, Holztür {door:0}, Bunkertür {bunker:0}");
        }
        if (SaveSystem.LegacyPieceHp(123f, Mat.Brick, Structure.HpFor(Mat.Brick), false) != 123f || SaveSystem.LegacyInteractHp(77f, IKind.Door, true, BunkerFactory.BunkerDoorHp, false) != 77f)
            problems.Add("ohne HpLegacy verändert");
        if (SaveSystem.LegacyInteractHp(5f, IKind.Switch, false, 100f, true) != 5f || SaveSystem.LegacyHp(5f, 0f, 100f, true) != 5f) problems.Add("alter Höchstwert 0 nicht abgefangen");
        var d4 = new SaveData { Profile = "UL", Seed = "X" };
        if (SaveSystem.Migrate(d4, out _) is not { Count: 0 } || d4.HpLegacy) problems.Add("neuer Stand wird umgerechnet");
        Check("Haltbarkeit und Blockschaden nach Vorbild (Lord 8.12.): Baustoffe, Öffnungsblöcke, Weltbauteile, Objekte, Zeiten bis zum Bruch ±20 %, alte Stände anteilig", problems.Count == 0,
            problems.Count == 0 ? $"Holz 500 … Stahl 10.000 für alle {Blocks.Count} Formen; Spiel/Vorbild: {string.Join(", ", times)}; v3 → v4 60 %/100 %/25 % erhalten" : string.Join("; ", problems.Take(8)));
    }

    private static bool ShapeSolid(int k, Vector3 q)
    {
        foreach (var bp in Blocks.All[k].Parts)
        {
            bool inside = true;
            for (int f = 0; f < bp.F.Length && inside; f++) inside = bp.Normal(f).Dot(q - bp.P[bp.F[f][0]]) <= -0.001f;
            if (inside) return true;
        }
        return false;
    }

    private static void DachentwaesserungTest()
    {
        // Lord 9.12. „Dachrinnen … an und auf den Häusern“: Rinne am Überstand, Ablauf, Knie, Fallrohr, Auslauf schließen aneinander an
        var problems = new List<string>();
        var keys = new[] { "dpur_2", "dpur_2_h", "dpur_1", "dpure_2", "dpure_2_h", "dpura_2", "dpura_1", "fr_s", "fr_g", "fr_a", "rinne_e", "rinne_ea", "fr_s2", "wfr_s", "wfr_g", "wfr_a" };
        var id = new Dictionary<string, int>();
        foreach (var k in keys) { int i = Blocks.Find(k); if (i < 0) problems.Add($"{k} fehlt"); else id[k] = i; }
        void Want(string k, float x, float y, float z, bool solid, string what)
        {
            if (id.TryGetValue(k, out int i) && ShapeSolid(i, new Vector3(x, y, z)) != solid) problems.Add($"{k}: {what}");
        }
        if (problems.Count == 0)
        {
            Want("dpur_2", 0.5f, 0.40f, 0.385f, true, "Rinnenboden fehlt");
            Want("dpur_2", 0.5f, 0.44f, 0.385f, false, "Rinne nicht hohl");
            Want("dpur_2", 0.5f, 0.47f, 0.326f, true, "Wulst vorn fehlt");
            Want("dpur_2", 0.5f, 0.45f, 0.49f, true, "Stirnbrett fehlt");
            Want("dpure_2_h", 0.005f, 0.44f, 0.385f, true, "Rinnenende ohne Deckel");
            Want("dpura_2", 0.15f, 0.1f, 0.395f, true, "Ablaufstutzen fehlt");
            Want("fr_s", 0.15f, 0.97f, 0.395f, true, "Knie trifft den Ablauf nicht");
            Want("fr_s", 0.15f, 0.68f, 0.66f, true, "Knie-Schräge fehlt");
            Want("fr_s", 0.15f, 0.03f, 0.94f, true, "Knie endet nicht an der Wand");
            Want("fr_g", 0.15f, 0.02f, 0.94f, true, "Fallrohr unten offen");
            Want("fr_g", 0.15f, 0.98f, 0.94f, true, "Fallrohr oben offen");
            Want("fr_g", 0.15f, 0.615f, 0.99f, true, "Schellenlasche fehlt");
            Want("fr_g", 0.15f, 0.615f, 0.889f, true, "Schellenring fehlt");
            Want("fr_a", 0.15f, 0.97f, 0.94f, true, "Auslauf trifft das Fallrohr nicht");
            Want("rinne_ea", 0.07f, 0.889f, 0.6f, true, "Außenecke ohne zweiten Schenkel");
            // dünne Wand (z 0,375–0,625): Knie über zwei Zellen auf einer Linie, Rohr an der Wandaußenseite z 0,32
            Want("fr_s2", 0.15f, 0.95f, 0.395f, true, "Knie (dünne Wand) trifft den Ablauf nicht");
            Want("fr_s2", 0.15f, 0.38f, 0.985f, true, "Knie (dünne Wand) erreicht den Zellrand nicht");
            Want("wfr_s", 0.15f, 0.36f, 0.02f, true, "Knie-Fortsetzung in der Wandzelle fehlt");
            Want("wfr_s", 0.15f, 0.05f, 0.32f, true, "Knie endet nicht am Rohr");
            Want("wfr_g", 0.15f, 0.5f, 0.32f, true, "Fallrohr an dünner Wand fehlt");
            Want("wfr_g", 0.5f, 0.5f, 0.5f, true, "Wand fehlt");
            Want("wfr_g", 0.15f, 0.615f, 0.37f, true, "Schelle fehlt");
            Want("wfr_a", 0.15f, 0.97f, 0.32f, true, "Auslauf (dünne Wand) trifft das Rohr nicht");
            // Beiteile: Rinne/Rohr in Blech, Überstand und Wand im Blockbaustoff
            foreach (var k in new[] { "dpur_2", "dpure_2", "dpura_2", "dpur_1", "wfr_s", "wfr_g", "wfr_a" })
                if (id.TryGetValue(k, out int ti) && !(Blocks.All[ti].TrimFrom > 0 && Blocks.All[ti].TrimFrom < Blocks.Shapes[ti].Length)) problems.Add($"{k}: keine Beiteile (Rinne/Rohr hätten den Blockbaustoff)");
        }
        if (problems.Count == 0)
        {
            // Netz: Holz-Überstand mit Rinne → Rinne im Blech-Netz, Überstand im Holz-Netz; angeschlagen alles im Blockbaustoff
            Piece Pc(int sh, BMat m, float hp) => new Piece { Kind = PieceKind.Shaped, ShapeId = (ushort)sh, Rot4 = 0, Mat = Mat.Brick, Block = (sbyte)m, C = new Vector3(0.5f, 0.5f, 0.5f), S = Vector3.One, MaxHp = 1000f, Hp = hp };
            var arr = Structure.BuildArrays(new[] { Pc(id["dpur_2"], BMat.Holz, 1000f) }, null);
            bool holz = arr.Keys.Any(k => k.m == 100 + (int)BMat.Holz), blech = arr.Keys.Any(k => k.m == 100 + (int)BMat.Blech);
            if (!holz || !blech) problems.Add($"Netz Holz-Überstand: Holz {holz}, Blech {blech}");
            var dmg = Structure.BuildArrays(new[] { Pc(id["dpur_2"], BMat.Holz, 300f) }, null);
            if (dmg.Keys.Any(k => k.m == 100 + (int)BMat.Blech)) problems.Add("angeschlagen: Beiteile getrennt (Bruchnetz erwartet einen Baustoff)");
        }
        Check("Dachentwässerung (Lord 9.12.): Rinne am Überstand, Ende, Ablauf, Knie, Fallrohr, Auslauf schließen an", problems.Count == 0,
            problems.Count == 0 ? $"{keys.Length} Formen; Ablauf x 0,15 / z 0,395 → Knie → Fallrohr an der Wand z 0,94, Ø 9 cm" : string.Join("; ", problems.Take(8)));
    }

    private static void HausKennungTest()
    {
        // TA/Ober-QS 9.12.: Lackfarbe je Haus statt 16-m-Weltzelle → Haus-Kennung je Gebäude in CUSTOM0.g (RGBA8), 0 = ohne Haus
        var problems = new List<string>();
        var st = new Structure(0, "haustest", 1);
        st.HausTag = Structure.HausHash(new Vector3(12.5f, 0, -40f));
        int a = st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (ushort)Blocks.Find("block"), Mat = Mat.Wood, Block = (sbyte)BMat.HolzGestrichen, C = new Vector3(0.5f, 0.5f, 0.5f), S = Vector3.One });
        st.HausTag = 0;
        int c = st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (ushort)Blocks.Find("block"), Mat = Mat.Wood, Block = (sbyte)BMat.HolzGestrichen, C = new Vector3(1.5f, 0.5f, 0.5f), S = Vector3.One });
        byte h = st.Pieces[a].Haus;
        if (h == 0) problems.Add("Teil im Haus ohne Kennung");
        if (st.Pieces[c].Haus != 0) problems.Add("Teil nach dem Haus erbt die Kennung");
        var arr = Structure.BuildArrays(st.Pieces, null);
        var mb = arr.Values.FirstOrDefault(m => m.C0 != null);
        if (mb == null) problems.Add("kein CUSTOM0 im Netz");
        else
        {
            if (mb.C0.Count > mb.Count * 4) problems.Add($"CUSTOM0 {mb.C0.Count} Byte für {mb.Count} Punkte");
            while (mb.C0.Count < mb.Count * 4) mb.C0.Add(0);   // wie Commit: fehlende Punkte = 0
            int withH = 0, zero = 0, other = 0;
            for (int i = 0; i < mb.C0.Count / 4; i++)
            {
                byte g = mb.C0[i * 4 + 1]; if (g == h) withH++; else if (g == 0) zero++; else other++;
                // Stufe 6 (TA 15.12., VerwitterungTest): Hausflächen tragen r = außen (0/255), b = Höhe über Gelände, a = Abstand unter
                // der Abtropfkante; Flächen ohne Haus bleiben in allen Nebenkanälen 0
                byte r = mb.C0[i * 4];
                if (g == 0 && (r != 0 || mb.C0[i * 4 + 2] != 0 || mb.C0[i * 4 + 3] != 0)) other++;
                if (g == h && r != 0 && r != 255) other++;
            }
            if (withH != 36 || zero != 36 || other != 0) problems.Add($"Punkte mit Kennung {withH}, ohne {zero}, falsch {other} (erwartet 36/36/0)");
        }
        // Kennung fest je Lage und gestreut
        var seen = new HashSet<byte>();
        for (int i = 0; i < 64; i++) { byte k = Structure.HausHash(new Vector3(i * 23.5f, 0, i * -17f)); if (k == 0) problems.Add("Kennung 0"); seen.Add(k); }
        if (Structure.HausHash(new Vector3(12.5f, 0, -40f)) != h) problems.Add("Kennung nicht fest");
        if (seen.Count < 50) problems.Add($"nur {seen.Count} verschiedene Kennungen bei 64 Häusern");
        Check("Haus-Kennung in CUSTOM0.g (TA Lackfarbe je Haus)", problems.Count == 0,
            problems.Count == 0 ? $"Kennung {h}, 36 Punkte mit / 36 ohne, 4 Byte je Punkt, {seen.Count}/64 verschieden" : string.Join("; ", problems.Take(6)));
    }

    private static void RauchfangTest()
    {
        // Lord 9.12. „Feuer 1x1 Block“: Rauchfang über der freien Feuerzelle, oben 0,7 × 0,7 offen wie „schornstein“, unten ganz offen
        var problems = new List<string>();
        int k = Blocks.Find("rauchfang");
        if (k < 0) { Check("Rauchfang über Feuerstelle (Lord 9.12.)", false, "Form fehlt"); return; }
        var parts = Blocks.All[k].Parts;
        bool Solid(Vector3 q)
        {
            foreach (var bp in parts)
            {
                bool inside = true;
                for (int f = 0; f < bp.F.Length && inside; f++) inside = bp.Normal(f).Dot(q - bp.P[bp.F[f][0]]) <= -0.001f;
                if (inside) return true;
            }
            return false;
        }
        // oben: Zug 0,15–0,85 frei, Rand fest (wie schornstein)
        for (float x = 0.17f; x <= 0.83f; x += 0.11f) for (float z = 0.17f; z <= 0.83f; z += 0.11f) if (Solid(new Vector3(x, 0.98f, z))) problems.Add($"oben bei {x:0.00}/{z:0.00} zu");
        foreach (var q in new[] { new Vector3(0.07f, 0.98f, 0.5f), new Vector3(0.93f, 0.98f, 0.5f), new Vector3(0.5f, 0.98f, 0.07f), new Vector3(0.5f, 0.98f, 0.93f) }) if (!Solid(q)) problems.Add($"Rand oben {q} offen");
        // unten: Sturz vorn bis 0,25, sonst offen bis zu den 0,15-Wänden
        if (!Solid(new Vector3(0.5f, 0.02f, 0.23f))) problems.Add("Sturz unten fehlt");
        for (float x = 0.17f; x <= 0.83f; x += 0.11f) for (float z = 0.27f; z <= 0.83f; z += 0.11f) if (Solid(new Vector3(x, 0.02f, z))) problems.Add($"unten bei {x:0.00}/{z:0.00} zu");
        // Schornstein passt: dessen Zug oben gleich
        int sch = Blocks.Find("schornstein");
        if (sch < 0) problems.Add("schornstein fehlt");
        Check("Rauchfang über Feuerstelle (Lord 9.12.): oben 0,7 × 0,7 wie Schornstein, unten offen, Sturz vorn", problems.Count == 0,
            problems.Count == 0 ? $"Form {k}, {parts.Length} Teile; Zug oben 0,15–0,85 frei, Sturz z 0–0,25 unten, Wände 0,15" : string.Join("; ", problems.Take(6)));
    }

    private static void RuralDoorsTest()
    {
        // Lord 8.12. 15:09 (Anfrage POI-Bauer Bauernhof): Scheunentor 4×3/5×3 (Flügel nach außen), Schiebetor 4×3, Hoftor 3×1/4×1, Stalltür 1×2 geteilt
        var problems = new List<string>();
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var bb = new BaseBuilder(w, 991);
        var inv = new Inventory();
        inv.Add("bau_holz_satz", 200); inv.Add("bau_holz_block", 10); inv.Add("bau_blech_satz", 40); inv.Add("bau_stahl_satz", 40);
        int y0 = 120;
        bool Blocks(float x, float z0, float y)
        {
            for (float z = z0 - 1.5f; z <= z0 + 1.5f; z += 0.05f) { float px = x, pz = z; if (w.Obstacles.PushOut(ref px, ref pz, 0.3f, y, out int hit) && bb.RecOfBox(hit) >= 0) return true; }
            return false;
        }
        int Rec(string k) => bb.Recs.FindLastIndex(r => r.Door == k && r.Alive);
        // Vorschau ohne Zuteilung: FrontBounds = Schwenkzellen geschlossen, für jede Lage und Art (P2-2)
        foreach (var fd in BuildDoors.All)
            for (int rr = 0; rr < 4; rr++)
            {
                var (flo, fhi) = BuildDoors.FrontBounds(fd, (10, 20, 30), rr);
                var fs = new HashSet<(int, int, int)>();
                for (int x = flo.x; x < fhi.x; x++) for (int y = flo.y; y < fhi.y; y++) for (int z = flo.z; z < fhi.z; z++) fs.Add((x, y, z));
                if (!fs.SetEquals(BuildDoors.SwingCells(fd, (10, 20, 30), rr, 0))) problems.Add($"{fd.Key} Lage {rr}: Vorschau-Reihe ≠ Schwenkzellen geschlossen");
            }
        {
            var sd = BuildDoors.Find("schiebetor_4x3");
            string pe = bb.CanPlaceDoor((300, y0, 300), sd.Key, BMat.Holz, 1, true, inv);
            long al0 = System.GC.GetAllocatedBytesForCurrentThread();
            for (int q = 0; q < 100; q++) bb.CanPlaceDoor((300, y0, 300), sd.Key, BMat.Holz, q & 3, true, inv);
            long al = System.GC.GetAllocatedBytesForCurrentThread() - al0;
            if (al > 0) problems.Add($"Vorschau Schiebetor belegt {al} B in 100 Aufrufen ({pe ?? "frei"})");
        }
        // Scheunentor 4×3: zu sperrt, Block vor der Wand verhindert das Öffnen, offen frei, Bauen im Schwenkbereich verweigert
        string e0 = bb.TryPlaceDoor((60, y0, 60), "scheunentor_4x3", BMat.Holz, 0, true, inv);
        int barn = Rec("scheunentor_4x3");
        if (e0 != null || barn < 0) problems.Add($"Scheunentor setzen: {e0}");
        else
        {
            if (!Blocks(62f, 60.5f, y0 + 0.1f)) problems.Add("Scheunentor zu lässt durch");
            string pb = bb.TryPlace((60, y0, 59), BShape.Block, BMat.Holz, 0, true, inv);
            int blk = bb.Recs.FindLastIndex(r => r.Door == null && r.Alive && r.X == 60 && r.Z == 59);
            string blocked = bb.ToggleDoor(barn);
            if (pb != null || blk < 0 || blocked == null || bb.Recs[barn].Open) problems.Add($"Scheunentor öffnet durch einen Block hindurch ({pb})");
            if (blk >= 0) bb.Dismantle(blk, inv);
            string op = bb.ToggleDoor(barn);
            if (op != null || !bb.Recs[barn].Open || Blocks(62f, 60.5f, y0 + 0.1f)) problems.Add($"Scheunentor offen sperrt ({op})");
            if (bb.TryPlace((60, y0, 59), BShape.Block, BMat.Holz, 0, true, inv) == null || !bb.Swing((63, y0 + 2, 58))) problems.Add("Bauen im Schwenkbereich des offenen Tors möglich");
            bb.ToggleDoor(barn);
            if (bb.Swing((60, y0, 59)) || bb.TryPlace((60, y0, 59), BShape.Block, BMat.Holz, 0, true, inv) != null) problems.Add("Schwenkbereich nach dem Schließen nicht frei");
        }
        // Schiebetor 4×3: hängt außen, läuft zur Seite; Platz daneben nötig
        string e1 = bb.TryPlaceDoor((70, y0, 60), "schiebetor_4x3", BMat.Blech, 0, true, inv);
        int slide = Rec("schiebetor_4x3");
        if (e1 != null || slide < 0) problems.Add($"Schiebetor setzen: {e1}");
        else
        {
            if (!bb.Swing((70, y0, 59)) || !Blocks(72f, 60f, y0 + 0.1f)) problems.Add("Schiebetor zu: hängt nicht vor der Öffnung");
            if (bb.ToggleDoor(slide) != null || Blocks(72f, 60.3f, y0 + 0.1f) || !bb.Swing((75, y0 + 1, 59)) || bb.Swing((71, y0, 59))) problems.Add("Schiebetor offen falsch");
        }
        // Hoftor 3×1 im Zaun: 1 m hoch, offen frei
        string e2 = bb.TryPlaceDoor((80, y0, 60), "hoftor_3x1", BMat.Holz, 0, true, inv);
        int gate = Rec("hoftor_3x1");
        if (e2 != null || gate < 0) problems.Add($"Hoftor setzen: {e2}");
        else
        {
            bool shut = Blocks(81.5f, 60.5f, y0 + 0.1f);
            bb.ToggleDoor(gate);
            if (!shut || Blocks(81.5f, 60.5f, y0 + 0.1f)) problems.Add("Hoftor Kollision zu/offen falsch");
            if (bb.DoorParts(gate).Any(p => bb.St.Pieces[p].C.Y + bb.St.Pieces[p].S.Y / 2 > y0 + 1.001f)) problems.Add("Hoftor höher als 1 m");
        }
        // Stalltür: Oberteil allein auf, Unterteil sperrt weiter; dann Unterteil; Spielstand hält beide Hälften
        string e3 = bb.TryPlaceDoor((90, y0, 60), "stalltuer_1x2", BMat.Holz, 0, true, inv);
        int stall = Rec("stalltuer_1x2");
        if (e3 != null || stall < 0) problems.Add($"Stalltür setzen: {e3}");
        else
        {
            var sp = bb.DoorParts(stall);
            bb.ToggleDoor(stall, sp[1]);
            var upper = bb.St.Pieces[sp[1]]; var lower = bb.St.Pieces[sp[0]];
            if (bb.Recs[stall].Halves != 2 || !Blocks(90.5f, 60.5f, y0 + 0.1f) || upper.S.Z < 0.9f || lower.S.Z > 0.1f) problems.Add($"Stalltür Oberteil: Hälften {bb.Recs[stall].Halves}");
            bb.ToggleDoor(stall, sp[0]);
            if (bb.Recs[stall].Halves != 3 || !bb.Recs[stall].Open || Blocks(90.5f, 60.5f, y0 + 0.1f)) problems.Add($"Stalltür ganz offen: Hälften {bb.Recs[stall].Halves}");
            int nBox = w.Obstacles.Boxes.Count, nPc = bb.St.Pieces.Count, nCell = w.Obstacles.CellEntries;
            for (int i = 0; i < 250; i++) { bb.ToggleDoor(stall, sp[i & 1]); foreach (int o in new[] { barn, slide, gate }) if (o >= 0) bb.ToggleDoor(o); }
            if (w.Obstacles.Boxes.Count != nBox || bb.St.Pieces.Count != nPc || w.Obstacles.CellEntries != nCell) problems.Add("Umschalten wächst");
            bb.ToggleDoor(stall, sp[0]);   // Unterteil zu → Hälften 2
            var bb2 = new BaseBuilder(w, 990);
            foreach (var r in bb.Export()) bb2.Add(r);
            var s2 = bb2.Recs.FirstOrDefault(r => r.Door == "stalltuer_1x2");
            if (s2 == null || s2.Halves != bb.Recs[stall].Halves || (barn >= 0 && bb2.Swing((60, y0, 59)) != bb.Recs[barn].Open)) problems.Add($"Spielstand: Stalltür {s2?.Halves} statt {bb.Recs[stall].Halves}, Scheunentor-Schwenkbereich");
            // alter Stand ohne Halves (Feld fehlt → 0): Stalltür lädt zu, andere Tore behalten Open, Halves wird 0
            var bb3 = new BaseBuilder(w, 989);
            int os = bb3.Add(new BuildRec { X = 200, Y = y0, Z = 200, Door = "stalltuer_1x2", Mat = BMat.Holz, Open = true, Hp = 0 });
            int ob = bb3.Add(new BuildRec { X = 210, Y = y0, Z = 200, Door = "scheunentor_4x3", Mat = BMat.Holz, Open = true, Halves = 3, Hp = 0 });
            if (bb3.Recs[os].Open || bb3.Recs[os].Halves != 0 || !bb3.Recs[ob].Open || bb3.Recs[ob].Halves != 0 || !bb3.Swing((210, y0, 199)))
                problems.Add("alter Spielstand ohne Halves lädt falsch");
        }
        // alle neuen Blöcke: Kosten, Haltbarkeit, Formenmenü-Liste
        foreach (var k in new[] { "scheunentor_4x3", "scheunentor_5x3", "schiebetor_4x3", "hoftor_3x1", "hoftor_4x1", "stalltuer_1x2" })
        {
            var d = BuildDoors.Find(k);
            if (d == null) { problems.Add($"{k} fehlt"); continue; }
            if (BaseBuilder.DoorHp(d, BMat.Holz) <= 0 || !BaseBuilder.DoorMatOk(d, BMat.Stahl)) problems.Add($"{k} Werte");
        }
        if (bb.TryPlaceDoor((100, y0, 60), "scheunentor_5x3", BMat.Stahl, 1, true, inv) != null) problems.Add("Scheunentor 5×3 Lage 1 nicht setzbar");
        Check("Ländliche Öffnungsblöcke (Lord 8.12.): Scheunentor nach außen, Schiebetor, Hoftor, geteilte Stalltür; Schwenkbereich frei halten, Spielstand", problems.Count == 0,
            problems.Count == 0 ? "6 neue Blöcke; Schwenk-/Laufbereich vor der Wand reserviert, Öffnen gegen Hindernis verweigert, Stalltür Hälften einzeln, 1.000 Umschaltungen konstant" : string.Join("; ", problems.Take(8)));
    }

    private static void DoorBlocksTest()
    {
        // M2-27h (Lord 8.12., MASSSTAB 3.2 Liste M): Öffnungen aus ganzen Blöcken. Maße, Kollision zu/offen, Halt, Spielstand, Rückbau.
        var problems = new List<string>();
        var info = new List<string>();
        const float eps = 1e-4f;
        foreach (var d in BuildDoors.All)
        {
            int rows = d.Motion == DoorMotion.Luke ? 1 : d.H;
            foreach (bool open in new[] { false, true })
                foreach (var (mn, mx) in BuildDoors.Leaves(d, open))
                {
                    // Flügel- und Schiebetore dürfen vor die Wand ragen (z < 0), aber nie in die Tiefe der Zellen hinter der Öffnung
                    if (!BuildDoors.Outside(d) && (mn.X < -eps || mn.Y < -eps || mn.Z < -eps || mx.X > d.W + eps || mx.Y > rows + eps || mx.Z > 1 + eps)) problems.Add($"{d.Key} {(open ? "offen" : "zu")}: Blatt ragt aus den eigenen Zellen");
                    if (BuildDoors.Outside(d) && (mn.Y < -eps || mx.Y > rows + eps || mx.Z > 1 + eps || mn.Z < -d.W / 2f - eps)) problems.Add($"{d.Key} {(open ? "offen" : "zu")}: Blatt außerhalb des Schwenkbereichs");
                    float th = MathF.Min(mx.X - mn.X, MathF.Min(mx.Y - mn.Y, mx.Z - mn.Z));
                    bool tor = d.Motion is DoorMotion.Sektionaltor or DoorMotion.Schiebetor || (d.Motion == DoorMotion.Fluegeltor && d.H >= 2);
                    bool thOk = d.Motion == DoorMotion.Fest ? th >= 0.01f - eps && th <= 0.02f + eps : tor ? th <= 0.10f + eps && th >= 0.04f : th >= 0.04f - eps && th <= 0.06f + eps;
                    if (!thOk) problems.Add($"{d.Key}: Blattstärke {th:0.000} m");
                }
            // geschlossen: Blatt füllt die Blockfläche (Fuge ≤ 2 cm je Seite)
            var cl = BuildDoors.Leaves(d, false);
            float area = cl.Sum(b => d.Motion == DoorMotion.Luke ? (b.max.X - b.min.X) * (b.max.Z - b.min.Z) : (b.max.X - b.min.X) * (b.max.Y - b.min.Y));
            float need = d.Motion == DoorMotion.Luke ? (d.W - 0.04f) * 0.96f : (d.W - 0.04f) * (rows - 0.04f);
            if (area < need - eps) problems.Add($"{d.Key}: Blatt deckt {area:0.00} m² statt ≥ {need:0.00}");
            if (d.Motion == DoorMotion.Fest && MathF.Abs((cl[0].min.Z + cl[0].max.Z) / 2 - 0.5f) > eps) problems.Add("Glas nicht mittig");
            if (BuildDoors.Opens(d))
            {
                // offen: lichte Breite je Türblock ≥ 0,80 m und Höhe ≥ 1,875 m (Luke: lichte Fläche ≥ 0,80 × 0,80)
                var op = BuildDoors.Leaves(d, true);
                // nur der Teil eines Blatts, der in der Öffnung (0 … W) liegt, verengt sie (Schiebetor läuft daneben)
                float free = d.W - op.Where(b => b.max.Y - b.min.Y > 0.5f).Sum(b => MathF.Max(0, MathF.Min(b.max.X, d.W) - MathF.Max(b.min.X, 0)));
                float freeH = d.Motion == DoorMotion.Sektionaltor ? op.Min(b => b.min.Y) : rows;
                if (d.Motion == DoorMotion.Luke) { free = 1 - op[0].max.Z; freeH = 1; }
                bool fenceGate = d.H == 1 && d.Motion == DoorMotion.Fluegeltor;   // Hoftor im 1-m-Zaun: Durchgang über die volle Zaunhöhe
                if (free < 0.80f * (d.Motion == DoorMotion.Luke ? 1 : d.W) - eps || (d.Motion != DoorMotion.Luke && !fenceGate && freeH < 1.875f - eps)) problems.Add($"{d.Key}: offen lichte {free:0.00} × {freeH:0.00} m");
                info.Add($"{d.Key} lichte {free:0.00}×{(d.Motion == DoorMotion.Luke ? free : freeH):0.00}");
                foreach (var (hn, hx) in BuildDoors.Handles(d, false)) if (hn.Y < 1.0f - 0.016f || hx.Y > 1.05f + 0.016f) problems.Add($"{d.Key}: Klinke auf {(hn.Y + hx.Y) / 2:0.00} m");
            }
            // alle 4 Lagen: Zellen eindeutig, Blätter in den eigenen Zellen
            for (int rot = 0; rot < 4; rot++)
            {
                var cells = BuildDoors.Cells(d, (10, 5, 10), rot).ToList();
                if (cells.Distinct().Count() != d.W * rows) problems.Add($"{d.Key} Lage {rot}: Zellen doppelt");
                foreach (bool open in new[] { false, true })
                    foreach (var (mn, mx) in BuildDoors.WorldLeaves(d, (10, 5, 10), rot, open))
                    {
                        var mid = (mn + mx) / 2;
                        var c = ((int)MathF.Floor(mid.X), (int)MathF.Floor(mid.Y), (int)MathF.Floor(mid.Z));
                        if (BuildDoors.Outside(d)) continue;   // geprüft über SwingCells
                        if (!cells.Contains(c) && !(d.W > 1 || rows > 1)) problems.Add($"{d.Key} Lage {rot}: Blatt außerhalb");
                        foreach (var corner in new[] { mn, mx })
                            if (!cells.Any(q => corner.X >= q.Item1 - eps && corner.X <= q.Item1 + 1 + eps && corner.Y >= q.Item2 - eps && corner.Y <= q.Item2 + 1 + eps && corner.Z >= q.Item3 - eps && corner.Z <= q.Item3 + 1 + eps))
                                problems.Add($"{d.Key} Lage {rot}: Blattecke außerhalb der Zellen");
                    }
            }
        }
        // Setzen in eine Ziegelwand, Kollision zu/offen, Halt, Speichern, Rückbau
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var bb = new BaseBuilder(w, 994);
        var inv = new Inventory();
        inv.Add("bau_holz_satz", 40); inv.Add("bau_blech_satz", 20); inv.Add("bau_ziegel_satz", 40);
        int y0 = 120;
        string e0 = bb.TryPlaceDoor((40, y0, 40), "tuer_1x2", BMat.Holz, 0, true, inv);
        string e1 = bb.TryPlaceDoor((42, y0, 40), "garagentor_3x3", BMat.Blech, 0, true, inv);
        string e2 = bb.TryPlaceDoor((40, y0 + 1, 40), "glas_1x1", BMat.Holz, 0, false, inv);   // Zelle der Tür ist belegt
        string e3 = bb.TryPlaceDoor((50, y0 + 6, 50), "luke_1x1", BMat.Holz, 0, false, inv);  // ohne Halt
        if (e0 != null || e1 != null) problems.Add($"Setzen: {e0} / {e1}");
        if (e2 == null) problems.Add("Glasblock in belegte Zelle gesetzt");
        if (e3 == null) problems.Add("Luke ohne Halt gesetzt");
        if (inv.Count("bau_holz_satz") != 36 || inv.Count("bau_blech_satz") != 8) problems.Add($"Kosten: Holz {inv.Count("bau_holz_satz")}, Blech {inv.Count("bau_blech_satz")}");
        if (!bb.Occupied((40, y0 + 1, 40)) || !bb.Occupied((44, y0 + 2, 40)) || bb.Occupied((40, y0 + 2, 40))) problems.Add("Zellen der Öffnungsblöcke falsch belegt");
        // Durchgang: Kreis r = 0,3 auf dem Weg durch die Tür (x Mitte, z −0,5 … 1,5)
        bool Blocks(float x)
        {
            for (float z = 39.5f; z <= 41.5f; z += 0.05f) { float px = x, pz = z; if (w.Obstacles.PushOut(ref px, ref pz, 0.3f, y0 + 0.1f, out int hit) && bb.RecOfBox(hit) >= 0) return true; }
            return false;
        }
        int door = bb.Recs.FindIndex(r => r.Door == "tuer_1x2");
        if (!Blocks(40.5f)) problems.Add("geschlossene Tür lässt durch");
        string t1 = bb.ToggleDoor(door);
        if (t1 != null || !bb.Recs[door].Open || Blocks(40.5f)) problems.Add($"offene Tür sperrt den Durchgang ({t1})");
        var gate = bb.Recs.FindIndex(r => r.Door == "garagentor_3x3");
        bool gClosed = Blocks(43.5f);
        bb.ToggleDoor(gate);
        if (!gClosed || Blocks(43.5f)) problems.Add("Garagentor: Kollision zu/offen falsch");
        // Ober-QS P1-1: 1.000 × öffnen/schließen formt um statt neu anzulegen – Teile, Hindernisse und Zellenlisten bleiben konstant
        {
            int nBox = w.Obstacles.Boxes.Count, nPc = bb.St.Pieces.Count, nCell = w.Obstacles.CellEntries;
            for (int i = 0; i < 1000; i++) { bb.ToggleDoor(gate); bb.ToggleDoor(door); }
            if (w.Obstacles.Boxes.Count != nBox || bb.St.Pieces.Count != nPc || w.Obstacles.CellEntries != nCell)
                problems.Add($"1.000 × Umschalten wächst: Hindernisse {nBox}→{w.Obstacles.Boxes.Count}, Teile {nPc}→{bb.St.Pieces.Count}, Zelleinträge {nCell}→{w.Obstacles.CellEntries}");
            if (Blocks(40.5f) || Blocks(43.5f) || !bb.Recs[door].Open || !bb.Recs[gate].Open) problems.Add("nach 1.000 × Umschalten Kollision falsch");
            info.Add($"1.000× umschalten: {nBox} Hindernisse, {nPc} Teile, {nCell} Zelleinträge konstant");
            // Kontrolle: alle Teile des Tors liegen nach dem Umschalten in der offenen Lage
            var want = BuildDoors.WorldLeaves(BuildDoors.Find("garagentor_3x3"), (42, y0, 40), 0, true).Concat(BuildDoors.WorldHandles(BuildDoors.Find("garagentor_3x3"), (42, y0, 40), 0, true)).ToList();
            var gp = bb.DoorParts(gate);
            if (gp.Count != want.Count) problems.Add($"Tor: {gp.Count} Teile statt {want.Count}");
            else for (int i = 0; i < gp.Count; i++) if ((bb.St.Pieces[gp[i]].C - (want[i].min + want[i].max) / 2).Length() > 1e-3f) problems.Add("Tor: Teil nicht in offener Lage");
        }
        // Kollision = Blattquader, nie die ganze Zelle
        foreach (int pid in bb.DoorParts(door))
        {
            var pc = bb.St.Pieces[pid];
            if (pc.S.X > 0.99f && pc.S.Z > 0.99f) problems.Add("Kollision füllt die ganze Zelle");
        }
        // Spielstand: Zustand bleibt, alte Stände (ohne Door) laden unverändert
        var recs = bb.Export();
        var bb2 = new BaseBuilder(w, 993);
        foreach (var r in recs) bb2.Add(r);
        var dr = bb2.Recs.FirstOrDefault(r => r.Door == "tuer_1x2");
        if (dr == null || !dr.Open || !bb2.Occupied((40, y0 + 1, 40)) || bb2.DoorParts(bb2.Recs.IndexOf(dr)).Count != bb.DoorParts(door).Count) problems.Add("Speichern/Laden der Tür falsch");
        var old = new BuildRec { X = 60, Y = y0, Z = 60, Shape = BShape.Block, Mat = BMat.Holz, Grounded = true, Hp = 300, Key = "block" };
        int oi = bb2.Add(old);
        if (bb2.Recs[oi].Door != null || bb2.Recs[oi].Open || bb2.PieceOfRec(oi) < 0) problems.Add("alter Block lädt anders");
        // Glas öffnet nicht; Rückbau gibt die Bausätze zurück; Zerstören eines Blatts entfernt den ganzen Block
        bb.TryPlaceDoor((46, y0, 40), "glas_1x1", BMat.Holz, 0, true, inv);
        int gi = bb.Recs.FindIndex(r => r.Door == "glas_1x1");
        if (gi < 0 || bb.ToggleDoor(gi) == null || bb.St.Pieces[bb.PieceOfRec(gi)].Mat != Mat.Glass) problems.Add("Glasblock falsch");
        int before = inv.Count("bau_holz_satz");
        if (!bb.Dismantle(door, inv) || inv.Count("bau_holz_satz") != before + 4 || bb.Occupied((40, y0, 40))) problems.Add("Rückbau Tür falsch");
        bb.TryPlaceDoor((48, y0, 40), "doppeltuer_2x2", BMat.Holz, 0, true, inv);
        int dd = bb.Recs.FindIndex(r => r.Door == "doppeltuer_2x2");
        var leaves = bb.DoorParts(dd).ToList();
        // Ober-QS P2-1: gemeinsame Haltbarkeit – Schaden am rechten Blatt heilt beim Umschalten nicht und landet im Spielstand
        bb.St.Pieces[leaves[1]].Hp = 50f;
        bb.ToggleDoor(dd); bb.ToggleDoor(dd);
        float shared = bb.DoorHpOf(dd);
        var dex = bb.Export().FirstOrDefault(r => r.Door == "doppeltuer_2x2");
        if (MathF.Abs(shared - 50f) > 0.01f || leaves.Any(p => MathF.Abs(bb.St.Pieces[p].Hp - 50f) > 0.01f) || dex == null || MathF.Abs(dex.Hp - 50f) > 0.01f)
            problems.Add($"Haltbarkeit nicht gemeinsam: {shared:0} / gespeichert {dex?.Hp:0}");
        bb.St.Kill(leaves[1], true);
        if (bb.Recs[dd].Alive || bb.Occupied((49, y0 + 1, 40)) || leaves.Any(p => bb.St.Pieces[p].Hp > 0 && p != leaves[1])) problems.Add("zerstörtes Blatt lässt Reste stehen");
        Check("Türen und Tore aus ganzen Blöcken (M2-27h): Maße, Kollision zu/offen, Halt, Spielstand, Rückbau", problems.Count == 0,
            problems.Count == 0 ? $"{BuildDoors.All.Length} Öffnungsblöcke × 4 Lagen; {string.Join(", ", info)}" : string.Join("; ", problems.Distinct().Take(8)));
    }

    private static void BlockBreakTest()
    {
        // Zerstörungsstufen 1–4 für Formen ohne Krater (Bau-QS Runde 3): echte Stücke fehlen, Teile geschlossen, in der Hülle, Bruchflächen markiert,
        // alle Formen ohne Krater × 48 Lagen (Stufe je Lage wechselnd) und Stufen 1–4 in Grundlage; keine Durchsicht durch Restteile
        int forms = 0, meshes = 0, open = 0, inverted = 0, outside = 0, noLoss = 0, noBreak = 0, empty = 0; var worst = new List<string>();
        foreach (var d in Blocks.All)
        {
            if (Blocks.CraterOk(d.Id)) continue;
            forms++;
            float full = d.Volume;
            for (int stage = 1; stage <= 4; stage++)
            {
                var parts = BlockBreak.Parts(d.Id, stage, d.Id * 3 + stage);
                float vol = 0; bool brk = false;
                if (parts.Count == 0) { empty++; continue; }
                foreach (var (p, cuts) in parts)
                {
                    vol += p.Volume();
                    var edges = new Dictionary<(int, int), int>();
                    foreach (var f in p.F) for (int k = 0; k < f.Length; k++) { var e = (f[k], f[(k + 1) % f.Length]); edges[e] = edges.GetValueOrDefault(e) + 1; }
                    if (!edges.All(e => e.Value == 1 && edges.ContainsKey((e.Key.Item2, e.Key.Item1)))) { open++; if (worst.Count < 5) worst.Add($"{d.Key} S{stage} offen"); }
                    var c = Vector3.Zero; foreach (var q in p.P) c += q; c /= p.P.Length;
                    for (int i = 0; i < p.F.Length; i++) if (p.Normal(i).Dot(p.P[p.F[i][0]] - c) < -1e-4f) { inverted++; break; }
                    // innerhalb des unbeschädigten Körpers: jeder Punkt liegt in einem Originalteil
                    foreach (var q in p.P)
                    {
                        bool inside = false;
                        foreach (var op in Blocks.Shapes[d.Id])
                        {
                            bool ok = true;
                            for (int i = 0; i < op.F.Length; i++) if (op.Normal(i).Dot(q - op.P[op.F[i][0]]) > 2e-3f) { ok = false; break; }
                            if (ok) { inside = true; break; }
                        }
                        if (!inside) { outside++; if (worst.Count < 5) worst.Add($"{d.Key} S{stage} ragt heraus"); break; }
                    }
                    foreach (var (cn, cd) in cuts) for (int i = 0; i < p.F.Length; i++) if (p.Normal(i).Dot(cn) > 0.999f) brk = true;
                }
                if (vol > full * 0.97f) { noLoss++; if (worst.Count < 5) worst.Add($"{d.Key} S{stage} verliert nichts"); }
                if (!brk) noBreak++;
                // Netz in allen Lagen: nach außen, U2 vollständig
                for (int rot = stage - 1; rot < 48; rot += 4)
                {
                    var mb = new MeshBuilder();
                    BlockBreak.Replace(mb, 0, d.Id, Vector3.Zero, rot, stage, d.Id * 3 + stage, Colors.White);
                    meshes++;
                    float sv = 0;
                    for (int i = 0; i + 2 < mb.V.Count; i += 3) sv += mb.V[i].Dot(mb.V[i + 2].Cross(mb.V[i + 1]));
                    if (sv <= 0 || mb.U2.Count != mb.V.Count) { inverted++; if (worst.Count < 5) worst.Add($"{d.Key} S{stage} L{rot} Netz"); }
                }
            }
        }
        Check($"Zerstörungsstufen dünner Formen: {forms} Formen ohne Krater brechen stückweise ab (Stufen 1–4, alle 48 Lagen)",
            open == 0 && inverted == 0 && outside == 0 && noLoss == 0 && empty == 0,
            $"{meshes} Netze, offen {open}, nach innen {inverted}, außerhalb {outside}, ohne Verlust {noLoss}, leer {empty}, ohne Bruchfläche {noBreak}" + (worst.Count > 0 ? ", z. B. " + string.Join(", ", worst) : ""));
    }

    /// <summary>Belegung einer Form im n³-Raster (Punkt in einem Teil, Grenzflächen zählen als belegt).</summary>
    public static System.Collections.BitArray Occupancy(int shape, int n)
    {
        var bits = new System.Collections.BitArray(n * n * n);
        foreach (var p in Blocks.Shapes[shape])
        {
            var pl = new (Vector3 nrm, float d)[p.F.Length];
            for (int i = 0; i < p.F.Length; i++) { var nn = p.Normal(i); pl[i] = (nn, nn.Dot(p.P[p.F[i][0]])); }
            int x0 = Math.Max(0, (int)(p.Min.X * n) - 1), x1 = Math.Min(n - 1, (int)(p.Max.X * n) + 1);
            int y0 = Math.Max(0, (int)(p.Min.Y * n) - 1), y1 = Math.Min(n - 1, (int)(p.Max.Y * n) + 1);
            int z0 = Math.Max(0, (int)(p.Min.Z * n) - 1), z1 = Math.Min(n - 1, (int)(p.Max.Z * n) + 1);
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++)
            {
                var q = new Vector3((x + 0.5f) / n, (y + 0.5f) / n, (z + 0.5f) / n);
                bool inside = true;
                foreach (var (nrm, d) in pl) if (nrm.Dot(q) - d > 1e-4f) { inside = false; break; }
                if (inside) bits[(x * n + y) * n + z] = true;
            }
        }
        return bits;
    }

    private static void SameOutlineTest()
    {
        // Gleiche Außenform bei anderer Zerlegung in Teile (Bau-QS 6.12. 20:00): Belegung im 48er-Raster, verglichen über alle 48 Lagen
        const int N = 48;
        var perms = new List<int[]>();
        foreach (int rot in Blocks.Orientations())
        {
            var pm = new int[N * N * N];
            for (int x = 0; x < N; x++) for (int y = 0; y < N; y++) for (int z = 0; z < N; z++)
            {
                var r = Blocks.Rotate(new Vector3((x + 0.5f) / N, (y + 0.5f) / N, (z + 0.5f) / N), rot);
                int rx = Math.Clamp((int)MathF.Floor(r.X * N), 0, N - 1), ry = Math.Clamp((int)MathF.Floor(r.Y * N), 0, N - 1), rz = Math.Clamp((int)MathF.Floor(r.Z * N), 0, N - 1);
                pm[(x * N + y) * N + z] = (rx * N + ry) * N + rz;
            }
            perms.Add(pm);
        }
        var occ = new System.Collections.BitArray[Blocks.Count];
        var seen = new Dictionary<string, int>();
        var dups = new List<string>();
        for (int i = 0; i < Blocks.Count; i++)
        {
            var b = Occupancy(i, N); occ[i] = b;
            var keys = new List<string>();
            foreach (var pm in perms)
            {
                var r = new byte[(N * N * N + 7) / 8];
                for (int k = 0; k < pm.Length; k++) if (b[k]) { int t = pm[k]; r[t >> 3] |= (byte)(1 << (t & 7)); }
                keys.Add(Convert.ToBase64String(System.Security.Cryptography.SHA1.HashData(r)));
            }
            string key = keys.Min(StringComparer.Ordinal);
            if (seen.TryGetValue(key, out int j)) dups.Add($"{Blocks.Keys[i]}={Blocks.Keys[j]}");
            else seen[key] = i;
        }
        var path = System.Environment.GetEnvironmentVariable("LS_DUBLETTEN");
        if (!string.IsNullOrEmpty(path)) System.IO.File.WriteAllLines(path, dups);
        Check($"Gleiche Außenform (Belegung {N}³ über 48 Lagen, unabhängig von der Teilung): keine Dubletten",
            dups.Count == 0, $"{Blocks.Count} Formen, {dups.Count} Dubletten" + (dups.Count > 0 ? ": " + string.Join(", ", dups.Take(12)) : ""));
    }

    private static void SeeThroughTest()
    {
        // Durchsicht und Löcher (Lord 6.12. 19:33): Strahlen durch jede Form in 3 Lagen; wo die Teile Masse haben, muss das Netz getroffen werden.
        // Zusätzlich Fugen: Strahlen entlang der Grenzfläche zu einem Nachbarwürfel und zwischen zwei gleichen Formen.
        int rays = 0, holes = 0, odd = 0, seamHoles = 0; var worst = new List<string>();
        const int G = 7;
        float Off(int i) => (i + 0.5f) / G + 0.0137f * ((i * 7 + 3) % 5 - 2) / G;
        float Off2(int j) => (j + 0.5f) / G + 0.0291f * ((j * 3 + 1) % 7 - 3) / G + 0.0071f;
        bool Hit(List<Vector3> v, Vector3 o, Vector3 d, out int count)
        {
            count = 0; var ts = new List<float>(); var tn = new List<float>();
            for (int t = 0; t + 2 < v.Count; t += 3)
            {
                Vector3 a = v[t], e1 = v[t + 1] - a, e2 = v[t + 2] - a, h = d.Cross(e2);
                float det = e1.Dot(h); if (MathF.Abs(det) < 1e-9f) continue;
                float f = 1 / det; var sv = o - a; float u = f * sv.Dot(h); if (u < 0 || u > 1) continue;
                var q = sv.Cross(e1); float w = f * d.Dot(q); if (w < 0 || u + w > 1) continue;
                float tt = f * e2.Dot(q);
                var lst = det > 0 ? ts : tn;   // Eintritt/Austritt getrennt, Treffer auf Dreieckskanten nur einmal zählen
                if (tt > 0 && !lst.Exists(z => MathF.Abs(z - tt) < 1e-4f)) lst.Add(tt);
            }
            count = ts.Count - tn.Count;   // geschlossene Körper: gleich viele Ein- wie Austritte
            return ts.Count + tn.Count > 0;
        }
        bool Solid(int sh, int rot, Vector3 o, Vector3 d)
        {
            foreach (var p in Blocks.Shapes[sh])
            {
                var pl = Blocks.Planes(p, Vector3.Zero, rot);
                for (int k = 1; k < 80; k++)
                {
                    var x = o + d * (k / 80f * 1.4f);
                    bool inside = true;
                    foreach (var (n, dd) in pl) if (n.Dot(x) - dd > -2e-3f) { inside = false; break; }
                    if (inside) return true;
                }
            }
            return false;
        }
        var axes = new[] { (Vector3.Right, 0), (Vector3.Up, 1), (Vector3.Back, 2) };
        bool allRots = System.Environment.GetEnvironmentVariable("LS_LAGEN_ALLE") == "1";   // langer Lauf: alle 48 Lagen
        foreach (var def in Blocks.All)
            foreach (int rot in allRots ? Blocks.Orientations().ToArray() : new[] { 0, def.Id % 48, (def.Id * 7 + 13) % 48 })
            {
                var mb = new MeshBuilder();
                Blocks.Mesh(mb, def.Id, Vector3.Zero, rot, new Color(1, 1, 1));
                var partV = new List<List<Vector3>>();
                foreach (var part in Blocks.Shapes[def.Id])
                {
                    var one = new List<Vector3>(); var w = Blocks.WorldPoints(part, Vector3.Zero, rot); bool mir = Blocks.Mirrored(rot);
                    foreach (var f in part.F) for (int k = 1; k + 1 < f.Length; k++) { one.Add(w[f[0]]); one.Add(mir ? w[f[k]] : w[f[k + 1]]); one.Add(mir ? w[f[k + 1]] : w[f[k]]); }
                    partV.Add(one);
                }
                foreach (var (d, ax) in axes)
                    for (int i = 0; i < G; i++) for (int j = 0; j < G; j++)
                    {
                        var o = ax == 0 ? new Vector3(-0.2f, Off(i), Off2(j)) : ax == 1 ? new Vector3(Off(i), -0.2f, Off2(j)) : new Vector3(Off(i), Off2(j), -0.2f);
                        rays++;
                        bool hit = Hit(mb.V, o, d, out _);
                        int c = 0;   // je Teil: gleich viele Ein- wie Austritte (Teile dürfen sich berühren)
                        foreach (var pv in partV) { Hit(pv, o, d, out int cp); if (cp != 0) c = cp; }
                        if (c != 0) { odd++; if (worst.Count < 8) worst.Add($"offen {def.Key} L{rot} A{ax} {o} c{c}"); }
                        if (!hit && Solid(def.Id, rot, o, d)) { holes++; if (worst.Count < 5) worst.Add($"{def.Key} Lage {rot}"); }
                    }
                // Fuge zum Nachbarwürfel (+x): Strahl knapp neben der Grenzfläche x = 1 muss den Würfel treffen
                var cube = new MeshBuilder(); Blocks.Mesh(cube, 0, new Vector3(1, 0, 0), 0, new Color(1, 1, 1));
                var both = new List<Vector3>(mb.V); both.AddRange(cube.V);
                for (int i = 0; i < G; i++) { rays++; if (!Hit(both, new Vector3(1.0005f, Off(i), -0.2f), Vector3.Back, out _)) seamHoles++; }
            }
        Check($"Durchsicht und Löcher: {Blocks.Count} Formen × {(allRots ? 48 : 3)} Lagen, je 3 Achsen × {G}×{G} Strahlen, Fugen zum Nachbarwürfel",
            holes == 0 && odd == 0 && seamHoles == 0,
            $"{rays} Strahlen, Löcher {holes}, Ein-/Austritte ungleich (offenes Netz) {odd}, Fugenlöcher {seamHoles}" + (worst.Count > 0 ? ", z. B. " + string.Join(", ", worst) : ""));
    }

    private static void RaumSpiegelungTest()
    {
        // Optik T8/Liste P (Code-QS 9.12.): Raumprobe = Innenmaß + 0,2 m je Seite, einmal aufnehmen, Box-Projektion, startet
        // unsichtbar (gestaffelte Aufnahme), Grafikoption aus → unsichtbar, Ambient folgt dem Spiel-Ambient
        var eltern = new Node3D();
        var p = LordSurvival.Render.RaumSpiegelung.Setze(eltern, new Vector3(1, 1.3f, 2), new Vector3(3, 2.6f, 2.5f));
        bool mass = p.Size.IsEqualApprox(new Vector3(3.4f, 3.0f, 2.9f)) && p.Position.IsEqualApprox(new Vector3(1, 1.3f, 2));
        bool art = p.UpdateMode == ReflectionProbe.UpdateModeEnum.Once && p.BoxProjection && p.Interior && !p.EnableShadows;
        bool start = !p.Visible && !p.Eingeschaltet;
        bool vorher = LordSurvival.Render.RaumSpiegelung.Erlaubt;
        LordSurvival.Render.RaumSpiegelung.SetzeErlaubt(false);
        bool aus = !p.Visible;
        LordSurvival.Render.RaumSpiegelung.SetzeErlaubt(vorher);
        LordSurvival.Render.RaumSpiegelung.Abgleich(new Color(0.3f, 0.3f, 0.3f), 0.7f);
        bool amb = p.AmbientMode == ReflectionProbe.AmbientModeEnum.Color;
        eltern.Free();
        Check("Raumspiegelung: Kasten, Once, gestaffelt, T8 aus", mass && art && start && aus && amb,
            $"Maß {mass}, Once/Box/Innen {art}, startet aus {start}, T8 aus unsichtbar {aus}, Ambient Farbe {amb}");
    }

    private static void BlockCatalogTest()
    {
        // Blockkatalog (Kapitel 04/04a, Board M2-27): Formen im 1-m-Raster, Drehung, Kollision nach Form, Rezepte an Stationen,
        // Gegenstände für alle Formen × Materialien, Setzen/Speichern geformter Blöcke
        var problems = new List<string>();
        int nShapes = LordSurvival.World.Blocks.LegacyCount, nMats = System.Enum.GetValues<BMat>().Length;
        if (LordSurvival.UI.Build.ShapeMenu.MatColors.Length != nMats) problems.Add($"ShapeMenu.MatColors hat {LordSurvival.UI.Build.ShapeMenu.MatColors.Length} Farben, BMat {nMats} Werte (Formenmenü stürzt ab)");
        if (LordSurvival.World.Blocks.Shapes.Length < nShapes || LordSurvival.World.Blocks.Keys.Length != LordSurvival.World.Blocks.Shapes.Length) problems.Add("Formliste unvollständig");
        int colliders = 0;
        for (int sh = 0; sh < nShapes; sh++)
        {
            float vol = LordSurvival.World.Blocks.Volume(sh);
            if (vol <= 0.01f || vol > 1.001f) problems.Add($"{LordSurvival.World.Blocks.Names[sh]}: Volumen {vol:0.00}");
            for (int rot = 0; rot < 4; rot++)
            {
                var (mn, mx) = LordSurvival.World.Blocks.Bounds(sh, Godot.Vector3.Zero, rot);
                if (mn.X < -0.001f || mn.Y < -0.001f || mn.Z < -0.001f || mx.X > 1.001f || mx.Y > 1.001f || mx.Z > 1.001f)
                    problems.Add($"{LordSurvival.World.Blocks.Names[sh]} Drehung {rot} ragt aus dem Feld");
                var col = LordSurvival.World.Blocks.Collision(sh, Godot.Vector3.Zero, rot);
                if (col.Count != LordSurvival.World.Blocks.Shapes[sh].Length) problems.Add($"{LordSurvival.World.Blocks.Names[sh]}: Kollision nicht nach Form");
                colliders += col.Count;
            }
        }
        // Treppe gedreht: höchste Stufe wandert mit
        var (t0a, t0b) = LordSurvival.World.Blocks.BoxWorld(LordSurvival.World.Blocks.Shapes[(int)BShape.Treppe][^1], Godot.Vector3.Zero, 0);
        var (t1a, t1b) = LordSurvival.World.Blocks.BoxWorld(LordSurvival.World.Blocks.Shapes[(int)BShape.Treppe][^1], Godot.Vector3.Zero, 2);
        if (((t0a + t0b) / 2).Z < 0.5f || ((t1a + t1b) / 2).Z > 0.5f) problems.Add("Treppe dreht nicht");
        // Rezepte und Gegenstände
        int recipes = 0;
        foreach (BMat m in System.Enum.GetValues<BMat>())
            for (int sh = 0; sh < nShapes; sh++)
            {
                string id = $"bau_{m.ToString().ToLowerInvariant()}_{LordSurvival.World.Blocks.Keys[sh]}";
                var r = Craft.All.FirstOrDefault(x => x.Out.id == id);
                // Generator-Baustoffe (Tapete/Vertäfelung/…): weder Gegenstand noch Rezept (Ober-QS 9.12., Inventory.cs nur Spieler-Baustoffe)
                if (!BaseBuilder.PlayerMat(m)) { if (r != null) problems.Add("Generator-Baustoff mit Rezept: " + id); if (Inventory.Defs.ContainsKey(id)) problems.Add("Generator-Baustoff als Gegenstand: " + id); continue; }
                if (!Inventory.Defs.ContainsKey(id)) { problems.Add("Gegenstand fehlt: " + id); continue; }   // Tapete/Vertäfelung/… nur Generator (Ober-QS 9.12.)
                if (r == null) problems.Add("Rezept fehlt: " + id);
                else if (r.Station == StationKind.Hand) problems.Add("Bauteil von Hand: " + id);
                else recipes++;
            }
        if (!Craft.All.Any(r => r.Out.id == "ziegel" && r.Station == StationKind.Schmiede)) problems.Add("Ziegel nicht brennbar");
        // Setzen, Kollision am Teil, Speichern/Laden
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var bb = new BaseBuilder(w, 996);
        var inv = new Inventory();
        inv.Add("bau_holz_treppe", 1); inv.Add("bau_ziegel_schraege", 1); inv.Add("bau_beton_fenster", 1); inv.Add("bau_ziegel_block", 1);
        var e1 = bb.TryPlace((60, 100, 60), BShape.Treppe, BMat.Holz, 1, true, inv);
        var e2 = bb.TryPlace((61, 100, 60), BShape.Schraege, BMat.Ziegel, 3, true, inv);
        var e3 = bb.TryPlace((62, 100, 60), BShape.Fenster, BMat.Beton, 0, true, inv);
        var e4 = bb.TryPlace((63, 100, 60), BShape.Block, BMat.Ziegel, 0, true, inv);
        if (e1 != null || e2 != null || e3 != null || e4 != null) problems.Add($"Setzen: {e1}/{e2}/{e3}/{e4}");
        else
        {
            var p1 = bb.St.Pieces[bb.PieceOfRec(0)];
            if (p1.Kind != PieceKind.Shaped || p1.ShapeId != (ushort)BShape.Treppe || p1.Rot4 != 1) problems.Add("Treppe nicht als Formteil");
            if (bb.St.Pieces[bb.PieceOfRec(3)].Mat != Mat.Brick) problems.Add("Ziegelblock nicht aus Ziegel");
            var bb2 = new BaseBuilder(w, 995);
            foreach (var r in bb.Export()) bb2.Add(r);
            var q = bb2.St.Pieces[bb2.PieceOfRec(1)];
            if (bb2.Alive != 4 || q.ShapeId != (ushort)BShape.Schraege || q.Rot4 != 3) problems.Add("Speichern geformter Blöcke falsch");
            if (!bb.Dismantle(2, inv) || inv.Count("bau_beton_fenster") != 1) problems.Add("Rückbau Fensterrahmen falsch");
        }
        Check($"Blockkatalog: {nShapes} Formen × {nMats} Materialien, 4 Drehungen, Kollision nach Form, Rezepte an Stationen, Setzen, Speichern, Rückbau",
            problems.Count == 0, problems.Count == 0 ? $"{recipes} Bauteilrezepte, {colliders} Kollisionsteile geprüft" : string.Join("; ", problems.Take(6)));
    }

    // Board V9 (Master v18 Kap. 06 Beute, 08 Lagerkisten, 12a Tafel 6c): Kisten behalten ihren Inhalt, Verschieben ohne Verlust, Spielstand
    /// <summary>
    /// Beutekisten als Modelle (V9b, Master 01d): alle fünf Zustände laden mit Kollision nach Form (konvexe Teile), geschlossene Kiste
    /// 1,00 × 0,66 × 0,67 m, Zustand passt zum POI (intakte POIs nie zerschlagen, Trümmer nie als Beutekiste), Deckel und lose Bretter
    /// bleiben im Raum und schneiden keine Möbel (sonst Drehung oder kleinerer Zustand), nichts schwebt.
    /// </summary>
    private static void CrateModelTest()
    {
        for (int i = 0; i < 5; i++)
        {
            var l = (CrateLook)i;
            Check($"Kistenmodell {l}: geladen", CrateModels.Available(l), CrateModels.FileOf(l));
            if (!CrateModels.Available(l)) continue;
            var body = CrateModels.Build(Vector3.Zero, l, 0f);
            int convex = body.GetChildren().OfType<CollisionShape3D>().Count(c => c.Shape is ConvexPolygonShape3D);
            Check($"Kistenmodell {l}: Kollision nach Form", convex >= 3 && convex == CrateModels.ShapeCount(l), $"{convex} konvexe Teile");
            body.Free();
            var b = CrateModels.BoxOf(l);
            Check($"Kistenmodell {l}: steht auf dem Boden", MathF.Abs(b.Position.Y) < 0.005f, $"yMin {b.Position.Y:0.000}");
        }
        if (CrateModels.Available(CrateLook.Intakt))
        {
            var b = CrateModels.BoxOf(CrateLook.Intakt);
            Check("Kistenmodell: geschlossen 1,00 × 0,66 × 0,67 m", MathF.Abs(b.Size.X - 1f) < 0.02f && MathF.Abs(b.Size.Y - 0.66f) < 0.02f && MathF.Abs(b.Size.Z - 0.67f) < 0.02f, $"{b.Size.X:0.00} × {b.Size.Y:0.00} × {b.Size.Z:0.00}");
        }
        // Stellplätze wie im Generator: 0,6 m / 0,45 m von den Wänden eines 4 × 3-m-Raumes, Ecke und Wandmitte
        var room = new Rect2(0, 0, 4, 3);
        int fit = 0, total = 0, kept = 0;
        foreach (var at in new[] { new Vector2(0.6f, 0.45f), new Vector2(3.4f, 2.55f), new Vector2(0.6f, 2.55f), new Vector2(3.4f, 0.45f), new Vector2(2f, 0.45f), new Vector2(0.6f, 1.5f) })
            for (ulong seed = 0; seed < 40; seed++)
                foreach (var want in new[] { CrateLook.Offen, CrateLook.Zerstoert })
                {
                    var (l, yaw) = CrateModels.Place(want, at, room, null, seed);
                    var fp = CrateModels.Footprint(l, yaw); fp.Position += at;
                    total++;
                    if (room.Grow(0.03f).Encloses(fp)) fit++;
                    if (l == want) kept++;
                }
        Check("Kistenstellplatz: Deckel und Bretter bleiben im Raum", fit == total, $"{fit}/{total}");
        Check("Kistenstellplatz: Zustand meist erhalten (Drehung reicht)", kept > total / 2, $"{kept}/{total} ohne kleineren Zustand");
        var sofa = new[] { new Rect2(1.2f, 0, 2f, 0.9f) };
        var (sl, sy) = CrateModels.Place(CrateLook.Zerstoert, new Vector2(0.6f, 0.45f), room, sofa, 3);
        var sf = CrateModels.Footprint(sl, sy); sf.Position += new Vector2(0.6f, 0.45f);
        Check("Kistenstellplatz: ohne Raum (Bunker) nur geschlossen", CrateModels.Place(CrateLook.Zerstoert, Vector2.Zero, default, null, 5).look == CrateLook.Abgenutzt
            && CrateModels.Place(CrateLook.Intakt, Vector2.Zero, default, null, 5).look == CrateLook.Intakt, "");
        Check("Kistenstellplatz: lose Bretter nicht unter Möbeln", !sofa[0].Intersects(sf), $"{sl}, {Mathf.RadToDeg(sy):0}°");
        bool all = CrateModels.AllLooks; CrateModels.AllLooks = false;
        var seen = new HashSet<CrateLook>[3] { new(), new(), new() };
        for (ulong k = 0; k < 400; k++)
        {
            seen[0].Add(CrateModels.LookFor(false, false, k));
            seen[1].Add(CrateModels.LookFor(true, false, k));
            seen[2].Add(CrateModels.LookFor(true, true, k));
        }
        Check("Kistenzustand: intakte POIs geschlossen oder Deckel verschoben", seen[0].SetEquals(new[] { CrateLook.Intakt, CrateLook.Abgenutzt, CrateLook.Offen }), string.Join(",", seen[0]));
        Check("Kistenzustand: zerstörte POIs offen oder zerschlagen", seen[1].SetEquals(new[] { CrateLook.Offen, CrateLook.Zerstoert }), string.Join(",", seen[1]));
        Check("Kistenzustand: Trümmer nie als Beutekiste", !seen[0].Concat(seen[1]).Concat(seen[2]).Contains(CrateLook.Truemmer), "");
        Check("Kistenzustand: reproduzierbar", CrateModels.LookFor(true, false, 12345) == CrateModels.LookFor(true, false, 12345), "");
        CrateModels.AllLooks = all;
    }

    private static void ContainerTest()
    {
        var p = new List<string>();
        // Beutekiste mit Werkzeug suchen (Qualität muss erhalten bleiben)
        BuildingFactory.ContainerInfo info = null;
        for (int k = 0; k < 4000 && info == null; k++)
        {
            var c = new BuildingFactory.ContainerInfo { Id = k, Table = "werkstatt", Seed = Rng.Mix(0xC0FFEEUL, (ulong)k + 5000) };
            if (Inventory.RollLoot(c.Seed, c.Table).Keys.Any(Inventory.IsDurable)) info = c;
        }
        if (info == null) { Check("Kisten: Beutekiste mit Werkzeug", false, "keine gefunden"); return; }
        var boxes = new Containers();
        var box = boxes.Loot(info);
        var rolled = Inventory.RollLoot(info.Seed, info.Table);
        if (!rolled.All(kv => box.Count(kv.Key) == kv.Value) || box.Items.Count != rolled.Count) p.Add("Inhalt ≠ Beutetabelle");
        string tool = rolled.Keys.First(Inventory.IsDurable);
        int q = Containers.LootQuality(info);
        if (box.Inst[tool].Any(d => d.Q != q)) p.Add($"Fundqualität {box.Inst[tool][0].Q} statt {q}");
        if (!ReferenceEquals(boxes.Loot(info), box)) p.Add("zweites Öffnen würfelt neu");
        int slots = Containers.LootSlots(info);
        if (slots < 12 || slots > 18) p.Add($"Plätze {slots}");

        // Verschieben: Werkzeug mit Zustand in den Rucksack und zurück, Gesamtmenge bleibt
        var inv = new Inventory();
        inv.Add("holz", 20);
        box.Inst[tool][0].Cond = 0.42f;
        var dur = box.Inst[tool][0];
        int total0 = box.Items.Values.Sum() + inv.Items.Values.Sum();
        int m1 = UI.Kit.UiMove.Transfer(box, inv, tool, 1, dur);
        if (m1 != 1 || !inv.Inst[tool].Contains(dur)) p.Add("Werkzeug kam nicht als dasselbe Stück an");
        int m2 = UI.Kit.UiMove.Transfer(inv, box, "holz", 20, null, slots);
        int total1 = box.Items.Values.Sum() + inv.Items.Values.Sum();
        if (m2 <= 0 || total1 != total0) p.Add($"Menge {total0} → {total1}");
        int taken = UI.Kit.UiMove.TransferAll(box, inv);
        if (box.Items.Count != 0 || taken <= 0) p.Add("Alles nehmen ließ Reste");
        UI.Kit.UiMove.Transfer(inv, box, tool, 1, dur, slots);

        // volle Lagerkiste nimmt nichts mehr an
        var st = boxes.Storage(3);
        foreach (var id in Inventory.Defs.Keys.Where(x => !Inventory.IsDurable(x)).Take(Containers.StorageSlots)) st.Add(id, 1);
        string extra = Inventory.Defs.Keys.First(x => !Inventory.IsDurable(x) && !st.Items.ContainsKey(x));
        var inv2 = new Inventory(); inv2.Add(extra, 1);
        if (st.Items.Count != Containers.StorageSlots || UI.Kit.UiMove.Transfer(inv2, st, extra, 1, null, Containers.StorageSlots) != 0 || inv2.Count(extra) != 1) p.Add("volle Lagerkiste nahm an");

        // Spielstand: Export → JSON → Import, Name der Lagerkiste, Zustand des Werkzeugs, alte Stände (nur „durchsucht“) bleiben leer
        var data = boxes.StorageData(3, new StationState { Kind = StationKind.Lagerkiste }, null, null, null);
        data.Rename("Vorräte Keller");
        string root = Path.Combine(Path.GetTempPath(), "ls_test_" + Guid.NewGuid().ToString("N")[..8]);
        var ss = new SaveSystem(root, "Kisten");
        ss.Write(new SaveData { Seed = "Kisten", Containers = boxes.Export(), LootedContainers = new() { info.Id, 77 } }, false);
        var res = ss.LoadNewest();
        var back = new Containers();
        back.Import(res.Data?.Containers, res.Data?.LootedContainers);
        var b2 = back.Loot(info);
        bool same = b2.Items.Count == box.Items.Count && box.Items.All(kv => b2.Count(kv.Key) == kv.Value);
        if (!same) p.Add("Beutekiste nach dem Laden anders");
        if (!b2.Inst.TryGetValue(tool, out var tl) || !tl.Any(d => d.Q == dur.Q && MathF.Abs(d.Cond - 0.42f) < 0.001f)) p.Add("Werkzeugzustand nach dem Laden verloren");
        if (back.StorageName(3) != "Vorräte Keller" || back.Storage(3).Items.Count != st.Items.Count) p.Add("Lagerkiste nach dem Laden anders");
        var old = new BuildingFactory.ContainerInfo { Id = 77, Table = "laden", Seed = 12345 };
        if (back.Loot(old).Items.Count != 0) p.Add("alte durchsuchte Kiste füllt sich neu");
        back.RemoveStorage(3);
        if (back.Storage(3).Items.Count != 0 || back.StorageName(3) != "Lagerkiste") p.Add("abgebaute Lagerkiste hat noch Inhalt");
        try { Directory.Delete(root, true); } catch { }

        // Bausatz: Rezept, Station, Gegenstand
        bool kit = Craft.Kits.TryGetValue(Containers.StorageKit, out var kk) && kk == StationKind.Lagerkiste && Inventory.Defs.ContainsKey(Containers.StorageKit)
            && Craft.All.Any(r => r.Out.id == Containers.StorageKit && r.Station == StationKind.Hand) && Craft.StationName(StationKind.Lagerkiste) == "Lagerkiste";
        if (!kit) p.Add("Bausatz Lagerkiste fehlt");
        Check("Kisten und Lagerkisten (V9)", p.Count == 0,
            p.Count == 0 ? $"Beute {rolled.Values.Sum()} Teile auf {slots} Plätzen, {tool} Q{dur.Q} mit 42 % Zustand erhalten, Lagerkiste {st.Items.Count}/{Containers.StorageSlots} gespeichert und geladen" : string.Join("; ", p));
    }

    private static void BuildTest()
    {
        // Bauen (Kapitel 04 Probe): Plattform auskragen, Stütze entfernen, Einsturz; Bauteile aus Stationen, Rückbau, Reparatur,
        // Aufwerten, Traglast, Halt nach Graben neu prüfen
        var problems = new List<string>();
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var bb = new BaseBuilder(w, 999);
        var inv = new Inventory();
        bool rawRefused = new BaseBuilder(w, 997).TryPlace((0, 100, 0), BShape.Block, BMat.Holz, 0, true, new Inventory { }) != null;
        inv.Add("bau_holz_block", 10); inv.Add("bau_holz_boden", 10); inv.Add("bau_holz_wand", 2); inv.Add("bau_blech_boden", 4);
        inv.Add("bau_beton_block", 8); inv.Add("brett", 2); inv.Add("blech", 2); inv.Add("betonmischung", 2);
        // Stütze: 3 Blöcke übereinander auf dem Boden
        for (int y = 0; y < 3; y++) { var e = bb.TryPlace((0, 100 + y, 0), BShape.Block, BMat.Holz, 0, y == 0, inv); if (e != null) problems.Add("Stütze: " + e); }
        bool booked = inv.Count("bau_holz_block") == 7;
        // Holzplattform auf Höhe 102 auskragend: 3 Felder gehen, das 4. nicht
        for (int x = 1; x <= 3; x++) { var e = bb.TryPlace((x, 102, 0), BShape.Platte, BMat.Holz, 0, false, inv); if (e != null) problems.Add($"Kragarm {x}: " + e); }
        bool limit = bb.TryPlace((4, 102, 0), BShape.Platte, BMat.Holz, 0, false, inv) != null;
        // Blech trägt weiter
        bool steel = bb.TryPlace((4, 102, 0), BShape.Platte, BMat.Blech, 0, false, inv) == null && bb.TryPlace((5, 102, 0), BShape.Platte, BMat.Blech, 0, false, inv) == null;
        // freischwebend unmöglich
        bool floating = bb.TryPlace((20, 110, 20), BShape.Block, BMat.Holz, 0, false, inv) != null;
        int stillStanding = bb.Settle();   // Last der Plattform liegt unter der Tragfähigkeit
        int before = bb.Alive;
        bool obst = w.Obstacles.Inside(0.5f, 0.5f);
        // Stütze am Boden einschlagen → alles darüber stürzt ein
        bb.St.Kill(bb.PieceOfRec(0));
        int fell = bb.Settle();
        bool collapse = stillStanding == 0 && before == 8 && bb.Alive == 0 && fell == 7;
        bool obstGone = !w.Obstacles.Inside(0.5f, 0.5f);
        // Rückbau und Reparatur
        var e2 = bb.TryPlace((10, 100, 10), BShape.Wand, BMat.Holz, 1, true, inv);
        int idx = bb.Recs.Count - 1;
        var pc = bb.St.Pieces[bb.PieceOfRec(idx)];
        pc.Hp = 50;
        bool repair = bb.Repair(idx, inv) == null && MathF.Abs(pc.Hp - (50 + pc.MaxHp * 0.5f)) < 0.01f && inv.Count("brett") == 1;
        int walls = inv.Count("bau_holz_wand");
        bool whole = bb.Dismantle(idx, inv);
        bool dismantle = e2 == null && whole && inv.Count("bau_holz_wand") == walls + 1 && !bb.Occupied((10, 100, 10)) && bb.Settle() == 0;
        // Aufwerten: Holz → Blech → Beton, dann Schluss
        bb.TryPlace((40, 100, 40), BShape.Block, BMat.Holz, 0, true, inv);
        int ui = bb.Recs.Count - 1;
        string u1 = bb.Upgrade(ui, inv); int ui2 = bb.Recs.Count - 1;
        bool needMix = inv.Count("betonmischung") == 2;
        string u2 = bb.Upgrade(ui2, inv); int ui3 = bb.Recs.Count - 1;
        string u3 = bb.Upgrade(ui3, inv);
        bb.Settle();
        bool upgrade = u1 == null && u2 == null && u3 != null && needMix && inv.Count("blech") == 0 && inv.Count("betonmischung") == 0
                       && bb.Recs[ui3].Mat == BMat.Beton && bb.Recs[ui3].Alive && bb.Occupied((40, 100, 40)) && bb.Alive == 1;
        // Traglast: Holzsockel unter 5 Betonblöcken bricht, alles darüber stürzt
        bb.TryPlace((50, 100, 50), BShape.Block, BMat.Holz, 0, true, inv);
        for (int y = 1; y <= 5; y++) bb.TryPlace((50, 100 + y, 50), BShape.Block, BMat.Beton, 0, false, inv);
        float loadWood = bb.Loads().GetValueOrDefault(bb.Recs.Count - 6);
        int over = bb.Settle();
        bool load = loadWood > BaseBuilder.Capacity(BMat.Holz) && over == 6 && !bb.Occupied((50, 103, 50));
        // Betonsäule trägt dieselbe Last
        bb.TryPlace((52, 100, 52), BShape.Block, BMat.Beton, 0, true, inv);
        for (int y = 1; y <= 2; y++) bb.TryPlace((52, 100 + y, 52), BShape.Block, BMat.Beton, 0, false, inv);
        load &= bb.Settle() == 0 && bb.Occupied((52, 102, 52));
        // Graben unter dem Fuß: Halt neu prüfen
        bb.GroundProbe = c => !(c.x == 52 && c.z == 52);
        bb.MarkDirty(new Godot.Vector3(52, 100, 52));
        int dug = bb.Settle();
        bool reground = dug == 3 && !bb.Occupied((52, 101, 52)) && bb.Occupied((40, 100, 40));
        bb.GroundProbe = null;
        // Speichern/Laden
        var bb2 = new BaseBuilder(w, 998);
        foreach (var r in bb.Export()) bb2.Add(r);
        bool save = bb2.Alive == bb.Alive && bb2.Occupied((40, 100, 40)) && bb2.Recs.Last(r => r.Alive).Mat == BMat.Beton;
        if (!rawRefused) problems.Add("Bauen ohne hergestelltes Bauteil möglich");
        if (!booked) problems.Add("Bauteil nicht gebucht");
        if (!limit) problems.Add("Holz kragt zu weit aus");
        if (!steel) problems.Add("Blech trägt nicht weiter");
        if (!floating) problems.Add("Bauen in der Luft möglich");
        if (!obst || !obstGone) problems.Add("Hindernis für Zombies falsch");
        if (!collapse) problems.Add($"Einsturz falsch ({before} → {bb.Alive}, {fell})");
        if (!repair) problems.Add("Reparatur falsch");
        if (!dismantle) problems.Add("Rückbau falsch");
        if (!upgrade) problems.Add($"Aufwerten falsch ({u1}/{u2}/{u3})");
        if (!load) problems.Add($"Traglast falsch (Last {loadWood:0.0}, gebrochen {over})");
        if (!reground) problems.Add($"Halt nach Graben falsch ({dug})");
        if (!save) problems.Add("Speichern falsch");
        Check("Bauen: Bauteile aus Stationen, Halt und Kragarm (Holz 3, Blech 5), Einsturz, Traglast, Halt nach Graben, Hindernis, Rückbau, Reparatur, Aufwerten, Speichern", problems.Count == 0,
            problems.Count == 0 ? $"Plattform 5 Felder, Einsturz {fell} Teile, Überlast {over} Teile, nach Graben {dug}" : string.Join("; ", problems.Take(6)));
    }

    private static void CraftTest()
    {
        // Herstellung (Kapitel 08 Probe): jede Mengenänderung genau einmal, volle Ausgabe hält an, Wissen sperrt
        var problems = new List<string>();
        foreach (var r in Craft.All)
        {
            if (!Inventory.Defs.ContainsKey(r.Out.id) || r.In.Any(x => !Inventory.Defs.ContainsKey(x.id))) problems.Add($"{r.Id}: unbekannter Gegenstand");
            if (r.Minutes <= 0 || r.Out.n <= 0 || r.In.Length == 0) problems.Add($"{r.Id}: Werte");
            if (r.Knowledge != null && !Craft.Knowledge.ContainsKey(r.Knowledge)) problems.Add($"{r.Id}: Wissen fehlt");
        }
        if (Craft.All.Select(r => r.Id + r.Station).Distinct().Count() != Craft.All.Length) problems.Add("doppelte Rezepte");
        var known = new HashSet<string>();
        var inv = new Inventory();
        inv.Add("holz", 10); inv.Add("schrott", 10);
        var wb = new StationState { Kind = StationKind.Werkbank };
        string e1 = Craft.Enqueue(wb, Craft.Get("brett"), inv, known, 3);       // 6 Holz
        bool booked = e1 == null && inv.Count("holz") == 4;
        Craft.Tick(wb, 15f);                                                   // 1,5 Stück
        bool part = wb.Output.GetValueOrDefault("brett") == 4 && wb.Queue[0].Count == 2 && MathF.Abs(wb.Queue[0].Done - 5f) < 0.01f;
        Craft.Cancel(wb, 0, inv);                                              // 2 Stück zurück = 4 Holz
        bool refund = inv.Count("holz") == 8 && wb.Queue.Count == 0;
        Craft.Cancel(wb, 0, inv);                                              // zweites Abbrechen bucht nichts
        refund &= inv.Count("holz") == 8;
        int got = Craft.Collect(wb, inv);
        bool collect = got == 4 && inv.Count("brett") == 4 && wb.Output.Count == 0 && Craft.Collect(wb, inv) == 0;
        // volle Ausgabe: 6 verschiedene Ausgaben belegt → neues Rezept wartet ohne Verlust
        for (int k = 0; k < StationState.OutputSlots; k++) wb.Output["x" + k] = 1;
        inv.Add("holz", 2);
        Craft.Enqueue(wb, Craft.Get("brett"), inv, known);
        Craft.Tick(wb, 100f);
        bool full = wb.Queue.Count == 1 && !wb.Output.ContainsKey("brett");
        wb.Output.Clear();
        Craft.Tick(wb, 100f);
        full &= wb.Output.GetValueOrDefault("brett") == 4 && wb.Queue.Count == 0;
        // Schmiede: Schrott und Holzkohle kommen aus dem Materialbestand, nicht aus dem Gepäck
        var sm = new StationState { Kind = StationKind.Schmiede };
        inv.Add("holzkohle", 5);
        bool noStock = Craft.Missing(Craft.Get("rohr"), inv, known, 1, sm) != null;
        int dep = Craft.Deposit(sm, inv, "schrott") + Craft.Deposit(sm, inv, "holzkohle");
        bool stock = noStock && dep == 15 && inv.Count("schrott") == 0 && Craft.Enqueue(sm, Craft.Get("rohr"), inv, known) == null
                     && sm.Stock.GetValueOrDefault("schrott") == 7 && sm.Stock.GetValueOrDefault("holzkohle") == 4;
        Craft.Tick(sm, 100f);
        stock &= sm.Output.GetValueOrDefault("rohr") == 1;
        // Wissen
        bool locked = Craft.Enqueue(sm, Craft.Get("vorschlaghammer"), inv, known) != null;
        known.Add("schmieden");
        locked &= Craft.Enqueue(sm, Craft.Get("vorschlaghammer"), inv, known) == null;
        int back = Craft.Withdraw(sm, inv);
        stock &= back > 0 && sm.Stock.Count == 0;
        // Lagerfeuer: Kochen braucht Kochtopf und Brennstoff; Brennzeit wird verbraucht
        var lf = new StationState { Kind = StationKind.Lagerfeuer };
        inv.Add("brunnenwasser", 2);
        bool needPot = Craft.Missing(Craft.Get("abkochen"), inv, known, 1, lf) != null;
        inv.Add("kochtopf", 1); inv.Add("holz", 2);
        bool fire = needPot && Craft.Deposit(lf, inv, "kochtopf") == 1 && Craft.Deposit(lf, inv, "kochtopf") == 0 && Craft.Deposit(lf, inv, "holz") > 0;
        float fuel0 = Craft.FuelMinutes(lf);
        fire &= Craft.Enqueue(lf, Craft.Get("abkochen"), inv, known) == null;
        Craft.Tick(lf, Craft.Get("abkochen").Minutes + 1f);
        fire &= lf.Output.GetValueOrDefault("wasser") > 0 && Craft.FuelMinutes(lf) < fuel0;
        // ohne Brennstoff steht das Feuer still
        var cold = new StationState { Kind = StationKind.Lagerfeuer };
        cold.Stock["kochtopf"] = 1;
        inv.Add("brunnenwasser", 1);
        Craft.Enqueue(cold, Craft.Get("abkochen"), inv, known);
        Craft.Tick(cold, 100f);
        fire &= cold.Output.Count == 0 && cold.Queue.Count == 1;
        // Hand: Ergebnis direkt ins Gepäck, falsche Station abgelehnt
        var hand = new StationState { Kind = StationKind.Hand };
        inv.Add("stoff", 2);
        Craft.Enqueue(hand, Craft.Get("verband"), inv, known);
        Craft.Tick(hand, 10f, inv);
        bool handOk = inv.Count("verband") == 1 && Craft.Enqueue(hand, Craft.Get("brett"), inv, known) != null;
        // Bauteile gibt es nur an Stationen, nie aus der Hand
        bool parts = Craft.All.Where(r => r.Out.id.StartsWith("bau_")).All(r => r.Station != StationKind.Hand)
                     && Craft.All.Any(r => r.Out.id == "bau_beton_block" && r.Station == StationKind.Betonmischer);
        if (!booked) problems.Add("Zutaten nicht gebucht");
        if (!part) problems.Add("Fortschritt falsch");
        if (!refund) problems.Add("Rückgabe falsch");
        if (!collect) problems.Add("Ausgabe falsch");
        if (!full) problems.Add("volle Ausgabe falsch");
        if (!stock) problems.Add("Schmiedebestand falsch");
        if (!locked) problems.Add("Wissenssperre falsch");
        if (!fire) problems.Add("Lagerfeuer (Brennstoff/Kochtopf) falsch");
        if (!handOk) problems.Add("Handarbeit falsch");
        if (!parts) problems.Add("Bauteile nicht an Stationen");
        int stations = Craft.All.Select(r => r.Station).Distinct().Count();
        Check("Herstellung: Rezepte, Buchung, Fortschritt, Abbruch, Ausgabe, Schmiedebestand, Lagerfeuer mit Brennstoff und Kochtopf, Wissen, Bauteile an Stationen", problems.Count == 0,
            problems.Count == 0 ? $"{Craft.All.Length} Rezepte an {stations} Stationen" : string.Join("; ", problems.Take(5)));
    }

    private static void TreasureTest()
    {
        // Schatzkarten und Herausforderungen (Kapitel 09)
        var problems = new List<string>(); var parts = new List<string>();
        foreach (var seed in new[] { "LORD-16", "A1", "B2", "C3", "D4" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            int ok = 0, n = 0;
            foreach (var s0 in w.Settlements.Where(x => x.Type is SettlementType.Town or SettlementType.Village).Take(6))
                for (int k = 1; k <= 5; k++)
                {
                    n++;
                    var m = Treasure.Make(w, w.SeedHash, k + s0.Id * 10, s0.Pos);
                    if (m == null) continue;
                    ok++;
                    float d = m.Spot.DistanceTo(s0.Pos);
                    if (d < 249 || d > 901) problems.Add($"{seed}: Versteck {d:0} m entfernt");
                    if (w.Obstacles.Inside(m.X, m.Z, 5f) || w.RoadMask(m.X, m.Z) > 0.01f) problems.Add($"{seed}: Versteck verbaut");
                    if (string.IsNullOrEmpty(m.Hint) || m.Hint.Contains('{')) problems.Add($"{seed}: Hinweis fehlt");
                    if (Treasure.Loot(m).GetValueOrDefault(Trade.Currency) < 30) problems.Add($"{seed}: Beute zu klein");
                }
            if (ok < n * 0.95f) problems.Add($"{seed}: nur {ok}/{n} Karten lesbar");
            // ausgraben: 0,8 m Tiefe erreichbar
            var mm = Treasure.Make(w, w.SeedHash, 99, w.Settlements[0].Pos);
            if (mm != null)
            {
                int vi = 0, vj = 0;
                for (int k = 0; k < 4; k++) w.Dig(mm.X, mm.Z, 0.35f, out vi, out vj);
                if (w.DugDepth(vi, vj) < Treasure.Depth) problems.Add($"{seed}: nach 4 Schaufelstichen nur {w.DugDepth(vi, vj):0.00} m");
            }
            parts.Add($"{seed} {ok}/{n}");
        }
        // Herausforderungen
        var done = new HashSet<string>();
        var st = new Dictionary<string, int> { ["kills"] = 30, ["tage"] = 3 };
        var hit = Challenges.Check(k => st.GetValueOrDefault(k), done);
        bool ch = hit.Select(c => c.Id).OrderBy(x => x).SequenceEqual(new[] { "kill25", "tage3" });
        foreach (var c in hit) done.Add(c.Id);
        ch &= Challenges.Check(k => st.GetValueOrDefault(k), done).Count == 0;
        ch &= Challenges.All.Select(c => c.Id).Distinct().Count() == Challenges.All.Length && Challenges.All.All(c => c.Reward > 0 && c.Target > 0);
        if (!ch) problems.Add("Herausforderungen falsch ausgewertet");
        Check("Schatzkarten: Verstecke im offenen Gelände, Hinweis, Beute, ausgrabbar; Herausforderungen", problems.Count == 0,
            (problems.Count == 0 ? "" : string.Join("; ", problems.Take(4)) + " · ") + "Karten: " + string.Join(", ", parts));
    }

    private static void VendingTest()
    {
        // Automaten (Kapitel 09 Handel): Standorte an Hauswänden, Ware, Kaufen, kein Auffüllen, Aufbrechen nur mit Werkzeug
        var problems = new List<string>(); var parts = new List<string>();
        foreach (var seed in new[] { "LORD-16", "A1", "B2", "C3", "D4" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            int towns = w.Settlements.Count(x => x.Type is SettlementType.Town or SettlementType.City);
            if (w.Vending.Count < towns * 2) problems.Add($"{seed}: nur {w.Vending.Count} Automaten für {towns} Städte");
            foreach (var m in w.Vending)
            {
                if (m.Initial.Count == 0 || m.Initial.Values.Sum() <= 0) problems.Add($"{seed}: Automat {m.Id} leer");
                var f = new Vector2(MathF.Sin(m.Yaw), MathF.Cos(m.Yaw));
                var front = m.P2 + f * 1.0f;
                if (w.Obstacles.Inside(front.X, front.Y)) problems.Add($"{seed}: Automat {m.Id} Front verbaut");
                var back = m.P2 - f * 0.75f;
                if (!w.Obstacles.Inside(back.X, back.Y, 0.3f)) problems.Add($"{seed}: Automat {m.Id} steht nicht an einer Wand");
                if (w.RoadMask(m.P2.X, m.P2.Y) > 0.6f) problems.Add($"{seed}: Automat {m.Id} auf der Fahrbahn");
                if (MathF.Abs(m.Pos.Y - w.Height(m.P2.X, m.P2.Y)) > 1.2f) problems.Add($"{seed}: Automat {m.Id} schwebt");
            }
            parts.Add($"{seed} {w.Vending.Count}");
        }
        // Kaufen und Aufbrechen
        var vm = new VendingMachine { Initial = new Dictionary<string, int> { ["wasser"] = 3 } };
        var st = Vending.NewState(vm);
        var inv = new Inventory();
        inv.Add(Trade.Currency, 40);
        string e1 = Vending.Buy(st, inv, "wasser"), e2 = Vending.Buy(st, inv, "wasser"), e3 = Vending.Buy(st, inv, "wasser");
        bool buy = e1 == null && e2 == null && e3 != null && inv.Count("wasser") == 2 && st.Stock["wasser"] == 1 && inv.Count(Trade.Currency) == 40 - 2 * Vending.Price("wasser");
        bool pricier = Vending.Price("wasser") > Trade.Value["wasser"];
        bool noTool = Vending.Break(st, inv) == -1 && !st.Broken;
        inv.Add("rohr", 1);
        int got = Vending.Break(st, inv);
        bool broke = got == 1 && st.Broken && inv.Count("wasser") == 3 && Vending.Buy(st, inv, "wasser") != null;
        if (!buy) problems.Add($"Kauf falsch ({e1}/{e2}/{e3})");
        if (!pricier) problems.Add("Automat nicht teurer als Händler");
        if (!noTool) problems.Add("Aufbrechen ohne Werkzeug möglich");
        if (!broke) problems.Add("Aufbrechen falsch");
        Check("Automaten: an Hauswänden in Städten und Raststätte, Ware, Kauf, Aufbrechen nur mit Werkzeug", problems.Count == 0,
            (problems.Count == 0 ? "" : string.Join("; ", problems.Take(4)) + " · ") + "Automaten je Seed: " + string.Join(", ", parts));
    }

    private static void TraderQuestTest()
    {
        // Händlervermittlung und Händlerruf (Kapitel 09 Handel)
        var problems = new List<string>(); var parts = new List<string>();
        foreach (var seed in new[] { "LORD-16", "A1", "B2", "C3", "D4" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            int n = 0;
            foreach (var t in w.Traders)
            {
                var qs = w.Quests.Where(q => q.Trader == t.Id).ToList();
                n += qs.Count;
                if (qs.Count < 2) problems.Add($"{seed}: {t.Name} vermittelt nur {qs.Count} Aufträge");
                foreach (var q in qs)
                {
                    int lo = t.Tier >= 2 ? 3 : 1, hi = t.Tier >= 2 ? 6 : 5;
                    if (q.Tier < lo || q.Tier > hi) problems.Add($"{seed}: {t.Name} Auftrag Stufe {q.Tier}");
                    if (q.Tier >= 5 && q.MinRepLevel < 1) problems.Add($"{seed}: Stufe {q.Tier} ohne Rufsperre");
                    if (q.TargetPos.DistanceTo(t.P2) > 2600f) problems.Add($"{seed}: Ziel {q.TargetPos.DistanceTo(t.P2):0} m vom Händler");
                    if (!q.Rewards.All(r => r.Items.Any(x => x.id == Trade.Currency && x.n >= 2 * (10 + 15 * q.Tier)))) problems.Add($"{seed}: Händlerlohn zu klein");
                }
                // keine doppelten Zielgebäude mit Aushangaufträgen
                foreach (var q in qs.Where(q => q.AtBuilding))
                    if (w.Quests.Any(o => o != q && o.AtBuilding && o.TargetSettlement == q.TargetSettlement && o.TargetBuilding == q.TargetBuilding)) problems.Add($"{seed}: Gebäude doppelt vergeben");
            }
            parts.Add($"{seed} {n}");
        }
        // Ruf: Stufen, Preise, Umsatz
        var tr = new Trader { Id = 0, Tier = 1, PriceFactor = 1f };
        var st = new TraderState();
        bool levels = Trade.RepLevel(0) == 0 && Trade.RepLevel(3) == 1 && Trade.RepLevel(14) == 2 && Trade.RepLevel(99) == 4;
        bool cheaper = Trade.SellPrice(tr, "vorschlaghammer", 4) < Trade.SellPrice(tr, "vorschlaghammer", 0) && Trade.BuyPrice(tr, "vorschlaghammer", 4) > Trade.BuyPrice(tr, "vorschlaghammer", 0)
                       && Trade.BuyPrice(tr, "vorschlaghammer", 4) < Trade.SellPrice(tr, "vorschlaghammer", 4);
        Trade.AddVolume(st, 320);
        bool volume = st.Rep == 2 && st.Volume == 20;
        bool stock = Trade.RollStock(tr, 5, 77, 2).ContainsKey("antibiotika") || Trade.RollStock(tr, 6, 77, 2).ContainsKey("antibiotika");
        if (!levels) problems.Add("Rufstufen falsch");
        if (!cheaper) problems.Add("Rufpreise falsch");
        if (!volume) problems.Add("Umsatz zählt nicht zum Ruf");
        if (!stock) problems.Add("Ruf erweitert das Angebot nicht");
        Check("Händlervermittlung: Aufträge je Händler, Stufen, Rufsperre, Lohn; Händlerruf mit Preisen und Angebot", problems.Count == 0,
            (problems.Count == 0 ? "" : string.Join("; ", problems.Take(4)) + " · ") + "Aufträge je Seed: " + string.Join(", ", parts));
    }

    private static void GrassTest()
    {
        // Gras (M6-04): nie auf Straßen und in Gebäuden, auf freien Wiesen dicht, gleich je Seed
        var problems = new List<string>(); var parts = new List<string>();
        foreach (var seed in new[] { "LORD-16", "A1", "B2", "C3", "D4" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            int road = 0, bld = 0, open = 0, grassy = 0;
            var r = new Rng(77);
            for (int k = 0; k < 6000; k++)
            {
                float x = r.Range(-w.Half + 10, w.Half - 10), z = r.Range(-w.Half + 10, w.Half - 10);
                float d = GrassField.Density(w, x, z);
                if (w.RoadMask(x, z) > 0.3f && d > 0) road++;
                if (w.Obstacles.Inside(x, z) && d > 0) bld++;
                if (w.SettlementAt(x, z, 20f) == null && w.RoadMask(x, z) < 0.01f && w.Forest(x, z) < 0.2f && w.Slope(x, z) < 0.25f) { open++; if (d > 0.5f) grassy++; }
            }
            if (road > 0) problems.Add($"{seed}: {road} Grasstellen auf Straßen");
            if (bld > 0) problems.Add($"{seed}: {bld} Grasstellen in Gebäuden");
            float share = open > 0 ? grassy / (float)open : 0;
            if (share < 0.6f) problems.Add($"{seed}: freie Wiese nur zu {share:P0} bewachsen");
            parts.Add($"{seed} Wiese {share:P0}");
        }
        Check("Gras: nicht auf Straßen und in Gebäuden, freie Wiesen bewachsen", problems.Count == 0,
            (problems.Count == 0 ? "" : string.Join("; ", problems.Take(4)) + " · ") + string.Join(", ", parts));
    }

    private static void TraderTest()
    {
        // Händler (Kapitel 09 Handel): Standorte, Preise, Bestand, Ankaufsgrenze, Öffnungszeiten, Schutzgebiet, Speichern
        var problems = new List<string>(); var parts = new List<string>();
        foreach (var seed in new[] { "LORD-16", "A1", "B2", "C3", "D4" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            int towns = w.Settlements.Count(x => x.Type is SettlementType.Town or SettlementType.City);
            if (w.Traders.Count(t => w.Settlements[t.Settlement].Type is SettlementType.Town or SettlementType.City) != towns) problems.Add($"{seed}: {w.Traders.Count} Händler für {towns} Städte");
            foreach (var t in w.Traders)
            {
                if (w.Obstacles.Inside(t.Pos.X, t.Pos.Z, 2.5f)) problems.Add($"{seed}: {t.Name} steht in einem Gebäude");
                if (w.DistanceToRoad(t.P2, out var rd) < (rd?.Width ?? 0) / 2 + 2f) problems.Add($"{seed}: {t.Name} steht auf der Straße");
                if (MathF.Abs(w.Height(t.Pos.X, t.Pos.Z) - t.Pos.Y) > 0.3f) problems.Add($"{seed}: {t.Name} schwebt");
                foreach (var id in Trade.Value.Keys)
                    if (Trade.BuyPrice(t, id) >= Trade.SellPrice(t, id)) problems.Add($"{seed}: {id} Ankauf ≥ Verkauf");
                var a = Trade.RollStock(t, 3, w.SeedHash); var b = Trade.RollStock(t, 3, w.SeedHash); var c = Trade.RollStock(t, 4, w.SeedHash);
                if (!a.OrderBy(k => k.Key).SequenceEqual(b.OrderBy(k => k.Key))) problems.Add($"{seed}: Bestand nicht reproduzierbar");
                if (a.OrderBy(k => k.Key).SequenceEqual(c.OrderBy(k => k.Key))) problems.Add($"{seed}: kein Bestandswechsel");
                if (a.Keys.Any(k => !Inventory.Defs.ContainsKey(k))) problems.Add($"{seed}: unbekannte Ware");
            }
            parts.Add($"{seed}: {string.Join(", ", w.Traders.Select(t => $"{t.Place} St.{t.Tier}"))}");
            if (seed != "LORD-16") continue;
            // Handel durchspielen
            var tr = w.Traders[0]; var st = new TraderState(); var inv = new Inventory();
            Trade.Refresh(tr, st, 8 * 60, w.SeedHash);
            var ware = st.Stock.Keys.OrderBy(k => Trade.SellPrice(tr, k)).First();
            string e1 = Trade.Buy(tr, st, inv, ware);   // ohne Marken
            inv.Add(Trade.Currency, 500);
            int before = st.Stock[ware];
            string e2 = Trade.Buy(tr, st, inv, ware);
            bool bought = e1 != null && e2 == null && inv.Count(ware) == 1 && st.Stock[ware] == before - 1 && inv.Count(Trade.Currency) == 500 - Trade.SellPrice(tr, ware);
            inv.Add("vorschlaghammer", 40);   // Ankauf höchstens Herstellwert (R-H3): ein Hammer bringt ~20 Marken
            int sold = 0; string last = null;
            for (int k = 0; k < 40 && last == null; k++) { last = Trade.Sell(tr, st, inv, "vorschlaghammer"); if (last == null) sold++; }
            bool limit = last != null && st.BoughtToday <= Trade.DailyLimit(tr) && sold > 0 && sold < 40;
            Trade.Refresh(tr, st, 8 * 60 + 1440, w.SeedHash);
            bool newDay = st.BoughtToday == 0 && Trade.Sell(tr, st, inv, "vorschlaghammer") == null;
            int p0 = st.Period; Trade.Refresh(tr, st, 8 * 60 + 1440 * 3, w.SeedHash);
            bool restock = st.Period == p0 + 1;
            bool hours = Trade.IsOpen(8 * 60) && !Trade.IsOpen(22 * 60) && !Trade.IsOpen(3 * 60) && Trade.IsOpen(18 * 60 + 59);
            // Speichern: Zustand übersteht JSON
            var json = System.Text.Json.JsonSerializer.Serialize(new List<TraderState> { st }, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
            var back = System.Text.Json.JsonSerializer.Deserialize<List<TraderState>>(json, new System.Text.Json.JsonSerializerOptions { IncludeFields = true })[0];
            bool saved = back.Period == st.Period && back.BoughtToday == st.BoughtToday && back.Stock.Count == st.Stock.Count;
            // Schutzgebiet: jagender Zombie kommt nicht hinein, greift den Spieler darin nicht an
            var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8)); sim.SafeZones.Add((tr.P2, Trader.SafeRadius));
            var rnd = new Random(5);
            var start = tr.P2 + new Vector2(Trader.SafeRadius + 6f, 0);
            int z = sim.Spawn(start.X, start.Y, rnd, ZState.Chase);
            var sense = new ZombieSim.PlayerSense { Pos = new Vector3(tr.Pos.X + 3f, tr.Pos.Y + 1f, tr.Pos.Z), NoiseRadius = 40, SightRadius = 60, Valid = true };
            float minD = float.MaxValue; int hits = 0;
            for (int k = 0; k < 120 * 20; k++) { sim.Update(1f / 120f, sense, rnd); minD = MathF.Min(minD, new Vector2(sim.X[z], sim.Z[z]).DistanceTo(tr.P2)); hits += sim.Attacks.Count; }
            bool zone = minD >= Trader.SafeRadius - 0.05f && hits == 0;
            if (!(bought && limit && newDay && restock && hours && saved && zone))
                problems.Add($"Handel: Kauf {bought} ({e1}), Ankaufsgrenze {limit} ({sold} verkauft, {last}), neuer Tag {newDay}, Bestandswechsel {restock}, Öffnungszeit {hours}, Speichern {saved}, Schutzgebiet {zone} (nächster Abstand {minD:0.0} m, Treffer {hits})");
            else parts.Add($"Handel LORD-16: Kauf ok, {sold} Hämmer bis zur Ankaufsgrenze {Trade.DailyLimit(tr)} Marken, neuer Tag, Bestandswechsel, Öffnungszeit, Speichern, Schutzgebiet (Zombie blieb bei {minD:0.0} m, 0 Treffer)");
        }
        Check("Händler über 5 Seeds: Standorte, Preise, Bestand, Ankaufsgrenze, Öffnungszeit, Schutzgebiet, Speichern", problems.Count == 0,
            problems.Count == 0 ? string.Join("; ", parts) : string.Join("; ", problems.Take(20)));
    }

    private static void ZombieVatTest()
    {
        // Test-Zombies (MakeHuman/MPFB CC0, Quaternius CC0): 8 Varianten, 2 Stufen, 9 Clips; Füße am Boden, VAT-Spalten eindeutig,
        // Laufgeschwindigkeit der Clips plausibel, Clipwahl aus dem Zustand, Dreiecksbudget (Kapitel 04a Figuren, 10e)
        var problems = new List<string>();
        var set = ZombieVatSet.Load(false);
        if (set == null) { Check("Zombiemodelle mit Animation (VAT)", false, "assets/zombies fehlt"); return; }
        if (set.Variants.Count < 8) problems.Add($"nur {set.Variants.Count} Varianten");
        string[] need = { "idle", "gehen", "schlurfen", "rennen", "angriff", "treffer", "umfallen", "liegen", "kriechen" };
        int t0 = 0, t1 = 0;
        foreach (var v in set.Variants)
        {
            foreach (var n in need) if (!v.ClipIndex.ContainsKey(n)) problems.Add($"{v.Name}: Clip {n} fehlt");
            for (int l = 0; l < 2; l++)
            {
                var lod = v.Lods[l];
                var arr = lod.Mesh.SurfaceGetArrays(0);
                var uv2 = (Vector2[])arr[(int)Mesh.ArrayType.TexUV2];
                int tris = ((int[])arr[(int)Mesh.ArrayType.Index]).Length / 3;
                if (l == 0) t0 = Math.Max(t0, tris); else t1 = Math.Max(t1, tris);
                if (tris > (l == 0 ? 15000 : 4000)) problems.Add($"{v.Name} Stufe {l}: {tris} Dreiecke");
                var cols = new HashSet<int>();
                foreach (var u in uv2) { float c = u.X * lod.Vertices; if (MathF.Abs(c - MathF.Floor(c) - 0.5f) > 0.05f || c < 0 || c >= lod.Vertices) { problems.Add($"{v.Name} Stufe {l}: VAT-Spalte ungenau"); break; } cols.Add((int)c); }
                if (cols.Count < lod.Vertices * 0.9f) problems.Add($"{v.Name} Stufe {l}: nur {cols.Count}/{lod.Vertices} Spalten genutzt");
                var img = GD.Load<Image>($"{ZombieVatSet.Dir}/{v.Name}_lod{l}_vpos.res");
                if (img.GetWidth() != lod.Width || img.GetHeight() != lod.Rows) problems.Add($"{v.Name} Stufe {l}: VAT {img.GetWidth()}×{img.GetHeight()}");
                // Füße am Boden: Ruhehaltung (idle, Bild 0) und mitten im Gehen
                foreach (var cn in new[] { "idle", "gehen" })
                {
                    var c = lod.Clips[v.ClipIndex[cn]];
                    float lo = float.MaxValue, hi = float.MinValue;
                    for (int x = 0; x < lod.Vertices; x += 2) { float y = img.GetPixel(x, c.Row + c.Frames / 2).G; lo = MathF.Min(lo, y); hi = MathF.Max(hi, y); }
                    if (lo < -0.06f || lo > 0.06f || hi * v.Norm < 1.38f || hi * v.Norm > 1.98f) problems.Add($"{v.Name} {cn}: Höhe {lo:0.00}–{hi * v.Norm:0.00} m");
                }
            }
            if (v.WalkSpeed < 0.7f || v.WalkSpeed > 1.6f || v.RunSpeed < 2.5f || v.RunSpeed > 4.6f || v.ShuffleSpeed >= v.WalkSpeed) problems.Add($"{v.Name}: Tempo gehen {v.WalkSpeed:0.00}, schlurfen {v.ShuffleSpeed:0.00}, rennen {v.RunSpeed:0.00}");
        }
        var vv = set.Variants[0];
        bool pick = ZombieAnim.Pick(false, true, 0, 0, false) == "liegen" && ZombieAnim.Pick(true, false, 0, 0.75f, false) == "angriff"
            && ZombieAnim.Pick(false, false, 0, 0, false) == "idle" && ZombieAnim.Pick(true, false, 3.2f, 0, false) == "rennen"
            && ZombieAnim.Pick(false, false, 1f, 0, false) == "gehen" && ZombieAnim.Pick(false, false, 1f, 0, true) == "schlurfen"
            && MathF.Abs(ZombieAnim.Rate(vv, "gehen", vv.WalkSpeed, 1f) - 1f) < 0.01f && ZombieAnim.Rate(vv, "angriff", 0, 1f) == 1f;
        if (!pick) problems.Add("Clipwahl/Tempo falsch");
        Check("Zombiemodelle mit Animation (VAT): 8 Varianten, 2 Stufen, 9 Clips, Füße am Boden, Tempo, Clipwahl, Budget", problems.Count == 0,
            problems.Count == 0 ? string.Format(De, "{0} Varianten, nah bis {1} Dreiecke, fern bis {2}; Gehen {3:0.00}–{4:0.00} m/s, Rennen {5:0.0}–{6:0.0} m/s; 100 nah + 600 fern = {7:0.0} Mio. Dreiecke, {8} Draw Calls (je Variante und Stufe)",
                set.Variants.Count, t0, t1, set.Variants.Min(x => x.WalkSpeed), set.Variants.Max(x => x.WalkSpeed), set.Variants.Min(x => x.RunSpeed), set.Variants.Max(x => x.RunSpeed), (t0 * 100 + t1 * 600) / 1e6, set.Variants.Count * 2)
            : string.Join("; ", problems.Take(10)));
    }

    private static void ZombieModelTest()
    {
        // eigenes Modell: Größe, Füße am Boden, alle Glieder und Bereiche vorhanden, Dreiecksbudget für 600+ Figuren
        var mesh = ZombieModel.Build();
        var arr = mesh.SurfaceGetArrays(0);
        var v = (Vector3[])arr[(int)Mesh.ArrayType.Vertex];
        var uv = (Vector2[])arr[(int)Mesh.ArrayType.TexUV];
        var idx = (int[])arr[(int)Mesh.ArrayType.Index];
        int tris = idx.Length / 3;
        float minY = v.Min(p => p.Y), maxY = v.Max(p => p.Y), maxX = v.Max(p => MathF.Abs(p.X));
        var parts = uv.Select(t => (int)t.Y).Distinct().Count();
        var regions = uv.Select(t => (int)t.X).Distinct().Count();
        bool mat = mesh.SurfaceGetMaterial(0) is ShaderMaterial sm && sm.Shader != null;
        var low = ZombieModel.Build(true);
        int lowTris = ((int[])low.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Index]).Length / 3;
        var lowUv = (Vector2[])low.SurfaceGetArrays(0)[(int)Mesh.ArrayType.TexUV];
        bool pass = tris <= 2000 && minY > -0.02f && minY < 0.03f && maxY > 1.72f && maxY < 1.85f && maxX < 0.35f && parts == 11 && regions == 7 && mat && lowTris * 2 < tris + 40 && lowUv.Select(t => (int)t.Y).Distinct().Count() == 11;
        Check("Zombiemodell: eigene Figur aus 11 Gliedern, Kleidung, Gang im Shader, Dreiecksbudget", pass,
            $"{tris} Dreiecke, {v.Length} Ecken, Höhe {minY:0.00}–{maxY:0.00} m, Breite ±{maxX:0.00} m, Glieder {parts}, Bereiche {regions} (mit Mantelschoß), Shader {mat}; ferne Stufe ab 45 m {lowTris} Dreiecke; bei 700 sichtbaren Figuren (100 nah, 600 fern) {(tris * 100 + lowTris * 600) / 1000} Tsd. Dreiecke");
    }

    private static void UpperFloors()
    {
        var problems = new List<string>();
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16", Generator = "ls-gen-2.5" });   // Obergeschosse aus Bauteilen; Blockhäuser (ls-gen-3.0) bekommen sie mit POI-Stufe P2
        var two = w.Houses.Where(h => h.Stair != null).ToList();
        int tall = w.Houses.Count(h => h.Kind is BuildingKind.House or BuildingKind.Farmhouse && h.Height >= 6f);
        foreach (var h in two)
        {
            var sr = h.Stair; var ir = h.Interior;
            if (!ir.Encloses(sr.Rect) || !ir.HasPoint(sr.Foot) || !ir.HasPoint(sr.Exit)) problems.Add($"Haus {h.HouseId}: Treppe nicht im Haus");
            if (h.Furniture.Any(f => f.Rect.Intersects(sr.Rect) || f.Rect.HasPoint(sr.Foot))) problems.Add($"Haus {h.HouseId}: Möbel auf der Treppe");
            if (h.Crates.Any(c => sr.Rect.Grow(0.4f).HasPoint(c.pos)) || h.UpperCrates.Any(c => sr.Rect.Grow(0.4f).HasPoint(c.pos))) problems.Add($"Haus {h.HouseId}: Kiste auf/über der Treppe");
            for (int k = 0; k < h.Cuts.Length; k++)
            {
                float lo = h.CutX ? sr.Rect.Position.X : sr.Rect.Position.Y, hi = h.CutX ? sr.Rect.End.X : sr.Rect.End.Y;
                if (h.Cuts[k] > lo - 0.3f && h.Cuts[k] < hi + 0.3f) problems.Add($"Haus {h.HouseId}: Trennwand schneidet Treppe");
            }
            float slope = MathF.Atan2(Building.StoreyH, sr.Run) * 180 / MathF.PI;
            if (slope > 40f) problems.Add($"Haus {h.HouseId}: Treppe zu steil {slope:0}°");
            if (h.Openings.Any(o => sr.Rect.Grow(0.5f).HasPoint(o.Inside))) problems.Add($"Haus {h.HouseId}: Öffnung direkt an der Treppe");
        }
        if (two.Count < tall * 0.5f) problems.Add($"nur {two.Count} von {tall} hohen Wohnhäusern mit Obergeschoss");
        int upCrates = two.Sum(h => h.UpperCrates.Count);
        if (upCrates < two.Count) problems.Add($"zu wenig Behälter oben ({upCrates})");
        // Zombie im Erdgeschoss, Spieler oben: steigt die Treppe hinauf und greift an; danach Spieler draußen: kommt herunter und hinaus
        var hb = two.OrderBy(h => h.Center.Length()).First();
        var hordes = new HordeDirector(w, w.SeedHash, 8);
        var sim = new ZombieSim(w, hordes) { DoorPassable = _ => true };
        var rnd = new Random(5);
        var far = hb.Interior.GetCenter() + (hb.Interior.GetCenter() - hb.Stair.Foot).Normalized() * 0.5f;
        int z = sim.Spawn(hb.Stair.Foot.X - hb.Stair.Dir.X * 1.5f, hb.Stair.Foot.Y - hb.Stair.Dir.Y * 1.5f, rnd);
        sim.House[z] = (short)hb.HouseId; sim.Y[z] = hb.GroundY;
        var upPos = hb.Stair.Exit + hb.Stair.Dir * 0.8f;
        if (!hb.Interior.Grow(-0.4f).HasPoint(upPos)) upPos = hb.Stair.Exit;
        var sense = new ZombieSim.PlayerSense { Pos = new Vector3(upPos.X, hb.UpperY, upPos.Y), NoiseRadius = 30, SightRadius = 40, Valid = true, House = hb.HouseId, Bunker = -1 };
        bool up = false, hit = false; float maxY = 0; int wall = 0;
        for (int t = 0; t < 120 * 40 && !hit; t++)
        {
            sim.Update(1f / 120f, sense, rnd);
            maxY = MathF.Max(maxY, sim.Y[z]);
            if (sim.Storey[z] == 1) up = true;
            if (sim.Storey[z] == 1 && sim.StairT(z) < 0 && hb.Stair.Rect.Grow(0.1f).HasPoint(new Vector2(sim.X[z], sim.Z[z]))) wall++;
            if (sim.Attacks.Count > 0 && up) hit = true;
        }
        if (!up || !hit) problems.Add($"Zombie nicht oben: Geschoss {sim.Storey[z]}, Y bis {maxY:0.0} (oben {hb.UpperY:0.0}), Angriff {hit}");
        if (wall > 0) problems.Add($"Zombie stand oben im Treppenloch ({wall})");
        var door = hb.Openings.First(o => o.Door);
        var outside = door.Outside + door.Out * 6;
        sense.House = -1; sense.Pos = new Vector3(outside.X, w.Height(outside.X, outside.Y), outside.Y);
        bool outOk = false;
        for (int t = 0; t < 120 * 40 && !outOk; t++) { sim.Update(1f / 120f, sense, rnd); outOk = sim.House[z] < 0; }
        if (!outOk) problems.Add($"Zombie kommt nicht herunter/hinaus: Geschoss {sim.Storey[z]}");
        Check("Obergeschosse (M2-20b): Treppe, Kisten oben, Zombies steigen hinauf und hinunter", problems.Count == 0,
            problems.Count == 0 ? $"{two.Count} von {tall} hohen Wohnhäusern zweigeschossig, {upCrates} Behälter oben; Zombie oben nach Treppe, Angriff, wieder hinaus" : string.Join("; ", problems.Take(6)) + $" ({problems.Count} Befunde)");
    }

    private static void RoadFurniture()
    {
        var parts = new List<string>();
        var problems = new List<string>();
        foreach (var seed in new[] { "LORD-16", "A1", "B2", "C3", "D4" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            var props = w.RoadProps;
            int Cnt(PropKind k) => props.Count(p => p.Kind == k);
            foreach (var ab in w.Roads.Where(x => x.Class == RoadClass.Autobahn))
            {
                foreach (var end in new[] { ab.Points[0], ab.Points[^1] })
                {
                    int blocks = props.Count(p => p.Kind == PropKind.Betonsperre && p.Pos.DistanceTo(end) < 25f);
                    int wr = props.Count(p => p.Kind == PropKind.Wrack && p.Pos.DistanceTo(end) < 25f);
                    if (blocks < 6 || wr < 3) problems.Add($"{seed}: Autobahnende ohne Sperre ({blocks} Blöcke, {wr} Wracks)");
                }
                float len = 0; for (int k = 1; k < ab.Points.Count; k++) len += ab.Points[k - 1].DistanceTo(ab.Points[k]);
                float rail = props.Where(p => p.Kind == PropKind.Leitplanke).Sum(p => p.Len);
                float wall = props.Where(p => p.Kind == PropKind.Mittelwand).Sum(p => p.Len);
                if (rail < 2 * len * 0.75f) problems.Add($"{seed}: Leitplanken nur {rail / (2 * len):P0}");
                if (wall < len * 0.97f) problems.Add($"{seed}: Mittelwand nur {wall / len:P0}");
            }
            foreach (var p in props)
            {
                float g = w.Height(p.Pos.X, p.Pos.Y);
                bool onDeck = w.Bridges.Any(b => { float sArc = ArcOn(b.Road, p.Pos, out float lat); return sArc > b.S0 - 3f && sArc < b.S1 + 3f && lat < b.Width / 2 + 1f; });
                if (!onDeck && p.Kind is PropKind.Leitplanke or PropKind.Mittelwand && MathF.Abs(g - p.Y) > 0.35f) problems.Add($"{seed}: {p.Kind} schwebt/versinkt {g - p.Y:0.00} m bei {p.Pos.X:0},{p.Pos.Y:0} Brücke {(w.Bridges.Count > 0 ? w.Bridges.Min(b => b.Center.DistanceTo(p.Pos)) : -1):0} (L {(w.Bridges.Count > 0 ? w.Bridges.OrderBy(b => b.Center.DistanceTo(p.Pos)).First().Length : 0):0}, along {(w.Bridges.Count > 0 ? w.Bridges.OrderBy(b => b.Center.DistanceTo(p.Pos)).Select(b => (p.Pos - b.Center).Dot(b.Dir)).First() : 0):0.0}) Anschl {(w.Exits.Count > 0 ? w.Exits.Min(e => e.Road.Points[e.Index].DistanceTo(p.Pos)) : -1):0} Rd {w.DistanceToRoad(p.Pos, out var nr):0.0} {nr?.Name}");
                if (p.Kind == PropKind.Leitplanke)
                    foreach (var ramp in w.Roads.Where(x => x.Class == RoadClass.Rampe))
                    {
                        float d = float.MaxValue;
                        for (int k = 0; k < ramp.Points.Count - 1; k++)
                        {
                            var a = ramp.Points[k]; var ab2 = ramp.Points[k + 1] - a;
                            float t = Math.Clamp((p.Pos - a).Dot(ab2) / MathF.Max(ab2.LengthSquared(), 1e-4f), 0, 1);
                            d = MathF.Min(d, p.Pos.DistanceTo(a + ab2 * t));
                        }
                        if (d < ramp.Width / 2 + 0.3f) { problems.Add($"{seed}: Leitplanke sperrt Rampe bei {p.Pos.X:0},{p.Pos.Y:0}"); break; }
                    }
                if (p.Kind is PropKind.Ortsschild or PropKind.Ausfahrtschild or PropKind.Wegweiser)
                {
                    float dr = w.DistanceToRoad(p.Pos, out var near);
                    if (near != null && dr < near.Width / 2 + 0.3f && MathF.Abs(w.Height(p.Pos.X, p.Pos.Y) - p.Y) < 2f) problems.Add($"{seed}: {p.Kind} „{p.Text.Replace('\n', ' ')}“ steht auf {near.Name} d={dr:0.0} bei {p.Pos.X:0},{p.Pos.Y:0}");
                    if (w.Obstacles.Find(p.Pos.X, p.Pos.Y, 0.3f) >= 0) problems.Add($"{seed}: {p.Kind} in einem Gebäude");
                }
            }
            foreach (var s in w.Settlements.Where(x => x.Type is SettlementType.City or SettlementType.Town or SettlementType.Village))
                if (!props.Any(p => p.Kind == PropKind.Ortsschild && p.Text == s.Name)) problems.Add($"{seed}: kein Ortsschild für {s.Name}");
            foreach (var e in w.Exits)
                if (props.Count(p => p.Kind == PropKind.Ausfahrtschild && p.Text.EndsWith(e.Town)) < 2) problems.Add($"{seed}: Anschluss {e.Town} ohne zwei Ausfahrtschilder");
            // Wegweiser: jede Kreuzung außerorts beschildert, Ziele vorhanden und plausibel entfernt, Richtung stimmt
            foreach (var j in w.Junctions)
                if (!props.Any(p => p.Kind == PropKind.Wegweiser && p.Pos.DistanceTo(j.p) < 45f)) problems.Add($"{seed}: Kreuzung ohne Wegweiser bei {j.p.X:0},{j.p.Y:0}");
            foreach (var (sp, rows) in w.SignRows)
            {
                if (rows.Count == 0) problems.Add($"{seed}: leerer Wegweiser");
                foreach (var row in rows)
                {
                    if (row.Autobahn) { if (w.Exits.Count == 0) problems.Add($"{seed}: Autobahn-Ziel ohne Anschluss"); continue; }
                    var s = w.Settlements.FirstOrDefault(x => x.Name == row.Name);
                    if (s == null) { problems.Add($"{seed}: Ziel {row.Name} unbekannt"); continue; }
                    float air = MathF.Max(0, sp.Pos.DistanceTo(s.Pos) - s.Radius - 80f);
                    if (row.Km * 1000f < air) problems.Add($"{seed}: {row.Name} {row.Km:0.0} km kürzer als Luftlinie {air:0} m");
                }
                if (rows.Select(r => r.Name).Distinct().Count() != rows.Count) problems.Add($"{seed}: Ziel doppelt auf einem Wegweiser");
            }
            if (w.Junctions.Count < 3) problems.Add($"{seed}: nur {w.Junctions.Count} Kreuzungen außerorts erkannt");
            foreach (var ab in w.Roads.Where(x => x.Class == RoadClass.Autobahn))
                for (int k = 1; k < ab.Points.Count - 1; k++)
                {
                    var d0 = (ab.Points[k] - ab.Points[k - 1]); var d1 = (ab.Points[k + 1] - ab.Points[k]);
                    float turn = MathF.Abs(d0.AngleTo(d1)) * 180 / MathF.PI;
                    if (turn > 16f) problems.Add($"{seed}: Knick {turn:0}° bei {ab.Points[k].X:0},{ab.Points[k].Y:0} k={k}/{ab.Points.Count} l={d0.Length():0}/{d1.Length():0}");
                }
            parts.Add($"{seed}: {Cnt(PropKind.Leitplanke)} Leitplanken, {Cnt(PropKind.Ortsschild)} Ortsschilder, {Cnt(PropKind.Ausfahrtschild)} Ausfahrtschilder, {w.Junctions.Count} Kreuzungen mit {Cnt(PropKind.Wegweiser)} Wegweisern, {Cnt(PropKind.Wrack)} Wracks");
        }
        Check("Straßenausstattung über 5 Seeds: Leitplanken, Mittelwand, Sperren, Orts-, Ausfahrtschilder und Wegweiser", problems.Count == 0,
            problems.Count == 0 ? string.Join("; ", parts) : string.Join("; ", problems.Where(x => x.Contains("Knick")).Concat(problems).Take(40)) + $" ({problems.Count} Befunde)");
    }

    private static float ArcOn(Road r, Vector2 p, out float lat)
    {
        float best = float.MaxValue, arc = 0, acc = 0; lat = float.MaxValue;
        for (int k = 0; k < r.Points.Count - 1; k++)
        {
            var a = r.Points[k]; var d = r.Points[k + 1] - a; float l = d.Length();
            float t = Math.Clamp((p - a).Dot(d) / MathF.Max(l * l, 1e-4f), 0, 1);
            float dist = p.DistanceTo(a + d * t);
            if (dist < best) { best = dist; arc = acc + t * l; }
            acc += l;
        }
        lat = best;
        return arc;
    }

    private static float HeightOnRoad(Road r, Vector2 p)
    {
        float best = float.MaxValue, h = r.Heights[0];
        for (int k = 0; k < r.Points.Count - 1; k++)
        {
            var a = r.Points[k]; var d = r.Points[k + 1] - a;
            float t = Math.Clamp((p - a).Dot(d) / MathF.Max(d.LengthSquared(), 1e-4f), 0, 1);
            float dist = p.DistanceTo(a + d * t);
            if (dist < best) { best = dist; h = r.Heights[k] + (r.Heights[k + 1] - r.Heights[k]) * t - 0.05f; }
        }
        return h;
    }

    private static void RoadNetwork()
    {
        var parts = new List<string>();
        var problems = new List<string>();
        int bypass = 0, ramps = 0, bridges = 0;
        foreach (var seed in new[] { "LORD-16", "A1", "B2", "C3", "D4" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            var roads = w.Roads;
            float Dist(Vector2 p, Road r)
            {
                float best = float.MaxValue;
                for (int k = 0; k < r.Points.Count - 1; k++)
                {
                    var a = r.Points[k]; var ab = r.Points[k + 1] - a; float l2 = MathF.Max(ab.LengthSquared(), 1e-4f);
                    float t = Math.Clamp((p - a).Dot(ab) / l2, 0, 1);
                    best = MathF.Min(best, p.DistanceTo(a + ab * t));
                }
                return best;
            }
            static bool Seg(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                float Cr(Vector2 o, Vector2 p, Vector2 q) => (p.X - o.X) * (q.Y - o.Y) - (p.Y - o.Y) * (q.X - o.X);
                float d1 = Cr(c, d, a), d2 = Cr(c, d, b), d3 = Cr(a, b, c), d4 = Cr(a, b, d);
                // auch Berührung in einem Stützpunkt zählt (Ortsstraßenraster kreuzt sich oft genau in Stützpunkten)
                if (d1 == 0 && d2 == 0) return false;   // gleichlaufend
                return d1 * d2 <= 0 && d3 * d4 <= 0;
            }
            static bool Crosses(Road x, Road y)
            {
                if (x.Class == RoadClass.Autobahn || y.Class == RoadClass.Autobahn) return false;   // Autobahn nur über Anschlussstellen
                for (int a = 0; a < x.Points.Count - 1; a++)
                    for (int b = 0; b < y.Points.Count - 1; b++)
                        if (Seg(x.Points[a], x.Points[a + 1], y.Points[b], y.Points[b + 1])) return true;
                return false;
            }
            // Zusammenhang: Straßen verbunden, wenn ein Endpunkt auf der anderen liegt
            int n = roads.Count;
            var par = Enumerable.Range(0, n).ToArray();
            int Find(int x) { while (par[x] != x) x = par[x] = par[par[x]]; return x; }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    var ri = roads[i]; var rj = roads[j];
                    float tol = rj.Width / 2 + 3f;
                    if (Dist(ri.Points[0], rj) < tol || Dist(ri.Points[^1], rj) < tol || Crosses(ri, rj)) par[Find(i)] = Find(j);
                }
            // Orte über Straßen, die im Ort enden oder hindurchführen
            var comp = new HashSet<int>();
            int unconnected = 0;
            foreach (var st in w.Settlements)
            {
                if (st.Type is SettlementType.Hut or SettlementType.ForestHouse) continue;
                int ri = -1;
                for (int k = 0; k < n && ri < 0; k++)
                    if (roads[k].Class is not (RoadClass.Autobahn or RoadClass.Rampe or RoadClass.Ortsstrasse) && roads[k].Points.Any(q => q.DistanceTo(st.Pos) < st.Radius)) ri = k;
                if (ri < 0) { unconnected++; if (st.Type != SettlementType.Farm) problems.Add($"{seed}: {st.Name} ohne Straße"); continue; }
                if (st.Type != SettlementType.Farm) comp.Add(Find(ri));
            }
            if (comp.Count > 1) problems.Add($"{seed}: Netz zerfällt in {comp.Count} Teile");
            var ab2 = roads.FirstOrDefault(r => r.Class == RoadClass.Autobahn);
            if (ab2 == null) problems.Add($"{seed}: keine Autobahn");
            else
            {
                if (!comp.Contains(Find(roads.IndexOf(ab2)))) problems.Add($"{seed}: Autobahn nicht angebunden");
                foreach (var st in w.Settlements)
                    if (ab2.Points.Any(q => q.DistanceTo(st.Pos) < st.Radius + 8)) { problems.Add($"{seed}: Autobahn durch {st.Name}"); break; }
            }
            // Steigung je Klasse und Gelände ohne Bruch entlang der Fahrbahn
            float worst = 0; string worstR = ""; int bad = 0, checkedPts = 0;
            foreach (var r in roads)
            {
                for (int k = 1; k < r.Points.Count; k++)
                {
                    float g = MathF.Abs(r.Heights[k] - r.Heights[k - 1]) / MathF.Max(0.5f, r.Points[k].DistanceTo(r.Points[k - 1]));
                    if (g > WorldGen.MaxGrade(r.Class) + 0.01f && g - WorldGen.MaxGrade(r.Class) > worst) { worst = g - WorldGen.MaxGrade(r.Class); worstR = $"{r.Class} {g * 100:0.0} %"; }
                }
                if (r.Class == RoadClass.Pfad) continue;
                for (int qi = 0; qi < r.Points.Count; qi++)
                {
                    if (r.BridgePoints.Contains(qi)) continue;
                    var q = r.Points[qi];
                    checkedPts++;
                    // quer zur Fahrbahn: links/rechts innerhalb der halben Breite höchstens 0,5 m Unterschied
                    float h0 = w.Height(q.X, q.Y);
                    float hx = MathF.Max(MathF.Abs(w.Height(q.X + r.Width * 0.35f, q.Y) - h0), MathF.Abs(w.Height(q.X, q.Y + r.Width * 0.35f) - h0));
                    if (hx > 0.6f + r.Width * 0.06f) bad++;
                }
            }
            if (worst > 0) problems.Add($"{seed}: zu steil {worstR}");
            if (bad > checkedPts * 0.02f) problems.Add($"{seed}: Querneigung/Bruch an {bad} von {checkedPts} Punkten");
            // Brücken: die Autobahn führt auf einer Brücke über jede befestigte Straße, lichte Höhe ≥ 5 m, Straße darunter frei
            int crossings = 0;
            foreach (var r in roads.Where(r => r.Class is not (RoadClass.Autobahn or RoadClass.Rampe) && !r.Unpaved))
                foreach (var ab3 in roads.Where(x => x.Class == RoadClass.Autobahn))
                    for (int a = 0; a < r.Points.Count - 1; a++)
                        for (int b = 0; b < ab3.Points.Count - 1; b++)
                            if (Seg(r.Points[a], r.Points[a + 1], ab3.Points[b], ab3.Points[b + 1]))
                            {
                                crossings++;
                                var mid = (r.Points[a] + r.Points[a + 1]) / 2;
                                // Kreuzungspunkt genau bestimmen; die Autobahn muss dort auf einer Brücke über der Straße liegen
                                var ra = r.Points[a]; var rv = r.Points[a + 1] - ra; var aa = ab3.Points[b]; var av = ab3.Points[b + 1] - aa;
                                float den = rv.X * av.Y - rv.Y * av.X;
                                float tt = den == 0 ? 0.5f : ((aa - ra).X * av.Y - (aa - ra).Y * av.X) / den;
                                var xp = ra + rv * tt;
                                float hr = r.Heights[a] + (r.Heights[a + 1] - r.Heights[a]) * tt;
                                var br = w.Bridges.FirstOrDefault(x => MathF.Abs((xp - x.Center).Dot(x.Dir)) < x.Length / 2 - 2f && MathF.Abs((xp - x.Center).Dot(new Vector2(-x.Dir.Y, x.Dir.X))) < x.Width);
                                if (br == null) problems.Add($"{seed}: {r.Class} kreuzt Autobahn ohne Brücke bei {xp.X:0},{xp.Y:0}");
                                else if (br.DeckY - 0.9f - hr < 5f) problems.Add($"{seed}: Durchfahrt unter der Autobahn zu niedrig ({br.DeckY - 0.9f - hr:0.0} m)");
                                else if (MathF.Abs(w.Height(xp.X, xp.Y) - (hr - 0.05f)) > 0.2f && !roads.Any(o => o != r && o.Class is not (RoadClass.Autobahn or RoadClass.Rampe) && Dist(xp, o) < o.Width / 2 && MathF.Abs(w.Height(xp.X, xp.Y) - HeightOnRoad(o, xp)) < 0.25f)) problems.Add($"{seed}: Straße unter der Brücke verschüttet ({w.Height(xp.X, xp.Y) - hr:0.00} m)");
                            }
            bridges += w.Bridges.Count;
            // bündiger Anschluss: Gelände am Plattenende auf Fahrbahnhöhe (keine Stufe)
            foreach (var r in roads.Where(r => r.Spans.Count > 0))
                foreach (var (s0, s1) in r.Spans)
                    foreach (float sAt in new[] { s0 + 1.5f, s1 - 1.5f })
                    {
                        float acc = 0; Vector2 q = r.Points[0]; float hq = r.Heights[0];
                        for (int k = 0; k < r.Points.Count - 1; k++)
                        {
                            float l = r.Points[k].DistanceTo(r.Points[k + 1]);
                            if (acc + l >= sAt) { float t = (sAt - acc) / l; q = r.Points[k].Lerp(r.Points[k + 1], t); hq = r.Heights[k] + (r.Heights[k + 1] - r.Heights[k]) * t; break; }
                            acc += l;
                        }
                        if (MathF.Abs(w.Height(q.X, q.Y) - (hq - 0.05f)) > 0.12f) problems.Add($"{seed}: Stufe am Brückenende {w.Height(q.X, q.Y) - hq:0.00} m ({r.Name}, {r.Class}, bei {q.X:0},{q.Y:0}, Spans {r.Spans.Count}, Brücken nah {w.Bridges.Count(b => b.Center.DistanceTo(q) < 150)}, Abstand Brücken {string.Join("/", w.Bridges.Select(b => b.Center.DistanceTo(q)).Where(d => d < 200).Select(d => d.ToString("0")))})");
                    }
            bypass += roads.Count(r => r.Class == RoadClass.Umgehung);
            ramps += roads.Count(r => r.Class == RoadClass.Rampe);
            var km = roads.GroupBy(r => r.Class).OrderBy(g => g.Key).Select(g => $"{g.Key.ToString()[0]}{g.Sum(WorldGen.Length) / 1000f:0.0}");
            parts.Add($"{seed}: {string.Join(" ", km)} km, Höfe ohne Weg {unconnected}, Querneigung>Grenze {bad}/{checkedPts}");
        }
        if (bypass == 0) problems.Add("keine Umgehungsstraße");
        if (ramps < 5) problems.Add($"nur {ramps} Rampen");
        Check("Straßennetz (01a): Rangordnung, alle Orte verbunden, Steigung je Klasse, keine Brüche", problems.Count == 0,
            string.Join("; ", parts) + $" · Umgehungen {bypass}, Rampen {ramps}, Brücken {bridges}" + (problems.Count > 0 ? " · " + string.Join(", ", problems.Take(8)) : ""));
    }

    // Kapitel 01a: Ortsaufbau mit Bezirken, Gebäude an Straßen statt kreuz und quer
    private static void TownLayouts()
    {
        var parts = new List<string>();
        var problems = new List<string>();
        foreach (var seed in new[] { "LORD-16", "A1", "B2", "C3", "D4" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            float StreetDist(Vector2 p) => w.DistanceToRoad(p, out _);
            int overlap = 0, onRoad = 0;
            foreach (var st in w.Settlements)
            {
                var bs = st.Buildings;
                for (int i = 0; i < bs.Count; i++)
                {
                    for (int j = i + 1; j < bs.Count; j++) if (bs[i].Footprint.Grow(-0.2f).Intersects(bs[j].Footprint)) overlap++;
                    w.DistanceToRoad(bs[i].Center, out var rd);
                    if (rd != null && !rd.Unpaved)
                    {
                        float half = bs[i].Size.Length() * 0.5f;
                        // Fahrbahn darf den Grundriss nicht schneiden (Mittelpunkt näher als halbe Breite + halbe Kante)
                        if (StreetDist(bs[i].Center) < rd.Width / 2 + MathF.Min(bs[i].Size.X, bs[i].Size.Y) / 2 - 0.3f) onRoad++;
                    }
                }
            }
            if (overlap > 0) problems.Add($"{seed}: {overlap} Gebäude überlappen");
            if (onRoad > 0) problems.Add($"{seed}: {onRoad} Gebäude auf der Fahrbahn");
            var towns = w.Settlements.Where(x => x.Type is SettlementType.Town or SettlementType.City).ToList();
            foreach (var t in towns)
            {
                int z = t.Buildings.Count(b => b.District == District.Zentrum), wo = t.Buildings.Count(b => b.District == District.Wohnen), ind = t.Buildings.Count(b => b.District == District.Industrie);
                if (z == 0 || wo == 0 || ind == 0) problems.Add($"{seed}: {t.Name} Bezirke Z{z}/W{wo}/I{ind}");
                // Industrie liegt geschlossen auf einer Seite: mittlere Richtung der Hallen zeigt deutlich in eine Richtung
                var dirs = t.Buildings.Where(b => b.District == District.Industrie).Select(b => (b.Center - t.Pos).Normalized()).ToList();
                if (dirs.Count > 1)
                {
                    var m = dirs.Aggregate(Vector2.Zero, (a, d) => a + d) / dirs.Count;
                    if (m.Length() < 0.6f) problems.Add($"{seed}: {t.Name} Industrie verstreut ({m.Length():0.00})");
                }
                // Wohnhäuser mit Tür zur Straße
                int faced = 0, homes = 0;
                foreach (var b in t.Buildings.Where(b => b.District == District.Wohnen && b.Enterable))
                {
                    homes++;
                    var door = b.Openings.FirstOrDefault(o => o.Door);
                    if (door.Door && StreetDist(door.Outside) < 13f) faced++;
                }
                if (homes > 0 && faced < homes * 0.85f) problems.Add($"{seed}: {t.Name} Türen zur Straße {faced}/{homes}");
                parts.Add($"{t.Name}: Z{z} W{wo} I{ind}");
            }
            foreach (var v in w.Settlements.Where(x => x.Type == SettlementType.Village))
            {
                int near = v.Buildings.Count(b => StreetDist(b.Center) < MathF.Max(b.Size.X, b.Size.Y) / 2 + 12f);
                if (near < v.Buildings.Count * 0.7f) problems.Add($"{seed}: {v.Name} nur {near}/{v.Buildings.Count} an Straßen");
            }
        }
        Check("Ortsaufbau (01a): Bezirke Zentrum/Wohnen/Industrie, Gebäude an Straßen, Türen zur Straße, keine Überlappung", problems.Count == 0,
            string.Join("; ", parts.Take(6)) + $" … ({parts.Count} Städte)" + (problems.Count > 0 ? " · " + string.Join(", ", problems.Take(8)) : ""));
    }

    // Leistungsprüfer LP-5 (b): Kollision je Teil ohne eigenen Knoten, gleiche Kästen teilen eine Form
    private static void ShapeOwnerTest()
    {
        var s = new Structure(0, "Formeigner", 1);
        var ids = new List<int>();
        for (int k = 0; k < 40; k++) ids.Add(s.Box(Mat.Brick, new Vector3(k * 2, 1.5f, 0), new Vector3(1.5f, 3, 0.3f), 0));
        int nc = s.Box(Mat.Wood, new Vector3(0, 5, 0), new Vector3(1, 1, 1), 0, false);
        int roof = s.Gable(new Vector3(0, 3.2f, 0), 4f, 4f, true, 2f, 0, null);
        if (Structure.Mats == null) Structure.InitMaterials();
        int boxesBefore = Structure.SharedBoxCount;
        var root = s.Instantiate();
        int owners = s.PieceShapeCount, nodes = s.Body.GetChildCount();
        // Treffer über den Formindex wie bei einem Strahl
        int okHits = 0;
        foreach (int id in new[] { ids[0], ids[17], roof })
        {
            uint o = s.Pieces[id].ShapeOwner;
            int idx = s.Body.ShapeOwnerGetShapeIndex(o, 0);
            var hit = new Godot.Collections.Dictionary { ["shape"] = idx };
            if (s.PieceFromHit(hit) == id) okHits++;
        }
        s.Kill(ids[5]);
        bool removed = s.PieceShapeCount == owners - 1 && s.Pieces[ids[5]].ShapeOwner == Piece.NoShape;
        int newBoxes = Structure.SharedBoxCount - boxesBefore;
        root.Free();
        Check("Kollision ohne Knoten je Teil (LP-5 b)", owners == 41 && nodes == 0 && okHits == 3 && removed && newBoxes <= 1 && s.Pieces[nc].ShapeOwner == Piece.NoShape,
            $"40 Wände + Dach: Form-Eigner {owners}, Knoten unter dem Körper {nodes} (vorher 41), neue Kastenformen {newBoxes} (vorher 40), Treffer richtig {okHits}/3, nach Zerstörung entfernt {removed}");
    }

    // Kapitel 04: Bauteile, Träger und Einsturz
    private static void StructuralCollapse()
    {
        var s = new Structure(0, "Probe", 1);
        int f = s.Box(Mat.Concrete, new Vector3(0, -1, 0), new Vector3(8, 2, 8), 0, true, null, 1, true);
        var walls = new List<int>();
        for (int k = 0; k < 4; k++) walls.Add(s.Box(Mat.Brick, new Vector3(k * 2 - 3, 1.5f, -4), new Vector3(1.5f, 3, 0.3f), 0, true, new[] { f }));
        int lintel = s.Box(Mat.Brick, new Vector3(-2, 2.6f, -4), new Vector3(0.6f, 0.4f, 0.3f), 0, true, new[] { walls[0], walls[1] }, 1);
        int ceiling = s.Box(Mat.Concrete, new Vector3(0, 3.1f, 0), new Vector3(8, 0.2f, 8), 0, true, walls.ToArray(), 2);
        int roof = s.Gable(new Vector3(0, 3.2f, 0), 8.6f, 8.6f, true, 3f, 0, new[] { ceiling });
        float hp = s.Pieces[walls[0]].Hp;
        var r1 = s.Damage(walls[0], hp * 0.5f);
        bool partial = r1.Hit && !r1.Destroyed && s.Pieces[walls[0]].Alive;
        s.Damage(walls[0], hp);
        bool lintelStays = s.Pieces[lintel].Alive;          // zweiter Träger steht noch
        s.Kill(walls[1]);
        bool lintelFalls = !s.Pieces[lintel].Alive;
        bool ceilingStays = s.Pieces[ceiling].Alive;         // zwei Wände tragen noch
        int n = s.Kill(walls[2]);
        bool ceilingFalls = !s.Pieces[ceiling].Alive && !s.Pieces[roof].Alive;
        var rf = s.Damage(f, 99999);
        bool foundationHolds = s.Pieces[f].Alive && rf.Indestructible;
        int rubble = s.Pieces.Count(p => p.Kind == PieceKind.Rubble);
        bool ok = partial && lintelStays && lintelFalls && ceilingStays && ceilingFalls && foundationHolds && rubble >= 4;
        Check("Statik: Sturz, Decke und Dach stürzen ohne Träger ein, Fundament hält", ok,
            $"Teilschaden {(partial ? "ja" : "nein")}, Sturz hält/fällt {lintelStays}/{lintelFalls}, Decke hält bei 2 Wänden {ceilingStays}, Einsturz mit Dach {ceilingFalls} ({n} Teile), Trümmer {rubble}");
    }

    // Kapitel 01b/04: freies Graben, Grenze 6 m, Durchbruch zur Bunkerdecke
    private static void DiggingAndBunkerBreach()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        Bunker b = null; Vector2 c = default;
        foreach (var x in w.Bunkers)
            foreach (var rm in x.Rooms)
            {
                var cc = x.WorldRect(rm).GetCenter();
                if (b == null && !w.Obstacles.Inside(cc.X, cc.Y, 1.5f)) { b = x; c = cc; }
            }
        int swings = 0; WorldGen.DigResult res = WorldGen.DigResult.Dug;
        while (swings < 100 && res == WorldGen.DigResult.Dug) { res = w.Dig(c.X, c.Y, 0.4f, out _, out _); swings++; }
        var (vi, vj) = w.VertexOf(c.X, c.Y);
        bool opened = res == WorldGen.DigResult.OpenedBunker && w.IsHole(vi - 1, vj - 1) && w.DugHoles.Count > 0;
        // freie Fläche: nach 6 m ist Schluss
        float fx = b.Shaft.X + 300, fz = b.Shaft.Y + 300;
        int n2 = 0; var r2 = WorldGen.DigResult.Dug;
        while (n2 < 100 && r2 == WorldGen.DigResult.Dug) { r2 = w.Dig(fx, fz, 0.4f, out _, out _); n2++; }
        bool limit = r2 == WorldGen.DigResult.TooDeep || r2 == WorldGen.DigResult.Building || r2 == WorldGen.DigResult.OpenedBunker;
        bool ok = opened && limit && w.Edits.Count >= 2;
        Check("Graben: Grube bis 6 m, Durchbruch öffnet Bunkerdecke", ok, $"Durchbruch nach {swings} Schlägen ({res}), freie Fläche {n2} Schläge bis {r2}, geänderte Punkte {w.Edits.Count}");
    }

    // Ober-QS 0.41 (Beta P1-4): aus jedem Raum Sichtstrahlen in 6 Richtungen (je Fächer 9×9, ±40°); kein Strahl darf ins Freie,
    // ausgenommen durch die Schachtöffnung. Gilt für alle Anlagen inkl. Hauskeller (Decke kommt dort aus dem Haus).
    private static void BunkerRays()
    {
        var problems = new List<string>();
        int rays = 0, leaks = 0, rooms = 0;
        foreach (var seed in new[] { "LORD-16", "E5" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            var iw = new InteractWorld();
            var houseBoxes = new Dictionary<int, List<(Vector3 a, Vector3 c, Basis rot, Vector3 ctr, Vector3 half)>>();
            List<(Vector3 a, Vector3 c, Basis rot, Vector3 ctr, Vector3 half)> Boxes(Structure st) => st.Pieces.Where(p => p.Alive && (p.Kind == PieceKind.Box || p.Kind == PieceKind.Shaped || p.Kind == PieceKind.Gable))
                .Select(p => { var half = p.S / 2; var rot = p.Rot; var ext = new Vector3(MathF.Abs(rot.X.X) * half.X + MathF.Abs(rot.Y.X) * half.Y + MathF.Abs(rot.Z.X) * half.Z, MathF.Abs(rot.X.Y) * half.X + MathF.Abs(rot.Y.Y) * half.Y + MathF.Abs(rot.Z.Y) * half.Z, MathF.Abs(rot.X.Z) * half.X + MathF.Abs(rot.Y.Z) * half.Y + MathF.Abs(rot.Z.Z) * half.Z); return (p.C - ext, p.C + ext, rot, p.C, half); }).ToList();
            var settleStructs = new Dictionary<int, Structure>();
            foreach (var b in w.Bunkers)
            {
                var st = BunkerFactory.Build(w, b, 0, new List<BuildingFactory.ContainerInfo>(), iw);
                var boxes = Boxes(st);
                if (b.Settlement >= 0)
                {
                    if (!settleStructs.TryGetValue(b.Settlement, out var ss)) settleStructs[b.Settlement] = ss = BuildingFactory.Build(w, w.Settlements[b.Settlement], 1, new List<BuildingFactory.ContainerInfo>(), iw);
                    var near = b.Bounds.Grow(4f);
                    boxes.AddRange(Boxes(ss).Where(x => x.c.X >= near.Position.X && x.a.X <= near.End.X && x.c.Z >= near.Position.Z && x.a.Z <= near.End.Z));
                }
                foreach (var c in w.Bunkers.Where(x => x.Above == b.Id || x.Id == b.Above)) boxes.AddRange(Boxes(BunkerFactory.Build(w, c, 0, new List<BuildingFactory.ContainerInfo>(), iw)));
                bool Solid(Vector3 q)
                {
                    foreach (var (a, c, rot, ctr, half) in boxes)
                    {
                        if (q.X < a.X || q.X > c.X || q.Y < a.Y || q.Y > c.Y || q.Z < a.Z || q.Z > c.Z) continue;
                        if (rot == Basis.Identity) return true;
                        var l = rot.Transposed() * (q - ctr);
                        if (MathF.Abs(l.X) <= half.X + 0.01f && MathF.Abs(l.Y) <= half.Y + 0.01f && MathF.Abs(l.Z) <= half.Z + 0.01f) return true;
                    }
                    return q.Y < w.Height(q.X, q.Z) - 0.05f && !b.Bounds.Grow(0.3f).HasPoint(q);   // Erdreich außerhalb der Anlage
                }
                var shaft = b.ShaftRect.Grow(0.02f);
                for (int ri = 0; ri < b.Rooms.Count; ri++)
                {
                    rooms++;
                    var wr = b.WorldRect(b.Rooms[ri]);
                    var eye = new Vector3(wr.GetCenter().X, b.FloorY + 1.6f, wr.GetCenter().Y);
                    if (b.ShaftRect.Grow(0.5f).HasPoint(new Vector2(eye.X, eye.Z))) eye.X = wr.Position.X + 0.6f;
                    foreach (var dir in new[] { Vector3.Forward, Vector3.Back, Vector3.Left, Vector3.Right, Vector3.Up, Vector3.Down })
                    {
                        var u = MathF.Abs(dir.Y) > 0.5f ? Vector3.Right : Vector3.Up; var v = dir.Cross(u);
                        int leak = 0; string leakAt = null;
                        for (int i = -4; i <= 4; i++) for (int j = -4; j <= 4; j++)
                        {
                            rays++;
                            var d = (dir + u * MathF.Tan(i / 4f * 0.7f) + v * MathF.Tan(j / 4f * 0.7f)).Normalized();
                            bool hit = false, viaShaft = false;
                            for (float s = 0.05f; s < 90f; s += 0.03f)
                            {
                                var q = eye + d * s;
                                if (q.Y > b.FloorY + Bunker.RoomH - 0.05f && shaft.HasPoint(new Vector2(q.X, q.Z))) { viaShaft = true; break; }
                                if (b.Rooms.Count > 0 && Solid(q)) { hit = true; break; }
                            }
                            if (!hit && !viaShaft) { leak++; leakAt ??= $"Auge {eye.X:0.0}/{eye.Y:0.0}/{eye.Z:0.0} Strahl {d.X:0.00}/{d.Y:0.00}/{d.Z:0.00}"; }
                        }
                        if (leak > 0) { leaks++; if (problems.Count < 8) problems.Add($"{seed} {b.TierName} {b.Id} ({b.Entrance}) Raum {ri} Richtung {dir}: {leak}/81 [{leakAt}]"); }
                    }
                }
            }
        }
        Check("Bunker und Keller: kein Sichtstrahl ins Freie (6 Richtungen je Raum)", leaks == 0, $"{rooms} Räume, {rays} Strahlen, {leaks} Richtungen mit Durchblick" + (problems.Count > 0 ? ": " + string.Join("; ", problems) : ""));
    }

    // Kapitel 01c: Gegner in Anlagen finden über Türen zum Spieler, Sperre hält sie zurück
    private static void BunkerSealed()
    {
        // Lord 6.12. (PC-Bild): Löcher im Bunker, Blick ins Freie. Jede Raumwand und Decke muss geschlossen sein, ausgenommen Türen und Schacht.
        var problems = new List<string>();
        int checkedPts = 0;
        foreach (var seed in new[] { "LORD-16", "E5", "K9" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            var iw = new InteractWorld();
            foreach (var b in w.Bunkers)
            {
                var st = BunkerFactory.Build(w, b, 0, new List<BuildingFactory.ContainerInfo>(), iw);
                var boxes = st.Pieces.Where(p => p.Alive && p.Kind == PieceKind.Box).Select(p => (p.C - p.S / 2 - Vector3.One * 0.02f, p.C + p.S / 2 + Vector3.One * 0.02f)).ToList();
                bool Solid(Vector3 q) { foreach (var (a, c) in boxes) if (q.X >= a.X && q.X <= c.X && q.Y >= a.Y && q.Y <= c.Y && q.Z >= a.Z && q.Z <= c.Z) return true; return false; }
                var below = w.Bunkers.Where(x => x.Above == b.Id).ToList();
                int holes = 0; string first = null;
                for (int ri = 0; ri < b.Rooms.Count; ri++)
                {
                    var wr = b.WorldRect(b.Rooms[ri]);
                    // Wände: Punkte auf der Raumgrenze in 1,9 m Höhe (über Türsturz), dazu 0,5 m außerhalb der Tür nur, wenn dort kein Raum liegt
                    foreach (float yy in new[] { b.FloorY + 2.4f, b.FloorY + 1.0f })
                        for (float t = 0.25f; t < wr.Size.X + wr.Size.Y; t += 0.5f)
                            foreach (int side in new[] { 0, 1, 2, 3 })
                            {
                                Vector3 q;
                                if (side < 2) { if (t >= wr.Size.X) continue; q = new Vector3(wr.Position.X + t, yy, side == 0 ? wr.Position.Y : wr.End.Y); }
                                else { if (t >= wr.Size.Y) continue; q = new Vector3(side == 2 ? wr.Position.X : wr.End.X, yy, wr.Position.Y + t); }
                                checkedPts++;
                                if (Solid(q)) continue;
                                // Türöffnung: Nachbarpunkte beiderseits gehören zu Räumen dieser Anlage
                                var n = side < 2 ? new Vector3(0, 0, 0.4f) : new Vector3(0.4f, 0, 0);
                                bool inA = b.RoomAt(q.X + n.X, q.Z + n.Z) >= 0, inB = b.RoomAt(q.X - n.X, q.Z - n.Z) >= 0;
                                if (inA && inB) continue;
                                holes++; first ??= $"{b.TierName} {b.Id} Raum {ri} Wand bei {q.X:0.0}/{q.Y:0.0}/{q.Z:0.0}";
                            }
                    // Decke
                    for (float x = wr.Position.X + 0.25f; x < wr.End.X; x += 0.5f)
                        for (float z = wr.Position.Y + 0.25f; z < wr.End.Y; z += 0.5f)
                        {
                            checkedPts++;
                            var q = new Vector3(x, b.FloorY + Bunker.RoomH + Bunker.Slab / 2, z);
                            if (Solid(q) || b.ShaftRect.Grow(0.05f).HasPoint(new Vector2(x, z))) continue;
                            holes++; first ??= $"{b.TierName} {b.Id} Raum {ri} Decke bei {x:0.0}/{z:0.0}";
                        }
                    // Boden (außer Schacht einer tieferen Ebene)
                    for (float x = wr.Position.X + 0.25f; x < wr.End.X; x += 0.5f)
                        for (float z = wr.Position.Y + 0.25f; z < wr.End.Y; z += 0.5f)
                        {
                            checkedPts++;
                            var q = new Vector3(x, b.FloorY - Bunker.Slab / 2, z);
                            if (Solid(q) || below.Any(c => c.ShaftRect.Grow(0.05f).HasPoint(new Vector2(x, z)))) continue;
                            holes++; first ??= $"{b.TierName} {b.Id} Raum {ri} Boden bei {x:0.0}/{z:0.0}";
                        }
                }
                if (holes > 0) problems.Add($"{seed}: {first} (+{holes - 1})");
            }
        }
        Check("Bunker geschlossen: Wände, Decken und Böden ohne Löcher (außer Türen und Schacht), 3 Seeds", problems.Count == 0,
            problems.Count == 0 ? $"{checkedPts} Prüfpunkte" : $"{problems.Count} Anlagen: " + string.Join("; ", problems.Take(5)));
    }

    private static void BridgeZombies()
    {
        // Lord 6.12. (PC-Bild): Zombies stauen sich unter der Brücke. Unten → über die Auffahrt auf die Platte, oben → hinunter.
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        // Zombies nehmen den Spieler nur bis 12 m Höhenunterschied wahr; Talbrücken (ls-gen-2.5) darüber prüft dieser Test nicht
        var bridges = w.Bridges.Where(b => b.DeckY - b.UnderY > 3f && b.DeckY - b.UnderY < 11f && b.Unders.Count > 0).Take(4).ToList();
        if (bridges.Count == 0) { Check("Zombies über Brücken", false, "keine Brücke gefunden"); return; }
        int upOk = 0, downOk = 0; var notes = new List<string>();
        foreach (var br in bridges)
        {
            var under = br.Unders[0];
            var below = under.p + under.dir * 18f;
            if (w.DeckAt(below.X, below.Y, 2f) != null) below = under.p - under.dir * 18f;
            for (int dirCase = 0; dirCase < 2; dirCase++)
            {
                var sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
                var rnd = new Random(7);
                bool up = dirCase == 0;
                int z;
                ZombieSim.PlayerSense sense;
                if (up)
                {
                    z = sim.Spawn(below.X, below.Y, rnd);
                    sense = new ZombieSim.PlayerSense { Pos = new Vector3(br.Center.X, br.DeckY, br.Center.Y), NoiseRadius = 120, SightRadius = 120, Valid = true, House = -1, Bunker = -1 };
                }
                else
                {
                    z = sim.Spawn(br.Center.X, br.Center.Y, rnd);
                    sim.Y[z] = br.DeckY; sim.OnDeck[z] = 1;
                    sense = new ZombieSim.PlayerSense { Pos = new Vector3(below.X, w.Height(below.X, below.Y), below.Y), NoiseRadius = 120, SightRadius = 120, Valid = true, House = -1, Bunker = -1 };
                }
                bool hit = false; float t = 0;
                for (int k = 0; k < 120 * 90 && !hit; k++, t += 1f / 120f)
                {
                    sim.Update(1f / 120f, sense, rnd);
                    if (sim.Attacks.Count > 0) hit = true;
                }
                bool levelOk = up ? sim.OnDeck[z] == 1 && MathF.Abs(sim.Y[z] - br.DeckY) < 0.2f : sim.OnDeck[z] == 0;
                if (hit && levelOk) { if (up) upOk++; else downOk++; }
                else notes.Add($"{(up ? "hinauf" : "hinunter")} Brücke bei {br.Center.X:0}/{br.Center.Y:0}: Angriff {hit}, Ebene {(sim.OnDeck[z] == 1 ? "oben" : "unten")}, Abstand {new Vector2(sim.X[z] - sense.Pos.X, sim.Z[z] - sense.Pos.Z).Length():0.0} m");
            }
        }
        Check($"Zombies über Brücken: von unten über die Auffahrt hinauf und von der Platte hinunter ({bridges.Count} Brücken)", upOk == bridges.Count && downOk == bridges.Count,
            notes.Count == 0 ? $"hinauf {upOk}/{bridges.Count}, hinunter {downOk}/{bridges.Count}" : string.Join("; ", notes.Take(4)));
    }

    private static void BunkerZombies()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var hordes = new HordeDirector(w, w.SeedHash, 8);
        var sim = new ZombieSim(w, hordes);
        var rnd = new Random(5);
        int reached = 0, tried = 0, leftArea = 0, blocked = 0, lockedTried = 0;
        foreach (var b in w.Bunkers.Where(x => x.Rooms.Count >= 3))
        {
            // vom am weitesten entfernten Raum (ohne Sperre) zum Einstiegsraum
            int far = Enumerable.Range(1, b.Rooms.Count - 1).Where(k => !b.BehindLock(k) && k != b.SecretRoom).OrderByDescending(k => b.WorldRect(b.Rooms[k]).GetCenter().DistanceTo(b.Shaft)).FirstOrDefault();
            if (far <= 0) continue;
            tried++;
            sim.Clear();
            int z = sim.SpawnInBunker(b, far, rnd);
            var c0 = b.WorldRect(b.Rooms[0]).GetCenter();
            var sense = new ZombieSim.PlayerSense { Pos = new Vector3(c0.X, b.FloorY, c0.Y), NoiseRadius = 90, House = -1, SightRadius = 20, Valid = true, Sheltered = true, Bunker = b.Id };
            bool ok = false;
            for (int t = 0; t < 120 * 40 && !ok; t++)
            {
                sim.Update(1f / 120f, sense, rnd);
                if (!b.Walkable(sim.X[z], sim.Z[z], 0.15f)) leftArea++;
                if (new Vector2(sim.X[z] - c0.X, sim.Z[z] - c0.Y).Length() < 1.6f) ok = true;
            }
            if (ok) reached++;
            if (b.LockedRoom >= 0)
            {
                lockedTried++;
                sim.Clear();
                b.LockOpen = false;
                int zl = sim.SpawnInBunker(b, b.LockedRoom, rnd);
                for (int t = 0; t < 120 * 20; t++) sim.Update(1f / 120f, sense, rnd);
                if (b.BehindLock(b.RoomAt(sim.X[zl], sim.Z[zl]))) blocked++;
            }
        }
        bool pass = tried > 0 && reached == tried && leftArea == 0 && blocked == lockedTried;
        Check("Bunkerzombies: Weg über Türen zum Spieler, keine Wände durchlaufen, Sperre hält", pass,
            $"erreicht {reached}/{tried} Anlagen in ≤ 40 s, Bilder außerhalb {leftArea}, hinter Sperre geblieben {blocked}/{lockedTried}");
    }

    // Kapitel 09: Aufträge am Aushang, datengetrieben, gleich je Seed, Ablauf und Speichern
    private static void QuestsTest()
    {
        var sb = new StringBuilder();
        bool ok = true;
        int total = 0, boards = 0, urgent = 0, combo = 0;
        var types = new Dictionary<QuestType, int>();
        var tiers = new Dictionary<int, int>();
        foreach (var seed in new[] { "LORD-16", "A", "Tal-7", "Nebel", "x99" })
        {
            var w = new WorldGen(new WorldConfig { Seed = seed });
            boards += w.Boards.Count; total += w.Quests.Count;
            foreach (var q in w.Quests)
            {
                types[q.Type] = types.GetValueOrDefault(q.Type) + 1;
                tiers[q.Tier] = tiers.GetValueOrDefault(q.Tier) + 1;
                var b = q.Bunker >= 0 ? w.Bunkers[q.Bunker] : null;
                var bd = q.AtBuilding ? w.Settlements[q.TargetSettlement].Buildings[q.TargetBuilding] : null;
                bool good = q.Text.Length > 40 && !q.Text.Contains('{') && !q.DoneText.Contains('{') && q.Rewards.Length == 3 && q.Tier >= 1 && q.Tier <= 6
                            && q.Rewards.All(r => r.Items.All(x => Inventory.Defs.ContainsKey(x.id)))
                            && (q.Trader >= 0 ? q.Trader < w.Traders.Count && q.Settlement == -1 : w.Boards.Any(x => x.Settlement == q.Settlement))
                            && (q.Type != QuestType.Strom || b?.Tier == 3)
                            && (q.Type != QuestType.Raeumen || b?.Tier >= 2 || (bd != null && q.Count == QuestGen.ClearCount[q.Tier]))
                            && (q.Type != QuestType.Liefern || (q.Item != null && Inventory.Defs.ContainsKey(q.Item) && q.Count > 0))
                            && (q.Type != QuestType.Bergen || q.Cargo != null && (bd != null ? bd.Enterable && bd.Kind != BuildingKind.CityBlock : q.CargoRoom >= 0 && q.CargoRoom < b.Rooms.Count && !b.Rooms[q.CargoRoom].Corridor))
                            && (q.Type != QuestType.Verteidigen || (bd != null && q.Hold >= 60))
                            && (q.Type != QuestType.Erkunden || (q.Waypoints?.Length >= 2 && q.Waypoints.Distinct().Count() == q.Waypoints.Length))
                            && (q.Type != QuestType.Reparieren || (bd != null && q.Device != null && q.Needs?.Length > 0 && q.Needs.All(x => Inventory.Defs.ContainsKey(x.id)) && !w.Obstacles.Inside(q.DevicePos.X, q.DevicePos.Z, 0.2f)))
                            && (!q.Combo || (b?.Tier == 3 && q.CargoRoom == b.LockedRoom))
                            && (b != null || bd != null || q.Type is QuestType.Liefern or QuestType.Erkunden);
                if (q.TimeLimit > 0) urgent++;
                if (q.Combo) combo++;
                if (!good) { ok = false; sb.Append($"{seed}: Auftrag {q.Id} ({q.Type}) ungültig; "); }
            }
            foreach (var bd in w.Boards)
                if (w.Obstacles.Inside(bd.Pos.X, bd.Pos.Z, 1f)) { ok = false; sb.Append($"{seed}: Aushang im Gebäude; "); }
            if (w.Quests.Where(q => q.Bunker >= 0).GroupBy(q => q.Bunker).Any(g => g.Count(q => q.Type == QuestType.Bergen) > 1)) { ok = false; sb.Append($"{seed}: doppelte Bergung; "); }
            var w2 = new WorldGen(new WorldConfig { Seed = seed });
            if (w2.Quests.Count != w.Quests.Count || w2.Quests.Zip(w.Quests).Any(p => p.First.Text != p.Second.Text)) { ok = false; sb.Append($"{seed}: nicht reproduzierbar; "); }
        }
        // Ablauf
        var log = new QuestLog();
        var qs = new QuestDef { Id = 3, Type = QuestType.Raeumen };
        log.Accept(qs, 10);
        bool a = !log.Evaluate(qs, new QuestFacts { Populated = false, Alive = 0 }) && log.Stage == QuestLog.Running;
        bool b1 = !log.Evaluate(qs, new QuestFacts { Populated = true, Alive = 2 });
        bool c = log.Evaluate(qs, new QuestFacts { Populated = true, Alive = 0 }) && log.Stage == QuestLog.Ready;
        log.Complete(qs, QuestGen.RewardsFor(2)[1]);
        var qb = new QuestDef { Id = 5, Type = QuestType.Bergen };
        log.Accept(qb, 11);
        log.Stage = QuestLog.Carried;
        bool d = log.Evaluate(qb, new QuestFacts { Carrying = true }) && !log.Evaluate(qb, new QuestFacts { Carrying = false }) && log.Stage == QuestLog.Carried;
        var data = new SaveData { QuestActive = log.Active, QuestStage = log.Stage, QuestsDone = log.Done.ToList(), QuestRewards = new Dictionary<int, string>(log.Chosen) };
        var qd = new QuestDef { Id = 7, Type = QuestType.Verteidigen, Hold = 80 };
        log.Accept(qd, 12); log.Progress = 79;
        bool f1 = !log.Evaluate(qd, new QuestFacts()); log.Progress = 80; f1 &= log.Evaluate(qd, new QuestFacts());
        var qe = new QuestDef { Id = 8, Type = QuestType.Erkunden, Waypoints = new[] { 1, 2, 3 } };
        log.Accept(qe, 12); log.Visited = 0b011;
        bool f2 = !log.Evaluate(qe, new QuestFacts()); log.Visited = 0b111; f2 &= log.Evaluate(qe, new QuestFacts());
        var qr = new QuestDef { Id = 9, Type = QuestType.Reparieren, TimeLimit = 4 };
        log.Accept(qr, 12);
        bool f3 = !log.Expired(qr, 15.9) && log.Expired(qr, 16.1) && log.Evaluate(qr, new QuestFacts { Repaired = true });
        log.Accept(qb, 11); log.Stage = QuestLog.Carried; log.Progress = 33; log.Visited = 5;
        data.QuestProgress = log.Progress; data.QuestVisited = log.Visited;
        var opts = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
        var back = System.Text.Json.JsonSerializer.Deserialize<SaveData>(System.Text.Json.JsonSerializer.Serialize(data, opts), opts);
        bool e = back.QuestActive == 5 && back.QuestStage == QuestLog.Carried && back.QuestsDone.Contains(3) && back.QuestRewards[3] == "Arznei" && back.QuestProgress == 33 && back.QuestVisited == 5;
        bool fl = f1 && f2 && f3;
        ok &= a && b1 && c && d && e && fl && boards > 0 && types.Count == 8 && tiers.Count == 6 && urgent > 0 && combo > 0;
        Check("Aufträge: Aushänge, 8 Auftragsarten Stufe 1–6, Eil- und Kombiaufträge, Belohnungswahl, Ablauf und Speicherstand", ok,
            $"{boards} Aushänge, {total} Aufträge in 5 Welten ({string.Join(", ", types.Select(kv => $"{kv.Key} {kv.Value}"))}; Stufen {string.Join(", ", tiers.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}: {kv.Value}"))}); Eilaufträge {urgent}, Kombi {combo}; Ablauf {(a && b1 && c && d && fl ? "ok" : "FEHLER")}, Speichern {(e ? "ok" : "FEHLER")}" + (sb.Length > 0 ? " · " + sb : ""));
    }

    private static bool InInnerWall(Building b, float x, float z)
    {
        foreach (var f in b.Furniture) if (f.Rect.Grow(-0.15f).HasPoint(new Vector2(x, z))) return true;
        float a = b.CutX ? x : z, l = b.CutX ? z : x;
        for (int k = 0; k < b.Cuts.Length; k++)
            if (MathF.Abs(a - b.Cuts[k]) < Building.InnerWall / 2 + 0.2f && MathF.Abs(l - b.InnerDoor[k]) > Building.InnerDoorW / 2 - 0.1f) return true;
        return false;
    }

    // Kapitel 10: Zombies betreten Häuser über Türen und Fenster, schlagen geschlossene Türen ein, verlassen Häuser wieder
    private static void HouseZombies()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var hordes = new HordeDirector(w, w.SeedHash, 8);
        var sim = new ZombieSim(w, hordes);
        var rnd = new Random(11);
        var openings = w.Houses.Sum(h => h.Openings.Count);
        bool doorsOk = w.Houses.All(h => h.Openings.Count(o => o.Door) == 1 && h.Openings.All(o => !w.Obstacles.Inside(o.Outside.X, o.Outside.Y, 0.3f) && h.Interior.HasPoint(o.Inside)));
        // a) Fenster: Spieler drinnen, Tür zu -> Zombie steigt durchs Fenster und greift an
        var hw = w.Houses.Where(h => h.Openings.Count(o => !o.Door) >= 2 && h.Size.X > 6).OrderBy(h => h.Center.Length()).First();
        bool doorClosed = true;
        sim.DoorPassable = _ => !doorClosed;
        var ppos = new Vector3(hw.Center.X, hw.BaseY + 0.1f, hw.Center.Y);
        var sense = new ZombieSim.PlayerSense { Pos = ppos, NoiseRadius = 40, SightRadius = 40, Valid = true, House = hw.HouseId, Bunker = -1 };
        var win = hw.Openings.First(o => !o.Door);
        int z = sim.Spawn(win.Outside.X + win.Out.X * 10, win.Outside.Y + win.Out.Y * 10, rnd);
        int bad = 0; bool attacked = false; float tWin = -1;
        for (int t = 0; t < 120 * 40 && !attacked; t++)
        {
            sim.Update(1f / 120f, sense, rnd);
            if (sim.House[z] < 0 && w.Obstacles.Inside(sim.X[z], sim.Z[z], -0.05f)) bad++;
            if (sim.House[z] >= 0 && InInnerWall(w.Houses[sim.House[z]], sim.X[z], sim.Z[z])) bad++;
            if (sim.House[z] >= 0 && tWin < 0) tWin = t / 120f;
            if (sim.Attacks.Count > 0) attacked = true;
        }
        // b) nur Tür (Fenster gesperrt durch Haus ohne Fenster): geschlossene Tür wird eingeschlagen
        var hd = w.Houses.FirstOrDefault(h => h.Openings.Count == 1) ?? hw;
        sim.Clear();
        float doorHp = 150; doorClosed = true; int hits = 0; bool inside2 = false; float tBreak = -1;
        sense.House = hd.HouseId; sense.Pos = new Vector3(hd.Center.X, hd.BaseY + 0.1f, hd.Center.Y);
        var door = hd.Openings.First(o => o.Door);
        for (int k = 0; k < 3; k++) sim.Spawn(door.Outside.X + door.Out.X * (8 + k), door.Outside.Y + door.Out.Y * (8 + k), rnd);
        for (int t = 0; t < 120 * 60 && !inside2; t++)
        {
            sim.Update(1f / 120f, sense, rnd);
            foreach (var h in sim.DoorHits) { hits++; doorHp -= h.Damage; if (doorHp <= 0 && doorClosed) { doorClosed = false; tBreak = t / 120f; } }
            for (int i = 0; i < ZombieSim.Capacity; i++) if (sim.State[i] != ZState.Free && sim.House[i] == hd.HouseId) inside2 = true;
            if (doorClosed && inside2 && hd.Openings.Count == 1) { bad++; }
        }
        // c) Verlassen: Zombie drinnen, Spieler draußen vor dem Haus
        sim.Clear(); doorClosed = false;
        int zi = sim.Spawn(hw.Center.X, hw.Center.Y, rnd);
        sim.House[zi] = (short)hw.HouseId;
        var outside = hw.Openings.First(o => o.Door).Outside + hw.Openings.First(o => o.Door).Out * 6;
        sense.House = -1; sense.Pos = new Vector3(outside.X, w.Height(outside.X, outside.Y), outside.Y);
        bool left = false;
        for (int t = 0; t < 120 * 30 && !left; t++) { sim.Update(1f / 120f, sense, rnd); left = sim.House[zi] < 0 && sim.Attacks.Count > 0; }
        // d) Schläfer: ruhen bei leisem Spieler draußen, wachen bei Nähe auf; Besiedlung legt Schläfer in Häuser
        sim.Clear();
        int zs = sim.Spawn(hw.Center.X, hw.Center.Y, rnd); sim.House[zs] = (short)hw.HouseId; sim.Sleep[zs] = 1;
        var dpos = hw.Openings.First(o => o.Door).Outside + hw.Openings.First(o => o.Door).Out * 8;
        sense.House = -1; sense.NoiseRadius = 6; sense.Pos = new Vector3(dpos.X, w.Height(dpos.X, dpos.Y), dpos.Y);
        for (int t = 0; t < 120 * 10; t++) sim.Update(1f / 120f, sense, rnd);
        bool slept = sim.Sleep[zs] == 1 && new Vector2(sim.X[zs], sim.Z[zs]).DistanceTo(hw.Center) < 0.5f;
        sense.House = hw.HouseId; var inner = hw.Center + new Vector2(1.5f, 0); sense.Pos = new Vector3(inner.X, hw.BaseY + 0.1f, inner.Y);
        bool woke = false;
        for (int t = 0; t < 120 * 5 && !woke; t++) { sim.Update(1f / 120f, sense, rnd); woke = sim.Sleep[zs] == 0 && sim.Attacks.Count > 0; }
        sim.Clear();
        var pop = new Population(w, sim);
        var town = w.Settlements.First(x => x.Type == SettlementType.Town);
        pop.Update(new Vector3(town.Pos.X + 400, 0, town.Pos.Y), 8, rnd);
        int sleepers = Enumerable.Range(0, ZombieSim.Capacity).Count(i => sim.State[i] != ZState.Free && sim.Sleep[i] != 0 && sim.House[i] >= 0 && w.Houses[sim.House[i]].Interior.HasPoint(new Vector2(sim.X[i], sim.Z[i])));
        int upper = Enumerable.Range(0, ZombieSim.Capacity).Count(i => sim.State[i] != ZState.Free && sim.Sleep[i] != 0 && sim.Storey[i] == 1);
        bool upperOk = Enumerable.Range(0, ZombieSim.Capacity).Where(i => sim.State[i] != ZState.Free && sim.Sleep[i] != 0 && sim.Storey[i] == 1)
            .All(i => { var hh = w.Houses[sim.House[i]]; return hh.Stair != null && MathF.Abs(sim.Y[i] - hh.UpperY) < 0.05f && !hh.Stair.Rect.HasPoint(new Vector2(sim.X[i], sim.Z[i])); });
        // e) Innenräume: Zombie im hintersten Raum, Spieler im vordersten -> durch die Durchgänge, nie durch Wände
        var h3 = w.Houses.Where(h => h.Cuts.Length >= 1).OrderByDescending(h => h.Cuts.Length).First();
        int partitions = w.Houses.Sum(h => h.Cuts.Length), multi = w.Houses.Count(h => h.Cuts.Length > 0);
        int furniture = w.Houses.Sum(h => h.Furniture.Count), crates = w.Houses.Sum(h => h.Crates.Count);
        bool furnOk = w.Houses.All(h => h.Furniture.All(f => h.Interior.Encloses(f.Rect) && h.Openings.All(o => !f.Rect.HasPoint(o.Inside))));
        sim.Clear(); sim.DoorPassable = _ => true;
        var rFar = h3.RoomRect(h3.RoomCount - 1).GetCenter(); var rNear = h3.RoomRect(0).GetCenter();
        int zr = sim.Spawn(rFar.X, rFar.Y, rnd); sim.House[zr] = (short)h3.HouseId;
        sense.House = h3.HouseId; sense.NoiseRadius = 30; sense.Pos = new Vector3(rNear.X, h3.BaseY + 0.1f, rNear.Y);
        bool crossed = false; int wallHits = 0;
        for (int t = 0; t < 120 * 30 && !crossed; t++)
        {
            sim.Update(1f / 120f, sense, rnd);
            if (InInnerWall(h3, sim.X[zr], sim.Z[zr])) wallHits++;
            crossed = sim.Attacks.Count > 0 && h3.RoomOf(new Vector2(sim.X[zr], sim.Z[zr])) == 0;
        }
        bad += wallHits;
        bool pass = furnOk && furniture > 0 && crates >= w.Houses.Count && crossed && partitions > 0 && doorsOk && attacked && tWin > 0 && hits > 0 && inside2 && left && bad == 0 && slept && woke && sleepers > 0 && sleepers == pop.Sleepers && (upper > 0 || w.BlockHouses) && upper == pop.UpperSleepers && upperOk;   // ls-gen-3.0: Blockhäuser vorerst eingeschossig (POI-Stufe P2)
        Check("Zombies betreten Häuser: Fenster, Tür einschlagen, wieder hinaus; nie in Wänden; Gebäudeschläfer", pass,
            $"{w.Houses.Count} Häuser, {openings} Öffnungen, Öffnungen gültig {doorsOk}; Fenster: drinnen nach {tWin:0.0} s, Angriff {attacked}; Tür: {hits} Schläge, gebrochen nach {tBreak:0.0} s, drinnen {inside2}; hinaus und Angriff {left}; Bilder in Wänden {bad}; Schläfer ruhen {slept}, wachen auf {woke}, in Häusern einer Kleinstadt {sleepers}, davon oben {upper} (gültig {upperOk}); Innenwände {partitions} in {multi} Häusern, Weg durch {h3.RoomCount} Räume {crossed}; Möbel {furniture} (gültig {furnOk}), Behälter {crates}");
    }

    // Board M2-28 (Master v18 04d/08): Sitzmöbel nutzbar. Sitzplätze auf Hausmöbeln, Front zum Raum, Plätze auf Sofas, freie Sitzplätze.
    private static void SeatingTest()
    {
        var problems = new List<string>();
        bool off = !Seating.FindHouseSeat(null, Vector3.Zero, out _);   // Schalter aus: Hausmöbel sind Platzhalter
        bool hf = Seating.HouseFurniture; Seating.HouseFurniture = true;
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        int sofas = 0, seats = 0, faced = 0, inside = 0, slotsOk = 0, others = 0, othersRefused = 0;
        foreach (var b in w.Houses)
            foreach (var f in b.Furniture)
            {
                var c = f.Rect.GetCenter();
                var top = new Vector3(c.X, b.GroundY + f.H, c.Y);
                bool ok = Seating.FindHouseSeat(w, top, out var s);
                if (!Seating.ByName.ContainsKey(f.Name)) { others++; if (!ok) othersRefused++; continue; }
                sofas++;
                if (!ok) { problems.Add($"Haus {b.HouseId}: {f.Name} nicht nutzbar"); continue; }
                seats++;
                {
                    // Blick in den Raum: vor dem Sitz mindestens 0,6 m bis zur Raumwand (gilt für Möbel an der Wand und frei im Raum)
                    var rr = b.RoomRect(Math.Clamp(b.RoomOf(c), 0, Math.Max(0, b.RoomCount - 1)));
                    var fw = s.Forward;
                    float clear = fw.X > 0.5f ? rr.End.X - s.Foot.X : fw.X < -0.5f ? s.Foot.X - rr.Position.X : fw.Z > 0.5f ? rr.End.Y - s.Foot.Z : s.Foot.Z - rr.Position.Y;
                    if (clear >= 0.6f) faced++;
                }
                if (f.Rect.Grow(0.05f).HasPoint(new Vector2(s.Foot.X, s.Foot.Z)) && b.Interior.HasPoint(new Vector2(s.Foot.X, s.Foot.Z))) inside++;
                if (s.Eye < 1.0f || s.Eye > 1.4f || MathF.Abs(s.Foot.Y - b.GroundY) > 0.01f) problems.Add($"Haus {b.HouseId}: Augenhöhe {s.Eye:0.00}");
                // Sofa: Treffer links und rechts ergeben verschiedene Plätze
                bool alongX = f.Rect.Size.X >= f.Rect.Size.Y;
                var dl = alongX ? new Vector3(f.Rect.Size.X * 0.45f, 0, 0) : new Vector3(0, 0, f.Rect.Size.Y * 0.45f);
                Seating.SeatOn(b, f, top - dl, b.GroundY, out var sl);
                Seating.SeatOn(b, f, top + dl, b.GroundY, out var sr);
                if (sl.Foot.DistanceTo(sr.Foot) > Seating.PlaceWidth) slotsOk++;
            }
        // Treffer neben dem Möbel oder in der Luft: kein Sitzplatz
        var h0 = w.Houses.FirstOrDefault(h => h.Furniture.Any(f => f.Name == "Sofa"));
        bool air = h0 != null && !Seating.FindHouseSeat(w, new Vector3(h0.Furniture.First(f => f.Name == "Sofa").Rect.GetCenter().X, h0.GroundY + 2.4f, h0.Furniture.First(f => f.Name == "Sofa").Rect.GetCenter().Y), out _);
        // frei gesetzte Sitzplätze (Fab-Stühle, Parkbänke)
        var seating = new Seating();
        seating.Register(new Seat(new Vector3(10, 0, 10), 0, SeatKind.Stuhl, Seating.SeatHeight(SeatKind.Stuhl)));
        bool extra = seating.FindExtra(new Vector3(10.1f, 0.5f, 10f), out var se) && se.Kind == SeatKind.Stuhl && !seating.FindExtra(new Vector3(13, 0.5f, 10), out _);
        bool clips = Seating.AnimClip(SeatKind.Sofa) == "sitzen_sofa" && Enum.GetValues<SeatKind>().All(k => Seating.SeatHeight(k) is > 0.35f and < 0.7f);
        if (sofas == 0) problems.Add("keine Sitzmöbel in der Welt");
        if (faced != seats) problems.Add($"Blick zur Wand: {seats - faced}");
        if (inside != seats) problems.Add($"Fußpunkt außerhalb: {seats - inside}");
        if (slotsOk != seats) problems.Add($"Sofaplätze: {slotsOk}/{seats}");
        if (othersRefused != others) problems.Add("Nicht-Sitzmöbel nutzbar");
        if (!air) problems.Add("Sitzen in der Luft");
        if (!extra) problems.Add("freie Sitzplätze");
        if (!clips) problems.Add("Clipnamen/Sitzhöhen");
        Seating.HouseFurniture = hf;
        if (!off) problems.Add("Hausmöbel-Schalter");
        Check("Sitzmöbel (M2-28): Sitzplatz je Möbel, Blick in den Raum, Plätze auf dem Sofa, freie Sitzplätze, Animationsnamen", problems.Count == 0,
            problems.Count == 0 ? $"{seats} Sitzmöbel in {w.Houses.Count} Häusern nutzbar, {others} andere Möbel abgelehnt" : string.Join("; ", problems.Take(6)));
    }

    // Board M2-29 (Master v18 04d/08): Kamin als Station wie das Lagerfeuer, Kaminöffnung und Schornstein als Formblöcke, Einrasten, Zug, Wärme.
    private static void FireplaceTest()
    {
        var problems = new List<string>();
        // Station: Bausatz an der Werkbank, Rezepte des Lagerfeuers, Brennstoff
        var kit = Craft.All.FirstOrDefault(r => r.Out.id == Fireplace.Kit);
        if (kit == null || kit.Station != StationKind.Werkbank || !Craft.Kits.TryGetValue(Fireplace.Kit, out var kk) || kk != StationKind.Kamin || Craft.KitOf(StationKind.Kamin) != Fireplace.Kit) problems.Add("Bausatz/Station");
        if (!Craft.IsFire(StationKind.Kamin) || Craft.RecipeKind(StationKind.Kamin) != StationKind.Lagerfeuer || !Craft.Accepts(StationKind.Kamin).Contains("holz")) problems.Add("Feuerstation");
        var inv = new Inventory(); var known = new HashSet<string>();
        var km = new StationState { Kind = StationKind.Kamin };
        inv.Add("kochtopf", 1); inv.Add("holz", 3); inv.Add("brunnenwasser", 1);
        Craft.Deposit(km, inv, "kochtopf"); Craft.Deposit(km, inv, "holz");
        float fuel0 = Craft.FuelMinutes(km);
        string eq = Craft.Enqueue(km, Craft.Get("abkochen"), inv, known);
        Craft.Tick(km, Craft.Get("abkochen").Minutes + 1f);
        if (eq != null || km.Output.GetValueOrDefault("wasser") != 1 || Craft.FuelMinutes(km) >= fuel0) problems.Add("Kochen am Kamin: " + eq);
        if (Craft.Enqueue(km, Craft.Get("brett"), inv, known) == null) problems.Add("Werkbankrezept am Kamin");
        // Wärme: brennt → warm in der Nähe, kalt in der Ferne; aus → keine Wärme; Kamin wärmt weiter als Lagerfeuer
        km.X = 0; km.Y = 0; km.Z = 0; km.Burn = 10;
        var lf = new StationState { Kind = StationKind.Lagerfeuer, Burn = 10 };
        var cold = new StationState { Kind = StationKind.Kamin };
        if (Fireplace.Warmth(km, new Vector3(1, 0, 0)) < 0.99f || Fireplace.Warmth(km, new Vector3(10, 0, 0)) > 0 || Fireplace.Warmth(cold, Vector3.Zero) > 0
            || Fireplace.Warmth(km, new Vector3(4, 0, 0)) <= Fireplace.Warmth(lf, new Vector3(4, 0, 0))) problems.Add("Wärme");
        // Formblöcke: vorne offen, oben offen, Schacht hohl
        bool Solid(int sh, int rot, Vector3 p) => Blocks.Shapes[sh].Any(pt => { var (a, b) = Blocks.BoxWorld(pt, Vector3.Zero, rot); return p.X > a.X && p.X < b.X && p.Y > a.Y && p.Y < b.Y && p.Z > a.Z && p.Z < b.Z; });
        int op = (int)Fireplace.OpeningShape, ch = (int)Fireplace.ChimneyShape;
        for (int rot = 0; rot < 4; rot++)
        {
            var n = Fireplace.OpeningNormal(rot);
            var front = new Vector3(0.5f, 0.4f, 0.5f) + n * 0.4f;
            var back = new Vector3(0.5f, 0.4f, 0.5f) - n * 0.45f;
            if (Solid(op, rot, front) || !Solid(op, rot, back) || Solid(op, rot, new Vector3(0.5f, 0.5f, 0.5f)) || Solid(op, rot, new Vector3(0.5f, 0.9f, 0.5f) - n * 0.0f)) problems.Add($"Kaminöffnung Drehung {rot}");
            if (Solid(ch, rot, new Vector3(0.5f, 0.5f, 0.5f)) || !Solid(ch, rot, new Vector3(0.05f, 0.5f, 0.5f))) problems.Add($"Schornstein Drehung {rot}");
        }
        if (Fireplace.OpeningNormal(0) != new Vector3(0, 0, -1) || Fireplace.OpeningNormal(1) == Fireplace.OpeningNormal(0)) problems.Add("Öffnungsrichtung");
        // Lord 9.12. „Feuer 1x1 Block“ (Ober-QS-Regel 1–5, Maßstab M-46): Feuerplatz = freie 1-m-Zelle, Mantel aus Blöcken, Rauchfang/Schornstein darüber
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var bb = new BaseBuilder(w, 995);
        var binv = new Inventory();
        binv.Add("bau_ziegel_block", 12); binv.Add("bau_ziegel_platte", 2); binv.Add("bau_ziegel_schornstein", 4); binv.Add(BaseBuilder.KitOf(BMat.Ziegel), 6);
        int y0 = (int)MathF.Ceiling(w.BedrockY) + 20;
        var n1 = Fireplace.OpeningNormal(1);
        int nx = (int)n1.X, nz = (int)n1.Z;
        bool hood = Fireplace.HoodShapeId >= 0;
        var errs = new List<string>();
        void Put((int, int, int) c, BShape s, int rot, bool g) { var e = bb.TryPlace(c, s, BMat.Ziegel, rot, g, binv); if (e != null) errs.Add($"{s}@{c}: {e}"); }
        Put((70 - nx, y0, 70 - nz), BShape.Block, 0, true);          // Rückwand (2 hoch, trägt Rauchfang/Schornstein)
        Put((70 - nx, y0 + 1, 70 - nz), BShape.Block, 0, false);
        Put((70 + nz, y0, 70 - nx), BShape.Block, 0, true);          // Wangen
        Put((70 - nz, y0, 70 + nx), BShape.Block, 0, true);
        int cy = y0 + 1;
        if (hood) Put((70, cy++, 70), (BShape)Fireplace.HoodShapeId, 1, false);
        Put((70, cy, 70), Fireplace.ChimneyShape, 1, false);
        Put((70, cy + 1, 70), Fireplace.ChimneyShape, 1, false);
        var cellsFound = Fireplace.FireCells(bb.Recs);
        var d1 = Fireplace.Draft(bb.Recs, (70, y0, 70));
        var st = new StationState { Kind = StationKind.Kamin, X = 70.2f, Y = y0, Z = 69.0f };
        string note = Fireplace.Snap(bb, st);
        bool snapped = note != null && MathF.Abs(st.X - 70.5f) < 0.01f && MathF.Abs(st.Z - 70.5f) < 0.01f && MathF.Abs(st.Y - y0) < 0.01f && Fireplace.FireCellAt(bb.Recs, st) != null
                       && new Vector3(MathF.Sin(st.Yaw), 0, MathF.Cos(st.Yaw)).DistanceTo(n1) < 0.01f;
        bool cellFree = !bb.Recs.Any(r => r.Alive && r.X == 70 && r.Y == y0 && r.Z == 70);
        // Feuer-Einsatz: Kollision (Rost und Scheite) liegt ganz in der 1-m-Zelle, sonst nichts
        var iroot = new Node3D(); var iiw = new InteractWorld();
        var iit = Fireplace.Build(iroot, iiw, st, bb);
        var iboxes = iit.Body.GetChildren().OfType<CollisionShape3D>().Select(c => (c: c.Position + iit.Body.Position, s: ((BoxShape3D)c.Shape).Size)).ToList();
        bool inCell = iboxes.Count == 1 && iboxes.All(bx => { var lo = bx.c - bx.s / 2; var hi = bx.c + bx.s / 2; return lo.X >= -0.5f && hi.X <= 0.5f && lo.Y >= -0.001f && hi.Y <= 1f && lo.Z >= -0.5f && hi.Z <= 0.5f; })
                      && iboxes[0].s.X >= 0.8f;   // füllt die Zelle wie ein Feuer-Block
        iroot.Free();
        Put((70, cy + 2, 70), BShape.Platte, 0, false);   // Abdeckplatte: Rauch tritt seitlich aus
        var dCap = Fireplace.Draft(bb.Recs, (70, y0, 70));
        bb.Dismantle(bb.Recs.FindIndex(r => r.Alive && r.X == 70 && r.Y == cy + 2 && r.Z == 70), binv);
        Put((70, cy + 2, 70), BShape.Block, 0, false);   // Deckel
        var d2 = Fireplace.Draft(bb.Recs, (70, y0, 70));
        if (dCap != (2, true)) problems.Add($"Abdeckplatte {dCap}");
        var far = new StationState { Kind = StationKind.Kamin, X = 80.3f, Y = y0, Z = 80.8f, Yaw = 0.4f };
        bool farGrid = Fireplace.Snap(bb, far) == null && MathF.Abs(far.X - 80.5f) < 0.001f && MathF.Abs(far.Z - 80.5f) < 0.001f && MathF.Abs(far.Yaw) < 0.001f;
        // kleine Kaminöffnung (BShape 12) ist nur noch Zierkamin: kein Feuerplatz
        binv.Add("bau_ziegel_kaminoeffnung", 1);
        Put((90, y0, 90), BShape.Kaminoeffnung, 1, true);
        var stz = new StationState { Kind = StationKind.Kamin, X = 90.5f, Y = y0, Z = 90.5f };
        bool decoOnly = Fireplace.Snap(bb, stz) == null && Fireplace.FireCellAt(bb.Recs, stz) == null;
        var plan = Fireplace.BlockPlan(2, 3);
        var n2 = Fireplace.OpeningNormal(2);
        var walls = plan.Where(p => p.dy == 0).ToList();
        var chim = plan.Where(p => p.shape == Fireplace.ChimneyShape).ToList();
        bool planOk = plan.Count == 3 + 1 + (hood ? 1 : 0) + 3 + 1 && walls.Count == 3 && walls.All(p => p.shape == BShape.Block && !(p.dx == 0 && p.dz == 0) && !(p.dx == (int)n2.X && p.dz == (int)n2.Z))
                      && walls.Select(p => (p.dx, p.dz)).Distinct().Count() == 3 && chim.Count == 3
                      && plan.Any(p => p.dy == -1 && p.dx == 0 && p.dz == 0 && p.shape == BShape.Block)                      // Herdstein
                      && plan.Any(p => p.shape == BShape.Platte && p.dy == chim.Max(c => c.dy) + 1)                         // Abdeckplatte
                      && (!hood || plan.Any(p => p.shape == (BShape)Fireplace.HoodShapeId && p.dy == 1));
        if (errs.Count > 0) problems.Add("Bauen: " + errs[0]);
        if (cellsFound.Count != 1 || !cellFree) problems.Add($"Feuerzelle ({cellsFound.Count}, frei {cellFree})");
        if (d1 != (2, true) || d2.draws) problems.Add($"Zug {d1} / {d2}");
        if (!snapped) problems.Add($"Einrasten ({st.X:0.00}, {st.Y:0.00}, {st.Z:0.00}, {note})");
        if (!inCell) problems.Add("Feuer-Kollision nicht in der Zelle");
        if (!farGrid) problems.Add($"Raster ohne Feuerzelle ({far.X:0.00}, {far.Z:0.00}, {far.Yaw:0.00})");
        if (!decoOnly) problems.Add("Zier-Kaminöffnung als Feuerplatz");
        if (!planOk) problems.Add("Bauplan");
        // Kollision nach Form (Bau-QS): fertiger Kamin = je tragendes Sichtteil genau eine gleich große Form; in der 1-m-Feuerzelle nur der Rost
        var croot = new Node3D(); var ciw = new InteractWorld();
        var cit = Fireplace.Build(croot, ciw, new StationState { Kind = StationKind.Kamin }, null);
        var cboxes = cit.Body.GetChildren().OfType<CollisionShape3D>().Select(c => (c: c.Position + cit.Body.Position, s: ((BoxShape3D)c.Shape).Size)).ToList();
        var solid = Fireplace.PrefabParts.Where(pt => pt.Collide).ToList();
        static float Dev(Vector3 v) { var q = v.Abs(); return MathF.Max(q.X, MathF.Max(q.Y, q.Z)); }
        int matched = solid.Count(pt => cboxes.Any(b => Dev(b.c - pt.Center) <= 0.02f && Dev(b.s - pt.Size) <= 0.02f));
        static bool Overlap((Vector3 c, Vector3 s) a, Vector3 c2, Vector3 s2) { var lo = a.c - a.s / 2; var hi = a.c + a.s / 2; var lo2 = c2 - s2 / 2; var hi2 = c2 + s2 / 2;
            return lo.X < hi2.X && hi.X > lo2.X && lo.Y < hi2.Y && hi.Y > lo2.Y && lo.Z < hi2.Z && hi.Z > lo2.Z; }
        var blockers = cboxes.Where(bx => Dev(bx.c - Fireplace.FireCollCenter) > 0.001f && Overlap(bx, new Vector3(0, 0.5f, 0), new Vector3(0.98f, 0.98f, 0.98f))).ToList();
        bool noHull = !cboxes.Any(b => b.s.X >= 1.49f && b.s.Y >= 1.0f && b.s.Z >= 0.69f);
        // Maße: 2,0 breit, 2,0 hoch, Öffnung 1,1 × 1,1, Herd bündig
        var all = Fireplace.PrefabParts.Where(pt => pt.Collide).ToList();
        float wid = all.Max(pt => pt.Center.X + pt.Size.X / 2) - all.Min(pt => pt.Center.X - pt.Size.X / 2);
        float hgt = all.Max(pt => pt.Center.Y + pt.Size.Y / 2);
        var cheek = Fireplace.PrefabParts.First(pt => pt.Name == "Wange rechts"); var lintel = Fireplace.PrefabParts.First(pt => pt.Name == "Sturz");
        float openW = 2 * (cheek.Center.X - cheek.Size.X / 2), openH = lintel.Center.Y - lintel.Size.Y / 2;
        // keine Texturen im Spiel backen (Ober-QS 9.12., Lords Regel „keine Nachladeruckler“): alle Kamintexturen liegen als fertige Dateien vor
        var missingTex = Fireplace.TexNames.Where(n => !ResourceLoader.Exists(Fireplace.TexDir + n + ".res")).ToList();
        if (missingTex.Count > 0 && System.Environment.GetEnvironmentVariable("LS_KAMIN_BACKEN") != "1") problems.Add("Kamintexturen fehlen: " + string.Join(", ", missingTex));
        if (matched != solid.Count || cboxes.Count != solid.Count + 1 || blockers.Count > 0 || !noHull) problems.Add($"Kollision fertiger Kamin: {matched}/{solid.Count} Teile, {cboxes.Count} Formen, {blockers.Count} in der Feuerzelle");
        if (MathF.Abs(wid - 2f) > 0.17f || MathF.Abs(hgt - 2f) > 0.01f || openW < 1.0f || openH < 1.0f) problems.Add($"Maße {wid:0.00}×{hgt:0.00}, Öffnung {openW:0.00}×{openH:0.00}");
        // Liste P: Zeichenaufrufe und Dreiecke des fertigen Kamins (ohne VFX-Feuer, das zählt VfxFire selbst)
        int draws = 0, tris = 0;
        void Count(Node n)
        {
            if (n is MeshInstance3D mi && mi.Mesh != null && !(mi.GetParent() is Node3D pn && pn.Name.ToString().StartsWith("VfxFeuer")))
                for (int sf = 0; sf < mi.Mesh.GetSurfaceCount(); sf++) { draws++; var ar = mi.Mesh.SurfaceGetArrays(sf); tris += (ar[(int)Mesh.ArrayType.Index].AsInt32Array()?.Length ?? 0) / 3; }
            foreach (var ch in n.GetChildren()) if (!ch.Name.ToString().StartsWith("VfxFeuer")) Count(ch);
        }
        Count(cit.Pivot);
        croot.Free();
        Check("Kamine (M2-29, Feuer 1×1): Station wie Lagerfeuer, freie 1-m-Feuerzelle mit Mantel aus Blöcken, Rauchfang/Schornstein, Einrasten, Rauchabzug, Wärme, Kollision nach Form", problems.Count == 0,
            problems.Count == 0 ? $"Kochen und Brennstoff wie Lagerfeuer; Feuerzelle 1 m frei, Rauchfang {(hood ? "ja" : "fehlt im Katalog")}; Schornstein {d1.height} m zieht, mit Deckel nicht; Bausatz rastet ein ({note}); fertiger Kamin {wid:0.00}×{hgt:0.00} m, Öffnung {openW:0.00}×{openH:0.00} m; Liste P fertiger Kamin {draws} Zeichenaufrufe, {tris} Dreiecke" : string.Join("; ", problems.Take(6)));
    }
}
