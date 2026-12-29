using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>
    /// Registers UI Toolkit's built-in style names before the first scene loads. Unity 6000.7 keeps them in a table
    /// that isn't thread-safe: when scene loading fills it from a background thread at the same moment, the app
    /// starts with a blank or scrambled UI.
    /// </summary>
    internal static class UiWarmUp
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void RegisterStyleNames()
        {
            RuntimeHelpers.RunClassConstructor(typeof(UIDocument).TypeHandle);
            foreach (var type in typeof(VisualElement).Assembly.GetTypes())
            {
                if (type.IsSubclassOf(typeof(VisualElement)) && !type.ContainsGenericParameters)
                    RuntimeHelpers.RunClassConstructor(type.TypeHandle);
            }
        }
    }
}
