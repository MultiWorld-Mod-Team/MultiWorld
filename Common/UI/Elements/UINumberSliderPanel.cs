using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent.UI.Elements;

namespace MultiWorld.Common.UI.Elements
{
    public class UINumberSliderPanel : UIPanel
    {
        private const int RowHeight = 40;
        /// <summary>
        /// Holds the display text and value settings for a slider row.
        /// </summary>
        /// <param name="Text">The label displayed beside the slider.</param>
        /// <param name="Min">The minimum selectable value.</param>
        /// <param name="Max">The maximum selectable value.</param>
        /// <param name="Increment">The step between selectable values.</param>
        /// <param name="Start">The initial slider value.</param>
        /// <param name="ColorMethod">The optional color gradient for the slider.</param>
        /// <param name="SliderColor">The optional slider highlight color.</param>
        /// <param name="OnValueChanged">The optional callback invoked when the value changes.</param>
        public record SliderInfo(
            string Text,
            int Min,
            int Max,
            int Increment,
            int Start,
            Utils.ColorLerpMethod ColorMethod = null,
            Color? SliderColor = null,
            Action<int> OnValueChanged = null
        );

        /// <summary>
        /// Builds a labeled panel containing the supplied numeric sliders.
        /// </summary>
        /// <param name="header">The title shown at the top of the panel.</param>
        /// <param name="sliders">The slider rows to add to the panel.</param>
        public UINumberSliderPanel(string header, IEnumerable<SliderInfo> sliders)
        {
            var list = sliders.ToList();
            Height.Set(list.Count * RowHeight + 40 + PaddingTop + PaddingBottom, 0);
            var head = new UIText(header, 0.5f, true)
            {
                HAlign = 0.5f
            };
            head.Top.Set(10, 0);
            Append(head);
            int y = 40;
            foreach (var x in list)
            {
                var text = new UIText($"{x.Text} {x.Start}")
                {
                    HAlign = 0f,
                    Top = { Pixels = y }
                };
                text.Width.Set(0, 0.5f);

                var slider = new UINumberSlider(x.Min, x.Max, x.Increment,x.Start)
                {
                    DrawTicks = true,
                    HAlign = 1f,
                    Top = { Pixels = y }
                };

                slider.Left.Set(-10, 0);

                if (x.ColorMethod != null)
                    slider.ColorMethod = x.ColorMethod;

                if (x.SliderColor != null)
                    slider.SliderColor = x.SliderColor.Value;
                if (x.OnValueChanged != null)
                    slider.OnValueChanged += x.OnValueChanged;

                slider.OnValueChanged += v => text.SetText($"{x.Text} {v}");

                Append(text);
                Append(slider);

                y += RowHeight;
            }
        }
    }
}
