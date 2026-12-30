using System;
using System.Linq;
using MarketCrash.World;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>The hats a farmer can earn. The ids are those of packages/village/src/profile.ts.</summary>
    public static partial class PrefabFactory
    {
        private const float HatTilt = -6f;

        private static readonly Color Gold = new Color(1f, 0.76f, 0.2f);

        /// <summary>Puts every hat on the head. All are made about one unit wide, and only one shows at a time.</summary>
        private static Farmer.Hat[] AddHats(Transform model)
        {
            var bones = model.GetComponentsInChildren<Transform>();
            var head = bones.First(bone => bone.name == "head");
            var skull = bones.First(bone => bone.name.EndsWith("_Head")).GetComponent<Renderer>().bounds;
            var width = Mathf.Max(skull.size.x, skull.size.z) * 0.86f;
            var place = new Vector3(skull.center.x, skull.max.y - skull.size.y * 0.22f, skull.center.z);

            Farmer.Hat Hat(string id, float ribbon, float bottom, float top, Action<Transform> build)
            {
                var hat = new GameObject($"Hat {id}").transform;
                hat.SetPositionAndRotation(place, Quaternion.Euler(HatTilt, 0f, 0f));
                hat.localScale = Vector3.one * width;
                build(hat);
                var mesh = Turned($"HatBand-{id}", (ribbon, bottom), (ribbon * 0.985f, top), (ribbon * 0.9f, top));
                var band = Shape(hat, "Band", mesh, MeshFactory.Paint("Ribbon", Color.white), Vector3.zero, Vector3.one, Quaternion.identity);
                hat.SetParent(head, true);
                return new Farmer.Hat { id = id, model = hat.gameObject, band = band.GetComponent<Renderer>() };
            }

            return new[]
            {
                Hat("straw", 0.57f, 0.06f, 0.18f, hat => Felt(hat, "Hat", new Color(0.93f, 0.78f, 0.45f), (0f, 0.02f), (0.98f, -0.1f), (1f, -0.06f), (0.56f, 0.06f), (0.5f, 0.42f), (0.34f, 0.54f), (0f, 0.56f))),
                Hat("flowers", 0.62f, 0f, 0.09f, Flowers),
                Hat("cap", 0.61f, 0f, 0.1f, Cap),
                Hat("chef", 0.6f, 0f, 0.2f, hat => Felt(hat, "ChefHat", new Color(0.98f, 0.97f, 0.94f), (0.58f, -0.02f), (0.56f, 0.4f), (0.78f, 0.56f), (0.8f, 0.76f), (0.6f, 0.94f), (0f, 0.98f))),
                Hat("wizard", 0.55f, 0.08f, 0.22f, Wizard),
                Hat("top", 0.565f, 0.08f, 0.24f, hat => Felt(hat, "TopHat", new Color(0.16f, 0.15f, 0.19f), (0f, 0.02f), (0.88f, -0.02f), (0.92f, 0.05f), (0.55f, 0.07f), (0.52f, 0.5f), (0.6f, 1f), (0f, 1f))),
                Hat("crown", 0.6f, 0f, 0.08f, Crown),
            };
        }

        private static void Flowers(Transform hat)
        {
            var petals = new[] { new Color(0.95f, 0.36f, 0.5f), new Color(1f, 0.82f, 0.25f), new Color(0.98f, 0.97f, 0.94f), new Color(0.65f, 0.42f, 0.86f) };
            var leaves = MeshFactory.Paint("HatLeaf", new Color(0.35f, 0.62f, 0.25f));
            var bloom = Turned("HatBloom", (0f, -0.11f), (0.13f, -0.05f), (0.17f, 0.04f), (0.08f, 0.09f), (0f, 0.07f));
            for (var i = 0; i < 9; i++)
            {
                var way = Quaternion.Euler(0f, i * 40f, 0f);
                Shape(hat, "Bloom", bloom, MeshFactory.Paint($"HatPetal{i % petals.Length}", petals[i % petals.Length]), way * new Vector3(0f, 0.1f, 0.64f), Vector3.one, way * Quaternion.Euler(60f, 0f, 0f));
                Shape(hat, "Leaf", bloom, leaves, way * Quaternion.Euler(0f, 20f, 0f) * new Vector3(0f, 0.06f, 0.63f), new Vector3(0.6f, 0.5f, 0.6f), way * Quaternion.Euler(70f, 20f, 0f));
            }
        }

        private static void Cap(Transform hat)
        {
            Felt(hat, "CapDome", new Color(0.84f, 0.2f, 0.17f), (0.6f, -0.02f), (0.58f, 0.24f), (0.42f, 0.44f), (0f, 0.52f));
            Shape(hat, "Peak", Turned("CapPeak", (0f, -0.03f), (0.5f, -0.05f), (0.5f, 0f), (0f, 0.03f)), MeshFactory.Paint("HatCapPeak", new Color(0.66f, 0.13f, 0.12f)), new Vector3(0f, 0.02f, 0.5f), new Vector3(0.95f, 1f, 0.9f), Quaternion.Euler(8f, 0f, 0f));
        }

        private static void Wizard(Transform hat)
        {
            Felt(hat, "WizardHat", new Color(0.32f, 0.24f, 0.62f), (0f, 0.02f), (1f, -0.08f), (1.02f, -0.03f), (0.56f, 0.07f), (0.38f, 0.55f), (0.2f, 0.95f), (0f, 1.35f));
            var star = Turned("HatStar", (0f, -0.09f), (0.09f, 0f), (0f, 0.09f));
            for (var i = 0; i < 6; i++)
            {
                var height = 0.34f + i * 0.11f;
                Shape(hat, "Star", star, MeshFactory.Paint("HatGold", Gold, 0.6f), Quaternion.Euler(0f, i * 140f, 0f) * new Vector3(0f, height, 0.47f - (height - 0.34f) * 0.48f), Vector3.one, Quaternion.identity);
            }
        }

        private static void Crown(Transform hat)
        {
            var gold = MeshFactory.Paint("HatGold", Gold, 0.6f);
            Shape(hat, "Ring", Turned("CrownRing", (0.62f, 0f), (0.64f, 0.34f), (0.58f, 0.34f), (0.56f, 0f)), gold, Vector3.zero, Vector3.one, Quaternion.identity);
            var spike = Turned("CrownSpike", (0.13f, 0f), (0f, 0.34f));
            var jewel = Turned("CrownJewel", (0f, -0.08f), (0.08f, 0f), (0f, 0.08f));
            for (var i = 0; i < 6; i++)
            {
                var way = Quaternion.Euler(0f, i * 60f, 0f);
                Shape(hat, "Spike", spike, gold, way * new Vector3(0f, 0.33f, 0.6f), Vector3.one, Quaternion.identity);
                Shape(hat, "Jewel", jewel, MeshFactory.Paint("HatJewel", new Color(0.86f, 0.14f, 0.3f), 0.8f), way * new Vector3(0f, 0.22f, 0.65f), Vector3.one, Quaternion.identity);
            }
        }

        private static void Felt(Transform hat, string name, Color color, params (float radius, float height)[] profile) =>
            Shape(hat, name, Turned(name, profile), MeshFactory.Paint($"Felt-{name}", color), Vector3.zero, Vector3.one, Quaternion.identity);

        private static Mesh Turned(string name, params (float radius, float height)[] profile) =>
            MeshFactory.Lathe(name, 14, Array.ConvertAll(profile, point => new Vector2(point.radius, point.height)));
    }
}
