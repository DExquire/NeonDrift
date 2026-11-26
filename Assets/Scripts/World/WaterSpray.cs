using NeonDrift.Rendering;
using UnityEngine;

namespace NeonDrift.World
{
    /// <summary>Fountain left behind by a smashed hydrant. Sprays for a few seconds, then cleans itself up.</summary>
    public class WaterSpray : MonoBehaviour
    {
        const float SprayTime = 6f;

        ParticleSystem _ps;
        float _age;

        public static void Spawn(Transform parent, Vector3 position)
        {
            GameObject go = new GameObject("WaterSpray");
            go.transform.SetParent(parent, false);
            go.transform.position = position + Vector3.up * 0.3f;
            go.AddComponent<WaterSpray>();
        }

        void Awake()
        {
            _ps = gameObject.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 1.3f;
            main.startSpeed = 11f;
            main.startSize = 0.35f;
            main.gravityModifier = 1.4f;
            main.maxParticles = 500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.85f, 1f, 0.6f));
            var emission = _ps.emission;
            emission.rateOverTime = 160f;
            var shape = _ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 9f;
            shape.radius = 0.12f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var sol = _ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 2.2f)));
            ParticleSystemRenderer r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MatLib.Glow("water", TexGen.GlowDot, 0.9f);
            MatLib.SetupRenderer(r, false, false);
            _ps.Play();
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age > SprayTime && _ps.isEmitting) _ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (_age > SprayTime + 2f) Destroy(gameObject);
        }
    }
}
