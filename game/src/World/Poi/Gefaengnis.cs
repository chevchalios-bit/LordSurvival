using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Gefängnis aus Blöcken (POI-Bauer 3, Lord 8.12.; Master v18 01d, 04d, 09). Vorbild: Gefängnis in 7 Days, nur realistischer, eigener Grundriss.
/// Umfassungsmauer 4 m mit Gitter und Tor, Verwaltung mit Wache, Büro, Umkleide und Waffenkammer (Endraum), Schleuse mit Gittertür ins Hafthaus.
/// Hafthaus: Zellen (2 × 3 m, Gittertür und Gitterfront) an zwei Galerien um einen Luftraum über alle Geschosse, Treppen an beiden Enden (zwei Wege),
/// Hintertür zum Hof. Wachtürme in den Mauerecken mit Leiterschacht und Dachluke.
/// Drei Bauformen: dreigeschossig mit zwei Wachtürmen hinten, zweigeschossig mit vier Wachtürmen, dreigeschossig mit seitlicher Verwaltung.
/// Größe: 36–60 × 34–50 m (Welt, höchstens eines je Welt).
/// </summary>
public static class Gefaengnis
{
    /// <summary>Tiefe des Hafthauses: Zellen 3, Gitterfront, Galerie 2, Luftraum 3, Galerie 2, Gitterfront, Zellen 3, Außenwände.</summary>
    public const int Tiefe = 16;
    /// <summary>Verwaltung: Breite (mit Wänden) und Tiefe.</summary>
    public const int VB = 12, VT = 9;
    /// <summary>Wachturm: Außenmaß 4 × 4 (innen 3 × 3).</summary>
    public const int Turm = 4;
    public const int MauerHoehe = 4;
    public static readonly string[] FormName = { "Hafthaus dreigeschossig, Türme hinten", "Hafthaus zweigeschossig, vier Türme", "Hafthaus dreigeschossig, Verwaltung seitlich" };

    public static (int form, bool links, int geschosse) Grundform(Building b)
    {
        var L = new Grossbau.Lage(b);
        var r = new Rng(Rng.Mix((ulong)(long)MathF.Round(b.Center.X * 2) * 0x9E3779B1UL ^ (ulong)(long)MathF.Round(b.Center.Y * 2), 0x6EF4));
        var forms = new List<int> { 0, 1 };
        if (L.W >= 40) forms.Add(2);
        int form = forms[r.Int(0, forms.Count)];
        return (form, r.Chance(0.5), form == 1 ? 2 : 3);
    }

    /// <summary>Lage der Verwaltung (i des linken Flurrands cv: Flur cv..cv+1) und Hafthausfront b.</summary>
    private static (int cv, int b, int vf) Lage(int form, int W, int D)
    {
        int b = Math.Max(12, D - Tiefe - 6);
        int cv = form == 2 ? 4 + VB / 2 : W / 2 - 1;
        return (cv, b, b - VT);
    }

    public static void Oeffnungen(Building b)
    {
        var (form, links, _) = Grundform(b);
        var L = new Grossbau.Lage(b);
        int W = L.W;
        int M(int i) => links ? i : W - i;
        var (cv, _, _) = Lage(form, W, L.D);
        // Mauertor und Verwaltungstür liegen in einer Flucht
        b.Openings.Add(new Opening(L.Mitte(M(cv), 0), L.Aussen, true));
        b.Openings.Add(new Opening(L.Mitte(M(cv + 1), 0), L.Aussen, true));
    }

    public static Grossbau.Bau Entwurf(Building bld, PoiBlocks.Plan p, Rng r)
    {
        var L = new Grossbau.Lage(p, bld.DoorSide);
        int W = L.W, D = L.D;
        var (form, links, S) = Grundform(bld);
        var bau = new Grossbau.Bau { ZombieArt = "haeftling", W = W, D = D, Form = form, EndTabelle = "waffenschrank", BueroTabelle = "polizei" };
        bau.Wand = BMat.Beton;
        bau.Attika = BMat.Beton;
        bau.InnenWand = BMat.Beton;
        int M(int i) => links ? i : W - i;
        void Fl(int i0, int j0, int i1, int j1, int s0, int s1) => bau.Fluegelrect(M(i0), j0, M(i1), j1, s0, s1);
        void WJ(int i, int j0, int j1, int s) => bau.WandJ(M(i), j0, j1, s);
        void WI(int j, int i0, int i1, int s) => bau.WandI(j, M(i0), M(i1), s);
        void O(int i, int j, int s, Grossbau.Op op) => bau.Oeffnung(M(i), j, s, op);
        void R(int i0, int j0, int i1, int j1, int s, string art, bool end = false) => bau.Raeume.Add(new Grossbau.Raum(M(i0), j0, M(i1), j1, s, art, end));

        var (cv, b, vf) = Lage(form, W, D);
        int a0 = 4, a1 = W - 4;                                     // Hafthaus i a0..a1, j b..b+Tiefe

        // Umfassungsmauer mit Tor (5 breit) vor der Verwaltung
        bau.Mauer = (Math.Min(M(0), M(W)), 0, Math.Max(M(0), M(W)), D, MauerHoehe);
        for (int k = -2; k <= 3; k++) bau.MauerTor.Add((M(cv + k), 0));

        // Hafthaus
        Fl(a0, b, a1, b + Tiefe, 0, S);
        int g1 = b + 4, g2 = b + 12;                                // Gitterfronten
        var walls = new List<int>();
        for (int i = cv - 1; i >= a0 + 4; i -= 3) walls.Add(i);
        for (int i = cv + 2; i <= a1 - 4; i += 3) walls.Add(i);
        walls.Sort();
        int e0 = walls.First(), e1 = walls.Last();                  // Endzonen a0+1..e0−1 und e1+1..a1−1 (Treppen)
        for (int s = 0; s < S; s++)
        {
            WI(g1, a0 + 1, a1 - 1, s); WI(g2, a0 + 1, a1 - 1, s);
            foreach (int i in walls) { WJ(i, b + 1, g1 - 1, s); WJ(i, g2 + 1, b + Tiefe - 1, s); }
            // Zellen: je 2 breit, eine Gittertür und eine Gitterfront; Schleuse (cv..cv+1) im Erdgeschoss
            for (int w = 0; w + 1 < walls.Count; w++)
            {
                int i0 = walls[w] + 1, i1 = walls[w + 1] - 1;
                foreach (var (jg, jr0, jr1) in new[] { (g1, b + 1, g1 - 1), (g2, g2 + 1, b + Tiefe - 1) })
                {
                    bool schleuse = s == 0 && jg == g1 && i0 == cv;
                    if (schleuse)
                    {
                        O(cv, b, 0, Grossbau.Op.Durchgang); O(cv + 1, b, 0, Grossbau.Op.Durchgang);
                        O(cv, g1, 0, Grossbau.Op.Gittertuer); O(cv + 1, g1, 0, Grossbau.Op.Gittertuer);
                        R(i0, jr0, i1, jr1, s, "Schleuse");
                        continue;
                    }
                    O(i0, jg, s, Grossbau.Op.Gittertuer);
                    for (int i = i0 + 1; i <= i1; i++) O(i, jg, s, Grossbau.Op.Gitter);
                    R(i0, jr0, i1, jr1, s, "Zelle");
                }
            }
            // Endzonen der Zellreihen: Dusche/Lager mit Tür zur Galerie
            foreach (var (i0, i1) in new[] { (a0 + 1, e0 - 1), (e1 + 1, a1 - 1) })
                foreach (var (jg, jr0, jr1) in new[] { (g1, b + 1, g1 - 1), (g2, g2 + 1, b + Tiefe - 1) })
                {
                    O(i0 + 1, jg, s, Grossbau.Op.Tuer);
                    R(i0, jr0, i1, jr1, s, jg == g1 ? "Lager" : "Umkleide");
                }
            R(a0 + 1, g1 + 1, a1 - 1, g2 - 1, s, s == 0 ? "Haftflur" : "Galerie");
        }
        // Luftraum über dem Haftflur (zwischen den Galerien), Treppen an beiden Enden quer über die Galerien
        for (int s = 1; s < S; s++) bau.Luftraum.Add((M(a0 + 4), g1 + 3, M(a1 - 4), g2 - 3, s));
        bau.Treppenhaus(M(a0 + 1), g1 + 2, 0, 1, links ? 1 : -1, 0, 0, S - 1);
        bau.Treppenhaus(M(a1 - 3), g1 + 2, 0, 1, links ? 1 : -1, 0, 0, S - 1);
        // Hintertür zum Hof aus der hinteren Endzone
        O(a1 - 2, b + Tiefe, 0, Grossbau.Op.Tuer);

        // Verwaltung vor dem Hafthaus: Flur cv..cv+1 zur Schleuse, Räume beidseits, eingeschossig
        int v0 = cv - VB / 2 + 1, v1 = v0 + VB;
        Fl(v0, vf, v1, b, 0, 1);
        WJ(cv - 1, vf + 1, b - 1, 0); WJ(cv + 2, vf + 1, b - 1, 0);
        int jm = vf + 4;
        WI(jm, v0 + 1, cv - 2, 0); WI(jm, cv + 3, v1 - 1, 0);
        O(cv, vf, 0, Grossbau.Op.Doppeltuer); O(cv + 1, vf, 0, Grossbau.Op.Doppeltuer);
        WI(b, v0 + 1, v1 - 1, 0);                                 // Hafthausfront innerhalb der Verwaltung (Durchgang zur Schleuse)
        R(cv, vf + 1, cv + 1, b - 1, 0, "Flur");
        O(cv - 1, vf + 2, 0, Grossbau.Op.Tuer); R(v0 + 1, vf + 1, cv - 2, jm - 1, 0, "Wache");
        O(cv + 2, vf + 2, 0, Grossbau.Op.Tuer); R(cv + 3, vf + 1, v1 - 1, jm - 1, 0, "Buero");
        O(cv - 1, jm + 2, 0, Grossbau.Op.Tuer); R(v0 + 1, jm + 1, cv - 2, b - 1, 0, "Umkleide");
        O(cv + 2, jm + 2, 0, Grossbau.Op.Tuer); R(cv + 3, jm + 1, v1 - 1, b - 1, 0, "Waffen", true);

        // Wachtürme in den Mauerecken: hinten immer, Form 1 auch vorn; Form 2 diagonal
        var ecken = form switch
        {
            1 => new[] { (0, D - Turm), (W - Turm, D - Turm), (0, 0), (W - Turm, 0) },
            2 => new[] { (W - Turm, D - Turm), (W - Turm, 0) },       // Verwaltung links, Türme rechts
            _ => new[] { (0, D - Turm), (W - Turm, D - Turm) },
        };
        foreach (var (ti, tj) in ecken)
        {
            Fl(ti, tj, ti + Turm, tj + Turm, 0, S);
            bool rechts = ti > 0;
            int di = rechts ? ti : ti + Turm;                        // Tür zur Hofseite (innen)
            O(di, tj + 2, 0, Grossbau.Op.Tuer);
            for (int s = 0; s < S; s++) R(ti + 1, tj + 1, ti + Turm - 1, tj + Turm - 1, s, "Turm");
            // Schacht nicht vor der Tür: Leiter an der Mauerseite
            int ci = rechts ? ti + 3 : ti + 1, cj = tj + 2;
            bau.Schaechte.Add((M(ci), cj, 0, S - 1));
            bau.Dachluken.Add((M(ci), cj));
        }

        // Aufbauten: Lüftung auf dem Hafthaus
        bau.Aufbauten.Add((M(a0 + 6), b + 2, 1)); bau.Aufbauten.Add((M(a1 - 6), b + Tiefe - 2, 1));
        return bau;
    }
}
