using System.Collections.Generic;
using NeonDrift.Core;
using NeonDrift.Rendering;
using UnityEngine;

namespace NeonDrift.World
{
    /// <summary>Builds destructible street props (cones, barrels, fences, hydrants, lamp posts).</summary>
    public static class PropFactory
    {
        static readonly Dictionary<string, Mesh> _meshes = new Dictionary<string, Mesh>();
        static readonly Color Dark = new Color(0.12f, 0.11f, 0.16f);

        public static Destructible Create(PropKind kind, Vector3 position, float yaw, Transform parent, Color accent)
        {
            GameObject go = new GameObject(kind.ToString());
            go.layer = Layers.Prop;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Destructible d = go.AddComponent<Destructible>();
            d.Kind = kind;
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            Material toon = MatLib.Toon("prop", Color.white, 0.4f, 0.5f);
            Material neon = MatLib.Neon("white", Color.white, 1.4f);
            string accentKey = ColorUtility.ToHtmlStringRGB(accent);

            switch (kind)
            {
                case PropKind.Cone:
                    d.Points = 50; d.Mass = 4f; d.KeepSpeed = 0.98f;
                    col.size = new Vector3(0.7f, 0.8f, 0.7f);
                    col.center = new Vector3(0f, 0.4f, 0f);
                    AddMesh(go.transform, "cone", BuildCone, toon, true);
                    AddMesh(go.transform, "cone_stripe", b => b.AddFrustum(new Vector3(0f, 0.36f, 0f), 0.2f, 0.16f, 0.1f, 10, Color.white, false), neon, false);
                    break;
                case PropKind.Barrel:
                    d.Points = 80; d.Mass = 25f; d.KeepSpeed = 0.93f;
                    col.size = new Vector3(0.9f, 1f, 0.9f);
                    col.center = new Vector3(0f, 0.5f, 0f);
                    AddMesh(go.transform, "barrel", b => b.AddFrustum(Vector3.zero, 0.42f, 0.42f, 1f, 12, new Color(0.9f, 0.25f, 0.2f)), toon, true);
                    AddMesh(go.transform, "barrel_ring" + accentKey, b =>
                    {
                        b.AddFrustum(new Vector3(0f, 0.28f, 0f), 0.43f, 0.43f, 0.08f, 12, accent, false);
                        b.AddFrustum(new Vector3(0f, 0.68f, 0f), 0.43f, 0.43f, 0.08f, 12, accent, false);
                    }, neon, false);
                    break;
                case PropKind.Fence:
                    d.Points = 100; d.Mass = 30f; d.KeepSpeed = 0.9f;
                    col.size = new Vector3(3f, 1.1f, 0.3f);
                    col.center = new Vector3(0f, 0.55f, 0f);
                    AddMesh(go.transform, "fence", BuildFence, toon, true);
                    AddMesh(go.transform, "fence_stripe" + accentKey, b => b.AddBox(new Vector3(0f, 0.92f, 0f), new Vector3(2.9f, 0.08f, 0.1f), accent), neon, false);
                    break;
                case PropKind.Hydrant:
                    d.Points = 150; d.Mass = 50f; d.KeepSpeed = 0.88f;
                    col.size = new Vector3(0.6f, 0.9f, 0.6f);
                    col.center = new Vector3(0f, 0.45f, 0f);
                    AddMesh(go.transform, "hydrant", BuildHydrant, toon, true);
                    break;
                case PropKind.LampPost:
                    d.Points = 200; d.Mass = 120f; d.KeepSpeed = 0.78f;
                    col.size = new Vector3(0.4f, 6f, 0.4f);
                    col.center = new Vector3(0f, 3f, 0f);
                    AddMesh(go.transform, "lamp", BuildLamp, toon, true);
                    AddMesh(go.transform, "lamp_head" + accentKey, b => b.AddBox(new Vector3(0f, 5.78f, 1.45f), new Vector3(0.36f, 0.08f, 0.6f), accent), neon, false);
                    Vector3 head = go.transform.TransformPoint(new Vector3(0f, 5.6f, 1.45f));
                    d.Glows = new Renderer[] { GlowFactory.Halo(go.transform, new Vector3(0f, 5.6f, 1.45f), 3.4f, accent * 0.8f, false) };
                    d.Light = NeonLights.Add(head, accent, 0.85f, 0.9f);
                    break;
            }
            return d;
        }

        static void AddMesh(Transform parent, string key, System.Action<MeshBuilder> build, Material mat, bool shadows)
        {
            Mesh mesh;
            if (!_meshes.TryGetValue(key, out mesh))
            {
                MeshBuilder b = new MeshBuilder();
                build(b);
                mesh = b.ToMesh(key);
                _meshes[key] = mesh;
            }
            GameObject go = new GameObject(key);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            MatLib.SetupRenderer(r, shadows, shadows);
        }

        static void BuildCone(MeshBuilder b)
        {
            b.AddBox(new Vector3(0f, 0.03f, 0f), new Vector3(0.62f, 0.06f, 0.62f), Dark);
            b.AddFrustum(new Vector3(0f, 0.06f, 0f), 0.3f, 0.04f, 0.72f, 10, new Color(1f, 0.42f, 0.12f));
        }

        static void BuildFence(MeshBuilder b)
        {
            Color white = new Color(0.85f, 0.85f, 0.9f);
            b.AddBox(new Vector3(-1.4f, 0.5f, 0f), new Vector3(0.12f, 1f, 0.12f), Dark);
            b.AddBox(new Vector3(1.4f, 0.5f, 0f), new Vector3(0.12f, 1f, 0.12f), Dark);
            b.AddBox(new Vector3(0f, 0.75f, 0f), new Vector3(2.9f, 0.28f, 0.06f), white);
            b.AddBox(new Vector3(0f, 0.35f, 0f), new Vector3(2.9f, 0.2f, 0.06f), new Color(1f, 0.35f, 0.2f));
            b.AddBox(new Vector3(-1.4f, 0.03f, 0f), new Vector3(0.5f, 0.06f, 0.5f), Dark);
            b.AddBox(new Vector3(1.4f, 0.03f, 0f), new Vector3(0.5f, 0.06f, 0.5f), Dark);
        }

        static void BuildHydrant(MeshBuilder b)
        {
            Color red = new Color(0.95f, 0.15f, 0.25f);
            b.AddFrustum(Vector3.zero, 0.28f, 0.28f, 0.08f, 10, Dark);
            b.AddFrustum(new Vector3(0f, 0.08f, 0f), 0.2f, 0.18f, 0.55f, 10, red);
            b.AddFrustum(new Vector3(0f, 0.63f, 0f), 0.24f, 0.08f, 0.22f, 10, red);
            b.AddBox(new Vector3(0f, 0.42f, 0f), new Vector3(0.62f, 0.12f, 0.14f), new Color(0.8f, 0.8f, 0.85f));
        }

        static void BuildLamp(MeshBuilder b)
        {
            b.AddBox(new Vector3(0f, 0.15f, 0f), new Vector3(0.4f, 0.3f, 0.4f), Dark);
            b.AddFrustum(new Vector3(0f, 0.3f, 0f), 0.1f, 0.07f, 5.6f, 8, Dark);
            b.AddBox(new Vector3(0f, 5.85f, 0.75f), new Vector3(0.12f, 0.1f, 1.6f), Dark);
            b.AddBox(new Vector3(0f, 5.85f, 1.45f), new Vector3(0.45f, 0.14f, 0.7f), Dark);
        }
    }
}
