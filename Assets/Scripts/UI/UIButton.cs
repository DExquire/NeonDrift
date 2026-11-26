using System;
using NeonDrift.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonDrift.UI
{
    /// <summary>Juicy button: hover grow + glow, press squash, click sound. Uses unscaled time so it works while paused.</summary>
    public class UIButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Action OnClick;
        public Graphic Glow;
        public bool Interactable = true;

        bool _hover, _pressed;
        float _scale = 1f;
        float _glow;

        public void OnPointerEnter(PointerEventData e) { _hover = true; }
        public void OnPointerExit(PointerEventData e) { _hover = false; _pressed = false; }
        public void OnPointerDown(PointerEventData e) { if (Interactable) _pressed = true; }
        public void OnPointerUp(PointerEventData e) { _pressed = false; }

        public void OnPointerClick(PointerEventData e)
        {
            if (!Interactable) return;
            Click();
        }

        /// <summary>Triggers the button as if clicked (keyboard shortcuts).</summary>
        public void Click()
        {
            AudioManager.PlaySfx(Sfx.Click);
            _scale = 0.86f;
            if (OnClick != null) OnClick();
        }

        /// <summary>Starts from a smaller scale and springs back (entrance animation).</summary>
        public void Pop(float fromScale)
        {
            _scale = fromScale;
            transform.localScale = new Vector3(_scale, _scale, 1f);
        }

        void OnDisable()
        {
            _hover = false;
            _pressed = false;
            _scale = 1f;
            transform.localScale = Vector3.one;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float target = !Interactable ? 1f : _pressed ? 0.92f : _hover ? 1.06f : 1f;
            _scale = Mathf.Lerp(_scale, target, 1f - Mathf.Exp(-dt * 18f));
            transform.localScale = new Vector3(_scale, _scale, 1f);
            if (Glow != null)
            {
                _glow = Mathf.Lerp(_glow, _hover && Interactable ? 1f : 0.35f, 1f - Mathf.Exp(-dt * 10f));
                Color c = Glow.color;
                c.a = _glow;
                Glow.color = c;
            }
        }
    }
}
