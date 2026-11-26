using System;
using NeonDrift.Rendering;
using NeonDrift.Vehicle;
using UnityEngine;

namespace NeonDrift.World
{
    /// <summary>Glowing extraction ring with a light beam; reaching it wins Escape levels.</summary>
    public class EscapeZone : MonoBehaviour
    {
        public static event Action Reached;

        Transform _ring;
        Transform _beam;
        bool _reached;

        public static EscapeZone Create(Transform parent, Vector3 position, Color color)
        {
            GameObject go = new GameObject("EscapeZone");
            go.layer = Core.Layers.Prop;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(10f, 4f, 10f);
            col.center = Vector3.up * 2f;

            EscapeZone z = go.AddComponent<EscapeZone>();
            z._ring = GlowFactory.Ground(go.transform, Vector3.up * 0.07f, new Vector2(14f, 14f), color, TexGen.Ring, 1.6f).transform;
            GlowFactory.Ground(go.transform, Vector3.up * 0.06f, new Vector2(12f, 12f), color * 0.5f, TexGen.SpotDisk, 1f);
            z._beam = GlowFactory.Halo(go.transform, Vector3.up * 9f, 1f, color, true, 1.2f).transform;
            z._beam.localScale = new Vector3(6f, 22f, 1f);
            NeonLights.Add(position + Vector3.up * 3f, color, 1.5f, 2.2f);
            return z;
        }

        void Update()
        {
            float pulse = 1f + Mathf.Sin(Time.time * 3f) * 0.08f;
            _ring.localScale = new Vector3(14f * pulse, 14f * pulse, 1f);
            _beam.localScale = new Vector3(6f * (2f - pulse), 22f, 1f);
        }

        void OnTriggerEnter(Collider other)
        {
            if (_reached || other.attachedRigidbody == null || other.attachedRigidbody.GetComponent<PlayerDriver>() == null) return;
            _reached = true;
            FxPool.Ring(transform.position, Color.white, 18f);
            if (Reached != null) Reached();
        }
    }
}
