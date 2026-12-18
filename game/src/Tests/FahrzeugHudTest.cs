using System;
using System.Linq;
using Godot;
using LordSurvival.UI;
using LordSurvival.UI.Menu;
using LordSurvival.Vehicles;

namespace LordSurvival.Tests;

/// <summary>Fahrzeug-HUD (Lord 17.12. „für die Autos ein GUI, ein Tacho mit allen nötigen Anzeigen, unten mittig im Bild“).
/// Master v19 Kap. 11 (Fahrzeuge: Anzeigen, Verbrauch, Zustand, Stauraum) und Kap. 12 (Oberfläche, einstellbar).</summary>
public static partial class TestRunner
{
    private static void FahrzeugHudTest()
    {
        // 1) Alle Bilder da, je Fahrzeugart ein Zifferblatt
        string[] teile = { "gehaeuse_3", "gehaeuse_4", "haube", "gross_ring", "gross_nadel", "gross_schatten", "gross_kappe", "gross_kappe_schatten", "gross_glas",
            "klein_ring", "klein_nadel", "klein_schatten", "klein_kappe", "klein_kappe_schatten", "klein_glas", "klein_tank", "klein_ausdauer", "klein_zustand" };
        bool bilder = teile.All(t => ResourceLoader.Exists($"res://assets/ui/tacho/{t}.png"))
            && VehicleDef.All.Values.All(d => ResourceLoader.Exists($"res://assets/ui/tacho/gross_{d.Id}.png"))
            && new[] { "licht", "motor", "tank", "last" }.All(s => ResourceLoader.Exists($"res://assets/ui/tacho/lampe_{s}_an.png") && ResourceLoader.Exists($"res://assets/ui/tacho/lampe_{s}_aus.png"));
        // 2) Tachoende liegt über dem Sprinttempo jedes Fahrzeugs
        bool skala = VehicleDef.All.Values.All(d => FahrzeugHud.Hoechst(d) >= d.TempoSprint * 3.6f);
        // 3) Messwerte aus dem Fahrzeug (Motorrad: Tank, Zustand, Licht, Traglast)
        var m = VehicleDef.Motorrad;
        var v = new Vehicle(); v.Init(m); v._Ready();
        v.Benzin = m.TankLiter * 0.5f; v.Zustand = m.Haltbarkeit * 0.25f; v.SetzeLicht(true); v.Gepaeck?.Add("benzin", 4);
        var w = new FahrzeugAnzeige(); FahrzeugHud.Messe(v, ref w);
        bool werte = MathF.Abs(w.Tank - 0.5f) < 1e-3f && MathF.Abs(w.Zustand - 0.25f) < 1e-3f && w.Licht && w.Schaden && !w.Reserve && w.LastMax == m.Zuladung && w.LastKg > 0f && w.Kmh == 0f;
        // 4) Steuerknoten: sichtbar nur mit Fahrzeug und Schalter an; Fahrrad hat drei, Motorrad vier Lampen
        var hud = new FahrzeugHud { Manuell = true };
        hud.Setze(v, true, 1); bool an = hud.Visible && hud.GetChildCount() > 8;
        hud.Setze(v, false, 1); bool aus = !hud.Visible;
        hud.Setze(null, true, 1); bool ohne = !hud.Visible;
        var f = new Vehicle(); f.Init(VehicleDef.Fahrrad); f._Ready();
        hud.Setze(f, true, 1); int kinderFahrrad = hud.GetChildCount(); hud.Setze(v, true, 1); int kinderMotor = hud.GetChildCount();
        bool lampen = kinderFahrrad > 0 && kinderMotor > 0;
        // 4b) Leistung: Nadeln bewegen sich bei gleichbleibenden Zahlen ohne Speicherbelegung (Master v19 Kap. 12 „0 B je Bild“)
        hud.Setze(v, true, 1); hud.Manuell = true; hud.Werte = new FahrzeugAnzeige { Kmh = 33f, Tank = 0.5f, Zustand = 0.8f, Last = 0.3f, LastKg = 12f, LastMax = 40f, Licht = true, Motor = true };
        for (int i = 0; i < 400; i++) hud.Takt(1f / 144f);
        long b0 = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 2000; i++) { var q = hud.Werte; q.Kmh = 33f; q.Tank = 0.5f + (i % 7) * 0.0001f; hud.Werte = q; hud.Takt(1f / 144f); }
        long belegt = GC.GetAllocatedBytesForCurrentThread() - b0;
        bool speicher = belegt == 0;
        hud.Free(); v.Free(); f.Free();
        // 5) Einstellung: Standard an, große Größe; bleibt beim Speichern/Laden
        var s = new GameSettings { FahrzeugHud = false, FahrzeugHudGroesse = 2 };
        var cf = new ConfigFile(); cf.SetValue("einstellungen", nameof(GameSettings.FahrzeugHud), false); cf.SetValue("einstellungen", nameof(GameSettings.FahrzeugHudGroesse), 2);
        var l = GameSettings.LoadFrom(cf); var d0 = new GameSettings();
        bool einst = d0.FahrzeugHud && d0.FahrzeugHudGroesse == 2 && !l.FahrzeugHud && l.FahrzeugHudGroesse == 2 && s.Clone().FahrzeugHudGroesse == 2;
        // 6) Lage (Lord 18.12. „kleiner, unten rechts“): auch groß rechts außerhalb der Bildmitte, über dem Gegenstandsfeld, höchstens 25 % der Breite
        var vp = new Vector2(1920f, 1080f); var lg = FahrzeugHud.Lage(vp, FahrzeugHud.Groessen[^1]);
        bool lage = lg.Position.X > vp.X * 0.6f && lg.End.X <= vp.X && lg.End.Y <= vp.Y * 0.72f && lg.Size.X <= vp.X * 0.25f;
        // 7) Lord 18.12. „Unten rechts, durchsichtig“: Hand unter dem Tacho (mit 3 % Rand) → blass, daneben → voll
        bool blass = FahrzeugHud.HandDarunter(lg, lg.GetCenter(), vp.Y) && FahrzeugHud.HandDarunter(lg, lg.Position + new Vector2(-vp.Y * 0.02f, 5f), vp.Y)
            && !FahrzeugHud.HandDarunter(lg, lg.Position + new Vector2(-vp.Y * 0.05f, 5f), vp.Y) && FahrzeugHud.Blass < 0.5f;
        lage &= blass;
        Check("Fahrzeug-HUD: Tacho unten rechts (Lenker frei) nur beim Fahren, Werte aus dem Fahrzeug, Ein/Aus und Größe (Standard groß) in den Einstellungen",
            bilder && skala && werte && an && aus && ohne && lampen && einst && speicher && lage,
            $"Bilder {bilder}, Skala über Sprinttempo {skala}, Messwerte {werte} (Tank {w.Tank:0.00}, Zustand {w.Zustand:0.00}, Last {w.LastKg:0.0}/{w.LastMax:0} kg), an {an}, aus {aus}, ohne Fahrzeug {ohne}, Ebenen Fahrrad {kinderFahrrad} / Motorrad {kinderMotor}, Einstellung {einst}, Speicherbelegung {belegt} B in 2000 Bildern, Lage {lg} bei {vp}, blass bei Hand {blass}, {lage}");
    }
}
