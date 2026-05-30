#if UNITY_EDITOR
#nullable enable
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Axe
{
    public class AssetConverter<T> : JsonConverter<T> where T : Object
    {
        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var path = reader.GetString();
            if (path == null) return null;
            var result = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!result) Debug.LogError($"{path} 不包含 {typeof(T).Name}");
            return result;
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            throw new NotImplementedException();
        }
    }
}
#endif