using MarketCrash.Audio;
using MarketCrash.Net;

namespace MarketCrash.UI
{
    /// <summary>How well a crop sold, in one word, with the sound for it.</summary>
    public readonly struct MarketVerdict
    {
        public enum Kinds
        {
            Crash,
            Low,
            Fair,
            Good,
            Boom,
        }

        private const int CrashBelow = -50;
        private const int LowBelow = -12;
        private const int GoodAbove = 12;
        private const int BoomAbove = 60;

        private MarketVerdict(Kinds kind, int change)
        {
            Kind = kind;
            Change = change;
        }

        public Kinds Kind { get; }

        /// <summary>Percent above or below the usual price.</summary>
        public int Change { get; }

        public string Word => Kind switch
        {
            Kinds.Crash => "CRASH!",
            Kinds.Low => "Too many",
            Kinds.Good => "Good",
            Kinds.Boom => "BOOM!",
            _ => "Fair",
        };

        public Sound Sound => Kind switch
        {
            Kinds.Crash => Sound.Crash,
            Kinds.Low => Sound.Refuse,
            Kinds.Good => Sound.Coins,
            Kinds.Boom => Sound.LevelUp,
            _ => Sound.Confirm,
        };

        public static MarketVerdict Of(CropSale sale)
        {
            var change = UiText.PercentChange(sale.Price, sale.UsualPrice);
            var kind = change <= CrashBelow ? Kinds.Crash : change < LowBelow ? Kinds.Low : change <= GoodAbove ? Kinds.Fair : change < BoomAbove ? Kinds.Good : Kinds.Boom;
            return new MarketVerdict(kind, change);
        }
    }
}
