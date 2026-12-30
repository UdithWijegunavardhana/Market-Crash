using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Net;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>The crates that everyone brought to the market day, one pile for each crop.</summary>
    public class MarketGoods : MonoBehaviour
    {
        [Serializable]
        public struct Crate
        {
            public string cropId;
            public GameObject prefab;
        }

        private const int CratesPerModel = 12;
        private const int MaxModels = 3;
        private const float CrateHeight = 0.3f;
        private const float TurnPerCrate = 17f;

        [SerializeField] private Crate[] crates;
        [SerializeField] private Transform[] spots;

        private MarketDayReport shown;
        private int shownCarts;

        public void Configure(Crate[] cropCrates, Transform[] pileSpots)
        {
            crates = cropCrates;
            spots = pileSpots;
        }

        public GameObject CrateOf(string cropId) => crates.First(crate => crate.cropId == cropId).prefab;

        /// <summary>Shows what the carts have brought so far. Every crop keeps its place while its pile grows.</summary>
        /// <param name="report">Null clears the square.</param>
        /// <param name="unloaded">The farms whose carts are here.</param>
        public void Show(MarketDayReport report, IReadOnlyCollection<string> unloaded = null)
        {
            var carts = report == null ? 0 : unloaded.Count;
            if (report == shown && carts == shownCarts) return;
            shown = report;
            shownCarts = carts;
            foreach (var spot in spots)
            foreach (Transform old in spot) Destroy(old.gameObject);
            if (report == null) return;
            var biggest = report.Crops.OrderByDescending(sale => sale.Crates).Take(spots.Length).ToList();
            var loads = report.Farms.Where(farm => unloaded.Contains(farm.Id)).Select(farm => farm.Cart).ToList();
            for (var i = 0; i < biggest.Count; i++) Pile(spots[i], biggest[i].Crop, loads.Sum(load => load.TryGetValue(biggest[i].Crop, out var count) ? count : 0));
        }

        private void Pile(Transform spot, string cropId, int count)
        {
            if (count == 0) return;
            var prefab = CrateOf(cropId);
            var models = Mathf.Clamp(Mathf.CeilToInt((float)count / CratesPerModel), 1, MaxModels);
            for (var i = 0; i < models; i++)
            {
                var crate = Instantiate(prefab, spot).transform;
                crate.localPosition = Vector3.up * (i * CrateHeight);
                crate.localRotation = Quaternion.Euler(0f, i * TurnPerCrate, 0f);
            }
        }
    }
}
