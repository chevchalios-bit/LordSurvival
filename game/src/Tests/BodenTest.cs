using System;
using System.Collections.Generic;
using System.Text.Json;
using LordSurvival.Save;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Plan Graben/Bodenphysik G1: Bodenarten-Tabelle, Schichtprofil deterministisch, Speichern und Laden der Grabungen (bisher nur im Rauchtest).</summary>
public static partial class TestRunner
{
    private static void BodenArtenUndGrabenSpeichern()
    {
        // Tabelle: Nässe senkt Tragkraft und Haftung von Humus und Lehm, Fels bleibt tragfähig, Sand liegt dazwischen
        bool tabelle = Boden.Tragkraft(BodenArt.Humus, 1f) < Boden.Tragkraft(BodenArt.Humus, 0f)
            && Boden.Haftung(BodenArt.Lehm, 1f) < Boden.Haftung(BodenArt.Lehm, 0f)
            && Boden.Tragkraft(BodenArt.Fels, 1f) >= 0.99f && Boden.Haftung(BodenArt.Fels, 1f) > Boden.Haftung(BodenArt.Lehm, 1f)
            && Boden.Haftung(BodenArt.Sand, 1f) > Boden.Haftung(BodenArt.Humus, 1f)
            && Boden.Tragkraft(BodenArt.Lehm, 5f) == Boden.Tragkraft(BodenArt.Lehm, 1f);

        // Ressourcen: je Art eine Item-ID, Umkehr stimmt, Menge wächst mit dem Volumen
        bool items = true;
        foreach (BodenArt a in Enum.GetValues<BodenArt>()) items &= !string.IsNullOrEmpty(Boden.ItemId(a)) && Boden.ArtVonItem(Boden.ItemId(a)) == a && Boden.ItemMenge(a, 2f) == 2f * Boden.ItemMenge(a, 1f);
        tabelle &= items && Boden.ArtVonItem("holz") == null;

        // Profil: gleiche Welt, gleiche Arten; alle vier Arten kommen vor; Abfrage ändert die Höhen nicht
        var w1 = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        var w2 = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        ulong hashVor = w1.FinalHeightHash();
        var seen = new HashSet<BodenArt>(); int same = 0, n = 0;
        for (float x = -w1.Half + 40f; x < w1.Half - 40f; x += 97f)
            for (float z = -w1.Half + 40f; z < w1.Half - 40f; z += 97f)
            { var a = Boden.An(w1, x, z); seen.Add(a); n++; if (a == Boden.An(w2, x, z)) same++; }
        bool profil = same == n && seen.Count == 4 && w1.FinalHeightHash() == hashVor;

        // Speichern und Laden der Grabungen: Graben, in SaveData (JSON wie der Spielstand), in frischer Welt wie ApplyWorldChanges anwenden
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        float fx = 120f, fz = -80f;
        for (int k = 0; k < 6; k++) w.Dig(fx, fz, 0.4f, out _, out _);
        var (vi, vj) = w.VertexOf(fx, fz);
        float tiefe = w.DugDepth(vi, vj);
        var d = new SaveData();
        foreach (var (k, v) in w.Edits) d.TerrainEdits[k] = v;
        foreach (var c in w.DugHoles) d.DugHoles.Add(c);
        var opts = new JsonSerializerOptions { IncludeFields = true };
        var back = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(d, opts), opts);
        var frisch = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        float vorLaden = frisch.HeightAtIndex(vi, vj);
        foreach (var (k, h) in back.TerrainEdits) frisch.SetHeightAtIndex(k % frisch.N, k / frisch.N, frisch.PadAt(k) is float pad ? MathF.Min(h, pad) : h);
        foreach (var c in back.DugHoles) frisch.SetDugHole(c);
        bool laden = tiefe > 1.5f && MathF.Abs(frisch.HeightAtIndex(vi, vj) - w.HeightAtIndex(vi, vj)) < 1e-4f
            && frisch.DugDepth(vi, vj) > 1.5f && vorLaden > frisch.HeightAtIndex(vi, vj) + 1.5f && frisch.Edits.Count == w.Edits.Count;
        // unberührte Welt bleibt bit-gleich: Hash ohne Grabung gleich dem Hash vor dem Laden fremder Edits
        bool bitgleich = new WorldGen(new WorldConfig { Seed = "LORD-16" }).FinalHeightHash() == hashVor;

        Check("Boden: Tabelle Humus/Lehm/Sand/Fels, Profil deterministisch, Graben speichern und laden, Seed bit-gleich", tabelle && profil && laden && bitgleich,
            $"Tabelle {tabelle}, Profil {profil} ({seen.Count} Arten in {n} Proben), Laden {laden} (Tiefe {tiefe:0.0} m, {w.Edits.Count} Punkte), bit-gleich {bitgleich}");
    }

    // Plan Graben G2: Aufschütten (Delta wie Graben), Grenzen, Items vorhanden
    private static void ErdeAufschuetten()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        float fx = 150f, fz = 60f;
        var (vi, vj) = w.VertexOf(fx, fz);
        float h0 = w.HeightAtIndex(vi, vj);
        for (int k = 0; k < 4; k++) w.Dig(fx, fz, 0.4f, out _, out _);
        float tief = w.HeightAtIndex(vi, vj);
        int f = 0; var res = WorldGen.FillResult.Filled;
        while (f < 100 && res == WorldGen.FillResult.Filled) { res = w.Fill(fx, fz, 0.25f, out _, out _); f++; }
        float oben = w.HeightAtIndex(vi, vj);
        bool zurueck = tief < h0 - 1.5f && res == WorldGen.FillResult.TooHigh && MathF.Abs(oben - (h0 + 6f)) < 0.3f && w.Edits.ContainsKey(vj * w.N + vi);
        bool items = LordSurvival.Actors.Inventory.Defs.ContainsKey("erde") && LordSurvival.Actors.Inventory.Defs.ContainsKey("sand") && LordSurvival.Actors.Inventory.Defs.ContainsKey("lehm");
        Check("Aufschütten: Delta wie Graben, Grenze +6 m, Items Erde/Sand/Lehm", zurueck && items, $"Ursprung {h0:0.00}, gegraben {tief:0.00}, aufgeschüttet bis {oben:0.00} nach {f} Schüben ({res}), Items {items}");
    }
}
