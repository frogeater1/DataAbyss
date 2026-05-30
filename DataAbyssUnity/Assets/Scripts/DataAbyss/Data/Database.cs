using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Axe;
using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.FileSystemGlobbing.Abstractions;
using Sirenix.OdinInspector;
using Sylvan.Data.Csv;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using Utils;
using Object = UnityEngine.Object;


namespace DataAbyss.Data
{
    public static partial class Database
    {
        private static readonly Dictionary<Type, string> Address = new()
        {
            { typeof(Texture), "" },
            { typeof(Sprite), "" },
            { typeof(GameObject), "" },
            { typeof(AudioClip), "" },
            // { typeof(Skills.Skill), "Assets/Import/Prefabs/Skill/{0}.prefab" },
        };

        private static readonly Dictionary<Type, string> TemplateAddress = new();

        private static readonly Type[] BaseClass =
        {
            // typeof(Skills.Skill),
        };

#if UNITY_EDITOR
        [MenuItem("Tools/test")]
        public static void Test()
        {
        }


        [MenuItem("Tools/LoadFromExcel %e")]
        public static void LoadFromExcel()
        {
            try
            {
                AssetDatabase.StartAssetEditing();
                // EditorUtility.DisplayProgressBar(nameof(LoadFromExcel), "Download", 0f);
                //
                // await new UnityWebRequest(
                //         "*",
                //         "GET",
                //         new DownloadHandlerFile(Path.Combine(Directory.GetCurrentDirectory(), "../excel/Data.xlsx")),
                //         null)
                //     .SendWebRequest();
                //
                EditorUtility.DisplayProgressBar(nameof(LoadFromExcel), "JSON", 0.5f);

                var @using = new[] { nameof(UnityEngine), nameof(DataAbyss) };

                var scriptHash = ScriptHash();
                ExcelExporter.Migrate(
                    "../Excel",
                    "Assets/Import/Data",
                    "Assets/Import/DataScripts",
                    "Assets/Plugins/Axe/Templates",
                    typeof(Database).Namespace!,
                    new[] { nameof(UnityEngine) },
                    Address.ToDictionary(
                        item => @using.Aggregate(item.Key.FullName!, (s, i) => s.Replace($"{i}.", "")),
                        item => item.Value));

                if (scriptHash != ScriptHash())
                {
                    Debug.LogError("等待脚本编译后再导一次");
                    EditorUtility.DisplayProgressBar(nameof(LoadFromExcel), "RequestScriptReload", 0.8f);
                    EditorUtility.RequestScriptReload();
                    return;
                }

                EditorUtility.DisplayProgressBar(nameof(LoadFromExcel), "Create Prefabs", 0.8f);

                TypeConverter.BaseClass = BaseClass.ToDictionary(type => type.Namespace, type => type.Name);
                TypeConverter.ClassTemplate = File.ReadAllText("Assets/Plugins/Axe/Templates/ClassTemplate.txt");
                TypeConverter.Assembly = BaseClass[0].Assembly;

                LoadAll();

                StageUtility.GoToMainStage();

                // Clean<Skills.Skill>(Skill.Select(Skills.Skill.CreatePrefab));

                MakeGameConfig();


                AssetDatabase.StopAssetEditing();
                EditorUtility.DisplayProgressBar(nameof(LoadFromExcel), "Scan Scene", 1f);
                AssetDatabase.StartAssetEditing();

                foreach (var obj in Object.FindObjectsByType<MonoBehaviour>()
                             .OfType<IScannable>()) obj.Scan();

                EditorSceneManager.SaveOpenScenes();
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static partial T Load<T>(string name)
        {
            using var file = File.OpenRead($"Assets/Import/Data/{name}.json");

            var options = new JsonSerializerOptions
            {
                IncludeFields = true,
                NumberHandling = JsonNumberHandling.AllowReadingFromString,
                Converters =
                {
                    new SerializableMatrixConverter<int>(),
                    new JsonStringEnumConverter(),
                    new TypeConverter(),
                    new AssetConverter<Texture>(),
                    new AssetConverter<GameObject>(),
                    new AssetConverter<AudioClip>(),
                    new AssetConverter<Animator>(),
                    // new AssetConverter<Skills.Skill>(),
                }
            };

            return JsonSerializer.Deserialize<T>(file, options);
        }

        public static T LoadAsset<T>(string path) where T : Object
        {
            var result = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!result) Debug.LogError($"{path} 不包含 {typeof(T).Name}");

            return result;
        }

        public static T LoadTemplate<T>(string id = null) where T : Object
        {
            return LoadAsset<T>(GetPath<T>(id, TemplateAddress));
        }

        public static T LoadPrefab<T>(string id) where T : Object
        {
            return LoadAsset<T>(GetPath<T>(id, Address));
        }

        public static string SavePrefab<T>(T obj, string id) where T : Component
        {
            var target = GetPath<T>(id, Address);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            PrefabUtility.SaveAsPrefabAsset(obj.gameObject, target);
            return target;
        }

        public static string GetPath<T>(string id, Dictionary<Type, string> dict) where T : Object
        {
            if (dict.TryGetValue(typeof(T), out var result)) return string.Format(result, id);

            foreach (var (type, result1) in dict)
                if (typeof(T).IsSubclassOf(type))
                    return string.Format(result1, id);

            throw new ArgumentOutOfRangeException();
        }

        public static void Clean<T>(IEnumerable<string> exists)
        {
            Matcher matcher = new();
            matcher.AddInclude(Address[typeof(T)].Replace("{0}", "*"));
            var files = matcher.Execute(new DirectoryInfoWrapper(new DirectoryInfo("."))).Files.ToArray();
            var outFailedPaths = new List<string>();
            AssetDatabase.DeleteAssets(files.Select(f => f.Path).Except(exists).ToArray(), outFailedPaths);
        }

        public static int ScriptHash()
        {
            return Directory
                .GetFiles("Assets/Import/DataScripts", "*.cs", SearchOption.TopDirectoryOnly)
                .Select(f => File.ReadAllText(f).GetHashCode())
                .Aggregate(0, (current, hash) => current ^ hash);
        }


        public static void MakeGameConfig()
        {
            var gameConfig = LoadAsset<GameConfig>("Assets/Import/Data/GameConfig.asset");

            //此处是为了让新增的prefab认出来
            AssetDatabase.StopAssetEditing();
            AssetDatabase.StartAssetEditing();

            // gameConfig.skillPrefabArray = Skill.Select(x => LoadPrefab<Skills.Skill>(x.id.ToString())).ToArray();
            //
            // gameConfig.gameEventArray = GameEvent;
            // foreach (var ge in gameConfig.gameEventArray)
            // {
            //     ge.Initialize();
            // }
            //

            // 标记GameConfig ScriptableObject为脏数据，确保持久化
            EditorUtility.SetDirty(gameConfig);
        }

#endif
    }
}