using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        public ArenaMap Map { get; } = new();
        private ArenaNavigation _navigation;
        private Mesh _floorMesh, _gridMesh;

        private void BuildTerrain()
        {
            var vertices = new Vector3[Map.Outline.Count];
            for (var i = 0; i < vertices.Length; i++) vertices[i] = new Vector3(Map.Outline[i].x, 0, Map.Outline[i].y);
            _floorMesh = new Mesh { name = "Survivor Irregular Floor", vertices = vertices, triangles = Map.Triangles };
            _floorMesh.RecalculateNormals(); _floorMesh.RecalculateBounds();
            TerrainRenderer("Irregular Arena Floor", _floorMesh, Palette.Floor);
            BuildTerrainGrid();
            for (var i = 0; i < vertices.Length; i++)
            {
                var a = vertices[i]; var b = vertices[(i + 1) % vertices.Length]; var edge = b - a;
                var wall = Shape("Island Rim", PrimitiveType.Cube, _world, (a + b) * 0.5f - Vector3.up * 0.08f, new Vector3(0.45f, 0.7f, edge.magnitude), Palette.Stone);
                wall.transform.rotation = Quaternion.LookRotation(edge);
                Shape("Boundary Beacon", PrimitiveType.Cylinder, _world, a + Vector3.up * 0.5f, new Vector3(0.5f, 0.5f, 0.5f), i % 3 == 0 ? Palette.Player : Palette.Stone);
            }
            var rocks = new[] { new Vector3(-10,0,-8), new(-9,0,-6), new(10,0,-8), new(12,0,-8), new(-10,0,10), new(10,0,10),
                new(-24,0,4), new(-24,0,6), new(-12,0,25), new(7,0,22), new(23,0,19), new(29,0,0), new(13,0,-24), new(-11,0,-25), new(-12,0,-23) };
            foreach (var point in rocks)
            {
                _obstacles.Add(point);
                var height = 0.6f + Mathf.Abs(Mathf.Sin(point.x * 1.3f + point.z)) * 1.1f;
                var rock = Shape("Stone Ruin", PrimitiveType.Cylinder, _world, point + Vector3.up * height, new Vector3(2, height, 2), Palette.Stone);
                rock.transform.rotation = Quaternion.Euler(0, point.x * 17, 0);
            }
            _navigation = new ArenaNavigation(Map, _obstacles);
        }

        private void TerrainRenderer(string name, Mesh mesh, Color color)
        {
            var terrain = new GameObject(name); terrain.transform.SetParent(_world, false);
            terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
            terrain.AddComponent<MeshRenderer>().sharedMaterial = MaterialFor(color);
        }

        private void BuildTerrainGrid()
        {
            var vertices = new List<Vector3>(); var triangles = new List<int>(); var crossings = new List<float>();
            for (var axis = 0; axis < 2; axis++) for (var coordinate = -40; coordinate <= 40; coordinate += 4)
            {
                crossings.Clear();
                for (var i = 0; i < Map.Outline.Count; i++)
                {
                    var a = Map.Outline[i]; var b = Map.Outline[(i + 1) % Map.Outline.Count];
                    var av = axis == 0 ? a.x : a.y; var bv = axis == 0 ? b.x : b.y;
                    if ((av > coordinate) == (bv > coordinate)) continue;
                    var value = Mathf.Lerp(axis == 0 ? a.y : a.x, axis == 0 ? b.y : b.x, (coordinate - av) / (bv - av));
                    crossings.Add(value);
                }
                crossings.Sort();
                for (var i = 0; i + 1 < crossings.Count; i += 2)
                {
                    var first = vertices.Count;
                    var a = axis == 0 ? new Vector3(coordinate, 0.012f, crossings[i]) : new Vector3(crossings[i], 0.012f, coordinate);
                    var b = axis == 0 ? new Vector3(coordinate, 0.012f, crossings[i + 1]) : new Vector3(crossings[i + 1], 0.012f, coordinate);
                    var side = axis == 0 ? Vector3.right * 0.017f : Vector3.back * 0.017f;
                    vertices.Add(a - side); vertices.Add(b - side); vertices.Add(b + side); vertices.Add(a + side);
                    triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2); triangles.Add(first); triangles.Add(first + 2); triangles.Add(first + 3);
                }
            }
            _gridMesh = new Mesh { name = "Survivor Clipped Grid" }; _gridMesh.SetVertices(vertices); _gridMesh.SetTriangles(triangles, 0); _gridMesh.RecalculateNormals();
            TerrainRenderer("Arena Grid", _gridMesh, Palette.Grid);
        }
    }
}
