using UnityEngine;

namespace NeonDrift.Rendering
{
    /// <summary>Rain streaks and ground splashes that follow the camera focus.</summary>
    public class RainFx : MonoBehaviour
    {
        ParticleSystem _rain;
        ParticleSystem _splash;

        void Awake()
        {
            _rain = CreateRain();
            _splash = CreateSplash();
        }

        ParticleSystem Base(string name, Material mat, int max, out ParticleSystemRenderer renderer)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            MatLib.SetupRenderer(renderer, false, false);
            return ps;
        }

        ParticleSystem CreateRain()
        {
            ParticleSystemRenderer r;
            ParticleSystem ps = Base("Rain", MatLib.Glow("rain", TexGen.GlowDot, 0.9f), 3000, out r);
            ps.transform.localPosition = new Vector3(0f, 26f, 0f);
            var main = ps.main;
            main.startLifetime = 0.95f;
            main.startSpeed = 0f;
            main.startSize = 0.12f;
            main.gravityModifier = 6f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.7f, 1f, 0.35f));
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 1900f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(125f, 1f, 125f);
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.035f;
            r.lengthScale = 1f;
            ps.Play();
            return ps;
        }

        ParticleSystem CreateSplash()
        {
            ParticleSystemRenderer r;
            ParticleSystem ps = Base("Splash", MatLib.Glow("splash", TexGen.Ring, 0.8f), 600, out r);
            ps.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            var main = ps.main;
            main.startLifetime = 0.28f;
            main.startSpeed = 0f;
            main.startSize = 0.6f;
            main.gravityModifier = 0f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.6f, 0.75f, 1f, 0.45f));
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 450f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(100f, 0f, 100f);
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(1f, 1f)));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            ps.Play();
            return ps;
        }

        void LateUpdate()
        {
            CameraRig rig = CameraRig.Instance;
            if (rig == null) return;
            Vector3 f = rig.Focus;
            transform.position = new Vector3(f.x, 0f, f.z);
        }
    }
}
