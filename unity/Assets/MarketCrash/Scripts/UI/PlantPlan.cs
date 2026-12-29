using System;
using System.Collections.Generic;
using System.Linq;
using MarketCrash.Games.Farming;

namespace MarketCrash.UI
{
    /// <summary>
    /// The plan being edited during the plant stage, before it is sent. It remembers which plot holds which
    /// crop, though the server only needs the totals. Limits mirror validatePlant in
    /// packages/farming/src/rules.ts so refusals show at once. The server re-checks every move.
    /// </summary>
    public class PlantPlan
    {
        /// <summary>Each further plot costs this much more, as in landPrice in rules.ts.</summary>
        private const int LandPriceStep = 10;

        private string[] field = Array.Empty<string>();

        public int BuyLand { get; private set; }

        /// <summary>Crop id per owned plot, null where nothing is planted.</summary>
        public IReadOnlyList<string> Field => field;

        /// <summary>Start over, or continue from a move the server already has.</summary>
        public void Reset(FarmingView view, PlantMove sent = null)
        {
            field = new string[view.Me?.Plots ?? 0];
            BuyLand = sent?.BuyLand ?? 0;
            if (sent == null) return;
            var planted = view.Crops
                .SelectMany(crop => Enumerable.Repeat(crop.Id, sent.Plant.TryGetValue(crop.Id, out var count) ? count : 0))
                .Take(field.Length).ToArray();
            planted.CopyTo(field, 0);
        }

        public int PlotsOf(CropDef crop) => field.Count(cropId => cropId == crop.Id);

        public bool Owns(int plot) => plot >= 0 && plot < field.Length;

        /// <summary>Whether this crop can go in the plot, counting the seed it would replace as refunded.</summary>
        public bool CanPlant(FarmingView view, int plot, CropDef crop)
        {
            var refund = view.Crops.FirstOrDefault(c => c.Id == field[plot])?.SeedCost ?? 0;
            return Cost(view) - refund + crop.SeedCost <= view.Me.Money;
        }

        public void SetPlot(int plot, string cropId) => field[plot] = cropId;

        public void ChangeLand(int step) => BuyLand += step;

        public int Cost(FarmingView view) =>
            view.Crops.Sum(crop => PlotsOf(crop) * crop.SeedCost)
            + Enumerable.Range(0, BuyLand).Sum(i => view.Me.LandPrice + i * LandPriceStep);

        public bool CanAddLand(FarmingView view) =>
            view.Me.Plots + BuyLand < view.Me.MaxPlots && Cost(view) + NextLandPrice(view) <= view.Me.Money;

        public int NextLandPrice(FarmingView view) => view.Me.LandPrice + BuyLand * LandPriceStep;

        public PlantMove ToMove() => new PlantMove
        {
            Plant = field.Where(cropId => cropId != null).GroupBy(cropId => cropId).ToDictionary(crop => crop.Key, crop => crop.Count()),
            BuyLand = BuyLand,
        };
    }
}
