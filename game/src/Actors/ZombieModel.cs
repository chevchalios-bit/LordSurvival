using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.Actors;

/// <summary>
/// Eigenes Zombiemodell (Kapitel 10, Grafik): Mensch aus 11 Gliedern mit runden Querschnitten, Händen, Füßen,
/// Gesicht und Kleidung. Jede Ecke trägt Glied und Bereich (UV: x = Bereich, y = Glied); die Bewegung entsteht
/// im Shader (zombie.gdshader) aus Gang-Phase, Tempo und Zustand je Figur. So bleiben alle Zombies ein Draw Call.
/// Füße bei y = 0, Blick +Z, Größe 1,78 m.
/// </summary>
public static class ZombieModel
{
    // Glieder (Reihenfolge wie im Shader)
    public const int Pelvis = 0, Torso = 1, Head = 2, ThighL = 3, ShinL = 4, ThighR = 5, ShinR = 6, UpperArmL = 7, ForearmL = 8, UpperArmR = 9, ForearmR = 10;
    // Bereiche: Haut, Hemd, Hose, Schuhe, Haare, Augen/Mund, Mantelschoß (nur bei Jacke/Mantel/Kittel sichtbar, sonst im Shader eingeklappt)
    public const int Skin = 0, Shirt = 1, Pants = 2, Shoes = 3, Hair = 4, Dark = 5, Coat = 6;

    // Gelenke in Ruhehaltung (müssen mit dem Shader übereinstimmen)
    public static readonly Vector3 HipL = new(-0.095f, 0.93f, 0), HipR = new(0.095f, 0.93f, 0);
    public static readonly Vector3 KneeL = new(-0.10f, 0.50f, 0.01f), KneeR = new(0.10f, 0.50f, 0.01f);
    public static readonly Vector3 ShoulderL = new(-0.205f, 1.43f, 0), ShoulderR = new(0.205f, 1.43f, 0);
    public static readonly Vector3 ElbowL = new(-0.235f, 1.15f, 0), ElbowR = new(0.235f, 1.15f, 0);
    public static readonly Vector3 Neck = new(0, 1.52f, 0), Waist = new(0, 1.0f, 0);

    private sealed class Builder
    {
        public readonly SurfaceTool St = new();
        public bool Low;   // ferne Stufe: weniger Seiten, keine Gesichtsdetails
        public Builder() { St.Begin(Mesh.PrimitiveType.Triangles); }

        private void V(Vector3 p, int region, int part, float sub = 0.5f)
        {
            St.SetUV(new Vector2(region + sub, part + 0.5f));
            St.AddVertex(p);
        }

        /// <summary>Röhre entlang a→b mit elliptischen Ringen (t in 0..1, Radius quer rx, Radius vorne/hinten rz, Versatz nach vorn), Ende geschlossen.</summary>
        public void Tube(Vector3 a, Vector3 b, (float t, float rx, float rz, float fwd, int region)[] rings, int part, int sides = 10, Vector3? forward = null)
        {
            if (Low) sides = Math.Max(5, sides / 2);
            var axis = (b - a).Normalized();
            var fwdRef = forward ?? Vector3.Back;   // +Z
            var side = axis.Cross(fwdRef);
            if (side.LengthSquared() < 1e-4f) side = axis.Cross(Vector3.Right);
            side = side.Normalized();
            var front = side.Cross(axis).Normalized();
            if (front.Dot(fwdRef) < 0) { front = -front; side = -side; }
            var pts = new List<Vector3[]>();
            foreach (var r in rings)
            {
                var c = a.Lerp(b, r.t) + front * r.fwd;
                var ring = new Vector3[sides];
                for (int k = 0; k < sides; k++)
                {
                    float ang = k / (float)sides * MathF.Tau;
                    ring[k] = c + side * (MathF.Cos(ang) * r.rx) + front * (MathF.Sin(ang) * r.rz);
                }
                pts.Add(ring);
            }
            for (int q = 0; q < pts.Count - 1; q++)
            {
                int reg = rings[q].region, reg2 = rings[q + 1].region;
                for (int k = 0; k < sides; k++)
                {
                    int k1 = (k + 1) % sides;
                    var p0 = pts[q][k]; var p1 = pts[q][k1]; var p2 = pts[q + 1][k1]; var p3 = pts[q + 1][k];
                    V(p0, reg, part); V(p1, reg, part); V(p2, reg2, part);
                    V(p0, reg, part); V(p2, reg2, part); V(p3, reg2, part);
                }
            }
            // Deckel
            Cap(pts[0], a.Lerp(b, rings[0].t) + front * rings[0].fwd, rings[0].region, part, true);
            Cap(pts[^1], a.Lerp(b, rings[^1].t) + front * rings[^1].fwd, rings[^1].region, part, false);
        }

        private void Cap(Vector3[] ring, Vector3 c, int region, int part, bool start)
        {
            for (int k = 0; k < ring.Length; k++)
            {
                int k1 = (k + 1) % ring.Length;
                if (start) { V(c, region, part); V(ring[k1], region, part); V(ring[k], region, part); }
                else { V(c, region, part); V(ring[k], region, part); V(ring[k1], region, part); }
            }
        }

        /// <summary>Offener Mantelschoß: Bogen um Rücken und Seiten, beidseitig sichtbar.</summary>
        public void Skirt(float yTop, float yBottom, float rTop, float rBottom, int part)
        {
            int seg = Low ? 6 : 12, rows = Low ? 2 : 4;
            float a0 = MathF.PI - 0.55f, a1 = MathF.Tau + 0.55f;
            Vector3 P(int k, int q)
            {
                float t = q / (float)rows, ang = a0 + (a1 - a0) * k / seg;
                float r = rTop + (rBottom - rTop) * t;
                return new Vector3(MathF.Cos(ang) * r, yTop + (yBottom - yTop) * t, MathF.Sin(ang) * r * 0.72f);
            }
            for (int q = 0; q < rows; q++)
                for (int k = 0; k < seg; k++)
                {
                    var p0 = P(k, q); var p1 = P(k + 1, q); var p2 = P(k + 1, q + 1); var p3 = P(k, q + 1);
                    V(p0, Coat, part); V(p1, Coat, part); V(p2, Coat, part); V(p0, Coat, part); V(p2, Coat, part); V(p3, Coat, part);
                    V(p0, Coat, part, 0.8f); V(p2, Coat, part, 0.8f); V(p1, Coat, part, 0.8f); V(p0, Coat, part, 0.8f); V(p3, Coat, part, 0.8f); V(p2, Coat, part, 0.8f);   // Innenseite (eigene Ecken, damit die Normalen nicht verschmelzen)
                }
        }

        public void Box(Vector3 c, Vector3 size, int region, int part)
        {
            if (Low && size.LengthSquared() < 0.01f) return;
            var h = size * 0.5f;
            Vector3[] n = { Vector3.Right, Vector3.Left, Vector3.Up, Vector3.Down, Vector3.Back, Vector3.Forward };
            foreach (var nn in n)
            {
                Vector3 ax = MathF.Abs(nn.Y) > 0.5f ? Vector3.Right : Vector3.Up;
                Vector3 bx = nn.Cross(ax); ax = bx.Cross(nn);
                var center = c + nn * h; var ea = ax * h; var eb = bx * h;
                Vector3 p0 = center - ea - eb, p1 = center + ea - eb, p2 = center + ea + eb, p3 = center - ea + eb;
                V(p0, region, part); V(p1, region, part); V(p2, region, part);
                V(p0, region, part); V(p2, region, part); V(p3, region, part);
            }
        }
    }

    /// <summary>low = ferne Stufe (ab ~45 m): halbe Seitenzahl, ohne Nase, Augen, Ohren.</summary>
    public static ArrayMesh Build(bool low = false)
    {
        var b = new Builder { Low = low };
        // Becken und Hüfte (Hose)
        b.Tube(new Vector3(0, 0.84f, 0), new Vector3(0, 1.04f, 0), new[]
        {
            (0f, 0.15f, 0.10f, 0f, Pants), (0.45f, 0.175f, 0.115f, 0f, Pants), (1f, 0.16f, 0.105f, 0f, Pants),
        }, Pelvis);
        // Mantelschoß bis über die Knie (Jacke: im Shader gekürzt)
        b.Skirt(1.02f, 0.5f, 0.185f, 0.235f, Pelvis);
        // Rumpf: Bauch, Brust, Schultern (Hemd), Hals (Haut)
        b.Tube(new Vector3(0, 1.0f, 0), new Vector3(0, 1.56f, 0), new[]
        {
            (0f, 0.16f, 0.105f, 0f, Shirt), (0.25f, 0.165f, 0.115f, 0.012f, Shirt), (0.55f, 0.185f, 0.125f, 0.02f, Shirt),
            (0.80f, 0.205f, 0.115f, 0.01f, Shirt), (0.90f, 0.17f, 0.09f, 0f, Shirt), (0.94f, 0.07f, 0.06f, 0f, Skin), (1f, 0.055f, 0.05f, 0.005f, Skin),
        }, Torso, 12);
        // Kopf: Schädel mit Kiefer nach vorn, Nase, Augenhöhlen, Haare oben
        b.Tube(new Vector3(0, 1.53f, 0), new Vector3(0, 1.79f, 0), new[]
        {
            (0f, 0.045f, 0.045f, 0.01f, Skin), (0.12f, 0.065f, 0.07f, 0.025f, Skin), (0.32f, 0.078f, 0.09f, 0.022f, Skin),
            (0.55f, 0.088f, 0.1f, 0.012f, Skin), (0.72f, 0.092f, 0.105f, 0f, Hair), (0.88f, 0.08f, 0.09f, -0.01f, Hair), (1f, 0.035f, 0.04f, -0.015f, Hair),
        }, Head, 12);
        b.Box(new Vector3(0, 1.665f, 0.105f), new Vector3(0.028f, 0.045f, 0.03f), Skin, Head);           // Nase
        b.Box(new Vector3(-0.035f, 1.70f, 0.093f), new Vector3(0.032f, 0.018f, 0.02f), Dark, Head);     // Augen
        b.Box(new Vector3(0.035f, 1.70f, 0.093f), new Vector3(0.032f, 0.018f, 0.02f), Dark, Head);
        b.Box(new Vector3(0, 1.615f, 0.098f), new Vector3(0.05f, 0.016f, 0.02f), Dark, Head);         // Mund offen
        foreach (float sg in new[] { -1f, 1f })
            b.Box(new Vector3(sg * 0.09f, 1.68f, 0.01f), new Vector3(0.02f, 0.05f, 0.03f), Skin, Head); // Ohren

        // Beine: Oberschenkel, Unterschenkel, Schuh
        foreach (var (sg, thigh, shin, hip, knee) in new[] { (-1f, ThighL, ShinL, HipL, KneeL), (1f, ThighR, ShinR, HipR, KneeR) })
        {
            b.Tube(hip + new Vector3(0, 0.05f, 0), knee, new[]
            {
                (0f, 0.088f, 0.092f, 0f, Pants), (0.35f, 0.078f, 0.084f, 0.005f, Pants), (1f, 0.06f, 0.064f, 0f, Pants),
            }, thigh);
            var ankle = new Vector3(knee.X, 0.08f, -0.01f);
            b.Tube(knee + new Vector3(0, 0.02f, 0), ankle, new[]
            {
                (0f, 0.06f, 0.064f, 0f, Pants), (0.3f, 0.058f, 0.066f, -0.01f, Pants), (0.92f, 0.048f, 0.05f, 0f, Pants), (1f, 0.045f, 0.045f, 0f, Shoes),
            }, shin);
            b.Tube(new Vector3(knee.X, 0.05f, -0.06f), new Vector3(knee.X, 0.05f, 0.17f), new[]
            {
                (0f, 0.045f, 0.05f, 0f, Shoes), (0.4f, 0.05f, 0.05f, 0f, Shoes), (1f, 0.04f, 0.035f, 0f, Shoes),
            }, shin, 8, Vector3.Up);
        }
        // Arme: Oberarm (Ärmel), Unterarm (Haut), Hand mit Fingern als Block
        foreach (var (sg, up, fore, sh, el) in new[] { (-1f, UpperArmL, ForearmL, ShoulderL, ElbowL), (1f, UpperArmR, ForearmR, ShoulderR, ElbowR) })
        {
            b.Tube(sh + new Vector3(0, 0.03f, 0), el, new[]
            {
                (0f, 0.058f, 0.062f, 0f, Shirt), (0.4f, 0.052f, 0.055f, 0f, Shirt), (0.75f, 0.046f, 0.048f, 0f, Shirt), (0.8f, 0.04f, 0.042f, 0f, Skin), (1f, 0.04f, 0.042f, 0f, Skin),
            }, up, 9);
            var wrist = el + new Vector3(sg * 0.01f, -0.26f, 0.015f);
            b.Tube(el, wrist, new[]
            {
                (0f, 0.04f, 0.042f, 0f, Skin), (0.3f, 0.039f, 0.04f, 0f, Skin), (1f, 0.028f, 0.03f, 0f, Skin),
            }, fore, 9);
            b.Tube(wrist, wrist + new Vector3(0, -0.15f, 0.012f), new[]
            {
                (0f, 0.03f, 0.016f, 0f, Skin), (0.45f, 0.045f, 0.02f, 0f, Skin), (1f, 0.035f, 0.012f, 0.005f, Skin),
            }, fore, 8);
        }
        b.St.Index();
        b.St.GenerateNormals();
        var mesh = b.St.Commit();
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/zombie.gdshader") };
        mesh.SurfaceSetMaterial(0, mat);
        return mesh;
    }
}
