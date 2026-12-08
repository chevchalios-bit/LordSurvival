using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Krankenhaus aus Blöcken (POI-Bauer 3, Lord 8.12.; Master v18 01d, 04d, 09). Vorbild: Krankenhäuser in 7 Days, nur realistischer, eigener Grundriss.
/// Bettenhaus mit Mittelflur (Zimmer vorn und hinten), Eingangshalle mit Vordach, zwei Treppenhäuser an den Enden (zwei Wege), Stationszimmer je Geschoss,
/// Apotheke im Erdgeschoss, OP im obersten Geschoss (Endraum), Außenleiter und Dachluke.
/// Drei Bauformen: Bettenhaus mit Behandlungstrakt hinten (T), Bettenhaus mit flacher Notaufnahme seitlich (Liegendvorfahrt unter Vordach),
/// viergeschossiges Bettenhaus mit Eingangsrisalit.
/// Größe: 30–45 × 20–30 m (Stadtplaner, Stadt).
/// </summary>
public static class Krankenhaus
{
    /// <summary>Tiefe des Bettenhauses: Zimmer 5, Flur 2, Zimmer 5, dazu vier Wandlinien.</summary>
    public const int Tiefe = 15;
    /// <summary>Breite der Notaufnahme (Form 1) mit Wänden.</summary>
    public const int Notaufnahme = 10;
    public const int Vorbau = 2;
    public static readonly string[] FormName = { "Bettenhaus mit Behandlungstrakt hinten", "Bettenhaus mit Notaufnahme seitlich", "Bettenhaus viergeschossig mit Risalit" };

    public static (int form, bool links, int geschosse, int f) Grundform(Building b)
    {
        var L = new Grossbau.Lage(b);
        var r = new Rng(Rng.Mix((ulong)(long)MathF.Round(b.Center.X * 2) * 0x9E3779B1UL ^ (ulong)(long)MathF.Round(b.Center.Y * 2), 0x4B41));
        var forms = new List<int>();
        if (L.W >= 30 && L.D >= Tiefe + 8) forms.Add(0);
        if (L.W >= 30) forms.Add(1);
        if (L.D >= Tiefe + Vorbau) forms.Add(2);
        int form = forms.Count > 0 ? forms[r.Int(0, forms.Count)] : 1;
        return (form, r.Chance(0.5), form == 2 ? 4 : 3, form == 2 ? Vorbau : 0);
    }

    private static int A0(int form) => form == 1 ? Notaufnahme : 0;
    private static int Mitte(int a0, int W) => (a0 + W) / 2 - 1;

    public static void Oeffnungen(Building b)
    {
        var (form, links, _, _) = Grundform(b);
        var L = new Grossbau.Lage(b);
        int W = L.W;
        int M(int i) => links ? i : W - i;
        int ic = Mitte(A0(form), W);
        b.Openings.Add(new Opening(L.Mitte(M(ic), 0), L.Aussen, true));
        b.Openings.Add(new Opening(L.Mitte(M(ic + 1), 0), L.Aussen, true));
    }

    public static Grossbau.Bau Entwurf(Building b, PoiBlocks.Plan p, Rng r)
    {
        var L = new Grossbau.Lage(p, b.DoorSide);
        int W = L.W, D = L.D;
        var (form, links, S, F) = Grundform(b);
        var bau = new Grossbau.Bau { ZombieArt = "patient", W = W, D = D, Form = form, EndTabelle = "krankenhaus", BueroTabelle = "krankenhaus" };
        bool ziegel = r.Chance(0.35);                               // meist Putz/Beton, ältere Häuser Klinker
        bau.Wand = ziegel ? BMat.Ziegel : BMat.Putz;
        bau.Attika = ziegel ? BMat.Ziegel : BMat.Beton;
        int M(int i) => links ? i : W - i;
        int ei = links ? 1 : -1;
        void Fl(int i0, int j0, int i1, int j1, int s0, int s1) => bau.Fluegelrect(M(i0), j0, M(i1), j1, s0, s1);
        void WJ(int i, int j0, int j1, int s) => bau.WandJ(M(i), j0, j1, s);
        void WI(int j, int i0, int i1, int s) => bau.WandI(j, M(i0), M(i1), s);
        void O(int i, int j, int s, Grossbau.Op op) => bau.Oeffnung(M(i), j, s, op);
        void R(int i0, int j0, int i1, int j1, int s, string art, bool end = false) => bau.Raeume.Add(new Grossbau.Raum(M(i0), j0, M(i1), j1, s, art, end));

        int a0 = A0(form);
        int Dm = Math.Min(Tiefe, D - F);
        int ic = Mitte(a0, W);
        Fl(a0, F, W, F + Dm, 0, S);
        if (F > 0) Fl(ic - 2, 0, ic + 3, F, 0, S);

        // Flur je Geschoss (j F+7..F+8), Wandlinien F+6 und F+9
        for (int s = 0; s < S; s++)
        {
            WI(F + 6, a0 + 1, W - 1, s); WI(F + 9, a0 + 1, W - 1, s);
            R(a0 + 1, F + 7, W - 1, F + 8, s, "Flur");
        }
        // zwei Treppenhäuser an den Enden des hinteren Bandes
        foreach (int iS in new[] { a0 + 1, W - 3 })
        {
            bau.Treppenhaus(M(iS), F + 9, 0, 1, ei, 0, 0, S - 1);
            int side = iS == a0 + 1 ? iS + 3 : iS - 1;
            for (int s = 0; s < S; s++)
            {
                WJ(side, F + 10, F + Dm - 1, s);
                for (int k = 0; k < 3; k++) O(iS + k, F + 9, s, Grossbau.Op.Durchgang);
                R(iS, F + 10, iS + 2, F + Dm - 1, s, "Treppe");
            }
        }
        // Eingang mittig: Doppeltür, Vordach, Eingangshalle offen zum Flur; Hintertür durchs hintere Treppenhaus
        O(ic, 0, 0, Grossbau.Op.Doppeltuer); O(ic + 1, 0, 0, Grossbau.Op.Doppeltuer);
        bau.Vordaecher.Add((Math.Min(M(ic - 1), M(ic + 2)), Math.Max(M(ic - 1), M(ic + 2)), 2));
        O(W - 2, F + Dm, 0, Grossbau.Op.Tuer);

        // Behandlungstrakt hinten (Form 0): zwei Geschosse, Mittelflur in Verlängerung eines Gangs durchs hintere Band
        bool trakt = form == 0;
        int t0 = ic - 6, t1 = ic + 7;
        if (trakt)
        {
            Fl(t0, F + Dm, t1, D, 0, 2);
            var cutsT = TeilungJ(F + Dm + 1, D - 1, r);                 // in beiden Geschossen gleich (Statik)
            for (int s = 0; s < 2; s++)
            {
                WJ(ic - 1, F + Dm, D - 1, s); WJ(ic + 2, F + Dm, D - 1, s);
                WI(F + Dm, t0 + 1, ic - 2, s); WI(F + Dm, ic + 3, t1 - 1, s);
                R(ic, F + Dm, ic + 1, D - 1, s, "Flur");
                foreach (int seite in new[] { 0, 1 })
                {
                    int i0 = seite == 0 ? t0 + 1 : ic + 3, i1 = seite == 0 ? ic - 2 : t1 - 1, iw = seite == 0 ? ic - 1 : ic + 2;
                    int a = F + Dm + 1, n = 0;
                    foreach (int cut in cutsT.Append(D))
                    {
                        if (cut < D) WI(cut, i0, i1, s);
                        string art = s == 0 ? (n % 3 == 0 ? "Behandlung" : n % 3 == 1 ? "Labor" : "Lager") : (n % 2 == 0 ? "Behandlung" : "Lager");
                        O(iw, a + 1, s, Grossbau.Op.Tuer);
                        R(i0, a, i1, cut - 1, s, art);
                        a = cut + 1; n++;
                    }
                }
            }
            O(ic, D, 0, Grossbau.Op.Doppeltuer); O(ic + 1, D, 0, Grossbau.Op.Doppeltuer);   // Anlieferung hinten
        }

        // Notaufnahme (Form 1): flacher Bau seitlich, Liegendvorfahrt unter breitem Vordach, Doppeltür zum Flur
        if (form == 1)
        {
            Fl(0, 0, a0, Tiefe, 0, 1);
            WJ(a0, 1, Tiefe - 1, 0);
            WJ(5, 1, Tiefe - 1, 0);
            O(2, 0, 0, Grossbau.Op.Doppeltuer); O(3, 0, 0, Grossbau.Op.Doppeltuer);
            bau.Vordaecher.Add((Math.Min(M(1), M(4)), Math.Max(M(1), M(4)), 3));
            O(5, 7, 0, Grossbau.Op.Tuer);
            O(a0, 7, 0, Grossbau.Op.Doppeltuer); O(a0, 8, 0, Grossbau.Op.Doppeltuer);
            R(1, 1, 4, Tiefe - 1, 0, "Notaufnahme");
            R(6, 1, a0 - 1, Tiefe - 1, 0, "Behandlung");
        }

        // Bänder: Querwände in allen Geschossen übereinander (Statik), Eingangshalle frei; Gang zum Behandlungstrakt (Form 0) frei
        int h0 = a0 + 5, h1 = W - 5;
        var cutsV = Teilung(a0 + 1, W - 1, r, (ic - 2, ic + 3));
        var cutsH = trakt ? Teilung(h0, ic - 2, r, (-9, -9)).Append(ic - 1).Append(ic + 2).Concat(Teilung(ic + 3, h1, r, (-9, -9))).ToList()
                          : Teilung(h0, h1, r, F > 0 ? (ic - 3, ic + 4) : (-9, -9));
        string[] vorn0 = { "Buero", "Behandlung", "Kueche", "Behandlung", "Lager" };
        string[] hinten0 = { "Apotheke", "Labor", "Umkleide", "Lager" };
        for (int s = 0; s < S; s++)
        {
            int a = a0 + 1, n = 0;
            foreach (int cut in cutsV.Append(W))
            {
                int i0 = a, i1 = cut - 1;
                if (cut < W) WJ(cut, F + 1, F + 5, s);
                if (s == 0 && i0 <= ic && i1 >= ic + 1)
                {
                    O(ic, F + 6, s, Grossbau.Op.Durchgang); O(ic + 1, F + 6, s, Grossbau.Op.Durchgang);
                    R(i0, F + 1, i1, F + 5, s, "Eingang");
                }
                else
                {
                    O(i0 + 1, F + 6, s, Grossbau.Op.Tuer);
                    R(i0, F + 1, i1, F + 5, s, s == 0 ? vorn0[n % vorn0.Length] : n == 0 ? "Station" : "Krankenzimmer");
                }
                a = cut + 1; n++;
            }
            var listH = cutsH.Append(h1 + 1).ToList();
            a = h0; n = 0;
            foreach (int cut in listH)
            {
                int i0 = a, i1 = cut - 1;
                if (cut <= h1) WJ(cut, F + 10, F + Dm - 1, s);
                bool gang = trakt && s < 2 && i0 == ic && i1 == ic + 1;
                bool last = s == S - 1 && n == listH.Count - 1;
                if (gang)
                {
                    O(ic, F + 9, s, Grossbau.Op.Durchgang); O(ic + 1, F + 9, s, Grossbau.Op.Durchgang);
                    R(i0, F + 10, i1, F + Dm - 1, s, "Flur");
                }
                else
                {
                    string art = last ? "OP" : s == 0 ? hinten0[n % hinten0.Length] : i1 - i0 < 3 ? "Lager" : "Krankenzimmer";
                    O(i0 + (i1 > i0 ? 1 : 0), F + 9, s, Grossbau.Op.Tuer);
                    R(i0, F + 10, i1, F + Dm - 1, s, art, last);
                }
                a = cut + 1; n++;
            }
        }

        // Zweiter Weg aufs Dach: Steigeisen an der Rückwand, Dachluke im obersten Flur; Aufbauten (Lüftung, Aufzugsmaschine)
        bau.Leitern.Add((M(a0 + 5), F + Dm, 0, 1));
        bau.Dachluken.Add((M(ic + 3), F + 7));
        bau.Aufbauten.Add((M(a0 + 3), F + 3, 1)); bau.Aufbauten.Add((M(W - 4), F + 3, 1));
        if (trakt) bau.Aufbauten.Add((M(ic + 4), D - 3, 1));
        return bau;
    }

    /// <summary>Querwände im Band: Zimmer 4 bis 6 Zellen breit, ein freizuhaltender Bereich ohne Querwand.</summary>
    private static List<int> Teilung(int i0, int i1, Rng r, (int a, int b) keep)
    {
        var cuts = new List<int>();
        int i = i0;
        while (true)
        {
            int cut = i + r.Int(4, 7);
            if (cut >= keep.a && cut <= keep.b) cut = keep.b + 1;
            if (cut > i1 - 3) break;
            cuts.Add(cut);
            i = cut + 1;
        }
        return cuts;
    }

    /// <summary>Querwände im Behandlungstrakt (entlang j): Räume 3 bis 5 Zellen tief.</summary>
    private static List<int> TeilungJ(int j0, int j1, Rng r)
    {
        var cuts = new List<int>();
        int j = j0;
        while (true)
        {
            int cut = j + r.Int(3, 6);
            if (cut > j1 - 3) break;
            cuts.Add(cut);
            j = cut + 1;
        }
        return cuts;
    }
}
