using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Vfx;
using LordSurvival.World;

namespace LordSurvival.Render;

/// <summary>
/// Vorschau der Trefferreaktionen (Master v18 10f, Board M1-16c) für die Bild-QS: echte VAT-Zombies mit dem Spiel-Renderer,
/// Haltungen eingefroren. Aufruf über SpielVorschau: --klasse LordSurvival.Render.ReactVorschau --boden gelaende --gras_frei 14.
/// Paare (Bezugsfigur im Stand links, Reaktion rechts, 0,9 m Abstand) mit Maßstab 1,80 m daneben:
/// Kopf (−10, −2,5), Rumpf (−5, 2,5), Bein (0, −2,5), Kriechen (5, 2,5). Zeitfolge Fallen/Liegen/Aufstehen in Reihe z = 8.
/// </summary>
public partial class ReactVorschau : Node3D
{
    private ZombieSim _sim;
    private ZombieRenderer _zr;
    private readonly Dictionary<int, float> _gore = new();

    public static readonly string[] Names = { "kopf", "rumpf", "bein", "kriechen" };
    public static readonly (ReactKind kind, float t, string name)[] Seq =
    {
        (ReactKind.Down, 0.2f, "fallen_02"), (ReactKind.Down, 0.5f, "fallen_05"), (ReactKind.Down, 0.9f, "fallen_09"), (ReactKind.Down, 2.4f, "liegen"),
        (ReactKind.GetUp, 0.3f, "aufstehen_03"), (ReactKind.GetUp, 0.6f, "aufstehen_06"), (ReactKind.GetUp, 0.9f, "aufstehen_09"), (ReactKind.None, 0f, "steht"),
    };

    public override void _Ready()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        _sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        var vat = ZombieVatSet.Load();
        _zr = new ZombieRenderer { GoreOf = i => _gore.TryGetValue(i, out var g) ? g : 0f };
        if (vat != null) _zr.InitModels(_sim, vat); else _zr.Init(_sim, ZombieModel.Build(), ZombieModel.Build(true));
        AddChild(_zr);
        var rnd = new Random(5);
        const float face = MathF.PI;   // blickt nach −Z (zur Frontkamera)

        int Put(float x, float z)
        {
            int i = _sim.Spawn(x, z, rnd);
            _sim.Y[i] = 0; _sim.PX[i] = x; _sim.PY[i] = 0; _sim.PZ[i] = z;
            _sim.Heading[i] = face; _sim.FallHeading[i] = face; _sim.Tint[i] = 7; _sim.Scale[i] = 1f;
            _sim.State[i] = ZState.Idle; _sim.Moving[i] = 0; _sim.AttackCd[i] = 0;
            return i;
        }
        void React(int i, string name)
        {
            switch (name)
            {
                case "kopf": _sim.React[i] = ReactKind.Flinch; _sim.ReactT[i] = 0.2f; _sim.LeanPitch[i] = 0.45f; break;                        // Kopftreffer von vorn: schnellt zurück (Spitzenwert Test 0,27–0,32 rad)
                case "rumpf": _sim.React[i] = ReactKind.Flinch; _sim.ReactT[i] = 0.2f; _sim.LeanPitch[i] = 0.2f; _sim.LeanRoll[i] = 0.3f; break;   // Rumpf schräg von links
                case "bein": _sim.React[i] = ReactKind.Stagger; _sim.ReactT[i] = 0.25f; _sim.LeanRoll[i] = 0.42f; _sim.Moving[i] = 1.2f; break;   // knickt zur Trefferseite
                case "kriechen":
                    _sim.Maimed[i] = ZombieSim.MaimCrawl; _sim.Moving[i] = 0.4f; _sim.State[i] = ZState.Chase;
                    _gore[i] = VfxGore.Pack(VfxGore.WithChildren(VfxGore.ShinL), 0.35f);                                 // linker Unterschenkel ab
                    break;
            }
        }
        for (int n = 0; n < Names.Length; n++)
        {
            // Frontpaar (Reihe z = −6): Bezug links im Bild, Reaktion rechts, Maßstab außen
            float x = -9f + n * 6f;
            Put(x + 0.45f, -6f);                     // Bezug (Kamera blickt nach +Z: +X erscheint links)
            React(Put(x - 0.45f, -6f), Names[n]);
            Pole(x + 1.2f, -6f);
            // Seitenpaar (Kamera von +X): Bezug vorn rechts im Bild, Reaktion daneben, in z versetzt
            float zs = n % 2 == 0 ? 0f : 3f;
            Put(x, zs - 0.5f);
            React(Put(x, zs + 0.5f), Names[n]);
            Pole(x, zs - 1.4f);
        }
        for (int s = 0; s < Seq.Length; s++)
        {
            int i = Put(-7f + s * 2f, 8f);
            _sim.React[i] = Seq[s].kind; _sim.ReactT[i] = Seq[s].t; _sim.ReactLen[i] = Seq[s].kind == ReactKind.GetUp ? ZombieSim.GetUpTime : 3f;
        }
        Pole(-8.4f, 8f);
    }

    /// <summary>Maßstab 1,80 m (Spielergröße, MASSSTAB.md): Abschnitte zu 10 cm abwechselnd rot/weiß, Scheiben bei 1,00 m und 1,80 m.</summary>
    private void Pole(float x, float z)
    {
        var red = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.1f, 0.08f), Roughness = 0.8f };
        var white = new StandardMaterial3D { AlbedoColor = new Color(0.85f, 0.85f, 0.82f), Roughness = 0.8f };
        var black = new StandardMaterial3D { AlbedoColor = new Color(0.03f, 0.03f, 0.03f), Roughness = 0.8f };
        for (int k = 0; k < 18; k++)
            AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.04f, 0.1f, 0.04f) }, MaterialOverride = k % 2 == 0 ? red : white, Position = new Vector3(x, 0.05f + k * 0.1f, z) });
        foreach (float y in new[] { 1.0f, 1.8f })
            AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.16f, 0.012f, 0.16f) }, MaterialOverride = black, Position = new Vector3(x, y, z) });
    }

    public override void _Process(double delta)
    {
        var cam = GetViewport().GetCamera3D();
        if (cam != null) _zr.Refresh(cam);
    }
}
