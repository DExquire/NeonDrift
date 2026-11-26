using NeonDrift.Core;
using UnityEngine;

namespace NeonDrift.Gameplay
{
    /// <summary>The 12 districts. City layouts are generated from the seed; goals and difficulty are handcrafted.</summary>
    public static class LevelCatalog
    {
        static LevelDef[] _levels;

        public static int Count { get { return Levels.Length; } }

        public static LevelDef Get(int index)
        {
            return Levels[Mathf.Clamp(index, 0, Levels.Length - 1)];
        }

        static LevelDef[] Levels { get { return _levels ?? (_levels = Build()); } }

        static LevelDef L(string name, int seed, int blocks, GoalType goal, float target, float time, float heat, float rate, int s2, int s3, Color a, Color b)
        {
            return new LevelDef
            {
                Name = name, Seed = seed, Blocks = blocks, Goal = goal, Target = target, TimeLimit = time,
                StartHeat = heat, HeatRate = rate, Star2Score = s2, Star3Score = s3, NeonA = a, NeonB = b
            };
        }

        static LevelDef[] Build()
        {
            LevelDef[] l =
            {
                L("Neon Docks",      1201, 4, GoalType.DriftDistance, 400f,  120f, 0f,   0.004f, 6000,  12000, Palette.Cyan, Palette.Magenta),
                L("Chrome Alley",    2417, 5, GoalType.Score,         15000f,120f, 0.3f, 0.007f, 18500, 19800, Palette.Magenta, Palette.Purple),
                L("Pixel Plaza",     3389, 5, GoalType.Tokens,        8f,    150f, 0.5f, 0.008f, 9000,  18000, Palette.Lime, Palette.Cyan),
                L("Midnight Mile",   4721, 5, GoalType.Survive,       90f,   0f,   1f,   0.012f, 10000, 20000, Palette.Purple, Palette.Yellow),
                L("Arcade Row",      5903, 6, GoalType.Escape,        0f,    120f, 1.5f, 0.012f, 8000,  16000, Palette.Yellow, Palette.Magenta),
                L("Laser Heights",   6131, 6, GoalType.DriftDistance, 1200f, 150f, 1.2f, 0.01f,  20000, 36000, Palette.Cyan, Palette.Lime),
                L("Vapor Market",    7457, 6, GoalType.Score,         40000f,150f, 1.5f, 0.012f, 43500, 44800, Palette.Magenta, Palette.Orange),
                L("Synth Boulevard", 8263, 6, GoalType.Tokens,        12f,   170f, 1.8f, 0.012f, 16000, 30000, Palette.Orange, Palette.Purple),
                L("Glitch Quarter",  9091, 6, GoalType.Survive,       150f,  0f,   2.2f, 0.014f, 22000, 40000, Palette.Lime, Palette.Magenta),
                L("Ultraviolet Bay", 1013, 7, GoalType.Escape,        0f,    130f, 3f,   0.014f, 15000, 30000, Palette.Purple, Palette.Cyan),
                L("Hyperline",       1117, 7, GoalType.DriftDistance, 2500f, 180f, 2.5f, 0.014f, 45000, 70000, Palette.Cyan, Palette.Yellow),
                L("Overdrive Core",  1229, 7, GoalType.Survive,       210f,  0f,   3.4f, 0.016f, 40000, 70000, Palette.Magenta, Palette.Red),
            };
            l[0].CopDelay = 25f;
            l[0].PlazaChance = 0.3f;
            l[0].MaxHeight = 16f;
            l[1].CopDelay = 10f;
            l[2].PlazaChance = 0.25f;
            l[6].MaxHeight = 28f;
            l[10].PlazaChance = 0.25f;
            l[11].MaxHeight = 30f;
            return l;
        }
    }
}
