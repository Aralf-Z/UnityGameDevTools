using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        public int Spawn(EnemyKind kind, int count, ArenaPoint? location = null) => Spawn(kind.ToString(), count, location);

        public int Spawn(string id, int count, ArenaPoint? location = null)
        {
            var definition = _enemyCatalog.Get(id);
            count = Mathf.Clamp(count, 0, Mathf.Max(0, EnemyLimit - _enemies.Count));
            for (var i = 0; i < count; i++)
            {
                if (!_enemyPool.TryGetValue(id, out var pool)) _enemyPool[id] = pool = new Stack<Enemy>();
                var enemy = pool.Count > 0 ? pool.Pop() : CreateEnemy(id);
                enemy.spawnVersion++;
                enemy.sizeSample = (float)_random.NextDouble();
                ApplyEnemyAppearance(enemy, definition);
                var angle = (float)_random.NextDouble() * Mathf.PI * 2;
                var distance = location.HasValue ? 0.8f + i * 0.35f : Mathf.Lerp(_waves.spawnDistanceMin, _waves.spawnDistanceMax, (float)_random.NextDouble());
                var position = (location?.Position ?? PlayerPosition) + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * distance;
                enemy.root.position = Constrain(position, enemy.radius);
                enemy.spawnWave = Stats.Wave;
                enemy.health = enemy.maxHealth = definition.HealthAtWave(enemy.spawnWave);
                RefreshEnemyHealthBar(enemy);
                enemy.contactAt = enemy.orbitAt = enemy.frozenUntil = enemy.flashUntil = 0;
                enemy.bleedUntil = enemy.nextBleedAt = 0;
                enemy.slowUntil = 0;
                enemy.combatTextIndex = -1;
                enemy.slowMultiplier = 1;
                enemy.knockbackDecay = Parameters(SkillKind.Nova).knockbackDecay;
                enemy.knockbackVelocity = Vector3.zero;
                SynchronizeEnemySkills(enemy, definition, null, true);
                enemy.body.SetPropertyBlock(null);
                enemy.body.transform.localRotation = Quaternion.identity;
                enemy.root.gameObject.SetActive(true);
                _enemies.Add(enemy);
            }
            return count;
        }

        public int ClearEnemies(bool grantExperience = true)
        {
            var count = _enemies.Count;
            for (var i = _enemies.Count - 1; i >= 0; i--)
            {
                if (grantExperience) KillEnemy(i);
                else { var enemy = _enemies[i]; CancelEnemyCast(enemy); _enemySkillVisuals.ReleaseFollowing(enemy.root); enemy.root.gameObject.SetActive(false); _enemyPool[enemy.id].Push(enemy); _enemies.RemoveAt(i); }
            }
            return count;
        }

        private void TickEnemies(float dt)
        {
            _navigation.UpdateTarget(PlayerPosition);
            for (var i = _enemies.Count - 1; i >= 0; i--)
            {
                var enemy = _enemies[i];
                var delta = PlayerPosition - enemy.root.position;
                var frozen = Stats.Elapsed < enemy.frozenUntil;
                var knockedBack = enemy.knockbackVelocity.sqrMagnitude > 0.1f;
                var definition = _enemyCatalog.Get(enemy.id);
                var speed = definition.moveSpeed;
                if (Stats.Elapsed < enemy.slowUntil) speed *= enemy.slowMultiplier;
                if (Stats.Elapsed < enemy.hasteUntil) speed *= enemy.hasteMultiplier;
                var velocity = EnemyMovementDirection(definition, delta);
                if (Vector3.Dot(velocity, delta) > 0 && delta.sqrMagnitude > 4) velocity = _navigation.Direction(enemy.root.position, PlayerPosition);
                for (var j = Mathf.Max(0, i - 8); j < i; j++)
                {
                    var away = enemy.root.position - _enemies[j].root.position;
                    if (away.sqrMagnitude > 0.001f && away.sqrMagnitude < 1.8f) velocity += away.normalized * 0.7f;
                }
                var movement = frozen || knockedBack ? Vector3.zero : Vector3.ClampMagnitude(velocity, 1) * speed;
                if (enemy.cast != null) movement = Vector3.zero;
                if (!frozen && !knockedBack && Stats.Elapsed < enemy.chargeUntil) movement = enemy.chargeDirection * enemy.chargeSpeed;
                enemy.previousPosition = enemy.root.position;
                enemy.root.position = Constrain(enemy.root.position + (movement + enemy.knockbackVelocity) * dt, enemy.radius);
                enemy.knockbackVelocity *= Mathf.Exp(-enemy.knockbackDecay * dt);
                if (!frozen && !knockedBack && delta.sqrMagnitude > 0.01f) enemy.body.transform.rotation = Quaternion.LookRotation(delta);
                // 只做轻微呼吸/悬浮；不增加骨骼、组件或每帧分配，冰冻时停住。
                if (!frozen)
                {
                    var phase = Stats.Elapsed * 3 + enemy.sizeSample * Mathf.PI * 2;
                    var amplitude = definition.archetype == "Ranged" ? 0.045f : 0.012f;
                    enemy.body.transform.localPosition = Vector3.up * (enemy.bodyRestHeight + (Mathf.Sin(phase) + 1) * amplitude);
                }
                if (Stats.Elapsed >= enemy.flashUntil)
                {
                    if (frozen) { _flash.SetColor("_Color", Palette.Frost); enemy.body.SetPropertyBlock(_flash); }
                    else enemy.body.SetPropertyBlock(null);
                }
                if (frozen || knockedBack) { CancelEnemyCast(enemy); enemy.chargeUntil = 0; continue; }
                TickEnemyAbilities(enemy, definition);
                if (HasEnded) return;
                if (delta.sqrMagnitude < (enemy.radius + 0.65f) * (enemy.radius + 0.65f) && Stats.Elapsed >= enemy.contactAt)
                {
                    enemy.contactAt = Stats.Elapsed + definition.contactInterval;
                    HurtPlayer(definition.contactDamage);
                    if (HasEnded) return;
                }
            }
        }

    }
}
