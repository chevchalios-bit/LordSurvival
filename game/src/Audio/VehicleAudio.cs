using System;
using Godot;
using LordSurvival.Vehicles;

namespace LordSurvival.Audio;

/// <summary>
/// Klangknoten eines Fahrzeugs (Kind von <see cref="Vehicle"/>, Master v19 Kap. 11a „nachvollziehbare Motor-, Reifen- und Federungsgeräusche“).
/// Liest je Bild den Zustand, füttert <see cref="VehicleSoundModel"/> und stellt Pegel/Tonhöhe der Schleifen. Schleifen starten erst, wenn ihr
/// Pegel hörbar ist, und stoppen darunter (Stimmenbudget: höchstens 2 Motorstufen + 2 Reifenarten + Kette/Freilauf/Bremse + 1 Einzelklang je
/// Fahrzeug, parkende Fahrzeuge brauchen 0 Stimmen). Keine Zuteilung im Bild.
/// </summary>
public partial class VehicleAudio : Node3D
{
    static readonly string[] MotorKeys = { "motorrad_motor_1400_loop", "motorrad_motor_2600_loop", "motorrad_motor_4200_loop", "motorrad_motor_6200_loop", "motorrad_motor_8500_loop" };
    static readonly string[] RollKeys = { "fahrzeug_reifen_asphalt_loop", "fahrzeug_reifen_kies_loop", "fahrzeug_reifen_erde_loop", "fahrzeug_reifen_schlamm_loop" };
    static readonly string[] EreignisKeys = { null, "motorrad_anlassen", "motorrad_anlassen_leer", "motorrad_aus", "motorrad_stottern", "motorrad_schalten" };
    public const float MinDb = -60f;

    public VehicleSoundModel Model { get; private set; }
    Vehicle _v;
    AudioStreamPlayer3D[] _motor, _roll;
    AudioStreamPlayer3D _kette, _freilauf, _bremse, _event, _zubehoer;
    const string KetteKey = "fahrrad_kette_loop", FreilaufKey = "fahrrad_freilauf_loop", BremseKey = "fahrzeug_bremse_loop";
    FahrzeugKlangEingabe _in;

    /// <summary>Wird vom Fahrzeug nach <c>_Ready</c> angelegt.</summary>
    public void Init(Vehicle v)
    {
        _v = v; Model = new VehicleSoundModel(v.Def);
        Name = "Klang";
        if (v.Def.Treibstoff) _motor = Loops(MotorKeys, 90f, 4f, AudioBuses.Welt);
        _roll = Loops(RollKeys, 45f, 3f, AudioBuses.Welt);
        if (!v.Def.Treibstoff) { _kette = Loop(KetteKey, 30f, 2f); _freilauf = Loop(FreilaufKey, 30f, 2f); }
        _bremse = Loop(BremseKey, 40f, 2f);
        _event = new AudioStreamPlayer3D { Bus = AudioBuses.Welt, MaxDistance = 90f, UnitSize = 4f, AttenuationFilterCutoffHz = 7000f };
        AddChild(_event);
        // Zubehör (Klingel/Hupe/Federung): eigene Stimme, damit Motorereignisse sie nicht abschneiden; Hupe trägt weit
        _zubehoer = new AudioStreamPlayer3D { Bus = AudioBuses.Welt, MaxDistance = v.Def.Treibstoff ? 160f : 70f, UnitSize = v.Def.Treibstoff ? 8f : 4f, AttenuationFilterCutoffHz = 9000f };
        AddChild(_zubehoer);
    }

    AudioStreamPlayer3D Loop(string key, float maxDist, float unit)
    {
        var p = new AudioStreamPlayer3D { Bus = AudioBuses.Welt, MaxDistance = maxDist, UnitSize = unit, AttenuationFilterCutoffHz = 7000f, VolumeDb = MinDb };
        AddChild(p);
        return p;
    }

    AudioStreamPlayer3D[] Loops(string[] keys, float maxDist, float unit, string bus)
    {
        var a = new AudioStreamPlayer3D[keys.Length];
        for (int i = 0; i < keys.Length; i++) { a[i] = Loop(keys[i], maxDist, unit); a[i].Bus = bus; }
        return a;
    }

    public override void _Process(double delta)
    {
        if (_v == null || AudioHub.Instance == null) return;
        bool beweg = MathF.Abs(_v.Sim.Speed) > 0.05f;
        bool aktiv = _v.Rider != null || beweg || Model.Phase != VehicleSoundModel.Zustand.Aus;
        if (!aktiv) { Ruhe(); return; }
        _in.Speed = _v.Sim.Speed; _in.Gas = _v.LastInput.Gas; _in.Handbremse = _v.LastInput.Handbremse; _in.Pedaling = _v.Sim.Pedaling;
        _in.Fahrer = _v.Rider != null; _in.Boden = _v.AmBoden; _in.Fahrbereit = _v.Fahrbereit; _in.Benzin = _v.Benzin;
        _in.Weich = _v.Untergrund?.Invoke(_v.GlobalPosition) ?? 0.5f; _in.Naesse = _v.Naesse;
        Model.Update(_in, (float)delta);
        Anwenden();
    }

    void Anwenden()
    {
        var bank = AudioHub.Instance.Bank;
        var m = Model;
        if (_motor != null)
        {
            for (int i = 0; i < _motor.Length; i++)
                Setze(_motor[i], MotorKeys[i], bank, m.MotorGain[i] * m.MotorLaut, m.MotorPitch, 0f);
        }
        for (int i = 0; i < _roll.Length; i++) Setze(_roll[i], RollKeys[i], bank, m.RollGain[i], m.RollPitch, -2f);
        if (_kette != null) Setze(_kette, KetteKey, bank, m.KetteGain, m.FahrradPitch, 0f);
        if (_freilauf != null) Setze(_freilauf, FreilaufKey, bank, m.FreilaufGain, m.FahrradPitch, 0f);
        Setze(_bremse, BremseKey, bank, m.BremseGain * (IstMotor ? 0.7f : 1f), m.BremsePitch * (IstMotor ? 0.8f : 1f), 0f);
        if (m.Ereignis != FahrzeugEreignis.Keins) Einmal(bank, m.Ereignis);
    }

    /// <summary>Einzelklang des Zubehörs (Schlüssel aus dem Klangkatalog), Pegel in dB.</summary>
    public void Einzel(string key, float db)
    {
        if (_zubehoer == null || AudioHub.Instance == null) return;
        var bank = AudioHub.Instance.Bank;
        var s = bank.Pick(key); if (s == null) return;
        _zubehoer.Stream = s; _zubehoer.PitchScale = bank.RandPitch(0.02f); _zubehoer.VolumeDb = db; _zubehoer.Play();
    }

    bool IstMotor => _v.Def.Treibstoff;
    /// <summary>Pegel linear 0–1 → dB (gedeckelt), Schleife je nach Hörbarkeit starten/stoppen, Tonhöhe setzen. Kein Zuteilen.</summary>
    static void Setze(AudioStreamPlayer3D p, string key, SoundBank bank, float gain, float pitch, float offsetDb)
    {
        if (p == null) return;
        if (gain < 0.01f) { if (p.Playing) p.Stop(); return; }
        if (!p.Playing)
        {
            var s = bank.Pick(key); if (s == null) return;
            p.Stream = s; p.Play();
        }
        p.VolumeDb = Mathf.LinearToDb(gain) + offsetDb;
        p.PitchScale = pitch;
    }

    void Einmal(SoundBank bank, FahrzeugEreignis e)
    {
        var s = bank.Pick(EreignisKeys[(int)e]); if (s == null) return;
        _event.Stream = s; _event.PitchScale = bank.RandPitch(); _event.VolumeDb = e == FahrzeugEreignis.Schalten ? -6f : 0f; _event.Play();
    }

    void Ruhe()
    {
        if (_motor != null) foreach (var p in _motor) if (p.Playing) p.Stop();
        foreach (var p in _roll) if (p.Playing) p.Stop();
        if (_kette != null && _kette.Playing) _kette.Stop();
        if (_freilauf != null && _freilauf.Playing) _freilauf.Stop();
        if (_bremse.Playing) _bremse.Stop();
    }
}
