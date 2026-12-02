using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private void ApplyDebuffs(Enemy enemy, DebuffConfig[] debuffs, SkillKind source, float expiresAt = float.PositiveInfinity)
        {
            foreach (var debuff in debuffs)
            {
                if (!debuff.enabled) continue;
                var until = Mathf.Min(expiresAt, Stats.Elapsed + debuff.duration);
                if (debuff.type == "Freeze" && until >= enemy.frozenUntil) { enemy.frozenUntil = until; enemy.freezeSource = source; }
                else if (debuff.type == "Slow")
                {
                    enemy.slowUntil = Mathf.Max(enemy.slowUntil, until);
                    enemy.slowMultiplier = debuff.moveSpeedMultiplier;
                    enemy.slowSource = source;
                }
                else if (debuff.type == "Bleed")
                {
                    if (Stats.Elapsed >= enemy.bleedUntil) enemy.nextBleedAt = Stats.Elapsed + debuff.tickInterval;
                    enemy.bleedUntil = Mathf.Max(enemy.bleedUntil, until);
                    enemy.bleedInterval = debuff.tickInterval;
                    enemy.bleedPercent = debuff.currentHealthPercent;
                    enemy.bleedSource = source;
                }
            }
        }

        private void TickBleeding()
        {
            for (var i = _enemies.Count - 1; i >= 0; i--)
            {
                var enemy = _enemies[i];
                while (enemy.nextBleedAt > 0 && enemy.nextBleedAt <= Stats.Elapsed + 0.0001f && enemy.nextBleedAt <= enemy.bleedUntil + 0.0001f)
                {
                    enemy.nextBleedAt += enemy.bleedInterval;
                    DamageEnemy(i, enemy.health * enemy.bleedPercent);
                    if (enemy.health <= 0) break;
                }
                if (Stats.Elapsed >= enemy.bleedUntil) enemy.nextBleedAt = 0;
            }
        }

        private void DamageEnemy(int index, float damage)
        {
            var enemy = _enemies[index];
            if (Stats.Elapsed < enemy.guardUntil) damage *= 1 - enemy.damageReduction;
            EmitEnemyDamage(enemy, Mathf.Min(damage, enemy.health));
            enemy.health -= damage;
            enemy.flashUntil = Stats.Elapsed + 0.08f;
            _flash.SetColor("_Color", Palette.Text);
            enemy.body.SetPropertyBlock(_flash);
            if (enemy.health <= 0) KillEnemy(index);
        }

        private void KillEnemy(int index)
        {
            var enemy = _enemies[index];
            CancelEnemyCast(enemy);
            _enemySkillVisuals.ReleaseFollowing(enemy.root);
            var definition = _enemyCatalog.Get(enemy.id);
            var experience = definition.experience;
            EmitCombatText(enemy.root.position + Vector3.up * 2.6f, definition.score, 1);
            if (_gems.Count >= 512) _gems[_gems.Count - 1].value += experience;
            else
            {
                var gem = _gemPool.Count > 0 ? _gemPool.Pop() : CreateGem();
                gem.root.position = enemy.root.position + Vector3.up * 0.3f;
                gem.value = experience;
                gem.root.gameObject.SetActive(true);
                _gems.Add(gem);
            }
            enemy.root.gameObject.SetActive(false);
            _enemyPool[enemy.id].Push(enemy);
            _enemies.RemoveAt(index);
            Stats.Kills++;
            Stats.Score = Math.Min(long.MaxValue - definition.score, Stats.Score) + definition.score;
        }

        private void TickGems(float dt)
        {
            for (var i = _gems.Count - 1; i >= 0; i--)
            {
                var gem = _gems[i];
                var target = PlayerPosition + Vector3.up * 0.4f;
                var distance = (gem.root.position - target).sqrMagnitude;
                if (distance < 25) gem.root.position = Vector3.MoveTowards(gem.root.position, target, (6 + Stats.Level * 0.3f) * dt);
                gem.root.Rotate(0, 90 * dt, 0);
                if (distance > 0.8f) continue;
                AddExperience(gem.value);
                gem.root.gameObject.SetActive(false);
                _gemPool.Push(gem);
                _gems.RemoveAt(i);
                PlayTone(4);
                if (IsChoosingReward) return;
            }
        }

    }
}
