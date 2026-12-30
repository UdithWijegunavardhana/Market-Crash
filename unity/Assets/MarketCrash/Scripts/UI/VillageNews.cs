using System.Linq;
using MarketCrash.Net;

namespace MarketCrash.UI
{
    /// <summary>Finds what the others did between two snapshots, to tell it in one line.</summary>
    public class VillageNews
    {
        private VillageSnapshot before;

        /// <summary>Number of the goal that was just reached, or null.</summary>
        public int? ReachedGoal { get; private set; }

        /// <summary>For when the player leaves the village.</summary>
        public void Forget()
        {
            before = null;
            ReachedGoal = null;
        }

        /// <returns>The most important news since the last call, or null. Nothing is news in the first snapshot.</returns>
        public string Next(VillageSnapshot now)
        {
            var old = before;
            before = now;
            ReachedGoal = old != null && now.Goal.Number > old.Goal.Number ? old.Goal.Number : (int?)null;
            if (old == null) return null;
            if (ReachedGoal != null) return $"{old.Goal.Name}: done! Every farm gets {old.Goal.Pays} coins.";
            return ContestNews(old, now) ?? TownNews(old, now) ?? NewOffer(old, now) ?? NewMessage(old, now) ?? (old.MarketDay.Rumour == null && now.MarketDay.Rumour != null ? RumourChip.Tell(now) : null);
        }

        private static string ContestNews(VillageSnapshot old, VillageSnapshot now)
        {
            var last = now.Contest?.Last;
            var before = old.Contest?.Last;
            if (last == null || (before != null && before.Rival == last.Rival && before.Ours == last.Ours && before.Theirs == last.Theirs)) return null;
            return $"The week against {last.Rival} is over. {RankingPage.ResultOf(now.Contest)}";
        }

        private static string TownNews(VillageSnapshot old, VillageSnapshot now) =>
            !old.TownOrder.IsDone && now.TownOrder.IsDone && now.TownOrder.Mine > 0
                ? $"The town has everything it asked for. You get {now.TownOrder.Mine * now.TownOrder.Bonus} coins more."
                : null;

        private static string NewOffer(VillageSnapshot old, VillageSnapshot now)
        {
            var known = old.Own.Offers.Select(offer => offer.Id).DefaultIfEmpty().Max();
            var offer = now.Own.Offers.LastOrDefault(candidate => candidate.To == now.You && candidate.Id > known);
            if (offer == null) return null;
            var load = $"{offer.Crates} {now.CropOf(offer.Crop).Many}";
            var from = UiText.Plain(now.NameOf(offer.From));
            return offer.Price == 0 ? $"{from} wants to give you {load}." : $"{from} offers you {load} for {offer.Price} coins.";
        }

        private static string NewMessage(VillageSnapshot old, VillageSnapshot now)
        {
            var known = old.Messages.Select(message => message.Id).DefaultIfEmpty().Max();
            var message = now.Messages.LastOrDefault(candidate => candidate.Farm != now.You && candidate.Id > known);
            return message == null ? null : $"{UiText.Plain(now.NameOf(message.Farm))}: {UiText.Plain(message.Text)}";
        }
    }
}
