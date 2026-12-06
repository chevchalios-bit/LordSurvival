using System;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Baut die Autobahnbrücken aus den Generatordaten: Fahrbahnplatte, Geländer, Pfeiler neben der unterquerenden Straße, Widerlager.</summary>
public static class BridgeFactory
{
    public static Structure Build(WorldGen w, Bridge br, int structId, int index)
    {
        var st = new Structure(structId, "Bruecke_" + index, Rng.Mix(w.SeedHash, (ulong)index + 99000)) { VisibilityEnd = 900f };
        float yaw = MathF.Atan2(-br.Dir.Y, br.Dir.X);
        var dir3 = new Vector3(br.Dir.X, 0, br.Dir.Y);
        var side3 = new Vector3(-br.Dir.Y, 0, br.Dir.X);
        var c = new Vector3(br.Center.X, 0, br.Center.Y);
        float deckT = 0.9f, top = br.DeckY + 0.02f;
        // Fahrbahnplatte und Geländer in Stücken entlang der Autobahn (folgt Kurven); Enden liegen auf den Widerlagern
        int pieces = Math.Max(1, (int)MathF.Ceiling((br.S1 - br.S0 - 2f) / 8f));
        for (int k = 0; k < pieces; k++)
        {
            float sa = br.S0 + 1f + (br.S1 - br.S0 - 2f) * k / pieces, sb = br.S0 + 1f + (br.S1 - br.S0 - 2f) * (k + 1) / pieces;
            var pa = WorldGen.PointAlong(br.Road, sa); var pb = WorldGen.PointAlong(br.Road, sb);
            var d = pb - pa; float len = d.Length(); if (len < 0.1f) continue; d /= len;
            var m = (pa + pb) / 2; var sd = new Vector2(-d.Y, d.X);
            float y2 = MathF.Atan2(-d.Y, d.X);
            st.BoxYaw(Mat.Concrete, new Vector3(m.X, top - deckT / 2, m.Y), new Vector3(len + 0.4f, deckT, br.Width), y2, br.UnderY);
            foreach (float sgn in new[] { -1f, 1f })
            {
                var rc = m + sd * sgn * (br.Width / 2 - 0.12f);
                st.BoxYaw(Mat.Concrete, new Vector3(rc.X, top + 0.5f, rc.Y), new Vector3(len + 0.3f, 1.0f, 0.25f), y2, br.UnderY);
            }
        }
        // Pfeiler beidseits jeder unterquerenden Straße, parallel zu ihr; keiner auf einer anderen Fahrbahn darunter
        foreach (var u in br.Unders)
        {
            var ud = u.dir;
            var up = new Vector2(-ud.Y, ud.X);
            float uyaw = MathF.Atan2(-ud.Y, ud.X);
            float pierLen = br.Width / MathF.Max(u.sin, 0.35f) + 1f;
            foreach (float sg in new[] { -1f, 1f })
            {
                var p2 = u.p + up * sg * (u.hw + 2.5f);
                bool blocked = false;
                foreach (var o in br.Unders)
                {
                    if (o.road == u.road) continue;
                    // Pfeilerlinie gegen die andere Fahrbahn prüfen (Proben entlang des Pfeilers)
                    for (float t = -pierLen / 2; t <= pierLen / 2; t += 1f)
                    {
                        var q = p2 + ud * t;
                        float lat = MathF.Abs((q - o.p).Dot(new Vector2(-o.dir.Y, o.dir.X)));
                        if (lat < o.hw + 1.5f) { blocked = true; break; }
                    }
                }
                if (blocked) continue;
                float g = MathF.Min(w.Height(p2.X, p2.Y), br.UnderY) - 0.5f;
                float h = top - deckT - g;
                if (h < 0.5f) continue;
                st.BoxYaw(Mat.Concrete, new Vector3(p2.X, g + h / 2, p2.Y), new Vector3(pierLen, h, 1.1f), uyaw, g);
            }
        }
        // Widerlager an beiden Enden (bis unter das Gelände), quer zur örtlichen Fahrtrichtung
        foreach (float sAt in new[] { br.S0 + 4.5f, br.S1 - 4.5f })
        {
            var p = WorldGen.PointAlong(br.Road, sAt);
            var d = (WorldGen.PointAlong(br.Road, sAt + 1f) - WorldGen.PointAlong(br.Road, sAt - 1f)).Normalized();
            float g = MathF.Min(w.Height(p.X, p.Y), br.UnderY) - 1f;
            float h = top - deckT - g;
            if (h < 0.3f) continue;
            st.BoxYaw(Mat.Concrete, new Vector3(p.X, g + h / 2, p.Y), new Vector3(3f, h, br.Width), MathF.Atan2(-d.Y, d.X), g);
        }
        return st;
    }
}
