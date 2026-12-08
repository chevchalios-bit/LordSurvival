using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Feuerwache aus Blöcken (POI-Bauer 3, Lord 8.12.; Master v18 01d, 04d, 09). Vorbild: Feuerwachen in 7 Days, nur realistischer, eigener Grundriss.
/// Fahrzeughalle mit Toren 3 × 3 zur Straße (Ausfahrt vorn, Stadtplaner), zweigeschossiger Mannschaftstrakt mit Flur, Treppenhaus, Umkleide,
/// Geräteraum, Schlafsaal, Küche und Wehrführerbüro (Endraum, Sanitätsbeute), Schlauchturm mit Leiterschacht und Dachluke, Außenleiter als zweiter Weg.
/// Drei Bauformen: Seitentrakt mit Turm an der Straße, Obergeschoss über der Halle, Durchfahrhalle mit Toren hinten und Turm am Hof.
/// Größe: 16–20 × 14–18 m (Stadtplaner, WorldGen.Civics).
/// </summary>
public static class Feuerwache
{
    /// <summary>Geschosse bis zur Turmspitze (Planung im Generator: Gebäudehöhe).</summary>
    public const int Hoehe = 4;
    public static readonly string[] FormName = { "Seitentrakt, Turm an der Hallenecke", "Obergeschoss über der Halle", "Durchfahrhalle, Turm seitlich" };

    /// <summary>Bauform aus dem Bauplatz (unabhängig vom Zufallsstrom des Entwurfs): Form, Halle links (sonst gespiegelt), Hallenbreite.</summary>
    public static (int form, bool hallLeft, int hw) Grundform(Building b)
    {
        var L = new Grossbau.Lage(b);
        var r = new Rng(Rng.Mix((ulong)(long)MathF.Round(b.Center.X * 2) * 0x9E3779B1UL ^ (ulong)(long)MathF.Round(b.Center.Y * 2), 0xF1E3));
        int form = r.Int(0, 3);
        bool hallLeft = r.Chance(0.5);
        int hw = L.W >= 19 ? 11 : 8;                       // 2 Tore oder 1 Tor; Mannschaftstrakt: Flur 2, Wand, Raumband ≥ 4
        return (form, hallLeft, hw);
    }

    /// <summary>Haupteingang für den Generator: Doppeltür des Mannschaftstrakts in der Front.</summary>
    public static void Oeffnungen(Building b)
    {
        var (_, hallLeft, hw) = Grundform(b);
        var L = new Grossbau.Lage(b);
        int M(int i) => hallLeft ? i : L.W - i;
        b.Openings.Add(new Opening(L.Mitte(M(hw + 1), 0), L.Aussen, true));
        b.Openings.Add(new Opening(L.Mitte(M(hw + 2), 0), L.Aussen, true));
    }

    public static Grossbau.Bau Entwurf(Building b, PoiBlocks.Plan p, Rng r)
    {
        var L = new Grossbau.Lage(p, b.DoorSide);
        int W = L.W, D = L.D;
        var (form, hallLeft, hw) = Grundform(b);
        var bau = new Grossbau.Bau { W = W, D = D, Form = form, EndTabelle = "feuerwehr", BueroTabelle = "feuerwehr" };
        bool ziegel = r.Chance(0.65);                            // klassisch Klinker, sonst Putz
        bau.Wand = ziegel ? BMat.Ziegel : BMat.Putz;
        bau.Attika = ziegel ? BMat.Ziegel : BMat.Beton;
        // Entwurf in „Halle links“-Koordinaten, gespiegelt über M
        int M(int i) => hallLeft ? i : W - i;
        int di = hallLeft ? 1 : -1;
        void F(int i0, int j0, int i1, int j1, int s0, int s1) => bau.Fluegelrect(M(i0), j0, M(i1), j1, s0, s1);
        void WJ(int i, int j0, int j1, int s) => bau.WandJ(M(i), j0, j1, s);
        void WI(int j, int i0, int i1, int s) => bau.WandI(j, M(i0), M(i1), s);
        void O(int i, int j, int s, Grossbau.Op op) => bau.Oeffnung(M(i), j, s, op);
        void R(int i0, int j0, int i1, int j1, int s, string art, bool end = false) => bau.Raeume.Add(new Grossbau.Raum(M(i0), j0, M(i1), j1, s, art, end));

        int ib = hw + 3;                                         // Flurwand; Raumband ib+1 .. W−1
        bool treppeHinten = form != 2;
        // Halle (eingeschossig, bei Form 1 mit Obergeschoss), Mannschaftstrakt zweigeschossig,
        // Schlauchturm 4 × 4 (innen 3 × 3) vom Boden bis Geschoss 3 in der Hallenecke hinten außen, bei der Durchfahrhalle mittig an der Außenseite
        int jt0 = form == 2 ? D / 2 - 1 : D - 3;                 // Turm innen j jt0..jt0+2
        F(0, 0, hw, D, 0, form == 1 ? 2 : 1);
        F(hw, 0, W, D, 0, 2);
        F(0, jt0 - 1, 4, jt0 + 3, 0, Hoehe);
        for (int s = 0; s < Hoehe; s++)
        {
            WJ(4, jt0, jt0 + 2, s); WI(jt0 - 1, 1, 3, s); WI(jt0 + 3, 1, 3, s);
            R(1, jt0, 3, jt0 + 2, s, "Turm");
        }
        O(4, jt0 + 1, 0, Grossbau.Op.Tuer);
        if (form == 1) O(4, jt0 + 1, 1, Grossbau.Op.Tuer);
        bau.Schaechte.Add((M(2), jt0 + 1, 0, Hoehe - 1));
        bau.Dachluken.Add((M(2), jt0 + 1));

        // Tore zur Straße (symmetrisch), bei der Durchfahrhalle auch hinten
        var tore = hw == 11 ? new[] { 2, 7 } : new[] { 3 };
        foreach (int t in tore)
            for (int k = 0; k < 3; k++)
            {
                O(t + k, 0, 0, Grossbau.Op.Tor);
                if (form == 2) O(t + k, D, 0, Grossbau.Op.Tor);
            }
        R(1, 1, hw - 1, D - 1, 0, "Halle");
        if (form != 2) O(hw - 2, D, 0, Grossbau.Op.Tuer);       // Hintertür der Halle
        // Wand Halle/Trakt mit zwei Türen
        WJ(hw, 1, D - 1, 0);
        O(hw, 2, 0, Grossbau.Op.Tuer); O(hw, D - 2, 0, Grossbau.Op.Tuer);

        // Eingang: Doppeltür in den Flur, kleines Vordach; Hintertür am Flurende
        O(hw + 1, 0, 0, Grossbau.Op.Doppeltuer); O(hw + 2, 0, 0, Grossbau.Op.Doppeltuer);
        bau.Vordaecher.Add((Math.Min(M(hw + 1), M(hw + 2)), Math.Max(M(hw + 1), M(hw + 2)), 1));
        O(hw + 1, D, 0, Grossbau.Op.Tuer);

        // Treppenhaus im Raumband (Lauf quer zum Flur, Podest unten in der Flurwand), hinten oder vorn
        int js = treppeHinten ? D - 3 : 1;                       // Spalte A; Mittelwand js+1; Spalte B js+2
        bau.Treppenhaus(M(ib), js, di, 0, 0, 1, 0, 1);
        for (int s = 0; s < 2; s++)
        {
            WJ(ib, 1, D - 1, s);
            R(hw + 1, 1, hw + 2, D - 1, s, "Flur");
            for (int k = 0; k < 3; k++) O(ib, js + k, s, Grossbau.Op.Durchgang);
            WI(treppeHinten ? D - 4 : 4, ib + 1, W - 1, s);
            R(ib + 1, js, W - 1, js + 2, s, "Treppe");
        }

        // Raumband zwischen Turmraum und Treppenhaus: Räume quer, Türen zum Flur
        // Querwände in beiden Geschossen übereinander (Statik wie beim Spieler: eine Innenwand frei auf der Decke trägt höchstens 2 Zellen weit)
        int b0 = treppeHinten ? 1 : 5, b1 = treppeHinten ? D - 5 : D - 1;
        var cuts = Teilung(b0, b1, r, new HashSet<int>());
        var list = cuts.Append(b1 + 1).ToList();
        for (int s = 0; s < 2; s++)
        {
            int a = b0, n = 0;
            string[] unten = { "Umkleide", "Geraete", "Lager", "Buero", "Kueche" };
            string[] oben = form == 1 ? new[] { "Aufenthalt", "Kueche", "Buero" } : new[] { "Schlafsaal", "Kueche", "Aufenthalt", "Buero" };
            foreach (int cut in list)
            {
                int j0 = a, j1 = cut - 1;
                if (cut <= b1) WI(cut, ib + 1, W - 1, s);
                bool last = s == 1 && n == list.Count - 1;
                string art = last ? "Buero" : s == 0 ? unten[Math.Min(n, unten.Length - 1)] : oben[Math.Min(n, oben.Length - 2)];
                O(ib, Math.Min(j0 + 1, j1), s, Grossbau.Op.Tuer);
                R(ib + 1, j0, W - 1, j1, s, art, last);
                a = cut + 1; n++;
            }
        }
        // Obergeschoss über der Halle (Form 1): ein Schlafsaal, Tür zum Flur (keine Querwände auf der weit gespannten Decke)
        if (form == 1)
        {
            WJ(hw, 1, D - 1, 1);
            O(hw, 3, 1, Grossbau.Op.Tuer);
            R(1, 1, hw - 1, D - 1, 1, "Schlafsaal");
        }
        // Zweiter Weg: Steigeisen an der Rückwand des Trakts aufs Dach; Lüftung auf dem Trakt, Sirene auf dem Turm
        bau.Leitern.Add((M(W - 2), D, 0, 1));
        bau.Aufbauten.Add((M(hw + 2), D / 2, 1));
        bau.Aufbauten.Add((M(3), jt0 + 2, 1));
        return bau;
    }

    /// <summary>Querwände im Band j0..j1: Räume 3 bis 6 Zellen tief, nicht über Öffnungen des Geschosses darunter.</summary>
    private static List<int> Teilung(int j0, int j1, Rng r, HashSet<int> verboten)
    {
        var cuts = new List<int>();
        int j = j0;
        while (true)
        {
            int cut = j + r.Int(3, 7);
            while (verboten.Contains(cut)) cut++;
            if (cut > j1 - 3) break;
            cuts.Add(cut);
            j = cut + 1;
        }
        return cuts;
    }
}
