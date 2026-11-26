using NeonDrift.Core;
using NeonDrift.Rendering;
using UnityEngine;

namespace NeonDrift.Vehicle
{
    /// <summary>Red/blue police light bar: flashing halos, a ground wash and two lights in the wet-road reflections.</summary>
    public class SirenLights : MonoBehaviour
    {
        public Renderer RedHalo;
        public Renderer BlueHalo;
        public Renderer GroundWash;
        public Renderer LightBarRed;
        public Renderer LightBarBlue;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        MaterialPropertyBlock _mpb;
        NeonLight _redLight, _blueLight;
        float _phase;
        bool _on = true;

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
        }

        void Start()
        {
            _phase = Random.value * 4f;
            _redLight = NeonLights.AddFollow(transform, new Vector3(-0.4f, 1.7f, -0.2f), Palette.Red, 0f, 0.7f);
            _blueLight = NeonLights.AddFollow(transform, new Vector3(0.4f, 1.7f, -0.2f), Palette.PoliceBlue, 0f, 0.7f);
        }

        public void SetOn(bool on)
        {
            _on = on;
            if (on) return;
            Apply(0f, 0f);
        }

        void OnDestroy()
        {
            if (_redLight != null) NeonLights.Remove(_redLight);
            if (_blueLight != null) NeonLights.Remove(_blueLight);
        }

        void Update()
        {
            if (!_on || _mpb == null) return;
            _phase += Time.deltaTime * 6f;
            // Double-flash pattern alternating sides.
            float cycle = _phase % 4f;
            float red = (cycle < 0.4f || (cycle > 0.7f && cycle < 1.1f)) ? 1f : 0.08f;
            float blue = ((cycle > 2f && cycle < 2.4f) || (cycle > 2.7f && cycle < 3.1f)) ? 1f : 0.08f;
            Apply(red, blue);
        }

        void Apply(float red, float blue)
        {
            SetIntensity(RedHalo, red * 1.6f);
            SetIntensity(BlueHalo, blue * 1.6f);
            SetIntensity(LightBarRed, 0.4f + red * 1.6f);
            SetIntensity(LightBarBlue, 0.4f + blue * 1.6f);
            if (GroundWash != null && _mpb != null)
            {
                _mpb.Clear();
                Color c = red > blue ? Palette.Red : Palette.PoliceBlue;
                _mpb.SetColor(ColorId, c * Mathf.Max(red, blue));
                GroundWash.SetPropertyBlock(_mpb);
            }
            if (_redLight != null) _redLight.Intensity = red * 1.3f;
            if (_blueLight != null) _blueLight.Intensity = blue * 1.3f;
        }

        void SetIntensity(Renderer r, float value)
        {
            if (r == null || _mpb == null) return;
            _mpb.Clear();
            _mpb.SetFloat(IntensityId, value);
            r.SetPropertyBlock(_mpb);
        }
    }
}
