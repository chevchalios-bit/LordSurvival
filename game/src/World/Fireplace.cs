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

    /// <summary>Ein Teil des fertigen Kamins (lokal, vorne = +z). Mat: z Ziegel, h Holz, r Ruß, a Asche. Collide = trägt Kollision (genau das Sichtteil).</summary>
    public readonly record struct Part(Vector3 Center, Vector3 Size, char Mat, bool Collide, string Name);

    /// <summary>Fertiger Kamin: jedes tragende Sichtteil hat genau eine gleich große Kollisionsform (keine Würfelhülle, Feuerraum offen).</summary>
    /// <summary>Hülle von Feuerrost und Scheiten (Rost auf Höhe 0): Kollision des Einsatzes.</summary>
    public static readonly Vector3 GrateCenter = new(0, 0.14f, -0.05f), GrateSize = new(0.5f, 0.28f, 0.37f);

    public static readonly Part[] PrefabParts =
    {
        new(new Vector3(0, 0.04f, 0.12f), new Vector3(1.7f, 0.08f, 0.55f), 'z', true, "Herdplatte"),
        new(new Vector3(-0.6f, 0.55f, -0.05f), new Vector3(0.3f, 1.0f, 0.7f), 'z', true, "Wange links"),
        new(new Vector3(0.6f, 0.55f, -0.05f), new Vector3(0.3f, 1.0f, 0.7f), 'z', true, "Wange rechts"),
        new(new Vector3(0, 0.55f, -0.33f), new Vector3(0.9f, 1.0f, 0.14f), 'z', true, "Rückwand"),
        new(new Vector3(0, 0.95f, -0.05f), new Vector3(0.9f, 0.2f, 0.7f), 'z', true, "Sturz"),
        new(new Vector3(0, 1.885f, -0.1f), new Vector3(1.5f, 1.45f, 0.5f), 'z', true, "Schornsteinzug"),
        new(new Vector3(0, 1.13f, 0.0f), new Vector3(1.74f, 0.07f, 0.86f), 'h', true, "Simsbrett"),
        new(new Vector3(0, 1.075f, 0.0f), new Vector3(1.62f, 0.04f, 0.8f), 'h', true, "Simsleiste"),
        new(new Vector3(-0.66f, 0.98f, 0.31f), new Vector3(0.12f, 0.16f, 0.12f), 'h', true, "Konsole links"),
        new(new Vector3(0.66f, 0.98f, 0.31f), new Vector3(0.12f, 0.16f, 0.12f), 'h', true, "Konsole rechts"),
        // Oberflächen im Feuerraum (1 cm, nur Optik)
        new(new Vector3(0, 0.55f, -0.255f), new Vector3(0.88f, 0.98f, 0.02f), 'r', false, "Ruß Rückwand"),
        new(new Vector3(-0.449f, 0.55f, -0.05f), new Vector3(0.01f, 0.98f, 0.66f), 'r', false, "Ruß Wange links"),
        new(new Vector3(0.449f, 0.55f, -0.05f), new Vector3(0.01f, 0.98f, 0.66f), 'r', false, "Ruß Wange rechts"),
        new(new Vector3(0, 0.849f, -0.05f), new Vector3(0.88f, 0.01f, 0.66f), 'r', false, "Ruß Sturz"),
        new(new Vector3(0, 0.1f, -0.05f), new Vector3(0.88f, 0.02f, 0.6f), 'a', false, "Aschebett"),
    };


    private static StandardMaterial3D _iron, _ember, _charred, _glow, _glowSeam, _fade;
    private static ImageTexture _firebrick;
    /// <summary>Restlicht im Feuerraum (Ersatz für Streulicht ohne GI) je Einheit Umgebungslicht; Tag ≈ 1, Nacht ≈ 0,08.</summary>
    public const float RestlichtJeUmgebung = 0.03f;
    private static float Restlicht = RestlichtJeUmgebung;
    public static void SetRestlicht(float ambient)
    {
        float e = RestlichtJeUmgebung * Mathf.Max(ambient, 0f);
        if (Mathf.Abs(e - Restlicht) < 0.0005f) return;
        Restlicht = e;
        if (_soot is StandardMaterial3D a) a.EmissionEnergyMultiplier = e;
        if (_sootTop is StandardMaterial3D b) b.EmissionEnergyMultiplier = e;
        if (_charred != null) _charred.EmissionEnergyMultiplier = e;
    }
    private static Material _soot, _sootTop, _sootFloor;

    /// <summary>
    /// Modell und Interaktion (Einhängepunkt Main.BuildStation). Vorne = +z lokal (wie die anderen Stationen).
    /// Steht der Bausatz in einer Kaminöffnung, nur Feuerrost, Scheite und Glut; sonst der ganze gemauerte Kamin.
    /// Das Licht heißt „Glut“, damit Main.UpdateStationLight es schaltet.
    /// </summary>
    public static Interactable Build(Node root, InteractWorld iw, StationState st, BaseBuilder b)
    {
        // Feuerraum: Schamotte (graues Steinmaterial) verrußt, dunkelgrau, oben zur Decke und zum Sturz hin fast schwarz
        // Schamottsteine mit Fugen, verrußt. Kleiner Restlicht-Anteil (Emission aus derselben Textur) ersetzt das Streulicht vom Raumboden,
        // das ohne GI in der 60 cm tiefen Nische fehlt (SSAO löscht dort das Himmelslicht): kalter Feuerraum bleibt dunkel, aber nie reines Schwarz.
        _soot ??= new StandardMaterial3D { AlbedoTexture = Firebrick(), Roughness = 1f, Uv1Triplanar = true, Uv1Scale = new Vector3(2, 2, 2),
            EmissionEnabled = true, EmissionTexture = Firebrick(), Emission = new Color(1, 1, 1), EmissionEnergyMultiplier = Restlicht };
        _sootTop ??= new StandardMaterial3D { AlbedoColor = new Color(0.05f, 0.048f, 0.046f), AlbedoTexture = Firebrick(), Roughness = 1f, Uv1Triplanar = true, Uv1Scale = new Vector3(2, 2, 2),
            EmissionEnabled = true, EmissionTexture = Firebrick(), Emission = new Color(0.3f, 0.3f, 0.3f), EmissionEnergyMultiplier = Restlicht };   // Decke: dicht verrußt, Fugen noch erkennbar
        _sootFloor ??= Sooted(Art.BlockMaterial(BMat.Beton), new Color(0.32f, 0.3f, 0.28f)); // Aschebett/Herdboden
        _iron ??= new StandardMaterial3D { AlbedoColor = new Color(0.16f, 0.16f, 0.17f), Metallic = 0.8f, Roughness = 0.6f };
        _ember ??= new StandardMaterial3D { AlbedoColor = new Color(0.32f, 0.3f, 0.28f), AlbedoTexture = Art.Noise(0.04f, 4, false, 31), Roughness = 1f, Uv1Triplanar = true, Uv1Scale = new Vector3(2, 2, 2) };   // graue Asche
        // angekohlte Scheite: Rinde mit Längsrissen, schwarzbraun (Rauschtextur, längs gestreckt)
        // Holzkohle grauschwarz mit Rissen; dasselbe Restlicht wie der Feuerraum, sonst sind die Scheite kalt in der Nische reines Schwarz
        if (_charred == null)
        {
            var cc = Charcoal();
            _charred = new StandardMaterial3D { AlbedoTexture = cc, Roughness = 0.95f,
                EmissionEnabled = true, EmissionTexture = cc, Emission = new Color(0.9f, 0.9f, 0.9f), EmissionEnergyMultiplier = Restlicht };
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
        if (_glowSeam == null)
        {
            var seam = Art.Noise(0.05f, 3, false, 36);
            seam.ColorRamp = new Gradient { Offsets = new[] { 0f, 0.45f, 0.5f, 1f }, Colors = new[] { new Color(1, 1, 1, 0), new Color(1, 1, 1, 0), new Color(1, 0.8f, 0.6f, 1), new Color(1, 1, 1, 1) } };
            _glowSeam = (StandardMaterial3D)_glow.Duplicate();
            _glowSeam.AlbedoTexture = seam;
            _glowSeam.AlphaScissorThreshold = 0.5f;
        }
        var pos = new Vector3(st.X, st.Y, st.Z);
        bool insert = b != null && OpeningAt(b.Recs, st) != null;
        Interactable it;
        if (insert)
        {
            // Feuerrost in der selbst gebauten Öffnung (Kollision nur der Rost, die Mauer liefert der Block)
            it = iw.Create(root, IKind.Station, pos, st.Yaw, GrateCenter, GrateSize, _iron, "Kamin");   // Kollision = Hülle von Rost und Scheiten
            foreach (var mi in it.Body.GetChildren()) if (mi is MeshInstance3D m) m.Visible = false;   // nur Kollision, sichtbar ist der Rost
            AddGrate(it.Pivot, 0f);
            // Feuerraum innen verrußt (Rückwand, Wangen, Unterseite Sturz): echte Kamine sind innen schwarz
            var pv = it.Pivot;
            pv.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.63f, 0.64f, 0.01f), Material = _soot }, Position = new Vector3(0, 0.32f, -0.375f) });
            pv.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.01f, 0.64f, 0.79f), Material = _soot }, Position = new Vector3(-0.315f, 0.32f, 0.02f) });
            pv.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.01f, 0.64f, 0.79f), Material = _soot }, Position = new Vector3(0.315f, 0.32f, 0.02f) });
            pv.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.63f, 0.01f, 0.25f), Material = _sootTop }, Position = new Vector3(0, 0.64f, 0.29f) });
            SootFade(pv, -0.369f, 0.309f, 0.41f, 0.12f, 0.635f);
            pv.AddChild(SootPlume(new Vector3(0, 0.775f, 0.422f), new Vector2(0.64f, 0.25f)));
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
                var m = part.Mat switch { 'z' => brick, 'h' => oak, 'r' => _soot, _ => _sootFloor };
                p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = part.Size, Material = m }, Position = part.Center });
                if (part.Collide) it.Body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = part.Size }, Position = part.Center });   // Kollision nach Form, je Teil
            }
            AddGrate(p, 0.11f);
            it.Body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = GrateSize }, Position = GrateCenter + new Vector3(0, 0.11f, 0) });
            // oberes Drittel innen dichter verrußt, Rußfahne außen am Sturz
            SootFade(p, -0.243f, 0.443f, 0.28f, 0.25f, 0.843f);
            p.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.86f, 0.012f, 0.64f), Material = _sootTop }, Position = new Vector3(0, 0.847f, -0.05f) });
            p.AddChild(SootPlume(new Vector3(0, 0.95f, 0.302f), new Vector2(0.86f, 0.2f)));
        }
        // Glut am Rost: tief, knapp vor dem Rost, kurze Reichweite und steiler Abfall, damit nur der untere Feuerraum und der Boden davor angestrahlt werden.
        // Aus, solange nichts brennt (Main.UpdateStationLight). Flammen und Funken liefert VFX.
        float gy = insert ? 0f : 0.11f;
        var glut = new GlutLicht { Name = "Glut", Position = new Vector3(0, gy + 0.5f, 0.0f), LightColor = new Color(0.4f, 0.24f, 0.13f), LightEnergy = 0f, OmniRange = 2.2f, OmniAttenuation = 2.6f, ShadowEnabled = false };
        it.Pivot.AddChild(glut);
        // glühende Kohle im Aschebett und Glutrisse an den Scheiten (nur bei Feuer sichtbar)
        var gp = glut.Position;
        glut.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.3f, 0.045f, 0.22f), Material = _glow }, Position = new Vector3(0, gy + 0.022f, -0.05f) - gp, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // Glut sitzt in den Rissen an der Unterseite und an den Schnittenden; oben bleibt Holzkohle grau-schwarz
        for (int k = 0; k < 3; k++)
        {
            var log = new Node3D { Position = LogPos(k, gy) - gp, Rotation = new Vector3(0, 0.3f * (k - 1), 0) };   // Achse = lokales x
            glut.AddChild(log);
            log.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.39f, 0.014f, 0.092f), Material = _glowSeam }, Position = new Vector3(0, -LogR * 0.78f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
            foreach (float e in new[] { -0.2105f, 0.2105f })
                log.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = LogR * 0.82f, BottomRadius = LogR * 0.82f, Height = 0.002f, RadialSegments = 16, Rings = 1, Material = _glow }, Position = new Vector3(e, 0, 0), Rotation = new Vector3(0, 0, MathF.PI / 2), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        return it;
    }

    /// <summary>
    /// Schamottsteine im Feuerraum: 25 × 6,25 cm im Läuferverband, 1-cm-Fugen, Kachel 0,5 m.
    /// Verrußt (dunkles Graubraun, je Stein leicht anders, Rauschen für Struktur); Albedo nie unter 0,04.
    /// </summary>
    private static ImageTexture Firebrick()
    {
        if (_firebrick != null) return _firebrick;
        const int N = 256;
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
                float n = H(x, y) * 0.5f + H(x / 4, y / 4) * 0.5f;   // Korn
                float v;
                if (mortar) v = 0.09f + n * 0.04f;
                else v = 0.17f + H(row, col) * 0.07f + (n - 0.5f) * 0.06f + (by < 0.014f || bx < 0.014f ? -0.04f : 0f);   // Stein, Kanten dunkler
                v = Mathf.Max(v, 0.045f);
                img.SetPixel(x, y, new Color(v * 1.08f, v, v * 0.92f));
            }
        img.GenerateMipmaps();
        return _firebrick = ImageTexture.CreateFromImage(img);
    }

    /// <summary>Eichenholz für den Sims: Maserung längs (x), Jahresringe mit weichem Schwung, Poren; Kachel 1 m × 0,25 m, triplanar.</summary>
    private static StandardMaterial3D Oak()
    {
        if (_oak != null) return _oak;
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
        return _oak = new StandardMaterial3D { AlbedoTexture = ImageTexture.CreateFromImage(img), Roughness = 0.75f, Uv1Triplanar = true, Uv1Scale = new Vector3(1, 4, 4) };
    }
    private static StandardMaterial3D _oak;

    /// <summary>
    /// Holzkohle-Rinde für die Scheite (Zylinder-UV: u rundum, v längs): Schollen im Krokodilmuster (Voronoi), dazwischen tiefe schwarze Risse,
    /// Schollen grauschwarz mit hellerem Aschesaum an den Kanten.
    /// </summary>
    private static ImageTexture Charcoal()
    {
        const int N = 256, CU = 8, CV = 10;
        var img = Image.CreateEmpty(N, N, false, Image.Format.Rgb8);
        static float Hs(int a, int b, int c) { uint h = (uint)(a * 374761393 + b * 668265263 + c * 1440662683); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N * CU, v = y / (float)N * CV;
                int iu = (int)u, iv = (int)v;
                float f1 = 9, f2 = 9; int best = 0;
                for (int dv = -1; dv <= 1; dv++)
                    for (int du = -1; du <= 1; du++)
                    {
                        int cu = ((iu + du) % CU + CU) % CU, cv = iv + dv;   // rundum kachelbar
                        float px = iu + du + 0.15f + 0.7f * Hs(cu, cv, 1), py = cv + 0.15f + 0.7f * Hs(cu, cv, 2);
                        float d = MathF.Sqrt((u - px) * (u - px) + (v - py) * (v - py));
                        if (d < f1) { f2 = f1; f1 = d; best = cu * 131 + cv; } else if (d < f2) f2 = d;
                    }
                float edge = f2 - f1;   // 0 am Riss
                float g;
                if (edge < 0.1f) g = 0.015f;   // Riss
                else
                {
                    g = 0.1f + Hs(best, 0, 3) * 0.08f + (Hs(x, y, 4) - 0.5f) * 0.05f;
                    if (edge < 0.2f) g += 0.12f;   // Aschesaum
                }
                img.SetPixel(x, y, new Color(g * 1.05f, g, g * 0.95f));
            }
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }

    /// <summary>Rußverlauf an Rückwand und Wangen: Flächen knapp vor der Wand, unten durchsichtig, nach oben fast schwarz.</summary>
    private static void SootFade(Node3D p, float backZ, float sideX, float frontZ, float y0, float y1)
    {
        _fade ??= new StandardMaterial3D
        {
            AlbedoTexture = new GradientTexture2D { Gradient = new Gradient { Offsets = new[] { 0f, 1f }, Colors = new[] { new Color(0.02f, 0.019f, 0.018f, 0.9f), new Color(0.02f, 0.019f, 0.018f, 0f) } }, FillFrom = new Vector2(0.5f, 0f), FillTo = new Vector2(0.5f, 1f), Width = 8, Height = 64 },
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 1f,
        };
        float h = y1 - y0, cy = (y0 + y1) / 2, d = frontZ - backZ;
        var off = GeometryInstance3D.ShadowCastingSetting.Off;
        p.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(sideX * 2, h), Material = _fade }, Position = new Vector3(0, cy, backZ), CastShadow = off });
        p.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(d, h), Material = _fade }, Position = new Vector3(-sideX, cy, backZ + d / 2), Rotation = new Vector3(0, MathF.PI / 2, 0), CastShadow = off });
        p.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new Vector2(d, h), Material = _fade }, Position = new Vector3(sideX, cy, backZ + d / 2), Rotation = new Vector3(0, -MathF.PI / 2, 0), CastShadow = off });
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
            p.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = LogR, BottomRadius = LogR, Height = 0.42f, RadialSegments = 16, Rings = 1, Material = _charred }, Position = LogPos(k, y), Rotation = new Vector3(0, 0.3f * (k - 1), MathF.PI / 2) });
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
