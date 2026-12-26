using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using Terraria;
using Terraria.IO;
using Terraria.ModLoader;

namespace MultiWorld.Common.Types
{
    /// <summary>
    /// Represents file metadata for a map stored inside a MultiWorld save directory.
    /// </summary>
    /// <param name="path">The file path of the map.</param>
    /// <param name="cloudSave">Whether the map is stored in cloud storage.</param>
    public class MultiWorldFileData(string path, bool cloudSave) : WorldFileData(path, cloudSave)
    {
        public bool CloudSave;

        public static Dictionary<string, MetaData> MultiWorlds = [];

        /// <summary>
        /// Parses the numeric map index from a world file path.
        /// </summary>
        /// <param name="path">The map file path whose numeric index is read.</param>
        public static int GetWorldIndex(string path) => int.Parse(System.IO.Path.GetFileNameWithoutExtension(path));

        /// <summary>
        /// Serializes and compresses shared world metadata to disk.
        /// </summary>
        /// <param name="path">The destination path for the compressed metadata.</param>
        /// <param name="data">The metadata to serialize.</param>
        public static void SaveMeta(string path, MetaData data)
        {
            // Clear cached entries so later reads pick up the newly saved metadata.
            MultiWorlds = [];
            var f = new FileInfo(path);
            if (!Directory.Exists(f.DirectoryName))
                Directory.CreateDirectory(f.DirectoryName);

            var settings = new JsonSerializerSettings();
            settings.Converters.Add(new MetaDataConverter());
            var jsonData = JsonConvert.SerializeObject(data, settings);
            using var fs = new FileStream(path, FileMode.Create);
            using var gz = new GZipStream(fs, CompressionLevel.Optimal);
            gz.Write(Encoding.ASCII.GetBytes(jsonData));
            gz.Flush();
        }

        /// <summary>
        /// Loads cached metadata or decompresses and deserializes it from disk.
        /// </summary>
        /// <param name="path">The metadata file path to load.</param>
        public static MetaData LoadMeta(string path)
        {
            if (MultiWorlds.TryGetValue(path, out MetaData cachedData))
            {
                return cachedData;
            }
            try
            {
                using var fs = new FileStream(path, FileMode.Open);
                using var ms = new MemoryStream();
                fs.CopyTo(ms);
                ms.Position = 0;
                using var gz = new GZipStream(ms, CompressionMode.Decompress);
                using var sr = new StreamReader(gz);
                string json = sr.ReadToEnd();
                if (string.IsNullOrWhiteSpace(json)) throw new Exception("Decompressed JSON is empty.");
                var settings = new JsonSerializerSettings();
                settings.Converters.Add(new MetaDataConverter());
                var data = JsonConvert.DeserializeObject<MetaData>(json, settings) ?? throw new Exception("Failed to deserialize MetaData.");
                MultiWorlds[path] = data;
                return data;
            }
            catch (Exception ex)
            {
                ModContent.GetInstance<MultiWorld>().Logger.Error($"Failed to load meta data from {path}: {ex.Message}");
                // Reconstruct basic world options from the center map when metadata is missing or unreadable.
                var data = CreateMetaData();
                var worldFileData = new WorldFileData(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path), "0.wld"), false);
                data.optionSeed = worldFileData.SeedText;
                data.optionWorldName = worldFileData.Name;
                if (worldFileData.WorldSizeX == 4200 && worldFileData.WorldSizeY == 1200)
                {
                    data.optionSize = WorldSizeId.Small;
                }
                else if (worldFileData.WorldSizeX == 6400 && worldFileData.WorldSizeY == 1800)
                {
                    data.optionSize = WorldSizeId.Medium;
                }
                else if (worldFileData.WorldSizeX == 8400 && worldFileData.WorldSizeY == 2400)
                {
                    data.optionSize = WorldSizeId.Large;
                }
                else
                {
                    Array values = Enum.GetValues(typeof(WorldSizeId));
                    Random random = new();
                    data.optionSize = (WorldSizeId)values.GetValue(random.Next(values.Length));
                }
                if (worldFileData.GameMode == 3)
                {
                    data.optionDifficulty = WorldDifficultyId.Creative;
                }
                else if (worldFileData.GameMode == 0)
                {
                    data.optionDifficulty = WorldDifficultyId.Normal;
                }
                else if (worldFileData.GameMode == 1)
                {
                    data.optionDifficulty = WorldDifficultyId.Expert;
                }
                else if (worldFileData.GameMode == 2)
                {
                    data.optionDifficulty = WorldDifficultyId.Master;
                }
                else
                {
                    data.optionDifficulty = WorldDifficultyId.Normal;
                }
                if (worldFileData.HasCrimson)
                {
                    data.optionEvil = WorldEvilId.Crimson;
                }
                else
                {
                    data.optionEvil = WorldEvilId.Corruption;
                }
                data.Main_hardMode = worldFileData.IsHardMode;
                return data;
            }
        }



        /// <summary>
        /// Creates metadata initialized with the model's default values.
        /// </summary>
        public static MetaData CreateMetaData()
        {
            return new MetaData();
        }

        /// <summary>
        /// Checks whether a world file path belongs to a MultiWorld save directory.
        /// </summary>
        /// <param name="path">The world map file path to inspect.</param>
        public static bool IsMultiWorld(string path)
        {
            if (path != null)
            {
                // Standard worlds live directly under Worlds; MultiWorld maps live in a .world directory.
                var directory = System.IO.Path.GetDirectoryName(path).Split(System.IO.Path.DirectorySeparatorChar);
                if (directory.Last() == "Worlds")
                {
                    return false;
                }
                if (directory.Last().Contains(".world"))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Gets the base name of a MultiWorld save directory, or null for a standard world.
        /// </summary>
        /// <param name="path">The world map file path to inspect.</param>
        public static string GetFileName(string path)
        {
            var directory = System.IO.Path.GetDirectoryName(path).Split(System.IO.Path.DirectorySeparatorChar);
            if (directory.Last() == "Worlds")
            {
                return null;
            }
            if (directory.Last().Contains(".world"))
            {
                return directory.Last().Replace(".world", "");
            }
            return null;
        }

        /// <summary>
        /// Gets the metadata file path for a MultiWorld map, or null for a standard world.
        /// </summary>
        /// <param name="path">The world map file path whose metadata path is requested.</param>
        public static string GetMetaFile(string path)
        {
            var directory = System.IO.Path.GetDirectoryName(path).Split(System.IO.Path.DirectorySeparatorChar);
            if (directory.Last() == "Worlds")
            {
                return null;
            }
            if (directory.Last().Contains(".world"))
            {
                return System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path), "meta.world");
            }
            return null;
        }

        /// <summary>
        /// Selects the existing map file associated with the active player's saved spawn point.
        /// </summary>
        /// <param name="path">The MultiWorld save directory containing the map files.</param>
        public static string GetFilePath(string path)
        {
            // Open the map containing this player's saved spawn point, falling back to the center map.
            var data = LoadMeta(System.IO.Path.Combine(path, "meta.world"));
            data ??= MultiWorldFileData.CreateMetaData();
            var playerInfo = Main.ActivePlayerFileData.GetType().GetField("_player", BindingFlags.Instance | BindingFlags.NonPublic);
            var player = (Player)playerInfo.GetValue(Main.ActivePlayerFileData);
            var entityIdInfo = player.GetType().GetField("entityId", BindingFlags.Instance | BindingFlags.NonPublic);
            var entityId = (long)entityIdInfo.GetValue(player);
            string file = System.IO.Path.Combine(path, "0.wld");
            if (data.spawnPoint != null)
            {
                if (data.spawnPoint.TryGetValue(entityId, out int value))
                {
                    file = System.IO.Path.Combine(path, value.ToString() + ".wld");
                }
            }
            if (File.Exists(file))
            {
                return file;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// Gets the map file associated with the active player for this world data instance.
        /// </summary>
        public string GetFilePath()
        {
            return GetFilePath(Path);
        }
    }
}
