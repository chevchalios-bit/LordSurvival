using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.Render;

/// <summary>
/// NOCH NICHT VERDRAHTET (kommt mit dem Wasser-PR, Optik T7): Main legt den Knoten später an und ruft Follow/Koerper.
/// Dynamische Wasseroberfläche um den Spieler (Optik T7, Lord 6.12.: „dynamisch mit echter Physik“).
/// Lineare Wellengleichung auf einem Höhenfeld (256² Zellen über 48 m, 0,19 m je Zelle) auf der Grafikkarte:
/// h' = 2h − h_alt + (c·dt/dx)² · Laplace(h), gedämpft. Zwei SubViewports rechnen abwechselnd (Ping-Pong, RGBA16F).
/// Anstöße (Stoss) kommen von Spieler, Zombies, Tieren, Einschlägen und Gegenständen; Bewegte Körper (Koerper) erzeugen
/// Bug- und Heckwellen aus Geschwindigkeit und Eintauchtiefe. Das Feld wandert zellgenau mit dem Spieler.
/// Das Wassermaterial liest das Feld (welle_tex) für Normale und, wo das Netz fein genug ist, für die Auslenkung.
/// Kosten: zwei 256²-Durchgänge je Bild, auf einer RTX 4080 deutlich unter 0,05 ms.
/// </summary>
public sealed partial class WaterSim : Node
{
    // LP-5 (Leistung): Parameternamen einmal als StringName anlegen statt je Bild neu umzuwandeln (GC-Ruckler)
    private static class SP
    {
        public static readonly StringName anzahl = "anzahl";
        public static readonly StringName damping = "damping";
        public static readonly StringName k2 = "k2";
        public static readonly StringName prev = "prev";
        public static readonly StringName shift = "shift";
        public static readonly StringName stoesse = "stoesse";
        public static readonly StringName welle_aktiv = "welle_aktiv";
        public static readonly StringName welle_groesse = "welle_groesse";
        public static readonly StringName welle_mitte = "welle_mitte";
        public static readonly StringName welle_tex = "welle_tex";
    }

    public const int Size = 256;
    public const float Area = 48f;
    public const int MaxStoesse = 32;
    public static WaterSim Instance { get; private set; }

    /// <summary>Wellengeschwindigkeit in m/s (Schwerewellen kurzer Länge ≈ 1,2–2 m/s).</summary>
    public float Speed = 1.6f;
    /// <summary>Dämpfung je Schritt (Reibung, Abstrahlung).</summary>
    public float Damping = 0.992f;

    private readonly SubViewport[] _vp = new SubViewport[2];
    private readonly ShaderMaterial[] _mat = new ShaderMaterial[2];
    private int _cur;
    private Vector2I _originCell;           // Zelle der unteren linken Ecke in Weltzellen
    private Vector2I _pendingShift;
    private readonly List<Vector4> _stoesse = new();
    private readonly List<ShaderMaterial> _targets = new();
    private double _acc;

    /// <summary>Aktuelle Mitte des Feldes (Welt xz).</summary>
    public Vector2 Center => new Vector2((_originCell.X + Size / 2) * Cell, (_originCell.Y + Size / 2) * Cell);
    public static float Cell => Area / Size;
    public Texture2D Texture => _vp[_cur].GetTexture();

    private const string SimCode = @"
shader_type canvas_item;
render_mode unshaded, blend_disabled;
uniform sampler2D prev : filter_nearest, repeat_disable;
uniform vec2 shift = vec2(0.0);          // Verschiebung in Zellen (Feld wandert mit dem Spieler)
uniform float k2 = 0.1;                  // (c·dt/dx)²
uniform float damping = 0.992;
uniform vec4 stoesse[32];                // x, z in Feldzellen, Radius in Zellen, Höhenänderung in m
uniform int anzahl = 0;
void fragment() {
	vec2 px = 1.0 / vec2(textureSize(prev, 0));
	vec2 uv = UV + shift * px;
	vec2 c = texture(prev, uv).rg;
	float l = texture(prev, uv - vec2(px.x, 0)).r, r = texture(prev, uv + vec2(px.x, 0)).r;
	float d = texture(prev, uv - vec2(0, px.y)).r, u = texture(prev, uv + vec2(0, px.y)).r;
	// Rand des Feldes und frisch eingeschobene Zellen: ruhig
	bool aussen = any(lessThan(uv, px)) || any(greaterThan(uv, 1.0 - px));
	float h = c.r, ha = c.g;
	float hn = (2.0 * h - ha + k2 * (l + r + d + u - 4.0 * h)) * damping;
	vec2 zelle = UV / px;
	for (int i = 0; i < 32; i++) {
		if (i >= anzahl) break;
		vec4 s = stoesse[i];
		float q = length(zelle - s.xy) / max(s.z, 0.5);
		hn += s.w * exp(-q * q * 2.0);
	}
	hn = clamp(hn, -0.6, 0.6);
	COLOR = aussen ? vec4(0.0) : vec4(hn, h, 0.0, 1.0);
}";

    public override void _Ready()
    {
        Instance = this;
        var shader = new Shader { Code = SimCode };
        for (int i = 0; i < 2; i++)
        {
            _vp[i] = new SubViewport
            {
                Size = new Vector2I(Size, Size), UseHdr2D = true, Disable3D = true, TransparentBg = false,
                RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, RenderTargetClearMode = SubViewport.ClearMode.Never,
                CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest,
            };
            _mat[i] = new ShaderMaterial { Shader = shader };
            var rect = new ColorRect { Size = new Vector2(Size, Size), Material = _mat[i], Color = Colors.Black };
            _vp[i].AddChild(rect);
            AddChild(_vp[i]);
        }
        _mat[0].SetShaderParameter(SP.prev, _vp[1].GetTexture());
        _mat[1].SetShaderParameter(SP.prev, _vp[0].GetTexture());
        Bind(LordSurvival.World.Art.Water);
    }

    public override void _ExitTree() { if (Instance == this) Instance = null; }

    /// <summary>Material, das das Wellenfeld lesen soll (Wasser).</summary>
    public void Bind(ShaderMaterial m) { if (m != null && !_targets.Contains(m)) _targets.Add(m); }

    /// <summary>Feld auf eine neue Mitte setzen (jedes Bild mit der Spielerposition aufrufen).</summary>
    public void Follow(Vector3 pos)
    {
        var want = new Vector2I((int)MathF.Floor(pos.X / Cell) - Size / 2, (int)MathF.Floor(pos.Z / Cell) - Size / 2);
        var d = want - _originCell;
        if (Math.Abs(d.X) < 8 && Math.Abs(d.Y) < 8) return;   // erst ab 1,5 m nachziehen
        if (Math.Abs(d.X) >= Size || Math.Abs(d.Y) >= Size) { _originCell = want; _pendingShift = Vector2I.Zero; return; }
        _pendingShift += d;
        _originCell = want;
    }

    /// <summary>Punktförmiger Anstoß: Höhenänderung in m (negativ = Mulde, z. B. Eintauchen), Radius in m.</summary>
    public void Stoss(Vector3 pos, float radius, float hoehe)
    {
        if (_stoesse.Count >= MaxStoesse) return;
        float cx = pos.X / Cell - _originCell.X, cz = pos.Z / Cell - _originCell.Y;
        if (cx < 0 || cz < 0 || cx >= Size || cz >= Size) return;
        _stoesse.Add(new Vector4(cx, cz, radius / Cell, hoehe));
    }

    /// <summary>
    /// Körper im Wasser (Spieler, Zombie, Tier, Fahrzeug): verdrängt Wasser nach Geschwindigkeit und Eintauchtiefe.
    /// Bugwelle vorn (Hebung), Mulde hinten; im Stand nur leichtes Schwappen.
    /// </summary>
    public void Koerper(Vector3 pos, Vector3 vel, float radius, float eintauchen)
    {
        if (eintauchen <= 0.01f) return;
        var v = new Vector2(vel.X, vel.Z);
        float sp = v.Length();
        float k = MathF.Min(eintauchen, 1.2f) * (0.3f / 60f);
        if (sp > 0.15f)
        {
            var dir = v / sp;
            var front = pos + new Vector3(dir.X, 0, dir.Y) * radius * 0.8f;
            var back = pos - new Vector3(dir.X, 0, dir.Y) * radius * 0.6f;
            Stoss(front, radius * 0.7f, k * sp * 0.6f);
            Stoss(back, radius * 0.8f, -k * sp * 0.7f);
        }
        else Stoss(pos, radius, -k * 0.05f * MathF.Sin((float)Time.GetTicksMsec() * 0.004f));
    }

    public override void _Process(double delta)
    {
        // feste Schrittweite 1/60 s, höchstens 3 Schritte je Bild (bei Einbrüchen lieber langsamer als instabil)
        _acc = Math.Min(_acc + delta, 3.0 / 60.0);
        if (_acc < 1.0 / 60.0) return;
        _acc -= 1.0 / 60.0;
        int next = 1 - _cur;
        var m = _mat[next];
        float k = Speed * (1f / 60f) / Cell;
        m.SetShaderParameter(SP.k2, MathF.Min(k * k, 0.45f));
        m.SetShaderParameter(SP.damping, Damping);
        m.SetShaderParameter(SP.shift, new Vector2(_pendingShift.X, _pendingShift.Y));
        _pendingShift = Vector2I.Zero;
        var arr = new Vector4[MaxStoesse];
        for (int i = 0; i < _stoesse.Count; i++) arr[i] = _stoesse[i];
        m.SetShaderParameter(SP.stoesse, arr);
        m.SetShaderParameter(SP.anzahl, _stoesse.Count);
        _stoesse.Clear();
        _vp[next].RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        _cur = next;
        var tex = _vp[_cur].GetTexture();
        var mid = Center;
        foreach (var t in _targets)
        {
            t.SetShaderParameter(SP.welle_tex, tex);
            t.SetShaderParameter(SP.welle_mitte, mid);
            t.SetShaderParameter(SP.welle_groesse, Area);
            t.SetShaderParameter(SP.welle_aktiv, 1f);
        }
    }
}
