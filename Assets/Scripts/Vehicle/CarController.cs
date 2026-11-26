using UnityEngine;

namespace NeonDrift.Vehicle
{
    /// <summary>
    /// Custom arcade car model on a Rigidbody. Velocity is split into forward and lateral components every
    /// physics step: throttle/brake shape the forward part, grip damps the lateral part (much less while
    /// drifting) and steering sets the yaw rate directly. Physics still resolves collisions normally.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        public CarStats Stats = new CarStats();
        public CarControls Controls;
        public bool InputEnabled = true;
        /// <summary>External speed modifier (heat level, damage etc.).</summary>
        public float SpeedMultiplier = 1f;

        public Rigidbody Body { get; private set; }
        public float Nitro01 { get; set; }
        public bool NitroActive { get; private set; }
        public bool IsDrifting { get; private set; }
        /// <summary>Signed angle between heading and velocity in degrees.</summary>
        public float SlipAngle { get; private set; }
        public float Speed { get; private set; }
        public float ForwardSpeed { get; private set; }
        public bool Braking { get; private set; }
        public float Speed01 { get { return Mathf.Clamp01(Speed / Stats.MaxSpeed); } }

        float _yawRate;
        float _driftExitTimer;

        const float DriftEnterSpeed = 9f;
        const float DriftEnterSlip = 24f;
        const float DriftExitSlip = 9f;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
        }

        public void Configure(CarStats stats)
        {
            Stats = stats;
            Body.mass = stats.Mass;
            Body.drag = 0f;
            Body.angularDrag = 0f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            Body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            Body.centerOfMass = new Vector3(0f, 0.3f, 0f);
        }

        /// <summary>Instantly loses a fraction of horizontal speed (smashing through props).</summary>
        public void ApplySlowdown(float keepFraction)
        {
            Vector3 v = Body.velocity;
            Body.velocity = new Vector3(v.x * keepFraction, v.y, v.z * keepFraction);
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            Body.position = position;
            Body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            Body.velocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            _yawRate = 0f;
            IsDrifting = false;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            CarControls c = InputEnabled ? Controls : default(CarControls);

            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            fwd.Normalize();
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            Vector3 v = Body.velocity;
            float fwdSpeed = Vector3.Dot(v, fwd);
            float lat = Vector3.Dot(v, right);
            _yawRate = Body.angularVelocity.y; // keeps spins caused by collisions

            // Nitro
            NitroActive = InputEnabled && c.Nitro && Nitro01 > 0.01f && c.Throttle > -0.1f;
            if (NitroActive) Nitro01 = Mathf.Max(0f, Nitro01 - dt * 0.3f);
            float maxSpeed = Stats.MaxSpeed * SpeedMultiplier * (NitroActive ? Stats.NitroSpeedBoost : 1f);
            float accel = Stats.Acceleration * (NitroActive ? Stats.NitroAccelBoost : 1f);
            float throttle = NitroActive ? 1f : c.Throttle;

            // Longitudinal
            Braking = false;
            if (!InputEnabled)
            {
                fwdSpeed = Mathf.MoveTowards(fwdSpeed, 0f, Stats.BrakeDecel * 0.5f * dt);
            }
            else if (throttle > 0.01f)
            {
                if (fwdSpeed < -0.5f)
                {
                    fwdSpeed = Mathf.MoveTowards(fwdSpeed, 0f, Stats.BrakeDecel * throttle * dt);
                    Braking = true;
                }
                else
                {
                    float ratio = Mathf.Clamp01(fwdSpeed / maxSpeed);
                    fwdSpeed += accel * throttle * (1f - ratio * ratio) * dt;
                }
            }
            else if (throttle < -0.01f)
            {
                if (fwdSpeed > 0.5f)
                {
                    fwdSpeed = Mathf.MoveTowards(fwdSpeed, 0f, Stats.BrakeDecel * -throttle * dt);
                    Braking = true;
                }
                else fwdSpeed = Mathf.MoveTowards(fwdSpeed, -Stats.ReverseSpeed, accel * 0.6f * dt);
            }
            else
            {
                fwdSpeed = Mathf.MoveTowards(fwdSpeed, 0f, Stats.CoastDecel * dt);
            }
            if (fwdSpeed > maxSpeed) fwdSpeed = Mathf.MoveTowards(fwdSpeed, maxSpeed, Stats.CoastDecel * 3f * dt);
            if (c.Handbrake) fwdSpeed = Mathf.MoveTowards(fwdSpeed, 0f, 4f * dt);

            // Drift state machine
            Speed = Mathf.Sqrt(fwdSpeed * fwdSpeed + lat * lat);
            ForwardSpeed = fwdSpeed;
            SlipAngle = Mathf.Atan2(lat, Mathf.Max(Mathf.Abs(fwdSpeed), 0.5f)) * Mathf.Rad2Deg;
            float absSlip = Mathf.Abs(SlipAngle);
            if (!IsDrifting)
            {
                bool handbrakeEntry = c.Handbrake && Mathf.Abs(c.Steer) > 0.1f;
                if (Speed > DriftEnterSpeed && fwdSpeed > 0f && (handbrakeEntry || absSlip > DriftEnterSlip))
                {
                    IsDrifting = true;
                    _driftExitTimer = 0f;
                    if (handbrakeEntry) _yawRate += c.Steer * 1.3f; // flick the tail out
                }
            }
            else
            {
                _driftExitTimer = (!c.Handbrake && absSlip < DriftExitSlip) ? _driftExitTimer + dt : 0f;
                if (_driftExitTimer > 0.2f || Speed < 6f || fwdSpeed < 0f) IsDrifting = false;
            }

            // Lateral grip: drifting keeps most of the sideways momentum; lost lateral speed partly feeds forward speed.
            float grip = IsDrifting ? (c.Handbrake ? Stats.DriftGrip * 0.6f : Stats.DriftGrip) : Stats.Grip;
            float newLat = lat * Mathf.Exp(-grip * dt);
            if (IsDrifting && throttle > 0f) fwdSpeed += Mathf.Abs(lat - newLat) * 0.45f;
            lat = newLat;

            // Steering -> yaw rate
            float speedFactor = Mathf.Clamp01(Mathf.Abs(fwdSpeed) / 5f);
            float direction = fwdSpeed >= -0.5f ? 1f : -1f;
            float highSpeedDamp = Mathf.Lerp(1f, 0.7f, Mathf.Clamp01(Speed / Stats.MaxSpeed));
            float steerRate = Stats.SteerRate * Mathf.Deg2Rad * (IsDrifting ? 0.95f : highSpeedDamp);
            float targetYaw = c.Steer * steerRate * speedFactor * direction;
            _yawRate = Mathf.Lerp(_yawRate, targetYaw, 1f - Mathf.Exp(-dt * (IsDrifting ? 5f : 11f)));

            Body.angularVelocity = new Vector3(0f, _yawRate, 0f);
            Body.velocity = fwd * fwdSpeed + right * lat + Vector3.up * Mathf.Min(v.y, 0f);
        }
    }
}
