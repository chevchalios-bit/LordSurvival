using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Bunker-Oberbau aus Blöcken (POI-Bauer 3, Lord 8.12.; Master v18 01d, 04d, 09; Welt 8.12.: Building.Bunker, Lot = Bunker.TopLot 8–16 × 8–14 m).
/// Betonbau über dem Brunnenschacht eines Bunkers (BunkerEntrance.Well): die Schachtzellen bleiben ohne Boden, der Brunnenring des Bunkers steht in der
/// Schachthalle. Nebenraum mit Funk- und Technikbeute (Endraum), Leiterschacht und Dachluke bei den mehrgeschossigen Formen.
/// Drei Bauformen: eingeschossige Schachthalle, zweigeschossiges Wachgebäude, dreigeschossiger Hochbunkerkopf mit Schießscharten.
/// Stollenmund (Portal): Schleusenvorbau folgt mit den echten Bunkerdaten (Welt liefert Building.Bunker nach dem Grundgerüst).
/// </summary>
public static class Bunkeroberbau
{
    public static readonly string[] FormName = { "Schachthalle", "Wachgebäude zweigeschossig", "Hochbunkerkopf" };

    public static (int form, int geschosse) Grundform(Building b)
    {
        var L = new Grossbau.Lage(b);
        var r = new Rng(Rng.Mix((ulong)(long)MathF.Round(b.Center.X * 2) * 0x9E3779B1UL ^ (ulong)(long)MathF.Round(b.Center.Y * 2), 0xB0B0));
        int form = L.W >= 10 && L.D >= 9 ? r.Int(0, 3) : 0;
        return (form, form + 1);
    }

    public static void Oeffnungen(Building b)
    {
        var L = new Grossbau.Lage(b);
        int ic = Plan(L.W, Schacht(L, null)).ic;
        b.Openings.Add(new Opening(L.Mitte(ic, 0), L.Aussen, true));
        b.Openings.Add(new Opening(L.Mitte(ic + 1, 0), L.Aussen, true));
    }

    /// <summary>Schachtzellen in lokalen Zellen: aus dem Bunker (ShaftRect), ohne Bunker (Probebau) mittig 2 × 2.</summary>
    private static HashSet<(int i, int j)> Schacht(Grossbau.Lage L, Bunker bk)
    {
        var res = new HashSet<(int, int)>();
        if (bk != null && bk.Entrance == BunkerEntrance.Well)
        {
            var sr = bk.ShaftRect;
            for (int i = 1; i < L.W; i++)
                for (int j = 1; j < L.D; j++)
                {
                    var z = L.Zelle(i, j);
                    if (new Rect2(z.x, z.z, 1, 1).Intersects(sr)) res.Add((i, j));
                }
            if (res.Count > 0) return res;
        }
        int ci = L.W / 2, cj = Math.Max(5, (L.D + 2) / 2);
        for (int i = ci - 1; i <= ci; i++) for (int j = cj - 1; j <= cj; j++) res.Add((i, j));
        return res;
    }

    /// <summary>Trennwand quer (entlang j): nicht durch den Schacht, beide Teile ≤ 9 Zellen innen (Deckenfeld), Nebenraum ≥ 3; Eingang in der Hallenfront.</summary>
    private static (int wi, bool nebenRechts, int ic) Plan(int W, HashSet<(int i, int j)> schacht)
    {
        int si0 = schacht.Min(k => k.i), si1 = schacht.Max(k => k.i);
        int wi = new[] { si1 + 2, si0 - 2, W - 4, 4 }.FirstOrDefault(k => k >= 4 && k <= W - 4 && (k < si0 - 1 || k > si1 + 1) && k - 1 <= 9 && W - k - 1 <= 9);
        if (wi == 0) wi = si1 + 2 <= W - 3 ? si1 + 2 : Math.Max(3, si0 - 2);
        bool nebenRechts = wi > si1;
        int h0 = nebenRechts ? 1 : wi + 1, h1 = nebenRechts ? wi - 1 : W - 1;
        // Doppeltür nicht in der Flucht des Schachts (Tür führt nicht direkt in das Loch)
        int ic = h0;
        for (int k = h0; k < h1; k++) if (k + 1 < si0 || k > si1) { ic = k; if (Math.Abs(k - (h0 + h1) / 2) <= 2) break; }
        return (wi, nebenRechts, ic);
    }

    public static Grossbau.Bau Entwurf(Building bld, PoiBlocks.Plan p, Rng r, Bunker bk)
    {
        var L = new Grossbau.Lage(p, bld.DoorSide);
        int W = L.W, D = L.D;
        var (form, S) = Grundform(bld);
        var bau = new Grossbau.Bau { ZombieArt = "soldat", W = W, D = D, Form = form, EndTabelle = "bunker_technik", BueroTabelle = "bunker_lager" };
        bau.Wand = BMat.Beton; bau.Attika = BMat.Beton; bau.InnenWand = BMat.Beton;
        bau.FensterJe = form == 2 ? 3 : 4;                               // wenige, kleine Öffnungen (Schießscharten)
        void R(int i0, int j0, int i1, int j1, int s, string art, bool end = false) => bau.Raeume.Add(new Grossbau.Raum(i0, j0, i1, j1, s, art, end));

        var schacht = Schacht(L, bk);
        foreach (var k in schacht) bau.Bodenloch.Add(k);
        var (wi, nebenRechts, ic) = Plan(W, schacht);
        // Hauptbau ab j = 2, davor ein Windfang 4 × 2 vor der Doppeltür (Gliederung, Schleuse)
        bau.Fluegelrect(0, 2, W, D, 0, S);
        bau.Fluegelrect(ic - 1, 0, ic + 2, 2, 0, 1);
        bau.WandI(2, ic - 1, ic + 2, 0);   // Wandlinie zwischen Windfang und Halle (Sturz über dem Durchgang, G = 4)
        bau.Oeffnung(ic, 2, 0, Grossbau.Op.Durchgang); bau.Oeffnung(ic + 1, 2, 0, Grossbau.Op.Durchgang);
        R(ic, 1, ic + 1, 1, 0, "Windfang");
        int n0 = nebenRechts ? wi + 1 : 1, n1 = nebenRechts ? W - 1 : wi - 1;
        int h0 = nebenRechts ? 1 : wi + 1, h1 = nebenRechts ? wi - 1 : W - 1;
        for (int s = 0; s < S; s++)
        {
            bau.WandJ(wi, 3, D - 1, s);
            bau.Oeffnung(wi, 4, s, Grossbau.Op.Tuer);
            bool top = s == S - 1;
            R(h0, 3, h1, D - 1, s, s == 0 ? "Schachthalle" : "Lager");
            R(n0, 3, n1, D - 1, s, top ? "Funk" : s == 0 ? "Wache" : "Lager", top);
        }
        // Eingang: Doppeltür in der Front der Schachthalle, nicht vor dem Schacht
        bau.Oeffnung(ic, 0, 0, Grossbau.Op.Doppeltuer); bau.Oeffnung(ic + 1, 0, 0, Grossbau.Op.Doppeltuer);
        // Leiterschacht im Nebenraum (Formen 1, 2), Dachluke oben
        if (S > 1)
        {
            int li = nebenRechts ? n1 : n0, lj = D - 2;
            bau.Schaechte.Add((li, lj, 0, S - 1));
            bau.Dachluken.Add((li, lj));
        }
        bau.Aufbauten.Add((nebenRechts ? n0 : n1, 4, 1));               // Lüftungskopf
        return bau;
    }
}
