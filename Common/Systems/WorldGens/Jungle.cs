using Microsoft.Xna.Framework;
using ReLogic.Utilities;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace MultiWorld.Common.Systems.WorldGens
{
    public class Jungle
    {
        public static List<string> removeList = [
                "Dunes",
                "Ocean Sand",
                "Sand Patches",
                "Generate Ice Biome",
                "Full Desert",
                "Corruption",
                "Dungeon",
                "Beaches",
                "Create Ocean Caves",
                "Pyramids",
                "Oasis",
                "Shell Piles",
                "Ice",
                "Gems In Ice Biome",
                "Cactus, Palm Trees, & Coral",
                "Buried Chests",
                "Shimmer",
                "Jungle"
        ];

        /// <summary>
        /// Replaces incompatible passes with jungle generation and applies the configured temple chance.
        /// </summary>
        /// <param name="tasks">The world-generation passes to replace or preserve.</param>
        /// <param name="totalWeight">The aggregate generation weight supplied by Terraria.</param>
        public static List<GenPass> Gens(List<GenPass> tasks, ref double totalWeight)
        {
            OneBiome.Shimmer = false;
            OneBiome.Evil = 0;
            OneBiome.Biome = "Jungle";
            foreach (string item in removeList)
            {
                int index = tasks.FindIndex(genpass => genpass.Name.Equals(item));
                if (index != -1)
                {
                    double loadWeight = tasks[index].Weight;
                    tasks[index].Disable();
                    if (item == "Buried Chests")
                    {
                        tasks.Insert(index, new OneBiome.BuriedChestPass(false, loadWeight));
                    }
                    else if (item == "Jungle")
                    {
                        tasks.Insert(index, new JunglePass(loadWeight));
                    }
                }
            }
            var worldManageSystem = ModContent.GetInstance<WorldManageSystem>();
            int temple = tasks.FindIndex(genpass => genpass.Name.Equals("Temple"));
            int jungle_temple = tasks.FindIndex(genpass => genpass.Name.Equals("Jungle Temple"));
            int lihzahrd_altars = tasks.FindIndex(genpass => genpass.Name.Equals("Lihzahrd Altars"));
            bool shouldGenTemple = !OneBiome.HaveTemple && WorldGen.genRand.NextBool(worldManageSystem.StructureChance["Temple"], 10);
            if (!shouldGenTemple)
            {
                tasks[temple].Disable();
                tasks[jungle_temple].Disable();
                tasks[lihzahrd_altars].Disable();
            }
            else
            {
                OneBiome.HaveTempleGen = true;
            }
            return tasks;
        }

        /// <summary>
        /// Generation pass that creates jungle terrain and its associated features.
        /// </summary>
        /// <param name="loadWeight">The generation weight assigned to this pass.</param>
        public class JunglePass(double loadWeight) : GenPass("Jungle", loadWeight)
        {
            /// <summary>
            /// Builds the jungle biome, including mud, gems, tunnels, and finishing terrain details.
            /// </summary>
            /// <param name="progress">The progress state updated during jungle generation.</param>
            /// <param name="configuration">The configuration supplied for this generation pass.</param>
            protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
            {
                progress.Message = Lang.gen[11].Value;
                this._worldScale = (double)Main.maxTilesX / 4200.0 * 1.5;
                Point point = this.CreateStartPoint();
                int x = point.X;
                int y = point.Y;
                Point zero = Point.Zero;
                this.ApplyRandomMovement(ref x, ref y, 1000, 100);
                zero.X += x;
                zero.Y += y;
                this.PlaceFirstPassMud(x, y, 3);
                this.PlaceGemsAt(x, y, 63, 2);
                progress.Set(0.15);
                this.ApplyRandomMovement(ref x, ref y, 2500, 150);
                zero.X += x;
                zero.Y += y;
                this.PlaceFirstPassMud(x, y, 0);
                this.PlaceGemsAt(x, y, 65, 2);
                progress.Set(0.3);
                int oldX = x;
                int oldY = y;
                this.ApplyRandomMovement(ref x, ref y, 4000, 150);
                zero.X += x;
                zero.Y += y;
                this.PlaceFirstPassMud(x, y, -3);
                this.PlaceGemsAt(x, y, 67, 2);
                progress.Set(0.45);
                x = zero.X / 3;
                y = zero.Y / 3;
                GenVars.mudWall = true;
                for (int i = 0; i < Main.maxTilesX - 1; i++)
                {
                    progress.Set(0.45 + ((i / Main.maxTilesX) * 0.1));
                    var num1 = WorldGen.genRand.Next(1, 10);
                    for (int j = y - num1; j > 1; j--)
                    {
                        if (Main.tile[i, j].HasTile)
                        {
                            WorldGen.PlaceTile(i, j, 59, mute: true, forced: true);
                        }
                    }
                }
                this.GenerateTunnelToSurface(x, y);
                GenVars.mudWall = false;
                progress.Set(0.6);
                this.GenerateHolesInMudWalls();
                this.GenerateFinishingTouches(progress, oldX, oldY);
            }

            /// <summary>
            /// Distributes gem deposits around a jungle generation point.
            /// </summary>
            /// <param name="x">The horizontal center of the gem distribution.</param>
            /// <param name="y">The vertical center of the gem distribution.</param>
            /// <param name="baseGem">The first tile ID in the gem range.</param>
            /// <param name="gemVariants">The number of gem tile variants to choose from.</param>
            private void PlaceGemsAt(int x, int y, ushort baseGem, int gemVariants)
            {
                int i = 0;
                while ((double)i < 6.0 * this._worldScale)
                {
                    WorldGen.TileRunner(x + GenBase._random.Next(-(int)(125.0 * this._worldScale), (int)(125.0 * this._worldScale)), y + GenBase._random.Next(-(int)(125.0 * this._worldScale), (int)(125.0 * this._worldScale)), (double)GenBase._random.Next(3, 7), GenBase._random.Next(3, 8), GenBase._random.Next((int)baseGem, (int)baseGem + gemVariants), false, 0.0, 0.0, false, true, -1);
                    i++;
                }
            }

            /// <summary>
            /// Creates a first-pass mud mass at the specified jungle coordinates.
            /// </summary>
            /// <param name="x">The horizontal center of the mud mass.</param>
            /// <param name="y">The vertical center of the mud mass.</param>
            /// <param name="xSpeedScale">The scale applied to horizontal generation movement.</param>
            private void PlaceFirstPassMud(int x, int y, int xSpeedScale)
            {
                GenVars.mudWall = true;
                WorldGen.TileRunner(x, y, (double)GenBase._random.Next((int)(250.0 * this._worldScale), (int)(500.0 * this._worldScale)), GenBase._random.Next(50, 150), 59, false, (double)(GenVars.dungeonSide * xSpeedScale), 0.0, false, true, -1);
                GenVars.mudWall = false;
            }

            /// <summary>
            /// Creates the initial underground starting point for jungle generation.
            /// </summary>
            private Point CreateStartPoint()
            {
                return new Point(0, (int)((double)Main.maxTilesY + Main.rockLayer) / 2);
            }

            /// <summary>
            /// Moves a jungle generation point randomly within scaled and world-bounded ranges.
            /// </summary>
            /// <param name="x">The horizontal coordinate to offset and clamp.</param>
            /// <param name="y">The vertical coordinate to offset and clamp.</param>
            /// <param name="xRange">The maximum horizontal movement range before scaling.</param>
            /// <param name="yRange">The maximum vertical movement range before scaling.</param>
            private void ApplyRandomMovement(ref int x, ref int y, int xRange, int yRange)
            {
                x += GenBase._random.Next((int)((double)(-(double)xRange) * this._worldScale), 1 + (int)((double)xRange * this._worldScale));
                y += GenBase._random.Next((int)((double)(-(double)yRange) * this._worldScale), 1 + (int)((double)yRange * this._worldScale));
                x = Utils.Clamp<int>(x, 0, Main.maxTilesX);
                y = Utils.Clamp<int>(y, (int)Main.rockLayer, Main.maxTilesY);
            }

            /// <summary>
            /// Carves a winding tunnel from the jungle toward the surface.
            /// </summary>
            /// <param name="i">The starting horizontal tile coordinate.</param>
            /// <param name="j">The starting vertical tile coordinate.</param>
            private void GenerateTunnelToSurface(int i, int j)
            {
                double num = (double)GenBase._random.Next(5, 11);
                Vector2D vector2D = default;
                vector2D.X = (double)i;
                vector2D.Y = (double)j;
                Vector2D vector2D2 = default;
                vector2D2.X = (double)GenBase._random.Next(-10, 11) * 0.1;
                vector2D2.Y = (double)GenBase._random.Next(10, 20) * 0.1;
                int num2 = 0;
                bool flag = true;
                while (flag)
                {
                    if (vector2D.Y < Main.worldSurface)
                    {
                        if (WorldGen.drunkWorldGen)
                        {
                            flag = false;
                        }
                        int value = (int)vector2D.X;
                        int value2 = (int)vector2D.Y;
                        value = Utils.Clamp<int>(value, 10, Main.maxTilesX - 10);
                        value2 = Utils.Clamp<int>(value2, 10, Main.maxTilesY - 10);
                        if (value2 < 5)
                        {
                            value2 = 5;
                        }
                        if (Main.tile[value, value2].WallType == WallID.None && !Main.tile[value, value2].HasTile && Main.tile[value, value2 - 3].WallType == WallID.None && !Main.tile[value, value2 - 3].HasTile && Main.tile[value, value2 - 1].WallType == WallID.None && !Main.tile[value, value2 - 1].HasTile && Main.tile[value, value2 - 4].WallType == WallID.None && !Main.tile[value, value2 - 4].HasTile && Main.tile[value, value2 - 2].WallType == WallID.None && !Main.tile[value, value2 - 2].HasTile && Main.tile[value, value2 - 5].WallType == WallID.None && !Main.tile[value, value2 - 5].HasTile)
                        {
                            flag = false;
                        }
                    }
                    GenVars.JungleX = (int)vector2D.X;
                    num += (double)GenBase._random.Next(-20, 21) * 0.1;
                    if (num < 5.0)
                    {
                        num = 5.0;
                    }
                    if (num > 10.0)
                    {
                        num = 10.0;
                    }
                    int value6 = (int)(vector2D.X - num * 0.5);
                    int value3 = (int)(vector2D.X + num * 0.5);
                    int value4 = (int)(vector2D.Y - num * 0.5);
                    int value5 = (int)(vector2D.Y + num * 0.5);
                    int num4 = Utils.Clamp<int>(value6, 10, Main.maxTilesX - 10);
                    value3 = Utils.Clamp<int>(value3, 10, Main.maxTilesX - 10);
                    value4 = Utils.Clamp<int>(value4, 10, Main.maxTilesY - 10);
                    value5 = Utils.Clamp<int>(value5, 10, Main.maxTilesY - 10);
                    for (int k = num4; k < value3; k++)
                    {
                        for (int l = value4; l < value5; l++)
                        {
                            if (Math.Abs((double)k - vector2D.X) + Math.Abs((double)l - vector2D.Y) < num * 0.5 * (1.0 + (double)GenBase._random.Next(-10, 11) * 0.015))
                            {
                                WorldGen.KillTile(k, l, false, false, false);
                            }
                        }
                    }
                    num2++;
                    if (num2 > 10 && GenBase._random.Next(100) < num2)
                    {
                        num2 = 0;
                        int num3 = -2;
                        if (GenBase._random.NextBool(2))
                        {
                            num3 = 2;
                        }
                        WorldGen.TileRunner((int)vector2D.X, (int)vector2D.Y, (double)GenBase._random.Next(3, 20), GenBase._random.Next(10, 100), -1, false, (double)num3, 0.0, false, true, -1);
                    }
                    vector2D += vector2D2;
                    vector2D2.Y += (double)GenBase._random.Next(-10, 11) * 0.01;
                    if (vector2D2.Y > 0.0)
                    {
                        vector2D2.Y = 0.0;
                    }
                    if (vector2D2.Y < -2.0)
                    {
                        vector2D2.Y = -2.0;
                    }
                    vector2D2.X += (double)GenBase._random.Next(-10, 11) * 0.1;
                    if (vector2D.X < (double)(i - 200))
                    {
                        vector2D2.X += (double)GenBase._random.Next(5, 21) * 0.1;
                    }
                    if (vector2D.X > (double)(i + 200))
                    {
                        vector2D2.X -= (double)GenBase._random.Next(5, 21) * 0.1;
                    }
                    if (vector2D2.X > 1.5)
                    {
                        vector2D2.X = 1.5;
                    }
                    if (vector2D2.X < -1.5)
                    {
                        vector2D2.X = -1.5;
                    }
                }
            }

            /// <summary>
            /// Creates openings through jungle mud walls using Terraria's mud-wall generation routine.
            /// </summary>
            private void GenerateHolesInMudWalls()
            {
                for (int i = 0; i < Main.maxTilesX / 4; i++)
                {
                    int num = GenBase._random.Next(20, Main.maxTilesX - 20);
                    int num2 = GenBase._random.Next((int)GenVars.worldSurface + 10, Main.UnderworldLayer);
                    while (Main.tile[num, num2].WallType != WallID.JungleUnsafe && Main.tile[num, num2].WallType != WallID.MudUnsafe)
                    {
                        num = GenBase._random.Next(20, Main.maxTilesX - 20);
                        num2 = GenBase._random.Next((int)GenVars.worldSurface + 10, Main.UnderworldLayer);
                    }
                    WorldGen.MudWallRunner(num, num2);
                }
            }

            /// <summary>
            /// Adds secondary mud, ore, and gem details around the generated jungle.
            /// </summary>
            /// <param name="progress">The progress state updated during finishing work.</param>
            /// <param name="oldX">The previous horizontal jungle generation coordinate.</param>
            /// <param name="oldY">The previous vertical jungle generation coordinate.</param>
            private void GenerateFinishingTouches(GenerationProgress progress, int oldX, int oldY)
            {
                int num = oldX;
                int num2 = oldY;
                double worldScale = this._worldScale;
                int i = 0;
                while ((double)i <= 20.0 * worldScale)
                {
                    progress.Set((60.0 + (double)i / worldScale) * 0.01);
                    num += GenBase._random.Next((int)(-5.0 * worldScale), (int)(6.0 * worldScale));
                    num2 += GenBase._random.Next((int)(-5.0 * worldScale), (int)(6.0 * worldScale));
                    WorldGen.TileRunner(num, num2, (double)GenBase._random.Next(40, 100), GenBase._random.Next(300, 500), 59, false, 0.0, 0.0, false, true, -1);
                    i++;
                }
                int j = 0;
                while ((double)j <= 10.0 * worldScale)
                {
                    progress.Set((80.0 + (double)j / worldScale * 2.0) * 0.01);
                    num = oldX + GenBase._random.Next((int)(-600.0 * worldScale), (int)(600.0 * worldScale));
                    num2 = oldY + GenBase._random.Next((int)(-200.0 * worldScale), (int)(200.0 * worldScale));
                    while (num < 1 || num >= Main.maxTilesX - 1 || num2 < 1 || num2 >= Main.maxTilesY - 1 || Main.tile[num, num2].TileType != TileID.Mud)
                    {
                        num = oldX + GenBase._random.Next((int)(-600.0 * worldScale), (int)(600.0 * worldScale));
                        num2 = oldY + GenBase._random.Next((int)(-200.0 * worldScale), (int)(200.0 * worldScale));
                    }
                    int k = 0;
                    while ((double)k < 8.0 * worldScale)
                    {
                        num += GenBase._random.Next(-30, 31);
                        num2 += GenBase._random.Next(-30, 31);
                        int type = -1;
                        if (GenBase._random.NextBool(7))
                        {
                            type = -2;
                        }
                        WorldGen.TileRunner(num, num2, (double)GenBase._random.Next(10, 20), GenBase._random.Next(30, 70), type, false, 0.0, 0.0, false, true, -1);
                        k++;
                    }
                    j++;
                }
                int l = 0;
                while ((double)l <= 300.0 * worldScale)
                {
                    num = oldX + GenBase._random.Next((int)(-600.0 * worldScale), (int)(600.0 * worldScale));
                    num2 = oldY + GenBase._random.Next((int)(-200.0 * worldScale), (int)(200.0 * worldScale));
                    while (num < 1 || num >= Main.maxTilesX - 1 || num2 < 1 || num2 >= Main.maxTilesY - 1 || Main.tile[num, num2].TileType != TileID.Mud)
                    {
                        num = oldX + GenBase._random.Next((int)(-600.0 * worldScale), (int)(600.0 * worldScale));
                        num2 = oldY + GenBase._random.Next((int)(-200.0 * worldScale), (int)(200.0 * worldScale));
                    }
                    WorldGen.TileRunner(num, num2, (double)GenBase._random.Next(4, 10), GenBase._random.Next(5, 30), 1, false, 0.0, 0.0, false, true, -1);
                    if (GenBase._random.NextBool(4))
                    {
                        int type2 = GenBase._random.Next(63, 69);
                        WorldGen.TileRunner(num + GenBase._random.Next(-1, 2), num2 + GenBase._random.Next(-1, 2), (double)GenBase._random.Next(3, 7), GenBase._random.Next(4, 8), type2, false, 0.0, 0.0, false, true, -1);
                    }
                    l++;
                }
            }

            private double _worldScale;
        }
    }
}
