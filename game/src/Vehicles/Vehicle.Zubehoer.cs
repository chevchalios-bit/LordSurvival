using System;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.Vehicles;

/// <summary>
/// Zubehör wie beim 7-Days-Fahrrad (Lord 17.12. „Ja unbedingt“, „Eine Klingel“, „Und Licht“, „Stauraum nach Undead Legacy, wegen Gewicht“;
/// Master v19 Kap. 11 „Geräusch, Verbrauch, Zustand, Stauraum“, 11a Federungsgeräusche, 11h Klassen):
/// Klingel/Hupe mit Lärm, Springen (hopForce), Federungsklang bei Stößen, Scheinwerfer + Rücklicht, Gepäck mit Traglast, das bremst.
/// </summary>
public partial class Vehicle
{
    /// <summary>Gepäck (null = kein Stauraum). Traglast = Def.Zuladung; Plätze = Def.Stauraum.</summary>
    public Inventory Gepaeck { get; private set; }
    /// <summary>Lärm an einem Ort (Klingel/Hupe), von Main an die Zombies gegeben.</summary>
    public Action<Vector3, float> Laerm;
    public bool Licht { get; private set; }
    /// <summary>Zähler für Proben/Tests.</summary>
    public int Signale, Spruenge, Federstoesse;

    private SpotLight3D _scheinwerfer, _scheinwerfer2;
    private OmniLight3D _ruecklicht, _ruecklicht2;
    private MeshInstance3D _linseV, _linseH;
    private StandardMaterial3D _linseVAn, _linseHAn;
    private float _sprungT, _federT, _signalT;

    /// <summary>Lastfaktor für das Fahrmodell (Undead-Legacy-Prinzip: Masse statt Plätze). Fahrer 80 kg.</summary>
    public static float Lastfaktor(VehicleDef d, float last) => (d.MasseKg + 80f) / (d.MasseKg + 80f + MathF.Max(0f, last));
    /// <summary>Höchsttempo-Faktor: über der Traglast sinkt es bis −50 % bei 150 % Last (wie die Spieler-Traglast, Inventory.Encumbrance).</summary>
    public static float TempoFaktor(VehicleDef d, float last) => d.Zuladung <= 0f ? 1f : 1f - 0.5f * Math.Clamp((last - d.Zuladung) / (d.Zuladung * 0.5f), 0f, 1f);

    private void BaueZubehoer()
    {
        if (Def.Stauraum > 0 && Def.Zuladung > 0f) Gepaeck = new Inventory { Capacity = Def.Zuladung };
        foreach (var n in _model.FindChildren("*", "MeshInstance3D", true, false))
        {
            if (n is not MeshInstance3D mi || mi.Mesh == null || mi.Mesh.GetSurfaceCount() == 0) continue;
            string m = mi.Mesh.SurfaceGetMaterial(0)?.ResourceName ?? "";
            if (m == "Linse_Vorn" || mi.Name == "Linse_Vorn" || (Def.LinseVorn != "" && ((string)mi.Name).Contains(Def.LinseVorn))) _linseV = mi;
            else if (m == "Linse_Hinten" || mi.Name == "Linse_Hinten" || (Def.LinseHinten != "" && ((string)mi.Name).Contains(Def.LinseHinten))) _linseH = mi;
        }
        if (_linseV != null) _linseVAn = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.97f, 0.88f), EmissionEnabled = true, Emission = new Color(1f, 0.96f, 0.85f), EmissionEnergyMultiplier = 6f };
        if (_linseH != null) _linseHAn = new StandardMaterial3D { AlbedoColor = new Color(0.8f, 0.05f, 0.03f), EmissionEnabled = true, Emission = new Color(1f, 0.05f, 0.02f), EmissionEnergyMultiplier = 3f };
        if (Def.LichtVorn is Vector3 lv)
        {
            Node3D an = Def.LichtLenkt && _steer != null ? _steer : _model;
            // Lage im Modellraum → Lenker-Raum (Ruhelage), Licht schaut nach vorn (−Z) und 4° nach unten
            var lokal = an == _model ? lv : _steer0.AffineInverse() * lv;
            var basis = an == _model ? Basis.Identity : _steer0.Basis.Inverse();
            foreach (float sx in Def.LichtAbstand > 0f ? new[] { -Def.LichtAbstand, Def.LichtAbstand } : new[] { 0f })
            {
                var sp = new SpotLight3D
                {
                    Name = _scheinwerfer == null ? "Scheinwerfer" : "Scheinwerfer2", SpotRange = Def.LichtReichweite, SpotAngle = Def.LichtKegel * 0.5f, SpotAngleAttenuation = 0.9f,
                    LightEnergy = Def.LichtAbstand > 0f ? 3f : 4f, LightColor = new Color(1f, 0.97f, 0.9f), ShadowEnabled = _scheinwerfer == null, Visible = false,
                    DistanceFadeEnabled = true, DistanceFadeBegin = 60f, DistanceFadeLength = 20f,
                };
                var lp = an == _model ? lv + new Vector3(sx, 0, 0) : _steer0.AffineInverse() * (lv + new Vector3(sx, 0, 0));
                sp.Transform = new Transform3D(basis * new Basis(Vector3.Right, Mathf.DegToRad(-4f)), lp + new Vector3(0, 0, -0.06f));
                an.AddChild(sp);
                if (_scheinwerfer == null) _scheinwerfer = sp; else _scheinwerfer2 = sp;
            }
        }
        if (Def.LichtHinten is Vector3 lh)
        {
            foreach (float sx in Def.LichtHintenAbstand > 0f ? new[] { -Def.LichtHintenAbstand, Def.LichtHintenAbstand } : new[] { 0f })
            {
                var rl = new OmniLight3D { Name = _ruecklicht == null ? "Ruecklicht" : "Ruecklicht2", OmniRange = 1.6f, LightEnergy = 0.6f, LightColor = new Color(1f, 0.08f, 0.04f), ShadowEnabled = false, Visible = false, Position = lh + new Vector3(sx, 0, 0.05f) };
                _model.AddChild(rl);
                if (_ruecklicht == null) _ruecklicht = rl; else _ruecklicht2 = rl;
            }
        }
    }

    /// <summary>Licht an/aus (Taste „Lampe“ beim Fahren). false, wenn das Fahrzeug keins hat.</summary>
    public bool SetzeLicht(bool an)
    {
        if (_scheinwerfer == null && _ruecklicht == null) return false;
        Licht = an;
        if (_scheinwerfer != null) _scheinwerfer.Visible = an;
        if (_ruecklicht != null) _ruecklicht.Visible = an;
        if (_scheinwerfer2 != null) _scheinwerfer2.Visible = an;
        if (_ruecklicht2 != null) _ruecklicht2.Visible = an;
        if (_linseV != null) _linseV.MaterialOverride = an ? _linseVAn : null;
        if (_linseH != null) _linseH.MaterialOverride = an ? _linseHAn : null;
        return true;
    }

    /// <summary>Klingel/Hupe: Klang + Lärm für Zombies. Höchstens 4× je Sekunde.</summary>
    public bool Signal()
    {
        if (string.IsNullOrEmpty(Def.Signal) || _signalT > 0f) return false;
        _signalT = 0.25f; Signale++;
        Klang?.Einzel(Def.Signal, 0f);
        Laerm?.Invoke(GlobalPosition, Def.SignalLaerm);
        return true;
    }

    /// <summary>Springen (7 Days hopForce): nur am Boden, in Fahrt, nach der Pause. Gibt das Absprungtempo zurück (0 = kein Sprung).</summary>
    private float Sprung(in DriveInput inp, bool boden)
    {
        if (!inp.Springen || !boden || Def.SprungKraft <= 0f || _sprungT > 0f || MathF.Abs(Sim.Speed) < SprungMinTempo) return 0f;
        _sprungT = MathF.Max(Def.SprungPause, 0.35f);   // 0,35 s: Räder müssen wieder aufsetzen
        Spruenge++;
        return Def.SprungKraft * VehicleDef.SprungTempoJeKraft;
    }
    public const float SprungMinTempo = 1.5f;

    /// <summary>Federung schlägt hörbar durch (Landung, Stufe im Gelände); stärke 0–1.</summary>
    private void Federstoss(float staerke)
    {
        if (_federT > 0f || staerke < 0.15f) return;
        _federT = 0.25f; Federstoesse++;
        Klang?.Einzel("fahrzeug_federung", Mathf.LinearToDb(Math.Clamp(staerke, 0.2f, 1f)));
    }

    private void ZubehoerTakt(float dt)
    {
        _sprungT = MathF.Max(0f, _sprungT - dt); _federT = MathF.Max(0f, _federT - dt); _signalT = MathF.Max(0f, _signalT - dt);
    }

    private static readonly System.Collections.Generic.Dictionary<Material, Material> _scheibe = new();
    /// <summary>Scheiben klarer (Lord 17.12. „Innenraum im Spiel sehen“; Fahrerbild: Frontscheibe milchig, Kratzer-Textur deckte ~60 %).
    /// Glas-Materialien (Name enthält „glass“) bekommen Alpha × 0,4, je Material einmal geteilt (keine Kopie je Fahrzeug).</summary>
    public static void KlareScheiben(Node wurzel)
    {
        foreach (var n in wurzel.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)n;
            if (mi.Mesh == null) continue;
            for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
            {
                var m = mi.GetActiveMaterial(s);
                if (m is not BaseMaterial3D bm || !(bm.ResourceName ?? "").Contains("glass", StringComparison.OrdinalIgnoreCase)) continue;
                if (!_scheibe.TryGetValue(m, out var klar))
                {
                    var k = (BaseMaterial3D)bm.Duplicate();
                    var c = k.AlbedoColor; c.A *= 0.4f; k.AlbedoColor = c;
                    k.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
                    _scheibe[m] = klar = k;
                }
                mi.SetSurfaceOverrideMaterial(s, klar);
            }
        }
    }
}
