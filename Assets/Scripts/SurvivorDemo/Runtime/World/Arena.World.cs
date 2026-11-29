using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private const float ENEMY_HEALTH_BAR_WIDTH = 0.85f;

        private readonly List<Material> _materials = new();
        private readonly Dictionary<Color, Material> _materialCache = new();
        private readonly Dictionary<string, Sprite> _presetIcons = new();
        private readonly List<Vector3> _obstacles = new();
        private MaterialPropertyBlock _flash;
        private Material _surfacePrototype;
        private Material _effectMaterial;
        private readonly List<RingEffect> _effects = new();
        private readonly Stack<RingEffect> _effectPool = new();
        private readonly List<ParticleEffect> _particleEffects = new();
        private readonly Stack<ParticleEffect> _particlePool = new();
        private readonly List<AudioClip> _tones = new();
        private Camera _camera;
        private bool _ownsCamera;
        private Vector3 _cameraVelocity;
        private Vector3 _cameraFocus;
        private Vector3 _cameraOffset;
        private float _shake;
        private AudioSource _audio;
        private AudioListener _addedListener;
        private float _lastSoundAt = -1;
        private CameraState _cameraState;
        private AmbientMode _oldAmbientMode;
        private Color _oldAmbient;
        private Light _keyLight;
        private Color _oldLightColor;
        private float _oldLightIntensity;
        private Quaternion _oldLightRotation;

        private void BuildWorld()
        {
            _flash = new MaterialPropertyBlock();
            _surfacePrototype = Resources.Load<Material>("SurvivorDemo/Surface");
            if (_surfacePrototype == null) throw new System.InvalidOperationException("Missing SurvivorDemo/Surface material resource.");
            _world = new GameObject("Survivor Runtime World").transform;
            _world.SetParent(transform, false);
            Shape("Surround", PrimitiveType.Cube, _world, new Vector3(0, -0.35f, 0), new Vector3(130, 0.3f, 130), Palette.Shadow);
            Shape("Arena Floor", PrimitiveType.Cube, _world, new Vector3(0, -0.1f, 0), new Vector3(58, 0.2f, 58), Palette.Floor);
            for (var coordinate = -24; coordinate <= 24; coordinate += 4)
            {
                Shape("Grid X", PrimitiveType.Cube, _world, new Vector3(coordinate, 0.006f, 0), new Vector3(0.035f, 0.012f, 56), Palette.Grid);
                Shape("Grid Z", PrimitiveType.Cube, _world, new Vector3(0, 0.006f, coordinate), new Vector3(56, 0.012f, 0.035f), Palette.Grid);
            }
            for (var axis = -1; axis <= 1; axis += 2)
            {
                Shape("Arena Edge", PrimitiveType.Cube, _world, new Vector3(axis * 28, 0.35f, 0), new Vector3(0.5f, 0.7f, 56), Palette.Stone);
                Shape("Arena Edge", PrimitiveType.Cube, _world, new Vector3(0, 0.35f, axis * 28), new Vector3(56, 0.7f, 0.5f), Palette.Stone);
            }
            foreach (var point in new[] { new Vector3(-9, 0, -8), new Vector3(10, 0, -8), new Vector3(-10, 0, 10), new Vector3(10, 0, 10) })
            {
                _obstacles.Add(point);
                Shape("Obstacle", PrimitiveType.Cylinder, _world, point + Vector3.up * 0.7f, new Vector3(2, 0.7f, 2), Palette.Stone);
            }
            _player = new GameObject("Player Capsule").transform;
            _player.SetParent(_world, false);
            _playerBody = Shape("Player", PrimitiveType.Capsule, _player, Vector3.up * 1.05f, new Vector3(0.85f, 1, 0.85f), Palette.Player).transform;
            Shape("Player Marker", PrimitiveType.Cylinder, _player, Vector3.up * 0.035f, new Vector3(1.25f, 0.025f, 1.25f), Palette.Shadow);
            ConfigureOrbiters();

            _camera = Camera.main;
            _ownsCamera = _camera == null;
            if (_ownsCamera)
            {
                var cameraObject = new GameObject("Survivor Camera") { tag = "MainCamera" };
                cameraObject.transform.SetParent(_world, false);
                _camera = cameraObject.AddComponent<Camera>();
            }
            _cameraState = new CameraState(_camera);
            _cameraFocus = PlayerPosition + Vector3.up * 0.75f;
            _cameraOffset = _camera.transform.position - _cameraFocus;
            ApplyCameraPosition(Vector3.zero);
            if (FindObjectOfType<AudioListener>() == null) _addedListener = _camera.gameObject.AddComponent<AudioListener>();

            foreach (var light in FindObjectsOfType<Light>()) if (light.type == LightType.Directional) { _keyLight = light; break; }
            if (_keyLight == null)
            {
                var lightObject = new GameObject("Survivor Key Light");
                lightObject.transform.SetParent(_world, false);
                _keyLight = lightObject.AddComponent<Light>();
                _keyLight.type = LightType.Directional;
            }
            _oldLightColor = _keyLight.color;
            _oldLightIntensity = _keyLight.intensity;
            _oldLightRotation = _keyLight.transform.rotation;
            _keyLight.color = Palette.Light;
            _keyLight.intensity = 1.15f;
            _keyLight.transform.rotation = Quaternion.Euler(48, -30, 0);
            _oldAmbientMode = RenderSettings.ambientMode;
            _oldAmbient = RenderSettings.ambientLight;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Palette.Stone;
            _audio = _world.gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0;
            _audio.volume = 0.18f;
            for (var i = 0; i < 5; i++) _tones.Add(CreateTone(i));
            BuildMenuBackdrop();
        }

        private Renderer Shape(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            var shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            var collider = shape.GetComponent<Collider>();
            if (collider != null) { collider.enabled = false; Destroy(collider); }
            var renderer = shape.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFor(color);
            return renderer;
        }

        private Material MaterialFor(Color color)
        {
            if (_materialCache.TryGetValue(color, out var material)) return material;
            material = new Material(_surfacePrototype) { name = "Survivor " + ColorUtility.ToHtmlStringRGB(color), color = color };
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.12f);
            _materials.Add(material);
            _materialCache[color] = material;
            return material;
        }

        private Enemy CreateEnemy(string id)
        {
            var root = new GameObject(id).transform;
            root.SetParent(_world, false);
            var healthBar = new GameObject("Health Bar").transform;
            healthBar.SetParent(root, false);
            healthBar.localPosition = Vector3.up * 2.15f;
            healthBar.rotation = _camera.transform.rotation;
            Shape("Health Background", PrimitiveType.Cube, healthBar, Vector3.zero, new Vector3(0.9f, 0.09f, 0.1f), Palette.Shadow);
            var bar = Shape("Health", PrimitiveType.Cube, healthBar, new Vector3(0, 0, -0.06f), new Vector3(ENEMY_HEALTH_BAR_WIDTH, 0.07f, 0.08f), Palette.Player).transform;
            var enemy = new Enemy { root = root, healthBar = healthBar, bar = bar, id = id };
            ApplyEnemyAppearance(enemy, _enemyCatalog.Get(id));
            return enemy;
        }

        private static void RefreshEnemyHealthBar(Enemy enemy)
        {
            var fraction = enemy.maxHealth > 0 ? enemy.health / enemy.maxHealth : 0;
            var width = ENEMY_HEALTH_BAR_WIDTH * Mathf.Clamp01(fraction);
            enemy.bar.localScale = new Vector3(width, 0.07f, 0.08f);
            // Cube 的原点居中, 同步偏移中心以固定屏幕左端, 从右端向左扣除.
            enemy.bar.localPosition = new Vector3((width - ENEMY_HEALTH_BAR_WIDTH) * 0.5f, 0, -0.06f);
        }

        private void ApplyEnemyAppearance(Enemy enemy, EnemyDefinition definition)
        {
            var scale = Vector3.Lerp(definition.scaleMin, definition.scaleMax, enemy.sizeSample);
            if (enemy.body == null || enemy.shape != definition.primitive)
            {
                if (enemy.body != null) Destroy(enemy.body.gameObject);
                enemy.body = Shape("Body", definition.primitive, enemy.root, Vector3.zero, scale, definition.color);
                enemy.shape = definition.primitive;
            }
            var halfHeight = scale.y * 0.5f;
            if (definition.primitive == PrimitiveType.Capsule || definition.primitive == PrimitiveType.Cylinder) halfHeight = scale.y;
            enemy.body.transform.localScale = scale;
            enemy.body.transform.localPosition = Vector3.up * halfHeight;
            enemy.body.sharedMaterial = MaterialFor(definition.color);
            enemy.healthBar.localPosition = Vector3.up * (halfHeight * 2 + 0.35f);
            enemy.root.name = definition.displayName + " (" + definition.id + ")";
            var midpoint = (definition.scaleMin + definition.scaleMax) * 0.5f;
            enemy.radius = definition.radius * Mathf.Max(scale.x, scale.z) / Mathf.Max(midpoint.x, midpoint.z);
        }

        private void ConfigureOrbiters()
        {
            var stats = Parameters(SkillKind.Orbit);
            var previousCount = _orbiters.Length;
            if (previousCount < stats.orbiterCount)
            {
                System.Array.Resize(ref _orbiters, stats.orbiterCount);
                for (var i = previousCount; i < _orbiters.Length; i++)
                    _orbiters[i] = Shape("Orbit Blade", PrimitiveType.Cube, _world, Vector3.zero, new Vector3(0.25f, 0.18f, 0.65f), stats.color).transform;
            }
            for (var i = 0; i < _orbiters.Length; i++)
            {
                _orbiters[i].GetComponent<Renderer>().sharedMaterial = MaterialFor(stats.color);
                _orbiters[i].gameObject.SetActive(AutoAttack && SkillLevel(SkillKind.Orbit) > 0 && i < stats.orbiterCount);
                if (i < stats.orbiterCount)
                {
                    var angle = Stats.Elapsed * stats.orbitSpeed + i * Mathf.PI * 2 / stats.orbiterCount;
                    _orbiters[i].position = PlayerPosition + new Vector3(Mathf.Cos(angle) * stats.radius, stats.orbitHeight, Mathf.Sin(angle) * stats.radius);
                }
            }
        }

        private Projectile CreateProjectile()
        {
            var body = Shape("Bolt", PrimitiveType.Sphere, _world, Vector3.zero, new Vector3(0.22f, 0.22f, 0.55f), Parameters(SkillKind.Bolt).color);
            return new Projectile { root = body.transform, body = body };
        }
        private Gem CreateGem()
        {
            var root = Shape("XP", PrimitiveType.Cube, _world, Vector3.zero, Vector3.one * 0.25f, Palette.Player).transform;
            root.localRotation = Quaternion.Euler(35, 45, 20);
            return new Gem { root = root };
        }

        private Vector3 Constrain(Vector3 position, float radius)
        {
            position.x = Mathf.Clamp(position.x, -ArenaRadius + radius, ArenaRadius - radius);
            position.z = Mathf.Clamp(position.z, -ArenaRadius + radius, ArenaRadius - radius);
            position.y = 0;
            foreach (var obstacle in _obstacles)
            {
                var delta = position - obstacle;
                var distance = radius + 1.05f;
                if (delta.sqrMagnitude >= distance * distance) continue;
                position = obstacle + (delta.sqrMagnitude < 0.0001f ? Vector3.right : delta.normalized) * distance;
            }
            return position;
        }

        private Vector2 CameraRelativeMovement(Vector2 input)
        {
            if (_camera == null) return input;
            var right = Vector3.ProjectOnPlane(_camera.transform.right, Vector3.up).normalized;
            var forward = Vector3.ProjectOnPlane(_camera.transform.forward, Vector3.up).normalized;
            var direction = right * input.x + forward * input.y;
            return new Vector2(direction.x, direction.z);
        }

        private void ApplyCameraPosition(Vector3 shakeOffset)
        {
            var position = _camera.transform.position;
            var forward = _camera.transform.forward;
            // 用 MainCamera 当前高度和朝向求 X/Z，保留 Inspector 中的其它设置。
            var offset = _cameraOffset;
            if (forward.y < -0.001f)
                offset = -forward * ((position.y - _cameraFocus.y) / -forward.y);
            position.x = _cameraFocus.x + offset.x + shakeOffset.x;
            position.z = _cameraFocus.z + offset.z + shakeOffset.z;
            _camera.transform.position = position;
        }

        private void LateUpdate()
        {
            if (!_initialized || _camera == null) return;
            var target = PlayerPosition + Vector3.up * 0.75f;
            _cameraFocus = Vector3.SmoothDamp(_cameraFocus, target, ref _cameraVelocity, 0.18f, 100, Time.unscaledDeltaTime);
            _shake = Mathf.MoveTowards(_shake, 0, Time.unscaledDeltaTime);
            var offset = new Vector3(Mathf.Sin(Time.unscaledTime * 83), 0, Mathf.Cos(Time.unscaledTime * 71)) * _shake;
            ApplyCameraPosition(offset);
            // 对齐屏幕平面，暂停或调整镜头时也保持血条水平。
            var rotation = _camera.transform.rotation;
            foreach (var enemy in _enemies)
            {
                enemy.healthBar.rotation = rotation;
                RefreshEnemyHealthBar(enemy);
            }
        }

        private static AudioClip CreateTone(int kind)
        {
            const int rate = 22050;
            var duration = kind == 2 ? 0.3f : 0.09f;
            var samples = new float[Mathf.CeilToInt(rate * duration)];
            var frequencies = new[] { 660f, 160f, 880f, 260f, 1200f };
            for (var i = 0; i < samples.Length; i++)
            {
                var time = i / (float)rate;
                var pitch = frequencies[kind] * (kind == 2 ? 1 + Mathf.Floor(time * 12) * 0.25f : 1 - time * 2);
                samples[i] = Mathf.Sin(time * pitch * Mathf.PI * 2) * Mathf.Pow(1 - time / duration, 2) * 0.5f;
            }
            var clip = AudioClip.Create("Survivor tone " + kind, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void PlayTone(int kind)
        {
            if (_audio == null || Time.unscaledTime - _lastSoundAt < 0.045f) return;
            _lastSoundAt = Time.unscaledTime;
            _audio.PlayOneShot(_tones[kind]);
        }

        internal Sprite PresetIcon(string key)
        {
            if (_presetIcons.TryGetValue(key, out var icon)) return icon;
            var color = Palette.Gold;
            if (System.Enum.TryParse(key, out SkillKind skill)) color = _skills.Resolve(skill, 0).color;
            else if (_enemyCatalog.Contains(key)) color = _enemyCatalog.Get(key).color;
            var texture = new Texture2D(12, 12, TextureFormat.RGBA32, false) { name = "Preset " + key, filterMode = FilterMode.Point };
            for (var y = 0; y < 12; y++) for (var x = 0; x < 12; x++) texture.SetPixel(x, y, x < 2 || y < 2 || x > 9 || y > 9 ? Palette.Shadow : color);
            texture.Apply();
            icon = Sprite.Create(texture, new Rect(0, 0, 12, 12), Vector2.one * 0.5f, 12);
            _presetIcons[key] = icon;
            return icon;
        }

        private void ReleaseWorld()
        {
            ReleaseMenuBackdrop();
            if (_addedListener != null) Destroy(_addedListener);
            if (_camera != null && !_ownsCamera) _cameraState.Restore(_camera);
            if (_keyLight != null) { _keyLight.color = _oldLightColor; _keyLight.intensity = _oldLightIntensity; _keyLight.transform.rotation = _oldLightRotation; }
            RenderSettings.ambientMode = _oldAmbientMode;
            RenderSettings.ambientLight = _oldAmbient;
            if (_world != null) Destroy(_world.gameObject);
            foreach (var material in _materials) Destroy(material);
            foreach (var clip in _tones) Destroy(clip);
            foreach (var icon in _presetIcons.Values) { Destroy(icon.texture); Destroy(icon); }
        }

        private sealed class RingEffect { public LineRenderer line; public float life, duration, radius, expiresAt; public Color color; public bool persistent; public int generation; }
        private sealed class ParticleEffect { public ParticleSystem system; public float life; }
        private readonly struct CameraState
        {
            private readonly Vector2 position;
            public CameraState(Camera camera) { var original = camera.transform.position; position = new Vector2(original.x, original.z); }
            public void Restore(Camera camera) { var current = camera.transform.position; current.x = position.x; current.z = position.y; camera.transform.position = current; }
        }
    }
}
