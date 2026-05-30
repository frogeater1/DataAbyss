using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using UnityEngine;
using UnityEngine.Serialization;

namespace Utils
{
    [Serializable]
    public class SerializedDictionary<K, V> : Dictionary<K, V>, ISerializationCallbackReceiver
    {
        public List<K> key = new();
        public List<V> value = new();

        public void OnBeforeSerialize()
        {
            key.Clear();
            value.Clear();
            foreach (var (k, v) in this)
            {
                key.Add(k);
                value.Add(v);
            }
        }

        public void OnAfterDeserialize()
        {
            Clear();
            for (var i = 0; i < key.Count; i++)
                Add(key[i], value[i]);
        }
    }

    public class SerializedDictionaryConverter<K, V> : JsonConverter<SerializedDictionary<K, V>>
    {
        public override SerializedDictionary<K, V> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var doc = JsonDocument.ParseValue(ref reader);
            var root = doc.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
                throw new JsonException($"Expected JSON object for SerializedDictionary, but got {root.ValueKind}");

            var result = new SerializedDictionary<K, V>();

            foreach (var property in root.EnumerateObject())
            {
                // 反序列化 key
                K key;
                if (typeof(K) == typeof(string))
                {
                    key = (K)(object)property.Name;
                }
                else
                {
                    key = JsonSerializer.Deserialize<K>($"\"{property.Name}\"", options);
                }

                // 反序列化 value
                var value = JsonSerializer.Deserialize<V>(property.Value.GetRawText(), options);

                result.Add(key, value);
            }

            return result;
        }

        public override void Write(Utf8JsonWriter writer, SerializedDictionary<K, V> value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();

            foreach (var kv in value)
            {
                // 写 Key
                if (kv.Key is string keyString)
                {
                    writer.WritePropertyName(keyString);
                }
                else
                {
                    // 不是字符串的 key，需要序列化成字符串
                    writer.WritePropertyName(JsonSerializer.Serialize(kv.Key, options).Trim('"'));
                }

                // 写 Value
                JsonSerializer.Serialize(writer, kv.Value, options);
            }

            writer.WriteEndObject();
        }
    }
}