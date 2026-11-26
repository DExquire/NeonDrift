using UnityEngine;

namespace NeonDrift.Rendering
{
    /// <summary>Keeps a glow quad facing the (fixed-angle) camera while its parent moves and rotates.</summary>
    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            transform.rotation = CameraRig.ViewRotation;
        }
    }
}
