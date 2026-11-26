using NeonDrift.Core;
using UnityEngine;

namespace NeonDrift.UI
{
    /// <summary>Base for full-screen UI pages: owns a root with a CanvasGroup and animated show/hide.</summary>
    public abstract class UIScreen
    {
        public RectTransform Root { get; private set; }
        public CanvasGroup Group { get; private set; }
        public bool Visible { get; private set; }

        protected readonly UIManager UI;

        protected UIScreen(UIManager ui, string name)
        {
            UI = ui;
            Root = UIFactory.Rect(name, ui.ScreenLayer);
            UIFactory.Stretch(Root);
            Group = Root.gameObject.AddComponent<CanvasGroup>();
            Root.gameObject.SetActive(false);
        }

        public void Show()
        {
            Visible = true;
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            Group.blocksRaycasts = true;
            Group.interactable = true;
            Group.alpha = 0f;
            Tweener.Fade(Group, 1f, 0.22f);
            Tweener.PopScale(Root, 0.97f, 0.3f);
            OnShow();
        }

        public void Hide()
        {
            if (!Visible) return;
            Visible = false;
            Group.blocksRaycasts = false;
            Group.interactable = false;
            Tweener.Fade(Group, 0f, 0.16f, () => { if (!Visible) Root.gameObject.SetActive(false); });
            OnHide();
        }

        /// <summary>Immediately hidden without animation (used under screen transitions).</summary>
        public void HideInstant()
        {
            Visible = false;
            Tweener.Cancel(Group);
            Tweener.Cancel(Root);
            Group.alpha = 0f;
            Root.localScale = Vector3.one;
            Root.gameObject.SetActive(false);
            OnHide();
        }

        public virtual void Tick(float dt) { }
        protected virtual void OnShow() { }
        protected virtual void OnHide() { }
    }
}
