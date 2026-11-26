using NeonDrift.Rendering;
using UnityEngine;

namespace NeonDrift.Vehicle
{
    /// <summary>Purely cosmetic car feedback: wheel steer/spin, body lean, brake lights, neon trails, nitro flames, damage smoke.</summary>
    public class CarVisuals : MonoBehaviour
    {
        public Transform BodyPivot;
        public Transform[] SteerPivots;
        public Transform[] Wheels;
        public float WheelRadius = 0.38f;
        public Renderer TailLights;
        public TrailRenderer[] TailTrails;
        public TrailRenderer[] DriftTrails;
        public Transform[] NitroFlames;

        static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        CarController _car;
        CarHealth _health;
        MaterialPropertyBlock _mpb;
        float _steer, _spin, _roll, _pitch, _lastForwardSpeed, _smokeTimer;
        bool _brakeLit;

        void Awake()
        {
            _car = GetComponent<CarController>();
            _health = GetComponent<CarHealth>();
            _mpb = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _steer = Mathf.Lerp(_steer, _car.InputEnabled ? _car.Controls.Steer : 0f, 1f - Mathf.Exp(-dt * 12f));
            for (int i = 0; i < SteerPivots.Length; i++) SteerPivots[i].localRotation = Quaternion.Euler(0f, _steer * 28f, 0f);

            _spin += _car.ForwardSpeed / WheelRadius * Mathf.Rad2Deg * dt;
            _spin %= 360f;
            for (int i = 0; i < Wheels.Length; i++) Wheels[i].localRotation = Quaternion.Euler(_spin, 0f, 0f);

            float accel = (_car.ForwardSpeed - _lastForwardSpeed) / dt;
            _lastForwardSpeed = _car.ForwardSpeed;
            float targetRoll = Mathf.Clamp(-_steer * _car.Speed01 * 5f + _car.SlipAngle * 0.06f, -7f, 7f);
            float targetPitch = Mathf.Clamp(-accel * 0.18f, -4f, 4f);
            _roll = Mathf.Lerp(_roll, targetRoll, 1f - Mathf.Exp(-dt * 6f));
            _pitch = Mathf.Lerp(_pitch, targetPitch, 1f - Mathf.Exp(-dt * 5f));
            if (BodyPivot != null) BodyPivot.localRotation = Quaternion.Euler(_pitch, 0f, _roll);

            if (TailLights != null && _brakeLit != _car.Braking)
            {
                _brakeLit = _car.Braking;
                _mpb.SetFloat(IntensityId, _brakeLit ? 2.2f : 1f);
                TailLights.SetPropertyBlock(_mpb);
            }

            bool fast = _car.Speed > 10f;
            if (TailTrails != null)
                for (int i = 0; i < TailTrails.Length; i++) TailTrails[i].emitting = fast;
            if (DriftTrails != null)
                for (int i = 0; i < DriftTrails.Length; i++) DriftTrails[i].emitting = _car.IsDrifting;

            if (NitroFlames != null)
            {
                for (int i = 0; i < NitroFlames.Length; i++)
                {
                    Transform f = NitroFlames[i];
                    f.gameObject.SetActive(_car.NitroActive);
                    if (_car.NitroActive) f.localScale = Vector3.one * Random.Range(0.9f, 1.5f);
                }
            }

            if (_health != null && _health.Health01 < 0.35f)
            {
                _smokeTimer -= dt;
                if (_smokeTimer <= 0f)
                {
                    _smokeTimer = Mathf.Lerp(0.05f, 0.25f, _health.Health01 / 0.35f);
                    FxPool.Smoke(transform.position + transform.forward * 1.6f + Vector3.up * 1f, 1, 1.2f);
                }
            }
        }

        public void ClearTrails()
        {
            if (TailTrails != null) for (int i = 0; i < TailTrails.Length; i++) TailTrails[i].Clear();
            if (DriftTrails != null) for (int i = 0; i < DriftTrails.Length; i++) DriftTrails[i].Clear();
        }
    }
}
