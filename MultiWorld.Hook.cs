using MonoMod.RuntimeDetour;
using MultiWorld.Common.Systems;
using MultiWorld.Common.Systems.WorldGens;
using MultiWorld.Common.Types;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.UI;
using Terraria.Utilities;
using Terraria.WorldBuilding;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace MultiWorld
{
    public partial class MultiWorld : Mod
    {
        /// <summary>
        /// Delegate for ModLoader.GetMod(string name) method. This delegate is used to hook into the method and provide custom behavior when retrieving a mod by its name.
        /// </summary>
        /// <param name="name">The name of the mod to retrieve.</param>
        /// <returns>The mod instance if found; otherwise, null.</returns>
        private delegate Mod ModLoader_GetMod_orig(string name);
        /// <summary>
        /// Delegate for ModLoader.TryGetMod(string name, out Mod mod) method. This delegate is used to hook into the method and provide custom behavior when trying to retrieve a mod by its name.
        /// </summary>
        /// <param name="name">The name of the mod to retrieve.</param>
        /// <param name="mod">The mod instance if found; otherwise, null.</param>
        /// <returns>True if the mod is found; otherwise, false.</returns>
        private delegate bool ModLoader_TryGetMod_orig(string name, out Mod mod);
        /// <summary>
        /// Delegate for ModLoader.HasMod(string name) method. This delegate is used to hook into the method and provide custom behavior when checking if a mod exists.
        /// </summary>
        /// <param name="name">The name of the mod to check.</param>
        /// <returns>True if the mod exists; otherwise, false.</returns>
        private delegate bool ModLoader_HasMod_orig(string name);

        /// <summary>
        /// Loads the hooks for various Terraria methods and events.
        /// </summary>
        private void LoadHook()
        {
            // TmodLoader hooks.
            On_Main.GetWorldPathFromName += On_GetWorldPathFromName;
            On_Main.LoadWorlds += On_LoadWorlds;
            On_UIWorldListItem.DeleteButtonClick += On_DeleteButtonClick;
            On_WorldFileData.OnWorldRenameSuccess += On_OnWorldRenameSuccess;
            On_Player.ChangeSpawn += On_Player_ChangeSpawn;
            On_Player.RemoveSpawn += On_Player_RemoveSpawn;
            On_WorldGen.oceanDepths += On_WorldGen_oceanDepths;
            On_WorldGen.CreateNewWorld += On_WorldGen_CreateNewWorld;
            On_WorldGen.GenerateWorld += On_WorldGen_GenerateWorld;
            On_WorldGen.StartHardmode += On_WorldGen_StartHardmode;
            On_WorldFile.SaveWorld += On_WorldFile_SaveWorld;
            // Custom hooks.
            MonoModHooks.Add(typeof(ModLoader).GetMethod("GetMod", BindingFlags.Public | BindingFlags.Static),
                On_ModLoader_GetMod
            );
            MonoModHooks.Add(typeof(ModLoader).GetMethod("TryGetMod", BindingFlags.Public | BindingFlags.Static),
                On_ModLoader_TryGetMod
            );
            MonoModHooks.Add(typeof(ModLoader).GetMethod("HasMod", BindingFlags.Public | BindingFlags.Static),
                On_ModLoader_HasMod
            );
        }

        /// <summary>
        /// Unloads the hooks for various Terraria methods and events.
        /// </summary>
        private void UnloadHook()
        {
            On_Main.GetWorldPathFromName -= On_GetWorldPathFromName;
            On_Main.LoadWorlds -= On_LoadWorlds;
            On_UIWorldListItem.DeleteButtonClick -= On_DeleteButtonClick;
            On_WorldFileData.OnWorldRenameSuccess -= On_OnWorldRenameSuccess;
            On_Player.ChangeSpawn -= On_Player_ChangeSpawn;
            On_Player.RemoveSpawn -= On_Player_RemoveSpawn;
            On_WorldGen.oceanDepths -= On_WorldGen_oceanDepths;
            On_WorldGen.CreateNewWorld -= On_WorldGen_CreateNewWorld;
            On_WorldGen.GenerateWorld -= On_WorldGen_GenerateWorld;
            On_WorldGen.StartHardmode -= On_WorldGen_StartHardmode;
            On_WorldFile.SaveWorld -= On_WorldFile_SaveWorld;
        }

        /// <summary>
        /// Hook for the WorldFile.SaveWorld method.
        /// </summary>
        /// <param name="orig">Original method to call.</param>
        private void On_WorldFile_SaveWorld(On_WorldFile.orig_SaveWorld orig)
        {
            // Save the multi-world data when saving the world.
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            worldManageSystem.MultiWorldSave();
            orig();
        }

        /// <summary>
        /// Hook for the WorldGen.StartHardmode method.
        /// </summary>
        /// <param name="orig">Original method to call.</param>
        private void On_WorldGen_StartHardmode(On_WorldGen.orig_StartHardmode orig)
        {
            // Get instance of worldManageSystem and load the meta data for the current world.
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            var directory = Path.GetDirectoryName(Main.ActiveWorldFileData.Path);
            var data = MultiWorldFileData.LoadMeta(Path.Combine(directory, "meta.world"));
            // Call the original StartHardmode method to work before the multi-world logic.
            orig();
            // If data is not null.
            if (data != null)
            {
                // If the world generation mode is RandomMod.
                if (data.GenMode == GenMode.RandomMod)
                {
                    // If the game is not in multiplayer client mode and hard mode is not active.
                    if (Main.netMode != NetmodeID.MultiplayerClient && !Main.hardMode)
                    {
                        if (Main.netMode != NetmodeID.MultiplayerClient && !Main.hardMode)
                        {
                            worldManageSystem.control_ModsByName = null;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Hook for the WorldGen.GenerateWorld method.
        /// </summary>
        /// <param name="orig">Original method to call.</param>
        /// <param name="seed">Seed for the world generation.</param>
        /// <param name="progress">World generation progress.</param>
        private void On_WorldGen_GenerateWorld(On_WorldGen.orig_GenerateWorld orig, int seed, GenerationProgress progress)
        {
            // Get instance of worldManageSystem and load the meta data for the current world.
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            var directory = Path.GetDirectoryName(Main.ActiveWorldFileData.Path);
            var data = MultiWorldFileData.LoadMeta(Path.Combine(directory, "meta.world"));
            // Call the original GenerateWorld method to work before the multi-world logic.
            orig(seed, progress);
            // If data is not null and world generation mode is RandomMod.
            if (data != null)
            {
                // If the world generation mode is RandomMod.
                if (data.GenMode == GenMode.RandomMod)
                {
                    // If the game is not in multiplayer client mode and hard mode is not active.
                    if (Main.netMode != NetmodeID.MultiplayerClient && !Main.hardMode)
                    {
                        // Set the control_ModsByName to null to reset the mod control for the world.
                        worldManageSystem.control_ModsByName = null;
                    }
                }
            }
        }


        /// <summary>
        /// Hook for the ModLoader.GetMod method. This method is called when a mod is requested by its name.
        /// </summary>
        /// <param name="orig">The original mod lookup to call when no allow-list is active.</param>
        /// <param name="name">The name of the mod to look up.</param>
        /// <returns>The requested mod.</returns>
        private Mod On_ModLoader_GetMod(ModLoader_GetMod_orig orig, string name)
        {
            // Get the instance of the WorldManageSystem.
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            // If the control_ModsByName dictionary is not null
            if (worldManageSystem.control_ModsByName != null)
            {
                return worldManageSystem.control_ModsByName[name];
            }
            // Call the original GetMod method if the mod is not found in the control_ModsByName dictionary.
            return orig(name);
        }

        /// <summary>
        /// Checks the active RandomMod allow-list before delegating a mod lookup to tModLoader.
        /// </summary>
        /// <param name="orig">The original mod lookup to call when no allow-list is active.</param>
        /// <param name="name">The name of the mod to look up.</param>
        /// <param name="mod">Receives the matching mod when found.</param>
        private bool On_ModLoader_TryGetMod(ModLoader_TryGetMod_orig orig, string name, out Mod mod)
        {
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            if (worldManageSystem.control_ModsByName != null)
            {
                return worldManageSystem.control_ModsByName.TryGetValue(name, out mod);
            }
            return orig(name, out mod);
        }

        /// <summary>
        /// Checks mod availability against the active RandomMod allow-list when one is in effect.
        /// </summary>
        /// <param name="orig">The original availability check to call when no allow-list is active.</param>
        /// <param name="name">The name of the mod to check.</param>
        private bool On_ModLoader_HasMod(ModLoader_HasMod_orig orig, string name)
        {
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            if (worldManageSystem.control_ModsByName != null)
            {
                return worldManageSystem.control_ModsByName.ContainsKey(name);
            }
            return orig(name);
        }

        /// <summary>
        /// Selects the mod-generation group for a new RandomMod map before world generation starts.
        /// </summary>
        /// <param name="orig">The original world-creation method to invoke.</param>
        /// <param name="progress">The current world-generation progress, if provided.</param>
        private Task On_WorldGen_CreateNewWorld(On_WorldGen.orig_CreateNewWorld orig, GenerationProgress progress = null)
        {
            var directory = Path.GetDirectoryName(Main.ActiveWorldFileData.Path);
            var data = MultiWorldFileData.LoadMeta(Path.Combine(directory, "meta.world"));
            if (data != null)
            {
                if (data.GenMode == GenMode.RandomMod)
                {
                    var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
                    if (worldManageSystem.ModHookList.Count > 0)
                    {
                        var worldsetting = Path.Combine(MultiWorld.WorldSetting, Main.worldName.Trim().Replace(' ', '_') + ".json");
                        if (File.Exists(worldsetting)) {
                            HashSet<string> Modlist = [];
                            var text = File.ReadAllText(worldsetting);
                            var json = JsonConvert.DeserializeObject<ModSettingWorldData>(text);
                            foreach (var key in json.Group.Keys)
                            {
                                Modlist.Add(key);
                            }
                            foreach (var mod in worldManageSystem.ModHookList)
                            {
                                bool hn = false;
                                foreach (var group in json.Group.Keys)
                                {
                                    if (json.Group[group].Contains(mod))
                                    {
                                        hn = true;
                                        break;
                                    }
                                }
                                if (!(hn || json.Global.Contains(mod)))
                                {
                                    Modlist.Add(mod);
                                }
                            }
                            int index = WorldGen.genRand.Next(Modlist.Count);
                            worldManageSystem.RandomMod = Modlist.ElementAt(index);
                        } else
                        {
                            int index = WorldGen.genRand.Next(worldManageSystem.ModHookList.Count);
                            worldManageSystem.RandomMod = worldManageSystem.ModHookList.ElementAt(index);
                        }
                    }
                }
            }
            return orig(progress);
        }

        /// <summary>
        /// Restricts ocean-depth checks to the ocean surface when generating an ocean map.
        /// </summary>
        /// <param name="orig">The original ocean-depth check.</param>
        /// <param name="x">The tile's horizontal coordinate.</param>
        /// <param name="y">The tile's vertical coordinate.</param>
        private bool On_WorldGen_oceanDepths(On_WorldGen.orig_oceanDepths orig, int x, int y)
        {
            var orig_data = orig(x, y);
            if (OneBiome.Biome != string.Empty)
            {
                if (OneBiome.Biome == "Ocean")
                {
                    return y <= WorldGen.oceanLevel;
                }
                else
                {
                    return false;
                }
            }
            return orig_data;
        }

        /// <summary>
        /// Removes the player's shared spawn-map entry after Terraria removes their spawn point.
        /// </summary>
        /// <param name="orig">The original spawn-removal method.</param>
        /// <param name="self">The player whose spawn point was removed.</param>
        private void On_Player_RemoveSpawn(On_Player.orig_RemoveSpawn orig, Player self)
        {
            orig(self);
            if (MultiWorldFileData.IsMultiWorld(Main.ActiveWorldFileData.Path))
            {
                var entityId = (long)PlayerEntityIdField.GetValue(self);
                var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
                worldManageSystem.metaData.spawnPoint?.Remove(entityId);
            }
        }

        /// <summary>
        /// Records which map contains the player's newly selected spawn point.
        /// </summary>
        /// <param name="orig">The original spawn-change method.</param>
        /// <param name="self">The player whose spawn point changed.</param>
        /// <param name="x">The new spawn's horizontal coordinate.</param>
        /// <param name="y">The new spawn's vertical coordinate.</param>
        private void On_Player_ChangeSpawn(On_Player.orig_ChangeSpawn orig, Player self, int x, int y)
        {
            orig(self, x, y);
            if (MultiWorldFileData.IsMultiWorld(Main.ActiveWorldFileData.Path))
            {
                var entityId = (long)PlayerEntityIdField.GetValue(self);
                var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
                worldManageSystem.metaData.spawnPoint?.Add(entityId, int.Parse(Path.GetFileNameWithoutExtension(Main.ActiveWorldFileData.Path)));
            }

        }

        /// <summary>
        /// Renames the containing directory after a MultiWorld save is renamed in the world list.
        /// </summary>
        /// <param name="orig">The original world-rename callback.</param>
        /// <param name="self">The world file data being renamed.</param>
        /// <param name="newName">The new world name.</param>
        private void On_OnWorldRenameSuccess(On_WorldFileData.orig_OnWorldRenameSuccess orig, WorldFileData self, string newName)
        {
            orig(self, newName);
            if (MultiWorldFileData.IsMultiWorld(self.Path))
            {
                var directory = Path.GetDirectoryName(self.Path);
                Directory.Move(directory, directory.Replace(MultiWorldFileData.GetFileName(self.Path), newName.Trim()));
            }
        }

        /// <summary>
        /// Removes the entire map directory for a MultiWorld save from the world list.
        /// </summary>
        /// <param name="orig">The original world-deletion callback.</param>
        /// <param name="self">The world-list item being deleted.</param>
        /// <param name="evt">The mouse event that triggered deletion.</param>
        /// <param name="listeningElement">The UI element receiving the event.</param>
        private void On_DeleteButtonClick(On_UIWorldListItem.orig_DeleteButtonClick orig, UIWorldListItem self, UIMouseEvent evt, UIElement listeningElement)
        {
            if (MultiWorldFileData.IsMultiWorld(self.Data.Path))
            {
                Main.WorldList.Remove(self.Data);
                Directory.Delete(Path.GetDirectoryName(self.Data.Path), true);
            }
            else
            {
                orig(self, evt, listeningElement);
            }
        }

        /// <summary>
        /// Redirects MultiWorld creation paths to the center map inside the save directory.
        /// </summary>
        /// <param name="orig">The original path resolver.</param>
        /// <param name="worldName">The name of the world whose path is requested.</param>
        /// <param name="cloudSave">Whether the world is stored in cloud storage.</param>
        private string On_GetWorldPathFromName(On_Main.orig_GetWorldPathFromName orig, string worldName, bool cloudSave)
        {
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            if (worldManageSystem.genMode > 0)
            {
                return orig(worldName, cloudSave).Replace(".wld", ".world" + Path.DirectorySeparatorChar + "0" + ".wld");
            }
            return orig(worldName, cloudSave);
        }

        /// <summary>
        /// Adds MultiWorld save directories to Terraria's world list after loading standard worlds.
        /// </summary>
        /// <param name="orig">The original world-list loading method.</param>
        private void On_LoadWorlds(On_Main.orig_LoadWorlds orig)
        {
            orig();
            if (!Utils.TryCreatingDirectory(Main.WorldPath))
                return;

            string[] files = Directory.GetDirectories(Main.WorldPath, "*.world");
            int num = Math.Min(files.Length, (int)typeof(Main).GetField("maxLoadWorld", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null));
            for (int i = 0; i < num; i++)
            {
                try
                {
                    WorldFileData allMetadata = WorldFile.GetAllMetadata(MultiWorldFileData.GetFilePath(files[i]), cloudSave: false);
                    if (allMetadata != null)
                        Main.WorldList.Add(allMetadata);
                    else
                        Main.WorldList.Add(WorldFileData.FromInvalidWorld(MultiWorldFileData.GetFilePath(files[i]), cloudSave: false));
                }
                catch
                {
                    continue;
                }
            }
            Main.WorldList.Sort(WorldListSortMethod);
        }

    }
}
