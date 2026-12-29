using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Keeps the screens clear of notches, status bars and gesture areas.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class SafeAreaPadding : MonoBehaviour
    {
        private VisualElement screens;
        private Rect applied;

        private void OnEnable()
        {
            screens = GetComponent<UIDocument>().rootVisualElement.Q("screens");
            applied = Rect.zero;
        }

        private void Update()
        {
            var safe = Screen.safeArea;
            var panelHeight = screens.layout.height;
            if (safe == applied || float.IsNaN(panelHeight) || panelHeight <= 0f) return;
            applied = safe;
            var scale = panelHeight / Screen.height;
            screens.style.paddingTop = (Screen.height - safe.yMax) * scale;
            screens.style.paddingBottom = safe.yMin * scale;
            screens.style.paddingLeft = safe.xMin * scale;
            screens.style.paddingRight = (Screen.width - safe.xMax) * scale;
        }
    }
}
