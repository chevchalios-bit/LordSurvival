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
        return res;
    }
}
