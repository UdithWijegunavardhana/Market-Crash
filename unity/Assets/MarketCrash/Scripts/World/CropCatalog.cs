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
            [Tooltip("Plants per plot is this number squared.")]
            public int plantsPerSide = 2;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        public Entry Find(string cropId) => entries.Find(entry => entry.cropId == cropId);

        public void Set(IEnumerable<Entry> newEntries) => entries = new List<Entry>(newEntries);
    }
}
