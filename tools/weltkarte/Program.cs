using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using LordSurvival.Core;
using LordSurvival.World;

// Übersichtskarte der Großlandschaft (Weltplan W1): je Seed ein PNG und ein Bericht.
// Aufruf: dotnet run -c Release -- <ausgabeordner> <größe m> <seed> [<seed> ...]
string dir = args[0]; float size = float.Parse(args[1]);
Directory.CreateDirectory(dir);
var summary = new StringBuilder();
for (int a = 2; a < args.Length; a++)
{
    string seed = args[a];
    var t0 = DateTime.Now;
    var L = new Landscape(Rng.Hash(seed + "|ls-gen-1.9|" + (int)size), size);
    double ms = (DateTime.Now - t0).TotalMilliseconds;
    var B = new BiomeMap(L);
    var bad = L.Check();
    foreach (var (rule, val, ok) in B.Check()) { if (!ok) bad.Add($"Biome: {rule} ({val})"); else if (rule == "Anteile" || rule.StartsWith("Übergänge")) summary.AppendLine($"  {seed} {rule}: {val}"); }
    foreach (var (rule, val, ok) in L.ShapeMetrics()) { summary.AppendLine($"  {seed} {rule}: {val}{(ok ? "" : "  ← VERSTOSS")}"); if (!ok) bad.Add($"Form: {rule} ({val})"); }
    string rep = $"{seed}: {L.Report()} · {ms:0} ms · Prüfung: {(bad.Count == 0 ? "stimmig" : string.Join("; ", bad))}";
    Console.WriteLine(rep); summary.AppendLine(rep);
    Render(L, B, Path.Combine(dir, $"karte_{seed}.png"));
}
File.WriteAllText(Path.Combine(dir, "bericht.txt"), summary.ToString());

static void Render(Landscape L, BiomeMap B, string path)
{
    int n = L.M; var px = new byte[n * n * 3];
    (float, float, float)[] BiomeCol = { (78, 128, 62), (110, 150, 120), (46, 88, 60), (70, 58, 50), (205, 180, 120), (236, 238, 244), (150, 140, 95) };
    // Höhen wie im Spiel: Großform plus Feinrelief im Gebirge
    var H = new float[n * n];
    for (int c = 0; c < n * n; c++) { float x = -L.Half + (c % n) * Landscape.C, z = -L.Half + (c / n) * Landscape.C; H[c] = L.H[c] + L.RockDetail(x, z, L.H[c]); }
    for (int j = 0; j < n; j++)
        for (int i = 0; i < n; i++)
        {
            int c = j * n + i;
            float h = H[c];
            float dx = H[j * n + Math.Min(i + 1, n - 1)] - H[j * n + Math.Max(i - 1, 0)];
            float dz = H[Math.Min(j + 1, n - 1) * n + i] - H[Math.Max(j - 1, 0) * n + i];
            // Hillshade, Licht von Nordwest
            float nx = -dx / (2 * Landscape.C), nz = -dz / (2 * Landscape.C);
            float len = MathF.Sqrt(nx * nx + nz * nz + 1);
            float lam = (nx * -0.6f + nz * -0.6f + 0.55f) / (len * 0.98f);
            float shade = Math.Clamp(0.62f + 0.62f * (lam - 0.56f) / 0.44f * 0.8f, 0.42f, 1.2f);   // weiches Relieflicht: Schattenhänge bleiben lesbar
            var (r, g, b) = (0f, 0f, 0f);
            for (int bi = 0; bi < BiomeMap.Count; bi++)
            {
                var (cr, cg, cb) = BiomeCol[bi]; float wt = B.W[c * BiomeMap.Count + bi];
                r += cr * wt; g += cg * wt; b += cb * wt;
            }
            if (L.LakeOf[c] >= 0) { r = 70; g = 120; b = 170; shade = 1; }
            // Randwall = Weltgrenze außerhalb der Spielfläche: neutral grau, nicht als Gelände gezeichnet (QS W-4)
            float e = MathF.Max(MathF.Abs(i - (n - 1) * 0.5f), MathF.Abs(j - (n - 1) * 0.5f)) / ((n - 1) * 0.5f);
            if (e >= 0.865f) { float t = Math.Clamp((e - 0.865f) / 0.01f, 0f, 1f); r += (45 - r) * t; g += (45 - g) * t; b += (48 - b) * t; shade += (1 - shade) * t; }
            px[c * 3] = (byte)Math.Clamp(r * shade, 0, 255);
            px[c * 3 + 1] = (byte)Math.Clamp(g * shade, 0, 255);
            px[c * 3 + 2] = (byte)Math.Clamp(b * shade, 0, 255);
        }
    foreach (var rp in L.Rivers)
        for (int k = 1; k < rp.Count; k++)
        {
            // im Randwall (Kulisse, außerhalb der Spielfläche) keine Wasserläufe zeichnen
            if (MathF.Max(MathF.Abs(rp.X[k]), MathF.Abs(rp.Z[k])) / L.Half >= 0.87f) continue;
            float w = Math.Max(1f, rp.Width[k] / Landscape.C * 1.6f);
            Line(px, n, (rp.X[k - 1] + L.Half) / Landscape.C, (rp.Z[k - 1] + L.Half) / Landscape.C, (rp.X[k] + L.Half) / Landscape.C, (rp.Z[k] + L.Half) / Landscape.C, w, rp.IsRiver ? (50, 100, 165) : (80, 135, 190));
        }
    Png(path, n, n, px);
}

static (float, float, float) Hyps(float h)
{
    (float h, float r, float g, float b)[] st = { (0, 92, 130, 78), (70, 110, 145, 85), (120, 140, 155, 95), (180, 160, 150, 110), (260, 150, 130, 110), (340, 140, 135, 130), (420, 225, 225, 230), (600, 250, 250, 255) };
    for (int k = 1; k < st.Length; k++)
        if (h < st[k].h)
        {
            float t = Math.Clamp((h - st[k - 1].h) / (st[k].h - st[k - 1].h), 0, 1);
            return (st[k - 1].r + (st[k].r - st[k - 1].r) * t, st[k - 1].g + (st[k].g - st[k - 1].g) * t, st[k - 1].b + (st[k].b - st[k - 1].b) * t);
        }
    return (250, 250, 255);
}

static void Line(byte[] px, int n, float x0, float y0, float x1, float y1, float w, (int r, int g, int b) col)
{
    float len = MathF.Max(MathF.Abs(x1 - x0), MathF.Abs(y1 - y0)) * 2 + 1;
    for (int s = 0; s <= len; s++)
    {
        float t = s / len, x = x0 + (x1 - x0) * t, y = y0 + (y1 - y0) * t;
        int rr = (int)MathF.Ceiling(w / 2);
        for (int dy = -rr; dy <= rr; dy++)
            for (int dx = -rr; dx <= rr; dx++)
            {
                if (dx * dx + dy * dy > (w / 2) * (w / 2) + 0.3f) continue;
                int xi = (int)MathF.Round(x) + dx, yi = (int)MathF.Round(y) + dy;
                if (xi < 0 || yi < 0 || xi >= n || yi >= n) continue;
                int c = (yi * n + xi) * 3; px[c] = (byte)col.r; px[c + 1] = (byte)col.g; px[c + 2] = (byte)col.b;
            }
    }
}

static void Png(string path, int w, int h, byte[] rgb)
{
    using var fs = File.Create(path);
    fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
    var ihdr = new byte[13];
    BE(ihdr, 0, (uint)w); BE(ihdr, 4, (uint)h); ihdr[8] = 8; ihdr[9] = 2;
    Chunk(fs, "IHDR", ihdr);
    var raw = new MemoryStream();
    for (int y = 0; y < h; y++) { raw.WriteByte(0); raw.Write(rgb, y * w * 3, w * 3); }
    var comp = new MemoryStream();
    using (var z = new ZLibStream(comp, CompressionLevel.Optimal, true)) raw.WriteTo(z);
    Chunk(fs, "IDAT", comp.ToArray());
    Chunk(fs, "IEND", Array.Empty<byte>());
}
static void BE(byte[] b, int o, uint v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }
static void Chunk(Stream s, string type, byte[] data)
{
    var len = new byte[4]; BE(len, 0, (uint)data.Length); s.Write(len);
    var td = new byte[4 + data.Length]; Encoding.ASCII.GetBytes(type).CopyTo(td, 0); data.CopyTo(td, 4);
    s.Write(td);
    var crc = new byte[4]; BE(crc, 0, Crc(td)); s.Write(crc);
}
static uint Crc(byte[] d)
{
    uint c = 0xFFFFFFFF;
    foreach (byte b in d) { c ^= b; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; }
    return ~c;
}
