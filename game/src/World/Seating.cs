using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Actors;

namespace LordSurvival.World;

/// <summary>Sitzmöbel-Arten (Board M2-28, Master v18 04d/08: „Stühle, Sofas, Sessel usw. sind nutzbar, um sich zu setzen“).</summary>
public enum SeatKind : byte { Stuhl, Sessel, Sofa, Bank, Hocker }

/// <summary>Ein Sitzplatz: Fußpunkt der Spielfigur (Boden vor/auf dem Möbel), Blickrichtung, Art und Sitzhöhe über dem Boden.</summary>
public readonly record struct Seat(Vector3 Foot, float Yaw, SeatKind Kind, float SeatH)
{
    /// <summary>Augenhöhe über dem Fußpunkt im Sitzen (Sitzhöhe + Oberkörper sitzend).</summary>
    public float Eye => SeatH + Seating.TorsoEye;
    /// <summary>Blickrichtung (waagerecht) beim Hinsetzen.</summary>
    public Vector3 Forward => new(-MathF.Sin(Yaw), 0, -MathF.Cos(Yaw));
}

/// <summary>
/// Hinsetzen (Board M2-28): E auf ein Sitzmöbel setzt die Figur auf den nächsten freien Platz, Kamera auf Sitzhöhe, Umsehen bleibt frei.
/// Aufstehen mit einer Bewegungstaste, Springen, Ducken oder erneut E. Sitzplätze entstehen
/// a) aus den Möbeln der Häuser (Building.Furniture, Name Sofa/Sessel/Stuhl/Bank/Hocker) und
/// b) aus frei gesetzten Möbeln (Register, z. B. Fab-Stühle oder Parkbänke).
/// Einhängepunkte für die Animations-Regie (Schritt A3): Sat/Stood und AnimClip(kind).
/// </summary>
public sealed class Seating
{
    /// <summary>Augenhöhe über der Sitzfläche, sitzend (Erwachsener ≈ 0,72–0,80 m).</summary>
    public const float TorsoEye = 0.74f;
    /// <summary>Breite eines Sitzplatzes auf Sofa und Bank.</summary>
    public const float PlaceWidth = 0.66f;

    /// <summary>Möbelnamen, auf die man sich setzen kann.</summary>
    public static readonly Dictionary<string, SeatKind> ByName = new()
    {
        ["Stuhl"] = SeatKind.Stuhl, ["Küchenstuhl"] = SeatKind.Stuhl, ["Bürostuhl"] = SeatKind.Stuhl,
        ["Sessel"] = SeatKind.Sessel, ["Ohrensessel"] = SeatKind.Sessel,
        ["Sofa"] = SeatKind.Sofa, ["Couch"] = SeatKind.Sofa,
        ["Bank"] = SeatKind.Bank, ["Sitzbank"] = SeatKind.Bank, ["Parkbank"] = SeatKind.Bank, ["Eckbank"] = SeatKind.Bank,
        ["Truhenbank"] = SeatKind.Bank, ["Küchenbank"] = SeatKind.Bank,   // „Wandbank“ (fab bank_holz, 0,21 m tief) bewusst nicht: Maßstab M-08, nur Deko
        ["Kanapee"] = SeatKind.Sofa,   // fab_moebel sofa_polster: Stil-Kanapee, 0,62 m tief, 2 Plätze (Maßstab-Wächter)
        ["Hocker"] = SeatKind.Hocker, ["Barhocker"] = SeatKind.Hocker,
    };

    /// <summary>Sitzhöhe über dem Boden je Art (Normmaße: Stuhl 46 cm, Sessel/Sofa 42 cm, Bank 45 cm, Hocker 60 cm).</summary>
    public static float SeatHeight(SeatKind k) => k switch { SeatKind.Stuhl => 0.46f, SeatKind.Sessel => 0.42f, SeatKind.Sofa => 0.42f, SeatKind.Bank => 0.45f, _ => 0.6f };

    /// <summary>Name des Sitz-Clips für die Animations-Regie (A3), z. B. „sitzen_sofa“.</summary>
    public static string AnimClip(SeatKind k) => "sitzen_" + k.ToString().ToLowerInvariant();

    /// <summary>Frei gesetzte Sitzplätze (Fab-Möbel, Parkbänke, eigene Möbel). Index = Kennung.</summary>
    public readonly List<Seat> Extra = new();
    public int Register(Seat s) { Extra.Add(s); return Extra.Count - 1; }

    public bool Seated { get; private set; }
    public Seat Current { get; private set; }
    private Vector3 _before;

    /// <summary>Für Animations-Regie und Spielerkörper: hingesetzt / aufgestanden.</summary>
    public event Action<Seat> Sat, Stood;

    // ------------------------------------------------------------------ reine Geometrie (ohne Szene testbar)

    /// <summary>Sitzplatz auf einem Hausmöbel an der Stelle <paramref name="at"/> (Treffer des Blickstrahls). Front zeigt in den Raum.</summary>
    public static bool SeatOn(Building b, Furniture f, Vector3 at, float floorY, out Seat seat)
    {
        seat = default;
        if (!ByName.TryGetValue(f.Name, out var kind)) return false;
        var r = f.Rect;
        bool alongX = r.Size.X >= r.Size.Y;
        float len = alongX ? r.Size.X : r.Size.Y, depth = alongX ? r.Size.Y : r.Size.X;
        var c = r.GetCenter();
        // Front: weg von der Wand, an der das Möbel steht = Richtung Raummitte
        var room = b.RoomRect(Math.Clamp(b.RoomOf(c), 0, Math.Max(0, b.RoomCount - 1)));
        // Rücken zur näheren Wand des Raums (nicht nur Richtung Raummitte: steht das Möbel nahe der Mitte, kippte das Vorzeichen)
        float lo = alongX ? c.Y - room.Position.Y : c.X - room.Position.X, hi = alongX ? room.End.Y - c.Y : room.End.X - c.X;
        float sgn = lo <= hi ? 1f : -1f;
        // frei im Raum (Blockhäuser): Blick zum Tisch im selben Raum, sonst Rücken zur näheren Wand
        if (MathF.Min(lo, hi) > depth / 2 + 0.3f)
            foreach (var t in b.Furniture)
            {
                if (t.Name != "Tisch" || !room.HasPoint(t.Rect.GetCenter())) continue;
                float dt = alongX ? t.Rect.GetCenter().Y - c.Y : t.Rect.GetCenter().X - c.X;
                if (MathF.Abs(dt) > 0.05f) { sgn = MathF.Sign(dt); break; }
            }
        // Platz entlang der langen Seite: nächster Sitzplatz zum Treffer
        int places = kind is SeatKind.Sofa or SeatKind.Bank ? Math.Max(1, (int)MathF.Floor(len / PlaceWidth)) : 1;
        float a = alongX ? at.X - c.X : at.Z - c.Y;
        float step = len / places;
        int slot = Math.Clamp((int)MathF.Floor((a + len / 2) / step), 0, places - 1);
        float along = -len / 2 + step * (slot + 0.5f);
        // Fußpunkt: etwas vor der Mitte der Sitzfläche (Gesäß auf der Fläche, Füße davor)
        float across = sgn * depth * 0.12f;
        var foot = alongX ? new Vector3(c.X + along, floorY, c.Y + across) : new Vector3(c.X + across, floorY, c.Y + along);
        var fwd = alongX ? new Vector3(0, 0, sgn) : new Vector3(sgn, 0, 0);
        seat = new Seat(foot, MathF.Atan2(-fwd.X, -fwd.Z), kind, SeatHeight(kind));
        return true;
    }

    /// <summary>
    /// Schalter (Bau-QS Runde 2): Sitzen auf den Generator-Möbeln der Häuser. Aus, solange die Hausmöbel Platzhalter-Kästen sind;
    /// an, sobald die Fab-Sitzmöbel (Asset-Thread Gruppe 3) in den Häusern stehen. Frei gesetzte Sitzplätze (Register) gelten immer.
    /// </summary>
    public static bool HouseFurniture = false;

    /// <summary>Sucht das Sitzmöbel unter einem Treffer in den Häusern der Welt.</summary>
    public static bool FindHouseSeat(WorldGen w, Vector3 at, out Seat seat)
    {
        seat = default;
        if (!HouseFurniture) return false;
        var p = new Vector2(at.X, at.Z);
        foreach (var b in w.Houses)
        {
            if (!b.Interior.Grow(0.1f).HasPoint(p)) continue;
            float floor = b.GroundY;
            foreach (var f in b.Furniture)
            {
                if (!f.Rect.Grow(0.08f).HasPoint(p)) continue;
                if (at.Y < floor - 0.1f || at.Y > floor + f.H + 0.3f) continue;
                if (SeatOn(b, f, at, floor, out seat)) return true;
            }
        }
        return false;
    }

    /// <summary>Nächster frei gesetzter Sitzplatz zum Treffer (bis 0,9 m).</summary>
    public bool FindExtra(Vector3 at, out Seat seat)
    {
        seat = default; float best = 0.9f; bool found = false;
        foreach (var s in Extra)
        {
            var top = s.Foot + new Vector3(0, s.SeatH, 0);
            float d = top.DistanceTo(at);
            if (d < best) { best = d; seat = s; found = true; }
        }
        return found;
    }

    // ------------------------------------------------------------------ Einhängepunkte in Main

    /// <summary>
    /// E-Taste (Main.BeginSearch): sitzt die Figur, steht sie auf. Sonst, wenn der Blick (kein Behälter, kein Objekt) ein Sitzmöbel trifft,
    /// setzt sie sich. true = verbraucht.
    /// </summary>
    public bool Use(Player p, WorldGen w, int lookId, Vector3 at)
    {
        if (Seated) { Stand(p); return true; }
        if (lookId != -1 || at == default || p.Frozen || p.Swimming) return false;
        if (!FindExtra(at, out var s) && !FindHouseSeat(w, at, out s)) return false;
        Sit(p, s);
        return true;
    }

    /// <summary>Jedes Bild (Main._Process): Aufstehen bei Bewegung, Springen, Ducken, Tod oder offenem Fenster.</summary>
    public void Update(Player p)
    {
        if (!Seated) return;
        if (p.Surv.Dead || p.Frozen) { Stand(p, true); return; }
        if (Input.MouseMode != Input.MouseModeEnum.Captured) return;
        if (Input.IsActionPressed("vor") || Input.IsActionPressed("zurueck") || Input.IsActionPressed("links") || Input.IsActionPressed("rechts")
            || Input.IsActionJustPressed("springen") || Input.IsActionJustPressed("ducken"))
            Stand(p);
    }

    public void Sit(Player p, Seat s)
    {
        _before = p.GlobalPosition;
        Seated = true; Current = s;
        p.SeatFoot = s.Foot; p.SeatEye = s.Eye;
        p.GlobalPosition = s.Foot; p.Velocity = Vector3.Zero;
        p.SetLook(s.Yaw, -0.08f);
        Sat?.Invoke(s);
    }

    /// <summary>Aufstehen: vor das Möbel treten, wenn dort Platz ist, sonst zurück an den Ausgangspunkt.</summary>
    public void Stand(Player p, bool quiet = false)
    {
        if (!Seated) return;
        var s = Current;
        Seated = false;
        p.SeatFoot = null;
        var front = s.Foot + s.Forward * 0.55f + new Vector3(0, 0.05f, 0);
        p.GlobalPosition = Free(p, front) ? front : _before;
        p.Velocity = Vector3.Zero;
        if (!quiet) Stood?.Invoke(s);
    }

    private static bool Free(Player p, Vector3 foot)
    {
        if (!p.IsInsideTree()) return true;
        var q = new PhysicsShapeQueryParameters3D
        {
            Shape = new CapsuleShape3D { Radius = Player.Radius * 0.95f, Height = Player.StandHeight - 0.1f },
            Transform = new Transform3D(Basis.Identity, foot + new Vector3(0, Player.StandHeight / 2 + 0.05f, 0)),
            Exclude = new Godot.Collections.Array<Rid> { p.GetRid() },
        };
        return p.GetWorld3D().DirectSpaceState.IntersectShape(q, 1).Count == 0;
    }
}
