using System;

namespace NeonDrift.Vehicle
{
    /// <summary>Tuning values of the arcade car model.</summary>
    [Serializable]
    public class CarStats
    {
        public float MaxSpeed = 34f;          // m/s
        public float Acceleration = 19f;      // m/s^2 at standstill
        public float BrakeDecel = 34f;
        public float ReverseSpeed = 11f;
        public float CoastDecel = 3.5f;
        public float SteerRate = 150f;        // deg/s at full lock
        public float Grip = 9f;               // lateral velocity damping per second
        public float DriftGrip = 1.3f;
        public float NitroSpeedBoost = 1.38f;
        public float NitroAccelBoost = 1.9f;
        public float MaxHealth = 100f;
        public float Mass = 1200f;

        public static CarStats Player()
        {
            return new CarStats();
        }

        public static CarStats Police(float speedFactor)
        {
            return new CarStats
            {
                MaxSpeed = 34f * speedFactor,
                Acceleration = 17f * speedFactor,
                SteerRate = 135f,
                Grip = 7.5f,
                DriftGrip = 2f,
                MaxHealth = 70f,
                Mass = 1300f
            };
        }
    }

    /// <summary>Per-frame driver intent, written by the player driver or an AI bot.</summary>
    public struct CarControls
    {
        public float Throttle;   // -1..1
        public float Steer;      // -1..1
        public bool Handbrake;
        public bool Nitro;
    }
}
