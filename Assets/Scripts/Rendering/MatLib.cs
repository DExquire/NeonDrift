using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonDrift.Rendering
{
    /// <summary>Creates and caches all runtime materials from the custom shaders in Resources/Shaders.</summary>
    public static class MatLib
    {
        static Shader _toon, _asphalt, _glow, _neon;
        static readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();

        public static Shader ToonShader { get { return _toon ?? (_toon = Load("NeonToon", "NeonDrift/Toon")); } }
        public static Shader AsphaltShader { get { return _asphalt ?? (_asphalt = Load("WetAsphalt", "NeonDrift/WetAsphalt")); } }
        public static Shader GlowShader { get { return _glow ?? (_glow = Load("Glow", "NeonDrift/Glow")); } }
        public static Shader NeonShader { get { return _neon ?? (_neon = Load("Neon", "NeonDrift/Neon")); } }

        static Shader Load(string file, string shaderName)
        {
            Shader s = Resources.Load<Shader>("Shaders/" + file);
            if (s == null) s = Shader.Find(shaderName);
            if (s == null) Debug.LogError("NeonDrift: shader missing " + shaderName);
            return s;
        }

        /// <summary>Shared toon material keyed by name (vertex colours carry per-object tint).</summary>
        public static Material Toon(string key, Color color, float gloss = 0.3f, float rim = 0.6f)
        {
            Material m;
            if (_cache.TryGetValue("toon_" + key, out m)) return m;
            m = new Material(ToonShader) { name = "Toon_" + key };
            m.SetColor("_Color", color);
            m.SetFloat("_Gloss", gloss);
            m.SetColor("_RimColor", new Color(0.55f, 0.3f, 1f, rim));
            _cache["toon_" + key] = m;
            return m;
        }

        public static Material ToonEmissive(string key, Color color, Color emission, Texture albedo = null, Texture emissionMap = null)
        {
            Material m;
            if (_cache.TryGetValue("toonE_" + key, out m)) return m;
            m = new Material(ToonShader) { name = "ToonE_" + key };
            m.SetColor("_Color", color);
            m.SetColor("_EmissionColor", emission);
            if (albedo != null) m.SetTexture("_MainTex", albedo);
            if (emissionMap != null) m.SetTexture("_EmissionMap", emissionMap);
            _cache["toonE_" + key] = m;
            return m;
        }

        public static Material Asphalt()
        {
            Material m;
            if (_cache.TryGetValue("asphalt", out m)) return m;
            m = new Material(AsphaltShader) { name = "WetAsphalt" };
            m.SetTexture("_NoiseTex", TexGen.Noise);
            _cache["asphalt"] = m;
            return m;
        }

        /// <summary>Additive glow (or premultiplied alpha when <paramref name="alphaBlend"/>), vertex colour tinted.</summary>
        public static Material Glow(string key, Texture tex, float intensity = 1f, bool alphaBlend = false)
        {
            Material m;
            if (_cache.TryGetValue("glow_" + key, out m)) return m;
            m = new Material(GlowShader) { name = "Glow_" + key };
            m.SetTexture("_MainTex", tex);
            m.SetFloat("_Intensity", intensity);
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", alphaBlend ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.One);
            _cache["glow_" + key] = m;
            return m;
        }

        public static Material Neon(string key, Color color, float intensity = 1f)
        {
            Material m;
            if (_cache.TryGetValue("neon_" + key, out m)) return m;
            m = new Material(NeonShader) { name = "Neon_" + key };
            m.SetColor("_Color", color);
            m.SetFloat("_Intensity", intensity);
            _cache["neon_" + key] = m;
            return m;
        }

        /// <summary>Unique (uncached) copy, for materials animated per object.</summary>
        public static Material Instance(Material source)
        {
            return new Material(source);
        }

        public static void SetupRenderer(Renderer r, bool castShadows, bool receiveShadows)
        {
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = receiveShadows;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }
}
