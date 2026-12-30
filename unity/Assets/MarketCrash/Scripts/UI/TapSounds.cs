using MarketCrash.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>A soft click for every button and tile, on all screens.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class TapSounds : MonoBehaviour
    {
        private VisualElement root;

        private void Start()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        }

        private void OnDestroy() => root?.UnregisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);

        private static void OnClick(ClickEvent click)
        {
            for (var element = click.target as VisualElement; element != null; element = element.parent)
            {
                if (!(element is Button) && !element.ClassListContains("tile")) continue;
                if (element.enabledInHierarchy) SoundPlayer.Play(Sound.Tap);
                return;
            }
        }
    }
}
