using System;
using NeonDrift.Core;
using NeonDrift.Rendering;
using NeonDrift.Vehicle;
using UnityEngine;

namespace NeonDrift.World
{
    public enum PropKind { Cone, Barrel, Fence, Hydrant, LampPost }

    /// <summary>
    /// Street prop that stays a cheap static trigger until a car hits it; then it becomes a physics body,
    /// flies off, slows the car a little, reports the smash and despawns after a while.
    /// </summary>
    public class Destructible : MonoBehaviour
    {
        public PropKind Kind;
        public int Points;
        public float Mass = 10f;
        /// <summary>Fraction of speed the car keeps when ploughing through.</summary>
        public float KeepSpeed = 0.95f;
        public NeonLight Light;
        public Renderer[] Glows;

        /// <summary>Raised for every smashed prop with the car that hit it.</summary>
        public static event Action<Destructible, CarController> Smashed;

        bool _broken;
        float _despawn;

        void OnTriggerEnter(Collider other)
        {
            if (_broken) return;
            Rigidbody rb = other.attachedRigidbody;
            if (rb == null) return;
            CarController car = rb.GetComponent<CarController>();
            if (car == null || car.Speed < 2f) return;
            Break(car);
        }

        void Break(CarController car)
        {
            _broken = true;
            Vector3 v = car.Body.velocity;
            v.y = 0f;
            gameObject.layer = Layers.Debris;
            GetComponent<Collider>().isTrigger = false;

            Rigidbody body = gameObject.AddComponent<Rigidbody>();
            body.mass = Mass;
            body.drag = 0.2f;
            body.angularDrag = 0.4f;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            Vector3 center = transform.position + Vector3.up * 0.6f;
            switch (Kind)
            {
                case PropKind.LampPost:
                    // Topple over in the direction of travel, pivoting around the base.
                    body.velocity = v * 0.2f + Vector3.up * 0.5f;
                    body.angularVelocity = Vector3.Cross(Vector3.up, v.normalized) * 1.6f;
                    if (Light != null) Light.Active = false;
                    FxPool.Sparks(transform.position + Vector3.up * 5.8f, Vector3.down, 18, new Color(1f, 0.8f, 0.4f));
                    break;
                case PropKind.Hydrant:
                    body.velocity = v * 0.7f + Vector3.up * 5f;
                    body.angularVelocity = UnityEngine.Random.insideUnitSphere * 8f;
                    WaterSpray.Spawn(transform.parent, transform.position);
                    break;
                default:
                    body.velocity = v * UnityEngine.Random.Range(0.9f, 1.3f) + Vector3.up * UnityEngine.Random.Range(3f, 6f);
                    body.angularVelocity = UnityEngine.Random.insideUnitSphere * 10f;
                    break;
            }
            if (Glows != null)
                for (int i = 0; i < Glows.Length; i++) if (Glows[i] != null) Glows[i].enabled = false;

            car.ApplySlowdown(KeepSpeed);
            FxPool.Chunks(center, 8, new Color(1f, 0.55f, 0.25f), 6f);
            FxPool.Sparks(center, v.normalized, 8, new Color(1f, 0.85f, 0.5f));
            _despawn = 7f;
            if (Smashed != null) Smashed(this, car);
        }

        void Update()
        {
            if (!_broken) return;
            _despawn -= Time.deltaTime;
            if (_despawn < 0.6f) transform.localScale = Vector3.one * Mathf.Max(0f, _despawn / 0.6f);
            if (_despawn <= 0f) Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (Light != null) NeonLights.Remove(Light);
        }
    }
}
