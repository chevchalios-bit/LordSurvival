using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>
/// Laufzeit-Wandbruch (Lord 15.12. 21:54-21:57): Determinismus je Seed, kumulative Schläge vergrößern die Durchschussfläche, Explosion macht einen
/// Trichter, Kollision folgt der Lochkontur (Strahl durch das Loch trifft nichts, daneben die Wand), Zeit je Neuaufbau unter Budget.
/// Einbindung im TestRunner: WandBruchTest.Run(). Einzeln: LS_TEST=WandBruchTest.
/// </summary>
public static class WandBruchTest
{
    static ulong Fingerprint(MeshBuilder m)
    {
        ulong h = 1469598103934665603UL;
        foreach (var v in m.V) { h = (h ^ (ulong)BitConverter.SingleToInt32Bits(v.X)) * 1099511628211UL; h = (h ^ (ulong)BitConverter.SingleToInt32Bits(v.Y)) * 1099511628211UL; h = (h ^ (ulong)BitConverter.SingleToInt32Bits(v.Z)) * 1099511628211UL; }
        return h;
    }

    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var only = System.Environment.GetEnvironmentVariable("LS_TEST");
        if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains("WandBruchTest")) return res;
        void Try(string name, Func<(bool, string)> f)
        {
            try { var (ok, d) = f(); res.Add((name, ok, d)); }
            catch (Exception e) { res.Add((name, false, "Ausnahme: " + (e.InnerException?.Message ?? e.Message).Replace("|", "/"))); }
        }
        var def = WandBruch.Def.Laden("ziegel");
        WandBruch Wand(int seed = 11) { var w = new WandBruch(def, 5f, 4f, seed); return w; }

        Try("WandBruch: gleicher Seed und gleiche Einschläge ergeben bit-gleiches Netz, anderer Seed ein anderes", () =>
        {
            ulong A(int seed) { var w = Wand(seed); w.Einschlag(new Vector3(2.5f, 1.8f, 0f), Vector3.Forward, 5f, WandBruch.Art.Explosion, 3); return Fingerprint(w.Bauen().Mesh); }
            ulong a = A(11), b = A(11), c = A(12);
            return (a == b && a != c, $"{a:x} == {b:x}, anderer Seed {c:x}");
        });
        Try("WandBruch: heile Wand ohne Loch hat keine freie Durchschussfläche, Strahl trifft die Wand", () =>
        {
            var w = Wand(); var r = w.Bauen(); float fl = w.DurchschussFlaeche(r.Kollision);
            float t = WandBruch.Raycast(r.Kollision, new Vector3(2.5f, 1.8f, 2f), Vector3.Forward, 10f);
            return (fl < 0.05f && t > 1.5f, $"Fläche {fl:F2} m², Treffer bei {t:F2} m, {r.Kollision.Count} Quader");
        });
        Try("WandBruch: Explosion reißt einen Trichter, Strahl durch das Loch trifft nichts, Strahl daneben die Wand", () =>
        {
            var w = Wand(); w.Einschlag(new Vector3(2.5f, 1.8f, 0f), Vector3.Forward, 5f, WandBruch.Art.Explosion, 1);
            var r = w.Bauen(); float fl = w.DurchschussFlaeche(r.Kollision);
            float durch = WandBruch.Raycast(r.Kollision, new Vector3(2.5f, 1.8f, 2f), Vector3.Forward, 10f);
            float neben = WandBruch.Raycast(r.Kollision, new Vector3(0.5f, 1.8f, 2f), Vector3.Forward, 10f);
            return (fl > 1.5f && durch < 0f && neben > 1.5f && r.Entfernt > 100, $"Fläche {fl:F2} m², entfernt {r.Entfernt}, gebrochen {r.Gebrochen}, verdreht {r.Verdreht}, Schutt {r.SchuttStuecke}, {r.Dreiecke} Dreiecke");
        });
        Try("WandBruch: Schläge wirken kumulativ, die Durchschussfläche wächst mit jedem Treffer", () =>
        {
            var w = Wand(); var fl = new List<float>();
            for (int i = 0; i < 10; i++)
            {
                w.Einschlag(new Vector3(2.4f + 0.12f * i, 1.7f + 0.07f * i, 0f), Vector3.Forward, 1f, WandBruch.Art.Schlag, i);
                if (i == 0 || i == 2 || i == 5 || i == 9) fl.Add(w.DurchschussFlaeche(w.Bauen().Kollision));
            }
            return (fl[3] > fl[1] && fl[1] >= fl[0] && fl[3] > 0.1f, string.Join(" -> ", fl.Select(x => x.ToString("F2") + " m²")));
        });
        Try("WandBruch: Einschuss (Projektil) lässt eine 5-cm-Kugel durch, Strahl daneben trifft", () =>
        {
            var w = Wand(); w.Einschlag(new Vector3(2.5f, 1.8f, 0f), Vector3.Forward, 3f, WandBruch.Art.Projektil, 1);
            var r = w.Bauen(); float durch = WandBruch.Raycast(r.Kollision, new Vector3(2.5f, 1.8f, 2f), Vector3.Forward, 10f);
            float fl = w.DurchschussFlaeche(r.Kollision);
            return (durch < 0f && fl > 0.002f && fl < 0.3f, $"Strahl durch {durch:F2}, Fläche {fl:F3} m²");
        });
        Try("WandBruch: Neuaufbau 5x4 m mit Explosion unter 120 ms, Fernstufe unter 2 000 Dreiecken", () =>
        {
            var w = Wand(); w.Einschlag(new Vector3(2.5f, 1.8f, 0f), Vector3.Forward, 5f, WandBruch.Art.Explosion, 1);
            w.Bauen();                                  // warm
            var r = w.Bauen(); var fern = w.Bauen(false, true);
            var nah = w.Bauen(true);
            return (r.Millisekunden < 120f && fern.Dreiecke < 2000, $"voll {r.Millisekunden:F0} ms / {r.Dreiecke} Dreiecke, nur Schaden {nah.Dreiecke} Dreiecke, Fern {fern.Dreiecke}");
        });
        Try("WandBruch: Schlag ohne Durchbruch gibt nur Schutt auf der Schlagseite; nach Durchbruch auch auf der Gegenseite (Lord 21:59)", () =>
        {
            var w = Wand();
            w.Einschlag(new Vector3(2.5f, 1.8f, 0f), Vector3.Forward, 1f, WandBruch.Art.Schlag, 1);
            var r1 = w.Bauen();
            for (int i = 1; i < 8; i++) w.Einschlag(new Vector3(2.5f + 0.05f * i, 1.8f + 0.03f * i, 0f), Vector3.Forward, 3f, WandBruch.Art.Schlag, 10 + i);
            var r2 = w.Bauen();
            return (r1.SchuttHinten == 0 && r1.SchuttVorn > 0 && r2.SchuttHinten > 0, $"erster Schlag: vorn {r1.SchuttVorn}, hinten {r1.SchuttHinten}; nach 8 Schlägen: vorn {r2.SchuttVorn}, hinten {r2.SchuttHinten}");
        });
        return res;
    }
}
