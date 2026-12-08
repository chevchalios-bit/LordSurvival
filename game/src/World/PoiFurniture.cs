using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Möbel der POIs aus einfachen Teilen (Platte, Beine, Korpus, Türen), jedes Teil mit eigener Kastenkollision: Kollision nach Form
/// (Master v18 04d Z.455), unter Tischen kann man hindurchsehen und -kriechen. Platzhalter bis zu den Möbelmodellen des Asset-Verteilers.
/// Die Vorderseite zeigt von der nächsten Wand weg. Gut erhaltene Häuser: Schranktüren offen, Stuhl umgekippt (fluchtartig verlassen).
/// </summary>
public static class PoiFurniture
{
    /// <summary>Teile eines Möbels in Weltkoordinaten: Mittelpunkt, Größe, Material.</summary>
    public static List<(Vector3 c, Vector3 s, Mat m)> Parts(Furniture f, Rect2 interior, float floor, bool doorsOpen)
    {
        var res = new List<(Vector3, Vector3, Mat)>();
        var r = f.Rect; float h = f.H;
        // Rückseite: die Wand, an der das Möbel am dichtesten steht
        float dW = r.Position.X - interior.Position.X, dE = interior.End.X - r.End.X, dN = r.Position.Y - interior.Position.Y, dS = interior.End.Y - r.End.Y;
        float m = MathF.Min(MathF.Min(dW, dE), MathF.Min(dN, dS));
        var back = m == dN ? new Vector2(0, -1) : m == dS ? new Vector2(0, 1) : m == dW ? new Vector2(-1, 0) : new Vector2(1, 0);
        bool alongX = MathF.Abs(back.Y) > 0.5f;   // Möbel läuft in x, Tiefe in z
        float len = alongX ? r.Size.X : r.Size.Y, dep = alongX ? r.Size.Y : r.Size.X;
        var c0 = r.GetCenter();
        // lokale Lage: u entlang, v nach vorn (von der Wand weg), y nach oben
        void P(float u, float v, float y, float su, float sv, float sy, Mat mat)
        {
            var fwd = -back; var side = alongX ? new Vector2(1, 0) : new Vector2(0, 1);
            var p = c0 + side * u + fwd * v;
            res.Add((new Vector3(p.X, floor + y, p.Y), alongX ? new Vector3(su, sy, sv) : new Vector3(sv, sy, su), mat));
        }
        float hl = len / 2, hd = dep / 2;
        switch (f.Name)
        {
            case "Tisch":
            case "Werkbank":
                P(0, 0, h - 0.025f, len, dep, 0.05f, Mat.Wood);
                foreach (var su in new[] { -1, 1 }) foreach (var sv in new[] { -1, 1 })
                    P(su * (hl - 0.06f), sv * (hd - 0.06f), (h - 0.05f) / 2, 0.06f, 0.06f, h - 0.05f, Mat.Wood);
                if (f.Name == "Werkbank") P(0, 0, 0.18f, len - 0.15f, dep - 0.15f, 0.03f, Mat.Wood);   // Ablage unten
                break;
            case "Bett":
                P(0, 0, 0.15f, len, dep, 0.22f, Mat.Wood);                     // Rahmen
                P(0, 0, 0.36f, len - 0.08f, dep - 0.08f, 0.2f, Mat.Carpet);    // Matratze
                P(-hl + 0.04f, 0, 0.45f, 0.08f, dep, 0.9f, Mat.Wood);         // Kopfteil
                break;
            case "Sofa":
            {
                // Polstersofa aus Teilen (Bild-QS R2-1: kein glatter Quader): Holzfüße, Sockelrahmen, einzelne Sitz- und Rückenkissen
                // mit Fugen, Armlehnen mit Auflage. Sitzhöhe 0,45 m, Lehne 0,85 m (Maßstab M-06/7 Days).
                const float arm = 0.16f, bk = 0.16f;
                foreach (var su in new[] { -1, 1 }) foreach (var sv in new[] { -1, 1 })
                    P(su * (hl - 0.08f), sv * (hd - 0.08f), 0.05f, 0.05f, 0.05f, 0.1f, Mat.Wood);           // Füße
                P(0, 0, 0.18f, len, dep, 0.16f, Mat.Carpet);                                                 // Sockelrahmen
                P(0, -hd + bk / 2, 0.55f, len, bk, 0.6f, Mat.Carpet);                                    // Rückenrahmen
                foreach (var su in new[] { -1, 1 })
                {
                    P(su * (hl - arm / 2), 0.02f, 0.42f, arm, dep - 0.04f, 0.32f, Mat.Carpet);                 // Armlehne
                    P(su * (hl - arm / 2), 0.03f, 0.6f, arm + 0.02f, dep - 0.02f, 0.04f, Mat.Wood);           // Auflage
                }
                float inner = len - 2 * arm;
                int n = Math.Max(1, (int)MathF.Round(inner / 0.62f));
                float cw = inner / n;
                for (int k = 0; k < n; k++)
                {
                    float u = -inner / 2 + cw * (k + 0.5f);
                    P(u, bk / 2 + 0.01f, 0.335f, cw - 0.025f, dep - bk - 0.04f, 0.15f, Mat.Carpet);       // Sitzkissen
                    P(u, -hd + bk + 0.08f, 0.68f, cw - 0.03f, 0.14f, 0.42f, Mat.Carpet);                   // Rückenkissen
                }
                break;
            }
            case "Regal":
                P(-hl + 0.02f, 0, h / 2, 0.04f, dep, h, Mat.Wood); P(hl - 0.02f, 0, h / 2, 0.04f, dep, h, Mat.Wood);
                P(0, -hd + 0.01f, h / 2, len - 0.08f, 0.02f, h, Mat.Wood);
                for (int k = 0; k < 5; k++) P(0, 0, 0.08f + k * (h - 0.1f) / 4, len - 0.08f, dep - 0.02f, 0.03f, Mat.Wood);
                break;
            default:
            {
                // Korpusmöbel (Schrank, Kommode, Küchenzeile, Theke, Spinde): Seiten, Rücken, Boden, Deckel, Türen
                bool tall = h > 1.2f;
                P(-hl + 0.02f, 0, h / 2, 0.04f, dep, h, Mat.Wood); P(hl - 0.02f, 0, h / 2, 0.04f, dep, h, Mat.Wood);
                P(0, -hd + 0.01f, h / 2, len - 0.08f, 0.02f, h, Mat.Wood);
                P(0, 0, 0.05f, len - 0.08f, dep, 0.1f, Mat.Wood);
                P(0, 0, h - 0.02f, len + (f.Name is "Küchenzeile" or "Theke" ? 0.04f : 0), dep + (f.Name is "Küchenzeile" or "Theke" ? 0.04f : 0), 0.04f, Mat.Wood);
                if (tall) P(0, 0, h * 0.5f, len - 0.08f, dep - 0.04f, 0.02f, Mat.Wood);   // Fachboden
                int doors = Math.Max(1, (int)MathF.Round(len / 0.6f));
                float dw = (len - 0.04f) / doors;
                for (int k = 0; k < doors; k++)
                {
                    float u0 = -hl + 0.02f + k * dw;
                    bool open = doorsOpen && (k % 2 == 0 || tall);
                    if (open) P(u0 + 0.01f, hd + dw / 2, h / 2 + 0.02f, 0.02f, dw, h - 0.12f, Mat.Wood);   // Tür 90° offen, Angel links
                    else P(u0 + dw / 2, hd - 0.01f, h / 2 + 0.02f, dw - 0.01f, 0.02f, h - 0.12f, Mat.Wood);
                }
                break;
            }
        }
        return res;
    }

    /// <summary>Stehender Stuhl (Sitz 0,45 m, Lehne bis 0,92 m); face = Blickrichtung des Sitzenden (Achse), die Lehne steht gegenüber.</summary>
    public static List<(Vector3 c, Vector3 s, Mat m)> Chair(Vector3 at, Vector2 face)
    {
        var res = new List<(Vector3, Vector3, Mat)>();
        bool fx = MathF.Abs(face.X) > 0.5f;
        Vector3 S(float a, float b, float h) => fx ? new Vector3(b, h, a) : new Vector3(a, h, b);   // a quer, b in Blickrichtung
        Vector3 O(float a, float b, float y) => at + (fx ? new Vector3(b * MathF.Sign(face.X), y, a) : new Vector3(a, y, b * MathF.Sign(face.Y)));
        res.Add((O(0, 0, 0.45f), S(0.42f, 0.42f, 0.04f), Mat.Wood));                                   // Sitz
        foreach (var a in new[] { -0.18f, 0.18f }) foreach (var b in new[] { -0.18f, 0.18f })
            res.Add((O(a, b, 0.215f), S(0.04f, 0.04f, 0.43f), Mat.Wood));                              // Beine
        foreach (var a in new[] { -0.18f, 0.18f }) res.Add((O(a, -0.19f, 0.695f), S(0.04f, 0.04f, 0.45f), Mat.Wood));   // Lehnenholme
        res.Add((O(0, -0.19f, 0.86f), S(0.40f, 0.03f, 0.10f), Mat.Wood));                              // Lehnbrett
        return res;
    }

    /// <summary>Umgekippter Stuhl (liegt auf der Lehne): Sitz senkrecht, Beine waagerecht.</summary>
    public static List<(Vector3 c, Vector3 s, Mat m)> FallenChair(Vector3 at)
    {
        var res = new List<(Vector3, Vector3, Mat)>
        {
            (at + new Vector3(0, 0.02f, 0), new Vector3(0.42f, 0.04f, 0.45f), Mat.Wood),            // Lehne am Boden
            (at + new Vector3(0, 0.22f, 0.24f), new Vector3(0.42f, 0.42f, 0.04f), Mat.Wood),        // Sitz steht senkrecht
        };
        foreach (var sx in new[] { -0.18f, 0.18f }) foreach (var sy in new[] { 0.05f, 0.39f })
            res.Add((at + new Vector3(sx, sy, 0.45f), new Vector3(0.04f, 0.04f, 0.42f), Mat.Wood)); // Beine ragen waagerecht
        return res;
    }
}
