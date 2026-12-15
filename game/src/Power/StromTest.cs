using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;

namespace LordSurvival.Power;

/// <summary>
/// Regeltests Strom, Fallen, Geschütze (docs/STROM_FALLEN_GESCHUETZE.md, Regeln R-P1 bis R-P12). Ohne Grafik.
/// Einzeln: LS_TEST=StromTest. Einbindung im TestRunner wie GameDesignTest.
/// </summary>
public static class StromTest
{
    private sealed class Sink : IDefenseSink
    {
        public int Hits, Stuns, Burns, Blocks; public bool Wall;
        public void Hit(int id, float d, bool head) => Hits++;
        public void Stun(int id, float s) => Stuns++;
        public void Burn(int id, float s) => Burns++;
        public void BlockDamage(float x, float y, float z, float r, float d) => Blocks++;
        public bool LineOfSight(float ax, float ay, float az, float bx, float by, float bz) => !Wall;
    }

    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var only = Environment.GetEnvironmentVariable("LS_TEST");
        void Try(string name, Func<(bool, string)> f)
        {
            if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains("StromTest")) return;
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/") + " @ " + (e.StackTrace ?? "").Split('\n').FirstOrDefault()?.Trim())); }
        }
        Try("Strom R-P1: Daten strom.json vollständig, Werte aus Undead Legacy belegt", DataValid);
        Try("Strom R-P2: Generator nur mit Benzin und eingeschaltet, Verbrauch anteilig zur Last (UL: voller Tank 20.000 s Volllast)", Generator);
        Try("Strom R-P3: Lampen mit braucht_strom leuchten nur mit Strom", Lamps);
        Try("Strom R-P4: zu wenig Strom – Verbraucher nach Priorität (Tür > Licht > Falle/Geschütz > Station)", Brownout);
        Try("Strom R-P5: Batterie lädt aus Überschuss, liefert nachts, wird leer", Battery);
        Try("Strom R-P6: Solar nach Tageslicht/Wolken, Wind nach Lords Windkurve mit Sturmabschaltung und Höhenbonus", SolarWind);
        Try("Strom R-P7: Schalter, Zeitschaltung, Sensor trennen/verbinden Teilnetze; Sensor braucht selbst Strom", Gates);
        Try("Strom R-P8: Leitungen: eine Eingangsleitung, kein Kreis, Höchstlänge, Verbraucher speist nicht", Wires);
        Try("Strom R-P9: Stahl-/Schwertüren nur mit Strom, sonst Handkurbel oder gesperrt; Holztür frei", Doors);
        Try("Geschütz R-P10: braucht Strom, eingerastete Munition, freie Oberseite, Ziel in Reichweite und Schwenkbereich", TurretRules);
        Try("Geschütz R-P10: Zielwahl (Gegner/Selbst/Verbündete/Fremde/Tiere), Sichtlinie, Munitionsverbrauch, Kamera-Ausrichtung", TurretTargets);
        Try("Geschütz R-P10: Munitionsinventar 3 Fächer, nur passende Munition, Rest zurück", AmmoInv);
        Try("Falle R-P11: Klingenfalle, Elektrozaun (Schock, Immunität, Aus unter 50 HP), Pfeilfalle, Mine, Abnutzung; Haltbarkeit = Block-HP", TrapRules);
        Try("Strom R-P12: Speichern und Laden ergeben denselben Zustand und dasselbe Verhalten", SaveLoad);
        Try("Leistung L8-Posten Fallen/Geschütze: 100 Zombies, 12 Türme, 40 Fallen, 300 Knoten – Zeit je Bild und 0 B Belegung", Perf);
        return res;
    }

    private static (bool, string) DataValid()
    {
        var d = PowerData.D;
        bool ok = d.Sources.Count >= 15 && d.Batteries.Count == 3 && d.Traps.Count >= 9 && d.Turrets.Count == 3 && d.Consumers.Count >= 15;
        ok &= d.Sources.All(s => !string.IsNullOrEmpty(s.Ul) && s.Watt > 0) && d.Batteries.All(b => b.Ul.StartsWith("ulm")) && d.Turrets.All(t => t.Slots == 3 && t.Ammo.Count > 0);
        // UL-Belege (blocks.xml 2.7): Gasoline_2 300 W/25/0,00125; Batterie Cluster 2500 W/600000; Gatling 30 m, 40, 60er-Salve, 30 W
        var g2 = PowerData.SourceDef("generator_benzin_2"); var bc = PowerData.BatteryDef("batterie_cluster"); var ga = PowerData.TurretDef("geschuetz_gatling");
        ok &= g2.Watt == 300 && g2.TankMax == 25 && g2.FuelPerSecFull == 0.00125f && bc.Watt == 2500 && bc.CapacityWmin == 600000 && ga.Range == 30 && ga.EntityDamage == 40 && ga.BurstRounds == 60 && ga.Watt == 30;
        var gens = d.Sources.Where(s => s.Art == "generator").ToList();
        bool tank = gens.All(s => MathF.Abs(s.TankMax / s.FuelPerSecFull - 20000f) < 1f);
        bool lights = d.Consumers.Where(c => c.Art == "licht" && c.Id != "scheinwerfer").All(c => c.Watt == 5);
        return (ok && tank && lights, $"{d.Sources.Count} Erzeuger, {d.Batteries.Count} Batterien, {d.Consumers.Count} Verbraucher, {d.Traps.Count} Fallen, {d.Turrets.Count} Türme; Tankdauer Volllast {gens.Min(s => s.TankMax / s.FuelPerSecFull):0}–{gens.Max(s => s.TankMax / s.FuelPerSecFull):0} s");
    }

    private static (bool, string) Generator()
    {
        var g = new PowerGrid();
        int gen = g.AddSource("generator_benzin_1", 0, 0, 0);
        int lamp = g.AddConsumer("licht", 2, 0, 0); g.Connect(gen, lamp, out _);
        g.Tick(0.1f, 1, 0, 0, 12);
        bool offWithoutFuel = !g.Powered[lamp];
        g.AddFuel(gen, 5); g.Tick(0.1f, 1, 0, 0, 12);
        bool offWithoutStart = !g.Powered[lamp];
        g.On[gen] = true; g.Tick(0.1f, 1, 0, 0, 12);
        bool on = g.Powered[lamp];
        double f0 = g.Fuel[gen];
        for (int k = 0; k < 1000; k++) g.Tick(0.1f, 1, 0, 0, 12);   // 100 s bei 5 W von 200 W
        double used = f0 - g.Fuel[gen]; double expect = 0.0005f * (5f / 200f) * 100f;
        g.Fuel[gen] = 0.0001f; for (int k = 0; k < 400; k++) g.Tick(0.1f, 1, 0, 0, 12);
        bool emptyOff = !g.Powered[lamp] && g.Fuel[gen] == 0;
        bool ok = offWithoutFuel && offWithoutStart && on && Math.Abs(used - expect) < expect * 0.05 && emptyOff;
        return (ok, $"ohne Benzin aus {offWithoutFuel}, ohne Start aus {offWithoutStart}, an {on}; Verbrauch 100 s bei 2,5 % Last {used:0.000000} (Soll {expect:0.000000}); leer → aus {emptyOff}");
    }

    private static (bool, string) Lamps()
    {
        var g = new PowerGrid();
        int lamp = g.AddConsumer("licht", 0, 0, 0);
        g.Tick(0.1f, 1, 0, 0, 12);
        bool a = !PowerGrid.LampLit(true, true, g.Powered[lamp]);
        bool b = PowerGrid.LampLit(false, true, false);            // Kerze/Laterne ohne braucht_strom
        int sol = g.AddSource("solar_gross", 1, 0, 0); g.Connect(sol, lamp, out _);
        g.Tick(0.1f, 1, 0, 0, 12);
        bool c = PowerGrid.LampLit(true, true, g.Powered[lamp]) && !PowerGrid.LampLit(true, false, g.Powered[lamp]);
        g.Tick(0.1f, 0, 0, 0, 0);                                    // Nacht, kein Speicher
        bool d = !PowerGrid.LampLit(true, true, g.Powered[lamp]);
        return (a && b && c && d, $"ohne Netz aus {a}, ohne braucht_strom an {b}, mit Solar am Tag an {c}, nachts aus {d}");
    }

    private static (bool, string) Brownout()
    {
        var g = new PowerGrid();
        int gen = g.AddSource("generator_benzin_1", 0, 0, 0); g.AddFuel(gen, 10); g.On[gen] = true;   // 200 W
        int relay = g.AddConsumer("relais", 1, 0, 0); g.Connect(gen, relay, out _);
        int station = g.AddConsumer("e_herd", 2, 0, 0);          // 500 W, Priorität 3
        int door = g.AddConsumer("tuer_strom", 2, 0, 1);          // 5 W, Priorität 0
        int turret = g.AddLoad("geschuetz_smg", "geschuetz", 25, 2, 0, 2);
        var lamps = Enumerable.Range(0, 10).Select(k => g.AddConsumer("licht", 3, 0, k * 0.5f)).ToList();
        foreach (int c in new[] { station, door, turret }.Concat(lamps)) g.Connect(relay, c, out _);
        g.Tick(0.1f, 1, 0, 0, 12);
        bool ok = g.Powered[door] && lamps.All(l => g.Powered[l]) && g.Powered[turret] && !g.Powered[station];
        float served = g.NetServed[g.Net[door]];
        g.On[station] = false; g.Tick(0.1f, 1, 0, 0, 12);
        return (ok && served <= 200f + 1e-3f, $"Tür {g.Powered[door]}, Lampen 10/10, Turm {g.Powered[turret]}, Herd 500 W aus; geliefert {served:0} W von 200 W");
    }

    private static (bool, string) Battery()
    {
        var g = new PowerGrid();
        int sol = g.AddSource("solar_xl", 0, 0, 0);               // 300 W am Tag
        int bat = g.AddBattery("batterie_auto", 1, 0, 0, 0f);     // 250 W, 33000 Wmin
        int lamp = g.AddConsumer("scheinwerfer", 2, 0, 0);        // 60 W
        g.Connect(sol, bat, out _); g.Connect(bat, lamp, out _);
        for (int k = 0; k < 600; k++) g.Tick(0.1f, 1, 0, 0, 12);  // 60 s Tag
        double c1 = g.Charge[bat]; float expect = MathF.Min(300 - 60, 250 * 0.1f) * 60f / 60f;   // 25 W × 60 s = 25 Wmin
        bool charges = Math.Abs(c1 - expect) < 1.0 && g.Powered[lamp];
        g.Charge[bat] = 10f;                                       // 10 Wmin = 10 s bei 60 W
        int sec = 0;
        for (int k = 0; k < 300; k++) { g.Tick(0.1f, 0, 0, 0, 0); if (g.Powered[lamp]) sec++; }
        bool night = sec >= 95 && sec <= 105 && !g.Powered[lamp] && g.Charge[bat] < 1e-3f;
        return (charges && night, $"Tag: geladen {c1:0.0} Wmin in 60 s (Soll {expect:0.0}, UL ChargeRate 0,1 × 250 W); Nacht: Scheinwerfer {sec / 10f:0.0} s aus 10 Wmin, dann aus");
    }

    private static (bool, string) SolarWind()
    {
        bool s = PowerData.SolarFactor(1, 0) == 1 && PowerData.SolarFactor(0, 0) == 0 && MathF.Abs(PowerData.SolarFactor(1, 1) - 0.3f) < 1e-4f;
        bool latch = false;
        float w5 = PowerData.WindFactor(4, 0, ref latch), w20 = PowerData.WindFactor(20, 0, ref latch), w30 = PowerData.WindFactor(30, 0, ref latch), w50 = PowerData.WindFactor(50, 0, ref latch);
        float storm = PowerData.WindFactor(66, 0, ref latch); bool l1 = latch;
        float still = PowerData.WindFactor(58, 0, ref latch); bool l2 = latch;
        float back = PowerData.WindFactor(54, 0, ref latch);
        bool latch2 = false; float hi = PowerData.WindFactor(50, 122, ref latch2);
        bool w = w5 == 0 && MathF.Abs(w20 - 0.12f) < 1e-4f && MathF.Abs(w30 - 0.42f) < 1e-4f && w50 == 1 && storm == 0 && l1 && still == 0 && l2 && back == 1 && MathF.Abs(hi - 1.3f) < 1e-4f;
        return (s && w, $"Solar Tag/Nacht/Wolken 1/0/0,3; Wind 4→{w5}, 20→{w20}, 30→{w30}, 50→{w50}, Sturm 66→{storm}, 58→{still}, 54→{back}, Höhe 122 m ×{hi:0.00} (Lords Mod: 13 Fälle)");
    }

    private static (bool, string) Gates()
    {
        var g = new PowerGrid();
        int gen = g.AddSource("generator_benzin_2", 0, 0, 0); g.AddFuel(gen, 25); g.On[gen] = true;
        int sw = g.AddConsumer("schalter", 1, 0, 0); g.Connect(gen, sw, out _);
        int l1 = g.AddConsumer("licht", 2, 0, 0); g.Connect(sw, l1, out _);
        int tm = g.AddConsumer("zeitschaltung", 1, 0, 1); g.Connect(gen, tm, out _); g.SetTimer(tm, 20, 6);
        int l2 = g.AddConsumer("licht", 2, 0, 1); g.Connect(tm, l2, out _);
        int ms = g.AddConsumer("bewegungsmelder", 1, 0, 2); g.Connect(gen, ms, out _);
        int l3 = g.AddConsumer("licht", 2, 0, 2); g.Connect(ms, l3, out _);
        g.Tick(0.1f, 1, 0, 0, 12); g.Tick(0.1f, 1, 0, 0, 12);
        bool a = g.Powered[l1] && !g.Powered[l2] && !g.Powered[l3] && g.Powered[ms] && g.Powered[tm];
        g.On[sw] = false; g.Tick(0.1f, 0, 0, 0, 23); g.Tick(0.1f, 0, 0, 0, 23);
        bool b = !g.Powered[l1] && g.Powered[l2];                 // Schalter offen, Zeitschaltung 20–6 Uhr über Mitternacht
        g.Trigger(ms); g.Tick(0.1f, 0, 0, 0, 23);
        bool c = g.Powered[l3];
        for (int k = 0; k < 15; k++) g.Tick(0.1f, 0, 0, 0, 23);
        bool d = !g.Powered[l3];                                  // Halten 1 s, dann aus
        // Sensor ohne eigenen Strom löst nicht aus
        var g2 = new PowerGrid(); int ms2 = g2.AddConsumer("bewegungsmelder", 0, 0, 0); g2.Tick(0.1f, 1, 0, 0, 12); g2.Trigger(ms2);
        bool e = g2.SensorUntil[ms2] == 0;
        return (a && b && c && d && e, $"Schalter zu → Licht {a}; Schalter auf → aus, Zeitschaltung 23 Uhr an {b}; Melder auslösen an {c}, nach 1,5 s aus {d}; Melder ohne Strom löst nicht {e}");
    }

    private static (bool, string) Wires()
    {
        var g = new PowerGrid();
        int a = g.AddSource("generator_benzin_1", 0, 0, 0), b = g.AddConsumer("relais", 10, 0, 0), c = g.AddConsumer("relais", 20, 0, 0), far = g.AddConsumer("licht", 40, 0, 0), lamp = g.AddConsumer("licht", 11, 0, 0), x = g.AddConsumer("licht", 12, 0, 0);
        bool ok1 = g.Connect(a, b, out _) && g.Connect(b, c, out _);
        bool longR = !g.Connect(c, far, out string w1);
        bool twice = !g.Connect(a, c, out string w2);
        bool cycle = !g.Connect(c, a, out string w3) ;
        g.Connect(b, lamp, out _);
        bool feed = !g.Connect(lamp, x, out string w4);
        return (ok1 && longR && twice && cycle && feed, $"zu lang: {w1}; doppelt: {w2}; Kreis: {w3}; {w4}");
    }

    private static (bool, string) Doors()
    {
        var wood = DoorPower.FromIndex(false, null); var steel = DoorPower.FromIndex(true, "nein"); var roll = DoorPower.FromIndex(true, "handkurbel");
        bool m = wood == DoorPower.Mode.Frei && steel == DoorPower.Mode.NurStrom && roll == DoorPower.Mode.StromOderKurbel;
        bool r = DoorPower.Resolve(wood, false) == DoorPower.Drive.Hand && DoorPower.Resolve(steel, false) == DoorPower.Drive.Gesperrt && DoorPower.Resolve(steel, true) == DoorPower.Drive.Motor
                 && DoorPower.Resolve(roll, false) == DoorPower.Drive.Kurbel && DoorPower.Resolve(roll, true) == DoorPower.Drive.Motor;
        // Rolltor 3x3: 6 Umdrehungen (TOR_KURBEL_SCHNITTSTELLE §4) → 3 Umdrehungen = halb offen, zurückkurbeln schließt
        float p = DoorPower.Crank(0, 3 * 2 * MathF.PI, 6); float back = DoorPower.Crank(p, -10 * 2 * MathF.PI, 6);
        float mot = 0; for (int k = 0; k < 100; k++) mot = DoorPower.MotorStep(mot, true, 0.1f, 3);
        bool c = MathF.Abs(p - 0.5f) < 1e-4f && back == 0 && mot == 1;
        return (m && r && c, $"Holz frei, Stahltür ohne Strom gesperrt, Rolltor ohne Strom Kurbel; 3 von 6 Umdrehungen = {p:0.00}; Motor 3-m-Tor offen nach {3 * PowerData.D.Doors.MotorSecPerMeter:0.0} s");
    }

    private static (PowerWorld w, int gen, int t) TurretWorld(string def = "geschuetz_smg")
    {
        var w = new PowerWorld();
        int gen = w.Grid.AddSource("generator_benzin_2", 0, 0, -2); w.Grid.AddFuel(gen, 25); w.Grid.On[gen] = true;
        int t = w.Turrets.Add(def, w.Grid, 0, 0, 0, 0);
        w.Grid.Connect(gen, w.Turrets.Node[t], out _);
        return (w, gen, t);
    }

    private static int RunUntilDead(PowerWorld w, Sink s, int frames)
    {
        int f = 0;
        for (; f < frames; f++) { w.Update(1f / 60f, 1, 0, 0, 22); if (w.Targets.Count > 0 && w.Targets.Hp[0] <= 0) break; }
        return f;
    }

    private static (bool, string) TurretRules()
    {
        var s = new Sink();
        var (w, gen, t) = TurretWorld(); w.Sink = s;
        w.Targets.Add(7, 0, 0, 10, 300, TargetMask.Gegner);
        // ohne Munition
        RunUntilDead(w, s, 300); bool noAmmo = s.Hits == 0 && w.Targets.Hp[0] == 300;
        w.Turrets.Ammo[t].Add("munition_9x18", 300, w.Turrets.Def[t].Ammo);
        w.Turrets.Locked[t] = false; RunUntilDead(w, s, 300); bool unlocked = s.Hits == 0;
        w.Turrets.Locked[t] = true; w.Turrets.Blocked[t] = true; RunUntilDead(w, s, 300); bool blocked = s.Hits == 0;
        w.Turrets.Blocked[t] = false; w.Grid.On[gen] = false; RunUntilDead(w, s, 300); bool noPower = s.Hits == 0;
        w.Grid.On[gen] = true;
        int frames = RunUntilDead(w, s, 1200); bool kill = w.Targets.Hp[0] <= 0;
        int used = 300 - w.Turrets.Ammo[t].Total;
        // außerhalb Reichweite und hinter dem Turm (Gier ±30°)
        var (w2, _, t2) = TurretWorld(); var s2 = new Sink(); w2.Sink = s2; w2.Turrets.Ammo[t2].Add("munition_9x18", 300, w2.Turrets.Def[t2].Ammo);
        w2.Targets.Add(1, 0, 0, 40, 300, TargetMask.Gegner); w2.Targets.Add(2, 0, 0, -10, 300, TargetMask.Gegner); w2.Targets.Add(3, 8, 0, 8, 300, TargetMask.Gegner);
        for (int f = 0; f < 600; f++) w2.Update(1f / 60f, 1, 0, 0, 22);
        bool cone = s2.Hits == 0;
        return (noAmmo && unlocked && blocked && noPower && kill && cone, $"ohne Munition/ungesperrt/Block darüber/ohne Strom: kein Schuss; mit allem: Ziel (300 HP, 10 m) nach {frames / 60f:0.00} s tot, {used} Schuss, Treffer {w.Turrets.Hits}/{w.Turrets.Shots}; 40 m, hinten und 45° seitlich: kein Schuss");
    }

    private static (bool, string) TurretTargets()
    {
        var (w, _, t) = TurretWorld(); var s = new Sink(); w.Sink = s; w.Turrets.Ammo[t].Add("munition_9x18", 300, w.Turrets.Def[t].Ammo);
        w.Targets.Add(0, 0, 0, 6, 100, TargetMask.Selbst);
        w.Targets.Add(1, 0.5f, 0, 8, 100, TargetMask.Verbuendete);
        for (int f = 0; f < 300; f++) w.Update(1f / 60f, 1, 0, 0, 22);
        bool std = s.Hits == 0;                                   // Standard: nur Gegner
        w.Turrets.Targets[t] = TargetMask.Gegner | TargetMask.Verbuendete;
        for (int f = 0; f < 600; f++) w.Update(1f / 60f, 1, 0, 0, 22);
        bool ally = w.Targets.Hp[1] < 100 && w.Targets.Hp[0] == 100;
        var (w2, _, t2) = TurretWorld(); var s2 = new Sink { Wall = true }; w2.Sink = s2; w2.Turrets.Ammo[t2].Add("munition_9x18", 300, w2.Turrets.Def[t2].Ammo);
        w2.Targets.Add(5, 0, 0, 8, 100, TargetMask.Gegner);
        for (int f = 0; f < 300; f++) w2.Update(1f / 60f, 1, 0, 0, 22);
        bool los = s2.Hits == 0;
        // Ausrichtung über Kamera: Ziel bei 90° rechts erst nach SetAim erreichbar
        var (w3, _, t3) = TurretWorld(); var s3 = new Sink(); w3.Sink = s3; w3.Turrets.Ammo[t3].Add("munition_9x18", 300, w3.Turrets.Def[t3].Ammo);
        w3.Targets.Add(9, 10, 0, 0, 100, TargetMask.Gegner);
        for (int f = 0; f < 300; f++) w3.Update(1f / 60f, 1, 0, 0, 22);
        bool before = s3.Hits == 0;
        var (yaw, pitch) = TurretCameraPreview.ClickToAim(1f, 0.5f, 0, 0, w3.Turrets.Def[t3].PitchRange);   // rechter Bildrand
        var (_, pitchHi) = TurretCameraPreview.ClickToAim(0.5f, -5f, 0, 0, w3.Turrets.Def[t3].PitchRange);
        w3.Turrets.SetAim(t3, 90, 0);
        for (int f = 0; f < 600; f++) w3.Update(1f / 60f, 1, 0, 0, 22);
        bool after = s3.Hits > 0;
        bool ok = std && ally && los && before && after && yaw > 40 && yaw < 60 && pitchHi == w3.Turrets.Def[t3].PitchRange * 0.5f;
        return (ok, $"Standard nur Gegner {std}; Verbündete an → getroffen {ally}; Wand → kein Schuss {los}; Ziel 90° rechts erst nach Ausrichtung {before}/{after}; Klick rechter Rand → Gier {yaw:0.0}°, Neigung begrenzt auf {pitchHi:0}°");
    }

    private static (bool, string) AmmoInv()
    {
        var d = PowerData.TurretDef("geschuetz_smg");
        var a = AmmoSlots.Make(d.Slots, d.SlotMax);
        int rest = a.Add("munition_9x18", 1000, d.Ammo);
        int wrong = a.Add("munition_schrot", 10, d.Ammo);
        bool full = a.Total == 900 && rest == 100 && wrong == 10;
        var b = AmmoSlots.Make(3, 300); b.Add("munition_9x18", 50, d.Ammo); b.Add("munition_9x19", 50, d.Ammo); b.Add("munition_9x18", 20, d.Ammo);
        bool merge = b.Count[0] == 70 && b.Item[1] == "munition_9x19" && b.Item[2] == null;
        return (full && merge, $"3 × {d.SlotMax} = {a.Total}, Rest {rest}, falsche Munition abgewiesen {wrong}; gleiche Art füllt das Fach auf");
    }

    private static (bool, string) TrapRules()
    {
        var w = new PowerWorld(); var s = new Sink(); w.Sink = s;
        int gen = w.Grid.AddSource("generator_benzin_3", 0, 0, 0); w.Grid.AddFuel(gen, 100); w.Grid.On[gen] = true;
        int blade = w.Traps.Add("klingenfalle_2", w.Grid, 5, 0, 0); w.Grid.Connect(gen, w.Traps.Node[blade], out _);
        int f1 = w.Traps.Add("elektrozaun_1", w.Grid, 0, 0, 5), f2 = w.Traps.Add("elektrozaun_1", w.Grid, 10, 0, 5);
        w.Grid.Connect(gen, w.Traps.Node[f1], out _); w.Grid.Connect(gen, w.Traps.Node[f2], out _);
        bool link = w.Traps.LinkFence(f1, f2) && !w.Traps.LinkFence(f1, w.Traps.Add("elektrozaun_1", w.Grid, 0, 0, 30));
        int dart = w.Traps.Add("pfeilfalle", w.Grid, -5, 0, 0, 0); w.Grid.Connect(gen, w.Traps.Node[dart], out _);
        int mine = w.Traps.Add("mine_druck", w.Grid, 0, 0, -10);
        w.Targets.Add(1, 5.3f, 0, 0.2f, 1000, TargetMask.Gegner);   // in der Klinge
        w.Targets.Add(2, 4, 0, 5.2f, 1000, TargetMask.Gegner);       // am Zaun
        w.Targets.Add(3, -5, 0, 6, 1000, TargetMask.Gegner);         // vor der Pfeilfalle
        float hpBlade0 = w.Traps.Hp(blade);
        for (int f = 0; f < 60; f++) w.Update(1f / 60f, 1, 0, 0, 22);   // 1 s
        bool bladeHits = w.Targets.Hp[0] < 1000 && w.Traps.Hp(blade) < hpBlade0;
        bool fence = s.Stuns == 1 && w.Targets.Hp[1] == 1000 - 6 * 4;  // Schock, dann Immunität (4 s + 1,5 s)
        bool dartNoAmmo = w.Targets.Hp[2] == 1000;
        w.Traps.Ammo[dart].Add("munition_pfeil_eisen", 10, w.Traps.Def[dart].Ammo);
        for (int f = 0; f < 60; f++) w.Update(1f / 60f, 1, 0, 0, 22);
        bool dartHits = w.Targets.Hp[2] < 1000 && w.Traps.Ammo[dart].Total < 10;
        w.Targets.Add(4, 0.2f, 0, -10, 500, TargetMask.Gegner);
        w.Update(1f / 60f, 1, 0, 0, 22);
        bool boom = w.Traps.Removed[mine] && w.Targets.Hp[3] < 500 && s.Blocks >= 1;
        w.Traps.Blocks.Damage(w.Traps.Block[f1], 160);   // Zombie-Schläge kommen als normaler Blockschaden for (int f = 0; f < 600; f++) w.Update(1f / 60f, 1, 0, 0, 22);
        bool fenceOff = !w.Traps.Working(f1, w.Grid) && w.Traps.Hp(f1) < 50;
        w.Grid.On[gen] = false; for (int f = 0; f < 12; f++) w.Update(1f / 60f, 1, 0, 0, 22);
        bool noPower = !w.Traps.Working(blade, w.Grid) && w.Traps.Working(mine, w.Grid) == false;
        // Zerstört wie jeder Block: Block-HP 0 → Falle/Turm außer Betrieb, keine eigene Angriffslogik
        w.Grid.On[gen] = true; w.Blocks.Damage(w.Traps.Block[blade], 1e9f); for (int f = 0; f < 12; f++) w.Update(1f / 60f, 1, 0, 0, 22);
        var (tw, _, tt) = TurretWorld(); tw.Turrets.Ammo[tt].Add("munition_9x18", 100, tw.Turrets.Def[tt].Ammo); tw.Update(0.2f, 1, 0, 0, 22);
        bool turretUp = tw.Turrets.Ready(tt, tw.Grid); tw.Blocks.Damage(tw.Turrets.Block[tt], 1e9f);
        bool broken = !w.Traps.Working(blade, w.Grid) && turretUp && !tw.Turrets.Ready(tt, tw.Grid) && ReferenceEquals(w.Traps.Blocks, w.Turrets.Blocks);
        noPower &= broken;
        bool ok = link && bladeHits && fence && dartNoAmmo && dartHits && boom && fenceOff && noPower;
        return (ok, $"Zaun verbinden ≤14 m {link}; Klinge trifft und nutzt sich ab ({hpBlade0:0}→{w.Traps.Hp(blade):0}) {bladeHits}; Zaun 1 Schock 24 Schaden {fence}; Pfeilfalle ohne/mit Munition {dartNoAmmo}/{dartHits}; Mine {boom}; Zaun nach Blockschaden unter 50 HP aus {fenceOff}; ohne Strom aus, Block-HP 0 → Falle und Turm aus {noPower}");
    }

    private static (bool, string) SaveLoad()
    {
        var (w, gen, t) = TurretWorld();
        w.Turrets.Ammo[t].Add("munition_9x18", 123, w.Turrets.Def[t].Ammo); w.Turrets.SetAim(t, 45, 10); w.Turrets.Targets[t] = TargetMask.Gegner | TargetMask.Tiere;
        int bat = w.Grid.AddBattery("batterie_block", 1, 0, -2, 0.37f); w.Grid.Connect(gen, bat, out _);
        int tm = w.Grid.AddConsumer("zeitschaltung", 1, 0, 1); w.Grid.SetTimer(tm, 18, 7); w.Grid.Connect(gen, tm, out _);
        int trap = w.Traps.Add("klingenfalle_3", w.Grid, 3, 0, 0); w.Grid.Connect(bat, w.Traps.Node[trap], out _); w.Traps.Blocks.Damage(w.Traps.Block[trap], 77);
        for (int f = 0; f < 120; f++) w.Update(1f / 60f, 0.5f, 0, 0, 19);
        var opts = new JsonSerializerOptions { IncludeFields = true };   // wie SaveSystem
        string j1 = JsonSerializer.Serialize(w.Save(), opts);
        var w2 = PowerWorld.Load(JsonSerializer.Deserialize<PowerWorld.State>(j1, opts));
        string j2 = JsonSerializer.Serialize(w2.Save(), opts);
        for (int f = 0; f < 600; f++) { w.Update(1f / 60f, 0.5f, 0, 0, 19); w2.Update(1f / 60f, 0.5f, 0, 0, 19); }
        bool same = j1 == j2 && JsonSerializer.Serialize(w.Save(), opts) == JsonSerializer.Serialize(w2.Save(), opts) && w2.Traps.Hp(trap) == w.Traps.Hp(trap);
        bool old = PowerWorld.Load(null).Grid.Count == 0;
        return (same && old, $"{j1.Length} Zeichen, identisch nach Laden und nach 10 s Weiterlauf {same}; alter Stand ohne Strom lädt leer {old}");
    }

    private static (bool, string) Perf()
    {
        var w = new PowerWorld(); var s = new Sink(); w.Sink = s;
        var rnd = new Random(42);
        int gen = w.Grid.AddSource("generator_benzin_7", 0, 0, 0); w.Grid.AddFuel(gen, 500); w.Grid.On[gen] = true;
        int bat = w.Grid.AddBattery("batterie_cluster", 1, 0, 0, 1); w.Grid.Connect(gen, bat, out _);
        var relays = new List<int>();
        for (int k = 0; k < 20; k++) { int r = w.Grid.AddConsumer("relais", MathF.Cos(k * 0.314f) * 8, 0, MathF.Sin(k * 0.314f) * 8); w.Grid.Connect(bat, r, out _); relays.Add(r); }
        for (int k = 0; k < 12; k++)
        {
            float a = k * MathF.PI * 2 / 12; int t = w.Turrets.Add(k % 3 == 0 ? "geschuetz_schrot" : k % 3 == 1 ? "geschuetz_smg" : "geschuetz_gatling", w.Grid, MathF.Cos(a) * 6, 0, MathF.Sin(a) * 6, a * 57.29578f + 90);
            int rr = relays.OrderBy(r => (w.Grid.X[r] - w.Turrets.X[t]) * (w.Grid.X[r] - w.Turrets.X[t]) + (w.Grid.Z[r] - w.Turrets.Z[t]) * (w.Grid.Z[r] - w.Turrets.Z[t])).First();
            w.Grid.Connect(rr, w.Turrets.Node[t], out _);
            w.Turrets.Ammo[t].Add(w.Turrets.Def[t].Ammo[0], 900, w.Turrets.Def[t].Ammo);
        }
        string[] traps = { "klingenfalle_2", "elektrozaun_2", "stachelfalle_strom", "pfeilfalle" };
        for (int k = 0; k < 40; k++)
        {
            float a = k * MathF.PI * 2 / 40; int t = w.Traps.Add(traps[k % 4], w.Grid, MathF.Cos(a) * 10, 0, MathF.Sin(a) * 10, a * 57.29578f + 90);
            int rr = relays.OrderBy(r => (w.Grid.X[r] - w.Traps.X[t]) * (w.Grid.X[r] - w.Traps.X[t]) + (w.Grid.Z[r] - w.Traps.Z[t]) * (w.Grid.Z[r] - w.Traps.Z[t])).First(); w.Grid.Connect(rr, w.Traps.Node[t], out _);
            if (w.Traps.Def[t].Ammo != null) w.Traps.Ammo[t].Add(w.Traps.Def[t].Ammo[0], 750, w.Traps.Def[t].Ammo);
            if (k >= 4 && w.Traps.Def[t].Art == "zaun" && w.Traps.Def[t - 4].Art == "zaun") w.Traps.LinkFence(t - 4, t);
        }
        while (w.Grid.Count < 300) { int l = w.Grid.AddConsumer("licht", 0, 2, 0); w.Grid.Connect(relays[w.Grid.Count % relays.Count], l, out _); }
        // 100 Zombies laufen von 30 m auf die Basis zu, Ersatz bei Tod (wie Blutmond-Wellen)
        var zx = new float[100]; var zz = new float[100]; var zh = new float[100];
        void Respawn(int i) { float a = (float)rnd.NextDouble() * MathF.PI * 2; zx[i] = MathF.Cos(a) * 30; zz[i] = MathF.Sin(a) * 30; zh[i] = 300; }
        for (int i = 0; i < 100; i++) Respawn(i);
        void Frame()
        {
            w.Targets.Clear();
            for (int i = 0; i < 100; i++)
            {
                if (zh[i] <= 0) Respawn(i);
                float d = MathF.Sqrt(zx[i] * zx[i] + zz[i] * zz[i]);
                if (d > 1.5f) { zx[i] -= zx[i] / d * 1.5f / 60f; zz[i] -= zz[i] / d * 1.5f / 60f; }
                w.Targets.Add(i, zx[i], 0, zz[i], zh[i], TargetMask.Gegner);
            }
            w.Update(1f / 60f, 0, 0, 30, 23);
            for (int i = 0; i < 100; i++) zh[i] = w.Targets.Hp[i];
        }
        for (int f = 0; f < 600; f++) Frame();        // Aufwärmen 10 s
        var sw = Stopwatch.StartNew(); double max = 0; int frames = 3600;
        long b0 = GC.GetAllocatedBytesForCurrentThread();   // nach dem Anlegen der Stoppuhr (40 B)
        int allocFrames = 0, firstAlloc = -1;
        for (int f = 0; f < frames; f++) { long a0 = GC.GetAllocatedBytesForCurrentThread(); double t0 = sw.Elapsed.TotalMilliseconds; Frame(); max = Math.Max(max, sw.Elapsed.TotalMilliseconds - t0); if (GC.GetAllocatedBytesForCurrentThread() != a0) { allocFrames++; if (firstAlloc < 0) firstAlloc = f; } }
        double mean = sw.Elapsed.TotalMilliseconds / frames;
        long bytes = GC.GetAllocatedBytesForCurrentThread() - b0;
        bool firing = w.Turrets.Shots > 0 && w.Traps.HitsDealt > 0;
        int unpowered = 0; for (int t = 0; t < w.Traps.Count; t++) if (!w.Traps.Working(t, w.Grid)) unpowered++; for (int t = 0; t < w.Turrets.Count; t++) if (!w.Turrets.Ready(t, w.Grid)) unpowered++;
        firing &= unpowered == 0;
        // Budget docs/LEISTUNG.md: Fallen/Geschütze 0,40 ms CPU (Release-PC); in der Cloud gilt dieselbe Grenze für den Mittelwert
        bool ok = bytes == 0 && mean <= 0.40 && firing;
        return (ok, $"Mittel {mean:0.000} ms, längstes {max:0.000} ms je Bild (inkl. Zielbefüllung), Belegung {bytes} B in {frames} Bildern ({allocFrames} Bilder mit Belegung, erstes {firstAlloc}); {w.Turrets.Shots} Schuss, {w.Traps.HitsDealt} Fallentreffer, {w.Grid.Count} Knoten");
    }
}
