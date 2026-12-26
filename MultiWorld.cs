using Microsoft.Xna.Framework;
using MultiWorld.Common.Systems;
using MultiWorld.Common.Types;
using MultiWorld.Common.UI.States;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.IO;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.UI;
using Terraria.UI;

namespace MultiWorld
{
    public partial class MultiWorld : Mod
    {
        private MetaData MetaData;
        public static readonly string MainDir = Path.Combine(Main.SavePath, nameof(MultiWorld));
        public static readonly string Asset = Path.Combine(MainDir, "Asset");
        public static readonly string WorldSetting = Path.Combine(MainDir, "Setting");

        private static readonly FieldInfo PlayerEntityIdField = typeof(Player).GetField("entityId", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// Creates the settings directory and installs the mod's Terraria hooks.
        /// </summary>
        public override void Load()
        {
            Directory.CreateDirectory(WorldSetting);
            LoadHook();
            LoadIL();
        }

        /// <summary>
        /// Removes the hooks installed during mod loading.
        /// </summary>
        public override void Unload()
        {
            UnloadHook();
            UnloadIL();
        }

        /// <summary>
        /// Sorts world entries by name while placing invalid entries after valid ones.
        /// </summary>
        /// <param name="data1">The first world entry to compare.</param>
        /// <param name="data2">The second world entry to compare.</param>
        private static int WorldListSortMethod(WorldFileData data1, WorldFileData data2)
        {
            if (data1 == null && data2 == null)
                return 0;

            if (data1 == null || data1.Name == null)
                return 1;

            if (data2 == null || data2.Name == null)
                return -1;

            return data1.Name.CompareTo(data2.Name);
        }

        /// <summary>
        /// Adds the MultiWorld creation button to Terraria's world-creation options.
        /// </summary>
        /// <param name="Container">The UI container that receives the button.</param>
        /// <param name="accumualtedHeight">The vertical offset where the button is placed.</param>
        private static void AddMultiWorldMenu(UIElement Container, float accumualtedHeight)
        {
            WorldManageSystem worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            worldManageSystem.genMode = 0;
            //worldManageSystem.resetChance();
            //worldManageSystem.Radius = 0;
            Container.Parent.Parent.Height = StyleDimension.FromPixels((float)(338 + 18));
            var uiSystem = ModContent.GetInstance<UIManageSystem>();
            uiSystem.uIWorldCreate = new UIWorldCreate();
            var multiworldButton = new UITextPanel<LocalizedText>(Language.GetText("Mods.MultiWorld.UI.MultiWorldButton"))
            {
                Width = StyleDimension.FromPixelsAndPercent(0f, 3f),
            }.WithFadedMouseOver(); ;
            multiworldButton.Top.Set(accumualtedHeight, 0f);
            multiworldButton.OnLeftClick += OnLeftClickMultiWorldButton;
            multiworldButton.OnMouseOver += OnMouseOverMultiWorldButton;
            multiworldButton.OnMouseOut += ClearOptionDescription;
            multiworldButton.OnUpdate += MultiworldButtonOnUpdate;
            Container.Append(multiworldButton);
        }

        /// <summary>
        /// Opens the MultiWorld generation settings page from the creation menu.
        /// </summary>
        /// <param name="_">The mouse event that triggered the click.</param>
        /// <param name="listeningElement">The UI element that received the click.</param>
        private static void OnLeftClickMultiWorldButton(UIMouseEvent _, UIElement listeningElement)
        {
            var uiSystem = ModContent.GetInstance<UIManageSystem>();
            Main.MenuUI.SetState(uiSystem.uIWorldCreate);
            Main.menuMode = 888;
        }

        /// <summary>
        /// Displays the localized description while the MultiWorld menu button is hovered.
        /// </summary>
        /// <param name="_">The mouse event that triggered the hover.</param>
        /// <param name="listeningElement">The UI element receiving the hover.</param>
        private static void OnMouseOverMultiWorldButton(UIMouseEvent _, UIElement listeningElement)
        {
            var UIWorldCreation_descriptionTextInfo = typeof(UIWorldCreation).GetField("_descriptionText", BindingFlags.Instance | BindingFlags.NonPublic);
            var UIWorldCreation_descriptionText = (UIText)UIWorldCreation_descriptionTextInfo.GetValue(Main.MenuUI.CurrentState);
            UIWorldCreation_descriptionText.SetText(Language.GetText("Mods.MultiWorld.UI.Description.MultiWorldButton"));
        }

        /// <summary>
        /// Updates the creation button appearance when a MultiWorld mode is selected.
        /// </summary>
        /// <param name="listeningElement">The MultiWorld creation button to update.</param>
        private static void MultiworldButtonOnUpdate(UIElement listeningElement)
        {
            WorldManageSystem worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            var multiworldButton = listeningElement as UITextPanel<LocalizedText>;
            if (worldManageSystem.genMode > 0) multiworldButton.BackgroundColor = Color.DarkGreen;

        }

        /// <summary>
        /// Restores the default world description when the pointer leaves a creation option.
        /// </summary>
        /// <param name="evt">The mouse event that triggered the pointer exit.</param>
        /// <param name="listeningElement">The UI element that the pointer left.</param>
        private static void ClearOptionDescription(UIMouseEvent evt, UIElement listeningElement)
        {
            if (Main.MenuUI.CurrentState is UIWorldCreation)
            {
                var UIWorldCreation_descriptionTextInfo = typeof(UIWorldCreation).GetField("_descriptionText", BindingFlags.Instance | BindingFlags.NonPublic);
                var UIWorldCreation_descriptionText = (UIText)UIWorldCreation_descriptionTextInfo.GetValue(Main.MenuUI.CurrentState);
                UIWorldCreation_descriptionText.SetText(Language.GetText("UI.WorldDescriptionDefault"));
            }
        }

        /// <summary>
        /// Checks whether a candidate tile coordinate has enough clear space for a player spawn.
        /// </summary>
        /// <param name="x">The candidate tile's horizontal coordinate.</param>
        /// <param name="y">The candidate tile's vertical coordinate.</param>
        public static bool CanSpawn(int x, int y)
        {
            if (y < 10 || y > Main.maxTilesY - 10) return false;
            for (int i = x - 1; i < x + 1; i++)
                if (!IsAir(i, y))
                    return false;

            for (int i = y - 2; i < y + 2; i++)
                if (!IsAir(x, i))
                    return false;
            return true;
        }

        /// <summary>
        /// Checks whether a tile is in bounds and contains neither an active tile nor liquid.
        /// </summary>
        /// <param name="x">The tile's horizontal coordinate.</param>
        /// <param name="y">The tile's vertical coordinate.</param>
        public static bool IsAir(int x, int y)
        {
            if (x < 0 || x >= Main.maxTilesX || y < 0 || y >= Main.maxTilesY)
                return false;

            return !(Main.tile[x, y].HasUnactuatedTile || Main.tile[x, y].LiquidAmount > 0);
        }
    }
}
