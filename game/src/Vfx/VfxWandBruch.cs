using System;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Vfx;

/// <summary>
/// Staub und Splitter beim dynamischen Wandbruch (Lord 15.12. 21:35; Master v19 Kap. 04d „Bruchflächen zeigen das Innenmaterial“
/// und Kap. 04e VFX-Budget 0,3 ms CPU / 0,8 ms GPU). Nutzt nur die vorhandenen Burst-Pools: keine neuen Knoten je Treffer, 0 B je Treffer.
/// Skalierung nach Energie (Zombieschlag 1, Vorschlaghammer 3, Dynamit 40, Rakete 70): Größe folgt der Kubikwurzel wie das Loch.
/// Richtung: Eintrittsseite bekommt Abplatzer und Staub entlang der Wandnormale; die Rückseite nur bei Durchbruch.
/// </summary>
public static class VfxWandBruchSpec
{
    private static readonly string[] BruchKlang = BauKlang();
    private static string[] BauKlang() { var n = Enum.GetNames<Surface>(); for (int i = 0; i < n.Length; i++) n[i] = "bruch_" + n[i].ToLowerInvariant(); return n; }

    public static float Skala(float energie) => Mathf.Clamp(MathF.Cbrt(MathF.Max(0.01f, energie)) / MathF.Cbrt(70f), 0.2f, 1f);

    /// <summary>Ausstoß der Eintrittsseite. bewehrt = Stahlbeton (Bewehrungsfunken, größere Brocken).</summary>
    public static BurstSpec Vorn(Surface s, bool bewehrt, float energie, EinschlagArt art)
    {
        float k = Skala(energie);
        // wie VfxCatalog.Break, aber ohne Textbildung je Aufruf (0 B): Klangschlüssel aus festem Feld
        var b = VfxCatalog.Impact(s, 1f);
        b.Chunks = Mathf.Min(1f, b.Chunks * 1.6f + 0.2f); b.Puff = 1f; b.Size *= 1.8f; b.Speed *= 0.8f; b.Spread = 85f;
        b.Sound = BruchKlang[(int)s];
        switch (s)
        {
            case Surface.Brick:   b.PuffColor = new Color(0.56f, 0.43f, 0.38f, 0.52f); b.ChunkColor = new Color(0.58f, 0.26f, 0.17f); break;   // rötlicher Ziegelstaub
            case Surface.Concrete: b.PuffColor = new Color(0.62f, 0.62f, 0.60f, 0.55f); break;                                                  // grauer Betonstaub
            case Surface.Wood:    b.Puff *= 0.35f; b.Chunks = Mathf.Min(1f, b.Chunks * 1.3f); b.PuffColor = new Color(0.60f, 0.50f, 0.38f, 0.40f); break;   // Späne, wenig Staub
            case Surface.Metal:   b.Sparks = 1f; b.Chunks = Mathf.Max(b.Chunks, 0.25f); b.Puff *= 0.5f; break;                                  // Funken und Fetzen
        }
        if (!bewehrt && art != EinschlagArt.Explosion && (s == Surface.Concrete || s == Surface.Brick)) b.Sparks = 0f;   // Funken nur bei Metall, Bewehrung und Explosion
        if (bewehrt) { b.Chunks = Mathf.Min(1f, b.Chunks + 0.25f); b.Sparks = Mathf.Max(b.Sparks, 0.25f * k); b.ChunkColor = new Color(0.5f, 0.5f, 0.48f); b.Size *= 1.15f; }
        b.Size *= 0.7f + 0.9f * k;
        // kleine Treffer: feiner, durchscheinender Staub; große Wolken dünner, damit das Loch sichtbar bleibt
        b.PuffColor.A *= k < 0.5f ? Mathf.Lerp(0.45f, 1f, k * 2f) : Mathf.Lerp(1f, 0.65f, (k - 0.5f) * 2f);
        b.Chunks = Mathf.Min(1f, b.Chunks * (0.5f + 0.5f * k) + 0.15f); b.Puff = Mathf.Min(1f, b.Puff * (0.3f + 0.7f * k));
        b.Speed *= 0.7f + 0.8f * k;
        if (art == EinschlagArt.Explosion) { b.Speed *= 1.4f; b.Spread = 100f; b.Sparks = Mathf.Max(b.Sparks, 0.4f); }
        else if (art == EinschlagArt.Projektil) { b.Spread = 40f; b.Puff *= 0.5f; b.Size *= 0.6f; }
        return b;
    }

    /// <summary>Rückseite bei Durchbruch: Staub wird hinausgedrückt, wenig Brocken.</summary>
    public static BurstSpec Hinten(in BurstSpec vorn)
    {
        var b = vorn;
        b.Chunks *= 0.5f; b.Sparks *= 0.4f; b.Puff = Mathf.Min(1f, b.Puff * 1.1f); b.Spread = 70f; b.Speed *= 0.9f;
        return b;
    }
}

public partial class VfxSystem
{
    private OmniLight3D _wbFlash;
    private float _wbFlashT;
    private double _wbWindow; private int _wbCount;
    public int WandBruchCulled { get; private set; }
    public bool WandBruchDrossel = true;

    /// <summary>
    /// Ein Wandeinschlag. at = Trefferpunkt, normal = Wandnormale zur Eintrittsseite, dir = Schlag-/Flugrichtung in die Wand,
    /// durch = Loch geht durch (nur dann Rückseite), schuttVolumen in m³ (mehr Schutt = mehr Brocken, höchstens ein Zusatzausstoß).
    /// Kleine Treffer werden in der Hordennacht gedrosselt (höchstens 4 je halbe Sekunde), große nie.
    /// </summary>
    public void WandBruch(Vector3 at, Vector3 normal, Vector3 dir, Surface s, bool bewehrt, float energie, EinschlagArt art, bool durch, float schuttVolumen = 0f, Vector3? schuttFuss = null)
    {
        float k = VfxWandBruchSpec.Skala(energie);
        if (k < 0.4f && WandBruchDrossel)
        {
            if (_now - _wbWindow > 0.5) { _wbWindow = _now; _wbCount = 0; }
            if (++_wbCount > 4) { WandBruchCulled++; return; }
        }
        var n = normal.LengthSquared() > 0.01f ? normal.Normalized() : -dir.Normalized();
        var vorn = VfxWandBruchSpec.Vorn(s, bewehrt, energie, art);
        if (k < 0.5f && art == EinschlagArt.Schlag)
        {   // kleiner Schlag: weniger Kugel, dafür eine aufsteigende Staubfahne
            var staub = new BurstSpec { Puff = 0.5f, PuffColor = vorn.PuffColor, Speed = 1.6f, Size = vorn.Size * 0.7f, Spread = 35f, Sound = "" };
            var v2 = vorn; v2.Puff *= 0.45f;
            Fire(at + n * 0.1f, n, v2);
            Fire(at + n * 0.1f, (Vector3.Up * 0.7f + n * 0.3f).Normalized(), staub);
        }
        else Fire(at + n * 0.1f, n, vorn);
        if (k > 0.55f || schuttVolumen > 0.5f)   // zweiter Ausstoß: Brocken fallen nach unten ab
        {
            var low = vorn; low.Puff *= 0.4f; low.Sparks = 0f; low.Spread = 120f; low.Speed *= 0.6f;
            Fire(at + n * 0.15f, (n * 0.5f + Vector3.Down * 0.5f).Normalized(), low);
        }
        if (durch)
        {
            var d = dir.LengthSquared() > 0.01f ? dir.Normalized() : -n;
            Fire(at + d * (0.25f + 0.4f * k), d, VfxWandBruchSpec.Hinten(vorn));
        }
        if (art == EinschlagArt.Explosion) Flash(at + n * 0.5f, k);
        // Nachrieseln am Lochrand (1 Sekunde später, feiner Staub fällt) und Staub, wo der Schutt aufschlägt (0,45 s später)
        var rieseln = new BurstSpec { Puff = 0.22f + 0.3f * k, Chunks = 0.1f * k, PuffColor = vorn.PuffColor, ChunkColor = vorn.ChunkColor, Speed = 0.7f, Size = vorn.Size * 0.5f, Spread = 25f, Sound = "" };
        Spaeter(at + n * 0.12f + Vector3.Up * (0.25f * k), Vector3.Down, rieseln, 0.9f);
        if (schuttFuss is Vector3 f && schuttVolumen > 0.05f)
        {
            var aufschlag = new BurstSpec { Puff = Mathf.Min(1f, 0.3f + schuttVolumen), Chunks = 0.2f, PuffColor = vorn.PuffColor, ChunkColor = vorn.ChunkColor, Speed = 1.4f, Size = vorn.Size * 0.8f, Spread = 80f, Sound = "" };
            Spaeter(f + Vector3.Up * 0.05f, Vector3.Up, aufschlag, 0.45f);
        }
    }

    // feste Warteschlange verzögerter Ausstöße (keine Zuteilung zur Laufzeit)
    private readonly double[] _wbT = new double[8];
    private readonly Vector3[] _wbAt = new Vector3[8], _wbDir = new Vector3[8];
    private readonly BurstSpec[] _wbSpec = new BurstSpec[8];
    private int _wbNext;
    private void Spaeter(Vector3 at, Vector3 dir, in BurstSpec spec, double nach)
    {
        int i = _wbNext; _wbNext = (_wbNext + 1) % 8;
        _wbT[i] = _now + nach; _wbAt[i] = at; _wbDir[i] = dir; _wbSpec[i] = spec;
    }
    private void SpaeterStep()
    {
        for (int i = 0; i < 8; i++)
            if (_wbT[i] > 0 && _now >= _wbT[i]) { _wbT[i] = 0; Fire(_wbAt[i], _wbDir[i], _wbSpec[i]); }
    }

    private void Flash(Vector3 p, float k)
    {
        if (!IsInsideTree()) return;
        if (_wbFlash == null)
        {
            _wbFlash = new OmniLight3D { Name = "WandBruchBlitz", ShadowEnabled = false, LightColor = new Color(1f, 0.78f, 0.45f), OmniRange = 12f, LightEnergy = 0f, TopLevel = true };
            AddChild(_wbFlash);
        }
        _wbFlash.GlobalPosition = p; _wbFlash.OmniRange = 6f + 10f * k; _wbFlashT = 0.14f; _wbFlash.LightEnergy = 3f + 6f * k;
    }

    private void FlashStep(float dt)
    {
        SpaeterStep();
        if (_wbFlash == null || _wbFlashT <= 0f) return;
        _wbFlashT -= dt;
        _wbFlash.LightEnergy = _wbFlashT <= 0f ? 0f : _wbFlash.LightEnergy * 0.75f;
    }
}
