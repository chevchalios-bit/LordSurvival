using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.Actors;

/// <summary>
/// Spielfigur in der Egoansicht (Kapitel 02, 02a): Gehen, Sprinten, Ducken, Springen,
/// Überwinden niedriger Hindernisse, Kantengriff mit Hochziehen, Rutschen, Abrollen, Fallschaden.
/// Traglast, Ausdauer und Verletzungen begrenzen die Bewegung.
/// </summary>
public partial class Player : CharacterBody3D
{
    public const float StandHeight = 1.8f, CrouchHeight = 0.95f, Radius = 0.32f;   // Maßstab M-01 (docs/MASSSTAB.md): geduckt durch 1-Block-Spalt
    public float MouseSensitivity = 0.0022f;
    public bool InvertY;
    public bool AutoGrab = true;

    public Camera3D Cam;
    public SpotLight3D Lamp;
    public readonly Survival Surv = new();
    public readonly Inventory Inv = new();
    public ZombieSim Sim;
    public Action<string> Message;
    public Action<float, float> OnNoise;  // Radius, Dauer
    public Action OnHit;
    /// <summary>Schlag: Ursprung, Richtung (für Bauteile, Türen, Graben).</summary>
    public Action<Vector3, Vector3> OnSwing;
    /// <summary>Leiterbereich an der Position der Hüfte.</summary>
    public Func<Vector3, bool> OnLadderAt;
    /// <summary>Leiterschacht am Punkt (Einstieg von oben, B41-1).</summary>
    public Func<Vector3, Aabb?> LadderBoxAt;
    /// <summary>Unter der Oberfläche, aber in einem Hohlraum (Bunker): keine Rettung auf die Oberfläche.</summary>
    public Func<Vector3, bool> InCavity;
    public bool OnLadder { get; private set; }

    private CollisionShape3D _shape;
    private CapsuleShape3D _capsule;
    private float _pitch;
    private bool _crouch, _sprinting, _crouchToggle;
    /// <summary>Ducken-Umschaltung (7 Days): Taste kippt den Zustand, Sprint nach vorn stellt auf.</summary>
    public static bool NextCrouch(bool on, bool pressed, bool sprintForward) => sprintForward ? false : pressed ? !on : on;
    private float _slideT; private Vector3 _slideDir;
    private float _rollWindow;
    private bool _wasOnFloor = true; private float _prevVy;
    private float _attackCd;
    private float _noiseBoost, _noiseBoostT;
    private float _bob;

    private float _ladderLock;
    private bool _climbing; private float _climbT, _climbDur; private Vector3 _climbFrom, _climbTo;

    public bool Crouching => _crouch;
    public bool Sprinting => _sprinting || (Riding is { Motor: false, Sprinting: true });   // Motorrad: Vollgas kostet Benzin, keine Ausdauer
    /// <summary>Fahrzeug, auf dem die Figur sitzt (Master v19 Kap. 11, Vehicles/Vehicle.cs); null = zu Fuß.</summary>
    public Vehicles.Vehicle Riding;
    /// <summary>Gegenstand aus dem Gürtel aufstellen (Fahrrad), von Main gesetzt. true = aufgestellt.</summary>
    public Func<string, bool> OnPlace;
    /// <summary>Tank-Aufkleber anbringen (Main), true = verbraucht.</summary>
    public Func<string, bool> OnSticker;
    public bool Climbing => _climbing;
    public float Yaw => Rotation.Y;
    public float Pitch => _pitch;
    public bool Frozen;
    /// <summary>Sitzen (Board M2-28, World/Seating.cs): Figur steht fest am Fußpunkt, Augenhöhe = SeatEye; Umsehen bleibt frei.</summary>
    public Vector3? SeatFoot; public float SeatEye = 1.2f;

    public override void _Ready()
    {
        _capsule = new CapsuleShape3D { Radius = Radius, Height = StandHeight };
        _shape = new CollisionShape3D { Shape = _capsule, Position = new Vector3(0, StandHeight / 2, 0) };
        AddChild(_shape);
        // Kamera im Bildtakt (QS-A19, v18 10e): eigene Lage, Position aus der interpolierten Spielfigur, Blick direkt aus der Maus
        Cam = new Camera3D { Position = new Vector3(0, 1.66f, 0), Fov = 80f, Near = 0.05f, Far = 4000f, Current = true, TopLevel = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        AddChild(Cam);
        Lamp = new SpotLight3D { LightEnergy = 0f, SpotRange = 40f, SpotAngle = 26f, SpotAttenuation = 1.2f, ShadowEnabled = true, LightColor = new Color(1f, 0.93f, 0.82f) };
        Lamp.Position = new Vector3(0.18f, -0.15f, 0f);
        Lamp.Visible = false;
        Cam.AddChild(Lamp);
        // Waffe und Arme in der Hand (Waffen-Rolle W1): Waffe kommt aus dem aktiven Gürtelplatz
        Rig = new Weapons.WeaponRig { Motion = new Weapons.PlayerWeaponMotion(this), ItemProvider = () => Craft.WeaponOf(Inv, Held) };
        Cam.AddChild(Rig);
        FloorMaxAngle = Mathf.DegToRad(50);
        FloorSnapLength = 0.4f;
        Inv.Add("rohr", 1);
        Inv.Add("konserve", 2);
        Inv.Add("wasser", 2);
        Inv.Add("verband", 1);
    }

    public void SetLook(float yaw, float pitch)
    {
        Rotation = new Vector3(0, yaw, 0);
        _pitch = Math.Clamp(pitch, Riding is Vehicles.Vehicle { Def.Sattel: not null } rv ? -Mathf.DegToRad(rv.Def.BlickUnten) + (rv.Vierrad ? 0f : ZweiradNicken(rv)) : -1.5f, 1.5f);   // auf dem Zweirad begrenzt (VehicleDef.BlickUnten): Halsansatz der Figur bleibt außer Sicht
        UpdateCam();
    }

    private float _eyeY = 1.66f, _camRoll;

    /// <summary>Kamera an die (interpolierte) Spielfigur setzen: jedes Bild, unabhängig vom Physiktakt.</summary>
    public void UpdateCam()
    {
        if (Cam == null || !IsInsideTree()) return;
        BlickMitFahrzeug();
        var o = IsPhysicsInterpolatedAndEnabled() ? GetGlobalTransformInterpolated().Origin : GlobalPosition;
        Cam.GlobalTransform = new Transform3D(new Basis(Vector3.Up, Rotation.Y) * new Basis(Vector3.Right, _pitch) * new Basis(Vector3.Back, _camRoll), o + AugeHoch * _eyeY + AugeVor);
    }

    private Vehicles.Vehicle _blickFz;
    private float _blickFzYaw;

    /// <summary>Blick dreht beim Lenken mit Tasten mit dem Fahrzeug mit: Gierwinkel-Änderung des Fahrzeugs wird auf den Blick addiert,
    /// Maus bleibt relativ dazu. Sonst schaut man in einer Kurve nach 2 s über die eigene Schulter auf Kopf/Halsansatz
    /// (PC-Lauf 0431c, 05_kurve_links_ego Fahrrad/Motorrad).</summary>
    private void BlickMitFahrzeug()
    {
        if (Riding is not Vehicles.Vehicle v) { _blickFz = null; return; }
        var b = v.IsPhysicsInterpolatedAndEnabled() ? v.GetGlobalTransformInterpolated().Basis : v.GlobalTransform.Basis;
        var f = new Vector2(-b.Z.X, -b.Z.Z);
        if (f.LengthSquared() < 1e-6f) return;
        float yaw = MathF.Atan2(-f.X, -f.Y);
        // nur bei Tastenlenkung: ohne Tasten lenkt das Fahrzeug zum Blick (Blicklenkung) – Mitdrehen gäbe dort eine Endlosschleife
        if (_blickFz == v && MathF.Abs(v.LastInput.Lenken) > 0.05f) Rotation = new Vector3(0, Mathf.Wrap(Rotation.Y + Mathf.AngleDifference(_blickFzYaw, yaw), -MathF.PI, MathF.PI), 0);
        _blickFz = v; _blickFzYaw = yaw;
    }

    /// <summary>Richtung der Augenhöhe: im Auto entlang der Fahrzeug-Hochachse (Kopf bleibt bei Schräglage über dem Sitz), sonst senkrecht.</summary>
    /// <summary>Nickwinkel des Zweirad-Modells (bergab negativ): Blickgrenze und Blick beim Aufsteigen gelten relativ zum Fahrer, nicht zur Welt
    /// (Probe 17.12.: am Hang lag der Lenker sonst unter dem Bildrand).</summary>
    public static float ZweiradNicken(Vehicles.Vehicle v)
    {
        var f = -v.ModellBasisBild.Z;
        return f.LengthSquared() > 1e-6f ? MathF.Asin(Math.Clamp(f.Normalized().Y, -1f, 1f)) : 0f;
    }

    /// <summary>Nickwinkel der Karosserie (bergab negativ), für den Blick beim Einsteigen ins Vierrad.</summary>
    public static float FahrzeugNicken(Vehicles.Vehicle v)
    {
        var f = -v.GlobalTransform.Basis.Z;
        return f.LengthSquared() > 1e-6f ? MathF.Asin(Math.Clamp(f.Normalized().Y, -1f, 1f)) : 0f;
    }

    /// <summary>Kopf beim Fahren nach vorn gebeugt (VehicleDef.AugeVor, waagerecht in Fahrtrichtung).</summary>
    private Vector3 AugeVor
    {
        get
        {
            if (Riding is not Vehicles.Vehicle v || v.Def.AugeVor == 0f) return Vector3.Zero;
            var b = v.IsPhysicsInterpolatedAndEnabled() ? v.GetGlobalTransformInterpolated().Basis : v.GlobalTransform.Basis;
            var f = new Vector3(-b.Z.X, 0f, -b.Z.Z);
            return f.LengthSquared() > 1e-6f ? f.Normalized() * v.Def.AugeVor : Vector3.Zero;
        }
    }

    // Zweirad mit Fahrerkörper: Kopf neigt mit dem Fahrzeug in die Kurve (Körper sitzt im geneigten Modell, sonst hängt das Auge
    // bei 28° Schräglage 0,8 m neben dem Kopf und Körper/Arme laufen auseinander – Probe „Körper in Fahrt/Kurve“, 17.12.)
    private Vector3 AugeHoch => Riding is Vehicles.Vehicle v ? (v.Vierrad ? v.GlobalTransform.Basis.Y.Normalized() : v.Def.Sattel != null ? v.ModellBasisBild.Y : Vector3.Up) : Vector3.Up;

    public override void _Process(double delta) => UpdateCam();

    public override void _UnhandledInput(InputEvent e)
    {
        if (Frozen) return;
        if (e is InputEventMouseMotion mm && Input.MouseMode == Input.MouseModeEnum.Captured)
            SetLook(Rotation.Y - mm.Relative.X * MouseSensitivity, _pitch - mm.Relative.Y * MouseSensitivity * (InvertY ? -1f : 1f));
    }

    /// <summary>Fahren (Master v19 Kap. 11): Fußpunkt setzt das Fahrzeug, hier nur Augenhöhe, leichtes Mitneigen und Trittwippen.</summary>
    private void RideStep(float dt)
    {
        var v = Riding;
        GlobalPosition = v.SeatFoot;
        Velocity = v.Velocity;
        _wasOnFloor = true; _prevVy = 0; _sprinting = false; _climbing = false;
        _crouchToggle = false;
        if (_crouch) SetCrouch(false);
        float bob = v.Sim.Pedaling ? MathF.Sin(v.Sim.CrankAngle * 2f) * 0.012f : 0f;
        _eyeY = Mathf.Lerp(_eyeY, v.Def.Auge + bob - v.Bump * 0.05f, Math.Clamp(dt * 10f, 0, 1));
        _camRoll = Mathf.Lerp(_camRoll, -v.Sim.Lean * 0.35f, Math.Clamp(dt * 8f, 0, 1));
    }

    public float NoiseRadius
    {
        get
        {
            float n = 0;
            var hv = new Vector2(Velocity.X, Velocity.Z).Length();
            if (Riding != null) n = Riding.NoiseRadius;   // Fahrrad: leise (Master v19 Kap. 11h)
            else if (hv > 0.5f) n = _crouch ? 3.5f : _sprinting ? 28f : 11f;
            if (_noiseBoostT > 0) n = MathF.Max(n, _noiseBoost);
            return n;
        }
    }

    public float SightRadius(float daylight)
    {
        float s = 16f + 34f * daylight;
        if (Lamp.LightEnergy > 0 && daylight < 0.5f) s += 22f;
        if (_crouch) s *= 0.6f;
        return s;
    }

    public void Noise(float radius, float seconds) { _noiseBoost = radius; _noiseBoostT = seconds; OnNoise?.Invoke(radius, seconds); }

    /// <summary>Wasserspiegel an einer Stelle (NaN = kein Gewässer), von Main gesetzt.</summary>
    public Func<float, float, float> WaterLevel;
    public const float BreathMax = 30f;
    /// <summary>Atemluft in Sekunden (Kapitel 02 Bewegung): sinkt unter Wasser, bei 0 gibt es Schaden.</summary>
    public float Breath = BreathMax;
    public bool Swimming, HeadUnder;
    public float WaterDepthAtFeet;
    private float _drownMsg;

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (_noiseBoostT > 0) _noiseBoostT -= dt;
        if (_attackCd > 0) _attackCd -= dt;
        NahkampfZeitgeber(dt);
        if (_rollWindow > 0) _rollWindow -= dt;
        if (Surv.Dead) _climbing = false;
        // Fahrer bleibt auch bei eingefrorener Steuerung (Fenster, Dialog, Pause) auf dem Sitz – sonst bleibt die Figur zurück, während das Fahrzeug weiterrollt
        if (Riding != null && !Surv.Dead) { RideStep(dt); return; }
        if (Frozen || Surv.Dead) { Velocity = new Vector3(0, Velocity.Y - 20f * dt, 0); MoveAndSlide(); KeepInWorld(); return; }
        if (SeatFoot is Vector3 seat) { GlobalPosition = seat; Velocity = Vector3.Zero; _eyeY = Mathf.Lerp(_eyeY, SeatEye, Math.Clamp(dt * 6f, 0, 1)); return; }

        if (_climbing) { ClimbStep(dt); return; }

        var input = Input.GetVector(LordSurvival.Core.SN.S("links"), LordSurvival.Core.SN.S("rechts"), LordSurvival.Core.SN.S("vor"), LordSurvival.Core.SN.S("zurueck"));
        var basis = GlobalTransform.Basis;
        var wish = (basis.X * input.X + basis.Z * input.Y);
        wish.Y = 0;
        if (wish.LengthSquared() > 1) wish = wish.Normalized();

        // Leiter: vor = hoch (beim Blick nach unten: runter), Springen löst
        if (_ladderLock > 0) _ladderLock -= dt;
        OnLadder = _ladderLock <= 0 && OnLadderAt != null && OnLadderAt(GlobalPosition + new Vector3(0, 0.9f, 0));
        if (OnLadder && Input.IsActionJustPressed(LordSurvival.Core.SN.S("springen"))) { _ladderLock = 0.4f; OnLadder = false; }
        if (OnLadder)
        {
            // Wie im Vorbild: Vorwärts folgt dem Blick (nach oben schauen = hoch, nach unten = runter), Rückwärts umgekehrt,
            // Ducken rutscht schnell hinab. Oben steigt man mit Vorwärts auf den Boden, unten läuft man einfach weg.
            float fwd = -input.Y;
            float climb = _pitch < -0.3f ? -fwd : fwd;
            bool slide = Input.IsActionPressed(LordSurvival.Core.SN.S("ducken"));
            if (slide) climb = -1.6f;
            var flat = new Vector3(basis.Z.X, 0, basis.Z.Z).Normalized();
            bool ladFloor = IsOnFloor() || TestMove(GlobalTransform, Vector3.Down * 0.3f);   // hängt man knapp über dem Boden, zählt das als unten
            // unten angekommen: Weglaufen löst die Leiter (kein Festkleben)
            // am Boden klettert Vorwärts nur, wenn man auf die Leiterwand zuläuft oder nach oben schaut
            if (ladFloor && climb > 0.05f && (fwd <= 0.05f || (_pitch < 0.15f && !TestMove(GlobalTransform, -flat * 0.35f)))) climb = 0f;
            // Einstieg von oben (B41-1, Betatest Bunker 13): steht man am Schachtrand und will hinab, zur Schachtmitte ziehen statt loslassen
            var lbox = LadderBoxAt?.Invoke(GlobalPosition + new Vector3(0, 0.9f, 0));
            bool topEntry = ladFloor && climb < -0.05f && lbox is Aabb lb0 && GlobalPosition.Y > lb0.End.Y - 2.2f;
            if (topEntry)
            {
                var lb = lbox.Value; var mid = lb.GetCenter();
                var toMid = new Vector3(mid.X - GlobalPosition.X, 0, mid.Z - GlobalPosition.Z);
                var pull = toMid.LengthSquared() > 0.0004f ? toMid.Normalized() * MathF.Min(1.8f, toMid.Length() * 6f) : Vector3.Zero;
                Velocity = pull + Vector3.Down * 1.2f;
                MoveAndSlide();
                _wasOnFloor = true; _prevVy = 0; _sprinting = false;
                _crouchToggle = false; SetCrouch(false);
                KeepInWorld();
                return;
            }
            if (ladFloor && climb <= 0.05f && (MathF.Abs(input.X) > 0.1f || MathF.Abs(input.Y) > 0.1f) && !slide)
            {
                _ladderLock = 0.35f; OnLadder = false;
            }
            else
            {
                var lv = basis.X * input.X * 0.9f;
                lv.Y = 0;
                lv.Y = climb * (climb < 0 ? 3.4f : 2.8f) * (1f - 0.4f * Inv.Encumbrance);
                if (IsOnFloor() && climb < 0) lv.Y = 0;
                // oben: über die Kante auf den Boden steigen
                bool nearTop = climb > 0 && !(OnLadderAt(GlobalPosition + new Vector3(0, 1.5f, 0)));
                if (nearTop) { lv += -flat * MathF.Max(0f, fwd) * 2.2f; lv.Y = MathF.Max(lv.Y, 2.4f); }
                // beim Einstieg von oben leicht zur Leiter ziehen lassen: Blick nach unten + vor bewegt auch waagerecht
                if (!nearTop && _pitch < -0.3f && fwd > 0.1f && !ladFloor) lv += -flat * 0.4f;
                Velocity = lv;
                MoveAndSlide();
                _wasOnFloor = true; _prevVy = 0; _sprinting = false;
                _crouchToggle = false; SetCrouch(false);
                KeepInWorld();
                if (Input.IsActionJustPressed(LordSurvival.Core.SN.S("angriff")) && Input.MouseMode == Input.MouseModeEnum.Captured) Attack();
                return;
            }
        }

        // Wasser: Waten bremst, ab Brusttiefe schwimmen (Kapitel 02: Schwimmen, Atemluft, Traglast, Ausdauer)
        float wl = WaterLevel?.Invoke(GlobalPosition.X, GlobalPosition.Z) ?? float.NaN;
        WaterDepthAtFeet = float.IsNaN(wl) ? 0f : MathF.Max(0f, wl - GlobalPosition.Y);
        Swimming = WaterDepthAtFeet > 1.3f;
        HeadUnder = !float.IsNaN(wl) && Cam.GlobalPosition.Y < wl - 0.05f;
        if (HeadUnder) Breath -= dt; else Breath = MathF.Min(BreathMax, Breath + dt * 6f);
        if (Breath <= 0f)
        {
            Breath = 0f; Surv.Damage(6f * dt);
            if (_drownMsg <= 0) { _drownMsg = 4f; Message?.Invoke("Keine Luft mehr! Nach oben!"); }
        }
        if (_drownMsg > 0) _drownMsg -= dt;
        if (Swimming) { _crouchToggle = false; SwimStep(dt, wish, wl); return; }

        // wie 7 Days: C schaltet das Ducken um; Sprinten oder Schwimmen stellt wieder auf
        bool duckPressed = Input.IsActionJustPressed(LordSurvival.Core.SN.S("ducken"));
        _crouchToggle = NextCrouch(_crouchToggle, duckPressed, Input.IsActionPressed(LordSurvival.Core.SN.S("sprinten")) && input.Y < -0.3f);
        bool crouchKey = _crouchToggle;
        if (duckPressed) _rollWindow = 0.35f;
        bool onFloor = IsOnFloor();
        float enc = Inv.Encumbrance;

        _sprinting = Input.IsActionPressed(LordSurvival.Core.SN.S("sprinten")) && input.Y < -0.3f && onFloor && !crouchKey && Surv.Stamina > 1f && enc < 1f;
        if (!onFloor) _sprinting = _sprinting && Input.IsActionPressed(LordSurvival.Core.SN.S("sprinten"));

        // Rutschen aus dem Sprint
        if (crouchKey && duckPressed && onFloor && new Vector2(Velocity.X, Velocity.Z).Length() > 5.5f && _slideT <= 0)
        {
            _slideT = 0.85f; _slideDir = new Vector3(Velocity.X, 0, Velocity.Z).Normalized();
            Noise(9f, 0.6f);
        }
        SetCrouch(crouchKey || _slideT > 0);

        if (WaterDepthAtFeet > 0.6f) _sprinting = false;
        float speed = _crouch ? CrouchSpeed : _sprinting ? SprintSpeed : WalkSpeed;
        speed *= 1f - 0.55f * enc;
        if (WaterDepthAtFeet > 0.2f) speed *= MathF.Max(0.4f, 1f - (WaterDepthAtFeet - 0.2f) * 0.55f);   // Waten
        if (Surv.Has(EffectType.Sprain)) speed *= 0.8f;
        if (Surv.Has(EffectType.Fracture)) { speed *= 0.55f; _sprinting = false; }

        var vel = Velocity;
        var hvel = new Vector3(vel.X, 0, vel.Z);
        if (_slideT > 0)
        {
            _slideT -= dt;
            float s = Mathf.Lerp(3f, 9f, Math.Clamp(_slideT / 0.85f, 0, 1));
            hvel = _slideDir * s;
        }
        else
        {
            float accel = onFloor ? 14f : 2.5f;
            hvel = hvel.Lerp(wish * speed, Math.Clamp(accel * dt, 0, 1));
        }

        vel.Y -= 20f * dt;
        if (DebugStep && input.Y < -0.3f && !_sprinting) GD.Print($"STEP floor {onFloor} wall {IsOnWall()} rv {GetRealVelocity()} y {GlobalPosition.Y:0.00} stam {Surv.Stamina:0}");
        if (Input.IsActionJustPressed(LordSurvival.Core.SN.S("springen")))
        {
            if (TryLedge(onFloor ? 1.3f : 2.35f)) return;
            if (onFloor && Surv.UseStamina(6f)) { vel.Y = 5.4f * (1f - 0.25f * enc); Noise(6f, 0.3f); }
        }
        else if (!onFloor && AutoGrab && input.Y < -0.3f && vel.Y < 1.5f && (Input.IsActionPressed(LordSurvival.Core.SN.S("springen")) || vel.Y > -6f))
        {
            if (TryLedge(2.35f)) return;
        }
        else if (onFloor && _sprinting && AutoGrab)
        {
            if (TryLedge(1.15f, vaultOnly: true)) return;
        }
        else if (onFloor && AutoGrab && input.Y < -0.3f && (IsOnWall() || new Vector2(GetRealVelocity().X, GetRealVelocity().Z).Length() < 0.6f))
        {
            // Code-QS 0.41: Stufe 0,2–0,45 m im Gehen begehbar (angelaufen und hängen geblieben → hinaufsteigen)
            if (TryLedge(0.45f, vaultOnly: true)) return;
        }

        vel.X = hvel.X; vel.Z = hvel.Z;
        _prevVy = vel.Y;
        Velocity = vel;
        MoveAndSlide();

        bool nowFloor = IsOnFloor();
        if (nowFloor && !_wasOnFloor) Land(-_prevVy);
        _wasOnFloor = nowFloor;

        // Kopfbewegung dezent
        float hv = new Vector2(Velocity.X, Velocity.Z).Length();
        _bob += hv * dt * 1.6f;
        float camH = _slideT > 0 ? 0.72f : _crouch ? 0.80f : 1.66f;   // Maßstab M-01: Auge geduckt ~0,80 m
        _eyeY = Mathf.Lerp(_eyeY, camH + (nowFloor ? MathF.Sin(_bob * 2f) * 0.025f * Math.Min(1f, hv / 4f) : 0), Math.Clamp(dt * 12f, 0, 1));

        RadiationStep(dt);
        KeepInWorld();
        if (Input.IsActionJustPressed(LordSurvival.Core.SN.S("angriff")) && Input.MouseMode == Input.MouseModeEnum.Captured) Attack();
        if (!BuildMode && InputMap.HasAction(LordSurvival.Core.SN.S("nachladen")) && Input.IsActionJustPressed(LordSurvival.Core.SN.S("nachladen"))) Reload();
        ReloadStep(dt);
        AimStep(dt);
    }

    /// <summary>Zielen über Kimme und Korn (rechte Maustaste mit Schusswaffe): 0 = Hüfte, 1 = angelegt.</summary>
    public float Aim { get; private set; }
    private float _baseFov = 80f;
    private void AimStep(float dt)
    {
        var def = Weapons.WeaponDefs.Get(Craft.WeaponOf(Inv, Held) ?? "faust");
        bool want = def.Fern && !BuildMode && _reloadLeft < 0f && Input.MouseMode == Input.MouseModeEnum.Captured
            && InputMap.HasAction(LordSurvival.Core.SN.S("guertel_benutzen")) && Input.IsActionPressed(LordSurvival.Core.SN.S("guertel_benutzen"));
        if (Aim <= 0f) _baseFov = Cam.Fov;
        float was = Aim;
        Aim = Mathf.MoveToward(Aim, want ? 1f : 0f, dt / 0.18f);
        if (Aim > 0f || was > 0f) Cam.Fov = _baseFov * (1f - 0.2f * Smooth01(Aim));   // Eisenvisier: ca. 1,25-fach
        if (Rig != null) Rig.Aim = Smooth01(Aim);
    }
    private static float Smooth01(float x) => x * x * (3f - 2f * x);

    /// <summary>Schwimmen: Auftrieb hält den Kopf über Wasser, Ducken taucht, Springen steigt auf. Gepäck und Erschöpfung ziehen nach unten.</summary>
    private void SwimStep(float dt, Vector3 wish, float wl)
    {
        _sprinting = false; _slideT = 0; _crouchToggle = false; SetCrouch(false);
        float enc = Inv.Encumbrance;
        bool moving = wish.LengthSquared() > 0.01f;
        bool fast = Input.IsActionPressed(LordSurvival.Core.SN.S("sprinten")) && Surv.Stamina > 5f;
        // Ausdauer: Schwimmen kostet ständig, schnelles Schwimmen und Gepäck mehr
        Surv.Stamina = MathF.Max(0f, Surv.Stamina - dt * ((moving ? (fast ? 6f : 2.5f) : 1f) * (1f + 1.5f * enc)));
        float speed = (fast ? 3.3f : 2.3f) * (1f - 0.6f * enc);
        var vel = Velocity;
        var h = new Vector3(vel.X, 0, vel.Z).Lerp(wish * speed, Math.Clamp(4f * dt, 0, 1));
        float target = wl - 1.4f - enc * 0.9f - (Surv.Stamina <= 0.5f ? 0.7f : 0f);
        if (Input.IsActionPressed(LordSurvival.Core.SN.S("ducken"))) vel.Y = -1.3f;                       // tauchen
        else if (Input.IsActionPressed(LordSurvival.Core.SN.S("springen")))
        {
            if (Input.IsActionJustPressed(LordSurvival.Core.SN.S("springen")) && TryLedge(1.4f)) return;  // am Ufer hinaus
            vel.Y = GlobalPosition.Y < target + 0.25f ? 1.6f : (target + 0.25f - GlobalPosition.Y) * 3f;
        }
        else vel.Y = Mathf.Lerp(vel.Y, (target - GlobalPosition.Y) * 2.2f, Math.Clamp(dt * 4f, 0, 1));
        vel.X = h.X; vel.Z = h.Z;
        Velocity = vel;
        MoveAndSlide();
        _wasOnFloor = true; _prevVy = 0;   // im Wasser kein Fallschaden
        _eyeY = Mathf.Lerp(_eyeY, 1.66f, Math.Clamp(dt * 8f, 0, 1));
        if (moving && _swimNoise <= 0) { _swimNoise = 0.8f; Noise(fast ? 12f : 7f, 0.5f); }
        if (_swimNoise > 0) _swimNoise -= dt;
        KeepInWorld();
    }
    private float _swimNoise;

    private void SetCrouch(bool c)
    {
        if (c == _crouch) return;
        if (!c)
        {
            // nur aufstehen, wenn über dem Kopf Platz ist
            // B41-3: Knoten einmal anlegen statt Abfrage, Form und Ergebnisliste je Aufstehen
            if (_standCheck == null)
            {
                _standCheck = new ShapeCast3D { TopLevel = true, Enabled = false, CollisionMask = uint.MaxValue, MaxResults = 1, TargetPosition = Vector3.Zero,
                    Shape = new CapsuleShape3D { Radius = Radius * 0.9f, Height = StandHeight } };
                _standCheck.AddException(this); AddChild(_standCheck);
            }
            _standCheck.GlobalPosition = GlobalPosition + new Vector3(0, StandHeight / 2 + 0.05f, 0);
            _standCheck.ForceShapecastUpdate();
            if (_standCheck.IsColliding()) return;
        }
        _crouch = c;
        float h = c ? CrouchHeight : StandHeight;
        _capsule.Height = h;
        _shape.Position = new Vector3(0, h / 2, 0);
    }

    private void Land(float impact)
    {
        if (impact < 6f) return;
        Noise(Math.Clamp(impact * 1.5f, 6f, 22f), 0.5f);
        if (impact < 9.5f) return;
        float dmg = (impact - 9.5f) * 9f;
        bool rolled = _rollWindow > 0 && new Vector2(Velocity.X, Velocity.Z).Length() > 1.5f;
        if (rolled) { dmg *= 0.35f; Message?.Invoke("Abgerollt. Der Sturz war abgefangen."); _slideT = 0.4f; _slideDir = -GlobalTransform.Basis.Z; }
        Surv.Damage(dmg);
        OnHit?.Invoke();
        if (!rolled && impact > 14f) { Surv.Add(EffectType.Fracture, -1, "Sturz aus großer Höhe", 1); Message?.Invoke("Bruch: Bein gebrochen. Eine Schiene hilft."); }
        else if (!rolled && impact > 11f) { Surv.Add(EffectType.Sprain, 180, "harte Landung", 1); Message?.Invoke("Verstauchung durch die harte Landung."); }
    }

    /// <summary>Kantengriff oder Überwinden: prüft Wand, Oberkante, Kopffreiheit und Landefläche am aktuellen Bauzustand.</summary>
    // Code-QS 0.41 (GC im Takt): Abfragen einmal anlegen und wiederverwenden
    private static readonly float[] LedgeHeights = { 0.2f, 0.45f, 1.0f, 1.6f };   // 0,2 m: niedrige Stufen (Code-QS 0.41)
    // B41-3: IntersectRay/IntersectShape legen je Aufruf Godot-Dictionaries/Arrays an. RayCast3D/ShapeCast3D-Knoten
    // (oberste Ebene, abgeschaltet, nur per Force…Update) liefern Punkt und Normale ohne Speicherbelegung.
    private RayCast3D _ledgeCast;
    private ShapeCast3D _ledgeShape, _standCheck;
    /// <summary>Prüfhilfe B41-3: Speicherbelegung in TryLedge messen (nur Rauchtest).</summary>
    public static bool MeasureLedge; public static long LedgeAllocBytes; public static int LedgeCalls;

    private bool LedgeRay(Vector3 from, Vector3 to, out Vector3 pos, out Vector3 normal)
    {
        _ledgeCast.GlobalPosition = from; _ledgeCast.TargetPosition = to - from;
        _ledgeCast.ForceRaycastUpdate();
        if (!_ledgeCast.IsColliding()) { pos = normal = Vector3.Zero; return false; }
        pos = _ledgeCast.GetCollisionPoint(); normal = _ledgeCast.GetCollisionNormal(); return true;
    }

    private bool TryLedge(float maxRel, bool vaultOnly = false)
    {
        if (_ledgeCast == null)
        {
            _ledgeCast = new RayCast3D { TopLevel = true, Enabled = false, CollisionMask = uint.MaxValue };
            _ledgeCast.AddException(this); AddChild(_ledgeCast);
            _ledgeShape = new ShapeCast3D { TopLevel = true, Enabled = false, CollisionMask = uint.MaxValue, MaxResults = 1, TargetPosition = Vector3.Zero,
                Shape = new CapsuleShape3D { Radius = Radius * 0.9f, Height = CrouchHeight } };
            _ledgeShape.AddException(this); AddChild(_ledgeShape);
        }
        if (!MeasureLedge) return TryLedgeCore(maxRel, vaultOnly);
        long a0 = System.GC.GetAllocatedBytesForCurrentThread();
        bool r = TryLedgeCore(maxRel, vaultOnly);
        LedgeAllocBytes += System.GC.GetAllocatedBytesForCurrentThread() - a0; LedgeCalls++;
        return r;
    }

    public static bool DebugStep = System.Environment.GetEnvironmentVariable("LS_STEPDBG") != null;
    private bool TryLedgeCore(float maxRel, bool vaultOnly)
    {
        var fwd = -GlobalTransform.Basis.Z; fwd.Y = 0; fwd = fwd.Normalized();
        var feet = GlobalPosition;
        bool hit = false; Vector3 hp = default, n = default;
        foreach (float hgt in LedgeHeights)
        {
            if (!LedgeRay(feet + Vector3.Up * hgt, feet + Vector3.Up * hgt + fwd * 0.85f, out var rp, out var rn)) continue;
            if (rn.Y > 0.6f) continue;   // Hang/Boden: nächste Höhe prüfen
            hit = true; hp = rp; n = rn; break;
        }
        if (!hit) { if (DebugStep) GD.Print($"LEDGE kein Treffer feet {feet}"); return false; }
        n.Y = 0;
        if (n.LengthSquared() < 0.3f) return false;
        n = n.Normalized();
        if (n.Dot(-fwd) < 0.45f) return false; // nur frontal greifen
        if (DebugStep) GD.Print($"LEDGE hit {hp} n {n}");
        var probe = hp - n * 0.4f;
        // Code-QS 0.41: 0,35-m-Stufe liegt oft knapp unter feet+0,3
        if (!LedgeRay(new Vector3(probe.X, feet.Y + maxRel + 0.7f, probe.Z), new Vector3(probe.X, feet.Y + (vaultOnly ? 0.1f : 0.3f), probe.Z), out var tp, out var tn))
        { if (DebugStep) GD.Print("LEDGE keine Oberkante"); return false; }
        if (tn.Y < 0.7f) return false; // keine begehbare Oberkante
        float rel = tp.Y - feet.Y;
        if (DebugStep) GD.Print($"LEDGE top {tp} tn {tn} rel {rel:0.00} max {maxRel}");
        if (rel < (vaultOnly ? 0.2f : 0.45f) || rel > maxRel) return false;   // Beta P1-1 0.40: auch halb eingesunkene Blöcke (0,2–0,45 m) überwinden
        if (vaultOnly && rel > 1.15f) return false;
        // Kopffreiheit an der Zielposition (geduckt genügt)
        var target = new Vector3(probe.X, tp.Y + 0.05f, probe.Z) - n * 0.15f;
        _ledgeShape.GlobalPosition = target + new Vector3(0, CrouchHeight / 2 + 0.05f, 0);
        _ledgeShape.ForceShapecastUpdate();
        if (_ledgeShape.IsColliding()) { if (DebugStep) GD.Print("LEDGE Kopf blockiert"); return false; }
        float cost = rel > 1.3f ? 10f : 4f;
        if (Surv.Has(EffectType.Fracture) && rel > 1.0f) return false;
        if (!Surv.UseStamina(cost)) { Message?.Invoke("Zu erschöpft zum Hochziehen."); return false; }
        _climbing = true; _climbT = 0;
        _climbDur = (rel > 1.3f ? 0.62f : 0.32f) * (1f + 0.6f * Inv.Encumbrance);
        _climbFrom = feet; _climbTo = target;
        Velocity = Vector3.Zero;
        Noise(rel > 1.3f ? 7f : 5f, 0.4f);
        return true;
    }

    private void ClimbStep(float dt)
    {
        _climbT += dt;
        float t = Math.Clamp(_climbT / _climbDur, 0, 1);
        float up = Math.Clamp(t / 0.65f, 0, 1), fwd = Math.Clamp((t - 0.45f) / 0.55f, 0, 1);
        up = 1 - (1 - up) * (1 - up);
        var p = _climbFrom;
        p.Y = Mathf.Lerp(_climbFrom.Y, _climbTo.Y, up);
        p.X = Mathf.Lerp(_climbFrom.X, _climbTo.X, fwd);
        p.Z = Mathf.Lerp(_climbFrom.Z, _climbTo.Z, fwd);
        GlobalPosition = p;
        _eyeY = Mathf.Lerp(_eyeY, 1.2f, dt * 10f);
        if (t >= 1f)
        {
            _climbing = false;
            Velocity = -GlobalTransform.Basis.Z * 1.5f;
            _wasOnFloor = true;
            SetCrouch(true);
        }
    }

    public bool BuildMode;   // Baumodus: Linksklick setzt Bauteile statt zu schlagen

    // ---- Waffen-Rolle (W1): Waffe in der Hand, Schlag mit Werten aus data/waffen.json ----
    public Weapons.WeaponRig Rig;

    // ---- Schusswaffen (Grundgerüst: Makarov) ----
    /// <summary>Patronen im Magazin je Waffe (Gegenstands-Id). Neu aufgenommene Waffen kommen leer.</summary>
    public readonly Dictionary<string, int> Rounds = new();
    private float _reloadLeft = -1f; private string _reloadId; private float _serie;
    public int RoundsOf(string id) => id != null && Rounds.TryGetValue(id, out var r) ? r : 0;

    private void Shoot(Weapons.WeaponDef def)
    {
        if (_reloadLeft >= 0f) return;
        _attackCd = Weapons.Ballistik.ShotInterval(def);
        int r = RoundsOf(def.Id);
        if (r <= 0) { Rig?.DryFire(); Audio.AudioHub.Instance?.Handling(Cam.GlobalPosition, def.Id, Audio.WaffenKlang.Leer); Message?.Invoke("Magazin leer, nachladen mit R."); return; }
        Rounds[def.Id] = r - 1;
        Rig?.Fire(r - 1 == 0);
        KlangSchuss(def);
        Noise(90f, 3f);   // Schuss lockt weit an (Kapitel 10)
        var o = Cam.GlobalPosition; var fwd = -Cam.GlobalTransform.Basis.Z;
        var hv = new Vector2(Velocity.X, Velocity.Z).Length();
        float deg = Weapons.Ballistik.Spread(def, hv > 0.5f, _sprinting, _crouch, Aim > 0.8f, _serie);
        _serie = MathF.Min(1f, _serie + 0.35f);
        var dir = Weapons.Ballistik.Scatter(fwd, deg, Random.Shared.NextSingle(), Random.Shared.NextSingle());
        // Wand oder Boden zuerst? Physik-Strahl gegen die Welt, Zombies über die Simulation
        float wall = def.Reichweite;
        var q = PhysicsRayQueryParameters3D.Create(o, o + dir * def.Reichweite); q.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
        var res = GetWorld3D().DirectSpaceState.IntersectRay(q);
        if (res.Count > 0) wall = o.DistanceTo((Vector3)res["position"]);
        float dist = wall; int hit = Sim != null ? Sim.HitRay(o, dir, wall, 0f, out dist) : -1;
        if (hit >= 0)
        {
            float dmg = Weapons.Ballistik.Damage(def, dist) * Inv.Effect(def.Id) * GameRules.DamageGiven;
            var zone = Vfx.VfxSystem.I?.ZombieHit(hit, o, dir, dmg, Vfx.WoundType.Bullet) ?? Sim.ZoneFor(hit, o, dir);
            Sim.Hit(hit, zone, Vfx.WoundType.Bullet, dmg, dir, Random.Shared, 1f);
            Sim.Damage(hit, dmg, o);   // Beta P1 8.12.: Schuss zieht Lebenspunkte ab (vorher nur Trefferreaktion)
        }
        if (Inv.Wear(def.Id)) Message?.Invoke($"{Inventory.Defs[def.Id].Name} ist kaputt.");
        // Rückstoß an der Kamera: Lords Werte (senkrecht 0,7–0,9°, seitlich ±0,18°)
        float kv = Mathf.DegToRad(def.Kick.X + (def.Kick.Y - def.Kick.X) * Random.Shared.NextSingle());
        SetLook(Rotation.Y + Mathf.DegToRad((Random.Shared.NextSingle() - 0.5f) * 0.36f), _pitch + kv);
    }

    /// <summary>Untergrund unter dem Spieler für Klänge (Hülsen, später Schritte); Main kann eine genauere Quelle setzen.</summary>
    public Func<string> GroundSurface;
    private string GroundSurfaceNow()
    {
        if (GroundSurface != null) return GroundSurface();
        for (int i = 0; i < GetSlideCollisionCount(); i++)
            if (GetSlideCollision(i).GetCollider() is Node n && n.HasMeta("structure")) return "beton";   // gebautes Bauteil
        return "erde";
    }

    /// <summary>Schussklang an der Mündung mit Hall der Umgebung und Hülse am Boden (Sound-Designer 15.12., Master v19 Nachtrag O, Kap. 12).</summary>
    private void KlangSchuss(Weapons.WeaponDef def)
    {
        var hub = Audio.AudioHub.Instance; if (hub == null) return;
        var fwd = -Cam.GlobalTransform.Basis.Z; var right = Cam.GlobalTransform.Basis.X;
        hub.Shot(Cam.GlobalPosition + fwd * 0.9f, def.Id);
        hub.Casing(GlobalPosition + fwd * 0.6f + right * 0.55f, Audio.AudioHub.CasingArt(def.Klasse, def.Id), GroundSurfaceNow());
    }

    private int _reloadStage;
    /// <summary>Nachladeklänge zu festen Anteilen der Nachladezeit (feine Zeitmarken je Waffe kommen mit den Regie-Clips, Waffen-Designer W5).</summary>
    private void KlangNachladen(Weapons.WeaponDef def, string id, float frac)
    {
        var hub = Audio.AudioHub.Instance; if (hub == null) return;
        if (_reloadStage == 0 && frac >= 0.0f) { hub.Handling(Cam.GlobalPosition, id, Audio.WaffenKlang.MagazinRaus); _reloadStage = 1; }
        if (_reloadStage == 1 && frac >= 0.45f) { hub.Handling(Cam.GlobalPosition, id, Audio.WaffenKlang.MagazinRein); _reloadStage = 2; }
        if (_reloadStage == 2 && frac >= 0.72f) { hub.Handling(Cam.GlobalPosition, id, Audio.WaffenKlang.MagazinAnschlag); _reloadStage = 3; }
        if (_reloadStage == 3 && frac >= 0.88f && _reloadFromEmpty) { hub.Handling(Cam.GlobalPosition, id, Audio.WaffenKlang.VerschlussVor); _reloadStage = 4; }
    }
    private bool _reloadFromEmpty;

    /// <summary>Nachladen mit R: füllt das Magazin aus dem Munitionsvorrat.</summary>
    public void Reload()
    {
        var id = Craft.WeaponOf(Inv, Held);
        var def = Weapons.WeaponDefs.Get(id);
        if (!def.Fern || _reloadLeft >= 0f || def.Munition == null) return;
        int r = RoundsOf(id);
        if (Weapons.Ballistik.ReloadCount(r, def.Magazin, Inv.Count(def.Munition)) <= 0) { if (Inv.Count(def.Munition) == 0) Message?.Invoke("Keine passende Munition."); return; }
        _reloadLeft = def.Nachladen; _reloadId = id; _reloadStage = 0; _reloadFromEmpty = r == 0;
        Rig?.Reload(def.Nachladen, r == 0);
        KlangNachladen(def, id, 0f);
    }

    private void ReloadStep(float dt)
    {
        _serie = MathF.Max(0f, _serie - dt * 2.5f);
        if (_reloadLeft < 0f) return;
        _reloadLeft -= dt;
        if (Craft.WeaponOf(Inv, Held) != _reloadId) { _reloadLeft = -1f; return; }   // Waffe gewechselt: abgebrochen
        { var dn = Weapons.WeaponDefs.Get(_reloadId); if (dn.Nachladen > 0f) KlangNachladen(dn, _reloadId, 1f - _reloadLeft / dn.Nachladen); }
        if (_reloadLeft > 0f) return;
        _reloadLeft = -1f;
        var def = Weapons.WeaponDefs.Get(_reloadId);
        int n = Weapons.Ballistik.ReloadCount(RoundsOf(_reloadId), def.Magazin, Inv.Count(def.Munition));
        if (n > 0 && Inv.Take(def.Munition, n)) Rounds[_reloadId] = RoundsOf(_reloadId) + n;
    }

    /// <summary>Tests (Code-QS 8.12.): Angriff über den echten Spielweg auslösen, ohne Abklingzeit; Nahkampftreffer sofort statt per Zeitgeber.</summary>
    internal void AttackForTest(bool zielen = false) { _attackCd = 0f; _reloadLeft = -1f; if (zielen) Aim = 1f; Attack(); }
    internal void SwingHitForTest() => SwingHit(Weapons.WeaponDefs.Get(Craft.WeaponOf(Inv, Held) ?? "faust"));

    private void Attack()
    {
        if (_attackCd > 0 || BuildMode) return;
        var def = Weapons.WeaponDefs.Get(Craft.WeaponOf(Inv, Held) ?? "faust");
        if (def.Fern) { Shoot(def); return; }
        if (!Surv.UseStamina(def.Ausdauer)) { Message?.Invoke("Keine Kraft für einen Schlag."); return; }
        _attackCd = def.Dauer;
        Rig?.Swing();
        // Treffer im Moment, in dem der Schwung sichtbar trifft (Schwungablauf ca. 42 %)
        // 0 B je Schwung (Master v19 Kap. 10e/13d): kein CreateTimer/Lambda, Treffer und Kamerarolle laufen über Felder in _PhysicsProcess
        _hitDef = def; _hitT = def.HitDelay;
    }

    private Weapons.WeaponDef _hitDef; private float _hitT = -1f, _rollT = -1f;
    /// <summary>Verzögerter Nahkampftreffer und Rückstellen der Kamerarolle ohne SceneTreeTimer (keine Belegung je Schwung/Treffer).</summary>
    private void NahkampfZeitgeber(float dt)
    {
        if (_hitT >= 0f) { _hitT -= dt; if (_hitT < 0f) { var d = _hitDef; _hitDef = null; _hitT = -1f; if (d != null) SwingHit(d); } }
        if (_rollT >= 0f) { _rollT -= dt; if (_rollT < 0f) { _rollT = -1f; _camRoll = 0f; } }
    }

    private void SwingHit(Weapons.WeaponDef def)
    {
        if (!IsInsideTree() || Surv.Dead) return;
        Noise(14f, 1f);
        float dmg = Craft.Damage(Inv, Held) * GameRules.DamageGiven;
        var fwd = -Cam.GlobalTransform.Basis.Z;
        int hit = Sim?.HitCone(Cam.GlobalPosition, fwd, def.Reichweite, 0.55f, dmg, 0.15f) ?? -1;
        if (hit >= 0)
        {
            var zone = Vfx.VfxSystem.I?.ZombieHit(hit, Cam.GlobalPosition, fwd, dmg) ?? Sim.ZoneFor(hit, Cam.GlobalPosition, fwd);   // Blut und Spritzer (Plan VFX V1)
            // Trefferreaktion 10f (wanken, stolpern, fallen): Wundart und Wucht aus data/waffen.json
            var wt = System.Enum.TryParse<Vfx.WoundType>(def.Wunde, out var w) ? w : Vfx.WoundType.Blunt;
            Sim.Hit(hit, zone, wt, dmg, fwd, Random.Shared, def.Wucht / 0.55f);   // Wucht-Faktor: Rohr = 1
        }
        if (hit < 0) OnSwing?.Invoke(Cam.GlobalPosition, fwd);
        else if (Craft.WeaponOf(Inv, Held) is { } w && Inv.Wear(w)) Message?.Invoke($"{Inventory.Defs[w].Name} ist zerbrochen.");
        _camRoll = 0.03f * MathF.Min(1.5f, 0.6f + def.Wucht);
        _rollT = 0.1f;
    }

    public void ToggleLamp()
    {
        bool on = Lamp.LightEnergy <= 0;
        Lamp.LightEnergy = on ? 6f : 0f;
        Lamp.Visible = on; // ausgeschaltet keine Schattenkosten
    }

    /// <summary>Setzt Klettern, Rutschen und Geschwindigkeit zurück (Teleport, Tod, Wiedereinstieg).</summary>
    public void ResetMotion()
    {
        _climbing = false; _slideT = 0; _rollWindow = 0;
        Velocity = Vector3.Zero; _prevVy = 0; _wasOnFloor = true;
        if (IsInsideTree()) ResetPhysicsInterpolation();   // Versetzen ohne Gleiten der Kamera
        SetCrouch(false);
    }

    public float WorldHalf = 1536f;

    // ---- Weltrand wie 7 Days (Lord 9.12. 10:15, Welt ls-gen-3.2): Strahlungszone vor dem Rand, Schaden und Zurückdrängen, KeepInWorld bleibt harte Grenze
    public const float RadZone = 128f, RadHard = 40f, RadDpsMax = 20f, RadPushMax = 3f;
    /// <summary>Stärke der Randstrahlung 0..1 aus dem Abstand zum Weltrand (0 ab 128 m, 1 an der harten Grenze 40 m), quadratisch ansteigend.</summary>
    public static float RadLevel(float distToEdge)
    {
        float t = Math.Clamp((RadZone - distToEdge) / (RadZone - RadHard), 0f, 1f);
        return t * t;
    }
    public static float RadDistance(Vector3 p, float half) => half - MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Z));
    private float _radMsg;
    /// <summary>Aktuelle Randstrahlung 0..1 (für Anzeige/Klang).</summary>
    public float Radiation { get; private set; }

    /// <summary>
    /// Randstrahlung eines Schritts: Schaden über Survival.Damage (Schutzzeit gilt) und Schubweg zur Weltmitte.
    /// Tot: kein Schub. Schub auf der Achse, die dem Rand am nächsten ist, bis 3 m/s × √Stufe.
    /// </summary>
    public static Vector3 RadiationEffect(Vector3 p, float half, float dt, Survival sv, out float level)
    {
        level = RadLevel(RadDistance(p, half));
        if (level <= 0f || sv.Dead) return Vector3.Zero;
        sv.Damage(RadDpsMax * level * dt);
        if (sv.Dead) return Vector3.Zero;
        Vector3 dir = MathF.Abs(p.X) >= MathF.Abs(p.Z) ? new Vector3(-MathF.Sign(p.X), 0, 0) : new Vector3(0, 0, -MathF.Sign(p.Z));
        return dir * (RadPushMax * MathF.Sqrt(level) * dt);
    }

    /// <summary>Randstrahlung im Bewegungsschritt: Schub als Bewegung mit Kollision (MoveAndCollide), nie durch Wände; ohne Belegung.</summary>
    private void RadiationStep(float dt)
    {
        var push = RadiationEffect(GlobalPosition, WorldHalf, dt, Surv, out float lv);
        Radiation = lv;
        if (lv <= 0f) { _radMsg = 0f; return; }
        if (push != Vector3.Zero) MoveAndCollide(push);
        _radMsg -= dt;
        if (_radMsg <= 0f && !Surv.Dead) { Message?.Invoke(RadMessage); _radMsg = 6f; }
    }
    public const string RadMessage = "Strahlung! Hier endet das Land, kehr um.";
    public Func<float, float, float> GroundHeight;

    /// <summary>Weltgrenze und Rettung bei Fall durch den Boden.</summary>
    private void KeepInWorld()
    {
        var p = GlobalPosition;
        float lim = WorldHalf - 40f;
        bool moved = false;
        if (MathF.Abs(p.X) > lim) { p.X = Math.Clamp(p.X, -lim, lim); moved = true; }
        if (MathF.Abs(p.Z) > lim) { p.Z = Math.Clamp(p.Z, -lim, lim); moved = true; }
        if (GroundHeight != null)
        {
            float g = GroundHeight(p.X, p.Z);
            if (p.Y < g - 6f && !(InCavity?.Invoke(p) ?? false)) { p.Y = g + 1f; Velocity = Vector3.Zero; moved = true; Message?.Invoke("Rettung: Figur auf die Geländeoberfläche zurückgesetzt."); }
        }
        if (moved) GlobalPosition = p;
    }

    /// <summary>Ungefiltertes Wasser trinken (Kapitel 02: Wasserquellen unterschiedlich): Brunnen Durst +30, Ruhr 33 %; Teich Durst +25, Ruhr 50 %.
    /// Die Flasche bleibt leer zurück.</summary>
    public void DrinkRaw(string id = "brunnenwasser")
    {
        if (!Inv.Take(id)) return;
        Inv.Add("leere_flasche", 1);
        bool pond = id == "teichwasser";
        string name = pond ? "Teichwasser" : "Brunnenwasser";
        float gain = Survival.Nutrition[id].water;
        Surv.Water = MathF.Min(100, Surv.Water + gain);
        if (GD.Randf() < (pond ? 0.5f : 0.33f)) { Surv.Add(EffectType.Dysentery, 240f, pond ? "Teichwasser" : "ungefiltertes Wasser", 1); Message?.Invoke($"{name} getrunken. Der Magen rebelliert: Ruhr."); }
        else Message?.Invoke($"{name} getrunken. Durst +{gain:0}. Abkochen am Lagerfeuer wäre sicherer.");
    }

    /// <summary>Schnellleiste (Kapitel 06): 6 Plätze, frei belegbar im Rucksack.</summary>
    /// <summary>Gürtel mit 10 Plätzen, Tasten 1–9 und 0 (Lord 6.12.).</summary>
    public const int QuickSlots = 10;
    /// <summary>Aktiver Gürtelplatz 0..9 (Mausrad, Tasten 1–0; Master v18 12a).</summary>
    public int ActiveSlot;
    /// <summary>Gürteltaste 1–0 (Platz 1–10): wählt nur den Platz, verbraucht und benutzt nichts (QS-A34, Master 12a, B41-6).</summary>
    public string SelectSlot(int slot1) { if (slot1 < 1 || slot1 > QuickSlots) return null; ActiveSlot = slot1 - 1; return Quick[ActiveSlot]; }
    /// <summary>Ausgerüstete Waffe (Rucksack „Ausrüsten“); gilt, solange der aktive Gürtelplatz keine Waffe ist.</summary>
    public string Equipped;
    /// <summary>Rechtsklick „Ausrüsten“ (Master v18 12a): Waffe in die Hand (in den Gürtel, Platz aktiv); null = Hand leeren.</summary>
    public void Equip(string id)
    {
        var q = Quick;
        int NonWeapon() => Array.FindIndex(q, x => !Craft.IsWeapon(x));
        bool ActiveIsWeapon() => ActiveSlot >= 0 && ActiveSlot < q.Length && Craft.IsWeapon(q[ActiveSlot]);
        if (id == null) { Equipped = null; if (ActiveIsWeapon()) { int f = NonWeapon(); if (f >= 0) ActiveSlot = f; } return; }
        Equipped = id;
        int k = Array.IndexOf(q, id);
        if (k < 0) { k = Array.IndexOf(q, null); if (k >= 0) q[k] = id; }
        if (k >= 0) ActiveSlot = k;
        else if (ActiveIsWeapon()) { int f = NonWeapon(); if (f >= 0) ActiveSlot = f; }
    }
    /// <summary>Waffe in der Hand: Waffe auf dem aktiven Gürtelplatz, sonst die ausgerüstete.</summary>
    public string Held { get { var q = ActiveSlot >= 0 && ActiveSlot < Quick.Length ? Quick[ActiveSlot] : null; return Craft.IsWeapon(q) && Inv.Count(q) > 0 ? q : Equipped; } }
    private readonly HashSet<string> _hadWeapon = new();

    /// <summary>Neu erhaltene Waffen landen wie im Vorbild auf dem ersten freien Gürtelplatz (einmal je Erhalt).</summary>
    public void AutoBelt(bool init = false)
    {
        foreach (var w in Craft.Weapons)
        {
            bool have = Inv.Count(w) > 0;
            if (!have) { _hadWeapon.Remove(w); continue; }
            if (!_hadWeapon.Add(w) && !init) continue;
            if (Array.IndexOf(Quick, w) >= 0) continue;
            int k = Array.IndexOf(Quick, null);
            if (k >= 0) { Quick[k] = w; if (!init) Message?.Invoke($"{Inventory.Defs[w].Name} auf Gürtelplatz {(k + 1) % 10}."); }
        }
        // Start und Laden: steht nichts Kampftaugliches in der Hand, die beste Waffe im Gürtel nehmen
        if (init && !Craft.IsWeapon(Held))
            for (int i = Craft.Weapons.Length - 1; i >= 0; i--)
            {
                int k = Array.IndexOf(Quick, Craft.Weapons[i]);
                if (k >= 0 && Inv.Count(Craft.Weapons[i]) > 0) { ActiveSlot = k; break; }
            }
    }
    public string[] Quick = { "konserve", "wasser", "verband", "schiene", null, null, null, null, null, null };
    public static readonly string[] Usable = { "eintopf", "konserve", "wasser", "brunnenwasser", "teichwasser", "verband", "schiene", "antibiotika", "fahrrad", "motorrad", "quad", "gelaendewagen", "aufkleber_rabe", "aufkleber_rabenmark" };

    /// <summary>Taste 1–6: belegten Gegenstand benutzen (Essen ersetzt Konserve durch Eintopf, wenn vorhanden).</summary>
    public void Consume(int slot)
    {
        if (slot < 1 || slot > Quick.Length || Quick[slot - 1] == null) { Message?.Invoke($"Platz {slot} ist leer. Im Rucksack belegen."); return; }
        string id = Quick[slot - 1];
        if (Weapons.WeaponDefs.Has(id) && Weapons.WeaponDefs.Get(id).Fern && id == Held) return;   // rechte Maustaste = Zielen (AimStep)
        if (Craft.IsWeapon(id)) { ActiveSlot = slot - 1; Message?.Invoke($"{Inventory.Defs[id].Name} in der Hand."); return; }
        if (id == "konserve" && Inv.Count("konserve") == 0 && Inv.Count("eintopf") > 0) id = "eintopf";
        Use(id);
    }

    /// <summary>Lauftempo in m/s (Game Designer R-S1, 7.12. mit Animations-Regie): Ducken 1,3 (vorher 2,2; Schleichen soll sich lohnen), Gehen 4,4, Sprint 7,2.</summary>
    public const float CrouchSpeed = 1.3f, WalkSpeed = 4.4f, SprintSpeed = 7.2f;

    public void Use(string id)
    {
        switch (id)
        {
            case "fahrrad":
            case "motorrad":
            case "quad":
            case "gelaendewagen":
                if (Inv.Count(id) > 0 && OnPlace != null && OnPlace(id)) Inv.Take(id);
                break;
            case "aufkleber_rabe":
            case "aufkleber_rabenmark":
                if (Inv.Count(id) > 0 && OnSticker != null && OnSticker(id)) Inv.Take(id);
                break;
            case "eintopf":
                if (Inv.Take("eintopf")) { Surv.Food = MathF.Min(100, Surv.Food + Survival.Nutrition["eintopf"].food); Surv.Water = MathF.Min(100, Surv.Water + Survival.Nutrition["eintopf"].water); Surv.Add(EffectType.WellFed, Survival.WellFedSeconds, "Eintopf", 1); Message?.Invoke("Eintopf gegessen. Hunger +60, Durst +15, satt."); }
                else Message?.Invoke("Kein Eintopf dabei.");
                break;
            case "konserve":
                if (Inv.Take("konserve")) { Surv.Food = MathF.Min(100, Surv.Food + Survival.Nutrition["konserve"].food); Message?.Invoke("Konserve gegessen. Hunger +35."); }
                else Message?.Invoke("Keine Konserve dabei.");
                break;
            case "wasser":
                if (Inv.Take("wasser")) { Inv.Add("leere_flasche", 1); Surv.Water = MathF.Min(100, Surv.Water + Survival.Nutrition["wasser"].water); Message?.Invoke("Wasser getrunken. Durst +40."); }
                else Message?.Invoke("Kein Wasser dabei.");
                break;
            case "brunnenwasser":
            case "teichwasser":
                if (Inv.Count(id) > 0) DrinkRaw(id); else Message?.Invoke($"Kein {Inventory.Defs[id].Name} dabei.");
                break;
            case "verband":
                if (!Surv.Has(EffectType.Bleeding)) { Message?.Invoke("Keine Blutung zu behandeln."); break; }
                if (Inv.Take("verband")) { Surv.Remove(EffectType.Bleeding); Surv.Health = MathF.Min(Surv.HealthMax, Surv.Health + 8); Message?.Invoke("Verband angelegt. Blutung gestoppt."); }
                else Message?.Invoke("Kein Verband dabei. Stoff findet sich in Häusern.");
                break;
            case "schiene":
                if (!Surv.Has(EffectType.Fracture) && !Surv.Has(EffectType.Sprain)) { Message?.Invoke("Nichts zu schienen."); break; }
                if (Inv.Take("schiene")) { Surv.Remove(EffectType.Fracture); Surv.Remove(EffectType.Sprain); Message?.Invoke("Schiene angelegt."); }
                else Message?.Invoke("Keine Schiene dabei.");
                break;
            case "antibiotika":
                UseAntibiotics();
                break;
            default:
                Message?.Invoke("Das lässt sich nicht direkt benutzen.");
                break;
        }
    }

    private void UseAntibiotics()
    {
        if (!Surv.Has(EffectType.Infection)) { Message?.Invoke("Keine Infektion zu behandeln."); return; }
        if (!Inv.Take("antibiotika")) { Message?.Invoke("Keine Antibiotika dabei. Herstellen an der Chemiestation."); return; }
        Surv.TreatInfection();
        Message?.Invoke(Surv.Has(EffectType.Infection) ? $"Antibiotika genommen. Infektion noch {Surv.InfectionLevel:0} %." : "Antibiotika genommen. Die Infektion ist ausgeheilt.");
    }
}
