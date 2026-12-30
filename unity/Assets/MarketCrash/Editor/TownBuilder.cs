using System.Linq;
using MarketCrash.UI;
using MarketCrash.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarketCrash.EditorTools
{
    /// <summary>Builds the life in the middle of the village: shopkeeper, travelling merchant, shared field and festival.</summary>
    public static class TownBuilder
    {
        private const float BedSize = 2.3f;
        private const float BedSpace = 2.45f;
        private const int BedsAcross = 4;
        /// <summary>As in packages/village/src/field.ts.</summary>
        private const int FieldRows = 8;
        private const float PoleRing = 6.1f;
        private const float PoleHeight = 2.9f;
        private const int Poles = 9;
        private const float FirstPole = -125f;
        private const float PoleTurn = 250f / (Poles - 1);
        private const int FlagsPerString = 7;

        private static readonly Color[] Party = { new Color(0.91f, 0.28f, 0.24f), new Color(1f, 0.78f, 0.2f), new Color(0.26f, 0.6f, 0.9f), new Color(0.4f, 0.72f, 0.3f), new Color(0.7f, 0.42f, 0.84f) };

        public static TownLife Build(Transform world, NameTags tags, Farmer[] people, CropCatalog crops)
        {
            var root = Group(world, "Town Life", Vector3.zero);
            var shopkeeper = Person(root, people[1], "Shopkeeper", "chef", new Color(0.85f, 0.2f, 0.18f));
            var shopSpots = new[] { Spot(root, new Vector3(2.15f, 0f, -0.4f), 190f), Spot(root, new Vector3(-2.5f, 0f, -2.4f), 172f) };
            var stall = Group(root, "Merchant", VillageMap.MerchantStall.position);
            stall.localRotation = VillageMap.MerchantStall.Rotation;
            Wagon(stall);
            var merchant = Person(stall, people[2], "Merchant Figure", "wizard", new Color(0.98f, 0.76f, 0.2f));
            merchant.transform.localPosition = new Vector3(-0.5f, 0f, 1.35f);

            var town = root.gameObject.AddComponent<TownLife>();
            town.Configure(tags, shopkeeper, shopSpots, stall.gameObject, merchant, Field(root, crops), new[] { Bunting(root), Tables(root), Maypole(root) }, new[]
            {
                View(Sight.Shop, new Vector3(2f, 1f, -0.4f), new Vector3(-0.12f, 0.3f, -1f), 3.6f, 3.3f),
                View(Sight.Merchant, VillageMap.MerchantStall.At(0f, 0.6f) + Vector3.up * 1.6f, new Vector3(-0.3f, 0.34f, -1f), 4.6f, 4f),
                View(Sight.Field, VillageMap.Field, new Vector3(0f, 0.85f, -1f), 10.6f, 6.5f),
                View(Sight.Square, new Vector3(0f, 1.1f, -1f), new Vector3(0f, 0.42f, -1f), 13f, 8f),
            });
            return town;
        }

        private static TownLife.View View(Sight sight, Vector3 focus, Vector3 direction, float width, float height) =>
            new TownLife.View { sight = sight, shot = new CameraRig.Shot { focus = focus, direction = direction, width = width, height = height } };

        private static Farmer Person(Transform parent, Farmer prefab, string name, string hat, Color ribbon)
        {
            var person = Object.Instantiate(prefab, parent);
            person.name = name;
            person.DressFor(hat, ribbon);
            return person;
        }

        private static SharedField Field(Transform parent, CropCatalog crops)
        {
            var root = Group(parent, "Shared Field", VillageMap.Field);
            var earth = MeshFactory.Known("Soil");
            var beds = Enumerable.Range(0, FieldRows).Select(i =>
            {
                var bed = Group(root, $"Row {i + 1}", new Vector3((i % BedsAcross - (BedsAcross - 1) / 2f) * BedSpace, 0.04f, (i / BedsAcross == 0 ? 1f : -1f) * BedSpace / 2f));
                var soil = PrefabFactory.Shape(bed, "Bed", MeshFactory.SoilBed($"SoilBed{i % 4}", BedSize, 3, 0.1f, i % 4), earth, Vector3.down * 0.02f, Vector3.one, Quaternion.identity);
                soil.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                var view = bed.gameObject.AddComponent<PlotView>();
                view.Configure(soil, Group(bed, "Wild", Vector3.zero).gameObject, crops);
                return view;
            }).ToArray();
            foreach (var side in new[] { -1f, 1f }) PrefabFactory.Part(root, "Village/barrel", new Vector3(side * 5.2f, 0f, 2.7f), 2.6f, side * 40f);
            PrefabFactory.Part(root, "Nature/sign", new Vector3(0f, 0f, 3.2f), 2.6f, 180f);
            PrefabFactory.Part(root, "Village/wheelbarrow", new Vector3(4.3f, 0f, 3.1f), 2.4f, 200f);
            var field = root.gameObject.AddComponent<SharedField>();
            field.Configure(beds);
            return field;
        }

        /// <summary>A covered wagon with striped cloth, and packets of seeds beside it.</summary>
        private static void Wagon(Transform parent)
        {
            var parts = new GameObject("Parts").transform;
            var wood = MeshFactory.Paint("BridgeWood", new Color(0.66f, 0.44f, 0.26f));
            var dark = MeshFactory.Paint("BridgeRail", new Color(0.5f, 0.32f, 0.19f));
            var wheel = MeshFactory.Lathe("WagonWheel", 16, new Vector2(0f, -0.05f), new Vector2(0.42f, -0.05f), new Vector2(0.42f, 0.05f), new Vector2(0f, 0.05f));
            PrefabFactory.Block(parts, wood, new Vector3(0f, 0.62f, 0f), new Vector3(2.6f, 0.1f, 1.3f), Quaternion.identity);
            foreach (var side in new[] { -1f, 1f })
            {
                PrefabFactory.Block(parts, wood, new Vector3(0f, 0.82f, side * 0.64f), new Vector3(2.6f, 0.34f, 0.06f), Quaternion.identity);
                foreach (var end in new[] { -0.85f, 0.85f }) PrefabFactory.Shape(parts, "Wheel", wheel, dark, new Vector3(end, 0.42f, side * 0.74f), Vector3.one, Quaternion.Euler(90f, 0f, 0f));
            }
            var arch = Enumerable.Range(0, 9).Select(i => Quaternion.Euler(0f, 0f, i * 22.5f) * Vector3.right).Select(way => new Vector2(way.x * 0.7f, way.y * 0.95f)).ToArray();
            for (var i = 0; i < 6; i++)
                PrefabFactory.Shape(parts, "Cloth", MeshFactory.Extrude("WagonCloth", 0.43f, arch), MeshFactory.Paint(i % 2 == 0 ? "WagonPurple" : "WagonCream", i % 2 == 0 ? new Color(0.52f, 0.3f, 0.68f) : new Color(0.99f, 0.93f, 0.8f)),
                    new Vector3(-1.075f + i * 0.43f, 0.98f, 0f), Vector3.one, Quaternion.Euler(0f, 90f, 0f));
            MeshFactory.Merge("Wagon", parts.gameObject).transform.SetParent(parent, false);
            PrefabFactory.Part(parent, "Village/sack", new Vector3(0.75f, 0f, 1.3f), 3f, 30f);
            PrefabFactory.Part(parent, "Village/sack", new Vector3(1.3f, 0f, 1.05f), 2.6f, 110f);
            PrefabFactory.Part(parent, "Village/barrel", new Vector3(-1.55f, 0f, 0.95f), 2.6f);
        }

        /// <summary>Strings of flags on poles around the back and sides of the square, so none hangs before the camera.</summary>
        private static GameObject Bunting(Transform parent)
        {
            var parts = new GameObject("Parts").transform;
            var wood = MeshFactory.Paint("BridgeWood", new Color(0.66f, 0.44f, 0.26f));
            var flag = MeshFactory.Extrude("Flag", 0.02f, new Vector2(-0.17f, 0f), new Vector2(0f, -0.38f), new Vector2(0.17f, 0f));
            Vector3 Pole(int i) => Quaternion.Euler(0f, FirstPole + i * PoleTurn, 0f) * Vector3.forward * PoleRing;
            for (var i = 0; i < Poles; i++)
            {
                PrefabFactory.Block(parts, wood, Pole(i) + Vector3.up * PoleHeight / 2f, new Vector3(0.1f, PoleHeight, 0.1f), Quaternion.identity);
                if (i == Poles - 1) continue;
                Vector3 Hang(float t) => Vector3.Lerp(Pole(i), Pole(i + 1), t) + Vector3.up * (PoleHeight - 0.06f - 1.6f * t * (1f - t));
                for (var f = 0; f < FlagsPerString; f++)
                {
                    var from = Hang((float)f / FlagsPerString);
                    var to = Hang((f + 1f) / FlagsPerString);
                    var along = to - from;
                    PrefabFactory.Block(parts, MeshFactory.Paint("Rope", new Color(0.93f, 0.88f, 0.76f)), (from + to) / 2f, new Vector3(0.03f, 0.03f, along.magnitude), Quaternion.LookRotation(along));
                    PrefabFactory.Shape(parts, "Flag", flag, MeshFactory.Paint($"Party{(i + f) % Party.Length}", Party[(i + f) % Party.Length]), (from + to) / 2f, Vector3.one, Quaternion.LookRotation(along) * Quaternion.Euler(0f, 90f, 0f));
                }
            }
            var bunting = Finish(parent, "Bunting", parts);
            WithoutShadows(bunting.transform);
            return bunting;
        }

        /// <summary>Tables with food on both sides of the square.</summary>
        private static GameObject Tables(Transform parent)
        {
            var root = Group(parent, "Tables", Vector3.zero);
            var wood = MeshFactory.Paint("BridgeWood", new Color(0.66f, 0.44f, 0.26f));
            var cloth = MeshFactory.Paint("TableCloth", new Color(0.97f, 0.94f, 0.88f));
            var food = new[] { "pumpkin", "tomato", "corn", "carrot", "watermelon", "cabbage" };
            var index = 0;
            foreach (var (place, turn) in new[] { (new Vector3(-4.7f, 0f, -1.4f), 68f), (new Vector3(5f, 0f, 1.7f), -62f), (new Vector3(-4.6f, 0f, 3.6f), 118f) })
            {
                var table = Group(root, "Table", place);
                table.localRotation = Quaternion.Euler(0f, turn, 0f);
                PrefabFactory.Block(table, cloth, new Vector3(0f, 0.66f, 0f), new Vector3(2.3f, 0.07f, 0.9f), Quaternion.identity);
                PrefabFactory.Block(table, MeshFactory.Paint("Party0", Party[0]), new Vector3(0f, 0.665f, 0f), new Vector3(2.34f, 0.07f, 0.3f), Quaternion.identity);
                foreach (var side in new[] { -1f, 1f })
                {
                    PrefabFactory.Block(table, wood, new Vector3(side * 0.95f, 0.32f, 0f), new Vector3(0.1f, 0.64f, 0.7f), Quaternion.identity);
                    PrefabFactory.Block(table, wood, new Vector3(0f, 0.32f, side * 0.85f), new Vector3(2f, 0.07f, 0.3f), Quaternion.identity);
                }
                foreach (var x in new[] { -0.75f, 0f, 0.75f })
                {
                    var dish = Group(table, "Dish", new Vector3(x, 0.86f, 0f));
                    IconBuilder.Place(food[index++ % food.Length], dish);
                    dish.localScale = Vector3.one * 0.36f;
                    WithoutShadows(dish);
                }
            }
            return Hidden(root);
        }

        /// <summary>A tall pole with a wreath and ribbons, as the heart of a full festival.</summary>
        private static GameObject Maypole(Transform parent)
        {
            var parts = new GameObject("Parts").transform;
            var white = MeshFactory.Paint("MaypoleWhite", new Color(0.98f, 0.95f, 0.88f));
            var leaves = MeshFactory.Paint("HatLeaf", new Color(0.35f, 0.62f, 0.25f));
            var place = new Vector3(-3.1f, 0f, 1.2f);
            const float height = 4.6f;
            PrefabFactory.Block(parts, white, place + Vector3.up * height / 2f, new Vector3(0.14f, height, 0.14f), Quaternion.identity);
            var ring = MeshFactory.Lathe("MaypoleRing", 18, new Vector2(0.62f, 0f), new Vector2(0.74f, 0.09f), new Vector2(0.62f, 0.18f), new Vector2(0.5f, 0.09f), new Vector2(0.62f, 0f));
            PrefabFactory.Shape(parts, "Wreath", ring, leaves, place + Vector3.up * (height - 0.5f), Vector3.one, Quaternion.identity);
            for (var i = 0; i < 10; i++)
            {
                var way = Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward;
                var from = place + way * 0.62f + Vector3.up * (height - 0.45f);
                var to = place + way * 1.5f + Vector3.up * 0.5f;
                PrefabFactory.Block(parts, MeshFactory.Paint($"Party{i % Party.Length}", Party[i % Party.Length]), (from + to) / 2f, new Vector3(0.1f, 0.02f, Vector3.Distance(from, to)), Quaternion.LookRotation(to - from));
            }
            var pole = Finish(parent, "Maypole", parts);
            var confetti = SeasonBuilder.Air(pole.transform, "Confetti", Party[1], 16f, 0.09f, 1.1f);
            var main = confetti.main;
            main.startColor = new ParticleSystem.MinMaxGradient(Rainbow()) { mode = ParticleSystemGradientMode.RandomColor };
            confetti.GetComponent<ParticleSystemRenderer>().sharedMaterial = MeshFactory.SeeThrough("Confetti", Color.white);
            return pole;
        }

        private static Gradient Rainbow()
        {
            var gradient = new Gradient { mode = GradientMode.Fixed };
            gradient.SetKeys(Party.Select((color, i) => new GradientColorKey(color, (i + 1f) / Party.Length)).ToArray(), new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        private static GameObject Finish(Transform parent, string name, Transform parts)
        {
            var root = Group(parent, name, Vector3.zero);
            MeshFactory.Merge(name, parts.gameObject).transform.SetParent(root, false);
            return Hidden(root);
        }

        /// <summary>For small things, to keep a full square light for phones.</summary>
        private static void WithoutShadows(Transform root)
        {
            foreach (var part in root.GetComponentsInChildren<Renderer>(true)) part.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static GameObject Hidden(Transform root)
        {
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        private static Transform Spot(Transform parent, Vector3 place, float turn)
        {
            var spot = Group(parent, "Shopkeeper Spot", place);
            spot.localRotation = Quaternion.Euler(0f, turn, 0f);
            return spot;
        }

        private static Transform Group(Transform parent, string name, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }
    }
}
