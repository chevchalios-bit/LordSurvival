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
        float hx = w.Height(fx, fz);
        var d = new SaveData();
        foreach (var (k, v) in w.Edits) d.TerrainEdits[k] = v;
        foreach (var (k, v) in w.DetailEdits()) d.TerrainDetail[k] = v;
        foreach (var c in w.DugHoles) d.DugHoles.Add(c);
        var opts = new JsonSerializerOptions { IncludeFields = true };
        var back = JsonSerializer.Deserialize<SaveData>(JsonSerializer.Serialize(d, opts), opts);
        var frisch = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        float vorLaden = frisch.Height(fx, fz);
        foreach (var (k, h) in back.TerrainEdits) frisch.SetHeightAtIndex(k % frisch.N, k / frisch.N, frisch.PadAt(k) is float pad ? MathF.Min(h, pad) : h);
        foreach (var (k, h) in back.TerrainDetail) frisch.SetDetailByKey(k, h);
        foreach (var c in back.DugHoles) frisch.SetDugHole(c);
        bool laden = tiefe > 1.5f && MathF.Abs(frisch.Height(fx, fz) - hx) < 1e-4f
            && frisch.DugDepth(vi, vj) > 1.5f && vorLaden > frisch.Height(fx, fz) + 1.5f && frisch.EditCount == w.EditCount;
        // unberührte Welt bleibt bit-gleich: Hash ohne Grabung gleich dem Hash vor dem Laden fremder Edits
        bool bitgleich = new WorldGen(new WorldConfig { Seed = "LORD-16" }).FinalHeightHash() == hashVor;

        Check("Boden: Tabelle Humus/Lehm/Sand/Fels, Profil deterministisch, Graben speichern und laden, Seed bit-gleich", tabelle && profil && laden && bitgleich,
            $"Tabelle {tabelle}, Profil {profil} ({seen.Count} Arten in {n} Proben), Laden {laden} (Tiefe {tiefe:0.0} m, {w.EditCount} Punkte), bit-gleich {bitgleich}");
    }

    // Plan Graben G2: Aufschütten (Delta wie Graben), Grenzen, Items vorhanden
    private static void ErdeAufschuetten()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        float fx = 150f, fz = 60f;
        var (vi, vj) = w.VertexOf(fx, fz);
        float h0 = w.Height(fx, fz);
        for (int k = 0; k < 4; k++) w.Dig(fx, fz, 0.4f, out _, out _);
        float tief = w.Height(fx, fz);
        // 1-m-Raster: nur der Punkt und seine 1-m-Zellen ändern sich, 2,5 m weiter bleibt das Gelände wie im Generator
        float nahe = w.Height(fx + 2.5f, fz), nahe0 = new WorldGen(new WorldConfig { Seed = "LORD-16" }).Height(fx + 2.5f, fz);
        float halb = w.Height(fx + 0.5f, fz);
        bool raster = MathF.Abs(nahe - nahe0) < 1e-4f && halb < h0 - 0.4f && halb > tief + 0.01f
            && w.ChunkHasDetail((int)((fx + w.Half) / 64f), (int)((fz + w.Half) / 64f), 64f) && !w.ChunkHasDetail(0, 0, 64f);
        int f = 0; var res = WorldGen.FillResult.Filled;
        while (f < 4000 && res == WorldGen.FillResult.Filled) { res = w.Fill(fx, fz, 0.25f, out _, out _); f++; }
        float oben = w.Height(fx, fz);
        bool zurueck = tief < h0 - 1.5f && res == WorldGen.FillResult.TooHigh && MathF.Abs(oben - w.BuildMaxY) < 0.3f && w.EditCount > 0;
        bool items = LordSurvival.Actors.Inventory.Defs.ContainsKey("erde") && LordSurvival.Actors.Inventory.Defs.ContainsKey("sand") && LordSurvival.Actors.Inventory.Defs.ContainsKey("lehm");
        Check("Aufschütten: Delta wie Graben, Grenze Baugrenze, Items Erde/Sand/Lehm", zurueck && items && raster, $"Ursprung {h0:0.00}, gegraben {tief:0.00}, aufgeschüttet bis {oben:0.00} nach {f} Schüben ({res}), Items {items}, 1-m-Raster {raster} (Nachbar {nahe:0.00}/{nahe0:0.00}, Mitte {halb:0.00})");
    }

    // Plan Graben G3: Fahrzeug-Haftung nach Bodenart und Nässe, Fahrbahn fest
    private static void FahrzeugHaftungBodenart()
    {
        var v = new LordSurvival.Vehicles.Vehicle();
        BodenArt art = BodenArt.Lehm; float strasse = 0f;
        v.BodenAn = _ => (art, strasse);
        Godot.Vector3 p = default;
        float Haft(BodenArt a, float str, float nass) { art = a; strasse = str; v.Naesse = nass; return v.BodenHaftung(p); }
        bool nassSchlechter = Haft(BodenArt.Lehm, 0f, 1f) < Haft(BodenArt.Lehm, 0f, 0f) - 0.3f;
        bool lehmRutschiger = Haft(BodenArt.Lehm, 0f, 1f) < Haft(BodenArt.Sand, 0f, 1f) && Haft(BodenArt.Lehm, 0f, 1f) < Haft(BodenArt.Fels, 0f, 1f);
        bool strasseFest = Haft(BodenArt.Lehm, 1f, 1f) > 0.8f && Haft(BodenArt.Lehm, 1f, 0f) > 0.99f;
        bool weich = v.Weichheit(p) < 0.1f && Haft(BodenArt.Humus, 0f, 1f) < Haft(BodenArt.Humus, 0f, 0f);
        art = BodenArt.Humus; strasse = 0f; v.Naesse = 1f; float weichNass = v.Weichheit(p); v.Naesse = 0f; float weichTrocken = v.Weichheit(p);
        bool weichheit = weichNass > weichTrocken + 0.2f && weichNass > 0.5f;
        Check("Fahrzeug: Haftung und Weichheit nach Bodenart und Nässe, Fahrbahn fest", nassSchlechter && lehmRutschiger && strasseFest && weichheit,
            $"Lehm nass {Haft(BodenArt.Lehm, 0f, 1f):0.00} / trocken {Haft(BodenArt.Lehm, 0f, 0f):0.00}, Sand nass {Haft(BodenArt.Sand, 0f, 1f):0.00}, Fels nass {Haft(BodenArt.Fels, 0f, 1f):0.00}, Fahrbahn nass {Haft(BodenArt.Lehm, 1f, 1f):0.00}, Weichheit Humus nass {weichNass:0.00} / trocken {weichTrocken:0.00}");
    }
}
