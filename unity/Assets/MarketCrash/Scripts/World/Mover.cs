using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>Constant spin, for windmill sails and for drifting clouds around the village.</summary>
    public class Mover : MonoBehaviour
    {
        [SerializeField] private Vector3 degreesPerSecond;

        public void Configure(Vector3 spin) => degreesPerSecond = spin;

        private void Update() => transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
