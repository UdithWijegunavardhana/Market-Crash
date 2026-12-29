using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>Smooth, but no more frames than anyone can see, to spare the battery.</summary>
    public static class FrameRate
    {
        private const int Target = 60;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Limit() => Application.targetFrameRate = Target;
    }
}
