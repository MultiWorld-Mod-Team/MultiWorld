using Microsoft.CodeAnalysis;
using Microsoft.Xna.Framework;
using MultiWorld.Common.Config;
using MultiWorld.Common.Systems;
using MultiWorld.Common.Types;
using System.IO;
using System.Reflection;
using Terraria;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace MultiWorld.Common.Players
{
    public class WorldPlayer : ModPlayer
    {
        public bool ShowrdMod = false;
        public bool do_changWorld = false;
        public bool do_respawn = false;
        public bool do_recall = false;
        public bool do_phone = false;

        /// <summary>
        /// Routes a respawning player to the map recorded for their spawn point.
        /// </summary>
        public override void OnRespawn()
        {
            base.OnRespawn();
            if (MultiWorldFileData.IsMultiWorld(Main.ActiveWorldFileData.Path))
            {
                // A player's spawn point can belong to a different map in the same MultiWorld save.
                var System = ModContent.GetInstance<WorldManageSystem>();
                var data = MultiWorldFileData.LoadMeta(Path.Combine(Path.GetDirectoryName(Main.ActiveWorldFileData.Path), "meta.world"));
                if (data == null)
                {
                    data = MultiWorldFileData.CreateMetaData();
                    System.NextWorldIndex = 0;
                }
                else
                {
                    var entityIdInfo = Player.GetType().GetField("entityId", BindingFlags.Instance | BindingFlags.NonPublic);
                    var entityId = (long)entityIdInfo.GetValue(Player);
                    System.NextWorldIndex = 0;
                    if (data.spawnPoint != null)
                    {
                        if (data.spawnPoint.TryGetValue(entityId, out int value))
                        {
                            System.NextWorldIndex = value;
                        }
                    }
                }
                if (System.NextWorldIndex.ToString() == Path.GetFileNameWithoutExtension(Main.ActiveWorldFileData.Path))
                {
                    return;
                }
                System.CurrentWorldIndex = int.Parse(Path.GetFileNameWithoutExtension(Main.ActiveWorldFileData.Path));
                do_respawn = true;
                System.ChangeWorld();
            }
        }

        /// <summary>
        /// Clears the pending world-transition flag after entering a MultiWorld map.
        /// </summary>
        public override void OnEnterWorld()
        {
            base.OnEnterWorld();
            if (MultiWorldFileData.IsMultiWorld(Main.ActiveWorldFileData.Path))
            {
                WorldPlayer player = Main.LocalPlayer.GetModPlayer<WorldPlayer>();
                player.do_changWorld = false;
            }
        }

        /// <summary>
        /// Displays the loaded mod list once when entering a RandomMod world, if enabled by the client.
        /// </summary>
        public override void PostUpdate()
        {
            base.PostUpdate();
            if (!ShowrdMod) {
                if (MultiWorldFileData.IsMultiWorld(Main.ActiveWorldFileData.Path))
                {
                    var System = ModContent.GetInstance<WorldManageSystem>();
                    if (System.metaData != null)
                    {
                        if (System.metaData.GenMode == GenMode.RandomMod)
                        {
                            ShowrdMod = true;
                            var config = ModContent.GetInstance<ClientConfig>();
                            if (config.ShowLoadedMod)
                            {
                                ChatHelper.DisplayMessage(NetworkText.FromLiteral("Custom Mod Load World"), Colors.RarityNormal, byte.MaxValue);
                                ChatHelper.DisplayMessage(NetworkText.FromLiteral("Loaded Mods:"), Colors.RarityNormal, byte.MaxValue);
                                foreach (var mod in System.LoadedMod)
                                {
                                    ChatHelper.DisplayMessage(NetworkText.FromLiteral($"- {mod}"), Colors.RarityNormal, byte.MaxValue);
                                }
                            }
                        }else
                        {
                            ShowrdMod = true;
                        }
                    }
                }
            }
        }

    }
}
