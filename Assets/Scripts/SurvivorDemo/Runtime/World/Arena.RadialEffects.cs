using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Rendering;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private readonly List<NovaVisual> _novaVisuals = new();
        private ObjectPool<NovaVisual> _novaVisualPool;
        private ObjectPool<FrostVisual> _frostVisualPool;
        private Mesh _novaWaveMesh, _frostCrackMesh;

        private MeshRenderer SkillMesh(string name, Transform parent, Mesh mesh)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = EffectMaterial(); renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            return renderer;
        }

        private void EmitNovaVisual(Vector3 position, float radius, Color color)
        {
            if (_novaVisuals.Count >= 16) return;
            _novaVisualPool ??= new ObjectPool<NovaVisual>(CreateNovaVisual, actionOnRelease: visual => visual.renderer.gameObject.SetActive(false),
                actionOnDestroy: visual => Destroy(visual.renderer.gameObject), defaultCapacity: 8, maxSize: 16);
            var visual = _novaVisualPool.Get();
            visual.radius = radius; visual.createdAt = Stats.Elapsed; visual.color = color;
            visual.renderer.transform.position = position + Vector3.up * 0.14f;
            visual.renderer.transform.localScale = Vector3.one * 0.01f;
            visual.tint.SetColor("_Color", Palette.Alpha(color, 0.75f)); visual.renderer.SetPropertyBlock(visual.tint);
            visual.renderer.gameObject.SetActive(true);
            _novaVisuals.Add(visual);
        }

        private NovaVisual CreateNovaVisual()
        {
            if (_novaWaveMesh == null)
            {
                const int segments = 64;
                var vertices = new Vector3[segments * 2]; var colors = new Color[vertices.Length]; var triangles = new int[segments * 6];
                for (var i = 0; i < segments; i++)
                {
                    var radial = new Vector3(Mathf.Cos(i * Mathf.PI * 2 / segments), 0, Mathf.Sin(i * Mathf.PI * 2 / segments));
                    vertices[i * 2] = radial * 0.76f; colors[i * 2] = new Color(1, 1, 1, 0);
                    vertices[i * 2 + 1] = radial; colors[i * 2 + 1] = new Color(1, 1, 1, 0.8f);
                    var next = (i + 1) % segments;
                    var t = i * 6;
                    triangles[t] = i * 2; triangles[t + 1] = next * 2; triangles[t + 2] = i * 2 + 1;
                    triangles[t + 3] = i * 2 + 1; triangles[t + 4] = next * 2; triangles[t + 5] = next * 2 + 1;
                }
                _novaWaveMesh = new Mesh { name = "Shared Shockwave Front", vertices = vertices, colors = colors, triangles = triangles };
                _novaWaveMesh.RecalculateBounds();
            }
            return new NovaVisual { renderer = SkillMesh("Shockwave Front", _world, _novaWaveMesh) };
        }

        private void TickNovaVisuals()
        {
            for (var i = _novaVisuals.Count - 1; i >= 0; i--)
            {
                var visual = _novaVisuals[i];
                var progress = (Stats.Elapsed - visual.createdAt) / 0.5f;
                if (progress >= 1) { _novaVisualPool.Release(visual); _novaVisuals.RemoveAt(i); continue; }
                var radius = visual.radius * (1 - Mathf.Pow(1 - progress, 3));
                visual.renderer.transform.localScale = new Vector3(radius, 1, radius);
                visual.tint.SetColor("_Color", Palette.Alpha(visual.color, (1 - progress) * 0.75f)); visual.renderer.SetPropertyBlock(visual.tint);
            }
        }

        private FrostVisual GetFrostVisual()
        {
            _frostVisualPool ??= new ObjectPool<FrostVisual>(CreateFrostVisual, actionOnRelease: visual => visual.root.gameObject.SetActive(false),
                actionOnDestroy: visual => Destroy(visual.root.gameObject), defaultCapacity: 4, maxSize: 8);
            if (_frostVisualPool.CountActive >= 8) return null;
            var visual = _frostVisualPool.Get(); visual.nextMotesAt = -1;
            visual.root.gameObject.SetActive(true);
            return visual;
        }

        private FrostVisual CreateFrostVisual()
        {
            if (_frostCrackMesh == null)
            {
                var vertices = new List<Vector3>(); var triangles = new List<int>();
                void Crack(Vector3 a, Vector3 b, float width)
                {
                    var side = Vector3.Cross((b - a).normalized, Vector3.up) * width;
                    var start = vertices.Count;
                    vertices.Add(a - side); vertices.Add(a + side); vertices.Add(b + side); vertices.Add(b - side);
                    triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
                    triangles.Add(start); triangles.Add(start + 3); triangles.Add(start + 2);
                }
                for (var i = 0; i < 6; i++)
                {
                    var angle = i * Mathf.PI / 3;
                    var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    var side = Vector3.Cross(radial, Vector3.up);
                    Crack(radial * 0.05f, radial * 0.84f, 0.008f);
                    for (var branch = 0; branch < 2; branch++)
                    {
                        var origin = radial * (0.33f + branch * 0.26f);
                        Crack(origin, origin - radial * 0.12f + side * 0.14f, 0.006f);
                        Crack(origin, origin - radial * 0.12f - side * 0.14f, 0.006f);
                    }
                }
                _frostCrackMesh = new Mesh { name = "Shared Frost Crystal Pattern", vertices = vertices.ToArray(), triangles = triangles.ToArray() };
                _frostCrackMesh.RecalculateBounds();
            }
            var root = new GameObject("Frost Crystal Field").transform;
            root.SetParent(_world, false);
            var disc = SkillMesh("Frost Ground Haze", root, SkillDiscMesh());
            var cracks = SkillMesh("Six Point Ice Crystals", root, _frostCrackMesh);
            cracks.transform.localPosition = Vector3.up * 0.025f;
            return new FrostVisual { root = root, disc = disc, cracks = cracks };
        }

        private void UpdateFrostVisual(FrostZone zone)
        {
            var visual = zone.visual;
            if (visual == null) return;
            var age = Mathf.Max(0, Stats.Elapsed - zone.createdAt);
            var fade = Mathf.Clamp01(age / 0.18f) * Mathf.Clamp01((zone.expiresAt - Stats.Elapsed) / 0.4f);
            var color = Color.Lerp(zone.color, Palette.Player, 0.18f);
            visual.root.position = zone.position + Vector3.up * 0.13f;
            visual.root.localScale = new Vector3(zone.radius, 1, zone.radius);
            visual.tint.SetColor("_Color", Palette.Alpha(color, fade * 0.3f)); visual.disc.SetPropertyBlock(visual.tint);
            visual.tint.SetColor("_Color", Palette.Alpha(color, fade * (0.52f + Mathf.Sin(age * 3) * 0.06f))); visual.cracks.SetPropertyBlock(visual.tint);
            if (Stats.Elapsed < visual.nextMotesAt) return;
            visual.nextMotesAt = Stats.Elapsed + 0.12f;
            for (var i = 0; i < 4; i++)
            {
                var angle = age * 1.6f + i * 2.399963f;
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var origin = zone.position + radial * zone.radius * (0.25f + i * 0.18f) + Vector3.up * 0.2f;
                EmitAccentParticle(origin, radial * 0.15f + Vector3.up * 0.3f, Palette.Alpha(color, i == 3 ? 0.18f : 0.75f), i == 3 ? 1.1f : 0.22f, 0.85f);
            }
        }

        private void ReleaseFrostVisual(FrostZone zone)
        {
            if (zone.visual != null) _frostVisualPool.Release(zone.visual);
        }

        private void ClearCoreSkillVisuals()
        {
            foreach (var visual in _novaVisuals) _novaVisualPool.Release(visual);
            _novaVisuals.Clear();
            foreach (var zone in _frostZones) ReleaseFrostVisual(zone);
            foreach (var visual in _bladeVisuals) { visual.trail.emitting = false; visual.trail.Clear(); }
        }

        private void ReleaseCoreSkillVisuals()
        {
            _boltVisualPool?.Dispose(); _novaVisualPool?.Dispose(); _frostVisualPool?.Dispose();
            if (_orbitBladeMesh != null) Destroy(_orbitBladeMesh);
            if (_novaWaveMesh != null) Destroy(_novaWaveMesh);
            if (_frostCrackMesh != null) Destroy(_frostCrackMesh);
        }

        private sealed class NovaVisual
        {
            public MeshRenderer renderer;
            public readonly MaterialPropertyBlock tint = new();
            public Color color;
            public float radius, createdAt;
        }

        private sealed class FrostVisual
        {
            public Transform root;
            public MeshRenderer disc, cracks;
            public readonly MaterialPropertyBlock tint = new();
            public float nextMotesAt;
        }
    }
}
