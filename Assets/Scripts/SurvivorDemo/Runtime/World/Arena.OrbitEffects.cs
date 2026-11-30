using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private readonly List<OrbitBladeVisual> _bladeVisuals = new();
        private Mesh _orbitBladeMesh;

        private Transform CreateOrbitBlade(Color color)
        {
            const int segments = 16;
            if (_orbitBladeMesh == null)
            {
                var vertices = new Vector3[(segments + 1) * 2];
                var triangles = new int[segments * 6];
                for (var i = 0; i <= segments; i++)
                {
                    var t = i / (float)segments;
                    var angle = Mathf.Lerp(-1.35f, 1.35f, t);
                    var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    vertices[i * 2] = radial * 0.55f;
                    vertices[i * 2 + 1] = radial * (0.55f - Mathf.Sin(t * Mathf.PI) * 0.3f);
                    if (i == segments) continue;
                    var index = i * 6;
                    triangles[index] = i * 2; triangles[index + 1] = i * 2 + 1; triangles[index + 2] = i * 2 + 2;
                    triangles[index + 3] = i * 2 + 1; triangles[index + 4] = i * 2 + 3; triangles[index + 5] = i * 2 + 2;
                }
                _orbitBladeMesh = new Mesh { name = "Shared Crescent Blade", vertices = vertices, triangles = triangles };
                _orbitBladeMesh.RecalculateNormals(); _orbitBladeMesh.RecalculateBounds();
            }
            var root = new GameObject("Orbit Crescent Blade").transform;
            root.SetParent(_world, false);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = _orbitBladeMesh;
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFor(color); renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            var edge = SkillLine("Blade Cutting Edge", root, segments + 1);
            edge.startWidth = edge.endWidth = 0.035f;
            for (var i = 0; i <= segments; i++)
            {
                var angle = Mathf.Lerp(-1.35f, 1.35f, i / (float)segments);
                edge.SetPosition(i, new Vector3(Mathf.Cos(angle) * 0.55f, 0.015f, Mathf.Sin(angle) * 0.55f));
            }
            var trail = root.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = EffectMaterial(); trail.time = 0.16f; trail.minVertexDistance = 0.1f;
            trail.startWidth = 0.16f; trail.endWidth = 0; trail.emitting = false;
            trail.shadowCastingMode = ShadowCastingMode.Off; trail.receiveShadows = false;
            _bladeVisuals.Add(new OrbitBladeVisual { root = root, renderer = renderer, edge = edge, trail = trail });
            root.gameObject.SetActive(false);
            return root;
        }

        private void TintOrbitBlade(int index, Color color)
        {
            var visual = _bladeVisuals[index];
            visual.renderer.sharedMaterial = MaterialFor(color);
            visual.edge.startColor = visual.edge.endColor = Color.Lerp(color, Palette.Text, 0.65f);
            visual.trail.startColor = Palette.Alpha(color, 0.65f); visual.trail.endColor = Palette.Alpha(color, 0);
        }

        private void SetOrbitBladeVisible(int index, bool visible)
        {
            var visual = _bladeVisuals[index];
            if (visual.root.gameObject.activeSelf == visible) return;
            visual.trail.emitting = false; visual.trail.Clear();
            visual.root.gameObject.SetActive(visible);
            visual.trail.emitting = visible;
        }

        private sealed class OrbitBladeVisual
        {
            public Transform root;
            public MeshRenderer renderer;
            public LineRenderer edge;
            public TrailRenderer trail;
        }
    }
}
