using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>Art eines Einschlags (Lord 15.12. 21:56): Zombieschlag/Werkzeug, Geschoss, Sprengung (Dynamit, Rakete).</summary>
public enum EinschlagArt : byte { Schlag, Projektil, Explosion }

/// <summary>
/// Ein Einschlag in eine Wand. Punkt = Trefferpunkt (Weltkoordinaten), Richtung = Flugrichtung in die Wand hinein,
/// Energie in Schlag-Einheiten (1 = ein Zombieschlag), Seed macht das Bruchbild wiederholbar (Bauplan, Spielstand).
/// </summary>
public readonly struct Einschlag
{
    public readonly Vector3 Punkt, Richtung;
    public readonly float Energie;
    public readonly EinschlagArt Art;
    public readonly int Seed;
    public Einschlag(Vector3 punkt, Vector3 richtung, float energie, EinschlagArt art, int seed)
    {
        Punkt = punkt; Richtung = richtung.LengthSquared() > 1e-8f ? richtung.Normalized() : Vector3.Forward; Energie = MathF.Max(0.01f, energie); Art = art; Seed = seed;
    }
    // Richtwerte (Master v19 Nachtrag C: Blockschaden nach Vorbild; die Lochgröße folgt der Kubikwurzel der Energie)
    public static Einschlag Zombie(Vector3 p, Vector3 dir, int seed) => new(p, dir, 1f, EinschlagArt.Schlag, seed);
    public static Einschlag Vorschlaghammer(Vector3 p, Vector3 dir, int seed) => new(p, dir, 3f, EinschlagArt.Schlag, seed);
    public static Einschlag Schuss(Vector3 p, Vector3 dir, float kaliber, int seed) => new(p, dir, kaliber, EinschlagArt.Projektil, seed);
    public static Einschlag Dynamit(Vector3 p, Vector3 dir, int seed) => new(p, dir, 40f, EinschlagArt.Explosion, seed);
    public static Einschlag Rakete(Vector3 p, Vector3 dir, int seed) => new(p, dir, 70f, EinschlagArt.Explosion, seed);
    public float[] Speichern() => new[] { Punkt.X, Punkt.Y, Punkt.Z, Richtung.X, Richtung.Y, Richtung.Z, Energie, (float)Art, Seed };
    public static Einschlag Laden(float[] a) => new(new Vector3(a[0], a[1], a[2]), new Vector3(a[3], a[4], a[5]), a[6], (EinschlagArt)(int)a[7], (int)a[8]);
}

/// <summary>
/// Dynamischer Wandbruch (Lord 15.12. 21:54–22:00, Master v19 04d „Bruchflächen zeigen das Innenmaterial“, Nachtrag C):
/// Ein Einschlag erzeugt ein Loch in Weltkoordinaten, das über Blockgrenzen hinweg durchläuft, kumulativ mit früheren
/// Einschlägen. Die Krater werden in das vorhandene Bruchfeld (Fracture.Field) der betroffenen Blöcke eingesetzt und mit
/// demselben Netzverfahren vernetzt wie die Schadensstufen – kein zweites Bruchsystem.
/// Ziegel brechen Stein für Stein entlang der echten Fugen der Wandtextur (Fugenkarte stein_id.png), mit gebrochenen
/// Randsteinen und versetztem Hintermauerwerk; Beton/Stahlbeton als Trichter aus kantigen Schollen (mit Abplatzung auf der
/// Rückseite, Bewehrung bleibt stehen); Holz Brett für Brett mit Splittern; Blech reißt mit gezacktem Rand und Beule.
/// Alles ist rein (keine Godot-Objekte) und läuft im Hintergrund.
/// </summary>
public static class WandBruch
{
    // ------------------------------------------------------------------ Materialwerte

    /// <summary>Werte je Baustoff. Widerstand = Haltbarkeit des Baustoffs nach Vorbild (BaseBuilder.MatHp, 7 Days materials.xml, Lord 8.12.)
    /// geteilt durch Ziegel (1.200): Holz 500 → 0,42, Blech 1.000 → 0,83, Ziegel 1,0, Beton 5.000 → 4,17, Stahlbeton 7.500 → 6,25 (BaseBuilder.StahlbetonHp, Lord 22:19/22:30).
    /// Ein Loch gleicher Größe braucht also Energie × Widerstand (Lord 15.12. 22:13: härteres Material braucht mehr Kraft/Sprengstoff).
    /// Durchschuss: Dicke (m), die ein Gewehrschuss (Energie 4) gerade durchschlägt (Richtwert, Abgleich mit Vorbild offen).</summary>
    public readonly struct Werte
    {
        public readonly float Widerstand, Durchschuss, RandBruch, SchuttDichte;
        public Werte(float w, float d, float r, float rho) { Widerstand = w; Durchschuss = d; RandBruch = r; SchuttDichte = rho; }
    }
    public static float Haltbarkeit(Fracture.Break k) => k switch
    {
        Fracture.Break.Holz => BaseBuilder.MatHp(BMat.Holz), Fracture.Break.Ziegel => BaseBuilder.MatHp(BMat.Ziegel), Fracture.Break.Metall => BaseBuilder.MatHp(BMat.Blech),
        Fracture.Break.Stahlbeton => BaseBuilder.MatHp(BMat.Stahlbeton), _ => BaseBuilder.MatHp(BMat.Beton),
    };
    public static Werte WerteFuer(Fracture.Break k)
    {
        float w = Haltbarkeit(k) / BaseBuilder.MatHp(BMat.Ziegel);
        return k switch
        {
            Fracture.Break.Holz => new Werte(w, 0.30f, 0.5f, 600f),
            Fracture.Break.Ziegel => new Werte(w, 0.13f, 0.32f, 1800f),
            Fracture.Break.Metall => new Werte(w, 0.012f, 0f, 7850f),
            Fracture.Break.Stahlbeton => new Werte(w, 0.06f, 0f, 2500f),
            _ => new Werte(w, 0.09f, 0f, 2400f),
        };
    }

    /// <summary>Restenergie nach Durchdringen von dicke Metern Baustoff (0 = steckt). Für den Waffen-Anschluss (Durchschuss je Material).</summary>
    public static float Durchschlag(Fracture.Break k, float dicke, float energie)
    {
        var w = WerteFuer(k);
        // Gewehr (4) schafft genau w.Durchschuss; Eindringtiefe wächst linear mit der Energie
        float tiefe = w.Durchschuss * energie / 4f;
        return tiefe <= dicke ? 0f : energie * (1f - dicke / tiefe);
    }

    /// <summary>Lochradius auf der getroffenen Fläche, Eindringtiefe (m).</summary>
    public static (float r, float tiefe) Groesse(EinschlagArt art, float energie, Fracture.Break k)
    {
        // Energie in Zombieschlägen (ZombieSim.BlockDamage = 8 HP Blockschaden je Schlag); wirksam ist Energie / Widerstand
        float ew = energie / WerteFuer(k).Widerstand, cb = MathF.Cbrt(ew);
        return art switch
        {
            EinschlagArt.Explosion => (0.30f * cb, 0.40f * cb),
            EinschlagArt.Projektil => (0.025f * MathF.Cbrt(energie), WerteFuer(k).Durchschuss * energie / 4f),
            _ => (0.09f * cb, 0.05f * cb),
        };
    }

    // ------------------------------------------------------------------ Lage

    /// <summary>Flächenrahmen des Treffers: N zeigt aus der getroffenen Fläche zum Angreifer, U waagerecht entlang der Wand
    /// (wie die Texturachse im Blockshader), V nach oben (bei Decken/Böden entlang z).</summary>
    public readonly struct Rahmen
    {
        public readonly Vector3 N, U, V, Treffer;
        public readonly float Flaeche, Dicke;
        public Rahmen(Vector3 n, Vector3 u, Vector3 v, Vector3 t, float f, float d) { N = n; U = u; V = v; Treffer = t; Flaeche = f; Dicke = d; }
        public float A(Vector3 p) => U.Dot(p);
        public float B(Vector3 p) => V.Dot(p);
        public float Tiefe(Vector3 p) => Flaeche - N.Dot(p);
    }

    public static Vector3 Achse(Vector3 d)
    {
        var a = d.Abs();
        return a.X >= a.Y && a.X >= a.Z ? new Vector3(MathF.Sign(d.X), 0, 0) : a.Y >= a.Z ? new Vector3(0, MathF.Sign(d.Y), 0) : new Vector3(0, 0, MathF.Sign(d.Z));
    }

    /// <summary>Rahmen aus Einschlag und Hülle des getroffenen Teils (Wandstärke = Ausdehnung längs N).</summary>
    public static Rahmen RahmenFuer(in Einschlag e, Vector3 mn, Vector3 mx)
    {
        var n = -Achse(e.Richtung);
        Vector3 u, v;
        if (MathF.Abs(n.Y) > 0.5f) { u = Vector3.Right; v = Vector3.Back; }
        else { u = MathF.Abs(n.X) > 0.5f ? Vector3.Back : Vector3.Right; v = Vector3.Up; }
        float flaeche = MathF.Max(n.Dot(mn), n.Dot(mx));
        float dicke = MathF.Abs((mx - mn).Dot(n));
        var t = e.Punkt - n * (n.Dot(e.Punkt) - flaeche);
        return new Rahmen(n, u, v, t, flaeche, dicke);
    }

    // ------------------------------------------------------------------ Ergebnis

    /// <summary>Herausgenommene Körper eines Einschlags (Weltkoordinaten) mit Hülle, für ein Material.</summary>
    public sealed class Loch
    {
        internal readonly List<Fracture.Solid> Krater = new();
        internal readonly List<(Vector3 pc, float r, float a)> Dellen = new();
        internal readonly List<(Vector3 at, Vector3 dir, float w, float len, float t, Vector3 n)> Splitter = new();
        /// <summary>Gelockerte Randsteine: Platz im Mauerwerk ist ausgeschnitten (offene Fugen), der Stein steht versetzt/verdreht darin (Mitte, Größe, Lage).</summary>
        public readonly List<(Vector3 c, Vector3 g, Basis rot)> Lose = new();
        /// <summary>Risse auf der Wandfläche (Anfang, Ende, Breite), nur Sicht.</summary>
        public readonly List<(Vector3 a, Vector3 b, float w)> Risse = new();
        public Vector3 Min = new(float.MaxValue, float.MaxValue, float.MaxValue), Max = new(float.MinValue, float.MinValue, float.MinValue);
        public Fracture.Break Art;
        public Rahmen R;
        public float RadiusVorn, RadiusHinten, Eindringen;
        public bool Durch;
        public int KraterAnzahl => Krater.Count;
        internal void Add(Fracture.Solid s)
        {
            s.Bounds();
            if (s.BMin.X > s.BMax.X || s.BMin.Y > s.BMax.Y || s.BMin.Z > s.BMax.Z) return;
            Krater.Add(s);
            Min = Min.Min(s.BMin); Max = Max.Max(s.BMax);
            _gitter = null;   // Gitter folgt der Krater-Liste
        }
        /// <summary>Liegt ein Riss (Mitte) in der Hülle?</summary>
        public bool RissIn(Vector3 mn, Vector3 mx)
        {
            foreach (var (a, b, _) in Risse)
            {
                var m = (a + b) * 0.5f;
                if (m.X >= mn.X - 0.01f && m.Y >= mn.Y - 0.01f && m.Z >= mn.Z - 0.01f && m.X <= mx.X + 0.01f && m.Y <= mx.Y + 0.01f && m.Z <= mx.Z + 0.01f) return true;
            }
            return false;
        }
        private Fracture.KraterGitter _gitter;
        /// <summary>Liegt der Punkt in einem herausgenommenen Körper?</summary>
        public bool Weg(Vector3 q)
        {
            if (q.X < Min.X || q.Y < Min.Y || q.Z < Min.Z || q.X > Max.X || q.Y > Max.Y || q.Z > Max.Z) return false;
            if (Krater.Count > 16)
            {
                var g = _gitter;
                if (g == null) _gitter = g = new Fracture.KraterGitter(Krater, Min, Max, 0f, 0.1f);
                var ks = g.An(q);
                if (ks == null) return false;
                foreach (int i in ks) { var c = Krater[i]; if (c.BoxDist(q) < 0 && c.Sdf(q) < 0) return true; }
                return false;
            }
            foreach (var c in Krater) if (c.BoxDist(q) < 0 && c.Sdf(q) < 0) return true;
            return false;
        }
        public bool Beruehrt(Vector3 mn, Vector3 mx) => Min.X < mx.X && Max.X > mn.X && Min.Y < mx.Y && Max.Y > mn.Y && Min.Z < mx.Z && Max.Z > mn.Z
            || Dellen.Count > 0 && DellenBeruehren(mn, mx);
        private bool DellenBeruehren(Vector3 mn, Vector3 mx)
        {
            foreach (var (pc, r, _) in Dellen) if (pc.X + r > mn.X && pc.X - r < mx.X && pc.Y + r > mn.Y && pc.Y - r < mx.Y && pc.Z + r > mn.Z && pc.Z - r < mx.Z) return true;
            return false;
        }
        /// <summary>Krater, Dellen und Splitter, die eine Blockhülle berühren, in ihr Bruchfeld übernehmen.</summary>
        public void In(Fracture.Field f)
        {
            var mn = f.Min - Vector3.One * 0.06f; var mx = f.Max + Vector3.One * 0.06f;
            foreach (var c in Krater)
                if (c.BMin.X < mx.X && c.BMax.X > mn.X && c.BMin.Y < mx.Y && c.BMax.Y > mn.Y && c.BMin.Z < mx.Z && c.BMax.Z > mn.Z) f.Craters.Add(c);
            foreach (var d in Dellen) f.Dents.Add(d);
            foreach (var s in Splitter)
                if (s.at.X > mn.X && s.at.X < mx.X && s.at.Y > mn.Y && s.at.Y < mx.Y && s.at.Z > mn.Z && s.at.Z < mx.Z) f.Splinters.Add(s);
        }
    }

    // ------------------------------------------------------------------ Zufall und Umriss

    private struct Zufall
    {
        private uint _h;
        public Zufall(int seed, int salt) { _h = (uint)seed * 2654435761u ^ (uint)salt * 2246822519u ^ 0x9E3779B9u; if (_h == 0) _h = 1; Next(); Next(); }
        public float Next() { _h ^= _h << 13; _h ^= _h >> 17; _h ^= _h << 5; return (_h & 0xFFFFFF) / 16777215f; }
    }
    private static float Hash(int a, int b, int c, int seed)
    {
        uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791) ^ (uint)seed * 2654435761u;
        h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        return (h & 0xFFFF) / 65535f;
    }

    /// <summary>Unregelmäßiger Umriss (Lord 21:19 „nicht ordentlich“): Faktor 0,6–1,4 auf den Radius je Winkel, aus drei Wellen und Zacken.</summary>
    public readonly struct Umriss
    {
        private readonly float _p1, _p2, _p3, _p4, _a1, _a2, _a3;
        private readonly int _seed;
        public Umriss(int seed)
        {
            var z = new Zufall(seed, 77);
            _p1 = z.Next() * MathF.Tau; _p2 = z.Next() * MathF.Tau; _p3 = z.Next() * MathF.Tau; _p4 = z.Next() * MathF.Tau;
            _a1 = 0.16f + 0.12f * z.Next(); _a2 = 0.10f + 0.08f * z.Next(); _a3 = 0.05f + 0.05f * z.Next();
            _seed = seed;
        }
        public float Faktor(float th)
        {
            float k = 1f + _a1 * MathF.Sin(2 * th + _p1) + _a2 * MathF.Sin(3 * th + _p2) + _a3 * MathF.Sin(7 * th + _p3) + 0.04f * MathF.Sin(13 * th + _p4);
            // Zacken je 15°
            int sek = (int)MathF.Floor((th + MathF.PI) / (MathF.PI / 12f));
            k += (Hash(sek, 3, 1, _seed) - 0.5f) * 0.12f;
            return Math.Clamp(k, 0.6f, 1.4f);
        }
    }

    // ------------------------------------------------------------------ Fugenkarte der Ziegeltextur

    /// <summary>Steine je Reihe aus der Fugenkarte der Wandtextur (game/assets/materials/blocks/ziegel/stein_id.png, Art.cs „ziegel“):
    /// Kachel 2,0 m breit, 1,583 m hoch, 19 Reihen → 12 Reihen/m wie die Textur. Ohne Karte gilt Läuferverband 0,25 × 1/12 m.</summary>
    public static class Steine
    {
        public const float KachelU = 2.0f, KachelV = 1.583f;
        public const int Reihen = 19;
        public static float ReiheH => KachelV / Reihen;
        /// <summary>Je Reihe der Kachel: Fugenmitten (Anteil 0..1 der Kachelbreite), aufsteigend.</summary>
        private static float[][] _fugen;
        private static readonly object _lock = new();
        public static bool AusKarte { get; private set; }

        public static void Laden(Image img)
        {
            lock (_lock)
            {
                if (img == null) return;
                if (img.IsCompressed()) img.Decompress();
                int w = img.GetWidth(), h = img.GetHeight();
                if (h != Reihen) return;
                var res = new float[Reihen][];
                for (int k = 0; k < Reihen; k++)
                {
                    var f = new List<float>();
                    int prevId = -1; int gapStart = -1; bool anyStone = false;
                    // Stein-ID je Pixel; Fuge = Alpha < 0,5. Fugenmitte zwischen zwei Steinen (auch direkt aneinanderstoßend)
                    int first = -1;
                    for (int x = 0; x < w; x++)
                    {
                        var c = img.GetPixel(x, k);
                        bool stone = c.A >= 0.5f;
                        int id = stone ? (int)MathF.Round(c.R * 255f) : -1;
                        if (!stone) { if (gapStart < 0) gapStart = x; continue; }
                        anyStone = true;
                        if (first < 0) first = x;
                        if (gapStart >= 0) { if (prevId >= 0) f.Add((gapStart + x) * 0.5f / w); gapStart = -1; }
                        else if (prevId >= 0 && id != prevId) f.Add(x / (float)w);
                        prevId = id;
                    }
                    if (!anyStone) return;
                    // Fuge über die Kachelkante
                    if (gapStart >= 0) { float m = (gapStart + w + first) * 0.5f / w; f.Add(m >= 1f ? m - 1f : m); }
                    else if (first > 0) f.Add(first * 0.5f / w);
                    f.Sort();
                    res[k] = f.ToArray();
                }
                _fugen = res; AusKarte = true;
            }
        }

        /// <summary>Karte aus dem Spiel laden (einmal, Hauptfaden oder Test).</summary>
        public static void LadenAusSpiel()
        {
            if (_fugen != null) return;
            const string p = "res://assets/materials/blocks/ziegel/stein_id.png";
            Image img = null;
            if (ResourceLoader.Exists(p)) img = GD.Load<Texture2D>(p)?.GetImage();
            if (img == null && FileAccess.FileExists(p)) img = Image.LoadFromFile(p);
            Laden(img);
        }

        /// <summary>Stein i der Kachelreihe k als Anteil der Kachelbreite (ohne Karte: Läuferverband).</summary>
        public static (float u0, float u1) SteinInKachel(int k, int i)
        {
            var fu = _fugen;
            if (fu == null || fu[k].Length < 2) return (0.125f * i, 0.125f * (i + 1));
            var row = fu[k];
            i %= row.Length;
            float a = row[i], b = i + 1 < row.Length ? row[i + 1] : 1f + row[0];
            return (a, b);
        }

        /// <summary>Reihe j (Weltreihe, y in [j·h, (j+1)·h)): Steine, die [a0, a1] berühren, als (Anfang, Ende) in m entlang U.
        /// versatz verschiebt die Kachel (Hintermauerwerk: andere Steine als auf der Ansicht).</summary>
        public static void InReihe(int j, float a0, float a1, float versatz, List<(float s, float e)> outList)
        {
            outList.Clear();
            var fu = _fugen;
            if (fu == null)
            {
                // Läuferverband 0,25 m, Reihen versetzt
                float off = (((j % 2) + 2) % 2) * 0.125f + versatz;
                int s0 = (int)MathF.Floor((a0 - off) / 0.25f), s1 = (int)MathF.Floor((a1 - off) / 0.25f);
                for (int s = s0; s <= s1; s++) outList.Add((off + s * 0.25f, off + (s + 1) * 0.25f));
                return;
            }
            int k = ((-(j + 1)) % Reihen + Reihen) % Reihen;   // Shader: tuv.y = −y / KachelV → Reihe der Kachel
            var row = fu[k];
            if (row.Length == 0) { outList.Add((a0, a1)); return; }
            float b0 = a0 - versatz, b1 = a1 - versatz;
            int t0 = (int)MathF.Floor(b0 / KachelU) - 1, t1 = (int)MathF.Floor(b1 / KachelU) + 1;
            for (int t = t0; t <= t1; t++)
                for (int i = 0; i < row.Length; i++)
                {
                    float s = (t + row[i]) * KachelU, e = (t + (i + 1 < row.Length ? row[i + 1] : 1f + row[0])) * KachelU;
                    if (e < b0 || s > b1) continue;
                    outList.Add((s + versatz, e + versatz));
                }
        }
    }

    // ------------------------------------------------------------------ Erzeugung

    /// <summary>Loch eines Einschlags für einen Baustoff. eEff = wirksame Energie (mit früheren Einschlägen in der Nähe, kumulativ).</summary>
    public static Loch Erzeuge(in Einschlag e, float eEff, in Rahmen r, Fracture.Break kind)
    {
        var (rf, p) = Groesse(e.Art, eEff, kind);
        var loch = new Loch { Art = kind, R = r, RadiusVorn = rf, Eindringen = p };
        loch.Durch = p >= r.Dicke - 1e-3f;
        loch.RadiusHinten = !loch.Durch ? 0f : e.Art switch
        {
            EinschlagArt.Explosion => rf * 0.8f,
            EinschlagArt.Projektil => rf * 1.6f,   // Austritt größer (Abplatzer hinten)
            _ => rf * 0.6f,
        };
        var umriss = new Umriss(e.Seed);
        switch (kind)
        {
            case Fracture.Break.Ziegel: Ziegel(loch, e, umriss); break;
            case Fracture.Break.Holz: Holz(loch, e, umriss); break;
            case Fracture.Break.Metall: Blech(loch, e, umriss); break;
            default: Beton(loch, e, umriss, kind == Fracture.Break.Stahlbeton); break;
        }
        return loch;
    }

    /// <summary>Radius an Tiefe z (0 = getroffene Fläche) als Trichter: vorn rf, bei Durchbruch hinten rb, sonst Spitze bei der Eindringtiefe.</summary>
    private static float RadiusInTiefe(Loch l, float z)
    {
        float T = l.R.Dicke;
        if (l.Durch)
        {
            // Sanduhr: vorn rf, Engstelle bei 55 % der Dicke, hinten rb
            float tm = T * 0.55f, rm = MathF.Min(l.RadiusVorn, l.RadiusHinten) * 0.62f;
            return z <= tm ? l.RadiusVorn + (rm - l.RadiusVorn) * (z / tm) : rm + (l.RadiusHinten - rm) * ((z - tm) / MathF.Max(1e-3f, T - tm));
        }
        if (z >= l.Eindringen) return 0f;
        float q = z / l.Eindringen;
        return l.RadiusVorn * (1f - q * q * 0.35f - q * 0.55f);   // flacher Rand, steiler Grund
    }

    private static Fracture.Solid Kasten(Vector3 a, Vector3 b)
    {
        var mn = a.Min(b); var mx = a.Max(b);
        return new Fracture.Solid { IsBox = true, C = (mn + mx) / 2, H = (mx - mn) / 2 };
    }
    private static Fracture.Solid Vielflach(List<(Vector3 n, float d)> pl) => new() { Planes = pl.ToArray() };
    /// <summary>Vielflach mit umschließendem Kasten als Zusatzebenen (begrenzte Hülle für Gitter und Abweisung; ändert die Form nicht, solange der Kasten sie enthält).</summary>
    private static Fracture.Solid Vielflach(List<(Vector3 n, float d)> pl, Vector3 a, Vector3 b)
    {
        var mn = a.Min(b); var mx = a.Max(b);
        pl.Add((Vector3.Right, mx.X)); pl.Add((Vector3.Left, -mn.X)); pl.Add((Vector3.Up, mx.Y)); pl.Add((Vector3.Down, -mn.Y)); pl.Add((Vector3.Back, mx.Z)); pl.Add((Vector3.Forward, -mn.Z));
        return new Fracture.Solid { Planes = pl.ToArray() };
    }

    /// <summary>Punkt aus Flächenkoordinaten (a entlang U, b entlang V, z Tiefe ab der getroffenen Fläche).</summary>
    private static Vector3 W(in Rahmen r, float a, float b, float z) => r.U * a + r.V * b + r.N * (r.Flaeche - z);

    // ---- Ziegel: Stein für Stein entlang der echten Fugen

    public const float LageZiegel = 0.125f;   // Steinbreite 0,115 + Fuge (Hintermauerwerk je Lage)

    private static void Ziegel(Loch l, in Einschlag e, Umriss umriss)
    {
        var r = l.R;
        float a0 = r.A(r.Treffer), b0 = r.B(r.Treffer);
        float T = r.Dicke, rh = Steine.ReiheH;
        bool wand = MathF.Abs(r.N.Y) < 0.5f;
        int lagen = Math.Max(1, (int)MathF.Ceiling(T / LageZiegel - 0.05f));
        float rMax = MathF.Max(l.RadiusVorn, l.RadiusHinten) * 1.45f;
        var steine = new List<(float s, float e)>();
        var randBruch = WerteFuer(Fracture.Break.Ziegel).RandBruch;
        for (int k = 0; k < lagen; k++)
        {
            float z0 = k * LageZiegel, z1 = MathF.Min(T, (k + 1) * LageZiegel);
            // Stein fällt ganz, sobald der Trichter ihn anschneidet (vorderes Viertel der Lage)
            float rz = RadiusInTiefe(l, z0 + (z1 - z0) * 0.25f);
            if (rz <= 0.01f) break;
            // Hintermauerwerk: andere Steine (Kachel versetzt), Reihen laufen durch
            float vers = k == 0 ? 0f : k * 0.37f + 0.125f;
            int j0 = (int)MathF.Floor((b0 - rMax) / rh), j1 = (int)MathF.Floor((b0 + rMax) / rh);
            var weg = new HashSet<(int j, float s)>();
            var reihen = new Dictionary<int, List<(float s, float e, bool weg)>>();
            for (int j = j0; j <= j1; j++)
            {
                float yc = (j + 0.5f) * rh;
                if (wand) Steine.InReihe(j, a0 - rMax, a0 + rMax, vers, steine);
                else { steine.Clear(); float off = (((j % 2) + 2) % 2) * 0.125f; for (int s = (int)MathF.Floor((a0 - rMax - off) / 0.25f); s <= (int)MathF.Floor((a0 + rMax - off) / 0.25f); s++) steine.Add((off + s * 0.25f, off + (s + 1) * 0.25f)); }
                var liste = new List<(float, float, bool)>();
                foreach (var (s, en) in steine)
                {
                    float ac = (s + en) * 0.5f;
                    float da = ac - a0, db = yc - b0;
                    float rho = MathF.Sqrt(da * da + db * db), th = MathF.Atan2(db, da);
                    float jit = 1f + (Hash(j, (int)MathF.Round(s * 100f), k, e.Seed) - 0.5f) * 0.3f;
                    bool w = rho < rz * umriss.Faktor(th) * jit;
                    liste.Add((s, en, w));
                    if (w) weg.Add((j, s));
                }
                reihen[j] = liste;
            }
            // Verband: ein Stein, dessen beide Auflager (Steine darunter an seinen Enden) fehlen, fällt mit (nur Wände, bis 1,45 r)
            if (wand)
                for (int j = j0 + 1; j <= j1; j++)
                {
                    if (!reihen.TryGetValue(j, out var row) || !reihen.TryGetValue(j - 1, out var below)) continue;
                    for (int i = 0; i < row.Count; i++)
                    {
                        var (s, en, w) = row[i];
                        if (w) continue;
                        float ac = (s + en) * 0.5f;
                        if (MathF.Abs(ac - a0) > rMax || (j + 0.5f) * rh - b0 > rMax || (j + 0.5f) * rh < b0) continue;
                        bool l0 = false, l1 = false;
                        foreach (var (bs, be, bw) in below)
                        {
                            if (!bw) continue;
                            if (s + 0.02f >= bs && s + 0.02f <= be) l0 = true;
                            if (en - 0.02f >= bs && en - 0.02f <= be) l1 = true;
                        }
                        if (l0 && l1 && Hash(j, (int)MathF.Round(s * 100f), k + 31, e.Seed) < 0.8f) { row[i] = (s, en, true); weg.Add((j, s)); }
                    }
                }
            // Kästen: herausgefallene Steine je Reihe zusammengefasst, plus gebrochene Randsteine
            float zz0 = k == 0 ? -0.05f : z0 - 0.002f;
            float zz1 = k == lagen - 1 && l.Durch ? T + 0.05f : z1 + 0.002f;
            foreach (var (j, row) in reihen)
            {
                float y0 = j * rh - 0.0025f, y1 = (j + 1) * rh + 0.0025f;
                int i = 0;
                while (i < row.Count)
                {
                    if (!row[i].weg) { i++; continue; }
                    float s = row[i].s, en = row[i].e;
                    while (i + 1 < row.Count && row[i + 1].weg) { i++; en = row[i].e; }
                    l.Add(Kasten(W(r, s - 0.003f, y0, zz0), W(r, en + 0.003f, y1, zz1)));
                    i++;
                }
                // Randsteine: Stein steht, reicht aber in den Umriss → mit Anteil RandBruch schräg gebrochen (Bruchkante zur Lochmitte)
                for (i = 0; i < row.Count; i++)
                {
                    var (s, en, w) = row[i];
                    if (w) continue;
                    float ac = (s + en) * 0.5f, yc = (j + 0.5f) * rh;
                    // nächster Punkt des Steins zur Lochmitte
                    float na = Math.Clamp(a0, s, en), nb = Math.Clamp(b0, j * rh, (j + 1) * rh);
                    float dn = MathF.Sqrt((na - a0) * (na - a0) + (nb - b0) * (nb - b0));
                    float thn = MathF.Atan2(nb - b0, na - a0);
                    float faktorN = umriss.Faktor(thn);
                    if (dn >= rz * faktorN * 1.3f) continue;
                    bool bricht = dn < rz * faktorN * 1.05f && Hash(j, (int)MathF.Round(s * 100f), k + 7, e.Seed) < randBruch * 1.6f;   // gut ein Drittel der Randsteine bricht
                    if (!bricht)
                    {
                        // vordere Lage: Randstein gelockert (Mörtel gerissen), in Schlagrichtung eingedrückt und leicht verdreht
                        if (k == 0 && Hash(j, (int)MathF.Round(s * 100f), k + 23, e.Seed) < 0.28f)   // material_defs/ziegel.json bruch.rand_verdreht
                        {
                            float hz = Hash(j, (int)MathF.Round(s * 100f), k + 29, e.Seed), hd = Hash(j, (int)MathF.Round(s * 100f), k + 37, e.Seed);
                            var g = new Vector3(en - s - 0.006f, rh - 0.008f, MathF.Min(0.115f, z1 - z0));
                            var cw = W(r, (s + en) * 0.5f, (j + 0.5f) * rh, z0 + g.Z * 0.5f);
                            var tc = new Vector2(ac - a0, yc - b0); if (tc.LengthSquared() > 1e-6f) tc = tc.Normalized();
                            // eingedrückt 0,5–3 cm (näher am Loch mehr), radial 0–8 mm nach außen
                            float nah = 1f - Math.Clamp(dn / MathF.Max(0.01f, rz * faktorN * 1.3f), 0f, 1f);
                            var verschub = -r.N * (0.005f + 0.025f * nah * (0.5f + hz)) + (r.U * tc.X + r.V * tc.Y) * 0.008f * hd;
                            var achse = (r.U * -tc.Y + r.V * tc.X).Normalized();
                            var rot = new Basis(achse, (0.02f + 0.07f * nah) * (hd < 0.5f ? 1 : -1)) * new Basis(r.N, (hz - 0.5f) * 0.06f);   // bruch.verdrehung ≤ 0,09 rad
                            // Steinachsen: U entlang, V hoch, N Tiefe → Basis aus dem Rahmen
                            var b0s = new Basis(r.U, r.V, r.N);
                            l.Add(Kasten(W(r, s - 0.003f, j * rh - 0.003f, zz0), W(r, en + 0.003f, (j + 1) * rh + 0.003f, z0 + g.Z + 0.004f)));
                            l.Lose.Add((cw + verschub, g, rot * b0s));
                        }
                        continue;
                    }
                    // Bruchebene: senkrecht zur Richtung Stein→Lochmitte, durch 35–65 % des Steins, gekippt in Tiefe und quer
                    var toC = new Vector2(a0 - ac, b0 - yc);
                    if (toC.LengthSquared() < 1e-6f) continue;
                    toC = toC.Normalized();
                    float t = 0.35f + 0.3f * Hash(j, (int)MathF.Round(s * 100f), k + 11, e.Seed);
                    var pa = new Vector2(ac, yc) + toC * ((en - s) * 0.5f * MathF.Abs(toC.X) + rh * 0.5f * MathF.Abs(toC.Y)) * (2f * t - 1f);
                    float kipp = (Hash(j, (int)MathF.Round(s * 100f), k + 13, e.Seed) - 0.5f) * 0.9f, quer = (Hash(j, (int)MathF.Round(s * 100f), k + 17, e.Seed) - 0.5f) * 0.7f;
                    // Normale zeigt vom Loch weg (behalten wird die lochferne Seite)
                    var m = (-(r.U * toC.X + r.V * toC.Y) + r.N * kipp + (r.U * -toC.Y + r.V * toC.X) * quer).Normalized();
                    var pw = W(r, pa.X, pa.Y, (z0 + z1) * 0.5f);
                    var pl = new List<(Vector3, float)>();
                    var lo = W(r, s - 0.003f, j * rh - 0.0025f, zz0); var hi = W(r, en + 0.003f, (j + 1) * rh + 0.0025f, zz1);
                    var mn = lo.Min(hi); var mx = lo.Max(hi);
                    pl.Add((Vector3.Right, mx.X)); pl.Add((Vector3.Left, -mn.X)); pl.Add((Vector3.Up, mx.Y)); pl.Add((Vector3.Down, -mn.Y)); pl.Add((Vector3.Back, mx.Z)); pl.Add((Vector3.Forward, -mn.Z));
                    pl.Add((m, m.Dot(pw)));
                    l.Add(Vielflach(pl));
                }
            }
        }
        if (wand) Treppenrisse(l, e, umriss, a0, b0, rh);
    }

    /// <summary>Treppenrisse (material_defs/ziegel.json bruch.riss_fuge 2–5 mm): vom Lochrand stufig nach außen, abwechselnd entlang
    /// Stoß- und Lagerfuge der echten Fugenkarte. Nur Sicht (dunkle Linie knapp vor der Wandfläche), das Bruchnetz löst mm nicht auf.</summary>
    private static void Treppenrisse(Loch l, in Einschlag e, Umriss umriss, float a0, float b0, float rh)
    {
        var r = l.R;
        var z = new Zufall(e.Seed, 41);
        int n = 3 + (int)(z.Next() * 6 * MathF.Min(1f, l.RadiusVorn / 0.25f));
        var steine = new List<(float s, float e)>();
        float Stossfuge(int j, float x, int dir)
        {
            Steine.InReihe(j, x - 0.6f, x + 0.6f, 0f, steine);
            float best = dir > 0 ? float.MaxValue : float.MinValue;
            foreach (var (s0, e0) in steine)
                foreach (float f in new[] { s0, e0 })
                    if (dir > 0 ? f > x + 0.02f && f < best : f < x - 0.02f && f > best) best = f;
            return float.IsInfinity(best) || MathF.Abs(best) > 1e6f ? x + dir * 0.12f : best;
        }
        for (int i = 0; i < n; i++)
        {
            float th = z.Next() * MathF.Tau;
            // Start am echten Rand der vorderen Lage: vom Loch nach außen gehen, bis die Wand 1 cm tief wieder steht
            float rs = l.RadiusVorn * umriss.Faktor(th) * 0.8f, rEnde = MathF.Max(l.RadiusVorn, l.RadiusHinten) * 2.2f + 0.2f;
            while (rs < rEnde && l.Weg(W(r, a0 + MathF.Cos(th) * rs, b0 + MathF.Sin(th) * rs, 0.01f))) rs += 0.015f;
            if (rs >= rEnde) continue;
            rs += 0.01f;
            float x = a0 + MathF.Cos(th) * rs, y = b0 + MathF.Sin(th) * rs;
            int da = MathF.Cos(th) >= 0 ? 1 : -1, db = MathF.Sin(th) >= 0 ? 1 : -1;
            int j = (int)MathF.Floor(y / rh);
            x = Stossfuge(j, x, da);
            float breite = 0.004f + 0.004f * z.Next();   // offene Fuge 4–8 mm am Lochrand, läuft aus
            int stufen = 3 + (int)(z.Next() * 4);
            for (int k = 0; k < stufen; k++)
            {
                // Stoßfuge über die Reihe, dann Lagerfuge bis zur nächsten Stoßfuge der nächsten Reihe
                float y0 = db > 0 ? j * rh : (j + 1) * rh, y1 = db > 0 ? (j + 1) * rh : j * rh;
                l.Risse.Add((W(r, x, y0, 0f), W(r, x, y1, 0f), breite));
                j += db;
                float x2 = Stossfuge(j, x, da);
                l.Risse.Add((W(r, x, y1, 0f), W(r, x2, y1, 0f), breite * 0.9f));
                x = x2;
                breite *= 0.8f;   // läuft nach außen aus
                if (z.Next() < 0.2f) break;
            }
        }
    }

    // ---- Beton / Stahlbeton: Trichter aus kantigen Schollen

    private static void Beton(Loch l, in Einschlag e, Umriss umriss, bool stahl)
    {
        var r = l.R;
        float a0 = r.A(r.Treffer), b0 = r.B(r.Treffer);
        float T = r.Dicke;
        var z = new Zufall(e.Seed, 5);
        // ohne Durchbruch bleibt hinten Wand stehen (vorn höchstens bis T − 0,25 m, Abplatzung hinten höchstens 0,15 m)
        // Abplatzkrater im Beton sind flach: Tiefe höchstens 0,4 × Radius und 25 cm (Kontaktladung: Schale, kein dunkler Schacht)
        float tVorn = l.Durch ? T * 0.6f : MathF.Min(l.Eindringen, MathF.Max(0.02f, MathF.Min(MathF.Min(T - 0.25f, 0.25f), 0.4f * l.RadiusVorn)));
        Trichter(l, r, a0, b0, l.RadiusVorn, tVorn, umriss, ref z, false);
        if (l.Durch) Trichter(l, r, a0, b0, l.RadiusHinten, T * 0.6f, new Umriss(e.Seed * 31 + 7), ref z, true);
        else if (e.Art == EinschlagArt.Explosion && l.Eindringen > T * 0.6f)
            Trichter(l, r, a0, b0, l.RadiusVorn * 0.55f, MathF.Min(0.15f, T * 0.08f + (l.Eindringen - T * 0.6f) * 0.2f), new Umriss(e.Seed * 31 + 7), ref z, true);   // Abplatzung hinten
        // Randabplatzer (flache Schollen am Umriss)
        int n = 3 + (int)(z.Next() * 4);
        for (int i = 0; i < n; i++)
        {
            float th = z.Next() * MathF.Tau;
            float rr = l.RadiusVorn * umriss.Faktor(th) * (0.85f + 0.25f * z.Next());
            var pc = W(r, a0 + MathF.Cos(th) * rr, b0 + MathF.Sin(th) * rr, 0f);
            float rad = l.RadiusVorn * (0.18f + 0.15f * z.Next());
            var pl = new List<(Vector3, float)>();
            int nf = 5 + (int)(z.Next() * 2);
            for (int q = 0; q < nf; q++)
            {
                var m = new Vector3(z.Next() * 2 - 1, z.Next() * 2 - 1, z.Next() * 2 - 1);
                m -= r.N * MathF.Max(0, m.Dot(r.N)) * 0.5f;
                if (m.LengthSquared() < 1e-4f) m = r.U;
                m = m.Normalized();
                pl.Add((m, m.Dot(pc) + rad * (0.6f + 0.6f * z.Next())));
            }
            pl.Add((-r.N, -(r.Flaeche - MathF.Min(T * 0.45f, rad * (0.25f + 0.3f * z.Next())))));
            pl.Add((r.N, r.Flaeche + 0.05f));
            var ext = (r.U + r.V).Abs() * rad * 1.3f;
            l.Add(Vielflach(pl, pc - ext - r.N * (T * 0.5f), pc + ext + r.N * 0.05f));
        }
    }

    /// <summary>Trichter aus Keilschollen um die Achse: je Sektor ein konvexer Keil (zwei Seitenebenen durch die Achse,
    /// schräge Außenebene vom Umriss zum Grund, flacher Grund in schwankender Tiefe). hinten: von der Rückseite aus.</summary>
    private static void Trichter(Loch l, in Rahmen r, float a0, float b0, float rad, float tiefe, Umriss umriss, ref Zufall z, bool hinten)
    {
        if (rad < 0.01f || tiefe < 0.005f) return;
        var n = hinten ? -r.N : r.N;
        float flaeche = hinten ? -(r.Flaeche - r.Dicke) : r.Flaeche;
        var c = r.U * a0 + r.V * b0 + n * (flaeche - n.Dot(r.U * a0 + r.V * b0));   // Achse auf der Fläche
        int sek = 9 + (int)(z.Next() * 5);
        float start = z.Next() * MathF.Tau, d = MathF.Tau / sek;
        for (int i = 0; i < sek; i++)
        {
            float t0 = start + i * d - d * 0.08f, t1 = start + (i + 1) * d + d * 0.08f + (z.Next() - 0.5f) * d * 0.3f;
            float tm = (t0 + t1) * 0.5f;
            var em = r.U * MathF.Cos(tm) + r.V * MathF.Sin(tm);
            float ri = rad * umriss.Faktor(tm) * (0.88f + 0.24f * z.Next());
            float di = l.Durch ? MathF.Min(tiefe * (0.75f + 0.45f * z.Next()), r.Dicke * 0.62f) : MathF.Min(tiefe * (0.8f + 0.25f * z.Next()), tiefe * 1.0f);
            var pl = new List<(Vector3, float)>();
            Vector3 uu = r.U, vv = r.V;
            Vector3 Perp(float th) => -uu * MathF.Sin(th) + vv * MathF.Cos(th);
            var p0 = Perp(t0); pl.Add((-p0, -p0.Dot(c)));
            var p1 = Perp(t1); pl.Add((p1, p1.Dot(c)));
            // schräge Außenwand: durch A (Umriss auf der Fläche) und B (35 % des Radius am Grund)
            float inner = 0.25f + 0.2f * z.Next();
            var m = (em * di - n * ri * (1f - inner)).Normalized();
            var A = c + em * ri;
            pl.Add((m, m.Dot(A)));
            pl.Add((-n, -(flaeche - di)));   // Grund
            pl.Add((n, flaeche + 0.05f));
            // Bruchkanten im Grund: eine zusätzliche gekippte Ebene macht die Scholle kantig
            var k = (-n + em * (z.Next() - 0.3f) * 0.8f + Perp(tm) * (z.Next() - 0.5f) * 0.8f).Normalized();
            pl.Add((k, k.Dot(c - n * di * (0.85f + 0.3f * z.Next()))));
            var ext = (r.U + r.V).Abs() * (ri * 1.05f + 0.01f);
            l.Add(Vielflach(pl, c - ext - n * (di + 0.01f), c + ext + n * 0.05f));
        }
    }

    // ---- Holz: Brett für Brett (senkrechte Bretter 1/6 m wie Fracture.Board und Blockshader), Splitter an den Enden

    private static void Holz(Loch l, in Einschlag e, Umriss umriss)
    {
        var r = l.R;
        float a0 = r.A(r.Treffer), b0 = r.B(r.Treffer);
        float T = r.Dicke, bb = Fracture.Board;
        bool wand = MathF.Abs(r.N.Y) < 0.5f;
        var fiber = wand ? r.V : r.U;   // Faser: Wand senkrecht, Boden entlang U
        var quer = wand ? r.U : r.V;
        float q0 = wand ? a0 : b0, f0 = wand ? b0 : a0;
        float rMax = MathF.Max(l.RadiusVorn, l.RadiusHinten) * 1.4f;
        int i0 = (int)MathF.Floor((q0 - rMax) / bb), i1 = (int)MathF.Floor((q0 + rMax) / bb);
        // Tiefenlagen 1/6 m (Bohlen hintereinander), Fugen versetzt
        int lagen = Math.Max(1, (int)MathF.Ceiling(T / bb - 0.05f));
        for (int k = 0; k < lagen; k++)
        {
            float z0 = k * bb, z1 = MathF.Min(T, (k + 1) * bb);
            float rz = RadiusInTiefe(l, (z0 + z1) * 0.5f);
            if (rz <= 0.01f) break;
            float vers = (k % 2) * bb * 0.5f;
            for (int i = i0 - 1; i <= i1 + 1; i++)
            {
                float qa = i * bb + vers, qb = qa + bb, qc = (qa + qb) * 0.5f;
                float dq = MathF.Abs(qc - q0);
                // Halbsehne oben und unten getrennt (Umriss je Richtung), Brett bricht weiter als das Loch (Faser reißt)
                // Bretter reißen sehr verschieden weit (Faser), das Loch ist kein Kreis: 0,8–1,55 × Halbsehne je Ende
                float fo = rz * umriss.Faktor(MathF.Atan2(1f, (qc - q0) / MathF.Max(rz, 1e-3f))) * (0.8f + 0.75f * Hash(i, k, 1, e.Seed));
                float fu = rz * umriss.Faktor(MathF.Atan2(-1f, (qc - q0) / MathF.Max(rz, 1e-3f))) * (0.8f + 0.75f * Hash(i, k, 2, e.Seed));
                if (dq >= MathF.Max(fo, fu)) continue;
                // einzelne Bretter am Rand halten (zäh, nur angeknackst): bleiben quer über dem Loch stehen
                if (dq > 0.45f * rz && Hash(i, k, 7, e.Seed) < 0.18f) continue;
                float ho = MathF.Sqrt(MathF.Max(0, fo * fo - dq * dq)), hu = MathF.Sqrt(MathF.Max(0, fu * fu - dq * dq));
                if (ho + hu < 0.03f) continue;
                float fa = f0 - hu, fe = f0 + ho;
                float zz0 = k == 0 ? -0.05f : z0 - 0.002f, zz1 = k == lagen - 1 && l.Durch ? T + 0.05f : z1 + 0.002f;
                var pl = new List<(Vector3, float)>
                {
                    (-quer, -(qa - 0.002f)), (quer, qb + 0.002f),
                    (r.N, r.Flaeche - zz0), (-r.N, -(r.Flaeche - zz1)),
                };
                // Splitterenden: schräg in Tiefe und quer
                float h1 = Hash(i, k, 3, e.Seed), h2 = Hash(i, k, 4, e.Seed), h3 = Hash(i, k, 5, e.Seed), h4 = Hash(i, k, 6, e.Seed);
                var eu = (-fiber + r.N * (h1 - 0.5f) * 1.4f + quer * (h2 - 0.5f) * 0.9f).Normalized();
                var eo = (fiber + r.N * (h3 - 0.5f) * 1.4f + quer * (h4 - 0.5f) * 0.9f).Normalized();
                var pu = quer * qc + fiber * fa + r.N * (r.Flaeche - (z0 + z1) * 0.5f);
                var po = quer * qc + fiber * fe + r.N * (r.Flaeche - (z0 + z1) * 0.5f);
                pl.Add((eu, eu.Dot(pu))); pl.Add((eo, eo.Dot(po)));
                float dz = (zz1 - zz0) * 0.9f + 0.1f;
                l.Add(Vielflach(pl, quer * (qa - 0.01f) + fiber * (fa - dz) + r.N * (r.Flaeche - zz1 - 0.01f), quer * (qb + 0.01f) + fiber * (fe + dz) + r.N * (r.Flaeche - zz0 + 0.01f)));
                // Splitter vom stehenden Brett in den Ausbruch (nur vorderste Lage sichtbar genug)
                if (k > 1) continue;
                foreach (var (fe2, dir) in new[] { (fa, fiber), (fe, -fiber) })
                {
                    int nsp = 2 + (int)(Hash(i, k, (int)(fe2 * 100), e.Seed) * 4);
                    for (int s = 0; s < nsp; s++)
                    {
                        float hs = Hash(i * 31 + s, k, (int)(fe2 * 100) + 9, e.Seed), ht = Hash(i * 31 + s, k, (int)(fe2 * 100) + 19, e.Seed);
                        var at = quer * (qa + bb * (0.1f + 0.8f * hs)) + fiber * fe2 + r.N * (r.Flaeche - z0 - 0.02f - 0.05f * ht);
                        l.Splitter.Add((at, dir, 0.008f + 0.014f * hs, 0.05f + 0.1f * ht, 0.006f + 0.01f * hs, r.N));
                    }
                }
            }
        }
    }

    // ---- Blech: Beule um den Treffer, bei Durchschlag gezackter Riss

    private static void Blech(Loch l, in Einschlag e, Umriss umriss)
    {
        var r = l.R;
        var z = new Zufall(e.Seed, 9);
        var pc = r.Treffer;
        float rf = l.RadiusVorn;
        float tiefeD = MathF.Min(0.04f + 0.05f * MathF.Min(1f, l.Eindringen / MathF.Max(0.01f, r.Dicke)), MathF.Max(0.02f, r.Dicke * 0.9f));
        l.Dellen.Add((pc + r.N * rf * 0.1f, rf * 1.25f, MathF.Min(tiefeD, 0.07f)));   // Beule um das Loch (Blech gibt nach), nicht der ganze Block
        for (int i = 0; i < 3; i++)
        {
            float th = z.Next() * MathF.Tau;
            l.Dellen.Add((pc + (r.U * MathF.Cos(th) + r.V * MathF.Sin(th)) * rf * (1f + z.Next()) + r.N * rf * 0.1f, rf * (0.5f + 0.4f * z.Next()), tiefeD * (0.3f + 0.4f * z.Next())));
        }
        if (!l.Durch) { l.Min = l.Min.Min(pc - Vector3.One * rf * 2.5f); l.Max = l.Max.Max(pc + Vector3.One * rf * 2.5f); return; }
        // gerissenes Loch (Vereinigung konvexer Teile, eine Schnittmenge allein wäre rund): Kern + spitze Risszungen nach außen
        var ext0 = (r.U + r.V).Abs() * rf * 1.7f;
        var lo = pc - ext0 - r.N * (r.Dicke + 0.06f); var hi = pc + ext0 + r.N * 0.06f;
        var kern = new List<(Vector3, float)>();
        int nk = 9 + (int)(z.Next() * 4);
        for (int i = 0; i < nk; i++)
        {
            float th = i / (float)nk * MathF.Tau + z.Next() * 0.3f;
            var v = r.U * MathF.Cos(th) + r.V * MathF.Sin(th);
            kern.Add((v, v.Dot(pc) + rf * umriss.Faktor(th) * (0.55f + 0.2f * z.Next())));
        }
        kern.Add((r.N, r.Flaeche + 0.05f)); kern.Add((-r.N, -(r.Flaeche - r.Dicke - 0.05f)));
        l.Add(Vielflach(kern, lo, hi));
        int nz = 7 + (int)(z.Next() * 5);
        for (int i = 0; i < nz; i++)
        {
            // Zunge: schmales Dreieck von innen (0,4 rf) bis zur Spitze (0,8–1,35 rf), Breite am Fuß 0,25–0,5 rf
            float th = i / (float)nz * MathF.Tau + (z.Next() - 0.5f) * 0.5f;
            var d = r.U * MathF.Cos(th) + r.V * MathF.Sin(th);
            var q = r.U * -MathF.Sin(th) + r.V * MathF.Cos(th);
            float spitze = rf * umriss.Faktor(th) * (0.8f + 0.55f * z.Next()), fuss = rf * (0.15f + 0.12f * z.Next());
            var tip = pc + d * spitze; var f0 = pc + d * rf * 0.4f;
            var pa = f0 + q * fuss; var pb = f0 - q * fuss;
            var zunge = new List<(Vector3, float)>();
            void Kante(Vector3 a1, Vector3 a2, Vector3 innen)
            {
                var t = (a2 - a1).Normalized(); var n = t.Cross(r.N).Normalized();
                if (n.Dot(innen - a1) > 0) n = -n;
                zunge.Add((n, n.Dot(a1)));
            }
            var mitte = (tip + pa + pb) / 3f;
            Kante(pa, tip, mitte); Kante(tip, pb, mitte); Kante(pb, pa, mitte);
            zunge.Add((r.N, r.Flaeche + 0.05f)); zunge.Add((-r.N, -(r.Flaeche - r.Dicke - 0.05f)));
            l.Add(Vielflach(zunge, lo, hi));
        }
        // Lappen zwischen den Rissen biegen in Schlagrichtung auf (aufgerissenes Blech statt Ausschnitt): je Lappen eine Beule am Lochrand.
        // Dünne Platten biegen das fertige Netz (Fracture.Field.Biegung), Vollblöcke bekommen nur eine flache Delle.
        for (int i = 0; i < nz; i++)
        {
            float th = (i + 0.5f) / nz * MathF.Tau + (z.Next() - 0.5f) * 0.4f;
            var d = r.U * MathF.Cos(th) + r.V * MathF.Sin(th);
            float rad = rf * umriss.Faktor(th) * (0.75f + 0.2f * z.Next()), rb = rf * (0.45f + 0.2f * z.Next());
            l.Dellen.Add((pc + d * rad + r.N * rf * 0.1f, rb, MathF.Min(0.12f, rb * 0.5f) * (0.6f + 0.4f * z.Next())));
        }
        l.Min = l.Min.Min(pc - Vector3.One * rf * 2.5f); l.Max = l.Max.Max(pc + Vector3.One * rf * 2.5f);
    }

    // ------------------------------------------------------------------ Kumulativ

    /// <summary>Wirksame Energie: eigene plus 70 % der früheren Einschläge auf derselben Wandseite in Reichweite (abnehmend mit dem Abstand).
    /// Zehn Zombieschläge auf dieselbe Stelle wirken wie ein Schlag mit Energie ~7.</summary>
    public static float Wirksam(in Einschlag e, IReadOnlyList<Einschlag> frueher, int bis, Fracture.Break kind)
    {
        float sum = e.Energie;
        var n = Achse(e.Richtung);
        for (int i = 0; i < bis && i < frueher.Count; i++)
        {
            var o = frueher[i];
            if (Achse(o.Richtung) != n) continue;
            float reach = Groesse(o.Art, o.Energie, kind).r + 0.2f;
            float d = (o.Punkt - e.Punkt).Length();
            if (d >= reach) continue;
            sum += 0.7f * o.Energie * (1f - d / reach);
        }
        return sum;
    }
}
