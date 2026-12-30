using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>What a farmer has built and bought: the house, the barn, the tools and the animals.</summary>
    public class EstateView : MonoBehaviour
    {
        [Serializable]
        public struct AnimalPrefab
        {
            public string kind;
            public FarmAnimal prefab;
        }

        private const int CottageLevel = 1;

        [Tooltip("One per level. Only the current one shows.")]
        [SerializeField] private GameObject[] houses;
        [Tooltip("One per level. Only the current one shows.")]
        [SerializeField] private GameObject[] barns;
        [Tooltip("One per level. All up to the current one show.")]
        [SerializeField] private GameObject[] tools;
        [Tooltip("Stands where the barn goes.")]
        [SerializeField] private GameObject barnTree;
        [SerializeField] private Transform[] animalSpots;
        [SerializeField] private AnimalPrefab[] animalPrefabs;

        private readonly List<FarmAnimal> animals = new List<FarmAnimal>();
        private readonly List<string> kinds = new List<string>();

        /// <summary>Kind of each animal on the farm.</summary>
        public IReadOnlyList<string> Herd => kinds;

        public void Configure(GameObject[] houseLevels, GameObject[] barnLevels, GameObject[] toolLevels, GameObject tree, Transform[] spots, AnimalPrefab[] prefabs)
        {
            houses = houseLevels;
            barns = barnLevels;
            tools = toolLevels;
            barnTree = tree;
            animalSpots = spots;
            animalPrefabs = prefabs;
            ShowPlain();
        }

        /// <summary>Just the cottage, as in quick matches and on farms nobody took.</summary>
        public void ShowPlain() => Show(CottageLevel, 0, 0, Array.Empty<(string, bool)>());

        /// <param name="herd">Kind of each animal, and whether it has something to collect.</param>
        public void Show(int house, int barn, int toolLevel, IReadOnlyList<(string kind, bool ready)> herd)
        {
            for (var i = 0; i < houses.Length; i++) houses[i].SetActive(i == house - 1);
            for (var i = 0; i < barns.Length; i++) barns[i].SetActive(i == barn - 1);
            for (var i = 0; i < tools.Length; i++) tools[i].SetActive(i < toolLevel);
            barnTree.SetActive(barn == 0);

            if (!kinds.SequenceEqual(herd.Select(animal => animal.kind))) Replace(herd.Select(animal => animal.kind));
            for (var i = 0; i < animals.Count; i++) animals[i].Invites = herd[i].ready;
        }

        /// <summary>Number of the animal the ray hits, or -1.</summary>
        public int AnimalAt(Ray ray) => animals.FindIndex(animal => animal.IsHit(ray));

        private void Replace(IEnumerable<string> herd)
        {
            foreach (var animal in animals) Destroy(animal.gameObject);
            animals.Clear();
            kinds.Clear();
            foreach (var kind in herd.Take(animalSpots.Length))
            {
                var animal = Instantiate(animalPrefabs.First(entry => entry.kind == kind).prefab, animalSpots[animals.Count]);
                animals.Add(animal);
                kinds.Add(kind);
            }
        }
    }
}
