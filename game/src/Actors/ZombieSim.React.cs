using System;
using Godot;
using LordSurvival.Vfx;

namespace LordSurvival.Actors;

/// <summary>Art der laufenden Trefferreaktion (Master v18 10f, Board M1-16c).</summary>
public enum ReactKind : byte { None = 0, Flinch, Stagger, Down, GetUp }

/// <summary>
/// Prozedurale Trefferreaktion für alle Zombies (Stufe 1 vor PHYS-01): Wanken, Stolpern, Fallen und Aufstehen
/// nach Trefferzone, Wucht, Waffenart, Richtung und Rest-Lebenspunkten. Ohne Skelett und ohne Physikkörper,
/// damit sie für alle 600 Figuren der Begegnung billig bleibt. Die Haltung (Neigung um die Füße) liest der Renderer,
/// beim Fallen und Aufstehen wählt er die Clips umfallen/liegen/kriechen.
/// Folgen von Gliedverlust: ohne Bein kriechen, ohne Arm einhändig (schwächer, langsamer).
/// </summary>
public sealed partial class ZombieSim
{
    public readonly ReactKind[] React = new ReactKind[Capacity];
    /// <summary>Zeit seit Beginn der laufenden Reaktion (s).</summary>
    public readonly float[] ReactT = new float[Capacity];
    /// <summary>Dauer der laufenden Reaktion (s), beim Liegen bis zum Aufstehen.</summary>
    public readonly float[] ReactLen = new float[Capacity];
    /// <summary>Neigung der Figur um die Füße (rad): Pitch + = nach hinten, Roll + = nach rechts (in Blickrichtung der Figur).</summary>
    public readonly float[] LeanPitch = new float[Capacity], LeanRoll = new float[Capacity];
    private readonly float[] _leanVP = new float[Capacity], _leanVR = new float[Capacity];
    /// <summary>Schub beim Stolpern (m/s, Welt).</summary>
    private readonly float[] _pushX = new float[Capacity], _pushZ = new float[Capacity];
    /// <summary>Letzter Treffer: Richtung (Schlag weg vom Angreifer) mal Wucht; gibt der Leiche im Körperpool den Stoß (Kap. 10f).</summary>
    private readonly float[] _kickX = new float[Capacity], _kickZ = new float[Capacity];
    /// <summary>Blickrichtung beim Fallen: Die Figur fällt vom Treffer weg (Renderer dreht den Fall-Clip danach).</summary>
    public readonly float[] FallHeading = new float[Capacity];
    /// <summary>1 = fällt nach vorn auf den Bauch (Treffer von hinten), 0 = rückwärts.</summary>
    public readonly byte[] FallFwd = new byte[Capacity];
    /// <summary>Folgen von Gliedverlust: Bit 0 kriecht (Bein ab), Bit 1 einhändig (Arm ab).</summary>
    public readonly byte[] Maimed = new byte[Capacity];
    public const byte MaimCrawl = 1, MaimOneArm = 2;
    /// <summary>Zählung für Messung und Tests.</summary>
    public int ReactFlinches, ReactStaggers, ReactFalls;
    /// <summary>Gore-Maske je Zombie (abgetrennte Bereiche, VfxGore-Bits). Von Main auf VfxSystem.Gore gesetzt; null = kein Gore.</summary>
    public Func<int, int> LostMask;

    /// <summary>Kriechtempo und Schwächung bei Gliedverlust.</summary>
    public const float CrawlSpeed = 0.45f, OneArmDamage = 0.55f, OneArmCooldown = 1.7f;

    /// <summary>Wucht eines Treffers, normiert auf einen kräftigen Nahkampfschlag ≈ 1.</summary>
    public static float Impulse(WoundType w, float damage)
    {
        float k = w switch
        {
            WoundType.Blunt => 1.25f,      // stumpf schiebt am meisten
            WoundType.Blade => 0.7f,
            WoundType.Bullet => 0.55f,
            WoundType.Buckshot => 1.3f,
            WoundType.Explosion => 3.0f,
            _ => 1f,
        };
        return damage / 40f * k;
    }

    /// <summary>
    /// Entscheidung der Reaktion. hpFrac = verbleibende Lebenspunkte 0–1 nach dem Treffer, roll = Zufall 0–1.
    /// Kopf/Rumpf: zurückschnellen, kräftig: zurückstolpern, sehr kräftig: umfallen.
    /// Beine: stolpern schon bei mittlerer Wucht, fallen häufiger, je schwächer der Zombie ist.
    /// Explosion wirft immer um.
    /// </summary>
    public static ReactKind Decide(HitZone zone, WoundType w, float damage, float hpFrac, float roll)
    {
        float imp = Impulse(w, damage);
        if (w == WoundType.Explosion && imp > 0.6f) return ReactKind.Down;
        // Streuung: derselbe Schlag wirkt nicht jedes Mal gleich (Haltung, Schritt, Gewicht), ±25 %
        float roll2 = roll * 7.31f % 1f;
        imp *= 0.75f + 0.5f * roll2;
        float weak = 1f - Math.Clamp(hpFrac, 0f, 1f);       // angeschlagene Zombies fallen leichter
        switch (zone)
        {
            case HitZone.LegL:
            case HitZone.LegR:
            {
                float pDown = Math.Clamp((imp - 0.55f) * 0.9f + weak * 0.35f, 0f, 0.9f);
                if (roll < pDown) return ReactKind.Down;
                return imp > 0.3f ? ReactKind.Stagger : ReactKind.Flinch;
            }
            case HitZone.Head:
            case HitZone.Jaw:
                if (imp > 1.9f || (imp > 1.3f && roll < 0.25f + weak * 0.4f)) return ReactKind.Down;
                return imp > 1.0f ? ReactKind.Stagger : ReactKind.Flinch;
            case HitZone.ArmL:
            case HitZone.ArmR:
                return imp > 1.4f ? ReactKind.Stagger : ReactKind.Flinch;
            default:   // Brust, Bauch
                if (imp > 2.2f || (imp > 1.5f && roll < 0.2f + weak * 0.3f)) return ReactKind.Down;
                return imp > 1.1f ? ReactKind.Stagger : ReactKind.Flinch;
        }
    }

    /// <summary>
    /// Trefferreaktion auslösen (nach dem Schaden, nur für lebende Figuren). dir = Schlag-/Schussrichtung in der Welt.
    /// Gibt die gewählte Reaktion zurück. Laufende Reaktionen werden nur von stärkeren abgelöst (Liegen bleibt Liegen).
    /// </summary>
    /// <remarks>wucht = Faktor je Waffe (waffen.json "wucht"), wirkt nur auf die Reaktion, nicht auf den Schaden.</remarks>
    public ReactKind Hit(int i, HitZone zone, WoundType w, float damage, Vector3 dir, Random rnd, float wucht = 1f)
    {
        if (i < 0 || State[i] == ZState.Free) return ReactKind.None;
        if (Rest[i] == 1) return ReactKind.None;   // Hordennacht: abgeschaltet, nicht treffbar (10g)
        bool crawlBefore = (Maimed[i] & MaimCrawl) != 0;
        UpdateMaim(i);
        var d2 = new Vector2(dir.X, dir.Z);
        if (d2.LengthSquared() < 1e-6f) d2 = new Vector2(MathF.Sin(Heading[i]), MathF.Cos(Heading[i])) * -1f;
        d2 = d2.Normalized();
        float force = damage * MathF.Max(0f, wucht);   // Wucht je Waffe skaliert nur die Reaktion
        float imp = Impulse(w, force);
        _kickX[i] = d2.X * imp; _kickZ[i] = d2.Y * imp;
        float hpFrac = Math.Clamp(Hp[i] / (HpMax[i] > 0f ? HpMax[i] : 100f), 0f, 1f);
        var kind = Decide(zone, w, force, hpFrac, (float)rnd.NextDouble());
        // Bein gerade verloren: fällt immer
        if (!crawlBefore && (Maimed[i] & MaimCrawl) != 0) kind = ReactKind.Down;

        // Neigung: Stoß in Schlagrichtung, gemessen im Körper der Figur (vorn = Blickrichtung)
        float sh = MathF.Sin(Heading[i]), ch = MathF.Cos(Heading[i]);
        float along = d2.X * sh + d2.Y * ch;          // + = Schlag von hinten (schiebt nach vorn)
        float lateral = d2.X * ch - d2.Y * sh;        // + = schiebt nach rechts der Figur
        float zoneGain = zone switch { HitZone.Head or HitZone.Jaw => 1.6f, HitZone.LegL or HitZone.LegR => 0.45f, HitZone.ArmL or HitZone.ArmR => 0.7f, _ => 1f };
        float kick = Math.Clamp(imp, 0.15f, 2.5f) * 6.0f * zoneGain;
        _leanVP[i] += -along * kick;                  // Schlag von vorn (along < 0) kippt nach hinten (Pitch +)
        _leanVR[i] += lateral * kick * 0.8f + (zone == HitZone.ArmR ? -0.6f : zone == HitZone.ArmL ? 0.6f : 0f) * kick * 0.4f;
        ReactFlinches++;
        // laufender Angriff wird unterbrochen; Restzeit unter der Clip-Schwelle, damit der Renderer keinen Angriff zeigt
        if (AttackCd[i] > 0.2f) AttackCd[i] = 0.2f;

        if (React[i] == ReactKind.Down && kind != ReactKind.Down) return ReactKind.Down;   // Liegende bleiben liegen
        if (React[i] == ReactKind.GetUp && kind == ReactKind.Flinch) return ReactKind.GetUp;
        switch (kind)
        {
            case ReactKind.Flinch:
                if (React[i] == ReactKind.Stagger) return ReactKind.Stagger;
                React[i] = ReactKind.Flinch; ReactT[i] = 0; ReactLen[i] = 0.35f + imp * 0.15f;
                break;
            case ReactKind.Stagger:
            {
                React[i] = ReactKind.Stagger; ReactT[i] = 0;
                bool leg = zone is HitZone.LegL or HitZone.LegR;
                ReactLen[i] = (leg ? 0.9f : 0.6f) + MathF.Min(imp, 2f) * 0.35f + (float)rnd.NextDouble() * 0.25f;
                float push = (leg ? 0.9f : 1.3f) * MathF.Min(imp, 2.2f);
                _pushX[i] = d2.X * push; _pushZ[i] = d2.Y * push;
                // Beinstolpern: seitlich wegknicken zur getroffenen Seite
                if (leg) _leanVR[i] += (zone == HitZone.LegR ? 1f : -1f) * 1.4f;
                ReactStaggers++;
                break;
            }
            case ReactKind.Down:
            {
                React[i] = ReactKind.Down; ReactT[i] = 0;
                // liegen 1,6–3,2 s, bei Explosion länger; wer kriecht, bleibt am Boden und kriecht danach weiter
                ReactLen[i] = 1.6f + (float)rnd.NextDouble() * 1.6f + (w == WoundType.Explosion ? 1.5f : 0f);
                // Fall vom Treffer weg: Fall-Clip kippt rückwärts, also blickt die Figur dem Schlag entgegen
                // Treffer von hinten (along > 0): nach vorn auf den Bauch, Blick in Schlagrichtung
                FallFwd[i] = (byte)(along > 0.3f ? 1 : 0);
                FallHeading[i] = FallFwd[i] != 0 ? MathF.Atan2(d2.X, d2.Y) : MathF.Atan2(-d2.X, -d2.Y);
                float push = MathF.Min(imp, 3f) * 0.8f;
                _pushX[i] = d2.X * push; _pushZ[i] = d2.Y * push;
                ReactFalls++;
                break;
            }
        }
        return React[i];
    }

    /// <summary>Drehung der Figur für die Darstellung: Blickrichtung, dann Neigung um die Füße (Pitch nach hinten, Roll zur Seite).</summary>
    public Basis PoseBasis(int i, float heading)
    {
        var b = new Basis(Vector3.Up, heading);
        if (LeanPitch[i] == 0f && LeanRoll[i] == 0f) return b;
        return b * new Basis(Vector3.Right, -LeanPitch[i]) * new Basis(new Vector3(0, 0, 1), -LeanRoll[i]);
    }

    /// <summary>Trefferzone ohne VFX-System (gleiche Rechnung wie VfxSystem.ZombieHit, ohne Zufallsversatz).</summary>
    public HitZone ZoneFor(int i, Vector3 from, Vector3 dir)
    {
        float sc = Scale[i];
        float dist = new Vector2(X[i] - from.X, Z[i] - from.Z).Length();
        float flat = MathF.Max(0.2f, new Vector2(dir.X, dir.Z).Length());
        float height = Math.Clamp(from.Y + dir.Y / flat * dist - Y[i], 0.3f, 1.85f * sc);
        var right = new Vector2(MathF.Cos(Heading[i]), -MathF.Sin(Heading[i]));
        var d2 = new Vector2(dir.X, dir.Z).Normalized();
        var at = new Vector2(X[i], Z[i]) - d2 * 0.18f * sc;
        float side = (at - new Vector2(X[i], Z[i])).Dot(right);
        return VfxGore.ZoneFromHit(height, side, sc);
    }

    /// <summary>Gliedverlust aus der Gore-Maske übernehmen (Bein ab → kriechen, Arm ab → einhändig).</summary>
    public void UpdateMaim(int i)
    {
        int m = LostMask?.Invoke(i) ?? 0;
        byte f = Maimed[i];   // Glieder wachsen nicht nach: einmal verloren, bleibt verloren (auch nach dem Laden)
        if ((m & ((1 << VfxGore.ThighL) | (1 << VfxGore.ShinL) | (1 << VfxGore.ThighR) | (1 << VfxGore.ShinR))) != 0) f |= MaimCrawl;
        if ((m & ((1 << VfxGore.UpperArmL) | (1 << VfxGore.LowerArmL) | (1 << VfxGore.UpperArmR) | (1 << VfxGore.LowerArmR))) != 0) f |= MaimOneArm;
        Maimed[i] = f;
    }

    private void ResetReact(int i)
    {
        React[i] = ReactKind.None; ReactT[i] = 0; ReactLen[i] = 0;
        LeanPitch[i] = LeanRoll[i] = _leanVP[i] = _leanVR[i] = 0;
        _pushX[i] = _pushZ[i] = 0; _kickX[i] = _kickZ[i] = 0; Maimed[i] = 0; FallHeading[i] = 0; FallFwd[i] = 0;
    }

    /// <summary>Dauer des Aufstehens (s): Fall-Clip rückwärts.</summary>
    public const float GetUpTime = 1.1f;

    /// <summary>
    /// Ein Takt der Reaktion. true = die Figur ist gebunden (stolpert, liegt, steht auf) und läuft diesen Takt nicht selbst.
    /// Neigung als gedämpfte Feder: schnellt zurück und pendelt kurz nach, so dass jeder Treffer anders aussieht.
    /// </summary>
    private bool ReactStep(int i, float dt, byte lod)
    {
        if (React[i] == ReactKind.None && LeanPitch[i] == 0 && LeanRoll[i] == 0) return false;
        // Feder nur für nahe Figuren genau, sonst gleich ausklingen lassen (vereinfachte Reaktion in der Ferne)
        if (lod == 0)
        {
            const float k = 120f, c = 13f;
            int steps = Math.Max(1, (int)MathF.Ceiling(dt / 0.02f));
            float h = dt / steps;
            for (int s = 0; s < steps; s++)
            {
                _leanVP[i] += (-k * LeanPitch[i] - c * _leanVP[i]) * h;
                _leanVR[i] += (-k * LeanRoll[i] - c * _leanVR[i]) * h;
                LeanPitch[i] = Math.Clamp(LeanPitch[i] + _leanVP[i] * h, -0.6f, 0.6f);
                LeanRoll[i] = Math.Clamp(LeanRoll[i] + _leanVR[i] * h, -0.5f, 0.5f);
            }
            if (MathF.Abs(LeanPitch[i]) + MathF.Abs(LeanRoll[i]) + MathF.Abs(_leanVP[i]) * 0.05f + MathF.Abs(_leanVR[i]) * 0.05f < 0.002f)
            { LeanPitch[i] = LeanRoll[i] = _leanVP[i] = _leanVR[i] = 0; }
        }
        else { LeanPitch[i] = LeanRoll[i] = _leanVP[i] = _leanVR[i] = 0; }

        if (React[i] == ReactKind.None) return false;
        ReactT[i] += dt;
        switch (React[i])
        {
            case ReactKind.Flinch:
                if (ReactT[i] >= ReactLen[i]) React[i] = ReactKind.None;
                return false;   // läuft weiter, nur kurz gebremst (Renderer zeigt die Neigung)
            case ReactKind.Stagger:
            {
                // rückwärts/seitwärts getrieben, Schub klingt ab; Füße stolpern mit (Moving > 0 hält den Gang-Clip)
                float decay = MathF.Exp(-dt * 2.2f);
                X[i] += _pushX[i] * dt; Z[i] += _pushZ[i] * dt;
                _pushX[i] *= decay; _pushZ[i] *= decay;
                Moving[i] = 0.6f + MathF.Sqrt(_pushX[i] * _pushX[i] + _pushZ[i] * _pushZ[i]);
                Anim[i] += dt * (0.5f + Moving[i] * 2.4f);
                if (ReactT[i] >= ReactLen[i]) { React[i] = ReactKind.None; _pushX[i] = _pushZ[i] = 0; }
                return true;
            }
            case ReactKind.Down:
            {
                // ins Fallen hinein noch ein Stück rutschen, dann liegen
                if (ReactT[i] < 0.6f) { X[i] += _pushX[i] * dt; Z[i] += _pushZ[i] * dt; }
                Moving[i] = 0;
                LeanPitch[i] = LeanRoll[i] = 0;
                if (ReactT[i] >= ReactLen[i])
                {
                    if ((Maimed[i] & MaimCrawl) != 0) { React[i] = ReactKind.None; return false; }   // ohne Bein: kriecht weiter
                    React[i] = ReactKind.GetUp; ReactT[i] = 0; ReactLen[i] = GetUpTime;
                }
                return true;
            }
            case ReactKind.GetUp:
                Moving[i] = 0;
                if (ReactT[i] >= ReactLen[i]) { React[i] = ReactKind.None; Heading[i] = FallHeading[i]; }
                return true;
        }
        return false;
    }
}
