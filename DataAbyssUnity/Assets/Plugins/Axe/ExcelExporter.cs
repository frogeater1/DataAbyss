#nullable enable
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Text.Unicode;
using HandlebarsDotNet;
using Microsoft.Extensions.FileSystemGlobbing;
using QuikGraph;
using QuikGraph.Algorithms.TopologicalSort;
using Sylvan.Data.Csv;
using Sylvan.Data.Excel;

namespace Axe
{
    public static class ExcelExporter
    {
        private static readonly Dictionary<string, Table> Tables = new();
        private static readonly Dictionary<string, HashSet<string>> Enums = new();

        private static readonly Regex Whitespaces = new(@"\s+");
        private static readonly string[] Falsy = { "false", "0", "f", "no" };

        public static void Migrate(string excel, string json, string script, string templates, string @namespace,
            ICollection<string> @using, IReadOnlyDictionary<string, string> path)
        {
            try
            {
                var matcher = new Matcher();
                foreach (var type in ExcelFileType.All)
                    matcher.AddInclude($"*{type.Extension}")
                        .AddExclude($"#{type.Extension}")
                        .AddExclude($"~$*{type.Extension}");

                foreach (var file in matcher.GetResultsInFullPath(excel))
                {
                    using var stream = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    using var workbook = ExcelDataReader.Create(stream, ExcelDataReader.GetWorkbookType(file),
                        new ExcelDataReaderOptions { Schema = ExcelSchema.NoHeaders });

                    do
                    {
                        var name = workbook.WorksheetName!;
                        if (name.StartsWith('#')) continue;

                        var result = new Table();

                        var single = name.StartsWith('!');
                        if (single) name = name[1..];
                        result.Single = single;

                        var transpose = name.StartsWith('%');
                        if (transpose) name = name[1..];

                        // basic read
                        if (!transpose)
                        {
                            var fields = new string?[workbook.FieldCount];
                            var defaultItem = new Dictionary<string, object>();
                            var items = new List<Dictionary<string, object>>();

                            for (var y = 0; workbook.Read(); y++)
                            {
                                var item = defaultItem.ToDictionary(item => item.Key, item => item.Value);

                                for (var x = 0; x < workbook.FieldCount; x++)
                                    if (y == 0)
                                    {
                                        var field = Whitespaces.Replace(workbook.GetString(x), "");
                                        if (field == "") continue;
                                        fields[x] = field;

                                        if (field.ToLower() == "id") result.PrimaryKey = field;
                                    }
                                    else if (y == 1)
                                    {
                                        var field = fields[x];
                                        if (field == null) continue;
                                        var type = Whitespaces.Replace(workbook.GetString(x), "");
                                        if (type == "") fields[x] = null;
                                        else result.Structure.Add(field, type);
                                    }
                                    else
                                    {
                                        if (x == 0)
                                        {
                                            var value = workbook.GetString(x);
                                            if (value.StartsWith('#')) break;
                                            if (value == "default")
                                            {
                                                defaultItem = item;
                                                continue;
                                            }
                                        }

                                        var field = fields[x];
                                        if (field == null) continue;
                                        try
                                        {
                                            if (field == result.PrimaryKey)
                                            {
                                                if (workbook.IsDBNull(x)) break;

                                                if (workbook.GetString(x) == "default")
                                                {
                                                    defaultItem = item;
                                                    continue;
                                                }
                                            }

                                            if (!workbook.IsDBNull(x))
                                                item[field] = ParseCell(result.Structure[field], workbook, x);
                                        }
                                        catch (ExcelFormulaException error)
                                        {
                                            throw new EvaluateException($"{name} {error.Row}:{error.Column} 表错误");
                                        }
                                    }

                                if (item != defaultItem && item.Count > 0 &&
                                    (result.PrimaryKey == null || item.ContainsKey(result.PrimaryKey))) items.Add(item);
                            }

                            result.Data = items.ToArray();
                        }
                        else
                        {
                            var items = new Dictionary<string, object>[workbook.FieldCount];
                            for (var y = 0; y < workbook.FieldCount; y++) items[y] = new Dictionary<string, object>();

                            var comments = new bool[workbook.FieldCount];
                            var defaultIndex = -1;

                            for (var x = 0; workbook.Read(); x++)
                            {
                                var field = Whitespaces.Replace(workbook.GetString(0), "");
                                if (field == "") continue;
                                var type = Whitespaces.Replace(workbook.GetString(1), "");
                                if (type == "") continue;

                                result.Structure.Add(field, type);

                                var defaultValue = defaultIndex > 0 && !workbook.IsDBNull(defaultIndex)
                                    ? ParseCell(result.Structure[field], workbook, defaultIndex)
                                    : null;

                                for (var y = 2; y < workbook.RowFieldCount; y++)
                                {
                                    if (x == 0)
                                    {
                                        var value = workbook.GetString(y);
                                        comments[y] = value.StartsWith('#');
                                        if (value == "default") defaultIndex = 0;
                                    }

                                    if (comments[y]) continue;

                                    if (field.ToLower() == "id" && workbook.GetString(y) == "default")
                                    {
                                        result.PrimaryKey = field;
                                        defaultIndex = y;
                                    }
                                    else if (!workbook.IsDBNull(y))
                                    {
                                        items[y].Add(field, ParseCell(result.Structure[field], workbook, y));
                                    }
                                    else if (defaultValue != null)
                                    {
                                        items[y].Add(field, defaultValue);
                                    }
                                }
                            }

                            result.Data = items.Where((item, index) =>
                                    index != defaultIndex && item.Count > 0 &&
                                    (result.PrimaryKey == null || item.ContainsKey(result.PrimaryKey)))
                                .ToArray();
                        }

                        Tables.Add(name, result);
                    } while (workbook.NextResult());
                }


                // advanced types pass 1 (local)
                foreach (var result in Tables.Values)
                {
                    foreach (var (field, type) in result.Structure.ToArray())
                    {
                        var args = type.Split(new[] { ':' }, 2);

                        // inline 数组, csv 格式
                        // skills
                        // string[]
                        // 1,2,3
                        // => {skills: ["1","2","3"]}
                        var isAsset = path.TryGetValue(args[0].Replace("[]", ""), out var outer) || args.Length > 1;
                        // 先处理简单类型的数组
                        // 仅支持简单类型的二维数组，不支持复杂类型的
                        if (!isAsset && type.EndsWith("[]"))
                            foreach (var item in result.Data)
                                if (item.TryGetValue(field, out var value))
                                {
                                    // 解析CSV数据
                                    var data = ParseCsv(value.ToString()).ToList();
                                    // 如果只有一行,解析为一维数组
                                    item[field] = data.Count == 1
                                        ? data[0].Select(i => ParseCell(i, type[..^2])).ToArray()
                                        : data.Select(i => i.Select(ii => ParseCell(ii, type[..^4]))).ToArray();
                                }
                                else
                                    item[field] = new object[] { };

                        // inline Dictionary, ini 格式
                        // data
                        // Dictionary<string,string>
                        // key1=value1
                        // key2=value2
                        if (type.Contains("Dictionary<")) //此处可以自行自定义其他XXDictionary
                            foreach (var item in result.Data)
                                if (item.TryGetValue(field, out var value))
                                    item[field] = ParseIni(value.ToString());
                                else
                                    item[field] = new Dictionary<string, string>();

                        // 路径
                        // path { "Texture": "Assets/Textures" }
                        // image
                        // Texture
                        // 1.png
                        // => {image: "Assets/Textures/1.png"}
                        // Texture:Icons
                        // 1.png
                        // => {image: "Assets/Textures/Icons/1.png"}
                        if (outer != null)
                        {
                            result.Structure[field] = args[0];

                            var inner = args.Length > 1 ? args[1] : "";

                            if (inner.Contains('%'))
                            {
                                var i = 0;
                                inner = Regex.Replace(inner, "%.", _ => $"{{{i++}}}");
                            }

                            foreach (var item in result.Data)
                                if (item.TryGetValue(field, out var v) && v is string value)
                                    item[field] = type.EndsWith("[]")
                                        ? ParseCsvSingle(value).Select(i => ParseAsset(i, outer, inner)).ToArray()
                                        : ParseAsset(value.Trim(), outer, inner);
                                else if (type.EndsWith("[]"))
                                    item[field] = new object[] { };
                        }

                        if (args.Length > 1)
                        {
                            var args0 = args[0].Replace("(", "");
                            var isArray = args[1].EndsWith("[]");
                            var args1 = args[1].Replace(")[]", "");
                            switch (args0)
                            {
                                // 类型
                                // type
                                // Type:Game.Skills
                                // Attack
                                // => {type: "Game.Skills.Attack"}
                                case "Type":
                                    result.Structure[field] = "Type";
                                    foreach (var item in result.Data)
                                        if (item.TryGetValue(field, out var v) && v is string value)
                                            item[field] = isArray ? ParseCsvSingle(value).Select(x => $"{args[1]}.{value}").ToArray() : $"{args[1]}.{value}";
                                        else if (isArray)
                                            item[field] = new object[] { };


                                    // TODO: CodeGen
                                    break;
                                // enum
                                case "enum":
                                {
                                    if (!Enums.ContainsKey(args1)) Enums.Add(args1, new HashSet<string>());
                                    result.Structure[field] = isArray ? args1 + "[]" : args1;

                                    if (Enums.TryGetValue(args1, out var members))
                                        foreach (var item in result.Data)
                                            if (item.TryGetValue(field, out var v) && v is string value)
                                                item[field] = isArray
                                                    ? ParseCsvSingle(value).Select(x => ProcessEnumValue(members, x)).ToArray()
                                                    : ProcessEnumValue(members, value);
                                            else if (isArray)
                                                item[field] = new object[] { };

                                    break;
                                }
                                // inline struct
                                // size
                                // Vector2:x,y
                                // 1,2
                                // {size: {x: "1", y: "2"}}
                                // 注意inline struct支持字段类型如果是枚举的话可以自动生成，填写形式为 TestClass:(enum:TestEnumType)testFiled,testFiled2,但枚举字段不支持数组
                                default:
                                {
                                    var members = args1.Split(',');
                                    if (members.Length > 1)
                                    {
                                        result.Structure[field] = isArray ? args0 + "[]" : args0;
                                        foreach (var item in result.Data)
                                            if (item.TryGetValue(field, out var value))
                                                item[field] = isArray
                                                    ? ParseCsv(value.ToString())
                                                        .Select(x => CreateDictionary(members, x))
                                                        .ToArray()
                                                    : CreateDictionary(members, value.ToString().Split(',').Select(x => x.Trim()).ToArray());

                                            else if (isArray)
                                                item[field] = new object[] { };
                                    }

                                    break;
                                }
                            }
                        }
                    }

                    // 数组
                    // skills[0] | skills[1]
                    // string    | string
                    // 1         | 2
                    // => {skills: ["1","2"]}
                    foreach (var (field, type) in result.Structure.ToArray())
                    {
                        var arrayPattern = new Regex(@"(.+?)\[(\d*)\]$");
                        var matches = arrayPattern.Match(field);
                        if (matches.Success)
                        {
                            var newField = matches.Groups[1].Value;
                            var newType = $"{type}[]";
                            var useIndex = matches.Groups[2].Value != "";
                            var index = useIndex ? int.Parse(matches.Groups[2].Value) : default;

                            result.Structure.Remove(field);
                            result.Structure.TryAdd(newField, newType);

                            foreach (var item in result.Data)
                            {
                                if (!(item.TryGetValue(newField, out var a) && a is List<object?> array))
                                    item[newField] = array = new List<object?>();
                                if (item.Remove(field, out var value))
                                {
                                    if (useIndex && index < array.Count)
                                    {
                                        array[index] = value;
                                    }
                                    else
                                    {
                                        for (var i = array.Count; i < index; i++) array.Add(null);
                                        array.Add(value);
                                    }
                                }
                            }
                        }
                    }
                }

                // advances types pass 2 (global)

                // ID 查重
                foreach (var (name, table) in Tables)
                    if (table.PrimaryKey != null)
                    {
                        var keys = new HashSet<object>();
                        foreach (var item in table.Data)
                            if (!keys.Add(item[table.PrimaryKey]))
                                throw new DuplicateNameException(
                                    $"{name}.{table.PrimaryKey} 重复 {item[table.PrimaryKey]}");
                    }


                // 依赖排序、id变成序号
                var dependencies = new AdjacencyGraph<string, Edge<string>>(false, Tables.Count);
                dependencies.AddVertexRange(Tables.Keys);
                foreach (var (name, table) in Tables)
                foreach (var (field, type) in table.Structure)
                {
                    var baseType = type.EndsWith("[]") ? type[..^2] : type;
                    if (Tables.TryGetValue(baseType, out var subTable))
                    {
                        if (subTable.PrimaryKey == null) throw new Exception($"{name}.{field} => {baseType} 引用必须有id");
                        var needParse = subTable.Data.Length > 0 && subTable.Data[0][subTable.PrimaryKey] is not string;
                        foreach (var item in table.Data)
                            if (item.TryGetValue(field, out var id1))
                                switch (id1)
                                {
                                    case string id2:
                                        var index1 = IdToIndex(subTable, id2, needParse);
                                        if (index1 == -1) throw new Exception($"{name}.{field} {id2} 在 {type} 中不存在");
                                        item[field] = index1;
                                        break;
                                    case object[] id3:
                                    {
                                        foreach (var (id4, i) in id3.Select((id, i) => (id, i)))
                                            if (id4 is string id5)
                                            {
                                                var index2 = IdToIndex(subTable, id5, needParse);
                                                if (index2 == -1)
                                                    throw new Exception($"{name}.{field} {id5} 在 {type} 中不存在");
                                                id3[i] = index2;
                                            }

                                        break;
                                    }
                                    default:
                                        throw new ArgumentOutOfRangeException(id1.GetType().FullName);
                                }

                        dependencies.AddEdge(new Edge<string>(baseType, name));
                    }
                }


                var sort = new TopologicalSortAlgorithm<string, Edge<string>>(dependencies);
                sort.Compute();

                var entityTemplate = Handlebars.Compile(File.ReadAllText(Path.Combine(templates, "entity.cs.hbs")));
                var enumTemplate = Handlebars.Compile(File.ReadAllText(Path.Combine(templates, "enum.cs.hbs")));
                var databaseTemplate = Handlebars.Compile(File.ReadAllText(Path.Combine(templates, "database.cs.hbs")));

                Directory.CreateDirectory(script);
                Directory.CreateDirectory(json);

                var options = new JsonSerializerOptions
                {
                    Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
                    NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
                };
                foreach (var (name, table) in Tables)
                {
                    using var file = File.Open(Path.Combine(json, $"{name}.json"), FileMode.Create);
                    JsonSerializer.Serialize<object>(file, table.Single ? table.Data[0] : table.Data, options);

                    File.WriteAllText(Path.Combine(script, $"{name}.cs"), entityTemplate(new
                    {
                        @using,
                        @namespace,
                        @struct = "class",
                        @class = name,
                        fields = table.Structure.Select(t => new
                        {
                            name = t.Key,
                            type = t.Value
                        }),
                        copy = true
                    }));
                }

                foreach (var (name, members) in Enums)
                    File.WriteAllText(Path.Combine(script, $"{name}.cs"), enumTemplate(new
                    {
                        @namespace,
                        @class = name,
                        members
                    }));

                File.WriteAllText(Path.Combine(script, "Database.cs"), databaseTemplate(new
                {
                    @namespace,
                    @class = "Database",
                    fields = sort.SortedVertices.Select(name => new
                    {
                        name,
                        type = Tables[name].Single ? name : $"{name}[]"
                    })
                }));
            }
            finally
            {
                Tables.Clear();
                Enums.Clear();
            }
        }

        private static Dictionary<string, string> CreateDictionary(string[] keys, string[] values)
        {
            return keys.Zip(values, (k, v) =>
            {
                var ks = k.Split(':');
                //仅支持非数组enum额外codegen
                if (ks.Length <= 1 || ks[0].Replace("(", "") != "enum") return (k, v);

                var ks1s = ks[1].Split(')');
                var type = ks1s[0];
                k = ks1s[1];
                var members = Enums.GetValueOrDefault(type) ?? (Enums[type] = new HashSet<string>());
                ProcessEnumValue(members, v);
                return (k, v);
            }).ToDictionary(i => i.k, i => i.v);
        }

        private static int IdToIndex(Table subTable, string id, bool needParse)
        {
            if (needParse)
            {
                var id2 = ParseCell(id, subTable.Structure[subTable.PrimaryKey!]);
                return Array.FindIndex(subTable.Data, subItem => Equals(subItem[subTable.PrimaryKey!], id2));
            }

            return Array.FindIndex(subTable.Data, subItem => (string)subItem[subTable.PrimaryKey!] == id);
        }


        private static string[] ParseCsvSingle(string data)
        {
            using var csv = CsvDataReader.Create(new StringReader(data), new CsvDataReaderOptions
            {
                HasHeaders = false
            });
            csv.Read();

            var rowData = new string[csv.FieldCount];
            for (var i = 0; i < csv.FieldCount; i++)
            {
                rowData[i] = csv.GetString(i);
            }

            return rowData;
        }

        private static IEnumerable<string[]> ParseCsv(string data)
        {
            using var csv = CsvDataReader.Create(new StringReader(data), new CsvDataReaderOptions
            {
                HasHeaders = false
            });

            var list = new List<string[]>();
            while (csv.Read())
            {
                var rowData = new string[csv.FieldCount];
                for (var i = 0; i < csv.FieldCount; i++)
                {
                    rowData[i] = csv.GetString(i);
                }

                list.Add(rowData);
            }

            return list;
        }

        private static Dictionary<string, string> ParseIni(string data)
        {
            return data.Split('\n')
                .Select(line => line.Split('=', 2).Select(i => i.Trim()).ToArray())
                .Where(s => s.Length == 2)
                .ToDictionary(line => line[0], line => line[1]);
        }

        // private static object parseCell(Cell cell, string type)
        // {
        //     return type switch
        //     {
        //         "bool" => !new[] { "false", "0", "f", "no" }.Contains(cell.StringValue.ToLower()),
        //         "double" => cell.DoubleValue,
        //         "float" => cell.FloatValue,
        //         "DateTime" => cell.DateTimeValue,
        //         "sbyte" or "byte" or "short" or "ushort" or "int" => cell.IntValue,
        //         // https://github.com/bterlson/blog/blob/main/content/blog/what-is-a-json-number.md#c-net-8-systemtextjson
        //         _ => cell.StringValue
        //     };
        // }

        private static object ParseCell(string cell, string type)
        {
            return type switch
            {
                "bool" => !Falsy.Contains(cell.ToLower()),
                "double" => double.Parse(cell),
                "float" => float.Parse(cell),
                "DateTime" => DateTime.Parse(cell),
                "sbyte" or "byte" or "short" or "ushort" or "int" => int.Parse(cell),
                _ => cell
            };
        }

        private static object ParseCell(string type, ExcelDataReader row, int i)
        {
            return type switch
            {
                "bool" => !Falsy.Contains(row.GetString(i).ToLower()),
                "double" => row.GetDouble(i),
                "float" => row.GetFloat(i),
                "DateTime" => row.GetDateTime(i),
                "sbyte" or "byte" or "short" or "ushort" or "int" or "uint" or "long" or "ulong" => row.GetInt64(i),
                _ => row.GetString(i)
            };
        }

        private static string ParseAsset(string value, string outer, string inner)
        {
            var innerFormat = inner.Contains("{0}");
            var outerFormat = outer.Contains("{0}");

            value = innerFormat
                ? string.Format(inner, value)
                : Path.Combine(inner, value);

            var pattern = outerFormat
                ? string.Format(outer, value)
                : Path.Combine(outer, value);

            var file = pattern.Contains('*')
                ? Glob(pattern)
                : pattern;
            return file.Replace('\\', '/');
        }

        private static string Glob(string pattern)
        {
            try
            {
                return Path.GetRelativePath(".", new Matcher().AddInclude(pattern).GetResultsInFullPath(".").First());
            }
            catch
            {
                throw new FileNotFoundException($"找不到文件 {pattern}");
            }
        }


        private static string ProcessEnumValue(HashSet<string> members, string x)
        {
            var newValue = char.IsDigit(x[0]) ? $"_{x}" : x;
            members.Add(newValue);
            return newValue;
        }
    }

    internal class Table
    {
        public readonly Dictionary<string, string> Structure = new();
        public Dictionary<string, object>[] Data = Array.Empty<Dictionary<string, object>>();
        public string? PrimaryKey;
        public bool Single;
    }
}