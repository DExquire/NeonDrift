using System;
using System.Collections.Generic;
using NeonDrift.Rendering;
using NeonDrift.Vehicle;
using UnityEngine;

namespace NeonDrift.World
{
    /// <summary>Spinning neon diamond collected by driving through it.</summary>
    public class Token : MonoBehaviour
    {
        public static event Action<Token> Collected;
        public static readonly List<Token> Active = new List<Token>();

        static Mesh _mesh;
        Transform _gem;
        float _phase;
        bool _taken;

        public static Token Create(Transform parent, Vector3 position, Color color)
        {
            GameObject go = new GameObject("Token");
            go.layer = Core.Layers.Prop;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            SphereCollider col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 2.4f;
            col.center = Vector3.up * 1.2f;

            if (_mesh == null)
            {
                MeshBuilder b = new MeshBuilder();
                b.AddOctahedron(Vector3.zero, 0.7f, 1f, Color.white);
                _mesh = b.ToMesh("token");
            }
            GameObject gem = new GameObject("Gem");
            gem.transform.SetParent(go.transform, false);
            gem.transform.localPosition = Vector3.up * 1.6f;
            gem.AddComponent<MeshFilter>().sharedMesh = _mesh;
            MeshRenderer r = gem.AddComponent<MeshRenderer>();
            r.sharedMaterial = MatLib.Neon("token" + ColorUtility.ToHtmlStringRGB(color), color, 1.3f);
            MatLib.SetupRenderer(r, false, false);

            GlowFactory.Halo(go.transform, Vector3.up * 1.6f, 4.5f, color, false);
            GlowFactory.Ground(go.transform, Vector3.up * 0.06f, new Vector2(5f, 5f), color, TexGen.Ring, 1.2f);

            Token t = go.AddComponent<Token>();
            t._gem = gem.transform;
            t._phase = UnityEngine.Random.value * 6f;
            Active.Add(t);
            return t;
        }

        void Update()
        {
            _phase += Time.deltaTime;
            _gem.localRotation = Quaternion.Euler(0f, _phase * 120f, 0f);
            _gem.localPosition = Vector3.up * (1.6f + Mathf.Sin(_phase * 2.5f) * 0.25f);
        }

        void OnDestroy()
        {
            Active.Remove(this);
        }

        void OnTriggerEnter(Collider other)
        {
            if (_taken || other.attachedRigidbody == null || other.attachedRigidbody.GetComponent<PlayerDriver>() == null) return;
            _taken = true;
            FxPool.Ring(transform.position, Color.white, 9f);
            FxPool.Flash(transform.position + Vector3.up * 1.6f, Color.white, 7f);
            FxPool.Sparks(transform.position + Vector3.up * 1.6f, Vector3.up, 20, Color.white);
            if (Collected != null) Collected(this);
            Destroy(gameObject);
        }
    }
}
