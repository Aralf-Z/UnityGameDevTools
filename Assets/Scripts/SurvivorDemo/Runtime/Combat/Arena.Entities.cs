using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private struct FrostZone { public Vector3 position; public float radius, createdAt, expiresAt, nextDamageAt, damageMultiplier, tickInterval; public Color color; public DebuffConfig[] debuffs; public RingEffect outer, middle, inner; public FrostVisual visual; }
        private sealed class Enemy
        {
            public Transform root, healthBar, bar;
            public Renderer body;
            public float bodyRestHeight;
            public string id;
            public int spawnWave;
            public int spawnVersion;
            public int combatTextIndex = -1;
            public SkillKind freezeSource, slowSource, bleedSource;
            public Vector3 knockbackVelocity, chargeDirection, previousPosition;
            public float sizeSample, radius, health, maxHealth, contactAt, orbitAt, frozenUntil, flashUntil, bleedUntil, nextBleedAt, bleedInterval, bleedPercent, slowUntil, slowMultiplier, knockbackDecay;
            public float chargeUntil, chargeSpeed, chargeDamage, guardUntil, damageReduction, hasteUntil, hasteMultiplier;
            public bool chargeHit;
            public EnemyCast cast;
            public List<EnemySkillState> skills = new();
        }
        private sealed class Projectile { public Transform root; public Renderer body; public Vector3 position, direction; public SkillKind source; public Enemy target; public int targetSpawnVersion; public float homingRange, explosionRadius, damageMultiplier, createdAt, life, speed; public DebuffConfig[] debuffs; public MissileVisual visual; public BoltVisual boltVisual; }
        private sealed class Gem { public Transform root; public int value; }
    }
}
