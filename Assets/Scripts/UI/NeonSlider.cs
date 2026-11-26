using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonDrift.UI
{
    /// <summary>Minimal mouse-driven slider (track, fill, knob) in the neon style.</summary>
    public class NeonSlider : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public RectTransform Track;
        public RectTransform Fill;
        public RectTransform Knob;
        public Text ValueLabel;
        public Action<float> OnChanged;

        public float Value { get; private set; }

        public void SetValue(float value, bool notify)
        {
            Value = Mathf.Clamp01(value);
            Fill.anchorMax = new Vector2(Value, 1f);
            Knob.anchorMin = new Vector2(Value, 0.5f);
            Knob.anchorMax = new Vector2(Value, 0.5f);
            if (ValueLabel != null) ValueLabel.text = Mathf.RoundToInt(Value * 100f) + "%";
            if (notify && OnChanged != null) OnChanged(Value);
        }

        public void OnPointerDown(PointerEventData e) { Drag(e); }
        public void OnDrag(PointerEventData e) { Drag(e); }

        void Drag(PointerEventData e)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Track, e.position, e.pressEventCamera, out local)) return;
            Rect r = Track.rect;
            SetValue((local.x - r.xMin) / Mathf.Max(1f, r.width), true);
        }
    }
}
