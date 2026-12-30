using System;
using MarketCrash.Net;
using MarketCrash.UI;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>
    /// What goes on in the middle of the village: the shopkeeper on the square, the travelling merchant, the shared field
    /// and the decorations of a festival.
    /// </summary>
    public class TownLife : MonoBehaviour
    {
        [Serializable]
        public struct View
        {
            public Sight sight;
            public CameraRig.Shot shot;
        }

        private const string ShopkeeperTag = "shopkeeper";
        private const string MerchantTag = "merchant";

        [SerializeField] private NameTags tags;
        [SerializeField] private Farmer shopkeeper;
        [Tooltip("Before the stall, and where he calls the prices on a market day.")]
        [SerializeField] private Transform[] shopkeeperSpots;
        [SerializeField] private GameObject merchantStall;
        [SerializeField] private Farmer merchant;
        [SerializeField] private SharedField field;
        [Tooltip("One for each stage of the decoration.")]
        [SerializeField] private GameObject[] decorations;
        [SerializeField] private View[] views;

        public void Configure(NameTags nameTags, Farmer shop, Transform[] shopSpots, GameObject stall, Farmer merchantFigure, SharedField sharedField, GameObject[] stages, View[] sights)
        {
            tags = nameTags;
            shopkeeper = shop;
            shopkeeperSpots = shopSpots;
            merchantStall = stall;
            merchant = merchantFigure;
            field = sharedField;
            decorations = stages;
            views = sights;
        }

        public bool TryGetShot(Sight sight, out CameraRig.Shot shot)
        {
            var index = Array.FindIndex(views, view => view.sight == sight);
            shot = index < 0 ? default : views[index].shot;
            return index >= 0;
        }

        /// <param name="report">The market day on show, or null.</param>
        /// <param name="reveal">How far that day is, or null.</param>
        public void Show(VillageSnapshot village, Sight looking, MarketDayReport report, MarketReveal reveal, long now)
        {
            field.Show(village.Field, now);
            var stage = village.Festival?.IsOn == true ? village.Festival.Stage + 1 : 0;
            for (var i = 0; i < decorations.Length; i++) decorations[i].SetActive(i < stage);
            ShowMerchant(village, looking);
            ShowShopkeeper(village, looking, report, reveal);
        }

        public void Hide()
        {
            field.Show(null, 0);
            foreach (var decoration in decorations) decoration.SetActive(false);
            merchantStall.SetActive(false);
            tags.Remove(ShopkeeperTag);
            tags.Remove(MerchantTag);
            PlaceShopkeeper(0, Farmer.Mood.Idle);
        }

        private void Start() => Hide();

        private void ShowMerchant(VillageSnapshot village, Sight looking)
        {
            merchantStall.SetActive(village.Merchant != null);
            if (village.Merchant == null || looking != Sight.Merchant)
            {
                tags.Remove(MerchantTag);
                return;
            }
            var crop = village.CropOf(village.Merchant.Crop).Name.ToLowerInvariant();
            tags.Set(MerchantTag, merchant, "Merchant", speech: village.Merchant.Bought ? "Plant them well, my friend!" : village.Merchant.Left == 0 ? "All sold! You must be quicker." : $"Giant {crop} seeds! Only here, only today!");
        }

        private void ShowShopkeeper(VillageSnapshot village, Sight looking, MarketDayReport report, MarketReveal reveal)
        {
            var atMarket = report != null;
            PlaceShopkeeper(atMarket ? 1 : 0, atMarket ? Farmer.Mood.Idle : MoodOf(village.Own.Haggle));
            if (!atMarket && looking != Sight.Shop)
            {
                tags.Remove(ShopkeeperTag);
                return;
            }
            tags.Set(ShopkeeperTag, shopkeeper, "Shopkeeper", speech: atMarket ? ShopTalk.ToAll(village, report, reveal) : "");
        }

        private void PlaceShopkeeper(int spot, Farmer.Mood mood) => shopkeeper.GoTo(shopkeeperSpots[spot].position, shopkeeperSpots[spot].forward, mood);

        private static Farmer.Mood MoodOf(Haggle haggle) =>
            haggle == null || haggle.State == Haggle.Open ? Farmer.Mood.Idle : haggle.State == Haggle.Agreed ? Farmer.Mood.Cheer : Farmer.Mood.Sulk;
    }
}
