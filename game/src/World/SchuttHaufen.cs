using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Schutthaufen am Wandfuß (Lord 15.12. 21:59 „Schutt … bleibt liegen“): das herausgebrochene Material sammelt sich als Kegel im
/// Schüttwinkel (~35°) vor der Wand auf der Seite, auf die es fallen kann (Durchbruch-Regel wie die Einzelstücke). Mehrere Einschläge
/// an derselben Stelle wachsen zu einem Haufen zusammen. Der Haufen ist eine reine Beschreibung (Spielstand) und wird deterministisch
/// aus dem Seed vernetzt: Oberfläche als Bruchfläche des Baustoffs (UV2.x = 1), darauf Brocken in Steingröße als Höcker.
/// </summary>
public readonly struct SchuttHaufen
{
    /// <summary>Mitte am Wandfuß (Wandfläche, Bodenhöhe).</summary>
    public readonly Vector3 Fuss;
    /// <summary>Waagerecht von der Wand weg (Seite, auf der der Haufen liegt).</summary>
    public readonly Vector3 Aussen;
    public readonly float Volumen;   // m³ locker geschüttet
    public readonly float Flach;     // Höhe/Weite (Explosion weiter gestreut = flacher)
    public readonly Fracture.Break Art;
    public readonly int Block, Seed;
    public readonly bool Vorn;
    /// <summary>Frei liegend (Ausläufer nach Explosion): ganzer Kegel statt an die Wand gelehnt.</summary>
    public readonly bool Frei;

    public SchuttHaufen(Vector3 fuss, Vector3 aussen, float volumen, float flach, Fracture.Break art, int block, int seed, bool vorn, bool frei = false)
    { Fuss = fuss; Aussen = aussen; Volumen = volumen; Flach = flach; Art = art; Block = block; Seed = seed; Vorn = vorn; Frei = frei; }

    public Vector3 Laengs => Vector3.Up.Cross(Aussen).Normalized();
    /// <summary>Weite D (von der Wand weg), Länge 2,6·D entlang der Wand, Höhe Flach·D; Volumen eines Viertel-Ellipsoids π/6·L·D·H.</summary>
    public float Weite => MathF.Cbrt(Volumen / ((Frei ? MathF.PI / 3f : MathF.PI / 6f) * 2.6f * Flach));   // halbes bzw. Viertel-Ellipsoid
    public float Laenge => 2.6f * Weite;
    public float Hoehe => Flach * Weite;

    /// <summary>Lauf-Rauschen der Oberfläche (Brocken): Höhe in m über dem Grundkegel an lokaler Stelle (s entlang, t weg).</summary>
    private static float Brocken(float s, float t, int seed, float stein)
    {
        float h = 0;
        // drei Lagen „Steine“ verschiedener Größe als Zellhöcker (abgerundete Würfel), Lage je Seed
        for (int o = 0; o < 3; o++)
        {
            float g = stein * (1f - 0.3f * o);
            float x = s / g + o * 0.37f + (seed & 0xFF) * 0.013f, y = t / g + o * 0.61f + ((seed >> 8) & 0xFF) * 0.017f;
            int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
            float fx = x - ix, fy = y - iy;
            uint hsh = (uint)(ix * 73856093 ^ iy * 19349663 ^ (o + 1) * 83492791 ^ seed);
            hsh ^= hsh >> 13; hsh *= 0x5bd1e995; hsh ^= hsh >> 15;
            float amp = ((hsh & 0xFF) / 255f) * 0.6f + 0.4f;
            // Kissenform: in der Zellmitte hoch, zur Fuge abfallend (Fugen zwischen Brocken sichtbar)
            float k = MathF.Min(MathF.Min(fx, 1 - fx), MathF.Min(fy, 1 - fy));
            h += g * 0.35f * amp * MathF.Min(1f, k * 5f) / (o + 1);
        }
        return h;
    }

    /// <summary>Radius-Faktor des Umrisses je Winkel (0,69–1,31): Wellen mit Phasen aus dem Seed, dazu eine schiefe Grundform (2θ).</summary>
    private float Umriss(float th)
    {
        uint h = (uint)Seed * 2654435761u; float p1 = (h & 0xFFF) / 4096f * MathF.Tau, p2 = ((h >> 12) & 0xFFF) / 4096f * MathF.Tau, p3 = ((h >> 24) & 0xFF) / 256f * MathF.Tau;
        return 1f + 0.08f * MathF.Sin(2f * th + p3 + p1) + 0.12f * MathF.Sin(3f * th + p1) + 0.07f * MathF.Sin(5f * th + p2) + 0.04f * MathF.Sin(8f * th + p3);
    }

    /// <summary>Seitliches Abrutschen (−0,2 … 0,2 je Weite), aus dem Seed.</summary>
    private float Schief => ((((uint)Seed * 747796405u) >> 8) & 0xFF) / 255f * 0.4f - 0.2f;

    /// <summary>Nebenhügel (Lord: Haufen zu regelmäßig): 3 flache Buckel an Stellen aus dem Seed, Höhe relativ zur Grundform (0 … ~0,3).</summary>
    private float Buckel(float s, float t)
    {
        uint h = (uint)Seed * 2246822519u + 0x9E3779B9u;
        float sum = 0f;
        for (int i = 0; i < 3; i++)
        {
            h ^= h >> 15; h *= 2654435761u; h ^= h >> 13;
            float bs = ((h & 0x3FF) / 1023f - 0.5f) * 1.3f, bt = ((h >> 10) & 0x3FF) / 1023f * (Frei ? 1.2f : 0.8f) - (Frei ? 0.6f : 0f);
            float hb = 0.12f + ((h >> 20) & 0xFF) / 255f * 0.18f;
            float r2 = ((s - bs) * (s - bs) + (t - bt) * (t - bt)) / 0.06f;
            sum += hb * MathF.Exp(-r2);
        }
        return sum;
    }

    /// <summary>Oberfläche über dem Boden an Weltstelle p (−1 außerhalb). Netz und Ablage der Einzelstücke benutzen dieselbe Funktion.</summary>
    public float HoeheBei(Vector3 p)
    {
        var d = p - Fuss;
        float D = Weite, L = Laenge * 0.5f;
        float s = d.Dot(Laengs) / L, t = d.Dot(Aussen) / D;
        if (!Frei && t < -0.2f) return -1;
        float tt = Frei ? t : MathF.Max(t, 0);
        // Material rutscht seitlich ab: Grundform mit der Entfernung zur Wand seitlich verschoben (Richtung aus dem Seed)
        s -= Schief * tt;
        // unregelmäßiger Umriss: Ausbuchtungen und Zungen (Material rollt ungleich weit), deterministisch aus dem Seed
        float rq = s * s + tt * tt, k = Umriss(MathF.Atan2(tt, s));
        float b = 1f - rq / (k * k);
        if (b <= 0) return -1;
        float stein = Art == Fracture.Break.Ziegel ? 0.12f : Art == Fracture.Break.Holz ? 0.18f : 0.1f;
        stein = MathF.Min(stein, D * 0.5f);
        // Sockel bis zur Wand: hinter t = 0 bleibt die Höhe (liegt an der Wand an, Wand verdeckt den Rest)
        return Hoehe * (MathF.Pow(b, 0.65f) + Buckel(s, tt) * MathF.Min(1f, b * 3f)) + Brocken(d.Dot(Laengs), d.Dot(Aussen), Seed, stein) * MathF.Min(1f, b * 4f);
    }

    /// <summary>Netz (lokal zu Fuss): Gitter über Länge × Weite, Ränder 2 cm in den Boden, UV2 = Bruchfläche.
    /// Runde 7 (PC 4fe6e2ad): Felder statt SurfaceTool (je Punkt vier Aufrufe in die Engine, ~9 ms je Haufen im Hauptfaden);
    /// Normalen wie SurfaceTool.GenerateNormals: Summe der Flächennormalen (Plane(p0,p1,p2)) je Gitterpunkt, normiert.</summary>
    public ArrayMesh Netz(Material mat, out Vector3[] dreiecke)
    {
        const int NS = 40, NT = 18;   // Umriss bis 1,31 × Weite, seitlich verschoben bis ±0,26
        const int NP = (NS + 1) * (NT + 1);
        float D = Weite, L = Laenge * 0.5f;
        var la = Laengs;
        var pos = new Vector3[NP];
        for (int j = 0; j <= NT; j++)
        for (int i = 0; i <= NS; i++)
        {
            float s = -1.7f + 3.4f * i / NS, t = Frei ? -1.4f + 2.8f * j / NT : -0.12f + 1.52f * j / NT;
            var w = Fuss + la * (s * L) + Aussen * (t * D);
            float h = HoeheBei(w);
            pos[j * (NS + 1) + i] = la * (s * L) + Aussen * (t * D) + Vector3.Up * (h < 0 ? -0.02f : h);
        }
        // Dreiecke als Gitterindizes (gleiche Reihenfolge und Drehsinn wie vorher), ganz unter dem Boden liegende weg (Leistung)
        var idx = new int[NS * NT * 6]; int n = 0;
        void Tri(int i0, int i1, int i2)
        {
            Vector3 p0 = pos[i0], p1 = pos[i1], p2 = pos[i2];
            // Godot: Vorderseite im Uhrzeigersinn (von oben gesehen Kreuzprodukt nach unten)
            if ((p1 - p0).Cross(p2 - p0).Y > 0) (i1, i2) = (i2, i1);
            if (pos[i0].Y > -0.015f || pos[i1].Y > -0.015f || pos[i2].Y > -0.015f) { idx[n++] = i0; idx[n++] = i1; idx[n++] = i2; }
        }
        for (int j = 0; j < NT; j++)
        for (int i = 0; i < NS; i++)
        {
            int a = j * (NS + 1) + i, b = a + 1, c = a + NS + 1, d = c + 1;
            Tri(a, b, c); Tri(b, d, c);
        }
        var nrmG = new Vector3[NP];
        for (int k = 0; k < n; k += 3)
        {
            Vector3 p0 = pos[idx[k]], p1 = pos[idx[k + 1]], p2 = pos[idx[k + 2]];
            var fn = (p0 - p2).Cross(p0 - p1).Normalized();
            nrmG[idx[k]] += fn; nrmG[idx[k + 1]] += fn; nrmG[idx[k + 2]] += fn;
        }
        var ton = Art switch
        {
            Fracture.Break.Ziegel => new Color(0.78f, 0.5f, 0.4f), Fracture.Break.Holz => new Color(0.5f, 0.42f, 0.33f),
            Fracture.Break.Metall => new Color(0.55f, 0.5f, 0.46f), _ => new Color(0.7f, 0.69f, 0.67f),   // Betonschutt grau mit Staub, nicht weiß (wb62: hell wie Schnee)
        };
        var v = new Vector3[n]; var nr = new Vector3[n]; var uv = new Vector2[n]; var uv2 = new Vector2[n]; var col = new Color[n];
        for (int k = 0; k < n; k++)
        {
            var p = pos[idx[k]];
            v[k] = p; nr[k] = nrmG[idx[k]].Normalized(); uv[k] = new Vector2(p.X, p.Z);
            // Tiefe im Bruch: oben frisch, unten staubig/dunkel (UV2.y)
            uv2[k] = new Vector2(1f, Math.Clamp(0.25f + p.Y * 1.5f, 0f, 1f)); col[k] = ton;
        }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = nr; arr[(int)Mesh.ArrayType.TexUV] = uv;
        arr[(int)Mesh.ArrayType.TexUV2] = uv2; arr[(int)Mesh.ArrayType.Color] = col;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        mesh.SurfaceSetMaterial(0, mat);
        dreiecke = v;
        return mesh;
    }

    /// <summary>Brocken auf der Oberfläche (lokal zu Fuss): Anzahl nach Fläche und Stückgröße, halb eingesunken, Neigung folgt grob der
    /// Böschung. Deterministisch aus dem Seed (Spielstand speichert nur den Haufen).</summary>
    public Transform3D[] Brocken(out int anzahl)
    {
        float D = Weite, L = Laenge * 0.5f;
        var la = Laengs;
        float flaeche = MathF.PI * (Frei ? 1f : 0.5f) * L * D;
        float fuss = Art switch { Fracture.Break.Ziegel => 0.022f, Fracture.Break.Holz => 0.04f, Fracture.Break.Metall => 0.012f, _ => 0.012f };
        anzahl = Math.Clamp((int)(flaeche / fuss * (Art == Fracture.Break.Holz ? 2.2f : Art == Fracture.Break.Ziegel ? 1.4f : Art == Fracture.Break.Metall ? 2.4f : 4f)), 6, 600);
        var res = new Transform3D[anzahl];
        var rng = new Core.Rng((ulong)(uint)Seed * 0x9E3779B97F4A7C15UL + 99);
        float R() => (rng.NextU() & 0xFFFF) / 65535f;
        for (int i = 0; i < anzahl; i++)
        {
            // gleichmäßig im halben Ellipsoid-Fußabdruck
            float th = R() * (Frei ? MathF.Tau : MathF.PI), rr = MathF.Sqrt(R()) * 1.02f * Umriss(th);
            float s = MathF.Cos(th) * rr, t = MathF.Sin(th) * rr;
            s += Schief * (Frei ? t : MathF.Max(t, 0f));   // wie die Grundform seitlich abgerutscht
            var lp = la * (s * L) + Aussen * (t * D);
            var g = Structure.Groesse(Art, rng);
            if (Art == Fracture.Break.Ziegel && R() < 0.2f) g = new Vector3(0.24f, WandBruch.Steine.ReiheH - 0.01f, 0.115f);
            else if (Art is Fracture.Break.Beton or Fracture.Break.Stahlbeton && R() < 0.6f) g *= 0.28f + 0.3f * R();   // Splitt und Grus: Beton zerfällt in viele kleine Körner
            else if (R() < 0.45f) g *= 0.45f + 0.4f * R();   // Bruchstücke und Mörtelbrocken zwischen den großen Teilen, dazwischen sieht der Staubkern durch
            float h = HoeheBei(Fuss + lp);
            if (h < 0) h = 0;
            // Böschungsneigung: Gradient numerisch
            float e = 0.05f;
            float hx = HoeheBei(Fuss + lp + la * e), hz = HoeheBei(Fuss + lp + Aussen * e);
            var nrm = new Vector3(0, 1, 0);
            if (hx >= 0 && hz >= 0) nrm = (Vector3.Up - la * ((hx - h) / e) - Aussen * ((hz - h) / e)).Normalized();
            // flach liegend (kleinste Ausdehnung nach oben), zufällig gedreht und gekippt
            var b = g.Y > g.X || g.Y > g.Z ? new Basis(Vector3.Forward, MathF.PI / 2) : Basis.Identity;
            b = new Basis(Vector3.Up, R() * MathF.Tau) * b;
            var kipp = new Basis(new Vector3(R() - 0.5f, 0, R() - 0.5f).Normalized(), (R() - 0.5f) * 0.5f);
            var auf = new Basis(new Quaternion(Vector3.Up, nrm));
            var basis = auf * kipp * b;
            float dick = MathF.Min(g.X, MathF.Min(g.Y, g.Z));
            res[i] = new Transform3D(basis * Basis.FromScale(g), lp + Vector3.Up * (h + dick * (0.1f - 0.4f * R())));
        }
        return res;
    }

    public float[] Speichern() => new[] { Fuss.X, Fuss.Y, Fuss.Z, Aussen.X, Aussen.Y, Aussen.Z, Volumen, Flach, (float)Art, Block, Seed, Vorn ? 1 : 0, Frei ? 1 : 0 };
    public static SchuttHaufen Laden(float[] a, int o = 0)
        => new(new Vector3(a[o], a[o + 1], a[o + 2]), new Vector3(a[o + 3], a[o + 4], a[o + 5]), a[o + 6], a[o + 7], (Fracture.Break)(int)a[o + 8], (int)a[o + 9], (int)a[o + 10], a[o + 11] > 0.5f, a.Length > o + 12 && a[o + 12] > 0.5f);

    /// <summary>Gleiche Stelle (gleiche Wandseite, Abstand entlang der Wand kleiner als die halbe Haufenlänge)? Dann zusammenwachsen.</summary>
    public bool Gleich(in SchuttHaufen o)
    {
        if (Aussen.Dot(o.Aussen) < 0.9f || Art != o.Art || Frei != o.Frei) return false;
        var d = o.Fuss - Fuss;
        return MathF.Abs(d.Dot(Aussen)) < 0.15f && MathF.Abs(d.Y) < 0.3f && MathF.Abs(d.Dot(Laengs)) < 0.5f * MathF.Max(Laenge, o.Laenge);
    }

    /// <summary>Genau derselbe Haufen (alle gespeicherten Werte gleich): Netz kann bleiben.</summary>
    public bool Identisch(in SchuttHaufen o)
        => Fuss == o.Fuss && Aussen == o.Aussen && Volumen == o.Volumen && Flach == o.Flach && Art == o.Art && Block == o.Block && Seed == o.Seed && Vorn == o.Vorn && Frei == o.Frei;

    public SchuttHaufen Mit(in SchuttHaufen o)
    {
        float v = Volumen + o.Volumen;
        var f = (Fuss * Volumen + o.Fuss * o.Volumen) / v;
        return new SchuttHaufen(f, Aussen, v, (Flach * Volumen + o.Flach * o.Volumen) / v, Art, Block, Seed, Vorn, Frei);
    }
}
