using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Sanmon.SurvivorDemo
{
    /// <summary> 独立运行时场景和 RenderTexture 展台, 不生成战斗单位或改变全局光照. </summary>
    public sealed partial class CodexPreview : IDisposable
    {
        private const int PREVIEW_LAYER = 31;
        private static readonly Vector3 PREVIEW_ORIGIN = new(5000, 0, 5000);

        public RenderTexture Texture { get; private set; }

        private readonly Scene _scene;
        private readonly GameObject _root;
        private readonly Camera _camera;
        private readonly Material _prototype;
        private readonly Dictionary<Color, Material> _materials = new();
        private readonly EnemyVisuals _enemyVisuals = new();
        private EnemySkillVisuals _enemySkillPreview;
        private Arena.SkillExhibit _playerSkillPreview;
        private float _previewTime;
        private Transform _model;
        private bool _visible;
        private bool _disposed;

        public CodexPreview()
        {
            _prototype = Resources.Load<Material>("SurvivorDemo/Surface");
            if (_prototype == null) throw new InvalidOperationException("Missing SurvivorDemo/Surface preview material.");
            _scene = SceneManager.CreateScene("Codex Preview " + Guid.NewGuid().ToString("N"));
            _root = new GameObject("Codex Preview Stage");
            SceneManager.MoveGameObjectToScene(_root, _scene);
            _root.transform.position = PREVIEW_ORIGIN;
            AddShape("Display plinth", PrimitiveType.Cylinder, _root.transform, new Vector3(0, -0.18f, 0), new Vector3(5.2f, 0.18f, 5.2f), Palette.Floor);
            AddRing(_root.transform, 2.45f, Palette.Grid);
            var cameraObject = new GameObject("Codex Preview Camera");
            cameraObject.transform.SetParent(_root.transform, false);
            cameraObject.transform.localPosition = new Vector3(5.4f, 4.4f, -7.2f);
            cameraObject.transform.LookAt(PREVIEW_ORIGIN + Vector3.up * 0.9f);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.orthographicSize = 3.4f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 30;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Palette.Shadow;
            _camera.cullingMask = 1 << PREVIEW_LAYER;
            _camera.allowHDR = false;
            var lightObject = new GameObject("Codex Preview Light");
            lightObject.transform.SetParent(_root.transform, false);
            lightObject.transform.localPosition = new Vector3(-3, 6, -4);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 18;
            light.intensity = 2.5f;
            light.color = Palette.Light;
            light.cullingMask = 1 << PREVIEW_LAYER;
            _root.SetActive(false);
        }

        public void Show(CodexEntry entry)
        {
            _previewTime = 0;
            _playerSkillPreview?.Dispose();
            _playerSkillPreview = null;
            _enemySkillPreview?.Dispose();
            _enemySkillPreview = null;
            if (_model != null)
            {
                _model.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(_model.gameObject);
            }
            _model = new GameObject(entry.title + " / Base Form").transform;
            _model.SetParent(_root.transform, false);
            BuildModel(entry);
            FitModel();
            SetVisible(true);
        }

        /// <summary> 按 UI 像素比例分配纹理, 单边最多 1024, 避免拉伸和无界显存分配. </summary>
        public void Resize(Vector2 size)
        {
            if (!Arena.IsFinite(size.x) || !Arena.IsFinite(size.y) || size.x < 1 || size.y < 1) return;
            var scale = Mathf.Min(1, 1024 / Mathf.Max(size.x, size.y));
            var width = Mathf.Max(16, Mathf.RoundToInt(size.x * scale));
            var height = Mathf.Max(16, Mathf.RoundToInt(size.y * scale));
            if (Texture != null && Texture.width == width && Texture.height == height) return;
            ReleaseTexture();
            Texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "Codex Preview", antiAliasing = 2 };
            Texture.Create();
            _camera.targetTexture = Texture;
            _camera.aspect = width / (float)height;
            _camera.orthographicSize = 3.4f / Mathf.Min(1, _camera.aspect);
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (_root != null) _root.SetActive(visible);
        }

        public void Tick(float deltaTime)
        {
            if (!_visible || Texture == null) return;
            _previewTime += Mathf.Min(deltaTime, 0.1f);
            _enemySkillPreview?.Tick(_previewTime);
            _playerSkillPreview?.Tick(_previewTime, deltaTime);
            if (_model != null) _model.Rotate(0, Mathf.Min(deltaTime, 0.1f) * 18, 0, Space.Self);
            var previous = RenderTexture.active;
            try { _camera.Render(); }
            finally { RenderTexture.active = previous; }
        }

        private Renderer AddShape(string name, PrimitiveType shape, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            var gameObject = GameObject.CreatePrimitive(shape);
            gameObject.name = name;
            gameObject.layer = PREVIEW_LAYER;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = position;
            gameObject.transform.localScale = scale;
            var collider = gameObject.GetComponent<Collider>();
            collider.enabled = false;
            UnityEngine.Object.Destroy(collider);
            var renderer = gameObject.GetComponent<Renderer>();
            renderer.sharedMaterial = MaterialFor(color);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private Material MaterialFor(Color color)
        {
            if (_materials.TryGetValue(color, out var material)) return material;
            material = new Material(_prototype) { name = "Codex " + ColorUtility.ToHtmlStringRGB(color), color = color };
            _materials.Add(color, material);
            return material;
        }

        private void AddRing(Transform parent, float radius, Color color)
        {
            AddShape("Range ring", PrimitiveType.Cylinder, parent, new Vector3(0, 0.025f, 0), new Vector3(radius * 2, 0.015f, radius * 2), color);
            AddShape("Ring inset", PrimitiveType.Cylinder, parent, new Vector3(0, 0.045f, 0), new Vector3(radius * 1.92f, 0.012f, radius * 1.92f), Palette.Floor);
        }

        // 使用基础模型的包围盒等比缩放, 保证任何敌人尺寸和技能数量都能完整进入展台.
        private void FitModel()
        {
            var renderers = _model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var bounds = new Bounds();
            var hasBounds = false;
            foreach (var renderer in renderers)
            {
                // 未发射粒子的系统可能仍报告世界原点包围盒，不能用它来缩放展台。
                if (renderer is ParticleSystemRenderer) continue;
                if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            if (!hasBounds) return;
            var maxSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            var scale = Mathf.Min(2, 3.4f / Mathf.Max(0.01f, maxSize));
            var center = bounds.center - PREVIEW_ORIGIN;
            _model.localScale = Vector3.one * scale;
            _model.localPosition = new Vector3(-center.x * scale, -bounds.min.y * scale + PREVIEW_ORIGIN.y + 0.12f, -center.z * scale);
        }

        private void ReleaseTexture()
        {
            if (Texture == null) return;
            if (_camera != null) _camera.targetTexture = null;
            Texture.Release();
            UnityEngine.Object.Destroy(Texture);
            Texture = null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            SetVisible(false);
            ReleaseTexture();
            UnityEngine.Object.Destroy(_root);
            foreach (var material in _materials.Values) UnityEngine.Object.Destroy(material);
            _materials.Clear();
            _enemyVisuals.Dispose();
            _enemySkillPreview?.Dispose();
            _playerSkillPreview?.Dispose();
            if (_scene.IsValid() && _scene.isLoaded) SceneManager.UnloadSceneAsync(_scene);
        }
    }
}
