using NeonDrift.Core;
using UnityEngine;

namespace NeonDrift.Vehicle
{
    /// <summary>Feeds keyboard input into the player's CarController.</summary>
    [RequireComponent(typeof(CarController))]
    public class PlayerDriver : MonoBehaviour
    {
        CarController _car;

        void Awake()
        {
            _car = GetComponent<CarController>();
        }

        void Update()
        {
            CarControls c;
            c.Throttle = GameInput.Throttle;
            c.Steer = GameInput.Steer;
            c.Handbrake = GameInput.Handbrake;
            c.Nitro = GameInput.Nitro;
            _car.Controls = c;
        }
    }
}
