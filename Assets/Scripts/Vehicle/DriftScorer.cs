using System;
using UnityEngine;

namespace NeonDrift.Vehicle
{
    /// <summary>
    /// Drift combo system: drifting earns chain points per metre (more at bigger angles) and grows a
    /// multiplier with angle and duration. Short breaks keep the chain alive; after the grace period the
    /// chain is banked (points x multiplier). Crashing loses it. Drifting also refills nitro.
    /// </summary>
    [RequireComponent(typeof(CarController))]
    public class DriftScorer : MonoBehaviour
    {
        public const float MaxMultiplier = 10f;
        const float Grace = 1.6f;
        const float MinSpeed = 8f;

        public float ChainPoints { get; private set; }
        public float Multiplier { get; private set; }
        public float ChainMeters { get; private set; }
        public float TotalMeters { get; private set; }
        public float BestMultiplier { get; private set; }
        public bool ChainActive { get; private set; }
        /// <summary>1 while drifting, then counts down to 0 over the grace period.</summary>
        public float Grace01 { get { return Mathf.Clamp01(_grace / Grace); } }
        public float Angle01 { get; private set; }
        public bool Enabled = true;

        /// <summary>Banked points (already multiplied) and the multiplier used.</summary>
        public event Action<int, float> ChainBanked;
        public event Action<int> ChainLost;

        CarController _car;
        float _grace;

        void Awake()
        {
            _car = GetComponent<CarController>();
            Multiplier = 1f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!Enabled || dt <= 0f) return;

            if (_car.IsDrifting && _car.Speed > MinSpeed)
            {
                Angle01 = Mathf.InverseLerp(12f, 55f, Mathf.Abs(_car.SlipAngle));
                float meters = _car.Speed * dt;
                ChainActive = true;
                _grace = Grace;
                ChainMeters += meters;
                TotalMeters += meters;
                ChainPoints += meters * (2f + 8f * Angle01);
                Multiplier = Mathf.Min(MaxMultiplier, Multiplier + dt * (0.2f + 0.85f * Angle01));
                BestMultiplier = Mathf.Max(BestMultiplier, Multiplier);
                _car.Nitro01 = Mathf.Min(1f, _car.Nitro01 + dt * (0.05f + 0.17f * Angle01));
            }
            else
            {
                Angle01 = 0f;
                if (ChainActive)
                {
                    _grace -= dt;
                    if (_grace <= 0f) Bank();
                }
            }
        }

        /// <summary>Banks the current chain immediately (end of level).</summary>
        public void Bank()
        {
            if (!ChainActive) return;
            int points = Mathf.RoundToInt(ChainPoints * Multiplier);
            float mult = Multiplier;
            ResetChain();
            if (ChainBanked != null) ChainBanked(points, mult);
        }

        /// <summary>A crash during a chain throws it away.</summary>
        public void Break()
        {
            if (!ChainActive) return;
            int lost = Mathf.RoundToInt(ChainPoints * Multiplier);
            ResetChain();
            if (ChainLost != null) ChainLost(lost);
        }

        void ResetChain()
        {
            ChainActive = false;
            ChainPoints = 0f;
            ChainMeters = 0f;
            Multiplier = 1f;
            _grace = 0f;
        }
    }
}
