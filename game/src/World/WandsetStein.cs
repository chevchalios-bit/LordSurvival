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

    /// <summary>Betonschalung je Variante: _v2/_v4 = Grossflaechenschalung (1), sonst Bretter (0).</summary>
    public static float SchalTyp(Node n)
    {
        for (var p = n; p != null; p = p.GetParent())
        {
            string nm = p.Name.ToString();
            if (!nm.Contains("wandset_")) continue;
            return (nm.Contains("_v2") || nm.Contains("_v4")) ? 1f : 0f;
        }
        return 0f;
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
                    _cache[key] = sm;
                }
                mi.SetSurfaceOverrideMaterial(s, sm); n++;
                if (tv > 1) mi.SetInstanceShaderParameter("schal_typ", SchalTyp(mi));
            }
        }
        return n;
    }
}
