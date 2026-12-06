using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.World;

/// <summary>
/// Kamine (Board M2-29, Master v18 04d/08). Zwei Wege, eine Station (StationKind.Kamin, Bausatz „kamin“):
/// 1. Fertiger Kamin: gemauerter Kamin mit Sims und Schornsteinzug, frei aufstellbar wie das Lagerfeuer.
/// 2. Selbst gebaut aus Blöcken: Formblock „Kaminöffnung“ (Feuerraum, vorne offen, oben Rauchöffnung) und darüber
///    Formblöcke „Schornstein“ (hohler Schacht). Der Bausatz rastet dann in die Öffnung ein und wird nur noch als Feuerrost mit Glut gezeigt.
/// Verhalten wie das Lagerfeuer: Brennstoff (Holz, Holzkohle), Kochen mit Kochtopf, Glut-Licht, Wärme (Warmth).
/// Die Rezepte teilt der Kamin mit dem Lagerfeuer (Craft.RecipeKind).
/// </summary>
public static class Fireplace
{
    public const string Kit = "kamin";
    /// <summary>Formen im Blockkatalog (am Ende von Blocks.Shapes angehängt).</summary>
    public const BShape OpeningShape = BShape.Kaminoeffnung, ChimneyShape = BShape.Schornstein;

    // ------------------------------------------------------------------ Blöcke

    /// <summary>Offene Seite der Kaminöffnung in Weltrichtung (Rot 0: −z).</summary>
    public static Vector3 OpeningNormal(int rot)
    {
        var p = Blocks.Rotate(new Vector3(0.5f, 0, -0.5f), rot) - new Vector3(0.5f, 0, 0.5f);
        return new Vector3(MathF.Round(p.X), 0, MathF.Round(p.Z));
    }

    /// <summary>Zahl der Schornsteinblöcke direkt über der Öffnung und ob der Zug oben frei endet.</summary>
    public static (int height, bool draws) Draft(IEnumerable<BuildRec> recs, (int x, int y, int z) opening)
    {
        var cells = new Dictionary<(int, int, int), BShape>();
        foreach (var r in recs) if (r.Alive) cells[(r.X, r.Y, r.Z)] = r.Shape;
        int h = 0;
        while (cells.TryGetValue((opening.x, opening.y + 1 + h, opening.z), out var s) && s == ChimneyShape) h++;
        bool open = !cells.ContainsKey((opening.x, opening.y + 1 + h, opening.z));
        return (h, h > 0 && open);
    }

    /// <summary>Kaminöffnung in der Nähe eines Aufstellpunkts (≤ 1,6 m waagerecht, ≤ 1,5 m Höhenunterschied).</summary>
    public static BuildRec OpeningNear(IEnumerable<BuildRec> recs, Vector3 p)
    {
        BuildRec best = null; float bd = 1.6f;
        foreach (var r in recs)
        {
            if (!r.Alive || r.Shape != OpeningShape) continue;
            var c = new Vector3((r.X + 0.5f) * BaseBuilder.Cell, r.Y * BaseBuilder.Cell, (r.Z + 0.5f) * BaseBuilder.Cell);
            if (MathF.Abs(c.Y - p.Y) > 1.5f) continue;
            float d = new Vector2(c.X - p.X, c.Z - p.Z).Length();
            if (d < bd) { bd = d; best = r; }
        }
        return best;
    }

    /// <summary>Kaminöffnung genau am Standort einer Station (nach Laden, beim Aufbau des Modells).</summary>
    public static BuildRec OpeningAt(IEnumerable<BuildRec> recs, StationState st)
    {
        var (x, y, z) = BaseBuilder.CellOf(new Vector3(st.X, st.Y + 0.05f, st.Z));
        foreach (var r in recs) if (r.Alive && r.Shape == OpeningShape && r.X == x && r.Z == z && (r.Y == y || r.Y == y - 1)) return r;
        return null;
    }

    /// <summary>
    /// Einhängepunkt Main.PlaceStation: Kamin-Bausatz rastet in eine nahe Kaminöffnung ein (Mitte des Feuerraums, Blick aus der Öffnung).
    /// Gibt einen Hinweis zum Rauchabzug zurück (oder null).
    /// </summary>
    public static string Snap(BaseBuilder b, StationState st)
    {
        if (st.Kind != StationKind.Kamin || b == null) return null;
        var r = OpeningNear(b.Recs, new Vector3(st.X, st.Y, st.Z));
        if (r == null) return null;
        var n = OpeningNormal(r.Rot);
        st.X = (r.X + 0.5f) * BaseBuilder.Cell + n.X * 0.08f;
        st.Z = (r.Z + 0.5f) * BaseBuilder.Cell + n.Z * 0.08f;
        st.Y = r.Y * BaseBuilder.Cell + HearthTop;
        st.Yaw = MathF.Atan2(n.X, n.Z);
        var (h, draws) = Draft(b.Recs, (r.X, r.Y, r.Z));
        return draws ? $"Feuerrost in die Kaminöffnung gesetzt. Der Schornstein ({h} m) zieht."
             : h == 0 ? "Feuerrost in die Kaminöffnung gesetzt. Ohne Schornstein darüber zieht der Rauch in den Raum."
             : "Feuerrost in die Kaminöffnung gesetzt. Der Schornstein ist oben verschlossen, der Rauch zieht nicht ab.";
    }

    /// <summary>Oberkante der Herdplatte in der Kaminöffnung (siehe Blocks.Shapes).</summary>
    public const float HearthTop = 0.1f;

    /// <summary>Bauplan für Kamine in Häusern der Welt (Welt-Designer, W3): Öffnung im Erdgeschoss, Schornstein bis über das Dach.</summary>
    public static List<(int dx, int dy, int dz, BShape shape, int rot)> BlockPlan(int rot, int chimneyCells)
    {
        var o = new List<(int, int, int, BShape, int)> { (0, 0, 0, OpeningShape, rot) };
        for (int k = 1; k <= chimneyCells; k++) o.Add((0, k, 0, ChimneyShape, rot));
        return o;
    }

    // ------------------------------------------------------------------ Wärme (für das spätere Temperatursystem, Kapitel 05)

    /// <summary>Wärme 0..1 an einem Punkt: Kamin wärmt weiter und gleichmäßiger als das Lagerfeuer, nur solange es brennt.</summary>
    public static float Warmth(StationState st, Vector3 p)
    {
        if (st.Removed || !Craft.IsFire(st.Kind) || (st.Burn <= 0 && st.Queue.Count == 0)) return 0f;
        float d = new Vector3(st.X, st.Y, st.Z).DistanceTo(p);
        var (full, zero) = st.Kind == StationKind.Kamin ? (2.5f, 7f) : (1.5f, 5f);
        return Math.Clamp((zero - d) / (zero - full), 0f, 1f);
    }

    // ------------------------------------------------------------------ Modell

    private static StandardMaterial3D _soot, _iron, _ember;

    /// <summary>
    /// Modell und Interaktion (Einhängepunkt Main.BuildStation). Vorne = +z lokal (wie die anderen Stationen).
    /// Steht der Bausatz in einer Kaminöffnung, nur Feuerrost, Scheite und Glut; sonst der ganze gemauerte Kamin.
    /// Das Licht heißt „Glut“, damit Main.UpdateStationLight es schaltet.
    /// </summary>
    public static Interactable Build(Node root, InteractWorld iw, StationState st, BaseBuilder b)
    {
        _soot ??= new StandardMaterial3D { AlbedoColor = new Color(0.07f, 0.065f, 0.06f), Roughness = 1f };
        _iron ??= new StandardMaterial3D { AlbedoColor = new Color(0.16f, 0.16f, 0.17f), Metallic = 0.8f, Roughness = 0.6f };
        _ember ??= new StandardMaterial3D { AlbedoColor = new Color(0.22f, 0.12f, 0.08f), Roughness = 0.9f };
        var pos = new Vector3(st.X, st.Y, st.Z);
        bool insert = b != null && OpeningAt(b.Recs, st) != null;
        Interactable it;
        if (insert)
        {
            // Feuerrost in der selbst gebauten Öffnung (Kollision nur der Rost, die Mauer liefert der Block)
            it = iw.Create(root, IKind.Station, pos, st.Yaw, new Vector3(0, 0.08f, 0), new Vector3(0.56f, 0.16f, 0.4f), _iron, "Kamin");
            AddGrate(it.Pivot, 0f);
        }
        else
        {
            var brick = Art.BlockMaterial(BMat.Ziegel);
            // Grundkörper = Kollision (Feuerraum + Wangen), sichtbar sind die Einzelteile darunter
            it = iw.Create(root, IKind.Station, pos, st.Yaw, new Vector3(0, 0.55f, -0.05f), new Vector3(1.5f, 1.1f, 0.7f), brick, "Kamin");
            foreach (var mi in it.Body.GetChildren()) if (mi is MeshInstance3D m) m.Visible = false;
            it.Body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.95f, 1.5f, 0.5f) }, Position = new Vector3(0, 1.3f, -0.1f) });   // Schornsteinzug
            var p = it.Pivot;
            void Box(Vector3 c, Vector3 s, Material m) => p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = s, Material = m }, Position = c });
            Box(new Vector3(0, 0.04f, 0.12f), new Vector3(1.7f, 0.08f, 0.55f), brick);            // Herdplatte vor dem Kamin
            Box(new Vector3(-0.6f, 0.55f, -0.05f), new Vector3(0.3f, 1.0f, 0.7f), brick);          // Wange links
            Box(new Vector3(0.6f, 0.55f, -0.05f), new Vector3(0.3f, 1.0f, 0.7f), brick);           // Wange rechts
            Box(new Vector3(0, 0.55f, -0.33f), new Vector3(0.9f, 1.0f, 0.14f), brick);             // Rückwand
            Box(new Vector3(0, 0.55f, -0.24f), new Vector3(0.88f, 0.98f, 0.02f), _soot);           // verrußte Innenseite
            Box(new Vector3(0, 0.12f, -0.05f), new Vector3(0.9f, 0.04f, 0.56f), _soot);            // Aschebett
            Box(new Vector3(0, 0.95f, -0.05f), new Vector3(0.9f, 0.2f, 0.7f), brick);              // Sturz
            Box(new Vector3(0, 1.1f, 0.0f), new Vector3(1.7f, 0.08f, 0.85f), Art.Wood);            // Sims
            Box(new Vector3(0, 1.85f, -0.1f), new Vector3(0.95f, 1.45f, 0.5f), brick);             // Schornsteinzug bis unter die Decke
            AddGrate(p, 0.14f);
        }
        it.Pivot.AddChild(new OmniLight3D { Name = "Glut", Position = new Vector3(0, insert ? 0.45f : 0.55f, 0.15f), LightColor = new Color(1f, 0.55f, 0.25f), LightEnergy = 0f, OmniRange = insert ? 6.5f : 7.5f, ShadowEnabled = false });
        return it;
    }

    private static void AddGrate(Node3D p, float y)
    {
        for (int k = 0; k < 4; k++)
            p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.03f, 0.03f, 0.36f), Material = _iron }, Position = new Vector3(-0.21f + k * 0.14f, y + 0.1f, -0.05f) });
        p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.03f, 0.03f), Material = _iron }, Position = new Vector3(0, y + 0.1f, 0.12f) });
        p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.36f, 0.04f, 0.26f), Material = _ember }, Position = new Vector3(0, y + 0.05f, -0.05f) });
        for (int k = 0; k < 3; k++)
            p.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.045f, BottomRadius = 0.05f, Height = 0.42f, RadialSegments = 8, Material = Art.Wood }, Position = new Vector3(-0.1f + k * 0.1f, y + 0.16f + (k == 1 ? 0.07f : 0f), -0.05f), Rotation = new Vector3(0, 0.3f * (k - 1), MathF.PI / 2) });
    }
}
