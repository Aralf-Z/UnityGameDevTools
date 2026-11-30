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
            var root = new GameObject("Energy Bolt Wake").transform;
            root.SetParent(_world, false);
            var halo = SkillLine("Bolt Halo", root, 2);
            var core = SkillLine("Bolt Core", root, 2);
            halo.startWidth = 0.28f; halo.endWidth = 0;
            core.startWidth = 0.1f; core.endWidth = 0;
            return new BoltVisual { root = root, halo = halo, core = core };
        }

        private static void TintBoltVisual(BoltVisual visual, Color color)
        {
            visual.halo.startColor = Palette.Alpha(color, 0.65f); visual.halo.endColor = Palette.Alpha(color, 0);
            visual.core.startColor = Color.Lerp(color, Palette.Light, 0.7f); visual.core.endColor = Palette.Alpha(color, 0);
        }

        private void UpdateBoltVisual(Projectile projectile)
        {
            var visual = projectile.boltVisual;
            if (visual == null) return;
            visual.root.SetPositionAndRotation(projectile.root.position, Quaternion.LookRotation(projectile.direction));
            var length = Mathf.Min(1.3f, projectile.speed * Mathf.Min(0.075f, Stats.Elapsed - projectile.createdAt));
            visual.halo.SetPosition(0, Vector3.zero); visual.halo.SetPosition(1, Vector3.back * length);
            visual.core.SetPosition(0, Vector3.forward * 0.05f); visual.core.SetPosition(1, Vector3.back * length * 0.75f);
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
