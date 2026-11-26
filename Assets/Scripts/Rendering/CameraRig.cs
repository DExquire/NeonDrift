using UnityEngine;

namespace NeonDrift.Rendering
{
    /// <summary>
    /// Fixed-angle isometric follow camera: velocity look-ahead, speed-based zoom-out, nitro FOV kick,
    /// trauma-based screen shake and an attract-mode glide for the main menu.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public const float Pitch = 57f;
        public const float Yaw = 45f;
        public static readonly Quaternion ViewRotation = Quaternion.Euler(Pitch, Yaw, 0f);
        static readonly int XrayCenterId = Shader.PropertyToID("_XrayCenter");

        public static CameraRig Instance { get; private set; }

        public Camera Cam { get; private set; }
        public Vector3 Focus { get { return _focus; } }
        public bool ShakeEnabled = true;

        Transform _target;
        Rigidbody _targetBody;
        Vector3 _focus;
        Vector3 _focusVelocity;
        float _distance = 52f;
        float _trauma;
        float _fovKick;
        float _speed01;
        float _nitro01;
        bool _attract;
        Vector3 _attractCenter;
        float _attractRadius;
        float _attractAngle;

        const float BaseDistance = 52f;
        const float MaxDistance = 76f;
        const float BaseFov = 40f;

        void Awake()
        {
            Instance = this;
            Cam = gameObject.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Core.Palette.Night;
            Cam.fieldOfView = BaseFov;
            Cam.nearClipPlane = 1f;
            Cam.farClipPlane = 450f;
            Cam.allowHDR = false;
            gameObject.AddComponent<AudioListener>();
            tag = "MainCamera";
            transform.rotation = ViewRotation;
        }

        public void Follow(Transform target, bool snap)
        {
            _attract = false;
            _target = target;
            _targetBody = target != null ? target.GetComponent<Rigidbody>() : null;
            if (snap && target != null)
            {
                _focus = target.position;
                _focusVelocity = Vector3.zero;
                _distance = BaseDistance;
                Place();
            }
        }

        public void Attract(Vector3 center, float radius)
        {
            _target = null;
            _targetBody = null;
            _attract = true;
            _attractCenter = center;
            _attractRadius = radius;
            _focus = center;
            _distance = 88f;
        }

        public void AddTrauma(float amount)
        {
            if (ShakeEnabled) _trauma = Mathf.Clamp01(_trauma + amount);
        }

        /// <summary>Speed (0..1) and nitro (0..1) of the followed car drive zoom and FOV.</summary>
        public void SetDriveState(float speed01, float nitro01)
        {
            _speed01 = speed01;
            _nitro01 = nitro01;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (_attract)
            {
                _attractAngle += dt * 0.05f;
                Vector3 desired = _attractCenter + new Vector3(Mathf.Cos(_attractAngle), 0f, Mathf.Sin(_attractAngle * 0.8f)) * _attractRadius;
                _focus = Vector3.Lerp(_focus, desired, 1f - Mathf.Exp(-dt * 0.8f));
            }
            else if (_target != null)
            {
                Vector3 vel = _targetBody != null ? _targetBody.velocity : Vector3.zero;
                vel.y = 0f;
                Vector3 lookAhead = Vector3.ClampMagnitude(vel * 0.5f, 18f);
                _focus = Vector3.SmoothDamp(_focus, _target.position + lookAhead, ref _focusVelocity, 0.22f, Mathf.Infinity, Mathf.Max(dt, 0.0001f));
                float speedCurve = _speed01 * _speed01 * (3f - 2f * _speed01);
                float desiredDist = Mathf.Lerp(BaseDistance, MaxDistance, speedCurve) + _nitro01 * 6f;
                _distance = Mathf.Lerp(_distance, desiredDist, 1f - Mathf.Exp(-dt * 2.2f));
            }

            _fovKick = Mathf.Lerp(_fovKick, _nitro01 * 7f, 1f - Mathf.Exp(-dt * 5f));
            Cam.fieldOfView = BaseFov + _fovKick;
            _trauma = Mathf.Max(0f, _trauma - dt * 1.4f);
            Place();
            UpdateXray();
        }

        void Place()
        {
            float shake = _trauma * _trauma;
            float t = Time.unscaledTime * 22f;
            Vector3 offset = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * (shake * 2.4f);
            float roll = (Mathf.PerlinNoise(t * 0.7f, 5.1f) - 0.5f) * shake * 5f;
            transform.rotation = ViewRotation * Quaternion.Euler(0f, 0f, roll);
            transform.position = _focus - ViewRotation * Vector3.forward * _distance + ViewRotation * offset;
        }

        /// <summary>Tells building shaders where the player is on screen so occluding walls dither away.</summary>
        void UpdateXray()
        {
            if (_target == null)
            {
                Shader.SetGlobalVector(XrayCenterId, new Vector4(0.5f, 0.5f, -1000f, 0.001f));
                return;
            }
            Vector3 sp = Cam.WorldToViewportPoint(_target.position + Vector3.up);
            Shader.SetGlobalVector(XrayCenterId, new Vector4(sp.x, sp.y, sp.z, 0.085f));
        }
    }
}
