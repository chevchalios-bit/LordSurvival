using System;
using Godot;
using LordSurvival.Vehicles;
using LordSurvival.UI.Kit;

namespace LordSurvival.UI;

/// <summary>Messwerte eines Fahrzeugs für die Anzeige (ohne Speicherbelegung je Bild).</summary>
public struct FahrzeugAnzeige
{
    public float Kmh, Tank, Zustand, Last, LastKg, LastMax;
    public bool Licht, Motor, Reserve, Schaden;
}

/// <summary>
/// Fahrzeug-HUD (Lord 17.12. „für die Autos ein GUI, ein Tacho mit allen nötigen Anzeigen, unten mittig im Bild“, Entwurf v5 abgenommen 20:53):
/// Rundtacho mit Tempo, links Tank (Fahrrad: Ausdauer), rechts Zustand, Lampenleiste, Traglast. Nur beim Fahren, in den Einstellungen
/// (Oberfläche) abschaltbar und in drei Größen. Alle Ebenen sind gebackene Bilder (tools/ui/tacho_bauen.py, assets/ui/tacho);
/// Nadel und Schatten drehen, der Schatten behält seine Richtung (Nadel liegt über dem Blatt). Master v19 Kap. 11 und 12.
/// </summary>
public partial class FahrzeugHud : Control
{
    public const float BreiteDesign = 640f, HoeheDesign = 268f;
    /// <summary>Größe laut Einstellung (klein, mittel, groß).</summary>
    public static readonly float[] Groessen = { 0.45f, 0.55f, 0.65f };   // Lord 18.12. „kleiner, unten rechts“: ca. 60 % (vorher 0,65/0,8/1)
    /// <summary>Höchstwert der Tempoanzeige in km/h je Fahrzeug (über dem Sprinttempo).</summary>
    public static float Hoechst(VehicleDef d) => d.Id switch { "motorrad" => 60f, "quad" => 80f, "gelaendewagen" => 100f, _ => 40f };

    private const string Pfad = "res://assets/ui/tacho/";
    private const float HauptR = 68f, KleinR = 44f, MX = 320f, MY = 120f, GX = HauptR + KleinR + 26f, Y0 = HoeheDesign - 64f, FH = 22f;
    private static readonly Color Bernstein = new(1f, 0.667f, 0.275f), Tinte = new(0.84f, 0.81f, 0.73f), Rot = new(0.75f, 0.19f, 0.14f), Aus = new(0.133f, 0.141f, 0.141f);

    private Vehicle _v;
    private string _defId;
    private float _groesse = 1f;
    /// <summary>Deckkraft des Tachos (1 = voll, <see cref="Blass"/> = Hand darunter). Lord 18.12. Karte „Unten rechts, durchsichtig“.</summary>
    public float Deckkraft { get; private set; } = 1f;
    public const float Blass = 0.3f;
    /// <summary>Rechte Hand/Griffende liegt unter dem Tacho (mit Rand von 3 % der Bildhöhe für die Faust)?</summary>
    public static bool HandDarunter(Rect2 lage, Vector2 griffPx, float vpY) => lage.Grow(vpY * 0.03f).HasPoint(griffPx);
    private Vector2 _vp;
    private TextureRect _nadelG, _schattenG, _nadelL, _schattenL, _nadelR, _schattenR;
    private Label _kmh, _last, _name;
    private ColorRect[] _segmente;
    private TextureRect[] _lampen;
    private Texture2D[] _lampeAn, _lampeAus;
    private bool[] _lampeZustand;
    private int _lampenZahl;
    private int _kmhAnzeige = -1, _segAnzeige = -1, _lastAnzeige = -1;
    private float _gG, _gL, _gR;   // geglättete Anteile der Nadeln
    private FahrzeugAnzeige _w;
    /// <summary>Nur für Vorschau/Test: Werte von außen setzen statt aus dem Fahrzeug zu lesen.</summary>
    public bool Manuell;
    public FahrzeugAnzeige Werte { get => _w; set => _w = value; }

    /// <summary>Bildlage des Tachos: rechts über der rechten Hand (Lord 18.12. „unten rechts“, Bild-QS: Motorradgriff frei), Lenker/Lenkrad/Hände und Hinweiszeile bleiben frei.</summary>
    public static Rect2 Lage(Vector2 vp, float groesse)
    {
        var sz = new Vector2(BreiteDesign, HoeheDesign) * groesse;
        return new Rect2(new Vector2(vp.X - sz.X - vp.X * 0.012f, vp.Y * 0.70f - sz.Y), sz);   // Unterkante 70 %: rechte Hand/Griffende des Motorrads (bis 75–96 % Höhe) bleiben frei (Bild-QS 18.12.)
    }

    public FahrzeugHud()
    {
        Name = "FahrzeugHud"; MouseFilter = MouseFilterEnum.Ignore; Visible = false;
        Size = new Vector2(BreiteDesign, HoeheDesign);
        ZIndex = 5;
    }

    /// <summary>Das gerade gefahrene Fahrzeug (null = ausblenden). Baut die Ebenen neu, wenn sich die Fahrzeugart ändert.</summary>
    public void Setze(Vehicle v, bool an, int groesse)
    {
        float g = Groessen[Math.Clamp(groesse, 0, Groessen.Length - 1)];
        if (v == null || !an || !GodotObject.IsInstanceValid(v)) { _v = null; Visible = false; return; }
        if (_defId != v.Def.Id) { _defId = v.Def.Id; Baue(v.Def); _gG = _gL = _gR = 0f; }
        if (_v != v) { _v = v; _kmhAnzeige = _segAnzeige = _lastAnzeige = -1; for (int i = 0; i < _lampeZustand.Length; i++) _lampeZustand[i] = false; }
        if (g != _groesse) { _groesse = g; _vp = Vector2.Zero; }
        Visible = true;
    }

    public override void _Process(double delta)
    {
        if (!Visible || _v == null || !GodotObject.IsInstanceValid(_v)) return;
        var vp = GetViewportRect().Size;
        if (vp != _vp)
        {
            _vp = vp; Scale = new Vector2(_groesse, _groesse);
            // rechts über der rechten Hand (Lord 18.12. „unten rechts“, Bild-QS: Motorradgriff frei): Lenker, Lenkrad, Hände und Hinweiszeile bleiben frei (PC 0431d)
            Position = Lage(vp, _groesse).Position;
        }
        // Hand unter dem Tacho → blass (in ~0,15 s), sonst wieder voll
        float ziel = 1f;
        var cam = GetViewport().GetCamera3D();
        if (cam != null && GodotObject.IsInstanceValid(_v.GripR))
        {
            var lage = Lage(vp, _groesse);
            foreach (var w in GriffPunkte(_v))
                if (!cam.IsPositionBehind(w) && HandDarunter(lage, cam.UnprojectPosition(w), vp.Y)) { ziel = Blass; break; }
        }
        Deckkraft = Mathf.MoveToward(Deckkraft, ziel, (float)delta / 0.15f);
        if (Modulate.A != Deckkraft) Modulate = new Color(1f, 1f, 1f, Deckkraft);
        Takt((float)delta);
    }

    private readonly Vector3[] _griffPunkte = new Vector3[2];
    /// <summary>Rechtes Griffende und rechte Faust (Welt). Ohne Speicherbelegung.</summary>
    private Vector3[] GriffPunkte(Vehicle v)
    {
        _griffPunkte[0] = v.GripR.GlobalPosition;
        _griffPunkte[1] = FaustR?.Invoke() ?? v.GripR.GlobalPosition;
        return _griffPunkte;
    }
    /// <summary>Weltlage der gezeichneten rechten Faust (vom Spiel gesetzt, RiderArms.FaustWelt).</summary>
    public Func<Vector3> FaustR;

    /// <summary>Ein Bild: Werte lesen (außer Manuell) und Nadeln, Zahlen, Lampen nachführen. Ohne Speicherbelegung, solange sich Zahlen und Lampen nicht ändern.</summary>
    public void Takt(float dt)
    {
        if (_v == null) return;
        if (!Manuell) Messe(_v, ref _w);
        Aktualisiere(dt);
    }

    /// <summary>Messwerte aus dem Fahrzeug (rein lesend, ohne Zuweisungen von Speicher).</summary>
    public static void Messe(Vehicle v, ref FahrzeugAnzeige w)
    {
        var d = v.Def;
        float ms = v.Vierrad && v.Fahrgestell != null ? v.Fahrgestell.LinearVelocity.Dot(-v.Fahrgestell.GlobalTransform.Basis.Z) : v.Sim.Speed;
        w.Kmh = MathF.Abs(ms) * 3.6f;
        if (d.Treibstoff && d.TankLiter > 0f) w.Tank = Math.Clamp(v.Benzin / d.TankLiter, 0f, 1f);
        else if (v.Rider != null && v.Rider.Surv.StaminaMax > 0f) w.Tank = Math.Clamp(v.Rider.Surv.Stamina / v.Rider.Surv.StaminaMax, 0f, 1f);
        else w.Tank = 0f;
        w.Zustand = d.Haltbarkeit > 0f ? Math.Clamp(v.Zustand / d.Haltbarkeit, 0f, 1f) : 1f;
        w.LastMax = d.Zuladung; w.LastKg = v.Gepaeck?.Mass ?? 0f;
        w.Last = w.LastMax > 0f ? Math.Clamp(w.LastKg / w.LastMax, 0f, 1f) : 0f;
        w.Licht = v.Licht;
        w.Motor = d.Treibstoff && v.Fahrbereit && v.Rider != null && v.Benzin > 0f;
        w.Reserve = w.Tank < 0.2f;
        w.Schaden = w.Zustand < 0.3f;
    }

    private static float Winkel(float a0, float a1, float anteil) => a0 + (a1 - a0) * Math.Clamp(anteil, 0f, 1f);

    private void Aktualisiere(float dt)
    {
        float k = MathF.Min(1f, dt * 9f);
        float vg = _w.Kmh / Hoechst(_v.Def);
        _gG += (Math.Clamp(vg, 0f, 1f) - _gG) * k; _gL += (_w.Tank - _gL) * k; _gR += (_w.Zustand - _gR) * k;
        Dreh(_nadelG, _schattenG, Winkel(135f, 405f, _gG)); Dreh(_nadelL, _schattenL, Winkel(200f, 340f, _gL)); Dreh(_nadelR, _schattenR, Winkel(200f, 340f, _gR));
        int kmh = (int)MathF.Round(_w.Kmh);
        if (kmh != _kmhAnzeige) { _kmhAnzeige = kmh; _kmh.Text = Zahl(kmh); }
        int seg = (int)MathF.Round(_w.Last * 10f), kg = (int)MathF.Round(_w.LastKg);
        if (seg != _segAnzeige)
        {
            _segAnzeige = seg;
            for (int i = 0; i < 10; i++) _segmente[i].Color = i < seg ? (i < 7 ? Bernstein : Rot) : Aus;
        }
        if (kg != _lastAnzeige) { _lastAnzeige = kg; _last.Text = Zahl(kg) + "/" + Zahl((int)MathF.Round(_w.LastMax)) + " kg"; }
        int z = 0;
        Lampe(z++, _w.Licht);
        if (_v.Def.Treibstoff) Lampe(z++, _w.Motor);
        Lampe(z++, _w.Reserve); Lampe(z, _w.Schaden);
    }

    private static readonly string[] Zahlen = MakeZahlen();
    private static string[] MakeZahlen() { var a = new string[400]; for (int i = 0; i < a.Length; i++) a[i] = i.ToString(); return a; }
    private static string Zahl(int i) => i >= 0 && i < Zahlen.Length ? Zahlen[i] : i.ToString();

    private void Lampe(int i, bool an)
    {
        if (_lampeZustand[i] == an && _lampen[i].Texture != null) return;
        _lampeZustand[i] = an; _lampen[i].Texture = an ? _lampeAn[i] : _lampeAus[i];
    }

    private static void Dreh(TextureRect n, TextureRect s, float gradVonRechts)
    {
        float r = Mathf.DegToRad(gradVonRechts + 90f);   // Nadel ist nach oben (−90°) gebacken
        n.Rotation = r; s.Rotation = r;
    }

    // ------------------------------------------------------------ Aufbau
    private static Texture2D Tex(string n) => GD.Load<Texture2D>(Pfad + n + ".png");

    private TextureRect Bild(Node eltern, string name, Rect2 r)
    {
        var t = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
        t.Texture = Tex(name); t.Position = r.Position; t.Size = r.Size;
        t.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        eltern.AddChild(t); return t;
    }

    private void Dial(string basis, string art, Vector2 mitte, float R, out TextureRect nadel, out TextureRect schatten, Action<Control> mitText = null)
    {
        var root = new Control { Position = mitte - new Vector2(R, R), Size = new Vector2(R * 2f, R * 2f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(root);
        var voll = new Rect2(Vector2.Zero, root.Size);
        Bild(root, basis, voll);
        var off = new Vector2(0.096f * R, 0.12f * R);   // Lichteinfall oben links: Schatten fällt nach unten rechts
        schatten = Bild(root, art + "_schatten", new Rect2(off, root.Size)); schatten.PivotOffset = new Vector2(R, R);
        nadel = Bild(root, art + "_nadel", voll); nadel.PivotOffset = new Vector2(R, R);
        Bild(root, art + "_kappe_schatten", new Rect2(off, root.Size));
        Bild(root, art + "_kappe", voll);
        mitText?.Invoke(root);
        Bild(root, art + "_ring", voll);
        Bild(root, art + "_glas", voll);
    }

    private void Baue(VehicleDef d)
    {
        foreach (var c in GetChildren()) c.QueueFree();
        bool motor = d.Treibstoff;
        _lampenZahl = motor ? 4 : 3;
        Bild(this, motor ? "gehaeuse_4" : "gehaeuse_3", new Rect2(0, 0, BreiteDesign, HoeheDesign));
        Dial("klein_" + (motor ? "tank" : "ausdauer"), "klein", new Vector2(MX - GX, MY + 6f), KleinR, out _nadelL, out _schattenL);
        Dial("klein_zustand", "klein", new Vector2(MX + GX, MY + 6f), KleinR, out _nadelR, out _schattenR);
        Dial("gross_" + d.Id, "gross", new Vector2(MX, MY), HauptR, out _nadelG, out _schattenG, root =>
        {
            // Tempo im Anzeigefenster (Fenster ist im Zifferblatt gebacken): Mitte 0,58·R, Ziffern leicht darüber
            _kmh = UiStyle.Text("0", Mathf.RoundToInt(0.26f * HauptR), Bernstein);
            _kmh.HorizontalAlignment = HorizontalAlignment.Center; _kmh.VerticalAlignment = VerticalAlignment.Center;
            _kmh.Size = new Vector2(0.6f * HauptR, 0.3f * HauptR); _kmh.Position = new Vector2(HauptR - 0.3f * HauptR, HauptR + 0.535f * HauptR - 0.15f * HauptR);
            _kmh.MouseFilter = MouseFilterEnum.Ignore; root.AddChild(_kmh);
        });
        // Traglast: zehn Segmente und Zahl im linken Fenster
        _segmente = new ColorRect[10];
        for (int i = 0; i < 10; i++) { _segmente[i] = new ColorRect { Color = Aus, Position = new Vector2(65f + i * 9f, Y0 + 6f), Size = new Vector2(6f, FH - 12f), MouseFilter = MouseFilterEnum.Ignore }; AddChild(_segmente[i]); }
        _last = UiStyle.Text("0/0 kg", 11, Tinte); _last.HorizontalAlignment = HorizontalAlignment.Right; _last.VerticalAlignment = VerticalAlignment.Center;
        _last.Position = new Vector2(58f + 100f, Y0); _last.Size = new Vector2(54f, FH); _last.MouseFilter = MouseFilterEnum.Ignore; AddChild(_last);
        _name = UiStyle.Text(d.Name.ToUpperInvariant(), 14, new Color(0.78f, 0.55f, 0.27f)); _name.HorizontalAlignment = HorizontalAlignment.Center; _name.VerticalAlignment = VerticalAlignment.Center;
        _name.Position = new Vector2(BreiteDesign - 58f - 160f, Y0); _name.Size = new Vector2(160f, FH); _name.MouseFilter = MouseFilterEnum.Ignore; AddChild(_name);
        // Lampen
        string[] sym = motor ? new[] { "licht", "motor", "tank", "last" } : new[] { "licht", "tank", "last" };
        _lampen = new TextureRect[sym.Length]; _lampeAn = new Texture2D[sym.Length]; _lampeAus = new Texture2D[sym.Length]; _lampeZustand = new bool[sym.Length];
        float lw = 42f, gap = 6f, tot = sym.Length * lw + (sym.Length - 1) * gap, lx = MX - tot * 0.5f;
        for (int i = 0; i < sym.Length; i++)
        {
            _lampeAn[i] = Tex("lampe_" + sym[i] + "_an"); _lampeAus[i] = Tex("lampe_" + sym[i] + "_aus");
            _lampen[i] = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
            _lampen[i].Texture = _lampeAus[i]; _lampen[i].Position = new Vector2(lx + i * (lw + gap) + lw * 0.5f - 24f, Y0 + FH * 0.5f - 16f); _lampen[i].Size = new Vector2(48f, 32f);
            AddChild(_lampen[i]);
        }
        Bild(this, "haube", new Rect2(0, 0, BreiteDesign, HoeheDesign));
        _vp = Vector2.Zero;
    }
}
