using System.Collections.Generic;
using NeonDrift.Core;
using NeonDrift.Rendering;
using UnityEngine;

namespace NeonDrift.Vehicle
{
    /// <summary>Builds the player sports car and police cruisers entirely from procedural meshes.</summary>
    public static class CarFactory
    {
        static readonly Dictionary<string, Mesh> _meshes = new Dictionary<string, Mesh>();
        static Mesh _wheel;

        const float WheelRadius = 0.38f;
        static readonly Color Glass = new Color(0.07f, 0.07f, 0.14f);
        static readonly Color Trim = new Color(0.1f, 0.09f, 0.14f);
        static readonly Color HeadlightColor = new Color(1f, 0.93f, 0.8f);

        public static CarController BuildPlayer(Transform parent, Color paint)
        {
            GameObject root = CreateRoot("PlayerCar", parent);
            CarController car = root.AddComponent<CarController>();
            car.Configure(CarStats.Player());
            CarHealth health = root.AddComponent<CarHealth>();
            health.ResetHealth(car.Stats.MaxHealth);

            Transform body = Child("Body", root.transform, Vector3.zero);
            AddMesh(body, "player_body_" + ColorUtility.ToHtmlStringRGB(paint), b => BuildSportsBody(b, paint), MatLib.Toon("car", Color.white, 0.6f, 0.8f));
            AddMesh(body, "player_accent_" + ColorUtility.ToHtmlStringRGB(paint), b => BuildAccents(b, paint), MatLib.Neon("white", Color.white, 1.4f));
            AddMesh(body, "headlights", BuildHeadlights, MatLib.Neon("white", Color.white, 1.4f));
            Renderer tail = AddMesh(body, "taillights", BuildTaillights, MatLib.Neon("tail", Color.white, 1f));

            CarVisuals visuals = AddWheelsAndVisuals(root, body, Palette.WithAlpha(paint * 0.5f + Color.white * 0.2f, 1f));
            visuals.TailLights = tail;

            GlowFactory.Halo(body, new Vector3(-0.65f, 0.7f, 2.3f), 1.8f, HeadlightColor, true, 0.9f);
            GlowFactory.Halo(body, new Vector3(0.65f, 0.7f, 2.3f), 1.8f, HeadlightColor, true, 0.9f);
            GlowFactory.Halo(body, new Vector3(-0.6f, 0.72f, -2.25f), 1.1f, Palette.Red, true);
            GlowFactory.Halo(body, new Vector3(0.6f, 0.72f, -2.25f), 1.1f, Palette.Red, true);
            GlowFactory.Ground(root.transform, new Vector3(0f, 0.05f, 7f), new Vector2(6f, 10f), HeadlightColor * 0.55f, TexGen.GlowDot);
            GlowFactory.Ground(root.transform, new Vector3(0f, 0.04f, 0f), new Vector2(4f, 7f), paint, TexGen.GlowDot, 1.2f);

            visuals.NitroFlames = new[]
            {
                GlowFactory.Halo(body, new Vector3(-0.45f, 0.45f, -2.45f), 1.3f, new Color(0.45f, 0.6f, 1f), true, 1.6f).transform,
                GlowFactory.Halo(body, new Vector3(0.45f, 0.45f, -2.45f), 1.3f, new Color(1f, 0.4f, 0.9f), true, 1.6f).transform
            };
            for (int i = 0; i < visuals.NitroFlames.Length; i++) visuals.NitroFlames[i].gameObject.SetActive(false);

            visuals.TailTrails = new[]
            {
                Trail(body, new Vector3(-0.7f, 0.72f, -2.2f), Palette.Red, 0.35f, 0.32f, false),
                Trail(body, new Vector3(0.7f, 0.72f, -2.2f), Palette.Red, 0.35f, 0.32f, false)
            };
            visuals.DriftTrails = new[]
            {
                Trail(root.transform, new Vector3(-0.88f, 0.06f, -1.35f), paint, 2.4f, 0.5f, true),
                Trail(root.transform, new Vector3(0.88f, 0.06f, -1.35f), paint, 2.4f, 0.5f, true)
            };
            return car;
        }

        public static CarController BuildPolice(Transform parent, float speedFactor)
        {
            GameObject root = CreateRoot("PoliceCar", parent);
            CarController car = root.AddComponent<CarController>();
            car.Configure(CarStats.Police(speedFactor));
            CarHealth health = root.AddComponent<CarHealth>();
            health.ResetHealth(car.Stats.MaxHealth);
            health.CarHitFactor = 2.2f;

            Transform body = Child("Body", root.transform, Vector3.zero);
            AddMesh(body, "police_body", BuildPoliceBody, MatLib.Toon("car", Color.white, 0.6f, 0.8f));
            AddMesh(body, "headlights", BuildHeadlights, MatLib.Neon("white", Color.white, 1.4f));
            Renderer tail = AddMesh(body, "taillights", BuildTaillights, MatLib.Neon("tail", Color.white, 1f));
            Renderer barRed = AddMesh(body, "bar_red", b => b.AddBox(new Vector3(-0.32f, 1.52f, -0.25f), new Vector3(0.55f, 0.16f, 0.3f), Palette.Red), MatLib.Neon("bar", Color.white, 1f));
            Renderer barBlue = AddMesh(body, "bar_blue", b => b.AddBox(new Vector3(0.32f, 1.52f, -0.25f), new Vector3(0.55f, 0.16f, 0.3f), Palette.PoliceBlue), MatLib.Neon("bar", Color.white, 1f));

            CarVisuals visuals = AddWheelsAndVisuals(root, body, new Color(0.75f, 0.75f, 0.8f));
            visuals.TailLights = tail;
            GlowFactory.Halo(body, new Vector3(-0.65f, 0.7f, 2.3f), 1.5f, HeadlightColor, true, 0.7f);
            GlowFactory.Halo(body, new Vector3(0.65f, 0.7f, 2.3f), 1.5f, HeadlightColor, true, 0.7f);
            GlowFactory.Ground(root.transform, new Vector3(0f, 0.05f, 6f), new Vector2(5f, 8f), HeadlightColor * 0.4f, TexGen.GlowDot);

            SirenLights siren = root.AddComponent<SirenLights>();
            siren.RedHalo = GlowFactory.Halo(body, new Vector3(-0.35f, 1.75f, -0.25f), 3.2f, Palette.Red, true);
            siren.BlueHalo = GlowFactory.Halo(body, new Vector3(0.35f, 1.75f, -0.25f), 3.2f, Palette.PoliceBlue, true);
            siren.GroundWash = GlowFactory.Ground(root.transform, new Vector3(0f, 0.03f, 0f), new Vector2(9f, 11f), Color.white, TexGen.GlowDot, 0.8f);
            siren.LightBarRed = barRed;
            siren.LightBarBlue = barBlue;
            return car;
        }

        static GameObject CreateRoot(string name, Transform parent)
        {
            GameObject root = new GameObject(name);
            root.layer = Layers.Car;
            root.transform.SetParent(parent, false);
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 1200f;
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.62f, 0f);
            col.size = new Vector3(1.9f, 0.95f, 4.3f);
            PhysicsMaterials.ApplySlick(col);
            return root;
        }

        static Transform Child(string name, Transform parent, Vector3 localPos)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        static Renderer AddMesh(Transform parent, string key, System.Action<MeshBuilder> build, Material mat)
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
            MatLib.SetupRenderer(r, mat.shader == MatLib.ToonShader, true);
            return r;
        }

        static CarVisuals AddWheelsAndVisuals(GameObject root, Transform body, Color hub)
        {
            if (_wheel == null)
            {
                MeshBuilder b = new MeshBuilder();
                b.AddWheel(Vector3.zero, WheelRadius, 0.34f, 14, new Color(0.08f, 0.08f, 0.1f), Color.white);
                _wheel = b.ToMesh("wheel");
            }
            Material wheelMat = MatLib.Toon("wheel_" + ColorUtility.ToHtmlStringRGB(hub), hub, 0.2f, 0.3f);
            CarVisuals visuals = root.AddComponent<CarVisuals>();
            visuals.BodyPivot = body;
            visuals.WheelRadius = WheelRadius;
            List<Transform> steer = new List<Transform>();
            List<Transform> wheels = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                float x = (i % 2 == 0) ? -0.9f : 0.9f;
                Transform pivot = Child(front ? "FrontPivot" : "RearPivot", root.transform, new Vector3(x, WheelRadius, front ? 1.38f : -1.35f));
                Transform wheel = Child("Wheel", pivot, Vector3.zero);
                wheel.gameObject.AddComponent<MeshFilter>().sharedMesh = _wheel;
                MeshRenderer r = wheel.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial = wheelMat;
                MatLib.SetupRenderer(r, true, true);
                if (front) steer.Add(pivot);
                wheels.Add(wheel);
            }
            visuals.SteerPivots = steer.ToArray();
            visuals.Wheels = wheels.ToArray();
            return visuals;
        }

        static TrailRenderer Trail(Transform parent, Vector3 localPos, Color color, float time, float width, bool onGround)
        {
            GameObject go = new GameObject(onGround ? "DriftTrail" : "TailTrail");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            TrailRenderer t = go.AddComponent<TrailRenderer>();
            t.sharedMaterial = MatLib.Glow("trail", TexGen.Line, 1.3f);
            t.time = time;
            t.minVertexDistance = 0.35f;
            t.startWidth = width;
            t.endWidth = onGround ? width * 0.6f : 0f;
            t.startColor = Palette.WithAlpha(color, 1f);
            t.endColor = Palette.WithAlpha(color, 0f);
            t.numCapVertices = 2;
            t.textureMode = LineTextureMode.Stretch;
            if (onGround)
            {
                t.alignment = LineAlignment.TransformZ;
                go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }
            t.emitting = false;
            MatLib.SetupRenderer(t, false, false);
            return t;
        }

        // ---------------- meshes ----------------

        static void BuildSportsBody(MeshBuilder b, Color paint)
        {
            Color dark = paint * 0.35f;
            dark.a = 1f;
            b.AddTaperedBox(new Vector3(0f, 0.6f, 0f), new Vector3(1.95f, 0.46f, 4.3f), 0.96f, 0.97f, 0f, paint);
            b.AddTaperedBox(new Vector3(0f, 0.6f, 1.75f), new Vector3(1.9f, 0.3f, 0.8f), 0.9f, 0.4f, -0.2f, paint);
            b.AddTaperedBox(new Vector3(0f, 1.06f, -0.35f), new Vector3(1.66f, 0.46f, 2.1f), 0.78f, 0.58f, -0.15f, Glass);
            b.AddBox(new Vector3(0f, 1.0f, -2.05f), new Vector3(1.85f, 0.07f, 0.38f), dark);
            b.AddBox(new Vector3(-0.7f, 0.88f, -2.0f), new Vector3(0.08f, 0.2f, 0.12f), dark);
            b.AddBox(new Vector3(0.7f, 0.88f, -2.0f), new Vector3(0.08f, 0.2f, 0.12f), dark);
            b.AddBox(new Vector3(0f, 0.42f, 2.15f), new Vector3(1.9f, 0.2f, 0.12f), Trim);
            b.AddBox(new Vector3(0f, 0.42f, -2.15f), new Vector3(1.9f, 0.2f, 0.12f), Trim);
        }

        static void BuildPoliceBody(MeshBuilder b)
        {
            Color navy = new Color(0.1f, 0.12f, 0.22f);
            Color white = new Color(0.9f, 0.92f, 0.96f);
            b.AddTaperedBox(new Vector3(0f, 0.62f, 0f), new Vector3(1.98f, 0.5f, 4.4f), 0.96f, 0.97f, 0f, navy);
            b.AddBox(new Vector3(0f, 0.7f, -0.1f), new Vector3(2.0f, 0.26f, 2.3f), white);
            b.AddTaperedBox(new Vector3(0f, 1.12f, -0.25f), new Vector3(1.7f, 0.5f, 2.2f), 0.82f, 0.62f, -0.05f, Glass);
            b.AddBox(new Vector3(0f, 1.41f, -0.25f), new Vector3(1.3f, 0.08f, 0.4f), Trim);
            b.AddBox(new Vector3(0f, 0.45f, 2.2f), new Vector3(1.95f, 0.24f, 0.14f), Trim);
            b.AddBox(new Vector3(0f, 0.45f, -2.2f), new Vector3(1.95f, 0.24f, 0.14f), Trim);
        }

        static void BuildAccents(MeshBuilder b, Color paint)
        {
            Color c = Color.Lerp(paint, Color.white, 0.25f);
            b.AddBox(new Vector3(-0.99f, 0.52f, 0f), new Vector3(0.03f, 0.06f, 3.8f), c);
            b.AddBox(new Vector3(0.99f, 0.52f, 0f), new Vector3(0.03f, 0.06f, 3.8f), c);
            b.AddBox(new Vector3(0f, 0.34f, 2.2f), new Vector3(1.7f, 0.04f, 0.04f), c);
            b.AddBox(new Vector3(0f, 1.05f, -2.25f), new Vector3(1.8f, 0.03f, 0.03f), c);
        }

        static void BuildHeadlights(MeshBuilder b)
        {
            b.AddBox(new Vector3(-0.62f, 0.68f, 2.16f), new Vector3(0.48f, 0.1f, 0.05f), HeadlightColor);
            b.AddBox(new Vector3(0.62f, 0.68f, 2.16f), new Vector3(0.48f, 0.1f, 0.05f), HeadlightColor);
        }

        static void BuildTaillights(MeshBuilder b)
        {
            Color red = new Color(1f, 0.12f, 0.25f);
            b.AddBox(new Vector3(-0.58f, 0.72f, -2.17f), new Vector3(0.56f, 0.1f, 0.05f), red);
            b.AddBox(new Vector3(0.58f, 0.72f, -2.17f), new Vector3(0.56f, 0.1f, 0.05f), red);
        }
    }
}
