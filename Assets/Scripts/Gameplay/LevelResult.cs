namespace NeonDrift.Gameplay
{
    /// <summary>Outcome of a run, shown on the result screen.</summary>
    public class LevelResult
    {
        public int LevelIndex;
        public bool Won;
        public string Reason;
        public int Score;
        public int Stars;
        public bool NewBest;
        public float DriftMeters;
        public int PropsSmashed;
        public int CopsWrecked;
        public float BestMultiplier;
        public float Time;
    }
}
