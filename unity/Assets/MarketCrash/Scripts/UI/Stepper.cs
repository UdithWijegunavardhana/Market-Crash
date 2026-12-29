using System;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>A minus button, a number and a plus button. The owner decides the value and the limits.</summary>
    public class Stepper : VisualElement
    {
        private readonly Button minus;
        private readonly Button plus;
        private readonly Label value;

        /// <param name="onStep">Called with -1 or +1.</param>
        public Stepper(Action<int> onStep)
        {
            AddToClassList("stepper");
            minus = BuildButton("-", () => onStep(-1));
            value = UiElements.Text("0", "stepper-value");
            plus = BuildButton("+", () => onStep(1));
            Add(minus);
            Add(value);
            Add(plus);
        }

        public void Set(int current, bool canDecrease, bool canIncrease)
        {
            value.text = current.ToString();
            minus.SetEnabled(canDecrease);
            plus.SetEnabled(canIncrease);
        }

        private static Button BuildButton(string text, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("button");
            button.AddToClassList("stepper-button");
            return button;
        }
    }
}
