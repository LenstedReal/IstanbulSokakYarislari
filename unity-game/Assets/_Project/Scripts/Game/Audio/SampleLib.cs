// LR / Istanbul Sokak Yarislari - Kayitli ses ornekleri icin Resources yukleyici.
// Tum yollar Resources kokune gore, uzantisiz verilir (orn. "Audio/Sfx/click").
// Dosya yoksa null doner; cagiran taraf prosedurel sentez sesine geri duser.
using System.Collections.Generic;
using UnityEngine;

namespace LR.Game
{
    public static class SampleLib
    {
        public const string Root = "Audio/";
        public const string SfxDir = "Audio/Sfx/";
        public const string EngineDir = "Audio/Engine/";
        public const int MaxVariants = 8;

        static readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
        static readonly AudioClip[] _none = new AudioClip[0];

        /// <summary>Tek klip yukler (onbellekli). Yoksa null.</summary>
        public static AudioClip Load(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            AudioClip c;
            if (_cache.TryGetValue(path, out c))
            {
                // hic bulunamamis dosya: tekrar arama
                if (ReferenceEquals(c, null)) return null;
                // bellekten bosaltilmissa yeniden yukle
                if (c != null) return c;
            }
            c = Resources.Load<AudioClip>(path);
            _cache[path] = c;
            return c;
        }

        /// <summary>"isim", "isim_2", "isim_3"... sirali varyantlari yukler (ilk eksik numarada durur).</summary>
        public static AudioClip[] Variants(string basePath)
        {
            var list = new List<AudioClip>();
            var first = Load(basePath);
            if (first != null) list.Add(first);
            for (int i = 2; i <= MaxVariants; i++)
            {
                var c = Load(basePath + "_" + i);
                if (c == null) break;
                list.Add(c);
            }
            return list.Count == 0 ? _none : list.ToArray();
        }

        /// <summary>"onek1", "onek2"... numarali klipleri yukler (orn. "backfire_" -> backfire_1..).</summary>
        public static AudioClip[] Numbered(string prefix)
        {
            var list = new List<AudioClip>();
            for (int i = 1; i <= MaxVariants; i++)
            {
                var c = Load(prefix + i);
                if (c == null) { if (i > 1) break; continue; }
                list.Add(c);
            }
            return list.Count == 0 ? _none : list.ToArray();
        }

        /// <summary>Rastgele bir varyant secer; mumkunse bir oncekini tekrarlamaz. Yalnizca ana is parcacigi.</summary>
        public static AudioClip Pick(AudioClip[] arr, ref int last)
        {
            if (arr == null || arr.Length == 0) return null;
            if (arr.Length == 1) { last = 0; return arr[0]; }
            int i = UnityEngine.Random.Range(0, arr.Length);
            if (i == last) i = (i + 1 + UnityEngine.Random.Range(0, arr.Length - 1)) % arr.Length;
            last = i;
            return arr[i];
        }
    }
}
