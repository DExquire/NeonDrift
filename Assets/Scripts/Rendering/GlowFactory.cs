using System.Collections.Generic;
using UnityEngine;

namespace NeonDrift.Rendering
{
    /// <summary>Spawns bloom-like glow sprites. Colour lives in vertex colours so identical glows batch together.</summary>
    public static class GlowFactory
    {
        static readonly Dictionary<Color32, Mesh> _quads = new Dictionary<Color32, Mesh>();

        public static Mesh QuadMesh(Color color)
        {
            Color32 key = color;
            Mesh m;
            if (_quads.TryGetValue(key, out m)) return m;
            MeshBuilder b = new MeshBuilder();
            b.AddFace(Vector3.zero, Vector3.back, Vector3.up, 0.5f, 0.5f, color);
            m = b.ToMesh("Glow_" + key);
            _quads[key] = m;
            return m;
        }

        /// <summary>Camera-facing halo. Static ones are oriented once; moving ones get a Billboard component.</summary>
        public static MeshRenderer Halo(Transform parent, Vector3 localPos, float size, Color color, bool moving, float intensity = 1f)
        {
            GameObject go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * size;
            go.transform.rotation = CameraRig.ViewRotation;
            if (moving) go.AddComponent<Billboard>();
            return Attach(go, color, MatLib.Glow("dot" + intensity.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), TexGen.GlowDot, intensity));
        }

        /// <summary>Flat glow lying on the ground (underglow, headlight pools, spotlight disk).</summary>
        public static MeshRenderer Ground(Transform parent, Vector3 localPos, Vector2 size, Color color, Texture tex, float intensity = 1f)
        {
            GameObject go = new GameObject("GroundGlow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            return Attach(go, color, MatLib.Glow("ground" + tex.GetInstanceID() + "_" + intensity.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), tex, intensity));
        }

        static MeshRenderer Attach(GameObject go, Color color, Material mat)
        {
            go.AddComponent<MeshFilter>().sharedMesh = QuadMesh(color);
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            MatLib.SetupRenderer(r, false, false);
            return r;
        }
    }
}
