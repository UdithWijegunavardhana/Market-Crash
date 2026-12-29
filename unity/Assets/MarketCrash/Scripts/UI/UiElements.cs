using MarketCrash.Games.Farming;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>Builders for the small elements that lists create at runtime.</summary>
    public static class UiElements
    {
        public static Label Text(string text, params string[] classes) => WithClasses(new Label(text), classes);

        public static VisualElement Box(params string[] classes) => WithClasses(new VisualElement(), classes);

        /// <summary>Colored disc with the crop's initial. Colors are the crop-- classes in Common.uss.</summary>
        public static Label CropToken(CropDef crop) =>
            Text(UiText.Initial(crop.Name), "avatar", $"crop--{crop.Id}");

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
