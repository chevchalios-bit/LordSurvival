using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using LordSurvival.World;

namespace LordSurvival.UI.Map;

/// <summary>
/// Luftbild der Welt für das Kartenfenster (Lord 6.12.: Karte wie im Vorbild, aber detailliert wie Satellitenbilder).
/// Wird aus den Weltdaten gezeichnet: Gelände mit Schummerung, Wiesen, Felder mit Furchen, Wald mit Baumkronen,
/// Teiche, Straßen nach Klasse, Dächer mit First und Schlagschatten. Einmal je Welt, im Hintergrund, zwischengespeichert.
/// Später kann eine echte Draufsicht (Kamera von oben) dieselbe Stelle einnehmen.
/// </summary>
public static class AerialMap
{
    /// <summary>Luftbild aus dem Zwischenspeicher oder neu erzeugen (user://karten/…).</summary>
    public static Image Cached(WorldGen w, int px = 2048, bool schematic = false)
    {
        string dir = "user://karten";
        DirAccess.MakeDirRecursiveAbsolute(dir);
        string name = $"{dir}/{Safe(w.Cfg.Seed)}_{w.Cfg.Generator}_{w.Cfg.Size}_{px}{(schematic ? "_karte" : "")}_v1.png";
        if (FileAccess.FileExists(name)) { var img = Image.LoadFromFile(ProjectSettings.GlobalizePath(name)); if (img != null && !img.IsEmpty()) return img; }
        var fresh = Render(w, px, schematic);
        fresh.SavePng(name);
        return fresh;
    }

    private static string Safe(string s) => new(s.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '_').ToArray());

    // ───────────── kleine Rauschfunktionen (threadsicher, ohne Godot-Objekte) ─────────────

    private static float Hash(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / 16777215f;
        }
    }

    private static float Noise(float x, float y, int s)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }

    private static Color Mix(Color a, Color b, float t) => a.Lerp(b, Math.Clamp(t, 0, 1));

    // ───────────── Erzeugen ─────────────

    public static Image Render(WorldGen w, int px, bool schematic = false)
    {
        float mpp = w.Cfg.Size / (float)px;
        var buf = new byte[px * px * 3];
        var meadow = new Color(0.42f, 0.50f, 0.27f);
        var meadowDry = new Color(0.55f, 0.56f, 0.33f);
        var forestDark = new Color(0.12f, 0.20f, 0.10f);
        var forestLit = new Color(0.25f, 0.36f, 0.17f);
        var rock = new Color(0.52f, 0.50f, 0.46f);
        var dirtCol = new Color(0.50f, 0.42f, 0.31f);
        Color[] crops = { new(0.64f, 0.59f, 0.38f), new(0.45f, 0.38f, 0.28f), new(0.40f, 0.48f, 0.26f), new(0.56f, 0.56f, 0.36f), new(0.50f, 0.45f, 0.31f) };
        var settl = w.Settlements.ToArray();

        Parallel.For(0, px, j =>
        {
            for (int i = 0; i < px; i++)
            {
                float x = -w.Half + (i + 0.5f) * mpp, z = -w.Half + (j + 0.5f) * mpp;
                float h = w.Height(x, z);
                float hx = w.Height(x + mpp, z) - w.Height(x - mpp, z), hz = w.Height(x, z + mpp) - w.Height(x, z - mpp);
                // Licht aus Nordwest (−X, −Z), Schummerung
                float shade = Math.Clamp(1f - (hx + hz) / (2 * mpp) * 0.45f, 0.72f, 1.18f);
                Color c;
                float f = w.Forest(x, z);
                if (schematic)
                {
                    c = Mix(new Color(0.78f, 0.80f, 0.66f), new Color(0.55f, 0.66f, 0.47f), (f - 0.3f) * 4f);
                    shade = 0.9f + (shade - 1f) * 0.5f;
                }
                else
                {
                    float n1 = Noise(x / 37f, z / 37f, 11), n2 = Noise(x / 9f, z / 9f, 12);
                    c = Mix(meadow, meadowDry, n1 * 0.7f + n2 * 0.3f - 0.15f);
                    // Felder im offenen Land, fern von Orten
                    bool nearTown = false;
                    foreach (var s in settl) if ((s.Pos - new Vector2(x, z)).LengthSquared() < (s.Radius + 40) * (s.Radius + 40)) { nearTown = true; break; }
                    if (f < 0.22f && !nearTown && h < 140)
                    {
                        float wx = x + (Noise(x / 140f, z / 140f, 21) - 0.5f) * 40f, wz = z + (Noise(x / 140f, z / 140f, 22) - 0.5f) * 40f;
                        int cx = (int)MathF.Floor(wx / 115f), cz = (int)MathF.Floor(wz / 85f);
                        float kind = Hash(cx, cz, 31);
                        if (kind < 0.62f)
                        {
                            var crop = crops[(int)(Hash(cx, cz, 32) * crops.Length) % crops.Length];
                            bool alongX = Hash(cx, cz, 33) < 0.5f;
                            float furrow = MathF.Sin((alongX ? wz : wx) * MathF.Tau / 4f) * 0.05f;
                            c = Mix(crop, crop.Darkened(0.15f), Noise(x / 20f, z / 20f, 34) * 0.6f);
                            c = new Color(c.R + furrow, c.G + furrow, c.B + furrow);
                            float ex = MathF.Min(wx - cx * 115f, (cx + 1) * 115f - wx), ez = MathF.Min(wz - cz * 85f, (cz + 1) * 85f - wz);
                            float edge = MathF.Min(ex, ez);
                            if (edge < 2.2f) c = Mix(c, new Color(0.30f, 0.38f, 0.18f), 0.7f);        // Feldrain
                            if (edge < 3.5f && Noise(x / 4f, z / 4f, 35) > 0.72f) f = 0.6f;          // Hecke mit Bäumen
                        }
                    }
                    if (nearTown && Noise(x / 6f, z / 6f, 41) > 0.78f) f = MathF.Max(f, 0.55f);         // Gartenbäume
                    // Wald: Kronen mit Lücken
                    float crown = Noise(x / 3.2f, z / 3.2f, 51) * 0.65f + Noise(x / 1.6f, z / 1.6f, 52) * 0.35f;
                    float cover = Math.Clamp((f - 0.28f) * 3.5f, 0, 1);
                    if (cover > 0 && crown > 1.02f - cover * 0.75f)
                    {
                        var tc = Mix(forestDark, forestLit, crown * 1.2f - 0.2f + (Noise(x / 60f, z / 60f, 53) - 0.5f) * 0.4f);
                        c = tc;
                    }
                    else if (cover > 0.6f) c = Mix(c, forestDark.Darkened(0.3f), 0.75f);           // Schatten zwischen Kronen
                }
                if (h > 150) c = Mix(c, rock, (h - 150) / 80f);
                float dirt = w.DirtMask(x, z);
                if (dirt > 0.05f) c = Mix(c, dirtCol, dirt * 0.65f);
                float wd = w.WaterDepth(x, z);
                if (wd > 0)
                {
                    c = Mix(new Color(0.30f, 0.38f, 0.33f), new Color(0.10f, 0.17f, 0.20f), wd / 2.5f);
                    shade = 1f;
                }
                int o = (j * px + i) * 3;
                buf[o] = (byte)Math.Clamp(c.R * shade * 255f, 0, 255);
                buf[o + 1] = (byte)Math.Clamp(c.G * shade * 255f, 0, 255);
                buf[o + 2] = (byte)Math.Clamp(c.B * shade * 255f, 0, 255);
            }
        });

        void Put(int i, int j, Color c, float a = 1f)
        {
            if (i < 0 || j < 0 || i >= px || j >= px) return;
            int o = (j * px + i) * 3;
            buf[o] = (byte)Math.Clamp(buf[o] * (1 - a) + c.R * 255f * a, 0, 255);
            buf[o + 1] = (byte)Math.Clamp(buf[o + 1] * (1 - a) + c.G * 255f * a, 0, 255);
            buf[o + 2] = (byte)Math.Clamp(buf[o + 2] * (1 - a) + c.B * 255f * a, 0, 255);
        }
        float Px(float m) => (m + w.Half) / mpp;

        // Straßen: Abstand zum Abschnitt, Rand weich, unbefestigte Wege mit Grasnarbe in der Mitte
        foreach (var road in w.Roads.OrderBy(r => r.Class == RoadClass.Autobahn ? 2 : r.Unpaved ? 0 : 1))
        {
            float half = MathF.Max(road.Width / 2, mpp * 0.6f);
            Color col = schematic
                ? road.Class switch { RoadClass.Autobahn or RoadClass.Rampe => new Color(0.95f, 0.62f, 0.35f), RoadClass.Bundesstrasse or RoadClass.Umgehung => new Color(0.98f, 0.85f, 0.45f), RoadClass.Feldweg or RoadClass.Pfad => new Color(0.75f, 0.68f, 0.55f), _ => new Color(0.98f, 0.97f, 0.93f) }
                : road.Unpaved ? new Color(0.56f, 0.49f, 0.38f) : road.Class is RoadClass.Autobahn or RoadClass.Rampe ? new Color(0.33f, 0.33f, 0.32f) : new Color(0.29f, 0.29f, 0.28f);
            if (road.Overgrown && !schematic) col = Mix(col, new Color(0.38f, 0.45f, 0.26f), 0.5f);
            for (int k = 0; k < road.Points.Count - 1; k++)
            {
                var a = road.Points[k]; var b = road.Points[k + 1];
                var ab = b - a; float len2 = MathF.Max(ab.LengthSquared(), 0.0001f);
                int i0 = (int)(Px(MathF.Min(a.X, b.X) - half - 2)), i1 = (int)(Px(MathF.Max(a.X, b.X) + half + 2));
                int j0 = (int)(Px(MathF.Min(a.Y, b.Y) - half - 2)), j1 = (int)(Px(MathF.Max(a.Y, b.Y) + half + 2));
                for (int j = Math.Max(0, j0); j <= Math.Min(px - 1, j1); j++)
                    for (int i = Math.Max(0, i0); i <= Math.Min(px - 1, i1); i++)
                    {
                        var p = new Vector2(-w.Half + (i + 0.5f) * mpp, -w.Half + (j + 0.5f) * mpp);
                        float t = Math.Clamp((p - a).Dot(ab) / len2, 0, 1);
                        float d = (a + ab * t - p).Length();
                        if (d > half + mpp * 0.5f) continue;
                        float alpha = Math.Clamp((half + mpp * 0.5f - d) / mpp, 0, 1);
                        var cc = col;
                        if (!schematic)
                        {
                            cc = cc.Lightened((Hash(i, j, 61) - 0.5f) * 0.06f);
                            if (road.Unpaved && d < half * 0.3f) cc = Mix(cc, new Color(0.40f, 0.47f, 0.27f), 0.6f);
                            if (road.Class == RoadClass.Autobahn && d < 1.2f) cc = new Color(0.36f, 0.42f, 0.30f);   // Mittelstreifen
                            if (!road.Unpaved && d > half - 0.6f) cc = cc.Lightened(0.25f);                          // Randlinie
                        }
                        Put(i, j, cc, alpha);
                    }
            }
        }

        // Gebäude: Schlagschatten nach Südost, Dach mit First (helle Seite nach Nordwest)
        foreach (var s in w.Settlements)
            foreach (var b in s.Buildings)
            {
                var fp = b.Footprint;
                float sh = MathF.Min(b.Height, 14f) * 0.55f;
                if (!schematic)
                    for (float yy = fp.Position.Y + sh * 0.5f; yy <= fp.End.Y + sh; yy += mpp * 0.7f)
                        for (float xx = fp.Position.X + sh * 0.5f; xx <= fp.End.X + sh; xx += mpp * 0.7f)
                            Put((int)Px(xx), (int)Px(yy), new Color(0.05f, 0.06f, 0.04f), 0.45f);
                bool flat = b.Kind is BuildingKind.Shop or BuildingKind.Workshop or BuildingKind.Warehouse or BuildingKind.FireStation or BuildingKind.CityBlock or BuildingKind.RestStop or BuildingKind.Supermarket or BuildingKind.Police or BuildingKind.School or BuildingKind.Hospital;
                int seed = (int)(b.Center.X * 7 + b.Center.Y * 13);
                Color roof = schematic
                    ? b.District switch { District.Gewerbe or District.Industrie => new Color(0.62f, 0.58f, 0.66f), District.Zentrum => new Color(0.80f, 0.55f, 0.50f), _ => new Color(0.82f, 0.68f, 0.58f) }
                    : flat ? new Color(0.50f, 0.50f, 0.48f).Lightened((Hash(seed, 1, 71) - 0.5f) * 0.25f)
                    : b.Kind is BuildingKind.Barn or BuildingKind.Shed or BuildingKind.Hut ? new Color(0.36f, 0.32f, 0.28f).Lightened((Hash(seed, 2, 71) - 0.5f) * 0.2f)
                    : b.Kind == BuildingKind.Church ? new Color(0.30f, 0.32f, 0.36f)
                    : Hash(seed, 3, 71) < 0.7f ? new Color(0.55f, 0.27f, 0.19f).Lightened((Hash(seed, 4, 71) - 0.5f) * 0.2f) : new Color(0.30f, 0.30f, 0.32f);
                bool alongX = fp.Size.X >= fp.Size.Y;
                for (float yy = fp.Position.Y; yy <= fp.End.Y; yy += mpp * 0.7f)
                    for (float xx = fp.Position.X; xx <= fp.End.X; xx += mpp * 0.7f)
                    {
                        var c = roof;
                        if (!schematic)
                        {
                            if (flat)
                            {
                                float edge = MathF.Min(MathF.Min(xx - fp.Position.X, fp.End.X - xx), MathF.Min(yy - fp.Position.Y, fp.End.Y - yy));
                                if (edge < 0.6f) c = c.Lightened(0.18f);
                            }
                            else
                            {
                                bool lit = alongX ? yy < b.Center.Y : xx < b.Center.X;
                                c = lit ? c.Lightened(0.12f) : c.Darkened(0.22f);
                                float ridge = alongX ? MathF.Abs(yy - b.Center.Y) : MathF.Abs(xx - b.Center.X);
                                if (ridge < 0.35f) c = c.Lightened(0.2f);
                            }
                            if (b.Ruined && Noise(xx / 2f, yy / 2f, seed) > 0.62f) c = new Color(0.12f, 0.11f, 0.10f);
                        }
                        else if (b.Ruined) c = c.Darkened(0.35f);
                        Put((int)Px(xx), (int)Px(yy), c);
                    }
            }

        return Image.CreateFromData(px, px, false, Image.Format.Rgb8, buf);
    }
}
