using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.Gewerbe;

namespace LordSurvival.World;

/// <summary>
/// Tankstelle, Grundstück (Lord 12.12.: „Das ganze braucht ein Grundstück, nicht nur das Gebäude, und alles sollte Asphalt sein“, „mehr Details,
/// 7-Days-Tankstellen als Vergleich“): Hof = Grundstück plus 3 m an Seiten und Rückseite (ganz Asphalt, kein Gras), niedrige Betonmauer an
/// Seiten/Rückseite, Bordstein an der Straßenkante zwischen den Zufahrten, Stellplätze mit Radstoppern und Wracks, Lieferzone hinten
/// (Paletten, Reifen, Fässer, Propantank, Schubkarre, Leiter – Fab-Wasteland/Construction), Getränkeautomat und Propan-Käfig an der Fassade,
/// Öldosen auf den Inseln, Pylonen an den Zufahrten. Fab-Modelle ohne Kollision; Teile aus Props stehen alle auf dem Boden (nichts schwebt).
/// </summary>
internal static partial class Tankstelle
{
    private const float ParkW = 8.5f, LaneW = 5.7f;
    private static Rect2 YardRect(Building b, int ps)
    {
        var L = b.Lot; const float mg = 3f;
        bool ax = AlongX(b.DoorSide);
        float lo = ps < 0 ? ParkW : mg, hi = ps > 0 ? ParkW : mg;   // Rand entlang der Front (u)
        float x0 = L.Position.X - (ax ? lo : mg), z0 = L.Position.Y - (ax ? mg : lo), x1 = L.End.X + (ax ? hi : mg), z1 = L.End.Y + (ax ? mg : hi);
        switch (b.DoorSide) { case 0: z0 = L.Position.Y; break; case 2: z1 = L.End.Y; break; case 1: x1 = L.End.X; break; default: x0 = L.Position.X; break; }
        return new Rect2(x0, z0, x1 - x0, z1 - z0);
    }
    private static bool YardFree(WorldGen w, Building b, Rect2 y) => w == null || !w.Houses.Any(o => o != b && (o.Plot.Intersects(y) || o.Lot.Size != Vector2.Zero && o.Lot.Intersects(y)));
    /// <summary>Seite (−1/+1 entlang der Front) mit der breiten Parkspur neben dem Grundstück, 0 = keine (Nachbar im Weg).</summary>
    public static int ParkSide(WorldGen w, Building b)
    {
        if (b.Lot.Size == Vector2.Zero) return 0;
        int first = Seeded(b, 0x7A90).Chance(0.5) ? 1 : -1;
        foreach (int s in new[] { first, -first }) if (YardFree(w, b, YardRect(b, s))) return s;
        return 0;
    }
    /// <summary>Hof: Grundstück plus 3 m Rand an Seiten/Rückseite und, wo Platz ist, eine 8,5 m breite Parkspur (Fahrgasse 5,7 m + Längsparkplätze).
    /// Alles Asphalt; fällt auf das Grundstück zurück, wenn ein Nachbar im Weg ist.</summary>
    public static Rect2 Yard(WorldGen w, Building b)
    {
        if (b.Lot.Size == Vector2.Zero) return b.Lot;
        int ps = ParkSide(w, b);
        var y = YardRect(b, ps);
        return YardFree(w, b, y) ? y : b.Lot;
    }

    private static void Grund(Bau g, Info info)
    {
        var b = g.B; var p = g.P; if (b.Lot.Size == Vector2.Zero) return;
        int F = b.DoorSide; bool ax = AlongX(F), intakt = g.Intakt, ruine = g.Ruine;
        var rr = Seeded(b, 0x7A80);
        var Y = Yard(g.W, b); bool big = Y != b.Lot;
        // Rahmen (u entlang der Front, v vom Kassenhaus nach außen zur Straße)
        float sgn = F is 0 or 3 ? -1f : 1f;
        float baseV = F switch { 0 => g.Z0 + 0.5f, 1 => g.X1 + 0.5f, 2 => g.Z1 + 0.5f, _ => g.X0 + 0.5f };
        Vector3 Wd(float u, float v) => ax ? new Vector3(u, 0, baseV + sgn * v) : new Vector3(baseV + sgn * v, 0, u);
        Vector3 S(float su, float sy, float sv) => ax ? new Vector3(su, sy, sv) : new Vector3(sv, sy, su);
        Vector2 Dir(float du, float dv) { var a = Wd(du, dv) - Wd(0, 0); return new Vector2(a.X, a.Z).Normalized(); }
        float Gy(float x, float z) => b.Lot.HasPoint(new Vector2(x, z)) ? MathF.Max(g.W.Height(x, z), g.Yg - 0.12f) : g.W.Height(x, z) + 0.03f;
        float V(float wx, float wz) => ax ? (wz - baseV) * sgn : (wx - baseV) * sgn;
        float yU0 = ax ? Y.Position.X : Y.Position.Y, yU1 = ax ? Y.End.X : Y.End.Y;
        float lU0 = ax ? b.Lot.Position.X : b.Lot.Position.Y, lU1 = ax ? b.Lot.End.X : b.Lot.End.Y;
        // v der Straßenkante und der Hof-Rückkante
        float vFront = MathF.Max(V(Y.Position.X, Y.Position.Y), V(Y.End.X, Y.End.Y)), vBack = MathF.Min(V(Y.Position.X, Y.Position.Y), V(Y.End.X, Y.End.Y));
        float lvBack = MathF.Min(V(b.Lot.Position.X, b.Lot.Position.Y), V(b.Lot.End.X, b.Lot.End.Y));
        void Add(float u, float v, float y0, Vector3 s, string name, Mat mt) { var q = Wd(u, v); p.Props.Add((new Vector3(q.X, Gy(q.X, q.Z) + y0 + s.Y / 2, q.Z), s, name, mt)); }
        void Fab(float u, float v, float y0, Vector2 d, string file) { var q = Wd(u, v); p.Deko.Add((new Vector3(q.X, Gy(q.X, q.Z) + y0, q.Z), d, "fab:" + file)); }
        void Line(float u0, float v0, float u1, float v1, float wdt, string name, Mat mt, float h = 0.004f)
        {
            var a = Wd((u0 + u1) / 2, (v0 + v1) / 2); float lu = MathF.Abs(u1 - u0), lv = MathF.Abs(v1 - v0);
            p.Litter.Add((new Vector3(a.X, Gy(a.X, a.Z) + 0.035f + h / 2, a.Z), S(MathF.Max(lu, wdt), h, MathF.Max(lv, wdt)), name, mt));
        }
        var aprons = Aprons(g.W, b).Select(r => ax ? (r.Position.X, r.End.X) : (r.Position.Y, r.End.Y)).ToList();
        bool InApron(float u) => aprons.Any(a => u > a.Item1 - 0.3f && u < a.Item2 + 0.3f);

        // Bordstein an der Straßenkante zwischen den Zufahrten
        for (float u = lU0 + 0.5f; u < lU1 - 0.4f; u += 1f)
            if (!InApron(u)) Line(u - 0.5f, vFront - 0.08f, u + 0.5f, vFront - 0.08f, 0.15f, "Bordstein", Mat.Concrete, 0.12f);

        // Niedrige Betonmauer an Seiten und Rückseite (1-m-Stücke, verfallen mit Lücken)
        if (big)
        {
            double miss = intakt ? 0.03 : ruine ? 0.45 : 0.2;
            for (float v = vFront - 1.5f; v > vBack + 0.6f; v -= 1f)
                foreach (float u in new[] { yU0 + 0.15f, yU1 - 0.15f })
                    if (!rr.Chance(miss)) Add(u, v - 0.5f, 0, S(0.22f, 0.65f, 1.0f), "Mauer", Mat.Concrete);
            for (float u = yU0 + 0.65f; u < yU1 - 0.6f; u += 1f)
                if (!rr.Chance(miss)) Add(u, vBack + 0.15f, 0, S(1.0f, 0.65f, 0.22f), "Mauer", Mat.Concrete);
        }

        // Parkspur neben dem Grundstück: Fahrgasse (5,7 m, frei bis zur Straße) und 3 Längsparkplätze an der Außenmauer
        int ps = big ? ParkSide(g.W, b) : 0;
        if (ps != 0)
        {
            float laneEdge = ps > 0 ? lU1 : lU0;                      // Grundstückskante zur Parkspur
            float bayIn = laneEdge + ps * LaneW, bayOut = ps > 0 ? yU1 : yU0;
            float bw = MathF.Abs(bayOut - bayIn) - 0.3f, uBay = (bayIn + bayOut) / 2;
            float v0 = vFront - 0.8f;
            // durchgehende Linie zwischen Fahrgasse und Parkplätzen, Querlinien je 5,8 m
            Line(bayIn, vBack + 1.5f, bayIn, v0, 0.1f, "Markierung", Mat.Plaster);
            int nb = (int)MathF.Min(3, MathF.Floor((v0 - vBack - 1.5f) / 5.8f)), tw = rr.Int(0, Math.Max(1, nb));
            for (int i = 0; i <= nb; i++) Line(bayIn, v0 - i * 5.8f, bayOut - ps * 0.3f, v0 - i * 5.8f, 0.1f, "Markierung", Mat.Plaster);
            if (nb >= 1 && rr.Chance(intakt ? 0.5 : 0.8))
            {
                var q = Wd(uBay, v0 - tw * 5.8f - 2.9f); q.Y = Gy(q.X, q.Z);
                p.Deko.Add((q, Dir(0, -1), "wrack_pkw"));
            }
        }
        {
            // Lieferzone hinter dem Kassenhaus (Tür hinten frei halten)
            var bo = OutV((F + 2) % 4);
            float backDoorU = b.Openings.Where(o => o.Door && o.Out.Dot(bo) > 0.7f).Select(o => ax ? o.Pos.X : o.Pos.Y).DefaultIfEmpty(-9999).First();
            float vb = vBack + 1.3f;
            string[] set = intakt ? new[] { "reifenstapel", "fass", "fass", "gastank", "kanister", "schubkarre", "rad" } : new[] { "reifenstapel", "fass_kaputt", "fass", "muellhaufen", "kanister", "rad", "schubkarre" };
            int k = 0;
            for (float u = (ps < 0 ? lU0 : yU0) + 1.4f; u < (ps > 0 ? lU1 : yU1) - 1.4f; u += 1.6f)
            {
                if (MathF.Abs(u - backDoorU) < 1.8f) continue;
                if (rr.Chance(0.25)) { Add(u, vb, 0, S(1.2f, 0.14f, 0.8f), "Palette", Mat.Wood); if (rr.Chance(0.6)) Add(u, vb, 0.14f, S(1.2f, 0.14f, 0.8f), "Palette", Mat.Wood); continue; }
                Fab(u, vb, 0, Dir(0, 1), set[k++ % set.Length]);
            }
            // Leiter entfällt (ragte über die Mauer, Lord 12.12. v6)
        }

        // Fassade: Getränkeautomat und Propan-Käfig an der Seitenwand gegenüber dem Müllcontainer
        {
            int kU0 = ax ? g.X0 : g.Z0, kU1 = (ax ? g.X1 : g.Z1) + 1;
            int uLo = (int)MathF.Round(lU0), uHi = (int)MathF.Round(lU1) - 1;
            bool dumpLow = kU0 - uLo >= uHi + 1 - kU1;
            float face = dumpLow ? kU1 : kU0,   // v13: Außenfläche der Vollblock-Wand
             sd = dumpLow ? 1f : -1f;
            float uc = face + sd * 0.48f;
            // Ölfässer und Kanister an der Fassade statt Automat (Lord 12.12.: kein Klotz ohne Asset)
            if (!ruine || rr.Chance(0.5)) { Fab(uc + sd * 0.1f, -1.0f, 0, Dir(sd, 0), intakt ? "fass" : "fass_kaputt"); Fab(uc + sd * 0.05f, -1.9f, 0, Dir(sd, 0), "kanister"); }
            // Propan-Käfig: vier Eckpfosten, Bodenplatte, Gasflaschen (Fab), Schild an der Wand
            float pv = -3.0f, pu = face + sd * 0.45f;
            if (kDepthOk(g, ax))
            {
                Add(pu, pv, 0, S(0.8f, 0.06f, 1.3f), "Gaskäfig", Mat.Steel);
                foreach (float du in new[] { -0.38f, 0.38f }) foreach (float dv in new[] { -0.62f, 0.62f }) Add(pu + du, pv + dv, 0, S(0.05f, 1.45f, 0.05f), "Gaskäfig", Mat.Steel);
                int nb = intakt ? 4 : rr.Int(1, 4);
                for (int i = 0; i < nb; i++) Fab(pu + (i % 2 == 0 ? -0.15f : 0.15f), pv - 0.4f + (i / 2) * 0.55f, 0.06f, Dir(sd, 0), "gasflasche");
                var q = Wd(face + sd * 0.03f, pv);
                Text(g, new Vector3(q.X, g.Yg + 1.95f, q.Z), Dir(sd, 0), "PROPAN", new Color(0.85f, 0.12f, 0.1f), 0.16f, false);
            }
        }

        // Pylonen an den Zufahrten, Öldosen-Ständer und Besen an der Front
        foreach (var (a0, a1) in aprons)
        {
            if (!rr.Chance(intakt ? 0.6 : 0.8)) continue;
            float u = rr.Chance(0.5) ? a0 + 0.3f : a1 - 0.3f;
            bool tipped = !intakt && rr.Chance(0.5);
            Add(u, vFront - 0.6f, 0, tipped ? S(0.5f, 0.3f, 0.3f) : S(0.32f, 0.55f, 0.32f), "Pylone", Mat.Facade);
        }
    }

    private static bool kDepthOk(Bau g, bool ax) => (ax ? g.Z1 - g.Z0 : g.X1 - g.X0) >= 5;
}
