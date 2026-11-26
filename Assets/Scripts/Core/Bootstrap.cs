using NeonDrift.Audio;
using NeonDrift.Gameplay;
using NeonDrift.Rendering;
using NeonDrift.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonDrift.Core
{
    /// <summary>
    /// Single entry point placed in the otherwise empty Main scene. Builds every system at runtime:
    /// settings, physics, night lighting, camera + rain, audio, FX, game session and UI.
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        void Awake()
        {
            SaveSystem.Load(LevelCatalog.Count);
            SaveData data = SaveSystem.Data;
            DisplaySettings.ApplyAll(data);

            Time.fixedDeltaTime = 1f / 60f;
            Physics.gravity = new Vector3(0f, -19.6f, 0f);
            Layers.ConfigureCollisionMatrix();

            SetupLighting();

            GameObject systems = new GameObject("Systems");
            systems.AddComponent<TimeControl>();
            systems.AddComponent<Tweener>();
            systems.AddComponent<AudioManager>().SetVolumes(data.MasterVolume, data.MusicVolume, data.SfxVolume);
            systems.AddComponent<FxPool>();
            systems.AddComponent<NeonReflections>();

            if (Camera.main != null) Destroy(Camera.main.gameObject);
            CameraRig rig = new GameObject("CameraRig").AddComponent<CameraRig>();
            rig.ShakeEnabled = data.ScreenShake;
            new GameObject("Rain").AddComponent<RainFx>();

            GameSession session = new GameObject("GameSession").AddComponent<GameSession>();
            new GameObject("UI").AddComponent<UIManager>().Init(session);
        }

        static void SetupLighting()
        {
            Light moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.6f, 1f);
            moon.intensity = 0.6f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.7f;
            moon.shadowBias = 0.05f;
            moon.shadowNormalBias = 0.4f;
            moon.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            RenderSettings.sun = moon;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.24f, 0.17f, 0.38f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.07f, 0.03f, 0.15f);
            RenderSettings.fogStartDistance = 95f;
            RenderSettings.fogEndDistance = 260f;
        }
    }
}
