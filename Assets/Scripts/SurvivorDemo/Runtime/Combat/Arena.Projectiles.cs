using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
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
                projectile.body.sharedMaterial = MaterialFor(stats.color);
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

        private void TickProjectiles(float dt)
        {
            for (var i = _projectiles.Count - 1; i >= 0; i--)
            {
                var projectile = _projectiles[i];
                if (projectile.source == SkillKind.Missile && projectile.target != null && _enemies.Contains(projectile.target))
                {
                    var targetDirection = projectile.target.root.position - projectile.position;
                    if (targetDirection.sqrMagnitude > 0.001f) projectile.direction = targetDirection.normalized;
                }
                var before = projectile.position;
                projectile.position += projectile.direction * projectile.speed * dt;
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
                        EmitAccentParticles(before + along * segment + Vector3.up * 0.9f, Parameters(SkillKind.Bolt).color, 6, 0.1f, 2);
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
                    enemy.orbitAt = Stats.Elapsed + stats.hitInterval;
                    ApplyDebuffs(enemy, stats.debuffs, SkillKind.Orbit);
                    EmitAccentParticles(enemy.root.position + Vector3.up * stats.orbitHeight, stats.color, 5, 0.2f, 1.8f);
                    DamageEnemy(i, stats.damageMultiplier * Stats.BaseDamage);
                    break;
                }
            }
        }

    }
}
