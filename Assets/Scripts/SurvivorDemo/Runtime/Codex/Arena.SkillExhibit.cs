using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        /// <summary>仅复用视觉工厂的禁用宿主；不 Initialize、不注册 Instance、不执行战斗。</summary>
        internal sealed class SkillExhibit : IDisposable
        {
            private readonly Arena _host;
            private readonly SkillKind _kind;
            private readonly SkillStats _stats;
            private readonly List<MissileVisual> _missiles = new();
            private readonly ArcVisual _lightning;
            private readonly DamageZone _zone;
            private FrostZone _frost;
            private readonly int _layer;
            private bool _disposed;

            internal SkillExhibit(Transform parent, SkillKind kind, SkillStats stats, EnemyVisuals characters, int layer)
            {
                _kind = kind; _stats = stats; _layer = layer;
                var root = new GameObject("Live Skill Appearance / " + kind);
                root.transform.SetParent(parent, false);
                _host = root.AddComponent<Arena>();
                _host.enabled = false;
                _host._world = root.transform;
                _host._surfacePrototype = Resources.Load<Material>("SurvivorDemo/Surface");
                _host._flash = new MaterialPropertyBlock();
                if (kind == SkillKind.Nova || kind == SkillKind.Orbit || kind == SkillKind.Dash)
                {
                    _host._playerBody = characters.CreatePlayer(root.transform, layer).transform;
                    _host._playerBody.localRotation = Quaternion.Euler(0, 145, 0);
                    _host.Shape("Player Marker", PrimitiveType.Cylinder, root.transform, Vector3.up * 0.035f,
                        new Vector3(1.25f, 0.025f, 1.25f), Palette.Shadow);
                }
                switch (kind)
                {
                    case SkillKind.Bolt:
                    case SkillKind.Missile:
                        for (var i = 0; i < Mathf.Clamp(stats.projectileCount, 1, 24); i++)
                        {
                            var position = new Vector3((i - (Mathf.Min(stats.projectileCount, 24) - 1) * 0.5f) * 0.85f, 0.9f, 0);
                            if (kind == SkillKind.Missile)
                            {
                                var missile = _host.CreateMissileVisual();
                                _host.TintMissileVisual(missile, stats.color);
                                missile.root.localPosition = position;
                                missile.root.localRotation = Quaternion.Euler(0, 145, 0);
                                var wake = _host.SkillLine("Exhaust Display", missile.root, 2);
                                wake.SetPosition(0, Vector3.back * 0.5f); wake.SetPosition(1, Vector3.back * 1.8f);
                                wake.startWidth = 0.22f; wake.endWidth = 0;
                                wake.startColor = stats.color; wake.endColor = Palette.Alpha(stats.color, 0);
                                _missiles.Add(missile);
                            }
                            else
                            {
                                var head = characters.CreateArrow(root.transform, layer);
                                characters.TintArrow(head, stats.color);
                                head.transform.localPosition = position;
                                head.transform.localRotation = Quaternion.Euler(0, 145, 0);
                                var bolt = _host.CreateBoltVisual();
                                TintBoltVisual(bolt, stats.color);
                                bolt.root.localPosition = position;
                                bolt.root.localRotation = head.transform.localRotation;
                                bolt.halo.SetPosition(0, Vector3.back * 0.48f); bolt.halo.SetPosition(1, Vector3.back * 1.5f);
                                bolt.core.SetPosition(0, Vector3.back * 0.48f); bolt.core.SetPosition(1, Vector3.back * 1.2f);
                            }
                        }
                        break;
                    case SkillKind.Orbit:
                        for (var i = 0; i < Mathf.Clamp(stats.orbiterCount, 1, 24); i++)
                        {
                            _host.CreateOrbitBlade(stats.color);
                            _host.TintOrbitBlade(i, stats.color);
                            _host.SetOrbitBladeVisible(i, true);
                            _host._bladeVisuals[i].trail.emitting = false;
                        }
                        break;
                    case SkillKind.Nova:
                        _host.EmitNovaVisual(root.transform.position, stats.radius, stats.color);
                        break;
                    case SkillKind.Frost:
                        _frost = new FrostZone { radius = stats.radius, color = stats.color, createdAt = -1, expiresAt = 1000, visual = _host.GetFrostVisual() };
                        break;
                    case SkillKind.Flame:
                    case SkillKind.Venom:
                        _zone = new DamageZone { source = kind, stats = stats, createdAt = -1, expiresAt = 1000, visual = _host.GetZoneVisual() };
                        break;
                    case SkillKind.Lightning:
                        _lightning = _host.CreateArcVisual();
                        _lightning.from = Vector3.up * 3.2f; _lightning.to = Vector3.up * 0.15f;
                        _lightning.color = stats.color;
                        break;
                    case SkillKind.Dash:
                        for (var i = 0; i < 3; i++)
                        {
                            _host.EmitDashGhost(stats.color);
                            var ghost = _host._dashGhosts[i];
                            ghost.root.localPosition = Vector3.back * ((i + 1) * 0.65f);
                        }
                        break;
                }
                Tick(0, 0);
                foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
            }

            internal void Tick(float time, float deltaTime)
            {
                if (_disposed || _host == null) return;
                _host.Stats.Elapsed = time;
                var origin = _host._world.position;
                switch (_kind)
                {
                    case SkillKind.Nova:
                        _host.Stats.Elapsed = 0.09f + Mathf.PingPong(time * 0.2f, 0.34f);
                        _host.TickNovaVisuals();
                        break;
                    case SkillKind.Orbit:
                        for (var i = 0; i < _host._bladeVisuals.Count; i++)
                        {
                            var angle = time * 1.6f + i * Mathf.PI * 2 / _host._bladeVisuals.Count;
                            var blade = _host._bladeVisuals[i].root;
                            blade.localPosition = new Vector3(Mathf.Cos(angle) * _stats.radius, _stats.orbitHeight, Mathf.Sin(angle) * _stats.radius);
                            blade.localRotation = Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0);
                        }
                        break;
                    case SkillKind.Frost:
                        _frost.position = origin;
                        _host.UpdateFrostVisual(_frost);
                        break;
                    case SkillKind.Flame:
                    case SkillKind.Venom:
                        _zone.position = origin;
                        _host.UpdateZoneVisual(_zone);
                        break;
                    case SkillKind.Lightning:
                        _lightning.createdAt = time - 0.025f;
                        _host.UpdateLightningArc(_lightning);
                        break;
                    case SkillKind.Missile:
                        foreach (var missile in _missiles) missile.exhaust.transform.localScale = new Vector3(0.2f, 0.2f, 0.42f + Mathf.Sin(time * 12) * 0.10f);
                        break;
                    case SkillKind.Dash:
                        for (var i = 0; i < _host._dashGhosts.Count; i++)
                        {
                            var ghost = _host._dashGhosts[i];
                            ghost.tint.SetColor("_Color", Palette.Alpha(_stats.color, (0.32f - i * 0.07f) * (0.85f + Mathf.Sin(time * 5) * 0.15f)));
                            ghost.renderer.SetPropertyBlock(ghost.tint);
                        }
                        break;
                }
                if (_host._skillSparks != null && deltaTime > 0) _host._skillSparks.Simulate(Mathf.Min(deltaTime, 0.1f), true, false);
                if (_host._skillSparks != null) _host._skillSparks.gameObject.layer = _layer;
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                // 不调用完整世界清理；展台只拥有这些视觉资源，也可能已被场景卸载。
                foreach (var material in _host._materials) Destroy(material);
                foreach (var mesh in new[] { _host._orbitBladeMesh, _host._novaWaveMesh, _host._frostCrackMesh, _host._skillDiscMesh }) if (mesh != null) Destroy(mesh);
                if (_host._skillParticleTexture != null) Destroy(_host._skillParticleTexture);
                _host._lifetime.Dispose();
                if (_host != null) Destroy(_host.gameObject);
            }
        }
    }
}
