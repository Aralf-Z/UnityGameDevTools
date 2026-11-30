using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Rendering;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private ObjectPool<MissileVisual> _missileVisualPool;

        private void StartMissileVisual(Projectile projectile, Color color)
        {
            _missileVisualPool ??= new ObjectPool<MissileVisual>(CreateMissileVisual, actionOnRelease: visual =>
            {
                visual.trail.emitting = false; visual.trail.Clear(); visual.root.gameObject.SetActive(false);
            }, actionOnDestroy: visual => Destroy(visual.root.gameObject), defaultCapacity: 16, maxSize: 48);
            if (_missileVisualPool.CountActive >= 48) return;
            var visual = _missileVisualPool.Get();
            projectile.visual = visual;
            projectile.body.enabled = false;
            visual.root.SetPositionAndRotation(projectile.root.position, Quaternion.LookRotation(projectile.direction));
            visual.root.gameObject.SetActive(true);
            visual.nextParticlesAt = Stats.Elapsed;
            visual.trail.Clear(); visual.trail.emitting = true;
            TintMissileVisual(visual, color);
        }

        private MissileVisual CreateMissileVisual()
        {
            var root = new GameObject("Homing Missile Visual").transform;
            root.SetParent(_world, false);
            var hull = Shape("Missile Hull", PrimitiveType.Capsule, root, Vector3.zero, new Vector3(0.24f, 0.38f, 0.24f), Palette.Gold);
            hull.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var nose = Shape("Missile Nose", PrimitiveType.Sphere, root, Vector3.forward * 0.33f, new Vector3(0.26f, 0.26f, 0.3f), Palette.Light);
            Shape("Missile Fin A", PrimitiveType.Cube, root, Vector3.back * 0.25f, new Vector3(0.65f, 0.07f, 0.2f), Palette.Stone);
            Shape("Missile Fin B", PrimitiveType.Cube, root, Vector3.back * 0.25f, new Vector3(0.07f, 0.5f, 0.2f), Palette.Stone);
            var exhaust = Shape("Exhaust Core", PrimitiveType.Sphere, root, Vector3.back * 0.5f, new Vector3(0.2f, 0.2f, 0.4f), Palette.Light);
            exhaust.sharedMaterial = EffectMaterial();
            var trailObject = new GameObject("Missile Exhaust Trail");
            trailObject.transform.SetParent(root, false); trailObject.transform.localPosition = Vector3.back * 0.45f;
            var trail = trailObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = EffectMaterial(); trail.time = 0.22f; trail.minVertexDistance = 0.12f;
            trail.startWidth = 0.25f; trail.endWidth = 0; trail.numCapVertices = 2;
            trail.shadowCastingMode = ShadowCastingMode.Off; trail.receiveShadows = false; trail.emitting = false;
            return new MissileVisual { root = root, hull = hull, nose = nose, exhaust = exhaust, trail = trail };
        }

        private void TintMissileVisual(MissileVisual visual, Color color)
        {
            visual.color = color;
            visual.hull.sharedMaterial = MaterialFor(color);
            visual.nose.sharedMaterial = MaterialFor(Color.Lerp(color, Palette.Light, 0.65f));
            visual.tint.SetColor("_Color", Color.Lerp(color, Palette.Light, 0.6f)); visual.exhaust.SetPropertyBlock(visual.tint);
            visual.trail.startColor = Palette.Alpha(color, 0.8f); visual.trail.endColor = Palette.Alpha(color, 0);
        }

        private void UpdateMissileVisual(Projectile projectile)
        {
            var visual = projectile.visual;
            if (visual == null) return;
            visual.root.SetPositionAndRotation(projectile.root.position, Quaternion.LookRotation(projectile.direction));
            visual.exhaust.transform.localScale = new Vector3(0.2f, 0.2f, 0.4f + Mathf.Sin(Stats.Elapsed * 69) * 0.1f);
            if (Stats.Elapsed < visual.nextParticlesAt) return;
            visual.nextParticlesAt = Stats.Elapsed + 0.06f;
            EmitAccentParticle(projectile.root.position - projectile.direction * 0.5f, -projectile.direction * 0.8f,
                Palette.Alpha(visual.color, 0.6f), 0.3f, 0.28f);
        }

        private void ReleaseMissileVisual(Projectile projectile)
        {
            if (projectile.visual == null) return;
            _missileVisualPool.Release(projectile.visual);
            projectile.visual = null;
            projectile.body.enabled = true;
        }

        private void EmitMissileImpact(Vector3 position, float radius, Color color)
        {
            Burst(position, radius * 0.55f, Color.Lerp(color, Palette.Light, 0.65f), 0.2f);
            EmitAccentParticles(position + Vector3.up * 0.4f, color, 28, radius * 0.15f, 5);
            for (var i = 0; i < 8; i++)
            {
                var angle = i * 2.399963f;
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                EmitAccentParticle(position + Vector3.up * 0.35f + radial * radius * 0.2f, Vector3.up * (1 + i * 0.15f) + radial,
                    Palette.Alpha(Color.Lerp(color, Palette.Light, 0.5f), 0.7f), Mathf.Max(0.5f, radius * 0.65f), 0.45f);
            }
        }

        private sealed class MissileVisual
        {
            public Transform root;
            public Renderer hull, nose, exhaust;
            public TrailRenderer trail;
            public readonly MaterialPropertyBlock tint = new();
            public Color color;
            public float nextParticlesAt;
        }
    }
}
