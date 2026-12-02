using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Rendering;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private readonly List<ArcVisual> _skillArcs = new();
        private readonly List<DashGhost> _dashGhosts = new();
        private ObjectPool<ArcVisual> _arcPool;
        private ObjectPool<DashGhost> _dashGhostPool;
        private ParticleSystem _skillSparks;
        private Material _skillParticleMaterial;
        private Texture2D _skillParticleTexture;
        private Mesh _skillDiscMesh;
        private float _nextDashGhostAt;

        private LineRenderer SkillLine(string name, Transform parent, int points, bool loop = false)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var line = root.AddComponent<LineRenderer>();
            line.sharedMaterial = EffectMaterial();
            line.useWorldSpace = false;
            line.loop = loop;
            line.positionCount = points;
            line.alignment = LineAlignment.View;
            line.numCapVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private Material SkillParticleMaterial()
        {
            if (_skillParticleMaterial != null) return _skillParticleMaterial;
            const int size = 32;
            _skillParticleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Skill Soft Particle", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                {
                    var distance = new Vector2((x + 0.5f) / size * 2 - 1, (y + 0.5f) / size * 2 - 1).magnitude;
                    pixels[y * size + x] = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - distance), 1.6f));
                }
            _skillParticleTexture.SetPixels(pixels);
            _skillParticleTexture.Apply(false, true);
            _skillParticleMaterial = new Material(EffectMaterial()) { name = "Skill Soft Particles", mainTexture = _skillParticleTexture };
            _materials.Add(_skillParticleMaterial);
            return _skillParticleMaterial;
        }

        private void EmitAccentParticle(Vector3 position, Vector3 velocity, Color color, float size, float lifetime)
        {
            if (_skillSparks == null)
            {
                _skillSparks = CreateParticleEffect().system;
                _skillSparks.name = "Pooled Skill Sparks";
                var main = _skillSparks.main;
                main.maxParticles = 1024;
                main.gravityModifier = 0;
                main.loop = true;
                _skillSparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = SkillParticleMaterial();
            }
            if (_skillSparks.particleCount >= 1000) return;
            if (!_skillSparks.isPlaying) _skillSparks.Play();
            var particle = new ParticleSystem.EmitParams { position = position, velocity = velocity, startColor = color, startSize = size, startLifetime = lifetime };
            _skillSparks.Emit(particle, 1);
        }

        private void EmitAccentParticles(Vector3 origin, Color color, int count, float spread, float speed)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = i * 2.399963f + Stats.Elapsed;
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var variation = (i % 7) / 6f;
                EmitAccentParticle(origin + radial * spread * variation, radial * speed * (0.35f + variation) + Vector3.up * speed * 0.35f,
                    Color.Lerp(color, Palette.Light, variation * 0.45f), 0.16f + variation * 0.22f, 0.25f + variation * 0.35f);
            }
        }

        private void EmitLightningArc(Vector3 from, Vector3 to, Color color)
        {
            if (_skillArcs.Count >= 48) return;
            _arcPool ??= new ObjectPool<ArcVisual>(CreateArcVisual, actionOnRelease: arc => arc.root.gameObject.SetActive(false),
                actionOnDestroy: arc => Destroy(arc.root.gameObject), defaultCapacity: 16, maxSize: 48);
            var arc = _arcPool.Get();
            arc.from = from; arc.to = to; arc.color = color; arc.createdAt = Stats.Elapsed; arc.nextFlickerAt = -1;
            arc.root.gameObject.SetActive(true);
            _skillArcs.Add(arc);
            UpdateLightningArc(arc);
        }

        private ArcVisual CreateArcVisual()
        {
            var root = new GameObject("Lightning Arc").transform;
            root.SetParent(_world, false);
            return new ArcVisual { root = root, halo = SkillLine("Electric Halo", root, 16), core = SkillLine("Electric Core", root, 16) };
        }

        private void UpdateLightningArc(ArcVisual arc)
        {
            var fade = Mathf.Clamp01(1 - (Stats.Elapsed - arc.createdAt) / 0.24f);
            if (Stats.Elapsed >= arc.nextFlickerAt)
            {
                arc.nextFlickerAt = Stats.Elapsed + 0.035f;
                var direction = arc.to - arc.from;
                var side = Vector3.Cross(direction.normalized, Vector3.up);
                if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                var width = Mathf.Min(0.55f, direction.magnitude * 0.09f);
                for (var i = 0; i < arc.points.Length; i++)
                {
                    var t = i / (float)(arc.points.Length - 1);
                    var envelope = Mathf.Sin(t * Mathf.PI);
                    arc.points[i] = Vector3.Lerp(arc.from, arc.to, t) + envelope * width *
                        (side * Mathf.Sin(i * 9.7f + Stats.Elapsed * 87) + Vector3.up * Mathf.Sin(i * 5.3f + Stats.Elapsed * 63) * 0.45f);
                }
                arc.halo.SetPositions(arc.points); arc.core.SetPositions(arc.points);
            }
            arc.halo.startWidth = arc.halo.endWidth = 0.32f * fade;
            arc.core.startWidth = arc.core.endWidth = 0.09f * fade;
            arc.halo.startColor = arc.halo.endColor = Palette.Alpha(arc.color, fade * 0.35f);
            arc.core.startColor = arc.core.endColor = Palette.Alpha(Color.Lerp(arc.color, Palette.Text, 0.7f), fade);
        }

        private void EmitDashGhost(Color color)
        {
            if (_dashGhosts.Count >= 12) return;
            _dashGhostPool ??= new ObjectPool<DashGhost>(CreateDashGhost, actionOnRelease: ghost => ghost.root.gameObject.SetActive(false),
                actionOnDestroy: ghost => Destroy(ghost.root.gameObject), defaultCapacity: 8, maxSize: 12);
            var ghost = _dashGhostPool.Get();
            ghost.root.SetPositionAndRotation(_playerBody.position, _playerBody.rotation);
            ghost.root.localScale = _playerBody.lossyScale;
            ghost.createdAt = Stats.Elapsed; ghost.color = color;
            ghost.tint.SetColor("_Color", Palette.Alpha(color, 0.4f)); ghost.renderer.SetPropertyBlock(ghost.tint);
            ghost.root.gameObject.SetActive(true);
            _dashGhosts.Add(ghost);
            _nextDashGhostAt = Stats.Elapsed + 0.045f;
        }

        private DashGhost CreateDashGhost()
        {
            var root = new GameObject("Dash Afterimage").transform;
            root.SetParent(_world, false);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = _playerBody.GetComponent<MeshFilter>().sharedMesh;
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            if (_afterimageMaterial == null)
            {
                _afterimageMaterial = new Material(Resources.Load<Shader>("SurvivorDemo/CharacterAfterimage")) { name = "Player Silhouette Afterimage" };
                _materials.Add(_afterimageMaterial);
            }
            renderer.sharedMaterial = _afterimageMaterial; renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            return new DashGhost { root = root, renderer = renderer };
        }

        private void TickSkillVisuals()
        {
            TickNovaVisuals();
            if (Stats.Elapsed < _dashUntil && Stats.Elapsed >= _nextDashGhostAt)
            {
                var color = Parameters(SkillKind.Dash).color;
                EmitDashGhost(color);
                EmitAccentParticles(PlayerPosition + Vector3.up * 0.3f, color, 3, 0.3f, 0.5f);
            }
            for (var i = _skillArcs.Count - 1; i >= 0; i--)
            {
                var arc = _skillArcs[i];
                if (Stats.Elapsed - arc.createdAt < 0.24f) { UpdateLightningArc(arc); continue; }
                _arcPool.Release(arc); _skillArcs.RemoveAt(i);
            }
            for (var i = _dashGhosts.Count - 1; i >= 0; i--)
            {
                var ghost = _dashGhosts[i];
                var fade = 1 - (Stats.Elapsed - ghost.createdAt) / 0.28f;
                if (fade > 0)
                {
                    ghost.tint.SetColor("_Color", Palette.Alpha(ghost.color, fade * 0.4f)); ghost.renderer.SetPropertyBlock(ghost.tint);
                    continue;
                }
                _dashGhostPool.Release(ghost); _dashGhosts.RemoveAt(i);
            }
        }

        private void ClearSkillVisuals()
        {
            ClearCoreSkillVisuals();
            foreach (var arc in _skillArcs) _arcPool.Release(arc);
            _skillArcs.Clear();
            foreach (var ghost in _dashGhosts) _dashGhostPool.Release(ghost);
            _dashGhosts.Clear();
            foreach (var zone in _damageZones) ReleaseZoneVisual(zone);
            foreach (var projectile in _projectiles) ReleaseProjectileVisuals(projectile);
            if (_skillSparks != null) _skillSparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _nextDashGhostAt = float.PositiveInfinity;
        }

        private void ReleaseSkillVisuals()
        {
            ClearSkillVisuals();
            _arcPool?.Dispose(); _dashGhostPool?.Dispose(); _zoneVisualPool?.Dispose(); _missileVisualPool?.Dispose();
            ReleaseCoreSkillVisuals();
            if (_skillDiscMesh != null) Destroy(_skillDiscMesh);
            if (_skillParticleTexture != null) Destroy(_skillParticleTexture);
        }

        private sealed class ArcVisual
        {
            public Transform root;
            public LineRenderer halo, core;
            public readonly Vector3[] points = new Vector3[16];
            public Vector3 from, to;
            public Color color;
            public float createdAt, nextFlickerAt;
        }

        private sealed class DashGhost
        {
            public Transform root;
            public MeshRenderer renderer;
            public readonly MaterialPropertyBlock tint = new();
            public float createdAt;
            public Color color;
        }
    }
}
