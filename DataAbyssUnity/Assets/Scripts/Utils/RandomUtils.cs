using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using UnityEngine;
// using Zor.RandomGenerators.DiscreteDistributions;
using Random = System.Random;

namespace Utils
{
    public static class RandomUtils
    {
        public static Random Random = new();

        // ReSharper disable once InconsistentNaming
        public static float value => (float)Random.NextDouble();

        // ReSharper disable once InconsistentNaming
        public static Vector2 insideUnitCircle => onUnitCircle * Mathf.Sqrt(value);

        // ReSharper disable once InconsistentNaming
        // ReSharper disable once MemberCanBePrivate.Global
        public static Vector2 onUnitCircle
        {
            get
            {
                var theta = value * 2 * Mathf.PI;
                return new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));
            }
        }

        // ReSharper disable once InconsistentNaming
        public static Vector3 insideUnitSphere => onUnitSphere * Mathf.Sqrt(value);

        // ReSharper disable once InconsistentNaming
        // ReSharper disable once MemberCanBePrivate.Global
        public static Vector3 onUnitSphere
        {
            get
            {
                var theta = value * 2 * Mathf.PI;
                var phi = value * 2 * Mathf.PI;

                return new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Sin(phi) * Mathf.Sin(theta),
                    Mathf.Cos(phi));
            }
        }

        public static float Range(float minInclusive, float maxInclusive)
        {
            return minInclusive + (maxInclusive - minInclusive) * value;
        }

        public static int Range(int minInclusive, int maxExclusive)
        {
            return minInclusive + Mathf.FloorToInt((maxExclusive - minInclusive) * value);
        }

        // Linq
        // 数组中随机取样
        [CanBeNull]
        public static TSource Sample<TSource>(this TSource[] source)
        {
            return source.Length == 0 ? default : source[Mathf.FloorToInt(value * source.Length)];
        }

        // IEnumerable中随机取样
        public static TSource Sample<TSource>(this IEnumerable<TSource> source)
        {
            return Sample(source.ToArray());
        }

        // IEnumerable中随机取样多个
        public static IEnumerable<TSource> SampleSubset<TSource>(this IEnumerable<TSource> source, int subsetSize)
        {
            var s = source.ToList();
            while (s.Count > 0 && subsetSize > 0)
            {
                var i = Range(0, s.Count);
                yield return s[i];
                s.RemoveAt(i);
                subsetSize--;
            }
        }

        // // 按照权重生成随机数
        // public static int Weighted(uint[] weights)
        // {
        //     return WeightedDistribution.Generate(() => value, weights);
        // }
        public static T WeightedRandom<T>(Dictionary<T, int> dict)
        {
            var sum = dict.Values.Sum();
            var r = sum * RandomUtils.value;
            foreach (var (k, v) in dict)
            {
                r -= v;
                if (r < 0)
                    return k;
            }

            return dict.Keys.First();
        }

        public static object WeightedRandom<T1, T2>(Dictionary<T1, int> dict1, Dictionary<T2, int> dict2)
        {
            var combinedDict = new Dictionary<object, int>();
            foreach (var (key, weight) in dict1)
            {
                combinedDict[key] = weight;
            }

            foreach (var (key, weight) in dict2)
            {
                combinedDict[key] = weight;
            }

            var selectedKey = RandomUtils.WeightedRandom(combinedDict);

            return selectedKey switch
            {
                // 根据选中的key类型进行相应处理
                T1 key1 => key1,
                T2 key2 => key2,
                _ => throw new Exception("随机错误")
            };
        }
    }
}