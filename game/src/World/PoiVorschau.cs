using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>
/// Vorschau einer POI aus Blöcken für die Spiel-Vorschau-Szene des Technical Artist (docs/VORSCHAU.md, Schalter --klasse LordSurvival.World.PoiVorschau).
/// Auswahl über die Umgebungsvariable LS_POI = Art:Zustand[:Seed], z. B. "House:Zerstoert:LORD-16". Nimmt das erste passende Gebäude
/// der echten Welt (Einzellagen und Dörfer zuerst), baut es mit PoiBlocks.Build und setzt den Boden auf den Ursprung.
/// </summary>
public partial class PoiVorschau : Node3D
{
    /// <summary>Boden über der Vorschau-Ebene: Fundament steht wie im Spiel als Sockel aus dem Gelände (Gras wächst nicht durch den Boden).</summary>
    public const float Sockel = 0.3f;   // wie das Gelände im Spiel (PadBuildings ls-gen-3.0: Fußboden −0,3 m, Nachtrag H)

    /// <summary>Maßstabsfigur 1,80 m (Maßstab-Wächter, docs/MASSSTAB.md), Füße auf y (Weltraster des Gebäudes).</summary>
    /// <summary>Höhenunterschied des Geländes auf einem Ring 6 m um das Grundstück (Hanglage).</summary>
    /// <summary>Gestaltungsvariante aus dem Entwurf (Flachdach, First quer, Veranda über ganze Fassade) für die Variantenwahl.</summary>
    private static string Style(WorldGen w, Settlement s, Building b, int i)
    {
        if (!PoiBlocks.Handles(b.Kind)) return "";
        var p = PoiBlocks.Design(w, b, null, new Rng(Rng.Mix(w.SeedHash, (ulong)(s.Id * 1000 + i) + 0xB10C)));
        return (p.Flat ? "|flach" : p.RidgeAcross ? "|quer" : "|laengs") + (p.PorchFull ? "|veranda_ganz" : "");
    }
    private static string Roof(string style) => style.Contains("|flach") ? "flach" : style.Contains("|quer") ? "quer" : "laengs";

    private static float Slope(WorldGen w, Building b)
    {
        var r = b.Plot.Grow(6f); float lo = float.MaxValue, hi = float.MinValue;
        for (int i = 0; i <= 8; i++)
            foreach (var q in new[] { new Vector2(r.Position.X + r.Size.X * i / 8, r.Position.Y), new Vector2(r.Position.X + r.Size.X * i / 8, r.End.Y), new Vector2(r.Position.X, r.Position.Y + r.Size.Y * i / 8), new Vector2(r.End.X, r.Position.Y + r.Size.Y * i / 8) })
            { float h = w.Height(q.X, q.Y); lo = MathF.Min(lo, h); hi = MathF.Max(hi, h); }
        return hi - lo > 6f ? 0f : hi - lo;   // Steilhänge ohne Haus-Bauplatz auslassen
    }

    /// <summary>Gelände der Welt (nach PadBuildings) als Netz in Weltkoordinaten, 0,5-m-Raster, Geländematerial des Spiels.</summary>
    private static MeshInstance3D Gelaende(WorldGen w, Rect2 r)
    {
        var stt = new SurfaceTool(); stt.Begin(Mesh.PrimitiveType.Triangles);
        const float d = 0.5f;
        int nx = (int)(r.Size.X / d), nz = (int)(r.Size.Y / d);
        Vector3 V(int i, int k) { float x = r.Position.X + i * d, z = r.Position.Y + k * d; return new Vector3(x, w.Height(x, z), z); }
        for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
            {
                var a = V(i, k); var b = V(i + 1, k); var c = V(i, k + 1); var e = V(i + 1, k + 1);
                foreach (var v in new[] { a, b, c, b, e, c }) { stt.SetUV(new Vector2(v.X, v.Z) * 0.25f); stt.AddVertex(v); }
            }
        stt.GenerateNormals();
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.33f, 0.38f, 0.22f), Roughness = 0.95f };
        return new MeshInstance3D { Mesh = stt.Commit(), MaterialOverride = (Material)Art.Terrain ?? mat, Name = "Gelaende" };
    }

    /// <summary>Nächste Straße zum Musterhaus-Grundriss (8 × 10 ab Footprint-Ecke): Seite 0 −z, 1 +x, 2 +z, 3 −x und Abstand Straßenrand bis
    /// Außenkante des Vorgartenzauns (Musterhaus.Grundstueck: Zaun 9 m vor der Grundrissecke + D).</summary>
    public static (int side, float gap) RoadSide(WorldGen w, Building b)
    {
        var fp = new Rect2(b.Footprint.Position, new Vector2(Musterhaus.W, Musterhaus.D)); var cc = fp.GetCenter();
        float best = 1e9f; int side = -1; float gap = 1e9f;
        foreach (var rd in w.Roads)
            for (int i = 1; i < rd.Points.Count; i++)
            {
                var a0 = rd.Points[i - 1]; var dd = rd.Points[i] - a0;
                float t = dd.LengthSquared() < 1e-4f ? 0 : Math.Clamp((cc - a0).Dot(dd) / dd.LengthSquared(), 0, 1);
                var hit = a0 + dd * t; float dist = hit.DistanceTo(cc);
                if (dist >= best) continue;
                best = dist; var o = hit - cc;
                side = MathF.Abs(o.X) * fp.Size.Y > MathF.Abs(o.Y) * fp.Size.X ? (o.X > 0 ? 1 : 3) : (o.Y > 0 ? 2 : 0);
                gap = side == 2 ? hit.Y - rd.Width / 2 - (MathF.Round(fp.Position.Y - 0.5f) + Musterhaus.D + 9) : -1;
            }
        return (side, gap);
    }

    /// <summary>Straßen der Welt als Geländetextur in der Vorschau (Lord 9.12. 09:18, Prüfliste V: Straßen sind wie im Vorbild Geländemaske, kein
    /// eigenes Modell). Flache Geländedecke auf der Vorschau-Ebene, 1-m-Raster, Material Art.Terrain mit denselben Vertexfarben wie TerrainManager
    /// (r = DirtMask, g = RoadMask, b = Verschleiß) aus der echten Welt; Gras der Vorschau wird dort ausgeblendet, wo das Spiel keins setzt.</summary>
    private static MeshInstance3D StrassenDecke(WorldGen w, Rect2 r, float y)
    {
        // Raster und Farben genau wie TerrainManager.BuildJob (2-m-Weltraster, Werte je Rasterpunkt, dazwischen interpoliert der Shader)
        int i0 = (int)MathF.Floor((r.Position.X + w.Half) / WorldGen.Cell), k0 = (int)MathF.Floor((r.Position.Y + w.Half) / WorldGen.Cell);
        int ni = (int)MathF.Ceiling(r.Size.X / WorldGen.Cell) + 1, nk = (int)MathF.Ceiling(r.Size.Y / WorldGen.Cell) + 1;
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        for (int b = 0; b <= nk; b++)
            for (int a = 0; a <= ni; a++)
            {
                int gi = i0 + a, gk = k0 + b;
                st.SetNormal(Vector3.Up);
                st.SetColor(new Color(w.DirtMaskAtIndex(gi, gk), w.RoadMaskAtIndex(gi, gk), w.WearAtIndex(gi, gk), 1));
                st.AddVertex(new Vector3(-w.Half + gi * WorldGen.Cell, y, -w.Half + gk * WorldGen.Cell));
            }
        for (int b = 0; b < nk; b++)
            for (int a = 0; a < ni; a++)
            {
                int v0 = b * (ni + 1) + a, v1 = v0 + 1, v2 = v0 + ni + 1, v3 = v2 + 1;
                st.AddIndex(v0); st.AddIndex(v1); st.AddIndex(v2); st.AddIndex(v1); st.AddIndex(v3); st.AddIndex(v2);
            }
        return new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = Art.Terrain, Name = "Strassendecke", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    /// <summary>Vorschau-Gras (SpielVorschau setzt es vor dem Inhalt) wie im Spiel nicht auf Straße/Erdweg: Halme dort auf Größe 0.</summary>
    private bool _grasWeg;
    private void GrasWeg(WorldGen w, Node3D root)
    {
        if (_grasWeg || !IsInstanceValid(root) || !root.IsInsideTree()) return;
        _grasWeg = true;
        var inv = root.GlobalTransform.AffineInverse(); int weg = 0;
        foreach (var mmi in GetTree().Root.FindChildren("*", "MultiMeshInstance3D", true, false).OfType<MultiMeshInstance3D>())
        {
            if (root.IsAncestorOf(mmi) || mmi.Multimesh is not MultiMesh mm) continue;
            for (int i = 0; i < mm.InstanceCount; i++)
            {
                var t = mm.GetInstanceTransform(i); var l = inv * (mmi.GlobalTransform * t.Origin);
                if (w.RoadMask(l.X, l.Z) > 0.02f || w.DirtMask(l.X, l.Z) > 0.08f) { mm.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(Vector3.Zero), t.Origin)); weg++; }
            }
        }
        GD.Print($"PoiVorschau Straßendecke: {weg} Grashalme auf Straße/Erdweg ausgeblendet (wie TerrainManager)");
    }

    private static MeshInstance3D Figur(Vector2 at, float y)
    {
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.85f, 0.45f, 0.15f), Roughness = 0.8f };
        return new MeshInstance3D { Mesh = new CapsuleMesh { Height = 1.8f, Radius = 0.23f, Material = mat }, Position = new Vector3(at.X, y + 0.9f, at.Y), Name = "Massstab_180", Visible = System.Environment.GetEnvironmentVariable("LS_POI_OHNE_FIGUR") != "1" };   // Abnahmebilder für Lord ohne Figur
    }

    public override void _Ready()
    {
        var spec = (System.Environment.GetEnvironmentVariable("LS_POI") ?? "House:Intakt").Split(':');
        bool muster = spec[0] == "Muster";   // Musterhaus (Poi/Musterhaus.cs): ein Wohnhaus der Welt wird umgebaut
        var kind = muster ? BuildingKind.House : Enum.Parse<BuildingKind>(spec[0]);
        var state = spec.Length > 1 ? Enum.Parse<PoiState>(spec[1]) : PoiState.Intakt;
        string seed = spec.Length > 2 ? spec[2] : "LORD-16";
        bool anbau = System.Environment.GetEnvironmentVariable("LS_POI_FORM") == "anbau";
        // Ober-QS 8.12. (Nachtrag H am Hang): echtes Gelände der Welt um das Gebäude statt Vorschau-Ebene, steilste Lage wählen
        bool hang = System.Environment.GetEnvironmentVariable("LS_POI_HANG") == "1";
        int nr = int.TryParse(System.Environment.GetEnvironmentVariable("LS_POI_NR"), out int nv) ? nv : -1;   // Haus mit Anbau statt Garage zeigen
        WorldGen w = null; (Settlement s, Building b, int i) pick = default;
        float bestSlope = -1; (WorldGen w, (Settlement s, Building b, int i) pick, string sd) best = default;
        // angemeldete Arten der Bau-Threads gibt es erst ab ls-gen-3.1; LS_POI_VAR wählt eine Variante (PoiBlocks.VariantOf, z. B. „Baeckerei“)
        string gen = System.Environment.GetEnvironmentVariable("LS_POI_GEN") ?? (PoiBlocks.Kinds.ContainsKey(kind) ? "ls-gen-3.1" : WorldConfig.GeneratorVersion);   // LS_POI_GEN=ls-gen-3.1: Umfeld (Liste S) an Grundarten zeigen
        string want = System.Environment.GetEnvironmentVariable("LS_POI_VAR") ?? "";
        bool Want0(Building b) => want.Length == 0 || PoiBlocks.VariantOf(b).Contains(want);
        // S-Straße (Lord 9.12.): Musterhaus hat Haustür und Einfahrt an +z, also nur Bauplätze mit der nächsten Straße an +z und ≥ 1 m vor dem Zaun
        bool WantW(WorldGen wg, Building b) => Want0(b) && (!muster || RoadSide(wg, b) is (2, >= 1f and < 12f));
        foreach (var sd in new[] { seed, "LORD-16", "E5", "F6", "G7", "H8", "K9" }.Distinct())
        {
            w = new WorldGen(new WorldConfig { Seed = sd, Generator = gen });
            var ww = w;
            pick = w.Settlements.OrderBy(s => s.Type == SettlementType.City ? 1 : 0).ThenBy(s => s.Id)
                .SelectMany(s => s.Buildings.Select((b, i) => (s, b, i)))
                .Where(x => x.b.Kind == kind && x.b.State == state && WantW(ww, x.b) && !ww.Bunkers.Any(bk => bk.Settlement == ww.Settlements.IndexOf(x.s) && bk.Building == x.i))
                .OrderByDescending(x => hang ? (x.b.Kind == BuildingKind.House && Style(ww, x.s, x.b, x.i).Contains("|flach") ? -1f : Slope(ww, x.b)) : (x.b.Porch > 0 ? 1 : 0) + (x.b.AnnexSide >= 0 ? (anbau ? 8 : 2) : 0) + (x.b.GarageSide >= 0 ? 4 : 0) - (x.b.Size.X * x.b.Size.Y > 90 ? 16 : 0)).FirstOrDefault();   // gegliederte Häuser zuerst zeigen (Hang: steilste Lage)
            if (nr >= 0)
            {
                // Varianten (Bild-QS R4 P1-2): je Nummer eine andere Bauform (Veranda, Anbau, Garage, Grundfläche)
                var groups = w.Settlements.SelectMany(s => s.Buildings.Select((b, i) => (s, b, i)))
                    .Where(x => x.b.Kind == kind && x.b.State == state && WantW(ww, x.b) && !ww.Bunkers.Any(bk => bk.Settlement == ww.Settlements.IndexOf(x.s) && bk.Building == x.i))
                    .GroupBy(x => (x.b.Porch > 0, x.b.AnnexSide >= 0, x.b.GarageSide >= 0, (int)MathF.Round(x.b.Size.X * x.b.Size.Y), PoiBlocks.VariantOf(x.b) + Style(ww, x.s, x.b, x.i)))
                    .OrderByDescending(g => (g.Key.Item1 ? 1 : 0) + (g.Key.Item2 ? 1 : 0) + (g.Key.Item3 ? 1 : 0)).ThenByDescending(g => g.Key.Item1).ThenByDescending(g => g.Key.Item3).ThenByDescending(g => g.Key.Item4).ToList();
                // je Nummer eine andere Gliederung (Veranda/Anbau/Garage, Dachform, Verandalänge), gegliederte zuerst; erst wenn keine neue Gliederung übrig ist, andere Grundfläche
                var forms = groups.GroupBy(g => (g.Key.Item1, g.Key.Item2, g.Key.Item3, g.Key.Item5)).Select(f => f.First()).ToList();
                // Dachform reihum: je Nummer zuerst eine noch nicht gezeigte Dachform (Flach, First quer, längs)
                forms = forms.Select((f, k) => (f, k)).OrderBy(t => forms.Take(t.k).Count(o => Roof(o.Key.Item5) == Roof(t.f.Key.Item5))).ThenBy(t => t.k).Select(t => t.f).ToList();
                var rest = groups.Except(forms).ToList();
                var order = forms.Concat(rest).ToList();
                // Wohnhaus: je Nummer eine feste Kombination aus Dachform und Flügel, damit Varianten aus verschiedenen Seeds nie gleich aussehen (Bau/Welt R52 P2)
                if (kind == BuildingKind.House)
                {
                    var wantForm = new[] { ("laengs", 'G'), ("quer", 'G'), ("flach", '-'), ("laengs", 'A'), ("quer", 'A') }[nr % 5];
                    var hit = order.FirstOrDefault(g => Roof(g.Key.Item5) == wantForm.Item1 && (wantForm.Item2 == '-' || (wantForm.Item2 == 'G' ? g.Key.Item3 : g.Key.Item2)));
                    if (hit != null) order.Insert(0, hit);
                }
                // Hütte: drei feste Formen (Bild-QS/Bau-Welt R4d P1: V2 war Doppel von V0) – 0 First quer mit Vordach, 1 First längs ohne, 2 First längs mit Vordach (sonst quer ohne)
                if (kind == BuildingKind.Hut)
                {
                    var wants = new[] { new[] { ("quer", true) }, new[] { ("laengs", false) }, new[] { ("laengs", true), ("quer", false) } }[nr % 3];
                    var hit = wants.Select(t => order.FirstOrDefault(g => Roof(g.Key.Item5) == t.Item1 && g.Key.Item1 == t.Item2)).FirstOrDefault(g => g != null);
                    if (hit == null) { pick = default; continue; }   // Form im nächsten Seed suchen
                    pick = hit.First(); seed = sd; break;
                }
                int idx = kind == BuildingKind.House && order.Count > 0 && Roof(order[0].Key.Item5) == new[] { "laengs", "quer", "flach", "laengs", "quer" }[nr % 5] ? 0 : nr;
                if (order.Count > 0) pick = order[idx % order.Count].First();
            }
            // Hang: steilste Lage über alle Seeds (Ober-QS R4c: Hütten-Hangbild war fast eben)
            if (hang && pick.b != null)
            {
                float sl = Slope(w, pick.b);
                if (sl > bestSlope) { bestSlope = sl; best = (w, pick, sd); }
                continue;
            }
            if (pick.b != null) { seed = sd; break; }
        }
        if (hang && best.w != null) { (w, pick, seed) = best; GD.Print($"PoiVorschau Hang: Gefälle {bestSlope:0.00} m über den Grundriss"); }
        if (pick.b == null) { GD.PrintErr($"PoiVorschau: kein {kind} {state}"); return; }
        if (muster)
        {
            // S-Straße Lageplan: Straßenpunkte bis 30 m um den Grundriss, örtlich zur Grundrissecke (x0, z0) des Musterhauses
            var fpc = pick.b.Footprint; var near = new List<string>(); float rbest = 1e9f; int side = -1;
            foreach (var rd in w.Roads)
                for (int i = 0; i < rd.Points.Count; i++)
                {
                    var q = rd.Points[i];
                    if (fpc.Grow(80f).HasPoint(q)) near.Add(FormattableString.Invariant($"{q.X - fpc.Position.X:0.0},{q.Y - fpc.Position.Y:0.0},{rd.Width:0.0}{(i == rd.Points.Count - 1 ? ";" : "")}"));
                    if (i == 0) continue;
                    var a0 = rd.Points[i - 1]; var dd = q - a0; var cc = fpc.GetCenter();
                    float t = dd.LengthSquared() < 1e-4f ? 0 : Math.Clamp((cc - a0).Dot(dd) / dd.LengthSquared(), 0, 1);
                    var hit = a0 + dd * t; float dist = hit.DistanceTo(cc);
                    if (dist < rbest) { rbest = dist; var o = hit - cc; side = MathF.Abs(o.X) * fpc.Size.Y > MathF.Abs(o.Y) * fpc.Size.X ? (o.X > 0 ? 1 : 3) : (o.Y > 0 ? 2 : 0); }
                }
            GD.Print($"PoiVorschau Lageplan: nächste Straße Seite {side} in {rbest:0.0} m von der Grundrissmitte, Straßenrand {RoadSide(w, pick.b).gap:0.0} m vor dem Zaun; Punkte {string.Join(" ", near)}");
        }
        if (muster) { Musterhaus.Prepare(pick.b); GD.Print($"PoiVorschau Musterhaus: Straßenseite laut Generator {Musterhaus.OrigDoorSide}, Haustür Seite {pick.b.DoorSide}"); }
        var st = new Structure(77, "POI", 5);
        PoiBlocks.PreviewPlinth = hang ? null : Sockel;
        // LS_POI_SCHNITT=<Zellen über dem Erdgeschossboden>: Grundrissbild, alles ab dieser Höhe weg (1 = EG bis 1 m, 4 = OG bis 1 m)
        if (float.TryParse(System.Environment.GetEnvironmentVariable("LS_POI_SCHNITT"), System.Globalization.CultureInfo.InvariantCulture, out float schnitt))
            PoiBlocks.SchnittY = (int)MathF.Round(pick.b.GroundY) + schnitt;   // Außentreppe bis zur Vorschau-Ebene (am Hang bis zum echten Gelände)
        // LS_POI_GLB="glb:<name>[:grad[:zustand]]@dx,dz;…": glb-Blöcke als Spielnachweis (dx/dz ab Gebäudemitte, Höhe = Erdgeschossboden)
        var glbEnv = System.Environment.GetEnvironmentVariable("LS_POI_GLB");
        if (!string.IsNullOrEmpty(glbEnv))
        {
            PoiBlocks.TestDeko = new();
            foreach (var e in glbEnv.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var ab = e.Split('@'); var xy = ab[1].Split(',');
                PoiBlocks.TestDeko.Add((new Vector3(pick.b.Center.X + float.Parse(xy[0], System.Globalization.CultureInfo.InvariantCulture), (int)MathF.Round(pick.b.GroundY) + 0.5f, pick.b.Center.Y + float.Parse(xy[1], System.Globalization.CultureInfo.InvariantCulture)), new Vector2(0, 1), ab[0]));
            }
        }
        var p = PoiBlocks.Build(st, pick.b, pick.s, new List<BuildingFactory.ContainerInfo>(), w, new InteractWorld(), null,
            new Rng(Rng.Mix(w.SeedHash, (ulong)(pick.s.Id * 1000 + pick.i) + 0xB10C)));
        var (sEnd, sGap) = PoiBlocks.StairCheck(w, p);
        if (muster)
        {
            var z = MusterhausAussen.ZaunCheck(p, (x, zz) => PoiBlocks.PreviewPlinth is float pp ? p.Yg - pp : w.Height(x, zz));
            GD.Print($"PoiVorschau Zufahrt (S-Straße): Einfahrt (3 Spuren) vom Zaun bis auf die Straße {Musterhaus.ZufahrtLaenge:0.0} m, Haustürweg vom Tor bis auf die Straße {Musterhaus.WegLaenge:0.0} m");
            GD.Print($"PoiVorschau Außenvariante: {MusterhausAussen.LetzteVariante}; Haustechnik-Anker: {string.Join(", ", MusterhausAussen.Anker.Select(a => a.art))}");
            GD.Print($"PoiVorschau Zaun (Nachtrag S-Anschluss): {z.felder} Felder, {z.ecken} Ecken, Fußspalt max {z.fuss * 100:0} cm, Eckspalt max {z.eck * 100:0} cm, offene Enden {z.enden}");
        }
        GD.Print($"PoiVorschau Treppen (Nachtrag R): letzte Steigung max {sEnd:0.00} m, Spalt unter Unterbau max {sGap:0.00} m");
        var root = st.Instantiate();
        if (muster)
        {
            // Maßstab M (Maßstab-Wächter R1i): 1,80-m-Figur vor der Kaminöffnung (Wohnzimmer, Objektebene) und in der Einfahrt vor dem Zaun
            int mx = (int)MathF.Round(pick.b.Footprint.Position.X - 0.5f), mz = (int)MathF.Round(pick.b.Footprint.Position.Y - 0.5f);
            root.AddChild(Figur(new Vector2(mx + 3.3f, mz + 1.2f), p.Yg));
            root.AddChild(Figur(new Vector2(mx - 1.5f, mz + Musterhaus.D + 11.5f), p.Yg - Sockel));
        }
        if (hang) root.AddChild(Gelaende(w, pick.b.Plot.Grow(16f)));
        if (muster && !hang) { root.AddChild(StrassenDecke(w, pick.b.Footprint.Grow(45f), p.Yg - Sockel + 0.004f)); var rt = root; GetTree().ProcessFrame += () => GrasWeg(w, rt); }
        AddChild(root);
        var lot = pick.b.Lot.Size != Vector2.Zero ? pick.b.Lot : pick.b.Footprint;
        var door = pick.b.Openings.FirstOrDefault(o => o.Door);
        if (System.Environment.GetEnvironmentVariable("LS_POI_INNEN") == "1" && door.Door)
        {
            // Innenansicht: Punkt hinter der Haustür auf den Ursprung, Blick vom Ursprung nach −z geht in den Raum (Tür liegt bei +z)
            root.Position = new Vector3(-door.Inside.X, -p.Yg + Sockel, -door.Inside.Y);
            var pivot = new Node3D { Basis = new Basis(Vector3.Up, -MathF.Atan2(door.Out.X, door.Out.Y)) };
            RemoveChild(root); pivot.AddChild(root); AddChild(pivot);
            // Maßstabsfigur in jedem Innenbild (Bau/Welt-QS R2): Raummitte geradeaus und je eine links und rechts
            var perpI = new Vector2(-door.Out.Y, door.Out.X);
            var room = pick.b.Interior.Grow(-0.45f);
            foreach (var (d, sd) in new[] { (2.6f, 0.4f), (1.8f, 2.0f), (1.8f, -2.0f) })
            {
                var at = door.Inside - door.Out * d + perpI * sd;
                at = new Vector2(Math.Clamp(at.X, room.Position.X, room.End.X), Math.Clamp(at.Y, room.Position.Y, room.End.Y));
                root.AddChild(Figur(at, p.Yg));
            }
            GD.Print($"PoiVorschau innen: Tür {door.Pos} nach außen {door.Out}, Innenpunkt {door.Inside}");
        }
        else if (System.Environment.GetEnvironmentVariable("LS_POI_MITTE") == "1" && door.Door)
        {
            // Fassadenbilder: Grundrissmitte auf den Ursprung, Haustür zeigt nach +z
            var c = pick.b.Footprint.GetCenter();
            root.Position = new Vector3(-c.X, -p.Yg + Sockel, -c.Y);
            var pivot = new Node3D { Basis = new Basis(Vector3.Up, -MathF.Atan2(door.Out.X, door.Out.Y)) };
            RemoveChild(root); pivot.AddChild(root); AddChild(pivot);
            root.AddChild(Figur(door.Pos + door.Out * 0.34f + new Vector2(-door.Out.Y, door.Out.X) * 1.2f, p.Yg));   // Maßstab M-34: auf dem Fußboden in der Fassadenebene neben der Tür
            // Innenbilder (Inneneinrichter 9.12.): LS_POI_FIGUREN="lx,lz,geschoss;…" stellt 1,80-m-Figuren an örtliche Hauskoordinaten (0 = EG, 1 = OG)
            foreach (var f in (System.Environment.GetEnvironmentVariable("LS_POI_FIGUREN") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var t = f.Split(',').Select(q => float.Parse(q, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                float fy = p.Yg + (t.Length > 3 ? t[3] : t.Length > 2 && t[2] > 0 ? Musterhaus.Geschoss : 0f);   // 4. Feld: Standhöhe über EG (Podest)
                if (PoiBlocks.SchnittY is float cutF && fy >= cutF) continue;   // Schnittbild: keine Figuren über der Schnitthöhe (schweben sonst)
                root.AddChild(Figur(new Vector2(p.X0 + t[0], p.Z0 + t[1]), fy));
            }
            // an den übrigen Fassaden je eine Figur auf dem Gelände vor der Außenflucht (samt Anbau), damit jedes Fassadenbild eine hat
            var plot = pick.b.Plot;
            foreach (int side in new[] { 0, 1, 2, 3 })
            {
                if (side == pick.b.DoorSide) continue;
                var o = side switch { 0 => new Vector2(0, -1), 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => new Vector2(-1, 0) };
                var mid = plot.GetCenter() + o * ((side is 0 or 2 ? plot.Size.Y : plot.Size.X) / 2 + 0.6f) + new Vector2(-o.Y, o.X) * 1.2f;
                root.AddChild(Figur(mid, p.Yg - Sockel));
            }
            var sz = pick.b.Footprint.Size; bool quer = MathF.Abs(door.Out.X) > 0.5f;
            var pl = pick.b.Plot.Size;
            GD.Print($"PoiVorschau Maße: breit {(quer ? sz.Y : sz.X)} tief {(quer ? sz.X : sz.Y)}, mit Veranda/Anbau breit {(quer ? pl.Y : pl.X)} tief {(quer ? pl.X : pl.Y)}, Mitte versetzt {(pick.b.Plot.GetCenter() - c).Rotated(MathF.Atan2(door.Out.X, door.Out.Y))}, Veranda {pick.b.Porch}, Anbau {pick.b.AnnexSide}, Garage {pick.b.GarageSide}");
        }
        else root.Position = new Vector3(-lot.GetCenter().X, -p.Yg + Sockel, -lot.GetCenter().Y);   // Boden knapp über der Vorschau-Ebene
        if (p.Cells.Count > 0)
        {
            // Maße für QS_CHECK (Maßstab-Liste M): Außenmaß Rohbau ohne Sockel, Höhe Boden bis First
            var keys = p.Cells.Where(kv => kv.Value.Part is not (PoiBlocks.Part.Fundament or PoiBlocks.Part.Dach or PoiBlocks.Part.Vordach or PoiBlocks.Part.Stuetze or PoiBlocks.Part.Insel)).Select(kv => kv.Key).ToList();
            if (keys.Count > 0)
                GD.Print($"PoiVorschau Rohbau: Zellen x {keys.Max(k => k.x) - keys.Min(k => k.x) + 1} × z {keys.Max(k => k.z) - keys.Min(k => k.z) + 1}, Höhe {keys.Max(k => k.y) - p.Yg + 1} Zellen über Boden");
        }
        // Liste P (Bau/Welt-QS): Draw Calls (Flächen je Netz), Dreiecke, Instanzen je Gebäude – nach dem ersten Bild, wenn alle Netze stehen
        GetTree().CreateTimer(0.3).Timeout += () =>
        {
            int meshes = 0, surf = 0, multi = 0, inst = 0, mmSurf = 0; long tris = 0, mmTris = 0;
            void Walk(Node n)
            {
                if (n.Name.ToString().StartsWith("Massstab")) return;
                if (n is MeshInstance3D mi && mi.Mesh != null && mi.Visible)
                {
                    meshes++; surf += mi.Mesh.GetSurfaceCount();
                    tris += mi.Mesh.GetFaces().Length / 3;
                }
                if (n is MultiMeshInstance3D mm && mm.Multimesh?.Mesh != null)
                {
                    multi++; inst += mm.Multimesh.InstanceCount; mmSurf += mm.Multimesh.Mesh.GetSurfaceCount();
                    mmTris += (long)mm.Multimesh.Mesh.GetFaces().Length / 3 * mm.Multimesh.InstanceCount;
                }
                foreach (var c in n.GetChildren()) Walk(c);
            }
            Walk(root);
            GD.Print($"PoiVorschau Liste P Stufen: {ListePStufen.Text(root)}");
            GD.Print($"PoiVorschau Liste P: {meshes} Netze mit {surf} Flächen (Draw Calls ohne Instanzen), {tris} Dreiecke; Instanzen: {multi} MultiMesh mit {inst} Stück, {mmSurf} Draw Calls, {mmTris} Dreiecke");
        };
        if (System.Environment.GetEnvironmentVariable("LS_POI_NUR_INFO") == "1") GetTree().CreateTimer(0.6).Timeout += () => GetTree().Quit();
        GD.Print($"PoiVorschau: {kind} {state} in {pick.s.Name} ({seed}), {p.Cells.Count} Blöcke, {p.Removed} durch Zustand entfernt, {p.Dropped} ohne Halt, Dach {(p.Flat ? "flach" : p.RidgeAcross ? "First quer" : "First längs")}{(p.PorchFull ? ", Veranda ganze Fassade" : "")}");
    }
}
