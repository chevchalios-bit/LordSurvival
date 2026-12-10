using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Plan-Drehung in 90°-Schritten (POI-Bauer 1, mit POI-Designer 10.12. abgestimmt): ein fester Entwurf wird im örtlichen Rahmen gebaut
/// (Haustür +z wie das Musterhaus) und danach als Ganzes an den Bauplatz gedreht. Dreht Zellen samt Lage (Blocks.Rotate: Gieren zuletzt,
/// also nur die Gierstufe addieren), Zusatzteile, Bodenanker, Schutt, Requisiten/Kleinkram (Quader, Achsen tauschen), Deko (Fußpunkt und
/// Blickrichtung; alle Deko-Arten drehen über die Richtung, Größenfelder bleiben), Türblätter, Kisten und Schläfer.
/// Drehsinn je Schritt wie Blocks.Rotate: (x, z) → (−z, x), d. h. +z → −x → −z → +x.
/// Während des Entwurfs bildet WorldGen.Ortsrahmen die örtlichen Koordinaten auf die Welt ab (Gelände am echten Ort).
/// </summary>
internal static class PlanDrehung
{
    /// <summary>Gierstufen, die eine örtliche Haustür +z in die Weltseite doorSide (0 −z, 1 +x, 2 +z, 3 −x) bringen.</summary>
    public static int Schritte(int doorSide) => (doorSide & 3) switch { 2 => 0, 3 => 1, 0 => 2, _ => 3 };

    public static Vector2 Dreh(Vector2 v, int q)
    {
        for (int k = 0; k < (q & 3); k++) v = new Vector2(-v.Y, v.X);
        return v;
    }

    /// <summary>Abbildung eines örtlichen Punkts (Rahmenmitte cL) in die Welt (Rahmenmitte cW).</summary>
    public readonly struct Rahmen
    {
        public readonly int Q; public readonly Vector2 CL, CW;
        public Rahmen(int q, Vector2 cl, Vector2 cw) { Q = q & 3; CL = cl; CW = cw; }
        public Vector2 Welt(Vector2 v) => CW + Dreh(v - CL, Q);
        public Vector2 Ort(Vector2 v) => CL + Dreh(v - CW, 4 - Q);
        public Vector3 Welt(Vector3 v) { var h = Welt(new Vector2(v.X, v.Z)); return new Vector3(h.X, v.Y, h.Y); }
        public Vector2 Richtung(Vector2 d) => Dreh(d, Q);
        public (int x, int z) Zelle(int x, int z) { var c = Welt(new Vector2(x + 0.5f, z + 0.5f)); return ((int)MathF.Floor(c.X), (int)MathF.Floor(c.Y)); }
        public (int x, int y, int z) Zelle((int x, int y, int z) c) { var (x, z) = Zelle(c.x, c.z); return (x, c.y, z); }
        public int Lage(int rot) => (rot & ~3) | ((rot + Q) & 3);
        public Vector3 Groesse(Vector3 s) => (Q & 1) == 1 ? new Vector3(s.Z, s.Y, s.X) : s;
        public Rect2 Welt(Rect2 r)
        {
            var a = Welt(r.Position); var e = Welt(r.End);
            return new Rect2(new Vector2(MathF.Min(a.X, e.X), MathF.Min(a.Y, e.Y)), new Vector2(MathF.Abs(e.X - a.X), MathF.Abs(e.Y - a.Y)));
        }
        public Rect2 Ort(Rect2 r)
        {
            var a = Ort(r.Position); var e = Ort(r.End);
            return new Rect2(new Vector2(MathF.Min(a.X, e.X), MathF.Min(a.Y, e.Y)), new Vector2(MathF.Abs(e.X - a.X), MathF.Abs(e.Y - a.Y)));
        }
    }

    /// <summary>Rahmen für einen Entwurf der Größe (w × d Zellabstände, Tür +z) an der Ecke (X0, Z0) des Weltplans p mit Haustür doorSide.
    /// Der örtliche Plan beginnt an derselben Ecke; bei 90°/270° tauschen Breite und Tiefe.</summary>
    public static Rahmen Fuer(Plan p, int w, int d, int doorSide)
    {
        int q = Schritte(doorSide);
        var cl = new Vector2(p.X0 + (w + 1) / 2f, p.Z0 + (d + 1) / 2f);
        var cw = new Vector2((p.X0 + p.X1 + 1) / 2f, (p.Z0 + p.Z1 + 1) / 2f);
        return new Rahmen(q, cl, cw);
    }

    /// <summary>Örtlichen Plan src in den Weltplan dst übernehmen (dst hat Lage X0..Z1/Yg schon; Inhalt wird ergänzt).</summary>
    public static void Uebernehmen(Plan src, Plan dst, Rahmen f)
    {
        foreach (var (k, c) in src.Cells) { var cc = c; cc.Rot = (byte)f.Lage(c.Rot); dst.Cells[f.Zelle(k)] = cc; }
        foreach (var (k, c) in src.Extra) { var cc = c; cc.Rot = (byte)f.Lage(c.Rot); dst.Extra.Add((f.Zelle(k), cc)); }
        foreach (var g in src.Ground) dst.Ground.Add(f.Zelle(g));
        foreach (var (x, z, s, rot, m) in src.Rubble) { var (wx, wz) = f.Zelle(x, z); dst.Rubble.Add((wx, wz, s, f.Lage(rot), m)); }
        foreach (var (c, s, n, m) in src.Props) dst.Props.Add((f.Welt(c), f.Groesse(s), n, m));
        foreach (var (c, s, n, m) in src.Litter) dst.Litter.Add((f.Welt(c), f.Groesse(s), n, m));
        foreach (var (pos, dir, set) in src.Deko) dst.Deko.Add((f.Welt(pos), f.Richtung(dir), set));
        foreach (var (pos, o, y, open) in src.Leaves) dst.Leaves.Add((f.Welt(pos), f.Richtung(o), y, open));
        foreach (var (pos, t) in src.ExtraCrates) dst.ExtraCrates.Add((f.Welt(pos), t));
        foreach (var (pos, a) in src.Sleepers) dst.Sleepers.Add((f.Welt(pos), a));
        foreach (var fa in src.Fassaden) { var ff = fa; ff.Seite = (fa.Seite + DoorSteps(f.Q)) & 3; dst.Fassaden.Add(ff); }
        dst.Door = src.Door; dst.OwnState = src.OwnState; dst.RidgeAcross = src.RidgeAcross; dst.PorchFull = src.PorchFull; dst.Flat = src.Flat;
        dst.Removed += src.Removed;
    }

    /// <summary>Seitennummer (0 −z, 1 +x, 2 +z, 3 −x) nach q Gierstufen: +z → −x ist 2 → 3, also +1 je Stufe.</summary>
    static int DoorSteps(int q) => q;
    public static int Seite(int side, int q) => (side + q) & 3;
}
