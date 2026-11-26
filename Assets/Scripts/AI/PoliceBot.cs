using System;
using System.Collections.Generic;
using NeonDrift.Core;
using NeonDrift.Rendering;
using NeonDrift.Vehicle;
using NeonDrift.World;
using UnityEngine;

namespace NeonDrift.AI
{
    /// <summary>
    /// Police driver. Pursues a predicted intercept point; near the player each cop takes a role
    /// (rammer, left/right flank, front cut-off) so a group boxes the player in. Navigates around blocks
    /// via the road grid when line of sight is blocked, avoids walls/other cops with feelers and backs up when stuck.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class PoliceBot : MonoBehaviour
    {
        public enum Role { Rammer, FlankLeft, FlankRight, CutOff }

        public static readonly List<PoliceBot> All = new List<PoliceBot>();
        public static event Action<PoliceBot> Wrecked;

        public Role AssignedRole;
        /// <summary>Parked roadblock cars never drive.</summary>
        public bool Parked;

        public CarController Car { get; private set; }
        public CarHealth Health { get; private set; }
        public bool IsActive { get { return Health != null && !Health.IsWrecked; } }

        CarController _target;
        CityLayout _layout;
        bool _xFirst;
        Vector3 _waypoint;
        float _thinkTimer, _stuckTimer, _reverseTimer, _reverseSteer, _wreckTimer;
        readonly RaycastHit[] _hits = new RaycastHit[4];

        const float EngageDistance = 30f;
        const float FeelerAngle = 28f;

        void Awake()
        {
            Car = GetComponent<CarController>();
            Health = GetComponent<CarHealth>();
            Health.Wrecked += OnWrecked;
            All.Add(this);
        }

        void OnDestroy()
        {
            All.Remove(this);
            if (Health != null) Health.Wrecked -= OnWrecked;
        }

        public void Init(CarController target, CityLayout layout, bool xFirst)
        {
            _target = target;
            _layout = layout;
            _xFirst = xFirst;
            _thinkTimer = UnityEngine.Random.value * 0.3f;
            _waypoint = transform.position;
        }

        void OnWrecked(CarHealth h)
        {
            Car.InputEnabled = false;
            SirenLights siren = GetComponent<SirenLights>();
            if (siren != null) siren.SetOn(false);
            FxPool.Explosion(transform.position);
            CameraRig rig = CameraRig.Instance;
            if (rig != null && _target != null && Vector3.Distance(_target.transform.position, transform.position) < 40f) rig.AddTrauma(0.45f);
            _wreckTimer = 8f;
            if (Wrecked != null) Wrecked(this);
        }

        void Update()
        {
            if (IsActive) return;
            _wreckTimer -= Time.deltaTime;
            if (UnityEngine.Random.value < Time.deltaTime * 6f) FxPool.Smoke(transform.position + Vector3.up * 1.2f, 1, 1.4f);
            if (_wreckTimer <= 0f) Destroy(gameObject);
        }

        void FixedUpdate()
        {
            if (!IsActive || Parked || _target == null || _layout == null)
            {
                Car.Controls = default(CarControls);
                return;
            }

            float dt = Time.fixedDeltaTime;
            Vector3 pos = transform.position;
            Transform t = _target.transform;
            Vector3 targetPos = t.position;
            Vector3 targetVel = _target.Body.velocity;
            targetVel.y = 0f;
            float dist = Vector3.Distance(pos, targetPos);

            // Pursuit with prediction: lead the target by the time we need to get there.
            float lead = Mathf.Clamp(dist / Mathf.Max(Car.Speed, 12f), 0f, 1.6f);
            Vector3 goal = targetPos + targetVel * lead;
            bool engaged = dist < EngageDistance;
            if (engaged) goal = SlotPosition(t, targetPos, targetVel);

            _thinkTimer -= dt;
            if (_thinkTimer <= 0f)
            {
                _thinkTimer = 0.25f;
                bool blocked = Physics.Linecast(pos + Vector3.up, goal + Vector3.up, Layers.BuildingMask, QueryTriggerInteraction.Ignore);
                _waypoint = blocked ? _layout.NextWaypoint(pos, goal, _xFirst) : goal;
            }

            Vector3 local = transform.InverseTransformPoint(_waypoint);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float steer = Mathf.Clamp(angle / 30f, -1f, 1f);
            float throttle = 1f;
            bool handbrake = false;

            if (Mathf.Abs(angle) > 65f && Car.Speed > 15f)
            {
                throttle = 0.3f;
                handbrake = Car.Speed > 18f; // cops drift through hard turns too
            }

            // Flankers match the player's speed once they are alongside instead of overshooting.
            if (engaged && AssignedRole != Role.Rammer)
            {
                float slotDistance = Vector3.Distance(pos, goal);
                float desired = targetVel.magnitude + slotDistance * 0.9f;
                throttle = Mathf.Clamp((desired - Car.Speed) * 0.35f, -1f, 1f);
                if (slotDistance < 4f && Mathf.Abs(angle) < 30f) steer *= 0.6f;
            }

            steer = Mathf.Clamp(steer + Avoidance(pos, ref throttle) + Separation(pos), -1f, 1f);

            // Unstuck: reverse with opposite lock for a moment.
            if (_reverseTimer > 0f)
            {
                _reverseTimer -= dt;
                throttle = -1f;
                steer = _reverseSteer;
                handbrake = false;
            }
            else if (Car.Speed < 1.5f && throttle > 0.5f)
            {
                _stuckTimer += dt;
                if (_stuckTimer > 1.1f)
                {
                    _reverseTimer = 1f;
                    _reverseSteer = steer > 0f ? -1f : 1f;
                    _stuckTimer = 0f;
                }
            }
            else _stuckTimer = 0f;

            CarControls c;
            c.Throttle = throttle;
            c.Steer = steer;
            c.Handbrake = handbrake;
            c.Nitro = false;
            Car.Controls = c;
        }

        Vector3 SlotPosition(Transform target, Vector3 targetPos, Vector3 targetVel)
        {
            Vector3 fwd = target.forward;
            Vector3 right = target.right;
            switch (AssignedRole)
            {
                case Role.FlankLeft: return targetPos - right * 4.2f + fwd * 1f + targetVel * 0.4f;
                case Role.FlankRight: return targetPos + right * 4.2f + fwd * 1f + targetVel * 0.4f;
                case Role.CutOff: return targetPos + fwd * 9f + targetVel * 0.7f;
                default: return targetPos + targetVel * 0.3f;
            }
        }

        /// <summary>Three feelers against walls and other cops (the player is ignored: we want to hit them).</summary>
        float Avoidance(Vector3 pos, ref float throttle)
        {
            float length = 5f + Car.Speed * 0.55f;
            Vector3 origin = pos + Vector3.up * 0.6f + transform.forward * 2.4f;
            float left = Feeler(origin, Quaternion.Euler(0f, -FeelerAngle, 0f) * transform.forward, length);
            float right = Feeler(origin, Quaternion.Euler(0f, FeelerAngle, 0f) * transform.forward, length);
            float center = Feeler(origin, transform.forward, length);
            float steer = (1f - left) * 0.9f - (1f - right) * 0.9f;
            if (center < 1f)
            {
                steer += (left > right ? -1f : 1f) * (1f - center) * 1.2f;
                if (center < 0.35f && Car.Speed > 10f) throttle = Mathf.Min(throttle, 0f);
            }
            return steer;
        }

        /// <returns>Free fraction of the ray, 1 = nothing hit.</returns>
        float Feeler(Vector3 origin, Vector3 dir, float length)
        {
            int count = Physics.RaycastNonAlloc(origin, dir, _hits, length, Layers.ObstacleMask, QueryTriggerInteraction.Ignore);
            float best = 1f;
            for (int i = 0; i < count; i++)
            {
                Rigidbody rb = _hits[i].rigidbody;
                if (rb != null && (rb == Car.Body || rb == _target.Body)) continue;
                best = Mathf.Min(best, _hits[i].distance / length);
            }
            return best;
        }

        float Separation(Vector3 pos)
        {
            float steer = 0f;
            for (int i = 0; i < All.Count; i++)
            {
                PoliceBot other = All[i];
                if (other == this) continue;
                Vector3 d = pos - other.transform.position;
                float sq = d.sqrMagnitude;
                if (sq > 36f || sq < 0.01f) continue;
                float side = Vector3.Dot(d, transform.right);
                steer += Mathf.Sign(side) * (1f - Mathf.Sqrt(sq) / 6f) * 0.6f;
            }
            return steer;
        }
    }
}
