using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    [Serializable]
    public sealed class SpawnGroup
    {
        public string enemy = "Grunt";
        public int count = 1;
    }

    [Serializable]
    public sealed class WaveDefinition
    {
        public string displayName = "新波次";
        public float startTime;
        public float spawnInterval = 2;
        public int spawnCount = 3;
        public string[] enemyPool = { "Grunt", "Runner" };
        public SpawnGroup[] entrySpawns = Array.Empty<SpawnGroup>();
    }

    [Serializable]
    public sealed class WaveCatalog
    {
        public int version = 1;
        public float runDuration = 180;
        public int enemyLimit = 180;
        public float firstSpawnDelay = 5;
        public float spawnDistanceMin = 12;
        public float spawnDistanceMax = 19;
        public SpawnGroup[] initialSpawns = { new() { enemy = "Grunt", count = 12 } };
        public WaveDefinition[] waves;

        /// <summary> 波次按数组顺序编号, 最后一波持续到对局结束. </summary>
        public int IndexAt(float elapsed)
        {
            var index = 0;
            while (index + 1 < waves.Length && elapsed >= waves[index + 1].startTime) index++;
            return index;
        }

        public void Rebuild()
        {
            if (version != 1 || waves == null || waves.Length == 0)
                throw new ArgumentException("波次配置版本必须为 1, 且至少包含一波。");
            Configuration.ValidateNumber(runDuration, 0.1f, 86400, "对局时长");
            Configuration.ValidateNumber(enemyLimit, 1, 2000, "敌人上限");
            Configuration.ValidateNumber(firstSpawnDelay, 0, 86400, "首次自动生成延迟");
            Configuration.ValidateNumber(spawnDistanceMin, 0, Arena.ArenaRadius * 2, "最小生成距离");
            Configuration.ValidateNumber(spawnDistanceMax, spawnDistanceMin, Arena.ArenaRadius * 2, "最大生成距离");
            ValidateSpawns(initialSpawns);
            var previousTime = -1f;
            foreach (var wave in waves)
            {
                if (wave == null || string.IsNullOrWhiteSpace(wave.displayName)) throw new ArgumentException("波次缺少名称。");
                Configuration.ValidateNumber(wave.startTime, 0, runDuration, "波次开始时间");
                if (wave.startTime <= previousTime) throw new ArgumentException("波次开始时间必须严格递增。");
                Configuration.ValidateNumber(wave.spawnInterval, 0.05f, 3600, "生成间隔");
                Configuration.ValidateNumber(wave.spawnCount, 0, 2000, "每批生成数量");
                if (wave.enemyPool == null || wave.enemyPool.Length == 0) throw new ArgumentException(wave.displayName + " 的敌人池不能为空。");
                var kinds = new HashSet<string>();
                foreach (var enemy in wave.enemyPool)
                {
                    Configuration.ValidateEnemyId(enemy);
                    if (!kinds.Add(enemy)) throw new ArgumentException(wave.displayName + " 的敌人池包含重复项: " + enemy);
                }
                ValidateSpawns(wave.entrySpawns);
                previousTime = wave.startTime;
            }
            if (waves[0].startTime != 0) throw new ArgumentException("第一波必须从 0 秒开始。");
        }

        private static void ValidateSpawns(SpawnGroup[] groups)
        {
            foreach (var group in groups ?? Array.Empty<SpawnGroup>())
            {
                if (group == null) throw new ArgumentException("生成组不能为空。");
                Configuration.ValidateEnemyId(group.enemy);
                Configuration.ValidateNumber(group.count, 0, 2000, "生成组数量");
            }
        }

        public void ValidateEnemies(EnemyCatalog catalog)
        {
            foreach (var group in initialSpawns ?? Array.Empty<SpawnGroup>()) catalog.Get(group.enemy);
            foreach (var wave in waves)
            {
                foreach (var id in wave.enemyPool) catalog.Get(id);
                foreach (var group in wave.entrySpawns ?? Array.Empty<SpawnGroup>()) catalog.Get(group.enemy);
            }
        }
    }

    public static class Waves
    {
        public const string ASSET_PATH = Configuration.ASSET_DIRECTORY + "/Waves.json";

        public static WaveCatalog Parse(string json)
        {
            var catalog = JsonConvert.DeserializeObject<WaveCatalog>(json);
            if (catalog == null) throw new ArgumentException("波次 JSON 不能为空。");
            catalog.Rebuild();
            return catalog;
        }
    }
}
