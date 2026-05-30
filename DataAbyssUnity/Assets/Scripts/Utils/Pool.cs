using System;
using System.Collections.Generic;
using FairyGUI;
using UnityEngine;
using UnityEngine.Pool;
using Object = UnityEngine.Object;

namespace Utils
{
    public static class Pool 
    {
        public static Transform container;
        private static readonly Dictionary<MonoBehaviour, MonoBehaviour> _live = new();
        private static readonly Dictionary<MonoBehaviour, ObjectPool<MonoBehaviour>> _pool = new();

        public static T Get<T>(T prefab, Vector3 position = default, Quaternion rotation = default, Transform parent = null) where T : MonoBehaviour
        {
            if (!_pool.TryGetValue(prefab, out var pool))
            {
                _pool.Add(prefab,
                    pool = new ObjectPool<MonoBehaviour>(createFunc: () => Object.Instantiate(prefab),
                        actionOnRelease: obj =>
                        {
                            obj.gameObject.SetActive(false);
                            obj.transform.SetParent(container);
                            _live.Remove(obj);
                        },
                        actionOnDestroy: Object.Destroy));
            }

            var result = (T)pool.Get();
            result.transform.SetParent(parent, false);
            result.transform.SetPositionAndRotation(position, rotation);
            result.gameObject.SetActive(true);
            result.enabled = true;
            _live[result] = prefab;

            return result;
        }

        public static void Release(MonoBehaviour obj)
        {
            _pool[_live[obj]].Release(obj);
        }

        public static IEnumerable<MonoBehaviour> Instances()
        {
            return _live.Keys;
        }

        public static void ClearAll()
        {
            _live.Clear();

            foreach (var pool in _pool.Values)
            {
                pool.Clear();
            }
        }
    }
}