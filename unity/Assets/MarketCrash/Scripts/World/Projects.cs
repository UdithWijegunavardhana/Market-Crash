using System;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>What the village has built together, and the building site of what comes next.</summary>
    public class Projects : MonoBehaviour
    {
        [Serializable]
        public struct Site
        {
            public GameObject done;
            public GameObject works;
            public CameraRig.Shot shot;
        }

        [Tooltip("In the order they are built.")]
        [SerializeField] private Site[] sites;

        public void Configure(Site[] buildingSites)
        {
            sites = buildingSites;
            Hide();
        }

        public void Hide() => Show(0, false);

        /// <param name="built">How many projects are finished. The next one is a building site.</param>
        public void Show(int built, bool working = true)
        {
            for (var i = 0; i < sites.Length; i++)
            {
                sites[i].done.SetActive(i < built);
                sites[i].works.SetActive(working && i == built);
            }
        }

        /// <returns>False for goals that build nothing, such as a feast.</returns>
        public bool TryGetShot(int number, out CameraRig.Shot shot)
        {
            shot = number < sites.Length ? sites[number].shot : default;
            return number < sites.Length;
        }
    }
}
