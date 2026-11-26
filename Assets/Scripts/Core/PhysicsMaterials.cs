using UnityEngine;

namespace NeonDrift.Core
{
    /// <summary>Physic material helper that compiles in Unity 2022.3 (PhysicMaterial) and Unity 6 (PhysicsMaterial).</summary>
    public static class PhysicsMaterials
    {
#if UNITY_6000_0_OR_NEWER
        static PhysicsMaterial _slick;

        public static void ApplySlick(Collider collider)
        {
            if (_slick == null)
            {
                _slick = new PhysicsMaterial("Slick");
                _slick.dynamicFriction = 0f;
                _slick.staticFriction = 0f;
                _slick.bounciness = 0.15f;
                _slick.frictionCombine = PhysicsMaterialCombine.Minimum;
                _slick.bounceCombine = PhysicsMaterialCombine.Maximum;
            }
            collider.sharedMaterial = _slick;
        }
#else
        static PhysicMaterial _slick;

        public static void ApplySlick(Collider collider)
        {
            if (_slick == null)
            {
                _slick = new PhysicMaterial("Slick");
                _slick.dynamicFriction = 0f;
                _slick.staticFriction = 0f;
                _slick.bounciness = 0.15f;
                _slick.frictionCombine = PhysicMaterialCombine.Minimum;
                _slick.bounceCombine = PhysicMaterialCombine.Maximum;
            }
            collider.sharedMaterial = _slick;
        }
#endif
    }
}
