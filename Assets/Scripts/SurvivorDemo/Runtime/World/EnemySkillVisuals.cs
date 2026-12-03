using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sanmon.SurvivorDemo
{
    /// <summary>敌方专用预警和冲击：固定伤害边界、进度填充、斜纹与尖锐碎片。</summary>
    internal sealed class EnemySkillVisuals : IDisposable
    {
        internal enum Appearance { Slash, Stab, Cleave, Slam, Colossus, Charge, Arrow, Knives, Fire, Bombard, HeavyBolt, Rock, Barrage, Guard, Haste, Heal }
        private static readonly string[] LookNames = { "弧光斩击", "单线突刺", "交叉重劈", "六向震地", "双环裂地", "箭头冲锋", "直射尖矢", "横刃飞刀", "焰核火弹", "靶心轰炸", "双轨重弩", "岩块投射", "密集箭幕", "护盾符记", "加速符记", "回复符记" };
        internal static string LookName(EnemySkillDefinition skill) => LookNames[(int)Look(skill)];

        public static Appearance Look(EnemySkillDefinition skill)
        {
            switch (skill.behavior)
            {
                case "Strike": return skill.arcAngle <= 95 ? Appearance.Stab : Appearance.Slash;
                case "Shockwave": return skill.radius >= 4 ? Appearance.Colossus : skill.radius < 3 ? Appearance.Cleave : Appearance.Slam;
                case "Charge": return Appearance.Charge;
                case "Bombard": return Appearance.Bombard;
                case "Guard": return Appearance.Guard;
                case "Haste": return Appearance.Haste;
                case "Heal": return Appearance.Heal;
                case "Volley": return skill.projectileCount >= 5 ? Appearance.Barrage : skill.color.b > skill.color.g ? Appearance.Knives : Appearance.Fire;
                default: return skill.projectileRadius >= 0.32f ? Appearance.Rock : skill.projectileSpeed >= 10 ? Appearance.HeavyBolt : Appearance.Arrow;
            }
        }
        internal sealed class Mark
        {
            public MeshRenderer renderer;
            public readonly MaterialPropertyBlock tint = new();
            public Transform follow;
            public Vector3 scale;
            public Color color;
            public float createdAt, lifetime;
            public int generation;
            public bool impact, preview, previewCyclesImpact;
        }

        private readonly Transform _root;
        private readonly Material _material, _particleMaterial;
        private readonly Mesh _quad, _shard;
        private readonly Dictionary<float, Mesh> _sectors = new();
        private readonly List<Mark> _active = new();
        private readonly Stack<Mark> _pool = new();
        private readonly ParticleSystem _sparks;
        private readonly int _layer;
        private bool _disposed;
        public int ActiveCount => _active.Count;
        public Material TrailMaterial => _particleMaterial;

        public EnemySkillVisuals(Transform parent, int layer = 0)
        {
            _layer = layer;
            _root = new GameObject("Hostile Skill Visuals").transform;
            _root.SetParent(parent, false);
            var shader = Resources.Load<Shader>("SurvivorDemo/EnemyDanger");
            if (shader == null) throw new InvalidOperationException("Missing SurvivorDemo/EnemyDanger shader.");
            _material = new Material(shader) { name = "Hostile Warning / Red Hatching" };
            _quad = new Mesh
            {
                name = "Shared Hostile Warning Quad",
                vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) },
                uv = new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            _quad.RecalculateBounds();
            _shard = new Mesh
            {
                name = "Shared Hostile Needle Fragment",
                vertices = new[] { Vector3.up * 0.7f, Vector3.right * 0.22f, Vector3.down * 0.7f, Vector3.left * 0.22f },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            _shard.RecalculateBounds();
            _particleMaterial = new Material(Resources.Load<Shader>("SurvivorDemo/CharacterAfterimage")) { name = "Hostile Needle Sparks", color = Color.white };
            _particleMaterial.SetFloat("_VertexTint", 1);
            var sparkRoot = new GameObject("Pooled Hostile Needle Sparks") { layer = layer };
            sparkRoot.transform.SetParent(_root, false);
            _sparks = sparkRoot.AddComponent<ParticleSystem>();
            _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _sparks.main;
            main.playOnAwake = false; main.loop = true; main.maxParticles = 512;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.4f;
            var emission = _sparks.emission; emission.enabled = false;
            var shape = _sparks.shape; shape.enabled = false;
            var size = _sparks.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
            var renderer = _sparks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh; renderer.mesh = _shard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.sharedMaterial = _particleMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        }

        public static Color HostileColor(Color source) => Color.Lerp(Palette.Danger, source, 0.16f);

        public Mark Telegraph(EnemySkillDefinition skill, Vector3 origin, Vector3 target, float bodyRadius, float time, bool exhibit = false)
        {
            var direction = target - origin;
            direction.y = 0;
            if (direction.sqrMagnitude < 0.001f) direction = Vector3.forward;
            direction.Normalize();
            var shape = 0;
            var radius = skill.radius;
            var width = radius;
            var center = skill.behavior == "Bombard" ? target : origin;
            var arc = skill.arcAngle;
            var symbol = 0;
            if (skill.behavior == "Strike") shape = 1;
            else if (skill.behavior == "Charge")
            {
                shape = 2; width = bodyRadius + 0.6f;
                radius = skill.chargeSpeed * skill.duration * 0.5f;
                if (exhibit) radius = Mathf.Min(radius, 2.2f);
                center += direction * radius;
            }
            else if (skill.behavior == "Projectile" || skill.behavior == "Volley")
            {
                shape = 1;
                radius = Mathf.Min(skill.castRange, skill.projectileSpeed * skill.projectileLifetime);
                if (exhibit) radius = Mathf.Min(radius, 3);
                arc = Mathf.Min(360, (skill.projectileCount - 1) * skill.projectileSpread + 10);
                width = radius;
            }
            else if (skill.behavior == "Guard" || skill.behavior == "Haste" || skill.behavior == "Heal")
            {
                radius = width = bodyRadius + 0.35f;
                symbol = skill.behavior == "Guard" ? 1 : skill.behavior == "Haste" ? 2 : 3;
            }
            var mark = Get(center, new Vector3(width, 1, radius), skill, time, Mathf.Max(0.05f, skill.windup), false, shape, arc, symbol);
            if (mark != null) mark.renderer.transform.rotation = Quaternion.LookRotation(direction);
            return mark;
        }

        public Mark Impact(EnemySkillDefinition skill, Vector3 position, Vector3 aim, float radius, float time, Transform follow = null)
        {
            var symbol = skill.behavior == "Guard" ? 1 : skill.behavior == "Haste" ? 2 : skill.behavior == "Heal" ? 3 : 0;
            var duration = symbol > 0 ? skill.duration : 0.45f;
            var mark = Get(position, new Vector3(radius, 1, radius), skill, time, duration, true,
                skill.behavior == "Strike" ? 1 : 0, skill.arcAngle, symbol);
            if (mark != null)
            {
                mark.follow = follow;
                if (aim.sqrMagnitude > 0.001f) mark.renderer.transform.rotation = Quaternion.LookRotation(aim);
            }
            if (symbol == 0) EmitFragments(position, radius, HostileColor(skill.color));
            return mark;
        }

        private Mark Get(Vector3 position, Vector3 scale, EnemySkillDefinition skill, float time, float duration, bool impact, int shape, float arc, int symbol)
        {
            if (_active.Count >= 256) return null;
            Mark mark;
            if (_pool.Count > 0) mark = _pool.Pop();
            else
            {
                var root = new GameObject("Hostile Telegraph", typeof(MeshFilter), typeof(MeshRenderer)) { layer = _layer };
                root.transform.SetParent(_root, false);
                root.GetComponent<MeshFilter>().sharedMesh = _quad;
                var renderer = root.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = _material;
                renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
                mark = new Mark { renderer = renderer };
            }
            mark.generation++;
            mark.renderer.GetComponent<MeshFilter>().sharedMesh = shape == 2 ? _quad : SectorMesh(shape == 1 ? arc : 360);
            mark.follow = null; mark.preview = false;
            mark.previewCyclesImpact = skill.behavior == "Strike" || skill.behavior == "Shockwave" || skill.behavior == "Bombard";
            mark.createdAt = time; mark.lifetime = duration; mark.impact = impact; mark.scale = scale;
            mark.color = HostileColor(skill.color);
            mark.renderer.name = "Hostile " + skill.behavior + (impact ? " Impact" : " Warning");
            mark.renderer.transform.SetPositionAndRotation(position + Vector3.up * 0.085f, Quaternion.identity);
            mark.renderer.transform.localScale = scale;
            mark.tint.Clear();
            mark.tint.SetColor("_Color", mark.color);
            mark.tint.SetColor("_Hot", Palette.DangerHot);
            mark.tint.SetColor("_Dark", Palette.DangerDark);
            mark.tint.SetFloat("_Shape", shape); mark.tint.SetFloat("_Arc", arc * Mathf.Deg2Rad * 0.5f);
            mark.tint.SetFloat("_Impact", impact ? 1 : 0); mark.tint.SetFloat("_Symbol", symbol);
            mark.tint.SetFloat("_Style", (int)Look(skill));
            mark.tint.SetFloat("_Count", skill.projectileCount);
            mark.tint.SetFloat("_Spread", skill.projectileSpread * Mathf.Deg2Rad);
            mark.tint.SetFloat("_Progress", impact ? 0.05f : 0);
            mark.renderer.SetPropertyBlock(mark.tint);
            mark.renderer.gameObject.SetActive(true);
            _active.Add(mark);
            return mark;
        }

        private Mesh SectorMesh(float arc)
        {
            if (_sectors.TryGetValue(arc, out var mesh)) return mesh;
            var segments = Mathf.Clamp(Mathf.CeilToInt(arc / 6), 2, 64);
            var vertices = new Vector3[segments + 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * 3];
            for (var i = 0; i <= segments; i++)
            {
                var angle = (i / (float)segments - 0.5f) * arc * Mathf.Deg2Rad;
                vertices[i + 1] = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                uv[i + 1] = new Vector2(vertices[i + 1].x, vertices[i + 1].z);
                if (i == segments) continue;
                triangles[i * 3] = 0; triangles[i * 3 + 1] = i + 1; triangles[i * 3 + 2] = i + 2;
            }
            mesh = new Mesh { name = "Shared Hostile Sector " + arc, vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateBounds();
            _sectors.Add(arc, mesh);
            return mesh;
        }

        public void Tick(float time)
        {
            for (var i = _active.Count - 1; i >= 0; i--)
            {
                var mark = _active[i];
                var progress = (time - mark.createdAt) / mark.lifetime;
                if (mark.preview)
                {
                    var phase = Mathf.Repeat(time * 0.4f, 1);
                    var impact = mark.previewCyclesImpact && phase >= 0.65f;
                    progress = impact ? (phase - 0.65f) / 0.35f : Mathf.Min(0.98f, phase / 0.65f);
                    mark.tint.SetFloat("_Impact", impact ? 1 : 0);
                }
                if (progress >= 1 || (mark.follow != null && !mark.follow.gameObject.activeInHierarchy)) { Release(mark); continue; }
                if (mark.follow != null) mark.renderer.transform.position = mark.follow.position + Vector3.up * 0.09f;
                mark.tint.SetFloat("_Progress", Mathf.Clamp01(progress));
                mark.renderer.SetPropertyBlock(mark.tint);
            }
        }

        public void Release(Mark mark)
        {
            if (mark == null || !_active.Remove(mark)) return;
            // 场景卸载可以先销毁原生子对象，再调用 Arena/Codex 的 Dispose。
            if (mark.renderer == null) return;
            mark.renderer.gameObject.SetActive(false);
            _pool.Push(mark);
        }

        public void ReleaseFollowing(Transform owner)
        {
            for (var i = _active.Count - 1; i >= 0; i--)
                if (_active[i].follow == owner) Release(_active[i]);
        }

        public void Clear()
        {
            for (var i = _active.Count - 1; i >= 0; i--) Release(_active[i]);
            if (_sparks != null) _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void EmitFragments(Vector3 origin, float radius, Color color)
        {
            if (_sparks.particleCount > 480) return;
            if (!_sparks.isPlaying) _sparks.Play();
            for (var i = 0; i < 18; i++)
            {
                var angle = i * 2.399963f;
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                _sparks.Emit(new ParticleSystem.EmitParams
                {
                    position = origin + Vector3.up * 0.18f + radial * radius * 0.18f,
                    velocity = radial * (1.8f + i % 4) + Vector3.up * (1.7f + i % 3),
                    startSize = 0.34f + i % 3 * 0.09f, startLifetime = 0.25f + i % 4 * 0.08f,
                    startColor = i % 4 == 0 ? Palette.DangerHot : color, rotation = angle
                }, 1);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Clear();
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
            UnityEngine.Object.Destroy(_quad); UnityEngine.Object.Destroy(_shard);
            foreach (var mesh in _sectors.Values) UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(_material); UnityEngine.Object.Destroy(_particleMaterial);
        }
    }
}
