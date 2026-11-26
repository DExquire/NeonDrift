using NeonDrift.Core;
using NeonDrift.Gameplay;
using NeonDrift.Rendering;
using UnityEngine;

namespace NeonDrift.World
{
    /// <summary>
    /// Generates a district from its seed: wet asphalt grid, sidewalks, road markings, window-lit buildings
    /// with neon signs and roof outlines, plazas, perimeter skyline and destructible street props.
    /// Static geometry is baked into a few combined meshes (one draw call per layer).
    /// </summary>
    public static class CityBuilder
    {
        static readonly Color[] BuildingTints =
        {
            new Color(0.78f, 0.72f, 1f), new Color(0.62f, 0.68f, 0.98f), new Color(0.9f, 0.66f, 0.92f), new Color(0.6f, 0.78f, 0.9f)
        };
        static readonly Color WarmLamp = new Color(1f, 0.72f, 0.42f);
        const float FacadeUvScale = 24f; // metres covered by the 8x8 window texture

        static readonly System.Collections.Generic.List<Mesh> _baked = new System.Collections.Generic.List<Mesh>();

        class Ctx
        {
            public System.Random Rng;
            public LevelDef Def;
            public CityLayout Layout;
            public Transform Root, Colliders, Props;
            public MeshBuilder Ground = new MeshBuilder();
            public MeshBuilder Buildings = new MeshBuilder();
            public MeshBuilder Neon = new MeshBuilder();
            public MeshBuilder Markings = new MeshBuilder();
            public MeshBuilder Signs = new MeshBuilder();
            public MeshBuilder Glows = new MeshBuilder();
            public float Rand() { return (float)Rng.NextDouble(); }
            public float Range(float a, float b) { return a + (b - a) * (float)Rng.NextDouble(); }
            public Color NeonColor() { return Rng.Next(2) == 0 ? Def.NeonA : Def.NeonB; }
        }

        public static CityLayout Build(LevelDef def, Transform root, bool withProps)
        {
            ReleaseMeshes();
            Ctx c = new Ctx { Rng = new System.Random(def.Seed), Def = def, Layout = new CityLayout(def.Blocks), Root = root };
            c.Colliders = NewChild("Colliders", root);
            c.Props = NewChild("Props", root);
            CityLayout layout = c.Layout;

            for (int i = 0; i < layout.Plazas.Length; i++) layout.Plazas[i] = c.Rand() < def.PlazaChance;
            layout.Plazas[0] = false; // the start corner always has buildings around it
            layout.StartPosition = layout.NodePosition(new Vector2Int(1, 1)) + new Vector3(-CityLayout.Cell * 0.3f, 0f, 0f);
            layout.StartYaw = 90f;

            BuildGround(c);
            BuildMarkings(c);
            for (int bz = 0; bz < def.Blocks; bz++)
                for (int bx = 0; bx < def.Blocks; bx++)
                {
                    if (layout.IsPlaza(bx, bz)) BuildPlaza(c, bx, bz, withProps);
                    else BuildBlock(c, bx, bz, withProps);
                }
            BuildPerimeter(c);
            if (withProps) BuildRoadProps(c);

            Bake(c);
            return layout;
        }

        static Transform NewChild(string name, Transform parent)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        // ---------------- ground & markings ----------------

        static void BuildGround(Ctx c)
        {
            float s = c.Layout.Size, margin = 80f;
            c.Ground.AddGroundQuad(new Vector3(s * 0.5f, 0f, s * 0.5f), s + margin * 2f, s + margin * 2f, 0f, Palette.Asphalt, new Vector4(0f, 0f, 1f, 1f));

            GameObject ground = new GameObject("GroundCollider");
            ground.layer = Layers.Ground;
            ground.transform.SetParent(c.Colliders, false);
            BoxCollider col = ground.AddComponent<BoxCollider>();
            col.center = new Vector3(s * 0.5f, -0.5f, s * 0.5f);
            col.size = new Vector3(s + margin * 2f, 1f, s + margin * 2f);
        }

        static void BuildMarkings(Ctx c)
        {
            CityLayout l = c.Layout;
            Color dash = new Color(0.55f, 0.5f, 0.42f);
            Color zebra = new Color(0.42f, 0.42f, 0.5f);
            float half = CityLayout.RoadWidth * 0.5f;
            for (int line = 0; line <= l.Blocks; line++)
                for (int seg = 0; seg < l.Blocks; seg++)
                    for (int axis = 0; axis < 2; axis++)
                    {
                        float start = seg * CityLayout.Cell + half, end = (seg + 1) * CityLayout.Cell - half;
                        float fixedCoord = line * CityLayout.Cell;
                        for (float p = start + 4.5f; p < end - 4f; p += 5f)
                            c.Markings.AddGroundQuad(Pos(axis, p + 1.25f, fixedCoord, 0.03f), axis == 0 ? 2.5f : 0.22f, axis == 0 ? 0.22f : 2.5f, 0f, dash, Vector4.zero);
                        for (int end2 = 0; end2 < 2; end2++)
                        {
                            float along = end2 == 0 ? start + 1.6f : end - 1.6f;
                            for (float w = -half + 1.2f; w <= half - 1.2f; w += 1.8f)
                                c.Markings.AddGroundQuad(Pos(axis, along, fixedCoord + w, 0.03f), axis == 0 ? 2f : 0.8f, axis == 0 ? 0.8f : 2f, 0f, zebra, Vector4.zero);
                        }
                    }
        }

        /// <summary>axis 0: along X at z = cross; axis 1: along Z at x = cross.</summary>
        static Vector3 Pos(int axis, float along, float cross, float y)
        {
            return axis == 0 ? new Vector3(along, y, cross) : new Vector3(cross, y, along);
        }

        // ---------------- blocks ----------------

        static void BuildBlock(Ctx c, int bx, int bz, bool withProps)
        {
            CityLayout l = c.Layout;
            Vector3 center = l.BlockCenter(bx, bz);
            float inner = CityLayout.Cell - CityLayout.RoadWidth;
            c.Ground.AddGroundQuad(center + Vector3.up * 0.02f, inner, inner, 0f, Palette.Sidewalk, Vector4.zero);
            Curb(c, center, inner, c.NeonColor() * 0.45f);

            float area = inner - CityLayout.SidewalkWidth * 2f;
            float x0 = center.x - area * 0.5f, z0 = center.z - area * 0.5f;
            float centrality = 1f - Vector3.Distance(center, l.Center) / (l.Size * 0.75f);
            int mode = c.Rng.Next(3);
            if (mode == 0)
            {
                Building(c, x0, z0, x0 + area, z0 + area, centrality, true);
            }
            else if (mode == 1)
            {
                float split = c.Range(0.35f, 0.65f) * area;
                if (c.Rng.Next(2) == 0)
                {
                    Building(c, x0, z0, x0 + split - 0.6f, z0 + area, centrality, true);
                    Building(c, x0 + split + 0.6f, z0, x0 + area, z0 + area, centrality, true);
                }
                else
                {
                    Building(c, x0, z0, x0 + area, z0 + split - 0.6f, centrality, true);
                    Building(c, x0, z0 + split + 0.6f, x0 + area, z0 + area, centrality, true);
                }
            }
            else
            {
                float sx = c.Range(0.4f, 0.6f) * area, sz = c.Range(0.4f, 0.6f) * area;
                Building(c, x0, z0, x0 + sx - 0.6f, z0 + sz - 0.6f, centrality, true);
                Building(c, x0 + sx + 0.6f, z0, x0 + area, z0 + sz - 0.6f, centrality, true);
                Building(c, x0, z0 + sz + 0.6f, x0 + sx - 0.6f, z0 + area, centrality, true);
                Building(c, x0 + sx + 0.6f, z0 + sz + 0.6f, x0 + area, z0 + area, centrality, true);
            }

            if (!withProps) return;
            float edge = inner * 0.5f - 1.1f;
            for (int side = 0; side < 4; side++)
            {
                Vector3 dir = Quaternion.Euler(0f, side * 90f, 0f) * Vector3.forward;
                Vector3 along = new Vector3(dir.z, 0f, -dir.x);
                if (c.Rand() < 0.65f)
                {
                    Color lamp = c.Rand() < 0.6f ? WarmLamp : c.NeonColor();
                    PropFactory.Create(PropKind.LampPost, center + dir * edge + along * c.Range(-6f, 6f), side * 90f, c.Props, lamp);
                }
                if (c.Rand() < 0.22f)
                    PropFactory.Create(PropKind.Hydrant, center + dir * edge + along * c.Range(-9f, 9f), side * 90f, c.Props, Color.white);
            }
        }

        static void Curb(Ctx c, Vector3 center, float size, Color color)
        {
            float h = size * 0.5f;
            c.Neon.AddGroundQuad(center + new Vector3(0f, 0.05f, h), size, 0.16f, 0f, color, Vector4.zero);
            c.Neon.AddGroundQuad(center + new Vector3(0f, 0.05f, -h), size, 0.16f, 0f, color, Vector4.zero);
            c.Neon.AddGroundQuad(center + new Vector3(h, 0.05f, 0f), 0.16f, size, 0f, color, Vector4.zero);
            c.Neon.AddGroundQuad(center + new Vector3(-h, 0.05f, 0f), 0.16f, size, 0f, color, Vector4.zero);
        }

        static void Building(Ctx c, float x0, float z0, float x1, float z1, float centrality, bool decorate, float heightCap = 999f)
        {
            float w = x1 - x0, d = z1 - z0;
            if (w < 3f || d < 3f) return;
            float r = c.Rand();
            float h = Mathf.Lerp(c.Def.MinHeight, c.Def.MaxHeight, Mathf.Clamp01(r * r * 0.8f + Mathf.Clamp01(centrality) * 0.35f));
            h = Mathf.Min(Mathf.Round(h / 3f) * 3f, heightCap);
            Vector3 center = new Vector3((x0 + x1) * 0.5f, h * 0.5f, (z0 + z1) * 0.5f);
            Color tint = BuildingTints[c.Rng.Next(BuildingTints.Length)];
            c.Buildings.AddBox(center, new Vector3(w, h, d), tint, FacadeUvScale);
            c.Buildings.AddBox(new Vector3(center.x, h + 0.25f, center.z), new Vector3(w - 0.8f, 0.5f, d - 0.8f), tint * 0.7f, FacadeUvScale);

            GameObject col = new GameObject("Building");
            col.layer = Layers.Building;
            col.transform.SetParent(c.Colliders, false);
            BoxCollider box = col.AddComponent<BoxCollider>();
            box.center = center;
            box.size = new Vector3(w, h, d);

            if (!decorate) return;

            // Rooftop clutter
            int units = c.Rng.Next(3);
            for (int i = 0; i < units; i++)
            {
                Vector3 p = new Vector3(c.Range(x0 + 1.5f, x1 - 1.5f), h + 0.5f + 0.6f, c.Range(z0 + 1.5f, z1 - 1.5f));
                c.Buildings.AddBox(p, new Vector3(c.Range(1.2f, 2.5f), 1.2f, c.Range(1.2f, 2.5f)), new Color(0.5f, 0.48f, 0.6f), FacadeUvScale);
            }

            Color neon = c.NeonColor();
            if (c.Rand() < 0.55f) RoofOutline(c, x0, z0, x1, z1, h + 0.55f, neon);
            if (c.Rand() < 0.3f)
            {
                float cx = c.Rng.Next(2) == 0 ? x0 - 0.06f : x1 + 0.06f;
                float cz = c.Rng.Next(2) == 0 ? z0 - 0.06f : z1 + 0.06f;
                c.Neon.AddBox(new Vector3(cx, h * 0.5f, cz), new Vector3(0.18f, h, 0.18f), neon);
            }

            // Facade signs, more often on the faces the camera sees (-X and -Z)
            for (int face = 0; face < 4; face++)
            {
                bool visible = face == 1 || face == 3;
                if (c.Rand() > (visible ? 0.5f : 0.25f) || h < 7f) continue;
                Vector3 normal = face == 0 ? Vector3.right : face == 1 ? Vector3.left : face == 2 ? Vector3.forward : Vector3.back;
                float faceWidth = (face < 2) ? d : w;
                float size = Mathf.Min(faceWidth * 0.6f, c.Range(2.6f, 4.6f));
                float y = Mathf.Clamp(c.Range(4f, 9f), size * 0.5f + 2.5f, h - size * 0.5f - 0.5f);
                Vector3 faceCenter = new Vector3(center.x + normal.x * (w * 0.5f + 0.1f), y, center.z + normal.z * (d * 0.5f + 0.1f));
                Vector3 tangent = new Vector3(normal.z, 0f, -normal.x);
                faceCenter += tangent * c.Range(-1f, 1f) * Mathf.Max(0f, faceWidth * 0.5f - size * 0.6f);
                Sign(c, faceCenter, normal, size, size, c.NeonColor());
            }

            // Big rooftop billboard facing the camera
            if (h > 12f && c.Rand() < 0.3f)
            {
                Vector3 n = new Vector3(-0.7071f, 0f, -0.7071f);
                Vector3 p = new Vector3(center.x, h + 0.5f + 2.6f, center.z);
                c.Buildings.AddBox(new Vector3(p.x, h + 1.2f, p.z), new Vector3(0.25f, 1.4f, 0.25f), new Color(0.3f, 0.3f, 0.35f), FacadeUvScale);
                Sign(c, p, n, Mathf.Min(7f, Mathf.Min(w, d) * 0.9f), 3f, c.NeonColor(), 0);
            }
        }

        static void RoofOutline(Ctx c, float x0, float z0, float x1, float z1, float y, Color color)
        {
            float t = 0.14f;
            c.Neon.AddBox(new Vector3((x0 + x1) * 0.5f, y, z0 + 0.4f), new Vector3(x1 - x0 - 0.8f, t, t), color);
            c.Neon.AddBox(new Vector3((x0 + x1) * 0.5f, y, z1 - 0.4f), new Vector3(x1 - x0 - 0.8f, t, t), color);
            c.Neon.AddBox(new Vector3(x0 + 0.4f, y, (z0 + z1) * 0.5f), new Vector3(t, t, z1 - z0 - 0.8f), color);
            c.Neon.AddBox(new Vector3(x1 - 0.4f, y, (z0 + z1) * 0.5f), new Vector3(t, t, z1 - z0 - 0.8f), color);
        }

        static void Sign(Ctx c, Vector3 center, Vector3 normal, float width, float height, Color color, int shape = -1)
        {
            int cell = shape >= 0 ? shape : c.Rng.Next(4);
            float u0 = (cell % 2) * 0.5f, v0 = (cell / 2) * 0.5f;
            c.Signs.AddFace(center, normal, Vector3.up, width * 0.5f, height * 0.5f, color, new Vector4(u0, v0, u0 + 0.5f, v0 + 0.5f));
            c.Glows.AddBillboard(center + normal * 0.5f, CameraRig.ViewRotation, width * 2.2f, height * 2.2f + 1f, Palette.WithAlpha(color, 0.3f), new Vector4(0f, 0f, 1f, 1f));
            NeonLights.Add(center + normal * 0.6f, color, 1.1f, 0.8f + width * 0.15f);
        }

        // ---------------- plazas ----------------

        static void BuildPlaza(Ctx c, int bx, int bz, bool withProps)
        {
            Vector3 center = c.Layout.BlockCenter(bx, bz);
            float inner = CityLayout.Cell - CityLayout.RoadWidth;
            c.Ground.AddGroundQuad(center + Vector3.up * 0.015f, inner, inner, 0f, new Color(0.11f, 0.09f, 0.17f), Vector4.zero);
            Color neon = c.NeonColor();
            Curb(c, center, inner, neon * 0.8f);
            // Painted drift circle
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI * 2f / 32f;
                Vector3 p = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 8f + Vector3.up * 0.03f;
                c.Markings.AddGroundQuad(p, 0.3f, 1.2f, -a * Mathf.Rad2Deg, neon * 0.7f, Vector4.zero);
            }
            NeonLights.Add(center + Vector3.up * 3f, neon, 0.6f, 2.5f);
            if (!withProps) return;

            PropFactory.Create(PropKind.Barrel, center, 0f, c.Props, neon);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f + 0.3f;
                PropFactory.Create(PropKind.Cone, center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 4f, 0f, c.Props, neon);
            }
            for (int corner = 0; corner < 4; corner++)
            {
                Vector3 off = new Vector3(corner % 2 == 0 ? -1f : 1f, 0f, corner < 2 ? -1f : 1f) * (inner * 0.5f - 2f);
                PropFactory.Create(PropKind.Barrel, center + off, 0f, c.Props, neon);
                if (c.Rand() < 0.5f) PropFactory.Create(PropKind.LampPost, center + off * 1.05f, corner * 90f + 45f, c.Props, neon);
            }
            int fenceSide = c.Rng.Next(4);
            Vector3 dir = Quaternion.Euler(0f, fenceSide * 90f, 0f) * Vector3.forward;
            Vector3 along = new Vector3(dir.z, 0f, -dir.x);
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                PropFactory.Create(PropKind.Fence, center + dir * (inner * 0.5f - 1.5f) + along * i * 3.4f, fenceSide * 90f + 90f, c.Props, neon);
            }
        }

        // ---------------- perimeter ----------------

        static void BuildPerimeter(Ctx c)
        {
            float s = c.Layout.Size;
            float edge = CityLayout.RoadWidth * 0.5f + 1.5f;
            float thick = 4f;
            Wall(c, new Vector3(s * 0.5f, 3f, -edge - thick * 0.5f), new Vector3(s + edge * 2f + thick * 2f, 6f, thick));
            Wall(c, new Vector3(s * 0.5f, 3f, s + edge + thick * 0.5f), new Vector3(s + edge * 2f + thick * 2f, 6f, thick));
            Wall(c, new Vector3(-edge - thick * 0.5f, 3f, s * 0.5f), new Vector3(thick, 6f, s + edge * 2f));
            Wall(c, new Vector3(s + edge + thick * 0.5f, 3f, s * 0.5f), new Vector3(thick, 6f, s + edge * 2f));

            Color rail = c.Def.NeonA * 0.7f;
            c.Neon.AddBox(new Vector3(s * 0.5f, 0.6f, -edge), new Vector3(s + edge * 2f, 0.12f, 0.12f), rail);
            c.Neon.AddBox(new Vector3(s * 0.5f, 0.6f, s + edge), new Vector3(s + edge * 2f, 0.12f, 0.12f), rail);
            c.Neon.AddBox(new Vector3(-edge, 0.6f, s * 0.5f), new Vector3(0.12f, 0.12f, s + edge * 2f), rail);
            c.Neon.AddBox(new Vector3(s + edge, 0.6f, s * 0.5f), new Vector3(0.12f, 0.12f, s + edge * 2f), rail);

            // Skyline strip outside the wall
            float outer = edge + thick + 1f;
            for (int side = 0; side < 4; side++)
            {
                float p = -outer;
                while (p < s + outer)
                {
                    float len = c.Range(9f, 16f);
                    float depth = c.Range(10f, 18f);
                    float a0 = p, a1 = Mathf.Min(p + len, s + outer + 18f);
                    switch (side)
                    {
                        // South and west rows sit between camera and city, so they stay low.
                        case 0: Building(c, a0, -outer - depth, a1, -outer, 0.4f, false, 4.5f); break;
                        case 1: Building(c, a0, s + outer, a1, s + outer + depth, 0.9f, c.Rand() < 0.6f); break;
                        case 2: Building(c, -outer - depth, a0, -outer, a1, 0.4f, false, 4.5f); break;
                        default: Building(c, s + outer, a0, s + outer + depth, a1, 0.9f, c.Rand() < 0.6f); break;
                    }
                    p += len + c.Range(0.8f, 2.5f);
                }
            }
        }

        static void Wall(Ctx c, Vector3 center, Vector3 size)
        {
            GameObject go = new GameObject("Wall");
            go.layer = Layers.Building;
            go.transform.SetParent(c.Colliders, false);
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            c.Buildings.AddBox(center - Vector3.up * 2.2f, new Vector3(size.x, 1.6f, size.z), new Color(0.35f, 0.32f, 0.45f), FacadeUvScale);
        }

        // ---------------- road props ----------------

        static void BuildRoadProps(Ctx c)
        {
            CityLayout l = c.Layout;
            int zones = l.Blocks * 2;
            for (int i = 0; i < zones; i++)
            {
                Vector3 dir;
                Vector3 p = l.RandomRoadPoint(c.Rng, out dir);
                if (Vector3.Distance(p, l.StartPosition) < 22f) continue;
                Vector3 across = new Vector3(dir.z, 0f, -dir.x);
                float side = c.Rng.Next(2) == 0 ? -1f : 1f;
                Color accent = c.NeonColor();
                int kind = c.Rng.Next(3);
                if (kind == 0)
                {
                    for (int k = 0; k < 4; k++)
                        PropFactory.Create(PropKind.Cone, p + across * side * (0.8f + k * 1.5f) + dir * k * 0.6f, 0f, c.Props, accent);
                    PropFactory.Create(PropKind.Barrel, p + across * side * 6f, 0f, c.Props, accent);
                }
                else if (kind == 1)
                {
                    float yaw = Mathf.Atan2(across.x, across.z) * Mathf.Rad2Deg;
                    PropFactory.Create(PropKind.Fence, p + across * side * 2f, yaw + 90f, c.Props, accent);
                    PropFactory.Create(PropKind.Fence, p + across * side * 5.2f, yaw + 90f, c.Props, accent);
                    PropFactory.Create(PropKind.Cone, p + across * side * 2f + dir * 2.5f, 0f, c.Props, accent);
                    PropFactory.Create(PropKind.Cone, p + across * side * 5f + dir * 2.5f, 0f, c.Props, accent);
                }
                else
                {
                    for (int k = 0; k < 3; k++)
                        PropFactory.Create(PropKind.Barrel, p + across * side * (1.5f + k * 1.1f) + dir * ((k % 2) * 1.1f), 0f, c.Props, accent);
                }
            }
        }

        // ---------------- baking ----------------

        static void Bake(Ctx c)
        {
            Material buildings = MatLib.ToonEmissive("buildings", Color.white, new Color(1.1f, 1.1f, 1.1f), TexGen.Facade, TexGen.FacadeEmission);
            buildings.SetFloat("_Xray", 1f);
            buildings.SetFloat("_Gloss", 0.15f);
            Material asphalt = MatLib.Asphalt();
            asphalt.SetColor("_Color", Color.white);

            Layer(c, "Ground", c.Ground, asphalt, false, true);
            Layer(c, "Markings", c.Markings, MatLib.Neon("markings", Color.white, 0.75f), false, false);
            Layer(c, "Buildings", c.Buildings, buildings, true, true);
            Layer(c, "NeonStrips", c.Neon, MatLib.Neon("strips", Color.white, 1.5f), false, false);
            Layer(c, "Signs", c.Signs, MatLib.Glow("signs", TexGen.SignAtlas, 1.8f), false, false);
            Layer(c, "SignGlow", c.Glows, MatLib.Glow("signglow", TexGen.GlowDot, 1f), false, false);
        }

        /// <summary>Destroys the combined meshes of the previous district.</summary>
        public static void ReleaseMeshes()
        {
            for (int i = 0; i < _baked.Count; i++) if (_baked[i] != null) Object.Destroy(_baked[i]);
            _baked.Clear();
        }

        static void Layer(Ctx c, string name, MeshBuilder b, Material mat, bool cast, bool receive)
        {
            if (b.VertexCount == 0) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(c.Root, false);
            Mesh mesh = b.ToMesh(name);
            _baked.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            MatLib.SetupRenderer(r, cast, receive);
        }
    }
}
