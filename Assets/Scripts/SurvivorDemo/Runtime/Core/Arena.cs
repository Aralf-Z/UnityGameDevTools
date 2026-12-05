using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    /// <summary> 纯代码、集中更新的俯视角生存试验场。无预制体或场景烘焙依赖。 </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "Sanmon.SurvivorDemo", null, "SurvivorArena")]
    public sealed partial class Arena : MonoBehaviour
    {
        public static Arena Instance { get; private set; }
        public const float ArenaRadius = 44;
        public int EnemyLimit => _waves.enemyLimit;
        public Stats Stats { get; private set; } = new();
        public bool IsPaused { get; private set; }
        public bool HasEnded { get; private set; }
        public bool HasWon { get; private set; }
        public int PendingModifications { get; private set; }
        public int PendingSkills { get; private set; }
        public bool IsChoosingReward => HasPendingReward && _rewardWindowOpen;
        public bool IsChoosingSkill => IsChoosingReward && _rewardChoices[0].kind == RewardKind.Skill;
        public SkillCatalog SkillCatalog => _skills;
        public WaveCatalog WaveCatalog => _waves;
        public EnemyCatalog EnemyCatalog => _enemyCatalog;
        public LevelCatalog LevelCatalog => _levels;
        public EnemySkillCatalog EnemySkillCatalog => _enemySkills;
        public bool AutoSpawn { get; set; } = true;
        public bool AutoAttack { get; set; } = true;
        public int EnemyCount => _enemies.Count;
        public int ProjectileCount => _projectiles.Count;
        public int GemCount => _gems.Count;
        public Vector3 PlayerPosition => _player != null ? _player.position : Vector3.zero;
        public CancellationToken Lifetime => _lifetime.Token;
        public float GameSpeed { get => _gameSpeed; set { _gameSpeed = FiniteClamp(value, 0.25f, 3); ApplyTimeScale(); } }
        public float SfxVolume { get => _audio != null ? _audio.volume : 0; set { if (_audio != null) _audio.volume = FiniteClamp(value, 0, 1); } }

        private readonly List<Enemy> _enemies = new();
        private readonly Dictionary<string, Stack<Enemy>> _enemyPool = new(StringComparer.Ordinal);
        private readonly List<Projectile> _projectiles = new();
        private readonly Stack<Projectile> _projectilePool = new();
        private readonly List<Gem> _gems = new();
        private readonly Stack<Gem> _gemPool = new();
        private readonly List<FrostZone> _frostZones = new();
        private readonly int[] _skillLevels = new int[Skills.SKILL_COUNT];
        private readonly int[] _skillModifications = new int[Skills.SKILL_COUNT];
        private readonly float[] _readyAt = new float[Skills.SKILL_COUNT];
        private readonly CancellationTokenSource _lifetime = new();
        private System.Random _random;
        private SkillCatalog _skills;
        private WaveCatalog _waves;
        private EnemyCatalog _enemyCatalog;
        private LevelCatalog _levels;
        private EnemySkillCatalog _enemySkills;
        private bool _initialized;
        private bool CanSimulate => _initialized && !IsInMainMenu && !IsPaused && !IsCodexOpen && !IsLeaderboardOpen && !IsChoosingReward && !HasEnded;
        private float _originalTimeScale;
        private float _gameSpeed = 1;
        private float _nextSpawn;
        private bool _hasAutoSpawned;
        private float _boltFollowUpAt = -1;
        private bool _boltFollowUpBurst;
        private Vector3 _boltFollowUpDirection;
        private int _boltVolleysRemaining;
        private float _invulnerableUntil;
        private float _dashUntil;
        private float _dashReadyAt;
        private float _moveOverrideRemaining;
        private Vector2 _moveOverride;
        private Vector3 _facing = Vector3.forward;
        private Vector3 _dashDirection;
        private Transform _world;
        private Transform _player;
        private Transform _playerBody;
        private Transform[] _orbiters = Array.Empty<Transform>();

        public void Initialize(Font font = null, Configuration configuration = null)
        {
            if (_initialized) return;
            if (Instance != null && Instance != this) throw new InvalidOperationException("Only one Arena can run at a time.");
            SetConfiguration(configuration ?? Configuration.Load());
            _initialized = true;
            Instance = this;
            _originalTimeScale = Time.timeScale;
            _leaderboard = new LeaderboardStore(System.IO.Path.Combine(Application.persistentDataPath, "survivor_leaderboard.json"));
            BuildWorld();
            LogInfo("[资源] 场景资源加载成功");
            BuildHud(font);
            LogInfo("[资源] 界面加载成功");
            ResetRun(42);
            ReturnToMainMenu();
            LogInfo("[系统] 游戏启动成功");
        }

        public void RestartRun(int seed = 42)
        {
            if (!_initialized) throw new InvalidOperationException("Arena has not been initialized.");
            if (_hasStartedRun && !HasEnded) LogInfo("[系统] 重新开始游戏");
            if (!Configuration.UsesWebRequest) SetConfiguration(Configuration.Load());
            RecordCurrentRun();
            IsInMainMenu = false;
            _isCharacterSelectionOpen = false;
            _hasStartedRun = true;
            _isSettingsOpen = false;
            _codex?.Hide();
            _leaderboardScreen?.Hide();
            ResetRun(seed);
            LogRunState($"[战斗] 开始游戏，种子{seed}");
            LogWaveStarted();
        }

        private void ResetRun(int seed)
        {
            _audio.Stop();
            _audio.UnPause();
            ClearEnemies(false);
            foreach (var projectile in _projectiles) { ReleaseProjectileVisuals(projectile); projectile.root.gameObject.SetActive(false); _projectilePool.Push(projectile); }
            _projectiles.Clear();
            foreach (var gem in _gems) { gem.root.gameObject.SetActive(false); _gemPool.Push(gem); }
            _gems.Clear();
            ClearEffects();
            ClearCombatText();
            _damageZones.Clear();
            ClearEnemyProjectiles();
            ResetCharacter();
            var initialHealth = _levels.MaxHealthAtLevel(1);
            Stats = new Stats
            {
                Health = initialHealth,
                MaxHealth = initialHealth,
                HealthRegenerationPerSecond = _levels.HealthRegenerationAtLevel(1) * RegenerationMultiplier,
                BaseDamage = _levels.BaseDamageAtLevel(1)
            };
            _runRecorded = false;
            _random = new System.Random(seed);
            _player.position = Vector3.zero;
            _facing = Vector3.forward;
            IsPaused = HasEnded = HasWon = false;
            AutoSpawn = AutoAttack = true;
            _gameSpeed = 1;
            _nextSpawn = _waves.firstSpawnDelay;
            _hasAutoSpawned = false;
            _boltFollowUpAt = -1;
            _boltVolleysRemaining = 0;
            ClearMissileLaunches();
            _invulnerableUntil = _dashUntil = _dashReadyAt = 0;
            _moveOverrideRemaining = 0;
            ResetProgression();
            ConfigureOrbiters();
            ApplyTimeScale();
            SpawnGroups(_waves.initialSpawns);
            SpawnGroups(_waves.waves[0].entrySpawns);
            Toast("无限生存开始");
            RefreshHud(true);
        }

        private void Update()
        {
            if (!_initialized) return;
            if (Input.GetKeyDown(KeyCode.Escape)) HandleMenuEscape();
            UpdateRewardPresentation();
            _codex?.Tick(Time.unscaledDeltaTime);
            TickCharacterSelection(Time.unscaledDeltaTime);
            var movement = Vector2.zero;
            if (!IsInMainMenu && !IsPaused && !IsCodexOpen && !IsLeaderboardOpen && !IsChoosingReward && !HasEnded)
            {
                movement = CameraRelativeMovement(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")));
                if (Input.GetKeyDown(KeyCode.Space)) Dash();
            }

            TickSimulation(Mathf.Min(Time.deltaTime, 0.1f), movement);
            RefreshHud(false);
        }

        private void FixedUpdate()
        {
            if (!CanSimulate) return;

            TickProjectiles(Time.fixedDeltaTime, true);
        }

        public void TickSimulation(float deltaTime, Vector2 movement)
        {
            if (!CanSimulate || deltaTime <= 0) return;
            deltaTime = FiniteClamp(deltaTime, 0, 0.1f);
            if (!IsFinite(movement.x) || !IsFinite(movement.y)) throw new ArgumentException("Movement must be finite.");
            Stats.Elapsed += deltaTime;
            if (Stats.Health > 0 && Stats.Health < Stats.MaxHealth && IsFinite(Stats.HealthRegenerationPerSecond) && Stats.HealthRegenerationPerSecond > 0)
                Stats.Health = Mathf.Min(Stats.MaxHealth, Stats.Health + Stats.HealthRegenerationPerSecond * deltaTime);
            if (_moveOverrideRemaining > 0) { movement = _moveOverride; _moveOverrideRemaining -= deltaTime; }
            var direction = new Vector3(movement.x, 0, movement.y);
            direction = Vector3.ClampMagnitude(direction, 1);
            if (direction.sqrMagnitude > 0.001f) _facing = direction.normalized;
            var dashing = Stats.Elapsed < _dashUntil;
            var dashMultiplier = Parameters(SkillKind.Dash).dashSpeedMultiplier;
            _player.position = Constrain(PlayerPosition + (dashing ? _dashDirection * dashMultiplier : direction) * (Stats.MoveSpeed * deltaTime), 0.5f);
            _playerBody.localRotation = Quaternion.Slerp(_playerBody.localRotation, Quaternion.LookRotation(_facing), 1 - Mathf.Exp(-16 * deltaTime));
            _playerBody.localPosition = Vector3.up * (0.035f + Mathf.Sin(Stats.Elapsed * (direction.sqrMagnitude > 0 ? 14 : 3)) * 0.025f);
            _playerBody.localScale = new Vector3(dashing ? 1.08f : 1, dashing ? 1.76f : 2, 1);
            TickCharacter();

            var waveIndex = _waves.IndexAt(Stats.Elapsed);
            var wave = _waves.WaveAt(Stats.Elapsed);
            if (wave != Stats.Wave)
            {
                // 波次按时间切换, 结束时场上可能仍有敌人存活.
                LogRunState($"[战斗] 第{Stats.Wave}波计时结束，剩余敌人{EnemyCount}");
                var previousInterval = _waves.SpawnIntervalForWave(Stats.Wave);
                Stats.Wave = wave;
                _nextSpawn = RescaleDeadline(_nextSpawn, previousInterval, _waves.SpawnIntervalAt(Stats.Elapsed));
                if (AutoSpawn)
                {
                    SpawnGroups(_waves.waves[waveIndex].entrySpawns);
                    if (_waves.IsLargeWave(wave)) SpawnGroups(_waves.largeWaveEntrySpawns);
                }
                Toast("第 " + wave + " 波 · " + (_waves.IsLargeWave(wave) ? "大波来袭" : "小波") + " / " + _waves.waves[waveIndex].displayName);
                LogWaveStarted();
            }

            if (AutoSpawn && Stats.Elapsed >= _nextSpawn)
            {
                var definition = _waves.waves[waveIndex];
                _hasAutoSpawned = true;
                _nextSpawn = Stats.Elapsed + _waves.SpawnIntervalAt(Stats.Elapsed);
                var id = definition.enemyPool[_random.Next(definition.enemyPool.Length)];
                Spawn(id, _waves.SpawnCountAt(Stats.Elapsed));
            }

            TickBoltFollowUp();
            TickMissileLaunches();
            if (AutoAttack)
            {
                for (var i = 0; i < Skills.COMBAT_SKILL_COUNT; i++)
                    if ((SkillKind)i != SkillKind.Orbit) TryAutoCast((SkillKind)i, AutoCastRange((SkillKind)i));
            }
            TickFrostZones();
            TickDamageZones();
            TickBleeding();
            TickEnemies(deltaTime);
            if (HasEnded) return;
            TickEnemyProjectiles(deltaTime);
            if (HasEnded) return;
            TickProjectiles(deltaTime);
            TickGems(deltaTime);
            if (IsChoosingReward) return;
            TickOrbiters();
            TickEffects(deltaTime);
        }

        public void SetPaused(bool paused)
        {
            if (HasEnded || IsInMainMenu) return;
            if (!paused) { _codex?.Hide(); _leaderboardScreen?.Hide(); }
            var changed = IsPaused != paused;
            IsPaused = paused;
            ApplyTimeScale();
            RefreshHud(true);
            if (changed)
            {
                var message = paused
                    ? "[系统] 游戏已暂停"
                    : "[系统] 游戏已继续";
                LogInfo(message);
            }
        }

        public void EndRun(bool won)
        {
            if (HasEnded) return;
            HasEnded = true;
            PendingModifications = 0;
            PendingSkills = 0;
            ClearPendingDodgeRewards();
            _pendingRewards.Clear();
            _rewardChoices.Clear();
            HasWon = won;
            IsPaused = false;
            _audio.UnPause();
            ApplyTimeScale();
            RecordCurrentRun();
            PlayTone(won ? 2 : 1);
            var result = won
                ? "胜利"
                : "玩家阵亡";
            LogRunState($"[结算] 对局结束：{result}，生存{LeaderboardScreen.FormatDuration(Stats.Elapsed)}");
            RefreshHud(true);
        }

        private void ApplyTimeScale()
        {
            if (!_initialized) return;
            Time.timeScale = IsInMainMenu || IsPaused || IsCodexOpen || IsLeaderboardOpen || IsChoosingReward || HasEnded ? 0 : _gameSpeed;
            if (_audio == null) return;
            if (IsInMainMenu || IsPaused || IsCodexOpen || IsLeaderboardOpen || IsChoosingReward) _audio.Pause(); else _audio.UnPause();
        }
        public static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        public static float FiniteClamp(float value, float min, float max) => IsFinite(value) ? Mathf.Clamp(value, min, max) : throw new ArgumentOutOfRangeException(nameof(value), "Value must be finite.");

        private void OnDestroy()
        {
            if (!_initialized) return;
            _lifetime.Cancel();
            _lifetime.Dispose();
            _codex?.Dispose();
            _leaderboardScreen?.Dispose();
            foreach (var preview in _characterPreviews) preview?.Dispose();
            ReleaseHud();
            ReleaseWorld();
            if (Instance == this) { Instance = null; Time.timeScale = _originalTimeScale; }
        }

    }
}
