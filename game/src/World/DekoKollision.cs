using System;
using System.Collections.Generic;
using Godot;

namespace LordSurvival.World;

/// <summary>
/// Kollision der Deko-Modelle nach Form (Lord 6.12.: „Kollision nach Form, keine Würfel-Kollision“; Ober-QS Musterhaus außen A1 P1).
/// Die Welt kennt nur achsparallele Hindernisquader (WorldGen.Obstacles). Runde Teile (Fass, Tonne, Reifen, Eimer) werden deshalb
/// aus zwei gekreuzten Quadern angenähert (Achteck, Fehler ≤ 4 % des Radius), alle übrigen nach den echten Modellmaßen
/// (deko_musterhaus.json, gedreht wie das Modell) statt nach dem Requisiten-Kasten. Teile unter 30 cm Höhe bekommen keine Kollision (§7).
/// </summary>
internal static class DekoKollision
{
    static readonly string[] Rund = { "Fass", "Muelltonne", "Reifenstapel", "Reifen", "Eimer" };

    public static IEnumerable<(Rect2 r, float y0, float y1)> Boxen(string name, Vector3 c, Vector3 propSize, float yaw, ulong seed)
    {
        var s = DekoModelle.SizeOf(name, seed) ?? propSize;
        float y0 = c.Y - propSize.Y / 2, y1 = y0 + s.Y;
        if (s.Y < 0.3f && s.X < 0.6f && s.Z < 0.6f) yield break;   // Kleinkram ohne Kollision
        var m = new Vector2(c.X, c.Z);
        if (Array.IndexOf(Rund, name) >= 0 && s.Y >= 0.3f)
        {
            float d = MathF.Max(s.X, s.Z), k = d * 0.4142f;          // Achteck: Seitenlänge = d · tan 22,5°
            float a = (d + k) / 2;                                    // Kreuzquader: volle Breite × mittlere Breite
            yield return (new Rect2(m - new Vector2(d / 2, a / 2), new Vector2(d, a)), y0, y1);
            yield return (new Rect2(m - new Vector2(a / 2, d / 2), new Vector2(a, d)), y0, y1);
            yield break;
        }
        float cs = MathF.Abs(MathF.Cos(yaw)), sn = MathF.Abs(MathF.Sin(yaw));
        var w = new Vector2(s.X * cs + s.Z * sn, s.X * sn + s.Z * cs);
        yield return (new Rect2(m - w / 2, w), y0, y1);
    }
}
