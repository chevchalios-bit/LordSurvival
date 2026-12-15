using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.Gewerbe;

namespace LordSurvival.World;

/// <summary>
/// Tankstelle, Ausstattung und Umfeld (Lord 12.12.: „gut aussehen, detailreich, sinnvoll aufgebaut wie 7 Days“): Preisstele am Straßenrand,
/// Vordachblende mit Lichtband und Leuchten, Anfahrschutz an den Stützen, Poller und Zubehör an den Zapfinseln (Müllbehälter, Scheibenwisch-Eimer),
/// Tankdeckel und Entlüftungsrohre, Luft-/Wasserstation, Feuerlöscher, Vorbau am Kassenhaus (Eistruhe, Bank, Holzstapel, Reifen, Ölfässer,
/// Getränkekisten, Zeitungsständer, Kanister), Müllcontainer an der Seite, Dachaufbauten (Lüfter, Antenne) und Fluchtspuren (Koffer, Kanister).
/// Alles aus Blöcken (Mast der Stele) und Teilen; Teile ohne Halt fallen wie überall in Finish/Settle auf den Boden (nichts schwebt).
/// Zerstört: Stele abgeknickt oder liegend, Ruine: nur Stumpf. Geometrie in (u, v): u entlang der Front, v vom Kassenhaus nach außen.
/// </summary>
internal static partial class Tankstelle
{
    private sealed record Court(int Fx0, int Fz0, int Fx1, int Fz1, int Cx0, int Cz0, int Cx1, int Cz1, int RoofY, bool AlongX,
        List<(int x, int z)> Posts, List<(int x, int z)> Islands);

    private static void Details(Bau g, Info info, Court c)
    {
        var b = g.B; var p = g.P; int F = b.DoorSide;
        var rr = Seeded(b, 0x7A60);
        bool ax = AlongX(F), intakt = g.Intakt, ruine = g.Ruine;
        float sgn = F is 0 or 3 ? -1f : 1f;
        float baseV = F switch { 0 => g.Z0 + 0.5f, 1 => g.X1 + 0.5f, 2 => g.Z1 + 0.5f, _ => g.X0 + 0.5f };
        Vector3 Wd(float u, float v) => ax ? new Vector3(u, 0, baseV + sgn * v) : new Vector3(baseV + sgn * v, 0, u);
        Vector3 S(float su, float sy, float sv) => ax ? new Vector3(su, sy, sv) : new Vector3(sv, sy, su);
        float Gy(float x, float z) => MathF.Max(g.W.Height(x, z), g.Yg - 0.12f);
        // Teil mit Unterkante y0 über dem Gelände (Teile über 0,3 m brauchen einen Block daneben, sonst fallen sie in Finish herunter)
        void Add(float u, float v, float y0, Vector3 s, string name, Mat m)
        {
            var q = Wd(u, v);
            p.Props.Add((new Vector3(q.X, Gy(q.X, q.Z) + y0 + s.Y / 2, q.Z), s, name, m));
        }
        // Teil mit absoluter Mittenhöhe (Vordach, Dach, Inselplatte)
        void AddAbs(float u, float v, float yc, Vector3 s, string name, Mat m)
        {
            var q = Wd(u, v);
            p.Props.Add((new Vector3(q.X, yc, q.Z), s, name, m));
        }
        void Flat(float u, float v, Vector3 s, string name, Mat m)
        {
            var q = Wd(u, v);
            p.Litter.Add((new Vector3(q.X, Gy(q.X, q.Z) + s.Y / 2, q.Z), s, name, m));
        }
        bool Blocked(float u, float v, float r)
        {
            var q = Wd(u, v);
            for (int x = (int)MathF.Floor(q.X - r); x <= (int)MathF.Floor(q.X + r); x++)
                for (int z = (int)MathF.Floor(q.Z - r); z <= (int)MathF.Floor(q.Z + r); z++)
                    if (p.Cells.TryGetValue((x, g.Yg, z), out var k) && k.Part is PoiBlocks.Part.Stuetze or PoiBlocks.Part.Insel or PoiBlocks.Part.Wand or PoiBlocks.Part.Ecke) return true;
            return false;
        }
        int kU0 = ax ? g.X0 : g.Z0, kU1 = (ax ? g.X1 : g.Z1) + 1;        // Kassenhaus von kU0 bis kU1 (Kanten)
        int kDepth = ax ? g.Z1 - g.Z0 : g.X1 - g.X0;
        float kuMid = (kU0 + kU1) / 2f;

        // ---------------------------------------------------------------- Kassenhaus: Vorbau (Eistruhe, Bank, Holzstapel …)
        FrontStuff(g, F, ax, rr, Wd, S, Gy, Add, Flat, kU0, kU1);

        // ---------------------------------------------------------------- Dach: Lüfter, Antenne
        {
            float roofY = g.Top + 0.2f;
            float vr = -(kDepth - 1.6f);
            foreach (float uu in new[] { kU0 + 2.3f, kU1 - 2.3f })
            {
                if (rr.Chance(0.25)) continue;
                AddAbs(uu, vr, roofY + 0.25f, S(0.7f, 0.5f, 0.7f), "Lüfter", Mat.Steel);
                AddAbs(uu, vr, roofY + 0.56f, S(0.95f, 0.12f, 0.95f), "Lüfterhaube", Mat.Steel);
                AddAbs(uu, vr, roofY + 0.05f, S(0.8f, 0.1f, 0.8f), "Lüftersockel", Mat.Concrete);
            }
            float au = kuMid + (rr.Chance(0.5) ? 1.2f : -1.2f);
            if (intakt || rr.Chance(0.6))
            {
                AddAbs(au, vr - 0.6f, roofY + 1.6f, S(0.05f, 3.2f, 0.05f), "Antenne", Mat.Steel);
                for (int k = 0; k < 3; k++) AddAbs(au, vr - 0.6f, roofY + 1.2f + k * 0.55f, S(0.9f - k * 0.22f, 0.03f, 0.03f), "Antenne", Mat.Steel);
            }
        }

        if (c == null) return;

        // ---------------------------------------------------------------- Vorplatz
        int uLo = ax ? c.Fx0 : c.Fz0, uHi = ax ? c.Fx1 : c.Fz1;
        int farCell = F switch { 0 => c.Fz0, 1 => c.Fx1, 2 => c.Fz1, _ => c.Fx0 };
        float vFar = F switch { 2 => c.Fz1 + 1 - baseV, 0 => baseV - c.Fz0, 1 => c.Fx1 + 1 - baseV, _ => baseV - c.Fx0 };
        int ua0 = ax ? c.Cx0 : c.Cz0, ua1 = (ax ? c.Cx1 : c.Cz1) + 1;
        int da0 = ax ? c.Cz0 : c.Cx0, da1 = ax ? c.Cz1 : c.Cx1;
        float vNear = F is 2 or 1 ? da0 - baseV : baseV - (da1 + 1), vFarC = F is 2 or 1 ? da1 + 1 - baseV : baseV - da0;
        float ry = c.RoofY;
        bool lowSide = rr.Chance(0.5);   // Preisstele und Luftstation auf dieser Seite, Entlüftungsrohre gegenüber

        // Vordachblende (Markenfarbe mit weißem Streifen) und Lichtband unter dem Blech
        if (!ruine)
        {
            float lenU = ua1 - ua0, lenV = vFarC - vNear, uc = (ua0 + ua1) / 2f, vc = (vNear + vFarC) / 2f;
            AddAbs(uc, vNear - 0.03f, ry, S(lenU + 0.1f, 0.8f, 0.1f), "Vordachblende", Mat.Facade);
            AddAbs(uc, vFarC + 0.03f, ry, S(lenU + 0.1f, 0.8f, 0.1f), "Vordachblende", Mat.Facade);
            AddAbs(ua0 - 0.03f, vc, ry, S(0.1f, 0.8f, lenV + 0.1f), "Vordachblende", Mat.Facade);
            AddAbs(ua1 + 0.03f, vc, ry, S(0.1f, 0.8f, lenV + 0.1f), "Vordachblende", Mat.Facade);
            AddAbs(uc, vNear - 0.045f, ry - 0.34f, S(lenU + 0.12f, 0.12f, 0.13f), "Vordachblende", Mat.Plaster);   // weißer Streifen unten
            AddAbs(uc, vFarC + 0.045f, ry - 0.34f, S(lenU + 0.12f, 0.12f, 0.13f), "Vordachblende", Mat.Plaster);
            AddAbs(ua0 - 0.045f, vc, ry - 0.34f, S(0.13f, 0.12f, lenV + 0.12f), "Vordachblende", Mat.Plaster);
            AddAbs(ua1 + 0.045f, vc, ry - 0.34f, S(0.13f, 0.12f, lenV + 0.12f), "Vordachblende", Mat.Plaster);
            AddAbs(uc, vNear - 0.045f, ry + 0.36f, S(lenU + 0.12f, 0.08f, 0.13f), "Vordachblende", Mat.Roof);    // dunkle Kante oben
            AddAbs(uc, vFarC + 0.045f, ry + 0.36f, S(lenU + 0.12f, 0.08f, 0.13f), "Vordachblende", Mat.Roof);
            // Name des POI auf beiden Längsseiten (lesbar, Lord 12.12.)
            {
                string nm = NameOf(b); float gl = Fit(nm, lenU * 0.8f, 0.42f);
                var dv = ax ? new Vector2(0, sgn) : new Vector2(sgn, 0);
                var qf = Wd(uc, vFarC + 0.105f); var qn = Wd(uc, vNear - 0.105f);
                Text(g, new Vector3(qf.X, ry + 0.04f, qf.Z), dv, nm, new Color(0.97f, 0.96f, 0.92f), gl, false);
                Text(g, new Vector3(qn.X, ry + 0.04f, qn.Z), -dv, nm, new Color(0.97f, 0.96f, 0.92f), gl, false);
            }
        }
        foreach (var (ix, iz) in c.Islands)
        {
            float iu = (ax ? ix : iz) + 0.5f, id = (ax ? iz : ix) + 0.5f;
            float iv = F is 2 or 1 ? id - baseV : baseV - id;
            if (!ruine || rr.Chance(0.4))
            {
                AddAbs(iu, iv, ry - 0.06f, S(1.2f, 0.07f, 0.34f), "Lampe", Mat.Plaster);       // Leuchtstoffwanne
                AddAbs(iu, iv - 1.1f, ry - 0.06f, S(1.2f, 0.07f, 0.34f), "Lampe", Mat.Plaster);
                AddAbs(iu, iv + 1.1f, ry - 0.06f, S(1.2f, 0.07f, 0.34f), "Lampe", Mat.Plaster);
            }
        }

        // Anfahrschutz an jeder Stütze: Betonmanschette mit Warnband, dazu ein Feuerlöscher an der ersten Stütze zum Kassenhaus
        foreach (var (px, pz) in c.Posts)
        {
            float pu = ax ? px + 0.5f : pz + 0.5f, pd = ax ? pz + 0.5f : px + 0.5f;
            float pv = F is 2 or 1 ? pd - baseV : baseV - pd;
            Add(pu, pv, 0, S(0.55f, 0.45f, 0.55f), "Anfahrschutz", Mat.Concrete);
            Add(pu, pv, 0.2f, S(0.58f, 0.12f, 0.58f), "Anfahrschutz", Mat.Facade);
        }
        if (c.Posts.Count > 0)
        {
            var (px, pz) = c.Posts.OrderBy(t => (ax ? MathF.Abs(t.x - kuMid) : MathF.Abs(t.z - kuMid)) + (ax ? MathF.Abs(t.z + 0.5f - baseV) : MathF.Abs(t.x + 0.5f - baseV))).First();
            float pu = ax ? px + 0.5f : pz + 0.5f, pd = ax ? pz + 0.5f : px + 0.5f;
            float pv = F is 2 or 1 ? pd - baseV : baseV - pd;
            if (intakt || rr.Chance(0.5))
            {
                Add(pu, pv - 0.19f, 1.05f, S(0.3f, 0.55f, 0.12f), "Feuerlöscher", Mat.Roof);
                Add(pu, pv - 0.19f, 1.62f, S(0.26f, 0.12f, 0.13f), "Feuerlöscher", Mat.Steel);
            }
        }

        // Poller an den Inselenden, Zubehör auf den Inseln, Tankdeckel im Boden, Gully
        int ii = 0;
        foreach (var (ix, iz) in c.Islands)
        {
            float iu = (ax ? ix : iz) + 0.5f, id = (ax ? iz : ix) + 0.5f;
            float iv = F is 2 or 1 ? id - baseV : baseV - id;
            foreach (int e in new[] { -1, 1 })
            {
                int dd = (ax ? iz : ix) + e * 2;
                if (dd < (ax ? c.Fz0 : c.Fx0) || dd > (ax ? c.Fz1 : c.Fx1)) continue;   // im Vorplatz des Grundstücks (auch knapp vor/hinter dem Vordach)
                foreach (float off in new[] { -0.45f, 0.45f })
                {
                    if (!intakt && rr.Chance(0.3)) continue;
                    Add(iu + off, iv + e * 2f, 0, S(0.14f, 0.95f, 0.14f), "Poller", Mat.Steel);
                    Add(iu + off, iv + e * 2f, 0.55f, S(0.16f, 0.2f, 0.16f), "Poller", Mat.Facade);
                }
            }
            // Zubehör oben auf der Insel (Halbblock, Oberkante 0,5 m): Müllbehälter an einem Ende, Wischereimer mit Abzieher am anderen
            float top = g.Yg + 0.5f;
            if (ii % 2 == 0 && (intakt || rr.Chance(0.6)))
            {
                AddAbs(iu, iv - 1f, top + 0.45f, S(0.55f, 0.9f, 0.5f), "Muelltonne", Mat.Steel);
                if (!intakt && rr.Chance(0.5)) Flat(iu + 0.3f, iv - 1.4f, S(0.3f, 0.12f, 0.25f), "Papier", Mat.Plaster);
            }
            if (intakt || rr.Chance(0.6))
            {
                AddAbs(iu - 0.12f, iv + 1f, top + 0.27f, S(0.37f, 0.55f, 0.34f), "Eimer", Mat.Steel);
                AddAbs(iu + 0.17f, iv + 1f, top + 0.45f, S(0.035f, 0.9f, 0.035f), "Abzieher", Mat.Wood);
                AddAbs(iu + 0.17f, iv + 1f, top + 0.92f, S(0.3f, 0.05f, 0.05f), "Abzieher", Mat.Roof);
            }
            // Gully und Tankdeckel im Boden
            Flat(iu + 1.5f, iv + 1.2f, S(0.55f, 0.012f, 0.55f), "Gully", Mat.Steel);
            Flat(iu - 1.3f, iv, S(0.62f, 0.012f, 0.62f), "Tankdeckel", ii % 2 == 0 ? Mat.Facade : Mat.Steel);
            ii++;
        }

        // Preisstele (Mast aus Stahlsäulen, Tafel an beiden Seiten) an der Straßenecke des Grundstücks; zerstört geknickt, Ruine liegend
        {
            int ucell = lowSide ? uLo : uHi;
            int tx = ax ? ucell : farCell, tz = ax ? farCell : ucell;
            int poleH = intakt ? 6 : ruine ? 2 : rr.Chance(0.5) ? 6 : 3;
            PoiBlocks.Put(p, tx, g.Yg - 1, tz, BShape.Block, BMat.Beton, 0, PoiBlocks.Part.Fundament);
            PoiBlocks.Column(g.W, p, tx, g.Yg - 1, tz, BMat.Beton);
            for (int y = 0; y < poleH; y++) PoiBlocks.Put(p, tx, g.Yg + y, tz, BShape.Saeule, BMat.Stahl, 0, PoiBlocks.Part.Stuetze);
            float tu = ucell + 0.5f, tv = vFar - 0.5f;
            if (poleH >= 5)
            {
                float y0 = 3.5f;
                Add(tu, tv, y0, S(1.7f, 2.2f, 0.36f), "Preisstele", Mat.Facade);                       // Korpus
                Add(tu, tv, y0 + 2.2f, S(1.78f, 0.07f, 0.44f), "Preisstele", Mat.Steel);              // Abdeckung
                Add(tu, tv, y0 + 1.62f, S(1.5f, 0.5f, 0.42f), "Preisstele", Mat.Plaster);             // Markenfeld
                Add(tu - 0.6f, tv, y0 + 1.66f, S(0.24f, 0.24f, 0.44f), "Preisstele", Mat.Roof);       // Emblem (v12: links außen, überdeckt den Namen nicht)
                for (int k = 0; k < 3; k++)
                {
                    Add(tu, tv, y0 + 0.14f + k * 0.47f, S(1.5f, 0.38f, 0.42f), "Preisstele", Mat.Roof);   // Anzeigefeld
                    Add(tu + 0.3f, tv, y0 + 0.2f + k * 0.47f, S(0.78f, 0.3f, 0.44f), "Preisstele", Mat.Roof);   // Ziffernfeld (dunkel, LED)
                    Add(tu - 0.42f, tv, y0 + 0.2f + k * 0.47f, S(0.58f, 0.3f, 0.44f), "Preisstele", k == 0 ? Mat.Facade : Mat.Steel);   // Sortenfeld
                }
                // Lesbare Preise und Name (Lord 12.12.: „Anzeigetafel sollte verschiedene Preise anzeigen“), beide Tafelseiten
                {
                    var q0 = Wd(tu, tv); float gy = Gy(q0.X, q0.Z);
                    var dv = ax ? new Vector2(0, sgn) : new Vector2(sgn, 0);
                    var prices = PricesOf(b);
                    foreach (int side in new[] { 1, -1 })
                    {
                        var face = dv * side;
                        Vector3 P(float u, float y) { var q = Wd(u, tv + side * 0.235f); return new Vector3(q.X, gy + y, q.Z); }
                        for (int k = 0; k < 3; k++)
                        {
                            float yc = y0 + 0.35f + k * 0.47f;
                            if (!intakt && rr.Chance(0.3)) continue;   // Feld zerschossen/ausgefallen
                            var (sorte, cent) = prices[k];
                            var led = intakt ? new Color(1f, 0.72f, 0.18f) : new Color(0.6f, 0.45f, 0.2f);
                            Text(g, P(tu - 0.42f, yc), face, sorte.Replace(" ", "\n"), new Color(0.97f, 0.97f, 0.95f), sorte.Contains(' ') ? 0.085f : 0.11f, false);
                            Text(g, P(tu + 0.24f, yc - 0.01f), face, Euro(cent), led, 0.22f, intakt);
                            Text(g, P(tu + 0.6f, yc + 0.06f), face, "9", led, 0.1f, intakt);
                        }
                        string nm = NameOf(b).Replace(" & ", "\n& ");
                        if (nm.Length > 11 && !nm.Contains('\n')) { int sp = nm.IndexOf(' '); if (sp > 0) nm = nm[..sp] + "\n" + nm[(sp + 1)..]; }
                        Text(g, P(tu + 0.15f, y0 + 1.87f), face, nm, new Color(0.08f, 0.08f, 0.09f), Fit(nm, 0.95f, 0.15f), false);   // v12: rechts vom Emblem, frei lesbar
                    }
                }
                if (!intakt)
                {
                    // Tafel zerschossen: zwei Anzeigefelder fehlen (Löcher in der Stele)
                    p.Props.RemoveAll(t => t.name == "Preisstele" && t.s.Z > 0.4f && t.m == Mat.Plaster && rr.Chance(0.5));
                }
            }
            else
            {
                // abgeknickt: Tafel liegt vor dem Mast, Anzeigefeld nach oben
                float sd = lowSide ? 1f : -1f;
                Add(tu + sd * 1.9f, tv - 0.5f, 0, S(1.7f, 0.32f, 2.2f), "Preisstele", Mat.Facade);
                Add(tu + sd * 1.9f, tv - 0.5f, 0.3f, S(1.4f, 0.04f, 1.6f), "Preisstele", Mat.Roof);
            }
        }

        // Entlüftungsrohre der Erdtanks am Grundstücksrand (Stahlrohr, Kappe), Luft-/Wasserstation
        {
            bool atHi = lowSide;
            float eu = atHi ? uHi + 0.65f : uLo + 0.35f;
            for (int k = 0; k < 2; k++)
            {
                float ev = vFar - 2.4f - k * 0.5f;
                if (Blocked(eu, ev, 0.2f)) continue;
                Add(eu, ev, 0, S(0.1f, 4.0f, 0.1f), "Entlüftung", Mat.Steel);
                Add(eu, ev, 3.95f, S(0.16f, 0.08f, 0.16f), "Entlüftung", Mat.Steel);
            }
            // Luft- und Wasserstation an der anderen Grundstücksseite nahe dem Kassenhaus
            float au = lowSide ? uLo + 0.55f : uHi + 0.45f;
            float av = vFar - 2.4f;
            if (!Blocked(au, av, 0.4f))
            {
                Add(au, av, 0, S(0.38f, 1.35f, 0.34f), "Luftstation", Mat.Facade);
                Add(au, av, 1.0f, S(0.3f, 0.22f, 0.36f), "Luftstation", Mat.Plaster);
                Flat(au + 0.35f, av + 0.1f, S(0.45f, 0.05f, 0.45f), "Luftschlauch", Mat.Roof);
            }
        }

        // Müllcontainer in der breiteren Seitenlücke neben dem Kassenhaus
        {
            int left = kU0 - uLo, right = uHi + 1 - kU1;
            if (Math.Max(left, right) >= 2)
            {
                float cu = left >= right ? (uLo + kU0) / 2f : (kU1 + uHi + 1) / 2f;
                float cv = Blocked(cu, -8.5f, 0.9f) ? -2.2f : -8.5f;   // v14: weiter hinten – vorn liegt jetzt die Lagertür in der Seitenwand
                if (!Blocked(cu, cv, 0.9f))
                {
                    // v15 (Lord t52u): Müllecke aus echten Modellen statt Kasten-Container – zwei rostige Tonnen, Metalltonne, Müllsäcke
                    void Dm(float du, float dv, string set) { var qq = Wd(cu + du, cv + dv); qq.Y = MathF.Max(g.W.Height(qq.X, qq.Z), g.Yg - 0.12f); p.Deko.Add((qq, Wd(0, 1) - Wd(0, 0) is var dd ? new Vector2(dd.X, dd.Z) : Vector2.Up, set)); }
                    Dm(-0.55f, 0f, "dm:muelltonne_rost"); Dm(0.15f, 0f, "dm:muelltonne_rost"); Dm(0.85f, 0.05f, "fab:tonne:h0.9");
                    Dm(-0.2f, 0.75f, "dm:muellsack_prall"); Dm(0.5f, 0.8f, "dm:muellsack"); Dm(1.35f, 0.6f, "dm:muellsack_eingesunken");
                }
            }
        }

        // Fluchtspuren (gut erhalten: Auto stehen gelassen): Koffer und Kanister neben der ersten Insel, Einkaufstüte, liegen gelassene Zapfpistole
        if (c.Islands.Count > 0)
        {
            var (ix, iz) = c.Islands[0];
            float iu = (ax ? ix : iz) + 0.5f, id = (ax ? iz : ix) + 0.5f;
            float iv = F is 2 or 1 ? id - baseV : baseV - id;
            if (intakt || rr.Chance(0.5))
            {
                var at = Wd(iu - 1.15f, iv + 0.7f); at.Y = Gy(at.X, at.Z);
                foreach (var (pc, ps, pm) in PoiBlocks.LuggageParts(at, rr.Chance(0.5), rr.Chance(0.5))) p.Props.Add((pc, ps, "Koffer", pm));
            }
            for (int k = 0; k < 2; k++)
                Add(iu + 1.2f + k * 0.28f, iv - 0.6f, 0, S(0.14f, 0.5f, 0.34f), "Kanister", Mat.Roof);
        }
    }

    private static void AddWorldBag(Action<float, float, float, Vector3, string, Mat> add, float u, float v)
        => add(u, v, 0, new Vector3(0.5f, 0.55f, 0.46f), "Muellsack", Mat.Carpet);

    /// <summary>Vorbau am Kassenhaus wie im Vorbild: Eistruhe mit Schild, Holzbank, Brennholzstapel, Reifenwand, Ölfässer, Getränkekisten,
    /// Zeitungsständer. Plätze aus der freien Frontwand (nie vor Tür, Tor oder mit weniger als 1 Block Abstand zur Öffnung, BAUANLEITUNG §12).</summary>
    private static void FrontStuff(Bau g, int F, bool ax, Rng rr, Func<float, float, Vector3> Wd, Func<float, float, float, Vector3> S,
        Func<float, float, float> Gy, Action<float, float, float, Vector3, string, Mat> Add, Action<float, float, Vector3, string, Mat> Litter, int kU0, int kU1)
    {
        int lo = Lo(g, F), hi = Hi(g, F);
        var free = new List<int>();
        for (int u = lo + 1; u < hi; u++)
        {
            bool near = false;
            for (int d = -1; d <= 1; d++) if (Get(g, F, u + d) is Op.Tuer or Op.Tor) near = true;
            if (!near) free.Add(u);
        }
        var order = free.OrderBy(_ => rr.Range(0f, 1f)).ToList();
        var used = new HashSet<int>();
        bool Take(int u, int w = 1)
        {
            for (int k = 0; k < w; k++) if (!free.Contains(u + k) || used.Contains(u + k)) return false;
            for (int k = 0; k < w; k++) used.Add(u + k);
            return true;
        }
        float V(float depth) => 0.125f + 0.06f + depth / 2f;
        float U(int u, int w = 1) => u + w / 2f;
        bool ok = g.Intakt;
        // Eistruhe (2 Zellen) mit Schild darüber an der Wand
        foreach (int u in order)
            if (Take(u, 2))
            {
                float cu = U(u, 2), v = V(0.65f);
                Add(cu, v, 0.05f, S(1.2f, 0.85f, 0.65f), "Eistruhe", Mat.Plaster);
                Add(cu, v, 0.9f, S(1.26f, 0.07f, 0.7f), "Eistruhe", Mat.Steel);
                Add(cu, 0.125f + 0.03f, 1.02f, S(0.8f, 0.4f, 0.04f), "Eisschild", Mat.Facade);   // Schild an der Wand (Eistruhe darunter hält es)
                break;
            }
        // Holzbank (Modell) vor einer freien Zelle
        foreach (int u in order)
            if (Take(u, 1))
            {
                var q = Wd(U(u), V(0.5f)); q.Y = Gy(q.X, q.Z);
                var outV = OutV(F);
                if (!Model(g, "bank_holz", q, outV)) Add(U(u), V(0.45f), 0, S(1.0f, 0.5f, 0.4f), "Bank", Mat.Wood);
                break;
            }
        // Brennholz (Modell), Reifenstapel mit angelehntem Reifen, Fässer, Getränkekisten, Zeitungsständer, Kanisterstapel
        string[] items = { "holz", "reifen", "faesser", "kisten", "zeitung", "kanister" };
        foreach (var item in items)
        {
            if (!ok && rr.Chance(0.4)) continue;
            foreach (int u in order)
                if (Take(u, 1))
                {
                    float cu = U(u);
                    switch (item)
                    {
                        case "holz": Add(cu, V(0.44f), 0, S(0.97f, 1.12f, 0.44f), "Holzstapel", Mat.Wood); break;
                        case "reifen":
                            Add(cu - 0.1f, V(0.63f), 0, S(0.67f, 0.49f, 0.63f), "Reifenstapel", Mat.Roof);
                            Add(cu + 0.18f, V(0.3f) + 0.15f, 0, S(0.6f, 0.59f, 0.29f), "Reifen", Mat.Roof);
                            break;
                        case "faesser":
                            Add(cu - 0.25f, V(0.6f), 0, S(0.6f, 0.88f, 0.6f), "Fass", Mat.Steel);
                            Add(cu + 0.3f, V(0.6f) + 0.05f, 0, S(0.6f, 0.88f, 0.6f), "Fass", Mat.Steel);
                            break;
                        case "kisten":
                            Add(cu, V(0.5f), 0, S(0.6f, 0.3f, 0.4f), "Kiste", Mat.Wood);
                            Add(cu, V(0.5f), 0.3f, S(0.6f, 0.3f, 0.4f), "Kiste", Mat.Wood);
                            Add(cu - 0.25f, V(0.5f), 0.6f, S(0.6f, 0.3f, 0.4f), "Kiste", Mat.Wood);
                            break;
                        case "zeitung":
                            Add(cu, V(0.35f), 0, S(0.5f, 1.0f, 0.35f), "Zeitungsständer", Mat.Steel);
                            Add(cu, V(0.35f) + 0.19f, 0.45f, S(0.44f, 0.45f, 0.03f), "Zeitungsständer", Mat.Plaster);
                            break;
                        default:
                            for (int k = 0; k < 3; k++) Add(cu - 0.3f + k * 0.3f, V(0.2f), 0, S(0.3f, 0.5f, 0.14f), "Kanister", Mat.Roof);
                            Add(cu, V(0.2f) + 0.2f, 0, S(0.9f, 0.04f, 0.3f), "Kanisterstapel", Mat.Steel);
                            break;
                    }
                    break;
                }
        }
    }
}
