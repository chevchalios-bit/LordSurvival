using System;
using System.Collections.Generic;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.World;

/// <summary>Baut Siedlungen aus den Grundrissen des Generators: begehbare Häuser mit Tür, Fenstern und Satteldach, massive Stadtblöcke, Behälter.</summary>
public static class BuildingFactory
{
    public sealed class ContainerInfo { public int Id; public string Table; public Vector3 Pos; public ulong Seed; }

    private sealed class Batch
    {
        public readonly Dictionary<Material, SurfaceTool> Tools = new();
        public SurfaceTool Get(Material m)
        {
            if (!Tools.TryGetValue(m, out var st)) { st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); Tools[m] = st; }
            return st;
        }
    }

    public static Node3D Build(WorldGen w, Settlement s, List<ContainerInfo> containers)
    {
        var root = new Node3D { Name = "Ort_" + s.Id };
        var body = new StaticBody3D { Name = "Kollision" };
        root.AddChild(body);
        var batch = new Batch();
        var r = new Rng(Rng.Mix(w.SeedHash, (ulong)s.Id + 991));
        foreach (var b in s.Buildings)
        {
            if (b.Kind == BuildingKind.CityBlock) CityBlock(batch, body, b, r);
            else House(batch, body, b, r, s, containers, w);
        }
        foreach (var (mat, st) in batch.Tools)
        {
            var mesh = st.Commit();
            mesh.SurfaceSetMaterial(0, mat);
            root.AddChild(new MeshInstance3D { Mesh = mesh });
        }
        return root;
    }

    private static void Box(Batch batch, StaticBody3D body, Material m, Vector3 c, Vector3 size, bool collide = true)
    {
        Art.AddBox(batch.Get(m), c, size, new Color(1, 1, 1));
        if (collide)
        {
            var cs = new CollisionShape3D { Shape = new BoxShape3D { Size = size } };
            cs.Position = c;
            body.AddChild(cs);
        }
    }

    private static Material WallMat(BuildingKind k, Rng r) => k switch
    {
        BuildingKind.Barn or BuildingKind.Shed or BuildingKind.Hut => Art.Wood,
        BuildingKind.Church => Art.Plaster,
        BuildingKind.FireStation => Art.Brick,
        BuildingKind.Workshop => Art.Concrete,
        _ => r.Chance(0.25) ? Art.Brick : Art.Plaster,
    };

    private static void House(Batch batch, StaticBody3D body, Building b, Rng r, Settlement s, List<ContainerInfo> containers, WorldGen w)
    {
        const float t = 0.3f;              // Wandstärke
        const float doorW = 1.3f, doorH = 2.25f;
        float y0 = b.BaseY;
        float h = b.Height;
        var mat = WallMat(b.Kind, r);
        float sx = b.Size.X, sz = b.Size.Y;
        var c = new Vector3(b.Center.X, 0, b.Center.Y);

        // Fundament und Boden
        Box(batch, body, Art.Concrete, c + new Vector3(0, y0 - 1.2f, 0), new Vector3(sx + 0.4f, 2.6f, sz + 0.4f));

        // Wände: 0=N(-Z) 1=O(+X) 2=S(+Z) 3=W(-X)
        for (int side = 0; side < 4; side++)
        {
            bool alongX = side == 0 || side == 2;
            float len = alongX ? sx : sz;
            Vector3 wallCenter = side switch
            {
                0 => c + new Vector3(0, 0, -sz / 2 + t / 2),
                2 => c + new Vector3(0, 0, sz / 2 - t / 2),
                1 => c + new Vector3(sx / 2 - t / 2, 0, 0),
                _ => c + new Vector3(-sx / 2 + t / 2, 0, 0),
            };
            Vector3 axis = alongX ? Vector3.Right : Vector3.Back;
            Vector3 Size(float l, float hh) => alongX ? new Vector3(l, hh, t) : new Vector3(t, hh, l);
            float wallBase = y0 + 0.1f;
            if (side == b.DoorSide)
            {
                float off = r.Range(-len * 0.2f, len * 0.2f);
                float leftLen = len / 2 + off - doorW / 2, rightLen = len / 2 - off - doorW / 2;
                Box(batch, body, mat, wallCenter + axis * (-len / 2 + leftLen / 2) + Vector3.Up * (wallBase + h / 2), Size(leftLen, h));
                Box(batch, body, mat, wallCenter + axis * (len / 2 - rightLen / 2) + Vector3.Up * (wallBase + h / 2), Size(rightLen, h));
                Box(batch, body, mat, wallCenter + axis * off + Vector3.Up * (wallBase + doorH + (h - doorH) / 2), Size(doorW, h - doorH));
            }
            else
            {
                // Fensteröffnungen (begehbar für Parkour): Brüstung 1,0 m, Öffnung 1,1 m
                int windows = Math.Max(1, (int)(len / 4.2f));
                float winW = 1.1f, sill = 1.0f, winH = 1.1f;
                if (b.Kind is BuildingKind.Barn or BuildingKind.Shed or BuildingKind.Hut) windows = r.Chance(0.5) ? 1 : 0;
                if (windows == 0) { Box(batch, body, mat, wallCenter + Vector3.Up * (wallBase + h / 2), Size(len, h)); continue; }
                float pitch = len / windows;
                for (int k = 0; k < windows; k++)
                {
                    float segStart = -len / 2 + k * pitch;
                    float wc = segStart + pitch / 2;
                    float l1 = pitch / 2 - winW / 2;
                    Box(batch, body, mat, wallCenter + axis * (segStart + l1 / 2) + Vector3.Up * (wallBase + h / 2), Size(l1, h));
                    Box(batch, body, mat, wallCenter + axis * (segStart + pitch - l1 / 2) + Vector3.Up * (wallBase + h / 2), Size(l1, h));
                    Box(batch, body, mat, wallCenter + axis * wc + Vector3.Up * (wallBase + sill / 2), Size(winW, sill));
                    float top = sill + winH;
                    Box(batch, body, mat, wallCenter + axis * wc + Vector3.Up * (wallBase + top + (h - top) / 2), Size(winW, h - top));
                    // zerbrochene Scheiben nur als Rahmenleiste
                    Box(batch, body, Art.Wood, wallCenter + axis * wc + Vector3.Up * (wallBase + sill + 0.03f), Size(winW, 0.06f), false);
                }
            }
        }

        // Decke/Dachboden (begehbare Kante) und Satteldach
        float roofY = y0 + 0.1f + h;
        Box(batch, body, Art.Concrete, c + Vector3.Up * (roofY + 0.1f), new Vector3(sx + 0.2f, 0.2f, sz + 0.2f));
        bool flat = b.Kind is BuildingKind.Workshop or BuildingKind.FireStation or BuildingKind.Shop or BuildingKind.RestStop || (s.Type == SettlementType.Town && r.Chance(0.5));
        if (!flat) GableRoof(batch, body, c + Vector3.Up * (roofY + 0.2f), sx + 0.6f, sz + 0.6f, sx >= sz, b.Kind == BuildingKind.Church ? 4.5f : MathF.Min(sx, sz) * 0.42f);
        else
        {
            // Brüstung auf dem Flachdach
            Box(batch, body, mat, c + new Vector3(0, roofY + 0.45f, -sz / 2 + 0.12f), new Vector3(sx, 0.5f, 0.25f));
            Box(batch, body, mat, c + new Vector3(0, roofY + 0.45f, sz / 2 - 0.12f), new Vector3(sx, 0.5f, 0.25f));
            Box(batch, body, mat, c + new Vector3(-sx / 2 + 0.12f, roofY + 0.45f, 0), new Vector3(0.25f, 0.5f, sz));
            Box(batch, body, mat, c + new Vector3(sx / 2 - 0.12f, roofY + 0.45f, 0), new Vector3(0.25f, 0.5f, sz));
        }

        if (b.Kind == BuildingKind.Church)
        {
            // Turm auf der Seite gegenüber der Tür
            int ts = (b.DoorSide + 2) % 4;
            var tower = c + ts switch { 0 => new Vector3(0, 0, -sz / 2 - 2.2f), 2 => new Vector3(0, 0, sz / 2 + 2.2f), 1 => new Vector3(sx / 2 + 2.2f, 0, 0), _ => new Vector3(-sx / 2 - 2.2f, 0, 0) };
            Box(batch, body, Art.Plaster, tower + Vector3.Up * (y0 + 9f), new Vector3(4.2f, 18f, 4.2f));
            GableRoof(batch, body, tower + Vector3.Up * (y0 + 18f), 4.6f, 4.6f, true, 4f);
        }

        // Kletterhilfen für Parkour (Kapitel 02a): Holzstapel 1,2 m -> Anbau 2,5 m -> Dachkante
        if (b.Enterable && b.Kind is BuildingKind.House or BuildingKind.Farmhouse or BuildingKind.Shop or BuildingKind.Workshop && r.Chance(0.75))
        {
            int side = (b.DoorSide + 1 + r.Int(0, 3)) % 4;
            if (side == b.DoorSide) side = (side + 1) % 4;
            bool alongX = side == 0 || side == 2;
            float sgn = side == 0 || side == 3 ? -1 : 1;
            float annexLen = 3.4f, annexDepth = 2.2f, annexH = MathF.Min(2.5f, h - 0.9f);
            float wallOff = (alongX ? sz : sx) / 2 + annexDepth / 2;
            float along = r.Range(-1f, 1f) * ((alongX ? sx : sz) / 2 - annexLen / 2 - 0.3f);
            Vector3 Pos(float a, float o) => alongX ? c + new Vector3(a, 0, sgn * o) : c + new Vector3(sgn * o, 0, a);
            Vector3 Sz(float l, float hh, float d) => alongX ? new Vector3(l, hh, d) : new Vector3(d, hh, l);
            var annexC = Pos(along, wallOff);
            Box(batch, body, Art.Wood, annexC + Vector3.Up * (y0 + annexH / 2), Sz(annexLen, annexH, annexDepth));
            var pileC = Pos(along + annexLen / 2 + 1.1f, (alongX ? sz : sx) / 2 + 0.55f);
            Box(batch, body, Art.Wood, pileC + Vector3.Up * (y0 + 0.6f - 0.05f), Sz(1.8f, 1.2f, 1.0f));
            var fp = alongX ? new Vector2(annexLen + 2.4f, annexDepth) : new Vector2(annexDepth, annexLen + 2.4f);
            w.Obstacles.Add(new Rect2(new Vector2(annexC.X, annexC.Z) - fp * 0.5f, fp), y0, y0 + annexH);
        }

        // Behälter im Innenraum (Kapitel 06: Beute)
        if (b.Enterable && b.Kind != BuildingKind.Church)
        {
            var corner = new Vector3(r.Chance(0.5) ? 1 : -1, 0, r.Chance(0.5) ? 1 : -1);
            var pos = c + new Vector3(corner.X * (sx / 2 - t - 0.6f), y0 + 0.1f + 0.4f, corner.Z * (sz / 2 - t - 0.6f));
            string table = b.Kind switch { BuildingKind.Barn or BuildingKind.Shed => "scheune", BuildingKind.Shop or BuildingKind.RestStop => "laden", BuildingKind.Workshop => "werkstatt", _ => "haus" };
            var info = new ContainerInfo { Id = containers.Count, Table = table, Pos = pos, Seed = Rng.Mix(w.SeedHash, (ulong)containers.Count + 5000) };
            containers.Add(info);
            var crate = new StaticBody3D { Position = pos, CollisionLayer = 1 | 2 };
            crate.SetMeta("container", info.Id);
            crate.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.0f, 0.8f, 0.7f) } });
            crate.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.0f, 0.8f, 0.7f), Material = Art.Crate } });
            body.GetParent().AddChild(crate);
        }
    }

    private static void GableRoof(Batch batch, StaticBody3D body, Vector3 baseC, float sx, float sz, bool ridgeAlongX, float rise)
    {
        var st = batch.Get(Art.Roof);
        float hx = sx / 2, hz = sz / 2;
        Vector3 P(float x, float y, float z) => baseC + new Vector3(x, y, z);
        Vector3[] pts;
        if (ridgeAlongX)
        {
            var a = P(-hx, 0, -hz); var b = P(hx, 0, -hz); var c = P(hx, 0, hz); var d = P(-hx, 0, hz);
            var r0 = P(-hx, rise, 0); var r1 = P(hx, rise, 0);
            Quad(st, a, r0, r1, b);           // Nordseite
            Quad(st, d, c, r1, r0);           // Südseite
            Tri(st, a, d, r0); Tri(st, b, r1, c); // Giebel
            pts = new[] { a, b, c, d, r0, r1 };
        }
        else
        {
            var a = P(-hx, 0, -hz); var b = P(hx, 0, -hz); var c = P(hx, 0, hz); var d = P(-hx, 0, hz);
            var r0 = P(0, rise, -hz); var r1 = P(0, rise, hz);
            Quad(st, a, d, r1, r0);           // Westseite
            Quad(st, b, r0, r1, c);           // Ostseite
            Tri(st, a, r0, b); Tri(st, d, c, r1);
            pts = new[] { a, b, c, d, r0, r1 };
        }
        var shape = new ConvexPolygonShape3D { Points = pts };
        body.AddChild(new CollisionShape3D { Shape = shape });
    }

    private static void Quad(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Tri(st, a, b, c); Tri(st, a, c, d);
    }

    private static void Tri(SurfaceTool st, Vector3 a, Vector3 b, Vector3 c)
    {
        var n = (c - a).Cross(b - a).Normalized();
        st.SetColor(new Color(1, 1, 1)); st.SetNormal(n);
        st.AddVertex(a); st.AddVertex(b); st.AddVertex(c);
        // Rückseite ebenfalls (Dachuntersicht im Inneren)
        st.SetNormal(-n);
        st.AddVertex(a); st.AddVertex(c); st.AddVertex(b);
    }

    private static void CityBlock(Batch batch, StaticBody3D body, Building b, Rng r)
    {
        var c = new Vector3(b.Center.X, 0, b.Center.Y);
        float y0 = b.BaseY;
        float h = MathF.Max(6f, b.Height);
        Box(batch, body, Art.Facade, c + Vector3.Up * (y0 - 1.5f + (h + 1.5f) / 2), new Vector3(b.Size.X, h + 1.5f, b.Size.Y));
        if (b.Ruined)
        {
            // eingestürzte Ecke: niedrigere Restgeschosse und Trümmer
            float rx = b.Size.X * r.Range(0.3f, 0.55f), rz = b.Size.Y * r.Range(0.3f, 0.55f);
            var corner = new Vector3((r.Chance(0.5) ? 1 : -1) * (b.Size.X / 2 - rx / 2), 0, (r.Chance(0.5) ? 1 : -1) * (b.Size.Y / 2 - rz / 2));
            float extra = r.Range(3.1f, 9.3f);
            Box(batch, body, Art.Facade, c + corner + Vector3.Up * (y0 + h + extra / 2), new Vector3(rx, extra, rz));
            for (int k = 0; k < 6; k++)
            {
                var off = new Vector3(r.Range(-b.Size.X / 2 - 4, b.Size.X / 2 + 4), 0, r.Range(-b.Size.Y / 2 - 4, b.Size.Y / 2 + 4));
                if (MathF.Abs(off.X) < b.Size.X / 2 && MathF.Abs(off.Z) < b.Size.Y / 2) continue;
                var sz = new Vector3(r.Range(0.8f, 2.6f), r.Range(0.4f, 1.3f), r.Range(0.8f, 2.6f));
                Box(batch, body, Art.Concrete, c + off + Vector3.Up * (y0 + sz.Y / 2 - 0.1f), sz);
            }
        }
        else
        {
            // Dachaufbau als Kletterziel
            var sz = new Vector3(r.Range(3, 6), r.Range(2.2f, 3.4f), r.Range(3, 6));
            Box(batch, body, Art.Concrete, c + Vector3.Up * (y0 + h + sz.Y / 2), sz);
        }
    }
}
