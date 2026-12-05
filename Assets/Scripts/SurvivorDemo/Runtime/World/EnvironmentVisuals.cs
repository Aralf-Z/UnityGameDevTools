using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sanmon.SurvivorDemo
{
    /// <summary>与英雄共用切面着色的树石布景, 每种障碍物复用一份网格.</summary>
    internal sealed class EnvironmentVisuals : IDisposable
    {
        private static readonly Color TERRAIN_COLOR = Color.Lerp(Palette.Floor, Palette.Stone, 0.35f);

        private readonly List<Mesh> _meshes = new();
        private readonly Mesh[] _obstacleMeshes = new Mesh[3];
        private readonly Material _material;

        public EnvironmentVisuals()
        {
            var shader = Resources.Load<Shader>("SurvivorDemo/EnemySurface");
            if (shader == null) throw new InvalidOperationException("Missing SurvivorDemo/EnemySurface shader.");

            _material = new Material(shader) { name = "Survivor Woodland Facets", color = Palette.Text, enableInstancing = true };
            for (var i = 0; i < _obstacleMeshes.Length; i++)
            {
                var form = new Form();
                form.Obstacle(i);
                _obstacleMeshes[i] = OwnMesh(form, "Woodland Obstacle " + i);
            }
        }

        public Transform CreateObstacle(Transform parent, Vector3 position, int style, float yaw)
        {
            var names = new[] { "Branching Tree", "Windbent Pine", "Mossy Boulder" };
            var renderer = Render(names[style], parent, _obstacleMeshes[style]);
            renderer.transform.localPosition = position;
            renderer.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return renderer.transform;
        }

        public void CreateFloor(Transform parent, Mesh mesh)
        {
            var colors = new Color[mesh.vertexCount];
            var color = TERRAIN_COLOR;
            color.a = 0;
            for (var i = 0; i < colors.Length; i++) colors[i] = color;
            mesh.colors = colors;
            Render("Irregular Arena Floor", parent, mesh);
        }

        public void CreateShore(Transform parent, ArenaMap map)
        {
            var form = new Form();
            for (var i = 0; i < map.Outline.Count; i++)
            {
                var a = map.Outline[i];
                var b = map.Outline[(i + 1) % map.Outline.Count];
                var sections = Mathf.CeilToInt(Vector2.Distance(a, b) / 2.5f);
                for (var part = 0; part < sections; part++)
                {
                    var start = Vector2.Lerp(a, b, part / (float)sections);
                    var end = Vector2.Lerp(a, b, (part + 1f) / sections);
                    form.Cliff(start, end, i + part);
                }
            }
            Render("Faceted Island Shore", parent, OwnMesh(form, "Island Shore"));
        }

        public void CreateGroundCover(Transform parent, ArenaMap map, IReadOnlyList<Vector3> obstacles)
        {
            // 独立种子不会改变战斗随机序列. 草丛与薄地斑只作装饰, 不增加隐形阻挡.
            var random = new System.Random(7319);
            var form = new Form();
            for (var i = 0; i < 240; i++)
            {
                var point = new Vector3((float)random.NextDouble() * 80 - 40, 0, (float)random.NextDouble() * 80 - 40);
                if (!map.Contains(new Vector2(point.x, point.z), 2.5f)) continue;

                var clear = true;
                foreach (var obstacle in obstacles) if ((point - obstacle).sqrMagnitude < 5) clear = false;
                if (!clear || point.sqrMagnitude < 9) continue;

                var size = 0.65f + (float)random.NextDouble() * 1.3f;
                form.GroundPatch(point, size, i);
            }
            var renderer = Render("Woodland Ground Cover", parent, OwnMesh(form, "Ground Cover"));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        public void Dispose()
        {
            foreach (var mesh in _meshes) UnityEngine.Object.Destroy(mesh);
            _meshes.Clear();
            UnityEngine.Object.Destroy(_material);
        }

        private Mesh OwnMesh(Form form, string name)
        {
            var mesh = form.Build(name);
            _meshes.Add(mesh);
            return mesh;
        }

        private MeshRenderer Render(string name, Transform parent, Mesh mesh)
        {
            var body = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            body.transform.SetParent(parent, false);
            body.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = body.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            return renderer;
        }

        private sealed class Form
        {
            private readonly List<Vector3> _vertices = new();
            private readonly List<int> _triangles = new();
            private readonly List<Color> _colors = new();

            public void Obstacle(int style)
            {
                Blob(new Vector3(0, 0.08f, 0), new Vector3(1.9f, 0.2f, 1.8f), Palette.Stone, 7, 0.3f);
                if (style == 0) BranchingTree();
                else if (style == 1) Pine();
                else Boulders();

                Grass(new Vector3(-0.67f, 0.13f, 0.35f), 0.42f, 0.7f);
                Grass(new Vector3(0.58f, 0.12f, -0.43f), 0.32f, 2.1f);
            }

            public void Cliff(Vector2 start, Vector2 end, int seed)
            {
                var a = new Vector3(start.x, 0.015f, start.y);
                var b = new Vector3(end.x, 0.015f, end.y);
                var inward = Vector3.Cross(b - a, Vector3.up).normalized;
                var ledge = inward * (0.22f + Mathf.Abs(Mathf.Sin(seed * 1.7f)) * 0.22f);
                Quad(a, a + ledge, b + ledge, b, Color.Lerp(Palette.Stone, Palette.Moss, 0.3f));
                var lowerA = a - Vector3.up * (1.3f + Mathf.Abs(Mathf.Sin(seed)) * 0.7f) - inward * 0.3f;
                var lowerB = b - Vector3.up * (1.3f + Mathf.Abs(Mathf.Sin(seed + 1)) * 0.7f) - inward * 0.3f;
                var middle = (a + b) * 0.5f - Vector3.up * 0.65f + inward * 0.2f;
                Triangle(a, b, middle, Palette.Stone);
                Triangle(b, lowerB, middle, Color.Lerp(Palette.Stone, Palette.Rock, 0.25f));
                Triangle(lowerB, lowerA, middle, Color.Lerp(Palette.Stone, Palette.Shadow, 0.45f));
                Triangle(lowerA, a, middle, Palette.Stone);
            }

            public void GroundPatch(Vector3 point, float size, int seed)
            {
                var color = Color.Lerp(TERRAIN_COLOR, Palette.Moss, 0.08f + seed % 3 * 0.025f);
                Blob(point + Vector3.up * 0.007f, new Vector3(size * 2, 0.012f, size * 1.3f), color, 7, seed);
                if (seed % 3 == 0) Grass(point, 0.24f + seed % 4 * 0.035f, seed);
                if (seed % 7 == 0)
                    Blob(point + new Vector3(0.4f, 0.09f, 0.2f), new Vector3(0.4f, 0.2f, 0.31f), Palette.Stone, 5, seed);
            }

            private void BranchingTree()
            {
                Roots();
                Branch(new Vector3(0, 0.08f, 0), new Vector3(0.16f, 1.5f, -0.06f), 0.29f, 0.17f);
                Branch(new Vector3(0.16f, 1.4f, -0.06f), new Vector3(-0.18f, 2.65f, 0.02f), 0.18f, 0.07f);
                Branch(new Vector3(0.12f, 1.48f, 0), new Vector3(0.72f, 2.25f, 0.1f), 0.15f, 0.05f);
                Branch(new Vector3(0.08f, 1.75f, 0), new Vector3(-0.68f, 2.35f, -0.12f), 0.13f, 0.04f);
                Blob(new Vector3(-0.56f, 2.4f, -0.04f), new Vector3(1.25f, 1.05f, 1.38f), Palette.Leaves, 7, 1.2f);
                Blob(new Vector3(0.57f, 2.32f, 0.14f), new Vector3(1.15f, 1.1f, 1.21f), Palette.Leaves, 7, 2.4f);
                Blob(new Vector3(-0.12f, 2.92f, -0.08f), new Vector3(1.6f, 1.08f, 1.5f), Palette.LeavesLight, 8, 0.8f);
                Blob(new Vector3(0.12f, 2.43f, 0.62f), new Vector3(1.1f, 0.85f, 0.8f), Palette.Leaves, 6, 3.1f);
            }

            private void Pine()
            {
                Roots();
                Branch(new Vector3(0, 0.08f, 0), new Vector3(0.18f, 3.12f, 0.05f), 0.25f, 0.04f);
                for (var i = 0; i < 3; i++)
                {
                    var bottom = new Vector3(i * 0.07f, 0.78f + i * 0.73f, 0);
                    var top = bottom + new Vector3(0.15f, 1.46f - i * 0.1f, 0.03f);
                    var color = i == 2 ? Palette.LeavesLight : Palette.Leaves;
                    Cone(bottom, top, 1.02f - i * 0.24f, color, i * 0.5f);
                }
            }

            private void Boulders()
            {
                Blob(new Vector3(-0.24f, 0.65f, -0.08f), new Vector3(1.38f, 1.45f, 1.42f), Palette.Rock, 6, 0.9f);
                Blob(new Vector3(0.51f, 0.39f, 0.3f), new Vector3(0.94f, 0.86f, 1.12f), Palette.Stone, 5, 2.2f);
                Blob(new Vector3(-0.34f, 1.22f, -0.05f), new Vector3(1.02f, 0.18f, 1.05f), Palette.Moss, 6, 0.9f);
                Blob(new Vector3(0.65f, 0.15f, -0.57f), new Vector3(0.54f, 0.35f, 0.46f), Palette.Rock, 5, 1.5f);
            }

            private void Roots()
            {
                for (var i = 0; i < 5; i++)
                {
                    var angle = i * Mathf.PI * 0.4f + 0.2f;
                    var end = new Vector3(Mathf.Cos(angle) * 0.85f, 0.08f, Mathf.Sin(angle) * 0.85f);
                    Branch(new Vector3(0, 0.37f, 0), end, 0.19f, 0.04f);
                }
            }

            private void Branch(Vector3 start, Vector3 end, float baseRadius, float tipRadius)
            {
                var rotation = Quaternion.FromToRotation(Vector3.up, end - start);
                for (var i = 0; i < 6; i++)
                {
                    var angle = i * Mathf.PI / 3;
                    var nextAngle = (i + 1) * Mathf.PI / 3;
                    var side = rotation * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    var next = rotation * new Vector3(Mathf.Cos(nextAngle), 0, Mathf.Sin(nextAngle));
                    var color = i % 3 == 0 ? Palette.BarkLight : Palette.Bark;
                    Quad(start + side * baseRadius, end + side * tipRadius, end + next * tipRadius, start + next * baseRadius, color);
                    Triangle(end, end + next * tipRadius, end + side * tipRadius, Palette.BarkLight);
                }
            }

            private void Cone(Vector3 bottom, Vector3 top, float radius, Color color, float phase)
            {
                for (var i = 0; i < 7; i++)
                {
                    var angle = i * Mathf.PI * 2 / 7 + phase;
                    var next = (i + 1) * Mathf.PI * 2 / 7 + phase;
                    var a = bottom + new Vector3(Mathf.Cos(angle), i % 2 * 0.13f, Mathf.Sin(angle)) * radius;
                    var b = bottom + new Vector3(Mathf.Cos(next), (i + 1) % 2 * 0.13f, Mathf.Sin(next)) * radius;
                    Triangle(a, top, b, color);
                    Triangle(bottom, a, b, Palette.Leaves);
                }
            }

            private void Grass(Vector3 point, float height, float phase)
            {
                for (var i = 0; i < 5; i++)
                {
                    var angle = phase + i * Mathf.PI * 0.4f;
                    var lean = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    var side = Vector3.Cross(lean, Vector3.up) * height * 0.15f;
                    var top = point + Vector3.up * height + lean * height * 0.65f;
                    var color = Color.Lerp(Palette.Leaves, Palette.LeavesLight, i % 2 * 0.45f);
                    Triangle(point - side, top, point + side, color);
                    Triangle(point + side, top, point - side, color);
                }
            }

            private void Blob(Vector3 center, Vector3 size, Color color, int sides, float phase)
            {
                var rings = new Vector3[4, sides];
                var heights = new[] { -0.5f, -0.26f, 0.22f, 0.5f };
                var widths = new[] { 0.27f, 0.5f, 0.43f, 0.18f };
                for (var row = 0; row < 4; row++)
                    for (var i = 0; i < sides; i++)
                    {
                        var angle = i * Mathf.PI * 2 / sides + phase;
                        var irregular = 1 + Mathf.Sin(i * 2.7f + phase) * 0.15f;
                        var offset = new Vector3(Mathf.Cos(angle) * widths[row] * irregular, heights[row], Mathf.Sin(angle) * widths[row] * irregular);
                        offset.x += heights[row] * 0.13f;
                        rings[row, i] = center + Vector3.Scale(size, offset);
                    }
                JoinBlob(rings, center, size.y, color);
            }

            private void JoinBlob(Vector3[,] rings, Vector3 center, float height, Color color)
            {
                var sides = rings.GetLength(1);
                for (var i = 0; i < sides; i++)
                {
                    var next = (i + 1) % sides;
                    Triangle(center - Vector3.up * height * 0.5f, rings[0, i], rings[0, next], color);
                    Triangle(center + Vector3.up * height * 0.5f, rings[3, next], rings[3, i], color);
                    for (var row = 0; row < 3; row++)
                        Quad(rings[row, i], rings[row + 1, i], rings[row + 1, next], rings[row, next], color);
                }
            }

            private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
            {
                Triangle(a, b, c, color);
                Triangle(a, c, d, color);
            }

            private void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                var index = _vertices.Count;
                color.a = 0; // 固定环境色不乘以角色阵营色.
                _vertices.Add(a); _vertices.Add(b); _vertices.Add(c);
                _colors.Add(color); _colors.Add(color); _colors.Add(color);
                _triangles.Add(index); _triangles.Add(index + 1); _triangles.Add(index + 2);
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = "Survivor Environment / " + name };
                mesh.SetVertices(_vertices);
                mesh.SetColors(_colors);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
