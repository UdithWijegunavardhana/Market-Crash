using System;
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

        public void Configure(Crate[] cropCrates, Transform[] pileSpots)
        {
            crates = cropCrates;
            spots = pileSpots;
        }

        /// <param name="report">Null clears the square.</param>
        public void Show(MarketDayReport report)
        {
            if (report == shown) return;
            shown = report;
            foreach (var spot in spots)
            foreach (Transform old in spot) Destroy(old.gameObject);
            if (report == null) return;
            var biggest = report.Crops.OrderByDescending(sale => sale.Crates).Take(spots.Length).ToList();
            for (var i = 0; i < biggest.Count; i++) Pile(spots[i], biggest[i]);
        }

        private void Pile(Transform spot, CropSale sale)
        {
            var prefab = crates.First(crate => crate.cropId == sale.Crop).prefab;
            var models = Mathf.Clamp(Mathf.CeilToInt((float)sale.Crates / CratesPerModel), 1, MaxModels);
            for (var i = 0; i < models; i++)
            {
                var crate = Instantiate(prefab, spot).transform;
                crate.localPosition = Vector3.up * (i * CrateHeight);
                crate.localRotation = Quaternion.Euler(0f, i * TurnPerCrate, 0f);
            }
        }
    }
}
