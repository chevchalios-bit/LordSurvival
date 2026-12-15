using System.Collections.Generic;
using System.Linq;
using LordSurvival.Actors;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Ober-QS 9.12. 01:31: Die Musterhaus-Baustoffe (Tapete, Vertäfelung, Stülpschalung gestrichen, Bitumenschindeln) nutzt nur der Generator.
/// Spieler-Baustoffliste (Formenmenü, Materialwechsel) und Herstellungsrezepte dürfen sie nicht enthalten, bis der Game Designer Rezepte nach Undead Legacy festlegt.</summary>
public static class GeneratorMatsTest
{
    static readonly BMat[] GenOnly = { BMat.Tapete, BMat.Vertaefelung, BMat.HolzGestrichen, BMat.Schindel, BMat.FlieseWand, BMat.FlieseBoden };

    public static List<(string name, bool ok, string detail)> Run()
    {
        var res = new List<(string, bool, string)>();
        var inMenu = GenOnly.Where(m => BaseBuilder.PlayerMats.Contains(m) || BaseBuilder.PlayerMat(m)).ToList();
        res.Add(("Generator-Baustoffe nicht im Formenmenü", inMenu.Count == 0 && BaseBuilder.PlayerMats.Length == 7,
            $"Spieler-Baustoffe {string.Join(", ", BaseBuilder.PlayerMats)}; verboten darin: {(inMenu.Count == 0 ? "keine" : string.Join(", ", inMenu))}"));
        var keys = GenOnly.Select(m => $"bau_{m.ToString().ToLowerInvariant()}_").ToArray();
        var rec = Craft.All.Where(r => keys.Any(k => r.Out.id.StartsWith(k) || r.Id.StartsWith(k))).Select(r => r.Id).ToList();
        res.Add(("Generator-Baustoffe ohne Herstellungsrezept", rec.Count == 0,
            $"{Craft.All.Length} Rezepte geprüft, mit Tapete/Vertäfelung/Stülpschalung/Schindel: {(rec.Count == 0 ? "keine" : string.Join(", ", rec.Take(5)))}"));
        return res;
    }
}
