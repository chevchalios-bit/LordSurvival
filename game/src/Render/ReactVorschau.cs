using System;
using Godot;
using LordSurvival.Actors;
using LordSurvival.World;

namespace LordSurvival.Render;

/// <summary>
/// Vorschau der Trefferreaktionen (Master v18 10f, Board M1-16c) für die Bild-QS: echte VAT-Zombies mit dem Spiel-Renderer,
/// Haltungen eingefroren. Aufruf über SpielVorschau: --klasse LordSurvival.Render.ReactVorschau --boden beton.
/// Reihe A (Diagonale x = −8…8, z = −8…8, Blick nach −Z): Stand, Kopftreffer zurück, Rumpftreffer seitlich, Beintreffer stolpert, Kriechen ohne Bein.
/// Reihe B (x = 14…28): Zeitfolge Fallen 0,2/0,5/0,9 s, Liegen, Aufstehen 0,3/0,6/0,9 s, wieder stehend.
/// </summary>
public partial class ReactVorschau : Node3D
{
    private ZombieSim _sim;
    private ZombieRenderer _zr;

    public override void _Ready()
    {
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        _sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        var vat = ZombieVatSet.Load();
        _zr = new ZombieRenderer();
        if (vat != null) _zr.InitModels(_sim, vat); else _zr.Init(_sim, ZombieModel.Build(), ZombieModel.Build(true));
        AddChild(_zr);
        var rnd = new Random(5);
        float face = MathF.PI;   // blickt nach −Z (zur Kamera)

        int Put(float x, float z, byte tint)
        {
            int i = _sim.Spawn(x, z, rnd);
            _sim.Y[i] = 0; _sim.PX[i] = x; _sim.PY[i] = 0; _sim.PZ[i] = z;
            _sim.Heading[i] = face; _sim.FallHeading[i] = face; _sim.Tint[i] = tint; _sim.Scale[i] = 1f;
            _sim.State[i] = ZState.Idle; _sim.Moving[i] = 0; _sim.AttackCd[i] = 0;
            return i;
        }
        // Reihe A: Haltungen
        // schräg versetzt (je 4 m in x und z), damit Seitenkameras je Figur freie Sicht haben
        float[] ax = { -8f, -4f, 0f, 4f, 8f };
        float Z(int n) => (n - 2) * 4f;
        Put(ax[0], Z(0), 7);                                                                        // Bezug: steht
        int h = Put(ax[1], Z(1), 7); _sim.React[h] = ReactKind.Flinch; _sim.LeanPitch[h] = 0.32f;     // Kopftreffer von vorn: schnellt zurück
        int c = Put(ax[2], Z(2), 7); _sim.React[c] = ReactKind.Flinch; _sim.LeanPitch[c] = 0.12f; _sim.LeanRoll[c] = 0.22f;   // Rumpf schräg von links
        int l = Put(ax[3], Z(3), 7); _sim.React[l] = ReactKind.Stagger; _sim.ReactT[l] = 0.25f; _sim.LeanRoll[l] = 0.3f; _sim.Moving[l] = 1.2f;   // Bein: knickt weg
        int k = Put(ax[4], Z(4), 7); _sim.Maimed[k] = ZombieSim.MaimCrawl; _sim.Moving[k] = 0.4f; _sim.State[k] = ZState.Chase;   // ohne Bein: kriecht
        // Reihe B: Zeitfolge Fallen, Liegen, Aufstehen
        (ReactKind kind, float t)[] seq =
        {
            (ReactKind.Down, 0.2f), (ReactKind.Down, 0.5f), (ReactKind.Down, 0.9f), (ReactKind.Down, 2.4f),
            (ReactKind.GetUp, 0.3f), (ReactKind.GetUp, 0.6f), (ReactKind.GetUp, 0.9f), (ReactKind.None, 0f),
        };
        for (int s = 0; s < seq.Length; s++)
        {
            int i = Put(14f + s * 2f, 0f, 7);
            _sim.React[i] = seq[s].kind; _sim.ReactT[i] = seq[s].t; _sim.ReactLen[i] = seq[s].kind == ReactKind.GetUp ? ZombieSim.GetUpTime : 3f;
        }
    }

    public override void _Process(double delta)
    {
        var cam = GetViewport().GetCamera3D();
        if (cam != null) _zr.Refresh(cam);
    }
}
