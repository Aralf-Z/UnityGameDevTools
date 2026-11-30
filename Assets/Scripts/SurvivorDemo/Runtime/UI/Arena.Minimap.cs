using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private MinimapView _minimap;
        private float _nextMinimapUpdate;

        private void BuildMinimap(VisualElement parent)
        {
            var panel = new VisualElement { name = "minimapPanel", pickingMode = PickingMode.Ignore };
            StyleCard(panel);
            panel.style.position = Position.Absolute;
            panel.style.right = 22; panel.style.top = 20;
            panel.style.width = 230; panel.style.paddingLeft = panel.style.paddingRight = 12;
            panel.style.paddingTop = panel.style.paddingBottom = 10;
            Text(panel, "区域地图                 N ↑", 14, Palette.Muted);
            _minimap = new MinimapView(this) { name = "minimap" };
            _minimap.style.width = 206; _minimap.style.height = 206;
            panel.Add(_minimap);
            parent.Add(panel);
        }

        private sealed class MinimapView : VisualElement
        {
            private readonly Arena _arena;
            public MinimapView(Arena arena) { _arena = arena; pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }

            private Vector2 MapPoint(Vector3 position) => new(contentRect.x + (position.x / 92f + 0.5f) * contentRect.width, contentRect.y + (0.5f - position.z / 92f) * contentRect.height);

            private void Draw(MeshGenerationContext context)
            {
                if (contentRect.width < 1 || contentRect.height < 1) return;
                var painter = context.painter2D;
                painter.fillColor = Palette.Grid; painter.strokeColor = Palette.Muted; painter.lineWidth = 1;
                painter.BeginPath();
                var outline = _arena.Map.Outline;
                for (var i = 0; i < outline.Count; i++)
                {
                    var point = MapPoint(new Vector3(outline[i].x, 0, outline[i].y));
                    if (i == 0) painter.MoveTo(point); else painter.LineTo(point);
                }
                painter.ClosePath(); painter.Fill(); painter.Stroke();
                foreach (var obstacle in _arena._obstacles) Dot(painter, MapPoint(obstacle), 2.2f, Palette.Stone);
                var count = Mathf.Min(96, _arena._enemies.Count);
                for (var i = 0; i < count; i++)
                {
                    var enemy = _arena._enemies[i * _arena._enemies.Count / count];
                    Dot(painter, MapPoint(enemy.root.position), 1.6f, Palette.Enemy);
                }
                var player = MapPoint(_arena.PlayerPosition);
                Dot(painter, player, 4, Palette.Player);
            }

            private static void Dot(Painter2D painter, Vector2 point, float radius, Color color)
            {
                painter.fillColor = color; painter.BeginPath();
                painter.MoveTo(point + Vector2.up * radius); painter.LineTo(point + Vector2.right * radius);
                painter.LineTo(point + Vector2.down * radius); painter.LineTo(point + Vector2.left * radius);
                painter.ClosePath(); painter.Fill();
            }
        }
    }
}
