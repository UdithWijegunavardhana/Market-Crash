using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>
    /// The farms and the farmers in them. Your farm is always the first one, so the camera knows where to look.
    /// The other players take the following farms in room order.
    /// </summary>
    public class Village : MonoBehaviour
    {
        public class Resident
        {
            public PlayerSummary Player;
            public Farm Farm;
            public Farmer Farmer;
            public int Index;
        }

        [SerializeField] private Farm[] farms;
        [SerializeField] private Farmer[] farmerPrefabs;
        [SerializeField] private Color[] playerColors;
        [SerializeField] private Transform[] squareSpots;
        [SerializeField] private Transform winnerSpot;

        private readonly Dictionary<string, Farmer> farmers = new Dictionary<string, Farmer>();
        private readonly List<Resident> residents = new List<Resident>();

        public IReadOnlyList<Farm> Farms => farms;
        public IReadOnlyList<Resident> Residents => residents;
        public Vector3 WinnerPosition => winnerSpot.position;
        public Vector3 SquareFacing => winnerSpot.forward;

        public void Configure(Farm[] villageFarms, Farmer[] prefabs, Color[] colors, Transform[] spots, Transform winner)
        {
            farms = villageFarms;
            farmerPrefabs = prefabs;
            playerColors = colors;
            squareSpots = spots;
            winnerSpot = winner;
        }

        public Vector3 SquareSpot(int index) => squareSpots[index % squareSpots.Length].position;

        /// <summary>Matches farmers to the players in the room. Returns the ids of players who left.</summary>
        public IReadOnlyList<string> SetPlayers(IReadOnlyList<PlayerSummary> players, string you)
        {
            var ordered = players.OrderBy(p => p.Id == you ? 0 : 1).Take(farms.Length).ToList();
            var gone = farmers.Keys.Where(id => ordered.All(p => p.Id != id)).ToList();
            foreach (var id in gone)
            {
                Destroy(farmers[id].gameObject);
                farmers.Remove(id);
            }

            residents.Clear();
            for (var i = 0; i < ordered.Count; i++)
            {
                var player = ordered[i];
                if (!farmers.TryGetValue(player.Id, out var farmer)) farmers[player.Id] = farmer = Spawn(player.Id, IndexOf(players, player.Id));
                residents.Add(new Resident { Player = player, Farm = farms[i], Farmer = farmer, Index = i });
            }
            return gone;
        }

        private static int IndexOf(IReadOnlyList<PlayerSummary> players, string id) => players.TakeWhile(p => p.Id != id).Count();

        private Farmer Spawn(string id, int seat)
        {
            var farmer = Instantiate(farmerPrefabs[seat % farmerPrefabs.Length], transform);
            farmer.name = $"Farmer {id}";
            farmer.SetColor(playerColors[seat % playerColors.Length]);
            return farmer;
        }
    }
}
