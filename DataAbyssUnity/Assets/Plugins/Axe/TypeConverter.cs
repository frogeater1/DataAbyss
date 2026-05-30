#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using UnityEngine;
using UnityEngine.Windows;

namespace Axe
{
    public class TypeConverter : JsonConverter<Type>
    {
        public static Dictionary<string, string> BaseClass;
        public static string ClassTemplate;
        public static Assembly Assembly;

        public override Type Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var fullName = reader.GetString()!;
            var result = Assembly.GetType(fullName);
            if (result != null) return result;

            Debug.LogError($"资源_{fullName}_没有找到,再导一遍试试;还有错就是其它问题");
            if (File.Exists($"Assets/Scripts/{fullName.Replace('.', '/')}.cs")) return null;

            var splitIndex = fullName.LastIndexOf('.');
            var @namespace = fullName[..splitIndex];
            var @class = fullName[(splitIndex + 1)..];
            var @base = BaseClass[@namespace];
            var script = string.Format(ClassTemplate, @namespace, @class, @base);
            File.WriteAllBytes($"Assets/Scripts/{fullName.Replace('.', '/')}.cs", Encoding.UTF8.GetBytes(script));
            return null;
        }

        public override void Write(Utf8JsonWriter writer, Type value, JsonSerializerOptions options)
        {
            throw new NotImplementedException();
        }
    }
}
#endif