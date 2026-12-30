using System.Collections.Generic;
using System.Linq;
using MarketCrash.World;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds a crate full of every crop, and the places on the square where they pile up on market days.</summary>
    public static class GoodsBuilder
    {
        private const float CrateWidth = 0.62f;
        private const float CrateDepth = 0.46f;
        private const float CrateHeight = 0.28f;
        private const float Board = 0.035f;
        private const float ProduceSize = 0.24f;

        private static readonly Vector2[] Piles =
        {
            new Vector2(0f, -5.35f), new Vector2(-0.95f, -5.25f), new Vector2(0.95f, -5.25f), new Vector2(-1.85f, -4.95f),
            new Vector2(1.85f, -4.95f), new Vector2(-2.6f, -4.4f), new Vector2(2.6f, -4.4f), new Vector2(3.1f, -3.6f),
        };

        public static MarketGoods Build(Transform world, IEnumerable<string> cropIds)
        {
            var group = new GameObject("Market Goods").transform;
            group.SetParent(world, false);
            var spots = Piles.Select((place, i) =>
            {
                var spot = new GameObject($"Pile {i + 1}").transform;
                spot.SetParent(group, false);
                spot.localPosition = new Vector3(place.x, 0.03f, place.y);
                spot.localRotation = Quaternion.Euler(0f, place.x * -9f, 0f);
                return spot;
            }).ToArray();
            var goods = group.gameObject.AddComponent<MarketGoods>();
            goods.Configure(cropIds.Select(id => new MarketGoods.Crate { cropId = id, prefab = BuildCrate(id) }).ToArray(), spots);
            return goods;
        }

        private static GameObject BuildCrate(string cropId)
        {
            var parts = new GameObject("Parts").transform;
            var wood = MeshFactory.Paint("CrateWood", new Color(0.72f, 0.48f, 0.27f));
            foreach (var side in new[] { -1f, 1f })
            {
                Plank(parts, wood, new Vector3(0f, CrateHeight / 2f, side * CrateDepth / 2f), new Vector3(CrateWidth, CrateHeight, Board));
                Plank(parts, wood, new Vector3(side * CrateWidth / 2f, CrateHeight / 2f, 0f), new Vector3(Board, CrateHeight, CrateDepth));
            }
            Plank(parts, wood, new Vector3(0f, CrateHeight * 0.6f, 0f), new Vector3(CrateWidth, Board, CrateDepth));
            for (var i = 0; i < 6; i++)
            {
                var produce = new GameObject("Produce").transform;
                produce.SetParent(parts, false);
                IconBuilder.Place(cropId, produce);
                produce.localPosition = new Vector3((i % 3 - 1) * 0.18f, CrateHeight + 0.03f, i < 3 ? -0.1f : 0.1f);
                produce.localRotation = Quaternion.Euler(24f, (i * 47) % 60 - 30f, (i * 31) % 40 - 20f);
                produce.localScale = Vector3.one * ProduceSize;
            }
            Simplify(parts);
            var root = new GameObject($"Crate-{cropId}");
            MeshFactory.Merge($"CrateOf-{cropId}", parts.gameObject).transform.SetParent(root.transform, false);
            return PrefabFactory.SavePrefab(root);
        }

        /// <summary>The pictures use round balls of many triangles. In a crate nobody sees the difference.</summary>
        private static void Simplify(Transform parts)
        {
            var ball = MeshFactory.Lathe("CrateBall", 7, new Vector2(0f, -0.5f), new Vector2(0.4f, -0.3f), new Vector2(0.5f, 0f), new Vector2(0.4f, 0.3f), new Vector2(0f, 0.5f));
            foreach (var filter in parts.GetComponentsInChildren<MeshFilter>().Where(filter => filter.sharedMesh.name == "Sphere")) filter.sharedMesh = ball;
        }

        private static void Plank(Transform parent, Material wood, Vector3 position, Vector3 size)
        {
            var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plank.transform.SetParent(parent, false);
            plank.transform.localPosition = position;
            plank.transform.localScale = size;
            plank.GetComponent<Renderer>().sharedMaterial = wood;
        }
    }
}
