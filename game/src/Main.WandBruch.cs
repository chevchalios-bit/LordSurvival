using System.Collections.Generic;
using Godot;
using LordSurvival.Save;
using LordSurvival.World;

namespace LordSurvival;

/// <summary>Dynamischer Wandbruch im Spiel (Lord 15.12., Master v19 04d): Schutt-Knoten, Spielstand (Einschläge + liegender Schutt).</summary>
public partial class Main
{
    private WandSchutt _wandSchutt;

    private void WandBruchEinrichten()
    {
        WandBruch.Steine.LadenAusSpiel();
        _wandSchutt = new WandSchutt { Name = "WandSchutt" };
        _worldRoot.AddChild(_wandSchutt);
        Structure.Eingeschlagen -= WandBruchVfx;
        Structure.Eingeschlagen += WandBruchVfx;
    }

    /// <summary>Staub und Splitter je Baustoff (Lord 15.12. 22:34): Treffer-Ausstoß auf der Schlagseite, bei größerem Ausbruch eine Staubwolke mit Brocken,
    /// nach Durchbruch auch auf der Gegenseite. Vorhandene Effekte des VFX-Systems (VfxCatalog.Impact/Break je Oberfläche).</summary>
    private static void WandBruchVfx(Structure st, BruchErgebnis r)
    {
        var vfx = LordSurvival.Vfx.VfxSystem.I;
        if (vfx == null || r.Treffer < 0) return;
        var k = st.Pieces[r.Treffer];
        var kind = k.Block >= 0 ? Fracture.BreakOf((BMat)k.Block) : Fracture.BreakOf(k.Mat);
        var s = kind switch
        {
            Fracture.Break.Holz => LordSurvival.Vfx.Surface.Wood, Fracture.Break.Ziegel => LordSurvival.Vfx.Surface.Brick,
            Fracture.Break.Metall => LordSurvival.Vfx.Surface.Metal, _ => LordSurvival.Vfx.Surface.Concrete,
        };
        float groesse = Mathf.Max(0.3f, Mathf.Pow(r.SchuttVolumen, 1f / 3f) * 1.6f);
        vfx.Impact(r.E.Punkt, r.Normale, r.E.Richtung, s, Mathf.Clamp(0.3f + groesse, 0.3f, 1f));
        if (r.SchuttVolumen > 0.01f || r.E.Art == EinschlagArt.Explosion) vfx.Break(r.E.Punkt + r.Normale * 0.3f, s, groesse);
        if (r.Durch) vfx.Break(r.E.Punkt - r.Normale * 1.2f, s, groesse * 0.7f);
    }

    private void WandBruchSpeichern(SaveData d)
    {
        d.Einschlaege = new List<float[]>();
        d.Schutt = new List<float[]>();
        foreach (var st in _structs)
        {
            foreach (var e in st.Einschlaege) { var a = e.Speichern(); var r = new float[a.Length + 1]; r[0] = st.Id; a.CopyTo(r, 1); d.Einschlaege.Add(r); }
            foreach (var t in st.SchuttLiegt)
            {
                var q = t.Rot.GetRotationQuaternion();
                d.Schutt.Add(new[] { st.Id, t.Pos.X, t.Pos.Y, t.Pos.Z, q.X, q.Y, q.Z, q.W, t.Groesse.X, t.Groesse.Y, t.Groesse.Z, (float)t.Art, t.Block, t.Vorn ? 1 : 0 });
            }
        }
    }

    /// <summary>Vor PieceHp: Löcher aus der Einschlagliste wiederholen (gleiches Bruchbild, kein zweiter Schaden).</summary>
    private void WandBruchLaden(SaveData d, HashSet<Structure> touched)
    {
        if (d.Einschlaege != null)
            foreach (var a in d.Einschlaege)
            {
                if (a.Length < 10 || a[0] < 0 || a[0] >= _structs.Count) continue;
                var st = _structs[(int)a[0]];
                st.EinschlagSofort(Einschlag.Laden(a[1..]), wiederholen: true);
                touched.Add(st);
            }
        if (d.Schutt != null)
            foreach (var a in d.Schutt)
            {
                if (a.Length < 14 || a[0] < 0 || a[0] >= _structs.Count) continue;
                var st = _structs[(int)a[0]];
                st.SchuttLiegt.Add(new SchuttTeil(new Vector3(a[1], a[2], a[3]), new Vector3(a[8], a[9], a[10]), Vector3.Zero, new Basis(new Quaternion(a[4], a[5], a[6], a[7]).Normalized()), (Fracture.Break)(int)a[11], (int)a[12], a[13] > 0.5f));
            }
        if (_wandSchutt != null) foreach (var st in _structs) if (st.SchuttLiegt.Count > 0) _wandSchutt.Laden(st);
    }
}
