using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>
    /// Where everything in the village stands: winding roads that fork and loop, farms at the end of their own lanes,
    /// and houses and stalls strewn along the way. The other builders ask it for places and for free ground.
    /// </summary>
    public static class VillageMap
    {
        public readonly struct Place
        {
            public readonly Vector3 position;
            public readonly float turn;

            public Place(float x, float z, float turn)
            {
                position = new Vector3(x, 0f, z);
                this.turn = turn;
            }

            public Quaternion Rotation => Quaternion.Euler(0f, turn, 0f);
            public Vector3 At(float x, float z) => position + Rotation * new Vector3(x, 0f, z);
            public Vector3 ToLocal(Vector3 point) => Quaternion.Inverse(Rotation) * (point - position);
        }

        public readonly struct Building
        {
            public readonly string model;
            public readonly Place place;
            public readonly float scale;
            public readonly float room;

            public Building(string model, float x, float z, float turn, float scale, float room)
            {
                this.model = model;
                place = new Place(x, z, turn);
                this.scale = scale;
                this.room = room;
            }
        }

        public readonly struct Road
        {
            public readonly IReadOnlyList<Vector3> path;
            public readonly float width;

            public Road(IReadOnlyList<Vector3> path, float width)
            {
                this.path = path;
                this.width = width;
            }
        }

        /// <summary>Everything within this distance of the market is level, and the hills begin behind it.</summary>
        public const float FlatRadius = 64f;
        public const float SquareRadius = 6.6f;

        private const float RoadWidth = 1.75f;
        private const float LaneWidth = 1.25f;
        private const float Step = 0.8f;
        private const float Meander = 1.5f;
        private const float MeanderSize = 0.085f;
        private const float MeanderFreeEnds = 6f;
        private const float GateDistance = 5.6f;

        private static readonly Vector3 FarmMiddle = new Vector3(0f, 0f, -2.2f);
        private static readonly Vector2 FarmHalf = new Vector2(6.8f, 10.8f);

        /// <summary>A farm looks along its turn, to its gate. The first one is the player's own.</summary>
        public static readonly Place[] Farms =
        {
            new Place(-9f, -28f, 74f), new Place(24f, -23f, -76f), new Place(-5f, -51f, 98f), new Place(-45f, -11f, 163f),
            new Place(-39f, 19f, 97f), new Place(1f, 43f, -104f), new Place(45f, 14f, -14f), new Place(24f, 46f, 167f),
        };

        public static readonly Building[] Buildings =
        {
            new Building("market_red", 0f, 2.4f, 180f, 3.6f, 2.6f),
            new Building("market_yellow", 9.4f, 6f, 214f, 2.5f, 2f),
            new Building("market_blue", -12.4f, -4.2f, 158f, 2.5f, 2f),
            new Building("market_yellow", 30.5f, -4.4f, 8f, 2.4f, 2f),
            new Building("market_red", -13.6f, 19.6f, 25f, 2.3f, 2f),
            new Building("well_blue", -4.9f, 0.9f, 150f, 2.1f, 1f),
            new Building("church_red", -7.5f, 13.6f, 152f, 4f, 3f),
            new Building("windmill_yellow", 10.5f, 29.5f, 196f, 5.5f, 3f),
            new Building("tavern_green", 19.5f, -4.6f, 12f, 4f, 3f),
            new Building("watermill_blue", 23.2f, 12.6f, 280f, 4f, 2.8f),
            new Building("home_B_yellow", -17.6f, 5.4f, 262f, 3.9f, 2.5f),
            new Building("home_B_blue", 13.4f, -13.6f, 285f, 3.9f, 2.5f),
            new Building("home_B_red", 8.4f, 17f, 20f, 3.9f, 2.5f),
            new Building("home_B_green", -25.6f, 41f, 75f, 3.8f, 2.5f),
            new Building("home_B_yellow", 17.5f, -42f, 262f, 3.8f, 2.5f),
            new Building("home_B_red", -33f, -36.6f, 20f, 3.8f, 2.5f),
            new Building("home_B_blue", 52f, -12.6f, 340f, 3.8f, 2.5f),
        };

        /// <summary>Middle and radius of each stretch of water.</summary>
        public static readonly (Vector3 middle, float radius)[] Ponds =
        {
            (Farms[0].At(-10.4f, -0.8f), 3f),
            (new Vector3(29f, 0f, 11.4f), 4.4f),
        };

        /// <summary>Where the village builds together: the big pond for a bridge, then free ground near the market.</summary>
        public static IReadOnlyList<(Vector3 position, float room)> Sites => sites ??= FindSites();

        /// <summary>The field that everybody works on together, near the market.</summary>
        public static Vector3 Field => field ??= Around(new Vector3(14f, 0f, -13f)).First(point => GroundGap(point) > FieldRoom && Sites.All(site => Vector3.Distance(site.position, point) > site.room + FieldRoom));

        /// <summary>Beside the road, where it leaves the square.</summary>
        public static readonly Place MerchantStall = new Place(5.3f, -4.6f, 205f);

        private const float FieldRoom = 5.9f;
        private const float FieldView = 12f;
        private const float SiteView = 9f;
        private const float SearchStep = 1f;
        private const float SearchTurn = 15f;
        private const float SearchReach = 40f;

        private static List<(Vector3 position, float room)> sites;
        private static List<Road> roads;
        private static Vector3? field;

        public static IReadOnlyList<Road> Roads => roads ??= Lay();

        /// <summary>Distance from a point to the nearest road, farm, building, building site, field or water. Negative inside one.</summary>
        public static float Gap(Vector3 point) => Mathf.Min(GroundGap(point), Sites.Min(site => Vector3.Distance(site.position, point) - site.room), Vector3.Distance(Field, point) - FieldRoom);

        private static float GroundGap(Vector3 point)
        {
            var gap = point.magnitude - SquareRadius;
            foreach (var road in Roads)
            foreach (var step in road.path)
                gap = Mathf.Min(gap, Vector3.Distance(step, point) - road.width / 2f);
            foreach (var farm in Farms) gap = Mathf.Min(gap, FarmGap(farm, point));
            foreach (var building in Buildings) gap = Mathf.Min(gap, Vector3.Distance(building.place.position, point) - building.room);
            foreach (var (middle, radius) in Ponds) gap = Mathf.Min(gap, Vector3.Distance(middle, point) - radius);
            return gap;
        }

        /// <summary>Whether a tree here would stand between the camera and a farm or the square.</summary>
        public static bool BlocksView(Vector3 point) =>
            Mathf.Abs(point.x) < 6f && point.z < 0f && point.z > -19f ||
            Mathf.Abs(point.x - Field.x) < FieldRoom && point.z < Field.z && point.z > Field.z - FieldView ||
            Sites.Any(site => Mathf.Abs(point.x - site.position.x) < site.room + 1f && point.z < site.position.z && point.z > site.position.z - SiteView) ||
            Farms.Select(farm => farm.ToLocal(point)).Any(local => Mathf.Abs(local.x) < 7f && local.z > 0f && local.z < 17f);

        private static List<(Vector3, float)> FindSites()
        {
            var found = new List<(Vector3 position, float room)> { Ponds[1] };
            foreach (var (near, room) in new[] { (new Vector3(9f, 0f, -9f), 1.7f), (new Vector3(-13f, 0f, -14f), 2.8f), (new Vector3(-9f, 0f, 5f), 1.5f) })
                found.Add((Around(near).First(point => GroundGap(point) > room && found.All(site => Vector3.Distance(site.position, point) > site.room + room)), room));
            return found;
        }

        /// <summary>Points around a place, the nearest first.</summary>
        private static IEnumerable<Vector3> Around(Vector3 place)
        {
            yield return place;
            for (var reach = SearchStep; reach < SearchReach; reach += SearchStep)
            for (var turn = 0f; turn < 360f; turn += SearchTurn)
                yield return place + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * reach;
        }

        private static float FarmGap(Place farm, Vector3 point)
        {
            var local = farm.ToLocal(point) - FarmMiddle;
            var beyond = new Vector2(Mathf.Abs(local.x), Mathf.Abs(local.z)) - FarmHalf;
            return Mathf.Max(beyond.x, beyond.y) < 0f ? Mathf.Max(beyond.x, beyond.y) : Vector2.Max(beyond, Vector2.zero).magnitude;
        }

        private static List<Road> Lay()
        {
            var laid = new List<Road>();
            void Add(params Vector2[] stops) => laid.Add(new Road(Wind(stops.Select(stop => new Vector3(stop.x, 0f, stop.y)).ToList()), RoadWidth));

            Add(new Vector2(-86f, -46f), new Vector2(-62f, -37f), new Vector2(-46f, -31f), new Vector2(-31f, -29.5f), new Vector2(-20f, -15f), new Vector2(-9f, -9f),
                new Vector2(0f, -3f), new Vector2(9f, -0.5f), new Vector2(17f, 5f), new Vector2(19.5f, 18f), new Vector2(31f, 30f), new Vector2(47f, 31f), new Vector2(61f, 39f), new Vector2(73f, 50f), new Vector2(90f, 55f));
            Add(new Vector2(0f, -3f), new Vector2(2.5f, -11f), new Vector2(8.5f, -21f), new Vector2(5f, -34f), new Vector2(10.5f, -47f), new Vector2(5f, -64f), new Vector2(9f, -86f));
            Add(On(laid[0], -20f, -15f), new Vector2(-25.5f, -4f), new Vector2(-23f, 9f), new Vector2(-16.5f, 24f), new Vector2(-20f, 36f), new Vector2(-13.5f, 50f), new Vector2(-21f, 66f), new Vector2(-19f, 86f));
            Add(On(laid[0], 17f, 5f), new Vector2(28f, 0.5f), new Vector2(39f, -7f), new Vector2(53f, -5f), new Vector2(66f, -15f), new Vector2(86f, -17f));
            Add(On(laid[2], -16.5f, 24f), new Vector2(-6f, 26.5f), new Vector2(4f, 22.5f), new Vector2(12f, 23f), On(laid[0], 19.5f, 18f));

            var main = laid.ToList();
            foreach (var farm in Farms)
            {
                var gate = farm.At(0f, GateDistance);
                var ahead = farm.At(0f, GateDistance + 7f);
                var joint = main.SelectMany(road => road.path).OrderBy(step => Vector3.Distance(step, ahead)).First();
                laid.Add(new Road(Wind(new List<Vector3> { gate, farm.At(0f, GateDistance + 3f), joint }), LaneWidth));
            }
            return laid;
        }

        /// <summary>The nearest point of a road, for another one to fork from.</summary>
        private static Vector2 On(Road road, float x, float z)
        {
            var fork = road.path.OrderBy(step => Vector3.Distance(step, new Vector3(x, 0f, z))).First();
            return new Vector2(fork.x, fork.z);
        }

        /// <summary>A smooth way past all stops that strays a little, as if worn by feet and carts.</summary>
        private static IReadOnlyList<Vector3> Wind(IReadOnlyList<Vector3> stops)
        {
            Vector3 Stop(int i) => i < 0 ? stops[0] * 2f - stops[1] : i >= stops.Count ? stops[^1] * 2f - stops[^2] : stops[i];
            var smooth = new List<Vector3>();
            for (var i = 0; i < stops.Count - 1; i++)
            {
                var steps = Mathf.CeilToInt(Vector3.Distance(stops[i], stops[i + 1]) / Step);
                for (var s = 0; s < steps; s++) smooth.Add(Curve(Stop(i - 1), Stop(i), Stop(i + 1), Stop(i + 2), (float)s / steps));
            }
            smooth.Add(stops[^1]);
            return smooth.Select((point, i) => point + Stray(point) * Mathf.Clamp01(Mathf.Min(i, smooth.Count - 1 - i) * Step / MeanderFreeEnds)).ToList();
        }

        private static Vector3 Stray(Vector3 point)
        {
            float Noise(float shift) => Mathf.PerlinNoise(point.x * MeanderSize + shift, point.z * MeanderSize + shift) * 2f - 1f;
            return new Vector3(Noise(120f), 0f, Noise(170f)) * Meander;
        }

        /// <summary>Catmull-Rom spline from b to c.</summary>
        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
    }
}
