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
        public int startWave = 1;
        public float spawnInterval = 2;
        public int spawnCount = 3;
        public string[] enemyPool = { "Grunt", "Runner" };
        public SpawnGroup[] entrySpawns = Array.Empty<SpawnGroup>();
    }

    [Serializable]
    public sealed class WavePhase
    {
        public int startWave = 1;
        public int smallWaves = 2;
        public int largeWaves = 1;
    }

    [Serializable]
    public sealed class WaveCatalog
    {
        public int version = 2;
        public float waveDuration = 20;
        public WavePhase[] phases = { new() { startWave = 1, smallWaves = 2 }, new() { startWave = 10, smallWaves = 1 }, new() { startWave = 16, smallWaves = 0 } };
        public float largeWaveCountMultiplier = 2;
        public float largeWaveIntervalMultiplier = 0.7f;
        public SpawnGroup[] largeWaveEntrySpawns = Array.Empty<SpawnGroup>();
        public int enemyLimit = 180;
        public float firstSpawnDelay = 5;
        public float spawnDistanceMin = 12;
        public float spawnDistanceMax = 19;
        public SpawnGroup[] initialSpawns = { new() { enemy = "Grunt", count = 12 } };
        public WaveDefinition[] waves;

        /// <summary> 每波按固定游戏时间推进, 最后一个难度配置持续用于后续所有波次. </summary>
        public int WaveAt(float elapsed) => (int)Math.Min(int.MaxValue, Math.Floor(Math.Max(0d, elapsed) / waveDuration) + 1d);

        public int IndexAt(float elapsed)
            => IndexForWave(WaveAt(elapsed));

        private int IndexForWave(int wave)
        {
            var index = 0;
            while (index + 1 < waves.Length && wave >= waves[index + 1].startWave) index++;
            return index;
        }

        public bool IsLargeWave(int wave)
        {
            var phase = phases[0];
            for (var i = 1; i < phases.Length && phases[i].startWave <= wave; i++) phase = phases[i];
            return (Math.Max(1, wave) - phase.startWave) % (phase.smallWaves + phase.largeWaves) >= phase.smallWaves;
        }

        public float SpawnIntervalAt(float elapsed) => SpawnIntervalForWave(WaveAt(elapsed));

        public float SpawnIntervalForWave(int wave) => Mathf.Max(0.05f, waves[IndexForWave(wave)].spawnInterval * (IsLargeWave(wave) ? largeWaveIntervalMultiplier : 1));

        public int SpawnCountAt(float elapsed) => Mathf.Clamp(Mathf.CeilToInt(waves[IndexAt(elapsed)].spawnCount * (IsLargeWave(WaveAt(elapsed)) ? largeWaveCountMultiplier : 1)), 0, 2000);

        public void Rebuild()
        {
            if (version != 2 || waves == null || waves.Length == 0)
                throw new ArgumentException("波次配置版本必须为 2, 且至少包含一个难度配置。");
            Configuration.ValidateNumber(waveDuration, 1, 3600, "每波时长");
            Configuration.ValidateNumber(largeWaveCountMultiplier, 1, 20, "大波数量倍率");
            Configuration.ValidateNumber(largeWaveIntervalMultiplier, 0.05f, 1, "大波间隔倍率");
            if (phases == null || phases.Length == 0 || phases[0] == null || phases[0].startWave != 1)
                throw new ArgumentException("波次节奏必须从第 1 波开始。");
            var previousWave = 0;
            foreach (var phase in phases)
            {
                if (phase == null || phase.startWave <= previousWave) throw new ArgumentException("节奏阶段的起始波次必须严格递增。");
                Configuration.ValidateNumber(phase.startWave, 1, 1000000, "阶段起始波次");
                Configuration.ValidateNumber(phase.smallWaves, 0, 1000, "连续小波数量");
                Configuration.ValidateNumber(phase.largeWaves, 1, 1000, "连续大波数量");
                previousWave = phase.startWave;
            }
            Configuration.ValidateNumber(enemyLimit, 1, 2000, "敌人上限");
            Configuration.ValidateNumber(firstSpawnDelay, 0, 86400, "首次自动生成延迟");
            Configuration.ValidateNumber(spawnDistanceMin, 0, Arena.ArenaRadius * 2, "最小生成距离");
            Configuration.ValidateNumber(spawnDistanceMax, spawnDistanceMin, Arena.ArenaRadius * 2, "最大生成距离");
            ValidateSpawns(initialSpawns);
            ValidateSpawns(largeWaveEntrySpawns);
            previousWave = 0;
            foreach (var wave in waves)
            {
                if (wave == null || string.IsNullOrWhiteSpace(wave.displayName)) throw new ArgumentException("波次缺少名称。");
                Configuration.ValidateNumber(wave.startWave, 1, 1000000, "难度起始波次");
                if (wave.startWave <= previousWave) throw new ArgumentException("难度起始波次必须严格递增。");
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
                previousWave = wave.startWave;
            }
            if (waves[0].startWave != 1) throw new ArgumentException("第一个难度配置必须从第 1 波开始。");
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
            foreach (var group in largeWaveEntrySpawns ?? Array.Empty<SpawnGroup>()) catalog.Get(group.enemy);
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
