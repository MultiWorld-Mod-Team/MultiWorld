using Newtonsoft.Json;
using System;

namespace MultiWorld.Common.Types
{
    [JsonConverter(typeof(GenModeConverter))]
    public enum GenMode
    {
        Off = 0,
        Normal = 1,
        Special = 2,
        RandomMod = 3,
        Unknown = 99
    }

    public class GenModeConverter : JsonConverter<GenMode>
    {
        /// <summary>
        /// Parses numeric and legacy string representations of a world-generation mode.
        /// </summary>
        /// <param name="reader">The JSON reader positioned at the generation-mode value.</param>
        /// <param name="objectType">The type being deserialized.</param>
        /// <param name="existingValue">The existing value, if one is being replaced.</param>
        /// <param name="hasExistingValue">Whether an existing value is available.</param>
        /// <param name="serializer">The serializer performing the conversion.</param>
        public override GenMode ReadJson(
            JsonReader reader,
            Type objectType,
            GenMode existingValue,
            bool hasExistingValue,
            JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return GenMode.Unknown;

            if (reader.TokenType == JsonToken.Integer)
            {
                var i = Convert.ToInt32(reader.Value);
                return Enum.IsDefined(typeof(GenMode), i)
                    ? (GenMode)i
                    : GenMode.Unknown;
            }

            var raw = reader.Value?.ToString();
            if (string.IsNullOrWhiteSpace(raw))
                return GenMode.Unknown;

            var v = raw.Trim()
                       .ToLower()
                       .Replace(" ", "")
                       .Replace("-", "")
                       .Replace("_", "");

            return v switch
            {
                "off" => GenMode.Off,
                "normal" => GenMode.Normal,
                "sepecial" => GenMode.Special, // typo legacy
                "special" => GenMode.Special,
                "randommod" => GenMode.RandomMod,
                "randommode" => GenMode.RandomMod,
                _ => GenMode.Unknown
            };
        }

        /// <summary>
        /// Writes a world-generation mode using its enum name.
        /// </summary>
        /// <param name="writer">The JSON writer receiving the value.</param>
        /// <param name="value">The generation mode to serialize.</param>
        /// <param name="serializer">The serializer performing the conversion.</param>
        public override void WriteJson(
            JsonWriter writer,
            GenMode value,
            JsonSerializer serializer)
        {
            writer.WriteValue(value.ToString());
        }
    }
}
