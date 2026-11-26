using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonDrift.Core
{
    public static class Ease
    {
        public static float OutCubic(float t) { t = 1f - t; return 1f - t * t * t; }
        public static float InOutCubic(float t) { return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f; }
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }
    }

    /// <summary>Tiny unscaled-time tween runner for UI animation. Tweens keyed by owner can be cancelled/replaced.</summary>
    public class Tweener : MonoBehaviour
    {
        class Tween
        {
            public object Key;
            public float Delay;
            public float Duration;
            public float Elapsed;
            public Action<float> Step;
            public Action Done;
        }

        static Tweener _instance;
        readonly List<Tween> _tweens = new List<Tween>();
        readonly List<Tween> _finished = new List<Tween>();

        void Awake()
        {
            _instance = this;
        }

        public static void Run(object key, float duration, Action<float> step, Action done = null, float delay = 0f)
        {
            if (_instance == null) { step(1f); if (done != null) done(); return; }
            if (key != null) Cancel(key);
            _instance._tweens.Add(new Tween { Key = key, Duration = Mathf.Max(0.0001f, duration), Step = step, Done = done, Delay = delay });
        }

        public static void Cancel(object key)
        {
            if (_instance == null || key == null) return;
            _instance._tweens.RemoveAll(t => t.Key == key);
        }

        public static void Fade(CanvasGroup group, float to, float duration, Action done = null, float delay = 0f)
        {
            float from = group.alpha;
            Run(group, duration, t => group.alpha = Mathf.Lerp(from, to, t), done, delay);
        }

        public static void PopScale(Transform target, float from, float duration, float delay = 0f)
        {
            target.localScale = Vector3.one * from;
            Run(target, duration, t => target.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1f, Ease.OutBack(t)), null, delay);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _tweens.Count; i++)
            {
                Tween tw = _tweens[i];
                if (tw.Delay > 0f) { tw.Delay -= dt; continue; }
                tw.Elapsed += dt;
                float t = Mathf.Clamp01(tw.Elapsed / tw.Duration);
                tw.Step(t);
                if (t >= 1f) _finished.Add(tw);
            }
            if (_finished.Count == 0) return;
            for (int i = 0; i < _finished.Count; i++)
            {
                Tween tw = _finished[i];
                if (_tweens.Remove(tw) && tw.Done != null) tw.Done();
            }
            _finished.Clear();
        }
    }
}
