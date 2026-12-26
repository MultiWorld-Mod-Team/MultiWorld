using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Linq;

namespace MultiWorld.Common.Types
{
    public class MetaDataConverter : JsonConverter<MetaData>
    {
        /// <summary>
        /// Reads metadata while converting legacy NPC flags and world-name fields to the current format.
        /// </summary>
        /// <param name="reader">The JSON reader positioned at the metadata object.</param>
        /// <param name="objectType">The metadata type being deserialized.</param>
        /// <param name="existingValue">The existing metadata instance, if one is being replaced.</param>
        /// <param name="hasExistingValue">Whether an existing metadata instance is available.</param>
        /// <param name="serializer">The serializer used to populate the metadata.</param>
        public override MetaData ReadJson(JsonReader reader, Type objectType, MetaData existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            JObject obj = JObject.Load(reader);

            var meta = new MetaData();

            foreach (var prop in obj.Properties().ToList())
            {
                if (prop.Name.StartsWith("NPC_") && prop.Value.Type == JTokenType.Boolean)
                {
                    if (prop.Value.Value<bool>())
                    {
                        if (Enum.TryParse<NPCFlags>(prop.Name,true, out var flag))
                        {
                            meta.npcFlags |= flag;
                        }
                    }

                    prop.Remove();
                }

                // old property name for optionWorldName, remove it after reading
                if (prop.Name == "optionwWorldName")
                {
                    meta.optionWorldName = prop.Value.Value<string>();
                    prop.Remove();
                }
            }

            serializer.Populate(obj.CreateReader(), meta);

            return meta;
        }

        /// <summary>
        /// Serializes metadata using the caller's settings without recursively invoking this converter.
        /// </summary>
        /// <param name="writer">The JSON writer receiving the metadata.</param>
        /// <param name="value">The metadata instance to serialize.</param>
        /// <param name="serializer">The serializer settings to preserve.</param>
        public override void WriteJson(JsonWriter writer, MetaData value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }

            var tempSerializer = new JsonSerializer
            {
                Formatting = serializer.Formatting,
                NullValueHandling = serializer.NullValueHandling,
                DefaultValueHandling = serializer.DefaultValueHandling,
                ObjectCreationHandling = serializer.ObjectCreationHandling,
                ReferenceLoopHandling = serializer.ReferenceLoopHandling,
                PreserveReferencesHandling = serializer.PreserveReferencesHandling,
                TypeNameHandling = serializer.TypeNameHandling,
                ContractResolver = serializer.ContractResolver,
                Culture = serializer.Culture,
                DateFormatHandling = serializer.DateFormatHandling,
                DateTimeZoneHandling = serializer.DateTimeZoneHandling
            };

            foreach (var conv in serializer.Converters)
            {
                if (conv == null) continue;
                if (conv.GetType() == typeof(MetaDataConverter)) continue;
                tempSerializer.Converters.Add(conv);
            }

            tempSerializer.Serialize(writer, value);
        }
    }
}
