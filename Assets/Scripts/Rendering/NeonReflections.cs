using UnityEngine;

namespace NeonDrift.Rendering
{
    /// <summary>
    /// Every frame picks the neon lights nearest to the camera focus and uploads them as global shader
    /// arrays consumed by the WetAsphalt shader (reflection streaks and light pools).
    /// </summary>
    public class NeonReflections : MonoBehaviour
    {
        public const int MaxLights = 16;
        const float MaxDistance = 85f;

        static readonly int NeonPosId = Shader.PropertyToID("_NeonPos");
        static readonly int NeonColId = Shader.PropertyToID("_NeonCol");
        static readonly int ReflDirId = Shader.PropertyToID("_ReflDir");

        readonly Vector4[] _pos = new Vector4[MaxLights];
        readonly Vector4[] _col = new Vector4[MaxLights];
        readonly float[] _bestDist = new float[MaxLights];
        readonly NeonLight[] _best = new NeonLight[MaxLights];
        readonly Vector3[] _bestPos = new Vector3[MaxLights];

        void Awake()
        {
            Upload();
        }

        void LateUpdate()
        {
            CameraRig rig = CameraRig.Instance;
            if (rig == null) return;
            Vector3 focus = rig.Focus;

            for (int i = 0; i < MaxLights; i++) { _bestDist[i] = float.MaxValue; _best[i] = null; }

            var all = NeonLights.All;
            for (int i = 0; i < all.Count; i++)
            {
                NeonLight l = all[i];
                if (!l.Active || l.Intensity <= 0.01f) continue;
                Vector3 p;
                if (!l.TryGetWorldPosition(out p)) continue;
                float dx = p.x - focus.x, dz = p.z - focus.z;
                float d2 = dx * dx + dz * dz;
                if (d2 > MaxDistance * MaxDistance || d2 >= _bestDist[MaxLights - 1]) continue;
                int slot = MaxLights - 1;
                while (slot > 0 && _bestDist[slot - 1] > d2)
                {
                    _bestDist[slot] = _bestDist[slot - 1];
                    _best[slot] = _best[slot - 1];
                    _bestPos[slot] = _bestPos[slot - 1];
                    slot--;
                }
                _bestDist[slot] = d2;
                _best[slot] = l;
                _bestPos[slot] = p;
            }

            for (int i = 0; i < MaxLights; i++)
            {
                NeonLight l = _best[i];
                if (l == null)
                {
                    _pos[i] = new Vector4(0f, -100f, 0f, 0f);
                    _col[i] = new Vector4(0f, 0f, 0f, 1f);
                    continue;
                }
                float fade = 1f - Mathf.Clamp01((Mathf.Sqrt(_bestDist[i]) - MaxDistance * 0.6f) / (MaxDistance * 0.4f));
                Vector3 p = _bestPos[i];
                _pos[i] = new Vector4(p.x, p.y, p.z, l.Intensity * fade);
                _col[i] = new Vector4(l.Color.r, l.Color.g, l.Color.b, Mathf.Max(0.1f, l.Width));
            }

            Vector3 f = rig.transform.forward;
            Vector2 fwd = new Vector2(f.x, f.z);
            fwd = fwd.sqrMagnitude > 0.0001f ? fwd.normalized : Vector2.up;
            Shader.SetGlobalVector(ReflDirId, new Vector4(fwd.x, fwd.y, fwd.y, -fwd.x));
            Upload();
        }

        void Upload()
        {
            Shader.SetGlobalVectorArray(NeonPosId, _pos);
            Shader.SetGlobalVectorArray(NeonColId, _col);
        }
    }
}
