#if UNITY_EDITOR
#nullable enable
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Axe
{
    public class DataConverter<T> : JsonConverter<T>
    {
        private readonly T[] _data;

        public DataConverter(T[] data)
        {
            _data = data;
        }

        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return _data[reader.GetUInt32()];
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue(Array.IndexOf(_data, value));
        }
    }
}
#endif