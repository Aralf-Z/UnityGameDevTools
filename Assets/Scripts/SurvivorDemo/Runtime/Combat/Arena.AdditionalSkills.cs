using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private const float MISSILE_LAUNCH_INTERVAL = 0.12f;

        private readonly List<DamageZone> _damageZones = new();
        private readonly Queue<Vector3> _pendingMissileDirections = new();
        private float _nextMissileLaunchAt;

        private float AutoCastRange(SkillKind skill)
        {
            var stats = Parameters(skill);
            return skill == SkillKind.Missile || skill == SkillKind.Venom ? stats.targetRange : stats.radius;
        }

        private Enemy NearestEnemy(Vector3 origin, float radius, HashSet<Enemy> excluded = null)
        {
            Enemy nearest = null;
            var distance = radius * radius;
            foreach (var enemy in _enemies)
            {
                if (enemy.health <= 0) continue;
                if (excluded != null && excluded.Contains(enemy)) continue;
                var next = (enemy.root.position - origin).sqrMagnitude;
                if (next > distance) continue;
                nearest = enemy;
                distance = next;
            }
            return nearest;
        }

        private bool CastLightning()
        {
            var stats = Parameters(SkillKind.Lightning);
            var origin = PlayerPosition;
            var hit = new HashSet<Enemy>();
            for (var i = 0; i < stats.projectileCount; i++)
            {
                var target = NearestEnemy(origin, stats.radius, hit);
                if (target == null) break;
                hit.Add(target);
                EmitLightningArc(origin + Vector3.up, target.root.position + Vector3.up, stats.color);
                origin = target.root.position;
                ApplyDebuffs(target, stats.debuffs, SkillKind.Lightning);
                Burst(origin, 1.1f, stats.color, 0.2f);
                EmitAccentParticles(origin + Vector3.up, stats.color, 9, 0.15f, 3);
                DamageEnemy(_enemies.IndexOf(target), stats.damageMultiplier * Stats.BaseDamage);
            }
            if (hit.Count > 0) PlayTone(0);
            return hit.Count > 0;
        }

        private bool CastDamageZone(SkillKind skill, bool followsPlayer)
        {
            if (_damageZones.Count >= 32) return false;
            var stats = Parameters(skill);
            var origin = PlayerPosition;
            if (!followsPlayer)
            {
                var target = NearestEnemy(origin, stats.targetRange);
                if (target == null) return false;
                origin = target.root.position;
            }
            var zone = new DamageZone
            {
                source = skill,
                position = origin,
                followsPlayer = followsPlayer,
                createdAt = Stats.Elapsed,
                expiresAt = Stats.Elapsed + stats.duration,
                nextDamageAt = Stats.Elapsed,
                stats = stats,
                ring = Burst(origin, stats.radius, Palette.Alpha(stats.color, 0.65f), stats.duration, true)
            };
            _damageZones.Add(zone);
            zone.visual = GetZoneVisual();
            UpdateZoneVisual(zone, true);
            EmitAccentParticles(origin + Vector3.up * 0.2f, stats.color, 24, stats.radius * 0.55f, followsPlayer ? 1.8f : 0.6f);
            PlayTone(0);
            return true;
        }

        private void TickDamageZones()
        {
            for (var i = _damageZones.Count - 1; i >= 0; i--)
            {
                var zone = _damageZones[i];
                if (Stats.Elapsed >= zone.expiresAt || !HasSkill(zone.source))
                {
                    RecycleRing(zone.ring);
                    ReleaseZoneVisual(zone);
                    _damageZones.RemoveAt(i);
                    continue;
                }
                if (zone.followsPlayer) zone.position = PlayerPosition;
                if (zone.ring != null) zone.ring.line.transform.position = zone.position + Vector3.up * 0.08f;
                UpdateZoneVisual(zone);
                if (Stats.Elapsed < zone.nextDamageAt) continue;
                zone.nextDamageAt = Stats.Elapsed + zone.stats.tickInterval;
                DamageArea(zone.position, zone.stats, zone.source, zone.expiresAt);
            }
        }

        private void DamageArea(Vector3 origin, SkillStats stats, SkillKind source, float expiresAt = float.PositiveInfinity)
        {
            for (var i = _enemies.Count - 1; i >= 0; i--)
            {
                var enemy = _enemies[i];
                if ((enemy.root.position - origin).sqrMagnitude > stats.radius * stats.radius) continue;
                ApplyDebuffs(enemy, stats.debuffs, source, expiresAt);
                if (stats.damageMultiplier > 0) DamageEnemy(i, stats.damageMultiplier * Stats.BaseDamage);
            }
        }

        private bool FireMissiles()
        {
            var stats = Parameters(SkillKind.Missile);
            var target = NearestEnemy(PlayerPosition, stats.targetRange);
            var capacity = 220 - _projectiles.Count - _pendingMissileDirections.Count;
            if (capacity <= 0) return false;
            var count = Mathf.Min(stats.projectileCount, capacity);
            var forward = _facing;
            if (target != null)
            {
                var toTarget = target.root.position - PlayerPosition;
                if (toTarget.sqrMagnitude > 0.001f) forward = toTarget.normalized;
            }
            var span = Mathf.Min(180f, (count - 1) * 30f);
            var step = count > 1 ? span / (count - 1) : 0;
            for (var i = 0; i < count; i++)
            {
                // 正向 Y 轴旋转从俯视角看为顺时针. 每轮固定基准朝向, 不随目标移动重算角度.
                var angle = -span * 0.5f + i * step;
                _pendingMissileDirections.Enqueue(Quaternion.Euler(0, angle, 0) * forward);
            }
            TickMissileLaunches();
            return true;
        }

        private void TickMissileLaunches()
        {
            if (_pendingMissileDirections.Count == 0) return;

            if (!HasSkill(SkillKind.Missile)) { ClearMissileLaunches(); return; }

            if (Stats.Elapsed < _nextMissileLaunchAt || _projectiles.Count >= 220) return;

            var stats = Parameters(SkillKind.Missile);
            var direction = _pendingMissileDirections.Dequeue();
            LaunchMissile(direction, stats);
            _nextMissileLaunchAt = Stats.Elapsed + MISSILE_LAUNCH_INTERVAL;
        }

        private void LaunchMissile(Vector3 direction, SkillStats stats)
        {
            var projectile = _projectilePool.Count > 0 ? _projectilePool.Pop() : CreateProjectile();
            projectile.source = SkillKind.Missile;
            projectile.target = null;
            projectile.targetSpawnVersion = 0;
            projectile.homingRange = stats.homingRange;
            projectile.position = PlayerPosition;
            projectile.direction = direction;
            projectile.damageMultiplier = stats.damageMultiplier;
            projectile.explosionRadius = stats.radius;
            projectile.createdAt = Stats.Elapsed;
            projectile.life = stats.projectileLifetime;
            projectile.speed = stats.projectileSpeed;
            projectile.debuffs = stats.debuffs;
            projectile.body.sharedMaterial = MaterialFor(stats.color);
            projectile.root.position = PlayerPosition + Vector3.up * 0.9f;
            projectile.root.rotation = Quaternion.LookRotation(projectile.direction);
            projectile.root.gameObject.SetActive(true);
            StartMissileVisual(projectile, stats.color);
            _projectiles.Add(projectile);
            PlayTone(0);
        }

        private void ClearMissileLaunches()
        {
            _pendingMissileDirections.Clear();
            _nextMissileLaunchAt = 0;
        }

        private void ExplodeMissile(Projectile projectile)
        {
            var stats = Parameters(SkillKind.Missile).Copy();
            stats.damageMultiplier = projectile.damageMultiplier;
            stats.radius = projectile.explosionRadius;
            stats.debuffs = projectile.debuffs;
            DamageArea(projectile.position, stats, SkillKind.Missile);
            Burst(projectile.position, stats.radius, stats.color, 0.35f);
            EmitMissileImpact(projectile.position, stats.radius, stats.color);
        }

        private sealed class DamageZone
        {
            public SkillKind source;
            public Vector3 position;
            public bool followsPlayer;
            public float createdAt, expiresAt, nextDamageAt;
            public SkillStats stats;
            public RingEffect ring;
            public ZoneVisual visual;
        }
    }
}
