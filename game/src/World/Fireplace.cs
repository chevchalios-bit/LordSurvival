using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.World;

/// <summary>
/// Kamine (Board M2-29, Master v18 04d/08). Zwei Wege, eine Station (StationKind.Kamin, Bausatz „kamin“):
/// 1. Fertiger Kamin: gemauerter Kamin 2,0 × 2,0 × 1,4 m mit Sims, Feuerraum 1,1 × 1,1 × 1,0 m um eine freie Rasterzelle (Feuer 1×1 Block).
/// 2. Selbst gebaut aus Blöcken: freie 1-m-Zelle mit Rückwand und Wangen aus beliebigen Blöcken, darüber Rauchfang oder Schornstein.
///    Der Bausatz rastet in die Zelle ein und wird nur noch als Feuer (Rost, Scheite, Glut, auf Blockgröße) gezeigt.
/// Verhalten wie das Lagerfeuer: Brennstoff (Holz, Holzkohle), Kochen mit Kochtopf, Glut-Licht, Wärme (Warmth).
/// Die Rezepte teilt der Kamin mit dem Lagerfeuer (Craft.RecipeKind).
/// </summary>
public static class Fireplace
{
    public const string Kit = "kamin";
    /// <summary>Formen im Blockkatalog (am Ende von Blocks.Shapes angehängt).</summary>
    public const BShape OpeningShape = BShape.Kaminoeffnung, ChimneyShape = BShape.Schornstein;
    /// <summary>
    /// Lord 9.12.: Das Feuer ist ein 1×1-Block (wie im Vorbild). Feuerplatz ist deshalb eine freie Rasterzelle (1 × 1 × 1 m, ohne Kollision),
    /// der Kamin ist der Mantel darum: Wangen und Rückwand aus beliebigen Blöcken, darüber Rauchfang („rauchfang“ aus dem Formkatalog)
    /// oder direkt ein Schornstein. Die kleine Kaminöffnung (BShape 12) ist nur noch Zierkamin und kein Feuerplatz mehr (Ober-QS-Regel 1–5).
    /// </summary>
    public static int HoodShapeId => _hood ??= Blocks.Find("rauchfang");
    private static int? _hood;
    public static bool IsHood(BShape s) => HoodShapeId >= 0 && (int)s == HoodShapeId;

    // ------------------------------------------------------------------ Blöcke

    /// <summary>Offene Seite einer gedrehten Form in Weltrichtung (Rot 0: −z), gleiche Regel für Kaminöffnung und Rauchfang.</summary>
    public static Vector3 OpeningNormal(int rot)
    {
        var p = Blocks.Rotate(new Vector3(0.5f, 0, -0.5f), rot) - new Vector3(0.5f, 0, 0.5f);
        return new Vector3(MathF.Round(p.X), 0, MathF.Round(p.Z));
    }

    /// <summary>Feuerzelle: freie Rasterzelle unter Rauchfang oder Schornstein, mit offener Seite n (zum Raum).</summary>
    public readonly record struct FireCell(int X, int Y, int Z, Vector3 N);

    private static Dictionary<(int, int, int), BuildRec> Cells(IEnumerable<BuildRec> recs)
    {
        var d = new Dictionary<(int, int, int), BuildRec>();
        foreach (var r in recs) if (r.Alive) d[(r.X, r.Y, r.Z)] = r;
        return d;
    }

    private static readonly (int dx, int dz)[] Sides = { (0, -1), (1, 0), (0, 1), (-1, 0) };

    /// <summary>Alle Feuerzellen: Zelle frei, darüber Rauchfang (offene Seite = dessen Vorderseite) oder Schornstein (offene Seite = einzige freie Nachbarseite).</summary>
    public static List<FireCell> FireCells(IEnumerable<BuildRec> recs)
    {
        var cells = Cells(recs);
        var o = new List<FireCell>();
        foreach (var r in cells.Values)
        {
            bool hood = IsHood(r.Shape);
            if (!hood && r.Shape != ChimneyShape) continue;
            var c = (r.X, r.Y - 1, r.Z);
            if (cells.ContainsKey(c)) continue;   // Feuerplatz muss frei sein
            if (hood) { o.Add(new FireCell(c.Item1, c.Item2, c.Item3, OpeningNormal(r.Rot))); continue; }
            Vector3? n = null; int free = 0;
            foreach (var (dx, dz) in Sides)
                if (!cells.ContainsKey((c.Item1 + dx, c.Item2, c.Item3 + dz))) { free++; n = new Vector3(dx, 0, dz); }
            if (free == 1) o.Add(new FireCell(c.Item1, c.Item2, c.Item3, n.Value));
        }
        return o;
    }

    /// <summary>Zahl der Schornsteinblöcke über der Feuerzelle (über einem Rauchfang gezählt) und ob der Zug oben frei endet (Deckelblock verschließt, Abdeckplatte nicht).</summary>
    public static (int height, bool draws) Draft(IEnumerable<BuildRec> recs, (int x, int y, int z) fire)
    {
        var cells = Cells(recs);
        int y = fire.y + 1;
        if (cells.TryGetValue((fire.x, y, fire.z), out var hr) && IsHood(hr.Shape)) y++;
        int h = 0;
        while (cells.TryGetValue((fire.x, y + h, fire.z), out var s) && s.Shape == ChimneyShape) h++;
        // oben frei, oder Abdeckplatte (Platte direkt auf dem Schornsteinkopf, Rauch tritt seitlich aus; Bau/Welt-QS 9.12.)
        bool open = !cells.TryGetValue((fire.x, y + h, fire.z), out var cap) || cap.Shape == BShape.Platte;
        return (h, h > 0 && open);
    }

    /// <summary>Feuerzelle in der Nähe eines Aufstellpunkts (≤ 1,6 m waagerecht, ≤ 1,5 m Höhenunterschied).</summary>
    public static FireCell? FireCellNear(IEnumerable<BuildRec> recs, Vector3 p)
    {
        FireCell? best = null; float bd = 1.6f;
        foreach (var f in FireCells(recs))
        {
            var c = new Vector3((f.X + 0.5f) * BaseBuilder.Cell, f.Y * BaseBuilder.Cell, (f.Z + 0.5f) * BaseBuilder.Cell);
            if (MathF.Abs(c.Y - p.Y) > 1.5f) continue;
            float d = new Vector2(c.X - p.X, c.Z - p.Z).Length();
            if (d < bd) { bd = d; best = f; }
        }
        return best;
    }

    /// <summary>Feuerzelle genau am Standort einer Station (nach Laden, beim Aufbau des Modells).</summary>
    public static FireCell? FireCellAt(IEnumerable<BuildRec> recs, StationState st)
    {
        var (x, y, z) = BaseBuilder.CellOf(new Vector3(st.X, st.Y + 0.05f, st.Z));
        foreach (var f in FireCells(recs)) if (f.X == x && f.Y == y && f.Z == z) return f;
        return null;
    }

    /// <summary>
    /// Einhängepunkt Main.PlaceStation: der Kamin-Bausatz (Feuer 1×1) rastet in eine nahe Feuerzelle ein (Zellmitte, Blick aus der Öffnung).
    /// Ohne Feuerzelle wird der gemauerte Kamin am Raster ausgerichtet (Feuerraum = eine Rasterzelle, 90°-Drehung), damit ein Feuer-Block hineinpasst.
    /// Gibt einen Hinweis zum Rauchabzug zurück (oder null).
    /// </summary>
    public static string Snap(BaseBuilder b, StationState st)
    {
        if (st.Kind != StationKind.Kamin) return null;
        var f = b == null ? null : FireCellNear(b.Recs, new Vector3(st.X, st.Y, st.Z));
        if (f is not FireCell c)
        {
            float cell = BaseBuilder.Cell;
            st.X = (MathF.Floor(st.X / cell) + 0.5f) * cell;
            st.Z = (MathF.Floor(st.Z / cell) + 0.5f) * cell;
            st.Yaw = MathF.Round(st.Yaw / (MathF.PI / 2)) * (MathF.PI / 2);
            return null;
        }
        st.X = (c.X + 0.5f) * BaseBuilder.Cell;
        st.Z = (c.Z + 0.5f) * BaseBuilder.Cell;
        st.Y = c.Y * BaseBuilder.Cell;
        st.Yaw = MathF.Atan2(c.N.X, c.N.Z);
        var (h, draws) = Draft(b.Recs, (c.X, c.Y, c.Z));
        return draws ? $"Feuer in den Kamin gesetzt. Der Schornstein ({h} m) zieht."
             : h == 0 ? "Feuer in den Kamin gesetzt. Ohne Schornstein darüber zieht der Rauch in den Raum."
             : "Feuer in den Kamin gesetzt. Der Schornstein ist oben verschlossen, der Rauch zieht nicht ab.";
    }

    /// <summary>
    /// Bauplan für Kamine in Häusern der Welt (Welt-/POI-Designer): Feuerzelle frei, Wangen und Rückwand als Blöcke,
    /// Herdstein darunter, darüber Rauchfang (falls im Katalog), Schornstein bis über das Dach und Abdeckplatte. rot = Drehung des Rauchfangs (offene Seite OpeningNormal(rot)).
    /// </summary>
    public static List<(int dx, int dy, int dz, BShape shape, int rot)> BlockPlan(int rot, int chimneyCells)
    {
        var n = OpeningNormal(rot);
        int nx = (int)n.X, nz = (int)n.Z;
        var o = new List<(int, int, int, BShape, int)>
        {
            (-nx, 0, -nz, BShape.Block, 0),          // Rückwand
            (nz, 0, -nx, BShape.Block, 0),           // Wangen
            (-nz, 0, nx, BShape.Block, 0),
        };
        o.Add((0, -1, 0, BShape.Block, 0));          // Herdstein unter der Feuerzelle (Bau/Welt-QS 9.12.: kein Gras im Feuer)
        int y = 1;
        if (HoodShapeId >= 0) o.Add((0, y++, 0, (BShape)HoodShapeId, rot));
        for (int k = 0; k < chimneyCells; k++) o.Add((0, y + k, 0, ChimneyShape, rot));
        if (chimneyCells > 0) o.Add((0, y + chimneyCells, 0, BShape.Platte, 0));   // Abdeckplatte auf dem Schornsteinkopf, Zug bleibt frei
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

    /// <summary>Ein Teil des fertigen Kamins (lokal, vorne = +z). Mat: z Ziegel, h Holz, r Ruß, a Asche. Collide = trägt Kollision (genau das Sichtteil).</summary>
    public readonly record struct Part(Vector3 Center, Vector3 Size, char Mat, bool Collide, string Name);

    /// <summary>Fertiger Kamin: jedes tragende Sichtteil hat genau eine gleich große Kollisionsform (keine Würfelhülle, Feuerraum offen).</summary>
    /// <summary>Hülle von Feuerrost und Scheiten (Rost auf Höhe 0): Kollision des Einsatzes.</summary>
    public static readonly Vector3 GrateCenter = new(0, 0.14f, -0.05f), GrateSize = new(0.5f, 0.28f, 0.37f);

    /// <summary>
    /// Fertiger Kamin 2,0 × 2,0 × 1,4 m (Lord 9.12. „Feuer 1x1 Block“, Ober-QS-Regel 3): Pivot = Boden der Feuerzelle (Mitte),
    /// Feuerraum innen 1,1 breit × 1,1 hoch × 1,0 tief (x ±0,55, y 0..1,1, z −0,5..0,5), Herd bündig mit dem Boden.
    /// In die Zelle ragt keine Kollision außer dem Feuerrost, ein Feuer-Block (1 × 1 × 1 m) passt hinein.
    /// </summary>
    public static readonly Part[] PrefabParts =
    {
        new(new Vector3(0, 0.01f, 0.75f), new Vector3(2.0f, 0.02f, 0.5f), 'z', true, "Herdplatte"),
        new(new Vector3(-0.775f, 0.55f, 0), new Vector3(0.45f, 1.1f, 1.0f), 'z', true, "Wange links"),
        new(new Vector3(0.775f, 0.55f, 0), new Vector3(0.45f, 1.1f, 1.0f), 'z', true, "Wange rechts"),
        new(new Vector3(0, 0.55f, -0.65f), new Vector3(2.0f, 1.1f, 0.3f), 'z', true, "Rückwand"),
        new(new Vector3(0, 1.275f, -0.15f), new Vector3(2.0f, 0.35f, 1.3f), 'z', true, "Sturz"),
        new(new Vector3(0, 1.76f, -0.5f), new Vector3(1.5f, 0.48f, 0.6f), 'z', true, "Schornsteinzug"),
        new(new Vector3(0, 1.485f, 0.225f), new Vector3(2.16f, 0.07f, 0.85f), 'h', true, "Simsbrett"),
        new(new Vector3(0, 1.425f, 0.55f), new Vector3(2.04f, 0.05f, 0.1f), 'h', true, "Simsleiste"),
        new(new Vector3(-0.8f, 1.28f, 0.57f), new Vector3(0.14f, 0.24f, 0.14f), 'h', true, "Konsole links"),
        new(new Vector3(0.8f, 1.28f, 0.57f), new Vector3(0.14f, 0.24f, 0.14f), 'h', true, "Konsole rechts"),
        // Oberflächen im Feuerraum (2 cm, nur Optik, außerhalb der 1-m-Zelle)
        new(new Vector3(0, 0.55f, -0.49f), new Vector3(1.1f, 1.1f, 0.02f), 'r', false, "Ruß Rückwand"),   // vor der Ziegelfläche (−0,50), kein Z-Kampf
        new(new Vector3(-0.54f, 0.55f, 0), new Vector3(0.02f, 1.1f, 1.0f), 'r', false, "Ruß Wange links"),
        new(new Vector3(0.54f, 0.55f, 0), new Vector3(0.02f, 1.1f, 1.0f), 'r', false, "Ruß Wange rechts"),
        new(new Vector3(0, 1.09f, 0), new Vector3(1.1f, 0.02f, 1.0f), 'r', false, "Ruß Sturz"),
        new(new Vector3(0, 0.006f, 0), new Vector3(0.9f, 0.012f, 0.8f), 'a', false, "Aschebett"),
    };

    /// <summary>Größe des Feuers (Rost, Scheite, Glut) gegenüber dem alten 0,5-m-Rost: füllt den 1-m-Feuerplatz wie ein Block.</summary>
    public const float FireScale = 1.9f;   // Rost 0,95 m breit = Maßstab Ø ≤ 0,95 m (2,5 cm Rand je Seite)
    /// <summary>Lage des Rost-Knotens (Pivot-Raum): Rostmitte genau über der Zellmitte.</summary>
    public static Vector3 GratePos => new(0, 0, 0.05f * FireScale);
    /// <summary>Kollision des Feuers (Rost und Scheite) im Pivot-Raum, liegt ganz in der Feuerzelle.</summary>
    public static Vector3 FireCollCenter => GratePos + GrateCenter * FireScale;
    public static Vector3 FireCollSize => GrateSize * FireScale;


    private static StandardMaterial3D _iron, _ember, _charred, _glow;
    private static ImageTexture _firebrick;
    /// <summary>Restlicht im Feuerraum (Ersatz für Streulicht ohne GI) je Einheit Umgebungslicht; Tag ≈ 1, Nacht ≈ 0,08.</summary>
    public const float RestlichtJeUmgebung = 0.024f;   // 1-m-Feuerraum ist offener und heller als der alte 0,6-m-Raum (Abgleich Rückwand Median 18–30 bei Tag)
    private static float Restlicht = RestlichtJeUmgebung;
    /// <summary>Scheite im Restlicht dunkler als die Schamottwand (Holzkohle; Bild-QS 9.12.: Scheite wirkten hellgrau).</summary>
    private const float ScheitRest = 0.27f;
    /// <summary>Kalte Scheite (Rinde, teils verkohlt) im Restlicht: Rinde ist heller als Holzkohle.</summary>
    private const float RindeRest = 0.4f;
    private static StandardMaterial3D _bark;
    /// <summary>Scheite sind ×FireScale vergrößert: Textur entsprechend öfter kacheln, damit Risse und Schollen echte Größe behalten (rundum ganzzahlig).</summary>
    private static Vector3 LogUv => new(MathF.Round(FireScale), FireScale, 1f);
    public static void SetRestlicht(float ambient)
    {
        float e = RestlichtJeUmgebung * Mathf.Max(ambient, 0f);
        if (Mathf.Abs(e - Restlicht) < 0.0005f) return;
        Restlicht = e;
        foreach (var lm in _liners.Values) lm.SetShaderParameter("rest", e);
        if (_charred != null) _charred.EmissionEnergyMultiplier = e * ScheitRest;
        if (_bark != null) _bark.EmissionEnergyMultiplier = e * RindeRest;
        _endgrain?.SetShaderParameter("rest", e);
    }
    private static Material _sootFloor;

    /// <summary>
    /// Modell und Interaktion (Einhängepunkt Main.BuildStation). Vorne = +z lokal (wie die anderen Stationen).
    /// Steht der Bausatz in einer Kaminöffnung, nur Feuerrost, Scheite und Glut; sonst der ganze gemauerte Kamin.
    /// Das Licht heißt „Glut“, damit Main.UpdateStationLight es schaltet.
    /// </summary>
    public static Interactable Build(Node root, InteractWorld iw, StationState st, BaseBuilder b)
    {
        // Feuerraum: Schamotte (graues Steinmaterial) verrußt, dunkelgrau, oben zur Decke und zum Sturz hin fast schwarz
        _sootFloor ??= Sooted(Art.BlockMaterial(BMat.Beton), new Color(0.32f, 0.3f, 0.28f)); // Aschebett/Herdboden
        _iron ??= new StandardMaterial3D { AlbedoColor = new Color(0.17f, 0.155f, 0.15f), AlbedoTexture = Art.Noise(0.06f, 4, false, 37), Metallic = 0.7f, Roughness = 0.75f,
            RoughnessTexture = Art.Noise(0.09f, 3, false, 38), Uv1Triplanar = true, Uv1Scale = new Vector3(4, 4, 4) };   // Gusseisen, Zunder und Flugrost fleckig
        _ember ??= new StandardMaterial3D { AlbedoColor = new Color(0.32f, 0.3f, 0.28f), AlbedoTexture = Art.Noise(0.05f, 5, false, 31), NormalEnabled = true, NormalTexture = Art.Noise(0.05f, 5, true, 32), Roughness = 1f, Uv1Triplanar = true, Uv1Scale = new Vector3(6, 6, 6) };   // graue Asche, körnig
        // angekohlte Scheite: Rinde mit Längsrissen, schwarzbraun (Rauschtextur, längs gestreckt)
        // Holzkohle grauschwarz mit Rissen; dasselbe Restlicht wie der Feuerraum, sonst sind die Scheite kalt in der Nische reines Schwarz
        if (_charred == null)
        {
            var cc = Charcoal();
            _charred = new StandardMaterial3D { AlbedoTexture = cc, Roughness = 0.95f, NormalEnabled = true, NormalTexture = _charcoalNormal, NormalScale = 1.2f,
                EmissionEnabled = true, EmissionTexture = cc, Emission = new Color(0.9f, 0.9f, 0.9f), EmissionEnergyMultiplier = Restlicht * ScheitRest, Uv1Scale = LogUv };
        }
        if (_bark == null)
        {
            var bt = BarkCharred();
            _bark = new StandardMaterial3D { AlbedoTexture = bt, Roughness = 0.9f, NormalEnabled = true, NormalTexture = _barkNormal, NormalScale = 1.4f,
                EmissionEnabled = true, EmissionTexture = bt, Emission = new Color(0.9f, 0.9f, 0.9f), EmissionEnergyMultiplier = Restlicht * RindeRest,
                Uv1Scale = new Vector3(MathF.Round(FireScale), 1f, 1f) };   // v = ganze Scheitlänge (verkohlte Enden), rundum ganzzahlig
        }
        // Glutrisse und glühende Kohle: nur bei Feuer sichtbar (Kinder von GlutLicht)
        if (_glow == null)
        {
            // Risse: Rauschen, nur die hellsten Adern deckend (Alpha-Schnitt), damit die Kohle dazwischen schwarz bleibt
            var cracks = Art.Noise(0.035f, 3, false, 35);
            cracks.ColorRamp = new Gradient { Offsets = new[] { 0f, 0.58f, 0.64f, 1f }, Colors = new[] { new Color(1, 1, 1, 0), new Color(1, 1, 1, 0), new Color(1, 0.8f, 0.6f, 1), new Color(1, 1, 1, 1) } };
            _glow = new StandardMaterial3D { AlbedoColor = new Color(0.1f, 0.04f, 0.02f), AlbedoTexture = cracks, Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor, AlphaScissorThreshold = 0.75f,
                EmissionEnabled = true, Emission = new Color(1f, 0.3f, 0.05f), EmissionEnergyMultiplier = 0.9f, Roughness = 1f, Uv1Triplanar = true, Uv1Scale = new Vector3(5, 5, 5) };
        }
        var pos = new Vector3(st.X, st.Y, st.Z);
        var cell = b != null ? FireCellAt(b.Recs, st) : null;
        bool insert = cell != null;
        Interactable it;
        float S = FireScale;
        if (insert)
        {
            // Feuer-Block in der selbst gebauten Feuerzelle (Kollision nur Rost und Scheite, die Mauer liefern die Blöcke)
            it = iw.Create(root, IKind.Station, pos, st.Yaw, FireCollCenter, FireCollSize, _iron, "Kamin");
            foreach (var mi in it.Body.GetChildren()) if (mi is MeshInstance3D m) m.Visible = false;   // nur Kollision, sichtbar ist der Rost
            // Feuerraum innen verrußt, nur dort, wo ein Block anliegt (Rückwand, Wangen)
            var pv = it.Pivot;
            var wall = Liner(0.5f, 0.3f, 1.0f, 0.1f);   // verrußt ab Handhöhe über dem Rost
            var cells = Cells(b.Recs);
            var basis = new Basis(Vector3.Up, st.Yaw);
            foreach (var (local, at, size) in new[] {
                (new Vector3(0, 0, -1), new Vector3(0, 0.5f, -0.495f), new Vector3(1.0f, 1.0f, 0.01f)),
                (new Vector3(-1, 0, 0), new Vector3(-0.495f, 0.5f, 0), new Vector3(0.01f, 1.0f, 1.0f)),
                (new Vector3(1, 0, 0), new Vector3(0.495f, 0.5f, 0), new Vector3(0.01f, 1.0f, 1.0f)) })
            {
                var w = basis * local;
                var c = cell.Value;
                if (cells.ContainsKey((c.X + (int)MathF.Round(w.X), c.Y, c.Z + (int)MathF.Round(w.Z))))
                    pv.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = wall }, Position = at });
            }
            pv.AddChild(SootPlume(new Vector3(0, 1.125f, 0.505f), new Vector2(1.0f, 0.25f)));   // Rußfahne am Rauchfang
        }
        else
        {
            var brick = Art.BlockMaterial(BMat.Ziegel);
            // nur Kollision (Teile unten), der Körper selbst bleibt unsichtbar und ohne eigene Hülle
            it = iw.Create(root, IKind.Station, pos, st.Yaw, Vector3.Zero, new Vector3(0.1f, 0.1f, 0.1f), brick, "Kamin");
            foreach (var c in it.Body.GetChildren()) { it.Body.RemoveChild(c); c.QueueFree(); }
            var p = it.Pivot;
            var oak = Oak();   // Eichenbalken mit durchlaufender Maserung (Gebäudeholz zeigte Kachelfugen)
            foreach (var part in PrefabParts)
            {
                var m = part.Mat switch { 'z' => brick, 'h' => oak, 'r' => part.Center.Y > 1.0f ? Liner(part.Center.Y, -9f, -8f, 0.15f) : Liner(part.Center.Y, 0.3f, 1.08f, 0.1f), _ => _sootFloor };
                p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = part.Size, Material = m }, Position = part.Center });
                if (part.Collide) it.Body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = part.Size }, Position = part.Center });   // Kollision nach Form, je Teil
            }
            it.Body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = FireCollSize }, Position = FireCollCenter });
            p.AddChild(SootPlume(new Vector3(0, 1.5f, 0.505f), new Vector2(1.1f, 0.3f)));   // Rußfahne außen am Sturz (unter dem Sims)
        }
        // Rost, Scheite und Asche: ein Knoten, auf Blockgröße skaliert
        var rost = new Node3D { Name = "Rost", Position = GratePos, Scale = new Vector3(S, S, S) };
        it.Pivot.AddChild(rost);
        AddGrate(rost, 0f);
        // Glut: tief im Feuerraum, kurze Reichweite. Aus, solange nichts brennt (Main.UpdateStationLight). Flammen und Funken liefert VFX.
        var glut = new GlutLicht { Name = "Glut", Position = new Vector3(0, 0.85f, 0.4f), LightColor = new Color(0.4f, 0.24f, 0.13f), LightEnergy = 0f, OmniRange = 3.0f, OmniAttenuation = 2.6f, ShadowEnabled = false };
        it.Pivot.AddChild(glut);
        // glühende Kohle im Aschebett und Glutrisse an den Scheiten (nur bei Feuer sichtbar): gleicher Maßstab wie der Rost
        var gr = new Node3D { Name = "GlutRost", Position = GratePos - glut.Position, Scale = new Vector3(S, S, S) };
        glut.AddChild(gr);
        gr.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.3f, 0.045f, 0.22f), Material = _glow }, Position = new Vector3(0, 0.022f, -0.05f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // Glut sitzt in den Rissen an der Unterseite und an den Schnittenden; oben bleibt Holzkohle grau-schwarz
        for (int k = 0; k < 3; k++)
        {
            gr.AddChild(new MeshInstance3D { Mesh = LogMesh(k), MaterialOverride = GlowCracks(), Position = LogPos(k, 0f), Rotation = new Vector3(0, 0.3f * (k - 1), MathF.PI / 2),
                Scale = new Vector3(1.02f, 1.002f, 1.02f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            var log = new Node3D { Position = LogPos(k, 0f), Rotation = new Vector3(0, 0.3f * (k - 1), 0) };   // Achse = lokales x
            gr.AddChild(log);
            _endglow ??= EndGrain(true);
            foreach (float e in new[] { -0.2125f, 0.2125f })   // Glut in den Schwundrissen der Stirnseite
                log.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = LogR * 0.93f, BottomRadius = LogR * 0.93f, Height = 0.002f, RadialSegments = 16, Rings = 1, Material = _endglow }, Position = new Vector3(e, 0, 0), Rotation = new Vector3(0, 0, MathF.PI / 2), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        // Einhängepunkt Flammen/Funken/Schornsteinrauch (VFX): Feuer über dem mittleren Scheit, Rauch am Schornsteinaustritt (Pivot-Raum)
        if (FireHook != null)
        {
            Vector3? top = null; bool draws = true;
            if (!insert) top = new Vector3(0, 2.0f, -0.5f);
            else
            {
                var c = cell.Value;
                var (h, d) = Draft(b.Recs, (c.X, c.Y, c.Z));
                draws = d;
                if (d)
                {
                    int y0 = c.Y + 1;
                    if (Cells(b.Recs).TryGetValue((c.X, y0, c.Z), out var hr) && IsHood(hr.Shape)) y0++;
                    var world = new Vector3((c.X + 0.5f) * BaseBuilder.Cell, (y0 + h) * BaseBuilder.Cell, (c.Z + 0.5f) * BaseBuilder.Cell);
                    var tf = it.Pivot.IsInsideTree() ? it.Pivot.GlobalTransform : it.Pivot.Transform;
                    top = tf.AffineInverse() * world;
                }
            }
            FireHook(glut, GratePos + LogPos(1, 0f) * S + new Vector3(0, 0.04f, 0), top, draws);
        }
        return it;
    }

    /// <summary>
    /// Einhängepunkt für das Kaminfeuer von VFX (Branch claude/project-thread-15c5lf, VfxFire.Attach):
    /// (Glut-Knoten, Feuerpunkt, Schornsteinaustritt oder null, Zug frei). Alles unter „Glut“ geht mit dem Feuer an und aus.
    /// Beim Merge setzen: Fireplace.FireHook = (g, at, top, draws) => VfxFire.Attach(g, at, top, draws);
    /// </summary>
    public static Action<Node3D, Vector3, Vector3?, bool> FireHook = (g, at, top, draws) => Vfx.VfxFire.Attach(g, at, top, draws, 0.42f * FireScale);

    /// <summary>
    /// Feuerraum-Auskleidung: Schamottsteine (Textur) mit Rußverlauf nach oben im selben, deckenden Material (keine durchsichtigen Ruß-Flächen,
    /// die mit Flammen/Nebel milchig wirken). y0/y1 = Rußverlauf in Kaminhöhe, yoff = Höhe der Fläche im Kamin, dark = Helligkeit oben.
    /// Restlicht (Emission aus der Textur) folgt dem Umgebungslicht und ersetzt das ohne GI fehlende Streulicht in der Nische.
    /// </summary>
    private static ShaderMaterial Liner(float yoff, float y0, float y1, float dark)
    {
        var key = (yoff, y0, y1, dark);
        if (_liners.TryGetValue(key, out var m)) return m;
        _linerShader ??= new Shader { Code = @"shader_type spatial;
render_mode cull_back;
uniform sampler2D tex : source_color, filter_linear_mipmap, repeat_enable;
uniform float yoff; uniform float y0; uniform float y1; uniform float dark; uniform float rest;
varying vec3 lp; varying vec3 ln;
void vertex() { lp = VERTEX; ln = NORMAL; }
void fragment() {
    vec2 uv = abs(ln.y) > 0.5 ? lp.xz : (abs(ln.x) > 0.5 ? vec2(lp.z, -lp.y - yoff) : vec2(lp.x, -lp.y - yoff));
    vec3 t = texture(tex, uv * 2.0).rgb;
    float s = mix(0.6, dark, smoothstep(y0, y1, lp.y + yoff));   // auch unten verrußt (Bild-QS R2), nach oben schwarz
    ALBEDO = t * s;
    ROUGHNESS = 1.0;
    EMISSION = t * s * rest * 30.0;   // gleiche Helligkeit wie das frühere StandardMaterial-Restlicht
}" };
        m = new ShaderMaterial { Shader = _linerShader };
        m.SetShaderParameter("tex", Firebrick());
        m.SetShaderParameter("yoff", yoff); m.SetShaderParameter("y0", y0); m.SetShaderParameter("y1", y1); m.SetShaderParameter("dark", dark);
        m.SetShaderParameter("rest", Restlicht);
        _liners[key] = m;
        return m;
    }
    private static Shader _linerShader;
    private static readonly Dictionary<(float, float, float, float), ShaderMaterial> _liners = new();

    /// <summary>
    /// Schamottsteine im Feuerraum: 25 × 6,25 cm im Läuferverband, 1-cm-Fugen, Kachel 0,5 m.
    /// Verrußt (dunkles Graubraun, je Stein leicht anders, Rauschen für Struktur); Albedo nie unter 0,04.
    /// </summary>
    private static ImageTexture Firebrick()
    {
        if (_firebrick != null) return _firebrick;
        if (Baked("schamotte") is ImageTexture ft) return _firebrick = ft;
        const int N = 512;
        var img = Image.CreateEmpty(N, N, false, Image.Format.Rgb8);
        static float H(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
        float px = 0.5f / N;   // Meter je Pixel
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float my = y * px, mx = x * px;
                int row = (int)(my / 0.0625f);
                float ox = (row & 1) == 1 ? 0.125f : 0f;
                float bx = (mx + ox) % 0.25f, by = my % 0.0625f;
                int col = (int)((mx + ox) / 0.25f) % 2;
                bool mortar = bx < 0.009f || by < 0.009f;
                float n = H(x, y) * 0.6f + H(x / 2, y / 2) * 0.4f;   // Korn (fein, nicht blockig)
                float v;
                if (mortar) v = 0.09f + n * 0.04f;
                else v = 0.17f + H(row, col) * 0.07f + (n - 0.5f) * 0.06f + (by < 0.014f || bx < 0.014f ? -0.04f : 0f);   // Stein, Kanten dunkler
                v = Mathf.Max(v, 0.045f);
                img.SetPixel(x, y, new Color(v * 1.08f, v, v * 0.92f));
            }
        img.GenerateMipmaps();
        return _firebrick = Keep("schamotte", img);
    }

    /// <summary>Eichenholz für den Sims: Maserung längs (x), Jahresringe mit weichem Schwung, Poren; Kachel 1 m × 0,25 m, triplanar.</summary>
    private static StandardMaterial3D Oak()
    {
        if (_oak != null) return _oak;
        if (Baked("eiche") is ImageTexture ot) return _oak = new StandardMaterial3D { AlbedoTexture = ot, Roughness = 0.75f, Uv1Triplanar = true, Uv1Scale = new Vector3(1, 4, 4) };
        const int W = 512, Hh = 128;
        var img = Image.CreateEmpty(W, Hh, false, Image.Format.Rgb8);
        static float Hs(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
        static float Vn(float x, float y, int per)   // kachelbares Wertrauschen
        {
            int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
            float fx = x - x0, fy = y - y0; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int X(int v) => ((v % per) + per) % per;
            float a = Hs(X(x0), y0), b = Hs(X(x0 + 1), y0), c = Hs(X(x0), y0 + 1), d = Hs(X(x0 + 1), y0 + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }
        for (int y = 0; y < Hh; y++)
            for (int x = 0; x < W; x++)
            {
                float warp = Vn(x / 64f, y / 16f, W / 64) * 1.6f + Vn(x / 16f, y / 8f, W / 16) * 0.3f;
                float ring = MathF.Sin((y / (float)Hh * 7f + warp) * MathF.Tau);
                float pore = Hs(x / 2, y) < 0.06f ? -0.05f : 0f;
                float v = 0.9f + 0.12f * ring + (Vn(x / 4f, y, W / 4) - 0.5f) * 0.12f + pore;
                img.SetPixel(x, y, new Color(0.36f * v, 0.245f * v, 0.15f * v));
            }
        img.GenerateMipmaps();
        return _oak = new StandardMaterial3D { AlbedoTexture = Keep("eiche", img), Roughness = 0.75f, Uv1Triplanar = true, Uv1Scale = new Vector3(1, 4, 4) };
    }
    private static StandardMaterial3D _oak;
    private static ShaderMaterial _endgrain, _endglow;

    /// <summary>
    /// Holzkohle-Rinde (alligator char) für die Scheite, Zylinder-UV: u rundum (0,31 m), v längs (0,42 m).
    /// Voronoi-Schollen mit zufälliger Dichte, entlang der Faser gestreckt (Abstand längs 1:2,5 gewichtet), dadurch unregelmäßige,
    /// verschieden große, längliche Schollen; Risse mit weicher Kante (kein Treppeneffekt), Aschesaum, Normal-Map aus der Höhe.
    /// Liefert zusätzlich die Rissmaske (Risstiefe 0..1, für die Glut).
    /// </summary>
    /// <summary>
    /// Einhängepunkt GlutLicht (an/aus): kalte Scheite zeigen Rinde mit verkohlten Stellen und Enden, brennende Holzkohle mit Glutrissen
    /// (Bild-QS R3: kalt sahen die Scheite wie graue Rohre aus).
    /// </summary>
    public static void Burning(Node3D glut, bool on)
    {
        if (glut.GetParent()?.GetNodeOrNull<Node3D>("Rost") is not Node3D rost) return;
        foreach (var c in rost.GetChildren())
            if (c is MeshInstance3D mi && mi.Name.ToString().Contains("Scheit")) mi.MaterialOverride = on ? null : _bark;
    }

    /// <summary>
    /// Rinde (Kiefer/Eiche, längs gefurcht, braun) mit verkohlten Flecken und verkohlten Enden (v = Scheitlänge 0..1, u rundum kachelbar).
    /// Verkohlte Stellen nehmen die Holzkohle-Textur. Liefert dazu _barkNormal.
    /// </summary>
    private static ImageTexture BarkCharred()
    {
        if (Baked("rinde") is ImageTexture bt0 && Baked("rinde_n") is ImageTexture bn0) { _barkNormal = bn0; return bt0; }
        var coal = _coalImage ?? Charcoal2Image();
        const int N = 512;
        var img = Image.CreateEmpty(N, N, false, Image.Format.Rgb8);
        var hgt = Image.CreateEmpty(N, N, false, Image.Format.Rgb8);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float v = y / (float)N;
                // Furchen: längs gestrecktes Rauschen, schmale dunkle Rinnen zwischen Borkenplatten
                float f = VNoise(x / 8f, y / 60f, 61, 64, 100) * 0.7f + VNoise(x / 4f, y / 22f, 62, 128, 100) * 0.3f;
                float furche = 1f - Mathf.SmoothStep(0.06f, 0.16f, MathF.Abs(f - 0.5f));
                float tone = 0.85f + (VNoise(x / 32f, y / 90f, 63, 16, 100) - 0.5f) * 0.4f;
                var bark = new Color(0.42f, 0.27f, 0.15f) * tone;
                bark = bark.Lerp(new Color(0.07f, 0.05f, 0.035f), furche * 0.85f);
                // verkohlt: Flecken (unten am Scheit, wo es auflag) und beide Enden
                float spot = VNoise(x / 64f, y / 80f, 64, 8, 100);
                float ends = MathF.Max(Mathf.SmoothStep(0.16f, 0.04f, v), Mathf.SmoothStep(0.84f, 0.96f, v));
                float ch = MathF.Max(Mathf.SmoothStep(0.62f, 0.74f, spot), ends);
                var c = bark.Lerp(coal.GetPixel(x, y), ch);
                img.SetPixel(x, y, c);
                float h = 1f - furche * 0.8f + (tone - 0.85f) * 0.5f;
                hgt.SetPixel(x, y, new Color(h, h, h));
            }
        img.GenerateMipmaps();
        hgt.BumpMapToNormalMap(5f);
        hgt.GenerateMipmaps();
        _barkNormal = Keep("rinde_n", hgt);
        return Keep("rinde", img);
    }
    private static ImageTexture _barkNormal;

    // ------------------------------------------------------------------ fertige Texturen (Ober-QS 9.12.: kein Backen im Spiel, keine Nachladeruckler)

    /// <summary>Ablage der vorgebackenen Kamintexturen (Godot-Ressource mit Mipmaps, S3TC). Neu backen: LS_KAMIN_BACKEN=1 mit FireplaceTest.</summary>
    public const string TexDir = "res://assets/textures/kamin/";
    public static readonly string[] TexNames = { "schamotte", "eiche", "holzkohle", "holzkohle_n", "holzkohle_riss", "rinde", "rinde_n" };
    private static bool Backen => System.Environment.GetEnvironmentVariable("LS_KAMIN_BACKEN") == "1";
    private static ImageTexture Baked(string name)
    {
        string p = TexDir + name + ".res";
        return !Backen && ResourceLoader.Exists(p) ? ResourceLoader.Load<ImageTexture>(p) : null;
    }
    /// <summary>Erzeugte Textur übernehmen; beim Backen zusätzlich komprimiert ablegen (Masken unkomprimiert).</summary>
    private static ImageTexture Keep(string name, Image img)
    {
        if (!img.HasMipmaps()) img.GenerateMipmaps();
        if (Backen)
        {
            var c = (Image)img.Duplicate();
            if (c.GetFormat() != Image.Format.L8) { c.Convert(Image.Format.Rgba8); c.Compress(Image.CompressMode.S3Tc, Image.CompressSource.Generic); }
            System.IO.Directory.CreateDirectory(ProjectSettings.GlobalizePath(TexDir));
            ResourceSaver.Save(ImageTexture.CreateFromImage(c), TexDir + name + ".res", ResourceSaver.SaverFlags.Compress);
        }
        return ImageTexture.CreateFromImage(img);
    }
    /// <summary>Holzkohle-Bild für die Rinde, wenn die Holzkohle aus der Datei kam (nur ohne Rinden-Datei nötig).</summary>
    private static Image Charcoal2Image() { var im = (Image)_charred.AlbedoTexture.GetImage().Duplicate(); if (im.IsCompressed()) im.Decompress(); im.Convert(Image.Format.Rgb8); return im; }

    /// <summary>Wertrauschen 0..1, bilinear, kachelbar mit Periode pu × pv Zellen.</summary>
    private static float VNoise(float u, float v, int seed, int pu, int pv)
    {
        static float H(int a, int b, int c) { uint h = (uint)(a * 374761393 + b * 668265263 + c * 1440662683); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
        int iu = (int)MathF.Floor(u), iv = (int)MathF.Floor(v); float fu = u - iu, fv = v - iv;
        fu = fu * fu * (3 - 2 * fu); fv = fv * fv * (3 - 2 * fv);
        int u0 = iu % pu, u1 = (iu + 1) % pu, v0 = iv % pv, v1 = (iv + 1) % pv;
        return Mathf.Lerp(Mathf.Lerp(H(u0, v0, seed), H(u1, v0, seed), fu), Mathf.Lerp(H(u0, v1, seed), H(u1, v1, seed), fu), fv);
    }

    private static ImageTexture Charcoal()
    {
        if (Baked("holzkohle") is ImageTexture ct && Baked("holzkohle_n") is ImageTexture cn && Baked("holzkohle_riss") is ImageTexture cr)
        { _charcoalNormal = cn; _crackMask = cr; return ct; }
        const int N = 512;
        const float SU = 0.314f, SV = 0.42f;   // Meter je Kachel
        static float Hs(int a, int b, int c) { uint h = (uint)(a * 374761393 + b * 668265263 + c * 1440662683); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
        // Punkte: Gitter 2,2 cm × 4 cm, je Zelle 0–2 Punkte (zufällige Schollengröße), u kachelbar
        int GU = (int)(SU / 0.022f), GV = (int)(SV / 0.04f);
        var pts = new List<Vector2>();
        for (int gv = 0; gv < GV; gv++)
            for (int gu = 0; gu < GU; gu++)
            {
                int n = Hs(gu, gv, 9) < 0.25f ? 0 : (Hs(gu, gv, 10) < 0.3f ? 2 : 1);
                for (int q = 0; q < n; q++)
                    pts.Add(new Vector2((gu + Hs(gu, gv, 11 + q)) * SU / GU, (gv + Hs(gu, gv, 13 + q)) * SV / GV));
            }
        var img = Image.CreateEmpty(N, N, false, Image.Format.Rgb8);
        var mask = Image.CreateEmpty(N, N, false, Image.Format.L8);
        var hgt = Image.CreateEmpty(N, N, false, Image.Format.Rgb8);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x * SU / N, v = y * SV / N;
                float f1 = 9, f2 = 9; int best = 0;
                for (int k = 0; k < pts.Count; k++)
                {
                    float du = MathF.Abs(u - pts[k].X); if (du > SU / 2) du = SU - du;   // rundum
                    float dv = MathF.Abs(v - pts[k].Y); if (dv > SV / 2) dv = SV - dv;
                    if (du > 0.05f || dv > 0.1f) continue;
                    float d = MathF.Sqrt(du * du + (dv / 2.5f) * (dv / 2.5f));   // längs gestreckt
                    if (d < f1) { f2 = f1; f1 = d; best = k; } else if (d < f2) f2 = d;
                }
                float edge = (f2 - f1) * 1000f;   // grob in mm quer zum Riss
                float wob = (Hs(x / 6, y / 6, 21) - 0.5f) * 0.5f;
                float crack = 1f - Mathf.SmoothStep(0.5f, 1.6f + wob, edge);        // 1 = Rissmitte, weich auslaufend
                // Risse unterbrochen und ungleich breit (Bild-QS R2: gleichmäßiges Wabenmuster): grobes Rauschen längs gestreckt
                float br = VNoise(x / 32f, y / 64f, 51, 16, 8) * 0.65f + VNoise(x / 16f, y / 32f, 52, 32, 16) * 0.35f;
                crack *= Mathf.SmoothStep(0.45f, 0.7f, br);
                float rim = 1f - Mathf.SmoothStep(1.6f, 3.2f, edge);                // Aschesaum
                float g = 0.1f + Hs(best, 0, 3) * 0.02f + (VNoise(x / 24f, y / 48f, 53, 21, 10) - 0.5f) * 0.08f + (Hs(x, y, 6) - 0.5f) * 0.035f + MathF.Sin(v * 900f + u * 40f) * 0.01f;
                g += rim * 0.02f * br;
                g = Mathf.Lerp(g, 0.015f, crack);
                img.SetPixel(x, y, new Color(g * 1.05f, g, g * 0.95f));
                mask.SetPixel(x, y, new Color(crack, crack, crack));
                float h = 1f - crack * 0.8f + (br - 0.5f) * 0.3f;
                hgt.SetPixel(x, y, new Color(h, h, h));
            }
        img.GenerateMipmaps();
        mask.GenerateMipmaps();
        _crackMask = Keep("holzkohle_riss", mask);
        hgt.BumpMapToNormalMap(6f);
        hgt.GenerateMipmaps();
        _charcoalNormal = Keep("holzkohle_n", hgt);
        _coalImage = img;
        return Keep("holzkohle", img);
    }
    private static ImageTexture _charcoalNormal;
    private static Image _coalImage;   // nur beim Backen: Quelle für die verkohlten Stellen der Rinde

    /// <summary>
    /// Stirnseite (Hirnholz) eines verkohlten Scheits: Jahresringe, radiale Schwundrisse unterschiedlicher Länge, ein Ringriss,
    /// heller Aschesaum am Rand. glow = nur die Risse, glühend zur Mitte hin (Kind der Glut, nur bei Feuer).
    /// </summary>
    private static ShaderMaterial EndGrain(bool glow)
    {
        _endShader ??= new Shader { Code = @"shader_type spatial;
render_mode cull_back;
uniform float glow; uniform float rest; uniform float energy = 0.9;
varying vec3 lp;
void vertex() { lp = VERTEX; }
float h1(float n) { return fract(sin(n * 12.9898) * 43758.5453); }
void fragment() {
    float r = length(lp.xz) / 0.0465;
    float a = atan(lp.z, lp.x);
    float rings = 0.5 + 0.5 * sin(r * 60.0 + sin(a * 3.0 + r * 4.0) * 0.8);
    float sec = (a / 6.2832 + 0.5) * 11.0 + 0.25 * sin(r * 7.0);
    float id = floor(sec);
    float dsec = abs(fract(sec) - 0.5) * 2.0;                          // 1 an der Sektorgrenze
    float len = 0.25 + 0.7 * h1(id + 3.0);                           // Riss reicht vom Rand bis len nach innen
    float rad = smoothstep(0.93, 0.985, dsec) * step(1.0 - len, r) * step(0.12, r) * step(0.4, h1(id));
    float ring = (1.0 - smoothstep(0.012, 0.03, abs(r - 0.7 - 0.04 * sin(a * 5.0)))) * step(0.5, h1(floor(a * 2.0) + 7.0));
    float crack = max(rad, ring);
    if (glow > 0.5) {
        float g = crack * (1.0 - smoothstep(0.3, 0.95, r));
        if (g < 0.05) discard;
        ALBEDO = vec3(0.02, 0.01, 0.01); ROUGHNESS = 1.0;
        EMISSION = mix(vec3(0.55, 0.06, 0.01), vec3(1.0, 0.25, 0.04), g) * energy * g;
    } else {
        float c = 0.07 + 0.035 * rings + 0.08 * smoothstep(0.86, 0.98, r);
        c = mix(c, 0.012, crack);
        vec3 alb = pow(vec3(c * 1.05, c, c * 0.95), vec3(2.2));   // Werte wie in den Texturen (sRGB) -> linear
        ALBEDO = alb; ROUGHNESS = 1.0;
        EMISSION = alb * rest * 30.0;
    }
}" };
        var m = new ShaderMaterial { Shader = _endShader };
        m.SetShaderParameter("glow", glow ? 1f : 0f);
        m.SetShaderParameter("rest", Restlicht);
        return m;
    }
    private static Shader _endShader;
    private static ImageTexture _crackMask;

    /// <summary>
    /// Glut in den Holzkohle-Rissen: dieselbe Scheitform, minimal größer, nur die Risse leuchten, unten kräftig, nach oben auslaufend
    /// (oben bleibt Holzkohle). Ersetzt das frühere Rauschmuster („Leopard“).
    /// </summary>
    private static ShaderMaterial GlowCracks()
    {
        if (_glowCracks != null) return _glowCracks;
        var sh = new Shader { Code = @"shader_type spatial;
render_mode cull_back, shadows_disabled;
uniform sampler2D mask : filter_linear_mipmap, repeat_enable;
uniform sampler2D patch : filter_linear_mipmap, repeat_enable;
uniform vec3 glut = vec3(1.0, 0.22, 0.03);
uniform float energy = 0.8;
uniform vec2 uvs = vec2(1.0);
varying float down;
void vertex() { down = -(MODEL_MATRIX * vec4(NORMAL, 0.0)).y; }
void fragment() {
    vec2 uv = UV * uvs;
    float m = texture(mask, uv).r;
    float p = texture(patch, uv * vec2(1.0, 1.4)).r;   // nur ein Teil der Risse glüht, unregelmäßig
    float w = smoothstep(-0.35, 0.7, down) * smoothstep(0.35, 0.7, p);
    float g = m * m * w;                                 // Glut sitzt tief im Riss, zur Kante und nach oben auslaufend
    if (m < 0.35 || g < 0.04) discard;
    vec3 c = mix(vec3(0.55, 0.06, 0.01), glut, smoothstep(0.2, 0.9, g));   // dunkelrot am Rand, orange in der Tiefe
    ALBEDO = vec3(0.02, 0.012, 0.01);
    ROUGHNESS = 1.0;
    EMISSION = c * energy * g;
}" };
        _glowCracks = new ShaderMaterial { Shader = sh };
        _glowCracks.SetShaderParameter("mask", _crackMask);
        _glowCracks.SetShaderParameter("uvs", new Vector2(LogUv.X, LogUv.Y));
        var pn = Art.Noise(0.012f, 3, false, 41); pn.ColorRamp = null;
        _glowCracks.SetShaderParameter("patch", pn);
        return _glowCracks;
    }
    private static ShaderMaterial _glowCracks;

    /// <summary>Scheit als leicht unrunder Zylinder (Achse y): Radius schwankt um bis zu ±9 % rundum und längs.</summary>
    private static ArrayMesh LogMesh(int k)
    {
        var cyl = new CylinderMesh { TopRadius = LogR, BottomRadius = LogR, Height = 0.42f, RadialSegments = 16, Rings = 8 };
        var arr = cyl.GetMeshArrays();
        var vs = (Vector3[])arr[(int)Mesh.ArrayType.Vertex];
        float ph = k * 1.7f;
        for (int i = 0; i < vs.Length; i++)
        {
            var v = vs[i];
            float r = MathF.Sqrt(v.X * v.X + v.Z * v.Z);
            if (r < 1e-4f) continue;
            float a = MathF.Atan2(v.Z, v.X);
            float f = 1f + 0.06f * MathF.Sin(2 * a + ph) + 0.035f * MathF.Sin(3 * a + v.Y * 14f + ph * 2) - 0.04f * MathF.Abs(v.Y) / 0.21f;
            vs[i] = new Vector3(v.X * f, v.Y, v.Z * f);
        }
        arr[(int)Mesh.ArrayType.Vertex] = vs;
        var m = new ArrayMesh();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        m.SurfaceSetMaterial(0, _charred);
        return m;
    }

    /// <summary>Verrußte Fassung eines Blockmaterials (gleiche Textur, dunkler getönt, mehr Schmutz).</summary>
    private static Material Sooted(Material m, Color tint)
    {
        if (m is ShaderMaterial sm)
        {
            var d = (ShaderMaterial)sm.Duplicate();
            d.SetShaderParameter("farbe", new Vector3(tint.R, tint.G, tint.B));
            d.SetShaderParameter("schmutz", 0.9f);
            return d;
        }
        return new StandardMaterial3D { AlbedoColor = tint * 0.3f, Roughness = 1f };
    }

    /// <summary>Scheite: zwei unten auf den Roststäben, eins oben in der Mulde (rund, Ø 10 cm, liegen auf, schweben nicht).</summary>
    public const float LogR = 0.05f;
    public static Vector3 LogPos(int k, float y) => new(-0.1f + k * 0.1f, y + GrateTop + LogR + (k == 1 ? 0.0866f : 0f), -0.05f);
    /// <summary>Oberkante der Roststäbe über der Auflage.</summary>
    public const float GrateTop = 0.115f;

    private static void AddGrate(Node3D p, float y)
    {
        for (int k = 0; k < 4; k++)
            p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.03f, 0.03f, 0.36f), Material = _iron }, Position = new Vector3(-0.21f + k * 0.14f, y + 0.1f, -0.05f) });
        p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.5f, 0.03f, 0.03f), Material = _iron }, Position = new Vector3(0, y + 0.1f, 0.12f) });
        foreach (var (lx, lz) in new[] { (-0.21f, -0.21f), (0.21f, -0.21f), (-0.21f, 0.12f), (0.21f, 0.12f) })   // Füße bis zur Auflage
            p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.025f, 0.09f, 0.025f), Material = _iron }, Position = new Vector3(lx, y + 0.045f, lz) });
        p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.36f, 0.04f, 0.26f), Material = _ember }, Position = new Vector3(0, y + 0.02f, -0.05f) });   // Asche liegt auf
        for (int k = 0; k < 3; k++)
        {
            var log = new MeshInstance3D { Name = "Scheit", Mesh = LogMesh(k), MaterialOverride = _bark, Position = LogPos(k, y), Rotation = new Vector3(0, 0.3f * (k - 1), MathF.PI / 2) };   // kalt: Rinde, brennt: Holzkohle (Burning)
            p.AddChild(log);
            _endgrain ??= EndGrain(false);
            foreach (float e in new[] { -0.2104f, 0.2104f })
                log.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = LogR * 0.93f, BottomRadius = LogR * 0.93f, Height = 0.0016f, RadialSegments = 16, Rings = 1, Material = _endgrain }, Position = new Vector3(0, e, 0) });
            if (k != 1)
            {
                // Aststumpf: kurzer, verkohlter Zapfen schräg nach oben-vorn (lokal: Achse y, x = oben, z = vorn)
                var dir = new Vector3(0.55f, 0f, 0.83f).Normalized();
                var bx = dir.Cross(Vector3.Up).Normalized(); var bz = bx.Cross(dir);
                log.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.009f, BottomRadius = 0.014f, Height = 0.03f, RadialSegments = 8, Rings = 1, Material = _charred },
                    Transform = new Transform3D(new Basis(bx, dir, bz), dir * (LogR * 0.95f) + new Vector3(0, k == 0 ? 0.07f : -0.09f, 0)) });
            }
        }
    }

    /// <summary>Rußfahne über einer Feueröffnung: Fläche vor dem Sturz, unten dicht, nach oben auslaufend.</summary>
    private static MeshInstance3D SootPlume(Vector3 at, Vector2 size)
    {
        _plume ??= new StandardMaterial3D
        {
            AlbedoTexture = new GradientTexture2D { Gradient = new Gradient { Offsets = new[] { 0f, 1f }, Colors = new[] { new Color(0.03f, 0.028f, 0.026f, 0f), new Color(0.03f, 0.028f, 0.026f, 0.85f) } }, FillFrom = new Vector2(0.5f, 0f), FillTo = new Vector2(0.5f, 1f), Width = 8, Height = 64 },
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 1f,
        };
        return new MeshInstance3D { Mesh = new QuadMesh { Size = size, Material = _plume }, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }
    private static StandardMaterial3D _plume;
}
