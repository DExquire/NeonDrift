using NeonDrift.Core;
using NeonDrift.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace NeonDrift.UI
{
    /// <summary>Title screen over the attract-mode city: play/continue, districts, settings, quit and paint garage.</summary>
    public class MainMenuScreen : UIScreen
    {
        readonly RectTransform _title;
        readonly Text _playLabel;
        readonly Text _stars;
        readonly Text _paintName;
        readonly Text _paintLock;
        readonly Image _swatch;
        readonly Image _swatchGlow;
        float _time;

        public MainMenuScreen(UIManager ui) : base(ui, "MainMenu")
        {
            Image shade = UIFactory.Image(Root, "Shade", SpriteGen.White, Palette.WithAlpha(Palette.Night, 0.6f));
            RectTransform srt = shade.rectTransform;
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = new Vector2(0f, 1f);
            srt.pivot = new Vector2(0f, 0.5f);
            srt.sizeDelta = new Vector2(820f, 0f);
            Image edge = UIFactory.Image(Root, "Edge", SpriteGen.White, Palette.WithAlpha(Palette.Magenta, 0.6f));
            edge.rectTransform.anchorMin = new Vector2(0f, 0f);
            edge.rectTransform.anchorMax = new Vector2(0f, 1f);
            edge.rectTransform.pivot = new Vector2(0f, 0.5f);
            edge.rectTransform.anchoredPosition = new Vector2(820f, 0f);
            edge.rectTransform.sizeDelta = new Vector2(4f, 0f);

            _title = UIFactory.Rect("Title", Root, new Vector2(0f, 1f), new Vector2(130f, -90f), new Vector2(700f, 380f));
            Text neon = UIFactory.Label(_title, "NEON", UIFactory.Title, 190, Palette.Magenta, TextAnchor.UpperLeft, new Vector2(0f, 1f), Vector2.zero, new Vector2(700f, 200f));
            UIFactory.Glow(neon, Palette.WithAlpha(Palette.Cyan, 0.8f), 4f);
            UIFactory.DropShadow(neon, 10f, 0.7f);
            Text drift = UIFactory.Label(_title, "DRIFT", UIFactory.Title, 190, Palette.Cyan, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(40f, -165f), new Vector2(700f, 200f));
            UIFactory.Glow(drift, Palette.WithAlpha(Palette.Magenta, 0.8f), 4f);
            UIFactory.DropShadow(drift, 10f, 0.7f);
            UIFactory.Label(Root, "ARCADE  DRIFT  SURVIVAL", UIFactory.Semi, 34, Palette.TextDim, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(140f, -480f), new Vector2(700f, 50f));

            Vector2 a = new Vector2(0f, 1f);
            Vector2 size = new Vector2(540f, 100f);
            UIButton play = UIFactory.Button(Root, "PLAY", a, new Vector2(140f, -560f), size, Palette.Magenta, () => UI.StartLevel(SaveSystem.Data.UnlockedLevel), SpriteGen.Play, 54);
            _playLabel = play.GetComponentInChildren<Text>();
            UIFactory.Button(Root, "DISTRICTS", a, new Vector2(140f, -680f), size, Palette.Cyan, () => UI.ShowLevelSelect(), SpriteGen.Grid);
            UIFactory.Button(Root, "SETTINGS", a, new Vector2(140f, -800f), size, Palette.Purple, () => UI.OpenSettings(this), SpriteGen.Gear);
            UIFactory.Button(Root, "QUIT", a, new Vector2(140f, -920f), size, Palette.Red, Quit, SpriteGen.Exit);

            // Stars total
            RectTransform starBox = UIFactory.Rect("Stars", Root, new Vector2(1f, 1f), new Vector2(-60f, -50f), new Vector2(300f, 80f));
            Image star = UIFactory.Image(starBox, "Star", SpriteGen.Star, Palette.Yellow);
            star.rectTransform.anchorMin = star.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            star.rectTransform.sizeDelta = new Vector2(70f, 70f);
            star.rectTransform.anchoredPosition = new Vector2(40f, 0f);
            UIFactory.Glow(star, Palette.WithAlpha(Palette.Orange, 0.6f), 3f);
            _stars = UIFactory.Label(starBox, "0", UIFactory.Title, 56, Palette.Text, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(90f, 0f), new Vector2(220f, 80f));
            UIFactory.DropShadow(_stars);

            // Paint garage
            RectTransform card = UIFactory.Panel(Root, "Garage", new Vector2(1f, 0f), new Vector2(-60f, 60f), new Vector2(600f, 230f), Palette.Cyan);
            UIFactory.Label(card, "PAINT", UIFactory.Title, 40, Palette.TextDim, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(400f, 50f));
            _swatchGlow = UIFactory.Image(card, "SwatchGlow", SpriteGen.GlowDot, Color.white);
            _swatchGlow.rectTransform.sizeDelta = new Vector2(170f, 170f);
            _swatchGlow.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            _swatch = UIFactory.Image(card, "Swatch", SpriteGen.Circle, Color.white);
            _swatch.rectTransform.sizeDelta = new Vector2(78f, 78f);
            _swatch.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            _paintName = UIFactory.Label(card, "", UIFactory.Body, 34, Palette.Text, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(420f, 44f));
            _paintLock = UIFactory.Label(card, "", UIFactory.Semi, 26, Palette.Yellow, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(420f, 34f));
            UIFactory.IconButton(card, SpriteGen.ChevronLeft, new Vector2(0f, 0.5f), new Vector2(30f, -10f), 84f, Palette.Cyan, () => CyclePaint(-1));
            UIFactory.IconButton(card, SpriteGen.ChevronRight, new Vector2(1f, 0.5f), new Vector2(-30f, -10f), 84f, Palette.Cyan, () => CyclePaint(1));

            RectTransform hints = UIFactory.Rect("Hints", Root, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(700f, 50f));
            UIFactory.KeyCap(hints, "ENTER", new Vector2(0f, 0.5f), new Vector2(150f, 0f), 44f);
            UIFactory.Label(hints, "Play", UIFactory.Semi, 28, Palette.TextDim, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(290f, 0f), new Vector2(120f, 44f));
            UIFactory.KeyCap(hints, "WASD", new Vector2(0f, 0.5f), new Vector2(400f, 0f), 44f);
            UIFactory.Label(hints, "Drive", UIFactory.Semi, 28, Palette.TextDim, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(530f, 0f), new Vector2(120f, 44f));
        }

        protected override void OnShow()
        {
            int next = SaveSystem.Data.UnlockedLevel;
            _playLabel.text = next > 0 ? "CONTINUE  " + (next + 1) : "PLAY";
            _stars.text = SaveSystem.TotalStars + " / " + LevelCatalog.Count * 3;
            RefreshPaint();
        }

        void CyclePaint(int dir)
        {
            SaveSystem.Data.Paint = (SaveSystem.Data.Paint + dir + PaintCatalog.Count) % PaintCatalog.Count;
            SaveSystem.Save();
            RefreshPaint();
        }

        void RefreshPaint()
        {
            int i = Mathf.Clamp(SaveSystem.Data.Paint, 0, PaintCatalog.Count - 1);
            bool unlocked = PaintCatalog.IsUnlocked(i);
            Color c = PaintCatalog.Colors[i];
            _swatch.color = unlocked ? c : new Color(0.3f, 0.3f, 0.35f);
            _swatchGlow.color = Palette.WithAlpha(c, unlocked ? 0.7f : 0.15f);
            _paintName.text = PaintCatalog.Names[i];
            _paintLock.text = unlocked ? "EQUIPPED" : "LOCKED  -  " + PaintCatalog.RequiredStars[i] + " stars needed";
            _paintLock.color = unlocked ? Palette.Lime : Palette.Yellow;
            Tweener.PopScale(_swatch.rectTransform, 0.6f, 0.35f);
        }

        static void Quit()
        {
            Application.Quit();
        }

        public override void Tick(float dt)
        {
            _time += dt;
            float pulse = 1f + Mathf.Sin(_time * 2.2f) * 0.015f;
            _title.localScale = new Vector3(pulse, pulse, 1f);
            _title.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_time * 0.9f) * 0.8f);
            if (GameInput.ConfirmPressed) UI.StartLevel(SaveSystem.Data.UnlockedLevel);
        }
    }
}
