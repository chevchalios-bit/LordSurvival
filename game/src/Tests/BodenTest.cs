using System;
using System.Linq;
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
        // Tiefenprofil: in 0–40 m kommen alle 5 Bodenarten vor, Erz an vielen Stellen, am Wasser mehr Sand/Kies als weit weg
        var tief = new HashSet<BodenArt>(); int erzeTreffer = 0, erzProben = 0; var erzArten = new HashSet<string>();
        float sandNah = 0, sandFern = 0, kiesNah = 0, kiesFern = 0; int nah = 0, fern = 0;
        for (float x = -w1.Half + 40f; x < w1.Half - 40f; x += 61f)
            for (float z = -w1.Half + 40f; z < w1.Half - 40f; z += 61f)
            {
                for (float t = 0.2f; t < 40f; t += 1.5f)
                {
                    tief.Add(Boden.SchichtAm(w1, x, z, t)); erzProben++;
                    var e = Boden.ErzAm(w1, x, z, t); if (e != null) { erzeTreffer++; erzArten.Add(e.Id); }
                }
                float dW = Boden.GewaesserAbstand(w1, x, z);
                if (dW < 15f) { nah++; sandNah += Boden.Dicken(w1, x, z, BodenArt.Sand); kiesNah += Boden.Dicken(w1, x, z, BodenArt.Kies); }
                else if (dW >= 50f) { fern++; sandFern += Boden.Dicken(w1, x, z, BodenArt.Sand); kiesFern += Boden.Dicken(w1, x, z, BodenArt.Kies); }
            }
        // Biome: nicht jedes Erz überall, Gold nur in schweren Biomen, Kohle im Buchenwald
        var proBiom = new Dictionary<Biome, HashSet<string>>();
        for (float x = -w1.Half + 40f; x < w1.Half - 40f; x += 53f)
            for (float z = -w1.Half + 40f; z < w1.Half - 40f; z += 53f)
            {
                var bi = Boden.BiomAn(w1, x, z); if (!proBiom.TryGetValue(bi, out var hs)) proBiom[bi] = hs = new HashSet<string>();
                for (float t = 2f; t < 120f; t += 3f) { var e = Boden.ErzAm(w1, x, z, t); if (e != null) hs.Add(e.Id); }
            }
        bool biomOk = proBiom.Count >= 2;
        foreach (var (bi, hs) in proBiom) biomOk &= hs.Count < Boden.Erze.Length && (bi != Biome.Buchenwald || (!hs.Contains("golderz") && !hs.Contains("silbererz") && !hs.Contains("salpeter")));
        string biomText = string.Join(", ", proBiom.Select(kv => $"{kv.Key} {kv.Value.Count}"));
        bool tiefenprofil = biomOk && tief.Count == 5 && erzeTreffer > 0 && erzArten.Count >= 8 && Boden.Erze.Length >= 15;
        bool ufer = nah == 0 || fern == 0 || (sandNah / nah > sandFern / fern && kiesNah / nah > kiesFern / fern);
        bool profil = same == n && seen.Count >= 3 && tiefenprofil && ufer && w1.FinalHeightHash() == hashVor;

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
            $"Tabelle {tabelle}, Profil {profil} (Oberfläche {seen.Count} Arten in {n} Proben, Tiefe {tief.Count} Arten, Erz {erzeTreffer}/{erzProben} Proben, {erzArten.Count} Erzarten, Erzarten je Biom [{biomText}], Ufer nah/fern: Sand {(nah > 0 ? sandNah / nah : 0):0.0}/{(fern > 0 ? sandFern / fern : 0):0.0} m, Kies {(nah > 0 ? kiesNah / nah : 0):0.0}/{(fern > 0 ? kiesFern / fern : 0):0.0} m, {nah}/{fern} Stellen), Laden {laden} (Tiefe {tiefe:0.0} m, {w.EditCount} Punkte), bit-gleich {bitgleich}");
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
