using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using UnityEngine;
using Utils;

namespace DataAbyss.Data
{
    public static class SaveData
    {
        public static void Save()
        {
            var savedGame = Game.Instance.OnSave();
            Save(savedGame);
        }

        public static void Save(SavedGame savedGame)
        {
            var savedataStr = JsonSerializer.Serialize(savedGame, new JsonSerializerOptions
            {
                IncludeFields = true, //包含字段
                WriteIndented = true, //包含换行格式
                // Converters = { new Vector2IntConverter(), new JsonStringEnumConverter() }, //vector2Int，枚举转字面量
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All), //不转义
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault, //忽略默认值
            });
            //temp 暂时直接把存档写在Assets文件夹下，方便查看
            File.WriteAllText(Path.Combine(Application.dataPath, "SavedData.json"), savedataStr);
            Debug.Log("存档成功");
        }

        //开局选人之后快速创建一个存档
        public static void QuickCreate()
        {
            var savedGame = new SavedGame
            {
            };
            Save(savedGame);
        }

        public static void Load()
        {
            string filePath = Path.Combine(Application.dataPath, "SavedData.json");
            if (!File.Exists(filePath))
            {
                // 创建文件并写入空的 JSON 对象
                File.WriteAllText(filePath, "{}");
            }

            var savedataStr = File.ReadAllText(filePath);
            var savedGame = JsonSerializer.Deserialize<SavedGame>(savedataStr, new JsonSerializerOptions
            {
                IncludeFields = true,
                WriteIndented = true,
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
                Converters = { new JsonStringEnumConverter() },
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault
            });
            Game.Instance.OnLoad(savedGame);
        }
    }
}