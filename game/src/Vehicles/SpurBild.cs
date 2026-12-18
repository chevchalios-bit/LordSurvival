using System;
using Godot;

namespace LordSurvival.Vehicles;

/// <summary>
/// Sichtbare Spurrillen (Plan Schritt 5, Master v19 Kap. 11b): ein 64-m-Fenster der <see cref="SpurKarte"/> (12,5 cm je Pixel, 512²,
/// ein Byte Tiefe in mm) um das gefahrene Fahrzeug als globale Shader-Textur <c>spur_tex</c> mit Rahmen <c>spur_rahmen</c>
/// (x0, z0, Größe, an). Der Geländeshader zeichnet darin nasse, dunkle Erde mit Rillenkanten (Normale aus dem Gefälle) und
/// Wasser in tiefen Rillen bei Regen; der Grasshader drückt die Halme in der Spur flach.
/// Kein Decal: Godot übernimmt geänderte Decal-Texturen nicht (Atlas), PC-Bild 15.12. zeigte keine Spur.
/// Leistung: Textur und Puffer einmal angelegt; neu gefüllt nur bei geänderter Karte, höchstens 8× je Sekunde, zeilenweise Kopie je Kachel.
/// </summary>
public partial class SpurBild : Node
{
    public const int Px = 512;
    public const float Groesse = Px * SpurKarte.Zelle;        // 64 m
    private readonly byte[] _buf = new byte[Px * Px];
    private Image _img;
    private ImageTexture _tex;
    public SpurKarte Karte { get; private set; }
    /// <summary>Mittelpunkt, um den das Fenster liegt (Fahrzeug); null = Fenster bleibt.</summary>
    public Func<Vector3?> Mitte;
    private int _ox = int.MinValue, _oz;                       // Fenster-Ursprung in Zellen
    private int _version = -1;
    private float _bis;
    private double _zeit;
    /// <summary>Wie oft das Fenster neu gefüllt wurde (Probe).</summary>
    public int Fuellungen;
    private Vector4 _rahmen = new(float.NaN, 0, 0, 0);
    private static readonly StringName SpurRahmen = "spur_rahmen";   // einmal anlegen: string → StringName belegt sonst je Füllung Speicher (PC 0431i: gc0 14,4 ms in der Schlammfahrt)

    public void Setze(SpurKarte k)
    {
        Karte = k; _version = -1; _ox = int.MinValue;
        if (_tex == null)
        {
            _img = Image.CreateFromData(Px, Px, false, Image.Format.R8, _buf);
            _tex = ImageTexture.CreateFromImage(_img);
        }
        RenderingServer.GlobalShaderParameterSet("spur_tex", _tex);
        RenderingServer.GlobalShaderParameterSet(SpurRahmen, new Vector4(0, 0, Groesse, 0));
    }

    public override void _ExitTree() { _rahmen = new(float.NaN, 0, 0, 0); RenderingServer.GlobalShaderParameterSet(SpurRahmen, new Vector4(0, 0, Groesse, 0)); }

    public override void _Process(double delta)
    {
        _zeit += delta;
        if (Karte == null || _tex == null || Karte.Anzahl == 0) return;
        if (Mitte?.Invoke() is Vector3 m) FensterUm(m);
        if (_ox == int.MinValue || (Karte.Version == _version) || _zeit < _bis) return;
        Fuelle();
        _version = Karte.Version; _bis = (float)_zeit + 0.125f;
    }

    /// <summary>Fenster in 8-m-Schritten nachziehen, sobald die Mitte mehr als 16 m vom Fensterzentrum abweicht.</summary>
    public void FensterUm(Vector3 m)
    {
        int cx = (int)MathF.Floor(m.X / SpurKarte.Zelle), cz = (int)MathF.Floor(m.Z / SpurKarte.Zelle);
        if (_ox != int.MinValue && Math.Abs(cx - (_ox + Px / 2)) <= 128 && Math.Abs(cz - (_oz + Px / 2)) <= 128) return;
        _ox = FloorDiv(cx - Px / 2, 64) * 64; _oz = FloorDiv(cz - Px / 2, 64) * 64; _version = -1;
    }

    /// <summary>Fenster aus den Kacheln kopieren (zeilenweise je überlappender Kachel) und hochladen.</summary>
    public void Fuelle()
    {
        Array.Clear(_buf);
        const int N = SpurKarte.N;
        int kx0 = FloorDiv(_ox, N), kx1 = FloorDiv(_ox + Px - 1, N), kz0 = FloorDiv(_oz, N), kz1 = FloorDiv(_oz + Px - 1, N);
        for (int kz = kz0; kz <= kz1; kz++)
            for (int kx = kx0; kx <= kx1; kx++)
            {
                var k = Karte.KachelBei(kx, kz);
                if (k == null) continue;
                int gx0 = Math.Max(_ox, kx * N), gx1 = Math.Min(_ox + Px, kx * N + N);
                int gz0 = Math.Max(_oz, kz * N), gz1 = Math.Min(_oz + Px, kz * N + N);
                int len = gx1 - gx0; if (len <= 0) continue;
                for (int gz = gz0; gz < gz1; gz++)
                    Buffer.BlockCopy(k.Tiefe, (gz - kz * N) * N + (gx0 - kx * N), _buf, (gz - _oz) * Px + (gx0 - _ox), len);
            }
        _img.SetData(Px, Px, false, Image.Format.R8, _buf);
        _tex.Update(_img);
        var rahmen = new Vector4(_ox * SpurKarte.Zelle, _oz * SpurKarte.Zelle, Groesse, 1);
        if (rahmen != _rahmen) { _rahmen = rahmen; RenderingServer.GlobalShaderParameterSet(SpurRahmen, rahmen); }   // Variant belegt 24 B: nur bei Fensterwechsel setzen
        Fuellungen++;
    }

    /// <summary>Tiefe (m) im Fenster an einer Weltstelle, wie der Shader sie liest (Probe/Test).</summary>
    public float TiefeImBild(float x, float z)
    {
        int gx = (int)MathF.Floor(x / SpurKarte.Zelle) - _ox, gz = (int)MathF.Floor(z / SpurKarte.Zelle) - _oz;
        return gx < 0 || gz < 0 || gx >= Px || gz >= Px ? 0f : _buf[gz * Px + gx] * 0.001f;
    }

    private static int FloorDiv(int a, int b) => a >= 0 ? a / b : (a + 1) / b - 1;
}
