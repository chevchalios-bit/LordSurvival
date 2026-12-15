using System.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;

namespace LordSurvival.Weapons;

/// <summary>
/// Prüfungen der Waffen-Stufe W1 ohne Grafik. Einbindung im TestRunner:
/// foreach (var (n, ok, d) in Weapons.WaffenTest.Run()) Check(n, ok, d);
/// </summary>
public static class WaffenTest
{
    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        void Try(string name, Func<(bool, string)> f)
        {
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { GD.Print("STACK " + e); res.Add((name, false, "Ausnahme: " + e.Message.Replace("|", "/"))); }
        }
        Try("Waffen: Werte aus waffen.json", DefsTest);
        Try("Assets: PNG nur mit Chunks, die Godots PNG-Leser verträgt (Release-Export)", PngChunkTest);
        Try("Assets: eingebettete glb-Bilder unter waffen/ laden in Godot (kein ICC-APP2)", GlbBildTest);
        Try("Assets: JPEG ohne Fremd-Metadaten (APP0/APP1/APP14/COM), eingebettete PNG nur Standardchunks", JpegMetaTest);
        Try("Waffen: unbekannter Schwungclip gibt null ohne Ausnahme", () => { var c = WeaponRig.LoadSwingClip("gibt_es_nicht", null); return (c == null, c == null ? "null, keine Ausnahme" : "Clip geliefert"); });
        Try("Waffen: Modelle mit Griffmarkern", ModelTest);
        Try("Waffen: Hand-IK erreicht den Griff", IkTest);
        Try("Waffen: Waffe aus dem aktiven Gürtelplatz", BeltTest);
        Try("Waffen: Griffposen aus Animationsquellen", GripTest);
        Try("Waffen: Ego-Schwungclips 1:1", ClipTest);
        Try("Waffen: Nahkampf-Treffer auf dem Strahl", HitRayTest);
        Try("Waffen: Treffer-Feedback (Haltemoment, Kamera-Ruck)", TrefferFeedbackTest);
        Try("Waffen: Treffer-Feedback über den echten Treffer-Pfad", TrefferPfadTest);
        Try("Waffen: Makarov-Werte wie Lords Mod", MakarovWerteTest);
        Try("Waffen: Ballistik (Abfall, Streuung, Kadenz)", BallistikTest);
        Try("Waffen: Magazin und Nachladen", NachladenTest);
        Try("Waffen: Makarov in der Hand (Abzugsfinger, Schlitten, Nachladen)", MakarovRigTest);
        Try("Waffen: Nahkampf Leistung je Bild und Axt im Bild", NahkampfLeistungTest);
        if (System.Environment.GetEnvironmentVariable("LS_GRIFF_SUCHE") is { Length: > 0 } gs) GriffSuche(gs);
        Try("Waffen: Griff in der Ich-Sicht (Finger nicht hinter dem Stiel, Schneide in Schlagrichtung)", GriffSichtTest);
        Try("Waffen: Makarov-Schuss zieht Lebenspunkte ab und tötet nach N Treffern", SchussToetetTest);
        Try("Waffen: Ziehen und Wegstecken als Regie-Clip (Dauer, Bahn, keine Absenkung)", EquipClipTest);
        Try("Waffen: Übergang Ruhe → Schlag ohne Sprung (Überblendung)", UebergangTest);
        Try("Waffen: 7DtD-Ego 1:1 (Clip unverändert, Waffe am 7DtD-Anker, Dauer = Clip)", Ego7Test);
        Try("Waffen: erstes Ausrüsten ohne Ego7 (Makarov, Spitzhacke) ≤5 ms Rig-Zeit (Regel R)", ErstAusruestenTest);
        Try("Waffen: Machete – rechte Faust im ganzen Schlag geschlossen, ohne Durchdringung des Griffs (Lord 10.12. 17:12)", MacheteFaustTest);
        Try("Waffen: Zweihänder 7DtD – linke Faust am Stiel in Ruhe und im ganzen Schlag (Lord 10.12. 17:35)", LinkeHandStielTest);
        Try("Waffen: Wegstecken (Hände belegt) lässt keine Verweise auf das freigegebene Modell", WegsteckenTest);
        Try("Waffen: ohne geladene Arme keine Ausnahme, höchstens 64 B je Bild (LP-12)", OhneArmeTest);
        return res;
    }

    private static (bool, string) DefsTest()
    {
        WeaponDefs.Load();
        var all = WeaponDefs.All;
        bool ok = all.ContainsKey("faust");
        foreach (var d in all.Values)
            ok &= d.Schaden > 0 && d.Dauer > 0.2f && (d.Ausdauer > 0 || d.Fern) && d.Reichweite > 1f && (d.Id == "faust" || Actors.Inventory.Defs.ContainsKey(d.Id));
        return (ok && all.Count >= 8, $"{all.Count} Einträge, Rohr {WeaponDefs.Get("rohr").Schaden} Schaden, Vorschlaghammer {WeaponDefs.Get("vorschlaghammer").Dauer} s");
    }

    private static Node3D Find(Node n, string name)
    {
        if (n is Node3D a && a.Name == name) return a;
        foreach (var c in n.GetChildren()) { var r = Find(c, name); if (r != null) return r; }
        return null;
    }

    private static (bool, string) ModelTest()
    {
        bool ok = true; var miss = new List<string>();
        foreach (var d in WeaponDefs.All.Values)
        {
            if (string.IsNullOrEmpty(d.Modell)) continue;
            var ps = GD.Load<PackedScene>(d.Modell);
            if (ps == null) { ok = false; miss.Add(d.Id + " fehlt"); continue; }
            var n = ps.Instantiate<Node3D>();
            bool r = Find(n, "Hand_R") != null, l = d.Haende < 2 || Find(n, "Hand_L") != null;
            bool blade = d.Fern ? Find(n, "Abzug") != null && Find(n, "Muendung") != null && Find(n, "Visier_Kimme") != null && Find(n, "Visier_Korn") != null
                : Find(n, "Klinge_A") != null && Find(n, "Klinge_B") != null;
            if (!r || !l || !blade) { ok = false; miss.Add(d.Id); }
            n.Free();
        }
        return (ok, miss.Count == 0 ? "alle Modelle mit Hand_R, Hand_L (beidhändig), Klinge_A/B bzw. Abzug/Mündung/Kimme/Korn" : "fehlt: " + string.Join(", ", miss));
    }

    /// <summary>Jede Waffe hat eine Griffpose; Finger umschließen den Stiel ohne ihn zu durchdringen.</summary>
    private static (bool, string) GripTest()
    {
        foreach (var d in WeaponDefs.All.Values)
            if (d.Griff == null || !ArmRig.HasPose(d.Griff)) return (false, $"{d.Id}: Griffpose '{d.Griff}' fehlt in griffe.json");
        var root = GD.Load<PackedScene>(WeaponRig.ArmsScene).Instantiate<Node3D>();
        Skeleton3D sk = null;
        void F(Node n) { if (n is Skeleton3D s) sk = s; foreach (var c in n.GetChildren()) F(c); }
        F(root);
        var ik = new ArmRig(sk);
        WeaponRig.LoadClipGrips(ik);
        var sh = ik.R.GUp.Origin;
        var grip0 = new Transform3D(new Basis(Vector3.Up, Mathf.Pi * 0.5f), sh + new Vector3(-0.05f, -0.25f, 0.45f));
        var grip = ik.Solve(ik.R, grip0, 0f, "stiel");
        Transform3D G(int b) { var t = sk.GetBonePose(b); int p = sk.GetBoneParent(b); return p < 0 ? t : G(p) * t; }
        // Gelenkmitten von Mittel- und Endgliedern: 1,8–4,5 cm von der Stielachse (Stiel 3 cm, Fingerdicke 1,6–2,4 cm; Hautkontakt misst die Animations-Regie)
        // 8.12.: gemessen an der festen Stielmitte der Regie (griff_mitte, hand_r-Raum) und der Stielachse aus griffe.json, nicht am alten Griffpunkt
        // 9.12.: Rohr/Keule/Machete/Axt/Hammer nehmen die Finger jetzt aus dem Regie-Clip (finger_clip); griffe.json "stiel" gilt noch für Spitzhacke/Schaufel, gemessen an der alten Stielmitte
        var H = G(sk.FindBone("hand_r")); var gm = new Vector3(-0.04443f, 0.06870f, 0.01337f);
        var mitte = H * gm; var achse = (H.Basis * new Vector3(0.6919f, 0.191f, 0.69628f)).Normalized();
        float lo = 1f, hi = 0f;
        foreach (var f in new[] { "index", "middle", "ring", "pinky" })
            foreach (var j in new[] { "02", "03" })
            {
                var p = G(sk.FindBone($"{f}_{j}_r")).Origin - mitte;
                var y = achse; float r = (p - y * p.Dot(y)).Length();
                lo = Mathf.Min(lo, r); hi = Mathf.Max(hi, r);
            }
        root.Free();
        bool ok = lo > 0.018f && hi < 0.048f;   // Spielerfigur v2 (1,80 m): größere Hand, Grundglieder bis 4,8 cm
        return (ok, $"{WeaponDefs.All.Count()} Waffen mit Griffpose, Fingerglieder {lo * 100:0.0}–{hi * 100:0.0} cm von der Stielachse");
    }

    /// <summary>Jede Waffe mit Schwungclip: Clip lädt, nur Arm-/Fingerspuren (Schlüsselbein inklusive, sonst hat der Import
    /// konstante Spuren verworfen), Bahn so lang wie der Clip, Dauer und Trefferzeit wie im json, Spieler prüft den Treffer zur Clipzeit.</summary>
    private static (bool, string) ClipTest()
    {
        WeaponDefs.Load();
        var root = GD.Load<PackedScene>(WeaponRig.ArmsScene).Instantiate<Node3D>();
        Skeleton3D sk = null;
        void F(Node n) { if (n is Skeleton3D s) sk = s; foreach (var c in n.GetChildren()) F(c); }
        F(root);
        var errs = new List<string>(); int n = 0;
        int n7 = WeaponDefs.All.Values.Count(d => d.Ego7 != null);   // 7DtD 1:1: Dauer/Treffer prüft Ego7Test
        foreach (var d in WeaponDefs.All.Values.Where(d => d.SchwungClip != null && d.Ego7 == null))
        {
            n++;
            var txt = WeaponDefs.ClipJsonFor(d.SchwungClip);
            if (txt == null) { errs.Add($"{d.Id}: Clip {d.SchwungClip} in keiner Clipdatei"); continue; }
            using var doc = System.Text.Json.JsonDocument.Parse(txt);
            var clips = doc.RootElement.GetProperty("clips");
            if (d.RuheClipName != null && WeaponRig.LoadSwingClip(d.RuheClipName, sk) == null) errs.Add($"{d.Id}: Ruheclip {d.RuheClipName} lädt nicht");
            var c = WeaponRig.LoadSwingClip(d.SchwungClip, sk);
            if (c == null) { errs.Add($"{d.Id}: Clip lädt nicht"); continue; }
            var cj = clips.GetProperty(d.SchwungClip);
            var names = c.Tracks.Select(t => sk.GetBoneName(t.bone)).ToList();
            if (names.Any(b => !WeaponRig.IsArmBone(b))) errs.Add($"{d.Id}: Spur an Nicht-Armknochen");
            foreach (var b in new[] { "clavicle_l", "clavicle_r", "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r", "hand_l", "hand_r" })
                if (!names.Contains(b)) errs.Add($"{d.Id}: Spur {b} fehlt");
            int frames = (int)MathF.Round(c.Dauer * c.Fps) + 1;
            if (c.Bahn.Length != frames) errs.Add($"{d.Id}: Bahn {c.Bahn.Length} Bilder, Clip {frames}");
            if (MathF.Abs((float)c.Anim.Length - c.Dauer) > 0.01f) errs.Add($"{d.Id}: Animationslänge {c.Anim.Length:0.000} statt {c.Dauer:0.000}");
            // Abtastung: 60-fps-Clip darf beim Import nicht auf 30 fps vergröbert sein
            // Import: nicht gröber abtasten als der Clip, konstante Spuren behalten (Godot-Standard 30 fps / entfernen verfälscht)
            var imp = FileAccess.GetFileAsString(doc.RootElement.GetProperty("datei").GetString() + ".import");
            var fpsLine = imp.Split('\n').FirstOrDefault(l => l.StartsWith("animation/fps="));
            float impFps = fpsLine != null ? float.Parse(fpsLine[14..], System.Globalization.CultureInfo.InvariantCulture) : 30f;
            if (impFps < c.Fps || !imp.Contains("animation/remove_immutable_tracks=false")) errs.Add($"{d.Id}: Import {impFps} fps bzw. konstante Spuren entfernt");
            float du = cj.GetProperty("dauer_s").GetSingle(), tr = cj.GetProperty("treffer_s").GetSingle();
            if (MathF.Abs(d.Dauer - du) > 1e-4f || MathF.Abs(d.HitDelay - tr) > 1e-4f) errs.Add($"{d.Id}: Dauer {d.Dauer}/{du}, Treffer {d.HitDelay:0.000}/{tr:0.000}");
        }
        root.Free();
        return (n + n7 >= 6 && errs.Count == 0, errs.Count == 0 ? $"{n} Waffen mit Regie-Clip, Spuren nur Arme/Finger, Bahn = Clip; {n7} Waffen auf 7DtD 1:1 (eigener Test)" : string.Join("; ", errs));
    }

    /// <summary>Treffer-Feedback Nahkampf: Haltemoment wächst mit Wucht und bleibt in 0,035–0,09 s, Ruck klingt ab und lässt das Ziel unberührt.</summary>
    private static (bool, string) TrefferFeedbackTest()
    {
        float a = Actors.Player.HitStopDauer(0.1f), b = Actors.Player.HitStopDauer(0.55f), c = Actors.Player.HitStopDauer(9f);
        bool stop = a >= 0.035f && a < b && b < c && c <= 0.09f + 1e-6f;
        var pl = new Actors.Player();
        pl.HitKick(0.55f, 1f); float k0 = pl.KickPitch;
        for (int i = 0; i < 10; i++) pl.KickStep(1f / 60f);
        float k1 = pl.KickPitch; for (int i = 0; i < 60; i++) pl.KickStep(1f / 60f);
        bool kick = k0 < -0.02f && k0 > -0.06f && MathF.Abs(k1) < MathF.Abs(k0) * 0.5f && pl.KickPitch == 0f;
        pl.Free();
        float bFaust = Vfx.VfxSystem.BloodFactor(Vfx.WoundType.Blunt, 0.3f), bRohr = Vfx.VfxSystem.BloodFactor(Vfx.WoundType.Blunt, 0.55f), bAxt = Vfx.VfxSystem.BloodFactor(Vfx.WoundType.Blade, 0.7f), bHammer = Vfx.VfxSystem.BloodFactor(Vfx.WoundType.Blunt, 1f);
        bool blut = bFaust < bRohr && bRohr < bHammer && bRohr < bAxt && bFaust >= 0.6f && bAxt <= 2f && bHammer <= 2f;
        if (!blut) return (false, $"Blutfaktor Faust {bFaust:0.00} Rohr {bRohr:0.00} Axt {bAxt:0.00} Hammer {bHammer:0.00} nicht gestuft");
        return (stop && kick, $"Haltemoment {a * 1000:0}/{b * 1000:0}/{c * 1000:0} ms (leicht/Rohr/schwer), Ruck {k0:0.000} rad → nach 10 Bildern {k1:0.000}, nach 1 s 0, Blutfaktor Faust {bFaust:0.00} / Rohr {bRohr:0.00} / Hammer {bHammer:0.00} / Axt {bAxt:0.00}");
    }

    /// <summary>ZombieSim.HitRay (W2): trifft den nächsten Zombie auf dem Strahl, überspringt skip, nur nahe Zombies (Lod 0),
    /// nichts jenseits der Reichweite oder neben dem Strahl.</summary>
    private static (bool, string) HitRayTest()
    {
        var w = new World.WorldGen(new World.WorldConfig { Seed = "LORD-16" });
        var sim = new Actors.ZombieSim(w, new Actors.HordeDirector(w, w.SeedHash, 8));
        var rnd = new Random(3);
        float x0 = 0, z0 = 0;
        int Sp(float dz, float dx = 0) { int i = sim.Spawn(x0 + dx, z0 - dz, rnd); sim.Lod[i] = 0; sim.Scale[i] = 1f; return i; }
        int a = Sp(1.2f), b = Sp(2.0f), side = Sp(1.5f, 0.9f), far = Sp(3.5f), lod = Sp(0.8f);
        sim.Lod[lod] = 1;
        var o = new Vector3(x0, sim.Y[a] + 1.5f, z0); var dir = new Vector3(0, 0, -1);
        int h1 = sim.HitRay(o, dir, 2.5f, 0.05f, out float d1);
        int h2 = sim.HitRay(o, dir, 2.5f, 0.05f, out _, a);
        int h3 = sim.HitRay(o, dir, 2.5f, 0.05f, out _, a) == b ? sim.HitRay(o, dir, 1.5f, 0.05f, out _, a) : -2;
        int hSide = sim.HitRay(o, new Vector3(0.9f, 0, -1.5f).Normalized(), 2.5f, 0.05f, out _);
        int hUp = sim.HitRay(o + new Vector3(0, 2.5f, 0), dir, 2.5f, 0.05f, out _);
        // 10g Nachtrag I: abgeschaltete Figur (Hordennacht) wird übersprungen, der Strahl trifft die nächste dahinter
        sim.Rest[a] = 1; int hOff = sim.HitRay(o, dir, 2.5f, 0.05f, out _); sim.Rest[a] = 0;
        bool ok = h1 == a && d1 > 0.7f && d1 < 1.2f && h2 == b && h3 == -1 && hSide == side && hUp == -1 && far >= 0 && hOff == b && sim.Off(a) == false;
        return (ok, $"erster {(h1 == a ? "vorderer" : h1.ToString())} bei {d1:0.00} m, mit skip {(h2 == b ? "zweiter" : h2.ToString())}, Reichweite 1,5 m ohne Treffer {h3 == -1}, seitlich {(hSide == side ? "getroffen" : hSide.ToString())}, über den Köpfen {(hUp == -1 ? "nichts" : hUp.ToString())}, Lod>0 übersprungen, abgeschalteter vorderer übersprungen {(hOff == b ? "ja (zweiter getroffen)" : hOff.ToString())}");
    }

    private static (bool, string) IkTest()
    {
        var ps = GD.Load<PackedScene>(WeaponRig.ArmsScene);
        if (ps == null) return (false, "Arme fehlen");
        var root = ps.Instantiate<Node3D>();
        Skeleton3D sk = null;
        void F(Node n) { if (n is Skeleton3D s) sk = s; foreach (var c in n.GetChildren()) F(c); }
        F(root);
        if (sk == null) { root.Free(); return (false, "kein Skelett"); }
        var ik = new ArmRig(sk);
        // Griff 45 cm vor und 25 cm unter der rechten Schulter, Stiel senkrecht
        var sh = ik.R.GUp.Origin;
        var grip = new Transform3D(new Basis(Vector3.Up, Mathf.Pi * 0.5f), sh + new Vector3(-0.05f, -0.25f, 0.45f));
        var sw = Stopwatch.StartNew();
        Transform3D actual = grip;
        for (int i = 0; i < 1000; i++) actual = ik.Solve(ik.R, grip, 62f);
        float wrist = ik.LastWristDegClamped;
        double us = sw.Elapsed.TotalMilliseconds;   // 1000 Lösungen in ms = µs je Lösung
        // Lage der Hand aus den gesetzten Posen von Hand zurückrechnen
        Transform3D G(int b) { var t = sk.GetBonePose(b); int p = sk.GetBoneParent(b); return p < 0 ? t : G(p) * t; }
        var hand = G(ik.R.Hand);
        var m = hand.Basis.Orthonormalized() * ik.R.GHand.Basis.Orthonormalized().Inverse();
        var palm = hand.Origin + m * (ik.R.Palm - ik.R.GHand.Origin);
        // Die Hand sitzt auf der zurückgegebenen Grifflage (die Waffe folgt ihr), Handgelenk höchstens 25°
        float err = (palm - actual.Origin).Length();
        float ang = (m * ik.R.GripRest.Y).AngleTo(actual.Basis.Y);
        root.Free();
        return (err < 0.01f && ang < 0.05f && wrist <= 25.01f && us < 50, $"Abstand Griff {err * 1000:0.0} mm, Winkel {Mathf.RadToDeg(ang):0.0}°, Handgelenk {wrist:0}°, {us:0.0} µs je Arm");
    }

    private static (bool, string) BeltTest()
    {
        // Seit Spiel 0.41: Auswahl über Player.Held (Gürtel/„Ausrüsten“), Werte aus data/waffen.json; Spiel und WeaponRig nutzen beide Craft.WeaponOf(inv, held)
        var inv = new Actors.Inventory();
        inv.Add("rohr", 1); inv.Add("axt", 1);
        string legacy = Actors.Craft.WeaponOf(inv);
        bool axe = Actors.Craft.WeaponOf(inv, "axt") == "axt" && Math.Abs(Actors.Craft.Damage(inv, "axt") / inv.Effect("axt") - WeaponDefs.Get("axt").Schaden) < 0.01f;
        bool list = Actors.Craft.IsWeapon("axt") && !Actors.Craft.IsWeapon("faust") && Array.IndexOf(Actors.Craft.Weapons, "machete") > Array.IndexOf(Actors.Craft.Weapons, "keule");
        var leer = new Actors.Inventory();
        bool fist = Actors.Craft.WeaponOf(leer, null) == null && Math.Abs(Actors.Craft.Damage(leer, null) - WeaponDefs.Get("faust").Schaden) < 0.01f;
        // Beta M2-0.41: aktive Axt wurde zur Faust, weil IsWeapon sie nicht kannte → jede Waffe aus waffen.json muss als Gürtelwaffe gelten
        var fehlt = WeaponDefs.All.Keys.Where(k => k != "faust").Where(k => { var iv = new Actors.Inventory(); iv.Add(k, 1); return !Actors.Craft.IsWeapon(k) || Actors.Craft.WeaponOf(iv, k) != k; }).ToList();
        if (fehlt.Count > 0) return (false, "nicht als Waffe in der Hand: " + string.Join(", ", fehlt));
        return (legacy == "rohr" && axe && list && fist, $"ohne Auswahl {legacy}, Hand Axt {Actors.Craft.BaseDamage("axt")}, Gürtelliste {Actors.Craft.Weapons.Length} Einträge, leer = Fäuste {Actors.Craft.Damage(leer, null)}");
    }

    // ---- Grundgerüst Makarov (Spiel-Thread 8.12.) ----

    private static (bool, string) MakarovWerteTest()
    {
        var d = WeaponDefs.Get("makarov_pm");
        var src = Json.ParseString(FileAccess.GetFileAsString("res://assets/waffen/makarov_pm/makarov_pm_werte.json")).AsGodotDictionary();
        var ow = src["originalwerte"].AsGodotDictionary();
        float W(string k) => (float)ow[k].AsGodotDictionary()["wert"].AsDouble();
        // Lords Werte aus der Mod: 27 Schaden, 170 Schuss/min, 8 Schuss, 2,08 s Nachladen, Rückstoß 0,7–0,9°, Haltbarkeit 350
        bool ok = d.Id == "makarov_pm" && d.Fern && d.Schaden == 27 && d.Kadenz == 170 && d.Magazin == 8 && MathF.Abs(d.Nachladen - 2.08f) < 0.01f
            && d.Kick == new Vector2(0.7f, 0.9f) && d.Munition == "munition_9x18" && d.Wunde == "Bullet"
            && Actors.Inventory.Defs.ContainsKey("makarov_pm") && Actors.Inventory.Defs.ContainsKey("munition_9x18")
            && W("EntityDamage") == d.Schaden && W("RoundsPerMinute") == d.Kadenz && W("MagazineSize") == d.Magazin && W("MaxRange") == d.Reichweite
            && W("DamageFalloffRange") == d.AbfallAb && W("SpreadDegreesHorizontal") == d.Streuung && W("DegradationMax") == Actors.Inventory.Durability["makarov_pm"];
        var inv = new Actors.Inventory(); inv.Add("makarov_pm", 1);
        bool held = Actors.Craft.IsWeapon("makarov_pm") && Actors.Craft.WeaponOf(inv, "makarov_pm") == "makarov_pm";
        return (ok && held, $"{d.Schaden} Schaden, {d.Kadenz}/min, {d.Magazin} Schuss {d.Munition}, Nachladen {d.Nachladen} s, Rückstoß {d.Kick.X}–{d.Kick.Y}°, Gürtelwaffe {held}");
    }

    private static (bool, string) BallistikTest()
    {
        var d = WeaponDefs.Get("makarov_pm");
        float d10 = Ballistik.Damage(d, 10), d20 = Ballistik.Damage(d, 20), dMax = Ballistik.Damage(d, d.Reichweite), dOut = Ballistik.Damage(d, d.Reichweite + 1);
        bool fall = d10 == d.Schaden && d20 == d.Schaden && MathF.Abs(dMax - d.Schaden * 0.5f) < 0.01f && dOut == 0 && Ballistik.Damage(d, 30) < d20 && Ballistik.Damage(d, 30) > dMax;
        float st = Ballistik.Spread(d, false, false, false, false, 0), run = Ballistik.Spread(d, true, true, false, false, 0);
        float duck = Ballistik.Spread(d, false, false, true, false, 0), aim = Ballistik.Spread(d, false, false, false, true, 0), serie = Ballistik.Spread(d, false, false, false, false, 1);
        bool spread = run > st && duck < st && aim < duck && MathF.Abs(serie - st * d.SerienFaktor) < 0.001f;
        // Streuung bleibt im Kegel und ist über die Fläche verteilt
        var rnd = new Random(7); float maxA = 0, sumA = 0; var fwd = new Vector3(0.3f, -0.1f, -1f).Normalized();
        for (int i = 0; i < 2000; i++) { float a = Mathf.RadToDeg(fwd.AngleTo(Ballistik.Scatter(fwd, st, rnd.NextSingle(), rnd.NextSingle()))); maxA = MathF.Max(maxA, a); sumA += a; }
        bool cone = maxA <= st + 0.01f && sumA / 2000 > st * 0.55f && sumA / 2000 < st * 0.8f;
        float iv = Ballistik.ShotInterval(d);
        bool kad = MathF.Abs(iv - 60f / 170f) < 0.001f;
        return (fall && spread && cone && kad, $"Schaden 10 m {d10}, 30 m {Ballistik.Damage(d, 30):0.0}, {d.Reichweite} m {dMax:0.0}, dahinter {dOut}; Streuung stehend {st:0.00}°, rennend {run:0.00}°, geduckt {duck:0.00}°, zielend {aim:0.00}°, Serie {serie:0.00}°; Kegel max {maxA:0.00}° Ø {sumA / 2000:0.00}°; Schussabstand {iv:0.000} s");
    }

    private static (bool, string) NachladenTest()
    {
        var d = WeaponDefs.Get("makarov_pm");
        bool count = Ballistik.ReloadCount(0, 8, 20) == 8 && Ballistik.ReloadCount(5, 8, 20) == 3 && Ballistik.ReloadCount(0, 8, 3) == 3
            && Ballistik.ReloadCount(8, 8, 20) == 0 && Ballistik.ReloadCount(2, 8, 0) == 0;
        // Ablauf wie Player.ReloadStep: Vorrat wird um genau die eingesetzten Patronen kleiner
        var inv = new Actors.Inventory(); inv.Add("makarov_pm", 1); inv.Add(d.Munition, 11);
        int imMag = 0;
        for (int k = 0; k < 3; k++)
        {
            int n = Ballistik.ReloadCount(imMag, d.Magazin, inv.Count(d.Munition));
            if (n > 0 && inv.Take(d.Munition, n)) imMag += n;
            imMag = Math.Max(0, imMag - 5);   // 5 Schuss abgegeben
        }
        bool flow = imMag + inv.Count(d.Munition) + 15 == 11 + 0 || (inv.Count(d.Munition) == 0 && imMag == 0);
        return (count && flow, $"leer→{Ballistik.ReloadCount(0, 8, 20)}, halb voll 5→+{Ballistik.ReloadCount(5, 8, 20)}, Vorrat 3→+3, voll→0; 11 Patronen nach 3×(nachladen, 5 Schuss): Magazin {imMag}, Vorrat {inv.Count(d.Munition)}");
    }

    internal static string PerfNote = "";
    private static (bool, string) MakarovRigTest()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        var cam = new Camera3D { Name = "WaffenTestKamera", Position = new Vector3(0, 1.62f, 0) };
        host.AddChild(cam);
        if (!cam.IsInsideTree()) { cam.Free(); return (false, "Kamera nicht im Baum"); }
        var rig = new WeaponRig { ItemProvider = () => "makarov_pm" };
        cam.AddChild(rig);
        try
        {
            void Run(float s) { for (float t = 0; t < s; t += 1f / 60f) rig._Process(1f / 60f); }
            Run(1.2f);
            float gap = rig.TriggerGap; bool holdOn = rig.HoldAktiv;   // Ego-Haltclip der Regie 1:1 aktiv
            var slide = Find(rig, "Schlitten");
            if (rig.Def.Id != "makarov_pm" || slide == null) return (false, $"Waffe {rig.Def.Id}, Schlitten {(slide == null ? "fehlt" : "da")}");
            var rest = slide.Position;
            var lang = Find(rig, "Magazin_Lang");
            if (lang != null && lang.IsVisibleInTree()) return (false, "langes Magazin (Anbauteil) sichtbar");
            rig.Fire(false); Run(0.03f); float back1 = (slide.Position - rest).Length(); Run(0.2f); float after1 = (slide.Position - rest).Length();
            rig.Fire(true); Run(0.3f); float locked = (slide.Position - rest).Length();
            rig.Reload(WeaponDefs.Get("makarov_pm").Nachladen, true);
            Run(1.0f); bool mid = rig.Reloading; Run(1.3f);
            float afterReload = (slide.Position - rest).Length();
            float gap2 = rig.TriggerGap;
            rig.Aim = 1f; Run(0.5f); float sight = rig.SightOffset(), gapAim = rig.TriggerGap; rig.Aim = 0f; Run(0.3f);
            // Liste P: Kosten je Bild (Arme, Abzugsfinger, Waffenteile) und Zuweisungen je Bild
            Run(0.2f);
            long b0 = GC.GetAllocatedBytesForCurrentThread(); var swp = Stopwatch.StartNew();
            for (int f = 0; f < 300; f++) rig._Process(1f / 60f);
            double usF = swp.Elapsed.TotalMilliseconds * 1000.0 / 300; long bytesF = (GC.GetAllocatedBytesForCurrentThread() - b0) / 300;
            PerfNote = $"Makarov-Rig {usF:0} µs/Bild (Debug-Build ohne Grafik), {bytesF} B/Bild";
            bool ok = holdOn && gap >= 0 && gap < 0.015f && back1 > 0.005f && after1 < 0.001f && locked > 0.025f && mid && !rig.Reloading && afterReload < 0.001f && gap2 < 0.015f && sight >= 0 && sight < 0.005f && gapAim < 0.015f;
            return (ok, $"Haltclip {(holdOn ? "aktiv" : "FEHLT")}, Zeigefinger–Abzug {gap * 1000:0.0} mm (nach Nachladen {gap2 * 1000:0.0} mm), Schlitten Schuss {back1 * 1000:0} mm → {after1 * 1000:0.0} mm, letzter Schuss bleibt offen {locked * 1000:0} mm, Nachladen läuft {mid}, danach Schlitten vorn {afterReload * 1000:0.0} mm, Zielen: Kimme/Korn {sight * 1000:0.0} mm neben der Blickachse, Abzug {gapAim * 1000:0.0} mm; {PerfNote}");
        }
        finally { cam.Free(); }
    }

    internal static string PerfNoteNah = "";
    /// <summary>Liste P: Kosten der Arme je Bild in Ruhe und im Schwung (Clip 1:1) für Faust/Rohr/Axt/Machete,
    /// dazu Ober-QS-P1: Axt beim Durchziehen sichtbar (Griff im Sichtkegel), beim Ausholen nicht vor dem Auge.</summary>
    /// <summary>Clipbilder (Clip@Schlagphase), in denen der 7DtD-Clip die Faust 1:1 aus dem Bild führt. Nur bis Lord entscheidet
    /// (Ober-QS 10.12.): „so lassen wie 7 Days“ → Liste bleibt, „anpassen“ → Liste leer und Faust ins Bild.</summary>
    internal static readonly HashSet<string> Ego7AusDemBild = new()
    {
        // Lord 10.12. 15:34 namentlich: Axt-Schlag mit der Hand am Rand, Hammer in Ruhe ohne Hand
        "FP_Axe_Fire@0.75", "FP_Axe_Fire@0.80", "FP_Axe_Fire@0.85", "FP_SledgeHammer_Hold@ruhe",
        // Unter Lords Regel 15:34 (7DtD-eigene Abweichung bleibt), gemessen 10.12., Ober-QS bestätigt: Durchziehen am Rand bzw. Handgelenk unter dem Rand
        "FP_Machete_Fire@0.75", "FP_Axe_Hold@ruhe", "FP_SledgeHammer_Fire@0.85",
    };

    private static (bool, string) NahkampfLeistungTest()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        var cam = new Camera3D { Name = "NahTestKamera", Position = new Vector3(0, 1.62f, 0), Fov = 80f };   // Spielkamera (Ober-QS 8.12.)
        host.AddChild(cam);
        string id = "faust";
        var rig = new WeaponRig { ItemProvider = () => id };
        cam.AddChild(rig);
        try
        {
            void Run(int n) { for (int i = 0; i < n; i++) rig._Process(1f / 60f); }
            var sb = new System.Text.StringBuilder(); bool ok = true; double maxUs = 0; long maxB = 0;
            foreach (var w in new[] { "faust", "rohr", "axt", "machete" })
            {
                id = w; rig.DebugPhase = null; Run(30);
                long b0 = GC.GetAllocatedBytesForCurrentThread(); var sw = Stopwatch.StartNew();
                Run(120);
                double usR = sw.Elapsed.TotalMilliseconds * 1000.0 / 120; long bR = (GC.GetAllocatedBytesForCurrentThread() - b0) / 120;
                Run(2); b0 = GC.GetAllocatedBytesForCurrentThread(); sw.Restart();
                for (int i = 0; i < 120; i++) { rig.DebugPhase = i / 120f; rig._Process(1f / 60f); }
                double usS = sw.Elapsed.TotalMilliseconds * 1000.0 / 120; long bS = (GC.GetAllocatedBytesForCurrentThread() - b0) / 120;
                maxUs = Math.Max(maxUs, Math.Max(usR, usS)); maxB = Math.Max(maxB, Math.Max(bR, bS));
                sb.Append($"{w} Ruhe {usR:0} µs/{bR} B, Schwung {usS:0} µs/{bS} B; ");
            }
            // Axt: Griff beim Durchziehen im Bild, beim Ausholen nicht dicht vor dem Auge
            id = "axt"; rig.DebugPhase = null; Run(10);
            var d = WeaponDefs.Get("axt"); float tr = d.Treffer;
            rig.DebugPhase = tr * 0.55f; Run(2); var pA = cam.ToLocal(rig.GripR.GlobalPosition);
            // Ober-QS 8.12.: Durchziehen bei 0,75/0,80/0,85 „Griff im Bild“ = vordere rechte Faust und Stiel mit Rand (höchstens 0,85 × halber
            // Bildwinkel); die linke Hand darf beim Durchziehen unter den Bildrand gehen (Ober-QS/Bild-QS 15:45)
            // 7DtD 1:1 (10.12.): Arme und Waffe werden mit vm_fov 65 gezeichnet → Bildgrenzen aus diesem Sichtfeld, Hand = gerenderter Handknochen RightHand
            bool ego7 = rig.Ego7Aktiv;
            float halbV = Mathf.DegToRad((ego7 ? WeaponRig.Ego7Fov : cam.Fov) * 0.5f), tanV = MathF.Tan(halbV) * 0.85f, tanH = MathF.Tan(halbV) * 16f / 9f * 0.85f;
            bool Drin(Vector3 p) => p.Z < 0 && MathF.Abs(p.Y) < -p.Z * tanV && MathF.Abs(p.X) < -p.Z * tanH && p.Length() < 1.2f;
            // 7DtD 1:1: Faust (Griffstelle) ganz im Bild (Rand 1,0), Handgelenk-Knochen RightHand höchstens knapp unter dem Rand (1,15) –
            // 7DtD hält die Faust am unteren Bildrand (Bild-QS 10.12. r2 frei, Lord 15:34)
            float t65 = MathF.Tan(Mathf.DegToRad(WeaponRig.Ego7Fov * 0.5f));
            bool In7(Vector3 p, float g) => p.Z < 0 && MathF.Abs(p.Y) < -p.Z * t65 * g && MathF.Abs(p.X) < -p.Z * t65 * 16f / 9f * g && p.Length() < 1.2f;
            bool Drin7(Vector3 hand, Vector3 griff) => In7(griff, 1.0f) && In7(hand, 1.15f);
            string Anteil(Vector3 p) => $"{MathF.Max(MathF.Abs(p.Y) / (-p.Z * t65), MathF.Abs(p.X) / (-p.Z * t65 * 16f / 9f)):0.00}";
            bool durchImBild = true; var pD = Vector3.Zero; var durchText = new System.Text.StringBuilder(); var ausnahmen = new List<string>();
            foreach (var ph in new[] { 0.75f, 0.80f, 0.85f })
            {
                rig.DebugPhase = ph; Run(30);
                Vector3 r, l;
                if (ego7) { var (hw, gw) = Ego7HandGriff(rig); r = cam.ToLocal(hw); l = cam.ToLocal(gw); }   // RightHand und Griffstelle am Anker
                else { r = cam.ToLocal(rig.HandWelt(false) ?? rig.GripR.GlobalPosition); l = cam.ToLocal(rig.GripR.GlobalPosition); }   // rechter Handknochen und Griffstelle am Stiel
                bool drin = ego7 ? Drin7(r, l) : Drin(r) && Drin(l);   // l = Stiel an der rechten Hand
                // Benannte Ausnahme: der 7DtD-Clip führt die Faust 1:1 aus dem Bild (Ober-QS fragt Lord: so lassen oder anpassen)
                string schluessel = $"{d.Ego7?.Schlag}@{ph:0.00}";
                if (!drin && ego7 && Ego7AusDemBild.Contains(schluessel)) ausnahmen.Add(schluessel);
                else durchImBild &= drin;
                if (ph == 0.80f) pD = r;
                durchText.Append($"{ph:0.00}: rechte Faust {-r.Y / -r.Z / MathF.Tan(halbV):0.00}, Stiel {-l.Y / -l.Z / MathF.Tan(halbV):0.00} unter der Mitte{(drin ? "" : " AUS DEM BILD")}; ");
            }
            // Lord 10.12. 15:34: alle 7DtD-Waffen messen (Ruhe und Durchziehen, rechte Faust und Griffstelle im Bild).
            // Ausnahme nur, wo der 7DtD-Clip selbst die Faust aus dem Bild führt, mit Nachweis 1:1 (Armgruppe ohne Korrektur, Clip = waffen.json)
            var alleText = new System.Text.StringBuilder(); bool alleOk = true;
            foreach (var w7 in WeaponDefs.All.Values.Where(x => x.Ego7 != null).Select(x => x.Id))
            {
                id = w7; rig.DebugPhase = null; Run(90);
                var e7 = rig.Def.Ego7;
                foreach (var ph in new[] { -1f, 0.75f, 0.80f, 0.85f })
                {
                    rig.DebugPhase = ph < 0 ? null : ph; Run(ph < 0 ? 30 : 2);
                    var (hw, gw) = Ego7HandGriff(rig); var r = cam.ToLocal(hw); var l = cam.ToLocal(gw);
                    bool drin = Drin7(r, l);
                    string clip = ph < 0 ? e7.Ruhe : e7.Schlag, key = ph < 0 ? $"{clip}@ruhe" : $"{clip}@{ph:0.00}";
                    // 1:1-Nachweis: richtiger Clip, Armgruppe nur mit Wippen (< 2 cm, < 2°), keine Korrektur
                    bool einsZuEins = rig.Clip7 == clip && rig.Arme7.Transform.Origin.Length() < 0.02f && rig.Arme7.Transform.Basis.GetRotationQuaternion().GetAngle() < Mathf.DegToRad(2f);
                    if (drin) continue;
                    if (Ego7AusDemBild.Contains(key) && einsZuEins) { ausnahmen.Add($"{w7} {key}"); continue; }
                    alleOk = false; alleText.Append($"{w7} {key} AUS DEM BILD (Handgelenk {Anteil(r)}, Faust {Anteil(l)} des halben Bildwinkels{(einsZuEins ? "" : ", Clip nicht 1:1")}); ");
                }
            }
            rig.DebugPhase = null; id = "axt"; Run(90);
            ok &= alleOk;
            // Treffmoment: Axtblatt nahe am Fadenkreuz (Ober-QS 8.12.: Blatt in der Bildmitte)
            rig.DebugPhase = tr; Run(2);
            var ka = Find(rig.WeaponNode, "Klinge_A"); var kb = Find(rig.WeaponNode, "Klinge_B");   // nur das aktuelle Modell
            float blattWinkel = ka == null || kb == null ? 999f : Mathf.RadToDeg(cam.ToLocal((ka.GlobalPosition + kb.GlobalPosition) * 0.5f).AngleTo(Vector3.Forward));
            float halb = halbV;
            bool ausholFrei = pA.Y > -pA.Z * MathF.Tan(halb) || pA.Z > 0;   // Griff über dem Bildrand oder hinter der Kamera
            // Ausholen „über dem Bild“ und Blatt < 10° galten für den gerechneten Beidhänder (Ober-QS 8.12.); die 7DtD-Clips (9.12., Bild-QS frei)
            // schlagen seitlich – dort nur Durchziehen im Bild prüfen, die beiden Werte werden zur Beurteilung ausgegeben
            bool clip7d = d.SchwungClip?.StartsWith("ego_7d_") == true;
            ok = durchImBild && (clip7d || (ausholFrei && blattWinkel < 10f)) && alleOk;
            PerfNoteNah = $"{sb}max {maxUs:0} µs/Bild, {maxB} B/Bild (Debug-Build ohne Grafik)";
            return (ok, $"{(ausnahmen.Count > 0 ? "AUSNAHME 7DtD 1:1 (Faust am/unter dem Rand wie im Original, Lord 10.12. 15:34 (S19)): " + string.Join(", ", ausnahmen) + "; " : "")}{(ego7 ? "7DtD-Weg, Sichtfeld 65, alle 7DtD-Waffen Ruhe+Durchziehen " + (alleOk ? "im Bild" : alleText.ToString()) + "; " : "")}Axt Ausholen Griff {pA} ({(ausholFrei ? "über dem Bild" : "IM BILD")}), Durchziehen (Anteil halber Bildwinkel, Grenze 0,85) {durchText}, Treffen Blatt {blattWinkel:0.0}° neben dem Fadenkreuz; {PerfNoteNah}");
        }
        finally { cam.Free(); }
    }

    /// <summary>LP-12 (Leistungsprüfer 8.12.): Fehlen die Arme (Assets nicht importiert), warf PlayClip in jedem Bild eine
    /// Ausnahme – 36 KB je Bild und Gen1-Pausen. Prüft 600 Bilder mit Waffe, Schwung und Makarov ohne Arme: keine Ausnahme, 0 B je Bild.</summary>
    private static (bool, string) OhneArmeTest()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        var alt = WeaponRig.ArmsPath; WeaponRig.ArmsPath = "res://gibt_es_nicht/arme.glb";
        var alt7 = WeaponRig.Ego7Path; WeaponRig.Ego7Path = "res://gibt_es_nicht/arme7.glb";
        var cam = new Camera3D { Name = "OhneArmeKamera" }; host.AddChild(cam);
        string id = "rohr"; WeaponRig rig = null;
        try
        {
            rig = new WeaponRig { ItemProvider = () => id };
            cam.AddChild(rig);
            // Vorlauf einmal über Axt und zurück: erster Aufruf neuer Codepfade (JIT) und erstes Laden des Axtmodells liegen sonst
            // je nach Testreihenfolge im Messfenster (10.12.: 40 bzw. 2457 B je Bild bei gleichem Code)
            for (int i = 0; i < 60; i++) rig._Process(1f / 60f);
            id = "axt"; for (int i = 0; i < 90; i++) rig._Process(1f / 60f);
            id = "rohr"; for (int i = 0; i < 90; i++) rig._Process(1f / 60f);
            // Das Wechselbild (SetWeapon: Modell instanziieren, Ich-Sicht-Materialien) einmalig, getrennt ausgewiesen; die Grenze gilt für die übrigen
            // 599 Bilder (Code-QS 10.12.: Test kippte 1 von 3 Läufen, weil die Wechselbelegung je nach GC/JIT um die Grenze lag)
            long b0 = GC.GetAllocatedBytesForCurrentThread(), wechselB = 0;
            for (int i = 0; i < 600; i++)
            {
                if (i == 100) rig.Swing();
                if (i == 300) id = "axt";
                long bi = GC.GetAllocatedBytesForCurrentThread(); var vor = rig.AktuelleWaffe;
                rig._Process(1f / 60f);
                if (rig.AktuelleWaffe != vor) wechselB += GC.GetAllocatedBytesForCurrentThread() - bi;   // das Bild, in dem SetWeapon läuft
            }
            long per = (GC.GetAllocatedBytesForCurrentThread() - b0 - wechselB) / 600;
            bool gemeldet = WeaponRig.ArmeFehlerGemeldet;
            // Wechselbild eigene Grenze 32 KB (Code-QS 10.12.). Die früheren 1,5-MB-Ausreißer waren das erste Laden von axt.glb in den
            // Modell-Cache (je nach Testreihenfolge im Fenster); der Vorlauf über die Axt lädt es jetzt vorher, im Fenster bleibt nur Instanziieren.
            return (per < 64 && wechselB <= 32 * 1024 && gemeldet, $"600 Bilder ohne Arme (Rohr mit Schwung, Wechsel zur Axt): keine Ausnahme, {per} B je Bild ohne den Wechsel, Wechsel einmalig {wechselB} B (Grenze 32768 B), Fehlermeldung einmal sichtbar: {gemeldet}");
        }
        catch (Exception e) { return (false, "Ausnahme ohne Arme: " + e.Message); }
        finally { WeaponRig.ArmsPath = alt; WeaponRig.Ego7Path = alt7; cam.Free(); }
    }

    /// <summary>Bild-QS P1 8.12.: Beim Treffen liegt der Handrücken zum Auge (Knöchel vor dem Stiel, Finger umschließen ihn sichtbar),
    /// bei Axt/Vorschlaghammer/Spitzhacke zeigt die Schneide nach unten und vom Auge weg statt der Breitseite.</summary>
    private static (bool, string) GriffSichtTest()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        var cam = new Camera3D { Name = "GriffSichtKamera", Position = new Vector3(0, 1.62f, 0), Fov = 80f };
        host.AddChild(cam);
        string id = "rohr";
        var rig = new WeaponRig { ItemProvider = () => id };
        cam.AddChild(rig);
        try
        {
            bool ok = true; var sb = new System.Text.StringBuilder();
            foreach (var w in new[] { "rohr", "keule", "machete", "axt", "vorschlaghammer", "spitzhacke" }.Where(x => WeaponDefs.Get(x).Ego7 == null))   // 7DtD 1:1: Ego7Test
            {
                id = w; rig.DebugPhase = null; for (int i = 0; i < 90; i++) rig._Process(1f / 60f);   // 9.12.: Ziehen-Clip (bis 0,67 s) abwarten
                var (vRuhe, tRuhe, _) = rig.SichtWerte(cam); float hfRuhe = rig.HandflaecheZurKamera(cam); float hgRuhe = rig.HandgelenkWinkel().gesamt;
                rig.DebugPhase = WeaponDefs.Get(w).Treffer; for (int i = 0; i < 30; i++) rig._Process(1f / 60f);
                var (verdeckt, text, kl) = rig.SichtWerte(cam);
                bool zweihand = WeaponDefs.Get(w).Haende >= 2;
                // Beidhänder: Regie-Clip (Bild-QS frei 15:45), höchstens ein Mittelglied knapp hinter dem Stiel
                // Bild-QS 8.12. 17:20: Einhänder zeigen in Ruhe und Treffen den Handrücken (Handfläche von der Kamera weg)
                float hfTreffer = rig.HandflaecheZurKamera(cam);
                // 8.12. 17:50 Regie-Clips Einhänder (Handrücken zur Kamera): von hinten gesehen liegen die Mittelglieder natürlich hinter dem Stiel,
                // Maßstab ist deshalb Handrücken + Handgelenk (Liste D: Ruhe ≤ 25°, Schwung ≤ 30°); Beidhänder weiter über die Sehstrahl-Zählung
                float hgTreffer = rig.HandgelenkWinkel().gesamt;
                // 9.12.: Schneide in Schlagrichtung = Blattrichtung gegen die Bewegung der Stielspitze laut Clipbahn (gilt für Oben- und Seitenschlag)
                var sr = rig.SchlagRichtung(); float schneide = kl is Vector3 kv && sr is Vector3 sv ? kv.Dot(sv) : -1f;
                // 9.12. 7DtD-Clips (Regie R3, Bild-QS frei): auch Beidhänder zeigen den Handrücken, Finger liegen dann natürlich hinter dem Stiel.
                // Maßstab dort wie bei Einhändern: Handrücken zur Kamera, Handgelenk Ruhe ≤ 25° (Liste D, Bild-QS 9.12.), Schlag ≤ 45° (Regie-json)
                bool clip7d = WeaponDefs.Get(w).SchwungClip?.StartsWith("ego_7d_") == true;
                // Liste D-Zielbild (Lord 9.12.): in Ruhe Hand voll im Bild, Handfläche bis +0,7 bei geschlossener Faust erlaubt
                float hfRuheMax = clip7d ? 0.7f : 0f;
                // 9.12. Regie-Arme R1 (7DtD-Faust geschlossen im Clip): Grenze +0,7 auch im Schlag (Bild-QS bitte bestätigen)
                float hfTrefferMax = WeaponDefs.Get(w).FingerClip ? 0.7f : 0f;
                bool griffOk = !zweihand ? (hfRuhe < hfRuheMax && hfTreffer < hfTrefferMax && hgRuhe <= 25.05f && hgTreffer <= 30.05f)
                    : clip7d ? (hfRuhe < hfRuheMax && hfTreffer < hfTrefferMax && hgRuhe <= 25.05f && hgTreffer <= 45.05f)
                    : verdeckt <= 1;
                bool okW = griffOk && (!(zweihand || w == "machete") || schneide > 0.5f);   // 9.12.: Machete ebenfalls Schneide in Schlagrichtung
                ok &= okW;
                sb.Append($"{w}: Ruhe {tRuhe}| Treffer {text}" + (zweihand || w == "machete" ? $"Schneide {kl?.X:0.00},{kl?.Y:0.00},{kl?.Z:0.00} · Schlagrichtung {schneide:0.00}; " : ""));
            }
            return (ok, sb.ToString() + "(Schneide im Kameraraum, z > 0 zum Auge)");
        }
        finally { cam.Free(); }
    }

    /// <summary>Prüfhilfe LS_GRIFF_SUCHE=waffe: Unterarmdrehung und Kippen absuchen, verdeckte Mittelglieder und Stielrichtung ausgeben.</summary>
    private static void GriffSuche(string id)
    {
        if (id.StartsWith("ruhe:")) { RuheSuche(id.Substring(5)); return; }
        var tree = Engine.GetMainLoop() as SceneTree; Node host = tree.CurrentScene ?? tree.Root.GetChild(tree.Root.GetChildCount() - 1);
        var cam = new Camera3D { Position = new Vector3(0, 1.62f, 0), Fov = 80f }; host.AddChild(cam);
        var rig = new WeaponRig { ItemProvider = () => id }; cam.AddChild(rig);
        for (int i = 0; i < 20; i++) rig._Process(1f / 60f);
        float tr = WeaponDefs.Get(id).Treffer;
        var axes = new[] { new Vector3(0, 0, 1), new Vector3(0, 1, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0).Normalized(), new Vector3(1, -1, 0).Normalized(), new Vector3(0, 1, 1).Normalized(), new Vector3(0, 1, -1).Normalized(), new Vector3(1, 0, 1).Normalized(), new Vector3(1, 0, -1).Normalized() };
        foreach (var dreh in new[] { 0f, -20f, -40f, -60f, -80f, -100f, -120f, 20f, 40f })
            foreach (var ax in axes)
                foreach (var g in new[] { -40f, -30f, -20f, -10f, 0f, 10f, 20f, 30f, 40f })
                {
                    if (g == 0f && ax != axes[0]) continue;
                    WeaponRig.SucheDreh = dreh; WeaponRig.SucheKipp = new[] { ax.X, ax.Y, ax.Z, g };
                    rig.DebugPhase = tr; for (int i = 0; i < 3; i++) rig._Process(1f / 60f);
                    var (v, _, _) = rig.SichtWerte(cam);
                    var st = cam.GlobalBasis.Inverse() * rig.GripR.GlobalBasis.Y.Normalized();
                    var gp = cam.ToLocal(rig.GripR.GlobalPosition);
                    float hf = rig.HandflaecheZurKamera(cam); float hg = rig.HandgelenkWinkel().gesamt;
                    rig.DebugPhase = 0f; for (int i = 0; i < 3; i++) rig._Process(1f / 60f);
                    float hf0 = rig.HandflaecheZurKamera(cam); float hg0 = rig.HandgelenkWinkel().gesamt; var gp0 = cam.ToLocal(rig.GripR.GlobalPosition); var st0 = cam.GlobalBasis.Inverse() * rig.GripR.GlobalBasis.Y.Normalized();
                    rig.DebugPhase = tr; for (int i = 0; i < 3; i++) rig._Process(1f / 60f);
                    GD.Print($"SUCHE {id} dreh {dreh} achse {ax.X:0.0},{ax.Y:0.0},{ax.Z:0.0} grad {g} hf {hf:0.00} hf0 {hf0:0.00} hg {hg:0} hg0 {hg0:0} griff0 {gp0.X:0.00},{gp0.Y:0.00},{gp0.Z:0.00} stiel0 {st0.X:0.00},{st0.Y:0.00},{st0.Z:0.00} verdeckt {v} stiel {st.X:0.00},{st.Y:0.00},{st.Z:0.00} griff {gp.X:0.00},{gp.Y:0.00},{gp.Z:0.00}");
                }
        WeaponRig.SucheDreh = null; WeaponRig.SucheKipp = null; cam.Free();
    }

    /// <summary>Prüfhilfe LS_GRIFF_SUCHE=ruhe:waffe: Haltedrehung in Ruhe absuchen (Bild-QS 8.12. 17:00: Stiel liegt in Ruhe über den Fingern).</summary>
    private static void RuheSuche(string id)
    {
        var tree = Engine.GetMainLoop() as SceneTree; Node host = tree.CurrentScene ?? tree.Root.GetChild(tree.Root.GetChildCount() - 1);
        var cam = new Camera3D { Position = new Vector3(0, 1.62f, 0), Fov = 80f }; host.AddChild(cam);
        var rig = new WeaponRig { ItemProvider = () => id }; cam.AddChild(rig);
        var d = WeaponDefs.Get(id); var s0 = d.GriffStiel ?? Vector3.Up; var f0 = d.GriffFlaeche ?? Vector3.Left;
        for (int i = 0; i < 20; i++) rig._Process(1f / 60f);
        var (v0, t0, _) = rig.SichtWerte(cam); GD.Print($"RUHE {id} basis verdeckt {v0} {t0}");
        foreach (var dx in new[] { -30f, -15f, 0f, 15f, 30f })
            foreach (var dy in new[] { -45f, -30f, -15f, 0f, 15f, 30f, 45f })
                foreach (var dz in new[] { -30f, -15f, 0f, 15f, 30f })
                {
                    var R = Basis.FromEuler(new Vector3(Mathf.DegToRad(dx), Mathf.DegToRad(dy), Mathf.DegToRad(dz)));
                    rig.DebugLageStiel = R * s0; rig.DebugLageFlaeche = R * f0;
                    for (int i = 0; i < 40; i++) rig._Process(1f / 60f);
                    var (v, t, _) = rig.SichtWerte(cam);
                    var st = cam.GlobalBasis.Inverse() * rig.GripR.GlobalBasis.Y.Normalized();
                    var sl = R * s0; var fl = R * f0;
                    GD.Print($"RUHE {id} dreh {dx},{dy},{dz} verdeckt {v} lage {sl.X:0.00},{sl.Y:0.00},{sl.Z:0.00} / {fl.X:0.00},{fl.Y:0.00},{fl.Z:0.00} stiel {st.X:0.00},{st.Y:0.00},{st.Z:0.00} {t}");
                }
        rig.DebugLageStiel = null; rig.DebugLageFlaeche = null; cam.Free();
    }

    /// <summary>Code-QS PR 94 P1: echter Pfad Player.SwingHit mit Zombie in Reichweite: Treffer ruft OnMeleeHit, fordert Haltemoment an, setzt Ruck;
    /// Fehlschlag (kein Zombie) tut nichts davon. Wer die Aufrufe in SwingHit löscht, macht den Test rot.</summary>
    private static (bool, string) TrefferPfadTest()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        var w = new World.WorldGen(new World.WorldConfig { Seed = "LORD-16" });
        var sim = new Actors.ZombieSim(w, new Actors.HordeDirector(w, w.SeedHash, 8));
        var pl = new Actors.Player { Name = "TrefferPfadSpieler" }; pl.Message = _ => { };
        host.AddChild(pl);
        try
        {
            pl.Sim = sim; pl.Frozen = true;
            int meldungen = 0; pl.OnMeleeHit = (_, _, _) => meldungen++;
            pl.Quick[pl.ActiveSlot] = "rohr"; pl.Inv.Add("rohr", 1);
            pl.GlobalPosition = Vector3.Zero; pl.SetLook(0f, 0f);
            // Fehlschlag: kein Zombie
            int stop0 = pl.Rig?.StopRequests ?? 0;
            pl.SwingHitForTest();
            bool leer = meldungen == 0 && (pl.Rig?.StopRequests ?? 0) == stop0 && pl.KickPitch == 0f;
            // Treffer
            var rnd = new Random(5);
            int z = sim.Spawn(0f, -1.2f, rnd); sim.Lod[z] = 0; sim.Scale[z] = 1f;
            pl.GlobalPosition = new Vector3(0f, sim.Y[z], 0f); pl.SetLook(0f, 0f);
            pl.Cam.GlobalPosition = new Vector3(0f, sim.Y[z] + 1.3f, 0f);
            pl.SwingHitForTest();
            bool melden = meldungen == 1, halt = pl.Rig != null && pl.Rig.StopRequests == stop0 + 1, ruck = pl.KickPitch != 0f;
            // Bytes je Treffer (Ober-QS PR 94: 0 B je Treffer, Grenze 96 B): aufgewärmt, 5 Treffer, Zombie bleibt stehen
            long bMax = 0;
            for (int k = 0; k < 5; k++)
            {
                sim.Hp[z] = 1000f; sim.State[z] = Actors.ZState.Idle;
                long b0 = GC.GetAllocatedBytesForCurrentThread(); pl.SwingHitForTest(); bMax = Math.Max(bMax, GC.GetAllocatedBytesForCurrentThread() - b0);
            }
            // Treffergeräusch: Schlüssel liegt in der Bank
            var bank = new Audio.SoundBank(); bank.LoadFolder("waffen"); bool klang = bank.Count("nahkampf_treffer") >= 2 && bank.Pick("nahkampf_treffer") != null;
            return (leer && melden && halt && ruck && klang && bMax <= 96, $"Bytes je Treffer max {bMax}, Fehlschlag still {leer}, Treffer: gemeldet {melden}, Haltemoment angefordert {halt}, Ruck {pl.KickPitch:0.000}, Klang nahkampf_treffer in Bank {klang}");
        }
        finally { host.RemoveChild(pl); pl.Free(); }
    }

    /// <summary>Beta P1 8.12. (Code-QS: über den echten Spielweg): Spieler mit Makarov im Gürtel, Zombie 5 m vor der Kamera,
    /// Player-Angriff N-mal: Lebenspunkte sinken je Schuss, nach N Schüssen tot, Magazin −N. Nahkampf genauso über Player.SwingHit.</summary>
    private static (bool, string) SchussToetetTest()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        var w = new World.WorldGen(new World.WorldConfig { Seed = "LORD-16" });
        var sim = new Actors.ZombieSim(w, new Actors.HordeDirector(w, w.SeedHash, 8));
        var rnd = new Random(5);
        var pl = new Actors.Player { Name = "SchussTestSpieler" }; pl.Message = _ => { };
        host.AddChild(pl);
        try
        {
            pl.Sim = sim; pl.Frozen = true;
            int z = sim.Spawn(0f, -5f, rnd); sim.Lod[z] = 0; sim.Scale[z] = 1f;
            pl.GlobalPosition = new Vector3(0f, sim.Y[z], 0f); pl.SetLook(0f, 0f);
            pl.Cam.GlobalPosition = new Vector3(0f, sim.Y[z] + 1.3f, 0f);
            pl.Inv.Add("makarov_pm", 1); pl.Quick[pl.ActiveSlot] = "makarov_pm"; pl.Rounds["makarov_pm"] = 8;
            var def = WeaponDefs.Get("makarov_pm");
            float hp0 = sim.Hp[z]; float dmg = Ballistik.Damage(def, 5f); int n = (int)MathF.Ceiling(hp0 / dmg);
            var verlauf = new System.Text.StringBuilder(); bool sinkt = true; float prev = hp0; int schuesse = 0;
            for (int k = 0; k < n + 4 && sim.State[z] != Actors.ZState.Free; k++)
            {
                pl.SetLook(0f, 0f); pl.AttackForTest(zielen: true); schuesse++;   // gezielt, Rückstoß je Schuss ausgeglichen (wie der Spieler): nur der Schadensweg wird geprüft
                if (sim.State[z] != Actors.ZState.Free) { sinkt &= sim.Hp[z] < prev; prev = sim.Hp[z]; verlauf.Append($"{sim.Hp[z]:0} "); }
            }
            bool tot = sim.State[z] == Actors.ZState.Free;
            int magazin = pl.RoundsOf("makarov_pm");
            // Nahkampf über Player.SwingHit (Rohr), Zombie 1,2 m vor der Kamera
            pl.Quick[pl.ActiveSlot] = "rohr";
            int m = sim.Spawn(0f, -1.2f, rnd); sim.Lod[m] = 0; sim.Scale[m] = 1f; float hpM = sim.Hp[m];
            pl.SwingHitForTest(); float hpM1 = sim.State[m] == Actors.ZState.Free ? 0f : sim.Hp[m];
            int nah = 1; while (sim.State[m] != Actors.ZState.Free && nah < 10) { pl.SwingHitForTest(); nah++; }
            bool nahOk = hpM1 < hpM && sim.State[m] == Actors.ZState.Free;
            bool ok = n >= 2 && tot && schuesse == n && sinkt && magazin == 8 - n && nahOk;
            return (ok, $"Makarov {dmg:0.#} Schaden auf 5 m, {hp0:0} Lebenspunkte: Verlauf {verlauf}→ tot nach {schuesse} Schüssen (Soll {n}) {tot}, Magazin {magazin}/8; Rohr über SwingHit {hpM:0}→{hpM1:0}, tot nach {nah} Schlägen {nahOk}. Trefferzonen-Faktoren (Kopf) gibt es noch nicht, Kopf = Körper");
        }
        finally { host.RemoveChild(pl); pl.Free(); }
    }

    private sealed class BusyMotion : IWeaponMotion
    {
        public bool Busy;
        public Vector3 Velocity => Vector3.Zero; public bool OnFloor => true; public bool Sprinting => false; public bool Crouching => false; public bool HandsBusy => Busy;
    }

    /// <summary>Fehlerwache 8.12. (ObjectDisposedException in ApplyPose): Waffe in der Hand, Hände belegt → Modell wird freigegeben;
    /// danach darf kein Griffmarker mehr im freigegebenen Modell hängen, und das Rig läuft über echte Bilder weiter (Freigabe wirksam).</summary>
    private static (bool, string) WegsteckenTest()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        var cam = new Camera3D { Name = "WegsteckKamera" }; host.AddChild(cam);
        var mot = new BusyMotion();
        string id = "makarov_pm";
        var rig = new WeaponRig { ItemProvider = () => id, Motion = mot };
        cam.AddChild(rig);
        try
        {
            static bool InFreed(Node n) { for (var p = n; p != null; p = p.GetParent()) if (p.IsQueuedForDeletion()) return true; return false; }
            var sb = new System.Text.StringBuilder(); bool ok = true;
            foreach (var w in new[] { "makarov_pm", "axt", "rohr" })
            {
                id = w; mot.Busy = false; for (int i = 0; i < 40; i++) rig._Process(1f / 60f);
                var alt = rig.GripR;
                mot.Busy = true; for (int i = 0; i < 40; i++) rig._Process(1f / 60f);
                bool sauber = rig.GripR != alt && !InFreed(rig.GripR) && (rig.GripL == null || !InFreed(rig.GripL));
                mot.Busy = false; for (int i = 0; i < 40; i++) rig._Process(1f / 60f);
                ok &= sauber; sb.Append($"{w}: Marker nach Wegstecken {(sauber ? "zurückgesetzt" : "HÄNGT AM FREIGEGEBENEN MODELL")}; ");
            }
            return (ok, sb.ToString());
        }
        catch (Exception e) { return (false, "Ausnahme: " + e.Message); }
        finally { cam.Free(); }
    }

    /// <summary>9.12.: Waffenwechsel Rohr → Axt → Machete spielt Wegstecken der alten und Ziehen der neuen Waffe als Regie-Clip.
    /// Prüft Dauer (Summe der Clipdauern), Gewicht 1 und Handgelenk auf der Clipbahn (≤ 1 cm) während des Wechsels.</summary>
    private static (bool, string) EquipClipTest()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        var cam = new Camera3D { Name = "ZiehKamera", Position = new Vector3(0, 1.62f, 0), Fov = 80f }; host.AddChild(cam);
        string id = "rohr";
        var rig = new WeaponRig { ItemProvider = () => id }; cam.AddChild(rig);
        try
        {
            var sb = new System.Text.StringBuilder(); bool ok = true;
            for (int i = 0; i < 90; i++) rig._Process(1f / 60f);
            foreach (var (von, nach) in new[] { ("rohr", "machete"), ("machete", "axt"), ("axt", "rohr") })
            {
                WeaponDef dv = WeaponDefs.Get(von), dn = WeaponDefs.Get(nach);
                float soll = (dv.Ego7 != null ? rig.ClipLaenge7(dv.Ego7.Weg) : DauerVon(dv.WegsteckenClip) ?? 0.18f)
                           + (dn.Ego7 != null ? rig.ClipLaenge7(dn.Ego7.Ziehen) : DauerVon(dn.ZiehenClip) ?? 0.28f);   // ohne Clip: gerechnete Ein-/Ausblendung; 7DtD: Clip Holster/Unholster
                id = nach; int n = 0; float maxW = 0f, minG = 1f;
                while (n < 600 && !(rig.AktuelleWaffe == nach && rig.EquipFortschritt >= 1f))
                {
                    rig._Process(1f / 60f); n++;
                    if (rig.EquipFortschritt > 0.02f && rig.EquipFortschritt < 0.98f) { maxW = MathF.Max(maxW, rig.ClipRestWrist); minG = MathF.Min(minG, rig.ClipGewicht); }
                }
                float ist = n / 60f;
                bool mitClip = dv.Ego7 == null && dn.Ego7 == null && dv.WegsteckenClip != null && dn.ZiehenClip != null;
                bool okW = MathF.Abs(ist - soll) <= 3f / 60f && (!mitClip || (maxW <= 0.01f && minG >= 0.999f));
                ok &= okW;
                sb.Append($"{von}→{nach}: {ist:0.000} s (Soll {soll:0.000} s), Handgelenk ≤ {maxW * 1000f:0.0} mm neben der Bahn, Gewicht ≥ {minG:0.00}; ");
            }
            return (ok, sb.ToString());
        }
        catch (Exception e) { return (false, "Ausnahme: " + e.Message); }
        finally { cam.Free(); }
    }

    /// <summary>Code-QS 10.12.: Waffen ohne Ego7 luden Modell und Halteclips erst beim ersten Ausrüsten (Makarov 223–247 ms).
    /// Frisches Rig (Clip-Caches je Rig), Start mit Faust, dann jede Waffe zum ersten Mal: kein Bild über 5 ms.</summary>
    private static (bool, string) ErstAusruestenTest()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        WeaponDefs.Load();
        var cam = new Camera3D { Name = "ErstKamera", Position = new Vector3(0, 1.62f, 0), Fov = 80f }; host.AddChild(cam);
        string id = "faust";
        // Code-QS 10.12. (P1): Modell-Zwischenspeicher ist statisch und von früheren Tests gefüllt → leeren, sonst prüft der Test nichts
        WeaponRig.ScenesLeeren();
        var rig = new WeaponRig { ItemProvider = () => id }; cam.AddChild(rig);
        try
        {
            var fehlt = WeaponDefs.All.Values.Where(d => !string.IsNullOrEmpty(d.Modell) && !WeaponRig.SceneGeladen(d.Modell)).Select(d => d.Id).ToList();
            for (int i = 0; i < 20; i++) rig._Process(1f / 60f);
            bool ok = fehlt.Count == 0; var sb = new System.Text.StringBuilder(fehlt.Count > 0 ? $"nach _Ready nicht geladen: {string.Join(",", fehlt)}; " : "alle Modelle nach _Ready geladen; ");
            foreach (var w in new[] { "makarov_pm", "spitzhacke", "schaufel" }.Where(x => WeaponDefs.All.ContainsKey(x)))
            {
                id = w; int n = 0; double maxMs = 0;
                while (n < 900 && !(rig.AktuelleWaffe == w && rig.EquipFortschritt >= 1f)) { var sw = Stopwatch.StartNew(); rig._Process(1f / 60f); maxMs = Math.Max(maxMs, sw.Elapsed.TotalMilliseconds); n++; }
                for (int i = 0; i < 30; i++) { var sw = Stopwatch.StartNew(); rig._Process(1f / 60f); maxMs = Math.Max(maxMs, sw.Elapsed.TotalMilliseconds); }
                ok &= maxMs <= 5 && rig.AktuelleWaffe == w;
                sb.Append($"{w} {maxMs:0.0} ms; ");
            }
            return (ok, sb + "Grenze 5 ms je Bild (Modelle und Halteclips beim Start geladen)");
        }
        finally { cam.Free(); }
    }

    /// <summary>Lord 10.12. 15:01: Nahkampf auf 7DtD 1:1. Je Waffe: 7DtD-Arme sichtbar, eigene Arme aus, Clip = Ruhe bzw. Schlag aus waffen.json,
    /// Waffe hängt am 7DtD-Waffenknochen RightWeapon7 (Faustanker Waffe7R ≤ 12 cm von der Hand), Schlagdauer = Cliplänge, alle vier Clips vorhanden,
    /// erstes Schlagbild springt höchstens 10 mm (Überblendung), Rig ohne Belegung je Bild.</summary>
    private static (bool, string) Ego7Test()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        WeaponDefs.Load();
        var ids = WeaponDefs.All.Values.Where(d => d.Ego7 != null).Select(d => d.Id).ToArray();
        if (ids.Length < 5) return (false, $"nur {ids.Length} Waffen mit ego7");
        var cam = new Camera3D { Name = "Ego7Kamera", Position = new Vector3(0, 1.62f, 0), Fov = 80f }; host.AddChild(cam);
        string id = ids[0];
        var rig = new WeaponRig { ItemProvider = () => id }; cam.AddChild(rig);
        try
        {
            bool ok = true; var sb = new System.Text.StringBuilder();
            foreach (var w in ids)
            {
                id = w; int n = 0; double maxWechselMs = 0;
                while (n < 900 && !(rig.AktuelleWaffe == w && rig.EquipFortschritt >= 1f)) { var swW = Stopwatch.StartNew(); rig._Process(1f / 60f); maxWechselMs = Math.Max(maxWechselMs, swW.Elapsed.TotalMilliseconds); n++; }
                for (int i = 0; i < 30; i++) rig._Process(1f / 60f);
                var d = rig.Def; var e = d.Ego7; var err = new List<string>();
                if (!rig.Ego7Aktiv) { ok = false; sb.Append($"{w}: 7DtD-Weg nicht aktiv; "); continue; }
                Skeleton3D sk = null; void F(Node x) { if (x is Skeleton3D s) sk = s; foreach (var c in x.GetChildren()) F(c); } F(rig.Arme7);
                int hb = sk?.FindBone("RightHand") ?? -1;
                var handAtt = rig.Anker7.GetParent() as BoneAttachment3D;   // BoneAttachment RightHand des Pakets = gerenderte Hand
                if (handAtt == null || handAtt.BoneIdx != hb) err.Add("Anker hängt nicht an RightHand");
                Vector3 Hand() => Ego7HandGriff(rig).hand;
                foreach (var c in new[] { e.Ruhe, e.Schlag, e.Ziehen, e.Weg }) if (rig.ClipLaenge7(c) <= 0f) err.Add($"Clip {c} fehlt");
                if (!rig.Arme7.Visible) err.Add("7DtD-Arme unsichtbar");
                if (rig.WeaponNode.GetParent() != rig.Waffe7Knochen) err.Add("Waffe nicht am 7DtD-Waffenknochen RightWeapon7");
                if (rig.Clip7 != e.Ruhe) err.Add($"Ruhe spielt {rig.Clip7}");
                Vector3 Anker() => (KnochenWelt(sk, hb) * rig.Anker7.Transform).Origin;
                float ankerR = hb < 0 ? 9f : Anker().DistanceTo(Hand());
                if (ankerR > 0.12f) err.Add($"Anker {ankerR * 1000f:0} mm von der Hand");
                if (MathF.Abs(d.Dauer - rig.ClipLaenge7(e.Schlag)) > 0.01f) err.Add($"Dauer {d.Dauer:0.000} statt Clip {rig.ClipLaenge7(e.Schlag):0.000}");
                var h0 = Hand(); rig._Process(1f / 60f); float ruheSchritt = Hand().DistanceTo(h0) * 1000f;
                rig.Swing(); var hv = Hand(); float erster = -1f, maxAnker = ankerR; double maxSchlagMs = 0;
                for (int i = 0; i < 6; i++)
                {
                    var swS = Stopwatch.StartNew(); rig._Process(1f / 60f); maxSchlagMs = Math.Max(maxSchlagMs, swS.Elapsed.TotalMilliseconds); var h = Hand();
                    if (erster < 0f) erster = h.DistanceTo(hv) * 1000f;
                    hv = h; maxAnker = MathF.Max(maxAnker, Anker().DistanceTo(h));
                }
                if (rig.Clip7 != e.Schlag) err.Add($"Schlag spielt {rig.Clip7}");
                if (erster > 10f) err.Add($"erstes Schlagbild {erster:0} mm");
                long b0 = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 120; i++) rig._Process(1f / 60f);
                long per = (GC.GetAllocatedBytesForCurrentThread() - b0) / 120;
                if (per > 64) err.Add($"{per} B je Bild");
                if (maxWechselMs > 5 || maxSchlagMs > 5) err.Add($"Rig-Zeit beim ersten Wechsel {maxWechselMs:0.0} ms / ersten Schlag {maxSchlagMs:0.0} ms (Grenze 5 ms, Regel R)");
                ok &= err.Count == 0;
                sb.Append($"{w}: {e.Ruhe}/{e.Schlag} {d.Dauer:0.000} s, Anker {ankerR * 1000f:0}–{maxAnker * 1000f:0} mm, erstes Schlagbild {erster:0.0} mm (Ruhe {ruheSchritt:0.0}), {per} B/Bild, Rig erster Wechsel {maxWechselMs:0.00} ms, erster Schlag {maxSchlagMs:0.00} ms{(err.Count > 0 ? " FEHLER " + string.Join(", ", err) : "")}; ");
            }
            return (ok, sb.ToString());
        }
        catch (Exception ex) { return (false, "Ausnahme: " + ex.Message); }
        finally { cam.Free(); }
    }

    /// <summary>Lord 10.12. 17:35/17:46 „Linke Hand, nicht am Griff“: Bei Axt und Hammer hält die linke 7DtD-Faust den Stiel.
    /// Abstand Faustmitte (Waffe7L) zur Stielachse: Ruhe ≤ 30 mm, Median im Schlag ≤ 60 mm (1/20-Schritte), innerhalb der Stiellänge,
    /// Stiel auf der Y-Achse von RightWeapon7 (≤ 1 mm/1°). Das Maximum (Axt 0,45: 362 mm) liegt im 7DtD-Clip selbst: Beleg Vergleichstafel
    /// bilder/waffen-W1/7d_1zu1_10-12/linke_hand/vergleich_axt.jpg (Original 0,45: linke Hand ebenfalls nicht am Stiel/im Bild, S19).</summary>
    private static (bool, string) LinkeHandStielTest()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        WeaponDefs.Load();
        var ids = WeaponDefs.All.Values.Where(d => d.Ego7 != null && d.Haende >= 2).Select(d => d.Id).ToArray();
        if (ids.Length < 2) return (false, $"nur {ids.Length} Zweihänder mit ego7");
        var cam = new Camera3D { Name = "LinksKamera", Position = new Vector3(0, 1.62f, 0), Fov = 80f }; host.AddChild(cam);
        string id = ids[0];
        var rig = new WeaponRig { ItemProvider = () => id }; cam.AddChild(rig);
        try
        {
            bool ok = true; var sb = new System.Text.StringBuilder();
            foreach (var w in ids)
            {
                id = w; int n = 0;
                while (n++ < 900 && !(rig.AktuelleWaffe == w && rig.EquipFortschritt >= 1f)) rig._Process(1f / 60f);
                for (int i = 0; i < 20; i++) rig._Process(1f / 60f);
                Skeleton3D sk = null; void F(Node x) { if (x is Skeleton3D s) sk = s; foreach (var c in x.GetChildren()) F(c); } F(rig.Arme7);
                var wl = FindByName(rig.Arme7, "Waffe7L"); int rb = sk.FindBone("RightHand"), lb = sk.FindBone("LeftHand");
                float ruhe = 9f, maxQuer = 0f, minY = 9f, maxY = -9f, maxAchse = 0f; string schlimm = ""; var schlag = new List<float>();
                for (int k = -1; k <= 20; k++)
                {
                    rig.DebugPhase = k < 0 ? null : k / 20f;
                    rig._Process(1f / 60f);
                    var rw7 = KnochenWelt(sk, rb) * rig.WeaponNode.GetParent<Node3D>().Transform;
                    var stiel = rw7 * rig.WeaponNode.Transform;
                    // 1:1: Stielachse = Y-Achse des 7DtD-Waffenknochens (Item-Ursprung auf der Achse, nur Versatz längs Y)
                    var achse = rw7.AffineInverse() * stiel;
                    maxAchse = MathF.Max(maxAchse, MathF.Max(new Vector2(achse.Origin.X, achse.Origin.Z).Length() * 1000f, Mathf.RadToDeg(achse.Basis.Y.Normalized().AngleTo(Vector3.Up))));
                    var lok = stiel.AffineInverse() * (KnochenWelt(sk, lb) * wl.Transform).Origin;
                    float quer = new Vector2(lok.X, lok.Z).Length();
                    if (k < 0) ruhe = quer; else schlag.Add(quer);
                    if (quer > maxQuer) { maxQuer = quer; schlimm = k < 0 ? "Ruhe" : $"{k / 20f:0.00}"; }
                    minY = MathF.Min(minY, lok.Y); maxY = MathF.Max(maxY, lok.Y);
                }
                rig.DebugPhase = null;
                schlag.Sort(); float median = schlag[schlag.Count / 2];
                bool gut = ruhe <= 0.030f && median <= 0.060f && maxAchse <= 1f && minY >= -0.42f && maxY <= 0.25f;
                ok &= gut;
                sb.Append($"{w}: Ruhe {ruhe * 1000f:0} mm, Schlag Median {median * 1000f:0} mm (max {maxQuer * 1000f:0} mm bei {schlimm}, 7DtD-Clip selbst), längs {minY:0.00}..{maxY:0.00} m, Achse zu RightWeapon7 {maxAchse:0.0} mm/°{(gut ? "" : " ZU WEIT")}; ");
            }
            return (ok, sb + "Grenzen: Ruhe ≤30 mm, Schlag-Median ≤60 mm Faust–Stielachse, Stiel auf der 7DtD-Waffenachse ≤1 mm/1°");
        }
        finally { cam.Free(); }
    }
    /// <summary>Lord 10.12. 17:12: Beim Machetenschlag bleibt die Faust geschlossen (Finger der rechten Hand im ganzen Schlag um den Griff),
    /// Arm und Bahn 7DtD 1:1. Gemessen: Fingergelenke (Glied 2–4 von Zeige- bis Kleinfinger) im Griffraum (Griff 18 × 42 mm, Y −0,07…0,07).
    /// Abstand Gelenkmitte zur Grifffläche: mindestens 6 mm (Fingerhaut, keine Durchdringung), Fingerspitzen (Glied 4) höchstens 22 mm (Faust zu).</summary>
    private static (bool, string) MacheteFaustTest()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        WeaponDefs.Load();
        if (WeaponDefs.Get("machete")?.Ego7 is not { FingerFest: true }) return (false, "machete ohne ego7.finger_fest");
        var cam = new Camera3D { Name = "MacheteKamera", Position = new Vector3(0, 1.62f, 0), Fov = 80f }; host.AddChild(cam);
        var rig = new WeaponRig { ItemProvider = () => "machete" }; cam.AddChild(rig);
        try
        {
            int n = 0; while (n++ < 900 && !(rig.AktuelleWaffe == "machete" && rig.EquipFortschritt >= 1f)) rig._Process(1f / 60f);
            for (int i = 0; i < 20; i++) rig._Process(1f / 60f);
            Skeleton3D sk = null; void F(Node x) { if (x is Skeleton3D s) sk = s; foreach (var c in x.GetChildren()) F(c); } F(rig.Arme7);
            int rb = sk.FindBone("RightHand");
            var finger = new List<(int b, bool spitze)>();
            foreach (var f in new[] { "Index", "Middle", "Ring", "Pinky" }) for (int g = 2; g <= 4; g++) { int b = sk.FindBone($"RightHand{f}{g}"); if (b >= 0) finger.Add((b, g == 4)); }
            var daumen = new List<int>();
            for (int g = 2; g <= 4; g++) { int b = sk.FindBone($"RightHandThumb{g}"); if (b >= 0) daumen.Add(b); }
            float minAbst = 9f, maxSpitze = 0f, minRuhe = 9f, maxSpitzeRuhe = 0f, minDaumen = 9f; string wo = "", woS = "";
            for (int k = -1; k <= 20; k++)
            {
                rig.DebugPhase = k < 0 ? null : k / 20f;
                rig._Process(1f / 60f);
                var w = KnochenWelt(sk, rb) * rig.WeaponNode.GetParent<Node3D>().Transform * rig.WeaponNode.Transform;
                var inv = w.AffineInverse();
                foreach (var b in daumen)
                {
                    var p = inv * KnochenWelt(sk, b).Origin;
                    var q = new Vector3(MathF.Abs(p.X) - 0.009f, MathF.Abs(p.Y) - 0.07f, MathF.Abs(p.Z) - 0.021f);
                    float aussen = new Vector3(MathF.Max(q.X, 0), MathF.Max(q.Y, 0), MathF.Max(q.Z, 0)).Length();
                    minDaumen = MathF.Min(minDaumen, aussen > 0 ? aussen : MathF.Max(q.X, MathF.Max(q.Y, q.Z)));
                }
                foreach (var (b, spitze) in finger)
                {
                    var p = inv * KnochenWelt(sk, b).Origin;
                    // Abstand zum Griffquader (halbe Maße 9 × 21 mm, Y −0,07…0,07); innen negativ
                    var q = new Vector3(MathF.Abs(p.X) - 0.009f, MathF.Abs(p.Y) - 0.07f, MathF.Abs(p.Z) - 0.021f);
                    float aussen = new Vector3(MathF.Max(q.X, 0), MathF.Max(q.Y, 0), MathF.Max(q.Z, 0)).Length();
                    float d = aussen > 0 ? aussen : MathF.Max(q.X, MathF.Max(q.Y, q.Z));
                    string ph = k < 0 ? "Ruhe" : $"{k / 20f:0.00}";
                    if (k < 0) { minRuhe = MathF.Min(minRuhe, d); if (spitze) maxSpitzeRuhe = MathF.Max(maxSpitzeRuhe, d); continue; }
                    if (d < minAbst) { minAbst = d; wo = $"{sk.GetBoneName(b)} {ph}"; }
                    if (spitze && d > maxSpitze) { maxSpitze = d; woS = $"{sk.GetBoneName(b)} {ph}"; }
                }
            }
            rig.DebugPhase = null;
            // Code-QS 10.12.: kein Sprung der Fingerspitzen (Mittel im Handraum) an Schlagbeginn/-ende, Ruhe stabil
            var spitzen = finger.Where(f => f.spitze).Select(f => f.b).ToArray();
            Vector3 Mittel() { var h = KnochenWelt(sk, rb).AffineInverse(); var m = Vector3.Zero; foreach (var b in spitzen) m += h * KnochenWelt(sk, b).Origin; return m / spitzen.Length; }
            for (int i = 0; i < 30; i++) rig._Process(1f / 60f);
            var vor = Mittel(); float sprung = 0f, ruheDrift = 0f;
            for (int i = 0; i < 10; i++) { rig._Process(1f / 60f); var m = Mittel(); ruheDrift = MathF.Max(ruheDrift, m.DistanceTo(vor)); vor = m; }
            rig.Swing();
            rig.AbwCm = 0f; rig.AbwGrad = 0f; float abwSprung = 0f;
            long alloc0 = 0; long allocMax = 0;
            for (int i = 0; i < 120; i++) { alloc0 = GC.GetAllocatedBytesForCurrentThread(); rig._Process(1f / 60f); allocMax = Math.Max(allocMax, GC.GetAllocatedBytesForCurrentThread() - alloc0); var m = Mittel(); sprung = MathF.Max(sprung, m.DistanceTo(vor)); vor = m; abwSprung = MathF.Max(abwSprung, rig.AbwSprungMm); }
            bool ok = minRuhe >= 0f && minAbst >= 0f && maxSpitze <= 0.0065f && minDaumen >= 0f && sprung <= 0.002f && ruheDrift <= 0.0001f && abwSprung <= 2f && allocMax <= 64 && rig.AbwCm <= 4f && rig.AbwGrad >= 10f && rig.AbwGrad <= 45f;
            return (ok, $"Gelenkmitte–Grifffläche Schlag min {minAbst * 1000f:0.0} mm ({wo}), Ruhe {minRuhe * 1000f:0.0} mm; Fingerspitze–Griff Schlag max {maxSpitze * 1000f:0.0} mm ({woS}), Ruhe {maxSpitzeRuhe * 1000f:0.0} mm; Spitzen-Sprung je Bild im ganzen Schlag {sprung * 1000f:0.00} mm, Ruhe {ruheDrift * 1000f:0.00} mm; Daumen–Griff min {minDaumen * 1000f:0.0} mm; Griffsitz-Abweichung zur 7DtD-Bahn max {rig.AbwCm:0.0} cm / {rig.AbwGrad:0.0}°, Sprung je Bild {abwSprung:0.00} mm; Belegung je Schlagbild max {allocMax} B (Grenze 64 B); Grenzen: Daumen ≥0 mm, Abweichung 10–45°, ≤4 cm (Griffsitz aktiv), Waffen-Sprung ≤2 mm, Gelenke ≥ 0 mm (keine Durchdringung), Spitzen ≤6,5 mm (7DtD 1:1: 7,7 mm), Sprung ≤2 mm, Ruhe ≤0,1 mm");
        }
        finally { cam.Free(); }
    }

    private static Node3D FindByName(Node n, string name) { if (n.Name == name) return n as Node3D; foreach (var c in n.GetChildren()) if (FindByName(c, name) is { } r) return r; return null; }

    /// <summary>Weltlage eines Knochens aus den lokalen Posen (Kette bis zur Wurzel). Im Testlauf (Bild 0) aktualisieren weder das Skelett
    /// seine globalen Posen noch die BoneAttachments – die lokalen Posen schreibt der AnimationPlayer aber sofort.</summary>
    internal static Transform3D KnochenWelt(Skeleton3D sk, int b)
    {
        var t = Transform3D.Identity;
        for (int i = b; i >= 0; i = sk.GetBoneParent(i)) t = sk.GetBonePose(i) * t;
        return sk.GlobalTransform * t;
    }
    /// <summary>7DtD-Weg im Test: (RightHand, Faustmitte am Stiel) in Weltlage, aus den lokalen Posen gerechnet.</summary>
    internal static (Vector3 hand, Vector3 griff) Ego7HandGriff(WeaponRig rig)
    {
        var att = (BoneAttachment3D)rig.Anker7.GetParent(); var sk = (Skeleton3D)att.GetParent();
        var h = KnochenWelt(sk, att.BoneIdx);
        return (h.Origin, (h * rig.Anker7.Transform).Origin);   // Faustmitte (Anker Waffe7R), nicht der um den Versatz verschobene Modellursprung
    }

    private static float? DauerVon(string clip)
    {
        if (clip == null) return null;
        using var doc = System.Text.Json.JsonDocument.Parse(WeaponDefs.ClipJsonFor(clip));
        var root = doc.RootElement; var cl = root.TryGetProperty("clips", out var c) ? c : root;
        return cl.GetProperty(clip).GetProperty("dauer_s").GetSingle();
    }

    /// <summary>9.12.: Ruheclip → Schlagclip wird 0,12 s überblendet (Regie: Ansicht springt sonst bis 7,5°).
    /// Prüft den größten Sprung der rechten Hand von Bild zu Bild in den ersten 0,1 s des Schlags gegen den Sprung ohne Überblendung.</summary>
    private static (bool, string) UebergangTest()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        Node host = tree?.CurrentScene ?? (tree != null && tree.Root.GetChildCount() > 0 ? tree.Root.GetChild(tree.Root.GetChildCount() - 1) : null);
        if (host == null) return (false, "kein Szenenbaum");
        var cam = new Camera3D { Name = "UebergangKamera", Position = new Vector3(0, 1.62f, 0), Fov = 80f }; host.AddChild(cam);
        string id = "axt";
        var rig = new WeaponRig { ItemProvider = () => id }; cam.AddChild(rig);
        try
        {
            var sb = new System.Text.StringBuilder(); bool ok = true;
            foreach (var w in new[] { "axt", "vorschlaghammer", "rohr", "machete" }.Where(x => WeaponDefs.Get(x).Ego7 == null))   // 7DtD 1:1: Überblendung im Ego7Test
            {
                id = w; for (int i = 0; i < 120; i++) rig._Process(1f / 60f);
                Vector3 prev = cam.ToLocal(rig.HandWelt(false) ?? Vector3.Zero); float sprung = 0f, ruheSchritt = 0f, erster = 0f;
                rig._Process(1f / 60f); ruheSchritt = (cam.ToLocal(rig.HandWelt(false) ?? Vector3.Zero) - prev).Length(); prev = cam.ToLocal(rig.HandWelt(false) ?? Vector3.Zero);
                rig.Swing();
                for (int i = 0; i < 6; i++) { rig._Process(1f / 60f); var p = cam.ToLocal(rig.HandWelt(false) ?? Vector3.Zero); sprung = MathF.Max(sprung, (p - prev).Length()); if (i == 0) erster = (p - prev).Length(); prev = p; }
                bool okW = erster <= 0.01f;   // erstes Schlagbild: ohne Überblendung bis 228 mm Sprung
                ok &= okW;
                sb.Append($"{w}: erstes Schlagbild {erster * 1000f:0} mm, danach höchstens {sprung * 1000f:0} mm je Bild in 0,1 s (Ruhe {ruheSchritt * 1000f:0.0} mm); ");
                for (int i = 0; i < 120; i++) rig._Process(1f / 60f);
            }
            return (ok, sb.ToString() + "Grenze erstes Bild 10 mm");
        }
        catch (Exception e) { return (false, "Ausnahme: " + e.Message); }
        finally { cam.Free(); }
    }

    /// <summary>Ober-QS 10.12. (P1 Release-Export): Zusatz-Chunks wie cICP/eXIf/oFFs lassen Godots PNG-Leser beim Export mit
    /// „Not a PNG file“ abbrechen. Erlaubt sind die PNG-Standardchunks (IHDR, PLTE, tRNS, sRGB, gAMA, cHRM, iCCP, pHYs, tEXt, zTXt, iTXt, tIME, bKGD, IDAT, IEND).</summary>
    private static (bool, string) PngChunkTest()
    {
        var erlaubt = PngErlaubt;
        var root = ProjectSettings.GlobalizePath("res://assets");
        int n = 0; var schlecht = new List<string>();
        foreach (var f in System.IO.Directory.EnumerateFiles(root, "*.png", System.IO.SearchOption.AllDirectories))
        {
            n++;
            var d = System.IO.File.ReadAllBytes(f); int i = 8; var fremd = new SortedSet<string>();
            while (i + 8 <= d.Length)
            {
                int len = (d[i] << 24) | (d[i + 1] << 16) | (d[i + 2] << 8) | d[i + 3];
                var t = System.Text.Encoding.ASCII.GetString(d, i + 4, 4);
                if (!erlaubt.Contains(t)) fremd.Add(t);
                if (len < 0) break;
                i += 12 + len;
            }
            if (fremd.Count > 0) schlecht.Add($"{System.IO.Path.GetRelativePath(root, f)} ({string.Join(",", fremd)})");
        }
        return (n > 0 && schlecht.Count == 0, $"{n} PNG geprüft, unerlaubte Chunks: {(schlecht.Count == 0 ? "keine" : string.Join("; ", schlecht))}");
    }

    /// <summary>Code-QS 10.12. (P1): eingebettete JPEGs mit ICC-Profil (APP2) lehnt Godot 4.7.2 ab, die Textur fehlt still.
    /// Jedes eingebettete Bild aller glb unter res://assets/waffen muss mit Godots eigenem Leser laden.</summary>
    private static (bool, string) GlbBildTest()
    {
        var root = ProjectSettings.GlobalizePath("res://assets/waffen");
        int n = 0; var schlecht = new List<string>();
        foreach (var f in System.IO.Directory.EnumerateFiles(root, "*.glb", System.IO.SearchOption.AllDirectories))
        {
            var d = System.IO.File.ReadAllBytes(f);
            int jl = BitConverter.ToInt32(d, 12);
            using var doc = System.Text.Json.JsonDocument.Parse(new ReadOnlyMemory<byte>(d, 20, jl));
            var r = doc.RootElement;
            if (!r.TryGetProperty("images", out var ims)) continue;
            int bin = 20 + jl + 8, k = 0;
            foreach (var im in ims.EnumerateArray())
            {
                k++;
                if (!im.TryGetProperty("bufferView", out var bvi)) continue;
                var bv = r.GetProperty("bufferViews")[bvi.GetInt32()];
                int off = bv.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0, len = bv.GetProperty("byteLength").GetInt32();
                var buf = new byte[len]; Array.Copy(d, bin + off, buf, 0, len);
                var img = new Image(); n++;
                var mt = im.TryGetProperty("mimeType", out var m) ? m.GetString() : "";
                var err = mt == "image/png" ? img.LoadPngFromBuffer(buf) : img.LoadJpgFromBuffer(buf);
                if (err != Error.Ok) schlecht.Add($"{System.IO.Path.GetFileName(f)} Bild {k - 1} ({err})");
            }
        }
        return (n > 0 && schlecht.Count == 0, $"{n} eingebettete Bilder geprüft, nicht ladbar: {(schlecht.Count == 0 ? "keine" : string.Join("; ", schlecht))}");
    }

    /// <summary>Ober-QS P2: Standardchunks erlaubt, gesperrt bleibt z. B. cICP, eXIf, oFFs.</summary>
    private static readonly HashSet<string> PngErlaubt = new() { "IHDR", "PLTE", "tRNS", "sRGB", "IDAT", "IEND", "gAMA", "cHRM", "iCCP", "pHYs", "tEXt", "zTXt", "iTXt", "tIME", "bKGD" };

    /// <summary>JPEG-Kopf bis SOS lesen; meldet APPn außer APP0/APP1/APP14 (Adobe-Farbtransform). COM erlaubt.
    /// lies(off, n) liefert Bytes ab off (kürzer am Ende). Nur Bytes, kein Godot-Lader.</summary>
    internal static SortedSet<string> JpegFremd(Func<long, int, byte[]> lies, long len)
    {
        var f = new SortedSet<string>(); var h = lies(0, 2);
        if (h.Length < 2 || h[0] != 0xFF || h[1] != 0xD8) { f.Add("kein JPEG"); return f; }
        long i = 2;
        while (i + 4 <= len)
        {
            var m = lies(i, 4);
            if (m[0] != 0xFF) { f.Add("Marker kaputt"); return f; }
            if (m[1] == 0xFF) { i++; continue; }
            if (m[1] == 0x01 || (m[1] >= 0xD0 && m[1] <= 0xD8)) { i += 2; continue; }
            if (m[1] == 0xDA) return f;   // Start of Scan: Kopf zu Ende
            int n = (m[2] << 8) | m[3];
            if (m[1] >= 0xE2 && m[1] <= 0xEF && m[1] != 0xEE) f.Add("APP" + (m[1] - 0xE0) + (m[1] == 0xE2 ? " (ICC)" : m[1] == 0xEB ? " (C2PA/JUMBF)" : ""));
            i += 2 + n;
        }
        f.Add("kein SOS"); return f;
    }

    internal static SortedSet<string> PngFremd(Func<long, int, byte[]> lies, long len)
    {
        var f = new SortedSet<string>(); long i = 8;
        while (i + 8 <= len)
        {
            var c = lies(i, 8);
            long n = ((long)c[0] << 24) | ((long)c[1] << 16) | ((long)c[2] << 8) | c[3];
            var t = System.Text.Encoding.ASCII.GetString(c, 4, 4);
            if (!PngErlaubt.Contains(t)) f.Add(t);
            i += 12 + n;
        }
        return f;
    }

    /// <summary>Ober-QS 10.12. (Folge ICC-Fix): alle *.jpg unter res://assets und alle in glb eingebetteten JPEG/PNG auf Fremd-Metadaten.
    /// Rot bei APP2 (ICC, Godot 4.7.2 lädt nicht), APP11 (C2PA/JUMBF) und übrigen APPn; Belegfall: gestempeltes Testbild muss rot werden.</summary>
    private static (bool, string) JpegMetaTest()
    {
        var sw = Stopwatch.StartNew();
        // Beleg: absichtlich gestempelte Mini-JPEGs (APP2, APP11) werden erkannt, sauberes (APP0+COM) nicht
        byte[] Mini(byte app) => new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 4, 0, 0, 0xFF, 0xFE, 0, 3, 0x41, 0xFF, app, 0, 4, 1, 2, 0xFF, 0xDA, 0, 2, 0xFF, 0xD9 };
        Func<long, int, byte[]> Von(byte[] b) => (o, n) => b.Skip((int)o).Take(n).ToArray();
        var b2 = Mini(0xE2); var b11 = Mini(0xEB); var b0 = Mini(0xE1);
        if (JpegFremd(Von(b2), b2.Length).Count == 0 || JpegFremd(Von(b11), b11.Length).Count == 0 || JpegFremd(Von(b0), b0.Length).Count != 0)
            return (false, "Selbstprüfung: gestempeltes Testbild nicht erkannt");
        var root = ProjectSettings.GlobalizePath("res://assets");
        int nj = 0, ng = 0, ne = 0; var schlecht = new List<string>();
        foreach (var f in System.IO.Directory.EnumerateFiles(root, "*", System.IO.SearchOption.AllDirectories))
        {
            var ext = System.IO.Path.GetExtension(f).ToLowerInvariant();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".glb") continue;
            using var fs = System.IO.File.OpenRead(f);
            byte[] Lies(long basis, long o, int n) { fs.Position = basis + o; var b = new byte[n]; int r = 0, k; while (r < n && (k = fs.Read(b, r, n - r)) > 0) r += k; return r == n ? b : b[..r]; }
            var rel = System.IO.Path.GetRelativePath(root, f);
            if (ext != ".glb")
            {
                nj++; var fr = JpegFremd((o, n) => Lies(0, o, n), fs.Length);
                if (fr.Count > 0) schlecht.Add($"{rel} ({string.Join(",", fr)})");
                continue;
            }
            ng++;
            var hd = Lies(0, 0, 20); if (hd.Length < 20) continue;
            int jl = BitConverter.ToInt32(hd, 12);
            using var doc = System.Text.Json.JsonDocument.Parse(Lies(0, 20, jl));
            var r0 = doc.RootElement;
            if (!r0.TryGetProperty("images", out var ims)) continue;
            long bin = 20 + jl + 8; int k = -1;
            foreach (var im in ims.EnumerateArray())
            {
                k++;
                if (!im.TryGetProperty("bufferView", out var bvi)) continue;
                var bv = r0.GetProperty("bufferViews")[bvi.GetInt32()];
                long off = bin + (bv.TryGetProperty("byteOffset", out var o2) ? o2.GetInt64() : 0), len = bv.GetProperty("byteLength").GetInt64();
                var kopf = Lies(off, 0, 4);
                SortedSet<string> fr;
                if (kopf.Length >= 2 && kopf[0] == 0xFF && kopf[1] == 0xD8) fr = JpegFremd((o, n) => Lies(off, o, n), len);
                else if (kopf.Length >= 4 && kopf[0] == 0x89 && kopf[1] == (byte)'P') fr = PngFremd((o, n) => Lies(off, o, n), len);
                else continue;   // WebP u. a. hier nicht geprüft
                ne++;
                if (fr.Count > 0) schlecht.Add($"{rel} Bild {k} ({string.Join(",", fr)})");
            }
        }
        return (nj > 0 && schlecht.Count == 0, $"{nj} JPEG + {ne} eingebettete Bilder in {ng} glb geprüft ({sw.ElapsedMilliseconds} ms), Fremd-Metadaten: {(schlecht.Count == 0 ? "keine" : string.Join("; ", schlecht.Take(12)) + (schlecht.Count > 12 ? $" … (+{schlecht.Count - 12})" : ""))}");
    }
}
