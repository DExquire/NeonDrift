using UnityEngine;

namespace NeonDrift.Core
{
    /// <summary>Owns Time.timeScale: pause, hit-stop and slow motion combine here instead of fighting each other.</summary>
    public class TimeControl : MonoBehaviour
    {
        public static TimeControl Instance { get; private set; }

        public bool Paused { get; private set; }

        float _hitStopTimer;
        float _hitStopScale = 1f;
        float _slowMoTimer;
        float _slowMoScale = 1f;

        void Awake()
        {
            Instance = this;
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            Apply();
        }

        public void HitStop(float realSeconds, float scale = 0.05f)
        {
            _hitStopTimer = Mathf.Max(_hitStopTimer, realSeconds);
            _hitStopScale = scale;
            Apply();
        }

        public void SlowMotion(float scale, float realSeconds)
        {
            _slowMoScale = scale;
            _slowMoTimer = realSeconds;
            Apply();
        }

        public void ResetAll()
        {
            _hitStopTimer = 0f;
            _slowMoTimer = 0f;
            Paused = false;
            Apply();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hitStopTimer > 0f) _hitStopTimer -= dt;
            if (_slowMoTimer > 0f) _slowMoTimer -= dt;
            Apply();
        }

        void Apply()
        {
            float scale = 1f;
            if (_hitStopTimer > 0f) scale = Mathf.Min(scale, _hitStopScale);
            if (_slowMoTimer > 0f) scale = Mathf.Min(scale, _slowMoScale);
            Time.timeScale = Paused ? 0f : scale;
        }
    }
}
