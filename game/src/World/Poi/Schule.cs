using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Schule aus Blöcken (POI-Bauer 3, Lord 8.12.; Master v18 01d, 04d, 09; Zielbild Z32 „Schule mit Schulbus und Spielplatz“). Vorbild: Schulen in 7 Days,
/// nur realistischer, eigener Grundriss. Klassentrakt mit Mittelflur (Klassen vorn und hinten), Eingangshalle mit Vordach, zwei Treppenhäuser an den
/// Enden (zwei Wege), Turnhalle mit doppelter Höhe (Luftraum, hohe Fenster), Chemieraum als Endraum im obersten Geschoss, Außenleiter und Dachluke.
/// Drei Bauformen: dreigeschossiger Riegel mit Turnhalle seitlich, dreigeschossiger Riegel mit Aula und Risalit, zweigeschossiger Winkel mit versetzter Turnhalle.
/// Größe: 25–40 × 15–20 m (Stadtplaner, Schulhof hinten).
/// </summary>
public static class Schule
{
    /// <summary>Tiefe des Klassentrakts: Klassen 5, Flur 2, Klassen 5, dazu vier Wandlinien.</summary>
    public const int Tiefe = 15;
    /// <summary>Breite der Turnhalle mit Wänden (innen 8 m: das Deckenfeld trägt bis 4 Zellen weit von der Wand).</summary>
    public const int Halle = 9;
    public static readonly string[] FormName = { "Riegel mit Turnhalle", "Riegel dreigeschossig mit Aula", "Winkel mit versetzter Turnhalle" };

    /// <summary>Mittelrisalit (Eingangsbau vor der Front, alle Geschosse), wenn der Bauplatz tief genug ist.</summary>
    public const int Vorbau = 2;

    public static (int form, bool hallLeft, int geschosse, int f) Grundform(Building b)
    {
        var L = new Grossbau.Lage(b);
        var r = new Rng(Rng.Mix((ulong)(long)MathF.Round(b.Center.X * 2) * 0x9E3779B1UL ^ (ulong)(long)MathF.Round(b.Center.Y * 2), 0x5C40));
        int f = L.D >= Tiefe + Vorbau ? Vorbau : 0;
        var forms = new List<int>();
        if (L.W >= 25) forms.Add(0);
        if (f > 0) forms.Add(1);                                   // ohne Turnhalle nur mit Risalit (kein Quader)
        if (L.W >= 25 && L.D >= Tiefe + 3) forms.Add(2);
        int form = forms.Count > 0 ? forms[r.Int(0, forms.Count)] : 0;
        if (form == 2) f = 0;                                       // Winkel: der Versatz der Turnhalle gliedert, kein Risalit
        return (form, r.Chance(0.5), form == 2 ? 2 : 3, f);
    }

    private static int Mitte(int a0, int W) => (a0 + W) / 2 - 1;

    public static void Oeffnungen(Building b)
    {
        var (form, hallLeft, _, _) = Grundform(b);
        var L = new Grossbau.Lage(b);
        int W = L.W;
        int M(int i) => hallLeft ? i : W - i;
        int ic = Mitte(form == 1 ? 0 : Halle, W);
        b.Openings.Add(new Opening(L.Mitte(M(ic), 0), L.Aussen, true));
        b.Openings.Add(new Opening(L.Mitte(M(ic + 1), 0), L.Aussen, true));
    }

    public static Grossbau.Bau Entwurf(Building b, PoiBlocks.Plan p, Rng r)
    {
        var L = new Grossbau.Lage(p, b.DoorSide);
        int W = L.W, D = L.D;
        var (form, hallLeft, S, F) = Grundform(b);
        var bau = new Grossbau.Bau { ZombieArt = "", W = W, D = D, Form = form, EndTabelle = "schule_labor", BueroTabelle = "schule" };
        bool ziegel = r.Chance(0.6);
        bau.Wand = ziegel ? BMat.Ziegel : BMat.Putz;
        bau.Attika = ziegel ? BMat.Ziegel : BMat.Beton;
        int M(int i) => hallLeft ? i : W - i;
        int ei = hallLeft ? 1 : -1;
        void Fl(int i0, int j0, int i1, int j1, int s0, int s1) => bau.Fluegelrect(M(i0), j0, M(i1), j1, s0, s1);
        void WJ(int i, int j0, int j1, int s) => bau.WandJ(M(i), j0, j1, s);
        void WI(int j, int i0, int i1, int s) => bau.WandI(j, M(i0), M(i1), s);
        void O(int i, int j, int s, Grossbau.Op op) => bau.Oeffnung(M(i), j, s, op);
        void R(int i0, int j0, int i1, int j1, int s, string art, bool end = false) => bau.Raeume.Add(new Grossbau.Raum(M(i0), j0, M(i1), j1, s, art, end));

        int Dm = Math.Min(Tiefe, D - F);
        int a0 = form == 1 ? 0 : Halle;                          // Klassentrakt i a0..W, j F..F+Dm
        int ic = Mitte(a0, W);
        Fl(a0, F, W, F + Dm, 0, S);
        if (F > 0) Fl(ic - 2, 0, ic + 3, F, 0, S);

        // Turnhalle: zwei Geschosse hoch ohne Zwischendecke (Luftraum), hohe Fenster oben, Türen zum Flur, zur Seite und nach hinten
        if (form != 1)
        {
            int g0 = form == 2 ? D - Tiefe : F, g1 = g0 + Tiefe;
            Fl(0, g0, Halle, g1, 0, 2);
            bau.Luftraum.Add((M(1), g0 + 1, M(Halle - 1), g1 - 1, 1));
            R(1, g0 + 1, Halle - 1, g1 - 1, 0, "Turnhalle");
            for (int s = 0; s < 2; s++) WJ(Halle, F + 1, F + Dm - 1, s);
            O(Halle, F + 7, 0, Grossbau.Op.Doppeltuer); O(Halle, F + 8, 0, Grossbau.Op.Doppeltuer);
            O(0, g0 + 7, 0, Grossbau.Op.Doppeltuer); O(0, g0 + 8, 0, Grossbau.Op.Doppeltuer);
            O(Halle / 2, g1, 0, Grossbau.Op.Tuer);
        }

        // Flur je Geschoss (j 7..8), Wandlinien j = 6 und 9
        for (int s = 0; s < S; s++)
        {
            WI(F + 6, a0 + 1, W - 1, s); WI(F + 9, a0 + 1, W - 1, s);
            R(a0 + 1, F + 7, W - 1, F + 8, s, "Flur");
        }
        // zwei Treppenhäuser an den Enden des hinteren Bandes (Podest unten in der Flurwand)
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

        // Eingang mittig: Doppeltür, Vordach, Eingangshalle offen zum Flur
        O(ic, 0, 0, Grossbau.Op.Doppeltuer); O(ic + 1, 0, 0, Grossbau.Op.Doppeltuer);
        bau.Vordaecher.Add((Math.Min(M(ic - 1), M(ic + 2)), Math.Max(M(ic - 1), M(ic + 2)), 2));
        // Hintertür zum Schulhof durchs hintere Treppenhaus
        O(W - 2, F + Dm, 0, Grossbau.Op.Tuer);

        // vorderes Band: Querwände in allen Geschossen übereinander (Statik), Eingangshalle bleibt frei
        int w0 = ic - 2, w1 = ic + 3;
        var cutsV = Teilung(a0 + 1, W - 1, r, (Math.Min(w0, ic - 2), Math.Max(w1, ic + 3)));
        // hinteres Band zwischen den Treppenhäusern
        int h0 = a0 + 5, h1 = W - 5;
        var cutsH = Teilung(h0, h1, r, form == 1 ? (ic - 3, ic + 4) : (-9, -9));
        string[] vorn0 = { "Buero", "Klasse", "Kueche", "Klasse", "Buero" };
        string[] hinten0 = { "Klasse", "Geraete", "Klasse", "Lager" };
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
                    R(i0, F + 1, i1, F + 5, s, s == 0 ? vorn0[n % vorn0.Length] : (n % 3 == 1 ? "Archiv" : "Klasse"));
                }
                a = cut + 1; n++;
            }
            var listH = cutsH.Append(h1 + 1).ToList();
            a = h0; n = 0;
            foreach (int cut in listH)
            {
                int i0 = a, i1 = cut - 1;
                if (cut <= h1) WJ(cut, F + 10, F + Dm - 1, s);
                bool last = s == S - 1 && n == listH.Count - 1;
                bool aula = form == 1 && i0 <= ic && i1 >= ic + 1;
                string art = last ? "Labor" : aula ? (s == 0 ? "Aula" : "Archiv") : s == 0 ? hinten0[n % hinten0.Length] : "Klasse";
                O(i0 + 1, F + 9, s, Grossbau.Op.Tuer);
                if (aula) O(i1 - 1, F + 9, s, Grossbau.Op.Tuer);
                R(i0, F + 10, i1, F + Dm - 1, s, art, last);
                a = cut + 1; n++;
            }
        }

        // Zweiter Weg aufs Dach: Steigeisen an der Rückwand, Dachluke im obersten Flur; Aufbauten
        bau.Leitern.Add((M(a0 + 5), F + Dm, 0, 1));
        bau.Dachluken.Add((M(ic + 3), F + 7));
        bau.Aufbauten.Add((M(a0 + 3), F + 3, 1)); bau.Aufbauten.Add((M(W - 4), F + 12, 1));
        if (form != 1) bau.Aufbauten.Add((M(Halle / 2), (form == 2 ? D - Tiefe : F) + 7, 1));
        return bau;
    }

    /// <summary>Querwände im Band: Räume 6 bis 8 Zellen breit (Klassenräume), ein freizuhaltender Bereich ohne Querwand.</summary>
    private static List<int> Teilung(int i0, int i1, Rng r, (int a, int b) keep)
    {
        var cuts = new List<int>();
        int i = i0;
        while (true)
        {
            int cut = i + r.Int(6, 9);
            if (cut >= keep.a && cut <= keep.b) cut = keep.b + 1;
            if (cut > i1 - 4) break;
            cuts.Add(cut);
            i = cut + 1;
        }
        return cuts;
    }
}
