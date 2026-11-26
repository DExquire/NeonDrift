using System.Collections.Generic;
using NeonDrift.Audio;
using NeonDrift.Core;
using NeonDrift.Rendering;
using UnityEngine;
using UnityEngine.UI;

namespace NeonDrift.UI
{
    /// <summary>PC settings: volumes, fullscreen, resolution, quality preset, vsync and screen shake. Saved on close.</summary>
    public class SettingsScreen : UIScreen
    {
        readonly RectTransform _panel;
        readonly NeonSlider _master, _music, _sfx;
        readonly Text _fullscreen, _resolution, _quality, _vsync, _shake;
        float _rowY;

        const float RowHeight = 80f;

        public SettingsScreen(UIManager ui) : base(ui, "Settings")
        {
            UIFactory.FullScreen(Root, "Dim", SpriteGen.White, Palette.WithAlpha(Palette.Night, 0.75f));
            _panel = UIFactory.Panel(Root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060f, 960f), Palette.Purple);
            Text title = UIFactory.Label(_panel, "SETTINGS", UIFactory.Title, 72, Palette.Text, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(800f, 90f));
            UIFactory.Glow(title, Palette.WithAlpha(Palette.Purple, 0.9f), 4f);

            _rowY = -130f;
            _master = SliderRow("MASTER VOLUME", Palette.Magenta, v => { SaveSystem.Data.MasterVolume = v; ApplyAudio(); });
            _music = SliderRow("MUSIC", Palette.Cyan, v => { SaveSystem.Data.MusicVolume = v; ApplyAudio(); });
            _sfx = SliderRow("EFFECTS", Palette.Lime, v => { SaveSystem.Data.SfxVolume = v; ApplyAudio(); });
            _fullscreen = ToggleRow("FULLSCREEN", () =>
            {
                SaveSystem.Data.Fullscreen = !SaveSystem.Data.Fullscreen;
                DisplaySettings.ApplyDisplay(SaveSystem.Data);
            });
            _resolution = StepperRow("RESOLUTION", StepResolution);
            _quality = StepperRow("QUALITY", StepQuality);
            _vsync = ToggleRow("VSYNC", () =>
            {
                SaveSystem.Data.VSync = !SaveSystem.Data.VSync;
                DisplaySettings.ApplyQuality(SaveSystem.Data);
            });
            _shake = ToggleRow("SCREEN SHAKE", () =>
            {
                SaveSystem.Data.ScreenShake = !SaveSystem.Data.ScreenShake;
                if (CameraRig.Instance != null) CameraRig.Instance.ShakeEnabled = SaveSystem.Data.ScreenShake;
            });

            UIFactory.Button(_panel, "BACK", new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(360f, 92f), Palette.Cyan, () => UI.CloseSettings(), SpriteGen.ChevronLeft);
        }

        Text RowLabel(string label)
        {
            return UIFactory.Label(_panel, label, UIFactory.Body, 36, Palette.Text, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(70f, _rowY), new Vector2(420f, RowHeight));
        }

        NeonSlider SliderRow(string label, Color color, System.Action<float> onChange)
        {
            RowLabel(label);
            NeonSlider s = UIFactory.Slider(_panel, new Vector2(0f, 1f), new Vector2(500f, _rowY - RowHeight * 0.5f + 11f), new Vector2(380f, 22f), color);
            s.ValueLabel = UIFactory.Label(_panel, "", UIFactory.Semi, 30, Palette.TextDim, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(-60f, _rowY), new Vector2(110f, RowHeight));
            s.OnChanged = onChange;
            _rowY -= RowHeight;
            return s;
        }

        Text ToggleRow(string label, System.Action onToggle)
        {
            RowLabel(label);
            UIButton b = UIFactory.Button(_panel, "OFF", new Vector2(1f, 1f), new Vector2(-60f, _rowY - 8f), new Vector2(220f, 68f), Palette.Magenta, null, null, 34);
            Text t = b.GetComponentInChildren<Text>();
            b.OnClick = () => { onToggle(); Refresh(); };
            _rowY -= RowHeight;
            return t;
        }

        Text StepperRow(string label, System.Action<int> onStep)
        {
            RowLabel(label);
            UIFactory.IconButton(_panel, SpriteGen.ChevronLeft, new Vector2(0f, 1f), new Vector2(500f, _rowY - 8f), 68f, Palette.Cyan, () => { onStep(-1); Refresh(); });
            UIFactory.IconButton(_panel, SpriteGen.ChevronRight, new Vector2(1f, 1f), new Vector2(-60f, _rowY - 8f), 68f, Palette.Cyan, () => { onStep(1); Refresh(); });
            Text value = UIFactory.Label(_panel, "", UIFactory.Body, 32, Palette.Text, TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(580f, _rowY), new Vector2(340f, RowHeight));
            _rowY -= RowHeight;
            return value;
        }

        static void ApplyAudio()
        {
            SaveData d = SaveSystem.Data;
            if (AudioManager.Instance != null) AudioManager.Instance.SetVolumes(d.MasterVolume, d.MusicVolume, d.SfxVolume);
        }

        static void StepResolution(int dir)
        {
            List<Vector2Int> list = DisplaySettings.Resolutions;
            int i = (DisplaySettings.CurrentResolutionIndex(SaveSystem.Data) + dir + list.Count) % list.Count;
            SaveSystem.Data.ResolutionWidth = list[i].x;
            SaveSystem.Data.ResolutionHeight = list[i].y;
            DisplaySettings.ApplyDisplay(SaveSystem.Data);
        }

        static void StepQuality(int dir)
        {
            int count = Mathf.Max(1, QualitySettings.names.Length);
            SaveSystem.Data.QualityLevel = (SaveSystem.Data.QualityLevel + dir + count) % count;
            DisplaySettings.ApplyQuality(SaveSystem.Data);
        }

        protected override void OnShow()
        {
            SaveData d = SaveSystem.Data;
            _master.SetValue(d.MasterVolume, false);
            _music.SetValue(d.MusicVolume, false);
            _sfx.SetValue(d.SfxVolume, false);
            Refresh();
        }

        void Refresh()
        {
            SaveData d = SaveSystem.Data;
            _fullscreen.text = d.Fullscreen ? "ON" : "OFF";
            _vsync.text = d.VSync ? "ON" : "OFF";
            _shake.text = d.ScreenShake ? "ON" : "OFF";
            Vector2Int r = DisplaySettings.Resolutions[DisplaySettings.CurrentResolutionIndex(d)];
            _resolution.text = r.x + " x " + r.y;
            string[] names = QualitySettings.names;
            _quality.text = names.Length > 0 ? names[Mathf.Clamp(d.QualityLevel, 0, names.Length - 1)].ToUpperInvariant() : "DEFAULT";
        }
    }
}
