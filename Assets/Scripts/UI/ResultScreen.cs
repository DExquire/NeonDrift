using NeonDrift.Audio;
using NeonDrift.Core;
using NeonDrift.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace NeonDrift.UI
{
    /// <summary>Win / lose panel: animated stars, score count-up, run stats, confetti and next/retry actions.</summary>
    public class ResultScreen : UIScreen
    {
        class Confetti
        {
            public RectTransform Rect;
            public Vector2 Velocity;
            public float Spin;
        }

        readonly RectTransform _panel;
        readonly Image _panelOutline, _panelGlow;
        readonly Text _title, _subtitle, _score, _best, _stats;
        readonly Image[] _stars = new Image[3];
        readonly Image[] _starSlots = new Image[3];
        readonly UIButton _next, _retry, _levels, _menu;
        readonly Confetti[] _confetti = new Confetti[60];
        readonly RectTransform _confettiLayer;
        LevelResult _result;
        float _scoreAnim, _time;
        bool _confettiActive;

        public ResultScreen(UIManager ui) : base(ui, "Result")
        {
            UIFactory.FullScreen(Root, "Dim", SpriteGen.White, Palette.WithAlpha(Palette.Night, 0.68f));
            _confettiLayer = UIFactory.Rect("Confetti", Root);
            UIFactory.Stretch(_confettiLayer);

            _panel = UIFactory.Panel(Root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 940f), Palette.Lime);
            _panelGlow = _panel.Find("Glow").GetComponent<Image>();
            _panelOutline = _panel.Find("Outline").GetComponent<Image>();
            _title = UIFactory.Label(_panel, "", UIFactory.Title, 84, Palette.Text, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(900f, 110f));
            UIFactory.DropShadow(_title, 8f);
            _subtitle = UIFactory.Label(_panel, "", UIFactory.Semi, 32, Palette.TextDim, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(900f, 44f));

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 190f;
                float y = i == 1 ? -270f : -295f;
                float size = i == 1 ? 170f : 140f;
                _starSlots[i] = StarImage("Slot" + i, x, y, size, new Color(1f, 1f, 1f, 0.12f));
                _stars[i] = StarImage("Star" + i, x, y, size, Palette.Yellow);
                UIFactory.Glow(_stars[i], Palette.WithAlpha(Palette.Orange, 0.8f), 4f);
            }

            UIFactory.Label(_panel, "SCORE", UIFactory.Semi, 30, Palette.TextDim, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -390f), new Vector2(600f, 40f));
            _score = UIFactory.Label(_panel, "0", UIFactory.Title, 96, Palette.Text, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -425f), new Vector2(800f, 110f));
            UIFactory.Glow(_score, Palette.WithAlpha(Palette.Magenta, 0.7f), 4f);
            _best = UIFactory.Label(_panel, "NEW BEST!", UIFactory.Title, 40, Palette.Yellow, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(300f, -440f), new Vector2(260f, 50f));
            _best.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _best.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            _stats = UIFactory.Label(_panel, "", UIFactory.Body, 32, Palette.Text, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -560f), new Vector2(860f, 200f));
            _stats.lineSpacing = 1.15f;

            Vector2 a = new Vector2(0.5f, 0f);
            Vector2 size2 = new Vector2(280f, 96f);
            _next = UIFactory.Button(_panel, "NEXT", a, Vector2.zero, size2, Palette.Lime, () => UI.StartLevel(_result.LevelIndex + 1), SpriteGen.Play);
            _retry = UIFactory.Button(_panel, "RETRY", a, Vector2.zero, size2, Palette.Yellow, () => UI.StartLevel(_result.LevelIndex), SpriteGen.Restart);
            _levels = UIFactory.Button(_panel, "DISTRICTS", a, Vector2.zero, size2, Palette.Cyan, () => UI.ShowLevelSelect(), SpriteGen.Grid, 40);
            _menu = UIFactory.Button(_panel, "MENU", a, Vector2.zero, size2, Palette.Red, () => UI.ShowMainMenu(), SpriteGen.Home);

            for (int i = 0; i < _confetti.Length; i++)
            {
                Image img = UIFactory.Image(_confettiLayer, "C", SpriteGen.White, Palette.NeonSet[i % Palette.NeonSet.Length]);
                img.rectTransform.sizeDelta = new Vector2(14f, 26f);
                img.gameObject.SetActive(false);
                _confetti[i] = new Confetti { Rect = img.rectTransform };
            }
        }

        Image StarImage(string name, float x, float y, float size, Color color)
        {
            Image img = UIFactory.Image(_panel, name, SpriteGen.Star, color);
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(size, size);
            return img;
        }

        public void Present(LevelResult result)
        {
            _result = result;
            Show();
        }

        protected override void OnShow()
        {
            LevelResult r = _result;
            LevelDef def = LevelCatalog.Get(r.LevelIndex);
            Color accent = r.Won ? Palette.Lime : Palette.Red;
            _panelOutline.color = accent;
            _panelGlow.color = Palette.WithAlpha(accent, 0.35f);
            _title.text = r.Won ? "DISTRICT CLEARED" : r.Reason + "!";
            _title.color = r.Won ? Palette.Lime : Palette.Red;
            _subtitle.text = "DISTRICT " + (r.LevelIndex + 1) + "  -  " + def.Name.ToUpperInvariant() + "   |   BEST " + LevelDef.Format(SaveSystem.Data.BestScores[r.LevelIndex]);
            int secs = Mathf.RoundToInt(r.Time);
            _stats.text = "DRIFT  " + LevelDef.Format(r.DriftMeters) + " m      BEST COMBO  x" + r.BestMultiplier.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) +
                          "\nPROPS SMASHED  " + r.PropsSmashed + "      COPS WRECKED  " + r.CopsWrecked +
                          "\nTIME  " + (secs / 60) + ":" + (secs % 60).ToString("00");
            _best.gameObject.SetActive(false);
            _scoreAnim = 0f;
            _score.text = "0";

            for (int i = 0; i < 3; i++)
            {
                _stars[i].gameObject.SetActive(false);
                if (i < r.Stars)
                {
                    int idx = i;
                    Tweener.Run(_stars[i], 0.01f, t => { }, () =>
                    {
                        _stars[idx].gameObject.SetActive(true);
                        Tweener.PopScale(_stars[idx].rectTransform, 2.2f, 0.45f);
                        AudioManager.PlaySfx(Sfx.Star, 0.8f, 1f + idx * 0.12f);
                    }, 0.45f + i * 0.35f);
                }
            }

            bool hasNext = r.Won && r.LevelIndex + 1 < LevelCatalog.Count;
            _next.gameObject.SetActive(hasNext);
            _menu.gameObject.SetActive(!hasNext);
            UIButton first = hasNext ? _next : _retry;
            UIButton second = hasNext ? _retry : _levels;
            UIButton third = hasNext ? _levels : _menu;
            Place(first, -300f);
            Place(second, 0f);
            Place(third, 300f);

            _confettiActive = r.Won;
            for (int i = 0; i < _confetti.Length; i++)
            {
                Confetti c = _confetti[i];
                c.Rect.gameObject.SetActive(r.Won);
                if (!r.Won) continue;
                c.Rect.anchoredPosition = new Vector2(Random.Range(-300f, 300f), Random.Range(-100f, 200f));
                c.Velocity = new Vector2(Random.Range(-700f, 700f), Random.Range(500f, 1300f));
                c.Spin = Random.Range(-720f, 720f);
            }
        }

        void Place(UIButton b, float x)
        {
            RectTransform rt = (RectTransform)b.transform;
            rt.anchoredPosition = new Vector2(x, 40f);
            rt.pivot = new Vector2(0.5f, 0f);
            b.gameObject.SetActive(true);
            b.Pop(0.6f);
        }

        public override void Tick(float dt)
        {
            if (_result == null) return;
            _time += dt;
            if (_scoreAnim < 1f)
            {
                _scoreAnim = Mathf.Min(1f, _scoreAnim + dt / 1.2f);
                _score.text = LevelDef.Format(_result.Score * Ease.OutCubic(_scoreAnim));
                if (_scoreAnim >= 1f && _result.NewBest)
                {
                    _best.gameObject.SetActive(true);
                    AudioManager.PlaySfx(Sfx.Star, 0.9f, 1.4f);
                }
            }
            if (_best.gameObject.activeSelf)
            {
                float p = 1f + Mathf.Sin(_time * 6f) * 0.06f;
                _best.rectTransform.localScale = new Vector3(p, p, 1f);
            }

            if (_confettiActive)
            {
                for (int i = 0; i < _confetti.Length; i++)
                {
                    Confetti c = _confetti[i];
                    c.Velocity += new Vector2(0f, -1400f) * dt;
                    c.Velocity.x *= 1f - dt * 0.8f;
                    c.Rect.anchoredPosition += c.Velocity * dt;
                    c.Rect.localRotation = Quaternion.Euler(0f, 0f, c.Rect.localEulerAngles.z + c.Spin * dt);
                }
            }

            if (GameInput.ConfirmPressed) (_next.gameObject.activeSelf ? _next : _retry).Click();
            if (GameInput.RestartPressed) _retry.Click();
        }
    }
}
