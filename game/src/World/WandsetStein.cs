using System.Collections.Generic;
using System.Text.RegularExpressions;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Klinker-Wandsets (Master v19 Kap. 04d): Steinauswahl nach Weltposition im Shader (assets/materials/wandset_stein.gdshader).
/// Tauscht beim Platzieren das Atlas-Material der GLB gegen ein ShaderMaterial (Texturen aus dem GLB, je Atlas gecacht).
/// LS_STEIN_ALT=1 schaltet den Tausch ab (Gegenprobe: statische Steinwahl der GLB).
/// </summary>
public static class WandsetStein
{
    const string ShaderPfad = "res://assets/materials/wandset_stein.gdshader";
    static Shader _shader;
    static readonly Dictionary<(ulong, int, int), ShaderMaterial> _cache = new();
    static readonly Regex Namen = new(@"^ls_wandset_atlas_\w+?_n(\d+)d(\d+)(?:_v(\d+)y(\d+))?", RegexOptions.Compiled);

    public static bool Aus => System.Environment.GetEnvironmentVariable("LS_STEIN_ALT") == "1";

    /// <summary>Spiegel der Shader-Auswahl (Test): Weltpunkt des Steinanfangs.</summary>
    public static Vector3 SteinPunkt(Transform3D block, int k, int lage)
    {
        float off = (lage % 2 != 0) ? 0.125f : 0f;
        return block * new Vector3(-0.75f + off + 0.25f * k, (lage + 0.5f) / 12f, 0f);
    }

    static float H31(float x, float y, float z)
    {
        static float Fr(float v) => v - Mathf.Floor(v);
        x = Fr(x * 0.1031f); y = Fr(y * 0.1030f); z = Fr(z * 0.0973f);
        float d = x * (y + 33.33f) + y * (x + 33.33f) + z * (x + 33.33f);
        x += d; y += d; z += d;
        return Fr((x + y) * z);
    }

    /// <summary>Atlaszelle, die der Shader für den Steinpunkt wählt (nur zum Prüfen).</summary>
    public static int Zelle(Vector3 punkt, int nNorm, int nDunkel, float dunkelAnteil = 0.07f)
    {
        static float Rd(float v) => Mathf.Round(v * 20f) % 1024f;
        float kx = Rd(punkt.X), ky = Rd(punkt.Y), kz = Rd(punkt.Z);
        float h = H31(kx + 7f, ky + 13f, kz + 3f), h2 = H31(kx + 31f, ky + 5f, kz + 17f);
        if (h < dunkelAnteil && nDunkel > 0) return nNorm + Mathf.Min((int)(h2 * nDunkel), nDunkel - 1);
        return Mathf.Min((int)(h2 * nNorm), nNorm - 1);
    }

    /// <summary>Bodenhoehe (x, z) fuer den Feuchtesockel; die Welt setzt sie (LandWater). Ohne Welt (Vorschau) bleibt sockel_y = 0.</summary>
    public static System.Func<float, float, float> BodenHoehe;

    /// <summary>Fuss des Spritzwassersockels = Gelaendehoehe am Standort des platzierten Blocks (nur Meshes mit Welt-Shader). Ohne Welt nichts tun.</summary>
    public static void SockelSetzen(Node3D block)
    {
        if (Aus || BodenHoehe == null || block == null) return;
        var p = block.IsInsideTree() ? block.GlobalPosition : (block.GetParent() is Node3D e ? e.Transform * block.Position : block.Position);
        float y = BodenHoehe(p.X, p.Z);
        foreach (var c in block.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)c;
            for (int s = 0; s < (mi.Mesh?.GetSurfaceCount() ?? 0); s++)
                if (mi.GetSurfaceOverrideMaterial(s) is ShaderMaterial) { mi.SetInstanceShaderParameter("sockel_y", y); break; }
        }
    }

    /// <summary>
    /// Laibungs-Slot eines Fensterblocks (Material "ls_laibung*", UV2.y = -4): bekommt das Wandmaterial des Nachbarblocks,
    /// damit das Fenster unabhaengig von der Wandart nahtlos in Klinker (Ziegelverband nach Weltposition) oder Stahlbeton (Schalung) sitzt.
    /// Ohne Nachbar/Wandart bleibt das Putz-Material der GLB.
    /// </summary>
    public static int LaibungBelegen(Node fenster, Node nachbar)
    {
        if (Aus || fenster == null || nachbar == null) return 0;
        ShaderMaterial sm = null;
        foreach (var c in nachbar.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)c;
            for (int s = 0; s < (mi.Mesh?.GetSurfaceCount() ?? 0) && sm == null; s++)
                if (mi.GetSurfaceOverrideMaterial(s) is ShaderMaterial m && ((m.ResourceName ?? "").StartsWith("ls_wandset_atlas") || (m.ResourceName ?? "").StartsWith("ls_beton_scan"))) sm = m;
            if (sm != null) break;
        }
        return sm == null ? 0 : LaibungSetzen(fenster, sm);
    }

    /// <summary>Wie oben, aber nach Wandart ("klinker", "beton", "stahlbeton"); "putz" oder unbekannt = nichts tun.</summary>
    public static int LaibungBelegen(Node fenster, string wandArt)
    {
        if (Aus || fenster == null || (wandArt != "klinker" && wandArt != "stahlbeton" && wandArt != "beton")) return 0;
        string pf = $"res://assets/neue_bloecke/ls_block_wandset_{wandArt}_voll_1x1.glb";
        if (!ResourceLoader.Exists(pf)) return 0;
        var ref_ = GD.Load<PackedScene>(pf).Instantiate();
        Anwenden(ref_);
        int n = LaibungBelegen(fenster, ref_);
        ref_.Free();
        return n;
    }

    /// <summary>
    /// Fuer zusammengesetzte Szenen (Vorschau, Gebaeude als Ganzes): jeder direkte Kindknoten mit Laibungs-Slot bekommt das Wandmaterial seines naechsten Nachbarn
    /// (Mittelpunkt-Abstand &lt;= 4 m, Schaufenster bis 4 m breit), der ein Atlas-ShaderMaterial traegt. Einzeln platzierte Bloecke nutzen LaibungBelegen(Knoten, Wandart).
    /// </summary>
    public static int LaibungNachbarn(Node root)
    {
        if (Aus || root == null) return 0;
        Oberkanten(root);
        int n = 0;
        var kinder = new List<Node3D>();
        foreach (var k in root.GetChildren()) if (k is Node3D n3) kinder.Add(n3);
        foreach (var f in kinder)
        {
            if (!HatLaibung(f)) continue;
            Node3D best = null; float bd = 4.0f;
            foreach (var o in kinder)
            {
                if (o == f || HatLaibung(o)) continue;
                float d = (o.Position - f.Position).Length();
                if (d <= bd) { bd = d; best = o; }
            }
            if (best != null)
            {
                int m = LaibungBelegen(f, best); n += m;
                if (m > 0 && (IstBeton(best) || f.FindChild("ls_fahnen*", true, false) != null)) Schmutzfahnen(f);      // Marker ls_fahnen (p46): auch auf Klinker
            }
        }
        Elektrik(root);
        return n;
    }

    static bool HatLaibung(Node3D k)
    {
        foreach (var c in k.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mesh = ((MeshInstance3D)c).Mesh; if (mesh == null) continue;
            for (int s = 0; s < mesh.GetSurfaceCount(); s++) if ((mesh.SurfaceGetMaterial(s)?.ResourceName ?? "").StartsWith("ls_laibung")) return true;
        }
        return false;
    }

    /// <summary>Glatter Klinker-Wandblock (Innenputz), ohne Laibung: nur solche duerfen Dose/Schlitz tragen oder daneben stehen.</summary>
    static bool IstPutzwand(Node3D k)
    {
        if (HatLaibung(k)) return false;
        foreach (var c in k.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)c;
            for (int s = 0; s < (mi.Mesh?.GetSurfaceCount() ?? 0); s++)
                if (mi.GetSurfaceOverrideMaterial(s) is ShaderMaterial m && (m.ResourceName ?? "").StartsWith("ls_wandset_atlas")) return true;
        }
        return false;
    }

    /// <summary>
    /// Dose und Leitungsschlitz im Innenputz (Standard aus): je Geschoss (4 Bloecke) an ausgewaehlten Wandsaeulen. Nur wenn die Saeule und
    /// beide Nachbarsaeulen laengs der Wand in Hoehe 0..2 glatte Wandbloecke sind - also nie in oder neben Fenster, Tuer oder Sturz;
    /// leere Zellen und Wandenden zaehlen wie Oeffnungen. Einzeln platzierte Bloecke (ohne Nachbarn) bekommen nie eine Dose.
    /// Liefert die Anzahl der Saeulen.
    /// </summary>
    public static int Elektrik(Node root, float anteil = 0.3f)
    {
        if (Aus || root == null) return 0;
        static Vector3I Zellschluessel(Vector3 p) => new(Mathf.RoundToInt(p.X * 2f), Mathf.RoundToInt(p.Y * 2f), Mathf.RoundToInt(p.Z * 2f));
        var wand = new Dictionary<Vector3I, Node3D>();
        foreach (var k in root.GetChildren())
            if (k is Node3D n && IstPutzwand(n)) wand[Zellschluessel(n.Position)] = n;
        float basis = root is Node3D r ? (r.IsInsideTree() ? r.GlobalPosition.Y : r.Position.Y) : 0f;
        var gewaehlt = new List<Vector3>();
        foreach (var k in root.GetChildren())
        {
            if (k is not Node3D n || Mathf.PosMod(Mathf.RoundToInt(n.Position.Y), 4) != 0 || !wand.ContainsKey(Zellschluessel(n.Position))) continue;
            var p = n.Position;
            if (H31(Mathf.Round(p.X * 2f) + 71f, Mathf.Round(p.Y) + 5f, Mathf.Round(p.Z * 2f) + 29f) >= anteil) continue;
            if (gewaehlt.Exists(g => Mathf.Abs(g.Y - p.Y) < 0.5f && g.DistanceTo(p) < 2.5f)) continue;
            var laengs = n.Basis.X.Normalized();
            var saeule = new List<Node3D>();
            bool frei = true;
            for (int h = 0; h < 3 && frei; h++)
                for (int seite = -1; seite <= 1 && frei; seite++)
                {
                    frei = wand.TryGetValue(Zellschluessel(p + laengs * seite + Vector3.Up * h), out var b);
                    if (frei && seite == 0) saeule.Add(b);
                }
            if (!frei) continue;
            gewaehlt.Add(p);
            foreach (var b in saeule)
                foreach (var c in b.FindChildren("*", "MeshInstance3D", true, false))
                    ((MeshInstance3D)c).SetInstanceShaderParameter("dose_y", basis + p.Y);
        }
        return gewaehlt.Count;
    }

    /// <summary>Zusammengesetzte Wand (direkte Kinder = 1-m-Bloecke): jede Saeule (x, z) bekommt ihre Oberkante als oben_y, damit Regenlaeufer
    /// und Kronenfeuchte an der Mauerkrone beginnen. Einzeln platzierte Bloecke behalten den Rueckfall im Shader (3-m-Kante).</summary>
    public static void Oberkanten(Node root)
    {
        var oben = new Dictionary<(int, int), float>();
        foreach (var k in root.GetChildren())
            if (k is Node3D n)
            {
                var key = (Mathf.RoundToInt(n.Position.X * 2f), Mathf.RoundToInt(n.Position.Z * 2f));
                float y = n.Position.Y + 1f;
                if (!oben.TryGetValue(key, out var v) || y > v) oben[key] = y;
            }
        if (oben.Count < 2) return;
        float basis = root is Node3D r ? (r.IsInsideTree() ? r.GlobalPosition.Y : r.Position.Y) : 0f;
        foreach (var k in root.GetChildren())
            if (k is Node3D n)
            {
                float y = basis + oben[(Mathf.RoundToInt(n.Position.X * 2f), Mathf.RoundToInt(n.Position.Z * 2f))];
                foreach (var c in n.FindChildren("*", "MeshInstance3D", true, false)) ((MeshInstance3D)c).SetInstanceShaderParameter("oben_y", y);
            }
    }

    static bool IstBeton(Node wand)
    {
        foreach (var c in wand.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)c;
            for (int s = 0; s < (mi.Mesh?.GetSurfaceCount() ?? 0); s++)
                if (mi.GetSurfaceOverrideMaterial(s) is ShaderMaterial m && ((m.ResourceName ?? "").StartsWith("ls_beton_scan") || (bool)m.GetShaderParameter("beton_scan").AsBool())) return true;
        }
        return false;
    }

    static Texture2D _fahne;
    /// <summary>Zwei Schmutzfahnen unter den Ecken der Fensterbank (Decal auf der Betonwand darunter).</summary>
    static void Schmutzfahnen(Node3D fenster)
    {
        if (fenster.HasNode("Fahne0")) return;
        var lo = new Vector3(9e9f, 9e9f, 9e9f); var hi = -lo;
        foreach (var c in fenster.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)c; if (mi.Mesh == null) continue;
            var t = mi.Transform; for (var p = mi.GetParent(); p is Node3D n3 && n3 != fenster; p = n3.GetParent()) t = n3.Transform * t;
            var box = t * mi.Mesh.GetAabb(); lo = lo.Min(box.Position); hi = hi.Max(box.End);
        }
        if (lo.X > hi.X) return;
        if (_fahne == null)
        {
            const int w = 32, h = 128;
            var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
            var rauschen = new FastNoiseLite { Seed = 11, Frequency = 0.11f };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float quer = 1f - Mathf.Abs((x + 0.5f) / w * 2f - 1f), lang = 1f - (float)y / h;
                    float a = Mathf.Clamp(quer * 1.3f, 0f, 1f) * Mathf.Pow(lang, 0.8f) * Mathf.Clamp(0.75f + rauschen.GetNoise2D(x * 3f, y * 0.4f) * 0.9f, 0f, 1f);
                    img.SetPixel(x, y, new Color(0.09f, 0.085f, 0.065f, a));
                }
            img.GenerateMipmaps();
            _fahne = ImageTexture.CreateFromImage(img);
        }
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? lo.X + 0.07f : hi.X - 0.07f, laenge = i == 0 ? 0.70f : 0.52f;
            // Decal projiziert entlang seiner -Y-Achse: Y zeigt aus der Wand (+Z), die Textur laeuft mit Z nach unten
            fenster.AddChild(new Decal
            {
                Name = "Fahne" + i, TextureAlbedo = _fahne, Size = new Vector3(0.17f, 0.08f, laenge), AlbedoMix = 0.9f,
                Basis = new Basis(Vector3.Right, Vector3.Back, Vector3.Down), Position = new Vector3(x, lo.Y - laenge / 2f + 0.02f, 0.5f),
                DistanceFadeEnabled = true, DistanceFadeBegin = 30f, DistanceFadeLength = 8f, UpperFade = 0.01f, LowerFade = 0.01f,
            });
        }
    }

    static readonly Dictionary<string, ShaderMaterial> _beton = new();
    static StandardMaterial3D _bank, _pvc;
    /// <summary>Weisser Kunststoffrahmen: nicht grell (Albedo 0,70, Rauheit 0,45) mit leichter Verschmutzung (Lord 16.12., Fernansicht).</summary>
    static StandardMaterial3D PvcWeiss(string name)
    {
        if (name == null || !name.StartsWith("ls_pvc_weiss")) return null;
        if (_pvc != null) return _pvc;
        var rampe = new Gradient { Offsets = new[] { 0.3f, 0.8f }, Colors = new[] { new Color(0.93f, 0.92f, 0.88f), Colors.White } };
        var tex = new NoiseTexture2D { Width = 256, Height = 256, Seamless = true, GenerateMipmaps = true, ColorRamp = rampe,
            Noise = new FastNoiseLite { Seed = 9, Frequency = 0.02f, FractalOctaves = 4 } };
        return _pvc = new StandardMaterial3D { ResourceName = "ls_pvc_weiss_matt", AlbedoColor = new Color(0.82f, 0.82f, 0.80f), AlbedoTexture = tex,
            Roughness = 0.45f, Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = new Vector3(1.6f, 1.6f, 1.6f) };
    }
    static readonly Dictionary<string, BaseMaterial3D> _profil = new();
    /// <summary>Weisse Fensterprofile (ls_pvcprofil_*, ls_fensterlack_*): Albedo auf etwa 180 daempfen (benutzt, nicht fabrikneu), damit sie aus der Ferne nicht fast weiss wirken.</summary>
    static BaseMaterial3D PvcProfil(BaseMaterial3D bm)
    {
        string name = bm.ResourceName;
        if (name == null || !(name.StartsWith("ls_pvcprofil") || name.StartsWith("ls_fensterlack"))) return null;
        if (_profil.TryGetValue(name, out var m)) return m;
        m = (BaseMaterial3D)bm.Duplicate();
        m.AlbedoColor = bm.AlbedoColor * new Color(0.74f, 0.74f, 0.73f);
        return _profil[name] = m;
    }
    /// <summary>Beton-Wandset (Lords Wahl 16.12.): Sichtbeton-Shader in Weltkoordinaten (Schaltafeln 2,5 x 1,25 m); verwittert = concrete_wall_007.</summary>
    static ShaderMaterial BetonBlock(string name)
    {
        if (name == null || !(name.StartsWith("ls_beton_heil") || name.StartsWith("ls_beton_verwittert"))) return null;
        if (System.Environment.GetEnvironmentVariable("LS_BETON_ALT") == "1") return null;
        string scan = name.StartsWith("ls_beton_verwittert") ? "concrete_wall_007" : "concrete_wall_006";
        if (_beton.TryGetValue(scan, out var m)) return m;
        if (!ResourceLoader.Exists(BetonOrdner + scan + "_diff_2k.jpg")) return null;
        m = new ShaderMaterial { ResourceName = "ls_beton_scan_" + scan, Shader = GD.Load<Shader>("res://assets/materials/beton_sicht.gdshader") };
        m.SetShaderParameter("alb", GD.Load<Texture2D>(BetonOrdner + scan + "_diff_2k.jpg"));
        m.SetShaderParameter("nrm", GD.Load<Texture2D>(BetonOrdner + scan + "_nor_gl_2k.jpg"));
        m.SetShaderParameter("arm", GD.Load<Texture2D>(BetonOrdner + scan + "_arm_2k.jpg"));
        m.SetShaderParameter("mass", scan.EndsWith("007") ? 2.16f : 2.0f);
        return _beton[scan] = m;
    }

    /// <summary>Kern-/Seitenflaechen eines Betonblocks (sichtbar als Laibung neben Fenstern und an Wandenden): derselbe Sichtbeton statt dunklem Mauergrund.</summary>
    static ShaderMaterial BetonKern(Mesh mesh, string name)
    {
        if (name == null || !name.StartsWith("ls_mauergrund")) return null;
        for (int s = 0; s < mesh.GetSurfaceCount(); s++)
            if (BetonBlock(mesh.SurfaceGetMaterial(s)?.ResourceName) is { } m) return m;
        return null;
    }

    /// <summary>Alu-Sohlbank: stumpfer (Rauheit 0,52) mit Schmutz-/Kratzerrauschen statt glatter Flaeche.</summary>
    static StandardMaterial3D Sohlbank(string name)
    {
        if (name == null || !name.StartsWith("ls_sohlbank_alu")) return null;
        if (_bank != null) return _bank;
        var rampe = new Gradient { Offsets = new[] { 0.25f, 0.75f }, Colors = new[] { new Color(0.90f, 0.89f, 0.86f), Colors.White } };
        var tex = new NoiseTexture2D { Width = 512, Height = 512, Seamless = true, GenerateMipmaps = true, ColorRamp = rampe,
            Noise = new FastNoiseLite { Seed = 5, Frequency = 0.008f, FractalOctaves = 4 } };
        return _bank = new StandardMaterial3D { ResourceName = "ls_sohlbank_alu_matt", AlbedoColor = Color.Color8(122, 124, 127), AlbedoTexture = tex,
            Roughness = 0.52f, Metallic = 0.3f, Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = new Vector3(1.4f, 1.4f, 1.4f) };
    }

    const string BetonOrdner = "res://assets/materials/beton/";
    /// <summary>Stahlbeton: Fotoscans (Poly Haven CC0) statt Atlaskachel. Fehlen die Dateien oder LS_BETON_ALT=1, bleibt die Kachel.</summary>
    static void BetonScans(ShaderMaterial sm, bool verwittert)
    {
        if (System.Environment.GetEnvironmentVariable("LS_BETON_ALT") == "1" || !ResourceLoader.Exists(BetonOrdner + "concrete_layers_02_diff_2k.jpg")) return;
        foreach (var (slot, name) in new[] { ("0", "concrete_layers_02"), ("1", "concrete_wall_008"), ("v", "concrete_wall_007") })
        {
            sm.SetShaderParameter("b_alb" + slot, GD.Load<Texture2D>(BetonOrdner + name + "_diff_2k.jpg"));
            sm.SetShaderParameter("b_nrm" + slot, GD.Load<Texture2D>(BetonOrdner + name + "_nor_gl_2k.jpg"));
            sm.SetShaderParameter("b_arm" + slot, GD.Load<Texture2D>(BetonOrdner + name + "_arm_2k.jpg"));
        }
        sm.SetShaderParameter("beton_scan", true);
        sm.SetShaderParameter("beton_verw", verwittert ? 1.0f : 0.0f);
    }

    const string PutzOrdner = "res://assets/materials/innenputz/innenputz_cc0_";
    /// <summary>Klinker-Rueckseite und Fensterfutter: Innenputz aus cc0-Scan (p51_innenputz.py). Fehlen die Dateien oder LS_PUTZ_ALT=1, bleibt der bisherige Putz.</summary>
    static void Innenputz(ShaderMaterial sm)
    {
        if (System.Environment.GetEnvironmentVariable("LS_PUTZ_ALT") == "1" || !ResourceLoader.Exists(PutzOrdner + "diff.jpg")) return;
        sm.SetShaderParameter("ip_alb", GD.Load<Texture2D>(PutzOrdner + "diff.jpg"));
        sm.SetShaderParameter("ip_nrm", GD.Load<Texture2D>(PutzOrdner + "nor_gl.jpg"));
        sm.SetShaderParameter("ip_rgh", GD.Load<Texture2D>(PutzOrdner + "rough.jpg"));
        sm.SetShaderParameter("ip_scan", true);
    }

    static int LaibungSetzen(Node fenster, ShaderMaterial sm)
    {
        int n = 0;
        foreach (var c in fenster.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)c; var mesh = mi.Mesh; if (mesh == null) continue;
            for (int s = 0; s < mesh.GetSurfaceCount(); s++)
                if ((mesh.SurfaceGetMaterial(s)?.ResourceName ?? "").StartsWith("ls_laibung")) { mi.SetSurfaceOverrideMaterial(s, sm); n++; }
        }
        return n;
    }

    static readonly System.Collections.Generic.Dictionary<(ulong, Vector4), ShaderMaterial> _glas = new();
    static readonly System.Collections.Generic.Dictionary<(ulong, int), Vector4> _glasFeld = new();

    /// <summary>UV-Rechteck (Ecke, Groesse) der Scheibe: nur die Flaechen der groessten Blickrichtung zaehlen, die schmalen Kanten der Glasplatte haben andere UVs.</summary>
    public static Vector4 GlasFeld(Mesh mesh, int flaeche)
    {
        var key = (mesh.GetRid().Id, flaeche);
        if (_glasFeld.TryGetValue(key, out var feld)) return feld;
        var a = mesh.SurfaceGetArrays(flaeche);
        var p = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var uv = a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var idx = a[(int)Mesh.ArrayType.Index].VariantType == Variant.Type.Nil ? null : a[(int)Mesh.ArrayType.Index].AsInt32Array();
        int anzahl = idx?.Length ?? p.Length;
        var summe = new float[3]; var lo = new Vector2[3]; var hi = new Vector2[3];
        for (int k = 0; k < 3; k++) { lo[k] = new Vector2(float.MaxValue, float.MaxValue); hi[k] = -lo[k]; }
        for (int t = 0; t + 2 < anzahl && uv.Length == p.Length; t += 3)
        {
            int i = idx?[t] ?? t, j = idx?[t + 1] ?? t + 1, l = idx?[t + 2] ?? t + 2;
            var n = (p[j] - p[i]).Cross(p[l] - p[i]).Abs();
            int achse = n.X > n.Y && n.X > n.Z ? 0 : n.Y > n.Z ? 1 : 2;
            summe[achse] += n.Length();
            lo[achse] = lo[achse].Min(uv[i]).Min(uv[j]).Min(uv[l]);
            hi[achse] = hi[achse].Max(uv[i]).Max(uv[j]).Max(uv[l]);
        }
        int dom = summe[0] > summe[1] && summe[0] > summe[2] ? 0 : summe[1] > summe[2] ? 1 : 2;
        var g = hi[dom] - lo[dom];
        feld = summe[dom] > 0f && g.X > 1e-4f && g.Y > 1e-4f ? new Vector4(lo[dom].X, lo[dom].Y, g.X, g.Y) : new Vector4(0f, 0f, 1f, 1f);
        return _glasFeld[key] = feld;
    }

    static readonly Dictionary<ulong, ShaderMaterial> _duenn = new();
    /// <summary>
    /// Duenne Wandsets Holz/Wellblech (p47, Material "ls_wandduenn_&lt;art&gt;_&lt;zustand&gt;_t*"): Brettstoesse, Maserungslage, Naegel, Rost und Loecher
    /// waehlt der Shader nach Weltposition, damit sich nichts je Meter wiederholt.
    /// </summary>
    static ShaderMaterial Duenn(BaseMaterial3D bm)
    {
        var m = Duenne.Match(bm.ResourceName ?? "");
        if (!m.Success || bm.AlbedoTexture == null) return null;
        var key = bm.AlbedoTexture.GetRid().Id;
        if (_duenn.TryGetValue(key, out var sm) && GodotObject.IsInstanceValid(sm)) return sm;
        sm = new ShaderMaterial { ResourceName = bm.ResourceName, Shader = GD.Load<Shader>("res://assets/materials/wandduenn.gdshader") };
        sm.SetShaderParameter("alb", bm.AlbedoTexture);
        sm.SetShaderParameter("nrm", bm.NormalTexture);
        sm.SetShaderParameter("orm", bm.RoughnessTexture ?? bm.AOTexture);
        sm.SetShaderParameter("holz", m.Groups[1].Value == "holz");
        sm.SetShaderParameter("zustand", System.Array.IndexOf(new[] { "heil", "verwittert", "beschaedigt", "zerstoert" }, m.Groups[2].Value));
        return _duenn[key] = sm;
    }
    static readonly Regex Duenne = new(@"^ls_wandduenn_(holz|wellblech)_(heil|verwittert|beschaedigt|zerstoert)_", RegexOptions.Compiled);

    /// <summary>Fensterscheiben (nicht Risse und Scherben) bekommen den Glas-Shader: durchsichtig mit Spiegelung (Lord 16.12. „die fenster sind durchsichtig ?“).</summary>
    static ShaderMaterial Glas(Mesh mesh, int flaeche, BaseMaterial3D bm)
    {
        if (!(bm.ResourceName ?? "").StartsWith("ls_fensterglas") || bm.AlbedoTexture == null) return null;
        var feld = GlasFeld(mesh, flaeche);
        var key = (bm.AlbedoTexture.GetRid().Id, feld);
        if (_glas.TryGetValue(key, out var m) && GodotObject.IsInstanceValid(m)) return m;
        m = new ShaderMaterial { ResourceName = bm.ResourceName, Shader = GD.Load<Shader>("res://assets/materials/fensterglas.gdshader") };
        m.SetShaderParameter("alb", bm.AlbedoTexture);
        m.SetShaderParameter("orm", bm.RoughnessTexture);
        m.SetShaderParameter("uv_feld", feld);
        return _glas[key] = m;
    }

    public static int Anwenden(Node root)
    {
        if (Aus) return 0;
        int n = 0;
        foreach (var c in root.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)c;
            var mesh = mi.Mesh; if (mesh == null) continue;
            for (int s = 0; s < mesh.GetSurfaceCount(); s++)
            {
                if (mesh.SurfaceGetMaterial(s) is not BaseMaterial3D bm) continue;
                if (Glas(mesh, s, bm) is { } glas) { mi.SetSurfaceOverrideMaterial(s, glas); n++; continue; }
                if (Duenn(bm) is { } duenn) { mi.SetSurfaceOverrideMaterial(s, duenn); n++; continue; }
                if (BetonBlock(bm.ResourceName) is { } beton) { mi.SetSurfaceOverrideMaterial(s, beton); n++; if (BodenHoehe != null) { var bp = mi.IsInsideTree() ? mi.GlobalPosition : mi.Position; mi.SetInstanceShaderParameter("sockel_y", BodenHoehe(bp.X, bp.Z)); } continue; }
                if (BetonKern(mesh, bm.ResourceName) is { } kern) { mi.SetSurfaceOverrideMaterial(s, kern); n++; continue; }
                if (PvcWeiss(bm.ResourceName) is { } pvc) { mi.SetSurfaceOverrideMaterial(s, pvc); n++; continue; }
                if (PvcProfil(bm) is { } profil) { mi.SetSurfaceOverrideMaterial(s, profil); n++; continue; }
                if (Sohlbank(bm.ResourceName) is { } bank) { mi.SetSurfaceOverrideMaterial(s, bank); n++; continue; }
                var m = Namen.Match(bm.ResourceName ?? "");
                if (!m.Success) continue;
                int nn = int.Parse(m.Groups[1].Value), nd = int.Parse(m.Groups[2].Value);
                int tv = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 1, ty = m.Groups[4].Success ? int.Parse(m.Groups[4].Value) : 0;
                if ((nn <= 0 && tv <= 1) || bm.AlbedoTexture == null) continue;
                var key = (bm.AlbedoTexture.GetRid().Id, nn, nd);
                if (!_cache.TryGetValue(key, out var sm))
                {
                    _shader ??= GD.Load<Shader>(ShaderPfad);
                    var alb = bm.AlbedoTexture; var sz = alb.GetSize();
                    sm = new ShaderMaterial { Shader = _shader, ResourceName = bm.ResourceName };
                    sm.SetShaderParameter("alb", alb);
                    sm.SetShaderParameter("nrm", bm.NormalTexture);
                    sm.SetShaderParameter("orm", bm.RoughnessTexture ?? bm.AOTexture);
                    sm.SetShaderParameter("atlas_px", new Vector2(sz.X, sz.Y));
                    sm.SetShaderParameter("n_norm", nn - nd);
                    sm.SetShaderParameter("n_dark", nd);
                    sm.SetShaderParameter("tile_nv", tv); sm.SetShaderParameter("tile_y0", (float)ty);
                    if (tv > 1 && nn == 0) BetonScans(sm, (bm.ResourceName ?? "").Contains("verw"));
                    if (nn > 0) Innenputz(sm);
                    _cache[key] = sm;
                }
                mi.SetSurfaceOverrideMaterial(s, sm); n++;
                if (tv > 1 && BodenHoehe != null)
                {
                    var gp = mi.IsInsideTree() ? mi.GlobalPosition : mi.Position;
                    mi.SetInstanceShaderParameter("sockel_y", BodenHoehe(gp.X, gp.Z));
                }
            }
        }
        return n;
    }
}
