using MarketCrash.Games.Farming;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Builders for the small elements that lists create at runtime.</summary>
    public static class UiElements
    {
        private const float MinGap = 0.1f;

        public static Label Text(string text, params string[] classes) => WithClasses(new Label(text), classes);

        public static VisualElement Box(params string[] classes) => WithClasses(new VisualElement(), classes);

        /// <summary>Colored disc with the crop's initial. Colors are the crop-- classes in Common.uss.</summary>
        public static Label CropToken(CropDef crop) => CropToken(crop.Id, crop.Name);

        public static Label CropToken(string cropId, string cropName) =>
            Token(cropName, $"crop--{cropId}");

        /// <summary>Disc with an initial. The class gives it a color.</summary>
        public static Label Token(string name, string colorClass) => Text(UiText.Initial(name), "avatar", colorClass);

        /// <summary>
        /// The space between two panels: top and bottom edge, as fractions of the screen from the top.
        /// False when it is too small to use, or not laid out yet.
        /// </summary>
        public static bool TryGetGap(VisualElement above, VisualElement below, out Vector2 gap)
        {
            gap = new Vector2(above.worldBound.yMax, below.worldBound.yMin) / above.panel.visualTree.layout.height;
            return gap.y - gap.x > MinGap;
        }

        /// <summary>A title over a smaller caption, filling the free width of a list row.</summary>
        public static VisualElement TitleAndCaption(string title, string caption)
        {
            var box = Box("row-text");
            box.Add(Text(title, "row-title"));
            box.Add(Text(caption, "row-caption"));
            return box;
        }

        private static T WithClasses<T>(T element, string[] classes) where T : VisualElement
        {
            foreach (var name in classes) element.AddToClassList(name);
            return element;
        }
    }
}
