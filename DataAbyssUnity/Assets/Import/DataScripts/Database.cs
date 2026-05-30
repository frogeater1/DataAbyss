#if UNITY_EDITOR
namespace DataAbyss.Data
{
    public static partial class Database
    {
        public static Config[] Config;

        public static void LoadAll()
        {
            Config = Load<Config[]>("Config");
        }

        public static partial T Load<T>(string name);
    }
}
#endif
