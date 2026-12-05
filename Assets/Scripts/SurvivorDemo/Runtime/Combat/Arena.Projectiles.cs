using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private static Vector3 MissileCurveTangent(Vector3 first, Vector3 middle, Vector3 last, float t)
        {
            var inverse = 1 - t;
            return 3 * (inverse * inverse * first + 2 * inverse * t * middle + t * t * last);
        }

        // 三点高斯积分估算弧长, 以配置速度推进曲线, 避免转弯时明显减速.
        private static float MissileCurveLength(Vector3 first, Vector3 middle, Vector3 last, float t)
        {
            var early = MissileCurveTangent(first, middle, last, t * 0.112701665f).magnitude;
            var center = MissileCurveTangent(first, middle, last, t * 0.5f).magnitude;
            var late = MissileCurveTangent(first, middle, last, t * 0.887298335f).magnitude;
            return t * (early * (5f / 18) + center * (4f / 9) + late * (5f / 18));
        }

        private static float MissileCurveProgress(Vector3 first, Vector3 middle, Vector3 last, float distance)
        {
            var initialSpeed = Mathf.Max(0.0001f, 3 * first.magnitude);
            var t = Mathf.Clamp01(distance / initialSpeed);
            for (var i = 0; i < 4; i++)
            {
                var length = MissileCurveLength(first, middle, last, t);
                var speed = MissileCurveTangent(first, middle, last, t).magnitude;
                if (speed < 0.0001f) break;
                t = Mathf.Clamp01(t + (distance - length) / speed);
            }
            return t;
        }

        private void TickBoltFollowUp()
        {
            if (_boltFollowUpAt < 0 || Stats.Elapsed < _boltFollowUpAt) return;
            _boltFollowUpAt = -1;
            if (_boltVolleysRemaining <= 0 || SkillLevel(SkillKind.Bolt) == 0) return;
            _boltVolleysRemaining--;
            FireBolts(_boltFollowUpBurst, true);
            if (_boltVolleysRemaining > 0) _boltFollowUpAt = Stats.Elapsed + Parameters(SkillKind.Bolt).volleyInterval;
        }

        private void FireBolts(bool burst, bool followUp = false)
        {
            if (SkillLevel(SkillKind.Bolt) == 0 || _projectiles.Count >= 220) return;
            var stats = Parameters(SkillKind.Bolt);
            Enemy nearest = null;
            var best = stats.radius * stats.radius;
            foreach (var enemy in _enemies)
            {
                var distance = (enemy.root.position - PlayerPosition).sqrMagnitude;
                if (distance < best) { best = distance; nearest = enemy; }
            }
            if (nearest == null && !burst && !followUp) return;
            var direction = nearest != null ? (nearest.root.position - PlayerPosition).normalized : followUp ? _boltFollowUpDirection : _facing;
            var count = Mathf.Min(220 - _projectiles.Count, stats.projectileCount);
            for (var i = 0; i < count; i++)
            {
                var projectile = _projectilePool.Count > 0 ? _projectilePool.Pop() : CreateProjectile();
                projectile.direction = Quaternion.Euler(0, (i - (count - 1) / 2f) * stats.projectileSpread, 0) * direction;
                projectile.position = PlayerPosition;
                projectile.damageMultiplier = stats.damageMultiplier;
                projectile.source = SkillKind.Bolt;
                projectile.target = null;
                projectile.explosionRadius = 0;
                projectile.createdAt = Stats.Elapsed;
                projectile.life = stats.projectileLifetime;
                projectile.speed = stats.projectileSpeed;
                projectile.debuffs = stats.debuffs;
                _enemyVisuals.TintArrow(projectile.body, stats.color);
                projectile.root.position = PlayerPosition + Vector3.up * 0.9f;
                projectile.root.rotation = Quaternion.LookRotation(projectile.direction);
                projectile.root.gameObject.SetActive(true);
                StartBoltVisual(projectile, stats.color);
                _projectiles.Add(projectile);
            }
            if (count > 0) EmitAccentParticles(PlayerPosition + Vector3.up * 0.9f + direction * 0.5f, stats.color, 3, 0.05f, 0.6f);
            if (!followUp)
            {
                _boltVolleysRemaining = stats.volleyCount - 1;
                _boltFollowUpAt = _boltVolleysRemaining > 0 ? Stats.Elapsed + stats.volleyInterval : -1;
                _boltFollowUpBurst = burst;
                _boltFollowUpDirection = direction;
            }
            if (burst) PlayTone(0);
        }

        // 存活目标保持锁定. 代次避免敌人被对象池复用后沿用旧锁定, 寻敌以导弹自身为中心.
        private void UpdateMissileTarget(Projectile projectile)
        {
            var target = projectile.target;
            if (target != null && target.spawnVersion == projectile.targetSpawnVersion && target.health > 0 && _enemies.Contains(target)) return;

            projectile.target = NearestEnemy(projectile.position, projectile.homingRange);
            if (projectile.target != null) projectile.targetSpawnVersion = projectile.target.spawnVersion;
        }

        // 每个物理帧以当前位置和速度方向构造短曲线, 起点切线连续, 不再沿用发射时的控制点.
        private void MoveMissileAlongCurve(Projectile projectile, float dt)
        {
            var start = projectile.position;
            var end = projectile.target.root.position;
            var toTarget = end - start;
            var distance = toTarget.magnitude;
            var travel = projectile.speed * dt;
            if (distance <= travel) { projectile.position = end; return; }

            var forward = toTarget / distance;
            var reach = Mathf.Min(distance * 0.5f, projectile.speed * 0.35f);
            var control = start + projectile.direction * reach;
            var behind = Mathf.Max(0, -Vector3.Dot(projectile.direction, forward));
            var turn = Vector3.Cross(Vector3.up, projectile.direction) * reach * behind;
            var controlEnd = end - forward * reach * 0.5f + turn;
            var t = MissileCurveProgress(control - start, controlEnd - control, end - controlEnd, travel);
            var first = Vector3.Lerp(start, control, t);
            var second = Vector3.Lerp(control, controlEnd, t);
            var third = Vector3.Lerp(controlEnd, end, t);
            var before = Vector3.Lerp(first, second, t);
            var after = Vector3.Lerp(second, third, t);
            projectile.position = Vector3.Lerp(before, after, t);
            var tangent = after - before;
            if (tangent.sqrMagnitude > 0.000001f) projectile.direction = tangent.normalized;
        }

        private void TickProjectiles(float dt, bool missilesOnly = false)
        {
            for (var i = _projectiles.Count - 1; i >= 0; i--)
            {
                var projectile = _projectiles[i];
                var missile = projectile.source == SkillKind.Missile;
                if (missile != missilesOnly) continue;
                if (missile) UpdateMissileTarget(projectile);
                var before = projectile.position;
                if (missile && projectile.target != null)
                {
                    MoveMissileAlongCurve(projectile, dt);
                }
                else
                {
                    projectile.position += projectile.direction * projectile.speed * dt;
                }
                projectile.life -= dt;
                var hit = false;
                for (var j = _enemies.Count - 1; j >= 0; j--)
                {
                    var segment = projectile.position - before;
                    var along = Mathf.Clamp01(Vector3.Dot(_enemies[j].root.position - before, segment) / Mathf.Max(0.0001f, segment.sqrMagnitude));
                    if ((_enemies[j].root.position - (before + along * segment)).sqrMagnitude > Mathf.Pow(_enemies[j].radius + 0.3f, 2)) continue;
                    if (projectile.source == SkillKind.Missile)
                    {
                        projectile.position = before + along * segment;
                        ExplodeMissile(projectile);
                    }
                    else
                    {
                        EmitArrowImpact(before + along * segment + Vector3.up * 0.9f, projectile.direction, Parameters(SkillKind.Bolt).color);
                        ApplyDebuffs(_enemies[j], projectile.debuffs, projectile.source);
                        DamageEnemy(j, projectile.damageMultiplier * Stats.BaseDamage);
                    }
                    hit = true;
                    break;
                }
                projectile.root.position = projectile.position + Vector3.up * 0.9f;
                if (projectile.source == SkillKind.Missile) UpdateMissileVisual(projectile);
                else UpdateBoltVisual(projectile);
                if (projectile.source == SkillKind.Missile && !hit && projectile.life <= 0) ExplodeMissile(projectile);
                if (!hit && projectile.life > 0) continue;
                ReleaseProjectileVisuals(projectile);
                projectile.root.gameObject.SetActive(false);
                _projectilePool.Push(projectile);
                _projectiles.RemoveAt(i);
            }
        }

        private void TickOrbiters()
        {
            var stats = Parameters(SkillKind.Orbit);
            var count = stats.orbiterCount;
            for (var i = 0; i < _orbiters.Length; i++)
            {
                SetOrbitBladeVisible(i, AutoAttack && SkillLevel(SkillKind.Orbit) > 0 && i < count);
                if (i >= count) continue;
                var angle = Stats.Elapsed * stats.orbitSpeed + i * Mathf.PI * 2 / count;
                _orbiters[i].position = PlayerPosition + new Vector3(Mathf.Cos(angle) * stats.radius, stats.orbitHeight, Mathf.Sin(angle) * stats.radius);
                _orbiters[i].Rotate(0, stats.bladeRotationSpeed * Time.deltaTime, 0);
            }
            if (!AutoAttack || SkillLevel(SkillKind.Orbit) == 0) return;
            for (var i = _enemies.Count - 1; i >= 0; i--)
            {
                var enemy = _enemies[i];
                if (Stats.Elapsed < enemy.orbitAt) continue;
                for (var j = 0; j < count; j++)
                {
                    var difference = _orbiters[j].position - enemy.root.position;
                    difference.y = 0;
                    if (difference.sqrMagnitude > Mathf.Pow(enemy.radius + 0.6f, 2)) continue;
                    enemy.orbitAt = Stats.Elapsed + stats.hitInterval * CooldownMultiplier;
                    ApplyDebuffs(enemy, stats.debuffs, SkillKind.Orbit);
                    EmitAccentParticles(enemy.root.position + Vector3.up * stats.orbitHeight, stats.color, 5, 0.2f, 1.8f);
                    DamageEnemy(i, stats.damageMultiplier * Stats.BaseDamage);
                    break;
                }
            }
        }

    }
}
