using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Vorschau des Wandbruchs für Spielbilder (docs/VORSCHAU.md, --klasse LordSurvival.World.WandBruchSchau): echte Spielblöcke, echte Löcher
/// über Structure.EinschlagSofort, Schutt ohne Physik ballistisch auf den Boden gelegt (gleiche Stücke wie im Spiel).
///   LS_WB_MAT   Baustoffe mit Komma (ziegel,beton,stahlbeton,holz,blech), je Wand 4×3 Blöcke, 6 m Abstand entlang x
///   LS_WB_ART   dynamit | rakete | zombie10 | hammer | schuss | dynamit2 (zweimal)   Standard dynamit
///   LS_WB_INNEN 1 = Schlag von der Rückseite (+z), sonst von vorn (−z)
/// Wandfläche vorn bei z = 0, Wand 1 m dick (bis z = 1), Boden y = 0.
/// </summary>
public partial class WandBruchSchau : Node3D
{
    private readonly List<Action> _vfxWieder = new();
    private int _bild;
    public override void _Process(double delta) { if (_vfxWieder.Count > 0 && ++_bild % 20 == 0) foreach (var a in _vfxWieder) a(); }

    public override void _Ready()
    {
        WandBruch.Steine.LadenAusSpiel();
        var mats = (System.Environment.GetEnvironmentVariable("LS_WB_MAT") ?? "ziegel").Split(',');
        string art = System.Environment.GetEnvironmentVariable("LS_WB_ART") ?? "dynamit";
        bool innen = System.Environment.GetEnvironmentVariable("LS_WB_INNEN") == "1";
        var schutt = new WandSchutt { Name = "WandSchutt" };
        AddChild(schutt);
        // LS_WB_VFX=1: Staub und Splitter des VFX-Threads mitfeuern (gleiche Zuordnung wie Main.WandBruchVfx)
        var vfx = System.Environment.GetEnvironmentVariable("LS_WB_VFX") == "1" ? new LordSurvival.Vfx.VfxSystem(null, new LordSurvival.Vfx.VfxSettings { ParticleCollision = true }) { WandBruchDrossel = false } : null;
        if (vfx != null) AddChild(vfx);
        for (int i = 0; i < mats.Length; i++)
        {
            if (!Enum.TryParse<BMat>(mats[i].Trim(), true, out var m)) continue;
            float x0 = (i - (mats.Length - 1) * 0.5f) * 6f - 2f;
            var st = new Structure(500 + i, "Wandbruch " + m, (ulong)(7 + i));
            int cube = Blocks.Find("cube"); if (cube < 0) cube = 0;
            for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++)
                st.Add(new Piece { Kind = PieceKind.Shaped, ShapeId = (ushort)cube, Mat = BaseBuilder.PieceMat(m), Block = (sbyte)m, C = new Vector3(x0 + x + 0.5f, y + 0.5f, 0.5f), S = Vector3.One, FloorY = 0, MaxHp = 1000f, Hp = 1000f });
            var dir = innen ? Vector3.Forward : Vector3.Back;
            float zf = innen ? 1f : 0f;
            var p = new Vector3(x0 + 2.1f, 1.45f, zf);
            var res = new List<BruchErgebnis>();
            switch (art)
            {
                case "rakete": res.Add(st.EinschlagSofort(Einschlag.Rakete(p, dir, 31 + i))); break;
                case "zombie10": for (int k = 0; k < 10; k++) res.Add(st.EinschlagSofort(Einschlag.Zombie(p + new Vector3(0.03f * (k % 3), -0.02f * (k % 2), 0), dir, 100 + k))); break;
                case "hammer": for (int k = 0; k < 6; k++) res.Add(st.EinschlagSofort(Einschlag.Vorschlaghammer(p + new Vector3(0.04f * (k % 3), -0.03f * (k % 2), 0), dir, 200 + k))); break;
                case "schuss": for (int k = 0; k < 8; k++) res.Add(st.EinschlagSofort(Einschlag.Schuss(p + new Vector3(0.25f * (k % 4) - 0.4f, 0.3f * (k / 4) - 0.15f, 0), dir, 4f, 300 + k))); break;
                case "dynamit2": res.Add(st.EinschlagSofort(Einschlag.Dynamit(p, dir, 21))); res.Add(st.EinschlagSofort(Einschlag.Dynamit(p + new Vector3(0.05f, -0.05f, 0), dir, 22))); break;
                default: res.Add(st.EinschlagSofort(Einschlag.Dynamit(p, dir, 21 + i))); break;
            }
            AddChild(st.Instantiate());
            schutt.HaufenZeigen(st);
            foreach (var r in res)
            {
                if (vfx != null && r.Treffer >= 0)
                {
                    var kind = Fracture.BreakOf(m);
                    var sf = kind switch { Fracture.Break.Holz => LordSurvival.Vfx.Surface.Wood, Fracture.Break.Ziegel => LordSurvival.Vfx.Surface.Brick, Fracture.Break.Metall => LordSurvival.Vfx.Surface.Metal, _ => LordSurvival.Vfx.Surface.Concrete };
                    Vector3? fuss = r.Schutt.Count > 0 ? r.Schutt[0].Pos with { Y = 0.05f } : null;
                    Action feuer = () => vfx.WandBruch(r.E.Punkt, r.Normale, r.E.Richtung, sf, kind == Fracture.Break.Stahlbeton, r.E.Energie, r.E.Art, r.Durch, r.SchuttVolumen, fuss);
                    feuer(); _vfxWieder.Add(feuer);   // LS_WB_VFX=1 feuert alle 20 Bilder neu: jede Aufnahme sieht einen jungen Ausstoß
                }
                GD.Print($"WANDBRUCH {m} {art}: Teile {r.Zuweisung.Count}, weg {r.Weg.Count}, Durchbruch {r.Durch}, Schutt {r.Schutt.Count} ({r.SchuttVolumen * 1000:0} l), {r.Millisekunden:0} ms");
                foreach (var t in r.Schutt)
                {
                    // ballistisch landen (ohne Physik): Flugzeit bis Boden, waagerecht weiter, auf die größte Fläche legen
                    float h = MathF.Max(0.05f, t.Pos.Y);
                    float vy = t.Geschw.Y, tf = (vy + MathF.Sqrt(vy * vy + 2 * 9.81f * h)) / 9.81f;
                    var land = t.Pos + new Vector3(t.Geschw.X, 0, t.Geschw.Z) * tf * 0.6f;
                    // nicht in der Wand liegen bleiben
                    if (land.Z > -0.05f && land.Z < 1.05f) land.Z = t.Vorn != innen ? -0.1f - t.Groesse.Z : 1.1f + t.Groesse.Z;
                    var g = t.Groesse;
                    var b = g.Y > g.X || g.Y > g.Z ? new Basis(Vector3.Forward, MathF.PI / 2) : Basis.Identity;
                    b = new Basis(Vector3.Up, t.Rot.GetEuler().Y) * b;
                    float dick = MathF.Min(g.X, MathF.Min(g.Y, g.Z));
                    float boden = MathF.Max(0f, WandSchutt.HaufenHoehe(st, land));
                    schutt.Zeigen(st, g, t.Block >= 0 ? 100 + t.Block : 0, new Transform3D(b, new Vector3(land.X, boden + dick * 0.45f, land.Z)));
                }
            }
        }
    }
}
