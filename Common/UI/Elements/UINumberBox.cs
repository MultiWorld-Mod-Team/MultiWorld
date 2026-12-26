using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
namespace MultiWorld.Common.UI.Elements
{
    public class UINumberBox : UITextPanel<string>
    {
        public int Number { get; set; }
        public int Min { get; set; }
        public int Max { get; set; }
        public string Message { get;}
        public event Action<int> OnAdd;
        public event Action<int> OnReduce;

        /// <summary>
        /// Creates a bounded number control with callbacks for increment and decrement actions.
        /// </summary>
        /// <param name="min">The minimum selectable value.</param>
        /// <param name="max">The maximum selectable value.</param>
        /// <param name="start">The initial value, clamped to the configured bounds.</param>
        /// <param name="message">The text displayed before the current value.</param>
        public UINumberBox(int min, int max, int start, string message): base($"{message}{start}")
        {
            Number = Utils.Clamp(start, min, max);
            Min = min;
            Max = max;
            Message = message;
            this.OnLeftClick += (evt, element) =>
            {

                if (Number < Max)
                {
                    Number++;
                    OnAdd?.Invoke(Number);
                    SetText($"{Message}{Number}");
                }

            };
            this.OnRightClick += (evt, element) =>
            {
                if (Number > Min)
                {
                    Number--;
                    OnReduce?.Invoke(Number);
                    SetText($"{Message}{Number}");
                }
            };
        }

        /// <summary>
        /// Draws the number control and its mouse interaction hint when hovered.
        /// </summary>
        /// <param name="spriteBatch">The sprite batch used to draw the control.</param>
        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);

            if (IsMouseHovering)
            {
                Main.instance.MouseText("Left: +1  Right: -1");
            }
        }
    }
}
