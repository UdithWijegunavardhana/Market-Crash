using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>Which 3D plant stands for which crop id.</summary>
    [CreateAssetMenu(menuName = "Market Crash/Crop Catalog")]
    public class CropCatalog : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string cropId;
            public GameObject plant;
            [Tooltip("Ridges of the plot that are planted: 1 is only the middle one.")]
            public int rows = 3;
            public int plantsPerRow = 3;
            [Tooltip("Whether all stand the same way, along the ridges.")]
            public bool aligned;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        public Entry Find(string cropId) => entries.Find(entry => entry.cropId == cropId);

        public void Set(IEnumerable<Entry> newEntries) => entries = new List<Entry>(newEntries);
    }
}
