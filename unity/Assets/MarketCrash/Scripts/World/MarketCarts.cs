using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>Lets farmers push a loaded cart down the road to the square. The cart is gone once they stand there.</summary>
    public class MarketCarts : MonoBehaviour
    {
        private const int MostCrates = 3;
        private const float CrateSpace = 0.34f;
        private const float BedHeight = 0.5f;
        private const float Reach = 0.95f;

        [SerializeField] private GameObject cartPrefab;
        [SerializeField] private Transform[] entrances;

        private readonly Dictionary<Farmer, GameObject> carts = new Dictionary<Farmer, GameObject>();

        public void Configure(GameObject cart, Transform[] roadEntrances)
        {
            cartPrefab = cart;
            entrances = roadEntrances;
        }

        /// <summary>Puts the farmer with a cart on the road. Where to walk from there is up to the caller.</summary>
        /// <param name="crates">Models of what is on the cart.</param>
        /// <param name="turn">Carts take turns with the ends of the road.</param>
        public void Bring(Farmer farmer, IEnumerable<GameObject> crates, int turn)
        {
            Remove(farmer);
            var entrance = entrances[turn % entrances.Length];
            farmer.PlaceAt(entrance.position, entrance.forward);
            var cart = Instantiate(cartPrefab, farmer.transform);
            cart.transform.localPosition = Vector3.forward * Reach;
            var load = crates.Take(MostCrates).ToList();
            for (var i = 0; i < load.Count; i++)
                Instantiate(load[i], cart.transform).transform.localPosition = new Vector3(0f, BedHeight, (i - (load.Count - 1) / 2f) * CrateSpace);
            carts[farmer] = cart;
        }

        public void Clear()
        {
            foreach (var farmer in carts.Keys.ToList()) Remove(farmer);
        }

        private void Update()
        {
            if (carts.Count == 0) return;
            foreach (var farmer in carts.Keys.Where(farmer => farmer == null || !farmer.IsWalking).ToList()) Remove(farmer);
        }

        private void Remove(Farmer farmer)
        {
            if (!carts.Remove(farmer, out var cart)) return;
            Destroy(cart);
        }
    }
}
