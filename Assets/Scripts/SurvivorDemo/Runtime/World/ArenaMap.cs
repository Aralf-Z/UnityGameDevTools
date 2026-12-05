using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed class ArenaMap
    {
        private readonly Vector2[] _outline = {
            new(-38,-15), new(-39,-8), new(-42,2), new(-39,7), new(-40,11), new(-35,18),
            new(-28,20), new(-21,19), new(-22,25), new(-25,28), new(-25,34), new(-17,36),
            new(-13,40), new(-8,40), new(-2,35), new(3,32), new(9,34), new(12,38),
            new(16,38), new(23,34), new(27,34), new(31,29), new(30,23), new(27,15),
            new(34,13), new(37,9), new(42,8), new(41,1), new(42,-4), new(40,-9),
            new(34,-10), new(27,-12), new(28,-19), new(31,-24), new(31,-28), new(23,-32),
            new(20,-36), new(14,-38), new(8,-35), new(2,-32), new(-4,-35), new(-8,-39),
            new(-13,-40), new(-20,-36), new(-25,-35), new(-28,-30), new(-27,-24), new(-24,-17), new(-31,-18)
        };
        public IReadOnlyList<Vector2> Outline => _outline;
        public int[] Triangles { get; }

        public ArenaMap()
        {
            var area = 0f;
            for (var i = 0; i < _outline.Length; i++) area += Cross(_outline[i], _outline[(i + 1) % _outline.Length]);
            if (area < 0) Array.Reverse(_outline);
            Triangles = Triangulate();
        }

        public bool Contains(Vector2 point, float radius = 0)
        {
            var inside = false;
            var nearest = float.MaxValue;
            for (var i = 0; i < _outline.Length; i++)
            {
                var a = _outline[i]; var b = _outline[(i + 1) % _outline.Length];
                if ((a.y > point.y) != (b.y > point.y) && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                nearest = Mathf.Min(nearest, (point - ClosestPoint(point, a, b)).sqrMagnitude);
            }
            return inside && nearest + 0.0001f >= radius * radius;
        }

        public Vector3 Clamp(Vector3 world, float radius)
        {
            var point = new Vector2(world.x, world.z);
            if (Contains(point, radius)) return new Vector3(point.x, 0, point.y);
            var best = Vector2.zero;
            var distance = float.MaxValue;
            for (var i = 0; i < _outline.Length; i++)
            {
                var a = _outline[i]; var b = _outline[(i + 1) % _outline.Length];
                var edge = (b - a).normalized;
                var normal = new Vector2(-edge.y, edge.x);
                TryCandidate(ClosestPoint(point, a, b) + normal * (radius + 0.03f), point, radius, ref best, ref distance);
                var previous = (a - _outline[(i + _outline.Length - 1) % _outline.Length]).normalized;
                var previousNormal = new Vector2(-previous.y, previous.x);
                var bisector = (normal + previousNormal).normalized;
                var inset = (radius + 0.03f) / Mathf.Max(0.1f, Vector2.Dot(bisector, normal));
                TryCandidate(a + bisector * inset, point, radius, ref best, ref distance);
            }
            return new Vector3(best.x, 0, best.y);
        }

        private void TryCandidate(Vector2 candidate, Vector2 original, float radius, ref Vector2 best, ref float distance)
        {
            var squared = (candidate - original).sqrMagnitude;
            if (squared >= distance || !Contains(candidate, radius)) return;
            best = candidate; distance = squared;
        }

        private int[] Triangulate()
        {
            var remaining = new List<int>();
            var triangles = new List<int>();
            for (var i = 0; i < _outline.Length; i++) remaining.Add(i);
            while (remaining.Count > 3)
            {
                var clipped = false;
                for (var i = 0; i < remaining.Count; i++)
                {
                    var a = remaining[(i + remaining.Count - 1) % remaining.Count];
                    var b = remaining[i]; var c = remaining[(i + 1) % remaining.Count];
                    if (Cross(_outline[b] - _outline[a], _outline[c] - _outline[b]) <= 0) continue;
                    var occupied = false;
                    foreach (var vertex in remaining)
                    {
                        if (vertex == a || vertex == b || vertex == c) continue;
                        var point = _outline[vertex];
                        if (Cross(_outline[b] - _outline[a], point - _outline[a]) >= 0 &&
                            Cross(_outline[c] - _outline[b], point - _outline[b]) >= 0 &&
                            Cross(_outline[a] - _outline[c], point - _outline[c]) >= 0) { occupied = true; break; }
                    }
                    if (occupied) continue;
                    triangles.Add(a); triangles.Add(c); triangles.Add(b);
                    remaining.RemoveAt(i); clipped = true; break;
                }
                if (!clipped) throw new InvalidOperationException("Arena outline cannot be triangulated.");
            }
            triangles.Add(remaining[0]); triangles.Add(remaining[2]); triangles.Add(remaining[1]);
            return triangles.ToArray();
        }

        private static Vector2 ClosestPoint(Vector2 point, Vector2 a, Vector2 b) => a + (b - a) * Mathf.Clamp01(Vector2.Dot(point - a, b - a) / (b - a).sqrMagnitude);
        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }

    /// <summary> 所有敌人共享一个网格距离场, 玩家跨格时重建, 不对每个敌人单独寻路. </summary>
    public sealed class ArenaNavigation
    {
        private const int Size = 45;
        private const float Cell = 2;
        private const float Origin = -44;
        private readonly bool[] _walkable = new bool[Size * Size];
        private readonly int[] _distance = new int[Size * Size];
        private readonly int[] _queue = new int[Size * Size];
        private int _target = -1;
        private int _requestedTarget = -1;

        public ArenaNavigation(ArenaMap map, IReadOnlyList<Vector3> obstacles)
        {
            for (var i = 0; i < _walkable.Length; i++)
            {
                var point = Position(i);
                var valid = map.Contains(new Vector2(point.x, point.z), 1.1f);
                foreach (var obstacle in obstacles) if ((point - obstacle).sqrMagnitude < 5.3f) valid = false;
                _walkable[i] = valid;
            }
            Array.Fill(_distance, int.MaxValue);
        }

        public void UpdateTarget(Vector3 position)
        {
            var target = Index(position);
            if (target == _requestedTarget) return;
            _requestedTarget = target;
            if (!_walkable[target])
            {
                var nearest = float.MaxValue;
                for (var i = 0; i < _walkable.Length; i++) if (_walkable[i])
                {
                    var squared = (Position(i) - position).sqrMagnitude;
                    if (squared < nearest) { target = i; nearest = squared; }
                }
            }
            if (target == _target) return;
            _target = target;
            Array.Fill(_distance, int.MaxValue);
            var head = 0; var tail = 1; _queue[0] = target; _distance[target] = 0;
            while (head < tail)
            {
                var current = _queue[head++]; var x = current % Size; var z = current / Size;
                for (var dz = -1; dz <= 1; dz++) for (var dx = -1; dx <= 1; dx++)
                {
                    var nx = x + dx; var nz = z + dz;
                    if ((dx == 0 && dz == 0) || nx < 0 || nx >= Size || nz < 0 || nz >= Size) continue;
                    var next = nz * Size + nx;
                    if (!_walkable[next] || _distance[next] != int.MaxValue) continue;
                    if (dx != 0 && dz != 0 && (!_walkable[z * Size + nx] || !_walkable[nz * Size + x])) continue;
                    _distance[next] = _distance[current] + 1; _queue[tail++] = next;
                }
            }
        }

        public Vector3 Direction(Vector3 from, Vector3 player)
        {
            if ((player - from).sqrMagnitude < 4) return (player - from).normalized;
            var current = Index(from); var best = current; var cost = _distance[current];
            var x = current % Size; var z = current / Size;
            for (var dz = -1; dz <= 1; dz++) for (var dx = -1; dx <= 1; dx++)
            {
                var nx = x + dx; var nz = z + dz;
                if (nx < 0 || nx >= Size || nz < 0 || nz >= Size) continue;
                var index = nz * Size + nx;
                if (dx != 0 && dz != 0 && (!_walkable[z * Size + nx] || !_walkable[nz * Size + x])) continue;
                if (_distance[index] < cost) { best = index; cost = _distance[index]; }
            }
            return best == current ? (player - from).normalized : (Position(best) - from).normalized;
        }

        private static int Index(Vector3 point) => Mathf.Clamp(Mathf.RoundToInt((point.z - Origin) / Cell), 0, Size - 1) * Size + Mathf.Clamp(Mathf.RoundToInt((point.x - Origin) / Cell), 0, Size - 1);
        private static Vector3 Position(int index) => new(Origin + index % Size * Cell, 0, Origin + index / Size * Cell);
    }
}
