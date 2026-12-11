using System;
using System.IO;
using System.Linq;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Testwerkzeuge (src/Testwerkzeuge/): feste Testwelt, Fehlerlogger, Änderungsprotokoll, Spielstand-Sicherung.</summary>
public static partial class TestRunner
{
    /// <summary>Testwelt: Dorf und Hof gefunden, bei gleichem Seed gleich, Start nicht im Hindernis, zwischen beiden und nah genug.</summary>
    private static void TestweltFest()
    {
        var a = new WorldGen(new WorldConfig { Seed = Main.TestweltSeed });
        var b = new WorldGen(new WorldConfig { Seed = Main.TestweltSeed });
        var (d1, h1) = Main.TestweltOrte(a);
        var (d2, h2) = Main.TestweltOrte(b);
        var s1 = Main.TestweltStartplatz(a, d1, h1);
        var s2 = Main.TestweltStartplatz(b, d2, h2);
        bool gleich = d1.Id == d2.Id && h1?.Id == h2?.Id && s1 == s2;
        bool frei = !a.Obstacles.Inside(s1.X, s1.Y, 0.6f);
        float zumDorf = s1.DistanceTo(d1.Pos) - d1.Radius, zumHof = h1 == null ? float.MaxValue : s1.DistanceTo(h1.Pos) - h1.Radius;
        bool nah = h1 != null && zumDorf <= 300 && zumHof <= 300;
        Check("Testwelt: fester Startplatz zwischen Dorf und Hof (gleicher Seed → gleich, nicht im Hindernis, beide ≤ 300 m)", gleich && frei && nah,
            string.Format(De, "Dorf {0} ({1} Gebäude), Hof {2}, Start {3:0}/{4:0}, Dorfrand {5:0} m, Hofrand {6:0} m{7}{8}",
                d1.Name, d1.Buildings.Count, h1?.Name ?? "FEHLT", s1.X, s1.Y, zumDorf, zumHof, gleich ? "" : ", ABWEICHEND", frei ? "" : ", IM HINDERNIS"));
    }

    /// <summary>Nachtlauf-Welt (11.12.): ls-gen-3.1 oder neuer, unterstützt, baut dieselbe Testwelt mit den angemeldeten POI-Arten; Spielerwelten bleiben auf 3.0.</summary>
    private static void NachtlaufWeltStand()
    {
        string g = Main.NachtlaufGeneratorWahl();
        var w = new WorldGen(new WorldConfig { Seed = Main.TestweltSeed, Generator = g });
        var alt = new WorldGen(new WorldConfig { Seed = Main.TestweltSeed });
        int neu = w.Settlements.SelectMany(s => s.Buildings).Count(b => PoiBlocks.Handles(w, b.Kind) && !PoiBlocks.Handles(b.Kind));
        Check("Nachtlauf-Welt: aktueller Weltstand (≥ ls-gen-3.1), Spielerwelten bleiben ls-gen-3.0",
            WorldConfig.Supported.Contains(g) && new WorldConfig { Generator = g }.AtLeast("ls-gen-3.1") && alt.Cfg.Generator == "ls-gen-3.0" && WorldConfig.GeneratorVersion == "ls-gen-3.0" && neu > 0,
            $"Nachtlauf {g}, Spielerwelt {alt.Cfg.Generator}, {neu} Gebäude aus angemeldeten Arten (3.0: 0)");
    }

    /// <summary>Fehlerlogger: Warnungen nicht, Fehler ja, Warteschlange auf 64 begrenzt (auch bei Fehlerflut kein Speicherwachstum).</summary>
    private static void FehlerLoggerGrenzen()
    {
        var l = new FehlerLogger();
        l._LogError("f", "datei.cs", 1, "warnung", "", false, (int)Logger.ErrorType.Warning, null);
        int nachWarnung = l.Eingang.Count;
        l._LogError("f", "datei.cs", 2, "code", "Begründung", false, (int)Logger.ErrorType.Error, null);
        l.Eingang.TryPeek(out var erster);
        for (int k = 0; k < 500; k++) l._LogError("f", "datei.cs", 3, "flut " + k, "", false, (int)Logger.ErrorType.Script, null);
        int n = l.Eingang.Count;
        l.Free();
        Check("Fehlerberichte: Logger nimmt Fehler, keine Warnungen, Warteschlange ≤ 64", nachWarnung == 0 && n == 64 && erster.text.Contains("Begründung") && erster.ort == "datei.cs:2 f",
            $"nach Warnung {nachWarnung}, nach Flut {n}, erster „{erster.text.Replace("\n", " / ")}“ @ {erster.ort}");
    }

    /// <summary>Änderungsprotokoll: für die laufende Version (oder „Nächste Version“) ein Abschnitt mit Punkten vorhanden und eingebettet.</summary>
    private static void AenderungsprotokollDa()
    {
        string a = Main.Aenderungen(Main.Version);
        string n = Main.Aenderungen("Nächste Version");
        Check("Änderungsprotokoll: Abschnitt für die laufende Version eingebettet (game/data/aenderungen.md)", a != null && a.Contains('•'),
            $"{Main.Version}: {(a == null ? "FEHLT" : a.Split('\n').Length + " Punkte")}, Nächste Version: {(n == null ? "keiner" : n.Split('\n').Length + " Punkte")}");
    }

    /// <summary>Sicherung vor neuer Version: Ordnerbaum vollständig kopiert.</summary>
    private static void SpielstandSicherungKopie()
    {
        string root = Path.Combine(Path.GetTempPath(), "ls_sicherung_test_" + System.Environment.ProcessId);
        try
        {
            string von = Path.Combine(root, "saves"), nach = Path.Combine(root, "kopie");
            Directory.CreateDirectory(Path.Combine(von, "welt_a"));
            File.WriteAllText(Path.Combine(von, "welt_a", "stand_1.json"), "{\"a\":1}");
            File.WriteAllText(Path.Combine(von, "letzte.txt"), "welt_a");
            Main.KopiereOrdner(von, nach);
            bool ok = File.ReadAllText(Path.Combine(nach, "welt_a", "stand_1.json")) == "{\"a\":1}" && File.Exists(Path.Combine(nach, "letzte.txt"));
            Check("Spielstand-Sicherung vor neuer Version: Ordnerbaum vollständig kopiert", ok, ok ? "2 Dateien, 1 Unterordner" : "UNVOLLSTÄNDIG");
        }
        finally { try { Directory.Delete(root, true); } catch { } }
    }
}
