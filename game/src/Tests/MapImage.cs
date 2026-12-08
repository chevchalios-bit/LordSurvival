using System;
using System.Linq;
using Godot;
using LordSurvival.World;

namespace LordSurvival.Tests;

/// <summary>Übersichtskarte einer Welt als PNG (Gelände schattiert, Straßen nach Klasse, Gebäude nach Bezirk) zur Sichtprüfung.</summary>
public static class MapImage
{
    public static void Write(WorldGen w, string path, int px = 1536)
    {
        var img = Image.CreateEmpty(px, px, false, Image.Format.Rgb8);
        float mpp = w.Cfg.Size / (float)px;
        float X(int i) => -w.Half + (i + 0.5f) * mpp;
        for (int j = 0; j < px; j++)
            for (int i = 0; i < px; i++)
            {
                float x = X(i), z = X(j);
                float h = w.Height(x, z);
                float hx = w.Height(x + mpp, z) - h, hz = w.Height(x, z + mpp) - h;
                float shade = Math.Clamp(0.75f - (hx + hz) * 0.9f / mpp, 0.35f, 1.1f);
                float f = w.Forest(x, z);
                var c = new Color(0.55f, 0.62f, 0.42f).Lerp(new Color(0.24f, 0.36f, 0.22f), Math.Clamp(f, 0, 1));
                if (w.Land == null) { if (h > 150) c = c.Lerp(new Color(0.55f, 0.52f, 0.48f), Math.Clamp((h - 150) / 80f, 0, 1)); }
                else
                {
                    // Großlandschaft: Fels ab etwa 230 m, Schnee ab der Schneegrenze; Biome (W2) als Bodenton
                    var B = w.Biomes;
                    c = c.Lerp(new Color(0.48f, 0.56f, 0.46f), B.Weight(x, z, Biome.Aue) * 0.7f);
                    c = c.Lerp(new Color(0.30f, 0.25f, 0.21f), B.Weight(x, z, Biome.Brandgebiet));
                    c = c.Lerp(new Color(0.80f, 0.70f, 0.47f), B.Weight(x, z, Biome.Tagebau));
                    c = c.Lerp(new Color(0.59f, 0.55f, 0.37f), B.Weight(x, z, Biome.Oedland));
                    c = c.Lerp(new Color(0.55f, 0.52f, 0.48f), Math.Clamp((h - 230) / 90f, 0, 1) * (1f - B.Weight(x, z, Biome.Buchenwald)));
                    c = c.Lerp(new Color(0.93f, 0.94f, 0.97f), Math.Clamp((h - B.SnowLine) / 60f, 0, 1));
                }
                float dirt = w.DirtMask(x, z);
                c = c.Lerp(new Color(0.55f, 0.47f, 0.35f), dirt * 0.6f);
                var px2 = new Color(c.R * shade, c.G * shade, c.B * shade);
                if (w.HasWater && w.WaterDepth(x, z) > 0.05f) px2 = new Color(0.27f, 0.45f, 0.66f);
                img.SetPixel(i, j, px2);
            }
        void Dot(Vector2 p, float rad, Color c)
        {
            int ci = (int)((p.X + w.Half) / mpp), cj = (int)((p.Y + w.Half) / mpp);
            int r = Math.Max(0, (int)MathF.Ceiling(rad / mpp));
            for (int j = cj - r; j <= cj + r; j++)
                for (int i = ci - r; i <= ci + r; i++)
                    if (i >= 0 && j >= 0 && i < px && j < px && (i - ci) * (i - ci) + (j - cj) * (j - cj) <= r * r + 1) img.SetPixel(i, j, c);
        }
        foreach (var road in w.Roads.OrderByDescending(r => r.Class))
        {
            var col = road.Class switch
            {
                RoadClass.Autobahn => new Color(0.25f, 0.35f, 0.85f), RoadClass.Rampe => new Color(0.35f, 0.45f, 0.9f),
                RoadClass.Bundesstrasse => new Color(0.95f, 0.75f, 0.15f), RoadClass.Umgehung => new Color(0.95f, 0.55f, 0.1f),
                RoadClass.Landstrasse => new Color(0.95f, 0.95f, 0.9f), RoadClass.Kreisstrasse => new Color(0.85f, 0.85f, 0.8f),
                RoadClass.Ortsstrasse => new Color(0.7f, 0.7f, 0.7f), RoadClass.Feldweg => new Color(0.6f, 0.45f, 0.3f), _ => new Color(0.45f, 0.38f, 0.28f),
            };
            float rad = MathF.Max(road.Width / 2, mpp * 0.6f);
            for (int k = 0; k < road.Points.Count - 1; k++)
            {
                var a = road.Points[k]; var b = road.Points[k + 1];
                int n = Math.Max(1, (int)(a.DistanceTo(b) / (mpp * 0.5f)));
                for (int t = 0; t <= n; t++) Dot(a.Lerp(b, t / (float)n), rad, col);
            }
        }
        foreach (var s in w.Settlements)
            foreach (var b in s.Buildings)
            {
                var col = b.District switch
                {
                    District.Zentrum => new Color(0.75f, 0.2f, 0.2f), District.Wohnen => new Color(0.9f, 0.6f, 0.5f),
                    District.Gewerbe => new Color(0.6f, 0.3f, 0.6f), District.Industrie => new Color(0.45f, 0.45f, 0.5f),
                    District.Hof => new Color(0.6f, 0.45f, 0.25f), _ => new Color(0.8f, 0.5f, 0.4f),
                };
                if (b.Kind == BuildingKind.CityBlock) col = b.Ruined ? new Color(0.35f, 0.3f, 0.3f) : new Color(0.5f, 0.45f, 0.45f);
                var fp = b.Footprint;
                for (float x = fp.Position.X; x <= fp.End.X; x += mpp * 0.7f)
                    for (float z = fp.Position.Y; z <= fp.End.Y; z += mpp * 0.7f)
                    {
                        int i = (int)((x + w.Half) / mpp), j = (int)((z + w.Half) / mpp);
                        if (i >= 0 && j >= 0 && i < px && j < px) img.SetPixel(i, j, col);
                    }
            }
        foreach (var bk in w.Bunkers.Where(b => b.Level == 0 && b.Tier >= 3)) Dot(bk.Shaft, 6f, new Color(0.1f, 0.9f, 0.9f));
        img.SavePng(path);
    }
}
