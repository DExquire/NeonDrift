using System;
using UnityEngine;

namespace NeonDrift.Gameplay
{
    public enum GoalType { Score, Survive, DriftDistance, Tokens, Escape }

    /// <summary>One district: seed for the procedural city plus the handcrafted goal and difficulty.</summary>
    [Serializable]
    public class LevelDef
    {
        public string Name;
        public int Seed;
        public int Blocks = 5;              // city is Blocks x Blocks
        public GoalType Goal;
        public float Target;                // points / seconds / metres / tokens (unused for Escape)
        public float TimeLimit;             // 0 = no limit (Survive uses Target as duration)
        public float StartHeat;             // 0..5
        public float HeatRate = 0.01f;      // heat gained per second
        public float CopDelay = 4f;         // seconds before the first cop is dispatched
        public int Star2Score;
        public int Star3Score;
        public float PlazaChance = 0.15f;
        public float MinHeight = 6f;
        public float MaxHeight = 22f;
        public Color NeonA;
        public Color NeonB;

        public string GoalTitle
        {
            get
            {
                switch (Goal)
                {
                    case GoalType.Score: return "SCORE " + Format(Target);
                    case GoalType.Survive: return "SURVIVE " + Mathf.RoundToInt(Target) + "s";
                    case GoalType.DriftDistance: return "DRIFT " + Format(Target) + " m";
                    case GoalType.Tokens: return "COLLECT " + Mathf.RoundToInt(Target) + " TOKENS";
                    default: return "ESCAPE TO THE ZONE";
                }
            }
        }

        public string GoalDescription
        {
            get
            {
                string limit = TimeLimit > 0f ? " within " + Mathf.RoundToInt(TimeLimit) + "s" : "";
                switch (Goal)
                {
                    case GoalType.Score: return "Drift, smash and wreck cops to reach the score" + limit + ".";
                    case GoalType.Survive: return "Stay alive and avoid getting busted until the timer runs out.";
                    case GoalType.DriftDistance: return "Chain long drifts to cover the distance" + limit + ".";
                    case GoalType.Tokens: return "Grab every neon token scattered around the district" + limit + ".";
                    default: return "Shake off the police and reach the glowing extraction zone" + limit + ".";
                }
            }
        }

        public static string Format(float value)
        {
            int v = Mathf.RoundToInt(value);
            return v >= 1000 ? v.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' ') : v.ToString();
        }
    }
}
