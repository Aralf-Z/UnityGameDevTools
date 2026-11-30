using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Rendering;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private ObjectPool<ZoneVisual> _zoneVisualPool;

        private ZoneVisual GetZoneVisual()
        {
            _zoneVisualPool ??= new ObjectPool<ZoneVisual>(CreateZoneVisual, actionOnRelease: visual => visual.root.gameObject.SetActive(false),
                actionOnDestroy: visual => Destroy(visual.root.gameObject), defaultCapacity: 8, maxSize: 16);
            if (_zoneVisualPool.CountActive >= 16) return null;
            var visual = _zoneVisualPool.Get();
            visual.nextParticlesAt = -1;
            visual.root.gameObject.SetActive(true);
            return visual;
        }

        private ZoneVisual CreateZoneVisual()
        {
            var root = new GameObject("Skill Field Visual").transform;
            root.SetParent(_world, false);
            var disc = new GameObject("Soft Ground Glow").transform;
            disc.SetParent(root, false);
            disc.gameObject.AddComponent<MeshFilter>().sharedMesh = SkillDiscMesh();
            var renderer = disc.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = EffectMaterial(); renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            return new ZoneVisual { root = root, disc = disc, renderer = renderer,
                lines = new[] { SkillLine("Field Ribbon A", root, 49), SkillLine("Field Ribbon B", root, 49), SkillLine("Field Contour", root, 49, true) } };
        }

        private Mesh SkillDiscMesh()
        {
            if (_skillDiscMesh != null) return _skillDiscMesh;
            const int segments = 48;
            var vertices = new Vector3[segments * 2 + 1];
            var colors = new Color[vertices.Length];
            var triangles = new int[segments * 9];
            colors[0] = new Color(1, 1, 1, 0.65f);
            for (var i = 0; i < segments; i++)
            {
                var direction = new Vector3(Mathf.Cos(i * Mathf.PI * 2 / segments), 0, Mathf.Sin(i * Mathf.PI * 2 / segments));
                vertices[1 + i] = direction * 0.65f; colors[1 + i] = new Color(1, 1, 1, 0.6f);
                vertices[1 + segments + i] = direction; colors[1 + segments + i] = new Color(1, 1, 1, 0);
                var next = (i + 1) % segments;
                var t = i * 9;
                triangles[t] = 0; triangles[t + 1] = 1 + next; triangles[t + 2] = 1 + i;
                triangles[t + 3] = 1 + i; triangles[t + 4] = 1 + next; triangles[t + 5] = 1 + segments + next;
                triangles[t + 6] = 1 + i; triangles[t + 7] = 1 + segments + next; triangles[t + 8] = 1 + segments + i;
            }
            _skillDiscMesh = new Mesh { name = "Shared Skill Field Gradient", vertices = vertices, colors = colors, triangles = triangles };
            _skillDiscMesh.RecalculateBounds();
            return _skillDiscMesh;
        }

        private void UpdateZoneVisual(DamageZone zone, bool initial = false)
        {
            var visual = zone.visual;
            if (visual == null) return;
            var flame = zone.source == SkillKind.Flame;
            var age = Mathf.Max(0, Stats.Elapsed - zone.createdAt);
            var fade = Mathf.Clamp01(age / 0.18f) * Mathf.Clamp01((zone.expiresAt - Stats.Elapsed) / 0.4f);
            if (initial) fade = 0.12f;
            var radius = zone.stats.radius;
            visual.root.position = zone.position + Vector3.up * 0.1f;
            if (initial) visual.root.name = flame ? "Flame Vortex" : "Venom Pool";
            visual.disc.localScale = new Vector3(radius, 1, radius);
            visual.tint.SetColor("_Color", Palette.Alpha(zone.stats.color, fade * (flame ? 0.38f : 0.55f)));
            visual.renderer.SetPropertyBlock(visual.tint);
            for (var ribbon = 0; ribbon < visual.lines.Length; ribbon++)
            {
                var line = visual.lines[ribbon];
                var contour = ribbon == 2;
                line.loop = contour || !flame;
                for (var i = 0; i < visual.points.Length; i++)
                {
                    var t = i / (float)(visual.points.Length - 1);
                    var angle = t * Mathf.PI * 2 + ribbon * Mathf.PI + age * (flame ? 1.9f : -0.25f);
                    var scale = contour ? 0.96f : flame ? Mathf.Lerp(0.35f, 0.88f, t) : 0.52f + ribbon * 0.23f;
                    scale *= 1 + Mathf.Sin(angle * (flame ? 5 : 4) + age * 3) * (flame ? 0.04f : 0.07f);
                    var height = contour ? 0.03f : flame ? 0.16f + Mathf.Pow(t, 1.5f) * 1.1f + Mathf.Sin(angle * 5 - age * 8) * 0.15f : 0.025f + ribbon * 0.02f;
                    visual.points[i] = new Vector3(Mathf.Cos(angle) * radius * scale, height, Mathf.Sin(angle) * radius * scale);
                }
                line.SetPositions(visual.points);
                var color = flame && !contour ? Color.Lerp(zone.stats.color, Palette.Light, ribbon == 0 ? 0.5f : 0.15f) : zone.stats.color;
                line.startColor = line.endColor = Palette.Alpha(color, fade * (contour ? 0.35f : 0.85f));
                line.startWidth = contour ? 0.045f : flame ? 0.26f : 0.065f;
                line.endWidth = flame && !contour ? 0.025f : line.startWidth;
            }
            if (Stats.Elapsed < visual.nextParticlesAt) return;
            visual.nextParticlesAt = Stats.Elapsed + (flame ? 0.07f : 0.13f);
            for (var i = 0; i < (flame ? 5 : 3); i++)
            {
                var angle = age * 5 + i * 2.399963f;
                var distance = radius * (0.3f + 0.55f * Mathf.Abs(Mathf.Sin(age * 4.3f + i * 1.7f)));
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var velocity = flame ? Vector3.up * (1.3f + i * 0.2f) + Vector3.Cross(radial, Vector3.up) * 1.2f : Vector3.up * 0.4f;
                var color = flame ? Color.Lerp(zone.stats.color, Palette.Light, i % 2 * 0.5f) : Palette.Alpha(zone.stats.color, 0.7f);
                EmitAccentParticle(zone.position + radial * distance + Vector3.up * 0.15f, velocity, color, flame ? 0.35f : 0.5f, flame ? 0.6f : 0.8f);
            }
        }

        private void ReleaseZoneVisual(DamageZone zone)
        {
            if (zone.visual == null) return;
            _zoneVisualPool.Release(zone.visual);
            zone.visual = null;
        }

        private sealed class ZoneVisual
        {
            public Transform root, disc;
            public MeshRenderer renderer;
            public LineRenderer[] lines;
            public readonly Vector3[] points = new Vector3[49];
            public readonly MaterialPropertyBlock tint = new();
            public float nextParticlesAt;
        }
    }
}
