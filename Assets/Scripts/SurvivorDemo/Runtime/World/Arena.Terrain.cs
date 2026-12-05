using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        public ArenaMap Map { get; } = new();
        private ArenaNavigation _navigation;
        private Mesh _floorMesh;
        private EnvironmentVisuals _environmentVisuals;

        private void BuildTerrain()
        {
            var vertices = new Vector3[Map.Outline.Count];
            for (var i = 0; i < vertices.Length; i++) vertices[i] = new Vector3(Map.Outline[i].x, 0, Map.Outline[i].y);
            _floorMesh = new Mesh { name = "Survivor Irregular Floor", vertices = vertices, triangles = Map.Triangles };
            _floorMesh.RecalculateNormals(); _floorMesh.RecalculateBounds();
            _environmentVisuals = new EnvironmentVisuals();
            _environmentVisuals.CreateFloor(_world, _floorMesh);
            _environmentVisuals.CreateShore(_world, Map);
            var obstacles = new[] { new Vector3(-10,0,-8), new(-9,0,-6), new(10,0,-8), new(12,0,-8), new(-10,0,10), new(10,0,10),
                new(-24,0,4), new(-24,0,6), new(-12,0,25), new(7,0,22), new(23,0,19), new(29,0,0), new(13,0,-24), new(-11,0,-25), new(-12,0,-23) };
            for (var i = 0; i < obstacles.Length; i++)
            {
                var point = obstacles[i];
                _obstacles.Add(point);
                _environmentVisuals.CreateObstacle(_world, point, i % 3, point.x * 17);
            }
            _environmentVisuals.CreateGroundCover(_world, Map, _obstacles);
            _navigation = new ArenaNavigation(Map, _obstacles);
        }

    }
}
