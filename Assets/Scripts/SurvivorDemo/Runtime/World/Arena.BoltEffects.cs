using UnityEngine;
using UnityEngine.Pool;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private ObjectPool<BoltVisual> _boltVisualPool;

        private void StartBoltVisual(Projectile projectile, Color color)
        {
            _boltVisualPool ??= new ObjectPool<BoltVisual>(CreateBoltVisual, actionOnRelease: visual => visual.root.gameObject.SetActive(false),
                actionOnDestroy: visual => Destroy(visual.root.gameObject), defaultCapacity: 24, maxSize: 96);
            if (_boltVisualPool.CountActive >= 96) return;
            projectile.boltVisual = _boltVisualPool.Get();
            TintBoltVisual(projectile.boltVisual, color);
            projectile.boltVisual.root.gameObject.SetActive(true);
            UpdateBoltVisual(projectile);
        }

        private BoltVisual CreateBoltVisual()
        {
            var root = new GameObject("Arrow Air Wake").transform;
            root.SetParent(_world, false);
            var halo = SkillLine("Bolt Halo", root, 2);
            var core = SkillLine("Bolt Core", root, 2);
            halo.startWidth = 0.045f; halo.endWidth = 0;
            core.startWidth = 0.018f; core.endWidth = 0;
            return new BoltVisual { root = root, halo = halo, core = core };
        }

        private static void TintBoltVisual(BoltVisual visual, Color color)
        {
            visual.halo.startColor = Palette.Alpha(color, 0.25f); visual.halo.endColor = Palette.Alpha(color, 0);
            visual.core.startColor = Palette.Alpha(Palette.Light, 0.45f); visual.core.endColor = Palette.Alpha(color, 0);
        }

        private void UpdateBoltVisual(Projectile projectile)
        {
            var visual = projectile.boltVisual;
            if (visual == null) return;
            visual.root.SetPositionAndRotation(projectile.root.position, Quaternion.LookRotation(projectile.direction));
            var length = Mathf.Min(1.3f, projectile.speed * Mathf.Min(0.075f, Stats.Elapsed - projectile.createdAt));
            visual.halo.SetPosition(0, Vector3.back * 0.48f); visual.halo.SetPosition(1, Vector3.back * (0.48f + length));
            visual.core.SetPosition(0, Vector3.back * 0.48f); visual.core.SetPosition(1, Vector3.back * (0.48f + length * 0.75f));
        }

        private void EmitArrowImpact(Vector3 position, Vector3 direction, Color color)
        {
            var side = Vector3.Cross(Vector3.up, direction);
            for (var i = 0; i < 5; i++)
            {
                var spread = (i - 2) * 0.4f;
                var velocity = -direction * 1.4f + side * spread + Vector3.up * (0.4f + i * 0.15f);
                EmitAccentParticle(position, velocity, Color.Lerp(color, Palette.Light, 0.35f), 0.055f, 0.18f);
            }
        }

        private void ReleaseProjectileVisuals(Projectile projectile)
        {
            ReleaseMissileVisual(projectile);
            if (projectile.boltVisual == null) return;
            _boltVisualPool.Release(projectile.boltVisual);
            projectile.boltVisual = null;
        }

        private sealed class BoltVisual
        {
            public Transform root;
            public LineRenderer halo, core;
        }
    }
}
