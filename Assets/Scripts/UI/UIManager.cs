using System;
using System.Collections.Generic;
using NeonDrift.Core;
using NeonDrift.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

namespace NeonDrift.UI
{
    /// <summary>Builds the canvas, owns every screen and the navigation flow (with fade transitions), cursor and overlays.</summary>
    public class UIManager : MonoBehaviour
    {
        public GameSession Session { get; private set; }
        public RectTransform ScreenLayer { get; private set; }

        MainMenuScreen _menu;
        LevelSelectScreen _levels;
        SettingsScreen _settings;
        HudScreen _hud;
        PauseScreen _pause;
        ResultScreen _result;
        readonly List<UIScreen> _screens = new List<UIScreen>();
        UIScreen _settingsReturn;

        Image _fader;
        Image _damage;
        float _damageAlpha;
        bool _transitioning;

        public void Init(GameSession session)
        {
            Session = session;
            UIFactory.LoadFonts();
            BuildCanvas();

            _menu = Add(new MainMenuScreen(this));
            _levels = Add(new LevelSelectScreen(this));
            _hud = Add(new HudScreen(this));
            _pause = Add(new PauseScreen(this));
            _result = Add(new ResultScreen(this));
            _settings = Add(new SettingsScreen(this));

            session.Popup += (text, pos, color, scale) => _hud.ShowPopup(text, pos, color, scale);
            session.Banner += (text, color) => _hud.ShowBanner(text, color);
            session.CountdownTick += v => _hud.ShowCountdown(v);
            session.PlayerHit += amount => _damageAlpha = Mathf.Clamp(_damageAlpha + amount / 30f, 0f, 0.8f);
            session.LevelEnded += OnLevelEnded;

            session.ShowAttract();
            _menu.Show();
            SetCursor(true);
        }

        T Add<T>(T screen) where T : UIScreen
        {
            _screens.Add(screen);
            return screen;
        }

        void BuildCanvas()
        {
            GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.layer = 5;
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            Transform root = canvasGo.transform;

            // Post-like overlays sit under the screens: vignette, subtle scanlines and the red damage flash.
            UIFactory.FullScreen(root, "Vignette", SpriteGen.Vignette, new Color(0.03f, 0f, 0.08f, 0.85f));
            Image scan = UIFactory.FullScreen(root, "Scanlines", SpriteGen.Scanlines, new Color(0f, 0f, 0f, 0.12f));
            scan.type = Image.Type.Tiled;
            _damage = UIFactory.FullScreen(root, "Damage", SpriteGen.Vignette, new Color(1f, 0.1f, 0.25f, 0f));

            ScreenLayer = UIFactory.Rect("Screens", root);
            UIFactory.Stretch(ScreenLayer);

            _fader = UIFactory.FullScreen(root, "Fader", SpriteGen.White, new Color(Palette.Night.r, Palette.Night.g, Palette.Night.b, 0f));

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                es.AddComponent<InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        // ---------------- navigation ----------------

        void Transition(Action middle)
        {
            if (_transitioning) return;
            _transitioning = true;
            _fader.raycastTarget = true;
            Tweener.Run(_fader, 0.28f, t => SetFade(t), () =>
            {
                middle();
                Tweener.Run(_fader, 0.35f, t => SetFade(1f - t), () =>
                {
                    _fader.raycastTarget = false;
                    _transitioning = false;
                });
            });
        }

        void SetFade(float a)
        {
            Color c = _fader.color;
            c.a = a;
            _fader.color = c;
        }

        void HideAll()
        {
            for (int i = 0; i < _screens.Count; i++) _screens[i].HideInstant();
        }

        public void ShowMainMenu()
        {
            if (Session.Current == GameSession.State.Menu)
            {
                HideAll();
                _menu.Show();
                return;
            }
            Transition(() =>
            {
                HideAll();
                Session.ShowAttract();
                _menu.Show();
                SetCursor(true);
            });
        }

        public void ShowLevelSelect()
        {
            if (Session.Current == GameSession.State.Menu)
            {
                _menu.Hide();
                _levels.Show();
                return;
            }
            Transition(() =>
            {
                HideAll();
                Session.ShowAttract();
                _levels.Show();
                SetCursor(true);
            });
        }

        public void StartLevel(int index)
        {
            if (index > SaveSystem.Data.UnlockedLevel || index >= LevelCatalog.Count) return;
            Transition(() =>
            {
                HideAll();
                Session.StartLevel(index);
                _hud.Show();
                SetCursor(false);
            });
        }

        public void Restart()
        {
            StartLevel(Session.LevelIndex);
        }

        public void OpenSettings(UIScreen from)
        {
            _settingsReturn = from;
            from.Hide();
            _settings.Show();
        }

        public void CloseSettings()
        {
            SaveSystem.Save();
            _settings.Hide();
            if (_settingsReturn != null) _settingsReturn.Show();
        }

        public void Pause()
        {
            GameSession.State s = Session.Current;
            if (_transitioning || (s != GameSession.State.Playing && s != GameSession.State.Countdown) || _pause.Visible) return;
            TimeControl.Instance.SetPaused(true);
            _pause.Show();
            SetCursor(true);
        }

        public void Resume()
        {
            _pause.Hide();
            TimeControl.Instance.SetPaused(false);
            SetCursor(false);
        }

        void OnLevelEnded(LevelResult result)
        {
            _result.Present(result);
            SetCursor(true);
        }

        static void SetCursor(bool visible)
        {
            Cursor.visible = visible;
            Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Confined;
        }

        // ---------------- per frame ----------------

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (!_transitioning && GameInput.PausePressed) HandleBack();

            for (int i = 0; i < _screens.Count; i++)
                if (_screens[i].Visible) _screens[i].Tick(dt);

            _damageAlpha = Mathf.MoveTowards(_damageAlpha, 0f, dt * 1.2f);
            Color c = _damage.color;
            c.a = _damageAlpha;
            _damage.color = c;
        }

        void HandleBack()
        {
            if (_settings.Visible) CloseSettings();
            else if (_pause.Visible) Resume();
            else if (_levels.Visible) ShowMainMenu();
            else if (_hud.Visible && !_result.Visible) Pause();
        }
    }
}
