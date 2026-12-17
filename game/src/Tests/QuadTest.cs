using System;
using System.Linq;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Vehicles;

namespace LordSurvival.Tests;

/// <summary>Prüfungen Vierrad-Physik und Quad (Plan „Fahrzeugphysik à la SnowRunner“ Schritt 3; Master v19 Kap. 11a, 11h, 11i).</summary>
public static partial class TestRunner
{
    // Master v19 Kap. 11a: „Jedes Fahrzeug erhält eigene Masse, Schwerpunktlage, Radstand, Antrieb, Lenkeinschlag und Bremsleistung.“
    private static void VierradPhysikKern()
    {
        var d = VehicleDef.Quad; float m = d.MasseKg + 80f, g = TwoWheelSim.G;
        // Feder: in Ruhe (halber Federweg, ohne Tempo) trägt jedes Rad ein Viertel; Dämpfer wirkt gegen Bewegung; Anschlag; nie Zug
        float ruhe = VierradPhysik.Radlast(d, m, d.Federweg, 0f);
        bool feder = MathF.Abs(ruhe - m * g / 4f) < 1f && VierradPhysik.Radlast(d, m, d.Federweg, 0.5f) > ruhe && VierradPhysik.Radlast(d, m, 0.001f, -2f) == 0f
            && VierradPhysik.Radlast(d, m, 2f * d.Federweg, 0f) > 2.2f * ruhe;
        float hz = MathF.Sqrt(VierradPhysik.Federrate(d, m) / (m / 4f)) / (2f * MathF.PI);
        bool frequenz = hz > 1.0f && hz < 2.5f;   // Pkw/ATV 1–2 Hz
        // Reifen: Seitenkraft gegen das Quergleiten, Maximum bei ~8°, darüber Rutschen; im Stand begrenzt (kein Zittern)
        float fz = 1000f;
        float f2 = VierradPhysik.Seitenkraft(10f, 10f * MathF.Tan(0.035f), fz, 1f, 90f, 1f / 120f);
        float f8 = VierradPhysik.Seitenkraft(10f, 10f * MathF.Tan(0.14f), fz, 1f, 90f, 1f / 120f);
        float f30 = VierradPhysik.Seitenkraft(10f, 10f * MathF.Tan(0.5f), fz, 1f, 90f, 1f / 120f);
        float fStand = VierradPhysik.Seitenkraft(0f, 0.01f, fz, 1f, 90f, 1f / 120f);
        bool reifen = f2 < 0 && f8 < f2 && MathF.Abs(f8 + fz) < 5f && MathF.Abs(f30) < MathF.Abs(f8) && MathF.Abs(f30) >= 0.85f * fz - 1f
            && MathF.Abs(fStand) <= 0.01f * 90f * 120f * 0.8f + 1e-3f && VierradPhysik.Seitenkraft(10f, -1f, fz, 1f, 90f, 1f / 120f) > 0;
        // Reibungskreis: Bremsen + Lenken teilen die Haftung
        float fl = 900f, fq = -900f; float k = VierradPhysik.Reibungskreis(ref fl, ref fq, fz, 1f);
        bool kreis = k < 1f && MathF.Abs(MathF.Sqrt(fl * fl + fq * fq) - fz) < 0.5f;
        // Antrieb: Leistungsgrenze, Regler bei Höchsttempo, Vollgas schneller
        bool antrieb = VierradPhysik.Antrieb(d, 1f, 0f, false) == d.Zugkraft && VierradPhysik.Antrieb(d, 1f, d.Tempo + 0.1f, false) == 0f
            && VierradPhysik.Antrieb(d, 1f, d.Tempo + 0.1f, true) > 0f && MathF.Abs(VierradPhysik.Antrieb(d, 1f, 10f, true) - d.LeistungKW * 100f) < 1f
            && VierradPhysik.Antrieb(d, 0f, 5f, false) == 0f;
        // Ackermann: kurveninneres Rad schlägt stärker ein
        var (l, r) = VierradPhysik.Ackermann(0.3f, d.Radstand, d.Spur);
        var (l2, r2) = VierradPhysik.Ackermann(-0.3f, d.Radstand, d.Spur);
        bool acker = l > 0.3f && r < 0.3f && r > 0f && MathF.Abs(r2 + l) < 1e-4f && MathF.Abs(l2 + r) < 1e-4f && VierradPhysik.Ackermann(0f, 1.4f, 0.8f) == (0f, 0f);
        // Untergrund: Schlamm nass deutlich weniger Haftung als Asphalt trocken
        bool grund = VierradPhysik.Untergrund(1f, 0f, 0f) == 1f && VierradPhysik.Untergrund(1f, 1f, 1f) < 0.5f && VierradPhysik.Untergrund(1f, 0.5f, 0f) < 1f;
        Check("Vierrad-Physik: Feder/Dämpfer, Reifen (Schräglauf, Reibungskreis), Antrieb, Ackermann, Untergrund", feder && frequenz && reifen && kreis && antrieb && acker && grund,
            $"Feder {feder} ({ruhe:0} N in Ruhe, {hz:0.00} Hz), Reifen {reifen} (2° {f2:0} N, 8° {f8:0} N, 30° {f30:0} N, Stand {fStand:0.0} N), Kreis {kreis}, Antrieb {antrieb}, Ackermann {acker} ({Mathf.RadToDeg(l):0.0}°/{Mathf.RadToDeg(r):0.0}°), Untergrund {grund}");
    }

    // Master v19 Kap. 11h: Klassen unterscheiden sich spürbar; 11i: Pflichtteile; Herstellen wie Motorrad an der Werkbank
    private static void QuadWerteUndModell()
    {
        var q = VehicleDef.Quad; var m = VehicleDef.Motorrad;
        bool werte = q.Raeder == 4 && q.Klasse == VehicleClass.Quad && q.MasseKg > m.MasseKg * 2f && q.Stauraum > m.Stauraum && q.Treibstoff
            && q.Spur > 0.6f && q.TempoSprint > m.TempoSprint && q.Schwerpunkt < q.Spur && VehicleDef.All.ContainsKey("quad");
        // Kippgrenze statisch (Spur/2 ÷ Schwerpunkt) liegt über der Querbeschleunigung der Lenkhilfe (0,5 g)
        bool kipp = q.Spur * 0.5f / q.Schwerpunkt > 0.5f * 1.3f && MathF.Min(0.8f, 0.6f * q.Spur * 0.5f / q.Schwerpunkt) <= 0.51f;
        var ids = new[] { "quad", "quadrahmen", "quadrad" };
        bool items = ids.All(i => Inventory.Defs.ContainsKey(i) && LordSurvival.World.Trade.Value.ContainsKey(i) && Craft.All.Any(r => r.Out.id == i)) && Player.Usable.Contains("quad");
        var rq = Craft.All.First(r => r.Out.id == "quad");
        bool rezept = rq.Station == StationKind.Werkbank && rq.In.Any(x => x.id == "quadrad" && x.n == 4) && rq.In.Any(x => x.id == "motorradmotor");
        bool glb = ResourceLoader.Exists(q.Modell);
        string knoten = "Modell fehlt";
        bool modell = false;
        if (glb)
        {
            var n = GD.Load<PackedScene>(q.Modell).Instantiate<Node3D>();
            var namen = new[] { "Rad_VL", "Rad_VR", "Rad_HL", "Rad_HR", "Lenkung", "Griff_L", "Griff_R", "Sitz" };
            var fehlt = namen.Where(x => n.FindChild(x, true, false) == null).ToList();
            Vector3 P(string x) { var o = (Node3D)n.FindChild(x, true, false); var t = o.Transform; for (var p = o.GetParent() as Node3D; p != null && p != n; p = p.GetParent() as Node3D) t = p.Transform * t; return t.Origin; }
            if (fehlt.Count == 0)
            {
                float rs = P("Rad_VL").DistanceTo(P("Rad_HL")), spur = P("Rad_VL").DistanceTo(P("Rad_VR")), rr = P("Rad_VL").Y;
                bool vorn = P("Rad_VL").Z < P("Rad_HL").Z && P("Rad_VL").X < P("Rad_VR").X;   // vorn −Z, links −X
                bool griffe = ((Node3D)n.FindChild("Lenkung", true, false)).FindChild("Griff_L", true, false) != null;
                modell = MathF.Abs(rs - q.Radstand) < 0.03f && MathF.Abs(spur - q.Spur) < 0.03f && MathF.Abs(rr - q.Radradius) < 0.02f && vorn && griffe;
                knoten = $"Radstand {rs:0.000}, Spur {spur:0.000}, Radradius {rr:0.000}, vorn/links {vorn}, Griffe an Lenkung {griffe}";
            }
            else knoten = "fehlend: " + string.Join(",", fehlt);
            n.Free();
        }
        // Teile: Pflichtteile wie Motorrad, Fahrzeug ohne Batterie fährt nicht
        var v = new Vehicle(); v.Init(q); v.Teile.Remove("batterie"); bool teile = !v.Fahrbereit && v.Motor && MathF.Abs(v.Benzin - q.TankLiter * 0.5f) < 1e-3f; v.Free();
        Check("Quad: Werte, Kippgrenze, Gegenstände/Rezept, Modellknoten und Maße, Teile", werte && kipp && items && rezept && modell && teile,
            $"Werte {werte}, Kipp {kipp} ({q.Spur * 0.5f / q.Schwerpunkt:0.00} g), Gegenstände {items}, Rezept {rezept}, Modell {modell} ({knoten}), Teile {teile}");
    }
}

public static partial class TestRunner
{
    // Lord 15.12. „erstes Auto“; Master v19 Kap. 11h (Geländewagen), 11i (Teile); Lord-Regel: keine Marken/Logos
    private static void GelaendewagenWerteUndModell()
    {
        var g = VehicleDef.Gelaendewagen; var q = VehicleDef.Quad;
        bool werte = g.Raeder == 4 && g.Allrad && g.Klasse == VehicleClass.Gelaendewagen && g.MasseKg > q.MasseKg * 3f && g.Stauraum > q.Stauraum
            && g.Treibstoff && g.SitzX < -0.2f && g.Spur * 0.5f / g.Schwerpunkt > 1.0f && VehicleDef.All.ContainsKey("gelaendewagen");
        var ids = new[] { "gelaendewagen", "fahrgestell_4x4", "autozubehoer", "autorad", "automotor" };
        bool items = ids.All(i => Inventory.Defs.ContainsKey(i) && LordSurvival.World.Trade.Value.ContainsKey(i) && Craft.All.Any(r => r.Out.id == i)) && Player.Usable.Contains("gelaendewagen");
        var rg = Craft.All.First(r => r.Out.id == "gelaendewagen");
        bool rezept = rg.Station == StationKind.Werkbank && rg.In.Any(x => x.id == "autorad" && x.n == 4) && rg.In.Any(x => x.id == "automotor") && rg.In.Any(x => x.id == "batterie");
        bool modell = false; string info = "Modell fehlt";
        if (ResourceLoader.Exists(g.Modell))
        {
            var n = GD.Load<PackedScene>(g.Modell).Instantiate<Node3D>();
            var namen = new[] { "Rad_VL", "Rad_VR", "Rad_HL", "Rad_HR", "Lenkrad", "Griff_L", "Griff_R", "Sitz" };
            var fehlt = namen.Where(x => n.FindChild(x, true, false) == null).ToList();
            Vector3 P(string x) { var o = (Node3D)n.FindChild(x, true, false); var t = o.Transform; for (var p = o.GetParent() as Node3D; p != null && p != n; p = p.GetParent() as Node3D) t = p.Transform * t; return t.Origin; }
            // Marke entfernt: keine Knoten/Bilder mit Markennamen, kein Emblem/Kennzeichen
            var alle = n.FindChildren("*", "", true, false).Select(x => x.Name.ToString().ToLowerInvariant()).ToList();
            bool marke = !alle.Any(x => x.Contains("niva") || x.Contains("lada") || x.Contains("badge") || x.Contains("number_plate"))
                && !System.IO.Directory.GetFiles(ProjectSettings.GlobalizePath("res://assets/fahrzeuge/gelaendewagen")).Any(f => f.ToLowerInvariant().Contains("niva"));
            if (fehlt.Count == 0)
            {
                float rs = P("Rad_VL").DistanceTo(P("Rad_HL")), spur = P("Rad_VL").DistanceTo(P("Rad_VR")), rr = P("Rad_VL").Y;
                var lr = P("Lenkrad"); var sitz = P("Sitz");
                bool fahrer = lr.X < -0.2f && sitz.X < -0.2f && lr.Z < sitz.Z;   // links vorn
                modell = MathF.Abs(rs - g.Radstand) < 0.03f && MathF.Abs(spur - g.Spur) < 0.03f && MathF.Abs(rr - g.Radradius) < 0.02f && fahrer && marke
                    && MathF.Abs(sitz.X - g.SitzX) < 0.05f;
                info = $"Radstand {rs:0.000}, Spur {spur:0.000}, Radradius {rr:0.000}, Fahrer links {fahrer}, Sitz x {sitz.X:0.00}, ohne Marke {marke}";
            }
            else info = "fehlend: " + string.Join(",", fehlt);
            n.Free();
        }
        Check("Geländewagen: Werte (Allrad, Masse, Kippgrenze), Gegenstände/Rezept, Modell (Maße, Fahrer links, ohne Marke)", werte && items && rezept && modell,
            $"Werte {werte}, Gegenstände {items}, Rezept {rezept}, Modell {modell} ({info})");
    }
}

public static partial class TestRunner
{
    // Lord 15.12. PFLICHT: Gelände verformt sich beim Durchfahren, Festfahren möglich (Plan Schritt 5, Master v19 Kap. 11b)
    private static void SpurrillenUndFestfahren()
    {
        var k = new SpurKarte(); int neu = 0; k.Neu = _ => neu++;
        // fester Boden: keine Spur; weich trocken flach; weich nass tief; Schlupf gräbt
        float fest = SpurKarte.Einsinken(3000f, 0.185f, 0.05f, 1f, 0f), trocken = SpurKarte.Einsinken(3000f, 0.185f, 1f, 0f, 0f), nass = SpurKarte.Einsinken(3000f, 0.185f, 1f, 1f, 0f);
        float graben = SpurKarte.Einsinken(3000f, 0.185f, 1f, 1f, 1f);
        bool einsinken = fest == 0f && trocken > 0f && trocken < 0.03f && nass > 0.08f && graben > nass && graben <= SpurKarte.MaxTiefe;
        // Karte: Rille mit Profil, nur vertiefen, über Kachelgrenzen (auch negativ)
        k.Druecken(-0.05f, 10f, 0.4f, 0.10f);   // breite Spur (Traktorreifen) über die Kachelgrenze x = 0
        float mitte = k.Tiefe(-0.05f, 10f), rand = k.Tiefe(-0.05f + 0.07f, 10f), daneben = k.Tiefe(1f, 10f);
        k.Druecken(-0.05f, 10f, 0.4f, 0.03f);
        bool karte = mitte > 0.08f && rand < mitte && rand > 0f && daneben == 0f && MathF.Abs(k.Tiefe(-0.05f, 10f) - mitte) < 1e-4f && k.Anzahl == 2 && neu == 2;
        // Wirkung: tiefe nasse Spur bremst stark und rutscht; Festfahren: Rollwiderstand übersteigt die übertragbare Zugkraft
        var (r0, h0) = SpurKarte.Wirkung(0f, 1f); var (r1, h1) = SpurKarte.Wirkung(0.2f, 1f);
        float haftung = VierradPhysik.Untergrund(1f, 1f, 1f) * h1;
        bool fest2 = r0 == 0f && h0 == 1f && r1 > haftung;   // auf allen vier Rädern: Widerstand > Antrieb → steckt fest (ohne Hilfe)
        // Bild: 64-m-Fenster über die Kachelgrenze, Tiefe im Fenster = Karte (Shader liest spur_tex)
        var bild = new SpurBild(); bild.Setze(k); bild.FensterUm(new Vector3(-0.05f, 0f, 10f)); bild.Fuelle();
        float imBild = bild.TiefeImBild(-0.05f, 10f), karteZelle = k.Tiefe(-0.0625f, 10.0625f);
        bool bildOk = MathF.Abs(imBild - karteZelle) < 0.0015f && imBild > 0.05f && bild.TiefeImBild(1f, 10f) == 0f && bild.Fuellungen == 1;
        bild.Free();
        // Regel R (Code-QS 15.12.): Fahrt über weichen Boden belegt keinen Speicher – Kachel-Vorrat, weit entfernte Kacheln werden wiederverwendet
        var k2 = new SpurKarte(); k2.Druecken(0.1f, 0.1f, 0.3f, 0.05f);
        long b0 = System.GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 4000; i++) { float x = i * 1.0f; k2.Druecken(x, 5f, 0.3f, 0.06f); k2.Druecken(x, 6.5f, 0.3f, 0.06f); }   // 4 km geradeaus = 125 Kacheln
        long beleg = System.GC.GetAllocatedBytesForCurrentThread() - b0;
        bool vorrat = beleg == 0 && k2.Anzahl <= SpurKarte.MaxKacheln && k2.Tiefe(3999f, 5f) > 0.04f && k2.Tiefe(0.1f, 0.1f) == 0f;
        Check("Spurrillen: 4 km Fahrt über weichen Boden ohne Speicherbelegung (Kachel-Vorrat, Wiederverwendung)", vorrat,
            $"Belegung {beleg} B, Kacheln {k2.Anzahl}/{SpurKarte.MaxKacheln}, Spur am Ende {k2.Tiefe(3999f, 5f) * 100f:0.0} cm, Start wiederverwendet {k2.Tiefe(0.1f, 0.1f) == 0f}");
        Check("Spurrillen und Festfahren: Einsinken nach Boden/Nässe/Schlupf, Rillenprofil, Kacheln, Widerstand > Haftung, Shader-Fenster", einsinken && karte && fest2 && bildOk,
            $"Einsinken fest {fest * 100f:0.0} / trocken {trocken * 100f:0.0} / nass {nass * 100f:0.0} / graben {graben * 100f:0.0} cm; Rille Mitte {mitte * 100f:0.0} Rand {rand * 100f:0.0} cm, Kacheln {k.Anzahl}; 20 cm nass: Widerstand {r1:0.00}·Fz, Haftung {haftung:0.00}·Fz; Fenster {imBild * 100f:0.0} cm (Karte {karteZelle * 100f:0.0})");
    }
}

public static partial class TestRunner
{
    // Lord 17.12. privates Fundauto Olds 442 (Lizenz ROT, Workshop 3850723710): Werte, Modellknoten, Maße, nur Fundauto (nicht herstellbar/handelbar), nicht im Export
    private static void Olds442WerteUndModell()
    {
        var o = VehicleDef.Olds442;
        bool werte = o.Raeder == 4 && !o.Allrad && o.Treibstoff && o.SitzX < -0.2f && o.Spur * 0.5f / o.Schwerpunkt > 1.2f && VehicleDef.All.ContainsKey("olds442")
            && o.Radradius > 0.3f && o.Radstand > 2.7f && o.Radstand < 3.0f;
        bool privat = Inventory.Defs.ContainsKey("olds442") && Player.Usable.Contains("olds442") && !Craft.All.Any(r => r.Out.id == "olds442") && !LordSurvival.World.Trade.Value.ContainsKey("olds442");
        var cfg = System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"), "export_presets.cfg");
        bool export = System.IO.File.Exists(cfg) && System.IO.File.ReadAllText(cfg).Contains("assets/fahrzeuge/olds442/*");
        bool rot = System.IO.File.Exists(System.IO.Path.Combine(ProjectSettings.GlobalizePath("res://"), "assets/fahrzeuge/olds442/LIZENZ_ROT.txt"));
        bool modell = true; string info = "Modell nicht im Projekt (Export für andere)";
        if (ResourceLoader.Exists(o.Modell))
        {
            modell = false;
            var n = GD.Load<PackedScene>(o.Modell).Instantiate<Node3D>();
            var namen = new[] { "Rad_VL", "Rad_VR", "Rad_HL", "Rad_HR", "Lenkrad", "Griff_L", "Griff_R", "Sitz", "Haube", "Karosserie" };
            var fehlt = namen.Where(x => n.FindChild(x, true, false) == null).ToList();
            Vector3 P(string x) { var t0 = (Node3D)n.FindChild(x, true, false); var t = t0.Transform; for (var p = t0.GetParent() as Node3D; p != null && p != n; p = p.GetParent() as Node3D) t = p.Transform * t; return t.Origin; }
            if (fehlt.Count == 0)
            {
                float rs = P("Rad_VL").DistanceTo(P("Rad_HL")), spur = P("Rad_VL").DistanceTo(P("Rad_VR")), rr = P("Rad_VL").Y;
                bool vorn = P("Rad_VL").Z < P("Rad_HL").Z;
                bool fahrer = P("Lenkrad").X < -0.2f && P("Sitz").X < -0.2f && P("Lenkrad").Z < P("Sitz").Z;
                bool drehfrei = new[] { "Rad_VL", "Rad_VR", "Rad_HL", "Rad_HR" }.All(x => ((Node3D)n.FindChild(x, true, false)).Transform.Basis.IsEqualApprox(Basis.Identity));   // Spiel dreht/lenkt den Knoten selbst
                modell = MathF.Abs(rs - o.Radstand) < 0.03f && MathF.Abs(spur - o.Spur) < 0.03f && MathF.Abs(rr - o.Radradius) < 0.01f && vorn && fahrer && drehfrei && MathF.Abs(P("Sitz").X - o.SitzX) < 0.05f;
                info = $"Radstand {rs:0.000}, Spur {spur:0.000}, Radmitte-Höhe {rr:0.000} (Reifen berühren y=0), vorn −Z {vorn}, Fahrer links {fahrer}, Knoten ohne Eigendrehung {drehfrei}";
            }
            else info = "fehlend: " + string.Join(",", fehlt);
            n.Free();
        }
        Check("Olds 442 (privat, ROT): Werte, nur Fundauto, nicht im Export, Modell (Räder/Sitz/Lenkrad/Maße)", werte && privat && export && rot && modell,
            $"Werte {werte}, privat (nicht herstellbar/handelbar) {privat}, Exportausschluss {export}, Lizenzvermerk {rot}, Modell {modell} ({info})");
    }
}
