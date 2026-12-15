using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.Vehicles;

/// <summary>
/// Spurrillen und Schlamm (Lord 15.12. PFLICHT: „das sich das Terrain ändern beim durchfahren, ala snowrunner, das man sich auch vllt mit einem
/// Fahrzeug festfahren kann“; Plan Fahrzeugphysik Schritt 5; Master v19 Kap. 11b). Gekachelte Tiefenkarte (12,5 cm je Zelle, 32-m-Kacheln,
/// nur dort angelegt, wo gefahren wird). Räder drücken je nach Last, Bodenweichheit und Nässe ein; durchdrehende Räder graben.
/// Die Physik liest die Tiefe: Rad sinkt ein, Rollwiderstand steigt, Haftung sinkt; tiefer als die Bodenfreiheit = aufgesessen (festgefahren).
/// Die Kollisionsform des Geländes bleibt unverändert (Leistung, Plan). Sichtbar über ein Abziehbild je Kachel (<see cref="SpurBild"/>).
/// </summary>
public sealed class SpurKarte
{
    public const float Zelle = 0.125f;
    public const int N = 256;                       // Zellen je Kachelkante → 32 m
    public const float KachelM = Zelle * N;
    /// <summary>Größte Spurtiefe (m); eine Zelle speichert Millimeter als Byte.</summary>
    public const float MaxTiefe = 0.255f;

    public sealed class Kachel
    {
        public int KX, KZ;
        public readonly byte[] Tiefe = new byte[N * N];
        public bool Geaendert;
        public float Bis;                             // Zeitpunkt der letzten Bildaktualisierung (Drosselung)
        public Kachel(int kx, int kz) { KX = kx; KZ = kz; }
    }

    /// <summary>Höchstzahl gleichzeitiger Kacheln (je 64 KB). Alle werden beim Anlegen der Karte vorab belegt (Kachel-Vorrat),
    /// damit beim Fahren keine Speicherbelegung entsteht (Prüfregel R, 0 B je Bild). Ist der Vorrat leer, wird die vom neuen Ort
    /// am weitesten entfernte Kachel geleert und wiederverwendet (alte Spuren weit weg verschwinden).</summary>
    public const int MaxKacheln = 48;
    private readonly Dictionary<long, Kachel> _kacheln = new(MaxKacheln * 2);
    private readonly Stack<Kachel> _vorrat = new(MaxKacheln);
    public SpurKarte() { for (int i = 0; i < MaxKacheln; i++) _vorrat.Push(new Kachel(0, 0)); }
    public IEnumerable<Kachel> Kacheln => _kacheln.Values;
    public int Anzahl => _kacheln.Count;
    /// <summary>Zählt jede Änderung (Bild liest nur neu, wenn sie sich ändert).</summary>
    public int Version;
    /// <summary>Kachel an Kachelkoordinaten oder null (ohne Anlegen).</summary>
    public Kachel KachelBei(int kx, int kz) => Hole(kx, kz, false);
    /// <summary>Neue Kachel angelegt (für das Abziehbild).</summary>
    public Action<Kachel> Neu;

    private static long Key(int kx, int kz) => ((long)kx << 32) ^ (uint)kz;
    private static int Kx(float x) => (int)MathF.Floor(x / KachelM);

    private Kachel Hole(int kx, int kz, bool anlegen)
    {
        long k = Key(kx, kz);
        if (_kacheln.TryGetValue(k, out var t) || !anlegen) return t;
        if (_vorrat.Count > 0) t = _vorrat.Pop();
        else
        {
            // weiteste Kachel wiederverwenden (ohne LINQ, keine Belegung)
            Kachel weit = null; long wk = 0; long best = -1;
            foreach (var kv in _kacheln)
            {
                long dx = kv.Value.KX - kx, dz = kv.Value.KZ - kz, d = dx * dx + dz * dz;
                if (d > best) { best = d; weit = kv.Value; wk = kv.Key; }
            }
            _kacheln.Remove(wk);
            Array.Clear(weit.Tiefe);
            t = weit; Version++;
        }
        t.KX = kx; t.KZ = kz; t.Geaendert = false; t.Bis = 0f;
        _kacheln[k] = t; Neu?.Invoke(t); return t;
    }

    /// <summary>Spurtiefe (m) an der Stelle, bilinear.</summary>
    public float Tiefe(float x, float z)
    {
        float gx = x / Zelle - 0.5f, gz = z / Zelle - 0.5f;
        int x0 = (int)MathF.Floor(gx), z0 = (int)MathF.Floor(gz);
        float fx = gx - x0, fz = gz - z0;
        return Mathf.Lerp(Mathf.Lerp(Roh(x0, z0), Roh(x0 + 1, z0), fx), Mathf.Lerp(Roh(x0, z0 + 1), Roh(x0 + 1, z0 + 1), fx), fz);
    }

    private float Roh(int gx, int gz)
    {
        int kx = gx >= 0 ? gx / N : (gx + 1) / N - 1, kz = gz >= 0 ? gz / N : (gz + 1) / N - 1;
        var t = Hole(kx, kz, false);
        return t == null ? 0f : t.Tiefe[(gz - kz * N) * N + (gx - kx * N)] * 0.001f;
    }

    /// <summary>Rad drückt bei (x, z) mit Breite b (m) auf höchstens tiefe (m) ein; Rand wird zur Mitte hin tiefer (Rillenprofil). Nur vertiefen.</summary>
    public void Druecken(float x, float z, float breite, float tiefe)
    {
        tiefe = MathF.Min(tiefe, MaxTiefe);
        if (tiefe < 0.002f) return;
        float r = MathF.Max(breite * 0.5f, Zelle);   // mindestens eine Zelle Halbmesser, sonst trifft ein schmaler Reifen nur eine Zelle
        int gx0 = (int)MathF.Floor((x - r) / Zelle), gx1 = (int)MathF.Floor((x + r) / Zelle);
        int gz0 = (int)MathF.Floor((z - r) / Zelle), gz1 = (int)MathF.Floor((z + r) / Zelle);
        for (int gz = gz0; gz <= gz1; gz++)
            for (int gx = gx0; gx <= gx1; gx++)
            {
                float cx = (gx + 0.5f) * Zelle - x, cz = (gz + 0.5f) * Zelle - z;
                float d = MathF.Sqrt(cx * cx + cz * cz) / MathF.Max(r, Zelle);
                if (d > 1f) continue;
                float soll = tiefe * (1f - d * d * 0.6f);
                int kx = Math.DivRem(gx, N, out int ix); if (ix < 0) { ix += N; kx--; }
                int kz = Math.DivRem(gz, N, out int iz); if (iz < 0) { iz += N; kz--; }
                var t = Hole(kx, kz, true);
                int i = iz * N + ix;
                byte b = (byte)Math.Clamp((int)(soll * 1000f), 0, 255);
                if (b > t.Tiefe[i]) { t.Tiefe[i] = b; t.Geaendert = true; Version++; }
            }
    }

    /// <summary>Wie tief ein Rad bei dieser Belastung einsinkt (m): weicher, nasser Boden mehr; Last je Reifenbreite; Schlupf gräbt.
    /// weich 0 (Asphalt) … 1 (Erde/Wiese), naesse 0 … 1. Fester Boden (weich &lt; 0,15) bleibt unberührt.</summary>
    public static float Einsinken(float last, float breite, float weich, float naesse, float schlupf)
    {
        if (weich < 0.15f) return 0f;
        float boden = (weich - 0.15f) / 0.85f;
        float druck = last / MathF.Max(0.1f, breite) / 20000f;               // ~1 bei Pkw-Rad (3 kN auf 0,18 m)
        float t = boden * boden * (0.015f + 0.11f * naesse) * MathF.Min(2f, druck);
        return MathF.Min(MaxTiefe, t + schlupf * boden * (0.03f + 0.09f * naesse));
    }

    /// <summary>Wirkung der Spurtiefe auf ein Rad: Rollwiderstandsbeiwert (Anteil der Radlast) und Haftungsfaktor.
    /// Tiefer Schlamm bremst und rutscht, Fahrzeug kann stecken bleiben.</summary>
    public static (float roll, float haftung) Wirkung(float tiefe, float naesse)
    {
        float roll = tiefe * (0.8f + 0.8f * naesse);                          // 10 cm nass ≈ 0,16 Fz, 20 cm ≈ 0,32 Fz (abgestimmt 15.12.: 10 cm Schlamm noch fahrbar, Eingraben steckt fest)
        float haft = MathF.Max(0.35f, 1f - tiefe * (1.0f + 1.5f * naesse));
        return (roll, haft);
    }
}
