using UnityEngine;

namespace NeonDrift.Core
{
    /// <summary>Physics layers used by the game. Unnamed user layers work without a TagManager asset.</summary>
    public static class Layers
    {
        public const int Ground = 8;
        public const int Building = 9;
        public const int Car = 10;
        public const int Prop = 11;
        public const int Debris = 12;

        public const int ObstacleMask = (1 << Building) | (1 << Car);
        public const int BuildingMask = 1 << Building;
        public const int CarMask = 1 << Car;

        public static void ConfigureCollisionMatrix()
        {
            Physics.IgnoreLayerCollision(Debris, Car, true);
            Physics.IgnoreLayerCollision(Prop, Prop, true);
            Physics.IgnoreLayerCollision(Prop, Building, true);
            Physics.IgnoreLayerCollision(Prop, Ground, true);
            Physics.IgnoreLayerCollision(Prop, Debris, true);
        }
    }
}
