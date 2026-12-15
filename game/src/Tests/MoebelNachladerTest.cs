using System.Collections.Generic;
using Godot;
using LordSurvival.Render;

namespace LordSurvival.Tests;

/// <summary>LP-20 (TA 10.12.): Möbel werden erst in Hausnähe geladen und jenseits von 75 m wieder freigegeben;
/// die Szene fällt aus dem Cache, sobald kein Haus sie mehr nutzt (dann gibt Godot Netz und Texturen frei).</summary>
public static class MoebelNachladerTest
{
    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        const string datei = "beistelltisch";
        if (!ResourceLoader.Exists($"res://assets/moebel_muster/{datei}.glb")) { res.Add(("MoebelNachladen", true, "übersprungen: kein Möbelmodell")); return res; }
        var haus = new Node3D { Position = new Vector3(200, 0, 0) };
        MoebelNachlader.Anmelden(haus, datei, new Transform3D(Basis.Identity, new Vector3(1, 0, 2)));
        MoebelNachlader.Anmelden(haus, datei, new Transform3D(Basis.Identity, new Vector3(3, 0, 2)));
        int vorher = haus.GetChildCount();
        MoebelNachlader.Takt(new Vector3(200, 2, 100), true);   // ~98 m weg
        int fern = haus.GetChildCount();
        MoebelNachlader.Takt(new Vector3(200, 2, 30), true);    // ~28 m
        int nah = haus.GetChildCount(); int cacheNah = MoebelNachlader.SzenenImCache;
        float sicht = haus.GetChildCount() > 0 && haus.GetChild(0).FindChildren("*", "GeometryInstance3D", true, false) is { Count: > 0 } g ? ((GeometryInstance3D)g[0]).VisibilityRangeEnd : -1;
        MoebelNachlader.Takt(new Vector3(200, 2, 70), true);    // 68 m: Spanne, bleibt
        int spanne = MoebelNachlader.HaeuserGeladen;
        MoebelNachlader.Takt(new Vector3(200, 2, 90), true);    // 88 m: frei
        int cacheFern = MoebelNachlader.SzenenImCache, geladenFern = MoebelNachlader.HaeuserGeladen;
        MoebelNachlader.Vergessen(haus); haus.Free();
        bool ok = vorher == 0 && fern == 0 && nah == 2 && cacheNah == 1 && sicht == 40f && spanne == 1 && cacheFern == 0 && geladenFern == 0;
        res.Add(("MoebelNachladen", ok, $"angemeldet {vorher}, fern {fern}, nah {nah} (Cache {cacheNah}, Sicht {sicht} m), 68 m geladen {spanne}, 88 m Cache {cacheFern}"));
        // Abbruch mitten im Laden: Cache-Eintrag ohne Nutzer darf nach Verlassen der Reichweite nicht stehen bleiben
        var h2 = new Node3D { Position = new Vector3(400, 0, 0) };
        MoebelNachlader.Anmelden(h2, datei, new Transform3D(Basis.Identity, Vector3.Zero));
        MoebelNachlader.TestCacheFuellen(datei, GD.Load<PackedScene>($"res://assets/moebel_muster/{datei}.glb"));
        MoebelNachlader.TestWartet(h2, true);
        int cacheVor = MoebelNachlader.SzenenImCache;
        MoebelNachlader.Takt(new Vector3(400, 2, 200), true);   // 198 m: weit weg
        int cacheNach = MoebelNachlader.SzenenImCache;
        MoebelNachlader.Vergessen(h2); h2.Free();
        res.Add(("MoebelNachladen Abbruch räumt Cache", cacheVor == 1 && cacheNach == 0, $"Cache vorher {cacheVor}, nachher {cacheNach}"));
        // Aufbau verteilt über Bilder: 60 Teile, nicht blockierend, Cache vorgefüllt; am Ende alle da, danach fern → Cache leer
        var h3 = new Node3D { Position = new Vector3(600, 0, 0) };
        for (int i = 0; i < 60; i++) MoebelNachlader.Anmelden(h3, datei, new Transform3D(Basis.Identity, new Vector3(i * 0.2f, 0, 0)));
        MoebelNachlader.TestCacheFuellen(datei, GD.Load<PackedScene>($"res://assets/moebel_muster/{datei}.glb"));
        int ticks = 0; int ersterTick = -1;
        while (h3.GetChildCount() < 60 && ticks < 500) { MoebelNachlader.Takt(new Vector3(600, 2, 20)); ticks++; if (ersterTick < 0) ersterTick = h3.GetChildCount(); }
        int alle = h3.GetChildCount();
        MoebelNachlader.Takt(new Vector3(600, 2, 300));
        int cacheEnde = MoebelNachlader.SzenenImCache;
        MoebelNachlader.Vergessen(h3); h3.Free();
        res.Add(("MoebelNachladen Aufbau verteilt", alle == 60 && cacheEnde == 0, $"60 Teile nach {ticks} Takten (erster Takt {ersterTick}), Cache am Ende {cacheEnde}"));
        // Verdrahtung: PoiBlocks muss Möbel über den Nachlader anlegen (zurück auf Instantiate → rot)
        string src = ProjectSettings.GlobalizePath("res://src/World/PoiBlocks.cs");
        if (System.IO.File.Exists(src))
        {
            string t = System.IO.File.ReadAllText(src);
            bool drin = t.Contains("MoebelNachlader.Anmelden(") && !t.Contains("moebel_muster/{file}.glb\").Instantiate");
            res.Add(("MoebelNachladen Verdrahtung PoiBlocks", drin, drin ? "PoiBlocks → MoebelNachlader.Anmelden, kein direktes Instantiate" : "PoiBlocks lädt Möbel wieder direkt"));
        }
        return res;
    }
}
