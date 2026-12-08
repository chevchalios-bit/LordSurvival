using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Militärgelände aus Blöcken (POI-Bauer 3, Lord 8.12.; Master v18 01d, 04d, 09). Vorbild: Militärlager in 7 Days, nur realistischer, eigener Grundriss.
/// Gitterzaun 3 m auf dem Lot-Rand mit Tor (6 m) und Torwache, Kaserne mit Mittelflur, zwei Treppenhäusern, Stuben, Büro, Küche, Lager und
/// Waffenkammer (Endraum), Fahrzeughangar über zwei Geschosse mit Rolltor 5 × 4, Wachturm mit Leiterschacht und Dachluke.
/// Drei Bauformen: Hangar vorn und Kaserne hinten, zwei Hangars vorn, dreigeschossige Kaserne mit Hangar daneben und Türmen vorn (Appellplatz).
/// Größe: 50–80 × 40–60 m (Welt, an überörtlicher Straße, höchstens eines je Welt).
/// </summary>
public static class Militaer
{
    /// <summary>Kasernentiefe: Stuben 5, Flur 2, Stuben 5, vier Wandlinien.</summary>
    public const int Tiefe = 15;
    /// <summary>Hangar: Breite mit Wänden (innen 10 m, Deckenfeld trägt 5 Zellen weit von der Wand), Tiefe.</summary>
    public const int HB = 11, HT = 16;
    public const int Turm = 4, ZaunHoehe = 3, TorBreite = 6;
    public static readonly string[] FormName = { "Hangar vorn, Kaserne hinten", "Zwei Hangars, Kaserne hinten", "Kaserne dreigeschossig, Hangar daneben, Appellplatz" };

    public static (int form, bool links, int geschosse) Grundform(Building b)
    {
        var L = new Grossbau.Lage(b);
        var r = new Rng(Rng.Mix((ulong)(long)MathF.Round(b.Center.X * 2) * 0x9E3779B1UL ^ (ulong)(long)MathF.Round(b.Center.Y * 2), 0x31A0));
        // breite Plätze bevorzugt zwei Hangars (Form 1), sonst Form 0 oder 2
        int form = L.W >= 58 && r.Chance(0.5) ? 1 : r.Chance(0.5) ? 0 : 2;
        return (form, r.Chance(0.5), 3);
    }

    private static int Gx(int W) => W / 2 - TorBreite / 2;

    public static void Oeffnungen(Building b)
    {
        var L = new Grossbau.Lage(b);
        int gx = Gx(L.W);
        b.Openings.Add(new Opening(L.Mitte(gx + 2, 0), L.Aussen, true));
        b.Openings.Add(new Opening(L.Mitte(gx + 3, 0), L.Aussen, true));
    }

    public static Grossbau.Bau Entwurf(Building bld, PoiBlocks.Plan p, Rng r)
    {
        var L = new Grossbau.Lage(p, bld.DoorSide);
        int W = L.W, D = L.D;
        var (form, links, S) = Grundform(bld);
        var bau = new Grossbau.Bau { ZombieArt = "soldat", W = W, D = D, Form = form, EndTabelle = "waffenschrank", BueroTabelle = "polizei", Zaun = true };
        bau.Wand = r.Chance(0.5) ? BMat.Ziegel : BMat.Putz;
        bau.Attika = BMat.Beton;
        int M(int i) => links ? i : W - i;
        int ei = links ? 1 : -1;
        void Fl(int i0, int j0, int i1, int j1, int s0, int s1) => bau.Fluegelrect(M(i0), j0, M(i1), j1, s0, s1);
        void WJ(int i, int j0, int j1, int s) => bau.WandJ(M(i), j0, j1, s);
        void WI(int j, int i0, int i1, int s) => bau.WandI(j, M(i0), M(i1), s);
        void O(int i, int j, int s, Grossbau.Op op) => bau.Oeffnung(M(i), j, s, op);
        void R(int i0, int j0, int i1, int j1, int s, string art, bool end = false) => bau.Raeume.Add(new Grossbau.Raum(M(i0), j0, M(i1), j1, s, art, end));

        // Zaun auf dem Lot-Rand, Tor mittig (das Tor liegt symmetrisch, M nicht nötig)
        int gx = Gx(W);
        bau.Mauer = (0, 0, W, D, ZaunHoehe);
        for (int k = 0; k < TorBreite; k++) bau.MauerTor.Add((gx + k, 0));

        // Torwache links vom Tor (Lage ohne Spiegelung, damit sie am Tor bleibt)
        bau.Fluegelrect(gx - 6, 2, gx - 1, 6, 0, 1);
        bau.Oeffnung(gx - 1, 4, 0, Grossbau.Op.Doppeltuer); bau.Oeffnung(gx - 1, 5, 0, Grossbau.Op.Doppeltuer);
        bau.Raeume.Add(new Grossbau.Raum(gx - 5, 3, gx - 2, 5, 0, "Wache"));

        // Kaserne hinten: Länge je Form, Hangar daneben (Form 2) oder vorn (Form 0/1)
        int Sk = form == 2 ? 3 : 2;
        int kb = D - Tiefe - 3;                                     // Kasernenfront
        int k0 = form == 2 ? 3 + HB + 3 : 3, k1 = W - (form == 2 ? 3 : Turm + 3);
        Fl(k0, kb, k1, kb + Tiefe, 0, Sk);
        int ic = (k0 + k1) / 2 - 1;
        for (int s = 0; s < Sk; s++)
        {
            WI(kb + 6, k0 + 1, k1 - 1, s); WI(kb + 9, k0 + 1, k1 - 1, s);
            R(k0 + 1, kb + 7, k1 - 1, kb + 8, s, "Flur");
        }
        foreach (int iS in new[] { k0 + 1, k1 - 3 })
        {
            bau.Treppenhaus(M(iS), kb + 9, 0, 1, ei, 0, 0, Sk - 1);
            int side = iS == k0 + 1 ? iS + 3 : iS - 1;
            for (int s = 0; s < Sk; s++)
            {
                WJ(side, kb + 10, kb + Tiefe - 1, s);
                for (int k = 0; k < 3; k++) O(iS + k, kb + 9, s, Grossbau.Op.Durchgang);
                R(iS, kb + 10, iS + 2, kb + Tiefe - 1, s, "Treppe");
            }
        }
        O(ic, kb, 0, Grossbau.Op.Doppeltuer); O(ic + 1, kb, 0, Grossbau.Op.Doppeltuer);
        O(k1 - 2, kb + Tiefe, 0, Grossbau.Op.Tuer);
        var cutsV = Teilung(k0 + 1, k1 - 1, r, (ic - 2, ic + 3));
        var cutsH = Teilung(k0 + 5, k1 - 5, r, (-9, -9));
        string[] vorn0 = { "Buero", "Kueche", "Lager", "Buero" };
        string[] hinten0 = { "Umkleide", "Lager", "Schlafsaal" };
        for (int s = 0; s < Sk; s++)
        {
            int a = k0 + 1, n = 0;
            foreach (int cut in cutsV.Append(k1))
            {
                int i0 = a, i1 = cut - 1;
                if (cut < k1) WJ(cut, kb + 1, kb + 5, s);
                if (s == 0 && i0 <= ic && i1 >= ic + 1)
                {
                    O(ic, kb + 6, s, Grossbau.Op.Durchgang); O(ic + 1, kb + 6, s, Grossbau.Op.Durchgang);
                    R(i0, kb + 1, i1, kb + 5, s, "Eingang");
                }
                else
                {
                    O(i0 + 1, kb + 6, s, Grossbau.Op.Tuer);
                    R(i0, kb + 1, i1, kb + 5, s, s == 0 ? vorn0[n % vorn0.Length] : "Schlafsaal");
                }
                a = cut + 1; n++;
            }
            var listH = cutsH.Append(k1 - 4).ToList();
            a = k0 + 5; n = 0;
            foreach (int cut in listH)
            {
                int i0 = a, i1 = cut - 1;
                if (cut < k1 - 4) WJ(cut, kb + 10, kb + Tiefe - 1, s);
                bool last = s == Sk - 1 && n == listH.Count - 1;
                O(i0 + 1, kb + 9, s, Grossbau.Op.Tuer);
                R(i0, kb + 10, i1, kb + Tiefe - 1, s, last ? "Waffen" : s == 0 ? hinten0[n % hinten0.Length] : "Schlafsaal", last);
                a = cut + 1; n++;
            }
        }
        bau.Leitern.Add((M(k0 + 5), kb + Tiefe, 0, 1));
        if (Sk == S) bau.Dachluken.Add((M(ic + 3), kb + 7));
        bau.Aufbauten.Add((M(k0 + 3), kb + 3, 1));

        // Hangars: zwei Geschosse hoch (Luftraum), Rolltor 5 × 4 vorn, Seitentür
        var hangars = form switch
        {
            1 => new[] { (3, 8), (3 + HB + 2, 8) },
            2 => new[] { (3, kb) },
            _ => new[] { (3, 9) },
        };
        foreach (var (h0, hj) in hangars)
        {
            int hj1 = Math.Min(hj + HT, kb - 2);
            if (form == 2) hj1 = Math.Min(hj + HT, D - 3);
            Fl(h0, hj, h0 + HB, hj1, 0, 2);
            bau.Luftraum.Add((M(h0 + 1), hj + 1, M(h0 + HB - 1), hj1 - 1, 1));
            for (int k = 3; k < 8; k++) { O(h0 + k, hj, 0, Grossbau.Op.Tor); O(h0 + k, hj, 1, Grossbau.Op.TorOben); }
            O(h0 + HB, hj + 3, 0, Grossbau.Op.Tuer);
            R(h0 + 1, hj + 1, h0 + HB - 1, hj1 - 1, 0, "Halle");
        }

        // Wachtürme: hinten rechts (Form 0/1), vorn in beiden Ecken (Form 2)
        var ecken = form == 2 ? new[] { (0, 0), (W - Turm, 0) } : new[] { (W - Turm, D - Turm) };
        foreach (var (ti, tj) in ecken)
        {
            Fl(ti, tj, ti + Turm, tj + Turm, 0, S);
            bool rechts = ti > 0;
            int di = rechts ? ti : ti + Turm;
            O(di, tj + 2, 0, Grossbau.Op.Tuer);
            for (int s = 0; s < S; s++) R(ti + 1, tj + 1, ti + Turm - 1, tj + Turm - 1, s, "Turm");
            int ci = rechts ? ti + 3 : ti + 1, cj = tj + 2;
            bau.Schaechte.Add((M(ci), cj, 0, S - 1));
            bau.Dachluken.Add((M(ci), cj));
        }
        return bau;
    }

    /// <summary>Querwände: Stuben 5 bis 7 Zellen breit, ein freizuhaltender Bereich ohne Querwand.</summary>
    private static List<int> Teilung(int i0, int i1, Rng r, (int a, int b) keep)
    {
        var cuts = new List<int>();
        int i = i0;
        while (true)
        {
            int cut = i + r.Int(5, 8);
            if (cut >= keep.a && cut <= keep.b) cut = keep.b + 1;
            if (cut > i1 - 4) break;
            cuts.Add(cut);
            i = cut + 1;
        }
        return cuts;
    }
}
