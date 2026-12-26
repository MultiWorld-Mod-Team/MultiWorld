using Microsoft.CodeAnalysis;
using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using MultiWorld.Common.Config;
using MultiWorld.Common.Players;
using MultiWorld.Common.Systems;
using MultiWorld.Common.Systems.WorldGens;
using MultiWorld.Common.Types;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace MultiWorld
{
    public partial class MultiWorld
    {
        /// <summary>
        /// Loads IL hooks for various methods in the game to modify their behavior for the MultiWorld mod.
        /// </summary>
        private void LoadIL()
        {
            
            IL_WorldGen.SaveAndQuitCallBack += Il_SaveAndQuitCallBack;
            IL_WorldGen.do_worldGenCallBack += IL_do_worldGenCallBack;
            IL_UIWorldListItem.ctor += IL_UIWorldListItem_ctor;
            IL_UIWorldListItem.DrawSelf += IL_UIWorldListItem_DrawSelf;
            IL_UIWorldListItem.SetColorsToHovered += IL_SetColorsToHovered;
            IL_UIWorldListItem.SetColorsToNotHovered += IL_SetColorsToNotHovered;
            IL_Player.Spawn += IL_Player_Spawn;
            IL_UIWorldCreation.MakeInfoMenu += IL_UIWorldCreation_MakeInfoMenu;
            IL_UIWorldCreation.MakeBackAndCreatebuttons += IL_UIWorldCreation_MakeBackAndCreatebuttons;
            IL_Player.ItemCheck_Inner += IL_Player_ItemCheck_Inner;
            IL_WorldGen.SpreadGrass += IL_WorldGen_SpreadGrass;
            IL_UIWorldCreation.FinishCreatingWorld += IL_FinishCreatingWorld;
        }

        /// <summary>
        /// Unloads IL hooks installed during mod loading.
        /// </summary>
        private void UnloadIL()
        {
            IL_WorldGen.SaveAndQuitCallBack -= Il_SaveAndQuitCallBack;
            IL_WorldGen.do_worldGenCallBack -= IL_do_worldGenCallBack;
            IL_UIWorldListItem.ctor -= IL_UIWorldListItem_ctor;
            IL_UIWorldListItem.DrawSelf -= IL_UIWorldListItem_DrawSelf;
            IL_UIWorldListItem.SetColorsToHovered -= IL_SetColorsToHovered;
            IL_UIWorldListItem.SetColorsToNotHovered -= IL_SetColorsToNotHovered;
            IL_Player.Spawn -= IL_Player_Spawn;
            IL_UIWorldCreation.MakeInfoMenu -= IL_UIWorldCreation_MakeInfoMenu;
            IL_UIWorldCreation.MakeBackAndCreatebuttons -= IL_UIWorldCreation_MakeBackAndCreatebuttons;
            IL_Player.ItemCheck_Inner -= IL_Player_ItemCheck_Inner;
            IL_WorldGen.SpreadGrass -= IL_WorldGen_SpreadGrass;
            IL_UIWorldCreation.FinishCreatingWorld -= IL_FinishCreatingWorld;

        }

        /// <summary>
        /// Debugs the IL code at the current cursor position, logging the method name, opcode, and operand for inspection.
        /// </summary>
        /// <param name="ilCursor"> The IL cursor pointing to the code to debug. </param>
        private void DebugIL(ILCursor ilCursor)
        {
            Logger.Debug("-- DebugIL --");
            Logger.Debug(ilCursor.Body.Method.Name);
            if (ilCursor.Index < 0 || ilCursor.Index >= ilCursor.Body.Instructions.Count)
            {
                Logger.Debug("ILCursor index is out of range.");
                return;
            }
            if (ilCursor.Body.Instructions[ilCursor.Index].Operand == null)
            {
                Logger.Debug(ilCursor.Body.Instructions[ilCursor.Index].OpCode.Code.ToString());
                return;
            }
            Logger.Debug(ilCursor.Body.Instructions[ilCursor.Index].OpCode.Code.ToString() + " " + ilCursor.Body.Instructions[ilCursor.Index].Operand.ToString());
        }

        /// <summary>
        /// IL hook for the FinishCreatingWorld method in the UIWorldCreation class. 
        /// </summary>
        /// <param name="il">The IL context.</param>
        /// <exception cref="ILPatchFailureException">Thrown when the IL patch fails.</exception>
        private void IL_FinishCreatingWorld(ILContext il)
        {
            try
            {
                // Create an ILCursor and navigate to target code.
                var ilCursor = new ILCursor(il);
                ilCursor.GotoNext(i => i.MatchLdnull());
                // Emit code to save world generation settings to metadata file.
                ilCursor.EmitLdarg0();
                ilCursor.EmitDelegate<Action<UIWorldCreation>>((self) =>
                {
                    var config = ModContent.GetInstance<Beta>();
                    // Read world generation settings from the UIWorldCreation instance and save to metadata file.
                    var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
                    var mod = ModContent.GetInstance<MultiWorld>();
                    OneBiome.Biome = string.Empty;
                    if (worldManageSystem.genMode > 0)
                    {
                        var optionSeedInfo = self.GetType().GetField("_optionSeed", BindingFlags.Instance | BindingFlags.NonPublic);
                        var optionSeed = (string)optionSeedInfo.GetValue(self);
                        var ProcessSeedInfo = self.GetType().GetMethod("ProcessSeed", BindingFlags.Instance | BindingFlags.NonPublic);
                        object[] processedSeed = [null];
                        ProcessSeedInfo.Invoke(self, processedSeed);
                        var optionSizeInfo = self.GetType().GetField("_optionSize", BindingFlags.Instance | BindingFlags.NonPublic);
                        var optionSize = optionSizeInfo.GetValue(self);
                        var optionDifficultyInfo = self.GetType().GetField("_optionDifficulty", BindingFlags.Instance | BindingFlags.NonPublic);
                        var optionDifficulty = optionDifficultyInfo.GetValue(self);
                        var optionEvilInfo = self.GetType().GetField("_optionEvil", BindingFlags.Instance | BindingFlags.NonPublic);
                        var optionEvil = optionEvilInfo.GetValue(self);
                        var optionwWorldNameInfo = self.GetType().GetField("_optionwWorldName", BindingFlags.Instance | BindingFlags.NonPublic);
                        var optionwWorldName = (string)optionwWorldNameInfo.GetValue(self);
                        mod.MetaData = MultiWorldFileData.CreateMetaData();
                        mod.MetaData.optionSeed = optionSeed;
                        mod.MetaData.optionSize = (WorldSizeId)Enum.Parse(typeof(WorldSizeId), optionSize.ToString()); ;
                        mod.MetaData.optionDifficulty = (WorldDifficultyId)Enum.Parse(typeof(WorldDifficultyId), optionDifficulty.ToString()); ;
                        mod.MetaData.optionEvil = (WorldEvilId)Enum.Parse(typeof(WorldEvilId), optionEvil.ToString()); ;
                        mod.MetaData.optionWorldName = optionwWorldName;
                        mod.MetaData.WorldRadius = worldManageSystem.WorldRadius;
                        worldManageSystem.WorldRadius = 0;
                        mod.MetaData.GenMode = worldManageSystem.genMode;
                        mod.MetaData.BiomesChance = worldManageSystem.BiomesChance;
                        mod.MetaData.HardmodeChance = worldManageSystem.HardmodeChance;
                        mod.MetaData.StructureChance = worldManageSystem.StructureChance;
                        worldManageSystem.resetChance();
                        Console.WriteLine(mod.MetaData.BiomesChance["Forest"]);
                        if (worldManageSystem.genMode == GenMode.Special)
                        {
                            OneBiome.Biome = "Forest";
                        }
                        if (MultiWorldFileData.IsMultiWorld(Main.ActiveWorldFileData.Path))
                        {
                            var directory = Path.GetDirectoryName(Main.ActiveWorldFileData.Path);
                            MultiWorldFileData.SaveMeta(Path.Combine(directory, "meta.world"), mod.MetaData);
                        }
                    }
                });
            }
            catch (Exception e)
            {
                MonoModHooks.DumpIL(ModContent.GetInstance<MultiWorld>(), il);
                throw new ILPatchFailureException(ModContent.GetInstance<MultiWorld>(), il, e);
            }
        }

        /// <summary>
        /// IL hook for the SpreadGrass method in the WorldGen class.
        /// </summary>
        /// <param name="il">The IL context.</param>
        /// <exception cref="ILPatchFailureException">Thrown when the IL patch fails.</exception>
        private void IL_WorldGen_SpreadGrass(ILContext il)
        {
            try
            {
                // Create an ILCursor and navigate to target code.
                var ilCursor = new ILCursor(il);
                ilCursor.GotoNext(i => i.MatchVolatile());
                ilCursor.Index += 2;
                // Emit code to check if the current world is a MultiWorld world and prevent grass spreading if it is.
                ilCursor.EmitDelegate<Func<bool>>(() =>
                {
                    return !MultiWorldFileData.IsMultiWorld(Main.ActiveWorldFileData.Path);
                });
                ilCursor.EmitAnd();
            }
            catch (Exception e)
            {
                MonoModHooks.DumpIL(ModContent.GetInstance<MultiWorld>(), il);
                throw new ILPatchFailureException(ModContent.GetInstance<MultiWorld>(), il, e);
            }
        }

        /// <summary>
        /// IL hook for the ItemCheck_Inner method in the Player class.
        /// </summary>
        /// <param name="il">The IL context.</param>
        /// <exception cref="ILPatchFailureException">Thrown when the IL patch fails.</exception>
        private void IL_Player_ItemCheck_Inner(ILContext il)
        {
            try
            {
                // Create an ILCursor and navigate to target code.
                var ilCursor = new ILCursor(il);
                ilCursor.GotoNext(i => i.MatchCall(typeof(Player).GetMethod("Spawn", BindingFlags.Instance | BindingFlags.Public)));
                ilCursor.Index--;
                // Remove the original Spawn call and replace it with custom logic for MultiWorld worlds.
                ilCursor.RemoveRange(28);
                // Emit code to handle spawning and world changes in MultiWorld worlds.
                ilCursor.EmitDelegate<Action<Player>>((self) =>
                {
                    // Work only if the current world is a MultiWorld world.
                    if (MultiWorldFileData.IsMultiWorld(Main.ActiveWorldFileData.Path))
                    {
                        var System = ModContent.GetInstance<WorldManageSystem>();
                        WorldPlayer player = self.GetModPlayer<WorldPlayer>();
                        // Get the entity ID of the player using reflection to access the private field "PlayerEntityId".
                        var entityId = (long)PlayerEntityIdField.GetValue(self);
                        System.NextWorldIndex = 0;
                        // Get the spawn point for the player from the metadata if it exists and set to NextWorldIndex for respawn process.
                        if (System.metaData.spawnPoint != null)
                        {
                            if (System.metaData.spawnPoint.TryGetValue(entityId, out int value))
                            {
                                System.NextWorldIndex = value;
                            }
                        }
                        // If the player have a spawn point in the same world, Then teleport the player to that spawn point like normal magic mirror.
                        if (System.NextWorldIndex.ToString() == Path.GetFileNameWithoutExtension(Main.ActiveWorldFileData.Path))
                        {
                            self.Spawn(PlayerSpawnContext.RecallFromItem);
                            for (int m = 0; m < 70; m++)
                            {
                                Dust.NewDust(self.position, self.width, self.height, DustID.MagicMirror, 0f, 0f, 150, default(Color), 1.5f);
                            }
                        }
                        // If the player doesn't have a spawn point in the same world, Then change the world to the spawn point world.
                        else
                        {
                            System.CurrentWorldIndex = int.Parse(Path.GetFileNameWithoutExtension(Main.ActiveWorldFileData.Path));
                            player.do_respawn = true;
                            player.do_recall = true;
                            System.ChangeWorld();
                        }
                    }
                    // Teleport the player like normal if the current world is not a MultiWorld world.
                    else
                    {
                        self.Spawn(PlayerSpawnContext.RecallFromItem);
                        for (int m = 0; m < 70; m++)
                        {
                            Dust.NewDust(self.position, self.width, self.height, DustID.MagicMirror, 0f, 0f, 150, default(Color), 1.5f);
                        }
                    }

                });
                // Navigate to the next call to Shellphone_Spawn and remove it, replacing it with custom logic for MultiWorld worlds.
                ilCursor.GotoNext(i => i.MatchCall(typeof(Player).GetMethod("Shellphone_Spawn", BindingFlags.Instance | BindingFlags.Public)));
                ilCursor.Remove();
                // Emit code to handle Shellphone_Spawn behavior in MultiWorld worlds.
                ilCursor.EmitDelegate<Action<Player>>((self) =>
                {
                    // Work only if the current world is a MultiWorld world.
                    if (MultiWorldFileData.IsMultiWorld(Main.ActiveWorldFileData.Path))
                    {
                        var System = ModContent.GetInstance<WorldManageSystem>();
                        WorldPlayer player = self.GetModPlayer<WorldPlayer>();
                        // If the current world is the first world in the MultiWorld, Then spawn the shellphone like normal.
                        if ("0" == Path.GetFileNameWithoutExtension(Main.ActiveWorldFileData.Path))
                        {
                            self.Shellphone_Spawn();
                        }
                        // If the current world is not the first world in the MultiWorld, Then change the world to the first world and spawn the shellphone.
                        else
                        {
                            System.CurrentWorldIndex = int.Parse(Path.GetFileNameWithoutExtension(Main.ActiveWorldFileData.Path));
                            System.NextWorldIndex = 0;
                            player.do_respawn = true;
                            player.do_phone = true;
                            System.ChangeWorld();
                        }
                    }
                    // Use normal method if the current world is not a MultiWorld world.
                    else
                    {
                        self.Shellphone_Spawn();
                    }
                });
            }
            catch (Exception e)
            {
                MonoModHooks.DumpIL(ModContent.GetInstance<MultiWorld>(), il);
                throw new ILPatchFailureException(ModContent.GetInstance<MultiWorld>(), il, e);
            }
        }


        /// <summary>
        /// IL hook for the MakeBackAndCreatebuttons method in the UIWorldCreation class.
        /// </summary>
        /// <param name="il">The IL context.</param>
        /// <exception cref="ILPatchFailureException">Thrown when the IL patch fails.</exception>
        private void IL_UIWorldCreation_MakeBackAndCreatebuttons(ILContext il)
        {
            try
            {
                // Create an ILCursor and navigate to target code.
                var ilCursor = new ILCursor(il);
                ilCursor.GotoNext(i => i.MatchLdcR4(-45));
                ilCursor.Remove();
                ilCursor.EmitLdcR4(15);
                ilCursor.GotoNext(i => i.MatchLdcR4(-45));
                ilCursor.Remove();
                ilCursor.EmitLdcR4(15);
            }
            catch (Exception e)
            {
                MonoModHooks.DumpIL(ModContent.GetInstance<MultiWorld>(), il);
                throw new ILPatchFailureException(ModContent.GetInstance<MultiWorld>(), il, e);
            }
        }

        /// <summary>
        /// IL hook for the MakeInfoMenu method in the UIWorldCreation class.
        /// </summary>
        /// <param name="il">The IL context.</param>
        /// <exception cref="ILPatchFailureException">Thrown when the IL patch fails.</exception>
        private void IL_UIWorldCreation_MakeInfoMenu(ILContext il)
        {
            try
            {
                // Create an ILCursor and navigate to target code.
                var ilCursor = new ILCursor(il);
                ilCursor.GotoNext(i => i.MatchLdstr("desc"));
                ilCursor.Index -= 3;
                // Emit code to add the MultiWorld menu to the info menu in the world creation UI for the MultiWorld mod.
                ilCursor.EmitLdloc0();
                ilCursor.EmitLdloc1();
                ilCursor.EmitCall(typeof(MultiWorld).GetMethod(nameof(AddMultiWorldMenu), BindingFlags.Static | BindingFlags.NonPublic));
                // Add a horizontal separator to the info menu in the world creation UI for the MultiWorld mod.
                ilCursor.EmitLdloc1();
                ilCursor.EmitLdcR4(54);
                ilCursor.EmitAdd();
                ilCursor.EmitStloc1();
                ilCursor.EmitLdloc0();
                ilCursor.EmitLdloc1();
                ilCursor.EmitCall(typeof(UIWorldCreation).GetMethod("AddHorizontalSeparator", BindingFlags.Static | BindingFlags.NonPublic));
            }
            catch (Exception e)
            {
                MonoModHooks.DumpIL(ModContent.GetInstance<MultiWorld>(), il);
                throw new ILPatchFailureException(ModContent.GetInstance<MultiWorld>(), il, e);
            }
        }

        /// <summary>
        /// IL hook for the Spawn method in the Player class.
        /// </summary>
        /// <param name="il">The IL context.</param>
        /// <exception cref="ILPatchFailureException">Thrown when the IL patch fails.</exception>
        private void IL_Player_Spawn(ILContext il)
        {
            try
            {
                // Create an ILCursor and navigate to target code.
                var ilCursor = new ILCursor(il);
                ilCursor.GotoNext(i => i.MatchStloc1());
                ilCursor.GotoNext(i => i.MatchStfld(typeof(Entity).GetField("wet", BindingFlags.Public | BindingFlags.Instance)));
                ilCursor.Index++;
                // Emit code to handle player spawn behavior in MultiWorld worlds.
                ilCursor.EmitLdarg0();
                ilCursor.EmitDelegate<Action<Player>>((player) =>
                {
                    // Work only if the current world is a MultiWorld world.
                    if (MultiWorldFileData.IsMultiWorld(Main.ActiveWorldFileData.Path))
                    {
                        // Get the WorldManageSystem instance and the WorldPlayer instance for the player.
                        var System = ModContent.GetInstance<WorldManageSystem>();
                        WorldPlayer modplayer = player.GetModPlayer<WorldPlayer>();
                        // Handle world change and teleportation logic based on the player's state and the current world.
                        if (modplayer.do_changWorld && !modplayer.do_respawn)
                        {
                            // Get the current world index and calculate the player's Y position for spawning.
                            var index = int.Parse(Path.GetFileNameWithoutExtension(Main.ActiveWorldFileData.Path));
                            int i = (System.playerY / 100) * 100;
                            if (i <= 0)
                            {
                                i = 10;
                            }
                            else if (i >= Main.maxTilesX)
                            {
                                i = Main.maxTilesX - 10;
                            }
                            // Check Radius and NextWorldIndex to determine the player's spawn position based on the world change direction.
                            if (Math.Abs(System.NextWorldIndex) == Math.Abs(System.Radius) && System.Radius > 0 && System.CurrentWorldIndex != 0)
                            {
                                // Set the spawn position based on the NextWorldIndex.
                                if (System.NextWorldIndex < 0)
                                {
                                    player.position.X = (float)(50 * 16 + 8 - player.width / 2);
                                    while (!CanSpawn(50, i)) { i++; }
                                    player.position.Y = (float)(i * 16 - player.height);
                                }
                                else if (System.NextWorldIndex > 0)
                                {
                                    player.position.X = (float)((Main.maxTilesX - 50) * 16 + 8 - player.width / 2);
                                    while (!CanSpawn(Main.maxTilesX - 50, i)) { i++; }
                                    player.position.Y = (float)(i * 16 - player.height);
                                }
                            }
                            // If next world is to the left.
                            else if (System.CurrentWorldIndex > System.NextWorldIndex)
                            {
                                // Set the spawn position for left side world.
                                player.position.X = (float)((Main.maxTilesX - 50) * 16 + 8 - player.width / 2);
                                while (!CanSpawn(Main.maxTilesX - 50, i)) { i++; }
                                player.position.Y = (float)(i * 16 - player.height);
                            }
                            // If next world is to the right.
                            else if (System.CurrentWorldIndex < System.NextWorldIndex)
                            {
                                // Set the spawn position for right side world.
                                player.position.X = (float)(50 * 16 + 8 - player.width / 2);
                                while (!CanSpawn(50, i)) { i++; }
                                player.position.Y = (float)(i * 16 - player.height);
                            }
                        }
                        // Handle player recall logic in the case of a world change.
                        else if (modplayer.do_recall)
                        {
                            for (int m = 0; m < 70; m++)
                            {
                                Dust.NewDust(player.position, player.width, player.height, DustID.MagicMirror, 0f, 0f, 150, default(Color), 1.5f);
                            }
                            modplayer.do_recall = false;
                            modplayer.do_respawn = false;
                        }
                        // Handle player phone logic in the case of a world change.
                        else if (modplayer.do_phone)
                        {
                            player.Shellphone_Spawn();
                            modplayer.do_phone = false;
                            modplayer.do_respawn = false;
                        }
                    }
                });

            }
            catch (Exception e)
            {
                MonoModHooks.DumpIL(ModContent.GetInstance<MultiWorld>(), il);
                throw new ILPatchFailureException(ModContent.GetInstance<MultiWorld>(), il, e);
            }
        }

        /// <summary>
        /// IL hook for the SetColorsToNotHovered method in the UIWorldListItem class.
        /// </summary>
        /// <param name="il">The IL context.</param>
        /// <exception cref="ILPatchFailureException">Thrown when the IL patch fails.</exception>
        private void IL_SetColorsToNotHovered(ILContext il)
        {
            try
            {
                // Create an ILCursor and navigate to target code.
                var ilCursor = new ILCursor(il);
                var label1 = il.DefineLabel();
                var label2 = il.DefineLabel();
                ilCursor.GotoNext(i => i.MatchLdarg0());
                ilCursor.GotoNext(i => i.MatchLdarg0());
                ilCursor.GotoNext(i => i.MatchLdarg0());
                // Emit code to check if the world is a MultiWorld world.
                ilCursor.EmitLdarg0();
                ilCursor.EmitLdfld(typeof(AWorldListItem).GetField("_data", BindingFlags.Instance | BindingFlags.NonPublic));
                ilCursor.EmitCallvirt(typeof(FileData).GetMethod("get_Path", BindingFlags.Instance | BindingFlags.Public));
                ilCursor.EmitCall(typeof(MultiWorldFileData).GetMethod("IsMultiWorld", BindingFlags.Public | BindingFlags.Static));
                ilCursor.Emit(OpCodes.Brfalse, label1);
                // Emit code to set the background and border colors for MultiWorld worlds.
                ilCursor.EmitLdarg0();
                ilCursor.EmitLdcI4(63);
                ilCursor.EmitLdcI4(151);
                ilCursor.EmitLdcI4(82);
                ilCursor.EmitNewobj(typeof(Color).GetConstructor([typeof(int), typeof(int), typeof(int)]));
                ilCursor.EmitStfld(typeof(UIPanel).GetField("BackgroundColor", BindingFlags.Instance | BindingFlags.Public));
                ilCursor.EmitLdarg0();
                ilCursor.EmitLdcI4(89);
                ilCursor.EmitLdcI4(213);
                ilCursor.EmitLdcI4(116);
                ilCursor.EmitNewobj(typeof(Color).GetConstructor([typeof(int), typeof(int), typeof(int)]));
                ilCursor.EmitStfld(typeof(UIPanel).GetField("BorderColor", BindingFlags.Instance | BindingFlags.Public));
                ilCursor.GotoNext(i => i.MatchLdarg0());
                ilCursor.MarkLabel(label1);
                ilCursor.GotoNext(i => i.MatchRet());
                // Emit code to check if the world is a MultiWorld world.
                ilCursor.EmitLdarg0();
                ilCursor.EmitLdfld(typeof(AWorldListItem).GetField("_data", BindingFlags.Instance | BindingFlags.NonPublic));
                ilCursor.EmitCallvirt(typeof(FileData).GetMethod("get_Path", BindingFlags.Instance | BindingFlags.Public));
                ilCursor.EmitCall(typeof(MultiWorldFileData).GetMethod("IsMultiWorld", BindingFlags.Public | BindingFlags.Static));
                ilCursor.Emit(OpCodes.Brfalse, label2);
                // Emit code to set the background color for MultiWorld worlds when not hovered over.
                ilCursor.EmitLdarg0();
                ilCursor.EmitLdcI4(63);
                ilCursor.EmitLdcI4(151);
                ilCursor.EmitLdcI4(82);
                ilCursor.EmitNewobj(typeof(Color).GetConstructor([typeof(int), typeof(int), typeof(int)]));
                ilCursor.EmitLdcI4(80);
                ilCursor.EmitLdcI4(80);
                ilCursor.EmitLdcI4(80);
                ilCursor.EmitNewobj(typeof(Color).GetConstructor([typeof(int), typeof(int), typeof(int)]));
                ilCursor.EmitLdcR4(0.5f);
                ilCursor.EmitCall(typeof(Color).GetMethod("Lerp", BindingFlags.Static | BindingFlags.Public, null, [typeof(Color), typeof(Color), typeof(float)], null));
                ilCursor.EmitLdcR4(0.7f);
                ilCursor.EmitCall(typeof(Color).GetMethod("op_Multiply", BindingFlags.Static | BindingFlags.Public, null, [typeof(Color), typeof(float)], null));
                ilCursor.EmitStfld(typeof(UIPanel).GetField("BackgroundColor", BindingFlags.Instance | BindingFlags.Public));
                ilCursor.GotoNext(i => i.MatchRet());
                ilCursor.MarkLabel(label2);
            }
            catch (Exception e)
            {
                MonoModHooks.DumpIL(ModContent.GetInstance<MultiWorld>(), il);
                throw new ILPatchFailureException(ModContent.GetInstance<MultiWorld>(), il, e);
            }
        }

        /// <summary>
        /// IL hook for the SetColorsToHovered method in the UIWorldListItem class.
        /// </summary>
        /// <param name="il">The IL context being modified.</param>
        /// <exception cref="ILPatchFailureException">Thrown when the IL patch fails.</exception>
        private void IL_SetColorsToHovered(ILContext il)
        {
            try
            {
                // Create an ILCursor and navigate to target code.
                var ilCursor = new ILCursor(il);
                var label1 = il.DefineLabel();
                ilCursor.GotoNext(i => i.MatchLdarg0());
                ilCursor.GotoNext(i => i.MatchLdarg0());
                ilCursor.GotoNext(i => i.MatchLdarg0());
                // Emit code to check if the world is a MultiWorld world.
                ilCursor.EmitLdarg0();
                ilCursor.EmitLdfld(typeof(AWorldListItem).GetField("_data", BindingFlags.Instance | BindingFlags.NonPublic));
                ilCursor.EmitCallvirt(typeof(FileData).GetMethod("get_Path", BindingFlags.Instance | BindingFlags.Public));
                ilCursor.EmitCall(typeof(MultiWorldFileData).GetMethod("IsMultiWorld", BindingFlags.Public | BindingFlags.Static));
                ilCursor.Emit(OpCodes.Brfalse, label1);
                // Emit code to set the background and border colors for MultiWorld worlds when hovered over.
                ilCursor.EmitLdarg0();
                ilCursor.EmitLdcI4(72);
                ilCursor.EmitLdcI4(171);
                ilCursor.EmitLdcI4(94);
                ilCursor.EmitNewobj(typeof(Color).GetConstructor([typeof(int), typeof(int), typeof(int)]));
                ilCursor.EmitStfld(typeof(UIPanel).GetField("BackgroundColor", BindingFlags.Instance | BindingFlags.Public));
                ilCursor.EmitLdarg0();
                ilCursor.EmitLdcI4(89);
                ilCursor.EmitLdcI4(213);
                ilCursor.EmitLdcI4(116);
                ilCursor.EmitNewobj(typeof(Color).GetConstructor([typeof(int), typeof(int), typeof(int)]));
                ilCursor.EmitStfld(typeof(UIPanel).GetField("BorderColor", BindingFlags.Instance | BindingFlags.Public));
                ilCursor.GotoNext(i => i.MatchLdarg0());
                ilCursor.MarkLabel(label1);
            }
            catch (Exception e)
            {
                MonoModHooks.DumpIL(ModContent.GetInstance<MultiWorld>(), il);
                throw new ILPatchFailureException(ModContent.GetInstance<MultiWorld>(), il, e);
            }
        }

        /// <summary>
        /// IL hook for the DrawSelf method in the UIWorldListItem class.
        /// </summary>
        /// <param name="il">The IL context.</param>
        /// <exception cref="ILPatchFailureException">Thrown when the IL patch fails.</exception>
        private void IL_UIWorldListItem_DrawSelf(ILContext il)
        {
            try
            {
                // Create an ILCursor and navigate to target code.
                var ilCursor = new ILCursor(il);
                var label1 = il.DefineLabel();
                ilCursor.GotoNext(i => i.MatchStloc(4));
                ilCursor.Index++;
                // Emit code to check if the world is a MultiWorld world.
                ilCursor.EmitLdarg0();
                ilCursor.EmitLdfld(typeof(AWorldListItem).GetField("_data", BindingFlags.Instance | BindingFlags.NonPublic));
                ilCursor.EmitCallvirt(typeof(FileData).GetMethod("get_Path", BindingFlags.Instance | BindingFlags.Public));
                ilCursor.EmitCall(typeof(MultiWorldFileData).GetMethod("IsMultiWorld", BindingFlags.Public | BindingFlags.Static));
                ilCursor.Emit(OpCodes.Brfalse, label1);
                // Emit code to append additional information to the world list item for MultiWorld worlds.
                ilCursor.EmitLdloc(4);
                ilCursor.EmitLdarg0();
                ilCursor.EmitLdfld(typeof(AWorldListItem).GetField("_data", BindingFlags.Instance | BindingFlags.NonPublic));
                ilCursor.EmitCallvirt(typeof(FileData).GetMethod("get_Path", BindingFlags.Instance | BindingFlags.Public));
                ilCursor.EmitDelegate<Func<string, string>>((path) =>
                {
                    var file = MultiWorldFileData.GetMetaFile(path);
                    if (file == null)
                    {
                        return " [ ]";
                    }
                    var metaData = MultiWorldFileData.LoadMeta(file);
                    if (metaData != null)
                    {
                        return $" [ {metaData.GetModeName()} ]";
                    }
                    else
                    {
                        return " [ ]";
                    }
                });
                ilCursor.EmitCall(typeof(string).GetMethod("Concat", [typeof(string), typeof(string)]));
                ilCursor.EmitStloc(4);
                ilCursor.GotoNext(i => i.MatchLdarg1());
                ilCursor.MarkLabel(label1);
            }
            catch (Exception e)
            {
                MonoModHooks.DumpIL(ModContent.GetInstance<MultiWorld>(), il);
                throw new ILPatchFailureException(ModContent.GetInstance<MultiWorld>(), il, e);
            }
        }

        /// <summary>
        /// IL hook for the constructor of the UIWorldListItem class.
        /// </summary>
        /// <param name="il"></param>
        /// <exception cref="ILPatchFailureException"></exception>
        private void IL_UIWorldListItem_ctor(ILContext il)
        {
            try
            {
                // Create an ILCursor and navigate to target code.
                var ilCursor = new ILCursor(il);
                var label1 = il.DefineLabel();
                ilCursor.GotoNext(i => i.MatchLdcR4(24));
                ilCursor.GotoNext(i => i.MatchLdcR4(24));
                ilCursor.Index += 3;
                // Emit code to check if the world is a MultiWorld world and skip original code.
                ilCursor.EmitLdarg1();
                ilCursor.EmitCallvirt(typeof(FileData).GetMethod("get_Path", BindingFlags.Instance | BindingFlags.Public));
                ilCursor.EmitCall(typeof(MultiWorldFileData).GetMethod("IsMultiWorld", BindingFlags.Public | BindingFlags.Static));
                ilCursor.Emit(OpCodes.Brtrue, label1);
                ilCursor.GotoNext(i => i.MatchStloc0());
                ilCursor.Index++;
                ilCursor.MarkLabel(label1);
            }
            catch (Exception e)
            {
                MonoModHooks.DumpIL(ModContent.GetInstance<MultiWorld>(), il);
                throw new ILPatchFailureException(ModContent.GetInstance<MultiWorld>(), il, e);
            }
        }

        /// <summary>
        /// IL hook for the worldGenCallBack method in the WorldGen class.
        /// </summary>
        /// <param name="il">The IL context.</param>
        /// <exception cref="ILPatchFailureException">Thrown when the IL patch fails.</exception>
        private void IL_do_worldGenCallBack(ILContext il)
        {
            try
            {
                // Create an ILCursor and navigate to target code.
                var ilCursor = new ILCursor(il);
                ilCursor.GotoNext(i => i.MatchLdcI4(888));
                ilCursor.Index++;
                ilCursor.Index++;
                // Remove the original code and replace it with custom logic for MultiWorld worlds.
                ilCursor.Remove();
                ilCursor.Remove();
                ilCursor.EmitDelegate<Action>(() =>
                {
                    var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
                    WorldPlayer player = Main.LocalPlayer.GetModPlayer<WorldPlayer>();
                    if (!player.do_changWorld)
                    {
                        Main.menuMode = 6;
                    }
                });
                // Navigate to the next return statement and move back one position.
                ilCursor.GotoNext(i => i.MatchRet());
                ilCursor.Index--;
                // Emit code to handle world changes and menu transitions in MultiWorld worlds.
                ilCursor.EmitDelegate<Action>(() =>
                {
                    var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
                    WorldPlayer player = Main.LocalPlayer.GetModPlayer<WorldPlayer>();
                    if (player.do_changWorld)
                    {
                        WorldGen.playWorld();
                    }
                });
            }
            catch (Exception e)
            {
                MonoModHooks.DumpIL(ModContent.GetInstance<MultiWorld>(), il);
                throw new ILPatchFailureException(ModContent.GetInstance<MultiWorld>(), il, e);
            }
        }

        /// <summary>
        /// IL hook for the SaveAndQuitCallBack method in the Main class. 
        /// </summary>
        /// <param name="il">The IL context.</param>
        /// <exception cref="ILPatchFailureException">Thrown when the IL patch fails.</exception>
        private void Il_SaveAndQuitCallBack(ILContext il)
        {
            try
            {
                // Create an ILCursor and navigate to target code.
                var ilCursor = new ILCursor(il);
                ilCursor.GotoNext(i => i.MatchLdarg0());
                ilCursor.Index--;
                ilCursor.Index--;
                // Remove the original code.
                ilCursor.Remove();
                ilCursor.Remove();
                // Emit code to handle world changes and menu transitions in MultiWorld worlds.
                ilCursor.EmitDelegate<Action>(() =>
                {
                    var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
                    WorldPlayer player = Main.LocalPlayer.GetModPlayer<WorldPlayer>();
                    // If the player is not changing worlds, set the menu mode to 0 (main menu).
                    if (!player.do_changWorld)
                    {
                        Main.menuMode = 0;
                    }
                    // If the player is changing worlds, reset the metadata and loaded mods in the WorldManageSystem.
                    else
                    {
                        worldManageSystem.metaData = null;
                        worldManageSystem.LoadedMod = [];
                    }
                });
            }
            catch (Exception e)
            {
                MonoModHooks.DumpIL(ModContent.GetInstance<MultiWorld>(), il);
                throw new ILPatchFailureException(ModContent.GetInstance<MultiWorld>(), il, e);
            }
        }
    }
}
