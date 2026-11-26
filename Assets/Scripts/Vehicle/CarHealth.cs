using System;
using NeonDrift.Core;
using NeonDrift.Rendering;
using UnityEngine;

namespace NeonDrift.Vehicle
{
    /// <summary>Hit points of a car. Damage comes from the velocity change of each collision.</summary>
    public class CarHealth : MonoBehaviour
    {
        public float Max = 100f;
        public float Current { get; private set; }
        public bool IsWrecked { get; private set; }
        public float Health01 { get { return Mathf.Clamp01(Current / Max); } }

        /// <summary>amount, contact point, true when the other car is police.</summary>
        public event Action<float, Vector3, bool> Damaged;
        public event Action<CarHealth> Wrecked;

        /// <summary>Damage per m/s of velocity change, against cars and against walls.</summary>
        public float CarHitFactor = 2.6f;
        public float WallHitFactor = 1.1f;
        public float Invulnerable;

        Rigidbody _body;
        float _cooldown;

        const float MinImpact = 3.5f;
        const float MaxHit = 32f;

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            Current = Max;
        }

        public void ResetHealth(float max)
        {
            Max = max;
            Current = max;
            IsWrecked = false;
        }

        void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
            if (Invulnerable > 0f) Invulnerable -= Time.deltaTime;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (IsWrecked || collision.collider == null) return;
            int layer = collision.collider.gameObject.layer;
            if (layer == Layers.Ground) return;

            float deltaV = collision.impulse.magnitude / Mathf.Max(1f, _body.mass);
            if (deltaV < MinImpact) return;

            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            bool otherIsCar = layer == Layers.Car;
            Color sparkColor = otherIsCar ? new Color(1f, 0.6f, 0.3f) : new Color(1f, 0.85f, 0.5f);
            FxPool.Sparks(point, (transform.position - point).normalized, Mathf.Clamp((int)(deltaV * 2f), 4, 24), sparkColor);

            if (_cooldown > 0f || Invulnerable > 0f) return;
            _cooldown = 0.25f;
            bool police = otherIsCar && collision.collider.GetComponentInParent<AI.PoliceBot>() != null;
            float amount = Mathf.Min(MaxHit, (deltaV - MinImpact + 1f) * (otherIsCar ? CarHitFactor : WallHitFactor));
            ApplyDamage(amount, point, police);
        }

        public void ApplyDamage(float amount, Vector3 point, bool fromPolice)
        {
            if (IsWrecked || amount <= 0f) return;
            Current = Mathf.Max(0f, Current - amount);
            if (Damaged != null) Damaged(amount, point, fromPolice);
            if (Current <= 0f)
            {
                IsWrecked = true;
                if (Wrecked != null) Wrecked(this);
            }
        }
    }
}
