using Godot;

namespace LordSurvival.Audio;

/// <summary>
/// Bus-Aufbau nach KLANGREGELN.md Abschnitt 2. Wird zur Laufzeit angelegt (keine .tres nötig) und ist idempotent.
/// Master ← Effekte ← {Atmo, Wetter, Welt, Zombies, Spieler, Waffen, Hall_*} ; Master ← Musik ; Master ← UI ; Master ← Stimmen.
/// </summary>
public static class AudioBuses
{
    public const string Effekte = "Effekte", Musik = "Musik", UI = "UI", Stimmen = "Stimmen";
    public const string Atmo = "Atmo", Wetter = "Wetter", Welt = "Welt", Zombies = "Zombies", Spieler = "Spieler", Waffen = "Waffen";

    /// <summary>Hall-Räume. Area3D.ReverbBusName zeigt auf einen davon (KLANGREGELN 2).</summary>
    public static readonly (string name, float room, float damp, float wet, float predelay)[] Reverbs =
    {
        ("Hall_Aussen_Wald",  0.55f, 0.70f, 0.10f, 30f),
        ("Hall_Aussen_Stadt", 0.60f, 0.35f, 0.14f, 45f),
        ("Hall_Aussen_Offen", 0.82f, 0.55f, 0.07f, 70f),   // freies Feld/Ödland/Gebirge: lange, dünne Rückwürfe (Sound-Designer 15.12.)
        ("Hall_Raum_Klein",   0.25f, 0.55f, 0.16f,  8f),
        ("Hall_Raum_Gross",   0.65f, 0.40f, 0.22f, 25f),
        ("Hall_Keller_Hoehle",0.85f, 0.30f, 0.30f, 20f),
    };

    /// <summary>Tiefpass auf dem Wetter-Bus, bildet Innen/Außen nach (Index im Bus).</summary>
    public static int WetterLowPassIdx = -1;

    public static void Ensure()
    {
        Add(Effekte, "Master");
        Add(Musik, "Master"); Add(UI, "Master"); Add(Stimmen, "Master");
        foreach (var b in new[] { Atmo, Wetter, Welt, Zombies, Spieler, Waffen }) Add(b, Effekte);
        foreach (var r in Reverbs)
        {
            int i = Add(r.name, Effekte);
            if (AudioServer.GetBusEffectCount(i) == 0)
                AudioServer.AddBusEffect(i, new AudioEffectReverb { RoomSize = r.room, Damping = r.damp, Wet = r.wet, Dry = 0f, PredelayMsec = r.predelay, Hipass = 0.15f, Spread = 0.8f });
        }
        int w = AudioServer.GetBusIndex(Wetter);
        if (AudioServer.GetBusEffectCount(w) == 0)
            AudioServer.AddBusEffect(w, new AudioEffectLowPassFilter { CutoffHz = 20000f, Resonance = 0.5f });
        WetterLowPassIdx = 0;
        // Schutz gegen Übersteuern bei vielen Quellen (Horde, Blutmond): sanfter Begrenzer am Ende
        int m = AudioServer.GetBusIndex("Master");
        if (AudioServer.GetBusEffectCount(m) == 0)
            AudioServer.AddBusEffect(m, new AudioEffectHardLimiter { CeilingDb = -1f, PreGainDb = 0f, Release = 0.1f });
    }

    static int Add(string name, string send)
    {
        int i = AudioServer.GetBusIndex(name);
        if (i < 0) { AudioServer.AddBus(); i = AudioServer.BusCount - 1; AudioServer.SetBusName(i, name); }
        AudioServer.SetBusSend(i, send);
        return i;
    }

    public static void SetVolume(string bus, int percent)
    {
        int i = AudioServer.GetBusIndex(bus);
        if (i >= 0) AudioServer.SetBusVolumeDb(i, percent <= 0 ? -80f : Mathf.LinearToDb(percent / 100f));
    }

    /// <summary>Innenanteil 0..1 dämpft Wetter: Tiefpass 20 kHz → 800 Hz (EINBAU.md).</summary>
    public static void SetWetterInnen(float indoor)
    {
        int w = AudioServer.GetBusIndex(Wetter);
        if (w < 0 || WetterLowPassIdx < 0) return;
        if (AudioServer.GetBusEffect(w, WetterLowPassIdx) is AudioEffectLowPassFilter lp)
            lp.CutoffHz = Mathf.Exp(Mathf.Lerp(Mathf.Log(20000f), Mathf.Log(800f), Mathf.Clamp(indoor, 0f, 1f)));
    }
}
