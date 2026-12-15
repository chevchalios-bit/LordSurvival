using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.Vehicles;

/// <summary>
/// Sichtbare Spurrillen (Plan Schritt 5): je Spur-Kachel ein Abziehbild (Decal, 32 × 32 m), Basisfarbe = nasse, dunkle Erde mit Deckkraft aus
/// der Tiefe, Normalen aus dem Tiefengefälle (Rillenkanten). Neu gezeichnet nur bei Änderung und höchstens 4× je Sekunde je Kachel
/// (Puffer vorab angelegt, Leistung). Die Geländeform selbst ändert sich nicht (siehe <see cref="SpurKarte"/>).
/// </summary>
public partial class SpurBild : Node3D
{
    private sealed class Teil { public SpurKarte.Kachel K; public Decal D; public Image Farbe, Normal; public ImageTexture TF, TN; }
    private readonly Dictionary<SpurKarte.Kachel, Teil> _teile = new();
    private readonly List<SpurKarte.Kachel> _neu = new();
    private byte[] _bf = new byte[SpurKarte.N * SpurKarte.N * 4], _bn = new byte[SpurKarte.N * SpurKarte.N * 4];
    public Func<float, float, float> Hoehe;
    public SpurKarte Karte { get; private set; }
    private float _zeit;

    public void Setze(SpurKarte k)
    {
        foreach (var t in _teile.Values) t.D.QueueFree();
        _teile.Clear(); _neu.Clear();
        Karte = k;
        if (k != null) k.Neu = kachel => _neu.Add(kachel);
    }

    public override void _Process(double delta)
    {
        _zeit += (float)delta;
        if (Karte == null) return;
        foreach (var k in _neu) Lege(k);
        _neu.Clear();
        int n = 0;
        foreach (var t in _teile.Values)
        {
            if (!t.K.Geaendert || _zeit < t.K.Bis) continue;
            Zeichne(t); t.K.Geaendert = false; t.K.Bis = _zeit + 0.25f;
            if (++n >= 2) break;   // höchstens 2 Kacheln je Bild
        }
    }

    private void Lege(SpurKarte.Kachel k)
    {
        float cx = (k.KX + 0.5f) * SpurKarte.KachelM, cz = (k.KZ + 0.5f) * SpurKarte.KachelM;
        float y = Hoehe?.Invoke(cx, cz) ?? 0f;
        var t = new Teil { K = k };
        t.Farbe = Image.CreateEmpty(SpurKarte.N, SpurKarte.N, false, Image.Format.Rgba8);
        t.Normal = Image.CreateEmpty(SpurKarte.N, SpurKarte.N, false, Image.Format.Rgba8);
        t.TF = ImageTexture.CreateFromImage(t.Farbe); t.TN = ImageTexture.CreateFromImage(t.Normal);
        t.D = new Decal
        {
            Name = $"Spur_{k.KX}_{k.KZ}", Size = new Vector3(SpurKarte.KachelM, 16f, SpurKarte.KachelM),
            TextureAlbedo = t.TF, TextureNormal = t.TN, NormalFade = 0.5f, UpperFade = 0.1f, LowerFade = 0.1f,
            Position = new Vector3(cx, y, cz), CullMask = 1,
        };
        AddChild(t.D);
        _teile[k] = t;
        Zeichne(t);
    }

    private void Zeichne(Teil t)
    {
        const int N = SpurKarte.N;
        var z = t.K.Tiefe;
        for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                int idx = j * N + i, o = idx * 4;
                float d = z[idx] * 0.001f;
                // Farbe: nasse Erde, tiefer = dunkler; Deckkraft wächst mit der Tiefe (flache Spuren nur angedeutet)
                float a = Math.Clamp(d / 0.04f, 0f, 1f);
                float dunkel = 1f - Math.Clamp(d / 0.2f, 0f, 1f) * 0.35f;
                _bf[o] = (byte)(74 * dunkel); _bf[o + 1] = (byte)(58 * dunkel); _bf[o + 2] = (byte)(42 * dunkel); _bf[o + 3] = (byte)(a * 235);
                // Normale aus dem Gefälle (Tangentenraum des Abziehbilds: x = Bild-x, y = Bild-y)
                float dx = (z[j * N + Math.Min(N - 1, i + 1)] - z[j * N + Math.Max(0, i - 1)]) * 0.001f / (2f * SpurKarte.Zelle);
                float dz = (z[Math.Min(N - 1, j + 1) * N + i] - z[Math.Max(0, j - 1) * N + i]) * 0.001f / (2f * SpurKarte.Zelle);
                var nrm = new Vector3(dx * 3f, -dz * 3f, 1f).Normalized();
                _bn[o] = (byte)((nrm.X * 0.5f + 0.5f) * 255); _bn[o + 1] = (byte)((nrm.Y * 0.5f + 0.5f) * 255); _bn[o + 2] = (byte)((nrm.Z * 0.5f + 0.5f) * 255); _bn[o + 3] = 255;
            }
        t.Farbe.SetData(N, N, false, Image.Format.Rgba8, _bf); t.Normal.SetData(N, N, false, Image.Format.Rgba8, _bn);
        t.TF.Update(t.Farbe); t.TN.Update(t.Normal);
    }
}
