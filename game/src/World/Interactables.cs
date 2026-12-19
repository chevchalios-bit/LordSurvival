using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LordSurvival.World;

public enum IKind : byte { Door, Carpet, Hatch, Shelf, Boards, Grate, Switch, SecDoor, Hint, Note, Board, Cargo, Device, Trader, Vending, Station }

/// <summary>Bewegliches oder lesbares Objekt mit dauerhaftem Zustand (Kapitel 01b: Dauerhaftigkeit).</summary>
public sealed class Interactable
{
    public const int Destroyed = 9;
    public int Id;
    public IKind Kind;
    public int State;
    public float Hp, MaxHp;
    public int Bunker = -1;
    public int Tag = -1;              // Aushang: Siedlung · Auftragsgut: Auftrag
    public string Text;
    public Node3D Pivot;              // dreht/verschiebt sich
    public StaticBody3D Body;
    public Vector3 BasePos; public float BaseYaw;
    public Vector3 OpenOffset; public float OpenYaw;
    public bool HideWhenOpen;
    /// <summary>Zustand ab Werk (offene Haustür in gut erhaltenen POIs). Gespeichert wird nur, was davon abweicht.</summary>
    public int Initial;
    /// <summary>Bild aus einer gemeinsamen MultiMesh statt eigenem Netz (Leistungsprüfer 8.12.: Türblätter je POI ein Draw Call); Inst = Instanznummer.</summary>
    public InstBatch Batch; public int Inst;
    /// <summary>Kollision des Körpers (zwischengespeichert: Umschalten ohne Belegung).</summary>
    public CollisionShape3D Shape;
    /// <summary>Animierter Block (Tor/Tür als GLB mit Clips open/close, Block-Bauer-Regel: Rahmen „…-col“, Blatt „blatt“ mit „blatt-col“): Spieler des Clips, Maße des Modells im Modellraum.</summary>
    public readonly string[] PromptCache = new string[6];
    public AnimationPlayer Anim;
    public Vector3 AnimCenter, AnimSize;
    /// <summary>Stromregel des Tors (S21/S22): Frei = von Hand, NurStrom, StromOderKurbel; Quelle: Extras des Modells (braucht_strom, strom_fallback, kurbel).</summary>
    public LordSurvival.Power.DoorPower.Mode Mode;
    /// <summary>Kurbel: Umdrehungen bis ganz offen, Sekunden je Umdrehung, Fortschritt 0 (zu) .. 1 (offen), läuft gerade, Richtung auf.</summary>
    public float Turns, SecPerTurn, Crank; public bool Cranking, CrankOpening;
}

/// <summary>Gemeinsames Bild gleicher beweglicher Kästen (Türblätter eines POIs): eine MultiMesh unter dem Eltern-Knoten der Drehpunkte.
/// Umschalten setzt nur die Instanz-Transform (kein Knoten, keine Belegung).</summary>
public sealed class InstBatch
{
    public MultiMeshInstance3D Node;
    public readonly List<Interactable> Items = new();
    public bool Sealed;
}

/// <summary>Verwaltet alle beweglichen Objekte einer Welt, Stromzustand der Anlagen und Leiterbereiche.</summary>
public sealed class InteractWorld
{
    public readonly List<Interactable> All = new();
    public readonly HashSet<int> Powered = new();
    public readonly List<(Aabb box, float top, Interactable gate)> Ladders = new();
    public readonly Dictionary<int, List<Light3D>> BunkerLights = new();

    /// <summary>Haltbarkeit nach Vorbild (blocks.xml, Lord 8.12.): Holztür 250 (POI-Holztüren Mwood_regular), Bretter 225 (Barrikade),
    /// Luke 750 (woodHatch), Gitter 2.500 (Mmetal_hard), Regal 200 (Mwood), Sicherheitstür 15.000 (vaultDoor01).</summary>
    public static float HpFor(IKind k) => k switch
    {
        IKind.Door => 250, IKind.Boards => 225, IKind.Hatch => 750, IKind.Grate => 2500, IKind.Shelf => 200, IKind.SecDoor => 15000, _ => 0,
    };
    public static float OldHpFor(IKind k) => k switch
    {
        IKind.Door => 150, IKind.Boards => 60, IKind.Hatch => 300, IKind.Grate => 400, IKind.Shelf => 220, IKind.SecDoor => 2500, _ => 0,
    };

    /// <summary>Kasten mit Kollision; Drehpunkt an <paramref name="pivot"/>, Körper um <paramref name="bodyOffset"/> versetzt.</summary>
    public Interactable Create(Node parent, IKind kind, Vector3 pivot, float yaw, Vector3 bodyOffset, Vector3 size, Material mat, string text = null, int bunker = -1, InstBatch batch = null)
    {
        var it = new Interactable { Id = All.Count, Kind = kind, Text = text, Bunker = bunker, BasePos = pivot, BaseYaw = yaw };
        it.MaxHp = it.Hp = HpFor(kind);
        it.Pivot = new Node3D { Position = pivot, Rotation = new Vector3(0, yaw, 0) };
        it.Body = new StaticBody3D { Position = bodyOffset };
        it.Body.SetMeta("interact", it.Id);
        it.Shape = new CollisionShape3D { Shape = new BoxShape3D { Size = size } };
        it.Body.AddChild(it.Shape);
        if (batch != null) { it.Batch = batch; it.Inst = batch.Items.Count; batch.Items.Add(it); }
        else it.Body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = mat }, VisibilityRangeEnd = 110f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        it.Pivot.AddChild(it.Body);
        parent.AddChild(it.Pivot);
        All.Add(it);
        return it;
    }

    /// <summary>Neue Instanzgruppe gleicher Kästen (Größe, Material) unter <paramref name="parent"/>; nach dem letzten Create mit <see cref="Seal"/> abschließen.</summary>
    public static InstBatch NewBatch(Node parent, Vector3 size, Material mat, float visibilityEnd = 110f)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new BoxMesh { Size = size, Material = mat } };
        var node = new MultiMeshInstance3D { Multimesh = mm, VisibilityRangeEnd = visibilityEnd, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(node);
        return new InstBatch { Node = node };
    }

    /// <summary>Instanzzahl festlegen und alle Bilder setzen (einmal nach dem Bau).</summary>
    public void Seal(InstBatch b)
    {
        if (b.Items.Count == 0) { b.Node.QueueFree(); b.Sealed = true; return; }
        b.Node.Multimesh.InstanceCount = b.Items.Count;
        b.Sealed = true;
        foreach (var it in b.Items) Apply(it);
    }

    private static readonly StringName DisabledName = "disabled";
    /// <summary>Hat dieses Tor Strom? Im Spiel vom Stromnetz gesetzt (PowerWorld folgt in eigenem PR); ohne Netz = kein Strom.</summary>
    public Func<Interactable, bool> HasPower;
    private readonly List<Interactable> _cranking = new();
    private static readonly StringName OpenClip = "open", CloseClip = "close";
    /// <summary>Beim Laden: Zustände ohne Bewegung setzen (Clip springt ans Ende), sonst läuft der Clip.</summary>
    public bool Snap;

    /// <summary>Animiertes Modell (POI-Deko „dm:&lt;id&gt;“ mit Clip „open“, Ruhelage = geschlossen) als bedienbares Objekt: E schaltet, Clip läuft,
    /// Kollision im Blatt bewegt sich mit dem Clip, Zustand wird wie bei jeder Tür gespeichert. null, wenn das Modell keinen Clip „open“ hat.
    /// Master v19 Kap. 01b (Dauerhaftigkeit), Kap. 05 (Türen/Tore); Tor ohne Handkurbel/Strom öffnet von Hand (Strom folgt in eigenem Schritt).</summary>
    public Interactable CreateAnimated(Node3D model, string text = "Tor", IKind kind = IKind.Door)
    {
        AnimationPlayer ap = null;
        foreach (var n in model.FindChildren("*", "AnimationPlayer", true, false)) if (n is AnimationPlayer a && a.HasAnimation(OpenClip)) { ap = a; break; }
        if (ap == null) return null;
        var it = new Interactable { Id = All.Count, Kind = kind, Text = text, BasePos = model.Position, BaseYaw = model.Rotation.Y, Pivot = model, Anim = ap };
        // Maße aus den Netzen (Modellraum, ohne Szenenbaum nötig)
        Aabb box = default; bool first = true;
        foreach (var n in model.FindChildren("*", "MeshInstance3D", true, false))
        {
            var mi = (MeshInstance3D)n; if (mi.Mesh == null || mi.Name.ToString().EndsWith("-col")) continue;   // Kollisionsnetze zählen nicht zum Maß
            var t = Transform3D.Identity; Node c = mi; while (c != null && c != model) { if (c is Node3D n3) t = n3.Transform * t; c = c.GetParent(); }
            var b = t * mi.Mesh.GetAabb(); box = first ? b : box.Merge(b); first = false;
        }
        it.AnimCenter = first ? Vector3.Zero : box.GetCenter(); it.AnimSize = first ? Vector3.One : box.Size;
        bool any = false;
        foreach (var n in model.FindChildren("*", "StaticBody3D", true, false)) { n.SetMeta("interact", it.Id); it.Body ??= (StaticBody3D)n; any = true; }
        if (!any)   // Modell ohne eigene Kollision: Kasten um das geschlossene Modell
        {
            it.Body = new StaticBody3D { Position = it.AnimCenter }; it.Body.SetMeta("interact", it.Id);
            it.Body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = it.AnimSize } });
            model.AddChild(it.Body);
        }
        ReadPowerExtras(model, it);
        All.Add(it);
        ApplyAnim(it, true);
        return it;
    }

    /// <summary>Extras der Block-Bauer-Modelle (Index-Felder braucht_strom, strom_fallback, kurbel.umdrehungen_gesamt) → Stromregel und Kurbeldaten.</summary>
    private static void ReadPowerExtras(Node3D model, Interactable it)
    {
        foreach (var n in model.FindChildren("*", "Node3D", true, false).Prepend(model))
        {
            if (!n.HasMeta("extras") || n.GetMeta("extras").VariantType != Variant.Type.Dictionary) continue;
            var d = n.GetMeta("extras").AsGodotDictionary();
            if (!d.ContainsKey("braucht_strom")) continue;
            bool strom = d["braucht_strom"].AsBool();
            string fb = d.ContainsKey("strom_fallback") ? d["strom_fallback"].AsString() : "nein";
            it.Mode = LordSurvival.Power.DoorPower.FromIndex(strom, fb);
            if (d.ContainsKey("kurbel") && d["kurbel"].VariantType == Variant.Type.Dictionary)
            {
                var k = d["kurbel"].AsGodotDictionary();
                it.Turns = k.ContainsKey("umdrehungen_gesamt") ? k["umdrehungen_gesamt"].AsSingle() : 10f;
                it.SecPerTurn = k.ContainsKey("kurbel_sekunden_pro_umdrehung") ? k["kurbel_sekunden_pro_umdrehung"].AsSingle() : 1.5f;
            }
            return;
        }
    }

    /// <summary>E auf ein animiertes Tor. null = gemacht; sonst Hinweistext für den Spieler. Stromregel: Frei → von Hand; mit Strom → Motor (Clip);
    /// ohne Strom mit Handkurbel → Kurbel starten/anhalten (Fortschritt = Umdrehungen/Gesamt, Clip folgt der Position); sonst gesperrt.</summary>
    public string Bedienen(Interactable it)
    {
        if (it.Anim == null) return null;
        var drive = LordSurvival.Power.DoorPower.Resolve(it.Mode, HasPower?.Invoke(it) ?? false);
        switch (drive)
        {
            case LordSurvival.Power.DoorPower.Drive.Gesperrt: return "Das Tor braucht Strom und lässt sich nicht von Hand bewegen.";
            case LordSurvival.Power.DoorPower.Drive.Kurbel:
                if (it.Cranking) { it.Cranking = false; _cranking.Remove(it); return null; }
                if (it.Anim.IsPlaying()) return null;
                it.CrankOpening = it.Crank < 0.5f ? true : it.Crank > 0.5f ? false : !it.CrankOpening;
                if (it.State == 1 && it.Crank >= 1f) it.CrankOpening = false;
                it.Cranking = true; _cranking.Add(it); it.Anim.Pause(); return null;
            default:
                SetState(it, it.State == 0 ? 1 : 0); it.Crank = it.State; return null;
        }
    }

    /// <summary>Kurbeln je Bild: Fortschritt nach Umdrehungen (DoorPower.Crank), Clip auf die Position setzen; an den Enden Zustand ändern. Ohne Kurbelnde: nichts (0 B).</summary>
    public void Tick(float dt)
    {
        for (int i = _cranking.Count - 1; i >= 0; i--)
        {
            var it = _cranking[i];
            float dphi = (it.CrankOpening ? 1f : -1f) * dt / MathF.Max(0.1f, it.SecPerTurn) * 2f * MathF.PI;
            it.Crank = LordSurvival.Power.DoorPower.Crank(it.Crank, dphi, it.Turns);
            var clip = it.Anim.GetAnimation(OpenClip);
            it.Anim.Play(OpenClip); it.Anim.Seek(it.Crank * clip.Length, true); it.Anim.Pause();
            bool ende = (it.CrankOpening && it.Crank >= 1f) || (!it.CrankOpening && it.Crank <= 0f);
            if (ende) { it.Cranking = false; _cranking.RemoveAt(i); it.State = it.Crank >= 1f ? 1 : 0; }
        }
    }

    /// <summary>Clip zum Zustand: 1 = offen (Clip open), 0 = zu (Clip close, sonst open rückwärts); snap setzt nur die Endpose.</summary>
    private void ApplyAnim(Interactable it, bool snap)
    {
        var ap = it.Anim; bool open = it.State == 1;
        if (snap) it.Crank = open ? 1f : 0f;
        if (snap)
        {
            ap.Play(OpenClip); ap.Seek(open ? ap.GetAnimation(OpenClip).Length : 0.0, true); ap.Pause();
            if (!open && ap.HasAnimation(CloseClip)) { ap.Play(CloseClip); ap.Seek(ap.GetAnimation(CloseClip).Length, true); ap.Pause(); }
            return;
        }
        if (open) ap.Play(OpenClip);
        else if (ap.HasAnimation(CloseClip)) ap.Play(CloseClip);
        else ap.PlayBackwards(OpenClip);
    }

    public void SetState(Interactable it, int state)
    {
        it.State = state;
        Apply(it);
    }

    public void Apply(Interactable it)
    {
        if (it.Anim != null) { ApplyAnim(it, Snap); return; }
        bool gone = it.State == Interactable.Destroyed || (it.State == 1 && it.HideWhenOpen);
        it.Pivot.Visible = !gone;
        if (it.Shape != null && it.Body.GetChildCount() == 1) it.Shape.SetDeferred(DisabledName, gone);   // nur die eigene Kollision: ohne Knotenliste, ohne Belegung
        else foreach (var c in it.Body.GetChildren()) if (c is CollisionShape3D cs) cs.SetDeferred(DisabledName, gone);
        bool open = it.State == 1;
        it.Pivot.Position = it.BasePos + (open ? it.OpenOffset : Vector3.Zero);
        it.Pivot.Rotation = new Vector3(it.Kind == IKind.Hatch && open ? -1.75f : 0, it.BaseYaw + (open ? it.OpenYaw : 0), 0);
        if (it.Batch is { Sealed: true } bt)
            bt.Node.Multimesh.SetInstanceTransform(it.Inst, gone ? new Transform3D(new Basis(Vector3.Zero, Vector3.Zero, Vector3.Zero), it.Pivot.Position) : it.Pivot.Transform * it.Body.Transform);
        if (it.Kind == IKind.Switch && it.State == 1 && it.Bunker >= 0) PowerOn(it.Bunker);
    }

    public void PowerOn(int bunker)
    {
        Powered.Add(bunker);
        if (BunkerLights.TryGetValue(bunker, out var l)) foreach (var x in l) x.Visible = true;
    }

    /// <summary>Leiterschacht an diesem Punkt (für den Einstieg von oben: zur Schachtmitte ziehen), sonst null.</summary>
    public Aabb? LadderBoxAt(Vector3 p)
    {
        foreach (var (box, top, gate) in Ladders)
            if (box.HasPoint(p) && (p.Y < top - 0.6f || gate == null || gate.State != 0)) return box;
        return null;
    }

    public bool OnLadder(Vector3 p)
    {
        // oben nur, wenn der Zugang offen ist (sonst schwebt man über geschlossener Luke)
        foreach (var (box, top, gate) in Ladders)
            if (box.HasPoint(p) && (p.Y < top - 0.6f || gate == null || gate.State != 0)) return true;
        return false;
    }

    /// <summary>Schaden durch Schläge; bei 0 gilt das Objekt als zerstört (Durchgang frei).</summary>
    public bool Damage(Interactable it, float dmg, out float fraction)
    {
        fraction = 1;
        if (it.MaxHp <= 0 || it.State == Interactable.Destroyed) return false;
        if (it.Kind is IKind.Door or IKind.Boards or IKind.Shelf) dmg *= 1.3f;
        it.Hp -= dmg;
        fraction = Math.Clamp(it.Hp / it.MaxHp, 0, 1);
        if (it.Hp <= 0) { SetState(it, Interactable.Destroyed); return true; }
        return false;
    }
}
