using System;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Baut Überführungen aus den Generatordaten: Fahrbahnplatte, Geländer, Pfeiler am Rand und im Mittelstreifen, Widerlager.</summary>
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
        // Fahrbahnplatte (Oberkante = Straßenhöhe), etwas länger als die Spannweite: liegt auf den Widerlagern auf
        st.BoxYaw(Mat.Concrete, c + Vector3.Up * (top - deckT / 2), new Vector3(br.Length - 2f, deckT, br.Width), yaw, br.UnderY);
        // Geländer
        foreach (float sgn in new[] { -1f, 1f })
        {
            var rc = c + side3 * sgn * (br.Width / 2 - 0.12f) + Vector3.Up * (top + 0.5f);
            st.BoxYaw(Mat.Concrete, rc, new Vector3(br.Length - 2f, 1.0f, 0.25f), yaw, br.UnderY);
        }
        // Pfeiler: Mittelstreifen und beidseits neben der Fahrbahn der Autobahn
        float hw = WorldGen.WidthOf(RoadClass.Autobahn) / 2;
        foreach (float along in new[] { 0f, -(hw + 2.5f), hw + 2.5f })
        {
            var p = c + dir3 * along;
            float g = w.Height(p.X, p.Z);
            float h = top - deckT - g + 0.5f;
            if (h < 0.5f) continue;
            st.BoxYaw(Mat.Concrete, new Vector3(p.X, g - 0.5f + h / 2, p.Z), new Vector3(1.1f, h, br.Width - 1.4f), yaw, g);
        }
        // Widerlager an beiden Enden (bis unter das Gelände)
        foreach (float sgn in new[] { -1f, 1f })
        {
            var p = c + dir3 * sgn * (br.Length / 2 - 4.5f);
            float g = MathF.Min(w.Height(p.X, p.Z), br.UnderY) - 1f;
            float h = top - deckT - g;
            if (h < 0.3f) continue;
            st.BoxYaw(Mat.Concrete, new Vector3(p.X, g + h / 2, p.Z), new Vector3(3f, h, br.Width), yaw, g);
        }
        return st;
    }
}
