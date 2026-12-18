using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Godot;

namespace LordSurvival.World;

/// <summary>Ein Schuttstück aus einem Einschlag: Startlage, Größe, Anfangsgeschwindigkeit, Baustoff, Seite (vorn = Schlagseite).</summary>
public readonly struct SchuttTeil
{
    public readonly Vector3 Pos, Groesse, Geschw;
    public readonly Basis Rot;
    public readonly Fracture.Break Art;
    public readonly int Block;   // BMat oder −1 (dann Mat)
    public readonly bool Vorn;
    public SchuttTeil(Vector3 p, Vector3 g, Vector3 v, Basis r, Fracture.Break a, int block, bool vorn) { Pos = p; Groesse = g; Geschw = v; Rot = r; Art = a; Block = block; Vorn = vorn; }
}

/// <summary>Ergebnis eines Einschlags (im Hintergrund berechnet, im Hauptfaden übernommen).</summary>
public sealed class BruchErgebnis
{
    public Einschlag E;
    public int Treffer = -1;
    public Vector3 Normale;
    public bool Durch;
    public float Wirksam;
    public readonly List<(int id, WandBruch.Loch loch)> Zuweisung = new();
    /// <summary>Je Teil: neu herausgenommener Anteil und verbleibender Anteil des Volumens (0..1).</summary>
    public readonly List<(int id, float neu, float rest)> Volumen = new();
    public readonly List<int> Weg = new();
    public readonly List<SchuttTeil> Schutt = new();
    /// <summary>Neue Haufen am Wandfuß (je Seite höchstens einer), werden in Structure.Haufen mit bestehenden zusammengelegt.</summary>
    public readonly List<SchuttHaufen> Haufen = new();
    public float SchuttVolumen, Millisekunden;
}

public sealed partial class Structure
{
    /// <summary>Alle Einschläge in Reihenfolge (Spielstand: daraus entsteht dasselbe Bruchbild wieder).</summary>
    public readonly List<Einschlag> Einschlaege = new();
    /// <summary>Liegender Schutt (zur Ruhe gekommen), für Spielstand und Wiederaufbau.</summary>
    public readonly List<SchuttTeil> SchuttLiegt = new();
    /// <summary>Schutthaufen am Wandfuß (Spielstand), zusammengewachsen über alle Einschläge.</summary>
    public readonly List<SchuttHaufen> Haufen = new();
    /// <summary>Hauptfaden: nach jedem übernommenen Einschlag (Schutt fallen lassen, Staub/VFX, Klang). Anschluss VFX/Klang offen.</summary>
    public static Action<Structure, BruchErgebnis> Eingeschlagen;
    /// <summary>Obergrenze der Schuttstücke je Einschlag (Leistung, Hordennacht).</summary>
    public const int SchuttMax = 48;
    /// <summary>Teil mit weniger Restvolumen fällt ganz weg (Statik wie bei Kill).</summary>
    public const float RestMin = 0.12f;

    private readonly Queue<Einschlag> _einschlagWarte = new();
    private Task<BruchErgebnis> _bruchTask;
    public bool BruchBeschaeftigt => _bruchTask != null || _einschlagWarte.Count > 0;
    public BruchErgebnis LetzterBruch { get; private set; }

    /// <summary>Laufzeit-API (Lord 15.12. 21:56): Einschlag durch Rakete, Dynamit, Zombieschlag, Schuss. Rechnet im Hintergrund,
    /// übernimmt im nächsten Poll; Netz und Kollision folgen über den normalen Neuaufbau.</summary>
    public void Einschlag(in Einschlag e)
    {
        _einschlagWarte.Enqueue(e);
        if (_bruchTask == null) StartBruch();
    }

    /// <summary>Sofort rechnen und übernehmen (Laden, Tests, Bauplan). wiederholen = Spielstand: nur Löcher, kein Schaden/Schutt (der steckt schon in PieceHp).</summary>
    public BruchErgebnis EinschlagSofort(in Einschlag e, bool wiederholen = false)
    {
        _bruchTask?.Wait(); if (_bruchTask != null) PollBruch();
        var r = Berechne(e, Einschlaege, Pieces);
        Uebernehmen(r, wiederholen);
        return r;
    }

    private void StartBruch()
    {
        var e = _einschlagWarte.Dequeue();
        var frueher = Einschlaege.ToArray();
        var snap = Pieces.ToArray();
        _bruchTask = Task.Run(() => Berechne(e, frueher, snap));
    }

    private void PollBruch()
    {
        if (!_bruchTask.IsCompleted) return;
        var r = _bruchTask.Result;
        _bruchTask = null;
        Uebernehmen(r, false);
        if (_einschlagWarte.Count > 0) StartBruch();
    }

    private void Uebernehmen(BruchErgebnis r, bool wiederholen)
    {
        Einschlaege.Add(r.E);
        LetzterBruch = r;
        if (r.Treffer < 0) return;
        foreach (var (id, loch) in r.Zuweisung)
        {
            var p = Pieces[id];
            var neu = p.Loecher == null ? new List<WandBruch.Loch>() : new List<WandBruch.Loch>(p.Loecher);
            neu.Add(loch);
            p.Loecher = neu;   // neue Liste: der Netz-Task liest die alte ohne Sperre
            Touch(id);
        }
        if (!wiederholen)
        {
            foreach (var (id, neuA, rest) in r.Volumen)
            {
                var p = Pieces[id];
                if (!p.Alive || p.Indestructible) continue;
                p.Hp = MathF.Min(p.Hp, p.MaxHp * rest);   // Zustand folgt dem Restvolumen
            }
            foreach (int id in r.Weg) if (Pieces[id].Alive) Kill(id, false);
            foreach (var h in r.Haufen) HaufenAdd(h);
            if (_built) Eingeschlagen?.Invoke(this, r);
        }
    }

    // ------------------------------------------------------------------ Verfallsstufen (Gebäude-Varianten)

    /// <summary>Verfall eines Baus mit demselben Bruch wie im Spiel (Lord 15.12. 21:09, Planer VERFALLSSTUFEN.md):
    /// Stufe 1 „leicht“ = Abplatzer und Schlagspuren an ~4 % der Außenwandteile (Zombieschläge, kaum Durchbrüche),
    /// Stufe 2 „mittel“ = Wandlöcher an ~10 % (Vorschlaghammer-Serien, je ~40 Teile ein Sprengloch), Schutthaufen am Wandfuß.
    /// Teileinsturz (V3/V4) ist Sache des Gebäude-Bauers. Gleicher Seed = gleiches Bild; die Einschläge stehen in <see cref="Einschlaege"/>
    /// und werden mit dem Spielstand gespeichert (Laden setzt den Bau vorher mit <see cref="WandBruchZuruecksetzen"/> zurück).
    /// Gibt die Zahl der Einschläge zurück.</summary>
    public int Verfallen(int stufe, int seed)
    {
        if (stufe <= 0) return 0;
        var rng = new Core.Rng((ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0x5EED);
        var kand = new List<(int id, Vector3 aussen, float halb)>();
        var mitte = Vector3.Zero; int mz = 0;
        foreach (var p in Pieces) if (p.Alive && !p.Detail) { mitte += p.C; mz++; }
        if (mz > 0) mitte /= mz;
        foreach (var p in Pieces)
        {
            if (!p.Alive || p.Detail || p.Indestructible || p.Block < 0 || p.Mat == Mat.Glass) continue;
            if (p.Kind != PieceKind.Shaped && p.Kind != PieceKind.Box) continue;
            if (p.Kind == PieceKind.Shaped && !Blocks.CraterOk(p.ShapeId)) continue;
            var a = AussenSeite(p, mitte);
            if (a.halb > 0) kand.Add((p.Id, a.n, a.halb));
        }
        if (kand.Count == 0) return 0;
        // gemischt nach Seed (Fisher-Yates), dann die ersten n
        for (int i = kand.Count - 1; i > 0; i--) { int j = rng.Int(0, i + 1); (kand[i], kand[j]) = (kand[j], kand[i]); }
        int n = Math.Max(1, (int)MathF.Ceiling(kand.Count * (stufe == 1 ? 0.04f : 0.10f)));
        int einschlaege = 0;
        for (int k = 0; k < n && k < kand.Count; k++)
        {
            var (id, aussen, halb) = kand[k];
            var p = Pieces[id];
            if (!p.Alive) continue;
            var la = Vector3.Up.Cross(aussen).Normalized();
            var ort = p.C + aussen * halb + la * rng.Range(-0.3f, 0.3f) + Vector3.Up * rng.Range(-0.3f, 0.3f);
            var dir = (-aussen + la * rng.Range(-0.25f, 0.25f) + Vector3.Up * rng.Range(-0.15f, 0.1f)).Normalized();
            int s0 = rng.Int(1, int.MaxValue);
            if (stufe >= 2 && k % 40 == 0) { EinschlagSofort(World.Einschlag.Dynamit(ort, dir, s0)); einschlaege++; continue; }
            int schlaege = stufe == 1 ? rng.Int(2, 5) : rng.Int(3, 7);
            for (int h = 0; h < schlaege; h++)
            {
                var o = ort + la * rng.Range(-0.06f, 0.06f) + Vector3.Up * rng.Range(-0.06f, 0.06f);
                EinschlagSofort(stufe == 1 ? World.Einschlag.Zombie(o, dir, s0 + h) : World.Einschlag.Vorschlaghammer(o, dir, s0 + h));
                einschlaege++;
            }
        }
        return einschlaege;
    }

    /// <summary>Freie Außenseite eines Wandteils (waagrecht, dort steht kein anderes Teil): Richtung und halbe Dicke; halb 0 = keine.</summary>
    private (Vector3 n, float halb) AussenSeite(Piece p, Vector3 mitte)
    {
        Span<Vector3> dirs = stackalloc Vector3[4];
        Span<float> halbe = stackalloc float[4];
        if (p.Kind == PieceKind.Box)
        {
            // Kasten: nur die beiden großen Seiten (dünne Achse waagrecht)
            var r = p.Rot;
            bool xDuenn = p.S.X < p.S.Z;
            var ax = (xDuenn ? r.Column0 : r.Column2); ax.Y = 0;
            if (ax.LengthSquared() < 0.5f || MathF.Min(p.S.X, p.S.Z) > 1.2f || p.S.Y < 0.5f) return (Vector3.Zero, 0);
            ax = ax.Normalized();
            float hd = (xDuenn ? p.S.X : p.S.Z) * 0.5f;
            dirs[0] = ax; dirs[1] = -ax; halbe[0] = halbe[1] = hd;
            return Frei(p, dirs[..2], halbe[..2], mitte);
        }
        dirs[0] = Vector3.Right; dirs[1] = Vector3.Left; dirs[2] = Vector3.Back; dirs[3] = Vector3.Forward;
        halbe.Fill(0.5f);
        return Frei(p, dirs, halbe, mitte);
    }

    private (Vector3 n, float halb) Frei(Piece p, ReadOnlySpan<Vector3> dirs, ReadOnlySpan<float> halbe, Vector3 mitte)
    {
        // nur Seiten, die von der Mitte des Baus weg zeigen (außen; innen frei ist der Raum)
        var weg = p.C - mitte; weg.Y = 0;
        if (weg.LengthSquared() > 0.01f) weg = weg.Normalized();
        for (int k = 0; k < dirs.Length * 2; k++)
        {
            // erster Durchgang: nur Seiten weg von der Mitte; zweiter (gerade Einzelwand, Teil in der Mitte): jede freie Seite
            bool streng = k < dirs.Length;
            int d = k % dirs.Length;
            if (streng && dirs[d].Dot(weg) <= 0.3f) continue;
            if (!streng && dirs[d].Dot(weg) < -0.3f) continue;
            var q = p.C + dirs[d] * (halbe[d] + 0.3f);
            bool belegt = false;
            foreach (var o in Pieces)
            {
                if (o == p || !o.Alive || o.Detail || o.Kind == PieceKind.Rubble) continue;
                var (mn, mx) = Bounds(o);
                if (q.X > mn.X && q.Y > mn.Y && q.Z > mn.Z && q.X < mx.X && q.Y < mx.Y && q.Z < mx.Z) { belegt = true; break; }
            }
            if (!belegt) return (dirs[d], halbe[d]);
        }
        return (Vector3.Zero, 0);
    }

    /// <summary>Wandbruch-Zustand eines Baus löschen (vor dem Wiederholen eines Spielstands: Verfall aus der Erzeugung steht dort mit drin).</summary>
    public void WandBruchZuruecksetzen()
    {
        _bruchTask?.Wait(); _bruchTask = null; _einschlagWarte.Clear();
        Einschlaege.Clear(); Haufen.Clear(); SchuttLiegt.Clear();
        foreach (var p in Pieces)
            if (p.Loecher != null) { p.Loecher = null; p.LochCache = null; Touch(p.Id); }
    }

    /// <summary>Haufen anlegen oder mit einem an derselben Stelle zusammenwachsen lassen.</summary>
    public void HaufenAdd(in SchuttHaufen h)
    {
        for (int i = 0; i < Haufen.Count; i++)
            if (Haufen[i].Gleich(h)) { Haufen[i] = Haufen[i].Mit(h); return; }
        Haufen.Add(h);
    }

    // ------------------------------------------------------------------ Netz und Kollision

    /// <summary>Netz eines Teils mit Löchern (Netz-Task): Krater aller Einschläge ins Bruchfeld, Vernetzung wie die Schadensstufen.</summary>
    internal static void LochNetz(MeshBuilder b, int before, Piece p, Fracture.Field f, IReadOnlyList<Piece> pieces, Color col, MeshBuilder fern = null)
    {
        var loecher = p.Loecher;
        var colEin = col;   // Schlüssel des Zwischenspeichers (col.A wird unten überschrieben)
        f.Held = HeldSides(p, pieces);
        f.EigeneFugen = true;
        var kind = p.Block >= 0 ? Fracture.BreakOf((BMat)p.Block) : Fracture.BreakOf(p.Mat);
        foreach (var l in loecher) l.In(f);
        // Bruchtiefe ab der Wandfläche (vorn oder hinten), nicht ab der Blockgrenze: keine hellen Randlinien an inneren Blockgrenzen
        // Nachbarn einmal je Teil sammeln (Hülle + 5 cm), nicht je Punkt über alle Teile des Baus
        var (pmn, pmx) = Bounds(p);
        var nachbarn = new List<(Vector3 mn, Vector3 mx)>();
        ulong sig = 1469598103934665603UL ^ f.Held;
        foreach (var o in pieces)
        {
            if (o == p || !o.Alive || o.Mat == Mat.Glass) continue;
            var (omn, omx) = Bounds(o);
            if (omn.X > pmx.X + 0.05f || omn.Y > pmx.Y + 0.05f || omn.Z > pmx.Z + 0.05f || omx.X < pmn.X - 0.05f || omx.Y < pmn.Y - 0.05f || omx.Z < pmn.Z - 0.05f) continue;
            nachbarn.Add((omn, omx));
            sig = (sig ^ (ulong)o.Id) * 1099511628211UL;
        }
        // Netz-Zwischenspeicher: jeder Treffer baut die ganze 96-m-Gruppe neu; ohne ihn rechnet jeder Lochblock der Gruppe sein Netz
        // (~0,1 s) bei jedem Treffer erneut. Gleich bleibt es, solange Lochliste (neue Liste je Einschlag), Nachbarn, Halt und Farbe gleich sind.
        var alt = p.LochCache;
        if (alt != null && ReferenceEquals(alt.Loecher, loecher) && alt.Sig == sig && alt.Col == colEin)
        {
            b.V.RemoveRange(before, b.V.Count - before); b.N.RemoveRange(before, b.N.Count - before); b.C.RemoveRange(before, b.C.Count - before);
            b.U2Holen();
            if (b.U2.Count > before) b.U2.RemoveRange(before, b.U2.Count - before);
            while (b.U2.Count < before) b.U2.Add(Vector2.Zero);
            b.V.AddRange(alt.V); b.N.AddRange(alt.N); b.C.AddRange(alt.C); b.U2.AddRange(alt.U2);
            if (fern != null && alt.FV != null)
            {
                fern.U2Holen();
                while (fern.U2.Count < fern.V.Count) fern.U2.Add(Vector2.Zero);
                fern.V.AddRange(alt.FV); fern.N.AddRange(alt.FN); fern.C.AddRange(alt.FC); fern.U2.AddRange(alt.FU2);
            }
            System.Threading.Interlocked.Increment(ref LochCacheTreffer);
            return;
        }
        int fs = fern?.Count ?? 0;
        f.Fern = fern;
        f.Innen = q =>
        {
            foreach (var (omn, omx) in nachbarn)
                if (q.X > omn.X && q.Y > omn.Y && q.Z > omn.Z && q.X < omx.X && q.Y < omx.Y && q.Z < omx.Z) return true;
            return false;
        };
        f.UntenOffen = q => f.Innen(q) && f.CraterSdf(q) < 0;
        f.BruchTiefe = q =>
        {
            float t = float.MaxValue;
            foreach (var l in loecher) { float z = l.R.Tiefe(q); t = MathF.Min(t, MathF.Min(z, l.R.Dicke - z)); }
            // Shader dunkelt mit UV2.y ab (1 = ganz dunkel): tiefe Trichter sonst schwarz, Verschattung macht die Umgebungsverdeckung
            return MathF.Min(0.45f, 0.6f * MathF.Max(0f, MathF.Min(t, -f.ShapeSdf(q) + 0.5f)));
        };
        // Gitter fein genug für einzelne Steine (Reihe 8,3 cm) bzw. Bretter
        f.MinFeature = MathF.Min(f.MinFeature, kind == Fracture.Break.Ziegel ? 0.13f : 0.16f);
        // dünne Platten (Holz-Wandset 4 cm): Gitter ≤ Dicke/0,9, sonst rasten Vorder- und Rückseite auf dieselbe Ebene, die Volumensicherung
        // nimmt das Einrasten zurück und die Ränder bleiben 1,5–3 cm eingezogen (Spalt zwischen den Blockreihen).
        if (p.Kind == PieceKind.Box && f.Dents.Count > 0)
        {
            // gebogenes Blech ragt aus der Blockhülle: Gitter entlang der dünnen Achse um die Beulentiefe erweitern
            float tief = 0; foreach (var d in f.Dents) tief = MathF.Max(tief, d.a);
            var ach = p.S.X <= p.S.Y && p.S.X <= p.S.Z ? p.Rot.Column0 : p.S.Y <= p.S.Z ? p.Rot.Column1 : p.Rot.Column2;
            var ext = ach.Abs() * tief * 1.2f; f.Min -= ext; f.Max += ext;
        }
        if (p.Kind == PieceKind.Box) f.MinFeature = MathF.Min(f.MinFeature, 2.5f * MathF.Min(p.S.X, MathF.Min(p.S.Y, p.S.Z)));
        // Der Schaden IST das Loch: keine Schadensstufe des Shaders (Kantenabplatzer an jeder Blockgrenze → Rillen im Raster)
        col.A = 1f;
        int end = Fracture.Carve(b, before, f, col, kind);
        int fEnd = fern?.Count ?? 0;
        if (fern != null) Kopiere(b, end, fern);   // Bewehrung, Splitter: auch in der Ferne
        // Kollision aus dem Fern-Netz (≤ 1,5 cm von der Sicht, 24–66 % der Dreiecke): Form-Aufbau auf dem Hauptfaden und Jolt-Abfragen billiger
        Vector3[] kol;
        if (fern != null && fEnd > fs) { kol = Bleibend<Vector3>(fEnd - fs); fern.V.CopyTo(fs, kol, 0, kol.Length); }
        else { kol = Bleibend<Vector3>(end - before); b.V.CopyTo(before, kol, 0, kol.Length); }
        p.BruchKollision = kol;
        p.KollisionNeu = true;
        // gelockerte Randsteine (nur Sicht; Mitte in diesem Teil, sonst baut sie der Nachbar). Oberfläche = Wandtextur (UV2 0).
        foreach (var l in loecher)
            foreach (var (c, g, rot) in l.Lose)
            {
                if (c.X < f.Min.X || c.Y < f.Min.Y || c.Z < f.Min.Z || c.X >= f.Max.X || c.Y >= f.Max.Y || c.Z >= f.Max.Z) continue;
                int v0 = b.V.Count;
                b.Box(c, g, col, rot);
                // als Bruchstück schattieren (UV2.x = 1, kaum Tiefe): Steinfarbe mit Lagerfuge, kein verschobenes Wandmuster
                b.U2Holen();
                while (b.U2.Count < v0) b.U2.Add(Vector2.Zero);
                for (int i = v0; i < b.V.Count; i++) b.U2.Add(new Vector2(1f, 0.02f));
                if (fern != null) Kopiere(b, v0, fern);
            }
        // Treppenrisse: dunkle Linien 0,8 mm vor der Fläche, nur wo die Wand dort noch steht
        var riss = new Color(col.R * 0.22f, col.G * 0.19f, col.B * 0.17f, 1f);
        foreach (var l in loecher)
            foreach (var (ra, rb, w) in l.Risse)
            {
                var mid = (ra + rb) * 0.5f;
                if (mid.X < f.Min.X || mid.Y < f.Min.Y || mid.Z < f.Min.Z - 0.01f || mid.X >= f.Max.X || mid.Y >= f.Max.Y || mid.Z > f.Max.Z + 0.01f) continue;
                bool steht = f.ShapeSdf(mid - l.R.N * 0.01f) < 0;
                foreach (var ol in loecher) if (ol.Weg(mid - l.R.N * 0.01f)) { steht = false; break; }
                if (!steht) continue;
                var quer = (rb - ra).Cross(l.R.N).Normalized() * (w * 0.5f);
                var off = l.R.N * 0.0008f;
                Vector3 p0 = ra - quer + off, p1 = rb - quer + off, p2 = rb + quer + off, p3 = ra + quer + off;
                if ((p2 - p0).Cross(p1 - p0).Dot(l.R.N) < 0) (p1, p3) = (p3, p1);
                b.Quad(p0, p1, p2, p3, riss, false);
            }
        if (b.U2 != null) while (b.U2.Count < b.V.Count) b.U2.Add(Vector2.Zero);
        int n = b.V.Count - before, fn = fern != null ? fern.Count - fs : 0;
        if (fern != null) { fern.U2Holen(); while (fern.U2.Count < fern.V.Count) fern.U2.Add(Vector2.Zero); }
        p.LochCache = new LochNetzSpeicher(loecher, sig, colEin, Stueck(b.V, before, n), Stueck(b.N, before, n),
            Stueck(b.C, before, n), b.U2 != null ? Stueck(b.U2, before, n) : Leer2(n),
            fern != null ? Stueck(fern.V, fs, fn) : null, fern != null ? Stueck(fern.N, fs, fn) : null, fern != null ? Stueck(fern.C, fs, fn) : null, fern != null ? Stueck(fern.U2, fs, fn) : null);
            }

    /// <summary>Ausschnitt einer Liste als Feld, eine Kopie (GetRange + ToArray waren zwei).</summary>
    /// Bleibende Daten (Zwischenspeicher, Kollision) liegen im Pinned Object Heap: die Speicherbereinigung kopiert sie nie um
    /// (vorher wanderten MB je Rakete durch Gen0/Gen1, Leistungsprüfer 18.12.: Gen1-Pausen 42–57 ms).
    private static T[] Stueck<T>(List<T> l, int von, int n) { var a = Bleibend<T>(n); System.Runtime.InteropServices.CollectionsMarshal.AsSpan(l).Slice(von, n).CopyTo(a); return a; }
    private static Vector2[] Leer2(int n) { var a = Bleibend<Vector2>(n); Array.Clear(a); return a; }
    private static T[] Bleibend<T>(int n) => n == 0 ? Array.Empty<T>() : GC.AllocateUninitializedArray<T>(n, pinned: true);
    /// <summary>Punkte ab <paramref name="von"/> (mit UV2) in einen zweiten Baukasten anhängen.</summary>
    internal static void Kopiere(MeshBuilder a, int von, MeshBuilder ziel)
    {
        ziel.U2Holen();
        while (ziel.U2.Count < ziel.V.Count) ziel.U2.Add(Vector2.Zero);
        for (int i = von; i < a.V.Count; i++)
        {
            ziel.V.Add(a.V[i]); ziel.N.Add(a.N[i]); ziel.C.Add(a.C[i]);
            ziel.U2.Add(a.U2 != null && i < a.U2.Count ? a.U2[i] : Vector2.Zero);
        }
    }

    /// <summary>Zähler für Tests: Lochnetze aus dem Zwischenspeicher.</summary>
    internal static int LochCacheTreffer;

    /// <summary>Hauptfaden nach Upload: Teile mit neuem Lochnetz bekommen eine eigene Kollision nach Lochform (Schüsse und Spieler gehen durch
    /// das Loch, Master v19 04d „Kollision nach Form“) und verlassen den Sammel-Abschnitt.</summary>
    /// <param name="budgetMs">Zeitbudget (≤ 0 = alle); mindestens ein Teil. Rückgabe: es bleiben Teile für das nächste Bild.</param>
    private bool LochKollision(double budgetMs = 0)
    {
        if (Body == null) return false;
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        bool rest = false, eins = false;
        foreach (var p in Pieces)
        {
            if (!p.KollisionNeu) continue;
            if (eins && budgetMs > 0 && System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds >= budgetMs) { rest = true; break; }
            eins = true;
            p.KollisionNeu = false;
            if (!p.Alive || !p.Collide) continue;
            var faces = p.BruchKollision;
            if (p.Kind == PieceKind.Shaped && _chunks.TryGetValue(ChunkKey(p), out var ch) && ch.Pieces.Remove(p.Id)) _chunkDirty.Add(ChunkKey(p));
            // Kasten-Form am großen Körper (Kastenteile) weg, die Lochform bekommt einen eigenen kleinen Körper
            if (p.ShapeOwner != Piece.NoShape) { Body.RemoveShapeOwner(p.ShapeOwner); _ownerPiece.Remove(p.ShapeOwner); p.ShapeOwner = Piece.NoShape; }
            if (faces != null && faces.Length >= 3)
            {
                var shape = new ConcavePolygonShape3D { BackfaceCollision = true };
                shape.SetFaces(faces);
                if (p.LochKoerper == null)
                {
                    p.LochKoerper = TeilKoerper("Loch");
                    p.LochKoerper.SetMeta("piece", p.Id);
                    p.LochKoerper.AddChild(new CollisionShape3D { Shape = shape });
                }
                else ((CollisionShape3D)p.LochKoerper.GetChild(0)).Shape = shape;
            }
            else if (p.LochKoerper != null) { p.LochKoerper.QueueFree(); p.LochKoerper = null; }
        }
        FlushChunks();
        return rest;
    }

    // ------------------------------------------------------------------ Berechnung (rein, Hintergrund)

    private static Fracture.Break KindOf(Piece p) => p.Block >= 0 ? Fracture.BreakOf((BMat)p.Block) : Fracture.BreakOf(p.Mat);

    private static bool Zerstoerbar(Piece p) => p.Alive && !p.Indestructible && p.Kind != PieceKind.Rubble && p.Kind != PieceKind.Gable && p.Mat != Mat.Glass
        && (p.Kind == PieceKind.Box || p.Kind == PieceKind.Shaped && Blocks.CraterOk(p.ShapeId));

    private static Fracture.Field FeldVon(Piece p) => p.Kind == PieceKind.Shaped ? Fracture.ForShape(p.ShapeId, p.CellOrigin, p.Rot4) : Fracture.ForBox(p.C, p.S, p.Rot);

    /// <summary>Getroffenes Teil: Hülle enthält den Punkt kurz hinter der Fläche (2 cm Toleranz); sonst der nächste Teil entlang der Richtung bis 0,3 m.</summary>
    public static int TrefferTeil(in Einschlag e, IReadOnlyList<Piece> pieces)
    {
        int best = -1; float bestD = float.MaxValue;
        for (float s = -0.02f; s <= 0.3f && best < 0; s += 0.02f)
        {
            var q = e.Punkt + e.Richtung * (s + 0.01f);
            foreach (var p in pieces)
            {
                if (!Zerstoerbar(p)) continue;
                var (mn, mx) = Bounds(p);
                if (q.X < mn.X - 0.02f || q.Y < mn.Y - 0.02f || q.Z < mn.Z - 0.02f || q.X > mx.X + 0.02f || q.Y > mx.Y + 0.02f || q.Z > mx.Z + 0.02f) continue;
                if (p.Kind == PieceKind.Shaped && FeldVon(p).ShapeSdf(q) > 0.03f) continue;
                float d = (q - (mn + mx) * 0.5f).LengthSquared();
                if (d < bestD) { bestD = d; best = p.Id; }
            }
        }
        return best;
    }

    public static BruchErgebnis Berechne(in Einschlag e, IReadOnlyList<Einschlag> frueher, IReadOnlyList<Piece> pieces)
    {
        var sw = Stopwatch.StartNew();
        var r = new BruchErgebnis { E = e };
        int hit = TrefferTeil(e, pieces);
        if (hit < 0) { r.Millisekunden = (float)sw.Elapsed.TotalMilliseconds; return r; }
        r.Treffer = hit;
        var hp = pieces[hit];
        var (hmn, hmx) = Bounds(hp);
        var rahmen = WandBruch.RahmenFuer(e, hmn, hmx);
        r.Normale = rahmen.N;
        var hitKind = KindOf(hp);
        r.Wirksam = WandBruch.Wirksam(e, frueher, frueher.Count, hitKind);
        // Löcher je Baustoff (gleicher Umriss/Seed): ein Loch über Ziegel- und Betonblöcke passt an der Blockgrenze zusammen
        var loecher = new Dictionary<Fracture.Break, WandBruch.Loch>();
        var ee = e;
        WandBruch.Loch LochFuer(Fracture.Break k)
        {
            if (!loecher.TryGetValue(k, out var l)) loecher[k] = l = WandBruch.Erzeuge(ee, WandBruch.Wirksam(ee, frueher, frueher.Count, k), rahmen, k);
            return l;
        }
        var main = LochFuer(hitKind);
        r.Durch = main.Durch;
        float reach = MathF.Max(main.RadiusVorn, main.RadiusHinten) * 1.6f + 0.3f + (main.Risse.Count > 0 ? 0.7f : 0f);   // Treppenrisse laufen bis ~0,7 m über den Rand
        var rng = new Core.Rng((ulong)(uint)e.Seed * 0x9E3779B97F4A7C15UL + 17);
        var weg = new List<Vector3>();   // neu herausgenommene Stichproben (Schutt)
        var wegVol = new List<float>();
        var wegKind = new List<(Fracture.Break k, int block, Piece p)>();
        foreach (var p in pieces)
        {
            if (!Zerstoerbar(p)) continue;
            var (mn, mx) = Bounds(p);
            // grob: Kugel um den Treffer, Tiefe bis zur Wandrückseite
            var c = (mn + mx) * 0.5f;
            if ((c - rahmen.Treffer).Length() > reach + (mx - mn).Length() * 0.5f + rahmen.Dicke) continue;
            var k = KindOf(p);
            var l = LochFuer(k);
            if (!l.Beruehrt(mn, mx))
            {
                // nur Risse auf diesem Teil: Netz neu (Rissstriche), nichts weg
                if (l.RissIn(mn, mx)) r.Zuweisung.Add((p.Id, l));
                continue;
            }
            // Volumen: Stichproben nur im Bereich der Löcher (fein, ≥ 2 cm), Anteil bezogen auf das Formvolumen
            var f = FeldVon(p);
            f.Prepare();
            var lmn = l.Min; var lmx = l.Max;
            if (p.Loecher != null) foreach (var ol in p.Loecher) { lmn = lmn.Min(ol.Min); lmx = lmx.Max(ol.Max); }
            var smn = mn.Max(lmn); var smx = mx.Min(lmx);
            if (smn.X >= smx.X || smn.Y >= smx.Y || smn.Z >= smx.Z) { smn = mn; smx = mx; }
            var size = smx - smn;
            int nx = Math.Clamp((int)MathF.Ceiling(size.X / 0.025f), 2, 20), ny = Math.Clamp((int)MathF.Ceiling(size.Y / 0.025f), 2, 20), nz = Math.Clamp((int)MathF.Ceiling(size.Z / 0.025f), 2, 20);   // ≤ 8000 Stichproben je Teil (Blechwürfel 28³: 0,5 s)
            float cell = size.X * size.Y * size.Z / (nx * ny * nz);
            float formVol = p.Kind == PieceKind.Shaped ? Blocks.Volume(p.ShapeId) : p.S.X * p.S.Y * p.S.Z;
            int gone = 0, goneNew = 0, inside = 0;
            var newPts = new List<Vector3>();
            for (int z = 0; z < nz; z++) for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++)
            {
                var q = smn + new Vector3((x + 0.5f) / nx * size.X, (y + 0.5f) / ny * size.Y, (z + 0.5f) / nz * size.Z);
                if (f.ShapeSdf(q) >= 0) continue;
                inside++;
                bool vorher = false;
                if (p.Loecher != null) foreach (var ol in p.Loecher) if (ol.Weg(q)) { vorher = true; break; }
                bool jetzt = l.Weg(q);
                if (vorher || jetzt) gone++;
                if (jetzt && !vorher) { goneNew++; newPts.Add(q); }
            }
            if (inside == 0) continue;
            if (l.KraterAnzahl > 0 && goneNew == 0 && l.Dellen.Count == 0)
            {
                // Krater berührt nur die Hülle, nimmt aber nichts weg (zu klein für das Stichprobenraster): trotzdem einsetzen, wenn ein Krater die Form schneidet
                bool schneidet = false;
                foreach (var kr in l.Krater) { var kc = (kr.BMin + kr.BMax) * 0.5f; if (f.ShapeSdf(kc) < 0) { schneidet = true; break; } }
                if (!schneidet) continue;
            }
            r.Zuweisung.Add((p.Id, l));
            float rest = Math.Clamp(1f - gone * cell / MathF.Max(1e-4f, formVol), 0f, 1f);
            r.Volumen.Add((p.Id, goneNew * cell / MathF.Max(1e-4f, formVol), rest));
            if (rest < RestMin) r.Weg.Add(p.Id);
            foreach (var q in newPts) { weg.Add(q); wegVol.Add(cell); wegKind.Add((k, p.Block, p)); }
        }
        // ---- Schutt (Lord 21:59): Menge nach herausgenommenem Volumen, Seite nach Durchbruch-Regel
        float vol = 0; foreach (var v in wegVol) vol += v;
        r.SchuttVolumen = vol;
        if (weg.Count > 0)
        {
            int teile = Math.Clamp((int)MathF.Round(vol / 0.0035f), 1, SchuttMax);
            for (int i = 0; i < teile; i++)
            {
                int si = (int)(rng.NextU() % (ulong)weg.Count);
                var q = weg[si];
                var (k, block, p) = wegKind[si];
                // durchgehend offen an dieser Stelle? (alle Löcher dieses Einschlags und früher, entlang N durch die ganze Wand)
                bool offen = true;
                for (float z = 0.04f; z < rahmen.Dicke - 0.02f && offen; z += 0.08f)
                {
                    var qq = q + rahmen.N * (rahmen.Flaeche - rahmen.N.Dot(q) - z);
                    bool w = false;
                    foreach (var l in loecher.Values) if (l.Weg(qq)) { w = true; break; }
                    if (!w && p.Loecher != null) foreach (var ol in p.Loecher) if (ol.Weg(qq)) { w = true; break; }
                    offen = w;
                }
                float u = (rng.NextU() & 0xFFFF) / 65535f;
                bool hinten = offen && (e.Art switch { EinschlagArt.Explosion => u < 0.75f, EinschlagArt.Projektil => u < 0.7f, _ => u < 0.5f });
                var side = hinten ? -rahmen.N : rahmen.N;
                var g = Groesse(k, rng);
                float tiefe = hinten ? rahmen.Dicke + 0.02f + g.Z * 0.5f : -0.02f - g.Z * 0.5f;
                var pos = q + rahmen.N * (rahmen.Flaeche - rahmen.N.Dot(q) - tiefe);
                float R() => (rng.NextU() & 0xFFFF) / 65535f;
                var tang = (rahmen.U * (R() - 0.5f) + rahmen.V * (R() - 0.3f)) * 2f;
                Vector3 v = e.Art switch
                {
                    EinschlagArt.Explosion => side * (2.5f + 5f * R()) * MathF.Sqrt(e.Energie / 40f) + tang * (1f + 2f * R()),
                    EinschlagArt.Projektil => side * (0.8f + 2f * R()) + tang * 0.5f,
                    _ => side * (0.3f + 0.9f * R()) + tang * 0.3f,
                };
                var rot = new Basis(new Vector3(R() - 0.5f, R() - 0.5f, R() - 0.5f).Normalized(), R() * MathF.Tau);
                // Steine/Bretter liegen in Wandrichtung
                r.Schutt.Add(new SchuttTeil(pos, g, v, rot, k, block, !hinten));
            }
        }
        // ---- Haufen am Wandfuß: Anteil je Seite wie die Stücke, Auflockerung 1,4, davon 35 % im Haufen (Rest = Einzelstücke, Staub, weit Geschleudertes)
        if (vol > 0 && r.Schutt.Count > 0 && MathF.Abs(rahmen.N.Y) < 0.5f)
        {
            int vorn = 0; foreach (var t in r.Schutt) if (t.Vorn) vorn++;
            var nh = new Vector3(rahmen.N.X, 0, rahmen.N.Z).Normalized();
            var la = Vector3.Up.Cross(nh).Normalized();
            float mitte = 0; foreach (var q in weg) mitte += q.Dot(la); mitte /= weg.Count;
            var basis = rahmen.Treffer - la * rahmen.Treffer.Dot(la) + la * mitte;
            for (int seite = 0; seite < 2; seite++)
            {
                float anteil = seite == 0 ? vorn / (float)r.Schutt.Count : 1f - vorn / (float)r.Schutt.Count;
                // Holz: Bretter brechen zu Spänen/Splittern und verteilen sich; der Haufen ist flacher und kleiner (Rest = Einzelstücke)
                float hv = vol * 1.4f * (hitKind == Fracture.Break.Holz ? 0.12f : hitKind == Fracture.Break.Metall ? 0.12f : 0.35f) * anteil;   // Holz: kaum Feinanteil, Bretter liegen einzeln
                if (hv < 0.0015f) continue;
                var aussen = seite == 0 ? nh : -nh;
                // Wandfläche: vorn N·x = Flaeche, hinten Flaeche − Dicke
                float ebene = seite == 0 ? rahmen.Flaeche : rahmen.Flaeche - rahmen.Dicke;
                var fuss = basis + rahmen.N * (ebene - rahmen.N.Dot(basis));
                fuss.Y = hp.FloorY;
                // Explosion wirft das Material auf der Abseite weit: flacher Haufen, etwas von der Wand weg
                // Höhe/Weite 0,5 an der Wand (~27°, Schüttwinkel loser Ziegel/Betonbrocken 30–40°, der Fuß läuft flach aus)
                bool weit = e.Art == EinschlagArt.Explosion && seite == 1;
                if (!weit) { r.Haufen.Add(new SchuttHaufen(fuss, aussen, hv, hitKind == Fracture.Break.Holz ? 0.15f : 0.5f, hitKind, hp.Block, e.Seed * 31 + seite, seite == 0)); continue; }
                // Abseite nach Explosion: Material fliegt weit → ein flacher Hauptkegel an der Wand und 2–3 verstreute Ausläufer
                int n = 3 + (int)(rng.NextU() % 2);
                for (int i = 0; i < n; i++)
                {
                    float R() => (rng.NextU() & 0xFFFF) / 65535f;
                    float anteilI = i == 0 ? 0.45f : 0.55f / (n - 1);
                    var f = fuss + aussen * (i == 0 ? 0.1f : 0.6f + 1.8f * R() * MathF.Sqrt(e.Energie / 40f)) + la * ((R() - 0.5f) * (i == 0 ? 0.2f : 1.6f));
                    r.Haufen.Add(new SchuttHaufen(f, aussen, hv * anteilI, (i == 0 ? 0.42f : 0.25f) * (hitKind == Fracture.Break.Holz ? 0.5f : 1f), hitKind, hp.Block, e.Seed * 31 + seite + i * 7, false, frei: i > 0));
                }
            }
        }
        r.Millisekunden = (float)sw.Elapsed.TotalMilliseconds;
        return r;
    }

    /// <summary>Größe eines Schuttstücks je Baustoff: Ziegel ganze/halbe Steine und Brocken, Beton kantige Brocken, Holz Brettstücke, Blech Fetzen.</summary>
    internal static Vector3 Groesse(Fracture.Break k, Core.Rng rng)
    {
        float R() => (rng.NextU() & 0xFFFF) / 65535f;
        switch (k)
        {
            case Fracture.Break.Ziegel:
            {
                float t = R();
                float h = WandBruch.Steine.ReiheH - 0.01f;
                if (t < 0.4f) return new Vector3(0.24f, h, 0.115f);                       // ganzer Stein
                if (t < 0.75f) return new Vector3(0.09f + 0.08f * R(), h, 0.115f);         // halber Stein
                return new Vector3(0.04f + 0.05f * R(), 0.03f + 0.04f * R(), 0.04f + 0.05f * R());   // Brocken
            }
            case Fracture.Break.Holz: return new Vector3(Fracture.Board - 0.01f, 0.12f + 0.4f * R(), 0.025f + 0.02f * R());
            case Fracture.Break.Metall: return new Vector3(0.06f + 0.12f * R(), 0.06f + 0.1f * R(), 0.004f);
            default: return new Vector3(0.05f + 0.15f * R(), 0.04f + 0.1f * R(), 0.05f + 0.12f * R());
        }
    }
}
