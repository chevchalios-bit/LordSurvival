using System;
using System.Collections.Generic;

namespace LordSurvival.Power;

/// <summary>Knotenarten des Stromnetzes (Master v19 Kap. 11 „Netz“: Erzeuger, Solar, Batterien, Verbraucher, Leitungen,
/// Schalter, Relais, Zeitsteuerung, Signale).</summary>
public enum PKind : byte { Generator, Solar, Wind, Battery, Consumer, Switch, Relay, Timer, Sensor }

/// <summary>
/// Stromnetz wie Undead Legacy / 7 Days: Geräte hängen mit genau einer Eingangsleitung an einem Elternteil (Baum),
/// Strom fließt von Erzeugern zu den Kindern. Ein geschlossenes Stück Baum (ohne offene Schalter, Zeitschaltungen oder
/// nicht ausgelöste Sensoren dazwischen) ist ein Teilnetz: Alle Erzeuger und Batterien darin bilden einen gemeinsamen Topf
/// (UL: Erzeugung und Verbrauch je Netz, TileEntityULM_Powered.PowerInfo). Reicht der Topf nicht, bekommen Verbraucher nach
/// Priorität Strom (Türen und Schalter zuerst, dann Licht/Sensoren, dann Fallen/Geschütze, dann Stationen); der Rest bleibt aus.
/// Überschuss lädt Batterien. Generatoren verbrauchen Benzin anteilig zur Last.
/// Leistung: alle Felder als Felder fester Größe, 0 B Belegung je Takt; Reihenfolge wird nur bei Leitungsänderungen neu gebaut.
/// </summary>
public sealed class PowerGrid
{
    public const int Capacity = 4096;
    public const int NoParent = -1;

    public int Count { get; private set; }
    public readonly PKind[] Kind = new PKind[Capacity];
    public readonly string[] DefId = new string[Capacity];
    public readonly int[] Parent = new int[Capacity];
    public readonly float[] X = new float[Capacity], Y = new float[Capacity], Z = new float[Capacity];
    /// <summary>Nennleistung (Erzeuger/Batterie-Ausgang) bzw. Bedarf (Verbraucher, Sensor, Zeitschaltung) in W.</summary>
    public readonly float[] Watt = new float[Capacity];
    /// <summary>Spieler-Schalter: Generator an, Lampe an, Falle scharf, Schalter geschlossen.</summary>
    public readonly bool[] On = new bool[Capacity];
    public readonly bool[] Removed = new bool[Capacity];
    public readonly int[] Prio = new int[Capacity];
    // double: kleine Verbräuche je Takt (UL 0,0005/s × Lastanteil) gingen in float bei vollem Tank/Speicher verloren
    public readonly double[] Fuel = new double[Capacity], FuelMax = new double[Capacity]; public readonly float[] FuelRate = new float[Capacity];
    public readonly double[] Charge = new double[Capacity], ChargeMax = new double[Capacity]; public readonly float[] ChargeRate = new float[Capacity];
    public readonly bool[] StormLatch = new bool[Capacity];
    /// <summary>Zeitschaltung: an von Stunde bis Stunde (Spielzeit, darf über Mitternacht gehen).</summary>
    public readonly float[] TimerFrom = new float[Capacity], TimerTo = new float[Capacity];
    /// <summary>Sensor: ausgelöst bis zu dieser Netzzeit (s).</summary>
    public readonly double[] SensorUntil = new double[Capacity];
    public readonly float[] SensorHold = new float[Capacity];

    // Ergebnis je Takt
    public readonly bool[] Powered = new bool[Capacity];
    public readonly float[] Supplied = new float[Capacity];   // gelieferte W (Erzeuger/Batterie), erhaltene W (Verbraucher)
    public readonly int[] Net = new int[Capacity];
    public readonly float[] NetGen = new float[Capacity], NetDemand = new float[Capacity], NetServed = new float[Capacity];
    public int NetCount { get; private set; }

    // intern, vorab belegt
    private readonly int[] _order = new int[Capacity];          // Eltern vor Kindern
    private readonly int[] _consumerOrder = new int[Capacity];  // Verbraucher nach (Priorität, Index)
    private int _consumerCount;
    private readonly float[] _netAvail = new float[Capacity], _netBattAvail = new float[Capacity], _netRemain = new float[Capacity];
    private readonly int[] _childHead = new int[Capacity], _childNext = new int[Capacity], _stack = new int[Capacity];
    private bool _dirty = true;
    public double Time { get; private set; }

    public float MaxWireLength = PowerData.D.Wire.MaxLength;

    public static bool IsSource(PKind k) => k is PKind.Generator or PKind.Solar or PKind.Wind or PKind.Battery;
    public static bool IsGate(PKind k) => k is PKind.Switch or PKind.Timer or PKind.Sensor;
    /// <summary>Verbraucht der Knoten selbst Strom (Sensor und Zeitschaltung brauchen Strom zum Arbeiten).</summary>
    public static bool Draws(PKind k) => k is PKind.Consumer or PKind.Sensor or PKind.Timer;

    // ---------- Aufbau ----------
    private int Alloc(PKind k, string def, float x, float y, float z)
    {
        int i = -1;
        for (int j = 0; j < Count; j++) if (Removed[j]) { i = j; break; }
        if (i < 0) { if (Count >= Capacity) throw new InvalidOperationException("Stromnetz voll"); i = Count++; }
        Kind[i] = k; DefId[i] = def; Parent[i] = NoParent; X[i] = x; Y[i] = y; Z[i] = z; Removed[i] = false;
        Watt[i] = 0; On[i] = true; Prio[i] = 0; Fuel[i] = FuelMax[i] = FuelRate[i] = 0; Charge[i] = ChargeMax[i] = ChargeRate[i] = 0;
        StormLatch[i] = false; TimerFrom[i] = TimerTo[i] = 0; SensorUntil[i] = 0; SensorHold[i] = 0; Powered[i] = false; Supplied[i] = 0;
        _dirty = true;
        return i;
    }

    public int AddSource(string defId, float x, float y, float z)
    {
        var d = PowerData.SourceDef(defId);
        var k = d.Art switch { "generator" => PKind.Generator, "solar" => PKind.Solar, "wind" => PKind.Wind, _ => throw new ArgumentException(d.Art) };
        int i = Alloc(k, defId, x, y, z);
        Watt[i] = d.Watt; FuelMax[i] = d.TankMax; FuelRate[i] = d.FuelPerSecFull;
        On[i] = k != PKind.Generator;   // Generatoren startet der Spieler (UL: Ein/Aus am Gerät)
        return i;
    }

    public int AddBattery(string defId, float x, float y, float z, float charge01 = 0f)
    {
        var d = PowerData.BatteryDef(defId);
        int i = Alloc(PKind.Battery, defId, x, y, z);
        Watt[i] = d.Watt; ChargeMax[i] = d.CapacityWmin; ChargeRate[i] = d.ChargeRate; Charge[i] = d.CapacityWmin * (double)Math.Clamp(charge01, 0f, 1f);
        return i;
    }

    /// <summary>Verbraucher aus der Liste „verbraucher“ (Licht, Tür, Station …) oder ein Bedarf in W mit Art (Fallen/Geschütze).</summary>
    public int AddConsumer(string defId, float x, float y, float z)
    {
        var d = PowerData.ConsumerDef(defId);
        var k = d.Art switch { "schalter" => PKind.Switch, "relais" => PKind.Relay, "zeit" => PKind.Timer, "sensor" => PKind.Sensor, _ => PKind.Consumer };
        int i = Alloc(k, defId, x, y, z);
        Watt[i] = d.Watt; Prio[i] = PowerData.PriorityOf(d.Art);
        if (k == PKind.Sensor) { SensorHold[i] = 1f; }
        return i;
    }

    public int AddLoad(string defId, string art, float watt, float x, float y, float z)
    {
        int i = Alloc(PKind.Consumer, defId, x, y, z);
        Watt[i] = watt; Prio[i] = PowerData.PriorityOf(art);
        return i;
    }

    public void Remove(int i)
    {
        if (i < 0 || i >= Count || Removed[i]) return;
        for (int j = 0; j < Count; j++) if (!Removed[j] && Parent[j] == i) Parent[j] = NoParent;
        Removed[i] = true; Parent[i] = NoParent; Powered[i] = false; Supplied[i] = 0;
        _dirty = true;
    }

    /// <summary>Leitung vom Elternteil zum Kind (wie das Kabelwerkzeug in 7 Days/UL). Abgelehnt: Kind hat schon eine
    /// Eingangsleitung, Kreis, zu lang, oder Elternteil ist ein reiner Verbraucher.</summary>
    public bool Connect(int parent, int child, out string why)
    {
        why = null;
        if (parent == child || parent < 0 || child < 0 || Removed[parent] || Removed[child]) { why = "ungültig"; return false; }
        if (Kind[parent] == PKind.Consumer) { why = "Verbraucher gibt keinen Strom weiter"; return false; }
        if (Parent[child] != NoParent) { why = "hat schon eine Eingangsleitung"; return false; }
        for (int a = parent; a != NoParent; a = Parent[a]) if (a == child) { why = "Kreis"; return false; }
        float dx = X[parent] - X[child], dy = Y[parent] - Y[child], dz = Z[parent] - Z[child];
        if (dx * dx + dy * dy + dz * dz > MaxWireLength * MaxWireLength) { why = $"Leitung länger als {MaxWireLength:0} m"; return false; }
        Parent[child] = parent; _dirty = true;
        return true;
    }

    public void Disconnect(int child) { if (child >= 0 && child < Count) { Parent[child] = NoParent; _dirty = true; } }

    public void AddFuel(int gen, float units) { if (Kind[gen] == PKind.Generator) Fuel[gen] = Math.Min(FuelMax[gen], Fuel[gen] + Math.Max(0, units)); }
    public void SetTimer(int t, float fromHour, float toHour) { TimerFrom[t] = fromHour; TimerTo[t] = toHour; }
    /// <summary>Sensor auslösen (Bewegungsmelder sieht Ziel, Druckplatte belastet, Stolperdraht gerissen). Hält mindestens SensorHold s.</summary>
    public void Trigger(int sensor) { if (Kind[sensor] == PKind.Sensor && Powered[sensor]) SensorUntil[sensor] = Time + SensorHold[sensor]; }

    private void Rebuild()
    {
        for (int i = 0; i < Count; i++) _childHead[i] = -1;
        for (int i = Count - 1; i >= 0; i--)
            if (!Removed[i] && Parent[i] != NoParent) { _childNext[i] = _childHead[Parent[i]]; _childHead[Parent[i]] = i; }
        int n = 0;
        for (int r = 0; r < Count; r++)
        {
            if (Removed[r] || Parent[r] != NoParent) continue;
            int sp = 0; _stack[sp++] = r;
            while (sp > 0)
            {
                int v = _stack[--sp]; _order[n++] = v;
                for (int c = _childHead[v]; c >= 0; c = _childNext[c]) _stack[sp++] = c;
            }
        }
        // Verbraucher nach (Priorität, Index): Einfügesortierung, nur bei Änderungen
        _consumerCount = 0;
        for (int i = 0; i < Count; i++)
        {
            if (Removed[i] || !Draws(Kind[i])) continue;
            int p = _consumerCount++;
            while (p > 0 && (Prio[_consumerOrder[p - 1]] > Prio[i])) { _consumerOrder[p] = _consumerOrder[p - 1]; p--; }
            _consumerOrder[p] = i;
        }
        _dirty = false;
    }

    private bool GateClosed(int i, float hour)
    {
        switch (Kind[i])
        {
            case PKind.Switch: return On[i];
            case PKind.Timer:
                if (!On[i] || !Powered[i]) return false;
                float a = TimerFrom[i], b = TimerTo[i];
                return a <= b ? hour >= a && hour < b : hour >= a || hour < b;
            case PKind.Sensor: return On[i] && Powered[i] && Time < SensorUntil[i];
            default: return true;
        }
    }

    // ---------- Takt ----------
    /// <summary>Ein Netz-Takt. <paramref name="daylight"/> 0..1 (WorldClock.Daylight), <paramref name="cloud"/> 0..1,
    /// <paramref name="wind"/> Windstärke wie im Wetter (UL/Atmo 0..71), <paramref name="hour"/> Spielstunde 0..24.</summary>
    public void Tick(float dt, float daylight, float cloud, float wind, float hour)
    {
        if (_dirty) Rebuild();
        Time += dt;
        int total = 0;
        for (int i = 0; i < Count; i++) if (!Removed[i]) total++;

        // 1. Teilnetze: Kind gehört zum Netz des Elternteils, wenn das Elternteil leitet. Gate-Zustand aus dem letzten Takt
        //    (Sensor/Zeitschaltung brauchen selbst Strom); ein Takt Verzögerung wie im Vorbild.
        NetCount = 0;
        for (int k = 0; k < total; k++)
        {
            int v = _order[k], p = Parent[v];
            if (p == NoParent || !GateClosed(p, hour)) { Net[v] = NetCount; NetGen[NetCount] = NetDemand[NetCount] = NetServed[NetCount] = 0; _netAvail[NetCount] = _netBattAvail[NetCount] = 0; NetCount++; }
            else Net[v] = Net[p];
        }

        // 2. Angebot je Netz
        float solar = PowerData.SolarFactor(daylight, cloud);
        for (int k = 0; k < total; k++)
        {
            int i = _order[k], n = Net[i];
            float w = 0;
            switch (Kind[i])
            {
                case PKind.Generator: w = On[i] && Fuel[i] > 0 ? Watt[i] : 0; break;
                case PKind.Solar: w = On[i] ? Watt[i] * solar : 0; break;
                case PKind.Wind: w = On[i] ? Watt[i] * PowerData.WindFactor(wind, Y[i], ref StormLatch[i]) : 0; break;
                case PKind.Battery:
                    // Ausgang begrenzt durch Nennleistung und Restladung (Wattminuten) in diesem Takt
                    float wb = On[i] ? (float)Math.Min(Watt[i], Charge[i] * 60.0 / Math.Max(dt, 1e-4f)) : 0;
                    _netBattAvail[n] += wb; Supplied[i] = wb; continue;
            }
            Supplied[i] = w; _netAvail[n] += w; NetGen[n] += w;
        }
        for (int n = 0; n < NetCount; n++) _netRemain[n] = _netAvail[n] + _netBattAvail[n];

        // 3. Verteilung nach Priorität
        for (int k = 0; k < _consumerCount; k++)
        {
            int i = _consumerOrder[k], n = Net[i];
            bool want = On[i] || Kind[i] != PKind.Consumer;   // Sensoren/Zeitschaltungen ziehen immer, wenn angeschlossen
            if (!want) { Powered[i] = false; Supplied[i] = 0; continue; }
            NetDemand[n] += Watt[i];
            if (_netRemain[n] + 1e-4f >= Watt[i] && (_netAvail[n] + _netBattAvail[n]) > 0) { _netRemain[n] -= Watt[i]; NetServed[n] += Watt[i]; Powered[i] = true; Supplied[i] = Watt[i]; }
            else { Powered[i] = false; Supplied[i] = 0; }
        }
        // Erzeuger, Relais, Schalter: „unter Strom“, wenn ihr Netz Angebot hat
        for (int k = 0; k < total; k++)
        {
            int i = _order[k];
            if (Draws(Kind[i])) continue;
            int n = Net[i];
            Powered[i] = _netAvail[n] + _netBattAvail[n] > 0;
        }

        // 4. Last auf Generatoren/Solar/Wind zuerst, Rest aus Batterien; Überschuss lädt Batterien
        for (int k = 0; k < total; k++)
        {
            int i = _order[k], n = Net[i];
            float gen = _netAvail[n];
            float genLoad = MathF.Min(NetServed[n], gen);
            if (Kind[i] == PKind.Generator && Supplied[i] > 0)
            {
                float frac = gen > 0 ? genLoad / gen : 0;              // alle Generatoren eines Netzes teilen die Last
                Fuel[i] = Math.Max(0, Fuel[i] - (double)FuelRate[i] * frac * dt);
                Supplied[i] *= frac;
            }
            else if (Kind[i] is PKind.Solar or PKind.Wind) Supplied[i] *= gen > 0 ? genLoad / gen : 0;
            else if (Kind[i] == PKind.Battery)
            {
                float battNeed = NetServed[n] - genLoad;
                float share = _netBattAvail[n] > 0 ? Supplied[i] / _netBattAvail[n] : 0;
                float draw = battNeed * share;
                float surplus = gen - genLoad;
                float charge = 0;
                if (surplus > 0 && Charge[i] < ChargeMax[i])
                {
                    // UL ChargeRate 0,1: Ladeleistung = Anteil der Nennleistung (Annahme, im UL-Code prüfen); Überschuss wird geteilt
                    charge = MathF.Min(surplus, Watt[i] * ChargeRate[i]);
                }
                Charge[i] = Math.Clamp(Charge[i] + (double)(charge - draw) * dt / 60.0, 0, ChargeMax[i]);
                Supplied[i] = draw;
            }
        }
    }

    /// <summary>Lampe leuchtet nur, wenn eingeschaltet und – bei braucht_strom – versorgt (Lord 15.12., Block-Index braucht_strom).</summary>
    public static bool LampLit(bool needsPower, bool switchedOn, bool powered) => switchedOn && (!needsPower || powered);

    // ---------- Speichern ----------
    public sealed class NodeRec
    {
        public byte Kind; public string Def; public int Parent; public float X, Y, Z, Watt; public bool On, Removed;
        public int Prio; public double Fuel, FuelMax, Charge, ChargeMax; public float FuelRate, ChargeRate, TimerFrom, TimerTo, SensorHold; public bool Storm;
    }
    public sealed class State { public int Version = 1; public double Time; public List<NodeRec> Nodes = new(); }

    public State Save()
    {
        var s = new State { Time = Time };
        for (int i = 0; i < Count; i++)
            s.Nodes.Add(new NodeRec
            {
                Kind = (byte)Kind[i], Def = DefId[i], Parent = Parent[i], X = X[i], Y = Y[i], Z = Z[i], Watt = Watt[i], On = On[i], Removed = Removed[i],
                Prio = Prio[i], Fuel = Fuel[i], FuelMax = FuelMax[i], FuelRate = FuelRate[i], Charge = Charge[i], ChargeMax = ChargeMax[i], ChargeRate = ChargeRate[i],
                TimerFrom = TimerFrom[i], TimerTo = TimerTo[i], SensorHold = SensorHold[i], Storm = StormLatch[i],
            });
        return s;
    }

    public static PowerGrid Load(State s)
    {
        var g = new PowerGrid();
        if (s == null) return g;
        g.Time = s.Time;
        foreach (var r in s.Nodes)
        {
            int i = g.Count++;
            g.Kind[i] = (PKind)r.Kind; g.DefId[i] = r.Def; g.Parent[i] = r.Parent; g.X[i] = r.X; g.Y[i] = r.Y; g.Z[i] = r.Z; g.Watt[i] = r.Watt;
            g.On[i] = r.On; g.Removed[i] = r.Removed; g.Prio[i] = r.Prio; g.Fuel[i] = r.Fuel; g.FuelMax[i] = r.FuelMax; g.FuelRate[i] = r.FuelRate;
            g.Charge[i] = r.Charge; g.ChargeMax[i] = r.ChargeMax; g.ChargeRate[i] = r.ChargeRate; g.TimerFrom[i] = r.TimerFrom; g.TimerTo[i] = r.TimerTo;
            g.SensorHold[i] = r.SensorHold; g.StormLatch[i] = r.Storm;
        }
        g._dirty = true;
        return g;
    }
}
