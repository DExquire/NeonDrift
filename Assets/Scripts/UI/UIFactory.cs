using System;
using NeonDrift.Core;
using UnityEngine;
using UnityEngine.UI;

namespace NeonDrift.UI
{
    /// <summary>Helpers that build the neon uGUI widgets in code (legacy Text with bundled fonts).</summary>
    public static class UIFactory
    {
        public static Font Title { get; private set; }
        public static Font Body { get; private set; }
        public static Font Semi { get; private set; }

        public static void LoadFonts()
        {
            Title = Resources.Load<Font>("Fonts/LilitaOne-Regular");
            Body = Resources.Load<Font>("Fonts/Fredoka-Bold");
            Semi = Resources.Load<Font>("Fonts/Fredoka-SemiBold");
            Font fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (Title == null) Title = fallback;
            if (Body == null) Body = fallback;
            if (Semi == null) Semi = Body;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Rect anchored at a single point (anchor = pivot) with a fixed size.</summary>
        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform rt = Rect(name, parent);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color)
        {
            RectTransform rt = Rect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sprite != null && sprite.border.sqrMagnitude > 0f ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        public static Image FullScreen(Transform parent, string name, Sprite sprite, Color color)
        {
            Image img = Image(parent, name, sprite, color);
            Stretch(img.rectTransform);
            return img;
        }

        public static Text Text(Transform parent, string text, Font font, int size, Color color, TextAnchor anchor)
        {
            RectTransform rt = Rect("Text", parent);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Text Label(Transform parent, string text, Font font, int size, Color color, TextAnchor anchor, Vector2 anchorPoint, Vector2 position, Vector2 boxSize)
        {
            Text t = Text(parent, text, font, size, color, anchor);
            RectTransform rt = t.rectTransform;
            rt.anchorMin = anchorPoint;
            rt.anchorMax = anchorPoint;
            rt.pivot = anchorPoint;
            rt.anchoredPosition = position;
            rt.sizeDelta = boxSize;
            return t;
        }

        public static void Glow(Graphic g, Color color, float distance = 3f)
        {
            Outline o = g.gameObject.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(distance, -distance);
        }

        public static void DropShadow(Graphic g, float distance = 4f, float alpha = 0.6f)
        {
            Shadow s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, alpha);
            s.effectDistance = new Vector2(distance * 0.5f, -distance);
        }

        /// <summary>Dark translucent panel with a neon outline and outer glow.</summary>
        public static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color neon)
        {
            RectTransform root = Rect(name, parent, anchor, position, size);
            Image glow = Image(root, "Glow", SpriteGen.SoftGlow, Palette.WithAlpha(neon, 0.35f));
            Stretch(glow.rectTransform, -40f);
            Image fill = Image(root, "Fill", SpriteGen.RoundedRect, Palette.Panel);
            Stretch(fill.rectTransform);
            Image outline = Image(root, "Outline", SpriteGen.RoundedOutline, Palette.WithAlpha(neon, 0.9f));
            Stretch(outline.rectTransform);
            return root;
        }

        public static UIButton Button(Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, Color color, Action onClick, Sprite icon = null, int fontSize = 46)
        {
            RectTransform root = Rect(label + "Button", parent, anchor, position, size);
            Image glow = Image(root, "Glow", SpriteGen.SoftGlow, Palette.WithAlpha(color, 0.35f));
            Stretch(glow.rectTransform, -34f);
            Image fill = Image(root, "Fill", SpriteGen.RoundedRect, Color.Lerp(Palette.Panel, color, 0.22f));
            Stretch(fill.rectTransform);
            fill.raycastTarget = true;
            Image outline = Image(root, "Outline", SpriteGen.RoundedOutline, color);
            Stretch(outline.rectTransform);

            float textOffset = 0f;
            if (icon != null)
            {
                float s = size.y * 0.5f;
                Image ic = Image(root, "Icon", icon, Color.white);
                RectTransform irt = ic.rectTransform;
                irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = new Vector2(s, s);
                irt.anchoredPosition = new Vector2(size.y * 0.62f, 0f);
                textOffset = string.IsNullOrEmpty(label) ? 0f : size.y * 0.45f;
                if (string.IsNullOrEmpty(label))
                {
                    irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
                    irt.anchoredPosition = Vector2.zero;
                }
            }
            if (!string.IsNullOrEmpty(label))
            {
                Text t = Text(root, label, Title, fontSize, Palette.Text, TextAnchor.MiddleCenter);
                Stretch(t.rectTransform);
                t.rectTransform.offsetMin = new Vector2(textOffset, 0f);
                DropShadow(t, 4f, 0.5f);
            }

            UIButton b = root.gameObject.AddComponent<UIButton>();
            b.OnClick = onClick;
            b.Glow = glow;
            return b;
        }

        public static UIButton IconButton(Transform parent, Sprite icon, Vector2 anchor, Vector2 position, float size, Color color, Action onClick)
        {
            return Button(parent, "", anchor, position, new Vector2(size, size), color, onClick, icon);
        }

        /// <summary>Horizontal bar: returns the fill rect (anchorMax.x drives the value).</summary>
        public static RectTransform Bar(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color, out Image fillImage)
        {
            RectTransform root = Rect(name, parent, anchor, position, size);
            Image bg = Image(root, "Bg", SpriteGen.RoundedRect, new Color(0f, 0f, 0f, 0.55f));
            Stretch(bg.rectTransform);
            RectTransform fillArea = Rect("FillArea", root);
            Stretch(fillArea, 4f);
            fillImage = Image(fillArea, "Fill", SpriteGen.RoundedRect, color);
            RectTransform fill = fillImage.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image outline = Image(root, "Outline", SpriteGen.RoundedOutline, Palette.WithAlpha(color, 0.8f));
            Stretch(outline.rectTransform);
            return fill;
        }

        public static void SetBar(RectTransform fill, float value)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        }

        public static NeonSlider Slider(Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            RectTransform root = Rect("Slider", parent, anchor, position, size);
            Image hit = Image(root, "Hit", SpriteGen.White, new Color(0f, 0f, 0f, 0f));
            Stretch(hit.rectTransform, -14f);
            hit.raycastTarget = true;
            Image track = Image(root, "Track", SpriteGen.RoundedRect, new Color(0f, 0f, 0f, 0.6f));
            Stretch(track.rectTransform);
            Image fill = Image(track.rectTransform, "Fill", SpriteGen.RoundedRect, color);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;
            Image knob = Image(track.rectTransform, "Knob", SpriteGen.Circle, Color.white);
            knob.rectTransform.sizeDelta = new Vector2(size.y * 1.8f, size.y * 1.8f);
            Glow(knob, Palette.WithAlpha(color, 0.8f), 3f);
            NeonSlider s = root.gameObject.AddComponent<NeonSlider>();
            s.Track = track.rectTransform;
            s.Fill = fill.rectTransform;
            s.Knob = knob.rectTransform;
            return s;
        }

        /// <summary>Rounded "keycap" with a key label, used for control hints.</summary>
        public static RectTransform KeyCap(Transform parent, string key, Vector2 anchor, Vector2 position, float height)
        {
            float width = Mathf.Max(height, key.Length * height * 0.42f + height * 0.5f);
            RectTransform root = Rect("Key_" + key, parent, anchor, position, new Vector2(width, height));
            Image bg = Image(root, "Bg", SpriteGen.RoundedRect, new Color(0.95f, 0.92f, 1f, 0.95f));
            Stretch(bg.rectTransform);
            Text t = Text(root, key, Body, Mathf.RoundToInt(height * 0.5f), Palette.Night, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform);
            return root;
        }
    }
}
