using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Core;
using LordSurvival.World;

namespace LordSurvival.Actors;

public enum ZState : byte { Free = 0, Idle, Wander, Chase, Investigate, Horde }

/// <summary>
/// Datenorientierte Zombie-Simulation (Kapitel 10, 10a, 10c, 10e).
/// Nahe Figuren werden jedes Tick einzeln berechnet, mittlere gestaffelt, ferne vereinfacht.
/// Läuft ohne Szene, damit Leistung und Verhalten headless messbar sind.
/// </summary>
public sealed partial class ZombieSim
{
    public const int Capacity = 6000;
    public const float NearDist = 70f, MidDist = 220f;

    public readonly float[] X = new float[Capacity], Z = new float[Capacity], Y = new float[Capacity];
    /// <summary>Lage vor dem letzten Takt (Zwischenbild im Renderer, QS-A25).</summary>
    public readonly float[] PX = new float[Capacity], PZ = new float[Capacity], PY = new float[Capacity];

    /// <summary>Zwischenlage für das Bild: zwischen letztem und aktuellem Takt gemischt, große Sprünge ohne Mischung.</summary>
    public void Lerped(int i, float f, out float x, out float y, out float z)
    {
        float dx = X[i] - PX[i], dz = Z[i] - PZ[i];
        if (f >= 1f || dx * dx + dz * dz > 4f) { x = X[i]; y = Y[i]; z = Z[i]; return; }
        x = PX[i] + dx * f; y = PY[i] + (Y[i] - PY[i]) * f; z = PZ[i] + dz * f;
    }
    public readonly float[] Heading = new float[Capacity], Speed = new float[Capacity], Hp = new float[Capacity];
    public readonly float[] TX = new float[Capacity], TZ = new float[Capacity], Timer = new float[Capacity];
    public readonly float[] HomeX = new float[Capacity], HomeZ = new float[Capacity];
    public readonly float[] RouteS = new float[Capacity], Lat = new float[Capacity];
    public readonly float[] Anim = new float[Capacity], AttackCd = new float[Capacity], Scale = new float[Capacity];
    public readonly float[] Moving = new float[Capacity];
    public readonly int[] HordeId = new int[Capacity];
    /// <summary>Zombie-Art (Index in ZombieSpecies.All, 0 = Schlurfer/Grundzombie) und volles Leben der Art.</summary>
    public readonly byte[] Species = new byte[Capacity];
    /// <summary>Variante (Index in ZombieSpecies.Variants: 0 keine, Feral, Radiated, Charged, Infernal).</summary>
    public readonly byte[] Variant = new byte[Capacity];
    public readonly float[] HpMax = new float[Capacity];
    public readonly short[] BunkerId = new short[Capacity];
    public readonly byte[] OnDeck = new byte[Capacity];
    private readonly byte[] _deckLeg = new byte[Capacity];  // Böschung neben der Brücke schon erreicht      // auf einer Brückenplatte (sonst Gelände darunter)
    public readonly byte[] Storey = new byte[Capacity];       // Geschoss im Haus (0 Erdgeschoss, 1 Obergeschoss)
    private readonly float[] _stairT = new float[Capacity];   // Lage auf der Treppe 0..1, -1 = nicht auf der Treppe
    public float StairT(int i) => _stairT[i];
    public readonly short[] House = new short[Capacity];      // begehbares Haus, in dem die Figur steht (-1 = draußen)
    private readonly float[] _climb = new float[Capacity];    // Sekunden im Fenster / an der Tür
    public readonly byte[] Sleep = new byte[Capacity];         // 1 = Gebäudeschläfer (Kapitel 09/10a): ruht, hört schlechter, wacht bei Nähe/Lärm/Treffer
    public int Woken;               // aufgewachte Schläfer seit Start (Messung)
    public readonly byte[] BloodMark = new byte[Capacity];   // 1 = Blutmondgegner: kennt die Position des Spielers
    /// <summary>Hordennacht (10g): 0 = normal, 1 = abgeschaltet (kein Takt, nicht gezeichnet, nicht treffbar, hört nichts), 2 = reserviert (früher: nah jagend wach, gestrichen nach Master 10g Nachtrag I). Der alte Zustand bleibt erhalten und kehrt um 4 Uhr zurück.</summary>
    public readonly byte[] Rest = new byte[Capacity];
    public int Resting;             // ruhende Figuren im letzten Takt (Messung)
    /// <summary>Vereinfachte KI für Hordenzombies (Lord 8.12.): ab BloodThinkNear m denken sie nur jeden zweiten Takt
    /// (Wahrnehmung, Häuser, Brücken, Wasser, Hindernisse); dazwischen laufen sie zum gemerkten Ziel weiter.</summary>
    public bool BloodSimple = true;
    public const float BloodThinkNear = 12f;
    public int BloodFastSteps;      // vereinfachte Takte seit Start (Messung)
    private readonly float[] _gx = new float[Capacity], _gz = new float[Capacity], _gs = new float[Capacity];
    /// <summary>In der Hordennacht abgeschaltet (Rest 1): weder simuliert noch gezeichnet, nicht treffbar (10g, Lord 8.12.).</summary>
    public bool Off(int i) => Rest[i] == 1;
    public readonly byte[] QuestMark = new byte[Capacity];   // 1 = gehört zum aktiven Auftrag   // -1 = an der Oberfläche
    private readonly short[] _bRoom = new short[Capacity];    // zuletzt sicher erkannter Raum (Türdurchgänge sind mehrdeutig)
    public readonly long[] Tile = new long[Capacity];
    public readonly byte[] Lod = new byte[Capacity], Tint = new byte[Capacity];
    public readonly ZState[] State = new ZState[Capacity];

    private readonly Stack<int> _free = new();
    private readonly WorldGen _w;
    private readonly HordeDirector _hordes;
    private int _tick;

    public int Active { get; private set; }
    public int CountNear, CountMid, CountFar, CountChasing;
    private int CountChasingPrev, _obsVersion;

    // Spatial Hash für Abstand untereinander (nur nahe Figuren)
    // Gedränge-Raster als festes Feld um den Spieler (LP-14): Zählsortierung statt Wörterbuch mit Listen
    private int[] _gStart = Array.Empty<int>(), _gCount = Array.Empty<int>();
    private readonly int[] _gItems = new int[Capacity], _gCell = new int[Capacity];
    private int _gOx, _gOz, _gW;

    public event Action<int> OnDied;
    /// <summary>Platz neu belegt (Effekte zurücksetzen, VFX V1).</summary>
    public event Action<int> OnSpawned;
    /// <summary>Schutzgebiete der Handelsposten (Kapitel 09 Handel): Befallene betreten sie nicht und greifen dort nicht an.</summary>
    public readonly List<(Vector2 c, float r)> SafeZones = new();
    public bool InSafeZone(float x, float z, float margin = 0f)
    {
        foreach (var (c, r) in SafeZones) { float dx = x - c.X, dz = z - c.Y; if (dx * dx + dz * dz < (r + margin) * (r + margin)) return true; }
        return false;
    }

    /// <summary>10g Nachtrag I: alle regulären Zombies (ohne Blutmondmarke) abschalten, ohne Ausnahme, auch nah jagende. Gibt neu Abgeschaltete zurück.</summary>
    public int RestRegulars()
    {
        int n = 0;
        for (int i = 0; i < Capacity; i++)
        {
            if (State[i] == ZState.Free || BloodMark[i] != 0 || Rest[i] == 1) continue;
            Rest[i] = 1; Moving[i] = 0; n++;
        }
        return n;
    }

    /// <summary>Ende der Nacht: alle Ruhenden übernehmen wieder ihren alten Zustand.</summary>
    public void WakeRested() { for (int i = 0; i < Capacity; i++) Rest[i] = 0; }

    /// <summary>Gemeinsames Flussfeld der Verfolger (Master v19 Kap. 10, 10c): ein Feld auf dem 1-m-Raster, Ziel = Spieler.</summary>
    public readonly FlowField Flow = new(192);
    public bool UseFlow = true;
    public int FlowSteered;   // Figuren, die im letzten Takt dem Feld folgten (Messung)

    /// <summary>Zelle fürs Flussfeld: feste Hindernisse gesperrt, eigene Bauten (zerstörbar) mit Zuschlag, tiefes Wasser gesperrt.</summary>
    private byte FlowCell(int cx, int cz)
    {
        float x = cx + 0.5f, z = cz + 0.5f;
        int box = _w.Obstacles.Find(x, z, 0.3f);
        if (box >= 0) return IsBuildBox != null && IsBuildBox(box) ? FlowField.Soft : FlowField.Blocked;
        if (_w.HasWater && _w.WaterDepth(x, z) > 1.3f) return FlowField.Blocked;
        return FlowField.Free;
    }

    public ZombieSim(WorldGen w, HordeDirector hordes)
    {
        _w = w; _hordes = hordes;
        Flow.Sampler = FlowCell;
        for (int i = Capacity - 1; i >= 0; i--) _free.Push(i);
    }

    public int Spawn(float x, float z, Random rnd, ZState st = ZState.Idle, int horde = -1, long tile = long.MinValue, byte species = 0, byte variant = 0)
    {
        if (_free.Count == 0) return -1;
        int i = _free.Pop();
        X[i] = x; Z[i] = z; Y[i] = _w.Height(x, z);
        HomeX[i] = x; HomeZ[i] = z; TX[i] = x; TZ[i] = z;
        Heading[i] = (float)(rnd.NextDouble() * Math.Tau);
        Speed[i] = 0.85f + (float)rnd.NextDouble() * 0.6f;
        Hp[i] = 100f; Timer[i] = (float)rnd.NextDouble() * 8f; Anim[i] = (float)rnd.NextDouble() * 10f;
        AttackCd[i] = 0; Scale[i] = 0.9f + (float)rnd.NextDouble() * 0.2f; Tint[i] = (byte)rnd.Next(0, 256);
        HordeId[i] = horde; Tile[i] = tile; State[i] = st; Lod[i] = 2; Moving[i] = 0; BunkerId[i] = -1; QuestMark[i] = 0; BloodMark[i] = 0; Rest[i] = 0; _gs[i] = -1; _wd[i] = -1; House[i] = -1; _climb[i] = 0; Sleep[i] = 0; Storey[i] = 0; OnDeck[i] = 0; _deckLeg[i] = 0; _stairT[i] = -1;
        Species[i] = species; Variant[i] = variant;
        { ref readonly var sp = ref ZombieSpecies.StatOf(species, variant); Hp[i] = sp.Hp; HpMax[i] = sp.Hp; Speed[i] *= sp.Speed; Scale[i] *= sp.Size; }
        PX[i] = X[i]; PY[i] = Y[i]; PZ[i] = Z[i];
        ResetReact(i);
        Active++;
        OnSpawned?.Invoke(i);
        return i;
    }

    /// <summary>Zombie in einem Bunkerraum (Kapitel 01c: Gegnerdichte je Stufe).</summary>
    public int SpawnInBunker(Bunker b, int room, Random rnd)
    {
        var wr = b.WorldRect(b.Rooms[room]).Grow(-0.8f);
        float x = wr.Position.X + (float)rnd.NextDouble() * wr.Size.X, z = wr.Position.Y + (float)rnd.NextDouble() * wr.Size.Y;
        int i = Spawn(x, z, rnd);
        if (i < 0) return -1;
        PlaceInBunker(i, b);
        return i;
    }

    public void PlaceInBunker(int i, Bunker b)
    {
        BunkerId[i] = (short)b.Id; Y[i] = b.FloorY; Tile[i] = long.MinValue;
        _bRoom[i] = (short)b.RoomAt(X[i], Z[i]);
        if (State[i] is ZState.Horde or ZState.Investigate) State[i] = ZState.Idle;
    }

    /// <summary>Gefallene Figur: liegt nach dem Tod noch eine Weile (Darstellung), Umfallen in den ersten 0,9 s.</summary>
    public struct Corpse { public float X, Y, Z, Heading, Scale, Age, Gore; public byte Tint; /// <summary>Platz im Körperpool + 1 (Physics.CorpsePhysics); 0 = liegt fest (auch bei geladenen Leichen).</summary>
        public short Body; }
    public const int CorpseCap = 256;
    public const float CorpseLife = 150f;
    public readonly Corpse[] Corpses = new Corpse[CorpseCap];
    public int CorpseCount { get; private set; }
    private int _corpseNext;

    /// <summary>Körperpool für die nächsten Leichen (Master v19 Kap. 10f, gesetzt von Physics.CorpsePhysics); null = Leichen liegen fest.</summary>
    public LordSurvival.Physics.ICorpseBodies CorpseBodies;

    /// <summary>Stoß der Leiche aus dem letzten Treffer (Richtung × Wucht, Impulse ≈ 1 bei kräftigem Schlag); ohne Treffer vom Angreifer weg.</summary>
    public Vector2 KickOf(int i)
    {
        var k = new Vector2(_kickX[i], _kickZ[i]);
        if (k.LengthSquared() > 1e-6f) return k;
        var d = new Vector2(X[i] - TX[i], Z[i] - TZ[i]);
        return d.LengthSquared() > 1e-4f ? d.Normalized() * 0.5f : Vector2.Zero;
    }

    public void Kill(int i)
    {
        if (State[i] == ZState.Free) return;
        ref var old = ref Corpses[_corpseNext];
        if (CorpseCount == CorpseCap && old.Body > 0) CorpseBodies?.Free(old.Body - 1, _corpseNext);   // Ring überschreibt eine Leiche mit Körper
        Corpses[_corpseNext] = new Corpse { X = X[i], Y = Y[i], Z = Z[i], Heading = Heading[i], Scale = Scale[i], Tint = Tint[i], Age = 0, Gore = LordSurvival.Vfx.VfxSystem.I?.PackedFor(i) ?? 0f };   // Leiche behält Blut und Wunden
        if (CorpseBodies != null) Corpses[_corpseNext].Body = (short)(CorpseBodies.Take(_corpseNext, X[i], Y[i], Z[i], Heading[i], KickOf(i)) + 1);
        _corpseNext = (_corpseNext + 1) % CorpseCap; CorpseCount = Math.Min(CorpseCount + 1, CorpseCap);
        OnDied?.Invoke(i);
        if (HordeId[i] >= 0) _hordes.ReportLoss(HordeId[i]);
        Remove(i);
    }

    /// <summary>Entfernt ohne Tod (z. B. Horde verlässt die Welt).</summary>
    public void Remove(int i)
    {
        if (State[i] == ZState.Free) return;
        State[i] = ZState.Free; HordeId[i] = -1;
        _free.Push(i); Active--;
    }

    public void Clear()
    {
        for (int i = 0; i < Capacity; i++) if (State[i] != ZState.Free) { State[i] = ZState.Free; }
        for (int c = 0; c < CorpseCount; c++) if (Corpses[c].Body > 0) { CorpseBodies?.Free(Corpses[c].Body - 1, c); Corpses[c].Body = 0; }
        CorpseCount = 0; _corpseNext = 0;
        _free.Clear();
        for (int i = Capacity - 1; i >= 0; i--) _free.Push(i);
        Active = 0;
    }

    public struct PlayerSense
    {
        public Vector3 Pos;
        public float NoiseRadius;   // Geräusch (Sprinten, Schlagen ...)
        public float SightRadius;   // Sichtweite (Tageszeit, Haltung, Licht)
        public bool Valid;          // tot / im Menü -> false
        public bool Sheltered;      // Spieler in einem Gebäude: hörbar, aber weder sichtbar noch angreifbar (M1-Vereinfachung)
        public int Bunker;          // Bunker des Spielers, -1 = keiner
        private int _house1;        // intern +1, damit der Standardwert "draußen" bedeutet
        public int House { readonly get => _house1 - 1; set => _house1 = value + 1; }   // begehbares Haus des Spielers, -1 = draußen
    }

    /// <summary>Ist die Tür dieses Hauses offen oder zerstört? Ohne Angabe gelten Türen als offen.</summary>
    public Func<int, bool> DoorPassable;
    public readonly struct DoorHit { public readonly int House, Zombie; public readonly float Damage; public DoorHit(int h, int z, float d) { House = h; Zombie = z; Damage = d; } }
    public readonly List<DoorHit> DoorHits = new(64);   // vorab angelegt: kein Wachsen mitten in der Hordennacht (LP-14)
    /// <summary>Schläge gegen eigene Bauten (Hindernis-Box, Zombie, Schaden).</summary>
    public readonly List<(int box, int zombie, float dmg)> BuildHits = new(64);
    /// <summary>Blockschaden je Schlag nach Vorbild (Lord 8.12.): meleeHandZombie01 DamageBlock 8, Takt 1,25 s zwischen AttackTimeoutDay 1,5 s und Night 1,1 s.</summary>
    public const float BlockDamage = 8f, BlockHitSec = 1.25f;
    /// <summary>Einstellung Blockschaden durch Zombies (7DtD BlockDamageAI), für Blutmond-Gegner BlockDamageAIBM; 1 = Standard.</summary>
    private float BlockFactor(int i) => BloodMark[i] == 1 ? GameRules.BlockDamageBloodMoon : GameRules.BlockDamageZombies;

    /// <summary>Wahrnehmungsfaktor der Art (Hör- und Sichtweite). „Wilde Wahrnehmung“ (Einstellung zombie_wahrnehmung: 0 aus, 1 nur Tag, 2 nur Nacht, 3 immer)
    /// gibt dazu den wild_bonus der Art. Nacht = Sichtweite des Spielers unter 25 m (wie beim Jagdtempo). Standard „aus“ = nur der Artfaktor.</summary>
    private float SenseMul(int i, float sightRadius)
    {
        float ws = GameRules.WildSense;
        if (ws < 0.5f) return 1f;
        bool night = sightRadius < 25f;
        return ws > 2.5f || (ws > 1.5f ? night : !night) ? ZombieSpecies.StatOf(Species[i], Variant[i]).Sense : 1f;
    }
    /// <summary>Gehört diese Hindernis-Box zu einem eigenen Bauteil? (von Main gesetzt)</summary>
    public Func<int, bool> IsBuildBox;
    public int Climbs;              // Fensterdurchstiege seit Start (Messung)

    public readonly struct Attack { public readonly int Zombie; public readonly float Damage; public Attack(int z, float d) { Zombie = z; Damage = d; } }
    public readonly List<Attack> Attacks = new(64);

    public void Update(float dt, PlayerSense p, Random rnd)
    {
        for (int c = 0; c < CorpseCount; c++) Corpses[c].Age += dt;
        _tick++;
        Array.Copy(X, PX, Capacity); Array.Copy(Y, PY, Capacity); Array.Copy(Z, PZ, Capacity);
        Attacks.Clear();
        DoorHits.Clear();
        BuildHits.Clear();
        CountChasingPrev = CountChasing;
        CountNear = CountMid = CountFar = CountChasing = 0; Resting = 0;
        _pDeck = _w.Bridges.Count > 0 && p.Valid ? _w.DeckAt(p.Pos.X, p.Pos.Z) : null;
        BuildHash(p.Pos);
        FlowSteered = 0;
        if (_obsVersion != _w.Obstacles.Version) { _obsVersion = _w.Obstacles.Version; Flow.MarkDirty(); }
        if (UseFlow && p.Valid && CountChasingPrev > 0) Flow.Update(p.Pos.X, p.Pos.Z, dt);
        for (int i = 0; i < Capacity; i++)
        {
            if (State[i] == ZState.Free) continue;
            float dx = p.Pos.X - X[i], dz = p.Pos.Z - Z[i];
            float d2 = dx * dx + dz * dz;
            byte lod = d2 < NearDist * NearDist ? (byte)0 : d2 < MidDist * MidDist ? (byte)1 : (byte)2;
            Lod[i] = lod;
            if (Rest[i] == 1) { Moving[i] = 0; Resting++; continue; }   // Hordennacht: abgeschaltet (10g)
            if (lod == 0) CountNear++; else if (lod == 1) CountMid++; else CountFar++;
            if (State[i] == ZState.Chase) CountChasing++;
            int every = lod == 0 ? 1 : lod == 1 ? 4 : 16;
            if ((_tick + i) % every != 0) continue;
            Step(i, dt * every, lod, p, MathF.Sqrt(d2), rnd);
            // Schutzgebiet: an den Rand zurückschieben
            foreach (var (c, r) in SafeZones)
            {
                float ex = X[i] - c.X, ez = Z[i] - c.Y, e2 = ex * ex + ez * ez;
                if (e2 >= r * r || BunkerId[i] >= 0) continue;
                float e = MathF.Sqrt(MathF.Max(e2, 1e-4f));
                X[i] = c.X + ex / e * r; Z[i] = c.Y + ez / e * r;
                if (State[i] == ZState.Chase && InSafeZone(p.Pos.X, p.Pos.Z)) { State[i] = ZState.Idle; Timer[i] = 6f; }
            }
        }
        // im Schutzgebiet keine Treffer
        if (SafeZones.Count > 0 && Attacks.Count > 0 && InSafeZone(p.Pos.X, p.Pos.Z)) Attacks.Clear();
    }

    private void Step(int i, float dt, byte lod, PlayerSense p, float dist, Random rnd)
    {
        if (AttackCd[i] > 0) AttackCd[i] -= dt;
        Timer[i] -= dt;
        { ref readonly var sv = ref ZombieSpecies.StatOf(Species[i], Variant[i]); if (sv.Regen > 0f && Hp[i] > 0f && Hp[i] < HpMax[i] * sv.RegenTo) Hp[i] = MathF.Min(HpMax[i] * sv.RegenTo, Hp[i] + sv.Regen * dt); }   // Radiated-Linie regeneriert (Vorbild 2,5 LP/s bis 80 %)
        // Trefferreaktion (10f): Stolpern, Liegen und Aufstehen binden die Figur
        if (ReactStep(i, dt, lod))
        {
            if (BunkerId[i] >= 0) return;
            if (House[i] >= 0) { ClampInHouse(_w.Houses[House[i]], ref X[i], ref Z[i]); return; }
            if (lod < 2) _w.Obstacles.PushOut(ref X[i], ref Z[i], 0.35f, Y[i], out _);
            Y[i] = GroundY(i, Y[i]);
            return;
        }
        if (BunkerId[i] >= 0) { BunkerStep(i, dt, lod, p, dist, rnd); return; }

        // Blutmond: kennt immer die Position des Spielers
        bool blood = BloodMark[i] != 0 && p.Valid && Sleep[i] == 0;
        if (blood)
        {
            State[i] = ZState.Chase; TX[i] = p.Pos.X; TZ[i] = p.Pos.Z; Timer[i] = MathF.Max(Timer[i], 6f);
            // vereinfachte KI: jeden zweiten Takt nur zum gemerkten Ziel weiterlaufen
            if (BloodSimple && lod == 0 && dist > BloodThinkNear && House[i] < 0 && _stairT[i] < 0 && _gs[i] >= 0 && ((_tick + i) & 1) != 0)
            {
                BloodFast(i, dt);
                return;
            }
        }
        // Wahrnehmung: Geräusch, Sicht, letzte bekannte Position (Kapitel 10); Hordenzombies brauchen sie nicht
        if (!blood && p.Valid && lod < 2 && MathF.Abs(p.Pos.Y - Y[i]) < 12f)
        {
            bool same = p.House == House[i];
            if (Sleep[i] != 0)
            {
                // Schläfer: nur halbe Hörweite, sehen nichts; ganz nah oder laut -> wach
                if (dist < p.NoiseRadius * 0.5f || (same && dist < 3.5f)) { Sleep[i] = 0; Woken++; Timer[i] = 0; }
                else { Moving[i] = 0; Anim[i] += dt * 0.15f; return; }
            }
            float sm = SenseMul(i, p.SightRadius);
            bool heard = dist < p.NoiseRadius * sm;
            bool seen = !p.Sheltered && same && dist < (p.House >= 0 ? 14f : p.SightRadius) * sm && Facing(i, p.Pos, 0.2f) && (p.House < 0 || MathF.Abs(p.Pos.Y - Y[i]) < 2.2f);
            if (heard || seen || (same && dist < 2.2f))
            {
                if (State[i] != ZState.Chase) Timer[i] = 0;
                State[i] = ZState.Chase;
                TX[i] = p.Pos.X; TZ[i] = p.Pos.Z;
                Timer[i] = MathF.Max(Timer[i], seen ? 14f : 9f);
            }
        }

        if (Sleep[i] != 0) { Moving[i] = 0; return; }
        float speed = 0f;
        switch (State[i])
        {
            case ZState.Idle:
                if (Timer[i] <= 0)
                {
                    State[i] = ZState.Wander;
                    float a = (float)(rnd.NextDouble() * Math.Tau), r = 4f + (float)rnd.NextDouble() * 22f;
                    TX[i] = HomeX[i] + MathF.Cos(a) * r; TZ[i] = HomeZ[i] + MathF.Sin(a) * r;
                    Timer[i] = 25f;
                }
                break;
            case ZState.Wander:
                speed = Speed[i] * 0.55f;
                if (Timer[i] <= 0 || Arrived(i, 1.2f)) { State[i] = ZState.Idle; Timer[i] = 4f + (float)rnd.NextDouble() * 14f; }
                break;
            case ZState.Investigate:
                speed = Speed[i] * 1.1f;
                if (Timer[i] <= 0 || Arrived(i, 1.5f)) { State[i] = HordeId[i] >= 0 ? ZState.Horde : ZState.Idle; Timer[i] = 6f; HomeX[i] = X[i]; HomeZ[i] = Z[i]; }
                break;
            case ZState.Chase:
                speed = Speed[i] * (p.SightRadius < 25f || ZombieSpecies.StatOf(Species[i], Variant[i]).DayLikeNight ? 3.6f * GameRules.ZombieSpeedNight : 3.0f * GameRules.ZombieSpeedDay) * (BloodMark[i] == 1 ? GameRules.ZombieSpeedBloodMoon : 1f); // nachts schneller; R-E1 einstellbar, Blutmond-Faktor für Hordenzombies
                if (Timer[i] <= 0)
                {
                    // Spur verloren: Horde-Mitglieder kehren zum Zug zurück
                    if (HordeId[i] >= 0) State[i] = ZState.Horde;
                    else { State[i] = ZState.Idle; HomeX[i] = X[i]; HomeZ[i] = Z[i]; Timer[i] = 5f; }
                }
                else if (p.Valid && !p.Sheltered && p.House == House[i] && lod == 0 && dist < 1.35f && MathF.Abs(p.Pos.Y - Y[i]) < 1.8f)
                {
                    speed = 0;
                    if (AttackCd[i] <= 0 && React[i] == ReactKind.None)   // Treffer unterbricht den Angriff (Code-QS P2)
                    {
                        // einhändig (Arm ab): schwächer und langsamer (10f Folgen für das Verhalten)
                        bool one = (Maimed[i] & MaimOneArm) != 0;
                        AttackCd[i] = (one ? OneArmCooldown : 1.25f) * ZombieSpecies.StatOf(Species[i], Variant[i]).AttackPause;
                        Attacks.Add(new Attack(i, (7f + (float)rnd.NextDouble() * 4f) * (one ? OneArmDamage : 1f) * ZombieSpecies.StatOf(Species[i], Variant[i]).Damage));
                    }
                }
                break;
            case ZState.Horde:
            {
                var h = _hordes.Get(HordeId[i]);
                if (h == null) { HordeId[i] = -1; State[i] = ZState.Idle; break; }
                RouteS[i] += h.Speed * Speed[i] * dt;
                if (RouteS[i] > h.Length + 60f) { _hordes.ReportExit(HordeId[i]); Remove(i); return; }
                var target = h.PointAt(RouteS[i], Lat[i]);
                TX[i] = target.X; TZ[i] = target.Y;
                if (lod == 2)
                {
                    // Fernsimulation: entlang der Route fortschreiben
                    X[i] = target.X; Z[i] = target.Y; Y[i] = GroundY(i, Y[i]);
                    Moving[i] = 1f;
                    return;
                }
                float off = MathF.Sqrt((TX[i] - X[i]) * (TX[i] - X[i]) + (TZ[i] - Z[i]) * (TZ[i] - Z[i]));
                speed = h.Speed * Speed[i] * (off > 4f ? 1.8f : 1f);
                break;
            }
        }

        // Gliedverlust und Trefferreaktion bremsen: ohne Bein kriechen, beim Zurückschnellen kurz zögern
        if ((Maimed[i] & MaimCrawl) != 0) speed = MathF.Min(speed, CrawlSpeed);
        if (React[i] == ReactKind.Flinch) speed *= 0.45f;
        // Häuser: über Tür oder Fenster hinein und hinaus (Kapitel 10)
        float gx = TX[i], gz = TZ[i];
        bool stairMove = false;
        if (speed > 0 && State[i] != ZState.Horde)
        {
            int want = State[i] == ZState.Chase && p.Valid && p.Bunker < 0 ? p.House : _w.HouseAt(TX[i], _w.Height(TX[i], TZ[i]) + 0.5f, TZ[i]);
            // Obergeschoss (M2-20b): erst über die Treppe ins richtige Geschoss, hinaus nur aus dem Erdgeschoss
            int wantStorey = 0;
            if (House[i] >= 0 && want == House[i])
            {
                var hb0 = _w.Houses[House[i]];
                wantStorey = State[i] == ZState.Chase && p.Valid && p.House == House[i] ? (p.Pos.Y > hb0.GroundY + 1.5f ? 1 : 0) : Storey[i];
            }
            if (House[i] >= 0 && _w.Houses[House[i]].Stair != null && (_stairT[i] >= 0 || wantStorey != Storey[i]))
            {
                stairMove = StairGoal(_w.Houses[House[i]], i, wantStorey, speed, dt, ref gx, ref gz);
            }
            else if (want != House[i] && !RouteHouse(i, want, ref gx, ref gz, dt)) speed = 0;
            else if (want == House[i]) _climb[i] = 0;
        }
        if (stairMove) { Moving[i] = speed; Anim[i] += dt * (0.5f + speed * 2.4f); return; }
        // Brücken: wer unten steht, läuft über die Auffahrt hinauf, wer oben steht, über die Auffahrt hinunter
        if (speed > 0 && House[i] < 0 && State[i] == ZState.Chase && p.Valid && p.Bunker < 0 && _w.Bridges.Count > 0)
        {
            var pb = _pDeck;   // einmal je Takt (P2 8.12.)
            bool playerUp = pb != null && p.Pos.Y > pb.DeckY - 1.2f;
            var me = new Vector2(X[i], Z[i]);
            if (playerUp) _deckLeg[i] = 0;
            if (playerUp && OnDeck[i] == 0)
            {
                var e = WorldGen.BridgeEnd(pb, me);
                if (MathF.Abs(_w.Height(X[i], Z[i]) - pb.DeckY) > 1.5f || me.DistanceTo(e) > 6f) { gx = e.X; gz = e.Y; }
            }
            else if (!playerUp && OnDeck[i] == 1)
            {
                var ob = _w.DeckAt(X[i], Z[i], 0.5f);
                if (ob != null && MathF.Abs(p.Pos.Y - ob.DeckY) > 1.5f) { var e = WorldGen.BridgeEnd(ob, me, 9f); gx = e.X; gz = e.Y; }
            }
            else if (!playerUp && _deckLeg[i] == 0 && Y[i] > p.Pos.Y + 1.5f && _w.DeckAt(X[i], Z[i], 16f) is { } nb)
            {
                // auf dem Damm neben der Platte: seitlich die Böschung hinab, nicht wieder auf die Brücke
                var end = WorldGen.BridgeEnd(nb, me, 9f);
                var ed = WorldGen.BridgeEndDir(nb, end);
                var perp = new Vector2(-ed.Y, ed.X);
                float side = MathF.Sign((p.Pos.X - end.X) * perp.X + (p.Pos.Z - end.Y) * perp.Y);
                if (side == 0) side = 1;
                var e = end + perp * side * (nb.Width / 2 + 10f);
                if (me.DistanceTo(e) > 2f) { gx = e.X; gz = e.Y; } else _deckLeg[i] = 1;
            }
        }
        // Flussfeld (Kap. 10/10c): Verfolger draußen folgen dem gemeinsamen Feld um Hindernisse herum; Bauten schlagen sie ein
        if (speed > 0 && UseFlow && Flow.Valid && State[i] == ZState.Chase && p.Valid && p.House < 0 && p.Bunker < 0 && House[i] < 0 && lod < 2
            && OnDeck[i] == 0 && gx == TX[i] && gz == TZ[i] && dist > 2.5f && MathF.Abs(p.Pos.Y - Y[i]) < 4f
            && Flow.TryDir(X[i], Z[i], out float fdx, out float fdz))
        {
            gx = X[i] + fdx * 4f; gz = Z[i] + fdz * 4f; FlowSteered++;
        }
        // Wasser bremst (Gewässer, Kapitel 10b/11b): ab knietief langsamer, im tiefen Wasser stark
        if (speed > 0 && lod < 2 && House[i] < 0 && _w.HasWater)
        {
            // Wassertiefe nur jeden vierten Takt je Figur neu (P2 8.12.: im Pulk teuer, ändert sich kaum)
            if (((_tick + i) & 3) == 0 || _wd[i] < 0) _wd[i] = _w.WaterDepth(X[i], Z[i]);
            float wd = _wd[i];
            if (wd > 0.3f) speed *= MathF.Max(0.3f, 1f - (wd - 0.3f) * 0.6f);
        }
        if (speed > 0 && House[i] >= 0) RoomGoal(_w.Houses[House[i]], i, ref gx, ref gz);
        _gx[i] = gx; _gz[i] = gz; _gs[i] = speed;
        if (speed > 0)
        {
            float dx = gx - X[i], dz = gz - Z[i];
            float d = MathF.Sqrt(dx * dx + dz * dz);
            if (d > 0.05f)
            {
                float step = MathF.Min(d, speed * dt);
                X[i] += dx / d * step; Z[i] += dz / d * step;
                float want = MathF.Atan2(dx, dz);
                Heading[i] = LerpAngle(Heading[i], want, MathF.Min(1f, dt * 6f));
            }
            Moving[i] = speed;
        }
        else Moving[i] = 0;

        if (lod == 0) Separate(i);
        if (House[i] >= 0)
        {
            var hb = _w.Houses[House[i]];
            ClampInHouse(hb, ref X[i], ref Z[i]);
            if (hb.Stair != null) AvoidStair(hb, Storey[i], ref X[i], ref Z[i]);
            Y[i] = hb.GroundY + Storey[i] * Building.StoreyH;
        }
        else
        {
            if (lod < 2 && _w.Obstacles.PushOut(ref X[i], ref Z[i], 0.35f, Y[i], out int box) && State[i] == ZState.Chase && dist > 1.2f
                && IsBuildBox != null && IsBuildBox(box) && AttackCd[i] <= 0)
            {
                // eigene Bauten im Weg: einschlagen (Kapitel 04/10)
                AttackCd[i] = BlockHitSec;
                BuildHits.Add((box, i, BlockDamage * ZombieSpecies.StatOf(Species[i], Variant[i]).Block * BlockFactor(i)));
            }
            Y[i] = GroundY(i, Y[i]);
        }
        Anim[i] += dt * (0.5f + Moving[i] * 2.4f);
    }

    /// <summary>
    /// Weg in ein Haus hinein oder heraus: zur nächsten Öffnung, Tür (offen/zerstört) sofort, geschlossene Tür einschlagen,
    /// Fenster in 1,8 s durchsteigen. Setzt das Zwischenziel; false = steht (Schlagen oder Klettern).
    /// </summary>
    private bool RouteHouse(int i, int want, ref float gx, ref float gz, float dt)
    {
        int h = House[i] >= 0 ? House[i] : want;
        var b = _w.Houses[h];
        bool leaving = House[i] >= 0;
        var me = new Vector2(X[i], Z[i]);
        // nächstgelegene Öffnung; eine offene Tür zählt wie 4 m näher
        int best = -1; float bd = float.MaxValue;
        for (int k = 0; k < b.Openings.Count; k++)
        {
            var o = b.Openings[k];
            float d = me.DistanceTo(leaving ? o.Inside : o.Outside) + (o.Door && (DoorPassable?.Invoke(h) ?? true) ? -4f : 0f);
            if (d < bd) { bd = d; best = k; }
        }
        if (best < 0) return true;   // keine Öffnung: draußen bleiben, wie bisher
        var op = b.Openings[best];
        var from = leaving ? op.Inside : op.Outside;
        var to = leaving ? op.Outside : op.Inside;
        if (me.DistanceTo(from) > 0.45f) { gx = from.X; gz = from.Y; _climb[i] = 0; return true; }
        if (op.Door)
        {
            if (DoorPassable?.Invoke(h) ?? true) { Pass(i, to, leaving ? -1 : h); return true; }
            if (AttackCd[i] <= 0) { AttackCd[i] = BlockHitSec; DoorHits.Add(new DoorHit(h, i, BlockDamage * ZombieSpecies.StatOf(Species[i], Variant[i]).Block * BlockFactor(i))); }
            Heading[i] = MathF.Atan2(-op.Out.X * (leaving ? -1 : 1), -op.Out.Y * (leaving ? -1 : 1));
            return false;
        }
        _climb[i] += dt;
        if (_climb[i] >= 1.8f) { Pass(i, to, leaving ? -1 : h); Climbs++; return true; }
        return false;
    }

    /// <summary>Zwischenziel durch die Innenräume: liegt das Ziel in einem anderen Raum, zuerst zum Durchgang, dann hindurch.</summary>
    private void RoomGoal(Building b, int i, ref float gx, ref float gz)
    {
        if (b.Cuts.Length == 0) return;
        var me = new Vector2(X[i], Z[i]);
        int mr = b.RoomOf(me), tr = b.RoomOf(new Vector2(gx, gz));
        if (mr == tr) return;
        int k = tr > mr ? mr : mr - 1;            // Trennwand zwischen mr und dem nächsten Raum Richtung Ziel
        float dir = tr > mr ? 1f : -1f;
        float cut = b.Cuts[k], lat = b.InnerDoor[k];
        float myA = b.CutX ? me.X : me.Y, myL = b.CutX ? me.Y : me.X;
        bool aligned = MathF.Abs(myL - lat) < 0.25f;
        bool near = MathF.Abs(myA - cut) < 1.0f;
        float a = aligned && near ? cut + dir * 0.8f : cut - dir * 0.7f;
        if (b.CutX) { gx = a; gz = lat; } else { gx = lat; gz = a; }
    }

    /// <summary>Hält eine Figur im Haus: im eigenen Raum, im Durchgang auch zwischen zwei Räumen.</summary>
    public static void ClampInHouse(Building b, ref float x, ref float z, float r = 0.35f)
    {
        var ir = b.Interior.Grow(-r);
        x = Math.Clamp(x, ir.Position.X, ir.End.X); z = Math.Clamp(z, ir.Position.Y, ir.End.Y);
        // Möbel: aus der Grundfläche schieben (stehen an Wänden, Wege bleiben frei)
        foreach (var f in b.Furniture)
        {
            var q = f.Rect;
            float px = Math.Clamp(x, q.Position.X, q.End.X), pz = Math.Clamp(z, q.Position.Y, q.End.Y);
            float dx = x - px, dz = z - pz, d2 = dx * dx + dz * dz;
            if (d2 >= r * r) continue;
            if (d2 > 1e-6f) { float d = MathF.Sqrt(d2); x += dx / d * (r - d); z += dz / d * (r - d); }
            else
            {
                float l0 = x - q.Position.X, l1 = q.End.X - x, l2 = z - q.Position.Y, l3 = q.End.Y - z, m = MathF.Min(MathF.Min(l0, l1), MathF.Min(l2, l3));
                if (m == l0) x = q.Position.X - r; else if (m == l1) x = q.End.X + r; else if (m == l2) z = q.Position.Y - r; else z = q.End.Y + r;
            }
        }
        if (b.Cuts.Length == 0) return;
        var p = new Vector2(x, z);
        float a = b.CutX ? x : z, l = b.CutX ? z : x;
        for (int k = 0; k < b.Cuts.Length; k++)
        {
            float half = Building.InnerWall / 2 + r;
            if (MathF.Abs(a - b.Cuts[k]) >= half) continue;
            // in der Wandzone: im Durchgang seitlich begrenzen, sonst auf die eigene Seite schieben
            float dl = Building.InnerDoorW / 2 - r;
            if (MathF.Abs(l - b.InnerDoor[k]) <= dl + 0.05f) l = Math.Clamp(l, b.InnerDoor[k] - dl, b.InnerDoor[k] + dl);
            else a = a < b.Cuts[k] ? b.Cuts[k] - half : b.Cuts[k] + half;
        }
        if (b.CutX) { x = a; z = l; } else { x = l; z = a; }
    }

    /// <summary>
    /// Weg über die Treppe: zum Antritt (unten) bzw. Austritt (oben) gehen, dann den Lauf entlang steigen.
    /// true = die Figur steht auf der Treppe (Lage und Höhe sind gesetzt).
    /// </summary>
    private bool StairGoal(Building b, int i, int wantStorey, float speed, float dt, ref float gx, ref float gz)
    {
        var sr = b.Stair;
        if (_stairT[i] < 0)
        {
            var entry = Storey[i] == 0 ? sr.Foot : sr.Exit;
            var me = new Vector2(X[i], Z[i]);
            if (me.DistanceTo(entry) > 0.45f)
            {
                gx = entry.X; gz = entry.Y;
                if (Storey[i] == 0) RoomGoal(b, i, ref gx, ref gz);
                return false;
            }
            _stairT[i] = Storey[i] == 0 ? 0f : 1f;
        }
        float target = wantStorey >= 1 ? 1f : 0f;
        float stepT = speed * 0.6f * dt / MathF.Max(1f, sr.Run + 1.2f);
        float t = _stairT[i];
        t = target > t ? MathF.Min(target, t + stepT) : MathF.Max(target, t - stepT);
        // Antritt und Austritt gehören zum Weg (0,6 m vor und nach dem Lauf)
        float total = sr.Run + 1.2f, s = t * total;
        Vector2 pos = s < 0.6f ? sr.Foot.Lerp(sr.Low, s / 0.6f) : s > total - 0.6f ? sr.High.Lerp(sr.Exit, (s - (total - 0.6f)) / 0.6f) : sr.Low.Lerp(sr.High, (s - 0.6f) / sr.Run);
        float yRel = s < 0.6f ? 0f : s > total - 0.6f ? Building.StoreyH : (s - 0.6f) / sr.Run * Building.StoreyH;
        X[i] = pos.X; Z[i] = pos.Y; Y[i] = b.GroundY + yRel;
        Heading[i] = LerpAngle(Heading[i], MathF.Atan2(sr.Dir.X * (target > _stairT[i] ? 1 : -1), sr.Dir.Y * (target > _stairT[i] ? 1 : -1)), MathF.Min(1f, dt * 6f));
        _stairT[i] = t;
        if (t >= 1f) { Storey[i] = 1; _stairT[i] = -1; }
        else if (t <= 0f) { Storey[i] = 0; _stairT[i] = -1; }
        return true;
    }

    /// <summary>Unten: nicht unter/in den Lauf laufen; oben: nicht ins Treppenloch.</summary>
    public static void AvoidStair(Building b, int storey, ref float x, ref float z, float r = 0.35f)
    {
        var q = b.Stair.Rect.Grow(r);
        if (!q.HasPoint(new Vector2(x, z))) return;
        float dl = x - q.Position.X, dr = q.End.X - x, du = z - q.Position.Y, dd = q.End.Y - z;
        float m = MathF.Min(MathF.Min(dl, dr), MathF.Min(du, dd));
        if (m == dl) x = q.Position.X; else if (m == dr) x = q.End.X; else if (m == du) z = q.Position.Y; else z = q.End.Y;
    }

    private void Pass(int i, Vector2 to, int house)
    {
        X[i] = to.X; Z[i] = to.Y; House[i] = (short)house; _climb[i] = 0; Storey[i] = 0; _stairT[i] = -1;
        if (house < 0) Y[i] = _w.Height(to.X, to.Y);
    }

    /// <summary>Bewegung innerhalb einer Anlage: Räume und Türen statt Gelände, Wahrnehmung nur in derselben Anlage.</summary>
    /// <summary>Standhöhe draußen: Brückenplatte, wenn man von der Auffahrt kommt (vorher schon oben), sonst Gelände.</summary>
    private float GroundY(int i, float prevY)
    {
        float h = _w.Height(X[i], Z[i]);
        if (_w.Bridges.Count == 0) { OnDeck[i] = 0; return h; }
        var br = _w.DeckAt(X[i], Z[i]);
        if (br != null && (OnDeck[i] == 1 || (_deckLeg[i] == 0 && prevY > br.DeckY - 1.2f && WorldGen.NearBridgeEnd(br, new Vector2(X[i], Z[i]))))) { OnDeck[i] = 1; _deckLeg[i] = 0; return br.DeckY; }
        OnDeck[i] = 0;
        return h;
    }

    private void BunkerStep(int i, float dt, byte lod, PlayerSense p, float dist, Random rnd)
    {
        var b = _w.Bunkers[BunkerId[i]];
        Y[i] = b.FloorY;
        if (lod == 2) { Moving[i] = 0; return; }
        bool same = p.Valid && p.Bunker == b.Id;
        int strict = b.RoomAt(X[i], Z[i], 0.3f);
        if (strict >= 0) _bRoom[i] = (short)strict;
        int myRoom = _bRoom[i] >= 0 ? _bRoom[i] : b.RoomAt(X[i], Z[i]);
        if (same)
        {
            int pr = b.RoomAt(p.Pos.X, p.Pos.Z, 0.3f);
            if (pr < 0) pr = b.RoomAt(p.Pos.X, p.Pos.Z);
            bool heard = dist < p.NoiseRadius * SenseMul(i, 100f) * 0.9f + 2f;
            bool seen = (pr == myRoom || dist < 5f) && dist < 18f && Facing(i, p.Pos, 0.1f);
            if (heard || seen || dist < 2.2f)
            {
                State[i] = ZState.Chase;
                Timer[i] = MathF.Max(Timer[i], 12f);
            }
        }
        if (State[i] is ZState.Investigate or ZState.Horde) State[i] = ZState.Idle;

        float speed = 0;
        switch (State[i])
        {
            case ZState.Idle:
                if (Timer[i] <= 0 && myRoom >= 0)
                {
                    var wr = b.WorldRect(b.Rooms[myRoom]).Grow(-0.7f);
                    TX[i] = wr.Position.X + (float)rnd.NextDouble() * wr.Size.X; TZ[i] = wr.Position.Y + (float)rnd.NextDouble() * wr.Size.Y;
                    State[i] = ZState.Wander; Timer[i] = 15f;
                }
                break;
            case ZState.Wander:
                speed = Speed[i] * 0.45f;
                if (Timer[i] <= 0 || Arrived(i, 0.8f)) { State[i] = ZState.Idle; Timer[i] = 5f + (float)rnd.NextDouble() * 12f; }
                break;
            case ZState.Chase:
            {
                speed = Speed[i] * 2.6f;
                if (!same) { if (Timer[i] <= 0) { State[i] = ZState.Idle; Timer[i] = 5f; } break; }
                int pr = b.RoomAt(p.Pos.X, p.Pos.Z);
                var door = b.NextDoor(myRoom, pr);
                if (door is var (dv, next))
                {
                    // erst vor die Öffnung, dann senkrecht hindurch
                    var me = new Vector2(X[i], Z[i]);
                    var nc = b.WorldRect(b.Rooms[next]).GetCenter();
                    bool wallAlongX = MathF.Abs(MathF.Round((dv.Y - b.OriginZ) / Bunker.CellSize) * Bunker.CellSize - (dv.Y - b.OriginZ)) < 0.01f;
                    var n = wallAlongX ? new Vector2(0, MathF.Sign(nc.Y - dv.Y)) : new Vector2(MathF.Sign(nc.X - dv.X), 0);
                    float across = (me - dv).Dot(n);
                    float along = wallAlongX ? MathF.Abs(me.X - dv.X) : MathF.Abs(me.Y - dv.Y);
                    var t = along < 0.3f || across > -0.2f ? dv + n * 1.2f : dv - n * 0.9f;
                    TX[i] = t.X; TZ[i] = t.Y;
                }
                else { TX[i] = p.Pos.X; TZ[i] = p.Pos.Z; }
                if (lod == 0 && dist < 1.35f && MathF.Abs(p.Pos.Y - Y[i]) < 1.8f)
                {
                    speed = 0;
                    if (AttackCd[i] <= 0 && React[i] == ReactKind.None) { bool one = (Maimed[i] & MaimOneArm) != 0; AttackCd[i] = (one ? OneArmCooldown : 1.25f) * ZombieSpecies.StatOf(Species[i], Variant[i]).AttackPause; Attacks.Add(new Attack(i, (7f + (float)rnd.NextDouble() * 4f) * (one ? OneArmDamage : 1f) * ZombieSpecies.StatOf(Species[i], Variant[i]).Damage)); }
                }
                break;
            }
        }
        if (speed > 0)
        {
            float dx = TX[i] - X[i], dz = TZ[i] - Z[i];
            float d = MathF.Sqrt(dx * dx + dz * dz);
            if (d > 0.05f)
            {
                float step = MathF.Min(d, speed * dt);
                float nx = X[i] + dx / d * step, nz = Z[i] + dz / d * step;
                // an Wänden entlanggleiten
                if (b.Walkable(nx, nz)) { X[i] = nx; Z[i] = nz; }
                else if (b.Walkable(nx, Z[i])) X[i] = nx;
                else if (b.Walkable(X[i], nz)) Z[i] = nz;
                else if (myRoom >= 0)
                {
                    // festgefahren (z. B. in einer Türöffnung): einen Schritt zur Raummitte
                    var rc = b.WorldRect(b.Rooms[myRoom]).GetCenter();
                    float ux = rc.X - X[i], uz = rc.Y - Z[i], ul = MathF.Sqrt(ux * ux + uz * uz);
                    if (ul > 0.01f && b.Walkable(X[i] + ux / ul * step, Z[i] + uz / ul * step, 0.15f)) { X[i] += ux / ul * step; Z[i] += uz / ul * step; }
                }
                Heading[i] = LerpAngle(Heading[i], MathF.Atan2(dx, dz), MathF.Min(1f, dt * 6f));
            }
            Moving[i] = speed;
        }
        else Moving[i] = 0;
        if (lod == 0) Separate(i);
        if (!b.Walkable(X[i], Z[i], 0.2f) && myRoom >= 0)
        {
            var wr = b.WorldRect(b.Rooms[myRoom]).Grow(-0.4f);
            X[i] = Math.Clamp(X[i], wr.Position.X, wr.End.X); Z[i] = Math.Clamp(Z[i], wr.Position.Y, wr.End.Y);
        }
        Anim[i] += dt * (0.5f + Moving[i] * 2.4f);
    }

    private bool Arrived(int i, float r) => (TX[i] - X[i]) * (TX[i] - X[i]) + (TZ[i] - Z[i]) * (TZ[i] - Z[i]) < r * r;

    private bool Facing(int i, Vector3 p, float minDot)
    {
        float dx = p.X - X[i], dz = p.Z - Z[i];
        float l = MathF.Sqrt(dx * dx + dz * dz);
        if (l < 0.01f) return true;
        return (dx * MathF.Sin(Heading[i]) + dz * MathF.Cos(Heading[i])) / l > minDot;
    }

    private static float LerpAngle(float a, float b, float t)
    {
        float d = (b - a) % MathF.Tau;
        if (d > MathF.PI) d -= MathF.Tau; else if (d < -MathF.PI) d += MathF.Tau;
        return a + d * t;
    }

    public float HashCell = 1f;   // Rasterzelle Gedränge (m): 1 m statt 2 m, weniger Kandidaten im Pulk (P2 8.12.)

    /// <summary>Vereinfachter Takt eines Hordenzombies: zum gemerkten Ziel laufen, Abstand halten, Boden folgen.</summary>
    private void BloodFast(int i, float dt)
    {
        BloodFastSteps++;
        float spd = _gs[i];
        if ((Maimed[i] & MaimCrawl) != 0) spd = MathF.Min(spd, CrawlSpeed);
        if (React[i] == ReactKind.Flinch) spd *= 0.45f;
        float dx = _gx[i] - X[i], dz = _gz[i] - Z[i], d = MathF.Sqrt(dx * dx + dz * dz);
        if (spd > 0 && d > 0.05f)
        {
            float step = MathF.Min(d, spd * dt);
            X[i] += dx / d * step; Z[i] += dz / d * step;
            Heading[i] = LerpAngle(Heading[i], MathF.Atan2(dx, dz), MathF.Min(1f, dt * 6f));
            Moving[i] = spd;
        }
        else Moving[i] = 0;
        Separate(i);
        Y[i] = GroundY(i, Y[i]);
        Anim[i] += dt * (0.5f + Moving[i] * 2.4f);
    }

    private void BuildHash(Vector3 center)
    {
        MaxCell = 0;
        float reach = NearDist + 5;
        int rad = (int)MathF.Ceiling(reach / HashCell) + 1, w = 2 * rad + 1;
        if (w != _gW) { _gW = w; _gCount = new int[w * w]; _gStart = new int[w * w + 1]; }   // nur bei anderer Zellgröße (Test)
        _gOx = (int)MathF.Floor(center.X / HashCell) - rad; _gOz = (int)MathF.Floor(center.Z / HashCell) - rad;
        Array.Clear(_gCount);
        float r2 = reach * reach;
        for (int i = 0; i < Capacity; i++)
        {
            _gCell[i] = -1;
            if (State[i] == ZState.Free || Rest[i] == 1) continue;
            float dx = X[i] - center.X, dz = Z[i] - center.Z;
            if (dx * dx + dz * dz > r2) continue;
            int gx = (int)MathF.Floor(X[i] / HashCell) - _gOx, gz = (int)MathF.Floor(Z[i] / HashCell) - _gOz;
            if ((uint)gx >= (uint)w || (uint)gz >= (uint)w) continue;
            int c = gx * w + gz;
            _gCell[i] = c;
            if (++_gCount[c] > MaxCell) MaxCell = _gCount[c];
        }
        // Zählsortierung: Enden aufsummieren, dann rückwärts einsortieren → je Zelle aufsteigende Nummer wie vorher
        int sum = 0;
        for (int c = 0; c < _gCount.Length; c++) { sum += _gCount[c]; _gStart[c] = sum; }
        _gStart[_gCount.Length] = sum;
        for (int i = Capacity - 1; i >= 0; i--)
        {
            int c = _gCell[i];
            if (c >= 0) _gItems[--_gStart[c]] = i;
        }
    }

    /// <summary>Gedränge (P2 Leistungsprüfer 8.12.): höchstens so viele Nachbarn je Figur und Takt prüfen; 0 = alle.
    /// Ohne Grenze wächst die Abstandsprüfung im dichten Pulk am Spieler quadratisch (Spitzen bis 4,7 ms bei 600 Jägern).</summary>
    public int SepCap = 24;
    public float SepPush = 0.75f;  // Anteil der Überlappung, der je Prüfung aufgelöst wird (LP-14: 0,75, Überlappungen 96 statt 169 vor #46; Ober-QS 8.12.)
    private Bridge _pDeck;
    private readonly float[] _wd = new float[Capacity];
    public int MaxCell;             // größte Rasterzelle im letzten Takt (Messung)

    private void Separate(int i)
    {
        int cx = (int)MathF.Floor(X[i] / HashCell) - _gOx, cz = (int)MathF.Floor(Z[i] / HashCell) - _gOz;
        int seen = 0, cap = SepCap > 0 ? SepCap : int.MaxValue, w = _gW;
        // eigene Zelle zuerst, dann die Nachbarzellen; Startplatz wechselt je Figur und Takt, damit die Grenze niemanden dauerhaft übersieht
        int rot = (i + _tick) % 8;
        for (int c = 0; c < 9 && seen < cap; c++)
        {
            int cc = c == 0 ? 4 : (c - 1 + rot) % 8, cell = cc >= 4 && c != 0 ? cc + 1 : cc;
            int gx = cx - 1 + cell / 3, gz = cz - 1 + cell % 3;
            if ((uint)gx >= (uint)w || (uint)gz >= (uint)w) continue;
            int k = gx * w + gz, s0 = _gStart[k], n = _gStart[k + 1] - s0;
            if (n == 0) continue;
            int off = (i * 7 + _tick) % n;
            for (int q = 0; q < n && seen < cap; q++)
            {
                int qq = q + off; if (qq >= n) qq -= n;
                int j = _gItems[s0 + qq];
                if (j == i || BunkerId[j] != BunkerId[i]) continue;
                seen++;
                float dx = X[i] - X[j], dz = Z[i] - Z[j], d2 = dx * dx + dz * dz;
                if (d2 < 0.36f && d2 > 1e-6f)
                {
                    float d = MathF.Sqrt(d2), push = (0.6f - d) * SepPush;
                    X[i] += dx / d * push; Z[i] += dz / d * push;
                }
            }
        }
    }

    /// <summary>Nahkampftreffer im Kegel vor dem Spieler. Gibt die getroffene Figur zurück oder -1.</summary>
    public int HitCone(Vector3 origin, Vector3 forward, float range, float minDot, float damage, float knock)
    {
        int best = -1; float bestD = range;
        var f = new Vector2(forward.X, forward.Z).Normalized();
        for (int i = 0; i < Capacity; i++)
        {
            if (State[i] == ZState.Free || Lod[i] != 0 || Rest[i] == 1) continue;
            float dx = X[i] - origin.X, dz = Z[i] - origin.Z;
            float d = MathF.Sqrt(dx * dx + dz * dz);
            if (d > bestD || d < 0.01f) continue;
            if (MathF.Abs(Y[i] + 1f - origin.Y) > 1.8f) continue;
            if ((dx * f.X + dz * f.Y) / d < minDot) continue;
            best = i; bestD = d;
        }
        if (best >= 0)
        {
            X[best] += f.X * knock; Z[best] += f.Y * knock;
            Damage(best, damage, origin);
        }
        return best;
    }

    /// <summary>Schaden an Figur i (Nahkampf und Schuss): Lebenspunkte abziehen, wecken, auf den Angreifer hetzen, bei Hp ≤ 0 töten.
    /// Liefert true, wenn die Figur dabei gestorben ist.</summary>
    public bool Damage(int i, float damage, Vector3 from)
    {
        if (i < 0 || i >= Capacity || State[i] == ZState.Free) return false;
        Hp[i] -= damage * (1f - ZombieSpecies.StatOf(Species[i], Variant[i]).Armor);   // Rüstung (Soldat 50 %, Utility/Biker 20 %)
        if (Sleep[i] != 0) { Sleep[i] = 0; Woken++; }
        State[i] = ZState.Chase; Timer[i] = 12f; TX[i] = from.X; TZ[i] = from.Z;
        if (Hp[i] > 0) return false;
        Kill(i);
        return true;
    }

    /// <summary>
    /// Waffen-Rolle W2: Strahl gegen Zombie-Körper (stehende Kapsel, Höhe 1,8 m × Größe, Radius 0,3 m × Größe + pad).
    /// Liefert die nächste Figur auf dem Strahl bis range oder -1. skip = schon getroffene Figur dieses Schwungs auslassen.
    /// Bis zu den genauen Trefferkapseln (W3) eine schnelle Näherung, nur für nahe Figuren (Lod 0).
    /// </summary>
    public int HitRay(Vector3 o, Vector3 dir, float range, float pad, out float dist, int skip = -1)
    {
        int best = -1; dist = range;
        var d2 = new Vector2(dir.X, dir.Z); float dl2 = d2.LengthSquared();
        for (int i = 0; i < Capacity; i++)
        {
            if (State[i] == ZState.Free || Lod[i] != 0 || Rest[i] == 1 || i == skip) continue;   // 10g: abgeschaltete Figuren sind nicht treffbar (wie HitCone)
            float sc = Scale[i] <= 0 ? 1f : Scale[i];
            float r = 0.3f * sc + pad;
            float px = X[i] - o.X, pz = Z[i] - o.Z;
            if (px * px + pz * pz > (range + r) * (range + r)) continue;
            // nächster Punkt des Strahls zur senkrechten Achse (in der Ebene)
            float t = dl2 > 1e-6f ? (px * d2.X + pz * d2.Y) / dl2 : 0f;
            t = Math.Clamp(t, 0f, range);
            float cx = o.X + dir.X * t - X[i], cz = o.Z + dir.Z * t - Z[i];
            if (cx * cx + cz * cz > r * r) continue;
            float y = o.Y + dir.Y * t;
            if (y < Y[i] - 0.05f || y > Y[i] + 1.8f * sc + 0.1f) continue;
            // Eintrittsabstand ungefähr: t minus Eindringtiefe
            float tin = MathF.Max(0f, t - MathF.Sqrt(MathF.Max(0f, r * r - cx * cx - cz * cz)) / MathF.Max(0.2f, MathF.Sqrt(dl2)));
            if (tin < dist) { dist = tin; best = i; }
        }
        return best;
    }

    /// <summary>Ein Geräusch lockt Zombies im Umkreis an (Kapitel 10, anlockende Aktivitäten).</summary>
    public void Noise(Vector3 at, float radius)
    {
        float r2 = radius * radius;
        for (int i = 0; i < Capacity; i++)
        {
            if (State[i] is ZState.Free or ZState.Chase || BunkerId[i] >= 0 || Rest[i] == 1) continue;
            float dx = X[i] - at.X, dz = Z[i] - at.Z;
            if (dx * dx + dz * dz > r2) continue;
            if (Sleep[i] != 0) { if (dx * dx + dz * dz > r2 * 0.25f) continue; Sleep[i] = 0; Woken++; }
            State[i] = ZState.Investigate; TX[i] = at.X; TZ[i] = at.Z; Timer[i] = 30f;
        }
    }

    public int CountWithin(Vector2 c, float r)
    {
        int n = 0; float r2 = r * r;
        for (int i = 0; i < Capacity; i++)
        {
            if (State[i] == ZState.Free) continue;
            float dx = X[i] - c.X, dz = Z[i] - c.Y;
            if (dx * dx + dz * dz <= r2) n++;
        }
        return n;
    }
}
