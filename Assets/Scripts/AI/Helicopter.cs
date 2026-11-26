using NeonDrift.Core;
using NeonDrift.Rendering;
using UnityEngine;

namespace NeonDrift.AI
{
    /// <summary>Police helicopter at high heat: hovers over the player and sweeps a searchlight; being lit raises heat.</summary>
    public class Helicopter : MonoBehaviour
    {
        const float Altitude = 24f;
        const float SpotRadius = 6f;

        public bool PlayerSpotted { get; private set; }

        Transform _target;
        Transform _rotor;
        Transform _cone;
        Transform _disk;
        Light _spot;
        Vector3 _velocity;
        Vector3 _aim;
        Vector3 _aimVelocity;
        float _time;

        public static Helicopter Create(Transform parent, Transform target)
        {
            GameObject go = new GameObject("Helicopter");
            go.transform.SetParent(parent, false);
            go.transform.position = target.position + new Vector3(-60f, Altitude, -60f);
            Helicopter h = go.AddComponent<Helicopter>();
            h._target = target;
            h._aim = target.position;
            h.BuildVisuals();
            return h;
        }

        void BuildVisuals()
        {
            Color body = new Color(0.12f, 0.13f, 0.2f);
            MeshBuilder b = new MeshBuilder();
            b.AddTaperedBox(new Vector3(0f, 0f, 0.4f), new Vector3(2.2f, 1.8f, 4f), 0.8f, 0.7f, 0f, body);
            b.AddBox(new Vector3(0f, 0.2f, -3f), new Vector3(0.4f, 0.4f, 4f), body);
            b.AddBox(new Vector3(0f, 0.8f, -4.8f), new Vector3(0.15f, 1.4f, 0.8f), body);
            b.AddBox(new Vector3(0f, 1.05f, 0.3f), new Vector3(0.3f, 0.3f, 0.3f), body);
            b.AddBox(new Vector3(-0.8f, -1.1f, 0.4f), new Vector3(0.12f, 0.12f, 3.4f), body);
            b.AddBox(new Vector3(0.8f, -1.1f, 0.4f), new Vector3(0.12f, 0.12f, 3.4f), body);
            AddRenderer(transform, b.ToMesh("heli"), MatLib.Toon("heli", Color.white, 0.5f, 0.7f), true);

            MeshBuilder r = new MeshBuilder();
            r.AddBox(Vector3.zero, new Vector3(11f, 0.06f, 0.4f), new Color(0.2f, 0.2f, 0.25f));
            r.AddBox(Vector3.zero, new Vector3(0.4f, 0.06f, 11f), new Color(0.2f, 0.2f, 0.25f));
            _rotor = new GameObject("Rotor").transform;
            _rotor.SetParent(transform, false);
            _rotor.localPosition = new Vector3(0f, 1.25f, 0.3f);
            AddRenderer(_rotor, r.ToMesh("rotor"), MatLib.Toon("heli", Color.white, 0.5f, 0.7f), true);

            GlowFactory.Halo(transform, new Vector3(0f, 1.4f, -5.2f), 1.6f, Palette.Red, true, 1.4f);
            GlowFactory.Halo(transform, new Vector3(0f, -0.9f, 2.2f), 2.4f, new Color(0.85f, 0.92f, 1f), true, 1.4f);

            MeshBuilder cone = new MeshBuilder();
            cone.AddFrustum(new Vector3(0f, -1f, 0f), 0.2f, 0.01f, 1f, 18, new Color(0.7f, 0.85f, 1f, 0.12f), false);
            _cone = new GameObject("SpotCone").transform;
            _cone.SetParent(transform.parent, false);
            AddRenderer(_cone, cone.ToMesh("spotcone"), MatLib.Glow("spotcone", Texture2D.whiteTexture, 1f), false);

            _disk = GlowFactory.Ground(transform.parent, Vector3.zero, new Vector2(SpotRadius * 2.4f, SpotRadius * 2.4f), new Color(0.75f, 0.88f, 1f, 0.55f), TexGen.SpotDisk, 1.2f).transform;

            GameObject lightGo = new GameObject("SpotLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -1f, 2f);
            _spot = lightGo.AddComponent<Light>();
            _spot.type = LightType.Spot;
            _spot.range = 70f;
            _spot.spotAngle = 26f;
            _spot.intensity = 3.5f;
            _spot.color = new Color(0.8f, 0.9f, 1f);
            _spot.shadows = LightShadows.None;
            _spot.renderMode = LightRenderMode.ForcePixel;
        }

        static void AddRenderer(Transform t, Mesh mesh, Material mat, bool shadows)
        {
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            MatLib.SetupRenderer(r, shadows, false);
        }

        void OnDestroy()
        {
            if (_cone != null) Destroy(_cone.gameObject);
            if (_disk != null) Destroy(_disk.gameObject);
        }

        void Update()
        {
            if (_target == null) return;
            float dt = Time.deltaTime;
            _time += dt;
            _rotor.localRotation = Quaternion.Euler(0f, _time * 900f, 0f);

            Vector3 wobble = new Vector3(Mathf.PerlinNoise(_time * 0.2f, 1f) - 0.5f, 0f, Mathf.PerlinNoise(2f, _time * 0.2f) - 0.5f);
            Vector3 desired = _target.position + new Vector3(-9f, Altitude, -9f) + wobble * 16f;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, 1.6f, 40f, dt);
            Vector3 flat = _velocity;
            flat.y = 0f;
            Quaternion facing = flat.sqrMagnitude > 1f ? Quaternion.LookRotation(flat) : transform.rotation;
            transform.rotation = Quaternion.Slerp(transform.rotation, facing * Quaternion.Euler(Mathf.Clamp(flat.magnitude, 0f, 15f), 0f, 0f), 1f - Mathf.Exp(-dt * 2f));

            // The searchlight lags behind and sweeps, so fast driving can slip out of it.
            Vector3 sweep = new Vector3(Mathf.Sin(_time * 0.9f), 0f, Mathf.Cos(_time * 0.7f)) * 3f;
            _aim = Vector3.SmoothDamp(_aim, _target.position + sweep, ref _aimVelocity, 0.55f, 30f, dt);
            _aim.y = 0f;
            Vector3 apex = transform.position + Vector3.down * 1f;
            Vector3 toAim = _aim - apex;
            float len = toAim.magnitude;
            _cone.position = apex;
            _cone.rotation = Quaternion.FromToRotation(Vector3.down, toAim / Mathf.Max(len, 0.01f));
            _cone.localScale = Vector3.one * len;
            _disk.position = _aim + Vector3.up * 0.08f;
            _spot.transform.rotation = Quaternion.LookRotation(toAim);

            Vector3 d = _target.position - _aim;
            d.y = 0f;
            PlayerSpotted = d.magnitude < SpotRadius;
        }
    }
}
