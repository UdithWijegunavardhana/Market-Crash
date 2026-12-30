using System.Linq;
using MarketCrash.World;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds the handcart, and marks where the road enters the view of the market.</summary>
    public static class CartBuilder
    {
        private const float WheelRadius = 0.3f;

        /// <summary>On the main road, just outside the picture.</summary>
        private static readonly Vector3[] RoadEnds = { new Vector3(-6.6f, 0f, -7f), new Vector3(6.4f, 0f, -1.4f) };

        private static readonly Vector3 Square = new Vector3(0f, 0f, -3.4f);

        public static MarketCarts Build(Transform world)
        {
            var group = new GameObject("Market Carts").transform;
            group.SetParent(world, false);
            var entrances = RoadEnds.Select((place, i) =>
            {
                var entrance = new GameObject($"Road {i + 1}").transform;
                entrance.SetParent(group, false);
                entrance.SetPositionAndRotation(place, Quaternion.LookRotation(Square - place));
                return entrance;
            }).ToArray();
            var carts = group.gameObject.AddComponent<MarketCarts>();
            carts.Configure(BuildCart(), entrances);
            return carts;
        }

        private static GameObject BuildCart()
        {
            var parts = new GameObject("Parts").transform;
            var wood = MeshFactory.Paint("BridgeWood", new Color(0.66f, 0.44f, 0.26f));
            var dark = MeshFactory.Paint("BridgeRail", new Color(0.5f, 0.32f, 0.19f));
            var wheel = MeshFactory.Lathe("CartWheel", 14, new Vector2(0f, -0.04f), new Vector2(WheelRadius, -0.04f), new Vector2(WheelRadius, 0.04f), new Vector2(0f, 0.04f));
            PrefabFactory.Block(parts, wood, new Vector3(0f, 0.45f, 0f), new Vector3(0.74f, 0.06f, 1.15f), Quaternion.identity);
            foreach (var side in new[] { -1f, 1f })
            {
                PrefabFactory.Block(parts, wood, new Vector3(side * 0.37f, 0.56f, 0f), new Vector3(0.05f, 0.18f, 1.15f), Quaternion.identity);
                PrefabFactory.Block(parts, dark, new Vector3(side * 0.28f, 0.62f, -0.78f), new Vector3(0.05f, 0.05f, 0.6f), Quaternion.Euler(-14f, 0f, 0f));
                PrefabFactory.Shape(parts, "Wheel", wheel, dark, new Vector3(side * 0.45f, WheelRadius, 0.1f), Vector3.one, Quaternion.Euler(0f, 0f, 90f));
            }
            PrefabFactory.Block(parts, wood, new Vector3(0f, 0.56f, 0.57f), new Vector3(0.74f, 0.18f, 0.05f), Quaternion.identity);
            var root = new GameObject("Handcart");
            MeshFactory.Merge("Handcart", parts.gameObject).transform.SetParent(root.transform, false);
            return PrefabFactory.SavePrefab(root);
        }
    }
}
