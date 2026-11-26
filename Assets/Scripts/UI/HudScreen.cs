using NeonDrift.Core;
using NeonDrift.Gameplay;
using NeonDrift.Rendering;
using UnityEngine;
using UnityEngine.UI;

namespace NeonDrift.UI
{
    /// <summary>
    /// In-game HUD: score, drift combo, goal bar and timer, heat sirens, HP/nitro, speed, bust meter,
    /// objective arrow, countdown, banners, floating score popups, key hints and the level-1 tutorial.
    /// </summary>
    public class HudScreen : UIScreen
    {
        class Popup
        {
            public Text Text;
            public Vector3 World;
            public float Age;
            public float Life;
            public float Scale;
            public bool Active;
        }

        readonly Text _score, _multiplier, _chain, _district, _goalText, _timer, _speed, _countdown, _banner, _spotted, _arrowDistance, _tutorial, _nitroReady;
        readonly RectTransform _goalFill, _heatFill, _hpFill, _nitroFill, _graceFill, _bustFill;
        readonly CanvasGroup _combo, _bust, _bannerGroup, _hints, _tutorialGroup;
        readonly Image[] _sirens = new Image[5];
        readonly RectTransform _arrow;
        readonly Image _arrowImage;
        readonly Popup[] _popups = new Popup[18];
        readonly RectTransform _popupLayer;

        float _time, _bannerTimer, _countdownTimer, _hintTimer, _displayScore;
        float _lastMultiplierStep;
        int _shownScore = -1, _shownSpeed = -1, _shownSeconds = -1;
        float _goalTextTimer;
        int _tutorialStep;
        float _tutorialTimer;

        public HudScreen(UIManager ui) : base(ui, "HUD")
        {
            _popupLayer = UIFactory.Rect("Popups", Root);
            UIFactory.Stretch(_popupLayer);

            // Score (top-left)
            RectTransform scorePanel = UIFactory.Panel(Root, "Score", new Vector2(0f, 1f), new Vector2(40f, -36f), new Vector2(430f, 140f), Palette.Cyan);
            UIFactory.Label(scorePanel, "SCORE", UIFactory.Semi, 28, Palette.TextDim, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(28f, -14f), new Vector2(300f, 36f));
            _score = UIFactory.Label(scorePanel, "0", UIFactory.Title, 72, Palette.Text, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(28f, 8f), new Vector2(400f, 90f));
            UIFactory.DropShadow(_score);

            // Drift combo (above the car)
            RectTransform combo = UIFactory.Rect("Combo", Root, new Vector2(0.5f, 0.5f), new Vector2(0f, 270f), new Vector2(600f, 190f));
            combo.pivot = new Vector2(0.5f, 0.5f);
            _combo = combo.gameObject.AddComponent<CanvasGroup>();
            _multiplier = UIFactory.Label(combo, "x1.0", UIFactory.Title, 92, Palette.Magenta, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(600f, 100f));
            _multiplier.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _multiplier.rectTransform.anchoredPosition = new Vector2(0f, -50f);
            UIFactory.Glow(_multiplier, Palette.WithAlpha(Palette.Night, 0.9f), 4f);
            _chain = UIFactory.Label(combo, "", UIFactory.Title, 46, Palette.Cyan, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(600f, 60f));
            UIFactory.DropShadow(_chain);
            Image graceImg;
            _graceFill = UIFactory.Bar(combo, "Grace", new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(300f, 16f), Palette.Magenta, out graceImg);
            _combo.alpha = 0f;

            // Goal (top-centre)
            _district = UIFactory.Label(Root, "", UIFactory.Semi, 30, Palette.TextDim, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(800f, 40f));
            Image goalImg;
            _goalFill = UIFactory.Bar(Root, "Goal", new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(660f, 40f), Palette.Lime, out goalImg);
            _goalText = UIFactory.Label(Root, "", UIFactory.Title, 32, Palette.Text, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(660f, 40f));
            UIFactory.Glow(_goalText, Palette.WithAlpha(Palette.Night, 0.9f), 2f);
            _timer = UIFactory.Label(Root, "", UIFactory.Title, 58, Palette.Yellow, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(400f, 70f));
            UIFactory.DropShadow(_timer);

            // Pause + heat (top-right)
            UIFactory.IconButton(Root, SpriteGen.Pause, new Vector2(1f, 1f), new Vector2(-40f, -36f), 92f, Palette.Purple, () => UI.Pause());
            UIFactory.KeyCap(Root, "ESC", new Vector2(1f, 1f), new Vector2(-50f, -140f), 36f);
            RectTransform heat = UIFactory.Rect("Heat", Root, new Vector2(1f, 1f), new Vector2(-160f, -36f), new Vector2(390f, 130f));
            for (int i = 0; i < 5; i++)
            {
                Image s = UIFactory.Image(heat, "Siren" + i, SpriteGen.Siren, Color.white);
                s.rectTransform.anchorMin = s.rectTransform.anchorMax = new Vector2(0f, 1f);
                s.rectTransform.pivot = new Vector2(0f, 1f);
                s.rectTransform.sizeDelta = new Vector2(66f, 66f);
                s.rectTransform.anchoredPosition = new Vector2(i * 78f, 0f);
                _sirens[i] = s;
            }
            Image heatImg;
            _heatFill = UIFactory.Bar(heat, "HeatBar", new Vector2(0f, 1f), new Vector2(0f, -78f), new Vector2(378f, 16f), Palette.Red, out heatImg);
            _spotted = UIFactory.Label(heat, "SPOTTED!", UIFactory.Title, 32, Palette.Red, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, -100f), new Vector2(380f, 40f));

            // HP + nitro (bottom-left)
            Icon(SpriteGen.Heart, new Vector2(40f, 104f), Palette.Red);
            Image hpImg;
            _hpFill = UIFactory.Bar(Root, "HP", new Vector2(0f, 0f), new Vector2(110f, 104f), new Vector2(380f, 34f), Palette.Red, out hpImg);
            Icon(SpriteGen.Bolt, new Vector2(40f, 46f), Palette.Cyan);
            Image nitroImg;
            _nitroFill = UIFactory.Bar(Root, "Nitro", new Vector2(0f, 0f), new Vector2(110f, 46f), new Vector2(380f, 34f), Palette.Cyan, out nitroImg);
            _nitroReady = UIFactory.Label(Root, "NITRO READY  -  SHIFT", UIFactory.Title, 28, Palette.Cyan, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(112f, 146f), new Vector2(440f, 40f));

            // Speed (bottom-right)
            _speed = UIFactory.Label(Root, "0", UIFactory.Title, 104, Palette.Text, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-170f, 22f), new Vector2(300f, 120f));
            UIFactory.Glow(_speed, Palette.WithAlpha(Palette.Magenta, 0.7f), 3f);
            UIFactory.Label(Root, "KM/H", UIFactory.Semi, 34, Palette.TextDim, TextAnchor.LowerLeft, new Vector2(1f, 0f), new Vector2(-60f, 40f), new Vector2(100f, 44f));

            // Bust meter
            RectTransform bust = UIFactory.Rect("Bust", Root, new Vector2(0.5f, 0.5f), new Vector2(0f, -190f), new Vector2(420f, 90f));
            bust.pivot = new Vector2(0.5f, 0.5f);
            _bust = bust.gameObject.AddComponent<CanvasGroup>();
            Text bustLabel = UIFactory.Label(bust, "BUSTED", UIFactory.Title, 46, Palette.Red, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(420f, 56f));
            UIFactory.Glow(bustLabel, Palette.WithAlpha(Palette.Night, 0.9f), 3f);
            Image bustImg;
            _bustFill = UIFactory.Bar(bust, "BustBar", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(400f, 24f), Palette.Red, out bustImg);
            _bust.alpha = 0f;

            // Objective arrow
            _arrow = UIFactory.Rect("Arrow", Root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));
            _arrow.pivot = new Vector2(0.5f, 0.5f);
            _arrowImage = UIFactory.Image(_arrow, "Icon", SpriteGen.Arrow, Palette.Lime);
            UIFactory.Stretch(_arrowImage.rectTransform);
            UIFactory.Glow(_arrowImage, Palette.WithAlpha(Palette.Night, 0.9f), 3f);
            _arrowDistance = UIFactory.Label(Root, "", UIFactory.Title, 30, Palette.Lime, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 40f));
            _arrowDistance.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            UIFactory.DropShadow(_arrowDistance);

            // Countdown + banner
            _countdown = UIFactory.Label(Root, "", UIFactory.Title, 260, Palette.Text, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(800f, 300f));
            _countdown.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            UIFactory.Glow(_countdown, Palette.WithAlpha(Palette.Magenta, 0.9f), 6f);
            RectTransform banner = UIFactory.Rect("Banner", Root, new Vector2(0.5f, 0.5f), new Vector2(0f, 380f), new Vector2(1920f, 110f));
            banner.pivot = new Vector2(0.5f, 0.5f);
            _bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            Image stripe = UIFactory.Image(banner, "Stripe", SpriteGen.White, Palette.WithAlpha(Palette.Night, 0.7f));
            UIFactory.Stretch(stripe.rectTransform);
            _banner = UIFactory.Text(banner, "", UIFactory.Title, 70, Palette.Red, TextAnchor.MiddleCenter);
            UIFactory.Stretch(_banner.rectTransform);
            UIFactory.Glow(_banner, Palette.WithAlpha(Palette.Night, 1f), 4f);
            _bannerGroup.alpha = 0f;

            // Key hints
            RectTransform hints = UIFactory.Rect("Hints", Root, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(900f, 50f));
            _hints = hints.gameObject.AddComponent<CanvasGroup>();
            Hint(hints, "WASD", "Drive", 0f);
            Hint(hints, "SPACE", "Drift", 235f);
            Hint(hints, "SHIFT", "Nitro", 470f);
            Hint(hints, "ESC", "Pause", 705f);

            // Tutorial (district 1)
            RectTransform tut = UIFactory.Panel(Root, "Tutorial", new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(900f, 110f), Palette.Yellow);
            _tutorialGroup = tut.gameObject.AddComponent<CanvasGroup>();
            _tutorial = UIFactory.Text(tut, "", UIFactory.Body, 38, Palette.Text, TextAnchor.MiddleCenter);
            UIFactory.Stretch(_tutorial.rectTransform);
            _tutorialGroup.alpha = 0f;

            for (int i = 0; i < _popups.Length; i++)
            {
                Text t = UIFactory.Label(_popupLayer, "", UIFactory.Title, 46, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 70f));
                t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                UIFactory.Glow(t, Palette.WithAlpha(Palette.Night, 0.9f), 3f);
                t.gameObject.SetActive(false);
                _popups[i] = new Popup { Text = t };
            }
        }

        void Icon(Sprite sprite, Vector2 pos, Color color)
        {
            Image img = UIFactory.Image(Root, "Icon", sprite, color);
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = pos - new Vector2(0f, 8f);
            rt.sizeDelta = new Vector2(52f, 52f);
        }

        void Hint(RectTransform parent, string key, string label, float x)
        {
            RectTransform cap = UIFactory.KeyCap(parent, key, new Vector2(0f, 0.5f), new Vector2(x, 0f), 44f);
            UIFactory.Label(parent, label, UIFactory.Semi, 28, Palette.TextDim, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(x + cap.sizeDelta.x + 12f, 0f), new Vector2(140f, 44f));
        }

        protected override void OnShow()
        {
            GameSession s = UI.Session;
            _district.text = "DISTRICT " + (s.LevelIndex + 1) + "  -  " + s.Level.Name.ToUpperInvariant();
            _displayScore = 0f;
            _shownScore = _shownSpeed = _shownSeconds = -1;
            _hintTimer = 0f;
            _bannerTimer = 0f;
            _bannerGroup.alpha = 0f;
            _countdown.text = "";
            _combo.alpha = 0f;
            _bust.alpha = 0f;
            _tutorialStep = s.LevelIndex == 0 ? 0 : -1;
            _tutorialTimer = 0f;
            _hints.alpha = 1f;
            for (int i = 0; i < _popups.Length; i++) { _popups[i].Active = false; _popups[i].Text.gameObject.SetActive(false); }
            ShowBanner(s.Level.GoalTitle, Palette.Cyan);
        }

        // ---------------- events from the session ----------------

        public void ShowCountdown(int value)
        {
            _countdown.text = value > 0 ? value.ToString() : "GO!";
            _countdown.color = value > 0 ? Palette.Text : Palette.Lime;
            _countdownTimer = value > 0 ? 0.75f : 0.9f;
            Tweener.PopScale(_countdown.rectTransform, 1.8f, 0.4f);
        }

        public void ShowBanner(string text, Color color)
        {
            _banner.text = text;
            _banner.color = color;
            _bannerTimer = 2.2f;
            Tweener.PopScale(_banner.rectTransform, 0.6f, 0.4f);
        }

        public void ShowPopup(string text, Vector3 world, Color color, float scale)
        {
            Popup p = _popups[0];
            for (int i = 0; i < _popups.Length; i++)
            {
                if (!_popups[i].Active) { p = _popups[i]; break; }
                if (_popups[i].Age > p.Age) p = _popups[i];
            }
            p.Active = true;
            p.World = world;
            p.Age = 0f;
            p.Life = 1.3f;
            p.Scale = scale;
            p.Text.text = text;
            p.Text.color = color;
            p.Text.gameObject.SetActive(true);
        }

        // ---------------- per frame ----------------

        public override void Tick(float dt)
        {
            GameSession s = UI.Session;
            if (s.Player == null) return;
            _time += dt;
            float gdt = Time.deltaTime;

            _displayScore = Mathf.Lerp(_displayScore, s.Score, 1f - Mathf.Exp(-dt * 10f));
            if (Mathf.Abs(_displayScore - s.Score) < 1f) _displayScore = s.Score;
            int scoreInt = Mathf.RoundToInt(_displayScore);
            if (scoreInt != _shownScore) { _shownScore = scoreInt; _score.text = LevelDef.Format(scoreInt); }

            UpdateCombo(s, dt);

            UIFactory.SetBar(_goalFill, s.GoalProgress01);
            _goalTextTimer -= dt;
            if (_goalTextTimer <= 0f) { _goalTextTimer = 0.1f; _goalText.text = s.GoalProgressText; }
            float left = s.TimeLeft;
            if (left >= 0f)
            {
                int secs = Mathf.CeilToInt(left);
                if (secs != _shownSeconds) { _shownSeconds = secs; _timer.text = (secs / 60).ToString("00") + ":" + (secs % 60).ToString("00"); }
                bool urgent = left < 10f && s.Current == GameSession.State.Playing;
                _timer.color = urgent ? Palette.Red : Palette.Yellow;
                float pulse = urgent ? 1f + Mathf.Abs(Mathf.Sin(_time * 6f)) * 0.12f : 1f;
                _timer.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
            }
            else if (_shownSeconds != -2) { _shownSeconds = -2; _timer.text = ""; }

            int level = s.Heat.Level;
            bool flash = Mathf.Repeat(_time * 3f, 1f) < 0.5f;
            for (int i = 0; i < _sirens.Length; i++)
                _sirens[i].color = i < level ? (((i % 2 == 0) == flash) ? Palette.Red : Palette.PoliceBlue) : new Color(1f, 1f, 1f, 0.15f);
            UIFactory.SetBar(_heatFill, s.Heat.LevelProgress);
            _spotted.enabled = s.Spotted && flash;

            UIFactory.SetBar(_hpFill, s.PlayerHealth.Health01);
            UIFactory.SetBar(_nitroFill, s.Player.Nitro01);
            _nitroReady.enabled = s.Player.Nitro01 > 0.5f && !s.Player.NitroActive && Mathf.Repeat(_time * 1.5f, 1f) < 0.7f;
            int kmh = Mathf.RoundToInt(s.Player.Speed * 3.6f);
            if (kmh != _shownSpeed) { _shownSpeed = kmh; _speed.text = kmh.ToString(); }

            float bust = s.BustProgress01;
            _bust.alpha = Mathf.MoveTowards(_bust.alpha, bust > 0.01f ? 1f : 0f, dt * 5f);
            UIFactory.SetBar(_bustFill, bust);

            UpdateArrow(s);

            if (_countdownTimer > 0f)
            {
                _countdownTimer -= dt;
                if (_countdownTimer <= 0f) _countdown.text = "";
            }
            if (_bannerTimer > 0f) _bannerTimer -= dt;
            _bannerGroup.alpha = Mathf.MoveTowards(_bannerGroup.alpha, _bannerTimer > 0f ? 1f : 0f, dt * 4f);

            _hintTimer += gdt;
            _hints.alpha = Mathf.MoveTowards(_hints.alpha, _hintTimer < 12f && _tutorialStep < 0 ? 1f : 0f, dt * 0.8f);
            UpdateTutorial(s, gdt);
            UpdatePopups(dt);
        }

        void UpdateCombo(GameSession s, float dt)
        {
            Vehicle.DriftScorer d = s.Drift;
            bool show = d.ChainActive;
            _combo.alpha = Mathf.MoveTowards(_combo.alpha, show ? 1f : 0f, dt * (show ? 8f : 3f));
            if (!show) { _lastMultiplierStep = 1f; return; }
            _multiplier.text = "x" + d.Multiplier.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            _chain.text = "DRIFT  " + LevelDef.Format(d.ChainPoints);
            _multiplier.color = Color.Lerp(Palette.Magenta, Palette.Yellow, d.Multiplier / DriftScorerMax);
            UIFactory.SetBar(_graceFill, d.Grace01);
            float step = Mathf.Floor(d.Multiplier);
            if (step > _lastMultiplierStep)
            {
                _lastMultiplierStep = step;
                Tweener.PopScale(_multiplier.rectTransform, 1.45f, 0.3f);
            }
            float wobble = d.Angle01 * Mathf.Sin(_time * 30f) * 2f;
            _multiplier.rectTransform.localRotation = Quaternion.Euler(0f, 0f, wobble);
        }

        static float DriftScorerMax { get { return Vehicle.DriftScorer.MaxMultiplier; } }

        void UpdateArrow(GameSession s)
        {
            Camera cam = CameraRig.Instance != null ? CameraRig.Instance.Cam : null;
            bool show = s.HasObjectiveMarker && cam != null;
            _arrow.gameObject.SetActive(show);
            _arrowDistance.gameObject.SetActive(show);
            if (!show) return;

            Vector3 sp = cam.WorldToScreenPoint(s.ObjectiveMarker + Vector3.up * 2f);
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 p = new Vector2(sp.x, sp.y);
            if (sp.z < 0f) p = center - (p - center) * 1000f;
            float margin = Mathf.Min(Screen.width, Screen.height) * 0.09f;
            bool onScreen = sp.z > 0f && p.x > margin && p.x < Screen.width - margin && p.y > margin && p.y < Screen.height - margin * 1.6f;

            Vector2 screenPos;
            float angle;
            if (onScreen)
            {
                screenPos = p + new Vector2(0f, margin * 0.8f + Mathf.Sin(_time * 5f) * 10f);
                angle = 180f;
            }
            else
            {
                Vector2 dir = (p - center).normalized;
                float sx = (Screen.width * 0.5f - margin) / Mathf.Max(0.001f, Mathf.Abs(dir.x));
                float sy = (Screen.height * 0.5f - margin * 1.6f) / Mathf.Max(0.001f, Mathf.Abs(dir.y));
                screenPos = center + dir * Mathf.Min(sx, sy);
                angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            }
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screenPos, null, out local);
            _arrow.anchoredPosition = local;
            _arrow.localRotation = Quaternion.Euler(0f, 0f, angle);
            _arrowDistance.rectTransform.anchoredPosition = local + new Vector2(0f, onScreen ? 60f : -62f);
            float dist = Vector3.Distance(s.Player.transform.position, s.ObjectiveMarker);
            _arrowDistance.text = Mathf.RoundToInt(dist) + " m";
            _arrowImage.color = s.Level.Goal == GoalType.Escape ? Palette.Lime : Palette.Yellow;
        }

        void UpdateTutorial(GameSession s, float dt)
        {
            if (_tutorialStep < 0)
            {
                _tutorialGroup.alpha = Mathf.MoveTowards(_tutorialGroup.alpha, 0f, dt * 3f);
                return;
            }
            if (s.Current != GameSession.State.Playing) return;
            _tutorialGroup.alpha = Mathf.MoveTowards(_tutorialGroup.alpha, 1f, dt * 3f);
            float pulse = 1f + Mathf.Sin(_time * 5f) * 0.03f;
            _tutorialGroup.transform.localScale = new Vector3(pulse, pulse, 1f);
            _tutorialTimer += dt;
            switch (_tutorialStep)
            {
                case 0:
                    _tutorial.text = "Hold  W / UP  to accelerate";
                    if (s.Player.Speed > 14f) NextTutorialStep();
                    break;
                case 1:
                    _tutorial.text = "Steer with  A / D  and hold  SPACE  to drift";
                    if (s.Drift.TotalMeters > 40f) NextTutorialStep();
                    break;
                case 2:
                    _tutorial.text = "Drifting builds the combo and fills NITRO - hold  SHIFT";
                    if (s.Player.NitroActive || _tutorialTimer > 12f) NextTutorialStep();
                    break;
                case 3:
                    _tutorial.text = "Smash props for points. Don't stop near cops or you'll be BUSTED!";
                    if (_tutorialTimer > 6f) NextTutorialStep();
                    break;
                default:
                    _tutorialStep = -1;
                    break;
            }
        }

        void NextTutorialStep()
        {
            _tutorialStep++;
            _tutorialTimer = 0f;
            Audio.AudioManager.PlaySfx(Audio.Sfx.Star, 0.6f);
            Tweener.PopScale(_tutorial.rectTransform, 1.2f, 0.3f);
        }

        void UpdatePopups(float dt)
        {
            Camera cam = CameraRig.Instance != null ? CameraRig.Instance.Cam : null;
            if (cam == null) return;
            for (int i = 0; i < _popups.Length; i++)
            {
                Popup p = _popups[i];
                if (!p.Active) continue;
                p.Age += dt;
                float t = p.Age / p.Life;
                if (t >= 1f)
                {
                    p.Active = false;
                    p.Text.gameObject.SetActive(false);
                    continue;
                }
                Vector3 sp = cam.WorldToScreenPoint(p.World);
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_popupLayer, new Vector2(sp.x, sp.y), null, out local);
                p.Text.rectTransform.anchoredPosition = local + new Vector2(0f, Ease.OutCubic(t) * 120f);
                float s = p.Scale * (t < 0.18f ? Mathf.LerpUnclamped(0.3f, 1f, Ease.OutBack(t / 0.18f)) : 1f);
                p.Text.rectTransform.localScale = new Vector3(s, s, 1f);
                Color c = p.Text.color;
                c.a = 1f - Mathf.SmoothStep(0.65f, 1f, t);
                p.Text.color = c;
            }
        }
    }
}
