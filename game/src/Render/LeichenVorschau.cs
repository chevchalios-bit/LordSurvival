using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using LordSurvival.Actors;
using LordSurvival.Core;
using LordSurvival.Physics;
using LordSurvival.Vfx;
using LordSurvival.World;

namespace LordSurvival.Render;

/// <summary>
/// Bildfolge für Lord (15.12., Gegner-KI): Horde folgt dem Flussfeld durch eine Lücke in einer Ziegelmauer, zwei Mauerblöcke brechen
/// (Brocken im Körperpool), vorne Getroffene werden vom Schlag über die Hangkante gestoßen (Leichenkörper) und rutschen hinab.
/// Aufruf über SpielVorschau: --klasse LordSurvival.Render.LeichenVorschau --boden keiner --nur-eigene --kamera …
/// Schreibt je Bild ein PNG nach tests/results/bilder/vorschau/leichen_folge/ (30 Bilder je Spielsekunde).
/// </summary>
public partial class LeichenVorschau : Node3D
{
    private const float Dt = 1f / 30f, Dauer = 11f;
    private ZombieSim _sim;
    private ZombieRenderer _zr;
    private CorpsePhysics _cp;
    private Node3D _player;
    private readonly List<int> _horde = new();
    private readonly Dictionary<(int, int), MeshInstance3D> _wall = new();
    private float _t, _nextKill = 6.2f;
    private int _frame, _warm = 30;
    private bool _broke;
    private string _out;
    private static readonly Vector3 Ziel = new(0.5f, 0, 0.5f);

    private static float H(float x) => x <= 2f ? 0f : x >= 6f ? -2.6f : -(x - 2f) * 0.65f;   // Hangkante bei x = 2, 33°
    private static bool WallCell(int x, int z) => z == -6 && x >= -9 && x <= 2 && !(x == -3 || x == -2);

    public override void _Ready()
    {
        Engine.MaxPhysicsStepsPerFrame = 4;   // 4 × 1/120 s = ein Bild der Folge, egal wie langsam die Cloud zeichnet
        _out = Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), "..", "tests", "results", "bilder", "vorschau", "leichen_folge"));
        Directory.CreateDirectory(_out);
        foreach (var f in Directory.GetFiles(_out, "f_*.png")) File.Delete(f);
        SpielVorschau.Halten = () => _t < Dauer;
        if (Structure.Mats == null) Structure.InitMaterials();

        // Gelände mit Hang (Spielgelände-Material) und gleicher Kollision
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        const float S = 0.5f; const int N = 120;
        for (int zi = 0; zi < N; zi++)
            for (int xi = 0; xi < N; xi++)
            {
                Vector3 P(int i, int j) { float x = -30 + i * S, z = -30 + j * S; return new Vector3(x, H(x), z); }
                foreach (var (i, j) in new[] { (xi, zi), (xi + 1, zi), (xi, zi + 1), (xi + 1, zi), (xi + 1, zi + 1), (xi, zi + 1) })
                { st.SetColor(new Color(0, 0, 0, 1)); st.AddVertex(P(i, j)); }
            }
        st.GenerateNormals();
        var mesh = st.Commit();
        AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = Art.Terrain });
        var ground = new StaticBody3D { CollisionLayer = 1 };
        ground.AddChild(new CollisionShape3D { Shape = mesh.CreateTrimeshShape() });
        AddChild(ground);

        // Ziegelmauer 2 Blöcke hoch mit 2-m-Lücke
        var brick = Art.BlockMaterial(BMat.Ziegel);
        var box = new BoxMesh { Size = Vector3.One };
        for (int x = -9; x <= 2; x++)
            for (int y = 0; y < 2; y++)
                if (WallCell(x, -6))
                {
                    var m = new MeshInstance3D { Mesh = box, MaterialOverride = brick, Position = new Vector3(x + 0.5f, y + 0.5f, -5.5f) };
                    AddChild(m); _wall[(x, y)] = m;
                }

        // Zombies (VAT wie im Spiel) und Körperpool wie im Spiel (Standard 32 Leichen, 16 Brocken)
        var w = new WorldGen(new WorldConfig { Seed = "LORD-16" });
        _sim = new ZombieSim(w, new HordeDirector(w, w.SeedHash, 8));
        _sim.Flow.Sampler = (x, z) => WallCell(x, z) ? FlowField.Blocked : FlowField.Free;
        _zr = new ZombieRenderer();
        _zr.InitModels(_sim, ZombieVatSet.Load());
        AddChild(_zr);
        _player = new Node3D { Position = Ziel };
        AddChild(_player);
        _cp = CorpsePhysics.Create(_sim, 32, 16);
        _cp.Player = _player;
        AddChild(_cp);
        var rnd = new Random(11);
        for (int k = 0; k < 16; k++)
        {
            float x = -8.5f + (k % 8) * 1.3f + (float)rnd.NextDouble() * 0.4f, z = -13f + (k / 8) * 1.6f + (float)rnd.NextDouble() * 0.5f;
            int i = _sim.Spawn(x, z, rnd, ZState.Chase);
            _sim.Y[i] = 0; _sim.PX[i] = x; _sim.PY[i] = 0; _sim.PZ[i] = z; _sim.Heading[i] = 0;
            _horde.Add(i);
        }
        for (int k = 0; k < 600 && _sim.Flow.Rebuilds == 0; k++) _sim.Flow.Update(Ziel.X, Ziel.Z, 0.01f, 3000);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_warm > 0 || _t >= Dauer) return;
        float dt = (float)delta;
        // Horde: Richtung aus dem gemeinsamen Flussfeld, Abstand untereinander
        foreach (int i in _horde)
        {
            if (_sim.State[i] == ZState.Free) continue;
            _sim.PX[i] = _sim.X[i]; _sim.PZ[i] = _sim.Z[i];
            float dx = Ziel.X - _sim.X[i], dz = Ziel.Z - _sim.Z[i];
            if (dx * dx + dz * dz < 1.2f) { _sim.Moving[i] = 0; continue; }
            if (!_sim.Flow.TryDir(_sim.X[i], _sim.Z[i], out float fx, out float fz)) { float l = MathF.Sqrt(dx * dx + dz * dz); fx = dx / l; fz = dz / l; }
            float sx = 0, sz = 0;
            foreach (int j in _horde)
            {
                if (j == i || _sim.State[j] == ZState.Free) continue;
                float ox = _sim.X[i] - _sim.X[j], oz = _sim.Z[i] - _sim.Z[j], d2 = ox * ox + oz * oz;
                if (d2 < 0.64f && d2 > 1e-4f) { float d = MathF.Sqrt(d2); sx += ox / d * (0.8f - d); sz += oz / d * (0.8f - d); }
            }
            float v = 1.3f * _sim.Speed[i];
            _sim.X[i] += (fx * v + sx * 2f) * dt; _sim.Z[i] += (fz * v + sz * 2f) * dt;
            float want = MathF.Atan2(fx, fz);
            _sim.Heading[i] += Mathf.Wrap(want - _sim.Heading[i], -MathF.PI, MathF.PI) * MathF.Min(1f, dt * 6f);
            _sim.Moving[i] = 1f; _sim.Anim[i] += dt * (0.5f + 2.4f);
        }
        for (int c = 0; c < _sim.CorpseCount; c++) _sim.Corpses[c].Age += dt;
        _t += dt;
        // Mauer: zwei Blöcke an der Lücke brechen (wie Zombie-Schläge), Brocken im Material des Bauteils
        if (!_broke && _t > 3.2f)
        {
            _broke = true;
            int id = 9000;
            foreach (var (x, y) in new[] { (-4, 1), (-1, 1), (-4, 0) })
                if (_wall.Remove((x, y), out var m))
                {
                    m.Visible = false;
                    var pc = new Piece { Id = id++, Kind = PieceKind.Shaped, Block = (sbyte)BMat.Ziegel, Mat = Mat.Brick, C = m.Position, S = Vector3.One };
                    for (int b = 0; b < 3; b++) { pc.Id = id++; _cp.OnPieceBroken(null, pc); }
                }
        }
        // vorne: Getroffene fliegen vom Schlag weg Richtung Hang (+x)
        if (_t >= _nextKill)
        {
            _nextKill = _t + 0.45f;
            int best = -1; float bd = 9f;
            foreach (int i in _horde)
            {
                if (_sim.State[i] == ZState.Free) continue;
                float dx = _sim.X[i] - Ziel.X, dz = _sim.Z[i] - Ziel.Z, d2 = dx * dx + dz * dz;
                if (d2 < bd) { bd = d2; best = i; }
            }
            if (best >= 0)
            {
                var dir = new Vector3(1f, 0, 0.25f);
                _sim.Hit(best, HitZone.Chest, WoundType.Blunt, 90f, dir, new Random(best));
                _sim.Damage(best, 1e6f, new Vector3(_sim.X[best] - 1f, 0, _sim.Z[best]));
            }
        }
    }

    public override void _Process(double delta)
    {
        var cam = GetViewport().GetCamera3D();
        if (cam == null) return;
        _zr.Refresh(cam);
        if (_warm > 0) { _warm--; return; }
        if (_t >= Dauer) return;
        // zweite Einstellung ab dem ersten Schlag: näher an der Hangkante
        if (_t > 5.8f) cam.LookAtFromPosition(new Vector3(-3.5f, 2.6f, 6.5f), new Vector3(3.2f, -1.2f, -0.5f), Vector3.Up);
        var img = GetViewport().GetTexture().GetImage();
        img.SavePng(Path.Combine(_out, $"f_{_frame++:0000}.png"));
    }
}
