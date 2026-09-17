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
        private delegate Mod ModLoader_GetMod_orig(string name);
        private delegate bool ModLoader_TryGetMod_orig(string name, out Mod mod);
        private delegate bool ModLoader_HasMod_orig(string name);
        private void LoadHook()
        {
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

        private void On_WorldFile_SaveWorld(On_WorldFile.orig_SaveWorld orig)
        {
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            worldManageSystem.MultiWorldSave();
            orig();
        }

        private void On_WorldGen_StartHardmode(On_WorldGen.orig_StartHardmode orig)
        {
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            var directory = Path.GetDirectoryName(Main.ActiveWorldFileData.Path);
            var data = MultiWorldFileData.LoadMeta(Path.Combine(directory, "meta.world"));
            orig();
            if (data != null)
            {
                if (data.GenMode == GenMode.RandomMod)
                {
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

        private void On_WorldGen_GenerateWorld(On_WorldGen.orig_GenerateWorld orig, int seed, GenerationProgress progress)
        {
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            var directory = Path.GetDirectoryName(Main.ActiveWorldFileData.Path);
            var data = MultiWorldFileData.LoadMeta(Path.Combine(directory, "meta.world"));
            orig(seed, progress);
            if (data != null)
            {
                if (data.GenMode == GenMode.RandomMod)
                {
                    if (Main.netMode != NetmodeID.MultiplayerClient && !Main.hardMode)
                    {
                        worldManageSystem.control_ModsByName = null;
                    }
                }
            }
        }



        private Mod On_ModLoader_GetMod(ModLoader_GetMod_orig orig, string name)
        {
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            if (worldManageSystem.control_ModsByName != null)
            {

                return worldManageSystem.control_ModsByName[name];
            }
            return orig(name);
        }

        private bool On_ModLoader_TryGetMod(ModLoader_TryGetMod_orig orig, string name, out Mod mod)
        {
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            if (worldManageSystem.control_ModsByName != null)
            {
                return worldManageSystem.control_ModsByName.TryGetValue(name, out mod);
            }
            return orig(name, out mod);
        }

        private bool On_ModLoader_HasMod(ModLoader_HasMod_orig orig, string name)
        {
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            if (worldManageSystem.control_ModsByName != null)
            {
                return worldManageSystem.control_ModsByName.ContainsKey(name);
            }
            return orig(name);
        }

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

        private void On_OnWorldRenameSuccess(On_WorldFileData.orig_OnWorldRenameSuccess orig, WorldFileData self, string newName)
        {
            orig(self, newName);
            if (MultiWorldFileData.IsMultiWorld(self.Path))
            {
                var directory = Path.GetDirectoryName(self.Path);
                Directory.Move(directory, directory.Replace(MultiWorldFileData.GetFileName(self.Path), newName.Trim()));
            }
        }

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

        private string On_GetWorldPathFromName(On_Main.orig_GetWorldPathFromName orig, string worldName, bool cloudSave)
        {
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            if (worldManageSystem.genMode > 0)
            {
                return orig(worldName, cloudSave).Replace(".wld", ".world" + Path.DirectorySeparatorChar + "0" + ".wld");
            }
            return orig(worldName, cloudSave);
        }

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
