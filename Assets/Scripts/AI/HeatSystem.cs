using System;
using UnityEngine;

namespace NeonDrift.AI
{
    /// <summary>
    /// Wanted level. Heat rises over time and with destruction; each level (1..5) raises the cop count and
    /// speed, unlocks roadblocks at 3 and the helicopter at 4.
    /// </summary>
    public class HeatSystem
    {
        public const int MaxLevel = 5;
        static readonly int[] CopsPerLevel = { 1, 2, 3, 5, 7 };
        static readonly float[] SpeedPerLevel = { 0.8f, 0.87f, 0.94f, 1f, 1.06f };

        public float Heat { get; private set; }
        public int Level { get { return Mathf.Clamp(Mathf.FloorToInt(Heat) + 1, 1, MaxLevel); } }
        /// <summary>Progress towards the next level, 0..1.</summary>
        public float LevelProgress { get { return Level >= MaxLevel ? 1f : Heat - Mathf.Floor(Heat); } }
        public int MaxCops { get { return CopsPerLevel[Level - 1]; } }
        public float CopSpeed { get { return SpeedPerLevel[Level - 1]; } }
        public bool RoadblocksEnabled { get { return Level >= 3; } }
        public bool HelicopterEnabled { get { return Level >= 4; } }

        public event Action<int> LevelChanged;

        float _rate;

        public void Reset(float start, float rate)
        {
            Heat = Mathf.Clamp(start, 0f, MaxLevel - 0.01f);
            _rate = rate;
        }

        public void Tick(float dt, bool spotted)
        {
            Add(_rate * dt + (spotted ? 0.04f * dt : 0f));
        }

        public void Add(float amount)
        {
            int before = Level;
            Heat = Mathf.Clamp(Heat + amount, 0f, MaxLevel - 0.01f);
            if (Level != before && LevelChanged != null) LevelChanged(Level);
        }
    }
}
