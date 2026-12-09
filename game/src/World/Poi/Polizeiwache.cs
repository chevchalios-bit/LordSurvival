using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Polizeiwache aus Blöcken (POI-Bauer 3, Lord 8.12.; Master v18 01d, 04d, 09). Vorbild: Polizeiwachen in 7 Days, nur realistischer, eigener Grundriss.
/// Haupttrakt mit Mittelflur (Büros vorn und hinten), Eingang mit Vordach und Doppeltür in die Wache, Treppenhaus, Arrestzellen mit Gittern im
/// Erdgeschoss, Fahrzeughalle mit Toren, Waffenkammer als Endraum im obersten Geschoss, Außenleiter und Dachluke als zweiter Weg.
/// Drei Bauformen (Varianten): L mit Halle hinten, Halle seitlich mit Rücksprung, T mit dreigeschossigem Haupttrakt und Zellentrakt hinten.
/// Größe: 22–30 × 14–26 m (Stadtplaner/Welt-Designer), kleinere Bauplätze bekommen nur den Haupttrakt mit Anbau.
/// </summary>
public static class Polizeiwache
{
    /// <summary>Tiefe des Haupttrakts (Zellen von Außenwand zu Außenwand): Büros 4, Flur 2, Büros 4, dazu drei Wandlinien.</summary>
    public const int Tiefe = 13;
    /// <summary>Zuletzt gewählte Bauform (Vorschau, Test): 0 L, 1 Halle seitlich, 2 T, 3 nur Haupttrakt.</summary>
    [ThreadStatic] public static int Form;
    /// <summary>Tiefe des Mittelrisalits (Eingangsbau vor der Front, alle Geschosse; gliedert die Hauptfassade).</summary>
    public const int Vorbau = 2;

    /// <summary>Bauform aus dem Bauplatz, unabhängig vom Zufallsstrom des Entwurfs (Generator, Vorschau und Entwurf sehen dieselbe):
    /// 0 L mit Halle hinten, 1 Halle seitlich, 2 T mit Zellentrakt (3 Geschosse), 3 nur Haupttrakt.</summary>
    public static (int form, bool hallLeft, int geschosse, int wm, int hw1, int f) Grundform(Building b)
    {
        var L = new Grossbau.Lage(b);
        int W = L.W, D = L.D;
        var r = new Rng(Rng.Mix((ulong)(long)MathF.Round(b.Center.X * 2) * 0x9E3779B1UL ^ (ulong)(long)MathF.Round(b.Center.Y * 2), 0x9011CE));
        int f = D >= Tiefe + Vorbau ? Vorbau : 0;                // Mittelrisalit vor der Front, wenn der Bauplatz tief genug ist
        var forms = new List<int>();
        if (W >= 20 && D >= Tiefe + f + 7) forms.Add(0);
        if (W >= 16 && D >= Tiefe + f) forms.Add(1);                // kleine Bauplätze (Stadtplaner 14–20 × 12–16): schmale Einstellhalle mit einem Tor
        if (W >= 22 && D >= Tiefe + f + 7) forms.Add(2);
        int form = forms.Count > 0 ? forms[r.Int(0, forms.Count)] : 3;
        bool hallLeft = r.Chance(0.5);
        int hw1 = W >= 26 ? 11 : W >= 20 ? 7 : 5;            // Halle seitlich: 2 Tore oder 1 Tor
        int wm = form == 1 ? W - hw1 : W;                      // Haupttrakt i 0..Wm
        return (form, hallLeft, form == 2 ? 3 : 2, wm, hw1, f);
    }

    public static readonly string[] FormName = { "L Halle hinten", "Halle seitlich", "T Zellentrakt", "Haupttrakt" };

    /// <summary>Haupteingang für den Generator (KindOpenings): Doppeltür mittig in der Front, zwei Türzellen.</summary>
    public static void Oeffnungen(Building b)
    {
        var (_, _, _, wm, _, _) = Grundform(b);
        var L = new Grossbau.Lage(b);
        int ic = wm / 2 - 1;
        b.Openings.Add(new Opening(L.Mitte(ic, 0), L.Aussen, true));
        b.Openings.Add(new Opening(L.Mitte(ic + 1, 0), L.Aussen, true));
    }

    public static Grossbau.Bau Entwurf(Building b, PoiBlocks.Plan p, Rng r)
    {
        var L = new Grossbau.Lage(p, b.DoorSide);
        int W = L.W, D = L.D;
        var bau = new Grossbau.Bau { ZombieArt = "polizist", W = W, D = D };
        // Baustoffe: Ziegel, Putz oder Sichtbeton; Attika passend
        int m = r.Int(0, 3);
        bau.Wand = m switch { 0 => BMat.Ziegel, 1 => BMat.Putz, _ => BMat.Beton };
        bau.Attika = m == 0 ? BMat.Ziegel : BMat.Beton;
        var (form, hallLeft, S, Wm, hw1, F) = Grundform(b);
        Form = form; bau.Form = form;
        int Dm = Math.Min(Tiefe, D - F);
        int ic = Wm / 2 - 1;
        // Haupttrakt j = F..F+Dm, davor der Mittelrisalit (6 Zellen breit, alle Geschosse) mit dem Eingang
        bau.Fluegelrect(0, F, Wm, F + Dm, 0, S);
        if (F > 0) bau.Fluegelrect(ic - 2, 0, ic + 3, F, 0, S);

        // Flur je Geschoss (j F+6..F+7), Wandlinien j = F+5 und F+8
        for (int s = 0; s < S; s++) { bau.WandI(F + 5, 1, Wm - 1, s); bau.WandI(F + 8, 1, Wm - 1, s); }

        // Treppenhaus im hinteren Band an der Außenwand gegenüber der Halle: Podest unten in der Flurwand (j = 8), oben an der Rückwand (j = 12)
        int iS = hallLeft ? Wm - 3 : 1;
        int iSw = hallLeft ? iS - 1 : iS + 3;                 // Seitenwand zum übrigen Band
        bau.Treppenhaus(iS, F + 8, 0, 1, 1, 0, 0, S - 1);
        for (int s = 0; s < S; s++)
        {
            bau.WandJ(iSw, F + 9, F + Dm - 1, s);
            for (int k = 0; k < 3; k++) bau.Oeffnung(iS + k, F + 8, s, Grossbau.Op.Durchgang);
            bau.Raeume.Add(new Grossbau.Raum(iS, F + 9, iS + 2, F + Dm - 1, s, "Treppe"));
        }
        int b0 = hallLeft ? 1 : iSw + 1, b1 = hallLeft ? iSw - 1 : Wm - 1;   // übriges hinteres Band

        // Eingang: Doppeltür mittig, Vordach 4 × 2, Wache dahinter offen zum Flur
        bau.Oeffnung(ic, 0, 0, Grossbau.Op.Doppeltuer); bau.Oeffnung(ic + 1, 0, 0, Grossbau.Op.Doppeltuer);
        bau.Vordaecher.Add((ic - 1, ic + 2, 2));
        int w0 = Math.Max(1, ic - 3), w1 = Math.Min(Wm - 1, ic + 4);

        // Vorderes Band je Geschoss: Räume zwischen Querwänden, Tür zum Flur
        for (int s = 0; s < S; s++)
        {
            var cuts = Teilung(1, Wm - 1, r, s == 0 ? (w0, w1) : F > 0 ? (ic - 2, ic + 3) : (-9, -9), Offen(bau, s - 1, F, F + 5));
            int a = 1;
            foreach (int cut in cuts.Append(Wm))
            {
                int i0 = a, i1 = cut - 1;
                if (cut < Wm) bau.WandJ(cut, F + 1, F + 4, s);
                if (s == 0 && i0 <= ic && i1 >= ic + 1)
                {
                    // Wache: breiter Durchgang zum Flur (2 Zellen), Theke
                    bau.Oeffnung(ic, F + 5, s, Grossbau.Op.Durchgang); bau.Oeffnung(ic + 1, F + 5, s, Grossbau.Op.Durchgang);
                    bau.Raeume.Add(new Grossbau.Raum(i0, F + 1, i1, F + 4, s, "Wache"));
                }
                else
                {
                    bau.Oeffnung(Math.Min(i0 + 1, i1), F + 5, s, Grossbau.Op.Tuer);
                    bau.Raeume.Add(new Grossbau.Raum(i0, F + 1, i1, F + 4, s, s == 0 && r.Chance(0.4) ? "Kueche" : "Buero"));
                }
                a = cut + 1;
            }
        }

        // Anbau hinten (Halle bzw. Zellentrakt): Durchgangsraum („Schleuse“, 3 Zellen) im hinteren Band mit Tür zum Anbau
        int hw = 10;
        int h0 = form switch { 0 => hallLeft ? 0 : Wm - hw, 2 => Wm / 2 - 5, _ => -1 };
        int pa = form switch { 0 => hallLeft ? 1 : Wm - 3, 2 => h0 + 1, _ => -1 };
        int ia = pa + 1;
        int wingS = form == 2 ? 2 : 1;

        // Hinteres Band: Erdgeschoss Arrestzellen mit Gittern zum Flur, oben Büros, Archiv, Umkleide, als Endraum die Waffenkammer
        for (int s = 0; s < S; s++)
        {
            // Abschnitte ohne Schleuse
            var segs = new List<(int a, int b)>();
            if (pa > 0 && s < wingS)
            {
                bau.WandJ(pa - 1, F + 9, F + Dm - 1, s); bau.WandJ(pa + 3, F + 9, F + Dm - 1, s);
                bau.Oeffnung(ia, F + 8, s, Grossbau.Op.Tuer);
                bau.Oeffnung(ia, F + Dm, s, Grossbau.Op.Tuer);
                bau.Raeume.Add(new Grossbau.Raum(pa, F + 9, pa + 2, F + Dm - 1, s, "Flur"));
                if (pa - 2 >= b0) segs.Add((b0, pa - 2));
                if (pa + 4 <= b1) segs.Add((pa + 4, b1));
            }
            else segs.Add((b0, b1));
            foreach (var (sa, sb) in segs)
            {
                if (sb - sa < 1) continue;
                if (s == 0)
                {
                    int i = sa;
                    while (i <= sb)
                    {
                        int i1 = sb - i <= 4 ? sb : i + 2;
                        for (int k = i; k <= i1; k++) bau.Oeffnung(k, F + 8, s, Grossbau.Op.Gitter);
                        bau.Oeffnung(i + 1, F + 8, s, Grossbau.Op.Gittertuer);
                        bau.Raeume.Add(new Grossbau.Raum(i, F + 9, i1, F + Dm - 1, s, "Zelle"));
                        if (i1 < sb) bau.WandJ(i1 + 1, F + 9, F + Dm - 1, s);
                        i = i1 + 2;
                    }
                    continue;
                }
                var cuts = Teilung(sa, sb, r, (-9, -9), Offen(bau, s - 1, F + 8, F + Dm));
                int a = sa, n = 0;
                var list = cuts.Append(sb + 1).ToList();
                foreach (int cut in list)
                {
                    int i0 = a, i1 = cut - 1;
                    if (cut <= sb) bau.WandJ(cut, F + 9, F + Dm - 1, s);
                    bool last = s == S - 1 && n == list.Count - 1 && (sa, sb) == segs[^1];
                    string art = last ? "Waffen" : new[] { "Buero", "Archiv", "Umkleide" }[r.Int(0, 3)];
                    bau.Oeffnung(Math.Min(i0 + 1, i1), F + 8, s, Grossbau.Op.Tuer);
                    bau.Raeume.Add(new Grossbau.Raum(i0, F + 9, i1, F + Dm - 1, s, art, last));
                    a = cut + 1; n++;
                }
            }
        }
        // Flure
        for (int s = 0; s < S; s++) bau.Raeume.Add(new Grossbau.Raum(1, F + 6, Wm - 1, F + 7, s, "Flur"));

        switch (form)
        {
            case 0:
            {
                // L: Fahrzeughalle hinten an einer Ecke, zwei Tore 3 × 3 zur Rückseite, Hintertür seitlich
                int h1 = h0 + hw, hd = Math.Min(D, F + Dm + 9);
                bau.Fluegelrect(h0, F + Dm, h1, hd, 0, 1);
                bau.WandI(F + Dm, h0, h1, 0);
                foreach (int t in new[] { h0 + 2, h0 + 6 }) for (int k = 0; k < 3; k++) bau.Oeffnung(t + k, hd, 0, Grossbau.Op.Tor);
                bau.Raeume.Add(new Grossbau.Raum(h0 + 1, F + Dm + 1, h1 - 1, hd - 1, 0, "Halle"));
                bau.Oeffnung(hallLeft ? h0 : h1, hd - 2, 0, Grossbau.Op.Tuer);
                break;
            }
            case 1:
            {
                // Halle seitlich, Front 2 Zellen zurückgesetzt (Rücksprung), Tore zur Straße, Tür vom Flurende
                int hh0 = Wm, hh1 = W, j0 = F + 2, hd = Math.Min(D, F + Dm + 1);
                bau.Fluegelrect(hh0, j0, hh1, hd, 0, 1);
                bau.WandJ(Wm, j0, hd, 0);
                foreach (int t in hw1 == 11 ? new[] { hh0 + 2, hh0 + 6 } : hw1 == 7 ? new[] { hh0 + 2 } : new[] { hh0 + 1 }) for (int k = 0; k < 3; k++) bau.Oeffnung(t + k, j0, 0, Grossbau.Op.Tor);
                bau.Oeffnung(Wm, F + 6, 0, Grossbau.Op.Tuer);
                bau.Oeffnung(hh1, hd - 3, 0, Grossbau.Op.Tuer);
                bau.Raeume.Add(new Grossbau.Raum(hh0 + 1, j0 + 1, hh1 - 1, hd - 1, 0, "Halle"));
                break;
            }
            case 2:
            {
                // T: Zellentrakt mittig hinten (2 Geschosse), Halle und Sammelzelle unten, Verwahrung und Archiv oben, ein Tor zum Hof
                int t1 = h0 + 10, td = Math.Min(D, F + Dm + 9);
                bau.Fluegelrect(h0, F + Dm, t1, td, 0, 2);
                for (int s = 0; s < 2; s++)
                {
                    bau.WandI(F + Dm, h0, t1, s);
                    bau.WandJ(h0 + 5, F + Dm + 1, td - 1, s);
                    bau.Oeffnung(h0 + 5, F + Dm + 3, s, Grossbau.Op.Tuer);
                    bau.Raeume.Add(new Grossbau.Raum(h0 + 1, F + Dm + 1, h0 + 4, td - 1, s, s == 0 ? "Halle" : "Zelle"));
                    bau.Raeume.Add(new Grossbau.Raum(h0 + 6, F + Dm + 1, t1 - 1, td - 1, s, s == 0 ? "Zelle" : "Archiv"));
                }
                for (int k = 0; k < 3; k++) bau.Oeffnung(h0 + 1 + k, td, 0, Grossbau.Op.Tor);
                bau.Oeffnung(t1, td - 2, 0, Grossbau.Op.Tuer);
                break;
            }
        }

        // Zweiter Weg: Steigeisen an der Rückwand aufs Dach, Dachluke in den obersten Flur
        int il = hallLeft ? Wm - 2 : 2;
        bau.Leitern.Add((form == 1 ? Wm - 3 : il, F + Dm, 0, 1));
        bau.Dachluken.Add((Wm / 2 + 3, F + 6));
        // Aufbauten: Lüftung auf dem Dach
        bau.Aufbauten.Add((3, F + 3, 1)); bau.Aufbauten.Add((Wm - 4, F + 10, 1));
        if (form == 0) bau.FensterVersatz = 0;
        return bau;
    }

    /// <summary>Querwände im Band i0..i1: Räume 3 bis 6 Zellen breit, ein freizuhaltender Bereich (Wache) bleibt ohne Querwand.</summary>
    /// <summary>Spalten i, in denen das Geschoss darunter in den Wandlinien j1 oder j2 eine Öffnung hat: dort keine Querwand darüber
    /// (Statik wie beim Spieler: eine Wand über Türsturz und Deckenfeld hätte zu viel Spannweite).</summary>
    private static HashSet<int> Offen(Grossbau.Bau bau, int s, int j1, int j2)
        => bau.Ops.Where(kv => kv.Key.s == s && (kv.Key.j == j1 || kv.Key.j == j2) && kv.Value is Grossbau.Op.Tuer or Grossbau.Op.Doppeltuer or Grossbau.Op.Durchgang or Grossbau.Op.Gittertuer or Grossbau.Op.Tor)
              .Select(kv => kv.Key.i).ToHashSet();

    private static List<int> Teilung(int i0, int i1, Rng r, (int a, int b) keep, HashSet<int> verboten = null)
    {
        var cuts = new List<int>();
        int i = i0;
        while (true)
        {
            int cut = i + r.Int(3, 7);
            if (cut >= keep.a && cut <= keep.b) cut = keep.b + 1;
            while (verboten != null && verboten.Contains(cut)) cut++;
            if (cut > i1 - 3) break;
            cuts.Add(cut);
            i = cut + 1;
        }
        return cuts;
    }
}
