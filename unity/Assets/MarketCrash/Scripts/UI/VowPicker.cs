using System;
using System.Collections.Generic;
using MarketCrash.Net;
using UnityEngine.UIElements;

namespace MarketCrash.UI
{
    /// <summary>A promise for a secret deal: a button that goes between bringing a crop and leaving it at home, and the crop.</summary>
    public class VowPicker
    {
        private readonly Button kindButton;
        private readonly Chooser crops;
        private readonly string who;
        private readonly Action changed;
        private bool avoids;

        /// <param name="who">Who promises, such as "I".</param>
        public VowPicker(VisualElement row, string who, bool avoids, Action changed)
        {
            this.who = who;
            this.avoids = avoids;
            this.changed = changed;
            kindButton = UiElements.SmallButton("", "button--sky", Turn);
            kindButton.AddToClassList("vow-kind");
            crops = new Chooser(changed);
            row.Add(kindButton);
            row.Add(crops);
            ShowKind();
        }

        public Vow Picked => new Vow { Kind = avoids ? Vow.Avoid : Vow.Bring, Crop = crops.PickedId };

        public void Show(IReadOnlyList<Chooser.Option> options) => crops.Show(options);

        private void Turn()
        {
            avoids = !avoids;
            ShowKind();
            changed();
        }

        private void ShowKind() => kindButton.text = avoids ? $"{who} bring no" : $"{who} bring";
    }
}
