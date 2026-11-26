using UnityEngine;

namespace NeonDrift.Rendering
{
    /// <summary>
    /// Shared world-space particle systems. Effects are emitted with EmitParams, so one system serves
    /// every spark / smoke puff / flash in the game without instantiating anything at runtime.
    /// </summary>
    public class FxPool : MonoBehaviour
    {
        static FxPool _instance;

        ParticleSystem _sparks, _chunks, _smoke, _flash, _ring;

        void Awake()
        {
            _instance = this;
            _sparks = Create("Sparks", MatLib.Glow("fx_spark", TexGen.GlowDot, 1.6f), 600, 1.6f, ParticleSystemRenderMode.Stretch, Curve(1f, 0f), false);
            _chunks = Create("Chunks", MatLib.Glow("fx_chunk", TexGen.GlowDot, 1.2f), 300, 2.5f, ParticleSystemRenderMode.Billboard, Curve(1f, 0.2f), false);
            _smoke = Create("Smoke", MatLib.Glow("fx_smoke", TexGen.GlowDot, 1f, true), 300, -0.08f, ParticleSystemRenderMode.Billboard, Curve(0.4f, 1.6f), true);
            _flash = Create("Flash", MatLib.Glow("fx_flash", TexGen.GlowDot, 1.5f), 60, 0f, ParticleSystemRenderMode.Billboard, Curve(0.6f, 1.4f), true);
            _ring = Create("Ring", MatLib.Glow("fx_ring", TexGen.Ring, 1.4f), 60, 0f, ParticleSystemRenderMode.HorizontalBillboard, Curve(0.2f, 1.5f), true);
        }

        static AnimationCurve Curve(float from, float to)
        {
            return new AnimationCurve(new Keyframe(0f, from), new Keyframe(1f, to));
        }

        ParticleSystem Create(string name, Material mat, int max, float gravity, ParticleSystemRenderMode mode, AnimationCurve size, bool fadeIn)
        {
            GameObject go = new GameObject("FX_" + name);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true; // emission is off; looping just keeps the system alive for Emit()
            main.playOnAwake = false;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            main.startSpeed = 0f;
            main.startLifetime = 1f;

            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, size);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                fadeIn
                    ? new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) }
                    : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = mode;
            if (mode == ParticleSystemRenderMode.Stretch)
            {
                r.velocityScale = 0.06f;
                r.lengthScale = 1.5f;
            }
            MatLib.SetupRenderer(r, false, false);
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color color)
        {
            ParticleSystem.EmitParams p = new ParticleSystem.EmitParams();
            p.position = pos;
            p.velocity = vel;
            p.startSize = size;
            p.startLifetime = life;
            p.startColor = color;
            p.rotation = Random.Range(0f, 360f);
            ps.Emit(p, 1);
        }

        public static void Sparks(Vector3 pos, Vector3 direction, int count, Color color)
        {
            if (_instance == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 v = (direction + Random.insideUnitSphere * 0.8f + Vector3.up * Random.Range(0.2f, 0.9f)) * Random.Range(5f, 14f);
                Emit(_instance._sparks, pos, v, Random.Range(0.12f, 0.28f), Random.Range(0.25f, 0.6f), color);
            }
        }

        public static void Chunks(Vector3 pos, int count, Color color, float speed)
        {
            if (_instance == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 v = (Random.insideUnitSphere + Vector3.up * 1.1f) * speed * Random.Range(0.5f, 1f);
                Emit(_instance._chunks, pos, v, Random.Range(0.25f, 0.55f), Random.Range(0.5f, 0.9f), color);
            }
        }

        public static void Smoke(Vector3 pos, int count, float size = 1.6f)
        {
            if (_instance == null) return;
            Color c = new Color(0.16f, 0.1f, 0.26f, 0.55f);
            for (int i = 0; i < count; i++)
            {
                Vector3 v = Random.insideUnitSphere * 1.2f + Vector3.up * Random.Range(1.2f, 2.6f);
                Emit(_instance._smoke, pos + Random.insideUnitSphere * 0.4f, v, size * Random.Range(0.7f, 1.3f), Random.Range(0.9f, 1.6f), c);
            }
        }

        public static void Flash(Vector3 pos, Color color, float size)
        {
            if (_instance == null) return;
            Emit(_instance._flash, pos, Vector3.zero, size, 0.3f, color);
        }

        public static void Ring(Vector3 pos, Color color, float size)
        {
            if (_instance == null) return;
            Emit(_instance._ring, pos + Vector3.up * 0.15f, Vector3.zero, size, 0.45f, color);
        }

        public static void Explosion(Vector3 pos)
        {
            Flash(pos + Vector3.up, new Color(1f, 0.55f, 0.25f), 12f);
            Flash(pos + Vector3.up, new Color(1f, 0.3f, 0.8f), 7f);
            Ring(pos, new Color(1f, 0.5f, 0.2f), 14f);
            Sparks(pos + Vector3.up, Vector3.zero, 40, new Color(1f, 0.75f, 0.35f));
            Chunks(pos + Vector3.up, 18, new Color(1f, 0.4f, 0.2f), 9f);
            Smoke(pos + Vector3.up, 14, 3f);
        }
    }
}
