using System;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.Gewerbe;

namespace LordSurvival.World;

/// <summary>Tankstelle v8 (Lord 12.12. „die Lampen schweben“): Leuchtstoffröhren bündig an der Decke, keine Hängelampen/Teppiche/Fliesen aus Gewerbe.Dress im Kassenhaus.</summary>
internal static partial class Tankstelle
{
    /// <summary>Leuchtstoffröhre bündig unter der Decke: Modell-Oberkante = Deckenunterseite (PoiBlocks "fab:…:top"), Licht als kleines verdecktes Lampe-Prop in der Wanne.</summary>
    private static void DeckenLeuchte(Bau g, Vector3 at, Vector2 dir, float w)
    {
        g.P.Deko.Add((at, dir, FormattableString.Invariant($"fab:leuchte:w{w:0.##}:top")));
        g.P.Props.Add((at - new Vector3(0, 0.04f, 0), new Vector3(0.04f, 0.03f, 0.04f), "Lampe", Mat.Glass));
    }

    /// <summary>Nach Gewerbe.Unsterile/Dress: Hängelampen (Modell und Ersatz aus Teilen) im Kassenhaus weg, Bodenbeläge (Teppich, Fliesen, Fußmatte, Estrich) weg.
    /// Die eigenen Deckenleuchten (DeckenLeuchte) hängen höher als 0,1 m unter der Decke und bleiben.</summary>
    private static void V8Aufraeumen(Bau g)
    {
        var p = g.P; var fp = g.B.Footprint;
        bool In(Vector3 c) => fp.HasPoint(new Vector2(c.X, c.Z));
        p.Deko.RemoveAll(d => d.set.StartsWith("m:haengeleuchte") && In(d.pos));
        p.Props.RemoveAll(q => q.name == "Lampe" && In(q.c) && q.c.Y < g.Top - 0.1f);
        p.Litter.RemoveAll(q => In(q.c) && q.name is "Teppich" or "Fliesen" or "Estrich" or "Läufer");   // Fußmatte an der Tür bleibt (S16)
        // Ruine: heruntergefallene Leuchtstoffwanne statt Deckenleuchte (S17)
        if (!p.Props.Concat(p.Litter).Any(t => t.name.StartsWith("Lampe")))
        {
            var m = fp.GetCenter();
            p.Litter.Add((new Vector3(m.X + 0.3f, g.Yg + 0.05f, m.Y - 0.4f), new Vector3(1.2f, 0.07f, 0.3f), "Lampe am Boden", Mat.Plaster));
        }
    }
}
