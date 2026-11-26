using System.Collections.Generic;
using UnityEngine;

namespace NeonDrift.Core
{
    /// <summary>Applies the PC display options (resolution, fullscreen, quality, vsync) stored in the save.</summary>
    public static class DisplaySettings
    {
        static readonly List<Vector2Int> _resolutions = new List<Vector2Int>();

        /// <summary>Distinct resolutions supported by the monitor (refresh rate variants collapsed).</summary>
        public static List<Vector2Int> Resolutions
        {
            get
            {
                if (_resolutions.Count == 0)
                {
                    Resolution[] all = Screen.resolutions;
                    for (int i = 0; i < all.Length; i++)
                    {
                        Vector2Int r = new Vector2Int(all[i].width, all[i].height);
                        if (r.x >= 800 && !_resolutions.Contains(r)) _resolutions.Add(r);
                    }
                    if (_resolutions.Count == 0) _resolutions.Add(new Vector2Int(Mathf.Max(Screen.width, 1280), Mathf.Max(Screen.height, 720)));
                }
                return _resolutions;
            }
        }

        public static int CurrentResolutionIndex(SaveData data)
        {
            List<Vector2Int> list = Resolutions;
            for (int i = 0; i < list.Count; i++)
                if (list[i].x == data.ResolutionWidth && list[i].y == data.ResolutionHeight) return i;
            return list.Count - 1;
        }

        public static void ApplyAll(SaveData data)
        {
            ApplyQuality(data);
            ApplyDisplay(data);
        }

        public static void ApplyDisplay(SaveData data)
        {
#if !UNITY_EDITOR
            if (data.ResolutionWidth <= 0 || data.ResolutionHeight <= 0)
            {
                Vector2Int best = Resolutions[Resolutions.Count - 1];
                data.ResolutionWidth = best.x;
                data.ResolutionHeight = best.y;
            }
            FullScreenMode mode = data.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Screen.SetResolution(data.ResolutionWidth, data.ResolutionHeight, mode);
#endif
        }

        public static void ApplyQuality(SaveData data)
        {
            int count = QualitySettings.names.Length;
            if (count > 0)
            {
                if (data.QualityLevel < 0 || data.QualityLevel >= count) data.QualityLevel = QualitySettings.GetQualityLevel();
                QualitySettings.SetQualityLevel(data.QualityLevel, true);
            }
            // SetQualityLevel resets per-level values, so the game's own render setup is re-applied afterwards.
            QualitySettings.vSyncCount = data.VSync ? 1 : 0;
            Application.targetFrameRate = data.VSync ? -1 : 144;
            QualitySettings.shadows = data.QualityLevel <= 0 ? ShadowQuality.Disable : data.QualityLevel == 1 ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowDistance = 150f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowProjection = ShadowProjection.StableFit;
            QualitySettings.pixelLightCount = 4;
            QualitySettings.antiAliasing = data.QualityLevel >= 3 ? 4 : (data.QualityLevel >= 2 ? 2 : 0);
        }
    }
}
